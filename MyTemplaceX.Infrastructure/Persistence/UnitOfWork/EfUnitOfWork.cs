using MyTemplaceX.Application.Abstractions.Persistence;
using Microsoft.EntityFrameworkCore.Storage;

namespace MyTemplaceX.Infrastructure.Persistence.UnitOfWork
{
    public sealed class EfUnitOfWork(ApplicationDbContext db) : IUnitOfWork
    {
        public async Task ExecuteAsync(Func<Task> action, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(action);
            await using IDbContextTransaction tx = await db.Database.BeginTransactionAsync(ct);

            try
            {
                await action();
                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
            }
            catch
            {
                await tx.RollbackAsync(ct);
                throw;
            }
        }

        public async Task CommitAsync(CancellationToken ct = default)
        {
            await db.SaveChangesAsync(ct);
        }
    }
}
