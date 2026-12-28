namespace TeamTasks.Application.Abstractions;

public interface IRepository<T> where T : class
{
    Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Kaydı transaction bitene kadar kilitler. Aynı kaydı kilitlemek isteyen başka bir istek sırasını bekler.
    /// Yalnızca <see cref="IUnitOfWork.InTransactionAsync"/> içinde anlamlıdır.
    /// </summary>
    Task LockAsync(int id, CancellationToken cancellationToken = default);

    void Add(T entity);
    void Remove(T entity);
}
