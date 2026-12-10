// using System.Globalization;

// namespace SimApp;

// public enum ServiceType { Exponential, Uniform, Typed }   // Typed = the user enters a service time for every customer
// public enum ArrivalKind { Between, Clock }                 // typed arrivals: time between arrivals, or arrival time on the clock

// // ---------------------------------------------------------------
// // Time units and rate / average conversion
// // ---------------------------------------------------------------
// public enum TimeUnit { Second, Minute, Hour, Day }
// public enum InputMode { Rate, Average }          // type a rate (e.g. 12 per hour) or an average time (e.g. 5 minutes)
// public enum UniformBy { MeanVariance, MinMax }   // uniform service: mean + variance, or minimum + maximum

// public static class Units
// {
//     public static double Seconds(TimeUnit u)
//     {
//         switch (u)
//         {
//             case TimeUnit.Second: return 1;
//             case TimeUnit.Minute: return 60;
//             case TimeUnit.Hour: return 3600;
//             default: return 86400;
//         }
//     }

//     public static string Singular(TimeUnit u) { return u.ToString().ToLowerInvariant(); }   // second, minute, hour, day
//     public static string Plural(TimeUnit u) { return Singular(u) + "s"; }                    // seconds, minutes, ...
//     public static string Short(TimeUnit u)                                                    // sec, min, hr, day
//     {
//         switch (u)
//         {
//             case TimeUnit.Second: return "sec";
//             case TimeUnit.Minute: return "min";
//             case TimeUnit.Hour: return "hr";
//             default: return "d";
//         }
//     }
//     public static string Per(TimeUnit u) { return "per " + Singular(u); }                    // per hour
//     public static string Squared(TimeUnit u) { return Plural(u) + "²"; }                     // minutes²

//     // average time (in seconds) from either a rate or an average
//     static double MeanSeconds(InputMode mode, double value, TimeUnit unit, string what)
//     {
//         if (!(value > 0))
//             throw new ArgumentException(what + " must be greater than 0.");
//         return mode == InputMode.Rate ? Seconds(unit) / value : value * Seconds(unit);
//     }

//     // mean time between arrivals, in clock units
//     public static double ArrivalMean(Settings s)
//     {
//         double c = Seconds(s.ClockUnit);
//         string what = s.ArrivalMode == InputMode.Rate ? "Arrival rate" : "Mean time between arrivals";
//         double mean = MeanSeconds(s.ArrivalMode, s.ArrivalValue, s.ArrivalUnit, what) / c;
//         if (mean > 200)
//             throw new ArgumentException("The mean time between arrivals is " + mean.ToString("0.##", CultureInfo.InvariantCulture)
//                 + " " + Plural(s.ClockUnit) + ", which is too many for the clock unit. Choose a larger clock unit.");
//         return mean;
//     }

//     // service time parameters, in clock units. Exponential uses mean; uniform uses min and max.
//     public static void ServiceParams(Settings s, out double mean, out double min, out double max)
//     {
//         double c = Seconds(s.ClockUnit);
//         mean = 0; min = 0; max = 0;

//         if (s.Service == ServiceType.Exponential)
//         {
//             string what = s.ServiceMode == InputMode.Rate ? "Service rate" : "Mean service time";
//             mean = MeanSeconds(s.ServiceMode, s.ServiceValue, s.ServiceUnit, what) / c;
//         }
//         else if (s.UniformBy == UniformBy.MinMax)
//         {
//             double k = Seconds(s.UniformUnit) / c;
//             min = s.ServiceMin * k;
//             max = s.ServiceMax * k;
//             mean = (min + max) / 2;
//         }
//         else
//         {
//             string what = s.UniformMode == InputMode.Rate ? "Service rate" : "Mean service time";
//             mean = MeanSeconds(s.UniformMode, s.UniformMean, s.UniformUnit, what) / c;
//             if (!(s.UniformVariance > 0))
//                 throw new ArgumentException("Variance must be greater than 0.");
//             double vk = Seconds(s.VarianceUnit) / c;
//             double half = Math.Sqrt(3 * s.UniformVariance * vk * vk);   // uniform: variance = (b - a)^2 / 12
//             min = mean - half;
//             max = mean + half;
//             if (min < 0)
//                 throw new ArgumentException("This variance is too large for this mean: the shortest service time would be below 0. Lower the variance or raise the mean.");
//         }
//     }


//     // ---------- times typed one per customer ----------
//     // How many arrival values the user must type
//     public static int ArrivalsNeeded(Settings s)
//     {
//         if (s.ArrivalKind == ArrivalKind.Clock) return s.Customers;
//         return s.FirstAtZero ? s.Customers - 1 : s.Customers;
//     }

//     // one typed value -> clock units (a rate becomes a time: unit / rate)
//     static double ToClock(double value, InputMode mode, TimeUnit unit, TimeUnit clock, string what, bool allowZero)
//     {
//         double sec;
//         if (mode == InputMode.Rate)
//         {
//             if (!(value > 0)) throw new ArgumentException(what + ": a rate must be greater than 0.");
//             sec = Seconds(unit) / value;
//         }
//         else
//         {
//             if (value < 0 || (!allowZero && value == 0))
//                 throw new ArgumentException(what + ": the time must be " + (allowZero ? "0 or more." : "greater than 0."));
//             sec = value * Seconds(unit);
//         }
//         return sec / Seconds(clock);
//     }

//     static int Whole(double v) { return (int)Math.Round(v, MidpointRounding.AwayFromZero); }

//     // typed arrivals -> time between arrivals for every customer (whole clock units)
//     public static List<int> ArrivalList(Settings s)
//     {
//         List<double> v = Simulator.ParseNumbers(s.ArrivalTimes);
//         int need = ArrivalsNeeded(s);
//         if (v.Count < need)
//             throw new ArgumentException("Please type " + need + " arrival values (you typed " + v.Count + ").");

//         bool clockKind = s.ArrivalKind == ArrivalKind.Clock;
//         InputMode mode = clockKind ? InputMode.Average : s.ArrivalMode;
//         List<int> t = new List<int>();
//         for (int i = 0; i < need; i++)
//             t.Add(Whole(ToClock(v[i], mode, s.ArrivalUnit, s.ClockUnit, "Arrival value " + (i + 1), true)));

//         List<int> gaps = new List<int>();
//         if (clockKind)
//         {
//             int prev = 0;
//             for (int i = 0; i < t.Count; i++)
//             {
//                 if (t[i] < prev)
//                     throw new ArgumentException("Arrival times must not go backwards (value " + (i + 1) + " is earlier than the one before it).");
//                 gaps.Add(t[i] - prev);
//                 prev = t[i];
//             }
//         }
//         else
//         {
//             if (s.FirstAtZero) gaps.Add(0);
//             gaps.AddRange(t);
//         }
//         return gaps;
//     }

//     // typed service values -> service time for every customer (whole clock units, at least 1)
//     public static List<int> ServiceList(Settings s)
//     {
//         List<double> v = Simulator.ParseNumbers(s.ServiceTimes);
//         if (v.Count < s.Customers)
//             throw new ArgumentException("Please type " + s.Customers + " service values (you typed " + v.Count + ").");

//         List<int> t = new List<int>();
//         for (int i = 0; i < s.Customers; i++)
//             t.Add(Math.Max(1, Whole(ToClock(v[i], s.ServiceMode, s.ServiceUnit, s.ClockUnit, "Service value " + (i + 1), false))));
//         return t;
//     }

//     // a copy of the settings where everything is in clock units (this is what the simulation uses)
//     public static Settings Resolve(Settings s)
//     {
//         Settings e = s.Clone();

//         if (s.ArrivalTyped) { e.TypedInterArrivals = ArrivalList(s); e.ArrivalMean = 1; }
//         else e.ArrivalMean = ArrivalMean(s);

//         if (s.Service == ServiceType.Typed) { e.TypedService = ServiceList(s); e.ServiceMean = 1; }
//         else
//         {
//             double mean, min, max;
//             ServiceParams(s, out mean, out min, out max);
//             if (s.Service == ServiceType.Exponential) e.ServiceMean = mean;
//             else { e.ServiceMin = min; e.ServiceMax = max; }
//         }
//         return e;
//     }
// }

// // ---------------------------------------------------------------
// // Everything the user can set on the screen
// // ---------------------------------------------------------------
// public class Settings
// {
//     public int Customers { get; set; } = 8;
//     public int Servers { get; set; } = 1;
//     public bool UsePriority { get; set; } = false;     // false = FIFO, true = priority queue
//     public bool Preemptive { get; set; } = true;       // priority only: may a better priority interrupt a running customer?
//     public bool GeneratePriorities { get; set; } = true; // priority only: draw a priority for each customer
//     public int PriorityMin { get; set; } = 1;          // inclusive, 1 = highest
//     public int PriorityMax { get; set; } = 3;          // inclusive
//     public string Priorities { get; set; } = "";       // one per customer, 1 = highest, e.g. "2 1 2 1 3 1"

//     public TimeUnit ClockUnit { get; set; } = TimeUnit.Minute;   // the simulation counts whole units of this

//     // Arrivals as typed by the user: a rate (per unit) or an average time (in units)
//     public InputMode ArrivalMode { get; set; } = InputMode.Average;
//     public double ArrivalValue { get; set; } = 2.65;
//     public TimeUnit ArrivalUnit { get; set; } = TimeUnit.Minute;
//     public bool ArrivalTyped { get; set; } = false;                // true = the user types a value for every customer
//     public ArrivalKind ArrivalKind { get; set; } = ArrivalKind.Between;
//     public string ArrivalTimes { get; set; } = "";                 // typed values, one per customer (in ArrivalUnit, as rate or average)
//     public string ServiceTimes { get; set; } = "";                 // typed values, one per customer (in ServiceUnit, as rate or average)
//     public List<int> TypedInterArrivals { get; set; } = new List<int>();   // filled in by Units.Resolve (clock units)
//     public List<int> TypedService { get; set; } = new List<int>();         // filled in by Units.Resolve (clock units)
//     public double ArrivalMean { get; set; } = 2.65;    // filled in by Units.Resolve: mean time between arrivals, in clock units
//     public bool FirstAtZero { get; set; } = true;      // first customer arrives at time 0

//     public ServiceType Service { get; set; } = ServiceType.Exponential;
//     // Exponential service as typed by the user
//     public InputMode ServiceMode { get; set; } = InputMode.Average;
//     public double ServiceValue { get; set; } = 7.45;
//     public TimeUnit ServiceUnit { get; set; } = TimeUnit.Minute;
//     public double ServiceMean { get; set; } = 7.45;    // filled in by Units.Resolve (clock units)

//     // Uniform service as typed by the user
//     public UniformBy UniformBy { get; set; } = UniformBy.MinMax;
//     public InputMode UniformMode { get; set; } = InputMode.Average;
//     public double UniformMean { get; set; } = 12.5;
//     public double UniformVariance { get; set; } = 4;
//     public TimeUnit VarianceUnit { get; set; } = TimeUnit.Minute;
//     public TimeUnit UniformUnit { get; set; } = TimeUnit.Minute;   // unit of the mean/rate, or of min and max
//     public double ServiceMin { get; set; } = 9;        // uniform a (typed, in UniformUnit; clock units after Resolve)
//     public double ServiceMax { get; set; } = 16;       // uniform b

//     public Settings Clone() { return (Settings)MemberwiseClone(); }

//     public bool ManualRandoms { get; set; } = false;   // false = generate them, true = user types them
//     public int Seed { get; set; } = 1;
//     public string ArrivalRandoms { get; set; } = "";
//     public string ServiceRandoms { get; set; } = "";
// }

// // ---------------------------------------------------------------
// // Result classes
// // ---------------------------------------------------------------
// public class Customer
// {
//     public int Id;
//     public int Priority = 1;
//     public double RandomArrival;   // random number used for the inter-arrival time (0 = none used)
//     public int InterArrival;       // minutes since the previous customer
//     public int Arrival;            // clock time of arrival
//     public double RandomService;   // random number used for the service time
//     public int Service;            // total service time needed
//     public int Start = -1;         // clock time service FIRST began
//     public int End;                // clock time service finished
//     public int Remaining;          // service still to do (used while simulating)
//     public int Turnaround;         // End - Arrival
//     public int Wait;               // Turnaround - Service
//     public int Response;           // Start - Arrival
// }

// // One block of the Gantt chart: a customer on a server from Start to End
// public class Segment
// {
//     public int Server;
//     public int CustomerId;
//     public int Priority;
//     public int Start;
//     public int End;
// }

// public class PriorityRow
// {
//     public int Priority;
//     public int Count;
//     public double AvgTurnaround;
//     public double AvgWait;
//     public double AvgResponse;
//     public double AvgService;
// }

// public class Report
// {
//     public int TotalTime;
//     public double AvgInterArrival;
//     public double AvgService;
//     public double AvgTurnaround;
//     public double AvgWait;
//     public double AvgResponse;
//     public double ProbWait;            // share of customers who had to wait
//     public double AvgQueueLength;      // total waiting minutes / total time
//     public int MaxQueueLength;         // most customers waiting at the same minute
//     public double Utilization;         // busy time / (servers x total time)
//     public double[] ServerUtilization = new double[0];
//     public List<PriorityRow> ByPriority = new List<PriorityRow>();
// }

// public class SimResult
// {
//     public int Servers;
//     public bool UsePriority;
//     public TimeUnit ClockUnit = TimeUnit.Minute;
//     public List<Customer> Customers = new List<Customer>();
//     public List<Segment> Segments = new List<Segment>();
//     public List<double> CumTable = new List<double>();   // Poisson cumulative probabilities
//     public List<int> QueueLengths = new List<int>();     // customers waiting at each minute (index = clock time)
//     public Report Report = new Report();
// }

// // ---------------------------------------------------------------
// // The simulator
// // ---------------------------------------------------------------
// public static class Simulator
// {
//     public static SimResult Run(Settings s)
//     {
//         s = Units.Resolve(s);     // typed rate/average + units -> clock units
//         CheckSettings(s);

//         Random rng = new Random(s.Seed);
//         List<double> cum = s.ArrivalTyped ? new List<double>() : PoissonTable(s.ArrivalMean);

//         // 1. Create the customers (random numbers -> arrival and service times)
//         List<Customer> customers = MakeCustomers(s, cum, rng);

//         // 2. Run the clock (queue rules, servers, preemption)
//         List<Segment> segments = new List<Segment>();
//         List<int> queueLengths = new List<int>();
//         RunClock(s, customers, segments, queueLengths);

//         // 3. Turnaround, wait and response for each customer
//         foreach (Customer c in customers)
//         {
//             c.Turnaround = c.End - c.Arrival;
//             c.Wait = c.Turnaround - c.Service;
//             c.Response = c.Start - c.Arrival;
//         }

//         SimResult result = new SimResult();
//         result.Servers = s.Servers;
//         result.UsePriority = s.UsePriority;
//         result.ClockUnit = s.ClockUnit;
//         result.Customers = customers;
//         result.Segments = segments;
//         result.CumTable = cum;
//         result.QueueLengths = queueLengths;
//         result.Report = MakeReport(s, customers, segments);
//         result.Report.MaxQueueLength = queueLengths.Count > 0 ? queueLengths.Max() : 0;
//         return result;
//     }

//     // ---------- checks ----------
//     static void CheckSettings(Settings s)
//     {
//         if (s.Customers < 1 || s.Customers > 1000)
//             throw new ArgumentException("Customers must be between 1 and 1000.");
//         if (s.Servers < 1 || s.Servers > 10)
//             throw new ArgumentException("Servers must be between 1 and 10.");
//         if (s.ArrivalMean <= 0)
//             throw new ArgumentException("Arrival mean must be greater than 0.");
//         if (s.Service == ServiceType.Exponential && s.ServiceMean <= 0)
//             throw new ArgumentException("Service mean must be greater than 0.");
//         if (s.Service == ServiceType.Uniform && (s.ServiceMin < 0 || s.ServiceMax <= s.ServiceMin))
//             throw new ArgumentException("For uniform service, max must be greater than min (and min at least 0).");
//         if (s.UsePriority && s.GeneratePriorities)
//         {
//             if (s.PriorityMin < 1)
//                 throw new ArgumentException("Priority range must start at 1 or higher (1 = highest).");
//             if (s.PriorityMax < s.PriorityMin)
//                 throw new ArgumentException("Priority range maximum must be at least the minimum.");
//         }
//     }

//     // ---------- random numbers ----------
//     // Either generated (0.0001 ... 0.9999) or typed by the user
//     static List<double> GetRandoms(bool manual, string text, int count, Random rng, string name)
//     {
//         List<double> list = new List<double>();

//         if (manual)
//         {
//             List<double> typed = ParseNumbers(text);
//             if (typed.Count < count)
//                 throw new ArgumentException("Please enter " + count + " " + name + " random numbers (you entered " + typed.Count + ").");

//             for (int i = 0; i < count; i++)
//             {
//                 if (typed[i] <= 0 || typed[i] > 1)
//                     throw new ArgumentException("Random numbers must be above 0 and at most 1.");
//                 list.Add(typed[i]);
//             }
//         }
//         else
//         {
//             for (int i = 0; i < count; i++)
//                 list.Add(rng.Next(1, 10000) / 10000.0);
//         }
//         return list;
//     }

//     public static List<double> ParseNumbers(string text)
//     {
//         List<double> list = new List<double>();
//         string[] parts = text.Split(new char[] { ' ', ',', ';', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries);
//         foreach (string p in parts)
//         {
//             double value;
//             if (!double.TryParse(p, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
//                 throw new ArgumentException("'" + p + "' is not a number.");
//             list.Add(value);
//         }
//         return list;
//     }

//     // ---------- Poisson inter-arrival times ----------
//     // Cumulative probabilities for 0, 1, 2, ... (rounded to 4 decimals, like the class tables)
//     static List<double> PoissonTable(double mean)
//     {
//         List<double> cum = new List<double>();
//         double p = Math.Exp(-mean);   // P(0)
//         double total = 0;

//         for (int x = 0; x < 500; x++)
//         {
//             if (x > 0) p = p * mean / x;    // P(x) = P(x-1) * mean / x
//             total += p;
//             cum.Add(Math.Round(total, 4));
//             if (cum[x] >= 1.0) break;
//         }
//         return cum;
//     }

//     // Look up the random number in the table: first x whose cumulative probability covers it
//     static int PoissonValue(List<double> cum, double r)
//     {
//         int x = 0;
//         while (x < cum.Count - 1 && r > cum[x])
//             x++;
//         return x;
//     }

//     // ---------- service time ----------
//     static int ServiceTime(Settings s, double r)
//     {
//         double t;
//         if (s.Service == ServiceType.Exponential)
//             t = -s.ServiceMean * Math.Log(r);               // -mean * ln(R)
//         else
//             t = s.ServiceMin + (s.ServiceMax - s.ServiceMin) * r;   // a + (b - a) * R

//         int minutes = (int)Math.Round(t, MidpointRounding.AwayFromZero);
//         if (minutes < 1) minutes = 1;                       // a customer needs at least 1 minute
//         return minutes;
//     }

//     // ---------- generated priorities ----------
//     // One priority per customer, drawn from the seed. The screen calls this to show the list,
//     // and the simulation calls it to use the list, so both always agree.
//     // The draw order matches the run: the arrival and service random numbers come first
//     // (when they are generated), then the priorities.
//     public static List<int> GeneratePriorities(Settings s)
//     {
//         if (s.Customers < 1 || s.Customers > 1000)
//             throw new ArgumentException("Customers must be between 1 and 1000.");
//         if (s.PriorityMin < 1)
//             throw new ArgumentException("Priority range must start at 1 or higher (1 = highest).");
//         if (s.PriorityMax < s.PriorityMin)
//             throw new ArgumentException("Priority range maximum must be at least the minimum.");

//         Random rng = new Random(s.Seed);
//         if (!s.ManualRandoms)
//         {
//             int skip = 0;   // random numbers the run draws before the priorities
//             if (!s.ArrivalTyped) skip += s.FirstAtZero ? s.Customers - 1 : s.Customers;
//             if (s.Service != ServiceType.Typed) skip += s.Customers;
//             for (int i = 0; i < skip; i++)
//                 rng.Next(1, 10000);
//         }

//         List<int> list = new List<int>();
//         for (int i = 0; i < s.Customers; i++)
//             list.Add(rng.Next(s.PriorityMin, s.PriorityMax + 1));
//         return list;
//     }

//     // ---------- build the customer list ----------
//     static List<Customer> MakeCustomers(Settings s, List<double> cum, Random rng)
//     {
//         int n = s.Customers;

//         bool serviceTyped = s.Service == ServiceType.Typed;
//         int arrivalsNeeded = s.FirstAtZero ? n - 1 : n;
//         // typed times need no random numbers
//         List<double> arrivalRandoms = s.ArrivalTyped ? new List<double>() : GetRandoms(s.ManualRandoms, s.ArrivalRandoms, arrivalsNeeded, rng, "arrival");
//         List<double> serviceRandoms = serviceTyped ? new List<double>(new double[n]) : GetRandoms(s.ManualRandoms, s.ServiceRandoms, n, rng, "service");

//         // priorities (only used by the priority queue). Drawn after the arrival and
//         // service numbers so the same seed still produces the same times.
//         List<int> priorities = new List<int>();
//         if (s.UsePriority)
//         {
//             if (s.GeneratePriorities)
//             {
//                 priorities = GeneratePriorities(s);   // same list the screen shows
//             }
//             else
//             {
//                 foreach (double p in ParseNumbers(s.Priorities))
//                 {
//                     if (p < 1 || p != Math.Floor(p))
//                         throw new ArgumentException("Priorities must be whole numbers, 1 or higher (1 = highest).");
//                     priorities.Add((int)p);
//                 }
//                 if (priorities.Count < n)
//                     throw new ArgumentException("Please enter one priority for each customer (you entered " + priorities.Count + ").");
//             }
//         }

//         List<Customer> customers = new List<Customer>();
//         int clock = 0;
//         int next = 0;   // which arrival random number is next

//         for (int i = 0; i < n; i++)
//         {
//             Customer c = new Customer();
//             c.Id = i + 1;

//             if (s.ArrivalTyped)
//             {
//                 c.InterArrival = s.TypedInterArrivals[i];
//             }
//             else if (i == 0 && s.FirstAtZero)
//             {
//                 c.InterArrival = 0;
//             }
//             else
//             {
//                 c.RandomArrival = arrivalRandoms[next];
//                 next++;
//                 c.InterArrival = PoissonValue(cum, c.RandomArrival);
//             }
//             clock += c.InterArrival;
//             c.Arrival = clock;

//             c.RandomService = serviceRandoms[i];
//             c.Service = serviceTyped ? s.TypedService[i] : ServiceTime(s, c.RandomService);
//             c.Remaining = c.Service;

//             if (s.UsePriority) c.Priority = priorities[i];
//             customers.Add(c);
//         }
//         return customers;
//     }

//     // ---------- the clock: one minute at a time ----------
//     static void RunClock(Settings s, List<Customer> customers, List<Segment> segments, List<int> queueLengths)
//     {
//         Customer?[] onServer = new Customer?[s.Servers];   // who is on each server (null = idle)
//         List<Customer> waiting = new List<Customer>();
//         int finished = 0;
//         int t = 0;

//         while (finished < customers.Count)
//         {
//             // 1. customers arriving now join the waiting line
//             foreach (Customer c in customers)
//                 if (c.Arrival == t) waiting.Add(c);

//             // 2. every idle server takes the best waiting customer
//             for (int k = 0; k < s.Servers; k++)
//             {
//                 if (onServer[k] == null && waiting.Count > 0)
//                 {
//                     Customer best = PickBest(waiting, s.UsePriority);
//                     waiting.Remove(best);
//                     onServer[k] = best;
//                 }
//             }

//             // 3. preemption: a waiting customer with a strictly better priority
//             //    replaces the worst customer being served (that one goes back to waiting)
//             if (s.UsePriority && s.Preemptive)
//             {
//                 while (waiting.Count > 0)
//                 {
//                     Customer best = PickBest(waiting, true);
//                     int worst = WorstServer(onServer);

//                     if (onServer[worst]!.Priority <= best.Priority) break;

//                     waiting.Add(onServer[worst]!);
//                     waiting.Remove(best);
//                     onServer[worst] = best;
//                 }
//             }

//             // people still waiting during this minute (for the queue length graph)
//             queueLengths.Add(waiting.Count);

//             // 4. every busy server works for one minute
//             for (int k = 0; k < s.Servers; k++)
//             {
//                 Customer? c = onServer[k];
//                 if (c == null) continue;

//                 if (c.Start < 0) c.Start = t;          // first time on a server
//                 AddSegment(segments, k + 1, c, t);
//                 c.Remaining--;

//                 if (c.Remaining == 0)
//                 {
//                     c.End = t + 1;
//                     onServer[k] = null;
//                     finished++;
//                 }
//             }
//             t++;
//         }
//     }

//     // Is customer a better than customer b? (priority first if used, then earlier arrival)
//     static bool IsBetter(Customer a, Customer b, bool usePriority)
//     {
//         if (usePriority && a.Priority != b.Priority) return a.Priority < b.Priority;
//         if (a.Arrival != b.Arrival) return a.Arrival < b.Arrival;
//         return a.Id < b.Id;
//     }

//     static Customer PickBest(List<Customer> list, bool usePriority)
//     {
//         Customer best = list[0];
//         foreach (Customer c in list)
//             if (IsBetter(c, best, usePriority)) best = c;
//         return best;
//     }

//     // The server currently serving the least important customer
//     static int WorstServer(Customer?[] onServer)
//     {
//         int worst = 0;
//         for (int k = 1; k < onServer.Length; k++)
//             if (IsBetter(onServer[worst]!, onServer[k]!, true)) worst = k;
//         return worst;
//     }

//     // Add one minute to the Gantt chart (extend the last block if it is the same customer)
//     static void AddSegment(List<Segment> segments, int server, Customer c, int t)
//     {
//         for (int i = segments.Count - 1; i >= 0; i--)
//         {
//             if (segments[i].Server == server)
//             {
//                 if (segments[i].CustomerId == c.Id && segments[i].End == t)
//                 {
//                     segments[i].End = t + 1;
//                     return;
//                 }
//                 break;
//             }
//         }

//         Segment g = new Segment();
//         g.Server = server;
//         g.CustomerId = c.Id;
//         g.Priority = c.Priority;
//         g.Start = t;
//         g.End = t + 1;
//         segments.Add(g);
//     }

//     // ---------- performance measures ----------
//     static Report MakeReport(Settings s, List<Customer> customers, List<Segment> segments)
//     {
//         Report r = new Report();
//         int n = customers.Count;

//         double interSum = 0, serviceSum = 0, turnSum = 0, waitSum = 0, respSum = 0;
//         int waited = 0, totalTime = 0;

//         foreach (Customer c in customers)
//         {
//             interSum += c.InterArrival;
//             serviceSum += c.Service;
//             turnSum += c.Turnaround;
//             waitSum += c.Wait;
//             respSum += c.Response;
//             if (c.Wait > 0) waited++;
//             if (c.End > totalTime) totalTime = c.End;
//         }

//         r.TotalTime = totalTime;
//         r.AvgInterArrival = interSum / n;
//         r.AvgService = serviceSum / n;
//         r.AvgTurnaround = turnSum / n;
//         r.AvgWait = waitSum / n;
//         r.AvgResponse = respSum / n;
//         r.ProbWait = (double)waited / n;
//         r.AvgQueueLength = waitSum / totalTime;
//         r.Utilization = serviceSum / (s.Servers * totalTime);

//         r.ServerUtilization = new double[s.Servers];
//         foreach (Segment g in segments)
//             r.ServerUtilization[g.Server - 1] += g.End - g.Start;
//         for (int k = 0; k < s.Servers; k++)
//             r.ServerUtilization[k] /= totalTime;

//         // priority-wise averages
//         if (s.UsePriority)
//         {
//             List<int> levels = new List<int>();
//             foreach (Customer c in customers)
//                 if (!levels.Contains(c.Priority)) levels.Add(c.Priority);
//             levels.Sort();

//             foreach (int level in levels)
//             {
//                 PriorityRow row = new PriorityRow();
//                 row.Priority = level;

//                 foreach (Customer c in customers)
//                 {
//                     if (c.Priority != level) continue;
//                     row.Count++;
//                     row.AvgTurnaround += c.Turnaround;   // sums for now, divided below
//                     row.AvgWait += c.Wait;
//                     row.AvgResponse += c.Response;
//                     row.AvgService += c.Service;
//                 }
//                 row.AvgTurnaround /= row.Count;
//                 row.AvgWait /= row.Count;
//                 row.AvgResponse /= row.Count;
//                 row.AvgService /= row.Count;
//                 r.ByPriority.Add(row);
//             }
//         }
//         return r;
//     }
// }
using System.Globalization;

namespace SimApp;

public enum ServiceType { Exponential, Uniform }

// ---------------------------------------------------------------
// Time units and rate / average conversion
// ---------------------------------------------------------------
public enum TimeUnit { Second, Minute, Hour, Day }
public enum InputMode { Rate, Average }          // type a rate (e.g. 12 per hour) or an average time (e.g. 5 minutes)
public enum UniformBy { MeanVariance, MinMax }   // uniform service: mean + variance, or minimum + maximum

public static class Units
{
    public static double Seconds(TimeUnit u)
    {
        switch (u)
        {
            case TimeUnit.Second: return 1;
            case TimeUnit.Minute: return 60;
            case TimeUnit.Hour: return 3600;
            default: return 86400;
        }
    }

    public static string Singular(TimeUnit u) { return u.ToString().ToLowerInvariant(); }   // second, minute, hour, day
    public static string Plural(TimeUnit u) { return Singular(u) + "s"; }                    // seconds, minutes, ...
    public static string Short(TimeUnit u)                                                    // sec, min, hr, day
    {
        switch (u)
        {
            case TimeUnit.Second: return "sec";
            case TimeUnit.Minute: return "min";
            case TimeUnit.Hour: return "hr";
            default: return "d";
        }
    }
    public static string Per(TimeUnit u) { return "per " + Singular(u); }                    // per hour
    public static string Squared(TimeUnit u) { return Plural(u) + "²"; }                     // minutes²

    // average time (in seconds) from either a rate or an average
    static double MeanSeconds(InputMode mode, double value, TimeUnit unit, string what)
    {
        if (!(value > 0))
            throw new ArgumentException(what + " must be greater than 0.");
        return mode == InputMode.Rate ? Seconds(unit) / value : value * Seconds(unit);
    }

    // mean time between arrivals, in clock units
    public static double ArrivalMean(Settings s)
    {
        double c = Seconds(s.ClockUnit);
        string what = s.ArrivalMode == InputMode.Rate ? "Arrival rate" : "Mean time between arrivals";
        double mean = MeanSeconds(s.ArrivalMode, s.ArrivalValue, s.ArrivalUnit, what) / c;
        if (mean > 200)
            throw new ArgumentException("The mean time between arrivals is " + mean.ToString("0.##", CultureInfo.InvariantCulture)
                + " " + Plural(s.ClockUnit) + ", which is too many for the clock unit. Choose a larger clock unit.");
        return mean;
    }

    // service time parameters, in clock units. Exponential uses mean; uniform uses min and max.
    public static void ServiceParams(Settings s, out double mean, out double min, out double max)
    {
        double c = Seconds(s.ClockUnit);
        mean = 0; min = 0; max = 0;

        if (s.Service == ServiceType.Exponential)
        {
            string what = s.ServiceMode == InputMode.Rate ? "Service rate" : "Mean service time";
            mean = MeanSeconds(s.ServiceMode, s.ServiceValue, s.ServiceUnit, what) / c;
        }
        else if (s.UniformBy == UniformBy.MinMax)
        {
            double k = Seconds(s.UniformUnit) / c;
            min = s.ServiceMin * k;
            max = s.ServiceMax * k;
            mean = (min + max) / 2;
        }
        else
        {
            string what = s.UniformMode == InputMode.Rate ? "Service rate" : "Mean service time";
            mean = MeanSeconds(s.UniformMode, s.UniformMean, s.UniformUnit, what) / c;
            if (!(s.UniformVariance > 0))
                throw new ArgumentException("Variance must be greater than 0.");
            double vk = Seconds(s.VarianceUnit) / c;
            double half = Math.Sqrt(3 * s.UniformVariance * vk * vk);   // uniform: variance = (b - a)^2 / 12
            min = mean - half;
            max = mean + half;
            if (min < 0)
                throw new ArgumentException("This variance is too large for this mean: the shortest service time would be below 0. Lower the variance or raise the mean.");
        }
    }


    // a copy of the settings where everything is in clock units (this is what the simulation uses)
    public static Settings Resolve(Settings s)
    {
        Settings e = s.Clone();
        e.ArrivalMean = ArrivalMean(s);

        double mean, min, max;
        ServiceParams(s, out mean, out min, out max);
        if (s.Service == ServiceType.Exponential) e.ServiceMean = mean;
        else { e.ServiceMin = min; e.ServiceMax = max; }
        return e;
    }
}

// ---------------------------------------------------------------
// Everything the user can set on the screen
// ---------------------------------------------------------------
public class Settings
{
    // Poisson arrivals generate one customer per arrival-table row.
    public int Servers { get; set; } = 1;
    public bool UsePriority { get; set; } = false;     // false = FIFO, true = priority queue
    public bool Preemptive { get; set; } = true;       // priority only: may a better priority interrupt a running customer?
    public int PriorityMin { get; set; } = 1;          // inclusive, 1 = highest
    public int PriorityMax { get; set; } = 3;          // inclusive

    public TimeUnit ClockUnit { get; set; } = TimeUnit.Minute;   // the simulation counts whole units of this

    // Arrival rate or mean time between arrivals
    public InputMode ArrivalMode { get; set; } = InputMode.Average;
    public double ArrivalValue { get; set; } = 2.65;
    public TimeUnit ArrivalUnit { get; set; } = TimeUnit.Minute;
    public double ArrivalMean { get; set; } = 2.65;    // filled in by Units.Resolve: mean time between arrivals, in clock units
    public bool FirstAtZero { get; set; } = true;      // first customer arrives at time 0

    public ServiceType Service { get; set; } = ServiceType.Exponential;
    // Exponential service rate or mean time
    public InputMode ServiceMode { get; set; } = InputMode.Average;
    public double ServiceValue { get; set; } = 7.45;
    public TimeUnit ServiceUnit { get; set; } = TimeUnit.Minute;
    public double ServiceMean { get; set; } = 7.45;    // filled in by Units.Resolve (clock units)

    // Uniform service parameters
    public UniformBy UniformBy { get; set; } = UniformBy.MinMax;
    public InputMode UniformMode { get; set; } = InputMode.Average;
    public double UniformMean { get; set; } = 12.5;
    public double UniformVariance { get; set; } = 4;
    public TimeUnit VarianceUnit { get; set; } = TimeUnit.Minute;
    public TimeUnit UniformUnit { get; set; } = TimeUnit.Minute;   // unit of the mean/rate, or of min and max
    public double ServiceMin { get; set; } = 9;        // uniform a (typed, in UniformUnit; clock units after Resolve)
    public double ServiceMax { get; set; } = 16;       // uniform b

    public Settings Clone() { return (Settings)MemberwiseClone(); }
}

// ---------------------------------------------------------------
// Result classes
// ---------------------------------------------------------------
public class Customer
{
    public int Id;
    public int Priority = 1;
    public double RandomArrival;   // random number used for the inter-arrival time (0 = none used)
    public int InterArrival;       // minutes since the previous customer
    public int Arrival;            // clock time of arrival
    public double RandomService;   // random number used for the service time
    public int Service;            // total service time needed
    public int Start = -1;         // clock time service FIRST began
    public int End;                // clock time service finished
    public int Remaining;          // service still to do (used while simulating)
    public int Turnaround;         // End - Arrival
    public int Wait;               // Turnaround - Service
    public int Response;           // Start - Arrival
}

// One block of the Gantt chart: a customer on a server from Start to End
public class Segment
{
    public int Server;
    public int CustomerId;
    public int Priority;
    public int Start;
    public int End;
}

public class PriorityRow
{
    public int Priority;
    public int Count;
    public double AvgTurnaround;
    public double AvgWait;
    public double AvgResponse;
    public double AvgService;
}

public class Report
{
    public int TotalTime;
    public double AvgInterArrival;
    public double AvgService;
    public double AvgTurnaround;
    public double AvgWait;
    public double AvgResponse;
    public double ProbWait;            // share of customers who had to wait
    public double AvgQueueLength;      // area under the queue-length curve / total time
    public int MaxQueueLength;         // most customers waiting at the same time
    public double Utilization;         // busy time / (servers x total time)
    public double[] ServerUtilization = new double[0];
    public List<PriorityRow> ByPriority = new List<PriorityRow>();
}

public class SimResult
{
    public int Servers;
    public bool UsePriority;
    public TimeUnit ClockUnit = TimeUnit.Minute;
    public List<Customer> Customers = new List<Customer>();
    public List<Segment> Segments = new List<Segment>();
    public List<double> CumTable = new List<double>();   // Poisson cumulative probabilities
    public List<int> QueueLengths = new List<int>();     // customers waiting at each minute (index = clock time), first Simulator.MaxGraphMinutes only
    public Report Report = new Report();
    public int CustomerCount { get { return Customers.Count; } }
    public string StopReason = "";                       // why no more customers were generated
}

// ---------------------------------------------------------------
// Events (the simulation jumps from one event to the next)
// ---------------------------------------------------------------
// Departure is listed first so that, at the same time, a customer who finishes
// is removed before a new arrival is handled.
public enum EventType { Departure, Arrival }

public class Event
{
    public int Time;
    public EventType Type;
    public Customer Customer;
    public int Server;          // departures: which server (0-based)
    public bool Cancelled;      // the customer was preempted, so this departure never happens

    public Event(int time, EventType type, Customer customer, int server = -1)
    {
        Time = time;
        Type = type;
        Customer = customer;
        Server = server;
    }
}

// ---------------------------------------------------------------
// Creates customers one at a time, only when the simulation asks for the next one.
// Arrivals, service times and priorities each use their own random stream.
// Poisson arrivals generate one customer per table row; a first-at-zero customer
// still counts even though it does not need an arrival random number.
// ---------------------------------------------------------------
class CustomerSource
{
    readonly Settings s;
    readonly List<double> cum;
    readonly int poissonCustomerCount;
    readonly Random arrivalRng;
    readonly Random serviceRng;
    readonly Random priorityRng;

    int made;            // customers created so far
    int clock;           // arrival time of the last customer

    public string StopReason = "";

    public CustomerSource(Settings s, List<double> cum, int seed)
    {
        this.s = s;
        this.cum = cum;
        poissonCustomerCount = cum.Count;

        // three separate streams: changing one part never changes the others
        arrivalRng = new Random(seed);
        serviceRng = new Random(unchecked(seed + 1));
        priorityRng = new Random(unchecked(seed + 2));
    }

    // 0.0001 ... 1.0000 (1.0000 is allowed, it is the number that lands in the last table row)
    static double Draw(Random rng)
    {
        return rng.Next(1, 10001) / 10000.0;
    }

    Customer? Stop(string reason)
    {
        if (StopReason == "") StopReason = reason;
        return null;
    }

    public Customer? Next()
    {
        if (made >= poissonCustomerCount)
            return Stop("All Poisson table rows were used.");

        // 1. time since the previous customer
        int gap;
        double ra = 0;
        if (made == 0 && s.FirstAtZero)
        {
            gap = 0;   // first customer arrives at time 0 and needs no random number
        }
        else
        {
            ra = Draw(arrivalRng);
            gap = Simulator.PoissonValue(cum, ra);
        }

        // 2. service time
        double rs = Draw(serviceRng);
        int service = Simulator.ServiceTime(s, rs);

        // 3. priority (priority queue only)
        int priority = 1;
        if (s.UsePriority)
            priority = priorityRng.Next(s.PriorityMin, s.PriorityMax + 1);

        clock += gap;
        Customer c = new Customer();
        c.Id = made + 1;
        c.Priority = priority;
        c.RandomArrival = ra;
        c.InterArrival = gap;
        c.Arrival = clock;
        c.RandomService = rs;
        c.Service = service;
        c.Remaining = service;
        made++;
        return c;
    }
}

// ---------------------------------------------------------------
// The simulator
// ---------------------------------------------------------------
public static class Simulator
{
    // The per-minute queue length list (for the graph) keeps only this many minutes.
    public const int MaxGraphMinutes = 100000;

    public static SimResult Run(Settings s)
    {
        s = Units.Resolve(s);     // typed rate/average + units -> clock units
        CheckSettings(s);

        List<double> cum = PoissonTable(s.ArrivalMean);
        if (cum.Count < 2)
            throw new ArgumentException("The mean time between arrivals is too small for this clock unit (the arrival table has only one row). Choose a smaller clock unit.");

        // 1 + 2. Customers are created one by one while the event loop runs
        CustomerSource source = new CustomerSource(s, cum, Random.Shared.Next());
        Engine engine = new Engine(s, source);
        engine.Run();

        List<Customer> customers = engine.Customers;
        if (customers.Count == 0)
            throw new ArgumentException("No customers were generated. " + source.StopReason);

        // 3. Turnaround, wait and response for each customer
        foreach (Customer c in customers)
        {
            c.Turnaround = c.End - c.Arrival;
            c.Wait = c.Turnaround - c.Service;
            c.Response = c.Start - c.Arrival;
        }

        SimResult result = new SimResult();
        result.Servers = s.Servers;
        result.UsePriority = s.UsePriority;
        result.ClockUnit = s.ClockUnit;
        result.Customers = customers;
        result.Segments = engine.Segments;
        result.CumTable = cum;
        result.QueueLengths = engine.QueueLengths;
        result.StopReason = source.StopReason;
        result.Report = MakeReport(s, customers, engine.Segments, engine.QueueArea, engine.BusyArea);
        result.Report.MaxQueueLength = engine.MaxQueue;
        return result;
    }

    // ---------- checks ----------
    static void CheckSettings(Settings s)
    {
        if (s.Servers < 1 || s.Servers > 10)
            throw new ArgumentException("Servers must be between 1 and 10.");
        if (s.ArrivalMean <= 0)
            throw new ArgumentException("Arrival mean must be greater than 0.");
        if (s.Service == ServiceType.Exponential && s.ServiceMean <= 0)
            throw new ArgumentException("Service mean must be greater than 0.");
        if (s.Service == ServiceType.Uniform && (s.ServiceMin < 0 || s.ServiceMax <= s.ServiceMin))
            throw new ArgumentException("For uniform service, max must be greater than min (and min at least 0).");
        if (s.UsePriority)
        {
            if (s.PriorityMin < 1)
                throw new ArgumentException("Priority range must start at 1 or higher (1 = highest).");
            if (s.PriorityMax < s.PriorityMin)
                throw new ArgumentException("Priority range maximum must be at least the minimum.");
        }
    }

    public static List<double> ParseNumbers(string text)
    {
        List<double> list = new List<double>();
        string[] parts = text.Split(new char[] { ' ', ',', ';', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        foreach (string p in parts)
        {
            double value;
            if (!double.TryParse(p, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                throw new ArgumentException("'" + p + "' is not a number.");
            list.Add(value);
        }
        return list;
    }

    // ---------- Poisson inter-arrival times ----------
    // Cumulative probabilities for 0, 1, 2, ... (rounded to 4 decimals, like the class tables).
    // The table ends at the first row where the cumulative probability reaches 1.0000.
    public static List<double> PoissonTable(double mean)
    {
        List<double> cum = new List<double>();
        double p = Math.Exp(-mean);   // P(0)
        double total = 0;

        for (int x = 0; x < 500; x++)
        {
            if (x > 0) p = p * mean / x;    // P(x) = P(x-1) * mean / x
            total += p;
            cum.Add(Math.Round(total, 4));
            if (cum[x] >= 1.0) break;
        }
        return cum;
    }

    // Look up the random number in the table: first x whose cumulative probability covers it
    internal static int PoissonValue(List<double> cum, double r)
    {
        int x = 0;
        while (x < cum.Count - 1 && r > cum[x])
            x++;
        return x;
    }

    // ---------- service time ----------
    internal static int ServiceTime(Settings s, double r)
    {
        double t;
        if (s.Service == ServiceType.Exponential)
            t = -s.ServiceMean * Math.Log(r);               // -mean * ln(R)
        else
            t = s.ServiceMin + (s.ServiceMax - s.ServiceMin) * r;   // a + (b - a) * R

        int minutes = (int)Math.Round(t, MidpointRounding.AwayFromZero);
        if (minutes < 1) minutes = 1;                       // a customer needs at least 1 minute
        return minutes;
    }

    // ---------- generated priorities ----------
    public static List<int> GeneratePriorities(Settings s, int count)
    {
        if (count < 0)
            throw new ArgumentException("Count cannot be negative.");
        if (s.PriorityMin < 1)
            throw new ArgumentException("Priority range must start at 1 or higher (1 = highest).");
        if (s.PriorityMax < s.PriorityMin)
            throw new ArgumentException("Priority range maximum must be at least the minimum.");

        Random rng = new Random(Random.Shared.Next());
        List<int> list = new List<int>();
        for (int i = 0; i < count; i++)
            list.Add(rng.Next(s.PriorityMin, s.PriorityMax + 1));
        return list;
    }

    // ---------------------------------------------------------------
    // The event loop: jump from event to event (no minute-by-minute ticking)
    // ---------------------------------------------------------------
    class Engine
    {
        readonly Settings s;
        readonly CustomerSource source;

        // the calendar of future events, earliest first (time, then departure before arrival, then creation order)
        readonly PriorityQueue<Event, (int, int, long)> events = new PriorityQueue<Event, (int, int, long)>();
        long seq;

        readonly Customer?[] onServer;     // who is on each server (null = idle)
        readonly int[] stintStart;         // when the current customer started this stretch on the server
        readonly Event?[] departure;       // the departure event of the current customer
        readonly List<Customer> waiting = new List<Customer>();

        int lastTime;                      // time of the previous event step

        public List<Customer> Customers = new List<Customer>();
        public List<Segment> Segments = new List<Segment>();
        public List<int> QueueLengths = new List<int>();
        public double QueueArea;           // sum of (waiting customers x time)
        public double BusyArea;            // sum of (busy servers x time)
        public int MaxQueue;

        public Engine(Settings s, CustomerSource source)
        {
            this.s = s;
            this.source = source;
            onServer = new Customer?[s.Servers];
            stintStart = new int[s.Servers];
            departure = new Event?[s.Servers];
        }

        public void Run()
        {
            ScheduleNextArrival();

            while (true)
            {
                while (events.Count > 0 && events.Peek().Cancelled) events.Dequeue();
                if (events.Count == 0) break;

                int now = events.Peek().Time;
                Advance(now);

                // everything that happens at this time (departures first, then arrivals)
                while (events.Count > 0 && events.Peek().Time == now)
                {
                    Event e = events.Dequeue();
                    if (e.Cancelled) continue;
                    if (e.Type == EventType.Departure) Depart(e, now);
                    else Arrive(e);
                }

                // idle servers take waiting customers, then preemption
                Dispatch(now);

                if (waiting.Count > MaxQueue) MaxQueue = waiting.Count;
            }
        }

        // move the clock to 'now' and add up the time-weighted statistics
        void Advance(int now)
        {
            if (now <= lastTime) return;

            int dt = now - lastTime;
            QueueArea += (double)waiting.Count * dt;
            BusyArea += (double)BusyCount() * dt;

            for (int m = lastTime; m < now && QueueLengths.Count < MaxGraphMinutes; m++)
                QueueLengths.Add(waiting.Count);

            lastTime = now;
        }

        int BusyCount()
        {
            int n = 0;
            for (int k = 0; k < onServer.Length; k++)
                if (onServer[k] != null) n++;
            return n;
        }

        // create the next customer (if any) and put its arrival on the calendar
        void ScheduleNextArrival()
        {
            Customer? c = source.Next();
            if (c == null) return;
            Customers.Add(c);
            events.Enqueue(new Event(c.Arrival, EventType.Arrival, c), (c.Arrival, (int)EventType.Arrival, seq++));
        }

        void Arrive(Event e)
        {
            waiting.Add(e.Customer);
            ScheduleNextArrival();
        }

        void Depart(Event e, int now)
        {
            int k = e.Server;
            Customer c = e.Customer;

            AddSegment(k, c, now);
            c.Remaining = 0;
            c.End = now;
            onServer[k] = null;
            departure[k] = null;
        }

        void Dispatch(int now)
        {
            // every idle server takes the best waiting customer
            for (int k = 0; k < s.Servers; k++)
            {
                if (onServer[k] == null && waiting.Count > 0)
                {
                    Customer best = PickBest(waiting, s.UsePriority);
                    waiting.Remove(best);
                    StartService(k, best, now);
                }
            }

            // preemption: a waiting customer with a strictly better priority
            // replaces the worst customer being served (that one goes back to waiting)
            if (s.UsePriority && s.Preemptive)
            {
                while (waiting.Count > 0)
                {
                    Customer best = PickBest(waiting, true);
                    int worst = WorstServer(onServer);

                    if (onServer[worst]!.Priority <= best.Priority) break;

                    Preempt(worst, now);
                    waiting.Remove(best);
                    StartService(worst, best, now);
                }
            }
        }

        void StartService(int k, Customer c, int now)
        {
            onServer[k] = c;
            stintStart[k] = now;
            if (c.Start < 0) c.Start = now;      // first time on a server

            Event d = new Event(now + c.Remaining, EventType.Departure, c, k);
            departure[k] = d;
            events.Enqueue(d, (d.Time, (int)EventType.Departure, seq++));
        }

        // take the customer off the server, remember how much service is left, cancel the departure
        void Preempt(int k, int now)
        {
            Customer c = onServer[k]!;
            int worked = now - stintStart[k];

            if (worked > 0)
            {
                c.Remaining -= worked;
                AddSegment(k, c, now);
            }
            else if (c.Remaining == c.Service)
            {
                c.Start = -1;                    // it never really worked, so it has not started yet
            }

            departure[k]!.Cancelled = true;      // the old departure must be skipped
            departure[k] = null;
            onServer[k] = null;
            waiting.Add(c);
        }

        // one block of the Gantt chart: this customer on this server from the start of the stretch until now
        void AddSegment(int k, Customer c, int now)
        {
            Segment g = new Segment();
            g.Server = k + 1;
            g.CustomerId = c.Id;
            g.Priority = c.Priority;
            g.Start = stintStart[k];
            g.End = now;
            Segments.Add(g);
        }
    }

    // Is customer a better than customer b? (priority first if used, then earlier arrival)
    static bool IsBetter(Customer a, Customer b, bool usePriority)
    {
        if (usePriority && a.Priority != b.Priority) return a.Priority < b.Priority;
        if (a.Arrival != b.Arrival) return a.Arrival < b.Arrival;
        return a.Id < b.Id;
    }

    static Customer PickBest(List<Customer> list, bool usePriority)
    {
        if (!usePriority) return list[0];   // FIFO: the list is already in arrival order
        Customer best = list[0];
        foreach (Customer c in list)
            if (IsBetter(c, best, usePriority)) best = c;
        return best;
    }

    // The server currently serving the least important customer
    static int WorstServer(Customer?[] onServer)
    {
        int worst = 0;
        for (int k = 1; k < onServer.Length; k++)
            if (IsBetter(onServer[worst]!, onServer[k]!, true)) worst = k;
        return worst;
    }

    // ---------- performance measures ----------
    static Report MakeReport(Settings s, List<Customer> customers, List<Segment> segments, double queueArea, double busyArea)
    {
        Report r = new Report();
        int n = customers.Count;

        double interSum = 0, serviceSum = 0, turnSum = 0, waitSum = 0, respSum = 0;
        int waited = 0, totalTime = 0;

        foreach (Customer c in customers)
        {
            interSum += c.InterArrival;
            serviceSum += c.Service;
            turnSum += c.Turnaround;
            waitSum += c.Wait;
            respSum += c.Response;
            if (c.Wait > 0) waited++;
            if (c.End > totalTime) totalTime = c.End;
        }

        r.TotalTime = totalTime;
        r.AvgInterArrival = interSum / n;
        r.AvgService = serviceSum / n;
        r.AvgTurnaround = turnSum / n;
        r.AvgWait = waitSum / n;
        r.AvgResponse = respSum / n;
        r.ProbWait = (double)waited / n;
        r.AvgQueueLength = queueArea / totalTime;                 // time-weighted
        r.Utilization = busyArea / (s.Servers * (double)totalTime);

        r.ServerUtilization = new double[s.Servers];
        foreach (Segment g in segments)
            r.ServerUtilization[g.Server - 1] += g.End - g.Start;
        for (int k = 0; k < s.Servers; k++)
            r.ServerUtilization[k] /= totalTime;

        // priority-wise averages
        if (s.UsePriority)
        {
            List<int> levels = new List<int>();
            foreach (Customer c in customers)
                if (!levels.Contains(c.Priority)) levels.Add(c.Priority);
            levels.Sort();

            foreach (int level in levels)
            {
                PriorityRow row = new PriorityRow();
                row.Priority = level;

                foreach (Customer c in customers)
                {
                    if (c.Priority != level) continue;
                    row.Count++;
                    row.AvgTurnaround += c.Turnaround;   // sums for now, divided below
                    row.AvgWait += c.Wait;
                    row.AvgResponse += c.Response;
                    row.AvgService += c.Service;
                }
                row.AvgTurnaround /= row.Count;
                row.AvgWait /= row.Count;
                row.AvgResponse /= row.Count;
                row.AvgService /= row.Count;
                r.ByPriority.Add(row);
            }
        }
        return r;
    }
}