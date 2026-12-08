namespace Web.Contracts;

// Результат виклику Api для форми: успіх, загальне повідомлення і (для 400) помилки по полях.
public sealed record ApiResult(bool Ok, string? Message = null, Dictionary<string, string[]>? Errors = null);

// Тіло відповіді 400/409 у форматі ProblemDetails (RFC 9457). Беремо лише потрібні поля.
public sealed record ProblemResponse(string? Title, string? Detail, Dictionary<string, string[]>? Errors);
