FROM mcr.microsoft.com/dotnet//dotnet/aspnet:10.0/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/EduSubmit.Contracts/EduSubmit.Contracts.csproj src/EduSubmit.Contracts/
COPY src/Submission.Api/Submission.Api.csproj           src/Submission.Api/
RUN dotnet restore src/Submission.Api/Submission.Api.csproj
COPY src/EduSubmit.Contracts/ src/EduSubmit.Contracts/
COPY src/Submission.Api/      src/Submission.Api/
RUN dotnet publish src/Submission.Api/Submission.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet//dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
HEALTHCHECK --interval=10s --timeout=3s --start-period=10s --retries=3 \
  CMD ["dotnet", "Submission.Api.dll", "--health"]
ENTRYPOINT ["dotnet", "Submission.Api.dll"]


