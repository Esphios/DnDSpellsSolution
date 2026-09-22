using ApplicationCore.Interfaces.Repositories;
using Hangfire;
using Infrastructure.Data;
using Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Add CORS policy
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowSpecificOrigin",
        policy =>
        {
            _ = policy.WithOrigins("http://localhost:5173") // Allow frontend URL
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        });
});

// Add DbContext with connection string
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Add repository services
builder.Services.AddScoped<ISpellRepository, SpellRepository>();

// Add controllers
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.Preserve;
        options.JsonSerializerOptions.WriteIndented = true;
    });

// Register Swagger services
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddHangfire(options =>
    options.UseSqlServerStorage(builder.Configuration.GetConnectionString("DefaultConnection")));

WebApplication app = builder.Build();

if (builder.Configuration.GetValue("Database:EnsureCreated", false))
{
    await using AsyncServiceScope scope = app.Services.CreateAsyncScope();
    ApplicationDbContext startupDbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    _ = await startupDbContext.Database.EnsureCreatedAsync();
}

app.UseHangfireDashboard("/hangfire");

// Use Swagger middleware in the request pipeline
if (app.Environment.IsDevelopment())
{
    _ = app.UseSwagger();
    _ = app.UseSwaggerUI();
}

// Enable CORS before routing
app.UseCors("AllowSpecificOrigin");

// Use routing and map controllers
app.UseRouting();
app.MapGet("/health", async (ApplicationDbContext dbContext, CancellationToken cancellationToken) =>
    await dbContext.Database.CanConnectAsync(cancellationToken)
        ? Results.Ok(new { status = "healthy" })
        : Results.StatusCode(StatusCodes.Status503ServiceUnavailable));
app.MapControllers();

await app.RunAsync();
