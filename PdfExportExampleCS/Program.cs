using System;
using System.Drawing.Printing;

using WW;
using WW.Cad.Drawing;
using WW.Drawing;

namespace PdfExportExample {
    /// <summary>
    /// This is a sample application showing how to convert an AutoCAD drawing to PDF.
    /// </summary>
    class Program {
        static void Main(string[] args) {
            // For this application to work you will need a trial license.
            // Open File MyWWLicense.cs and follow the instructions on how to obtain and use a trial license.
            WW.MyWWLicense.Set();

            if (args == null || args.Length != 1) {
                Console.WriteLine("Usage: PdfExportExample <DWG or DWG filename>");
                return;
            }

            PlotOptions options = new PlotOptions {
                ModelSpacePaperSize = PaperSizes.GetPaperSize(PaperKind.A4)
            };
            options.GraphicsConfig.TryDrawingTextAsText = true;

            bool useLegacyExporter = false;

            if (useLegacyExporter) {
                WW.Cad.Examples.PdfExporterExample.ExportToPdf(args[0]);
            } else {
                // This V2 PDF exporter is newer, but the classic exporter is more tried and true.
                WW.Cad.Examples.PdfExporterExampleV2.ExportToPdf(args[0]);
            }
        }
    }
}
