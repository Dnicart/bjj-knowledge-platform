using Confluent.Kafka;
using Microsoft.Extensions.Options;

namespace Bjj.Api.Messaging;

public sealed class KafkaConsumerHostedService : BackgroundService
{
    private readonly KafkaOptions _options;
    private readonly ILogger<KafkaConsumerHostedService> _logger;

    public KafkaConsumerHostedService(IOptions<KafkaOptions> options, ILogger<KafkaConsumerHostedService> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("Kafka consumer is disabled");
            return;
        }

        await Task.Yield();

        using var consumer = new ConsumerBuilder<string, string>(new ConsumerConfig
        {
            BootstrapServers = _options.BootstrapServers,
            GroupId = _options.ConsumerGroupId,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = true,
            EnableAutoOffsetStore = true
        }).Build();

        consumer.Subscribe(_options.TechniqueEventsTopic);
        // #region agent log
        try
        {
            System.IO.File.AppendAllText(
                @"F:\moveSet_Project\debug-2d38ba.log",
                System.Text.Json.JsonSerializer.Serialize(new
                {
                    sessionId = "2d38ba",
                    hypothesisId = "H2",
                    location = "KafkaConsumerHostedService.cs:ExecuteAsync",
                    message = "Kafka consumer subscribed",
                    data = new { _options.Enabled, _options.BootstrapServers, _options.TechniqueEventsTopic, _options.ConsumerGroupId },
                    timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                }) + Environment.NewLine);
        }
        catch { }
        // #endregion
        _logger.LogInformation(
            "Kafka consumer subscribed to {Topic} at {BootstrapServers}",
            _options.TechniqueEventsTopic,
            _options.BootstrapServers);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var result = consumer.Consume(stoppingToken);
                    if (result?.Message is null)
                    {
                        continue;
                    }

                    _logger.LogInformation(
                        "Consumed technique event key={Key} from {Topic} [{Partition}:{Offset}]",
                        result.Message.Key,
                        result.Topic,
                        result.Partition.Value,
                        result.Offset.Value);
                    // #region agent log
                    try
                    {
                        System.IO.File.AppendAllText(
                            @"F:\moveSet_Project\debug-2d38ba.log",
                            System.Text.Json.JsonSerializer.Serialize(new
                            {
                                sessionId = "2d38ba",
                                hypothesisId = "H5",
                                location = "KafkaConsumerHostedService.cs:Consume",
                                message = "Kafka event consumed",
                                data = new { result.Message.Key, result.Topic, partition = result.Partition.Value, offset = result.Offset.Value },
                                timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                            }) + Environment.NewLine);
                    }
                    catch { }
                    // #endregion
                }
                catch (ConsumeException ex)
                {
                    _logger.LogWarning(ex, "Kafka consume error: {Reason}", ex.Error.Reason);
                    await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // shutdown
        }
        finally
        {
            consumer.Close();
        }
    }
}
