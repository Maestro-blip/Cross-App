using System.Security.Cryptography;
using Api.Contracts;
using Core.Abstraction;
using Core.Domain;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints;

// Лаб 10: маршрути /api/products. Сховище (ICatalogStore) приходить параметром делегата з DI-контейнера,
// а не через статичне поле — тому на тижні 11 достатньо змінити одну реєстрацію в Program.cs.
// Results<...> перелічує всі можливі відповіді: компілятор не дасть повернути інший тип,
// а OpenAPI/Scalar бачить усі коди (200/201/204/400/404) без додаткових атрибутів.
// Доменна сутність Product у JSON не віддається — лише ProductDto.
public static class ProductEndpoints
{
    public const string Route = "/api/products";

    public static IEndpointRouteBuilder MapProducts(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(Route).WithTags("Products");

        group.MapGet("/", GetAll).WithSummary("Список товарів");
        group.MapGet("/low-stock", GetLowStock).WithSummary("Товари із залишком менше за поріг (варіант «Склад»)");
        group.MapGet("/{id}", GetById).WithSummary("Товар за id");
        group.MapPost("/", Create).WithSummary("Створити товар");
        group.MapPut("/{id}", Replace).WithSummary("Повністю замінити товар");
        group.MapDelete("/{id}", Delete).WithSummary("Видалити товар");

        // Рух товару: тут працює доменне правило «не видати більше за залишок».
        // DomainException перетворює на 409 ApiExceptionHandler, тому в OpenAPI додаємо 409 явно.
        group.MapPost("/{id}/receive", Receive).WithSummary("Надходження на склад")
             .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapPost("/{id}/issue", Issue).WithSummary("Видача зі складу")
             .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    // GET /api/products — нічого не змінює, лише читає.
    private static Ok<List<ProductDto>> GetAll(ICatalogStore store) =>
        TypedResults.Ok(store.GetAll()
                             .OrderBy(p => p.Id, StringComparer.Ordinal)
                             .Select(ProductDto.From)
                             .ToList());

    // GET /api/products/low-stock?threshold=5 — threshold з рядка запиту, за замовчуванням 5.
    private static Results<Ok<List<ProductDto>>, ValidationProblem> GetLowStock(ICatalogStore store, int threshold = 5)
    {
        if (threshold < 0)
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["threshold"] = ["Поріг не може бути від'ємним."]
            });

        return TypedResults.Ok(store.GetAll()
                                    .Where(p => p.Quantity < threshold)
                                    .OrderBy(p => p.Quantity).ThenBy(p => p.Sku, StringComparer.Ordinal)
                                    .Select(ProductDto.From)
                                    .ToList());
    }

    // id — зі шляху ({id}), store — з DI. "/{id}" без обмеження типу: id у нас короткі рядки ("P-001", "8f1c0e2a").
    private static Results<Ok<ProductDto>, NotFound> GetById(string id, ICatalogStore store) =>
        store.GetById(id) is { } found
            ? TypedResults.Ok(ProductDto.From(found))
            : TypedResults.NotFound();

    // POST — створює ресурс: 201 Created + заголовок Location на новий запис.
    private static Results<Created<ProductDto>, ValidationProblem> Create(SaveProductRequest request, ICatalogStore store)
    {
        if (!request.TryValidate(out var errors))
            return TypedResults.ValidationProblem(errors);

        // 4 випадкові байти → 8 hex-символів, як у прикладі "8f1c0e2a".
        var id = Convert.ToHexString(RandomNumberGenerator.GetBytes(4)).ToLowerInvariant();
        var created = Product.Create(id, request.Sku!, request.Name!, request.Unit!, request.Quantity);
        store.Add(created);

        return TypedResults.Created($"{Route}/{created.Id}", ProductDto.From(created));
    }

    // PUT — повна заміна. Ідемпотентний: той самий запит двічі дає той самий стан.
    // Get-only властивості Product не мутуємо: створюємо новий валідний Product з тим самим id.
    private static Results<Ok<ProductDto>, NotFound, ValidationProblem> Replace(
        string id, SaveProductRequest request, ICatalogStore store)
    {
        if (!request.TryValidate(out var errors))
            return TypedResults.ValidationProblem(errors);

        if (store.GetById(id) is not { } existing)
            return TypedResults.NotFound();

        var replacement = Product.Create(existing.Id, request.Sku!, request.Name!, request.Unit!, request.Quantity);
        store.Update(replacement);
        return TypedResults.Ok(ProductDto.From(replacement));
    }

    // DELETE — 204 No Content, тіла немає. Повторний DELETE того ж id — 404.
    private static Results<NoContent, NotFound> Delete(string id, ICatalogStore store) =>
        store.Delete(id)
            ? TypedResults.NoContent()
            : TypedResults.NotFound();

    // Лаб 11: крім зміни залишку, надходження пишеться в журнал (таблиця Batches, зв'язок 1:N).
    private static Results<Ok<ProductDto>, NotFound, ValidationProblem> Receive(
        string id, StockChangeRequest request, ICatalogStore store, IReceiptLog receipts)
    {
        if (!request.TryValidate(out var errors))
            return TypedResults.ValidationProblem(errors);
        if (store.GetById(id) is not { } product)
            return TypedResults.NotFound();

        product.RegisterArrival(request.Amount);
        store.Update(product);
        receipts.Record(product.Id, request.Amount);
        return TypedResults.Ok(ProductDto.From(product));
    }

    // Issue понад залишок кидає DomainException (лаб 8) — сюди не ловимо,
    // глобальний ApiExceptionHandler поверне 409 Conflict з ProblemDetails.
    private static Results<Ok<ProductDto>, NotFound, ValidationProblem> Issue(
        string id, StockChangeRequest request, ICatalogStore store)
    {
        if (!request.TryValidate(out var errors))
            return TypedResults.ValidationProblem(errors);
        if (store.GetById(id) is not { } product)
            return TypedResults.NotFound();

        product.Issue(request.Amount);
        store.Update(product);
        return TypedResults.Ok(ProductDto.From(product));
    }
}
