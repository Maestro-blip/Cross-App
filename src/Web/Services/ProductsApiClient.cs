using System.Net;
using System.Net.Http.Json;
using Web.Contracts;

namespace Web.Services;

// Типізований клієнт Api. HttpClient приходить з IHttpClientFactory (AddHttpClient<T> у Program.cs)
// з уже заданою BaseAddress з конфігурації — тут лише відносні шляхи "api/products".
public sealed class ProductsApiClient(HttpClient http)
{
    private const string Route = "api/products";

    // Список: якщо Api недоступний, HttpRequestException ловить сторінка і показує повідомлення.
    public async Task<List<ProductModel>> ListAsync(CancellationToken ct = default) =>
        await http.GetFromJsonAsync<List<ProductModel>>(Route, ct) ?? [];

    // 404 — не виняток, а «такого запису немає»: повертаємо null.
    public async Task<ProductModel?> FindAsync(string id, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"{Route}/{Uri.EscapeDataString(id)}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ProductModel>(ct);
    }

    public Task<ApiResult> CreateAsync(ProductModel m, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, Route, m, ct);

    public Task<ApiResult> UpdateAsync(ProductModel m, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Put, $"{Route}/{Uri.EscapeDataString(m.Id)}", m, ct);

    public async Task<ApiResult> DeleteAsync(string id, CancellationToken ct = default)
    {
        try
        {
            using var response = await http.DeleteAsync($"{Route}/{Uri.EscapeDataString(id)}", ct);
            return response.StatusCode switch
            {
                HttpStatusCode.NoContent => new ApiResult(true),
                HttpStatusCode.NotFound => new ApiResult(false, "Запис не знайдено — можливо, його вже видалили."),
                var code => new ApiResult(false, $"Сервер повернув {(int)code}."),
            };
        }
        catch (HttpRequestException)
        {
            return new ApiResult(false, ApiUnavailable);
        }
    }

    public const string ApiUnavailable = "Api недоступний. Перевірте, чи запущено src/Api.";

    // Спільна логіка POST/PUT: код відповіді → зрозумілий результат для форми.
    private async Task<ApiResult> SendAsync(HttpMethod method, string url, ProductModel model, CancellationToken ct)
    {
        try
        {
            // Id у тілі не надсилаємо: при створенні його генерує сервер, при PUT він у маршруті.
            var body = new { model.Sku, model.Name, model.Unit, model.Quantity };
            using var request = new HttpRequestMessage(method, url) { Content = JsonContent.Create(body) };
            using var response = await http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
                return new ApiResult(true);

            switch (response.StatusCode)
            {
                case HttpStatusCode.NotFound:
                    return new ApiResult(false, "Запис не знайдено — можливо, його вже видалили.");

                case HttpStatusCode.BadRequest:   // ValidationProblem: errors — словник «поле → повідомлення»
                {
                    // title від ASP.NET англійською ("One or more validation errors occurred.") — показуємо свій текст.
                    var problem = await ReadProblem(response, ct);
                    return new ApiResult(false, "Дані не пройшли перевірку.", problem?.Errors);
                }

                case HttpStatusCode.Conflict:     // доменне правило (наприклад, дубль артикула) — загальне повідомлення
                {
                    var problem = await ReadProblem(response, ct);
                    return new ApiResult(false, problem?.Detail ?? problem?.Title ?? "Конфлікт із поточним станом даних.");
                }

                default:                          // 500 та інші
                    return new ApiResult(false, $"Сервер повернув {(int)response.StatusCode}.");
            }
        }
        catch (HttpRequestException)              // Api не запущений або недоступний по мережі
        {
            return new ApiResult(false, ApiUnavailable);
        }
    }

    private static async Task<ProblemResponse?> ReadProblem(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<ProblemResponse>(ct);
        }
        catch (System.Text.Json.JsonException)    // тіло не JSON — покажемо загальний текст
        {
            return null;
        }
    }
}
