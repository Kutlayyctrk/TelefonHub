using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TT.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SyncSnapshotWithSubscriptionPlanLimits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Idempotent helper: add column only if it doesn't already exist
            void AddColumnIfNotExists(string table, string column, string typeSql, string defaultSql = "")
            {
                var defaultClause = string.IsNullOrEmpty(defaultSql) ? "" : $" CONSTRAINT [DF_{table}_{column}] DEFAULT {defaultSql}";
                migrationBuilder.Sql($@"
                    IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'{table}') AND name = N'{column}')
                    BEGIN
                        ALTER TABLE [{table}] ADD [{column}] {typeSql} NOT NULL{defaultClause};
                    END");
            }

            void AddNullableColumnIfNotExists(string table, string column, string typeSql)
            {
                migrationBuilder.Sql($@"
                    IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'{table}') AND name = N'{column}')
                    BEGIN
                        ALTER TABLE [{table}] ADD [{column}] {typeSql} NULL;
                    END");
            }

            // â”€â”€ Tenant: Plan limit columns â”€â”€
            AddColumnIfNotExists("Tenants", "MaxRepairs", "int", "0");
            AddColumnIfNotExists("Tenants", "MaxCustomers", "int", "0");
            AddColumnIfNotExists("Tenants", "MaxUsers", "int", "0");
            AddColumnIfNotExists("Tenants", "MaxDevices", "int", "0");

            // â”€â”€ Tenant: Feature flags â”€â”€
            AddColumnIfNotExists("Tenants", "HasReports", "bit", "0");
            AddColumnIfNotExists("Tenants", "HasDetailedReports", "bit", "0");
            AddColumnIfNotExists("Tenants", "HasExpenseManagement", "bit", "0");
            AddColumnIfNotExists("Tenants", "HasStaffRoles", "bit", "0");
            AddColumnIfNotExists("Tenants", "HasStaffGoals", "bit", "0");
            AddColumnIfNotExists("Tenants", "PrioritySupport", "bit", "0");

            // â”€â”€ Tenant: Monthly quotas (nullable) â”€â”€
            AddNullableColumnIfNotExists("Tenants", "MaxBarcodeLabels", "int");
            AddNullableColumnIfNotExists("Tenants", "MaxSMS", "int");
            AddNullableColumnIfNotExists("Tenants", "MaxPDFCatalogs", "int");

            // â”€â”€ Tenant: Usage tracking â”€â”€
            AddColumnIfNotExists("Tenants", "CurrentRepairsThisMonth", "int", "0");
            AddColumnIfNotExists("Tenants", "CurrentBarcodesThisMonth", "int", "0");
            AddColumnIfNotExists("Tenants", "CurrentSMSThisMonth", "int", "0");
            AddColumnIfNotExists("Tenants", "CurrentPDFsThisMonth", "int", "0");
            AddNullableColumnIfNotExists("Tenants", "UsageResetDate", "datetime2");

            // â”€â”€ Tenant: FK column â”€â”€
            AddNullableColumnIfNotExists("Tenants", "SubscriptionPlanDefinitionId", "int");

            // â”€â”€ Repairs: Widen DevicePassword for encryption â”€â”€
            migrationBuilder.Sql(@"
                IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'Repairs') AND name = N'DevicePassword' AND max_length = 100)
                BEGIN
                    ALTER TABLE [Repairs] ALTER COLUMN [DevicePassword] nvarchar(500) NULL;
                END");

            // â”€â”€ SubscriptionPlanDefinitions table â”€â”€
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = N'SubscriptionPlanDefinitions')
                BEGIN
                    CREATE TABLE [SubscriptionPlanDefinitions] (
                        [Id] int NOT NULL IDENTITY(1,1),
                        [PlanType] int NOT NULL,
                        [Name] nvarchar(50) NOT NULL,
                        [DisplayName] nvarchar(100) NOT NULL,
                        [MonthlyPrice] decimal(18,2) NOT NULL,
                        [YearlyPrice] decimal(18,2) NOT NULL,
                        [MaxUsers] int NOT NULL,
                        [MaxCustomers] int NOT NULL,
                        [MaxRepairs] int NOT NULL,
                        [MaxDevices] int NOT NULL,
                        [HasReports] bit NOT NULL,
                        [HasDetailedReports] bit NOT NULL,
                        [HasExpenseManagement] bit NOT NULL,
                        [HasStaffRoles] bit NOT NULL,
                        [HasStaffGoals] bit NOT NULL,
                        [PrioritySupport] bit NOT NULL,
                        [MaxBarcodeLabels] int NULL,
                        [MaxSMS] int NULL,
                        [MaxPDFCatalogs] int NULL,
                        [CreatedDate] datetime2 NOT NULL,
                        [UpdatedDate] datetime2 NULL,
                        [PassiveDate] datetime2 NULL,
                        [Status] int NOT NULL,
                        CONSTRAINT [PK_SubscriptionPlanDefinitions] PRIMARY KEY ([Id])
                    );
                END");

            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SubscriptionPlanDefinitions_PlanType' AND object_id = OBJECT_ID(N'SubscriptionPlanDefinitions'))
                BEGIN
                    CREATE UNIQUE INDEX [IX_SubscriptionPlanDefinitions_PlanType] ON [SubscriptionPlanDefinitions] ([PlanType]);
                END");

            // â”€â”€ Seed plan definitions (only if empty) â”€â”€
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT 1 FROM [SubscriptionPlanDefinitions])
                BEGIN
                    SET IDENTITY_INSERT [SubscriptionPlanDefinitions] ON;
                    INSERT INTO [SubscriptionPlanDefinitions] ([Id],[PlanType],[Name],[DisplayName],[MonthlyPrice],[YearlyPrice],[MaxUsers],[MaxCustomers],[MaxRepairs],[MaxDevices],[HasReports],[HasDetailedReports],[HasExpenseManagement],[HasStaffRoles],[HasStaffGoals],[PrioritySupport],[MaxBarcodeLabels],[MaxSMS],[MaxPDFCatalogs],[CreatedDate],[Status])
                    VALUES
                        (1,1,N'Basic',N'Temel Plan',349,3000,1,100,25,0,0,0,0,0,0,0,NULL,NULL,NULL,'2025-01-01T00:00:00',0),
                        (2,2,N'Pro',N'Profesyonel Plan',529,4000,3,0,0,0,1,0,1,1,0,0,50,25,10,'2025-01-01T00:00:00',0),
                        (3,3,N'Enterprise',N'Kurumsal Plan',999,5500,0,0,0,0,1,1,1,1,1,1,0,0,0,'2025-01-01T00:00:00',0);
                    SET IDENTITY_INSERT [SubscriptionPlanDefinitions] OFF;
                END");

            // â”€â”€ Tenant FK index + constraint â”€â”€
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Tenants_SubscriptionPlanDefinitionId' AND object_id = OBJECT_ID(N'Tenants'))
                BEGIN
                    CREATE INDEX [IX_Tenants_SubscriptionPlanDefinitionId] ON [Tenants] ([SubscriptionPlanDefinitionId]);
                END");

            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Tenants_SubscriptionPlanDefinitions_SubscriptionPlanDefinitionId')
                BEGIN
                    ALTER TABLE [Tenants] ADD CONSTRAINT [FK_Tenants_SubscriptionPlanDefinitions_SubscriptionPlanDefinitionId]
                        FOREIGN KEY ([SubscriptionPlanDefinitionId]) REFERENCES [SubscriptionPlanDefinitions]([Id]) ON DELETE SET NULL;
                END");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Tenants_SubscriptionPlanDefinitions_SubscriptionPlanDefinitionId",
                table: "Tenants");

            migrationBuilder.DropTable(
                name: "SubscriptionPlanDefinitions");

            migrationBuilder.DropIndex(
                name: "IX_Tenants_SubscriptionPlanDefinitionId",
                table: "Tenants");

            migrationBuilder.DropColumn(name: "MaxRepairs", table: "Tenants");
            migrationBuilder.DropColumn(name: "MaxCustomers", table: "Tenants");
            migrationBuilder.DropColumn(name: "MaxUsers", table: "Tenants");
            migrationBuilder.DropColumn(name: "MaxDevices", table: "Tenants");
            migrationBuilder.DropColumn(name: "HasReports", table: "Tenants");
            migrationBuilder.DropColumn(name: "HasDetailedReports", table: "Tenants");
            migrationBuilder.DropColumn(name: "HasExpenseManagement", table: "Tenants");
            migrationBuilder.DropColumn(name: "HasStaffRoles", table: "Tenants");
            migrationBuilder.DropColumn(name: "HasStaffGoals", table: "Tenants");
            migrationBuilder.DropColumn(name: "PrioritySupport", table: "Tenants");
            migrationBuilder.DropColumn(name: "MaxBarcodeLabels", table: "Tenants");
            migrationBuilder.DropColumn(name: "MaxSMS", table: "Tenants");
            migrationBuilder.DropColumn(name: "MaxPDFCatalogs", table: "Tenants");
            migrationBuilder.DropColumn(name: "CurrentRepairsThisMonth", table: "Tenants");
            migrationBuilder.DropColumn(name: "CurrentBarcodesThisMonth", table: "Tenants");
            migrationBuilder.DropColumn(name: "CurrentSMSThisMonth", table: "Tenants");
            migrationBuilder.DropColumn(name: "CurrentPDFsThisMonth", table: "Tenants");
            migrationBuilder.DropColumn(name: "UsageResetDate", table: "Tenants");
            migrationBuilder.DropColumn(name: "SubscriptionPlanDefinitionId", table: "Tenants");

            migrationBuilder.AlterColumn<string>(
                name: "DevicePassword",
                table: "Repairs",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500,
                oldNullable: true);
        }
    }
}
