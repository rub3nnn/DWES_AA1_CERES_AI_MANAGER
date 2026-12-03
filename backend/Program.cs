using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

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
