namespace Core.Abstraction;

// Лаб 11: журнал надходжень (аудит). Core лише описує контракт,
// реалізація з EF Core — у Infrastructure (EfReceiptLog → таблиця Batches).
public interface IReceiptLog
{
    void Record(string productId, int amount);
}
