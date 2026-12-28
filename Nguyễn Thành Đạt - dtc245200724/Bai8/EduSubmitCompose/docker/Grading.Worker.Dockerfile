FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /workspace
COPY Shared/ Shared/
COPY src/EduSubmit.Contracts/ src/EduSubmit.Contracts/
COPY src/Grading.Worker/Grading.Worker.csproj src/Grading.Worker/
RUN dotnet restore src/Grading.Worker/Grading.Worker.csproj
COPY src/Grading.Worker/ src/Grading.Worker/
RUN dotnet publish src/Grading.Worker/Grading.Worker.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/runtime:10.0
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Grading.Worker.dll"]
