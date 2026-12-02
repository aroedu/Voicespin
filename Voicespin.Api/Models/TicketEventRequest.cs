namespace Voicespin.Api.Models;

public sealed record TicketEventRequest(
    string? EventId, string? TicketId, string? CustomerId, TicketEventType Type,
    TicketStatus? Status, string? Subject, DateTime OccurredAt);

public enum TicketEventType { Created, StatusChanged }
public enum TicketStatus { Open, InProgress, Resolved }
