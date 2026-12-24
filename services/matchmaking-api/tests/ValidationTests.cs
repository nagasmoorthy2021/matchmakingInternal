using FluentValidation;

namespace MatchMaking.Api.Tests;

public sealed class ValidationTests
{
    [Fact]
    public async Task Register_rejects_short_password()
    {
        var validator = new RegisterValidator();
        var result = await validator.ValidateAsync(new RegisterRequest("Maya", "maya@example.com", "short"));
        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task Create_profile_accepts_sample_content()
    {
        var validator = new CreateProfileValidator();
        var result = await validator.ValidateAsync(new CreateProfileRequest(
            "Noah Williams", "Denver, CO",
            ["Climbing", "coffee", "live music"], "Visible"));
        Assert.True(result.IsValid);
    }
}
