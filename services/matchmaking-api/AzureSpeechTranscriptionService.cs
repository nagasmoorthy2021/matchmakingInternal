using Azure.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.CognitiveServices.Speech;
using Microsoft.CognitiveServices.Speech.Audio;

namespace MatchMaking.Api;

public interface ISpeechTranscriptionService
{
    Task<string> TranscribeAsync(Stream wavAudio, CancellationToken cancellationToken);
}

public sealed class AzureSpeechTranscriptionService(IConfiguration configuration, TokenCredential credential) : ISpeechTranscriptionService
{
    private const int MaxAudioBytes = 5 * 1024 * 1024;

    public async Task<string> TranscribeAsync(Stream wavAudio, CancellationToken cancellationToken)
    {
        var endpoint = configuration["Speech:Endpoint"];
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var endpointUri))
            throw new ServiceUnavailableException();

        var temporaryPath = Path.Combine(Path.GetTempPath(), $"matchmaking-{Guid.NewGuid():N}.wav");
        try
        {
            await CopyBoundedAsync(wavAudio, temporaryPath, cancellationToken);
            await ValidateWaveHeaderAsync(temporaryPath, cancellationToken);

            var key = configuration["Speech:Key"];
            var speechConfig = CreateSpeechConfig(endpointUri, key);
            speechConfig.SpeechRecognitionLanguage = configuration["Speech:Language"] ?? "en-US";

            using var audioConfig = AudioConfig.FromWavFileInput(temporaryPath);
            using var recognizer = new SpeechRecognizer(speechConfig, audioConfig);
            var result = await recognizer.RecognizeOnceAsync();
            if (result.Reason == ResultReason.RecognizedSpeech) return result.Text;
            if (result.Reason == ResultReason.NoMatch) return string.Empty;
            throw new ServiceUnavailableException();
        }
        finally
        {
            try { File.Delete(temporaryPath); }
            catch (IOException) { }
        }
    }

    private SpeechConfig CreateSpeechConfig(Uri endpoint, string? key)
    {
        var hostParts = endpoint.Host.Split('.');
        var region = configuration["Speech:Region"];
        if (string.IsNullOrWhiteSpace(region)
            && hostParts.Length == 5
            && hostParts[1] == "api"
            && hostParts[2] == "cognitive"
            && hostParts[3] == "microsoft"
            && hostParts[4] == "com")
            region = hostParts[0];

        if (!string.IsNullOrWhiteSpace(key) && !string.IsNullOrWhiteSpace(region))
            return SpeechConfig.FromSubscription(key, region);

        return string.IsNullOrWhiteSpace(key)
            ? SpeechConfig.FromEndpoint(endpoint, credential)
            : SpeechConfig.FromEndpoint(endpoint, key);
    }

    private static async Task CopyBoundedAsync(Stream source, string destination, CancellationToken cancellationToken)
    {
        await using var output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        var buffer = new byte[81920];
        var totalBytes = 0;
        int bytesRead;
        while ((bytesRead = await source.ReadAsync(buffer, cancellationToken)) > 0)
        {
            totalBytes += bytesRead;
            if (totalBytes > MaxAudioBytes) throw new ValidationAppException(null);
            await output.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
        }
        if (totalBytes == 0) throw new ValidationAppException(null);
    }

    private static async Task ValidateWaveHeaderAsync(string path, CancellationToken cancellationToken)
    {
        var header = new byte[12];
        await using var input = File.OpenRead(path);
        var bytesRead = await input.ReadAsync(header, cancellationToken);
        if (bytesRead != header.Length
            || !header.AsSpan(0, 4).SequenceEqual("RIFF"u8)
            || !header.AsSpan(8, 4).SequenceEqual("WAVE"u8))
            throw new ValidationAppException(null);
    }
}