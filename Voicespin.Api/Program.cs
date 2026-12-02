using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using Voicespin.Api.Data;
using Voicespin.Api.Models;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<VoicespinDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Voicespin")));
builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();
app.UseExceptionHandler();

app.MapPost("/api/ticket-events", async (TicketEventRequest request, VoicespinDbContext db, CancellationToken cancellationToken) =>
{
    var validationErrors = Validate(request);
    if (validationErrors.Count > 0)
        return Results.ValidationProblem(validationErrors);

    var existingEvent = await db.TicketEvents.AsNoTracking()
        .SingleOrDefaultAsync(e => e.EventId == request.EventId, cancellationToken);
    if (existingEvent is not null)
        return Results.Ok(new { message = "Event was already processed.", eventId = existingEvent.EventId, duplicate = true });

    await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
    try
    {
        var ticket = await db.Tickets.SingleOrDefaultAsync(t => t.TicketId == request.TicketId, cancellationToken);

        if (request.Type == TicketEventType.Created)
        {
            if (ticket is null)
            {
                ticket = new Ticket
                {
                    TicketId = request.TicketId!, CustomerId = request.CustomerId, Subject = request.Subject,
                    Status = TicketStatus.Open, UpdatedAt = request.OccurredAt
                };
                db.Tickets.Add(ticket);
            }
        }
        else
        {
            if (ticket is null)
                return Results.NotFound(new { message = "Ticket was not found.", ticketId = request.TicketId });

            ticket.Status = request.Status!.Value;
            ticket.UpdatedAt = request.OccurredAt;
        }

        db.TicketEvents.Add(new TicketEvent
        {
            EventId = request.EventId!, TicketId = request.TicketId!, CustomerId = request.CustomerId,
            Type = request.Type, Status = request.Status, Subject = request.Subject,
            OccurredAt = request.OccurredAt, ReceivedAt = DateTime.UtcNow
        });
        db.ProcessedEvents.Add(new ProcessedEvent { EventId = request.EventId!, ProcessedAt = DateTime.UtcNow });

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Results.Created($"/api/tickets/{request.TicketId}", new
        {
            message = "Event processed successfully.", eventId = request.EventId,
            ticketId = request.TicketId, duplicate = false
        });
    }
    catch (DbUpdateException)
    {
        await transaction.RollbackAsync(cancellationToken);
        var duplicateEvent = await db.TicketEvents.AsNoTracking()
            .SingleOrDefaultAsync(e => e.EventId == request.EventId, cancellationToken);
        if (duplicateEvent is not null)
            return Results.Ok(new { message = "Event was already processed.", eventId = duplicateEvent.EventId, duplicate = true });
        throw;
    }
});

app.MapGet("/api/tickets/{ticketId}", async (string ticketId, VoicespinDbContext db, CancellationToken cancellationToken) =>
{
    var ticket = await db.Tickets.AsNoTracking().Where(t => t.TicketId == ticketId)
        .Select(t => new { ticketId = t.TicketId, customerId = t.CustomerId, subject = t.Subject, status = t.Status, updatedAt = t.UpdatedAt })
        .SingleOrDefaultAsync(cancellationToken);
    return ticket is null
        ? Results.NotFound(new { message = "Ticket was not found.", ticketId })
        : Results.Ok(ticket);
});

app.Run();

static Dictionary<string, string[]> Validate(TicketEventRequest request)
{
    var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
    if (string.IsNullOrWhiteSpace(request.EventId)) errors[nameof(request.EventId)] = ["eventId is required."];
    if (string.IsNullOrWhiteSpace(request.TicketId)) errors[nameof(request.TicketId)] = ["ticketId is required."];
    if (!Enum.IsDefined(request.Type)) errors[nameof(request.Type)] = ["type must be Created or StatusChanged."];
    if (request.OccurredAt == default) errors[nameof(request.OccurredAt)] = ["occurredAt is required."];
    if (request.Type == TicketEventType.Created && request.Status is not null && request.Status != TicketStatus.Open)
        errors[nameof(request.Status)] = ["Created events must have status Open."];
    if (request.Type == TicketEventType.StatusChanged && request.Status is null)
        errors[nameof(request.Status)] = ["status is required for StatusChanged events."];
    return errors;
}

public partial class Program;
