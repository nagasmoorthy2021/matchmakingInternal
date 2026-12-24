using MatchMaking.Api;

namespace MatchMaking.Api.Tests;

public sealed class ProfileSearchAgentTests
{
    [Fact]
    public async Task Search_interprets_confirmed_text_and_queries_only_visible_approved_profiles()
    {
        var store = new RecordingProfileStore();
        var interpreter = new FixedInterpreter(new ProfileSearchCriteria(null, " Denver ", ["Climbing", "climbing"]));
        var agent = new ProfileSearchAgent(interpreter, store);

        var result = await agent.SearchAsync("Find climbers in Denver", CancellationToken.None);

        Assert.Equal("Denver", result.Filter.Location);
        Assert.Equal(new[] { "Climbing" }, result.Filter.Interests);
        Assert.True(store.ApprovedOnly);
        Assert.Equal(ProfileVisibility.Visible, store.Visibility);
        Assert.Equal("Denver", store.Location);
        Assert.Equal(new[] { "Climbing" }, store.Interests);
    }

    [Fact]
    public async Task Search_rejects_empty_interpreted_filters()
    {
        var store = new RecordingProfileStore();
        var agent = new ProfileSearchAgent(new FixedInterpreter(new ProfileSearchCriteria(null, null, [])), store);

        await Assert.ThrowsAsync<ValidationAppException>(
            () => agent.SearchAsync("Find me someone", CancellationToken.None));
        Assert.False(store.WasQueried);
    }

    private sealed class FixedInterpreter(ProfileSearchCriteria criteria) : IProfileSearchInterpreter
    {
        public Task<ProfileSearchCriteria> InterpretAsync(string text, CancellationToken cancellationToken) => Task.FromResult(criteria);
    }

    private sealed class RecordingProfileStore : IProfileStore
    {
        public bool WasQueried { get; private set; }
        public bool ApprovedOnly { get; private set; }
        public ProfileVisibility? Visibility { get; private set; }
        public string? Location { get; private set; }
        public string[]? Interests { get; private set; }

        public Task<IReadOnlyList<ProfileRecord>> ListAsync(Guid? ownerId, ProfileVisibility? visibility, string? query, bool approvedOnly, string? location = null, string[]? interests = null)
        {
            WasQueried = true;
            ApprovedOnly = approvedOnly;
            Visibility = visibility;
            Location = location;
            Interests = interests;
            return Task.FromResult<IReadOnlyList<ProfileRecord>>([]);
        }

        public Task<IReadOnlyList<ProfileRecord>> AdminListAsync(ReviewStatus status) => Task.FromResult<IReadOnlyList<ProfileRecord>>([]);
        public Task<ProfileRecord?> GetAsync(Guid id) => Task.FromResult<ProfileRecord?>(null);
        public Task<ProfileRecord> CreateAsync(ProfileRecord profile) => Task.FromResult(profile);
        public Task<ProfileRecord?> UpdateAsync(Guid id, ProfileRecord profile) => Task.FromResult<ProfileRecord?>(null);
        public Task<bool> DeleteAsync(Guid id) => Task.FromResult(false);
        public Task<ProfileRecord?> ReviewAsync(Guid id, ReviewStatus status) => Task.FromResult<ProfileRecord?>(null);
        public Task<bool> HealthAsync() => Task.FromResult(true);
    }
}