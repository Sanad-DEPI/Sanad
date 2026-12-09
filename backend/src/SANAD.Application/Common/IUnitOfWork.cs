namespace SANAD.Application.Common;

public interface IUnitOfWork
{
    Task<T> ExecuteInSerializableTransactionAsync<T>(
        Func<Task<T>> work,
        CancellationToken cancellationToken = default);
}
