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

    protected override IEnumerable<string> RoutingKeys =>
    [
        "manager.created",
        "user.registered",
        "admission.status.changed",
        "admission.manager.assigned"
    ];

    protected override async Task HandleMessageAsync(string routingKey, string body, CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var emailService = scope.ServiceProvider.GetRequiredService<NotificationEmailService>();

        switch (routingKey)
        {
            case "manager.created":
                await emailService.SendManagerCreatedAsync(Deserialize<ManagerCreatedEvent>(body), cancellationToken);
                break;
            case "user.registered":
                await emailService.SendUserRegisteredAsync(Deserialize<UserRegisteredEvent>(body), cancellationToken);
                break;
            case "admission.status.changed":
                await emailService.SendAdmissionStatusChangedAsync(
                    Deserialize<AdmissionStatusChangedEvent>(body), cancellationToken);
                break;
            case "admission.manager.assigned":
                await emailService.SendManagerAssignedAsync(
                    Deserialize<ManagerAssignedToAdmissionEvent>(body), cancellationToken);
                break;
        }
    }
}
