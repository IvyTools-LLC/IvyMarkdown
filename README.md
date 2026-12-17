# IvyMarkdown

Convert a PDF to Markdown on your own machine using IvyPdf and Layout. Tables become Markdown tables, and headings and paragraphs follow the document's reading order. There is no server or upload step.

IvyMarkdown is free to use for development, testing and evaluation. Production use requires an appropriate IvyPdf license. There is no activation, license key or license prompt. All license categories have the same functionality. See the repository's [license terms](../../../PdfPreview/LICENSE.txt).

## Run from source

Install the .NET 8 SDK, clone this repository, then run these commands from this directory:

```sh
dotnet run --project src -c Release -- samples/example.pdf report.md
dotnet run --project src -c Release -- samples/example.pdf --stdout
```

The sample is a fictional quarterly report. [example.md](samples/example.md) is the output from [example.pdf](samples/example.pdf), so you can see what the tool produces before trying your own document.

Without an output path, `report.pdf` produces `report.md` alongside it. Existing output files are replaced after conversion succeeds. `--stdout` writes only Markdown to standard output; progress and errors go to standard error. Quote paths containing spaces.

```sh
ivymarkdown report.pdf report.md --pages 1,3-5
ivymarkdown report.pdf --stdout --remove-header-footer
ivymarkdown scanned.pdf scanned.md --ocr pages
```

`--pages` selects physical pages, starting at 1. Layout still analyzes the whole document so it can recognize running headers and table continuations. `--remove-header-footer` removes detected running page furniture; it keeps section headings.

Text extraction is the default. Use `--ocr pages` for scans, outlined lettering or a badly damaged text layer. This replaces the selected pages' text with OCR results. `--ocr images` instead recognizes embedded images that do not overlap existing text. OCR models are bundled and run offline; recognition can make mistakes, so check important figures against the PDF. English uses the bundled model. Custom OCR model selection is available through the reader API rather than this small command-line interface.

Exit codes are 0 for success, 2 for invalid arguments/pages, 3 for input/output errors and 4 for conversion failures. Encrypted PDFs requiring a password are not supported by this command. A PDF without extractable text produces an error suggesting page OCR.

## Build and package

The example currently builds against the repository projects by default. You can also build against the stable IvyPdf.Layout package:

```sh
dotnet build src -c Release -p:UseRepositoryProjects=false -p:IvyPdfPackageVersion=1.71.0
```

Replace `VERSION` with that package version. No unreleased package version is assumed or downloaded automatically.

Run the focused tests with `dotnet test tests -c Release`. The integration test uses the real Layout models and checks the sample output. Build a .NET global-tool package or a self-contained executable with PowerShell 7:

```powershell
./build.ps1 -Mode Tool
./build.ps1 -Mode Publish -Runtime win-x64
./build.ps1 -Mode Publish -Runtime linux-x64
```

Outputs go into `artifacts/`. These commands only build local files; they do not publish a release. Install the local tool package using:

```sh
dotnet tool install --global IvyMarkdown --version 1.71.0-preview.1 --add-source ./artifacts/packages
ivymarkdown --help
```

The global tool needs .NET 8. Self-contained builds include the runtime. Keep the complete publish directory together: native rendering/inference libraries, OCR resources and `layout-models` are needed at runtime. Trimming, Native AOT and single-file publishing are intentionally disabled. Linux support requires a compatible .NET/Skia/ONNX runtime environment; validate a published build on your target distribution before deployment.

## How it works

The implementation reads the PDF with `IvyDocumentReader.ReadPdf`, creates a `PdfParser`, builds Layout with its bundled models and calls `parser.ToMarkdown`. The document is disposed after conversion; `PdfParser` itself is not disposable. Export respects the header/footer filter and selected pages. No templates, editor, experimental table engines or web services are involved.
