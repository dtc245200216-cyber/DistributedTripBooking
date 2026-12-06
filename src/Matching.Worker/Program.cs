using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
var builder=Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<MatchingWorker>();
await builder.Build().RunAsync();