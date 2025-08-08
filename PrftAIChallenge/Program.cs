using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using PrftAIChallenge.Infrastructure.Configuration;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Configuration.AddEnvironmentVariables();
await builder.Services.AddInfrastructureAsync(builder.Configuration);
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // La URL de Firebase que emite los tokens.
        options.Authority = "https://securetoken.google.com/vasitos-company"; 
        
        // El ID de tu proyecto de Firebase.
        options.Audience = "vasitos-company"; 
        
        options.TokenValidationParameters = new TokenValidationParameters
        {
            // Valida que el emisor del token sea el correcto.
            ValidateIssuer = true,
            
            // Valida la audiencia del token.
            ValidateAudience = true,
            
            // Valida la vigencia del token.
            ValidateLifetime = true,
            
            // Valida la firma del token.
            ValidateIssuerSigningKey = true
        };
    });
builder.Services.AddAuthorization();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.Servers = [];
        options.WithTitle("WaifuHub API")
            .WithFavicon("/favicon.ico")
            .WithTheme(ScalarTheme.DeepSpace)
            .WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient)
            .WithSidebar();
    });
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.UseCors("AllowAll");

app.MapControllers();

app.Run();