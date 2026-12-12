using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Booking.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddReadModels : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "ChangedByUserId",
                table: "AppointmentHistories",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.Sql("""
                CREATE VIEW dbo.vw_AppointmentDetails AS
                SELECT
                    a.Id            AS AppointmentId,
                    a.ProviderId,
                    a.CustomerId,
                    a.StartAt,
                    a.EndAt,
                    a.Status,
                    a.ServiceTitle,
                    a.Price,
                    c.FullName      AS CustomerName,
                    c.Email         AS CustomerEmail,
                    pu.FullName     AS ProviderName,
                    sp.Specialty    AS ProviderSpecialty
                FROM dbo.Appointments a
                INNER JOIN dbo.ApplicationUsers c  ON a.CustomerId = c.Id
                INNER JOIN dbo.ServiceProviders sp ON a.ProviderId = sp.Id
                INNER JOIN dbo.ApplicationUsers pu ON sp.UserId = pu.Id
                """);

            migrationBuilder.Sql("""
                CREATE PROCEDURE dbo.sp_CompleteExpiredAppointments
                    @completed INT OUTPUT
                AS
                BEGIN
                    SET NOCOUNT ON;

                    DECLARE @now DATETIME2 = SYSUTCDATETIME();
                    DECLARE @changed TABLE (Id UNIQUEIDENTIFIER);

                    -- Status 2 = Confirmed, 4 = Completed
                    UPDATE dbo.Appointments
                    SET Status = 4, UpdatedAt = @now
                    OUTPUT inserted.Id INTO @changed
                    WHERE Status = 2 AND EndAt < @now;

                    INSERT INTO dbo.AppointmentHistories
                        (Id, CreatedAt, AppointmentId, OldStatus, NewStatus, ChangedByUserId, Reason)
                    SELECT NEWID(), @now, Id, 2, 4, NULL, 'Auto-completed (appointment time passed)'
                    FROM @changed;

                    SELECT @completed = COUNT(*) FROM @changed;
                END
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE dbo.sp_CompleteExpiredAppointments");
            migrationBuilder.Sql("DROP VIEW dbo.vw_AppointmentDetails");

            migrationBuilder.AlterColumn<Guid>(
                name: "ChangedByUserId",
                table: "AppointmentHistories",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);
        }
    }
}