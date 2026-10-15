# tessdata — trained data for Tesseract OCR

This folder must contain the Tesseract trained-data file for the French language before
the application can start.

## Steps

1. Download **`fra.traineddata`** from the official Tesseract repository:

   <https://github.com/tesseract-ocr/tessdata>

   Direct link (tessdata_best, recommended for documents):
   <https://github.com/tesseract-ocr/tessdata_best/raw/main/fra.traineddata>

2. Place the downloaded file in **this folder** (`tessdata/`):

   ```
   CarteGriseOCRService/
   └── tessdata/
       ├── fra.traineddata   ← put it here
       └── PLACE_TRAINEDDATA_HERE.md
   ```

3. Run the application:

   ```bash
   dotnet run
   ```

The application will throw a clear `InvalidOperationException` with setup instructions
if the file is still missing when it starts up.
