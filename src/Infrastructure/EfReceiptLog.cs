using Core.Abstraction;
using Infrastructure.Persistence;

namespace Infrastructure;

// Журнал надходжень: кожен POST /api/products/{id}/receive додає рядок у Batches (дочірня таблиця 1:N).
public sealed class EfReceiptLog(AppDbContext db, TimeProvider clock) : IReceiptLog
{
    public void Record(string productId, int amount)
    {
        db.Batches.Add(new BatchRow
        {
            ProductId = productId,
            Amount = amount,
            ReceivedAt = clock.GetUtcNow(),
        });
        db.SaveChanges();
    }
}
