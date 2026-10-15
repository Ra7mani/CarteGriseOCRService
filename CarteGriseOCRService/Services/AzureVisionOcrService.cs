using Azure;
using Azure.AI.Vision.ImageAnalysis;

namespace CarteGriseOCRService.Services;


public class AzureVisionOcrService
{
    private readonly ImageAnalysisClient _client;
    private readonly ILogger<AzureVisionOcrService> _logger;

    public AzureVisionOcrService(IConfiguration configuration, ILogger<AzureVisionOcrService> logger)
    {
        _logger = logger;

        var endpoint = configuration["Azure:ComputerVision:Endpoint"];
        var apiKey   = configuration["Azure:ComputerVision:ApiKey"];


        _client = new ImageAnalysisClient(new Uri(endpoint), new AzureKeyCredential(apiKey));

        _logger.LogInformation("AzureVisionOcrService initialised. Endpoint: {Endpoint}.", endpoint);
    }

    
    public async Task<string> ExtractTextAsync(byte[] imageBytes)
    {
        if (imageBytes == null || imageBytes.Length == 0)
            throw new ArgumentNullException(nameof(imageBytes), "Image bytes must not be null or empty.");

        _logger.LogInformation("Submitting {Size} bytes to Azure AI Vision Read API.", imageBytes.Length);

        try
        {
            var response = await _client.AnalyzeAsync(
                BinaryData.FromBytes(imageBytes),
                VisualFeatures.Read);

            var readResult = response.Value.Read;
            if (readResult is null)
            {
                _logger.LogWarning("Azure AI Vision returned no Read result.");
                return string.Empty;
            }

            var lines = readResult.Blocks
                .SelectMany(block => block.Lines)
                .Select(line => line.Text);

            var text = string.Join("\n", lines);

            _logger.LogInformation("Azure AI Vision extraction complete. {Lines} lines, {Chars} characters.",
                readResult.Blocks.Sum(b => b.Lines.Count), text.Length);

            return text;
        }
        catch (RequestFailedException ex)
        {
            _logger.LogError(ex, "Azure AI Vision API call failed. Status: {Status}, ErrorCode: {Code}.",
                ex.Status, ex.ErrorCode);
            throw new InvalidOperationException(
                $"Azure AI Vision API call failed (HTTP {ex.Status}): {ex.Message}", ex);
        }
    }
}
