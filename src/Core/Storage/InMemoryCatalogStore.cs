using Core.Abstraction;
using Core.Domain;

namespace Core.Storage;

// Сховище в пам'яті: словник «id → товар». Дані живуть, поки працює програма.
// Лаб 10: в Api сховище зареєстроване як Singleton — один екземпляр на всі HTTP-запити,
// а запити обробляються паралельно. Звичайний Dictionary не потокобезпечний, тому кожне
// звернення до словника йде під lock: у кожен момент його читає або змінює лише один потік.
public sealed class InMemoryCatalogStore : ICatalogStore
{
    private readonly Dictionary<string, Product> _items;
    private readonly object _sync = new(); // object, а не Lock: Core збирається і під net8.0

    public InMemoryCatalogStore(IEnumerable<Product>? seed = null)
    {
        if (seed is not null)
            _items = seed.ToDictionary(s => s.Id, StringComparer.OrdinalIgnoreCase);
        else
            _items = new Dictionary<string, Product>(StringComparer.OrdinalIgnoreCase);
    }

    // ToList() під lock — назовні віддаємо копію, тож поки викликач її перебирає,
    // інший запит може спокійно змінювати словник.
    public IReadOnlyList<Product> GetAll()
    {
        lock (_sync) return _items.Values.ToList();
    }

    public Product? GetById(string id)
    {
        lock (_sync) return _items.GetValueOrDefault(id);
    }

    public void Add(Product item)
    {
        ArgumentNullException.ThrowIfNull(item);
        lock (_sync)
        {
            if (_items.ContainsKey(item.Id))
                throw new InvalidOperationException($"Товар з Id={item.Id} уже є");

            _items.Add(item.Id, item);
        }
    }

    public void Update(Product item)
    {
        ArgumentNullException.ThrowIfNull(item);
        lock (_sync) _items[item.Id] = item;
    }

    public bool Delete(string id)
    {
        lock (_sync) return _items.Remove(id);
    }
}
