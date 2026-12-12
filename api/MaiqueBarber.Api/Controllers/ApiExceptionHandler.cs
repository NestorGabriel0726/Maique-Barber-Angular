using MaiqueBarber.Api.Services;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace MaiqueBarber.Api.Controllers;

public sealed class ApiExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not ApiException api)
            return false;

        var problem = new ProblemDetails
        {
            Status = api.Status,
            Title = api.Message,
            Detail = api.Message
        };
        problem.Extensions["mensagem"] = api.Message;
        httpContext.Response.StatusCode = api.Status;
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
        return true;
    }
}
