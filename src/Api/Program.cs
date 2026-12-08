using System.Text.Encodings.Web;
using Api.Endpoints;
using Api.Errors;
using Core;
using Core.Abstraction;
using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

// Лаб 10: друга точка входу поруч із Cli. Обидві використовують той самий Core;
// Core не знає ні про HTTP, ні про ASP.NET Core.
// Лаб 11: дані — у SQLite через EF Core (проєкт Infrastructure). Напрямок залежностей:
//   Core ← Infrastructure ← Api;  Core не посилається ні на EF Core, ні на Infrastructure.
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

// Рядок підключення — з конфігурації (ConnectionStrings:AppDb у appsettings.json або змінна
// ConnectionStrings__AppDb). Відносний шлях рахуємо від ContentRootPath (каталог src/Api),
// а не від поточного каталогу терміналу — інакше dotnet ef і dotnet run створили б два різні app.db.
var rawConnection = builder.Configuration.GetConnectionString("AppDb") ?? "Data Source=data/app.db";
var csb = new SqliteConnectionStringBuilder(rawConnection);
if (!Path.IsPathRooted(csb.DataSource))
{
    var fullPath = Path.Combine(builder.Environment.ContentRootPath, csb.DataSource);
    Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!); // data/ може ще не існувати
    csb.DataSource = fullPath;
}

// AddDbContext реєструє AppDbContext як Scoped: один контекст на HTTP-запит.
// Сховище теж Scoped — воно тримає посилання на контекст запиту.
// Маршрути не змінилися: вони, як і в лаб 10, знають лише ICatalogStore.
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(csb.ConnectionString));
builder.Services.AddScoped<ICatalogStore, EfCatalogStore>();
builder.Services.AddScoped<IReceiptLog, EfReceiptLog>();
builder.Services.AddSingleton(TimeProvider.System);

// Лаб 12: CORS для браузерних клієнтів з іншого origin (Blazor WebAssembly, JS-фронтенд).
// Наш Web працює в режимі Interactive Server: до Api ходить сервер Web (server-to-server), а не браузер,
// тож для нього CORS не потрібен. Політика потрібна, щоб той самий Api працював і з WASM-клієнтом.
// Origin = схема + хост + порт, без слеша в кінці; береться з Cors:WebOrigin.
var webOrigin = builder.Configuration["Cors:WebOrigin"] ?? "http://localhost:5090";
builder.Services.AddCors(o => o.AddPolicy("web", p => p.WithOrigins(webOrigin)
                                                        .AllowAnyHeader()
                                                        .AllowAnyMethod()));

var app = builder.Build();

// У Development схема доводиться до останньої міграції під час старту.
// У Production — лише явною командою `dotnet ef database update` (або SQL-скриптом міграцій).
// Database:SeedSampleData = true — порожню БД заповнюємо 20 товарами з SampleData (для демо і тестів).
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();

    if (app.Configuration.GetValue<bool>("Database:SeedSampleData") && !db.Products.Any())
    {
        var store = scope.ServiceProvider.GetRequiredService<ICatalogStore>();
        foreach (var product in SampleData.Products())
            store.Add(product);
    }
}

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

app.UseCors("web"); // обов'язково до MapProducts, інакше маршрути не отримають CORS-заголовків

app.MapGet("/health", () => TypedResults.Ok(new { status = "ok" })).WithTags("Health");
app.MapProducts();

app.Run();
