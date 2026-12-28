# ===== Bai 8 - Ma nguon 8.13 (da chinh): Dockerfile cho Grading.Worker =====
# Build context = thu muc EduSubmitCompose (compose.yaml: context: .)
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/EduSubmit.Contracts/ EduSubmit.Contracts/
COPY src/Grading.Worker/Grading.Worker.csproj Grading.Worker/
RUN dotnet restore Grading.Worker/Grading.Worker.csproj

COPY src/Grading.Worker/ Grading.Worker/
RUN dotnet publish Grading.Worker/Grading.Worker.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/runtime:10.0
WORKDIR /app
COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "Grading.Worker.dll"]
