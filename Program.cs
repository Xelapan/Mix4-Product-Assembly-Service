using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using mix4_product_assembly_service.Common.Configuration;
using mix4_product_assembly_service.Common.Discovery;
using mix4_product_assembly_service.Common.Exceptions;
using mix4_product_assembly_service.Common.Security;
using mix4_product_assembly_service.Common.Time;
using mix4_product_assembly_service.Features.EnsambleCafeteria.AutoAplicarEnsamblesPos;
using mix4_product_assembly_service.Features.EnsambleCafeteria.Comun;
using mix4_product_assembly_service.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IRelojGuatemala, RelojGuatemala>();
builder.Services.AddScoped<ConfiguracionEntidades>();
builder.Services.AddScoped<IUsuarioActual, UsuarioActual>();
builder.Services.AddScoped<IAutorizacionCafeteria, AutorizacionCafeteria>();
builder.Services.AddScoped<AplicadorEnsamble>();
builder.Services.AddOpcionesAutoAplicacion(builder.Configuration);
builder.Services.AddSingleton<AutoAplicacionWorker>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<AutoAplicacionWorker>());

builder.Services.AddVerticalSlices(builder.Configuration);

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddTipoOperacionConfiguration(builder.Configuration);
builder.Services.AddPersistencia(builder.Configuration);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer();

builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IConfiguration>((options, configuration) =>
    {
        var jwtKey = configuration["Jwt:Key"] ?? string.Empty;
        var keyBytes = Encoding.UTF8.GetBytes(jwtKey);
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = configuration["Jwt:Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = keyBytes.Length > 0 ? new SymmetricSecurityKey(keyBytes) : null,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });
builder.Services.AddAuthorization();


builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
{
    if (builder.Environment.IsDevelopment())
    {
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
        return;
    }

    var origenes = builder.Configuration.GetSection("Cors:Origenes").Get<string[]>() ?? [];
    if (origenes.Length > 0)
    {
        policy.WithOrigins(origenes);
    }
    else
    {
        policy.AllowAnyOrigin(); 
    }

    policy.AllowAnyHeader().AllowAnyMethod();
}));

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapVerticalSliceEndpoints();

app.Run();

public partial class Program;
