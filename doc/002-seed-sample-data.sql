USE [Voicespin];
GO

SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF NOT EXISTS (SELECT 1 FROM dbo.Tickets WHERE TicketId = N'T-1001')
    INSERT INTO dbo.Tickets (TicketId, CustomerId, Subject, Status, UpdatedAt)
    VALUES (N'T-1001', N'C-1001', N'Customer cannot log in', N'Open', '2026-12-02T08:30:00.000');

IF NOT EXISTS (SELECT 1 FROM dbo.Tickets WHERE TicketId = N'T-1002')
    INSERT INTO dbo.Tickets (TicketId, CustomerId, Subject, Status, UpdatedAt)
    VALUES (N'T-1002', N'C-1002', N'Payment was declined', N'InProgress', '2026-12-02T09:15:00.000');

IF NOT EXISTS (SELECT 1 FROM dbo.Tickets WHERE TicketId = N'T-1003')
    INSERT INTO dbo.Tickets (TicketId, CustomerId, Subject, Status, UpdatedAt)
    VALUES (N'T-1003', N'C-1001', N'Unable to update profile', N'Resolved', '2026-12-01T16:45:00.000');

IF NOT EXISTS (SELECT 1 FROM dbo.TicketEvents WHERE EventId = N'evt-demo-1001')
    INSERT INTO dbo.TicketEvents (EventId, TicketId, CustomerId, Type, Status, Subject, OccurredAt, ReceivedAt)
    VALUES (N'evt-demo-1001', N'T-1001', N'C-1001', N'Created', N'Open', N'Customer cannot log in',
            '2026-12-02T08:30:00.000', '2026-12-02T08:30:01.000');

IF NOT EXISTS (SELECT 1 FROM dbo.TicketEvents WHERE EventId = N'evt-demo-1002')
    INSERT INTO dbo.TicketEvents (EventId, TicketId, CustomerId, Type, Status, Subject, OccurredAt, ReceivedAt)
    VALUES (N'evt-demo-1002', N'T-1002', N'C-1002', N'Created', N'Open', N'Payment was declined',
            '2026-12-02T09:00:00.000', '2026-12-02T09:00:01.000');

IF NOT EXISTS (SELECT 1 FROM dbo.TicketEvents WHERE EventId = N'evt-demo-1003')
    INSERT INTO dbo.TicketEvents (EventId, TicketId, CustomerId, Type, Status, Subject, OccurredAt, ReceivedAt)
    VALUES (N'evt-demo-1003', N'T-1002', N'C-1002', N'StatusChanged', N'InProgress', NULL,
            '2026-12-02T09:15:00.000', '2026-12-02T09:15:01.000');

IF NOT EXISTS (SELECT 1 FROM dbo.TicketEvents WHERE EventId = N'evt-demo-1004')
    INSERT INTO dbo.TicketEvents (EventId, TicketId, CustomerId, Type, Status, Subject, OccurredAt, ReceivedAt)
    VALUES (N'evt-demo-1004', N'T-1003', N'C-1001', N'Created', N'Open', N'Unable to update profile',
            '2026-12-01T16:00:00.000', '2026-12-01T16:00:01.000');

IF NOT EXISTS (SELECT 1 FROM dbo.TicketEvents WHERE EventId = N'evt-demo-1005')
    INSERT INTO dbo.TicketEvents (EventId, TicketId, CustomerId, Type, Status, Subject, OccurredAt, ReceivedAt)
    VALUES (N'evt-demo-1005', N'T-1003', N'C-1001', N'StatusChanged', N'Resolved', NULL,
            '2026-12-01T16:45:00.000', '2026-12-01T16:45:01.000');

INSERT INTO dbo.ProcessedEvents (EventId, ProcessedAt)
SELECT EventId, ReceivedAt
FROM dbo.TicketEvents AS e
WHERE e.EventId IN (N'evt-demo-1001', N'evt-demo-1002', N'evt-demo-1003', N'evt-demo-1004', N'evt-demo-1005')
  AND NOT EXISTS
  (
      SELECT 1
      FROM dbo.ProcessedEvents AS p
      WHERE p.EventId = e.EventId
  );

COMMIT TRANSACTION;
GO
