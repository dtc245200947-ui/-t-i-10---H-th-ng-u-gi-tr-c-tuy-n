FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY EventDrivenNotificationSystem.slnx ./
COPY src ./src
RUN dotnet publish src/Submission.RealtimeClient/Submission.RealtimeClient.csproj -c Release -o /app/publish /p:UseAppHost=false
FROM mcr.microsoft.com/dotnet/runtime:10.0
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Submission.RealtimeClient.dll"]
