namespace Bjj.Api.Messaging;

public interface IEventPublisher
{
    Task PublishAsync(TechniqueChangedEvent evt, CancellationToken cancellationToken = default);
}
