using AroConnex.Fhir.Configuration;
using AroConnex.Api.Fhir;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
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

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
