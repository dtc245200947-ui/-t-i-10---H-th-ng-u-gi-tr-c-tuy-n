# Hướng dẫn thực hành 7.2 - Phần A

## 1. Mã nguồn

- Solution: `EventDrivenDemo.slnx`
- Contract: `EventContracts/Class1.cs`
- Publisher: `EventPublisher/Program.cs`
- Subscriber: `EventSubscriber/Program.cs`
- Hướng dẫn chạy: `README.md`

## 2. So đồ

```text
EventPublisher
      |
      | exchange: eventdriven.events
      | type: topic
      v
RabbitMQ
  | binding order.* -> queue eventdriven.order-...
  | binding user.*  -> queue eventdriven.user-...
  | binding #       -> queue eventdriven.all-...
  v
ba EventSubscriber console
```

## 3. Bảng tình huống TN1-TN4

| TN | Du kien truoc khi chay | Thao tac va du lieu | Ket qua thuc te | Ma giai thich |
|---|---|---|---|---|
| TN1 | `order.created` khop `order.*` va `#`, khong khop `user.*` | Lua chon 1 tren Publisher; EventId `6636421a...` | `order.*`: co; `user.*`: khong; `#`: co | `QueueBindAsync` va `BasicPublishAsync` |
| TN2 | `user.registered` khop `user.*` va `#`, khong khop `order.*` | Lua chon 2 tren Publisher; EventId `ef6db133...` | `order.*`: khong; `user.*`: co; `#`: co | Topic Exchange routing theo binding |
| TN3 | `*` khop dung mot phan; `#` khop nhieu hoac khong phan | Lua chon 3 voi `order.payment.completed`; EventId `eef5544e...` | `order.*`: khong; `#`: co; gui lai cung EventId bi bo qua | Topic Exchange va `*`/`#` |
| TN4 | `processedIds` la trong bo nho tung Subscriber; gui lai cung EventId trong cung process se bi bo qua | Gui lai EventId `eef5544e...` voi lua chon 5 | `#` ghi `[TRUNG LAP]` va `BO QUA` | `ConcurrentDictionary.TryAdd` |

## 4. Ket qua build

Lenh:

```powershell
dotnet build EventDrivenDemo.slnx
```

Ket qua: build thanh cong, 0 warning, 0 error.

## 5. Hai thay doi nho de kiem chung

### Chinh sua 1 - Payload tuy chinh

Da phat `routingKey=order.refund.requested` voi payload:
`orderId=2007; amount=450000; reason=custom payload`.

Ket qua: Subscriber `#` ghi nhan day du EventId
`ee3ce4f4a53d416d833da0141abee7b6` va payload voi gia tri tuy chinh.

### Chinh sua 2 - Doi binding

Da doi subscriber tu `order.*` sang `order.#` tren queue moi
`eventdriven.orderHash`.

Ket qua:

- `order.created`: nhan;
- `order.payment.completed`: nhan;
- Dinh nghia `order.#` khop ca routing key hai phan va ba phan,
  trong khi `order.*` chi khop routing key hai phan trong ca kiem thu nay.

## 6. Trang thai hien tai

- Docker daemon va RabbitMQ da san sang.
- RabbitMQ Management: `http://localhost:15672` (`guest` / `guest`).
- Ba subscriber va publisher da chay va da thu duc duoc ket qua TN1-TN4.
