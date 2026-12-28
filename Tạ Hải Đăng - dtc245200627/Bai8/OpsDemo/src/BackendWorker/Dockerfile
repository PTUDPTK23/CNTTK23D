# Giai doan build: dung SDK de restore va publish
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/Shared/ Shared/
COPY src/BackendWorker/ BackendWorker/
RUN dotnet restore BackendWorker/BackendWorker.csproj
RUN dotnet publish BackendWorker/BackendWorker.csproj -c Release -o /app --no-restore

# Giai doan runtime: chi mang ung dung da publish
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
HEALTHCHECK --interval=10s --timeout=5s --retries=3 CMD ["dotnet", "BackendWorker.dll", "--health"]
ENTRYPOINT ["dotnet", "BackendWorker.dll"]
