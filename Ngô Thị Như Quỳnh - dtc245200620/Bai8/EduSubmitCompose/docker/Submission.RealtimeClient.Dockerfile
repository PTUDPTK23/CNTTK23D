FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/Contracts/Contracts.csproj Contracts/
COPY src/Submission.RealtimeClient/Submission.RealtimeClient.csproj Submission.RealtimeClient/
RUN dotnet restore Submission.RealtimeClient/Submission.RealtimeClient.csproj
COPY src/Contracts/ Contracts/
COPY src/Submission.RealtimeClient/ Submission.RealtimeClient/
RUN dotnet publish Submission.RealtimeClient/Submission.RealtimeClient.csproj -c Release -o /out --no-restore
FROM mcr.microsoft.com/dotnet/runtime:10.0
WORKDIR /app
COPY --from=build /out .
ENTRYPOINT ["dotnet", "Submission.RealtimeClient.dll"]
