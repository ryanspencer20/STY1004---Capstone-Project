using IoTPlatform.Application;
using IoTPlatform.Domain;
using IoTPlatform.Infrastructure;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services from repositories to the container.
builder.Services.AddScoped<IIntersectionDeviceRepository, TrafficLightDataRepository>();
builder.Services.AddScoped<ITrafficTelemetryRepository, TrafficLightDataRepository>();
builder.Services.AddScoped<IIntersectionLocationRepository, TrafficLightDataRepository>();
builder.Services.AddScoped<ISignalRuleRepository, TrafficLightDataRepository>();
builder.Services.AddScoped<DeviceActions>();
builder.Services.AddScoped<IntersectionActions>();
builder.Services.AddScoped<IViolationLogRepository, TrafficLightDataRepository>();
builder.Services.AddScoped<ViolationAlerts>();

// Add JSON options for enum serialization
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

// Swagger reads the XML comments on the controllers so each call shows its summary and status codes.
builder.Services.AddSwaggerGen(options =>
{
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    options.IncludeXmlComments(xmlPath);
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

// Creates the SQLite tables in telemetry.db on startup. The file lives under the local application data folder.
using (var database = new Database())
{
    database.Database.Migrate();
}

app.Run();

public partial class Program { }
