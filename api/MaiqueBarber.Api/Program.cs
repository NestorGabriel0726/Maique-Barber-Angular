using System.Security.Claims;
using System.Threading.RateLimiting;
using System.Text;
using MaiqueBarber.Api.Controllers;
using MaiqueBarber.Api.Data;
using MaiqueBarber.Api.Data.Repositories;
using MaiqueBarber.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var problem = new ValidationProblemDetails(context.ModelState)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Revise os dados informados."
            };
            problem.Extensions["mensagem"] = problem.Errors.Values.SelectMany(e => e).FirstOrDefault()
                ?? problem.Title;
            return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
        };
    });

var previa = builder.Configuration.GetValue("Previa:Enabled", false);
var esquemaOperacao = builder.Configuration.GetValue("Operacao:SchemaIsolado", false);
var esquema = previa ? "maique_previa" : esquemaOperacao ? "maique_operacao" : null;
builder.Services.AddDbContext<BarberDbContext>(options =>
{
    var connection = builder.Configuration.GetConnectionString("Barber")
        ?? throw new InvalidOperationException("Configure ConnectionStrings:Barber.");
    if (esquema is null)
    {
        options.UseNpgsql(connection);
        return;
    }
    var isolada = new NpgsqlConnectionStringBuilder(connection) { SearchPath = esquema };
    options.UseNpgsql(isolada.ConnectionString, pg =>
        pg.MigrationsHistoryTable("__EFMigrationsHistory", esquema));
});

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IAgendamentoLockGate, NoopAgendamentoLockGate>();
builder.Services.AddScoped<UsuarioRepository>();
builder.Services.AddScoped<ServicoRepository>();
builder.Services.AddScoped<AgendaRepository>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<PerfilService>();
builder.Services.AddScoped<ContaService>();
builder.Services.AddSingleton<FilaRecuperacao>();
builder.Services.AddSingleton<IFilaRecuperacao>(p => p.GetRequiredService<FilaRecuperacao>());
builder.Services.AddHostedService(p => p.GetRequiredService<FilaRecuperacao>());
builder.Services.AddHttpClient<IContaEmail, ContaEmail>(http =>
{
    http.BaseAddress = new Uri("https://api.resend.com/");
    http.Timeout = TimeSpan.FromSeconds(8);
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("conta-credenciais", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 30, Window = TimeSpan.FromMinutes(1), QueueLimit = 0
        }));
});
builder.Services.AddScoped<CatalogoService>();
builder.Services.AddScoped<HorariosService>();
builder.Services.AddScoped<DisponibilidadeService>();
builder.Services.AddScoped<AgendamentoService>();
builder.Services.AddScoped<EquipeService>();
builder.Services.AddSingleton<TokenService>();

var corsOrigins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>()
    ?? ["http://localhost:4200"];
builder.Services.AddCors(options =>
{
    options.AddPolicy("Front", policy =>
        policy.WithOrigins(corsOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod());
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Maique Barber API",
        Version = "v1",
        Description = "API do TCC Maique Barber — JWT, agenda e permissões por papel."
    });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Cole apenas o JWT retornado em /api/auth/login (sem escrever Bearer)."
    });
    options.DocumentFilter<SwaggerBearerFilter>();
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IConfiguration>((options, configuration) =>
    {
        var jwtSecret = configuration["Jwt:Secret"];
        if (string.IsNullOrWhiteSpace(jwtSecret) || Encoding.UTF8.GetByteCount(jwtSecret) < 32)
            throw new InvalidOperationException("Configure Jwt:Secret com pelo menos 32 bytes (User Secrets ou env).");

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var principal = context.Principal;
                var raw = principal?.FindFirstValue("ver_sessao");
                var versao = Guid.Empty; // sessões antigas continuam válidas até alteração de credenciais
                if (!Guid.TryParse(principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
                    || (raw is not null && !Guid.TryParse(raw, out versao))
                    || !await context.HttpContext.RequestServices.GetRequiredService<UsuarioRepository>().SessaoValida(id, versao))
                    context.Fail("Sessão inválida.");
            }
        };

        options.TokenValidationParameters = new TokenValidationParameters
        {
            RequireSignedTokens = true,
            RequireExpirationTime = true,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ValidateIssuer = true,
            ValidIssuer = configuration["Jwt:Issuer"] ?? "MaiqueBarber.Api",
            ValidateAudience = true,
            ValidAudience = configuration["Jwt:Audience"] ?? "MaiqueBarber.Frontend",
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            RoleClaimType = System.Security.Claims.ClaimTypes.Role
        };
    }).ValidateOnStart();

builder.Services.AddAuthorization();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<BarberDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DemoSeed");
    if (previa)
    {
        if (!app.Configuration.GetValue("Demo:Enabled", false) ||
            string.IsNullOrWhiteSpace(app.Configuration["Demo:BarbeiroEmail"]) ||
            string.IsNullOrWhiteSpace(app.Configuration["Demo:ClienteEmail"]) ||
            string.IsNullOrWhiteSpace(app.Configuration["Demo:BarbeiroSenha"]) ||
            string.IsNullOrWhiteSpace(app.Configuration["Demo:ClienteSenha"]))
            throw new InvalidOperationException("Configure as duas contas fictícias antes de iniciar a prévia.");

        await db.Database.ExecuteSqlRawAsync("""
            CREATE SCHEMA IF NOT EXISTS maique_previa;
            REVOKE ALL ON SCHEMA maique_previa FROM PUBLIC;
            """);
        logger.LogInformation("Prévia ativa: dados isolados no esquema maique_previa.");
    }
    else if (app.Environment.IsProduction() && app.Configuration.GetValue("Demo:Enabled", false))
        throw new InvalidOperationException("Dados fictícios em produção requerem Previa:Enabled=true.");

    if (!previa && esquemaOperacao)
        await db.Database.ExecuteSqlRawAsync("""
            CREATE SCHEMA IF NOT EXISTS maique_operacao;
            REVOKE ALL ON SCHEMA maique_operacao FROM PUBLIC;
            """);

    await DemoSeed.ApplyAsync(db, app.Configuration, logger);
    if (app.Configuration.GetValue("Lancamento:Enabled", false))
    {
        if (previa || !esquemaOperacao || app.Configuration.GetValue("Demo:Enabled", false))
            throw new InvalidOperationException("A configuração oficial exige o esquema isolado e o modo de prévia desligado.");
        await LancamentoSeed.ApplyAsync(db, app.Configuration, logger);
    }
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.DocumentTitle = "Maique Barber | API";
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Maique Barber API v1");
});
app.UseCors("Front");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

public partial class Program;
