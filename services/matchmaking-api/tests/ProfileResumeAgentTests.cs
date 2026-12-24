using System.Text;
using MatchMaking.Api;

namespace MatchMaking.Api.Tests;

public sealed class ProfileResumeAgentTests
{
    [Fact]
    public async Task Upload_replaces_resume_and_updates_profile_metadata()
    {
        var profile = new ProfileRecord { Id = Guid.NewGuid(), OwnerId = Guid.NewGuid() };
        var store = new ResumeRecordingStore(profile);
        var storage = new ResumeRecordingStorage();
        var agent = new ProfileResumeAgent(store, storage);

        await using var content = new MemoryStream(Encoding.UTF8.GetBytes("resume"));
        var result = await agent.UploadAsync(
            profile.Id,
            new AuthUser(profile.OwnerId, "User", "user@example.com", false),
            "resume.pdf",
            "application/pdf",
            content.Length,
            content,
            CancellationToken.None);

        Assert.Equal("resume.pdf", result.FileName);
        Assert.Equal("application/pdf", result.ContentType);
        Assert.True(storage.Uploaded);
        Assert.Equal("resume.pdf", profile.ResumeFileName);
        Assert.Equal("application/pdf", profile.ResumeContentType);
        Assert.Equal(content.Length, profile.ResumeSize);
        Assert.True(store.Updated);
    }

    [Fact]
    public async Task Upload_rejects_wrong_type()
    {
        var profile = new ProfileRecord { Id = Guid.NewGuid(), OwnerId = Guid.NewGuid() };
        var agent = new ProfileResumeAgent(new ResumeRecordingStore(profile), new ResumeRecordingStorage());

        await using var content = new MemoryStream([1, 2, 3]);
        await Assert.ThrowsAsync<ValidationAppException>(() => agent.UploadAsync(
            profile.Id,
            new AuthUser(profile.OwnerId, "User", "user@example.com", false),
            "resume.txt",
            "text/plain",
            content.Length,
            content,
            CancellationToken.None));
    }

    [Fact]
    public async Task Upload_rejects_profile_from_another_owner()
    {
        var profile = new ProfileRecord { Id = Guid.NewGuid(), OwnerId = Guid.NewGuid() };
        var agent = new ProfileResumeAgent(new ResumeRecordingStore(profile), new ResumeRecordingStorage());

        await using var content = new MemoryStream(Encoding.UTF8.GetBytes("resume"));
        await Assert.ThrowsAsync<ForbiddenException>(() => agent.UploadAsync(
            profile.Id,
            new AuthUser(Guid.NewGuid(), "Other", "other@example.com", false),
            "resume.pdf",
            "application/pdf",
            content.Length,
            content,
            CancellationToken.None));
    }

    private sealed class ResumeRecordingStore(ProfileRecord profile) : IProfileStore
    {
        public bool Updated { get; private set; }

        public Task<IReadOnlyList<ProfileRecord>> ListAsync(Guid? ownerId, ProfileVisibility? visibility, string? query, bool approvedOnly, string? location = null, string[]? interests = null) =>
            Task.FromResult<IReadOnlyList<ProfileRecord>>([]);
        public Task<IReadOnlyList<ProfileRecord>> AdminListAsync(ReviewStatus status) =>
            Task.FromResult<IReadOnlyList<ProfileRecord>>([]);
        public Task<ProfileRecord?> GetAsync(Guid id) => Task.FromResult<ProfileRecord?>(profile);
        public Task<ProfileRecord> CreateAsync(ProfileRecord created) => Task.FromResult(created);
        public Task<ProfileRecord?> UpdateAsync(Guid id, ProfileRecord updated)
        {
            Updated = true;
            return Task.FromResult<ProfileRecord?>(updated);
        }
        public Task<bool> DeleteAsync(Guid id) => Task.FromResult(true);
        public Task<ProfileRecord?> ReviewAsync(Guid id, ReviewStatus status) => Task.FromResult<ProfileRecord?>(profile);
        public Task<bool> HealthAsync() => Task.FromResult(true);
    }

    private sealed class ResumeRecordingStorage : IProfileResumeStorage
    {
        public bool Uploaded { get; private set; }

        public Task UploadAsync(string blobName, Stream content, string contentType, CancellationToken cancellationToken)
        {
            Uploaded = true;
            return Task.CompletedTask;
        }

        public Task<ProfileResumeDownload?> DownloadAsync(string blobName, string fileName, string contentType, CancellationToken cancellationToken) =>
            Task.FromResult<ProfileResumeDownload?>(null);

        public Task DeleteAsync(string blobName, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
