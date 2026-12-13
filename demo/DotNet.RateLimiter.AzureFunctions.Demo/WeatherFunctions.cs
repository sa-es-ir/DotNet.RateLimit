using System.Net;
using DotNet.RateLimiter.ActionFilters;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

namespace DotNet.RateLimiter.AzureFunctions.Demo;

public class WeatherFunctions
{
    // 3 requests per minute per client IP (read from the X-Forwarded-For header)
    [Function("WeatherForecast")]
    [RateLimit(PeriodInSec = 60, Limit = 3)]
    public async Task<HttpResponseData> Get(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "weatherforecast")] HttpRequestData req)
    {
        var response = req.CreateResponse(HttpStatusCode.OK);
        await response.WriteStringAsync("Sunny");
        return response;
    }

    // 2 requests per minute per client IP and per {id}
    [Function("WeatherForecastById")]
    [RateLimit(PeriodInSec = 60, Limit = 2, RouteParams = "id")]
    public async Task<HttpResponseData> GetById(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "weatherforecast/{id}")] HttpRequestData req,
        string id)
    {
        var response = req.CreateResponse(HttpStatusCode.OK);
        await response.WriteStringAsync($"Sunny in {id}");
        return response;
    }
}
