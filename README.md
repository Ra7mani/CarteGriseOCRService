# CarteGrise OCR Service

A .NET 9 Web API that extracts structured data from vehicle registration certificate images
using **Azure AI Vision** (Computer Vision Read API) and ImageSharp.

**Supported document types:**
- French *carte grise*
- Tunisian *Certificat d'Immatriculation* (bilingual Arabic/French)

---

## Prerequisites

| Requirement | Version / Note |
|---|---|
| [.NET SDK](https://dotnet.microsoft.com/download) | 9.0 or later |
| Azure subscription | Free account works (F0 tier) |
| Azure Computer Vision resource | See setup below |

No local Tesseract language files are needed.

---

## Setup

### 1. Clone / open the project

```bash
cd CarteGriseOCRService
```

### 2. Azure AI Vision Setup

1. Go to [portal.azure.com](https://portal.azure.com)
2. Click **Create a resource** → search **Computer Vision** → **Create**
3. Choose your subscription, resource group, region, and name
4. Select pricing tier **F0** (Free — 5 000 transactions/month)
5. Review + Create → **Create**
6. Once deployed, open the resource → **Keys and Endpoint** (left menu)
7. Copy **Key 1** and the **Endpoint** URL

### 3. Configure appsettings.json

Paste your credentials into `CarteGriseOCRService/appsettings.json`:

```json
{
  "Azure": {
    "ComputerVision": {
      "Endpoint": "https://your-resource.cognitiveservices.azure.com/",
      "ApiKey":   "your-key-1-here"
    }
  }
}
```

> **Security:** Do not commit real keys to source control. Use environment variables
> or [.NET User Secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets) for local development.

### 4. Restore NuGet packages

```bash
dotnet restore
```

### 5. Run the API

```bash
dotnet run --project CarteGriseOCRService
```

The Swagger UI is available at <http://localhost:5000> (root URL).

---

## Usage

### POST `/api/cartegrise/extract`

Upload a registration certificate image and receive structured JSON data.

**Accepted formats:** `image/jpeg`, `image/png`, `image/bmp`  
**Maximum file size:** 10 MB

#### curl example

```bash
curl -X POST http://localhost:5000/api/cartegrise/extract \
  -F "file=@carte_grise.jpg"
```

#### Example response — French carte grise

```json
{
  "data": {
    "numeroImmatriculation": "AB-123-CD",
    "datePremiereImmatriculation": "2018-03-15T00:00:00",
    "nomProprietaire": "DUPONT",
    "prenom": "Jean",
    "adresse": "12 RUE DE LA PAIX 75001 PARIS",
    "marqueVehicule": "RENAULT",
    "typeVariante": "M10RENS3A",
    "denomination": "CLIO",
    "numeroVIN": "VF1RJA00061234567",
    "typeCarburant": "GO",
    "nombreCylindres": 4,
    "couleurVehicule": "GRIS",
    "nombrePlaces": 5,
    "poidsTotalCharge": 1550.0,
    "numeroCIN": null,
    "typeConstructeur": null,
    "numeroSerie": null,
    "rawNomComplet": null,
    "confidenceScore": 77.78
  },
  "rawText": "A: AB-123-CD\nB: 15/03/2018\n...",
  "processingTimeMs": 850
}
```

#### Example response — Tunisian certificat d'immatriculation

```json
{
  "data": {
    "numeroImmatriculation": "4135 تونس 59",
    "datePremiereImmatriculation": "2012-06-15T00:00:00",
    "nomProprietaire": "محمد بن سالم",
    "prenom": null,
    "adresse": "شارع الحبيب بورقيبة تونس",
    "marqueVehicule": "RENAULT",
    "typeVariante": null,
    "denomination": null,
    "numeroVIN": "VF1BZAP0547197859",
    "typeCarburant": null,
    "nombreCylindres": null,
    "couleurVehicule": null,
    "nombrePlaces": null,
    "poidsTotalCharge": null,
    "numeroCIN": "2945344",
    "typeConstructeur": "BZAP05",
    "numeroSerie": "VF1BZAP0547197859",
    "rawNomComplet": "محمد بن سالم",
    "confidenceScore": 50.0
  },
  "rawText": "...",
  "processingTimeMs": 1200
}
```

#### HTTP status codes

| Code | Meaning |
|------|---------|
| 200  | Extraction successful |
| 400  | Invalid or missing file |
| 422  | OCR or parsing failure |
| 500  | Unexpected server error |

---

## Configuration (`appsettings.json`)

```json
{
  "Azure": {
    "ComputerVision": {
      "Endpoint": "https://your-resource.cognitiveservices.azure.com/",
      "ApiKey":   "your-key-here"
    }
  }
}
```

---

## Project structure

```
CarteGriseOCRService/
├── Controllers/
│   └── CarteGriseController.cs
├── Models/
│   └── CarteGriseDto.cs              (18 fields — French + Tunisia-specific)
├── Services/
│   ├── ImagePreprocessingService.cs
│   ├── AzureVisionOcrService.cs      (Azure AI Vision Read API)
│   └── CarteGriseParserService.cs    (bilingual regex patterns)
├── appsettings.json
└── Program.cs
```
