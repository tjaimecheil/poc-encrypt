using Microsoft.EntityFrameworkCore;
using backend.Data;
using backend.Repositories;
using Scalar.AspNetCore;

using ExpertsEncryption.Sdk.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();

// Configure CORS to allow frontend communication
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularApp",
        policy =>
        {
            policy.WithOrigins("http://localhost:4200") // Angular default port
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        });
});

// Configure Entity Framework with In-Memory Database
builder.Services.AddDbContext<TaskDbContext>(options =>
    options.UseInMemoryDatabase("TaskManagementDb"));

// Register Repository
builder.Services.AddScoped<ITaskRepository, TaskRepository>();

// ✅ Registrar AQUÍ, antes del Build():
builder.Services.AddScoped<IKmsKeyProvider, LocalKmsKeyProvider>();
builder.Services.AddScoped<PiiMaskingService>();
builder.Services.AddScoped<IPiiEncryptionService>(provider =>
{
    var keyProvider = provider.GetRequiredService<IKmsKeyProvider>();
    var maskingService = provider.GetRequiredService<PiiMaskingService>();
    return new PiiEncryptionService(keyProvider, maskingService, "dev-local-key-id");
});

// Configure OpenAPI
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

// Only use HTTPS redirection in production
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

// Enable CORS
app.UseCors("AllowAngularApp");

app.UseAuthorization();

app.MapControllers();

app.Run();

// Make the implicit Program class public so test projects can access it
public partial class Program { }
