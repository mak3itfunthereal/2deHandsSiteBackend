IF OBJECT_ID(N'dbo.listing_reports', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'dbo.listing_reports', N'review_message') IS NULL
    BEGIN
        ALTER TABLE dbo.listing_reports
            ADD review_message nvarchar(1000) NULL;
    END;

    IF COL_LENGTH(N'dbo.listing_reports', N'review_email_sent') IS NULL
    BEGIN
        ALTER TABLE dbo.listing_reports
            ADD review_email_sent bit NOT NULL
                CONSTRAINT DF_listing_reports_review_email_sent DEFAULT (0);
    END;
END;
