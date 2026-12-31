#region (C) Wout Ware 2005-2026
//
// File: ExportExample.cs
//
// (c) 2005-2026 Wout Ware All Rights Reserved.
//
#endregion
using System;
using System.Drawing;
using System.IO;

using WW.Cad.Drawing;
using WW.Cad.Drawing.GDI;
using WW.Cad.Drawing.Wireframe;
using WW.Cad.IO;
using WW.Cad.Model;
using WW.Cad.Model.Objects;
using WW.Math;

namespace ExportExampleCS
{
    class ExportExample
    {
        public static void Main(string[] args)
        {
            if (args.Length != 2) {
                Console.WriteLine("Usage: ExportExample [png|tiff|jpeg|bmp|gif] <DXF or DWG file>");
                Environment.Exit(0);
            }
            string format = args[0];
            string filename = args[1];

            // Open File MyWWLicense.cs and follow the instructions on how to obtain and use a trial license.
            WW.MyWWLicense.Set();

            DxfModel model = null;
            try {
                model = CadReader.Read(filename);
            } catch (Exception e) {
                Console.Error.WriteLine("Error occurred: " + e.Message);
                Environment.Exit(1);
            }
            string outfile = Path.GetFileNameWithoutExtension(Path.GetFullPath(filename));
            Stream stream;
            GraphicsConfig graphicsConfig = GraphicsConfig.AcadLikeWithBlackBackground;
            Size maxSize = new Size(500, 500);

			DxfLayout layout;
			if (model.ActiveLayout is null || model.Header.ShowModelSpace) {
				layout = model.ModelLayout;
			} else {
				layout = model.ActiveLayout;
			}
			Bitmap bitmap;
#if USE_LEGACY_RENDERING
            if (layout.PaperSpace) {
                bitmap = ImageExporter.CreateAutoSizedBitmap(
                    model,
					layout,
					null,
                    Matrix4D.Identity,
					graphicsConfig,
                    maxSize
                );
            } else {
                bitmap = ImageExporter.CreateAutoSizedBitmap(
                    model,
                    Matrix4D.Identity,
                    graphicsConfig,
                    maxSize
                );
            }
#else
            DrawableStore drawableStore = new DrawableStore();
            IDrawable drawable;
            if (layout.PaperSpace) {
                drawable = DrawableUtil.CreateDrawables(drawableStore, graphicsConfig, model, layout);
            } else {
                drawable = DrawableUtil.CreateDrawables(drawableStore, graphicsConfig, model, Matrix4D.Identity);
            }
            var drawContext = new DrawableDrawContext(model, layout, graphicsConfig);
            var drawableInstance = DrawableUtil.CreateDrawableInstance(drawContext, drawable);
            bitmap = ImageExporterV2.CreateAutoSizedBitmap(
                model, 
                layout, 
                drawable, 
                drawableInstance, 
                graphicsConfig, 
                Matrix4D.Identity, 
                maxSize
            );
#endif
            switch (format) {
				case "bmp":
					using (stream = File.Create(outfile + ".bmp")) {
						ImageExporter.EncodeImageToBmp(bitmap, stream);
					}
					break;
				case "gif":
					using (stream = File.Create(outfile + ".gif")) {
						ImageExporter.EncodeImageToGif(bitmap, stream);
					}
					break;
				case "tiff":
					using (stream = File.Create(outfile + ".tiff")) {
						ImageExporter.EncodeImageToTiff(bitmap, stream);
					}
					break;
				case "png":
					using (stream = File.Create(outfile + ".png")) {
						ImageExporter.EncodeImageToPng(bitmap, stream);
					}
					break;
				case "jpg":
					using (stream = File.Create(outfile + ".jpg")) {
						ImageExporter.EncodeImageToJpeg(bitmap, stream);
					}
					break;
				default:
					Console.WriteLine("Unknown format " + format + ".");
					break;
			}
        }
    }
}
