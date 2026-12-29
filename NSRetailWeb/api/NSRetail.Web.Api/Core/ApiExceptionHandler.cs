using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Data.SqlClient;

namespace NSRetail.Web.Api.Core;

/// <summary>An error whose message is meant for the user.</summary>
public class UserException(string message, int status = 400) : Exception(message)
{
    public int Status { get; } = status;
}

public class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        if (context.RequestAborted.IsCancellationRequested) return true;

        var (status, message) = exception switch
        {
            UserException user => (user.Status, user.Message),
            BadHttpRequestException bad => (bad.StatusCode, "The request is not valid."),
            // Errors raised by the stored procedures themselves are written for the user.
            SqlException { Number: >= 50000 } sql => (422, sql.Message),
            SqlException { Number: -2 } => (504, "The database took too long to answer. Try a shorter period or fewer branches."),
            _ => (500, "Something went wrong on the server. The details are in the server log.")
        };
        if (status >= 500) logger.LogError(exception, "Request failed: {Path}", context.Request.Path);

        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(new ErrorResponse(message), cancellationToken);
        return true;
    }
}
