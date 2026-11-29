using ElectronicsStore.Data;
using ElectronicsStore.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;

// ✅ Исправление ошибки DateTime с PostgreSQL
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// ✅ Настройка JSON для избежания циклических ссылок
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
        options.JsonSerializerOptions.WriteIndented = true;
    });

builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddSingleton<JwtService>();

var jwtKey = builder.Configuration["Jwt:Key"]!;
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// Инициализация БД
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    DbSeeder.Seed(db);
}

// 🆕 Автоматическое снятие резервов старше 30 минут при запуске
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var expired = db.Products
        .Where(p => p.ReservedAt.HasValue
                 && (DateTime.UtcNow - p.ReservedAt.Value).TotalMinutes > 30)
        .ToList();
    foreach (var p in expired)
    {
        p.StockQuantity += 1;
        p.ReservedAt = null;
        if (p.StockQuantity > 0) p.IsSold = false;
    }
    if (expired.Count > 0) await db.SaveChangesAsync();
}

// 🆕 Фоновый таймер: каждые 60 секунд чистить старые резервы
_ =// 🆕 Фоновый таймер: задержка 5 сек при старте, проверка раз в 5 минут
_ = Task.Run(async () =>
{
    await Task.Delay(TimeSpan.FromSeconds(5)); // даём приложению запуститься
    while (true)
    {
        try
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var expired = await db.Products
                .Where(p => p.ReservedAt.HasValue
                         && (DateTime.UtcNow - p.ReservedAt.Value).TotalMinutes > 30)
                .ToListAsync();
            foreach (var p in expired)
            {
                p.StockQuantity += 1;
                p.ReservedAt = null;
                if (p.StockQuantity > 0) p.IsSold = false;
            }
            if (expired.Count > 0) await db.SaveChangesAsync();
        }
        catch { }
        await Task.Delay(TimeSpan.FromMinutes(5)); // раз в 5 минут, не каждую
    }
});

app.UseCors();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();