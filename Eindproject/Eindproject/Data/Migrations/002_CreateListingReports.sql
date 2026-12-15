IF OBJECT_ID(N'dbo.listing_reports', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.listing_reports
    (
        id int IDENTITY(1,1) NOT NULL,
        listing_id int NOT NULL,
        reporter_id int NOT NULL,
        reason nvarchar(20) NOT NULL,
        status nvarchar(20) NOT NULL
            CONSTRAINT DF_listing_reports_status DEFAULT N'pending',
        created_at datetime2 NOT NULL
            CONSTRAINT DF_listing_reports_created_at DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_listing_reports PRIMARY KEY (id),
        CONSTRAINT FK_listing_reports_reporter
            FOREIGN KEY (reporter_id) REFERENCES dbo.users(id) ON DELETE CASCADE,
        CONSTRAINT CK_listing_reports_reason
            CHECK (reason IN (N'scam', N'fake', N'offensive')),
        CONSTRAINT CK_listing_reports_status
            CHECK (status IN (N'pending', N'reviewed')),
        CONSTRAINT UQ_listing_reports_listing_reporter
            UNIQUE (listing_id, reporter_id)
    );
END;
