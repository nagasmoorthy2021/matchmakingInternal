using System.Text.Json;
using Azure.AI.OpenAI;
using Azure.Core;
using Azure;
using Microsoft.Extensions.Configuration;
using OpenAI.Chat;

namespace MatchMaking.Api;

public interface IProfileSearchInterpreter
{
    Task<ProfileSearchCriteria> InterpretAsync(string text, CancellationToken cancellationToken);
}

public interface IProfileSearchAgent
{
    Task<ProfileSearchResponse> SearchAsync(string text, CancellationToken cancellationToken);
}

public sealed record ProfileSearchResponse(
    ProfileSearchCriteria Filter,
    IReadOnlyList<ProfileRecord> Items,
    int Total);

public sealed class AzureOpenAIProfileSearchInterpreter : IProfileSearchInterpreter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly Lazy<ChatClient> _chatClient;

    public AzureOpenAIProfileSearchInterpreter(IConfiguration configuration, TokenCredential credential)
    {
        _chatClient = new Lazy<ChatClient>(() =>
        {
            var endpoint = configuration["AzureOpenAI:Endpoint"];
            var deployment = configuration["AzureOpenAI:Deployment"];
            if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var endpointUri) || string.IsNullOrWhiteSpace(deployment))
                throw new ServiceUnavailableException();

            var apiKey = configuration["AzureOpenAI:ApiKey"];
            var client = string.IsNullOrWhiteSpace(apiKey)
                ? new AzureOpenAIClient(endpointUri, credential)
                : new AzureOpenAIClient(endpointUri, new AzureKeyCredential(apiKey));
            return client.GetChatClient(deployment);
        });
    }

    public async Task<ProfileSearchCriteria> InterpretAsync(string text, CancellationToken cancellationToken)
    {
        const string instructions = """
            Convert the user's confirmed profile-search text into one JSON object with exactly these fields:
            query (string or null, for a person's name), location (string or null), interests (array of strings).
            Extract only explicit search criteria. Do not invent values. Return JSON only.
            Example: {"query":null,"location":"Denver","interests":["climbing"]}
            """;

        try
        {
            var completion = await _chatClient.Value.CompleteChatAsync(
                [new SystemChatMessage(instructions), new UserChatMessage(text)],
                cancellationToken: cancellationToken);
            var json = completion.Value.Content.FirstOrDefault()?.Text;
            if (string.IsNullOrWhiteSpace(json)) throw new ServiceUnavailableException();
            return JsonSerializer.Deserialize<ProfileSearchCriteria>(json, JsonOptions)
                ?? throw new ServiceUnavailableException();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (ServiceUnavailableException)
        {
            throw;
        }
        catch (Exception)
        {
            throw new ServiceUnavailableException();
        }
    }
}

public sealed class ProfileSearchAgent(IProfileSearchInterpreter interpreter, IProfileStore store) : IProfileSearchAgent
{
    public async Task<ProfileSearchResponse> SearchAsync(string text, CancellationToken cancellationToken)
    {
        var criteria = await interpreter.InterpretAsync(text, cancellationToken);
        var query = Normalize(criteria.Query, 100);
        var location = Normalize(criteria.Location, 150);
        var interests = (criteria.Interests ?? [])
            .Select(value => Normalize(value, 50))
            .Where(value => value is not null)
            .Select(value => value!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (interests.Length > 8 || query is null && location is null && interests.Length == 0)
            throw new ValidationAppException(new { message = "Please provide a name, location, or interest to search for." });

        var normalized = new ProfileSearchCriteria(query, location, interests);
        var items = await store.ListAsync(
            null,
            ProfileVisibility.Visible,
            normalized.Query,
            approvedOnly: true,
            normalized.Location,
            normalized.Interests);
        return new ProfileSearchResponse(normalized, items, items.Count);
    }

    private static string? Normalize(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var normalized = value.Trim();
        if (normalized.Length > maxLength) throw new ValidationAppException(null);
        return normalized;
    }
}