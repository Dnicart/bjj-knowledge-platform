using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.Options;

namespace Bjj.Api.Messaging;

public sealed class KafkaEventPublisher : IEventPublisher, IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly IProducer<string, string>? _producer;
    private readonly KafkaOptions _options;
    private readonly ILogger<KafkaEventPublisher> _logger;

    public KafkaEventPublisher(IOptions<KafkaOptions> options, ILogger<KafkaEventPublisher> logger)
    {
        _options = options.Value;
        _logger = logger;

        // #region agent log
        try
        {
            System.IO.File.AppendAllText(
                @"F:\moveSet_Project\debug-2d38ba.log",
                JsonSerializer.Serialize(new
                {
                    sessionId = "2d38ba",
                    hypothesisId = "H2",
                    location = "KafkaEventPublisher.cs:ctor",
                    message = _options.Enabled ? "Kafka publisher enabled" : "Kafka publisher disabled",
                    data = new { _options.Enabled, _options.BootstrapServers, _options.TechniqueEventsTopic },
                    timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                }) + Environment.NewLine);
        }
        catch { }
        // #endregion

        if (!_options.Enabled)
        {
            return;
        }

        _producer = new ProducerBuilder<string, string>(new ProducerConfig
        {
            BootstrapServers = _options.BootstrapServers,
            Acks = Acks.All,
            EnableIdempotence = true,
            LingerMs = 5,
            CompressionType = CompressionType.Lz4
        }).Build();
    }

    public async Task PublishAsync(TechniqueChangedEvent evt, CancellationToken cancellationToken = default)
    {
        if (_producer is null)
        {
            return;
        }

        try
        {
            var message = new Message<string, string>
            {
                Key = evt.TechniqueId.ToString(),
                Value = JsonSerializer.Serialize(evt, JsonOptions)
            };

            var result = await _producer.ProduceAsync(_options.TechniqueEventsTopic, message, cancellationToken);
            // #region agent log
            try
            {
                System.IO.File.AppendAllText(
                    @"F:\moveSet_Project\debug-2d38ba.log",
                    JsonSerializer.Serialize(new
                    {
                        sessionId = "2d38ba",
                        hypothesisId = "H3",
                        location = "KafkaEventPublisher.cs:PublishAsync",
                        message = "Kafka produce succeeded",
                        data = new { evt.EventType, evt.TechniqueId, result.Topic, partition = result.Partition.Value, offset = result.Offset.Value },
                        timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                    }) + Environment.NewLine);
            }
            catch { }
            // #endregion
            _logger.LogInformation(
                "Published {EventType} for technique {TechniqueId} to {Topic} [{Partition}:{Offset}]",
                evt.EventType,
                evt.TechniqueId,
                result.Topic,
                result.Partition.Value,
                result.Offset.Value);
        }
        catch (Exception ex) when (ex is ProduceException<string, string> or KafkaException)
        {
            // #region agent log
            try
            {
                System.IO.File.AppendAllText(
                    @"F:\moveSet_Project\debug-2d38ba.log",
                    JsonSerializer.Serialize(new
                    {
                        sessionId = "2d38ba",
                        hypothesisId = "H3",
                        location = "KafkaEventPublisher.cs:PublishAsync",
                        message = "Kafka produce failed",
                        data = new { evt.EventType, evt.TechniqueId, error = ex.Message },
                        timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                    }) + Environment.NewLine);
            }
            catch { }
            // #endregion
            _logger.LogWarning(ex, "Failed to publish {EventType} for technique {TechniqueId}", evt.EventType, evt.TechniqueId);
        }
    }

    public void Dispose()
    {
        _producer?.Flush(TimeSpan.FromSeconds(5));
        _producer?.Dispose();
    }
}
