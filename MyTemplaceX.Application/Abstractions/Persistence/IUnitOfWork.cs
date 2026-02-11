namespace MyTemplaceX.Application.Abstractions.Persistence
{
    public interface IUnitOfWork
    {
        Task ExecuteAsync(Func<Task> action, CancellationToken ct = default);
        Task CommitAsync(CancellationToken ct = default);
    }
}
