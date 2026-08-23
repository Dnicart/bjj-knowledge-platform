using Confluent.Kafka;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Bjj.Api.Messaging;

namespace Bjj.Api.Health;

public sealed class KafkaHealthCheck : IHealthCheck
{
    private readonly KafkaOptions _options;

    public KafkaHealthCheck(IOptions<KafkaOptions> options)
    {
        _options = options.Value;
    }

    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            return Task.FromResult(HealthCheckResult.Healthy("Kafka is disabled"));
        }

        try
        {
            using var admin = new AdminClientBuilder(new AdminClientConfig
            {
                BootstrapServers = _options.BootstrapServers,
                SocketTimeoutMs = 2000
            }).Build();

            admin.GetMetadata(TimeSpan.FromSeconds(2));
            return Task.FromResult(HealthCheckResult.Healthy("Kafka is reachable"));
        }
        catch (Exception ex)
        {
            return Task.FromResult(HealthCheckResult.Degraded("Kafka is not reachable", ex));
        }
    }
}
