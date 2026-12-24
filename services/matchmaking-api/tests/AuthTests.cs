using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using MatchMaking.Api;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace MatchMaking.Api.Tests;

public sealed class AuthTests
{
    private const string SigningKey = "test-signing-key-with-at-least-32-bytes";
    private const string Issuer = "MatchMaking";
    private const string Audience = "MatchMaking.Web";

    [Fact]
    public async Task GetCurrentUser_rejects_unsigned_token_before_database_lookup()
    {
        var token = CreateToken(DateTime.UtcNow.AddMinutes(5), null);
        var service = CreateService();

        var user = await service.GetCurrentUserAsync($"Bearer {token}");

        Assert.Null(user);
    }

    [Fact]
    public async Task GetCurrentUser_rejects_expired_token_before_database_lookup()
    {
        var token = CreateToken(DateTime.UtcNow.AddMinutes(-5), SigningKey);
        var service = CreateService();

        var user = await service.GetCurrentUserAsync($"Bearer {token}");

        Assert.Null(user);
    }

    [Fact]
    public async Task GetCurrentUser_accepts_valid_token_before_database_lookup()
    {
        var token = CreateToken(DateTime.UtcNow.AddMinutes(5), SigningKey);
        var service = CreateService();

        await Assert.ThrowsAsync<DatabaseAccessAttemptedException>(
            () => service.GetCurrentUserAsync($"Bearer {token}"));
    }

    private static JwtAuthService CreateService()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Auth:SigningKey"] = SigningKey,
                ["Auth:Issuer"] = Issuer,
                ["Auth:Audience"] = Audience
            })
            .Build();

        return new JwtAuthService(configuration, new DatabaseAccessGuard());
    }

    private static string CreateToken(DateTime expires, string? signingKey)
    {
        var claims = new[] { new Claim(JwtRegisteredClaimNames.Sub, Guid.NewGuid().ToString()) };
        var credentials = signingKey is null
            ? null
            : new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
                SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(Issuer, Audience, claims, expires: expires, signingCredentials: credentials);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private sealed class DatabaseAccessGuard : IDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext() => throw new DatabaseAccessAttemptedException();

        public Task<AppDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default) =>
            throw new DatabaseAccessAttemptedException();
    }

    private sealed class DatabaseAccessAttemptedException : Exception { }
}
