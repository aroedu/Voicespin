namespace Voicespin.Api.Models;

public sealed class Ticket
{
    public string TicketId { get; set; } = null!;
    public string? CustomerId { get; set; }
    public string? Subject { get; set; }
    public TicketStatus Status { get; set; }
    public DateTime UpdatedAt { get; set; }
}
