namespace TeamTasks.Application.Abstractions;

public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>İşlemi tek transaction içinde çalıştırır; hata çıkarsa hiçbir değişiklik kalmaz.</summary>
    Task<T> InTransactionAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken = default);
}
