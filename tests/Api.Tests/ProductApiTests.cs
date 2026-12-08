using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Api.Contracts;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace Api.Tests;

// Додаткове завдання 4: інтеграційні тести на WebApplicationFactory.
// Фабрика піднімає справжній Program.cs у пам'яті (без порту і мережі), HttpClient ходить у нього напряму.
// Лаб 11: xUnit створює новий екземпляр класу на кожен тест → власний тимчасовий файл SQLite.
// Program.cs у Development застосовує міграції і заповнює порожню БД з SampleData.
public sealed class ProductApiTests : IDisposable
{
    private const string Route = "/api/products";
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"crossapp-test-{Guid.NewGuid():N}.db");
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public ProductApiTests()
    {
        _factory = CreateFactory();
        _client = _factory.CreateClient();
    }

    // Окремий метод — щоб у тесті «перезапуску» підняти другий екземпляр Api над тим самим файлом.
    private WebApplicationFactory<Program> CreateFactory() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("ConnectionStrings:AppDb", $"Data Source={_dbPath}");
            b.UseSetting("Database:SeedSampleData", "true");
        });

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
        SqliteConnection.ClearAllPools(); // пул тримає файл відкритим — звільняємо перед видаленням
        foreach (var file in new[] { _dbPath, _dbPath + "-shm", _dbPath + "-wal" })
            File.Delete(file);
    }

    private static SaveProductRequest Cement(string name = "Цемент М400", int quantity = 40) =>
        new("A-100", name, "мішок", quantity);

    [Fact]
    public async Task Post_Returns201_WithLocation_AndGetByLocationReturns200()
    {
        var post = await _client.PostAsJsonAsync(Route, Cement());

        Assert.Equal(HttpStatusCode.Created, post.StatusCode);
        var created = await post.Content.ReadFromJsonAsync<ProductDto>();
        Assert.NotNull(created);
        Assert.Matches("^[0-9a-f]{8}$", created.Id);
        Assert.Equal($"{Route}/{created.Id}", post.Headers.Location?.OriginalString);

        var get = await _client.GetAsync(post.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        Assert.Equal(created, await get.Content.ReadFromJsonAsync<ProductDto>());
    }

    [Fact]
    public async Task CrudCycle_AfterDelete_GetReturns404()
    {
        var created = await (await _client.PostAsJsonAsync(Route, Cement()))
            .Content.ReadFromJsonAsync<ProductDto>();
        var url = $"{Route}/{created!.Id}";

        var put = await _client.PutAsJsonAsync(url, Cement("Цемент М500", 35));
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        var updated = await put.Content.ReadFromJsonAsync<ProductDto>();
        Assert.Equal(new ProductDto(created.Id, "A-100", "Цемент М500", "мішок", 35), updated);

        Assert.Equal(HttpStatusCode.NoContent, (await _client.DeleteAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.DeleteAsync(url)).StatusCode);
    }

    [Fact]
    public async Task Post_Invalid_Returns400_WithErrorsPerField()
    {
        var response = await _client.PostAsJsonAsync(Route, new SaveProductRequest("", "X", "", -1));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var errors = (await ReadJson(response)).GetProperty("errors");
        Assert.True(errors.TryGetProperty("Sku", out _));
        Assert.True(errors.TryGetProperty("Unit", out _));
        Assert.True(errors.TryGetProperty("Quantity", out _));
        Assert.False(errors.TryGetProperty("Name", out _));
    }

    [Theory]
    [InlineData("")]                                                      // порожнє тіло
    [InlineData("{\"sku\":\"A\",\"name\":\"X\",\"unit\":\"шт\",\"quantity\":\"abc\"}")] // не той тип
    [InlineData("{\"sku\":")]                                             // обірваний JSON
    public async Task Post_BrokenBody_Returns400_NotExceptionDetails(string body)
    {
        var response = await _client.PostAsync(Route, new StringContent(body, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var text = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Exception", text);
        Assert.DoesNotContain("   at ", text); // рядки stack trace
    }

    [Fact]
    public async Task Put_WithEmptyName_Returns400()
    {
        var response = await _client.PutAsJsonAsync($"{Route}/P-001", Cement(name: ""));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await ReadJson(response)).GetProperty("errors").TryGetProperty("Name", out _));
    }

    [Fact]
    public async Task GetAndPut_UnknownId_Return404()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"{Route}/nope")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.PutAsJsonAsync($"{Route}/nope", Cement())).StatusCode);
    }

    [Fact]
    public async Task LowStock_ReturnsOnlyBelowThreshold()
    {
        var items = await _client.GetFromJsonAsync<List<ProductDto>>($"{Route}/low-stock?threshold=5");

        Assert.NotNull(items);
        Assert.Equal(["P-001", "P-010", "P-002"], items.Select(p => p.Id));
        Assert.All(items, p => Assert.True(p.Quantity < 5));
    }

    [Fact]
    public async Task Issue_MoreThanInStock_Returns409_WithDomainMessage()
    {
        var response = await _client.PostAsJsonAsync($"{Route}/P-001/issue", new StockChangeRequest(1000));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var detail = (await ReadJson(response)).GetProperty("detail").GetString();
        Assert.StartsWith("Не можна видати 1000", detail);

        // Стан не змінився: залишок P-001 лишився 3.
        var product = await _client.GetFromJsonAsync<ProductDto>($"{Route}/P-001");
        Assert.Equal(3, product!.Quantity);
    }

    [Fact]
    public async Task OpenApi_DescribesAllProductRoutes()
    {
        var doc = await ReadJson(await _client.GetAsync("/openapi/v1.json"));
        var paths = doc.GetProperty("paths");

        Assert.True(paths.TryGetProperty(Route, out var list));
        Assert.True(list.TryGetProperty("get", out _));
        Assert.True(list.TryGetProperty("post", out _));
        Assert.True(paths.TryGetProperty($"{Route}/{{id}}", out var item));
        Assert.True(item.TryGetProperty("get", out _));
        Assert.True(item.TryGetProperty("put", out _));
        Assert.True(item.TryGetProperty("delete", out _));
    }

    [Fact]
    public async Task Data_SurvivesRestart_OfApi()
    {
        var created = await (await _client.PostAsJsonAsync(Route, Cement()))
            .Content.ReadFromJsonAsync<ProductDto>();

        // «Ctrl+C і повторний запуск»: нова фабрика = новий процес Api над тим самим файлом БД.
        using var restarted = CreateFactory();
        using var client = restarted.CreateClient();
        var again = await client.GetFromJsonAsync<ProductDto>($"{Route}/{created!.Id}");

        Assert.Equal(created, again);
    }

    [Fact]
    public async Task Post_DuplicateSku_Returns409_NotUniqueConstraint500()
    {
        Assert.Equal(HttpStatusCode.Created, (await _client.PostAsJsonAsync(Route, Cement())).StatusCode);

        var duplicate = await _client.PostAsJsonAsync(Route, Cement("Інший цемент"));

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Contains("A-100", (await ReadJson(duplicate)).GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Receive_AddsBatchRow_AndDeleteCascadesBatches()
    {
        var response = await _client.PostAsJsonAsync($"{Route}/P-001/receive", new StockChangeRequest(5));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(8, (await response.Content.ReadFromJsonAsync<ProductDto>())!.Quantity);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var batch = Assert.Single(db.Batches.Where(b => b.ProductId == "P-001"));
            Assert.Equal(5, batch.Amount);
        }

        Assert.Equal(HttpStatusCode.NoContent, (await _client.DeleteAsync($"{Route}/P-001")).StatusCode);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.False(db.Batches.Any(b => b.ProductId == "P-001")); // ON DELETE CASCADE
        }
    }

    [Theory]
    [InlineData("http://localhost:5090", true)]   // Cors:WebOrigin — дозволено
    [InlineData("http://evil.example", false)]    // чужий origin — заголовка немає, браузер заблокує відповідь
    public async Task Cors_AllowsOnlyConfiguredWebOrigin(string origin, bool allowed)
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, Route);
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");

        var response = await _client.SendAsync(request);

        Assert.Equal(allowed, response.Headers.TryGetValues("Access-Control-Allow-Origin", out var values)
                              && values.Single() == origin);
    }

    private static async Task<JsonElement> ReadJson(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
}
