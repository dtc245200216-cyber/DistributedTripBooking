using RabbitMQ.Client;
using System.Text.Json;
using Trip.Shared;
public class TripPublisher(IConfiguration config,ILogger<TripPublisher> log) {
 public async Task PublishAsync(int tripId){
 var factory=new ConnectionFactory{Uri=new Uri(config["RabbitMQ:Uri"] ?? throw new InvalidOperationException("Thiếu địa chỉ RabbitMQ"))};
 await using var connection=await factory.CreateConnectionAsync();
 await using var channel=await connection.CreateChannelAsync(new CreateChannelOptions(true,true));
 await channel.QueueDeclareAsync(TripMessages.Queue,true,false,false);
 await channel.BasicPublishAsync("",TripMessages.Queue,true,new BasicProperties{Persistent=true},JsonSerializer.SerializeToUtf8Bytes(new MatchRequest(tripId)));
 log.LogInformation("Đã gửi yêu cầu ghép tài xế cho chuyến {TripId}",tripId);
 }
}