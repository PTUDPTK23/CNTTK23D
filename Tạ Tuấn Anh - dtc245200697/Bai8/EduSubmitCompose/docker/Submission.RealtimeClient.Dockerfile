# Dockerfile hai giai đoạn cho Submission.RealtimeClient. Build context là thư mục EduSubmitCompose.

# Giai đoạn 1: SDK để restore và publish. Chép Contracts và .csproj trước để dùng lại lớp restore.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/EduSubmit.Contracts/ EduSubmit.Contracts/
COPY src/Submission.RealtimeClient/Submission.RealtimeClient.csproj Submission.RealtimeClient/
RUN dotnet restore Submission.RealtimeClient/Submission.RealtimeClient.csproj
COPY src/Submission.RealtimeClient/ Submission.RealtimeClient/
RUN dotnet publish Submission.RealtimeClient/Submission.RealtimeClient.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# Giai đoạn 2: chỉ có runtime.
# Ứng dụng console: chỉ cần image runtime, không có cổng HTTP nên không có HEALTHCHECK.
FROM mcr.microsoft.com/dotnet/runtime:10.0
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Submission.RealtimeClient.dll"]
