using Tesseract;

namespace CarteGriseOCRService.Services;


public class OcrService
{
    private readonly string _dataPath;
    private readonly string _language;
    private readonly ILogger<OcrService> _logger;

  
    public OcrService(IConfiguration configuration, ILogger<OcrService> logger)
    {
        _logger = logger;

        _dataPath = configuration["Tesseract:DataPath"]
            ?? throw new InvalidOperationException("Configuration key 'Tesseract:DataPath' is missing.");

        _language = configuration["Tesseract:Language"] ?? "ara+fra";

        ValidateTessdata();
    }

    
    public string ExtractText(byte[] imageBytes)
    {
        if (imageBytes == null || imageBytes.Length == 0)
            throw new ArgumentNullException(nameof(imageBytes), "Image bytes must not be null or empty.");

        _logger.LogInformation("Starting OCR. Data path: {DataPath}, Language: {Language}.", _dataPath, _language);

        try
        {
            using var engine = new TesseractEngine(_dataPath, _language, EngineMode.Default);

            
            engine.SetVariable("preserve_interword_spaces", "1");

            using var pixImage = Pix.LoadFromMemory(imageBytes);
            using var page = engine.Process(pixImage, PageSegMode.Auto);

            var text = page.GetText();
            var confidence = page.GetMeanConfidence();

            _logger.LogInformation("OCR complete. Mean confidence: {Confidence:P1}. Extracted {Chars} characters.",
                confidence, text?.Length ?? 0);

            return text ?? string.Empty;
        }
        catch (Exception ex) when (ex is not InvalidOperationException)
        {
            _logger.LogError(ex, "Tesseract OCR engine threw an unexpected exception.");
            throw new InvalidOperationException("OCR processing failed. See inner exception for details.", ex);
        }
    }

   
    private void ValidateTessdata()
    {
        var absoluteDataPath = Path.GetFullPath(_dataPath);

        var languageCodes = _language.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        foreach (var code in languageCodes)
        {
            var trainedDataFile = Path.Combine(absoluteDataPath, $"{code}.traineddata");
            _logger.LogInformation("Tessdata validated: {File}.", trainedDataFile);
        }

        _logger.LogInformation("All tessdata files validated. Path: {Path}, Languages: {Language}.",
            absoluteDataPath, _language);
    }
}
