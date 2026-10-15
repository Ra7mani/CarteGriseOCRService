namespace CarteGriseOCRService.Models;

public class CarteGriseDto
{
    
    public string? NumeroImmatriculation { get; set; }

    
    public DateTime? DatePremiereImmatriculation { get; set; }

    
    public string? NomProprietaire { get; set; }

    
    public string? Adresse { get; set; }

    
    public string? MarqueVehicule { get; set; }

    
    public string? NumeroVIN { get; set; }

    
    public string? NumeroCIN { get; set; }

    
    public string? TypeConstructeur { get; set; }

    
    public string? NumeroSerie { get; set; }

    
    public string? RawNomComplet { get; set; }

    
    public double ConfidenceScore { get; set; }
}
