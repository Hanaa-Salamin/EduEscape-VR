using System.Net.Sockets;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace EduEscape.Api.Data;

/// <summary>
/// Applies migrations at startup. The database container can still be starting when the API starts,
/// so connection failures are retried instead of crashing the API (no manual restart needed).
/// Other errors (e.g. a broken migration) are not hidden: they are thrown immediately.
/// </summary>
public static class DatabaseStartup
{
    private const int MaxAttempts = 20;
    private static readonly TimeSpan Delay = TimeSpan.FromSeconds(3);

    public static async Task MigrateWithRetryAsync(AppDbContext db, ILogger logger)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await db.Database.MigrateAsync();
                return;
            }
            catch (Exception ex) when (attempt < MaxAttempts && IsConnectionProblem(ex))
            {
                logger.LogWarning("Database not ready (attempt {Attempt}/{Max}). Retrying...", attempt, MaxAttempts);
                await Task.Delay(Delay);
            }
        }
    }

    private static bool IsConnectionProblem(Exception ex)
    {
        for (var e = ex; e is not null; e = e.InnerException!)
            if (e is SocketException or MySqlException { ErrorCode: MySqlErrorCode.UnableToConnectToHost })
                return true;
        return false;
    }
}
