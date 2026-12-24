namespace MatchMaking.Api;

[System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter))]
public enum ProfileVisibility { Visible, Limited, Private }
[System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter))]
public enum ReviewStatus { Pending, Approved, Rejected, Blacklisted }

public sealed class ProfileRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OwnerId { get; set; }
    public string Name { get; set; } = "";
    public string Location { get; set; } = "";
    public string[] Interests { get; set; } = [];
    public ProfileVisibility Visibility { get; set; } = ProfileVisibility.Visible;
    public ReviewStatus ReviewStatus { get; set; } = ReviewStatus.Pending;
    public string? SubmittedAt { get; set; }
    public string? ResumeBlobName { get; set; }
    public string? ResumeFileName { get; set; }
    public string? ResumeContentType { get; set; }
    public long? ResumeSize { get; set; }
}

public sealed record CreateProfileRequest(string Name, string Location, string[] Interests, string Visibility);
public sealed record UpdateProfileRequest(string Name, string Location, string[] Interests, string Visibility);
public sealed record ReviewProfileRequest(string Decision);
public sealed record ProfileSearchRequest(string Text);
public sealed record ProfileSearchCriteria(string? Query, string? Location, string[] Interests);
public sealed record RegisterRequest(string Name, string Email, string Password);
public sealed record LoginRequest(string Email, string Password);
public sealed record AuthUser(Guid Id, string Name, string Email, bool IsAdmin);
public sealed record AuthResponse(string Token, AuthUser User);

public sealed class UserAccount
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public bool IsAdmin { get; set; }
}
