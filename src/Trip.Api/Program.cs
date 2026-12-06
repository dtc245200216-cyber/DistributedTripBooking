using Microsoft.EntityFrameworkCore;
using Trip.Shared;
var builder=WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<TripDb>(o=>o.UseNpgsql(builder.Configuration.GetConnectionString("TripDb") ?? throw new InvalidOperationException("Missing TripDb connection")));
var app=builder.Build();
using(var scope=app.Services.CreateScope()) { await scope.ServiceProvider.GetRequiredService<TripDb>().Database.EnsureCreatedAsync(); }
app.MapGet("/",()=> "Trip API");
app.Run();