namespace Api.Contracts;

// Вхідний контракт для POST і PUT. Id тут немає: при створенні його генерує сервер, при PUT він береться з маршруту.
// Рядки nullable: якщо поле не прийшло в JSON, буде null — і це має стати 400 з поясненням, а не 500.
public sealed record SaveProductRequest(string? Sku, string? Name, string? Unit, int Quantity)
{
    public const int SkuMaxLength = 50;
    public const int NameMaxLength = 200;
    public const int UnitMaxLength = 20;

    // Ключі словника — назви полів, значення — список повідомлень.
    // Цей словник іде в ValidationProblem → поле "errors" у відповіді 400 (RFC 9457).
    public bool TryValidate(out Dictionary<string, string[]> errors)
    {
        var found = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(Sku) || Sku.Length > SkuMaxLength)
            found[nameof(Sku)] = [$"Артикул обов'язковий, до {SkuMaxLength} символів."];

        if (string.IsNullOrWhiteSpace(Name) || Name.Length > NameMaxLength)
            found[nameof(Name)] = [$"Назва обов'язкова, до {NameMaxLength} символів."];

        if (string.IsNullOrWhiteSpace(Unit) || Unit.Length > UnitMaxLength)
            found[nameof(Unit)] = [$"Одиниця виміру обов'язкова, до {UnitMaxLength} символів."];

        if (Quantity < 0)
            found[nameof(Quantity)] = ["Кількість не може бути від'ємною."];

        errors = found;
        return found.Count == 0;
    }
}
