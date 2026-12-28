using System.Runtime.ExceptionServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;
using TeamTasks.Api.CurrentUser;
using TeamTasks.Application.Abstractions;
using TeamTasks.Application.Exceptions;
using TeamTasks.Domain.Exceptions;

namespace TeamTasks.Api.Idempotency;

/// <summary>
/// Kayıt oluşturan isteklerde Idempotency-Key başlığını uygular: aynı anahtarla tekrarlanan istek
/// yeni kayıt oluşturmaz, ilk cevabı geri alır. Başlık gönderilmezse istek normal çalışır.
/// </summary>
public class IdempotencyFilter(
    IIdempotencyStore store, IUnitOfWork unitOfWork, IOptions<JsonOptions> jsonOptions) : IAsyncActionFilter
{
    public const string HeaderName = "Idempotency-Key";
    public const string ReplayedHeaderName = "Idempotency-Replayed";
    private const int MaxKeyLength = 100;

    private readonly JsonSerializerOptions _json = jsonOptions.Value.JsonSerializerOptions;

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var key = context.HttpContext.Request.Headers[HeaderName].ToString();
        if (key.Length == 0)
        {
            await next();
            return;
        }

        if (key.Length > MaxKeyLength)
            throw new InvalidRequestException("invalid_idempotency_key", $"{HeaderName} en fazla {MaxKeyLength} karakter olabilir.");

        var userId = context.HttpContext.GetCurrentUser().Id;
        var requestHash = HashRequest(context);
        var cancellationToken = context.HttpContext.RequestAborted;

        // Anahtar ile oluşturulan kayıt aynı transaction'da yazılır: ya ikisi de kalır ya hiçbiri.
        var saved = await unitOfWork.InTransactionAsync(async () =>
        {
            var existing = await store.ReserveAsync(userId, key, requestHash, cancellationToken);
            if (existing is not null)
                return existing;

            var executed = await next();
            // İstek reddedildiyse transaction geri alınsın; aynı anahtar düzeltilmiş istekle yeniden kullanılabilir.
            if (executed.Exception is not null)
                ExceptionDispatchInfo.Throw(executed.Exception);

            var result = (CreatedResult)executed.Result!;
            var body = JsonSerializer.Serialize(result.Value, _json);
            await store.SaveResponseAsync(
                userId, key, new SavedResponse(requestHash, result.StatusCode!.Value, result.Location, body), cancellationToken);
            return null;
        }, cancellationToken);

        if (saved is not null)
            Replay(context, saved, requestHash);
    }

    private static void Replay(ActionExecutingContext context, SavedResponse saved, string requestHash)
    {
        if (saved.RequestHash != requestHash)
            throw new RuleViolationException("idempotency_key_reused", $"Bu {HeaderName} daha önce farklı bir istekle kullanıldı.");

        var headers = context.HttpContext.Response.Headers;
        headers[ReplayedHeaderName] = "true";
        headers.Location = saved.Location;
        context.Result = new ContentResult
        {
            StatusCode = saved.StatusCode,
            ContentType = "application/json; charset=utf-8",
            Content = saved.Body
        };
    }

    private string HashRequest(ActionExecutingContext context)
    {
        var request = context.HttpContext.Request;
        var arguments = context.ActionArguments.Values.Where(value => value is not CancellationToken);
        var text = $"{request.Method} {request.Path} {JsonSerializer.Serialize(arguments, _json)}";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }
}
