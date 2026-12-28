# ===== Bai 8 - Dockerfile cho Submission.Api =====
# Build context: thu muc goc EduSubmitCompose

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project hop dong dung chung
COPY src/EduSubmit.Contracts/ EduSubmit.Contracts/

# Copy csproj truoc de restore
COPY src/Submission.Api/Submission.Api.csproj Submission.Api/
RUN dotnet restore Submission.Api/Submission.Api.csproj

# Copy ma nguon va publish
COPY src/Submission.Api/ Submission.Api/
RUN dotnet publish Submission.Api/Submission.Api.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# Giai doan runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_HTTP_PORTS=8080

# Tu kiem tra suc khoe qua tham so --health
HEALTHCHECK --interval=10s --timeout=5s --start-period=15s --retries=3 \
    CMD ["dotnet", "Submission.Api.dll", "--health"]

ENTRYPOINT ["dotnet", "Submission.Api.dll"]
