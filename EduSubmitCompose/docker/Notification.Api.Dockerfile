FROM mcr.microsoft.com/dotnet//dotnet/aspnet:10.0/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/EduSubmit.Contracts/EduSubmit.Contracts.csproj src/EduSubmit.Contracts/
COPY src/Notification.Api/Notification.Api.csproj       src/Notification.Api/
RUN dotnet restore src/Notification.Api/Notification.Api.csproj
COPY src/EduSubmit.Contracts/ src/EduSubmit.Contracts/
COPY src/Notification.Api/    src/Notification.Api/
RUN dotnet publish src/Notification.Api/Notification.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet//dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
HEALTHCHECK --interval=10s --timeout=3s --start-period=10s --retries=3 \
  CMD ["dotnet", "Notification.Api.dll", "--health"]
ENTRYPOINT ["dotnet", "Notification.Api.dll"]


