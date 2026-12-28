FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/Contracts/Contracts.csproj Contracts/
COPY src/Submission.Api/Submission.Api.csproj Submission.Api/
RUN dotnet restore Submission.Api/Submission.Api.csproj
COPY src/Contracts/ Contracts/
COPY src/Submission.Api/ Submission.Api/
RUN dotnet publish Submission.Api/Submission.Api.csproj -c Release -o /out --no-restore
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out .
EXPOSE 8080
HEALTHCHECK --interval=5s --timeout=5s --retries=8 CMD ["dotnet", "Submission.Api.dll", "--health"]
ENTRYPOINT ["dotnet", "Submission.Api.dll"]
