namespace TeamTasks.Application.Abstractions;

public record SavedResponse(string RequestHash, int StatusCode, string? Location, string Body);

/// <summary>Idempotency-Key ile gelen isteklerin cevaplarını saklar. Metotlar transaction içinde çağrılmalıdır.</summary>
public interface IIdempotencyStore
{
    /// <summary>
    /// Anahtarı kullanıcı adına ayırır. Anahtar yeniyse null, daha önce kullanıldıysa saklanan cevabı döner.
    /// Aynı anahtarla işlenen başka bir istek varsa onun bitmesini bekler.
    /// </summary>
    Task<SavedResponse?> ReserveAsync(int userId, string key, string requestHash, CancellationToken cancellationToken = default);

    Task SaveResponseAsync(int userId, string key, SavedResponse response, CancellationToken cancellationToken = default);
}
