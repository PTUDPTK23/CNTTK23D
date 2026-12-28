# Dockerfile hai giai đoạn cho Grading.Worker. Build context là thư mục EduSubmitCompose.

# Giai đoạn 1: SDK để restore và publish. Chép Contracts và .csproj trước để dùng lại lớp restore.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/EduSubmit.Contracts/ EduSubmit.Contracts/
COPY src/Grading.Worker/Grading.Worker.csproj Grading.Worker/
RUN dotnet restore Grading.Worker/Grading.Worker.csproj
COPY src/Grading.Worker/ Grading.Worker/
RUN dotnet publish Grading.Worker/Grading.Worker.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# Giai đoạn 2: chỉ có runtime.
# Ứng dụng console: chỉ cần image runtime, không có cổng HTTP nên không có HEALTHCHECK.
FROM mcr.microsoft.com/dotnet/runtime:10.0
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Grading.Worker.dll"]
