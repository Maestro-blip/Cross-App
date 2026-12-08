using Core;
using Core.Abstraction;
using Core.Domain;
using Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

// Лаб 11: реалізація того самого ICatalogStore з Core, але над SQLite через EF Core.
// Маршрути Api про це не знають — змінилася лише реєстрація в Program.cs.
// Синхронні виклики — навчальне спрощення: контракт ICatalogStore синхронний з лаб 5.
public sealed class EfCatalogStore(AppDbContext db) : ICatalogStore
{
    // Row → Product лише через фабрику: інваріанти домену перевіряються і при читанні з БД.
    private static Product ToDomain(ProductRow row) =>
        Product.Create(row.Id, row.Sku, row.Name, row.Unit, row.Quantity);

    private static ProductRow ToRow(Product p) => new()
    {
        Id = p.Id, Sku = p.Sku, Name = p.Name, Unit = p.Unit, Quantity = p.Quantity,
    };

    // AsNoTracking: лише читаємо, тому EF не тримає копії об'єктів для відстеження змін.
    // OrderBy виконується в SQL (IQueryable), а ToDomain — уже в пам'яті після AsEnumerable,
    // бо Product.Create у SQL перекласти неможливо.
    public IReadOnlyList<Product> GetAll() =>
        db.Products.AsNoTracking()
                   .OrderBy(x => x.Id)
                   .AsEnumerable()
                   .Select(ToDomain)
                   .ToList();

    public Product? GetById(string id) =>
        db.Products.AsNoTracking().SingleOrDefault(x => x.Id == id) is { } row
            ? ToDomain(row)
            : null;

    public void Add(Product item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var row = ToRow(item);
        db.Products.Add(row);
        Save(row, item.Sku);
    }

    // Завантажуємо рядок з відстеженням, міняємо поля — SaveChanges сам згенерує UPDATE лише змінених колонок.
    public void Update(Product item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var row = db.Products.Single(x => x.Id == item.Id);
        row.Sku = item.Sku;
        row.Name = item.Name;
        row.Unit = item.Unit;
        row.Quantity = item.Quantity;
        Save(row, item.Sku);
    }

    public bool Delete(string id)
    {
        var row = db.Products.SingleOrDefault(x => x.Id == id);
        if (row is null)
            return false;

        db.Products.Remove(row);  // партії видалить БД (ON DELETE CASCADE)
        db.SaveChanges();
        return true;
    }

    // Повторний артикул: SQLite кидає UNIQUE constraint failed усередині DbUpdateException.
    // Перетворюємо на DomainException — Api вже віддає її як 409 Conflict, а не 500.
    private void Save(ProductRow row, string sku)
    {
        try
        {
            db.SaveChanges();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteErrorCode: 19 }) // SQLITE_CONSTRAINT
        {
            db.Entry(row).State = EntityState.Detached; // щоб невдалий рядок не лишився в контексті
            throw new DomainException($"Товар з артикулом {sku} уже існує.", ex);
        }
    }
}
