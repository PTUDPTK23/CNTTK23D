FROM microsoft.com AS build
WORKDIR /src
COPY src/Shared/ Shared/
COPY src/WebApi/WebApi.csproj WebApi/
RUN dotnet restore WebApi/WebApi.csproj
COPY src/WebApi/ WebApi/
RUN dotnet publish WebApi/WebApi.csproj -c Release -o /app --no-restore /p:UseAppHost=false

FROM microsoft.com
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
HEALTHCHECK --interval=10s --timeout=5s --start-period=10s --retries=3 \
  CMD ["dotnet", "WebApi.dll", "--health"]
ENTRYPOINT ["dotnet", "WebApi.dll"]
