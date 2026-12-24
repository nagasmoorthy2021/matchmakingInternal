using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;

namespace MatchMaking.Api.Functions;

public sealed class HealthAndDocsFunctions(IProfileStore database, IBlobClientProvider blob)
{
    [Function("Health")]
    public async Task<IActionResult> Health([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "api/health")] HttpRequest request)
    {
        var db = await database.HealthAsync();
        var storage = await blob.HealthAsync();
        var healthyCount = (db ? 1 : 0) + (storage ? 1 : 0);
        var status = healthyCount == 2 ? "healthy" : healthyCount == 1 ? "degraded" : "unhealthy";
        var code = status == "unhealthy" ? StatusCodes.Status503ServiceUnavailable : StatusCodes.Status200OK;
        var payload = new { status, services = new { database = db ? "healthy" : "unhealthy", storage = storage ? "healthy" : "unhealthy" } };
        return new JsonResult(payload) { StatusCode = code };
    }

    [Function("OpenApi")]
    public IActionResult OpenApi([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "api/openapi.json")] HttpRequest request)
    {
        var spec = new
        {
            openapi = "3.0.3",
            info = new { title = "MatchMaking API", version = "1.0.0" },
            paths = new
            {
                health = new { get = new { responses = new { _200 = new { description = "Healthy" } } } },
                profiles = new { get = new { responses = new { _200 = new { description = "Profile list" } } } }
            }
        };
        return new JsonResult(spec);
    }
}
