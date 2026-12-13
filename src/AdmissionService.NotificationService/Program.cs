using AdmissionService.Shared.Messaging;
using AdmissionService.Shared.Options;
using AdmissionService.NotificationService.Clients;
using AdmissionService.NotificationService.Consumers;
using AdmissionService.NotificationService.Options;
using AdmissionService.NotificationService.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection(RabbitMqOptions.SectionName));
builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection(SmtpOptions.SectionName));
builder.Services.Configure<InternalApiOptions>(builder.Configuration.GetSection(InternalApiOptions.SectionName));

builder.Services.AddSingleton<IEmailSender, SmtpEmailSender>();
builder.Services.AddScoped<NotificationEmailService>();

var userServiceUrl = builder.Configuration["Services:UserService:BaseUrl"] ?? "http://localhost:5251";
builder.Services.AddHttpClient<UserClient>(c => c.BaseAddress = new Uri(userServiceUrl));

builder.Services.AddHostedService<NotificationConsumer>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "notification" }));

app.Run();
