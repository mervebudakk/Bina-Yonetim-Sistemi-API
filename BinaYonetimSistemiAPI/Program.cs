using System;
using System.Text;
using System.Text.Json.Serialization;
using BinaYonetimSistemiAPI.Authorization;
using BinaYonetimSistemiAPI.Models;
using BinaYonetimSistemiAPI.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// 0) Config
var env = builder.Environment;
var configuration = builder.Configuration;

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", p =>
        p
        .SetIsOriginAllowed(_ => true) 
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials() 
    );
});

// 2) DbContext (Null guard eklendi)
var connectionString = configuration.GetConnectionString("SqlAuthConnection")
    ?? throw new InvalidOperationException("ConnectionStrings:SqlAuthConnection bulunamadý veya boþ.");
builder.Services.AddDbContext<BinaYonetimContext>(opt =>
    opt.UseSqlServer(connectionString));

// 3) Controllers + JSON ayarlarý
builder.Services
    .AddControllers()
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        o.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
    });

// 4) Authentication (JWT) ? Null guard eklendi
var jwtSection = configuration.GetSection("Jwt");
var jwtIssuer = jwtSection["Issuer"] ?? throw new InvalidOperationException("Jwt:Issuer eksik.");
var jwtAudience = jwtSection["Audience"] ?? throw new InvalidOperationException("Jwt:Audience eksik.");
var jwtSecret = jwtSection["Secret"] ?? throw new InvalidOperationException("Jwt:Secret eksik.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = !env.IsDevelopment();
        options.SaveToken = true;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtSecret))
        };
    });

// 5) Authorization (policy'ler)
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(Permissions.YeniKullaniciEkleme,
        p => p.RequireClaim("perm", Permissions.YeniKullaniciEkleme));
    options.AddPolicy(Permissions.KullaniciGuncelleme,
        p => p.RequireClaim("perm", Permissions.KullaniciGuncelleme));
    options.AddPolicy(Permissions.KullaniciSilme,
        p => p.RequireClaim("perm", Permissions.KullaniciSilme));
    options.AddPolicy(Permissions.KendiBorcBilgileriniGoruntuleme,
        p => p.RequireClaim("perm", Permissions.KendiBorcBilgileriniGoruntuleme));
    options.AddPolicy(Permissions.TumKullanicilarinBorcBilgileriniGoruntuleme,
        p => p.RequireClaim("perm", Permissions.TumKullanicilarinBorcBilgileriniGoruntuleme));
    options.AddPolicy(Permissions.BorcEkleme,
        p => p.RequireClaim("perm", Permissions.BorcEkleme));
    options.AddPolicy(Permissions.BorcSilme,
        p => p.RequireClaim("perm", Permissions.BorcSilme));
    options.AddPolicy(Permissions.KendiGecmisOdemeDekontunuGoruntuleme,
        p => p.RequireClaim("perm", Permissions.KendiGecmisOdemeDekontunuGoruntuleme));
    options.AddPolicy(Permissions.TumKullanicilarinGecmisOdemeDekontunuGoruntuleme,
        p => p.RequireClaim("perm", Permissions.TumKullanicilarinGecmisOdemeDekontunuGoruntuleme));
    options.AddPolicy(Permissions.KendiBorcunaOdemeDekontuEkleme,
        p => p.RequireClaim("perm", Permissions.KendiBorcunaOdemeDekontuEkleme));
    options.AddPolicy(Permissions.BinaSakinineOdemeDekontuEkleme,
        p => p.RequireClaim("perm", Permissions.BinaSakinineOdemeDekontuEkleme));
    options.AddPolicy(Permissions.KendiBorcunaAitOdemeDekontuSilme,
        p => p.RequireClaim("perm", Permissions.KendiBorcunaAitOdemeDekontuSilme));
    options.AddPolicy(Permissions.BinaSakinineAitOdemeDekontuSilme,
        p => p.RequireClaim("perm", Permissions.BinaSakinineAitOdemeDekontuSilme));
    options.AddPolicy(Permissions.DekontOnaylama,
        p => p.RequireClaim("perm", Permissions.DekontOnaylama));
    options.AddPolicy(Permissions.TumDaireleriGoruntuleme,
        p => p.RequireClaim("perm", Permissions.TumDaireleriGoruntuleme));
    options.AddPolicy(Permissions.DaireDetaylariniGoruntuleme,
        p => p.RequireClaim("perm", Permissions.DaireDetaylariniGoruntuleme));
    options.AddPolicy(Permissions.ProfilGoruntuleGuncelle,
        p => p.RequireClaim("perm", Permissions.ProfilGoruntuleGuncelle));
    options.AddPolicy(Permissions.ApartmanEkleme,
        p => p.RequireClaim("perm", Permissions.ApartmanEkleme));
    options.AddPolicy(Permissions.ApartmanGuncelleme,
        p => p.RequireClaim("perm", Permissions.ApartmanGuncelleme));
    options.AddPolicy(Permissions.ApartmanSilme,
        p => p.RequireClaim("perm", Permissions.ApartmanSilme));
    options.AddPolicy(Permissions.RolEkleme,
        p => p.RequireClaim("perm", Permissions.RolEkleme));
    options.AddPolicy(Permissions.RolSilme,
        p => p.RequireClaim("perm", Permissions.RolSilme));
    options.AddPolicy(Permissions.YetkiEkleme,
        p => p.RequireClaim("perm", Permissions.YetkiEkleme));
    options.AddPolicy(Permissions.YetkiSilme,
        p => p.RequireClaim("perm", Permissions.YetkiSilme));
    options.AddPolicy(Permissions.RolYetkiAtama,
        p => p.RequireClaim("perm", Permissions.RolYetkiAtama));
    options.AddPolicy(Permissions.RolYetkiSilme,
        p => p.RequireClaim("perm", Permissions.RolYetkiSilme));
    options.AddPolicy(Permissions.KullaniciyaRolAtama,
        p => p.RequireClaim("perm", Permissions.KullaniciyaRolAtama));
    options.AddPolicy(Permissions.KullanicidanRolSilme,
        p => p.RequireClaim("perm", Permissions.KullanicidanRolSilme));
    options.AddPolicy(Permissions.BorcGuncelleme,
        p => p.RequireClaim("perm", Permissions.BorcGuncelleme));
});

// 6) Swagger + JWT desteði
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "BinaYonetim API",
        Version = "v1"
    });

    // Bearer þemasý
    var securityScheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Bearer {token} formatýnda giriniz.",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Reference = new OpenApiReference
        {
            Type = ReferenceType.SecurityScheme,
            Id = "Bearer"
        }
    };

    // Tanýmla
    c.AddSecurityDefinition("Bearer", securityScheme);

    // Tüm endpoint'lerde zorunlu kýl
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        { securityScheme, Array.Empty<string>() }
    });
});

// 7) Health Checks (Null guard kullanýldý)
builder.Services.AddHealthChecks()
    .AddSqlServer(connectionString);

// 8) ProblemDetails / Hata yönetimi
builder.Services.AddProblemDetails();

// 9) Uygulama servisleri
builder.Services.AddScoped<AuthService>();

// (Opsiyonel) Reverse proxy arkasýnda iseniz
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
});

builder.WebHost.ConfigureKestrel(k =>
{
    k.ListenAnyIP(5000);
});

var app = builder.Build();

// Hata yakalama (dev dýþý)
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler();
    app.UseHsts();
}

// Güvenlik baþlýklarý
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers.TryAdd("X-Content-Type-Options", "nosniff");
    ctx.Response.Headers.TryAdd("X-Frame-Options", "DENY");
    await next();
});

app.UseForwardedHeaders();

// DOÐRU SIRALAMAhüüüüübÝÇIN:
app.UseCors("AllowAll");  // ? En baþta olmalý

// Swagger (development ortamýnda)
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseStaticFiles();
app.UseRouting();

// app.UseHttpsRedirection(); // ? Test için kapatabilirsiniz
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();