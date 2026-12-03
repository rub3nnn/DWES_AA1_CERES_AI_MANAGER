using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// --- Base de datos ---
var connectionString = builder.Configuration.GetConnectionString("CeresDb")
    ?? throw new InvalidOperationException("Falta la cadena de conexión 'CeresDb'.");
builder.Services.AddNpgsqlDataSource(connectionString);

// --- API ---
builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

// Documentación interactiva con Scalar en /scalar
app.MapOpenApi();
app.MapScalarApiReference();
app.MapGet("/", () => Results.Redirect("/scalar")).ExcludeFromDescription();

app.MapControllers();

app.Run();
