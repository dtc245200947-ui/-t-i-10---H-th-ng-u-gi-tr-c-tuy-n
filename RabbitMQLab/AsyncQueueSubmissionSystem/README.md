# Async Queue + Pub/Sub EduSubmit

## Projects

- `Submission.Api`: HTTP 202 and grading job producer
- `Grading.Worker`: grading job consumer and topic event publisher
- `Notification.Api`: durable subscriber and SignalR hub
- `Submission.RealtimeClient`: HTTP client and SignalR client
- `EduSubmit.Contracts`: shared contracts

## Build

```powershell
cd "D:\Đề tài 10 - Hệ thống đấu giá trực tuyến\RabbitMQLab\AsyncQueueSubmissionSystem"
dotnet build AsyncQueueSubmissionSystem.slnx
```

## Run

Open four terminals and run in this order:

```powershell
# Terminal 1
dotnet run --project src/Submission.Api --no-launch-profile -- --urls http://localhost:5200

# Terminal 2
dotnet run --project src/Notification.Api --no-launch-profile -- --urls http://localhost:5300

# Terminal 3
dotnet run --project src/Grading.Worker

# Terminal 4
dotnet run --project src/Submission.RealtimeClient -- http://localhost:5200 http://localhost:5300
```

## Postman

Import `postman/EduSubmit.postman_collection.json` into Postman. Its **Submit
assignment** request matches the lab request: `POST
http://localhost:5200/api/submissions` with the sample assignment JSON. A
successful request returns `202 Accepted`.
