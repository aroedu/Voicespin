namespace Voicespin.Api.Models;

public sealed class TicketEvent
{
    public string EventId { get; set; } = null!;
    public string TicketId { get; set; } = null!;
    public string? CustomerId { get; set; }
    public TicketEventType Type { get; set; }
    public TicketStatus? Status { get; set; }
    public string? Subject { get; set; }
    public DateTime OccurredAt { get; set; }
    public DateTime ReceivedAt { get; set; }
    public Ticket Ticket { get; set; } = null!;
}
