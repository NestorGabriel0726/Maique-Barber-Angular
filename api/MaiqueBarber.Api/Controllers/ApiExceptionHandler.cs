using MaiqueBarber.Api.Data.Repositories;
using MaiqueBarber.Api.Services;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace MaiqueBarber.Api.Controllers;

public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is ApiException api)
        {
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

        // Conflito de serialização/concorrência que escapou do serviço → 409 (não 500).
        if (ConflitoPersistencia.EhConcorrencia(exception))
        {
            logger.LogWarning(exception, "Conflito de concorrência na API.");
            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "O agendamento foi alterado por outra operação. Tente novamente.",
                Detail = "O agendamento foi alterado por outra operação. Tente novamente."
            };
            problem.Extensions["mensagem"] = problem.Detail;
            httpContext.Response.StatusCode = StatusCodes.Status409Conflict;
            await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
            return true;
        }

        logger.LogError(exception, "Erro não tratado na API.");
        return false;
    }
}
