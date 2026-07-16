using System.Text;
using FluentValidation.AspNetCore;
using MediaOrganizer.API.Middleware;
using MediaOrganizer.Application;
using MediaOrganizer.Application.Common;
using MediaOrganizer.Infrastructure;
using MediaOrganizer.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

// ============================================================================
// Program.cs = COMPOSITION ROOT: el único lugar donde se ensambla toda la app.
// Aquí se registran los servicios en el contenedor de DI y se arma el
// pipeline de middleware. Orden del pipeline: excepciones → CORS →
// autenticación → autorización → controladores.
// ============================================================================

var builder = WebApplication.CreateBuilder(args);

// --- 1) Registro de servicios (contenedor de Inyección de Dependencias) ---

// Cada capa registra lo suyo mediante métodos de extensión (ver
// DependencyInjection.cs en Application e Infrastructure).
builder.Services.AddApplication();
// v1.5: la conexión ya no se fija aquí — el DbContext la resuelve por
// petición desde el registro de espacios (ver AddInfrastructure).
builder.Services.AddInfrastructure();

// v1.5 — Espacios de trabajo: la cadena de appsettings pasa a ser solo la
// SEMILLA del primer arranque (crea el espacio "Personal" con la BD actual).
builder.Services.Configure<EspaciosSettings>(builder.Configuration.GetSection(EspaciosSettings.Seccion));
builder.Services.PostConfigure<EspaciosSettings>(s =>
{
    s.RutaRegistro = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, s.RutaRegistro));
    s.CarpetaBds = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, s.CarpetaBds));
    s.ConexionSeed = builder.Configuration.GetConnectionString("Default") ?? "Data Source=organizador.db";
});

// Options Pattern: la sección "Jwt" de appsettings.json se vuelca tipada
// en JwtSettings, inyectable como IOptions<JwtSettings>.
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection(JwtSettings.Seccion));

// v1.2 — Descargas: se binda la sección y luego PostConfigure convierte las
// rutas relativas en absolutas respecto al content root (solo el host sabe
// dónde está parado; Application recibe rutas ya resueltas).
builder.Services.Configure<DescargaSettings>(builder.Configuration.GetSection(DescargaSettings.Seccion));
builder.Services.PostConfigure<DescargaSettings>(s =>
{
    s.RutaHerramientas = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, s.RutaHerramientas));
    s.RutaTemporal = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, s.RutaTemporal));
});

builder.Services.AddControllers();

// FluentValidation con auto-validación: si un DTO no cumple sus reglas,
// MVC responde 400 con los errores antes de ejecutar el controlador.
builder.Services.AddFluentValidationAutoValidation();

// --- CORS: el frontend (Vite, puerto 5173) es un ORIGEN distinto al de la
// API (5058); sin esta política el navegador bloquearía las llamadas. ---
var frontendOrigin = builder.Configuration["Cors:FrontendOrigin"] ?? "http://localhost:5173";
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy => policy
        .WithOrigins(frontendOrigin)
        .AllowAnyHeader()
        .AllowAnyMethod());
});

// --- Autenticación JWT Bearer ---
// CONCEPTO: middleware de autenticación. En cada request lee el header
// "Authorization: Bearer <token>", valida la firma, el emisor, la audiencia
// y la expiración. Si es válido, construye el ClaimsPrincipal (User) que
// los controladores con [Authorize] exigen.
var jwt = builder.Configuration.GetSection(JwtSettings.Seccion).Get<JwtSettings>()!;
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key))
        };

        // Las etiquetas <video>/<img> del navegador NO pueden enviar headers:
        // para /api/media aceptamos el token por query string (?access_token=).
        // Es el mismo mecanismo que usa SignalR.
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(accessToken) &&
                    context.HttpContext.Request.Path.StartsWithSegments("/api/media"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            },

            // v1.5: el token lleva el claim "espacio" (ver JwtTokenGenerator).
            // Si no coincide con el espacio ACTIVO, se rechaza: la sesión de
            // un espacio no sirve en otro (RF-E07) aunque ambos tengan un
            // usuario con el mismo id. Tras cambiar de espacio, el 401
            // resultante manda al login — exactamente el flujo del PRD.
            OnTokenValidated = context =>
            {
                var registro = context.HttpContext.RequestServices
                    .GetRequiredService<MediaOrganizer.Application.Interfaces.IEspacioRegistro>();
                var claim = context.Principal?.FindFirst("espacio")?.Value;
                if (!string.Equals(claim, registro.NombreActivo, StringComparison.Ordinal))
                    context.Fail("El token pertenece a otro espacio de trabajo.");
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

// --- Swagger/OpenAPI con soporte de JWT ---
// El esquema "Bearer" agrega el botón "Authorize" en la UI de Swagger:
// pegas el token una vez y todas las peticiones de prueba lo incluyen.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Organizador de Medios API",
        Version = "v1",
        Description = "API local para organizar videos, imágenes y links de WhatsApp."
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Pega SOLO el token (sin la palabra 'Bearer'): se antepone automáticamente.",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// --- 2) Migración automática al arrancar ---
// Aplica las migraciones pendientes de EF Core: en el primer arranque crea
// el archivo organizador.db con todas las tablas. Así "un solo comando
// levanta la app" (requisito de simplicidad del PRD, sección 9).
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();

    // v1.2 (PRD duplicados, sección 7): backfill de UrlNormalizada para los
    // links creados antes del feature. Idempotente: en arranques siguientes
    // no encuentra nada pendiente y no hace nada.
    var links = scope.ServiceProvider.GetRequiredService<MediaOrganizer.Application.Services.ILinkService>();
    await links.BackfillUrlsNormalizadasAsync();
}

// v1.2 (PRD descarga, 6.1): limpiar temporales huérfanos de descargas
// interrumpidas, y avisar en el arranque si el motor no está disponible.
{
    var descargaSettings = app.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<DescargaSettings>>().Value;
    try
    {
        if (Directory.Exists(descargaSettings.RutaTemporal))
            Directory.Delete(descargaSettings.RutaTemporal, recursive: true);
        Directory.CreateDirectory(descargaSettings.RutaTemporal);
    }
    catch { /* no impedir el arranque por un temporal bloqueado */ }

    var descargas = app.Services.GetRequiredService<MediaOrganizer.Application.Services.IDescargaService>();
    if (!descargas.Motor.Disponible)
        app.Logger.LogWarning("Motor de descarga no disponible: {Motivo}", descargas.Motor.Mensaje);
}

// --- 3) Pipeline de middleware (¡el orden importa!) ---

// Primero el manejador global: envuelve TODO lo que sigue en su try/catch.
app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Organizador de Medios v1");
});

app.UseCors("Frontend");

app.UseAuthentication(); // ¿quién eres? (valida el JWT, llena User)
app.UseAuthorization();  // ¿puedes pasar? (evalúa [Authorize])

app.MapControllers();

app.Run();
