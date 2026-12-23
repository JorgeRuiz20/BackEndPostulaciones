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

// Configuración CORS explícita desde appsettings/variables de entorno (nunca wildcard con AllowCredentials)
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
if (allowedOrigins == null || allowedOrigins.Length == 0)
{
    allowedOrigins = new[] { "http://localhost:4200", "https://localhost:4200", "https://jorgeruiz20.github.io" };
}
builder.Services.AddCors(options =>
{
    options.AddPolicy("PermitirFrontend", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials()
              .WithExposedHeaders("Content-Disposition");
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
                if (context.Principal?.IsInRole("Postulante") != true)
                {
                    var sub = context.Principal?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                        ?? context.Principal?.FindFirst("sub")?.Value;
                    if (!Guid.TryParse(sub, out var usuarioId))
                    {
                        context.Fail("Sesión de usuario inválida.");
                        return;
                    }
                    if (usuarioId == Guid.Parse("88888888-8888-8888-8888-888888888888"))
                        return;
                    var usuariosRepo = context.HttpContext.RequestServices.GetRequiredService<IUsuarioRRHHRepository>();
                    var usuario = await usuariosRepo.ObtenerPorIdAsync(usuarioId);
                    if (usuario == null || !usuario.Activo || !context.Principal!.IsInRole(usuario.Rol))
                    {
                        context.Fail("Tu usuario ha sido deshabilitado o sus permisos cambiaron.");
                    }
                    return;
                }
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
    options.AddPolicy("validar-dni", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "desconocida",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    options.AddPolicy("postulacion-publica", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "desconocida",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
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
builder.Services.AddScoped<IRefreshTokenRepository, MySqlRefreshTokenRepository>();
builder.Services.AddScoped<ICatalogoAreasPuestosRepository, MySqlCatalogoAreasPuestosRepository>();
builder.Services.AddSingleton<ICatalogoPruebasRepository, InMemoryCatalogoPruebasRepository>();
builder.Services.AddHttpClient<EmailService>();
builder.Services.AddTransient<IEmailService>(sp => sp.GetRequiredService<EmailService>());
builder.Services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();

// Puertos y Adaptadores de Entrada (Casos de Uso / Servicios de Aplicación)
builder.Services.AddScoped<IAuthUseCase, AuthService>();
builder.Services.AddScoped<IRefreshTokenService, RefreshTokenService>();
builder.Services.AddScoped<IEvaluacionesPostulanteUseCase, EvaluacionesService>();
builder.Services.AddScoped<IRRHHUseCase, RRHHService>();
builder.Services.AddScoped<IAdminUseCase, AdminService>();
builder.Services.AddScoped<ICatalogoUseCase, CatalogoService>();
builder.Services.AddScoped<ISolicitudesUseCase, SolicitudesService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<EvaluacionesDbContext>();
    var conn = db.Database.GetDbConnection();
    await conn.OpenAsync();
    try
    {
        async Task<bool> ExisteColumnaAsync(string tabla, string columna)
        {
            using var checkCmd = conn.CreateCommand();
            checkCmd.CommandText = "SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @tbl AND COLUMN_NAME = @col";
            var pTbl = checkCmd.CreateParameter(); pTbl.ParameterName = "@tbl"; pTbl.Value = tabla; checkCmd.Parameters.Add(pTbl);
            var pCol = checkCmd.CreateParameter(); pCol.ParameterName = "@col"; pCol.Value = columna; checkCmd.Parameters.Add(pCol);
            return Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) > 0;
        }
        async Task<bool> ExisteIndiceAsync(string tabla, string indice)
        {
            using var checkCmd = conn.CreateCommand();
            checkCmd.CommandText = "SELECT COUNT(*) FROM INFORMATION_SCHEMA.STATISTICS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @tbl AND INDEX_NAME = @idx";
            var pTbl = checkCmd.CreateParameter(); pTbl.ParameterName = "@tbl"; pTbl.Value = tabla; checkCmd.Parameters.Add(pTbl);
            var pIdx = checkCmd.CreateParameter(); pIdx.ParameterName = "@idx"; pIdx.Value = indice; checkCmd.Parameters.Add(pIdx);
            return Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) > 0;
        }
        async Task EjecutarSqlAsync(string sql)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            await cmd.ExecuteNonQueryAsync();
        }

        if (!await ExisteColumnaAsync("Postulantes", "Modalidad"))
            await EjecutarSqlAsync("ALTER TABLE `Postulantes` ADD COLUMN `Modalidad` VARCHAR(30) NOT NULL DEFAULT 'Postulante'");

        if (!await ExisteColumnaAsync("Postulantes", "Genero"))
            await EjecutarSqlAsync("ALTER TABLE `Postulantes` ADD COLUMN `Genero` VARCHAR(20) NULL");

        if (!await ExisteIndiceAsync("Postulantes", "IX_Postulantes_Modalidad"))
            await EjecutarSqlAsync("CREATE INDEX `IX_Postulantes_Modalidad` ON `Postulantes` (`Modalidad`)");

        if (await ExisteIndiceAsync("Postulantes", "IX_Postulantes_DniActivo"))
            await EjecutarSqlAsync("ALTER TABLE `Postulantes` DROP INDEX `IX_Postulantes_DniActivo`");
        if (await ExisteColumnaAsync("Postulantes", "DniActivo"))
            await EjecutarSqlAsync("ALTER TABLE `Postulantes` DROP COLUMN `DniActivo`");

        if (!await ExisteColumnaAsync("Postulantes", "DniModalidadActivo"))
            await EjecutarSqlAsync("ALTER TABLE `Postulantes` ADD COLUMN `DniModalidadActivo` VARCHAR(60) GENERATED ALWAYS AS (CASE WHEN `Activo` = 1 THEN CONCAT(`Modalidad`, ':', `Dni`) ELSE NULL END) STORED");

        await EjecutarSqlAsync(@"
            CREATE TABLE IF NOT EXISTS `refreshtokens` (
              `Id` CHAR(36) NOT NULL PRIMARY KEY,
              `UserId` CHAR(36) NOT NULL,
              `UserType` VARCHAR(20) NOT NULL,
              `TokenHash` VARCHAR(64) NOT NULL,
              `FamilyId` CHAR(36) NOT NULL,
              `CreatedAt` DATETIME(6) NOT NULL,
              `ExpiresAt` DATETIME(6) NOT NULL,
              `RevokedAt` DATETIME(6) NULL,
              `ReplacedByTokenId` CHAR(36) NULL,
              `CreatedByIp` VARCHAR(64) NULL,
              `UserAgent` VARCHAR(512) NULL,
              UNIQUE INDEX `ix_refreshtokens_tokenhash` (`TokenHash`),
              INDEX `ix_refreshtokens_user` (`UserId`, `UserType`),
              INDEX `ix_refreshtokens_family` (`FamilyId`)
            ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;");
        if (!await ExisteIndiceAsync("Postulantes", "IX_Postulantes_DniModalidadActivo"))
            await EjecutarSqlAsync("CREATE UNIQUE INDEX `IX_Postulantes_DniModalidadActivo` ON `Postulantes` (`DniModalidadActivo`)");

        string postulanteIdDef = "CHAR(36) NOT NULL";
        using (var idCmd = conn.CreateCommand())
        {
            idCmd.CommandText = "SELECT COLUMN_TYPE, CHARACTER_SET_NAME, COLLATION_NAME FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Postulantes' AND COLUMN_NAME = 'Id'";
            using var reader = await idCmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                var colType = reader.GetString(0);
                var charset = reader.IsDBNull(1) ? null : reader.GetString(1);
                var collation = reader.IsDBNull(2) ? null : reader.GetString(2);
                postulanteIdDef = charset != null && collation != null
                    ? $"{colType} CHARACTER SET {charset} COLLATE {collation} NOT NULL"
                    : $"{colType} NOT NULL";
            }
        }

        await EjecutarSqlAsync(@"
            CREATE TABLE IF NOT EXISTS `SolicitudesPostulacion` (
              `Id` CHAR(36) NOT NULL PRIMARY KEY,
              `Dni` VARCHAR(20) NOT NULL,
              `Nombres` VARCHAR(120) NOT NULL,
              `Apellidos` VARCHAR(120) NOT NULL,
              `Email` VARCHAR(180) NOT NULL,
              `Genero` VARCHAR(20) NULL,
              `TipoPostulante` VARCHAR(30) NOT NULL,
              `AreaTrabajo` VARCHAR(150) NOT NULL,
              `Puesto` VARCHAR(150) NOT NULL,
              `FuenteReclutamiento` VARCHAR(80) NOT NULL,
              `Estado` VARCHAR(20) NOT NULL DEFAULT 'Pendiente',
              `MotivoRechazo` VARCHAR(600) NULL,
              `RechazosConsecutivos` INT NOT NULL DEFAULT 0,
              `BloqueoHasta` DATETIME(6) NULL,
              `RevisadoPorUsuarioId` CHAR(36) NULL,
              `RevisadoPorNombre` VARCHAR(160) NULL,
              `FechaSolicitud` DATETIME(6) NOT NULL,
              `FechaRevision` DATETIME(6) NULL,
              `PostulanteCreadoId` CHAR(36) NULL,
              INDEX `IX_SolicitudesPostulacion_Dni_Estado` (`Dni`, `Estado`),
              INDEX `IX_SolicitudesPostulacion_FechaSolicitud` (`FechaSolicitud`)
            ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;");

        await EjecutarSqlAsync($@"
            CREATE TABLE IF NOT EXISTS `CambiosPuesto` (
                `PostulanteId` {postulanteIdDef},
                `CodigoTrabajador` VARCHAR(40) NOT NULL,
                `Motivo` VARCHAR(100) NOT NULL DEFAULT 'Cambio de Puesto',
                `AreaActual` VARCHAR(150) NULL,
                `PuestoActual` VARCHAR(150) NOT NULL,
                `AreaDestino` VARCHAR(150) NOT NULL,
                `PuestoDestino` VARCHAR(150) NOT NULL,
                `FechaRegistro` DATETIME(6) NOT NULL,
                PRIMARY KEY (`PostulanteId`),
                KEY `IX_CambiosPuesto_CodigoTrabajador` (`CodigoTrabajador`),
                CONSTRAINT `FK_CambiosPuesto_Postulantes_PostulanteId` FOREIGN KEY (`PostulanteId`) REFERENCES `Postulantes` (`Id`) ON DELETE CASCADE
            ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;");

        if (!await ExisteColumnaAsync("CambiosPuesto", "Motivo"))
            await EjecutarSqlAsync("ALTER TABLE `CambiosPuesto` ADD COLUMN `Motivo` VARCHAR(100) NOT NULL DEFAULT 'Cambio de Puesto'");

        if (await ExisteColumnaAsync("Postulantes", "CodigoTrabajador"))
        {
            await EjecutarSqlAsync(@"
                INSERT IGNORE INTO `CambiosPuesto` (`PostulanteId`, `CodigoTrabajador`, `AreaActual`, `PuestoActual`, `AreaDestino`, `PuestoDestino`, `FechaRegistro`)
                SELECT `Id`, COALESCE(NULLIF(`CodigoTrabajador`, ''), CONCAT('TRB-', `Dni`)), `AreaTrabajo`, `Puesto`, COALESCE(NULLIF(`AreaDestino`, ''), COALESCE(`AreaTrabajo`, '')), COALESCE(NULLIF(`PuestoDestino`, ''), `Puesto`), `FechaCreacion`
                FROM `Postulantes`
                WHERE `Modalidad` = 'CambioPuesto';");
        }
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
