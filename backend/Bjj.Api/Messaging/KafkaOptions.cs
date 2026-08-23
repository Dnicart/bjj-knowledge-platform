namespace Bjj.Api.Messaging;

public sealed class KafkaOptions
{
    public const string SectionName = "Kafka";

    public bool Enabled { get; set; }

    public string BootstrapServers { get; set; } = "localhost:9092";

    public string TechniqueEventsTopic { get; set; } = "bjj.techniques";

    public string ConsumerGroupId { get; set; } = "bjj-api";
}
