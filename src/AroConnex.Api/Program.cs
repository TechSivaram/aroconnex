using AroConnex.Fhir.Configuration;
using AroConnex.Api.Fhir;
using AroConnex.Api.Validation;
using AroConnex.Api.Smart;
using AroConnex.Api.Authorization;
using Microsoft.OpenApi;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.Configure<SmartConfigurationOptions>(
    builder.Configuration.GetSection(SmartConfigurationOptions.SectionName));
builder.Services.AddMemoryCache();
builder.Services.Configure<SmartAuthorizationOptions>(
    builder.Configuration.GetSection(SmartAuthorizationOptions.SectionName));

// JWT access-token validation against the configured OIDC provider.
var oidcIssuer = builder.Configuration["AroConnex:Smart:Issuer"];
var fhirAudience = builder.Configuration["AroConnex:Smart:Audience"];

if (string.IsNullOrWhiteSpace(oidcIssuer))
    throw new InvalidOperationException(
        "AroConnex:Smart:Issuer must be configured with the exact OIDC issuer URL.");

if (string.IsNullOrWhiteSpace(fhirAudience))
    throw new InvalidOperationException(
        "AroConnex:Smart:Audience must be configured with the audience (aud) expected in FHIR access tokens.");

if (!Uri.TryCreate(oidcIssuer, UriKind.Absolute, out var issuerUri) ||
    (issuerUri.Scheme != Uri.UriSchemeHttps && !issuerUri.IsLoopback))
    throw new InvalidOperationException(
        "The OIDC issuer must use HTTPS, except for loopback development URLs.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = oidcIssuer;
        options.RequireHttpsMetadata = !issuerUri.IsLoopback;
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = oidcIssuer,
            ValidateAudience = true,
            ValidAudience = fhirAudience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ClockSkew = TimeSpan.FromSeconds(60),
            NameClaimType = "name",
            RoleClaimType = "roles"
        };
    });

// Protect every API endpoint by default. Explicit [AllowAnonymous] endpoints
// (SMART discovery and FHIR metadata) remain publicly accessible.
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});
builder.Services.AddSingleton<IAuthorizationPolicyProvider, FhirScopePolicyProvider>();
builder.Services.AddScoped<IAuthorizationHandler, FhirScopeAuthorizationHandler>();
builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, FhirAuthorizationMiddlewareResultHandler>();
builder.Services.AddHttpClient("OidcDiscovery", client =>
{
    client.Timeout = TimeSpan.FromSeconds(10);
    client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
});
builder.Services.AddScoped<SmartConfigurationService>();

builder.Services.AddScoped<FhirResourceValidator>();
builder.Services.AddScoped<FhirResourceValidationFilter>();
builder.Services.AddControllers(options =>
{
    options.Filters.AddService<FhirResourceValidationFilter>();
    options.Conventions.Add(new FhirScopeAuthorizationConvention());
});
builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "AroConnex FHIR R4 API",
        Version = "v1",
        Description = "FHIR R4 interoperability API."
    });
    options.CustomSchemaIds(type =>
        type.FullName?.Replace('+', '.') ?? type.Name);
    options.OperationFilter<FhirOpenApiOperationFilter>();
});

builder.Services.AddAroConnexFhir(builder.Configuration);

builder.Services.AddCors(options =>
{
    options.AddPolicy("SmartAppCors", policy =>
    {
        policy
            .WithOrigins(
                            builder.Configuration["Cors:AllowedOrigins"]?
                            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                            ?? Array.Empty<string>()
                        )
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

// Serve the public AroConnex landing page and local assets before API auth.
// The FHIR controllers remain protected by the fallback authorization policy.
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseCors("SmartAppCors");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseMiddleware<FhirExceptionHandlingMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
