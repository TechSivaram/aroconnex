using AroConnex.Fhir.Configuration;
using AroConnex.Api.Fhir;
using AroConnex.Api.Validation;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddScoped<FhirResourceValidator>();
builder.Services.AddScoped<FhirResourceValidationFilter>();
builder.Services.AddControllers(options =>
    options.Filters.AddService<FhirResourceValidationFilter>());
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

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseMiddleware<FhirExceptionHandlingMiddleware>();
app.UseAuthorization();
app.MapControllers();
app.Run();
