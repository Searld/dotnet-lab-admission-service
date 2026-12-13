using AdmissionService.AdminPanel.Options;
using AdmissionService.AdminPanel.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(8);
    options.Cookie.HttpOnly = true;
});

builder.Services.Configure<ApiSettings>(builder.Configuration.GetSection("Api"));

var api = builder.Configuration.GetSection("Api").Get<ApiSettings>() ?? new ApiSettings();

builder.Services.AddHttpClient("user", c => c.BaseAddress = new Uri(api.UserService));
builder.Services.AddHttpClient("dictionary", c => c.BaseAddress = new Uri(api.DictionaryService));

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<BackendApi>();

var app = builder.Build();

app.UseExceptionHandler("/Home/Error");
app.UseStaticFiles();
app.UseRouting();
app.UseSession();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}");

app.Run();
