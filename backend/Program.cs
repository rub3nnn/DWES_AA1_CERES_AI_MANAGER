using Anthropic;
using CeresAiManager.Errors;
using CeresAiManager.Gateway;
using CeresAiManager.Repositories;
using CeresAiManager.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// --- Base de datos ---
var connectionString = builder.Configuration.GetConnectionString("CeresDb")
    ?? throw new InvalidOperationException("Falta la cadena de conexión 'CeresDb'.");
builder.Services.AddNpgsqlDataSource(connectionString);

// --- Repositorios y servicios ---
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddScoped<IPlanRepository, PlanRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IAiModelRepository, AiModelRepository>();
builder.Services.AddScoped<IApiKeyRepository, ApiKeyRepository>();
builder.Services.AddScoped<IUsageRepository, UsageRepository>();
builder.Services.AddScoped<IStatsRepository, StatsRepository>();

builder.Services.AddScoped<IPlanService, PlanService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IAiModelService, AiModelService>();
builder.Services.AddScoped<IApiKeyService, ApiKeyService>();
builder.Services.AddScoped<IUsageService, UsageService>();
builder.Services.AddScoped<IStatsService, StatsService>();
builder.Services.AddScoped<IGatewayService, GatewayService>();

// --- Proveedor de IA: Anthropic, con la clave del servidor ---
var anthropicApiKey = builder.Configuration["ANTHROPIC_API_KEY"];
if (string.IsNullOrWhiteSpace(anthropicApiKey))
    throw new InvalidOperationException("Falta la variable ANTHROPIC_API_KEY (ponla en backend/.env).");
builder.Services.AddSingleton(new AnthropicClient { ApiKey = anthropicApiKey });
builder.Services.AddScoped<IAiProvider, AnthropicProvider>();

// --- API ---
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        // Errores de validación con el título en castellano
        var defaultFactory = options.InvalidModelStateResponseFactory;
        options.InvalidModelStateResponseFactory = context =>
        {
            var result = (ObjectResult)defaultFactory(context);
            if (result.Value is ProblemDetails problem)
                problem.Title = "Los datos enviados no son válidos.";
            return result;
        };
    });
builder.Services.AddOpenApi(options => options.AddDocumentTransformer((document, _, _) =>
{
    document.Info.Title = "Ceres AI Manager";
    document.Info.Version = "v1";
    document.Info.Description =
        "Pasarela de IA compatible con la Messages API de Anthropic. Gestiona planes, usuarios, " +
        "claves de API y modelos, aplica un límite diario de tokens por usuario y registra cada consumo.";

    // Orden y descripción de los grupos en la documentación
    document.Tags = new HashSet<OpenApiTag>
    {
        new() { Name = "Pasarela IA", Description = "Endpoint compatible con Anthropic que usan los clientes con su clave sk-ceres-…" },
        new() { Name = "Usuarios", Description = "Usuarios, sus claves de API y su consumo." },
        new() { Name = "Claves de API", Description = "Consulta, revocación y borrado de claves concretas." },
        new() { Name = "Planes", Description = "Planes con su límite diario de tokens." },
        new() { Name = "Modelos de IA", Description = "Modelos disponibles en la pasarela y su precio." },
        new() { Name = "Estadísticas", Description = "Totales de uso agregados." },
    };
    return Task.CompletedTask;
}));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

// Documentación interactiva con Scalar en /scalar
app.MapOpenApi();
app.MapScalarApiReference(options => options.WithTitle("Ceres AI Manager - Pasarela de IA"));
app.MapGet("/", () => Results.Redirect("/scalar")).ExcludeFromDescription();

app.MapControllers();

app.Run();
