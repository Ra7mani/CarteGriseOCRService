using System.Globalization;
using System.Text.RegularExpressions;
using CarteGriseOCRService.Models;

namespace CarteGriseOCRService.Services;


public class CarteGriseParserService
{
    private const int TotalFields = 10;

    private static readonly string[] DateFormats =
        { "yyyy/MM/dd", "yyyy-MM-dd", "dd/MM/yyyy", "dd.MM.yyyy" };

    private readonly ILogger<CarteGriseParserService> _logger;


    private static readonly Regex RegexImmatriculationTN =
        new(@"\b\d{1,5}\s*(تونس|tunis|TUNIS)\s*\d{1,4}\b",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);


    private static readonly Regex RegexVin =
        new(@"\b[A-HJ-NPR-Z0-9]{17}\b", RegexOptions.Compiled);


    private static readonly Regex RegexDateTN =
        new(@"\b(\d{4}[\/\-]\d{2}[\/\-]\d{2})\b", RegexOptions.Compiled);


    private static readonly Regex RegexCIN =
        new(@"(?:CIN|MF)[^\d]*(\d{7,8})",
            RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.Singleline);


    
    private static readonly Regex RegexNomAr =
        new(@"(?:ال[اإ]سم\s+وال(?:لقب|قب))\s+(.+?)(?:\r?\n|$)",
            RegexOptions.Compiled);

    
    private static readonly Regex RegexAdresse =
        new(@"(?:Adresse)\s*[\r\n]+\s*(.+)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

    
    private static readonly Regex RegexConstructeur =
        new(@"(?:Constructeur|الصانع)\s*[:\-]?\s*[\r\n]+(?:[^\n]*[\r\n]+)?\s*([A-Z]{3,}(?:[^\S\r\n]+[A-Z]+)*)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex RegexTypeConstructeurBefore =
        new(@"([A-Z][A-Z0-9]{3,8})\s+Type\s+constr",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex RegexTypeConstructeurAfter =
        new(@"Type\s+constr\w*\s*[\r\n\s]+([A-Z0-9]{4,10})",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);


    private static readonly Regex RegexNumeroSerie =
        new(@"(?:N°?\s*[Ss][eé]rie|العدد\s+الرتبي)\s*[\r\n\s]+([A-HJ-NPR-Z0-9]{17})",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);


    public CarteGriseParserService(ILogger<CarteGriseParserService> logger)
    {
        _logger = logger;
    }

   
    public CarteGriseDto Parse(string ocrText)
    {
        ArgumentNullException.ThrowIfNull(ocrText);

        _logger.LogInformation("Analyse OCR ({Length} caractères).", ocrText.Length);

        var dto = new CarteGriseDto();

        // — Immatriculation
        dto.NumeroImmatriculation =
            RegexImmatriculationTN.Match(ocrText) is { Success: true } tn
                ? tn.Value.Trim()
                : null;

        // — Date
        dto.DatePremiereImmatriculation =
            ParseDate(FirstCapture(RegexDateTN, ocrText));

        // — Nom propriétaire
        var nom = FirstMatch(RegexNomAr, ocrText);
        dto.RawNomComplet   = nom;
        dto.NomProprietaire = nom;

        // — Adresse
        dto.Adresse = FirstMatch(RegexAdresse, ocrText);

        // — Marque / Constructeur
        dto.MarqueVehicule = FirstMatch(RegexConstructeur, ocrText);

        // — VIN : label "N° Série" → pattern bare 17 chars
        dto.NumeroVIN =
            FirstMatch(RegexNumeroSerie, ocrText)
            ?? (RegexVin.Match(ocrText) is { Success: true } v ? v.Value : null);

        // — CIN
        dto.NumeroCIN = FirstCapture(RegexCIN, ocrText);

        // — Type constructeur : code avant le mot-clé → code après (fallback)
        dto.TypeConstructeur = FirstMatch(RegexTypeConstructeurBefore, ocrText)
                            ?? FirstMatch(RegexTypeConstructeurAfter, ocrText);

        // — N° Série (même valeur que VIN pour les certificats tunisiens)
        dto.NumeroSerie = FirstMatch(RegexNumeroSerie, ocrText)
                       ?? dto.NumeroVIN;

        // — Score de confiance
        dto.ConfidenceScore = ComputeConfidence(dto);

        _logger.LogInformation("Analyse terminée. Score : {Score:F1}%.", dto.ConfidenceScore);

        return dto;
    }


    private static string? FirstMatch(Regex regex, string input)
    {
        var m = regex.Match(input);
        if (!m.Success || m.Groups.Count < 2) return null;
        var value = m.Groups[1].Value.Trim();
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private static string? FirstCapture(Regex regex, string input) => FirstMatch(regex, input);

    private static DateTime? ParseDate(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        return DateTime.TryParseExact(
            raw.Trim(), DateFormats,
            CultureInfo.InvariantCulture, DateTimeStyles.None,
            out var result) ? result : null;
    }

    private static double ComputeConfidence(CarteGriseDto dto)
    {
        int filled = 0;
        if (dto.NumeroImmatriculation       != null) filled++;
        if (dto.DatePremiereImmatriculation != null) filled++;
        if (dto.NomProprietaire             != null) filled++;
        if (dto.Adresse                     != null) filled++;
        if (dto.MarqueVehicule              != null) filled++;
        if (dto.NumeroVIN                   != null) filled++;
        if (dto.NumeroCIN                   != null) filled++;
        if (dto.TypeConstructeur            != null) filled++;
        if (dto.NumeroSerie                 != null) filled++;
        if (dto.RawNomComplet               != null) filled++;
        return Math.Round((double)filled / TotalFields * 100, 2);
    }
}
