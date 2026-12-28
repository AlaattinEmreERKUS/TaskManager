using Microsoft.AspNetCore.Mvc.Filters;
using TeamTasks.Application.Abstractions;
using TeamTasks.Domain;

namespace TeamTasks.Api.CurrentUser;

/// <summary>
/// İsteği yapan kullanıcıyı X-User-Id başlığından bulur. Bütün controller'lara uygulanır;
/// başlık yoksa veya kullanıcı bulunamazsa istek controller'a ulaşmadan 401 ile reddedilir.
/// </summary>
public class CurrentUserFilter(IRepository<User> users) : IAsyncAuthorizationFilter
{
    public const string HeaderName = "X-User-Id";

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var httpContext = context.HttpContext;

        if (!int.TryParse(httpContext.Request.Headers[HeaderName], out var userId))
            throw new UnknownUserException($"{HeaderName} başlığında kullanıcı numarası gönderilmelidir.");

        var user = await users.GetByIdAsync(userId, httpContext.RequestAborted)
            ?? throw new UnknownUserException($"{userId} numaralı kullanıcı bulunamadı.");

        httpContext.Items[HeaderName] = user;
    }
}

public static class CurrentUserExtensions
{
    public static User GetCurrentUser(this HttpContext httpContext) =>
        (User)httpContext.Items[CurrentUserFilter.HeaderName]!;
}
