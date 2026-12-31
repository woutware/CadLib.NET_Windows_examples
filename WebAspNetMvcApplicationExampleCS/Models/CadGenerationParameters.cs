using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;

using WW.Cad.Drawing;
using WW.Cad.IO;
using WW.Cad.Model;
using WW.Cad.Model.Entities;
using WW.Math;

namespace WebAspNetMvcApplicationExampleCS.Models {
    public class CadGenerationParameters {
        public double Width { get; set; } = 15;
        public double Height { get; set; } = 12;
        
        public string WidthString { get { return Width.ToString(CultureInfo.InvariantCulture); } }
        public string HeightString { get { return Height.ToString(CultureInfo.InvariantCulture); } }

        /// <summary>
        /// This generates an image directly and returns the PNG encoded image, encoded as a base64 string
        /// that can be used in the html img src tag.
        /// Modern browsers support image embedding.
        /// </summary>
        public string GetEncodedImageData() {
            DxfModel model = CreateCadDrawing(Width, Height);
            using (Bitmap bitmap = ImageExporter.CreateAutoSizedBitmap(
                model,
                Matrix4D.Identity,
                GraphicsConfig.AcadLikeWithWhiteBackground,
                SmoothingMode.HighQuality,
                new Size(500, 400)
            )) {
                using (MemoryStream ms = new MemoryStream()) {
                    // Save the image as PNG to a memory stream and encode it into a base64 string that can be used in the html img src tag.
                    bitmap.Save(ms, ImageFormat.Png);
                    string imageBase64 = Convert.ToBase64String(ms.ToArray());
                    string imageData = string.Format("data:image/png;base64,{0}", imageBase64);
                    return imageData;
                }
            }
        }

        /// <summary>
        /// Creates a simple CAD drawing with a rectangle and 2 dimensions.
        /// </summary>
        public static DxfModel CreateCadDrawing(double width, double height) {
            DxfModel model = new DxfModel();

            // Create a rectangle.
            DxfLwPolyline polyline = new DxfLwPolyline(
                new Point2D(0, 0),
                new Point2D(width, 0),
                new Point2D(width, height),
                new Point2D(0, height)
            );
            polyline.Color = EntityColors.Green;
            polyline.Closed = true;
            model.Entities.Add(polyline);

            double textHeight = System.Math.Max(width, height) / 10;

            model.CurrentDimensionStyle.TextHeight = textHeight;
            model.CurrentDimensionStyle.DecimalPlaces = 1;
            model.CurrentDimensionStyle.ArrowSize = textHeight;
            model.CurrentDimensionStyle.ExtensionLineColor = Colors.Gray;

            // Add dimensions.
            DxfDimension.Aligned dimension1 = new DxfDimension.Aligned(model.CurrentDimensionStyle);
            dimension1.DimensionLineLocation = new Point3D(width + 5 * textHeight, height / 2, 0);
            dimension1.ExtensionLine1StartPoint = new Point3D(width, 0, 0);
            dimension1.ExtensionLine2StartPoint = new Point3D(width, height, 0);
            model.Entities.Add(dimension1);

            DxfDimension.Aligned dimension2 = new DxfDimension.Aligned(model.CurrentDimensionStyle);
            dimension2.DimensionLineLocation = new Point3D(width / 2, height + 2 * textHeight, 0);
            dimension2.ExtensionLine1StartPoint = new Point3D(0, height, 0);
            dimension2.ExtensionLine2StartPoint = new Point3D(width, height, 0);
            model.Entities.Add(dimension2);

            return model;
        }
    }
}
