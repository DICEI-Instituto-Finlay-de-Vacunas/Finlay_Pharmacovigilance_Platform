using System.Text.Json;
using Finlay.PharmaVigilance.Application.Common.EventBus;
using Finlay.PharmaVigilance.Domain.Entities;

namespace Finlay.PharmaVigilance.Infrastructure.Outbox;

/// <summary>
/// Publishing means writing the notice next to the change that causes it. Nothing is sent until the
/// caller saves, and both are saved together or not at all.
/// </summary>
public class OutboxEventBus(FinlayDbContext context) : IEventBus
{
    public Task PublishAsync<T>(T message, CancellationToken cancellationToken = default) where T : class
    {
        var now = DateTime.UtcNow;
        context.OutboxMessages.Add(new OutboxMessage
        {
            Type = typeof(T).Name,
            Payload = JsonSerializer.Serialize(message),
            OccurredAtUtc = now,
            NextAttemptAtUtc = now
        });
        return Task.CompletedTask;
    }
}
