using Microsoft.EntityFrameworkCore;
using Trip.Shared;
using System.Text.Json.Serialization;
var builder=WebApplication.CreateBuilder(args);
builder.Services.ConfigureHttpJsonOptions(o=>o.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddDbContext<TripDb>(o=>o.UseNpgsql(builder.Configuration.GetConnectionString("TripDb") ?? throw new InvalidOperationException("Thiếu chuỗi kết nối TripDb")));
builder.Services.AddSingleton<TripPublisher>();
builder.Services.AddSignalR().AddJsonProtocol(o=>o.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddHostedService<StatusRelay>();
var app=builder.Build();
app.UseStaticFiles();
app.MapHub<TripHub>("/hubs/trips");
using(var scope=app.Services.CreateScope()) { await scope.ServiceProvider.GetRequiredService<TripDb>().Database.EnsureCreatedAsync(); }
app.MapGet("/",()=> Results.Redirect("/web/index.html"));
app.MapGet("/health",()=>Results.Ok(new { service="Trip.Api", status="Healthy" }));
app.MapGet("/health/ready", async (TripDb db, IConfiguration config, CancellationToken ct) => {
 using var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct);
 timeout.CancelAfter(TimeSpan.FromSeconds(5));
 bool database=false, rabbitmq=false;
 try { database=await db.Database.CanConnectAsync(timeout.Token); }
 catch(Exception) when(!ct.IsCancellationRequested) { }
 try {
  var factory=new RabbitMQ.Client.ConnectionFactory { Uri=new Uri(config["RabbitMQ:Uri"] ?? throw new InvalidOperationException("Thiếu địa chỉ RabbitMQ")) };
  await using var connection=await factory.CreateConnectionAsync(cancellationToken:timeout.Token);
  rabbitmq=connection.IsOpen;
 } catch(Exception) when(!ct.IsCancellationRequested) { }
 bool ready=database && rabbitmq;
 return Results.Json(new { service="Trip.Api", status=ready?"Healthy":"Unhealthy", database, rabbitmq }, statusCode:ready?200:503);
});
app.MapGet("/passengers",async (TripDb db)=>Results.Ok(await db.Passengers.AsNoTracking().OrderBy(p=>p.Id).Select(p=>new { p.Id,p.FullName }).ToListAsync()));
app.MapPost("/trips",async (CreateTrip input,TripDb db,TripPublisher publisher,ILogger<Program> log)=>{
 if(string.IsNullOrWhiteSpace(input.PickupLocation)||string.IsNullOrWhiteSpace(input.Destination)||input.PickupLocation.Trim().Length>250||input.Destination.Trim().Length>250||string.Equals(input.PickupLocation.Trim(),input.Destination.Trim(),StringComparison.OrdinalIgnoreCase)||!await db.Passengers.AnyAsync(p=>p.Id==input.UserId)) return Results.BadRequest("Hành khách hoặc địa điểm không hợp lệ");
 var trip=new Trip{UserId=input.UserId,PickupLocation=input.PickupLocation.Trim(),Destination=input.Destination.Trim()};
 db.Trips.Add(trip); await db.SaveChangesAsync(); log.LogInformation("Đã tạo chuyến xe {TripId}",trip.Id);
 var evt=TripLifecycle.Event(trip,null);
 await PublishStatus(evt,app.Configuration,log);
 log.LogInformation("Sự kiện trạng thái {EventId}: chuyến {TripId}, {Status}",evt.EventId,evt.TripId,evt.Status);
 try { await publisher.PublishAsync(trip.Id); } catch(Exception ex){ log.LogError(ex,"Đã lưu chuyến {TripId}; Worker sẽ kiểm tra lại",trip.Id); }
 return Results.Created($"/trips/{trip.Id}",trip);
});
app.MapGet("/trips/{id:int}",async (int id,TripDb db)=> await db.Trips.FindAsync(id) is Trip t ? Results.Ok(t):Results.NotFound());
app.MapGet("/users/{userId:int}/trips",async (int userId,TripDb db)=>Results.Ok(await db.Trips.AsNoTracking().Where(t=>t.UserId==userId).OrderByDescending(t=>t.CreatedAt).ToListAsync()));
app.MapGet("/drivers/available",async (TripDb db)=>Results.Ok(await db.Drivers.AsNoTracking().Where(d=>d.IsAvailable).OrderBy(d=>d.Id).ToListAsync()));
app.MapPatch("/trips/{id:int}/status",async(int id,UpdateStatus input,TripDb db,ILogger<Program> log)=>{
 await using var tx=await db.Database.BeginTransactionAsync();
 var trips=await db.Trips.FromSqlInterpolated($"SELECT * FROM \"Trips\" WHERE \"Id\" = {id} FOR UPDATE").ToListAsync();
 var t=trips.SingleOrDefault(); if(t is null)return Results.NotFound("Không tìm thấy chuyến xe");
 if(input.Status is null)return Results.BadRequest("Thiếu trạng thái chuyến xe");
 bool valid=TripLifecycle.CanTransition(t.Status,input.Status.Value);
 if(!valid)return Results.Conflict("Chuyển trạng thái không hợp lệ");
 var previous=t.Status;
 t.Status=input.Status.Value;t.UpdatedAt=DateTime.UtcNow;
 if(TripLifecycle.ReleasesDriver(t.Status)&&t.DriverId is int driverId){var driver=await db.Drivers.FindAsync(driverId);if(driver is not null)driver.IsAvailable=true;}
 await db.SaveChangesAsync();await tx.CommitAsync();
 var evt=TripLifecycle.Event(t,previous);
 await PublishStatus(evt,app.Configuration,log);
 log.LogInformation("Sự kiện trạng thái {EventId}: chuyến {TripId}, {PreviousStatus} -> {Status}",evt.EventId,evt.TripId,evt.PreviousStatus,evt.Status);
 return Results.Ok(t);
});
app.Run();
static async Task PublishStatus(TripStatusChanged evt,IConfiguration config,ILogger log) {
 try { using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(5)); await StatusBus.PublishAsync(config["RabbitMQ:Uri"]!,evt,timeout.Token); }
 catch(Exception ex) { log.LogWarning(ex,"Đã lưu trạng thái nhưng chưa gửi được thông báo"); }
}
