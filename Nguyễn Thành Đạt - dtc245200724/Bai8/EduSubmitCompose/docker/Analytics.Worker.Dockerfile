FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /workspace
COPY Shared/ Shared/
COPY src/EduSubmit.Contracts/ src/EduSubmit.Contracts/
COPY src/Analytics.Worker/Analytics.Worker.csproj src/Analytics.Worker/
RUN dotnet restore src/Analytics.Worker/Analytics.Worker.csproj
COPY src/Analytics.Worker/ src/Analytics.Worker/
RUN dotnet publish src/Analytics.Worker/Analytics.Worker.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/runtime:10.0
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Analytics.Worker.dll"]
