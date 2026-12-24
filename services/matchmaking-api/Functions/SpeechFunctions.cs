using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;

namespace MatchMaking.Api.Functions;

public sealed class SpeechFunctions(ISpeechTranscriptionService transcription, IAuthService auth)
{
    private const int MaxAudioBytes = 5 * 1024 * 1024;

    [Function("TranscribeSearchAudio")]
    public async Task<IActionResult> Transcribe(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "api/speech/transcribe")] HttpRequest request)
    {
        var user = await auth.GetCurrentUserAsync(request.Headers.Authorization.ToString());
        if (user is null) throw new UnauthorizedException();
        if (!string.Equals(request.ContentType?.Split(';')[0], "audio/wav", StringComparison.OrdinalIgnoreCase))
            throw new ValidationAppException(new { contentType = "Audio must be sent as audio/wav." });
        if (request.ContentLength is > MaxAudioBytes) throw new ValidationAppException(null);

        var transcript = await transcription.TranscribeAsync(request.Body, request.HttpContext.RequestAborted);
        if (string.IsNullOrWhiteSpace(transcript))
            throw new ValidationAppException(new { transcript = "No speech was recognized." });
        return new JsonResult(new { transcript });
    }
}