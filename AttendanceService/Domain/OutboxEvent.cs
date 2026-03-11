namespace AttendanceService.Domain;

public class OutboxEvent
{
    public Guid Id { get; private set; }
    public string EventType { get; private set; } = string.Empty;
    public string Payload { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }
    public bool Processed { get; private set; }

    private OutboxEvent() { }

    public static OutboxEvent Create(string eventType, string payload)
    {
        return new OutboxEvent
        {
            Id = Guid.NewGuid(),
            EventType = eventType,
            Payload = payload,
            CreatedAt = DateTime.UtcNow,
            Processed = false
        };
    }

    public void MarkAsProcessed()
    {
        Processed = true;
    }
}