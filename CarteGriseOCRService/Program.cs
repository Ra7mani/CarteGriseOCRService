using CarteGriseOCRService.Services;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Server.Kestrel.Core;

var builder = WebApplication.CreateBuilder(args);


builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title       = "Carte Grise OCR Service",
        Version     = "v1",
        Description = "REST API for extracting structured data from French and Tunisian vehicle registration certificates using Azure AI Vision."
    });
});

// OCR pipeline singletons
builder.Services.AddSingleton<ImagePreprocessingService>();
builder.Services.AddSingleton<AzureVisionOcrService>();
builder.Services.AddSingleton<CarteGriseParserService>();

// Set maximum upload size to 10 MB on Kestrel
builder.Services.Configure<KestrelServerLimits>(limits =>
{
    limits.MaxRequestBodySize = 10 * 1024 * 1024; 
});

// Allow multipart forms up to 10 MB
builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 10 * 1024 * 1024; 
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});


var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(o =>
    {
        o.SwaggerEndpoint("/swagger/v1/swagger.json", "Carte Grise OCR Service v1");
        o.RoutePrefix = string.Empty;
    });
}

app.UseCors("AllowAll");

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
