# Optional static-site container; Cloudflare Pages is the primary deployment target.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY SimApp.csproj ./
RUN dotnet restore
COPY . ./
RUN dotnet publish SimApp.csproj -c Release --no-restore

FROM nginx:alpine AS final
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /src/bin/Release/net10.0/publish/wwwroot /usr/share/nginx/html
EXPOSE 80
