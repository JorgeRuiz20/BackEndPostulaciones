using System.Text;
using System.Text.Json.Serialization;
using BackendRRHH.Application.Ports.Inbound;
using BackendRRHH.Application.Ports.Outbound;
using BackendRRHH.Application.Services;
using BackendRRHH.Infrastructure.Adapters.Outbound.Notifications;
using BackendRRHH.Infrastructure.Adapters.Outbound.Persistence;
using BackendRRHH.Infrastructure.Adapters.Outbound.Persistence.SqlServer;
using BackendRRHH.Infrastructure.Adapters.Outbound.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
// La configuración local sensible se mantiene fuera del repositorio.
builder.Configuration.AddUserSecrets(typeof(Program).Assembly, optional: true);

// Add Controllers with JSON options
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    });

builder.Services.AddOpenApi();

// Configuración CORS para Angular frontend
builder.Services.AddCors(options =>
{
    options.AddPolicy("PermitirFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:4200", "https://localhost:4200", "https://jorgeruiz20.github.io")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

// Configuración de Autenticación JWT
var jwtKey = builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key no configurada.");
if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
    throw new InvalidOperationException("Jwt:Key debe tener al menos 32 bytes.");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
            ClockSkew = TimeSpan.FromSeconds(30),
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                if (context.Principal?.IsInRole("Postulante") != true) return;
                var id = context.Principal.FindFirst("postulanteId")?.Value;
                var version = context.Principal.FindFirst("versionAcceso")?.Value;
                if (!Guid.TryParse(id, out var postulanteId) || string.IsNullOrEmpty(version))
                {
                    context.Fail("Sesión de postulante inválida.");
                    return;
                }
                var repo = context.HttpContext.RequestServices.GetRequiredService<IPostulanteRepository>();
                var postulante = await repo.ObtenerPorIdAsync(postulanteId);
                if (postulante == null)
                {
                    context.Fail("La sesión ya no está activa.");
                    return;
                }
                var esLecturaFinalizada =
                    (HttpMethods.IsGet(context.Request.Method) &&
                        (context.Request.Path.StartsWithSegments("/api/postulante/mis-evaluaciones")
                         || context.Request.Path.StartsWithSegments("/api/postulante/mi-ficha")))
                    || (HttpMethods.IsPost(context.Request.Method) &&
                        context.Request.Path.StartsWithSegments("/api/auth/cerrar-sesion"));
                var permitidoPorFinalizado = esLecturaFinalizada
                    && postulante.Password.StartsWith("BLOQUEADO-FINALIZADO-", StringComparison.Ordinal);
                if (!permitidoPorFinalizado && (postulante.Password.StartsWith("BLOQUEADO-", StringComparison.Ordinal) ||
                    !string.Equals(version, JwtTokenGenerator.HuellaAcceso(postulante.TokenAcceso), StringComparison.Ordinal)))
                    context.Fail("La sesión ya no está activa.");
            }
        };
    });

builder.Services.AddAuthorization(options => options.AddPolicy("RecursosHumanosTest", policy => policy.RequireRole("RecursosHumanos")));
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("inicio-sesion", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "desconocida",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});

// MySQL local; no se utiliza la conexión anterior de SQL Server.
var connectionString = builder.Configuration.GetConnectionString("MySql")
    ?? throw new InvalidOperationException("Configura ConnectionStrings:MySql en los secretos locales.");
var mysqlDestino = new MySql.Data.MySqlClient.MySqlConnectionStringBuilder(connectionString);
if (!new[] { "localhost", "127.0.0.1", "::1" }.Contains(mysqlDestino.Server, StringComparer.OrdinalIgnoreCase)
    || !string.Equals(mysqlDestino.Database, "hialpesa_evaluaciones", StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("La conexión permitida es MySQL local, base hialpesa_evaluaciones.");
builder.Services.AddDbContext<EvaluacionesDbContext>(options =>
    options.UseMySQL(connectionString));

// Puertos y Adaptadores de Salida
builder.Services.AddScoped<IPostulanteRepository, SqlServerPostulanteRepository>();
builder.Services.AddScoped<IEvaluacionRepository, SqlServerEvaluacionRepository>();
builder.Services.AddScoped<IUsuarioRRHHRepository, SqlServerUsuarioRRHHRepository>();
builder.Services.AddScoped<ICatalogoAreasPuestosRepository, MySqlCatalogoAreasPuestosRepository>();
builder.Services.AddSingleton<ICatalogoPruebasRepository, InMemoryCatalogoPruebasRepository>();
builder.Services.AddHttpClient<EmailService>();
builder.Services.AddTransient<IEmailService>(sp => sp.GetRequiredService<EmailService>());
builder.Services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();

// Puertos y Adaptadores de Entrada (Casos de Uso / Servicios de Aplicación)
builder.Services.AddScoped<IAuthUseCase, AuthService>();
builder.Services.AddScoped<IEvaluacionesPostulanteUseCase, EvaluacionesService>();
builder.Services.AddScoped<IRRHHUseCase, RRHHService>();
builder.Services.AddScoped<IAdminUseCase, AdminService>();
builder.Services.AddScoped<ICatalogoUseCase, CatalogoService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<EvaluacionesDbContext>();
    var conn = db.Database.GetDbConnection();
    await conn.OpenAsync();
    try
    {
        async Task AsegurarColumnaAsync(string columna, string definicion)
        {
            using var checkCmd = conn.CreateCommand();
            checkCmd.CommandText = "SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Postulantes' AND COLUMN_NAME = @col";
            var param = checkCmd.CreateParameter();
            param.ParameterName = "@col";
            param.Value = columna;
            checkCmd.Parameters.Add(param);
            var exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) > 0;
            if (!exists)
            {
                using var alterCmd = conn.CreateCommand();
                alterCmd.CommandText = $"ALTER TABLE `Postulantes` ADD COLUMN `{columna}` {definicion}";
                await alterCmd.ExecuteNonQueryAsync();
            }
        }
        await AsegurarColumnaAsync("Modalidad", "VARCHAR(30) NOT NULL DEFAULT 'Postulante'");
        await AsegurarColumnaAsync("CodigoTrabajador", "VARCHAR(40) NULL");
        await AsegurarColumnaAsync("AreaDestino", "VARCHAR(150) NULL");
        await AsegurarColumnaAsync("PuestoDestino", "VARCHAR(150) NULL");
    }
    finally
    {
        await conn.CloseAsync();
    }
}

app.Use(async (context, next) =>
{
    try { await next(); }
    catch (BackendRRHH.Domain.Exceptions.DomainException ex) when (!context.Response.HasStarted)
    {
        context.Response.Clear();
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        await context.Response.WriteAsJsonAsync(new { mensaje = ex.Message });
    }
    catch (DbUpdateConcurrencyException) when (!context.Response.HasStarted)
    {
        context.Response.Clear();
        context.Response.StatusCode = StatusCodes.Status409Conflict;
        await context.Response.WriteAsJsonAsync(new { mensaje = "La evaluación cambió en otra sesión. Actualiza la página y revisa el avance." });
    }
    catch (Exception ex) when (!context.Response.HasStarted)
    {
        var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("GlobalExceptionHandler");
        logger.LogError(ex, "Error no controlado en {Path}", context.Request.Path);
        context.Response.Clear();
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(new { mensaje = "Ocurrió un error interno. Intenta nuevamente." });
    }
});

if (args.Contains("--inicializar-mysql"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<EvaluacionesDbContext>();
    var creado = await db.Database.EnsureCreatedAsync();
    Console.WriteLine(creado ? "Esquema MySQL creado." : "No se creó el esquema: ya existen tablas; revisa la base antes de continuar.");
    return;
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapPost("/api/test-email", async (EmailService email) =>
    {
        var id = await email.EnviarAsync("yopesoy300@gmail.com", "Prueba", "Prueba de correo HIALPESA", "<p>La integración de Brevo funciona.</p>");
        return Results.Ok(new { id });
    }).RequireAuthorization("RecursosHumanosTest");
}

app.Use(async (context, next) =>
{
    context.Response.Headers.XContentTypeOptions = "nosniff";
    context.Response.Headers.XFrameOptions = "DENY";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    context.Response.Headers["Cache-Control"] = "no-store";
    context.Response.Headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";
    context.Response.Headers["Permissions-Policy"] = "geolocation=(), microphone=(), camera=()";
    await next();
});
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto
});
app.UseCors("PermitirFrontend");
app.UseRateLimiter();

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
