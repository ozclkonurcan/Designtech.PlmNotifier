using System.Text;
using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Hosting.WindowsServices;
using Microsoft.IdentityModel.Tokens;
using DesigntechNotificationApp.Api.Hubs;
using DesigntechNotificationApp.Api.Interfaces;
using DesigntechNotificationApp.Api.Services;

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
	Args = args,
	ContentRootPath = WindowsServiceHelpers.IsWindowsService() ? AppContext.BaseDirectory : Directory.GetCurrentDirectory()
});

// --- 1. WINDOWS SERVICE VE PORT AYARLARI ---
builder.Host.UseWindowsService(options => { options.ServiceName = "DesigntechNotificationApi"; });
var ipAddress = builder.Configuration["ApiSettings:IPAddress"] ?? "localhost";
var port = builder.Configuration["ApiSettings:Port"] ?? "5000";
builder.WebHost.UseUrls($"http://{ipAddress}:{port}");

// --- 2. LOGLAMA ---
builder.Services.AddLogging(logging =>
{
	logging.ClearProviders();
	logging.AddConsole();
	if (WindowsServiceHelpers.IsWindowsService())
	{
		logging.AddEventLog(settings => { settings.SourceName = "DesigntechNotificationApi"; });
	}
});

// --- 3. TEMEL SERVİSLER ---
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddCors(options =>
{
	options.AddPolicy("AllowMobileApp", policy => policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

// --- 4. JWT KİMLİK DOĞRULAMA ---
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
	options.TokenValidationParameters = new TokenValidationParameters
	{
		ValidateIssuer = true,
		ValidateAudience = true,
		ValidateLifetime = true,
		ValidateIssuerSigningKey = true,
		ValidIssuer = builder.Configuration["JwtSettings:Issuer"],
		ValidAudience = builder.Configuration["JwtSettings:Audience"],
		IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["JwtSettings:Key"] ?? "SuperSecretKeyForJwtGeneration123456789012345678901234567890"))
	};
	// SignalR için JWT Token okuma
	options.Events = new JwtBearerEvents
	{
		OnMessageReceived = context =>
		{
			var accessToken = context.Request.Query["access_token"];
			if (!string.IsNullOrEmpty(accessToken) && context.HttpContext.Request.Path.StartsWithSegments("/notificationHub"))
				context.Token = accessToken;
			return Task.CompletedTask;
		}
	};
});

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options => { options.IdleTimeout = TimeSpan.FromHours(8); });
builder.Services.AddSignalR();

// --- 5. BİZİM YAZDIĞIMIZ SERVİSLER (DEPENDENCY INJECTION) ---
builder.Services.AddSingleton<ConfigService>();
builder.Services.AddSingleton<UserSessionService>();
builder.Services.AddSingleton<UserDataService>();
builder.Services.AddSingleton<FcmPushService>();

// Interfaces ile servisleri bağlıyoruz
builder.Services.AddScoped<ILdapService, LdapService>();

// Windchill HttpClient sertifika uyarısını yoksayacak şekilde ayarlanıyor
builder.Services.AddHttpClient<IWindchillService, WindchillService>()
	.ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
	{
		ServerCertificateCustomValidationCallback = (message, cert, chain, sslPolicyErrors) => true
	});

// Arka plan görevimiz (Sürekli verileri çeken arkadaş)
builder.Services.AddSingleton<NotificationService>();
builder.Services.AddHostedService(provider => provider.GetRequiredService<NotificationService>());

// --- 6. FIREBASE BAŞLATMA ---
var firebasePath = builder.Configuration["Firebase:ServiceAccountPath"];
if (!string.IsNullOrEmpty(firebasePath))
{
	var fullPath = Path.Combine(AppContext.BaseDirectory, firebasePath);
	if (File.Exists(fullPath))
	{
		FirebaseApp.Create(new AppOptions { Credential = GoogleCredential.FromFile(fullPath), ProjectId = builder.Configuration["Firebase:ProjectId"] });
	}
}

// --- UYGULAMAYI DERLE VE ÇALIŞTIR ---
var app = builder.Build();

if (app.Environment.IsDevelopment())
{
	app.UseSwagger();
	app.UseSwaggerUI();
}

app.UseCors("AllowMobileApp");
app.UseAuthentication();
app.UseAuthorization();
app.UseSession();
app.MapControllers();
app.MapHub<NotificationHub>("/notificationHub");

// --- KAPI ZİLLERİ (MOBİL UYGULAMA TEST İÇİN BURAYA VURUYOR) ---
app.MapGet("/api/Connection/health", () => Results.Ok(new { success = true, message = "API is running" }));
app.MapGet("/health", () => Results.Ok(new { success = true, message = "API is running" }));

app.Logger.LogInformation("🚀 Designtech Kurumsal API Başlatıldı!");


app.Run();