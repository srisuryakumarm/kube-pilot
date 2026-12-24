using System.Data;
using Microsoft.EntityFrameworkCore;
using KubePilot.Application.Interfaces;

namespace KubePilot.Infrastructure.Persistence;

public sealed class DatabaseHealthProbe(KubePilotDbContext dbContext) : IDatabaseHealthProbe
{
    public async Task<(bool IsReady, string Message)> CheckReadinessAsync(CancellationToken cancellationToken)
    {
        try
        {
            var canConnect = await dbContext.Database.CanConnectAsync(cancellationToken);
            if (!canConnect)
            {
                return (false, "Cannot connect to PostgreSQL database.");
            }

            var connection = dbContext.Database.GetDbConnection();
            var shouldClose = connection.State != ConnectionState.Open;
            if (shouldClose)
            {
                await connection.OpenAsync(cancellationToken);
            }

            try
            {
                await using var cmd = connection.CreateCommand();
                cmd.CommandText = "SELECT COUNT(*) FROM pilot.schema_migrations;";
                var result = await cmd.ExecuteScalarAsync(cancellationToken);
                var migrationCount = Convert.ToInt64(result, System.Globalization.CultureInfo.InvariantCulture);

                return migrationCount > 0
                    ? (true, $"PostgreSQL ready ({migrationCount} migration(s) applied in pilot schema).")
                    : (false, "pilot.schema_migrations is empty. Run scripts.sql before serving traffic.");
            }
            finally
            {
                if (shouldClose && connection.State == ConnectionState.Open)
                {
                    await connection.CloseAsync();
                }
            }
        }
        catch (Exception ex)
        {
            return (false, $"Database readiness check failed: {ex.Message}");
        }
    }
}
