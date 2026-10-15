using System.Diagnostics;
using CarteGriseOCRService.Models;
using CarteGriseOCRService.Services;
using Microsoft.AspNetCore.Mvc;

namespace CarteGriseOCRService.Controllers;


[ApiController]
[Route("api/cartegrise")]
public class CarteGriseController : ControllerBase
{
    private const long MaxFileSizeBytes = 10 * 1024 * 1024; 

    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg",
        "image/png",
        "image/bmp"
    };

    private readonly ImagePreprocessingService _preprocessingService;
    private readonly AzureVisionOcrService _ocrService;
    private readonly CarteGriseParserService _parserService;
    private readonly ILogger<CarteGriseController> _logger;

   
    public CarteGriseController(
        ImagePreprocessingService preprocessingService,
        AzureVisionOcrService ocrService,
        CarteGriseParserService parserService,
        ILogger<CarteGriseController> logger)
    {
        _preprocessingService = preprocessingService;
        _ocrService           = ocrService;
        _parserService        = parserService;
        _logger               = logger;
    }

    
    [HttpPost("extract")]
    [ProducesResponseType(typeof(ExtractionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Extract(IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { error = "No file was uploaded or the file is empty." });

        if (!AllowedContentTypes.Contains(file.ContentType))
            return BadRequest(new
            {
                error = $"Unsupported file type '{file.ContentType}'. Accepted types: image/jpeg, image/png, image/bmp."
            });

        if (file.Length > MaxFileSizeBytes)
            return BadRequest(new { error = "File exceeds the maximum allowed size of 10 MB." });

        var sw = Stopwatch.StartNew();

        try
        {
            _logger.LogInformation("Processing file '{Name}' ({Size} bytes, {Type}).",
                file.FileName, file.Length, file.ContentType);

            // 1. Read raw bytes
            byte[] rawBytes;
            using (var ms = new MemoryStream())
            {
                await file.CopyToAsync(ms);
                rawBytes = ms.ToArray();
            }

            // 2. Preprocess
            byte[] preprocessedBytes;
            try
            {
                preprocessedBytes = _preprocessingService.Preprocess(rawBytes);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Image preprocessing failed.");
                return UnprocessableEntity(new { error = "Image preprocessing failed.", detail = ex.Message });
            }

            // 3. Azure AI Vision OCR
            string rawText;
            try
            {
                rawText = await _ocrService.ExtractTextAsync(preprocessedBytes);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "OCR extraction failed.");
                return UnprocessableEntity(new { error = "OCR extraction failed.", detail = ex.Message });
            }

            // 4. Parse
            CarteGriseDto dto;
            try
            {
                dto = _parserService.Parse(rawText);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Parsing OCR text failed.");
                return UnprocessableEntity(new { error = "Parsing extracted text failed.", detail = ex.Message });
            }

            sw.Stop();
            _logger.LogInformation("Pipeline completed in {Ms} ms.", sw.ElapsedMilliseconds);

            return Ok(new ExtractionResponse
            {
                Data             = dto,
                RawText          = rawText,
                ProcessingTimeMs = sw.ElapsedMilliseconds
            });
        }
        catch (Exception ex)
        {
            sw.Stop();
            _logger.LogError(ex, "Unexpected error while processing the carte grise.");
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { error = "An unexpected server error occurred.", detail = ex.Message });
        }
    }
}


public class ExtractionResponse
{
    public CarteGriseDto Data { get; set; } = new();

    public string RawText { get; set; } = string.Empty;

    public long ProcessingTimeMs { get; set; }
}
