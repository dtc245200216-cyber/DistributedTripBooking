using Microsoft.EntityFrameworkCore;
using Trip.Shared;
using System.Text.Json.Serialization;
var builder=WebApplication.CreateBuilder(args);
builder.Services.ConfigureHttpJsonOptions(o=>o.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddDbContext<TripDb>(o=>o.UseNpgsql(builder.Configuration.GetConnectionString("TripDb") ?? throw new InvalidOperationException("Thiếu chuỗi kết nối TripDb")));
builder.Services.AddSingleton<TripPublisher>();
var app=builder.Build();
using(var scope=app.Services.CreateScope()) { await scope.ServiceProvider.GetRequiredService<TripDb>().Database.EnsureCreatedAsync(); }
app.MapGet("/",()=> "Trip API");
app.MapPost("/trips",async (CreateTrip input,TripDb db,TripPublisher publisher,ILogger<Program> log)=>{
 if(string.IsNullOrWhiteSpace(input.PickupLocation)||string.IsNullOrWhiteSpace(input.Destination)||input.PickupLocation.Trim().Length>250||input.Destination.Trim().Length>250||string.Equals(input.PickupLocation.Trim(),input.Destination.Trim(),StringComparison.OrdinalIgnoreCase)||!await db.Passengers.AnyAsync(p=>p.Id==input.UserId)) return Results.BadRequest("Hành khách hoặc địa điểm không hợp lệ");
 var trip=new Trip{UserId=input.UserId,PickupLocation=input.PickupLocation.Trim(),Destination=input.Destination.Trim()};
 db.Trips.Add(trip); await db.SaveChangesAsync(); log.LogInformation("Đã tạo chuyến xe {TripId}",trip.Id);
 try { await publisher.PublishAsync(trip.Id); } catch(Exception ex){ log.LogError(ex,"Đã lưu chuyến {TripId}; Worker sẽ kiểm tra lại",trip.Id); }
 return Results.Created($"/trips/{trip.Id}",trip);
});
app.MapGet("/trips/{id:int}",async (int id,TripDb db)=> await db.Trips.FindAsync(id) is Trip t ? Results.Ok(t):Results.NotFound());
app.MapGet("/users/{userId:int}/trips",async (int userId,TripDb db)=>Results.Ok(await db.Trips.AsNoTracking().Where(t=>t.UserId==userId).OrderByDescending(t=>t.CreatedAt).ToListAsync()));
app.MapGet("/drivers/available",async (TripDb db)=>Results.Ok(await db.Drivers.AsNoTracking().Where(d=>d.IsAvailable).OrderBy(d=>d.Id).ToListAsync()));
app.MapPatch("/trips/{id:int}/status",async(int id,UpdateStatus input,TripDb db)=>{
 await using var tx=await db.Database.BeginTransactionAsync();
 var trips=await db.Trips.FromSqlInterpolated($"SELECT * FROM \"Trips\" WHERE \"Id\" = {id} FOR UPDATE").ToListAsync();
 var t=trips.SingleOrDefault(); if(t is null)return Results.NotFound("Không tìm thấy chuyến xe");
 if(input.Status is null)return Results.BadRequest("Thiếu trạng thái chuyến xe");
 bool valid=(t.Status,input.Status.Value) is (TripStatus.Requested,TripStatus.Cancelled) or (TripStatus.Matched,TripStatus.Cancelled) or (TripStatus.Matched,TripStatus.InProgress) or (TripStatus.InProgress,TripStatus.Completed);
 if(!valid)return Results.Conflict("Chuyển trạng thái không hợp lệ");
 t.Status=input.Status.Value;t.UpdatedAt=DateTime.UtcNow;
 if((t.Status is TripStatus.Completed or TripStatus.Cancelled)&&t.DriverId is int driverId){var driver=await db.Drivers.FindAsync(driverId);if(driver is not null)driver.IsAvailable=true;}
 await db.SaveChangesAsync();await tx.CommitAsync();return Results.Ok(t);
});
app.Run();