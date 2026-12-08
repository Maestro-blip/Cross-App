namespace Infrastructure.Persistence;

// Партія надходження (дочірня сторона зв'язку 1:N).
// Незмінний аудит: пишеться лише операцією receive; звичайний PUT партій не створює,
// а видача (issue) зменшує ProductRow.Quantity, не видаляючи записів журналу.
public sealed class BatchRow
{
    public int Id { get; set; }                     // int-ключ → SQLite AUTOINCREMENT
    public string ProductId { get; set; } = "";     // зовнішній ключ → Products.Id
    public int Amount { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }

    public ProductRow Product { get; set; } = null!; // навігація до «батька»
}
