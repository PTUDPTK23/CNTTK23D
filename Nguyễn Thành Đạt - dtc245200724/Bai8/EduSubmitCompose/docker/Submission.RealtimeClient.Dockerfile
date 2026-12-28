FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /workspace
COPY Shared/ Shared/
COPY src/EduSubmit.Contracts/ src/EduSubmit.Contracts/
COPY src/Submission.RealtimeClient/Submission.RealtimeClient.csproj src/Submission.RealtimeClient/
RUN dotnet restore src/Submission.RealtimeClient/Submission.RealtimeClient.csproj
COPY src/Submission.RealtimeClient/ src/Submission.RealtimeClient/
RUN dotnet publish src/Submission.RealtimeClient/Submission.RealtimeClient.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/runtime:10.0
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Submission.RealtimeClient.dll"]
