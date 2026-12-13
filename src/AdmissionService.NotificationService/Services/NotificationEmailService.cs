using AdmissionService.Shared.Events;
using AdmissionService.NotificationService.Clients;

namespace AdmissionService.NotificationService.Services;

public class NotificationEmailService(
    IEmailSender emailSender,
    UserClient userClient,
    ILogger<NotificationEmailService> logger)
{
    public Task SendManagerCreatedAsync(ManagerCreatedEvent e, CancellationToken ct) =>
        emailSender.SendAsync(
            e.Email,
            "Данные для менеджера",
            $"""
            <p>Привет, {e.FirstName} {e.LastName}, {e.Role}!</p>
            <p>Email для входа: <b>{e.Email}</b></p>
            """,
            ct);

    public Task SendUserRegisteredAsync(UserRegisteredEvent e, CancellationToken ct) =>
        emailSender.SendAsync(
            e.Email,
            "Регистрация",
            $"""
            <p>Привет, {e.FirstName} {e.LastName}!</p>
            <p>Регистрация успешна</p>
            """,
            ct);

    public async Task SendAdmissionStatusChangedAsync(AdmissionStatusChangedEvent e, CancellationToken ct)
    {
        var user = await userClient.GetUserAsync(e.ApplicantUserId, ct);
        if (user is null)
        {
            logger.LogWarning("Applicant {UserId} not found for status email", e.ApplicantUserId);
            return;
        }

        await emailSender.SendAsync(
            user.Email,
            "Изменение статуса поступления",
            $"""
            <p>Здравствуйте, {user.FirstName} {user.LastName}!</p>
            <p>Статус вашего поступления изменён: <b>{e.OldStatus}</b> → <b>{e.NewStatus}</b>.</p>
            """,
            ct);
    }

    public async Task SendManagerAssignedAsync(ManagerAssignedToAdmissionEvent e, CancellationToken ct)
    {
        var applicant = await userClient.GetUserAsync(e.ApplicantUserId, ct);
        var manager = await userClient.GetUserAsync(e.ManagerId, ct);

        if (applicant is not null)
        {
            await emailSender.SendAsync(
                applicant.Email,
                "Назначен менеджер по вашему поступлению",
                $"""
                <p>Здравствуйте, {applicant.FirstName} {applicant.LastName}!</p>
                <p>На ваше поступление назначен менеджер для сопровождения заявки.</p>
                """,
                ct);
        }

        if (manager is not null)
        {
            await emailSender.SendAsync(
                manager.Email,
                "Вам назначено поступление абитуриента",
                $"""
                <p>Здравствуйте, {manager.FirstName} {manager.LastName}!</p>
                <p>Вам назначено поступление для проверки документов и данных абитуриента.</p>
                """,
                ct);
        }
    }
}
