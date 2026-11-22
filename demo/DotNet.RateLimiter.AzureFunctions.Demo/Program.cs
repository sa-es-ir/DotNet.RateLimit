using DotNet.RateLimiter;
using DotNet.RateLimiter.Functions;
using Microsoft.Extensions.Hosting;

// RateLimitFunctionMiddleware works with ConfigureFunctionsWorkerDefaults (not ConfigureFunctionsWebApplication)
var host = new HostBuilder()
    .ConfigureFunctionsWorkerDefaults(app =>
    {
        app.UseMiddleware<RateLimitFunctionMiddleware>();
    })
    .ConfigureServices((context, services) =>
    {
        services.AddRateLimitService(context.Configuration);
    })
    .Build();

host.Run();
