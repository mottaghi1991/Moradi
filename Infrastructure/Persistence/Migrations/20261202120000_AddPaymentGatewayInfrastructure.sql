SET XACT_ABORT ON;
SET LOCK_TIMEOUT 5000;

BEGIN TRY
    BEGIN TRANSACTION;

    ALTER TABLE dbo.Settings ADD ActivePaymentGateway nvarchar(50) NOT NULL
        CONSTRAINT DF_Settings_ActivePaymentGateway DEFAULT (N'Zarinpal');

    CREATE TABLE dbo.PaymentTransactions (
        Id uniqueidentifier NOT NULL CONSTRAINT PK_PaymentTransactions PRIMARY KEY,
        OrderType int NOT NULL,
        OrderId int NOT NULL,
        Gateway nvarchar(50) NOT NULL,
        Amount decimal(18,2) NOT NULL,
        GatewayToken nvarchar(256) NULL,
        ReferenceId nvarchar(256) NULL,
        Status int NOT NULL,
        CreatedAtUtc datetime2 NOT NULL,
        VerifiedAtUtc datetime2 NULL
    );

    CREATE INDEX IX_PaymentTransactions_OrderType_OrderId
        ON dbo.PaymentTransactions (OrderType, OrderId);
    CREATE UNIQUE INDEX IX_PaymentTransactions_Gateway_GatewayToken
        ON dbo.PaymentTransactions (Gateway, GatewayToken)
        WHERE GatewayToken IS NOT NULL;

    INSERT INTO dbo.__EFMigrationsHistory (MigrationId, ProductVersion)
        VALUES (N'20261202120000_AddPaymentGatewayInfrastructure', N'9.0.0');

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
