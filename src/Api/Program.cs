using System.Text.Encodings.Web;
using Api.Endpoints;
using Api.Errors;
using Core;
using Core.Abstraction;
using Core.Storage;
using Scalar.AspNetCore;

// Лаб 10: друга точка входу поруч із Cli. Обидві використовують той самий Core;
// Core не знає ні про HTTP, ні про ASP.NET Core.
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi(options =>
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info.Title = "CrossApp — Склад API";
        document.Info.Description = "CRUD товарів складу над Core (лабораторна 10).";
        return Task.CompletedTask;
    }));

// Формат помилок RFC 9457 (ProblemDetails) для 400/404/409/500, а не HTML-сторінка чи голий текст.
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>(); // 400 для кривого JSON, 409 для DomainException

// Кирилиця у відповідях як є ("Цемент М400"), а не escape-послідовностями виду \u0426.
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping);

// Singleton: дані в пам'яті мають жити між запитами, тому екземпляр один на весь застосунок.
// InMemoryCatalogStore потокобезпечний (lock), бо запити обробляються паралельно.
// Тиждень 11: тут з'явиться AddDbContext + AddScoped<ICatalogStore, EfCatalogStore>(),
// а маршрути не зміняться — вони знають лише ICatalogStore.
builder.Services.AddSingleton<ICatalogStore>(_ => new InMemoryCatalogStore(SampleData.Products()));

var app = builder.Build();

// Будь-який необроблений виняток → ProblemDetails без stack trace і шляхів з диска.
// UseStatusCodePages дає тіло ProblemDetails і для «порожніх» 404/400.
app.UseExceptionHandler();
app.UseStatusCodePages();

// Документ і UI лише для розробки: у Production не розкриваємо структуру API назовні.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();                 // /openapi/v1.json
    app.MapScalarApiReference();      // /scalar/v1
}

app.MapGet("/health", () => TypedResults.Ok(new { status = "ok" })).WithTags("Health");
app.MapProducts();

app.Run();
