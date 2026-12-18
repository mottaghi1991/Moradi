SET XACT_ABORT ON;
SET LOCK_TIMEOUT 5000;

BEGIN TRY
    BEGIN TRANSACTION;

    ALTER TABLE dbo.Settings ADD EnabledPaymentGateways nvarchar(500) NOT NULL
        CONSTRAINT DF_Settings_EnabledPaymentGateways DEFAULT (N'Zarinpal');

    INSERT INTO dbo.__EFMigrationsHistory (MigrationId, ProductVersion)
        VALUES (N'20261218120000_AddEnabledPaymentGateways', N'9.0.0');

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
