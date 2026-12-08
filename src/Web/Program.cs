using Web.Components;
using Web.Services;

// Лаб 12: Blazor Web App у режимі Interactive Server.
// C#-код компонентів виконується тут, на сервері Web (порт 5090); браузер отримує лише оновлення DOM через SignalR.
// Дані Web бере тільки з Api по HTTP — посилань на Infrastructure і рядка підключення до БД тут немає.
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Базова адреса Api — лише з конфігурації (appsettings.json або змінна Api__BaseUrl), не в .razor-файлах.
var apiBaseUrl = builder.Configuration["Api:BaseUrl"]
    ?? throw new InvalidOperationException("Не задано Api:BaseUrl");

// Типізований HttpClient: IHttpClientFactory керує з'єднаннями, BaseAddress задано в одному місці.
builder.Services.AddHttpClient<ProductsApiClient>(c =>
{
    c.BaseAddress = new Uri(apiBaseUrl);
    c.Timeout = TimeSpan.FromSeconds(10);
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
