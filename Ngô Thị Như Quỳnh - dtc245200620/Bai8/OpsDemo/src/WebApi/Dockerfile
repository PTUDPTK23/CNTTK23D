FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/WebApi/WebApi.csproj WebApi/
COPY src/Shared/ Shared/
RUN dotnet restore WebApi/WebApi.csproj
COPY src/WebApi/ WebApi/
RUN dotnet publish WebApi/WebApi.csproj -c Release -o /out --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out .
EXPOSE 8080
HEALTHCHECK --interval=5s --timeout=5s --retries=8 CMD ["dotnet", "WebApi.dll", "--health"]
ENTRYPOINT ["dotnet", "WebApi.dll"]
