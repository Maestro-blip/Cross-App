namespace Api.Contracts;

// Тіло для POST /api/products/{id}/receive і /issue: на скільки змінити залишок.
public sealed record StockChangeRequest(int Amount)
{
    public bool TryValidate(out Dictionary<string, string[]> errors)
    {
        errors = Amount > 0
            ? []
            : new() { [nameof(Amount)] = ["Кількість має бути більшою за нуль."] };
        return errors.Count == 0;
    }
}
