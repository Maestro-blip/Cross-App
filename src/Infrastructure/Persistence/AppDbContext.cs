using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

// DbContext — «одиниця роботи»: відстежує зміни завантажених об'єктів і на SaveChanges
// перетворює їх в INSERT/UPDATE/DELETE. Не потокобезпечний, тому в Api реєструється Scoped
// (AddDbContext): кожен HTTP-запит отримує власний екземпляр.
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    // Довжини збігаються з валідацією Api (SaveProductRequest), щоб схема і перевірки не розходились.
    public const int IdMaxLength = 32;
    public const int SkuMaxLength = 50;
    public const int NameMaxLength = 200;
    public const int UnitMaxLength = 20;

    public DbSet<ProductRow> Products => Set<ProductRow>();
    public DbSet<BatchRow> Batches => Set<BatchRow>();

    // Fluent API: усі правила схеми в одному місці, без атрибутів на класах.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var product = modelBuilder.Entity<ProductRow>();
        product.ToTable("Products");
        product.HasKey(p => p.Id);                                  // string-ключ: id генерує Api
        product.Property(p => p.Id).HasMaxLength(IdMaxLength);
        product.Property(p => p.Sku).IsRequired().HasMaxLength(SkuMaxLength);
        product.Property(p => p.Name).IsRequired().HasMaxLength(NameMaxLength);
        product.Property(p => p.Unit).IsRequired().HasMaxLength(UnitMaxLength);
        product.Property(p => p.Quantity).IsRequired();
        product.HasIndex(p => p.Sku).IsUnique();                    // один артикул — один товар

        // 1:N: у товару багато партій, у партії рівно один товар.
        // Cascade: видалили товар — БД сама видаляє його партії (ON DELETE CASCADE).
        product.HasMany(p => p.Batches)
               .WithOne(b => b.Product)
               .HasForeignKey(b => b.ProductId)
               .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<BatchRow>(b =>
        {
            b.ToTable("Batches");
            b.HasKey(x => x.Id);
            b.Property(x => x.ProductId).IsRequired().HasMaxLength(IdMaxLength);
            b.Property(x => x.Amount).IsRequired();
            b.Property(x => x.ReceivedAt).IsRequired();
        });
    }
}
