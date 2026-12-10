namespace SimApp;

// The three models shown in the dropdown
public enum Model { MM1, MG1, GG1 }
public enum Dist { Exponential, Deterministic, Uniform, Normal, Gamma, General }

// Input for ONE side of the queue (arrivals or service)
public class Side
{
    public Dist Distribution { get; set; } = Dist.General;
    public bool IsRate { get; set; } = true;        // true = user entered a rate, false = an average
    public double Value { get; set; } = 4;          // the number entered
    public double UnitMinutes { get; set; } = 1;    // how many minutes one chosen unit is
    public double VarianceValue { get; set; } = 1;  // variance entered (only used by M/G/1 and G/G/1)
    public double VarUnitMinutes { get; set; } = 1; // minutes in the variance unit (variance is squared)
    public double Min { get; set; }
    public double Max { get; set; } = 1;
    public double Shape { get; set; } = 2;

    // Average time in minutes
    public double GetMean()
    {
        return Distribution switch
        {
            Dist.Uniform => (Min + Max) / 2 * UnitMinutes,
            // A Normal input is always its mean, independent of the rate/average toggle.
            Dist.Normal => Value * UnitMinutes,
            Dist.Gamma => IsRate
                ? Shape * UnitMinutes / Value
                : Shape * Value * UnitMinutes,
            _ => IsRate
                ? UnitMinutes / Value     // e.g. 4 per hour -> 60 / 4 = 15 minutes
                : Value * UnitMinutes     // e.g. 15 minutes -> 15 * 1 = 15 minutes
        };
    }

    // Rate per minute
    public double GetRate()
    {
        return 1 / GetMean();
    }

    // Variance in minutes squared
    public double GetVariance()
    {
        return Distribution switch
        {
            Dist.Exponential => GetMean() * GetMean(),
            Dist.Deterministic => 0,
            Dist.Uniform => (Max - Min) * UnitMinutes * (Max - Min) * UnitMinutes / 12,
            Dist.Normal => VarianceValue * VarUnitMinutes * VarUnitMinutes,
            Dist.Gamma => GetMean() * GetMean() / Shape,
            _ => VarianceValue * VarUnitMinutes * VarUnitMinutes
        };
    }

    public void Validate(bool needsVariance)
    {
        if (Distribution == Dist.Uniform)
        {
            if (!double.IsFinite(Min) || Min < 0)
                throw new ArgumentException("Minimum must be a finite number greater than or equal to 0.");
            if (!double.IsFinite(Max) || Max <= Min)
                throw new ArgumentException("Maximum must be finite and greater than minimum.");
            ValidateTimeUnit();
        }
        else
        {
            if (!double.IsFinite(Value) || Value <= 0)
                throw new ArgumentException("Rate/average must be a finite number greater than 0.");

            if (Distribution == Dist.Gamma && (!double.IsFinite(Shape) || Shape <= 0))
                throw new ArgumentException("Gamma shape must be a finite number greater than 0.");

            ValidateTimeUnit();

            if (Distribution == Dist.Normal || Distribution == Dist.General)
            {
                if (!double.IsFinite(VarianceValue) ||
                    (Distribution == Dist.Normal ? VarianceValue <= 0 : VarianceValue < 0))
                    throw new ArgumentException(Distribution == Dist.Normal
                        ? "Variance must be finite and greater than 0."
                        : "Variance must be finite and non-negative.");

                if (!double.IsFinite(VarUnitMinutes) || VarUnitMinutes <= 0)
                    throw new ArgumentException("Variance time unit must be a finite number greater than 0.");
            }
        }

        double mean = GetMean();
        if (!double.IsFinite(mean) || mean <= 0 || !double.IsFinite(1 / mean))
            throw new ArgumentException("Converted rate/average is outside the supported numeric range.");

        if (Distribution == Dist.Normal)
        {
            double variance = GetVariance();
            if (!double.IsFinite(variance) || variance <= 0)
                throw new ArgumentException("Converted variance is outside the supported numeric range.");
            if (Math.Sqrt(variance) > mean / 3)
                throw new ArgumentException("times can go negative");
        }

        if (needsVariance && !double.IsFinite(GetVariance()))
            throw new ArgumentException("Converted variance is outside the supported numeric range.");
    }

    private void ValidateTimeUnit()
    {
        if (!double.IsFinite(UnitMinutes) || UnitMinutes <= 0)
            throw new ArgumentException("Time unit must be a finite number greater than 0.");
    }
}

// The answers
public class Result
{
    public double Rho { get; set; }
    public double Idle { get; set; }
    public double? Lq { get; set; }
    public double? L { get; set; }
    public double? WqMin { get; set; }
    public double? WMin { get; set; }
    public double? PWait { get; set; }
    public double? P0 { get; set; }
    public string ActualModel { get; set; } = string.Empty;
    public string MethodDescription { get; set; } = string.Empty;
    public string? Warning { get; set; }
}

public static class QueueModel
{
    public static Result Solve(Model model, Side a, Side s, int servers = 1)
    {
        if (servers < 1)
            throw new ArgumentOutOfRangeException(nameof(servers), "Number of servers must be a positive integer.");

        a.Validate(model == Model.GG1);
        s.Validate(model != Model.MM1);

        double lambda = a.GetRate();
        double mu = s.GetRate();
        double offeredLoad = lambda / mu;
        if (!double.IsFinite(offeredLoad))
            throw new ArgumentException("Arrival and service rates are outside the supported numeric range.");

        double rho = offeredLoad / servers;
        const double tol = 1e-12;
        if (rho > 1 + tol)
            throw new ArgumentException("System is unstable: utilisation is above 1, so the queue grows without limit.");

        string modelName = model switch
        {
            Model.MM1 => "M/M",
            Model.MG1 => "M/G",
            _ => "G/G"
        };

        if (Math.Abs(rho - 1) <= tol)
        {
            bool isMm = model == Model.MM1;
            return new Result
            {
                Rho = 1,
                Idle = 0,
                Lq = null,
                L = null,
                WqMin = null,
                WMin = null,
                PWait = isMm ? 1 : null,
                P0 = isMm ? 0 : null,
                ActualModel = $"{modelName}/{servers}",
                MethodDescription = "Utilisation equals 1.",
                Warning = "Utilisation is exactly 1, so Lq, L, Wq and W cannot be calculated (the queue grows without bound)."
            };
        }

        double lq;
        double l;
        double wq;
        double? pWait = null;
        double? p0 = null;
        string methodDescription;

        if (servers == 1)
        {
            if (model == Model.MM1)
            {
                lq = (rho * rho) / (1 - rho);
                l = rho / (1 - rho);
                pWait = rho;
                p0 = 1 - rho;
                methodDescription = "Exact Erlang C formulas (including M/M/1 when c = 1).";
            }
            else if (model == Model.MG1)
            {
                double varService = s.GetVariance();
                lq = (lambda * lambda * varService + rho * rho) / (2 * (1 - rho));
                l = lq + rho;
                methodDescription = "Exact M/G/1 Pollaczek–Khinchine formula.";
            }
            else
            {
                double ca2 = a.GetVariance() / (a.GetMean() * a.GetMean());
                double cs2 = s.GetVariance() / (s.GetMean() * s.GetMean());
                lq = (rho * rho * (1 + cs2) * (ca2 + rho * rho * cs2)) / (2 * (1 - rho) * (1 + rho * rho * cs2));
                l = lq + rho;
                methodDescription = "G/G/1 Marchal approximation.";
            }

            wq = lq / lambda;
        }
        else if (model == Model.MM1)
        {
            pWait = ErlangC(offeredLoad, rho, servers);
            p0 = ErlangP0(offeredLoad, rho, servers);
            lq = pWait.Value * rho / (1 - rho);
            wq = lq / lambda;
            l = lq + offeredLoad;
            methodDescription = "Exact M/M/c Erlang C formulas.";
        }
        else
        {
            double pWaitBaseline = ErlangC(offeredLoad, rho, servers);
            double ca2 = model == Model.MG1
                ? 1
                : a.GetVariance() / (a.GetMean() * a.GetMean());
            double cs2 = s.GetVariance() / (s.GetMean() * s.GetMean());
            double variabilityFactor = model == Model.MG1
                ? (1 + cs2) / 2
                : (ca2 + cs2) / 2;

            wq = variabilityFactor * (pWaitBaseline / mu) / (servers - offeredLoad);
            lq = lambda * wq;
            l = lq + offeredLoad;
            methodDescription = model == Model.MG1
                ? "M/G/c Allen–Cunneen approximation; Erlang C is used only as the M/M/c baseline."
                : "G/G/c Allen–Cunneen approximation; Erlang C is used only as the M/M/c baseline.";
        }

        double w = wq + s.GetMean();
        if (!double.IsFinite(rho) || !double.IsFinite(lq) || !double.IsFinite(l) || !double.IsFinite(wq) || !double.IsFinite(w))
            throw new ArgumentException("The calculated results are outside the supported numeric range.");

        return new Result
        {
            Rho = rho,
            Idle = 1 - rho,
            Lq = lq,
            L = l,
            WqMin = wq,
            WMin = w,
            PWait = pWait,
            P0 = p0,
            ActualModel = $"{modelName}/{servers}",
            MethodDescription = methodDescription
        };
    }

    private static double ErlangC(double offeredLoad, double rho, int servers)
    {
        double erlangB = 1;
        for (int n = 1; n <= servers; n++)
            erlangB = offeredLoad * erlangB / (n + offeredLoad * erlangB);

        return erlangB / (1 - rho + rho * erlangB);
    }

    private static double ErlangP0(double offeredLoad, double rho, int servers)
    {
        double scaledSum = 1;
        double scaledTerm = 1;
        double scaledEmptyState = 1;

        for (int n = 1; n < servers; n++)
        {
            double nextTerm = scaledTerm * offeredLoad / n;
            if (nextTerm > 1)
            {
                scaledSum = scaledSum / nextTerm + 1;
                scaledEmptyState /= nextTerm;
                scaledTerm = 1;
            }
            else
            {
                scaledSum += nextTerm;
                scaledTerm = nextTerm;
            }
        }

        double tailTerm = scaledTerm * (offeredLoad / servers) / (1 - rho);
        if (tailTerm > 1)
        {
            scaledSum = scaledSum / tailTerm + 1;
            scaledEmptyState /= tailTerm;
        }
        else
        {
            scaledSum += tailTerm;
        }

        return scaledEmptyState / scaledSum;
    }
}
