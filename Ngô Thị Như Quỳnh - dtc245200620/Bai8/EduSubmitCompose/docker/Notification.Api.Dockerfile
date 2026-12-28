FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/Contracts/Contracts.csproj Contracts/
COPY src/Notification.Api/Notification.Api.csproj Notification.Api/
RUN dotnet restore Notification.Api/Notification.Api.csproj
COPY src/Contracts/ Contracts/
COPY src/Notification.Api/ Notification.Api/
RUN dotnet publish Notification.Api/Notification.Api.csproj -c Release -o /out --no-restore
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out .
EXPOSE 8080
HEALTHCHECK --interval=5s --timeout=5s --retries=8 CMD ["dotnet", "Notification.Api.dll", "--health"]
ENTRYPOINT ["dotnet", "Notification.Api.dll"]
