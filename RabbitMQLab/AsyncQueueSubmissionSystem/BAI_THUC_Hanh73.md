# Hướng dẫn thực hành 7.3 - EduSubmit realtime

## 1. Kiến trúc

```text
RealtimeClient
  -> HTTP POST -> Submission.Api
  -> grading jobs -> Grading.Worker
  -> submission.graded event -> Notification.Api
  -> SignalR -> RealtimeClient
```

## 2. Hợp đồng và tên kênh

- Queue job: `edusubmit.grading.jobs`
- Topic exchange: `edusubmit.submission.events`
- Routing key: `submission.graded`
- Queue thông báo: `edusubmit.notifications.submission-graded`
- SignalR hub: `/hubs/submissions`
- SignalR message: `SubmissionGraded`
- Nhóm SignalR: `submission:<submissionId>`

## 3. Kết quả build

Lệnh kiểm tra:

```powershell
dotnet build AsyncQueueSubmissionSystem.slnx
```

Kết quả hiện tại: build thành công, 0 warning, 0 error cho cả 5 project.

## 4. Trình tự kiểm thử

1. Khởi động RabbitMQ trên `localhost:5672`.
2. Chạy `Submission.Api` tại cổng `5200`.
3. Chạy `Notification.Api` tại cổng `5300`.
4. Chờ queue `edusubmit.notifications.submission-graded` được bind.
5. Chạy `Grading.Worker`.
6. Chạy `Submission.RealtimeClient`.
7. Quan sát HTTP `202`, log worker, log Notification.Api và dòng `SignalR`.

## 5. Kiểm tra từng ranh giới

- HTTP: POST trả `202 Accepted` và có `SubmissionId`.
- Job queue: `edusubmit.grading.jobs` nhận job và worker ACK sau xử lý.
- Event bus: worker phát `submission.graded` qua topic exchange.
- Notification: subscriber lưu kết quả, đẩy SignalR và ACK event.
- Client: nhận `SubmissionGraded` hoặc đọc lại GET dự phòng.

## 6. Kết quả hiện tại

- Đã triển khai đủ 5 project.
- Đã thêm topic exchange, durable notification queue và SignalR grouping.
- Không thể kiểm thử end-to-end trong phiên này vì Docker daemon không chạy và RabbitMQ Windows Service/binary không có trong môi trường.
