USE [Voicespin];
GO

IF OBJECT_ID(N'dbo.Tickets', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Tickets
    (
        TicketId   nvarchar(100)  NOT NULL,
        CustomerId nvarchar(100)  NULL,
        Subject    nvarchar(500)  NULL,
        Status     nvarchar(50)   NOT NULL,
        UpdatedAt datetime2(3)   NOT NULL,

        CONSTRAINT PK_Tickets PRIMARY KEY (TicketId),
        CONSTRAINT CK_Tickets_Status CHECK (Status IN (N'Open', N'InProgress', N'Resolved'))
    );
END;
GO

IF OBJECT_ID(N'dbo.TicketEvents', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TicketEvents
    (
        EventId    nvarchar(100) NOT NULL,
        TicketId   nvarchar(100) NOT NULL,
        CustomerId nvarchar(100) NULL,
        Type       nvarchar(50)  NOT NULL,
        Status     nvarchar(50)  NULL,
        Subject    nvarchar(500) NULL,
        OccurredAt datetime2(3)  NOT NULL,
        ReceivedAt datetime2(3)  NOT NULL
            CONSTRAINT DF_TicketEvents_ReceivedAt DEFAULT (SYSUTCDATETIME()),

        CONSTRAINT PK_TicketEvents PRIMARY KEY (EventId),
        CONSTRAINT FK_TicketEvents_Tickets FOREIGN KEY (TicketId)
            REFERENCES dbo.Tickets (TicketId),
        CONSTRAINT CK_TicketEvents_Type CHECK (Type IN (N'Created', N'StatusChanged')),
        CONSTRAINT CK_TicketEvents_Status CHECK (Status IS NULL OR Status IN (N'Open', N'InProgress', N'Resolved'))
    );
END;
GO

IF OBJECT_ID(N'dbo.ProcessedEvents', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ProcessedEvents
    (
        EventId     nvarchar(100) NOT NULL,
        ProcessedAt datetime2(3)  NOT NULL
            CONSTRAINT DF_ProcessedEvents_ProcessedAt DEFAULT (SYSUTCDATETIME()),

        CONSTRAINT PK_ProcessedEvents PRIMARY KEY (EventId),
        CONSTRAINT FK_ProcessedEvents_TicketEvents FOREIGN KEY (EventId)
            REFERENCES dbo.TicketEvents (EventId)
    );
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = N'IX_Tickets_CustomerId_UpdatedAt'
      AND object_id = OBJECT_ID(N'dbo.Tickets')
)
BEGIN
    CREATE INDEX IX_Tickets_CustomerId_UpdatedAt
        ON dbo.Tickets (CustomerId, UpdatedAt DESC);
END;
GO
