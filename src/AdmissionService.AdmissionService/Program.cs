using System.Text;
using AdmissionService.AdmissionService.Abstractions;
using AdmissionService.AdmissionService.Clients;
using AdmissionService.AdmissionService.Data;
using AdmissionService.AdmissionService.Middleware;
using AdmissionService.AdmissionService.Options;
using AdmissionService.AdmissionService.Services;
using AdmissionService.Shared.Messaging;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Admission Service API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

builder.Services.AddDbContext<AdmissionDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.Configure<AdmissionSettings>(builder.Configuration.GetSection(AdmissionSettings.SectionName));
builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection(RabbitMqOptions.SectionName));
builder.Services.AddSingleton<IMessagePublisher, RabbitMqMessagePublisher>();

builder.Services.AddScoped<AdmissionQueries>();
builder.Services.AddScoped<IAdmissionService, AdmissionAppService>();
builder.Services.AddScoped<ProgramSelectionValidator>();

var dictionaryBaseUrl = builder.Configuration["Services:DictionaryService:BaseUrl"] ?? "http://localhost:5002";
var userBaseUrl = builder.Configuration["Services:UserService:BaseUrl"] ?? "http://localhost:5001";

builder.Services.AddHttpClient<IDictionaryApiClient, DictionaryApiClient>(c => c.BaseAddress = new Uri(dictionaryBaseUrl));
builder.Services.AddHttpClient<IUserApiClient, UserApiClient>(c => c.BaseAddress = new Uri(userBaseUrl));

var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var key = Encoding.UTF8.GetBytes(jwtSettings["SecretKey"]!);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(key),
            ValidateIssuer = true,
            ValidIssuer = jwtSettings["Issuer"],
            ValidateAudience = true,
            ValidAudience = jwtSettings["Audience"],
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

app.UseMiddleware<ExceptionHandleMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
