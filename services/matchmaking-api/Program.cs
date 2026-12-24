extern alias IdentityAssembly;

using FluentValidation;
using MatchMaking.Api;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

var builder = FunctionsApplication.CreateBuilder(args);
builder.ConfigureFunctionsWebApplication();
builder.Services.Configure<Microsoft.AspNetCore.Http.Json.JsonOptions>(options =>
{
    options.SerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
});

var appDb = builder.Configuration.GetConnectionString("AppDb")
    ?? "Host=127.0.0.1;Port=55470;Database=matchmaking;Username=matchmaking;Password=matchmaking";
builder.Services.AddDbContextFactory<AppDbContext>(options => options.UseNpgsql(appDb));
builder.Services.AddSingleton<IAuthService, JwtAuthService>();
builder.Services.AddSingleton<IProfileStore, PostgresProfileStore>();
builder.Services.AddSingleton<Azure.Core.TokenCredential>(_ => new IdentityAssembly::Azure.Identity.DefaultAzureCredential());
builder.Services.AddSingleton<ISpeechTranscriptionService, AzureSpeechTranscriptionService>();
builder.Services.AddSingleton<IProfileSearchInterpreter, AzureOpenAIProfileSearchInterpreter>();
builder.Services.AddSingleton<IProfileSearchAgent, ProfileSearchAgent>();
builder.Services.AddSingleton<IProfileResumeStorage, AzureBlobProfileResumeStorage>();
builder.Services.AddSingleton<IProfileResumeAgent, ProfileResumeAgent>();

builder.Services.AddSingleton<IBlobClientProvider>(sp =>
{
    var environment = sp.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>()["AZURE_FUNCTIONS_ENVIRONMENT"];
    return environment == "Development"
        ? new AzuriteBlobClientProvider(sp.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>())
        : new ManagedIdentityBlobClientProvider(sp.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>());
});

builder.Services.AddValidatorsFromAssemblyContaining<Program>();
builder.Services.AddApplicationInsightsTelemetryWorkerService();
builder.UseMiddleware<ExceptionMiddleware>();

var host = builder.Build();
host.Run();
