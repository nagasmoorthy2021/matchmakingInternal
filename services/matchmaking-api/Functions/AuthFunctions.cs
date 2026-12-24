using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;

namespace MatchMaking.Api.Functions;

public sealed class AuthFunctions(IAuthService auth, IValidator<RegisterRequest> registerValidator, IValidator<LoginRequest> loginValidator)
{
    [Function("Register")]
    public async Task<IActionResult> Register(    [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "api/auth/register")] HttpRequest request)
    {
        var body = await request.ReadFromJsonAsync<RegisterRequest>();
        if (body is null) throw new ValidationAppException(null);
        var result = await registerValidator.ValidateAsync(body);
        if (!result.IsValid) throw new ValidationAppException(result.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }));
        var response = await auth.RegisterAsync(body);
        return new JsonResult(response) { StatusCode = StatusCodes.Status201Created };
    }

    [Function("Login")]
    public async Task<IActionResult> Login(    [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "api/auth/login")] HttpRequest request)
    {
        var body = await request.ReadFromJsonAsync<LoginRequest>();
        if (body is null) throw new ValidationAppException(null);
        var result = await loginValidator.ValidateAsync(body);
        if (!result.IsValid) throw new ValidationAppException(result.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }));
        return new JsonResult(await auth.LoginAsync(body));
    }

    [Function("CurrentUser")]
    public async Task<IActionResult> CurrentUser(    [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "api/auth/me")] HttpRequest request)
    {
        var user = await auth.GetCurrentUserAsync(request.Headers.Authorization.ToString());
        if (user is null) throw new UnauthorizedException();
        return new JsonResult(new { user });
    }
}
