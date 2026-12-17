using AdmissionService.Shared.Events;
using AdmissionService.Shared.Messaging;
using AdmissionService.NotificationService.Services;
using Microsoft.Extensions.Options;

namespace AdmissionService.NotificationService.Consumers;

public class NotificationConsumer(
    IOptions<RabbitMqOptions> options,
    IServiceScopeFactory scopeFactory,
    ILogger<NotificationConsumer> logger)
    : RabbitMqConsumerHostedService(options, logger)
{
    protected override string QueueName => "notification-service";

    private delegate Task Handler(NotificationConsumer consumer, NotificationEmailService service, string body, CancellationToken ct);

    private static readonly Dictionary<string, Handler> Handlers = new()
    {
        [EventRoutingKeys.ManagerCreated] = (consumer, service, body, ct) =>
            service.SendManagerCreatedAsync(consumer.Deserialize<ManagerCreatedEvent>(body), ct),
        [EventRoutingKeys.UserRegistered] = (consumer, service, body, ct) =>
            service.SendUserRegisteredAsync(consumer.Deserialize<UserRegisteredEvent>(body), ct),
        [EventRoutingKeys.AdmissionStatusChanged] = (consumer, service, body, ct) =>
            service.SendAdmissionStatusChangedAsync(consumer.Deserialize<AdmissionStatusChangedEvent>(body), ct),
        [EventRoutingKeys.ManagerAssigned] = (consumer, service, body, ct) =>
            service.SendManagerAssignedAsync(consumer.Deserialize<ManagerAssignedToAdmissionEvent>(body), ct),
    };

    protected override IEnumerable<string> RoutingKeys => Handlers.Keys;

    protected override async Task HandleMessageAsync(string routingKey, string body, CancellationToken cancellationToken)
    {
        if (!Handlers.TryGetValue(routingKey, out var handler)) return;

        using var scope = scopeFactory.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<NotificationEmailService>();
        await handler(this, service, body, cancellationToken);
    }
}
