![DotNetRateLimiter](https://raw.githubusercontent.com/sa-es-ir/DotNet.RateLimit/main/rate-limit-300.png)

[![Build Status](https://dev.azure.com/SaeedDevOps/Top_Engineering/_apis/build/status%2Fsa-es-ir.DotNet.RateLimit?branchName=main)](https://dev.azure.com/SaeedDevOps/Top_Engineering/_build/latest?definitionId=4&branchName=main)
[![NuGet](https://img.shields.io/nuget/v/DotNetRateLimiter.svg)](https://www.nuget.org/packages/DotNetRateLimiter/)
[![NuGet](https://img.shields.io/nuget/dt/DotNetRateLimiter.svg)](https://www.nuget.org/packages/DotNetRateLimiter/)
[![GitHub stars](https://img.shields.io/github/stars/SaeedEsmaeelinejad/DotNet.RateLimit.svg)](https://github.com/SaeedEsmaeelinejad/DotNet.RateLimit/stargazers)

# DotNetRateLimiter

This is a RateLimit that works with ActionFilters and EndPointFilters! An approach designed to control the request rate
for a specific Action, Controller, or minimal endpoint. The idea behind this solution is to solve the middleware problem
because the [Middlewares](https://docs.microsoft.com/en-us/aspnet/core/fundamentals/middleware/?view=aspnetcore-6.0)
affects all requests, but with filters, you can limit some of the critical endpoints.

It also supports `HttpTrigger` functions in **Azure Functions** (isolated worker) through the separate `DotNetRateLimiter.AzureFunctions` package, see [Using with Azure Functions](https://github.com/sa-es-ir/DotNet.RateLimit#using-with-azure-functions-isolated-worker).

Rate Limit uses **In-Memory** cache by default, but if you set up a **Redis** connection, it will use Redis. It is
recommended to use Redis for checking the rate limit in distributed applications. By default, it limits the IP
address, but you can set an identifier (default name is ClientId) in the request headers, and the header name is configurable.

## How to add in DI

You can add RateLimit in Startup like this:

```csharp
using DotNet.RateLimiter;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRateLimitService(builder.Configuration);
```

## How to use

You can see the **Demo** project to know how to use it in all scenarios, and also you can follow this article in [**Medium**](https://medium.com/@s.esmaeelinejad/net-6-ratelimit-with-actionfilters-918a1aacb5fa).

### Simple usage

Using RateLimit without any parameters

```csharp
[HttpGet("")]
[RateLimit(PeriodInSec = 60, Limit = 3)]
public IEnumerable<WeatherForecast> Get()
{
    ....
}
```

For MinimalAPI **.NET 8+**

```csharp
app.MapGet("/weatherforecast", () =>
{
    return Results.Ok();
})
.WithRateLimiter(options =>
{
    options.PeriodInSec = 60;
    options.Limit = 3;
});
```

### Using Route parameters

```csharp
[HttpGet("by-route/{id}")]
[RateLimit(PeriodInSec = 60, Limit = 3, RouteParams = "id")]
public IEnumerable<WeatherForecast> Get(int id)
{
   ....
}
```

For MinimalAPI **.NET 8+**

```csharp
app.MapGet("/weatherforecast/{id}", (int id) =>
{
    return Results.Ok();
})
.WithRateLimiter(options =>
{
    options.PeriodInSec = 60;
    options.Limit = 3;
    options.RouteParams = "id";
});
```

### Using Query parameters

```csharp
[HttpGet("by-query/{id}")]
[RateLimit(PeriodInSec = 60, Limit = 3, RouteParams = "id", QueryParams = "name,family")]
public IEnumerable<WeatherForecast> Get(int id, string name, [FromQuery] List<string> family)
{
    ....
}
```

For MinimalAPI **.NET 8+**

```csharp
app.MapGet("/weatherforecast/{id}", (int id, string name, string family) =>
{
    return Results.Ok();
})
.WithRateLimiter(options =>
{
    options.PeriodInSec = 60;
    options.Limit = 2;
    options.QueryParams = "name,family";
    options.RouteParams = "id";
});
```

### Using with Body parameters (Only for ActionFilters)

```csharp
// body parameter only works on root parameters and does not work on nested parameters.
[HttpPut]
[RateLimit(PeriodInSec = 60, Limit = 3, BodyParams = "name" )]
public IActionResult Update([FromBody] BodyRequest request)
{
	....
}

.... 
public class BodyRequest 
{
  public string Name { get; set; }
}
```

### Using on Controller

```csharp
//if Scope set to Controller then the rate limit works on all actions and no matter which actions call
//the default value is Action which means the rate limit checks each action separately
[RateLimit(Limit = 3, PeriodInSec = 60, Scope = RateLimitScope.Controller)]
public class RateLimitOnAllController : ControllerBase
{ .... }
```

### Ignoring rate limit in case of use on Controller

```csharp
[RateLimit(Limit = 3, PeriodInSec = 60, Scope = RateLimitScope.Controller)]
public class RateLimitOnAllController : ControllerBase
{
    [HttpGet("")]
    [IgnoreRateLimit]//ignore rate limit for this action
    public IEnumerable<WeatherForecast> Get()
    {
      ....
    }
}
```
### Using with Azure Functions (isolated worker)

Azure Functions **isolated worker** apps can use the same `[RateLimit]` attribute on `HttpTrigger` functions. Install the separate package (it keeps the Functions Worker dependencies out of the core package):

```
dotnet add package DotNetRateLimiter.AzureFunctions
```

Register the rate limit service and add `RateLimitFunctionMiddleware` in `Program.cs`:

```csharp
using DotNet.RateLimiter;
using DotNet.RateLimiter.Functions;
using Microsoft.Extensions.Hosting;

var builder = new HostBuilder()
    .ConfigureFunctionsWorkerDefaults(app =>
    {
        app.UseMiddleware<RateLimitFunctionMiddleware>();
    })
    .ConfigureServices((context, services) =>
    {
        services.AddRateLimitService(context.Configuration);
    });

using var host = builder.Build();
host.Run();
```

Then put the attribute on the function method:

```csharp
[Function("WeatherForecast")]
[RateLimit(PeriodInSec = 60, Limit = 3)]
public HttpResponseData Run([HttpTrigger(AuthorizationLevel.Anonymous, "get")] HttpRequestData req)
{
    ....
}
```

> In the Functions path `BodyParams` and `Scope` are ignored (`PeriodInSec`, `Limit`, `RouteParams`, and `QueryParams` are honored). The client IP is read from the header configured by `IpHeaderName` (default `X-Forwarded-For`), because the isolated worker has no `HttpContext` connection. Requests with no IP in that header and no `ClientIdentifier` value are not rate limited (a warning is logged) instead of sharing one bucket. The first address in `X-Forwarded-For` is sent by the client and can be spoofed, so for limits that must hold against abusive clients, set `ClientIdentifier` to a header your gateway (e.g. API Management) sets from an authenticated identity. This middleware is for `ConfigureFunctionsWorkerDefaults`; with `ConfigureFunctionsWebApplication` (ASP.NET Core integration) it passes requests through.

### Using Existing Redis Connections

If your application already has Redis infrastructure, you can reuse existing connections instead of creating new ones:

```csharp
using DotNet.RateLimiter;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

// Setup your existing Redis connection
var multiplexer = ConnectionMultiplexer.Connect("your-connection-string");
builder.Services.AddSingleton<IConnectionMultiplexer>(multiplexer);

// Use existing connection with rate limiting
builder.Services.AddRateLimitService(builder.Configuration, multiplexer);

// Or use existing database
var database = multiplexer.GetDatabase();
builder.Services.AddRateLimitService(builder.Configuration, database);
```

📖 **[Read more about using existing Redis connections](https://github.com/sa-es-ir/DotNet.RateLimit/blob/main/USAGE_EXISTING_REDIS.md)**

### Custom configuration

RateLimitOption in appsettings.json

```csharp
"RateLimitOption": {
    "EnableRateLimit": true, //Optional: if set false rate limit will be disabled, default is true
    "HttpStatusCode": 429, //Optional: default is 429
    "ErrorMessage": "Rate limit Exceeded", //Optional: default is Rate limit Exceeded
    "IpHeaderName": "X-Forwarded-For" //Optional: header name for getting the IP address, default is X-Forwarded-For
    "RedisConnection": "127.0.0.1:6379", //Optional
    "IpWhiteList": ["::1"], //Optional
    "ClientIdentifier": "X-Client-Id" //Optional: for getting client id from the request header if this is present the rate limit won't use IP but ClientId
    "ClientIdentifierWhiteList": ["test-client"] //Optional
  }
```

### Custom Response Structure

You can customize the JSON response structure when rate limiting is triggered by using the `ResponseStructure` property in your configuration. This allows you to match your API's response format standards.

**Configuration:**

```json
"RateLimitOption": {
    "HttpStatusCode": 429,
    "ErrorMessage": "Rate limit Exceeded",
    "ResponseStructure": "{\"error\": {\"message\": \"$(ErrorMessage)\", \"code\": $(HttpStatusCode)}}"
}
```

**Supported Placeholders:**

- `$(ErrorMessage)` - Replaced with the configured error message
- `$(HttpStatusCode)` - Replaced with the HTTP status code number

**Default Response (when ResponseStructure is not set):**

```json
{
  "message": "Rate limit Exceeded",
  "code": 429
}
```

**Custom Response Example:**

With the configuration above, when rate limiting is triggered, the response will be:

```json
{
  "error": {
    "message": "Rate limit Exceeded",
    "code": 429
  }
}
```

**More Examples:**

Simple flat structure:
```json
"ResponseStructure": "{\"message\": \"$(ErrorMessage)\", \"statusCode\": $(HttpStatusCode)}"
```

Nested structure with additional fields:
```json
"ResponseStructure": "{\"success\": false, \"error\": {\"type\": \"RateLimitError\", \"message\": \"$(ErrorMessage)\", \"code\": $(HttpStatusCode)}}"
```

The feature is fully backward compatible - existing applications will continue to work without any changes.
