# EventDrivenDemo - RabbitMQ Topic Pub/Sub

## Yeu cau

- Docker Desktop hoac RabbitMQ da chay tren `localhost:5672`.
- .NET 10 SDK.
- RabbitMQ Management: `http://localhost:15672` (`guest` / `guest`).

## Khoi dong RabbitMQ

Dung broker da co san cua bai:

```powershell
docker compose up -d rabbitmq
```

Neu chay o thu muc `RabbitMQLab\EventDrivenDemo`, broker tong the tu thu muc root se van dung:

```powershell
cd "d:\Đề tài 10 - Hệ thống đấu giá trực tuyến"
docker compose up -d rabbitmq
```

## Build

```powershell
cd "d:\Đề tài 10 - Hệ thống đấu giá trực tuyến\RabbitMQLab\EventDrivenDemo"
dotnet build EventDrivenDemo.slnx
```

## Chay ba subscriber

Mo ba terminal va dat SUBSCRIBER_ID khac nhau.

```powershell
$env:SUBSCRIBER_ID="order"
dotnet run --project EventSubscriber -- "order.*"
```

```powershell
$env:SUBSCRIBER_ID="user"
dotnet run --project EventSubscriber -- "user.*"
```

```powershell
$env:SUBSCRIBER_ID="all"
dotnet run --project EventSubscriber -- "#"
```

Mo terminal publisher:

```powershell
dotnet run --project EventPublisher
```

## Ghi chu kha nang gui lai

Publisher luu EventEnvelope gan nhat trong tien trinh. Lua chon 5 gui lai cung
routing key/EventId cua su kien cu. Subscriber dung HashSet trong bo nho de ack
nhung bo qua EventId da xu ly. Pham vi kich hoat chi la mot process Subscriber,
chu khong phai toan he thong va reset khi restart.

## Cac routing key mau

- `order.created`: khop `order.*` va `#`
- `user.registered`: khop `user.*` va `#`
- `order.payment.completed`: khong khop `order.*` vi co 3 phan (order + payment + completed);
  `#` khop moi, con co the dung `order.#` de khop ca `order.created` va `order.payment.completed`.
