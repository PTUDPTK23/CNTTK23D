FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/Shared/Shared.csproj src/Shared/
COPY src/BackendWorker/BackendWorker.csproj src/BackendWorker/
RUN dotnet restore src/BackendWorker/BackendWorker.csproj
COPY src/Shared/ src/Shared/
COPY src/BackendWorker/ src/BackendWorker/
RUN dotnet publish src/BackendWorker/BackendWorker.csproj -c Release -o /out /p:UseAppHost=false
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /out .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
HEALTHCHECK --interval=10s --timeout=3s --retries=3 CMD dotnet BackendWorker.dll --health
ENTRYPOINT ["dotnet", "BackendWorker.dll"]
