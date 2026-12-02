namespace Voicespin.Api.Models;

public sealed class ProcessedEvent
{
    public string EventId { get; set; } = null!;
    public DateTime ProcessedAt { get; set; }
    public TicketEvent TicketEvent { get; set; } = null!;
}
