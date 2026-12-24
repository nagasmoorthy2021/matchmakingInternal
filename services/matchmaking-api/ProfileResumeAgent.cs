using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace MatchMaking.Api;

public sealed record ProfileResumeUpload(string BlobName, string FileName, string ContentType, long Size);
public sealed record ProfileResumeDownload(string FileName, string ContentType, Stream Content);

public interface IProfileResumeStorage
{
    Task UploadAsync(string blobName, Stream content, string contentType, CancellationToken cancellationToken);
    Task<ProfileResumeDownload?> DownloadAsync(string blobName, string fileName, string contentType, CancellationToken cancellationToken);
    Task DeleteAsync(string blobName, CancellationToken cancellationToken);
}

public sealed class AzureBlobProfileResumeStorage(IBlobClientProvider blobProvider) : IProfileResumeStorage
{
    private readonly BlobContainerClient _container = blobProvider.GetContainerClient("profile-resumes");

    public async Task UploadAsync(string blobName, Stream content, string contentType, CancellationToken cancellationToken)
    {
        await _container.CreateIfNotExistsAsync(PublicAccessType.None, cancellationToken: cancellationToken);
        var blob = _container.GetBlobClient(blobName);
        await blob.UploadAsync(content, new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = contentType }
        }, cancellationToken);
    }

    public async Task<ProfileResumeDownload?> DownloadAsync(string blobName, string fileName, string contentType, CancellationToken cancellationToken)
    {
        var blob = _container.GetBlobClient(blobName);
        if (!await blob.ExistsAsync(cancellationToken)) return null;
        var result = await blob.DownloadStreamingAsync(cancellationToken: cancellationToken);
        return new ProfileResumeDownload(fileName, contentType, result.Value.Content);
    }

    public async Task DeleteAsync(string blobName, CancellationToken cancellationToken)
    {
        await _container.GetBlobClient(blobName).DeleteIfExistsAsync(cancellationToken: cancellationToken);
    }
}

public interface IProfileResumeAgent
{
    Task<ProfileResumeUpload> UploadAsync(Guid profileId, AuthUser user, string fileName, string contentType, long size, Stream content, CancellationToken cancellationToken);
    Task<ProfileResumeDownload?> DownloadAsync(Guid profileId, AuthUser user, CancellationToken cancellationToken);
    Task DeleteAsync(Guid profileId, AuthUser user, CancellationToken cancellationToken);
}

public sealed class ProfileResumeAgent(IProfileStore store, IProfileResumeStorage storage) : IProfileResumeAgent
{
    private const long MaxResumeBytes = 5 * 1024 * 1024;

    public async Task<ProfileResumeUpload> UploadAsync(Guid profileId, AuthUser user, string fileName, string contentType, long size, Stream content, CancellationToken cancellationToken)
    {
        var profile = await store.GetAsync(profileId) ?? throw new NotFoundException();
        if (profile.OwnerId != user.Id && !user.IsAdmin) throw new ForbiddenException();
        if (size <= 0 || size > MaxResumeBytes) throw new ValidationAppException(new { message = "Resume must be between 1 byte and 5 MB." });

        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (extension is not (".pdf" or ".doc" or ".docx")
            || contentType is not ("application/pdf" or "application/msword" or "application/vnd.openxmlformats-officedocument.wordprocessingml.document"))
            throw new ValidationAppException(new { message = "Resume must be a PDF, DOC, or DOCX file." });

        if (!string.IsNullOrWhiteSpace(profile.ResumeBlobName))
            await storage.DeleteAsync(profile.ResumeBlobName, cancellationToken);

        var blobName = $"profiles/{profileId}/resume-{Guid.NewGuid():N}{extension}";
        await storage.UploadAsync(blobName, content, contentType, cancellationToken);

        profile.ResumeBlobName = blobName;
        profile.ResumeFileName = Path.GetFileName(fileName);
        profile.ResumeContentType = contentType;
        profile.ResumeSize = size;
        var updated = await store.UpdateAsync(profileId, profile);
        if (updated is null) throw new ServiceUnavailableException();

        return new ProfileResumeUpload(blobName, profile.ResumeFileName, contentType, size);
    }

    public async Task<ProfileResumeDownload?> DownloadAsync(Guid profileId, AuthUser user, CancellationToken cancellationToken)
    {
        var profile = await store.GetAsync(profileId) ?? throw new NotFoundException();
        if (profile.OwnerId != user.Id && !user.IsAdmin) throw new ForbiddenException();
        if (string.IsNullOrWhiteSpace(profile.ResumeBlobName)
            || string.IsNullOrWhiteSpace(profile.ResumeFileName)
            || string.IsNullOrWhiteSpace(profile.ResumeContentType))
            return null;

        return await storage.DownloadAsync(
            profile.ResumeBlobName,
            profile.ResumeFileName,
            profile.ResumeContentType,
            cancellationToken);
    }

    public async Task DeleteAsync(Guid profileId, AuthUser user, CancellationToken cancellationToken)
    {
        var profile = await store.GetAsync(profileId) ?? throw new NotFoundException();
        if (profile.OwnerId != user.Id && !user.IsAdmin) throw new ForbiddenException();

        if (!string.IsNullOrWhiteSpace(profile.ResumeBlobName))
            await storage.DeleteAsync(profile.ResumeBlobName, cancellationToken);

        profile.ResumeBlobName = null;
        profile.ResumeFileName = null;
        profile.ResumeContentType = null;
        profile.ResumeSize = null;
        var updated = await store.UpdateAsync(profileId, profile);
        if (updated is null) throw new ServiceUnavailableException();
    }
}
