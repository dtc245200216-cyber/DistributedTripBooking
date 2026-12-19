using RabbitMQ.Client;
using System.Text.Json;
namespace Trip.Shared;
public static class StatusBus {
 public const string Exchange = "trip.status";
 public static async Task PublishAsync(string uri, TripStatusChanged evt, CancellationToken ct = default) {
  var factory = new ConnectionFactory { Uri = new Uri(uri) };
  await using var connection = await factory.CreateConnectionAsync(cancellationToken: ct);
  await using var channel = await connection.CreateChannelAsync(new CreateChannelOptions(true,true), ct);
  await channel.ExchangeDeclareAsync(Exchange, ExchangeType.Fanout, durable:true, cancellationToken:ct);
  await channel.BasicPublishAsync(Exchange, "", false, new BasicProperties { Persistent=true }, JsonSerializer.SerializeToUtf8Bytes(evt), ct);
 }
}