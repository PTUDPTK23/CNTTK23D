FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY src/Shared src/Shared
COPY src/WebApi src/WebApi
RUN dotnet publish src/WebApi/WebApi.csproj -c Release -o /out
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /out .
EXPOSE 8080
ENTRYPOINT ["dotnet","WebApi.dll"]
