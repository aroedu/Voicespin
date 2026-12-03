# Staged Prompts for `Voicespin.Api`

Run each stage separately and review the result before continuing.

## 1. Prompts

### Instructions to include in every stage

```text
Work only on the current stage. First inspect the repository and doc/task.pdf.
Preserve existing user changes. Do not implement later stages yet.
After the stage, summarize changed files, decisions, and how I can verify the result.
Follow the assignment: .NET 8 or later, ASP.NET Core Minimal API, SQL Server LocalDB.
Do not add RabbitMQ, a Worker, or a frontend; they are not required for section 4.
```

### Stage 1 — Project and database setup

```text
Create the Voicespin.Api ASP.NET Core Minimal API project targeting .NET 8 or later.
Configure its connection to the existing SQL Server LocalDB database:
Server=(localdb)\MSSQLLocalDB;Database=Voicespin;Trusted_Connection=True;TrustServerCertificate=True

Use the existing schema in doc/001-create-schema.sql. Do not recreate or drop the database.
Add EF Core entities and DbContext mappings for Tickets, TicketEvents, and ProcessedEvents,
matching the existing SQL column names, types, keys, constraints, and relationships.
Do not add migrations or change the schema unless you find a concrete mismatch; report mismatches first.
```

### Stage 2 — Implement event intake

```text
Implement POST /api/ticket-events.

Accept eventId, ticketId, type, status, occurredAt, and optional customerId and subject.
Validate required fields and supported values:
- type: Created or StatusChanged
- status: Open, InProgress, or Resolved
- Created creates a ticket in Open status
- StatusChanged requires an existing ticket and a valid status

Save the event and update/create the ticket in one database transaction.
Save the processed event ID as required by the existing schema.
Return appropriate HTTP responses for validation errors, missing tickets, successful processing,
and duplicate events. Do not apply an event twice.
```

### Stage 3 — Implement ticket lookup

```text
Implement GET /api/tickets/{ticketId}.
Return ticketId, customerId, subject, current status, and updatedAt.
Return 404 when the ticket does not exist.
Use async EF Core calls and pass CancellationToken through database operations.
```

### Stage 4 — Make idempotency reliable

```text
Review event handling for duplicate and concurrent requests.
Enforce idempotency at the database level using the unique EventId/primary key already in the schema,
not only an in-memory or pre-query check.
Ensure a repeated eventId does not create duplicate rows or modify ticket state a second time.
Keep all writes for one event atomic. Handle a database uniqueness conflict as a duplicate response
only when the conflicting eventId is confirmed to exist; rethrow unrelated database errors.
```

### Stage 5 — Automated test and handoff

```text
Create at least one automated integration test proving idempotency:
send a Created event, send a StatusChanged event, then resend that same eventId with a different
status and occurredAt. Assert that the duplicate is recognized, the ticket retains the original
status and update time, and only one record exists for that eventId in the event/processed tables.

Use a disposable test database (for example, SQLite in-memory) so tests do not alter the user's
Voicespin LocalDB. Run the test project and report the command and result.
Add a root Readme.md with setup, run, endpoint examples, test instructions, and implementation limits.
```

## 2. עדכון מחרוזת החיבור

מתוך `Voicespin.Api` עדכנתי connection string לבסיס נתונים מתוך קובץ `appsettings.json`.

## 3. בדיקת ה־API ושיפורים אפשריים

לבדיקת API השתמשתי ב־Postman:

- `POST http://localhost:5050/api/ticket-events`
- `GET http://localhost:5050/api/tickets/T-1001`

הייתי עוד מוסיף מנגנון למניעת הכנסת רשומות כפולות, והייתי מוסיף לוגים.
