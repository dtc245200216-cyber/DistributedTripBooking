using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Trip.Shared;
var builder=Host.CreateApplicationBuilder(args);
builder.Services.AddDbContextFactory<TripDb>(o=>o.UseNpgsql(builder.Configuration.GetConnectionString("TripDb") ?? throw new InvalidOperationException("Thiếu chuỗi kết nối TripDb")));
builder.Services.AddHostedService<MatchingWorker>();
await builder.Build().RunAsync();