using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text.Json;
using Trip.Shared;
public class MatchingWorker(IConfiguration config,ILogger<MatchingWorker> log,IDbContextFactory<TripDb> dbFactory):BackgroundService {
 protected override async Task ExecuteAsync(CancellationToken stop){
 while(!stop.IsCancellationRequested){
 try{
 var factory=new ConnectionFactory{Uri=new Uri(config["RabbitMQ:Uri"] ?? throw new InvalidOperationException("Missing RabbitMQ URI"))};
 await using var connection=await factory.CreateConnectionAsync(cancellationToken:stop);
 await using var channel=await connection.CreateChannelAsync(cancellationToken:stop);
 await channel.QueueDeclareAsync(TripMessages.Queue,true,false,false,cancellationToken:stop);
 await channel.BasicQosAsync(0,1,false,stop);
 var consumer=new AsyncEventingBasicConsumer(channel);
 consumer.ReceivedAsync+=async (_,ea)=>{
 try{var request=JsonSerializer.Deserialize<MatchRequest>(ea.Body.Span) ?? throw new JsonException();await MatchAsync(request.TripId,stop);await channel.BasicAckAsync(ea.DeliveryTag,false);}
 catch(JsonException ex){log.LogError(ex,"Invalid request");await channel.BasicNackAsync(ea.DeliveryTag,false,false);}
 catch(Exception ex){log.LogError(ex,"Matching failed; requeueing");await Task.Delay(1000);await channel.BasicNackAsync(ea.DeliveryTag,false,true);}
 };
 await channel.BasicConsumeAsync(TripMessages.Queue,false,consumer,cancellationToken:stop);
 while(connection.IsOpen && channel.IsOpen && !stop.IsCancellationRequested){
 try {
 await using var db=await dbFactory.CreateDbContextAsync(stop);
 var pending=await db.Trips.AsNoTracking().Where(t=>t.Status==TripStatus.Requested).OrderBy(t=>t.CreatedAt).ThenBy(t=>t.Id).Select(t=>t.Id).Take(100).ToListAsync(stop);
 foreach(var id in pending) { if(!await MatchAsync(id,stop)) break; }
 }catch(Exception ex) when(!stop.IsCancellationRequested){log.LogWarning(ex,"Pending trip scan failed");}
 await Task.Delay(3000,stop);
 }
 }catch(OperationCanceledException) when(stop.IsCancellationRequested){break;}catch(Exception ex){log.LogError(ex,"RabbitMQ connection failed");await Task.Delay(3000,stop);}
 }
 }
 private async Task<bool> MatchAsync(int tripId,CancellationToken ct){
 await using var db=await dbFactory.CreateDbContextAsync(ct);
 await using var tx=await db.Database.BeginTransactionAsync(ct);
 // Row locks serialize updates to this trip; SKIP LOCKED prevents double assignment across workers.
 var trips=await db.Trips.FromSqlInterpolated($"SELECT * FROM \"Trips\" WHERE \"Id\" = {tripId} FOR UPDATE").ToListAsync(ct);
 var trip=trips.SingleOrDefault();
 if(trip is null || trip.Status!=TripStatus.Requested){await tx.CommitAsync(ct);return true;}
 var drivers=await db.Drivers.FromSqlRaw("SELECT * FROM \"Drivers\" WHERE \"IsAvailable\" = TRUE ORDER BY \"Id\" LIMIT 1 FOR UPDATE SKIP LOCKED").ToListAsync(ct);
 var driver=drivers.SingleOrDefault();
 if(driver is null){await tx.CommitAsync(ct);return false;}
 driver.IsAvailable=false;trip.DriverId=driver.Id;trip.Status=TripStatus.Matched;trip.UpdatedAt=DateTime.UtcNow;
 await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
 log.LogInformation("Matched trip {TripId} to driver {DriverId}",trip.Id,driver.Id);return true;
 }
}