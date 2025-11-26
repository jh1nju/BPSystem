using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BPSystem.Migrations
{
    public partial class BillingSchema : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {

            migrationBuilder.Sql(@"
IF EXISTS (
    SELECT 1 FROM sys.foreign_keys
    WHERE name = N'FK_PaymentMethod_AspNetUsers_UserId'
      AND parent_object_id = OBJECT_ID(N'dbo.PaymentMethod')
)
BEGIN
    ALTER TABLE dbo.PaymentMethod DROP CONSTRAINT FK_PaymentMethod_AspNetUsers_UserId;
END
");

            migrationBuilder.Sql(@"
DECLARE @defName sysname;

IF COL_LENGTH('dbo.PaymentMethod', 'CardNumber') IS NOT NULL
BEGIN
    SELECT @defName = dc.name
    FROM sys.default_constraints dc
    JOIN sys.columns c ON dc.parent_object_id = c.object_id AND dc.parent_column_id = c.column_id
    WHERE c.object_id = OBJECT_ID('dbo.PaymentMethod') AND c.name = 'CardNumber';
    IF @defName IS NOT NULL EXEC('ALTER TABLE dbo.PaymentMethod DROP CONSTRAINT [' + @defName + ']');
    ALTER TABLE dbo.PaymentMethod DROP COLUMN CardNumber;
END

IF COL_LENGTH('dbo.PaymentMethod', 'ExpiryDate') IS NOT NULL
BEGIN
    SELECT @defName = dc.name
    FROM sys.default_constraints dc
    JOIN sys.columns c ON dc.parent_object_id = c.object_id AND dc.parent_column_id = c.column_id
    WHERE c.object_id = OBJECT_ID('dbo.PaymentMethod') AND c.name = 'ExpiryDate';
    IF @defName IS NOT NULL EXEC('ALTER TABLE dbo.PaymentMethod DROP CONSTRAINT [' + @defName + ']');
    ALTER TABLE dbo.PaymentMethod DROP COLUMN ExpiryDate;
END

IF COL_LENGTH('dbo.PaymentMethod', 'MethodType') IS NOT NULL
BEGIN
    SELECT @defName = dc.name
    FROM sys.default_constraints dc
    JOIN sys.columns c ON dc.parent_object_id = c.object_id AND dc.parent_column_id = c.column_id
    WHERE c.object_id = OBJECT_ID('dbo.PaymentMethod') AND c.name = 'MethodType';
    IF @defName IS NOT NULL EXEC('ALTER TABLE dbo.PaymentMethod DROP CONSTRAINT [' + @defName + ']');
    ALTER TABLE dbo.PaymentMethod DROP COLUMN MethodType;
END
");

            migrationBuilder.Sql(@"
IF COL_LENGTH('dbo.PaymentMethod', 'Notes') IS NULL
BEGIN
    ALTER TABLE dbo.PaymentMethod ADD Notes NVARCHAR(MAX) NULL;
END

IF COL_LENGTH('dbo.PaymentMethod', 'ProviderName') IS NOT NULL
BEGIN
    EXEC sp_executesql N'
        UPDATE dbo.PaymentMethod
        SET Notes = ProviderName
        WHERE (Notes IS NULL OR LTRIM(RTRIM(Notes)) = '''')
          AND ProviderName IS NOT NULL;
    ';

    DECLARE @defNameProv sysname;
    SELECT @defNameProv = dc.name
    FROM sys.default_constraints dc
    JOIN sys.columns c ON dc.parent_object_id = c.object_id AND dc.parent_column_id = c.column_id
    WHERE c.object_id = OBJECT_ID('dbo.PaymentMethod') AND c.name = 'ProviderName';

    IF @defNameProv IS NOT NULL
        EXEC('ALTER TABLE dbo.PaymentMethod DROP CONSTRAINT [' + @defNameProv + ']');

    ALTER TABLE dbo.PaymentMethod DROP COLUMN ProviderName;
END
");

            migrationBuilder.Sql(@"
IF COL_LENGTH('dbo.PaymentMethod', 'ExpYear') IS NULL
BEGIN
    ALTER TABLE dbo.PaymentMethod ADD ExpYear INT NULL;
END

IF COL_LENGTH('dbo.PaymentMethod', 'Cvc') IS NOT NULL
BEGIN
    EXEC sp_executesql N'
        UPDATE dbo.PaymentMethod
        SET ExpYear = Cvc
        WHERE ExpYear IS NULL AND Cvc IS NOT NULL;
    ';

    DECLARE @defNameCvc sysname;
    SELECT @defNameCvc = dc.name
    FROM sys.default_constraints dc
    JOIN sys.columns c ON dc.parent_object_id = c.object_id AND dc.parent_column_id = c.column_id
    WHERE c.object_id = OBJECT_ID('dbo.PaymentMethod') AND c.name = 'Cvc';

    IF @defNameCvc IS NOT NULL
        EXEC('ALTER TABLE dbo.PaymentMethod DROP CONSTRAINT [' + @defNameCvc + ']');

    ALTER TABLE dbo.PaymentMethod DROP COLUMN Cvc;
END
");

            migrationBuilder.Sql(@"
IF COL_LENGTH('dbo.PaymentMethod','CardBrand') IS NULL
    ALTER TABLE dbo.PaymentMethod ADD CardBrand NVARCHAR(50) NULL;
IF COL_LENGTH('dbo.PaymentMethod','CreatedAt') IS NULL
    ALTER TABLE dbo.PaymentMethod ADD CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_PaymentMethod_CreatedAt DEFAULT (SYSUTCDATETIME());
IF COL_LENGTH('dbo.PaymentMethod','DisplayName') IS NULL
    ALTER TABLE dbo.PaymentMethod ADD DisplayName NVARCHAR(200) NOT NULL CONSTRAINT DF_PaymentMethod_DisplayName DEFAULT('');
IF COL_LENGTH('dbo.PaymentMethod','ExpMonth') IS NULL
    ALTER TABLE dbo.PaymentMethod ADD ExpMonth INT NULL;
IF COL_LENGTH('dbo.PaymentMethod','Last4') IS NULL
    ALTER TABLE dbo.PaymentMethod ADD Last4 NVARCHAR(4) NULL;
IF COL_LENGTH('dbo.PaymentMethod','PayPalEmail') IS NULL
    ALTER TABLE dbo.PaymentMethod ADD PayPalEmail NVARCHAR(200) NULL;
IF COL_LENGTH('dbo.PaymentMethod','PayPalPayerId') IS NULL
    ALTER TABLE dbo.PaymentMethod ADD PayPalPayerId NVARCHAR(200) NULL;
IF COL_LENGTH('dbo.PaymentMethod','Provider') IS NULL
    ALTER TABLE dbo.PaymentMethod ADD Provider INT NOT NULL CONSTRAINT DF_PaymentMethod_Provider DEFAULT(0);
IF COL_LENGTH('dbo.PaymentMethod','ProviderToken') IS NULL
    ALTER TABLE dbo.PaymentMethod ADD ProviderToken NVARCHAR(400) NOT NULL CONSTRAINT DF_PaymentMethod_ProviderToken DEFAULT('');
");

            // --- NEW USERID ALTER BLOCK (index-aware) ---
            migrationBuilder.Sql(@"
IF COL_LENGTH('dbo.PaymentMethod','UserId') IS NOT NULL
BEGIN
    DECLARE @nullable BIT = (
        SELECT CASE WHEN c.is_nullable = 1 THEN 1 ELSE 0 END
        FROM sys.columns c
        WHERE c.object_id = OBJECT_ID('dbo.PaymentMethod') AND c.name = 'UserId'
    );

    IF @nullable = 1
    BEGIN
        -- Ensure no NULLs remain (choose appropriate real Id in production)
        UPDATE dbo.PaymentMethod SET UserId = '6554eb81-f7c4-4fed-9b7f-54d6b21dbf12'
        WHERE UserId IS NULL;

        -- Drop index if it exists
        IF EXISTS (
            SELECT 1 FROM sys.indexes 
            WHERE name = 'IX_PaymentMethod_UserId' 
              AND object_id = OBJECT_ID('dbo.PaymentMethod')
        )
        BEGIN
            DROP INDEX IX_PaymentMethod_UserId ON dbo.PaymentMethod;
        END

        ALTER TABLE dbo.PaymentMethod ALTER COLUMN UserId NVARCHAR(450) NOT NULL;

        -- Recreate index (non-unique; adjust if needed)
        CREATE INDEX IX_PaymentMethod_UserId ON dbo.PaymentMethod(UserId);
    END
END
");

            // Recreate FK only if missing
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM sys.objects WHERE object_id = OBJECT_ID(N'dbo.AspNetUsers') AND type = 'U')
AND NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys
    WHERE name = N'FK_PaymentMethod_AspNetUsers_UserId'
      AND parent_object_id = OBJECT_ID(N'dbo.PaymentMethod')
)
BEGIN
    ALTER TABLE dbo.PaymentMethod
    ADD CONSTRAINT FK_PaymentMethod_AspNetUsers_UserId
    FOREIGN KEY (UserId) REFERENCES dbo.AspNetUsers(Id) ON DELETE CASCADE;
END
");

            // Identity column length changes
            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "AspNetUserTokens",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(128)",
                oldMaxLength: 128);

            migrationBuilder.AlterColumn<string>(
                name: "LoginProvider",
                table: "AspNetUserTokens",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(128)",
                oldMaxLength: 128);

            migrationBuilder.AlterColumn<string>(
                name: "ProviderKey",
                table: "AspNetUserLogins",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(128)",
                oldMaxLength: 128);

            migrationBuilder.AlterColumn<string>(
                name: "LoginProvider",
                table: "AspNetUserLogins",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(128)",
                oldMaxLength: 128);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}