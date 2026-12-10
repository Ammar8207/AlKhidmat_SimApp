
#!/bin/sh
set -e

curl -sSL https://dot.net/v1/dotnet-install.sh -o dotnet-install.sh
chmod +x dotnet-install.sh

./dotnet-install.sh -c 10.0 -InstallDir ./dotnet

./dotnet/dotnet publish SimApp.csproj -c Release
