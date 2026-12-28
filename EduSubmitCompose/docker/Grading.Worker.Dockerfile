FROM mcr.microsoft.com/dotnet//dotnet/runtime:10.0/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/EduSubmit.Contracts/EduSubmit.Contracts.csproj src/EduSubmit.Contracts/
COPY src/Grading.Worker/Grading.Worker.csproj           src/Grading.Worker/
RUN dotnet restore src/Grading.Worker/Grading.Worker.csproj
COPY src/EduSubmit.Contracts/ src/EduSubmit.Contracts/
COPY src/Grading.Worker/      src/Grading.Worker/
RUN dotnet publish src/Grading.Worker/Grading.Worker.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet//dotnet/runtime:10.0
WORKDIR /app
COPY --from=build /app .
ENTRYPOINT ["dotnet", "Grading.Worker.dll"]


