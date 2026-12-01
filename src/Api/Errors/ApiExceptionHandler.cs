using Core;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Api.Errors;

// Переводить «очікувані» винятки у правильні HTTP-коди з тілом ProblemDetails (RFC 9457):
//   BadHttpRequestException → 400: тіло не розібралося (порожнє, кривий JSON, "quantity":"abc").
//       У Development Minimal API кидає цей виняток замість тихого 400; без обробника вийшло б 500.
//   DomainException → 409 (додаткове завдання 3): запит коректний, але бізнес-правило забороняє
//       операцію в поточному стані (видати 50 при залишку 3) — конфлікт зі станом ресурсу.
// Усе інше — return false: стандартний UseExceptionHandler поверне 500 без stack trace.
// Текст винятку ASP.NET клієнту не віддаємо (там назви типів і параметрів) — лише власне повідомлення.
public sealed class ApiExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken ct)
    {
        var problem = exception switch
        {
            BadHttpRequestException bad => new ProblemDetails
            {
                Status = bad.StatusCode, // 400 (або 413/415 — ASP.NET сам знає, який саме)
                Title = "Некоректне тіло запиту.",
                Detail = "Тіло має бути JSON-об'єктом за схемою з /openapi/v1.json: рядки — у лапках, кількість — ціле число.",
            },
            DomainException domain => new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Операцію заборонено правилами складу.",
                Detail = domain.Message, // доменне повідомлення, без stack trace і шляхів
            },
            _ => null,
        };

        if (problem is null)
            return false;

        http.Response.StatusCode = problem.Status!.Value;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            Exception = exception,
            ProblemDetails = problem,
        });
    }
}
