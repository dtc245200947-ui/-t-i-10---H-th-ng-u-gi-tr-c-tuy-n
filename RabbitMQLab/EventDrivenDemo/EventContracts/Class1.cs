namespace EventContracts;

public sealed record EventEnvelope(
    string EventId,
    string EventType,
    string Payload,
    DateTimeOffset OccurredAt);

public static class EventRouting
{
    public const string ExchangeName = "eventdriven.events";
}
