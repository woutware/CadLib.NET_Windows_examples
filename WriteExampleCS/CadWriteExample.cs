#region (C) Wout Ware 2005-2021
//
// File: CadWriteExample.cs
//
// (c) 2005-2021 Wout Ware All Rights Reserved.
//
#endregion

using System;

using WW;
using WW.Cad.IO;
using WW.Cad.Model;
using WW.Cad.Model.Entities;
using WW.Cad.Model.Tables;
using WW.Math;

namespace CadWriteExample
{
    class CadWriteExample
    {
        public static void Main(string[] args) {
            try {
                // For this application to work you will need a trial license.
                // Open File MyWWLicense.cs and follow the instructions on how to obtain and use a trial license.
                WW.MyWWLicense.Set();

                WriteExampleR12();
                WriteExampleR13();
                WriteExampleR14();
            } catch (Exception e) {
                Console.Error.WriteLine("Error occurred: " + e.Message);
                Environment.Exit(1);
            }
        }

        /// <summary>
        /// Example of how to create a line, circle, arc, dimension, text (DXF release 12).
        /// </summary>
        private static void WriteExampleR12() {
            DxfModel model = new DxfModel(DxfVersion.Dxf12);

            model.Entities.Add(new DxfText("Line, circle, arc, dimension, text (R12)", new Point3D(0, 18d, 0d), 1.5d));
            
            // Line.
            DxfLine line1 = new DxfLine(new Point3D(-20d, -4d, 3d), new Point3D(-11d, -3.9d, 3d));
            model.Entities.Add(line1);

            // Circle.
            DxfCircle circle = new DxfCircle(new Point3D(-20d, -4d, 3d), 9d);
            circle.Color = EntityColors.Green;
            model.Entities.Add(circle);
            
            // Invisible blue circle.
            DxfCircle circle2 = new DxfCircle(new Point3D(3d, -4d, 3d), 4d);
            circle2.Color = EntityColors.Blue;
            circle2.Visible = false;
            model.Entities.Add(circle2);
            
            // Extruded circle with line type.
            DxfLineType lineType = 
                new DxfLineType(
                    "SpecialLineType", 
                    "description", 
                    new double[] {0.5d, -0.3d, 0, -0.3d}
                );
            model.LineTypes.Add(lineType);
            DxfCircle circle3 = new DxfCircle(new Point3D(0d, -4d, 3d), 9d);
            circle3.Color = EntityColors.Red;
            circle3.LineType = lineType;
            circle3.Thickness = 0.4;
            model.Entities.Add(circle3);

            // Aligned dimension measuring diameter of circle above.
            DxfDimension.Aligned dimension = new DxfDimension.Aligned(model.CurrentDimensionStyle);
            dimension.ExtensionLine1StartPoint = new Point3D(-9d, -4d, 3d);
            dimension.ExtensionLine2StartPoint = new Point3D(9d, -4d, 3d);
            dimension.DimensionLineLocation = new Point3D(0d, -14d, 3d);
            dimension.DimensionStyleOverrides.TextHeight = 1d;
            dimension.DimensionStyleOverrides.ArrowSize = 1d;
            model.Entities.Add(dimension);

            // Create a new dimension style that shows feet/inches.
            DxfDimensionStyle alternativedimenstionStyle = new DxfDimensionStyle(model);
            alternativedimenstionStyle.Name = "Architectural";
            alternativedimenstionStyle.LinearUnitFormat = LinearUnitFormat.Architectural;
            alternativedimenstionStyle.ArrowSize = 1.5d;
            model.DimensionStyles.Add(alternativedimenstionStyle);

            // Aligned dimension, using feet/inches.
            dimension = new DxfDimension.Aligned(alternativedimenstionStyle);
            dimension.DimensionStyleOverrides.TextHeight = 1d;
            dimension.ExtensionLine1StartPoint = new Point3D(-9d, -14d, 3d);
            dimension.ExtensionLine2StartPoint = new Point3D(9d, -14d, 3d);
            dimension.DimensionLineLocation = new Point3D(0d, -16d, 3d);
            model.Entities.Add(dimension);

            // Arc.
            DxfArc arc = new DxfArc(new Point3D(20d, -4d, 3d), 9d, Math.PI * 0.2d, Math.PI * 1.7d);
            arc.Color = EntityColors.Blue;
            model.Entities.Add(arc);

            // Text.
            model.Entities.Add(new DxfText("Text", new Point3D(0d, 14d, 0d), 1d));
            
            // Extruded text.
            DxfText text2 = new DxfText("Extruded text", new Point3D(0d, 12d, 0d), 1d);
            text2.Thickness = 0.4d;
            model.Entities.Add(text2);
            
            // Text with custom text style.
            DxfTextStyle textStyle = new DxfTextStyle("MYSTYLE", "arial.ttf");
            model.TextStyles.Add(textStyle);
            DxfText text3 = new DxfText("Text in Arial font", new Point3D(0d, 10d, 0d), 1d);
            text3.Thickness = 0.4d;
            text3.Style = textStyle;
            model.Entities.Add(text3);

            model.ZoomExtents();

            DxfWriter.Write("CadWriteExample-R12-ascii.dxf", model, false);
            DxfWriter.Write("CadWriteExample-R12-bin.dxf", model, true);
        }
        
        /// <summary>
        /// Example of how to create blocks, inserts, multiline text (DXF release 13), 
        /// light weight polyline (DXF release 13).
        /// </summary>
        private static void WriteExampleR13() {
            DxfModel model = new DxfModel(DxfVersion.Dxf13);

            model.Entities.Add(new DxfText("Block, insert, multiline text, light weight polyline (R13)", new Point3D(0, 0.5d, 0d), 0.05d));
            
            DxfLayer layer1 = new DxfLayer("LAYER1");
            model.Layers.Add(layer1);
            
            DxfBlock block1 = new DxfBlock("ExampleBLOCK1");

            DxfText text1 = new DxfText("DxfText in block 1", Point3D.Zero, 0.1d);
            block1.Entities.Add(text1);

            DxfPolyline3D polyline1 = new DxfPolyline3D();
            polyline1.Vertices.AddRange(
                new DxfVertex3D[] {
                    new DxfVertex3D(-0.05d, 0.05d, 0d),
                    new DxfVertex3D(0d, -0.02d, 0d),
                    new DxfVertex3D(1.7d, -0.02d, 0d),
                    new DxfVertex3D(1.75d, 0.05d, 0d),
                    new DxfVertex3D(1.7d, 0.12d, 0d),
                    new DxfVertex3D(0d, 0.12d, 0d)
                }
            );
            polyline1.Closed = true;
            block1.Entities.Add(polyline1);

            model.Blocks.Add(block1);
            
            DxfInsert insert1 = new DxfInsert();
            insert1.Layer = layer1;
            insert1.Block = block1;
            
            model.Entities.Add(insert1);
            
            DxfLayer layer2 = new DxfLayer("LAYER2");
            layer2.Color = Colors.LightGreen;
            model.Layers.Add(layer2);
            
            DxfBlock block2 = new DxfBlock("ExampleBLOCK2");

            DxfMText mtext = new DxfMText(
                @"Multiline 1 (block color), \P\C001;Multiline 2 (red)", 
                new Point3D(0d, 0.3d, 0d), 
                0.03d
            );
            block2.Entities.Add(mtext);
            
            DxfPolyline3D polyline2 = new DxfPolyline3D();
            polyline2.Vertices.AddRange(
                new DxfVertex3D[] {
                    new DxfVertex3D(-0.05d, 0.25d, 0d),
                    new DxfVertex3D(0d, 0.18d, 0d),
                    new DxfVertex3D(1.7d, 0.18d, 0d),
                    new DxfVertex3D(1.75d, 0.25d, 0d),
                    new DxfVertex3D(1.7d, 0.32d, 0d),
                    new DxfVertex3D(0d, 0.32d, 0d)
                }
            );
            polyline2.Closed = true;
            block2.Entities.Add(polyline2);

            model.Blocks.Add(block2);
            
            DxfInsert insert2 = new DxfInsert();
            insert2.Color = EntityColors.ByLayer;
            insert2.Layer = layer2;
            insert2.Block = block2;
            insert2.RowCount = 3;
            insert2.RowSpacing = 0.3;
            insert2.ColumnCount = 2;
            insert2.ColumnSpacing = 1.8;
            
            model.Entities.Add(insert2);

            // Light weight (2D) polyline: box with 2 rounded sides.
            DxfLwPolyline lwPolyline = new DxfLwPolyline();
            lwPolyline.Vertices.AddRange(
                new DxfLwPolyline.Vertex[] {
                    new DxfLwPolyline.Vertex(0d, -0.52d),
                    new DxfLwPolyline.Vertex(1.7d, -0.52d, 0d, 0d, 1d), // start of right rounded side.
                    new DxfLwPolyline.Vertex(1.7d, -0.38d),
                    new DxfLwPolyline.Vertex(0d, -0.38d, 0d, 0d, 1d) // start of left rounded side.
                }
            );
            lwPolyline.Closed = true;
            lwPolyline.Color = EntityColors.Blue;
            model.Entities.Add(lwPolyline);

            model.ZoomExtents();

            DxfWriter.Write("CadWriteExample-R13-ascii.dxf", model, false);
            DxfWriter.Write("CadWriteExample-R13-bin.dxf", model, true);
        }

        /// <summary>
        /// Example of how to create a hatch (DXF release 14).
        /// </summary>
        private static void WriteExampleR14() {
            DxfModel model = new DxfModel(DxfVersion.Dxf14);

            model.Entities.Add(new DxfText("Hatch bounded by multiple boundary paths (R14)", new Point3D(0, 1.5d, 0d), 0.1d));
            
            // Create a single hatch bounded by multiple boundary paths.
            DxfHatch hatch = new DxfHatch();
            hatch.Color = EntityColors.Green;

            // A boundary path bounded by lines.
            DxfHatch.BoundaryPath boundaryPath1 = new DxfHatch.BoundaryPath();
            boundaryPath1.Type = BoundaryPathType.None;
            hatch.BoundaryPaths.Add(boundaryPath1);
            boundaryPath1.Edges.Add(new DxfHatch.BoundaryPath.LineEdge(new Point2D(0, 0), new Point2D(1, 0)));
            boundaryPath1.Edges.Add(new DxfHatch.BoundaryPath.LineEdge(new Point2D(1, 0), new Point2D(1, 1)));
            boundaryPath1.Edges.Add(new DxfHatch.BoundaryPath.LineEdge(new Point2D(1, 1), new Point2D(0, 1)));
            boundaryPath1.Edges.Add(new DxfHatch.BoundaryPath.LineEdge(new Point2D(0, 1), new Point2D(0, 0)));

            // A boundary path bounded by a polyline.
            DxfHatch.BoundaryPath boundaryPath2 = new DxfHatch.BoundaryPath();
            boundaryPath2.Type = BoundaryPathType.Polyline;
            hatch.BoundaryPaths.Add(boundaryPath2);
            boundaryPath2.PolylineData =
                new DxfHatch.BoundaryPath.Polyline(
                    new DxfHatch.BoundaryPath.Polyline.Vertex[] {
                        new DxfHatch.BoundaryPath.Polyline.Vertex(0.5, -0.5),
                        new DxfHatch.BoundaryPath.Polyline.Vertex(0.5, 0.5),
                        new DxfHatch.BoundaryPath.Polyline.Vertex(1.5, 0.5),
                        new DxfHatch.BoundaryPath.Polyline.Vertex(1.5, 0-.25),
                        new DxfHatch.BoundaryPath.Polyline.Vertex(0.75, -0.25),
                        new DxfHatch.BoundaryPath.Polyline.Vertex(0.75, 0.25),
                        new DxfHatch.BoundaryPath.Polyline.Vertex(1.25, 0.25),
                        new DxfHatch.BoundaryPath.Polyline.Vertex(1.25, -0.5)
                    }
                );
            boundaryPath2.PolylineData.Closed = true;

            // A boundary path bounded by an ellipse.
            DxfHatch.BoundaryPath boundaryPath3 = new DxfHatch.BoundaryPath();
            boundaryPath3.Type = BoundaryPathType.None;
            hatch.BoundaryPaths.Add(boundaryPath3);
            DxfHatch.BoundaryPath.EllipseEdge edge = new DxfHatch.BoundaryPath.EllipseEdge();
            edge.CounterClockWise = true;
            edge.Center = new Point2D(2, 1);
            edge.MajorAxisEndPoint = new Vector2D(0.4d, -0.2d);
            edge.MinorToMajorRatio = 0.7;
            boundaryPath3.Edges.Add(edge);

            // A boundary path bounded by lines and an arc.
            DxfHatch.BoundaryPath boundaryPath4 = new DxfHatch.BoundaryPath();
            boundaryPath4.Type = BoundaryPathType.Outermost;
            hatch.BoundaryPaths.Add(boundaryPath4);
            DxfHatch.BoundaryPath.ArcEdge arcEdge = new DxfHatch.BoundaryPath.ArcEdge();
            arcEdge.Center = new Point2D(3d, 0d);
            arcEdge.Radius = 0.5d;
            arcEdge.StartAngle = 0;
            arcEdge.EndAngle = Math.PI / 2d;
            arcEdge.CounterClockWise = true;
            boundaryPath4.Edges.Add(arcEdge);
            boundaryPath4.Edges.Add(new DxfHatch.BoundaryPath.LineEdge(new Point2D(3d, 0.5d), new Point2D(2.5d, 0d)));
            boundaryPath4.Edges.Add(new DxfHatch.BoundaryPath.LineEdge(new Point2D(2.5d, 0d), new Point2D(3d, -0.5d)));
            boundaryPath4.Edges.Add(new DxfHatch.BoundaryPath.LineEdge(new Point2D(3d, -0.5d), new Point2D(3.5d, 0d)));

            // Define the hatch fill pattern.
            DxfPattern pattern = new DxfPattern();
            DxfPattern.Line patternLine = new DxfPattern.Line();
            pattern.Lines.Add(patternLine);
            patternLine.Angle = Math.PI / 4d;
            patternLine.Offset = new Vector2D(0.02, -0.01d);
            patternLine.DashLengths.Add(0.02d);
            patternLine.DashLengths.Add(-0.01d);
            patternLine.DashLengths.Add(0d);
            patternLine.DashLengths.Add(-0.01d);
            hatch.Pattern = pattern;
            
            model.Entities.Add(hatch);

            model.ZoomExtents();
            
            DxfWriter.Write("CadWriteExample-R14-ascii.dxf", model, false);
            DxfWriter.Write("CadWriteExample-R14-bin.dxf", model, true);
        }
    }
}
