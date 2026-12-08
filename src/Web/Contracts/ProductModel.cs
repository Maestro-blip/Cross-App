using System.ComponentModel.DataAnnotations;

namespace Web.Contracts;

// Модель форми і рядка таблиці. Поля і типи збігаються з ProductDto / SaveProductRequest Api,
// тому JSON (camelCase) розбирається без атрибутів. Web не посилається ні на Api, ні на Core, ні на Infrastructure —
// він знає лише формат JSON.
// Атрибути — лише для зручності користувача (підсвітка до відправки). Остаточна перевірка — на сервері.
public sealed class ProductModel
{
    public string Id { get; set; } = "";

    [Required(ErrorMessage = "Артикул обов'язковий.")]
    [StringLength(50, ErrorMessage = "Артикул — до 50 символів.")]
    public string Sku { get; set; } = "";

    [Required(ErrorMessage = "Назва обов'язкова.")]
    [StringLength(200, ErrorMessage = "Назва — до 200 символів.")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Одиниця виміру обов'язкова.")]
    [StringLength(20, ErrorMessage = "Одиниця виміру — до 20 символів.")]
    public string Unit { get; set; } = "";

    [Range(0, int.MaxValue, ErrorMessage = "Кількість не може бути від'ємною.")]
    public int Quantity { get; set; }
}
