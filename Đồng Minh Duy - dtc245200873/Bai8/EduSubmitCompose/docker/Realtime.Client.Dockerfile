FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/Realtime.Client/Realtime.Client.csproj Realtime.Client/
RUN dotnet restore Realtime.Client/Realtime.Client.csproj
COPY src/Realtime.Client/ Realtime.Client/
RUN dotnet publish Realtime.Client/Realtime.Client.csproj -c Release -o /app --no-restore /p:UseAppHost=false
FROM mcr.microsoft.com/dotnet/runtime:10.0
WORKDIR /app
COPY --from=build /app .
ENTRYPOINT ["dotnet","Realtime.Client.dll"]
