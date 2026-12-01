using Core.Domain;

namespace Api.Contracts;

// Вихідний контракт API: саме ці поля (camelCase у JSON) бачать curl, Scalar і Blazor-клієнт (тиждень 12).
// Окремо від Core.Dto.ProductDto (формат файлу) і від Product (доменна сутність):
// зміни всередині Product не змінюють формат HTTP-відповіді.
public sealed record ProductDto(string Id, string Sku, string Name, string Unit, int Quantity)
{
    public static ProductDto From(Product p) => new(p.Id, p.Sku, p.Name, p.Unit, p.Quantity);
}
