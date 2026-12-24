extern alias IdentityAssembly;

using Azure.Storage.Blobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace MatchMaking.Api;

public interface IProfileStore
{
    Task<IReadOnlyList<ProfileRecord>> ListAsync(Guid? ownerId, ProfileVisibility? visibility, string? query, bool approvedOnly, string? location = null, string[]? interests = null);
    Task<IReadOnlyList<ProfileRecord>> AdminListAsync(ReviewStatus status);
    Task<ProfileRecord?> GetAsync(Guid id);
    Task<ProfileRecord> CreateAsync(ProfileRecord profile);
    Task<ProfileRecord?> UpdateAsync(Guid id, ProfileRecord profile);
    Task<bool> DeleteAsync(Guid id);
    Task<ProfileRecord?> ReviewAsync(Guid id, ReviewStatus status);
    Task<bool> HealthAsync();
}

public sealed class PostgresProfileStore : IProfileStore
{
    private readonly IDbContextFactory<AppDbContext> _factory;
    public PostgresProfileStore(IDbContextFactory<AppDbContext> factory) => _factory = factory;

    public async Task<IReadOnlyList<ProfileRecord>> ListAsync(Guid? ownerId, ProfileVisibility? visibility, string? query, bool approvedOnly, string? location = null, string[]? interests = null)
    {
        await using var db = await _factory.CreateDbContextAsync();
        IQueryable<ProfileRecord> rows = db.Profiles;
        if (ownerId is Guid owner) rows = rows.Where(x => x.OwnerId == owner);
        if (visibility is ProfileVisibility value) rows = rows.Where(x => x.Visibility == value);
        if (approvedOnly) rows = rows.Where(x => x.ReviewStatus == ReviewStatus.Approved && x.Visibility == ProfileVisibility.Visible);
        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim().ToLowerInvariant();
            rows = rows.Where(x => x.Name.ToLower().Contains(term) || x.Location.ToLower().Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(location))
        {
            var term = location.Trim().ToLowerInvariant();
            rows = rows.Where(x => x.Location.ToLower().Contains(term));
        }
        foreach (var interest in interests ?? [])
        {
            var term = interest.Trim().ToLowerInvariant();
            if (term.Length > 0)
                rows = rows.Where(x => x.Interests.Any(value => value.ToLower().Contains(term)));
        }
        return await rows.OrderBy(x => x.Name).ToListAsync();
    }
    public async Task<IReadOnlyList<ProfileRecord>> AdminListAsync(ReviewStatus status)
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.Profiles.Where(x => x.ReviewStatus == status).OrderBy(x => x.SubmittedAt).ToListAsync();
    }
    public async Task<ProfileRecord?> GetAsync(Guid id)
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.Profiles.FindAsync(id);
    }
    public async Task<ProfileRecord> CreateAsync(ProfileRecord profile)
    {
        await using var db = await _factory.CreateDbContextAsync();
        db.Profiles.Add(profile);
        await db.SaveChangesAsync();
        return profile;
    }
    public async Task<ProfileRecord?> UpdateAsync(Guid id, ProfileRecord profile)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var existing = await db.Profiles.FindAsync(id);
        if (existing is null) return null;
        db.Entry(existing).CurrentValues.SetValues(profile);
        await db.SaveChangesAsync();
        return existing;
    }
    public async Task<bool> DeleteAsync(Guid id)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var existing = await db.Profiles.FindAsync(id);
        if (existing is null) return false;
        db.Profiles.Remove(existing);
        await db.SaveChangesAsync();
        return true;
    }
    public async Task<ProfileRecord?> ReviewAsync(Guid id, ReviewStatus status)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var existing = await db.Profiles.FindAsync(id);
        if (existing is null) return null;
        existing.ReviewStatus = status;
        await db.SaveChangesAsync();
        return existing;
    }
    public async Task<bool> HealthAsync()
    {
        try { await using var db = await _factory.CreateDbContextAsync(); return await db.Database.CanConnectAsync(); }
        catch { return false; }
    }
}

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request);
    Task<AuthResponse> LoginAsync(LoginRequest request);
    Task<AuthUser?> GetCurrentUserAsync(string authorization);
}

public sealed class JwtAuthService : IAuthService
{
    private readonly IConfiguration _configuration;
    private readonly IDbContextFactory<AppDbContext> _factory;
    public JwtAuthService(IConfiguration configuration, IDbContextFactory<AppDbContext> factory)
    {
        _configuration = configuration;
        _factory = factory;
    }
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var email = request.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(x => x.Email == email)) throw new ConflictException("An account already exists for this email.");
        var user = new UserAccount { Name = request.Name, Email = email, PasswordHash = Hash(request.Password), IsAdmin = false };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        var authUser = new AuthUser(user.Id, user.Name, user.Email, user.IsAdmin);
        return new AuthResponse(CreateToken(authUser), authUser);
    }
    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(x => x.Email == email);
        if (user is null || !FixedHashEquals(user.PasswordHash, Hash(request.Password))) throw new UnauthorizedException();
        var authUser = new AuthUser(user.Id, user.Name, user.Email, user.IsAdmin);
        return new AuthResponse(CreateToken(authUser), authUser);
    }
    public async Task<AuthUser?> GetCurrentUserAsync(string authorization)
    {
        if (string.IsNullOrWhiteSpace(authorization)) return null;
        var token = authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? authorization[7..] : authorization;
        var signingKey = GetSigningKeyBytes();
        var issuer = _configuration["Auth:Issuer"] ?? "MatchMaking";
        var audience = _configuration["Auth:Audience"] ?? "MatchMaking.Web";
        var handler = new JwtSecurityTokenHandler();
        ClaimsPrincipal principal;
        SecurityToken validatedToken;
        try
        {
            principal = handler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(signingKey),
                ValidateIssuer = true,
                ValidIssuer = issuer,
                ValidateAudience = true,
                ValidAudience = audience,
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                ValidateLifetime = true,
                RequireExpirationTime = true,
                RequireSignedTokens = true,
                ClockSkew = TimeSpan.FromMinutes(1)
            }, out validatedToken);
        }
        catch (SecurityTokenException) { return null; }
        catch (ArgumentException) { return null; }
        catch (FormatException) { return null; }
        catch (System.Text.Json.JsonException) { return null; }

        if (validatedToken is not JwtSecurityToken jwt
            || !string.Equals(jwt.Header.Alg, SecurityAlgorithms.HmacSha256, StringComparison.Ordinal))
            return null;

        var subject = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (!Guid.TryParse(subject, out var id)) return null;

        await using var db = await _factory.CreateDbContextAsync();
        var user = await db.Users.FindAsync(id);
        return user is null ? null : new AuthUser(user.Id, user.Name, user.Email, user.IsAdmin);
    }
    private static string Hash(string password) =>
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(password)));
    private static bool FixedHashEquals(string expected, string actual) =>
        System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(Convert.FromHexString(expected), Convert.FromHexString(actual));
    private string CreateToken(AuthUser user)
    {
        var key = GetSigningKeyBytes();
        var issuer = _configuration["Auth:Issuer"] ?? "MatchMaking";
        var audience = _configuration["Auth:Audience"] ?? "MatchMaking.Web";
        var creds = new Microsoft.IdentityModel.Tokens.SigningCredentials(
            new SymmetricSecurityKey(key),
            Microsoft.IdentityModel.Tokens.SecurityAlgorithms.HmacSha256);
        var jwt = new System.IdentityModel.Tokens.Jwt.JwtSecurityToken(issuer, audience,
            [
                new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.NameIdentifier, user.Id.ToString()),
                new System.Security.Claims.Claim("sub", user.Id.ToString())
            ],
            expires: DateTime.UtcNow.AddHours(8), signingCredentials: creds);
        return new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().WriteToken(jwt);
    }

    private byte[] GetSigningKeyBytes()
    {
        var key = _configuration["Auth:SigningKey"] ?? throw new InvalidOperationException("Auth signing key is required.");
        var bytes = Encoding.UTF8.GetBytes(key);
        if (bytes.Length < 32) throw new InvalidOperationException("Auth signing key must be at least 32 bytes.");
        return bytes;
    }
}

public interface IBlobClientProvider
{
    BlobContainerClient GetContainerClient(string containerName);
    Task<bool> HealthAsync();
}
public sealed class AzuriteBlobClientProvider : IBlobClientProvider
{
    private readonly BlobServiceClient _client;
    public AzuriteBlobClientProvider(IConfiguration configuration)
    {
        var connection = configuration.GetConnectionString("Storage") ?? throw new InvalidOperationException("Storage connection is required.");
        _client = new BlobServiceClient(connection);
    }
    public BlobContainerClient GetContainerClient(string containerName) => _client.GetBlobContainerClient(containerName);
    public async Task<bool> HealthAsync() { try { await _client.GetPropertiesAsync(); return true; } catch { return false; } }
}
public sealed class ManagedIdentityBlobClientProvider : IBlobClientProvider
{
    private readonly BlobServiceClient _client;
    public ManagedIdentityBlobClientProvider(IConfiguration configuration)
    {
        var endpoint = configuration["AzureStorage:Endpoint"] ?? throw new InvalidOperationException("AzureStorage:Endpoint is required in production.");
        var credential = new IdentityAssembly::Azure.Identity.DefaultAzureCredential();
        _client = new BlobServiceClient(new Uri(endpoint), credential, new BlobClientOptions());
    }
    public BlobContainerClient GetContainerClient(string containerName) => _client.GetBlobContainerClient(containerName);
    public async Task<bool> HealthAsync() { try { await _client.GetPropertiesAsync(); return true; } catch { return false; } }
}
