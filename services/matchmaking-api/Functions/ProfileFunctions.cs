using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;

namespace MatchMaking.Api.Functions;

public sealed class ProfileFunctions(IProfileStore store, IAuthService auth, IProfileResumeAgent resumeAgent, IValidator<CreateProfileRequest> createValidator, IValidator<UpdateProfileRequest> updateValidator)
{
    [Function("ListProfiles")]
    public async Task<IActionResult> List(    [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "api/profiles")] HttpRequest request)
    {
        var user = await auth.GetCurrentUserAsync(request.Headers.Authorization.ToString());
        if (user is null) throw new UnauthorizedException();
        var query = request.Query["q"].ToString();
        var location = request.Query["location"].ToString();
        var interests = request.Query["interest"].ToString()
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var publicProfiles = await store.ListAsync(null, ProfileVisibility.Visible, query, true, location, interests);
        var ownedProfiles = await store.ListAsync(user.Id, null, query, false, location, interests);
        var items = publicProfiles.Concat(ownedProfiles).DistinctBy(profile => profile.Id).OrderBy(profile => profile.Name).ToArray();
        return new JsonResult(new { items, total = items.Length });
    }

    [Function("GetProfile")]
    public async Task<IActionResult> Get(    [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "api/profiles/{id:guid}")] HttpRequest request, Guid id)
    {
        var user = await auth.GetCurrentUserAsync(request.Headers.Authorization.ToString());
        if (user is null) throw new UnauthorizedException();
        var profile = await store.GetAsync(id);
        if (profile is null) throw new NotFoundException();
        var isOwner = profile.OwnerId == user.Id;
        if (profile.ReviewStatus != ReviewStatus.Approved && !isOwner && !user.IsAdmin) throw new NotFoundException();
        if (profile.Visibility != ProfileVisibility.Visible && !isOwner && !user.IsAdmin) throw new ForbiddenException();
        return new JsonResult(new { profile });
    }

    [Function("CreateProfile")]
    public async Task<IActionResult> Create(    [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "api/profiles")] HttpRequest request)
    {
        var user = await auth.GetCurrentUserAsync(request.Headers.Authorization.ToString());
        if (user is null) throw new UnauthorizedException();
        var body = await request.ReadFromJsonAsync<CreateProfileRequest>();
        if (body is null) throw new ValidationAppException(null);
        var result = await createValidator.ValidateAsync(body);
        if (!result.IsValid) throw new ValidationAppException(result.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }));
        var profile = new ProfileRecord
        {
            OwnerId = user.Id,
            Name = body.Name,
            Location = body.Location,
            Interests = body.Interests,
            Visibility = Enum.Parse<ProfileVisibility>(body.Visibility, true),
            ReviewStatus = ReviewStatus.Pending,
            SubmittedAt = "Today"
        };
        var created = await store.CreateAsync(profile);
        return new JsonResult(new { profile = created, reviewStatus = created.ReviewStatus }) { StatusCode = StatusCodes.Status201Created };
    }

    [Function("UpdateProfile")]
    public async Task<IActionResult> Update(    [HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "api/profiles/{id:guid}")] HttpRequest request, Guid id)
    {
        var user = await auth.GetCurrentUserAsync(request.Headers.Authorization.ToString());
        if (user is null) throw new UnauthorizedException();
        var existing = await store.GetAsync(id);
        if (existing is null) throw new NotFoundException();
        if (existing.OwnerId != user.Id && !user.IsAdmin) throw new ForbiddenException();
        var body = await request.ReadFromJsonAsync<UpdateProfileRequest>();
        if (body is null) throw new ValidationAppException(null);
        var result = await updateValidator.ValidateAsync(body);
        if (!result.IsValid) throw new ValidationAppException(result.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }));
        existing.Name = body.Name; existing.Location = body.Location; existing.Interests = body.Interests;
        existing.Visibility = Enum.Parse<ProfileVisibility>(body.Visibility, true);
        existing.ReviewStatus = ReviewStatus.Pending;
        var updated = await store.UpdateAsync(id, existing) ?? throw new NotFoundException();
        return new JsonResult(new { profile = updated, reviewStatus = updated.ReviewStatus });
    }

    [Function("DeleteProfile")]
    public async Task<IActionResult> Delete(    [HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "api/profiles/{id:guid}")] HttpRequest request, Guid id)
    {
        var user = await auth.GetCurrentUserAsync(request.Headers.Authorization.ToString());
        if (user is null) throw new UnauthorizedException();
        var existing = await store.GetAsync(id);
        if (existing is null) throw new NotFoundException();
        if (existing.OwnerId != user.Id && !user.IsAdmin) throw new ForbiddenException();
        await store.DeleteAsync(id);
        return new NoContentResult();
    }

    [Function("UploadProfileResume")]
    public async Task<IActionResult> UploadResume([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "api/profiles/{id:guid}/resume")] HttpRequest request, Guid id)
    {
        var user = await auth.GetCurrentUserAsync(request.Headers.Authorization.ToString());
        if (user is null) throw new UnauthorizedException();
        if (!request.HasFormContentType) throw new ValidationAppException(new { message = "Resume upload must use multipart/form-data." });

        var form = await request.ReadFormAsync(request.HttpContext.RequestAborted);
        var file = form.Files.GetFile("resume") ?? form.Files.GetFile("file");
        if (file is null || file.Length == 0) throw new ValidationAppException(new { message = "A resume file is required." });

        await using var content = file.OpenReadStream();
        var uploaded = await resumeAgent.UploadAsync(id, user, file.FileName, file.ContentType, file.Length, content, request.HttpContext.RequestAborted);
        return new JsonResult(new
        {
            uploaded.FileName,
            uploaded.ContentType,
            uploaded.Size
        });
    }

    [Function("DownloadProfileResume")]
    public async Task<IActionResult> DownloadResume([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "api/profiles/{id:guid}/resume")] HttpRequest request, Guid id)
    {
        var user = await auth.GetCurrentUserAsync(request.Headers.Authorization.ToString());
        if (user is null) throw new UnauthorizedException();
        var resume = await resumeAgent.DownloadAsync(id, user, request.HttpContext.RequestAborted);
        if (resume is null) throw new NotFoundException();
        return new FileStreamResult(resume.Content, resume.ContentType) { FileDownloadName = resume.FileName };
    }

    [Function("DeleteProfileResume")]
    public async Task<IActionResult> DeleteResume([HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "api/profiles/{id:guid}/resume")] HttpRequest request, Guid id)
    {
        var user = await auth.GetCurrentUserAsync(request.Headers.Authorization.ToString());
        if (user is null) throw new UnauthorizedException();
        await resumeAgent.DeleteAsync(id, user, request.HttpContext.RequestAborted);
        return new NoContentResult();
    }
}
