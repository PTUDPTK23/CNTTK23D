# Dockerfile hai giai đoạn cho WebApi. Build context là thư mục OpsDemo.

# Giai đoạn 1: image SDK (~1,3 GB) để restore và publish.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
# Chép .csproj trước rồi restore: sửa code mà không thêm gói thì lớp restore được dùng lại.
COPY src/Shared/ Shared/
COPY src/WebApi/WebApi.csproj WebApi/
RUN dotnet restore WebApi/WebApi.csproj
COPY src/WebApi/ WebApi/
RUN dotnet publish WebApi/WebApi.csproj -c Release -o /app --no-restore /p:UseAppHost=false

# Giai đoạn 2: image chỉ có runtime, bỏ lại SDK và mã nguồn.
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
# Image aspnet không có curl nên chương trình tự khám bằng "--health".
HEALTHCHECK --interval=10s --timeout=5s --start-period=10s --retries=3 \
    CMD ["dotnet", "WebApi.dll", "--health"]
ENTRYPOINT ["dotnet", "WebApi.dll"]
