using Microsoft.Data.SqlClient;

namespace NSRetail.Web.Api.Core;

/// <summary>
/// The cloud database, which the counters use. Only a few Admin actions need it. The rest of the web app works without it,
/// so a missing or unreachable cloud database is an ordinary message.
/// </summary>
public class CloudDatabase(IConfiguration configuration, ILogger<CloudDatabase> logger)
{
    public async Task<SqlConnection> OpenAsync()
    {
        if (configuration.GetConnectionString("Cloud") is not { Length: > 0 } connectionString)
            throw new UserException("The cloud database is not set up for the web app yet. Use the Windows app for this until then.", 409);
        var connection = new SqlConnection(connectionString);
        try
        {
            await connection.OpenAsync();
            return connection;
        }
        catch (SqlException exception)
        {
            await connection.DisposeAsync();
            logger.LogError(exception, "The cloud database cannot be opened");
            throw new UserException("The cloud database cannot be reached. Try again in a moment.", 409);
        }
    }
}
