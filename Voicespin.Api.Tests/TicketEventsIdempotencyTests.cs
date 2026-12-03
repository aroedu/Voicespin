using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Voicespin.Api.Data;
using Voicespin.Api.Models;

namespace Voicespin.Api.Tests;

public sealed class TicketEventsIdempotencyTests
{
    [Fact]
    public async Task PostingSameEventIdAgain_DoesNotApplyChangedPayload()
    {
        await using var factory = new TicketApiFactory();
        using var client = factory.CreateClient();
        await factory.InitializeDatabaseAsync();

        var created = new TicketEventRequest(
            "evt-idempotency-create", "T-idempotency", "C-idempotency",
            TicketEventType.Created, TicketStatus.Open, "Idempotency test",
            DateTime.Parse("2026-12-03T08:00:00Z").ToUniversalTime());
        var statusChange = new TicketEventRequest(
            "evt-idempotency-update", "T-idempotency", "C-idempotency",
            TicketEventType.StatusChanged, TicketStatus.InProgress, null,
            DateTime.Parse("2026-12-03T09:00:00Z").ToUniversalTime());
        var duplicateWithDifferentPayload = statusChange with
        {
            Status = TicketStatus.Resolved,
            OccurredAt = DateTime.Parse("2026-12-03T10:00:00Z").ToUniversalTime()
        };

        var createResponse = await client.PostAsJsonAsync("/api/ticket-events", created);
        var updateResponse = await client.PostAsJsonAsync("/api/ticket-events", statusChange);
        var duplicateResponse = await client.PostAsJsonAsync("/api/ticket-events", duplicateWithDifferentPayload);

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Created, updateResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, duplicateResponse.StatusCode);

        using var duplicateJson = JsonDocument.Parse(await duplicateResponse.Content.ReadAsStringAsync());
        Assert.True(duplicateJson.RootElement.GetProperty("duplicate").GetBoolean());

        var ticketResponse = await client.GetAsync("/api/tickets/T-idempotency");
        Assert.Equal(HttpStatusCode.OK, ticketResponse.StatusCode);
        using var ticketJson = JsonDocument.Parse(await ticketResponse.Content.ReadAsStringAsync());
        Assert.Equal("InProgress", ticketJson.RootElement.GetProperty("status").GetString());
        Assert.Equal("2026-12-03T09:00:00", ticketJson.RootElement.GetProperty("updatedAt").GetString());

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<VoicespinDbContext>();
        Assert.Equal(2, await db.TicketEvents.CountAsync());
        Assert.Equal(2, await db.ProcessedEvents.CountAsync());
    }

    private sealed class TicketApiFactory : WebApplicationFactory<Program>
    {
        private readonly SqliteConnection _connection = new("Data Source=:memory:");

        public TicketApiFactory()
        {
            _connection.Open();
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<VoicespinDbContext>();
                services.RemoveAll<DbContextOptions<VoicespinDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<VoicespinDbContext>>();
                services.AddDbContext<VoicespinDbContext>(options => options.UseSqlite(_connection));
            });
        }

        public async Task InitializeDatabaseAsync()
        {
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<VoicespinDbContext>();
            await db.Database.EnsureCreatedAsync();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _connection.Dispose();

            base.Dispose(disposing);
        }
    }
}
