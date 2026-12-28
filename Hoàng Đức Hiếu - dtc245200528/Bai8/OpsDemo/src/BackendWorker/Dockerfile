# ===== Bài 8 – Dockerfile hai giai đoạn cho BackendWorker =====
# Build context = thư mục OpsDemo (compose.yaml: context: .)

# --- Giai đoạn 1: SDK để restore, biên dịch, publish ---
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
# Chép .csproj và restore trước: sửa code mà không thêm gói thì lớp này được dùng lại
COPY src/Shared/ Shared/
COPY src/BackendWorker/BackendWorker.csproj BackendWorker/
RUN dotnet restore BackendWorker/BackendWorker.csproj
COPY src/BackendWorker/ BackendWorker/
RUN dotnet publish BackendWorker/BackendWorker.csproj -c Release -o /app --no-restore /p:UseAppHost=false

# --- Giai đoạn 2: chỉ có runtime ---
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
# Image aspnet không có curl nên chương trình tự khám bằng "--health"
HEALTHCHECK --interval=10s --timeout=5s --start-period=10s --retries=3 \
  CMD ["dotnet", "BackendWorker.dll", "--health"]
ENTRYPOINT ["dotnet", "BackendWorker.dll"]
