using Microsoft.AspNetCore.SignalR;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text.Json;
using Trip.Shared;
public class TripHub : Hub {
 public Task JoinTrip(int tripId) => Groups.AddToGroupAsync(Context.ConnectionId, $"trip:{tripId}");
 public Task LeaveTrip(int tripId) => Groups.RemoveFromGroupAsync(Context.ConnectionId, $"trip:{tripId}");
}
public class StatusRelay(IConfiguration config, IHubContext<TripHub> hub, ILogger<StatusRelay> log) : BackgroundService {
 protected override async Task ExecuteAsync(CancellationToken stop) {
  while (!stop.IsCancellationRequested) {
   try {
    var factory = new ConnectionFactory { Uri = new Uri(config["RabbitMQ:Uri"]!) };
    await using var connection = await factory.CreateConnectionAsync(cancellationToken:stop);
    await using var channel = await connection.CreateChannelAsync(cancellationToken:stop);
    await channel.ExchangeDeclareAsync(StatusBus.Exchange, ExchangeType.Fanout, durable:true, cancellationToken:stop);
    var queue = await channel.QueueDeclareAsync("", false, true, true, cancellationToken:stop);
    await channel.QueueBindAsync(queue.QueueName, StatusBus.Exchange, "", cancellationToken:stop);
    var consumer = new AsyncEventingBasicConsumer(channel);
    consumer.ReceivedAsync += async (_, ea) => {
     try {
      var evt = JsonSerializer.Deserialize<TripStatusChanged>(ea.Body.Span) ?? throw new JsonException();
      await hub.Clients.Group($"trip:{evt.TripId}").SendAsync("TripStatusChanged", evt, stop);
      await channel.BasicAckAsync(ea.DeliveryTag,false);
     } catch (JsonException ex) { log.LogWarning(ex,"Sự kiện không hợp lệ"); await channel.BasicNackAsync(ea.DeliveryTag,false,false); }
     catch (Exception ex) { log.LogWarning(ex,"Không thể gửi thông báo"); await channel.BasicNackAsync(ea.DeliveryTag,false,false); }
    };
    await channel.BasicConsumeAsync(queue.QueueName,false,consumer,cancellationToken:stop);
    while(connection.IsOpen && channel.IsOpen) await Task.Delay(1000,stop);
   } catch (OperationCanceledException) when(stop.IsCancellationRequested) { break; }
   catch(Exception ex) { log.LogWarning(ex,"Kết nối thông báo thất bại"); await Task.Delay(3000,stop); }
  }
 }
}