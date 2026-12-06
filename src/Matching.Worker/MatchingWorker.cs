using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text.Json;
using Trip.Shared;
public class MatchingWorker(IConfiguration config,ILogger<MatchingWorker> log):BackgroundService {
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
 try{var request=JsonSerializer.Deserialize<MatchRequest>(ea.Body.Span) ?? throw new JsonException();log.LogInformation("Received match request {TripId}; matching is implemented in week 4",request.TripId);await channel.BasicAckAsync(ea.DeliveryTag,false);}
 catch(Exception ex){log.LogError(ex,"Invalid request");await channel.BasicNackAsync(ea.DeliveryTag,false,false);}
 };
 await channel.BasicConsumeAsync(TripMessages.Queue,false,consumer,cancellationToken:stop);
 while(connection.IsOpen && channel.IsOpen && !stop.IsCancellationRequested) await Task.Delay(1000,stop);
 }catch(OperationCanceledException) when(stop.IsCancellationRequested){break;}catch(Exception ex){log.LogError(ex,"RabbitMQ connection failed");await Task.Delay(3000,stop);}
 }
 }
}