using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;

namespace MatchMaking.Api.Functions;

public sealed class AdminFunctions(IProfileStore store, IAuthService auth, IValidator<ReviewProfileRequest> reviewValidator)
{
    [Function("AdminListProfiles")]
    public async Task<IActionResult> List(    [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "api/admin/profiles")] HttpRequest request)
    {
        var user = await auth.GetCurrentUserAsync(request.Headers.Authorization.ToString());
        if (user is null) return new JsonResult(new { error = "Authentication is required." }) { StatusCode = StatusCodes.Status401Unauthorized };
        if (!user.IsAdmin) return new JsonResult(new { error = "You do not have permission." }) { StatusCode = StatusCodes.Status403Forbidden };
        var items = await store.AdminListAsync(ReviewStatus.Pending);
        return new JsonResult(new { items, total = items.Count });
    }

    [Function("ReviewProfile")]
    public async Task<IActionResult> Review(    [HttpTrigger(AuthorizationLevel.Anonymous, "patch", Route = "api/admin/profiles/{id:guid}/review")] HttpRequest request, Guid id)
    {
        var user = await auth.GetCurrentUserAsync(request.Headers.Authorization.ToString());
        if (user is null) return new JsonResult(new { error = "Authentication is required." }) { StatusCode = StatusCodes.Status401Unauthorized };
        if (!user.IsAdmin) return new JsonResult(new { error = "You do not have permission." }) { StatusCode = StatusCodes.Status403Forbidden };
        var body = await request.ReadFromJsonAsync<ReviewProfileRequest>();
        if (body is null) throw new ValidationAppException(null);
        var result = await reviewValidator.ValidateAsync(body);
        if (!result.IsValid) throw new ValidationAppException(result.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }));
        var status = body.Decision switch { "approve" => ReviewStatus.Approved, "reject" => ReviewStatus.Rejected, "blacklist" => ReviewStatus.Blacklisted, _ => throw new ValidationAppException(null) };
        var profile = await store.ReviewAsync(id, status);
        if (profile is null) throw new NotFoundException();
        return new JsonResult(new { profile, reviewStatus = profile.ReviewStatus });
    }
}
