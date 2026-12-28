using Microsoft.AspNetCore.Diagnostics;
using TeamTasks.Api.CurrentUser;
using TeamTasks.Application.Exceptions;
using TeamTasks.Domain.Exceptions;

namespace TeamTasks.Api.Errors;

/// <summary>Reddedilen istekleri tek biçimde (ProblemDetails + code) cevaba çevirir.</summary>
public class DomainExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not DomainException domainException)
            return ValueTask.FromResult(false);

        httpContext.Response.StatusCode = domainException switch
        {
            InvalidRequestException => StatusCodes.Status400BadRequest,
            UnknownUserException => StatusCodes.Status401Unauthorized,
            ActionForbiddenException => StatusCodes.Status403Forbidden,
            NotFoundException => StatusCodes.Status404NotFound,
            _ => StatusCodes.Status409Conflict
        };

        return problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails =
            {
                Detail = domainException.Message,
                Extensions = { ["code"] = domainException.Code }
            }
        });
    }
}
