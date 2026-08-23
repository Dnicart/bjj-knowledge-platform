namespace Bjj.Api.Messaging;

public sealed record TechniqueChangedEvent(
    string EventType,
    int TechniqueId,
    string Name,
    DateTime OccurredAtUtc);
