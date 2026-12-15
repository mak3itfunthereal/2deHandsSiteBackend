IF OBJECT_ID(N'dbo.identity_documents', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.identity_documents
    (
        user_id int NOT NULL,
        document_data varbinary(max) NULL,
        content_type nvarchar(32) NOT NULL,
        status nvarchar(20) NOT NULL
            CONSTRAINT DF_identity_documents_status DEFAULT N'pending',
        uploaded_at datetime2 NOT NULL
            CONSTRAINT DF_identity_documents_uploaded_at DEFAULT SYSUTCDATETIME(),
        reviewed_at datetime2 NULL,
        CONSTRAINT PK_identity_documents PRIMARY KEY (user_id),
        CONSTRAINT FK_identity_documents_users
            FOREIGN KEY (user_id) REFERENCES dbo.users(id) ON DELETE CASCADE,
        CONSTRAINT CK_identity_documents_status
            CHECK (status IN (N'pending', N'verified', N'rejected')),
        CONSTRAINT CK_identity_documents_retention
            CHECK (
                (status = N'pending' AND document_data IS NOT NULL AND reviewed_at IS NULL)
                OR
                (status IN (N'verified', N'rejected') AND document_data IS NULL AND reviewed_at IS NOT NULL)
            )
    );
END;
