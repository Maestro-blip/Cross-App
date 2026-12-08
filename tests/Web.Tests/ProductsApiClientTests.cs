using System.Net;
using System.Text;
using Web.Contracts;
using Web.Services;

namespace Web.Tests;

// Лаб 12: ProductsApiClient без запущеного Api — відповіді підміняє фейковий HttpMessageHandler.
public sealed class ProductsApiClientTests
{
    private sealed class FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public HttpRequestMessage? Last { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Last = request;
            return Task.FromResult(respond(request));
        }
    }

    private static ProductsApiClient Client(FakeHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("http://api.test/") });

    private static HttpResponseMessage Json(HttpStatusCode code, string json) =>
        new(code) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private static ProductModel Cement() => new() { Sku = "A-100", Name = "Цемент М400", Unit = "мішок", Quantity = 40 };

    [Fact]
    public async Task List_ReadsCamelCaseJson()
    {
        var handler = new FakeHandler(_ => Json(HttpStatusCode.OK,
            """[{"id":"8f1c0e2a","sku":"A-100","name":"Цемент М400","unit":"мішок","quantity":40}]"""));

        var items = await Client(handler).ListAsync();

        var item = Assert.Single(items);
        Assert.Equal(("8f1c0e2a", "A-100", 40), (item.Id, item.Sku, item.Quantity));
        Assert.Equal("http://api.test/api/products", handler.Last!.RequestUri!.ToString());
    }

    [Fact]
    public async Task Find_404_ReturnsNull()
    {
        var found = await Client(new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound))).FindAsync("nope");
        Assert.Null(found);
    }

    [Fact]
    public async Task Create_400_ReturnsFieldErrors()
    {
        var handler = new FakeHandler(_ => Json(HttpStatusCode.BadRequest,
            """{"title":"One or more validation errors occurred.","status":400,"errors":{"Sku":["Артикул обов'язковий."],"Unit":["Одиниця виміру обов'язкова."]}}"""));

        var result = await Client(handler).CreateAsync(new ProductModel { Quantity = -1 });

        Assert.False(result.Ok);
        Assert.Equal(["Sku", "Unit"], result.Errors!.Keys.Order());
        Assert.Equal(HttpMethod.Post, handler.Last!.Method);
    }

    [Fact]
    public async Task Update_409_ReturnsDetailAsMessage_AndUsesPutWithId()
    {
        var handler = new FakeHandler(_ => Json(HttpStatusCode.Conflict,
            """{"title":"Операцію заборонено правилами складу.","status":409,"detail":"Товар з артикулом A-100 уже існує."}"""));
        var model = Cement();
        model.Id = "abc";

        var result = await Client(handler).UpdateAsync(model);

        Assert.Equal(new ApiResult(false, "Товар з артикулом A-100 уже існує."), result);
        Assert.Equal(HttpMethod.Put, handler.Last!.Method);
        Assert.EndsWith("/api/products/abc", handler.Last.RequestUri!.ToString());
    }

    [Fact]
    public async Task Create_ApiDown_ReturnsUnavailableMessage()
    {
        var result = await Client(new FakeHandler(_ => throw new HttpRequestException("Connection refused"))).CreateAsync(Cement());

        Assert.Equal(new ApiResult(false, ProductsApiClient.ApiUnavailable), result);
    }
}
