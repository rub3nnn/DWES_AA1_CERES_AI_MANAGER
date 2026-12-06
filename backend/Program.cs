using Anthropic;
using CeresAiManager.Errors;
using CeresAiManager.Gateway;
using CeresAiManager.Repositories;
using CeresAiManager.Services;
using Microsoft.AspNetCore.Mvc;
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
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

// Documentación interactiva con Scalar en /scalar
app.MapOpenApi();
app.MapScalarApiReference();
app.MapGet("/", () => Results.Redirect("/scalar")).ExcludeFromDescription();

app.MapControllers();

app.Run();
