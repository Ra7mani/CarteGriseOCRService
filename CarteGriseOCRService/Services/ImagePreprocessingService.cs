using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Processing;

namespace CarteGriseOCRService.Services;


public class ImagePreprocessingService
{
    private const int MaxWidth  = 2480;
    private const int MaxHeight = 1754;

    private readonly ILogger<ImagePreprocessingService> _logger;

   
    public ImagePreprocessingService(ILogger<ImagePreprocessingService> logger)
    {
        _logger = logger;
    }

    
    public byte[] Preprocess(byte[] imageBytes)
    {
        if (imageBytes == null || imageBytes.Length == 0)
            throw new ArgumentNullException(nameof(imageBytes), "Image bytes must not be null or empty.");

        _logger.LogInformation("Starting image preprocessing. Input size: {Size} bytes.", imageBytes.Length);

        using var inputStream = new MemoryStream(imageBytes);
        using var image = Image.Load(inputStream);

        _logger.LogDebug("Image loaded. Original dimensions: {W}x{H}.", image.Width, image.Height);

        image.Mutate(ctx =>
        {
            // 1. Convert to grayscale
            ctx.Grayscale();

            // 2. Increase contrast
            ctx.Contrast(1.5f);

            // 3. Sharpen edges
            ctx.GaussianSharpen();

            // 4. Resize if larger than the maximum allowed dimensions, preserving aspect ratio
            if (image.Width > MaxWidth || image.Height > MaxHeight)
            {
                ctx.Resize(new ResizeOptions
                {
                    Size = new Size(MaxWidth, MaxHeight),
                    Mode = ResizeMode.Max
                });
            }
        });

        _logger.LogDebug("Preprocessing complete. Output dimensions: {W}x{H}.", image.Width, image.Height);

        using var outputStream = new MemoryStream();
        image.Save(outputStream, new PngEncoder());
        var result = outputStream.ToArray();

        _logger.LogInformation("Image preprocessing finished. Output size: {Size} bytes.", result.Length);
        return result;
    }
}
