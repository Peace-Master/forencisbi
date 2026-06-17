using System.Text;
using System.Text.Json.Serialization;
using ForensicPlatform.Application;
using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Infrastructure;
using ForensicPlatform.Infrastructure.Persistence;
using ForensicPlatform.API.Hubs;
using ForensicPlatform.Infrastructure.Persistence.Seed;
using ForensicPlatform.Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .CreateLogger();

builder.Host.UseSerilog();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHttpContextAccessor();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Secret"]!))
        };
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(accessToken) && context.Request.Path.StartsWithSegments("/hubs/live"))
                    context.Token = accessToken;
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddSignalR();
builder.Services.AddSingleton<ILiveNotificationPublisher>(sp =>
{
    var cache = sp.GetRequiredService<Microsoft.Extensions.Caching.Memory.IMemoryCache>();
    var hub = sp.GetRequiredService<Microsoft.AspNetCore.SignalR.IHubContext<LiveNotificationHub>>();
    return new CachedLiveNotificationPublisher(cache, new SignalRLiveNotificationPublisher(hub));
});

builder.Services.AddAuthorization();
builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Forensic Data Analytics Platform API",
        Version = "v1",
        Description = "Enterprise forensic analytics and expenditure oversight platform for public sector institutions."
    });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme.",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFlutter", policy =>
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

var isHybrid = DatabaseConnectionFactory.IsHybridProvider(builder.Configuration);
var useSqliteOnly = string.Equals(builder.Configuration["DatabaseProvider"], "Sqlite", StringComparison.OrdinalIgnoreCase);
var healthChecks = builder.Services.AddHealthChecks();
if (!isHybrid && !useSqliteOnly && DatabaseConnectionFactory.IsRemoteConfigured(builder.Configuration))
{
    var remote = DatabaseConnectionFactory.TryResolveRemoteConnectionString(builder.Configuration);
    if (remote is not null)
        healthChecks.AddNpgSql(remote, name: "supabase");
}

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var configuration = builder.Configuration;

    if (isHybrid)
    {
        await using var local = DatabaseConnectionFactory.CreateLocalContext(configuration);
        await local.Database.EnsureCreatedAsync();
        await SqliteSchemaPatcher.ApplyAsync(local);
        await DatabaseSeeder.SeedAsync(local);

        var mode = scope.ServiceProvider.GetRequiredService<IDatabaseModeService>();
        await mode.CheckConnectivityAsync();
    }
    else
    {
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        if (useSqliteOnly)
        {
            await db.Database.EnsureCreatedAsync();
            await SqliteSchemaPatcher.ApplyAsync(db);
        }
        else
            await db.Database.MigrateAsync();

        await DatabaseSeeder.SeedAsync(db);
    }

    var demoSeeder = scope.ServiceProvider.GetRequiredService<IDemoDataSeeder>();
    await demoSeeder.EnsureDemoDataAsync();

    if (isHybrid)
    {
        var mode = scope.ServiceProvider.GetRequiredService<IDatabaseModeService>();
        if (mode.IsOnline)
            await mode.SyncLocalToRemoteAsync();
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Forensic Platform API v1"));
}

app.UseSerilogRequestLogging();
app.UseCors("AllowFlutter");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHub<LiveNotificationHub>("/hubs/live");
app.MapHealthChecks("/health");

app.Run();
