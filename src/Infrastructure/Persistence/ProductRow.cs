namespace Infrastructure.Persistence;

// Лаб 11: модель зберігання (persistence model), а не доменна сутність.
// Публічні сетери і навігація Batches потрібні EF Core: він створює об'єкт порожнім і заповнює властивості.
// Доменний Product при цьому не змінюється — перетворення робить EfCatalogStore через Product.Create.
public sealed class ProductRow
{
    public string Id { get; set; } = "";
    public string Sku { get; set; } = "";
    public string Name { get; set; } = "";
    public string Unit { get; set; } = "";
    public int Quantity { get; set; }               // поточний залишок

    public List<BatchRow> Batches { get; set; } = []; // 1:N — журнал надходжень цього товару
}
