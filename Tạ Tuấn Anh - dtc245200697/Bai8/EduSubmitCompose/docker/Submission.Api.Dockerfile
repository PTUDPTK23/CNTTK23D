# Dockerfile hai giai đoạn cho Submission.Api. Build context là thư mục EduSubmitCompose.

# Giai đoạn 1: SDK để restore và publish. Chép Contracts và .csproj trước để dùng lại lớp restore.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/EduSubmit.Contracts/ EduSubmit.Contracts/
COPY src/Submission.Api/Submission.Api.csproj Submission.Api/
RUN dotnet restore Submission.Api/Submission.Api.csproj
COPY src/Submission.Api/ Submission.Api/
RUN dotnet publish Submission.Api/Submission.Api.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# Giai đoạn 2: chỉ có runtime.
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_HTTP_PORTS=8080
# Image không có curl nên chương trình tự khám bằng "--health".
HEALTHCHECK --interval=10s --timeout=5s --start-period=15s --retries=3 \
    CMD ["dotnet", "Submission.Api.dll", "--health"]
ENTRYPOINT ["dotnet", "Submission.Api.dll"]
