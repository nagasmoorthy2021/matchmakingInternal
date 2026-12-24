using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;

namespace MatchMaking.Api.Functions;

public sealed class ProfileSearchFunctions(
    IProfileSearchAgent agent,
    IAuthService auth,
    IValidator<ProfileSearchRequest> validator)
{
    [Function("SearchProfiles")]
    public async Task<IActionResult> Search(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "api/profiles/search")] HttpRequest request)
    {
        var user = await auth.GetCurrentUserAsync(request.Headers.Authorization.ToString());
        if (user is null) throw new UnauthorizedException();
        var body = await request.ReadFromJsonAsync<ProfileSearchRequest>(request.HttpContext.RequestAborted);
        if (body is null) throw new ValidationAppException(null);
        var validation = await validator.ValidateAsync(body, request.HttpContext.RequestAborted);
        if (!validation.IsValid)
            throw new ValidationAppException(validation.Errors.Select(error => new { error.PropertyName, error.ErrorMessage }));

        var result = await agent.SearchAsync(body.Text, request.HttpContext.RequestAborted);
        return new JsonResult(result);
    }
}