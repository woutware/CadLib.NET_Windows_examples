'
' File: DxfWriteExample.vb
'
' (c) 2005-2006 Wout Ware All Rights Reserved.
'
Imports System

Imports WW
Imports WW.Math
Imports WW.Cad.IO
Imports WW.Cad.Model
Imports WW.Cad.Model.Entities
Imports WW.Cad.Model.Tables

Namespace DxfWriteExample
    Class CadWriteExample
        Public Shared Sub Main(ByVal args() As String)
            Try
                ' For this application to work you will need a trial license.
                ' Open File MyWWLicense.cs and follow the instructions on how to obtain and use a trial license.
                WW.MyWWLicense.SetLicense()

                WriteExampleR12()
                WriteExampleR13()
                WriteExampleR14()
            Catch e As Exception
                Console.Error.WriteLine(("Error occurred: " + e.Message))
                Environment.Exit(1)
            End Try
        End Sub

        ' <summary>
        ' Example of how to create a line, circle, arc, dimension, text (DXF release 12).
        ' </summary>
        Private Shared Sub WriteExampleR12()
            Dim model As DxfModel = New DxfModel(DxfVersion.Dxf12)
            model.Entities.Add(New DxfText("Line, circle, arc, dimension, text (R12)", New Point3D(0D, 18D, 0D), 1.5D))

            ' Line.
            Dim line1 As DxfLine = New DxfLine(New Point3D(-20D, -4D, 3D), New Point3D(-11D, -4D, 3D))
            model.Entities.Add(line1)

            ' Circle.
            Dim circle As DxfCircle = New DxfCircle(New Point3D(-20D, -4D, 3D), 9D)
            circle.Color = EntityColors.Green
            model.Entities.Add(circle)

            ' Invisible blue circle.
            Dim circle2 As DxfCircle = New DxfCircle(New Point3D(3D, -4D, 3D), 4D)
            circle2.Color = EntityColors.Blue
            circle2.Visible = False
            model.Entities.Add(circle2)

            ' Extruded circle with line type.
            Dim lineType As DxfLineType =
                New DxfLineType(
                    "SpecialLineType",
                    "description",
                    New Double() {0.5D, -0.3D, 0, -0.3D}
                )
            model.LineTypes.Add(lineType)
            Dim circle3 As DxfCircle = New DxfCircle(New Point3D(0D, -4D, 3D), 9D)
            circle3.Color = EntityColors.Red
            circle3.LineType = lineType
            circle3.Thickness = 0.4
            model.Entities.Add(circle3)

            ' Aligned dimension measuring diameter of circle above.
            Dim dimension As DxfDimension.Aligned = New DxfDimension.Aligned(model.CurrentDimensionStyle)
            dimension.ExtensionLine1StartPoint = New Point3D(-9D, -4D, 3D)
            dimension.ExtensionLine2StartPoint = New Point3D(9D, -4D, 3D)
            dimension.DimensionLineLocation = New Point3D(8D, -14D, 3D)
            dimension.DimensionStyleOverrides.TextHeight = 1D
            dimension.DimensionStyleOverrides.ArrowSize = 1D
            model.Entities.Add(dimension)

            ' Create a new dimension style that shows feet/inches.
            Dim alternativedimenstionStyle As DxfDimensionStyle = New DxfDimensionStyle(model)
            alternativedimenstionStyle.Name = "Architectural"
            alternativedimenstionStyle.LinearUnitFormat = LinearUnitFormat.Architectural
            alternativedimenstionStyle.ArrowSize = 1.5D
            model.DimensionStyles.Add(alternativedimenstionStyle)

            ' Aligned dimension, using feet/inches.
            dimension = New DxfDimension.Aligned(alternativedimenstionStyle)
            dimension.DimensionStyleOverrides.TextHeight = 1D
            dimension.ExtensionLine1StartPoint = New Point3D(-9D, -14D, 3D)
            dimension.ExtensionLine2StartPoint = New Point3D(9D, -14D, 3D)
            dimension.DimensionLineLocation = New Point3D(0D, -16D, 3D)
            model.Entities.Add(dimension)

            ' Arc.
            Dim arc As DxfArc = New DxfArc(New Point3D(20D, -4D, 3D), 9D, Math.PI * 0.2D, Math.PI * 1.7D)
            arc.Color = EntityColors.Blue
            model.Entities.Add(arc)

            ' Text.
            model.Entities.Add(New DxfText("Text", New Point3D(0D, 14D, 0D), 1D))

            ' Extruded text.
            Dim text2 As DxfText = New DxfText("Extruded text", New Point3D(0D, 12D, 0D), 1D)
            model.Entities.Add(text2)

            ' Text with custom text style.
            Dim textStyle As DxfTextStyle = New DxfTextStyle("MYSTYLE", "arial.ttf")
            model.TextStyles.Add(textStyle)
            Dim text3 As DxfText = New DxfText("Text in Arial font", New Point3D(0D, 10D, 0D), 1D)
            text3.Style = textStyle
            model.Entities.Add(text3)

            model.ZoomExtents()

            DxfWriter.Write("DxfWriteExample-R12-ascii.dxf", model, False)
            DxfWriter.Write("DxfWriteExample-R12-bin.dxf", model, True)
        End Sub

        ' <summary>
        ' Example of how to create blocks, inserts, multiline text (DXF release 13), 
        ' light weight polyline (DXF release 13).
        ' </summary>
        Private Shared Sub WriteExampleR13()
            Dim model As DxfModel = New DxfModel(DxfVersion.Dxf13)

            model.Entities.Add(New DxfText("Block, insert, multiline text, light weight polyline (R13)", New Point3D(0, 0.5D, 0D), 0.05D))

            Dim layer1 As DxfLayer = New DxfLayer("LAYER1")
            model.Layers.Add(layer1)

            Dim block1 As DxfBlock = New DxfBlock("ExampleBLOCK1")
            Dim text1 As DxfText = New DxfText("DxfText in block 1", Point3D.Zero, 0.1D)
            block1.Entities.Add(text1)

            Dim polyline1 As DxfPolyline3D = New DxfPolyline3D
            polyline1.Vertices.AddRange(
                New DxfVertex3D() {
                    New DxfVertex3D(-0.05D, 0.05D, 0D),
                    New DxfVertex3D(0D, -0.02D, 0D),
                    New DxfVertex3D(1.7D, -0.02D, 0D),
                    New DxfVertex3D(1.75D, 0.05D, 0D),
                    New DxfVertex3D(1.7D, 0.12D, 0D),
                    New DxfVertex3D(0D, 0.12D, 0D)
                })
            polyline1.Closed = True
            block1.Entities.Add(polyline1)
            model.Blocks.Add(block1)

            Dim insert1 As DxfInsert = New DxfInsert
            insert1.Layer = layer1
            insert1.Block = block1
            model.Entities.Add(insert1)

            Dim layer2 As DxfLayer = New DxfLayer("LAYER2")
            layer2.Color = Colors.LightGreen
            model.Layers.Add(layer2)

            Dim block2 As DxfBlock = New DxfBlock("ExampleBLOCK2")
            Dim mtext As DxfMText = New DxfMText("Multiline 1 (block color), \P\C001;Multiline 2 (red)", New Point3D(0D, 0.3D, 0D), 0.03D)
            block2.Entities.Add(mtext)
            Dim polyline2 As DxfPolyline3D = New DxfPolyline3D
            polyline2.Vertices.AddRange(New DxfVertex3D() {New DxfVertex3D(-0.05D, 0.25D, 0D), New DxfVertex3D(0D, 0.18D, 0D), New DxfVertex3D(1.7D, 0.18D, 0D), New DxfVertex3D(1.75D, 0.25D, 0D), New DxfVertex3D(1.7D, 0.32D, 0D), New DxfVertex3D(0D, 0.32D, 0D)})
            polyline2.Closed = True
            block2.Entities.Add(polyline2)
            model.Blocks.Add(block2)

            Dim insert2 As DxfInsert = New DxfInsert
            insert2.Color = EntityColors.ByLayer
            insert2.Layer = layer2
            insert2.Block = block2
            insert2.RowCount = 3
            insert2.RowSpacing = 0.3
            insert2.ColumnCount = 2
            insert2.ColumnSpacing = 1.8
            model.Entities.Add(insert2)

            ' Light weight (2D) polyline: box with 2 rounded sides (defined by second and last vertex).
            Dim lwPolyline As DxfLwPolyline = New DxfLwPolyline
            lwPolyline.Vertices.AddRange(
                New DxfLwPolyline.Vertex() {
                    New DxfLwPolyline.Vertex(0D, -0.52D),
                    New DxfLwPolyline.Vertex(1.7D, -0.52D, 0D, 0D, 1D),
                    New DxfLwPolyline.Vertex(1.7D, -0.38D),
                    New DxfLwPolyline.Vertex(0D, -0.38D, 0D, 0D, 1D)
                })
            lwPolyline.Closed = True
            lwPolyline.Color = EntityColors.Blue
            model.Entities.Add(lwPolyline)

            model.ZoomExtents()

            DxfWriter.Write("DxfWriteExample-R13-ascii.dxf", model, False)
            DxfWriter.Write("DxfWriteExample-R13-bin.dxf", model, True)
        End Sub

        ' <summary>
        ' Example of how to create a hatch (DXF release 14).
        ' </summary>
        Private Shared Sub WriteExampleR14()
            Dim model As DxfModel = New DxfModel(DxfVersion.Dxf14)
            model.Entities.Add(New DxfText("Hatch bounded by multiple boundary paths (R14)", New Point3D(0, 1.5D, 0D), 0.1D))

            ' Create a single hatch bounded by multiple boundary paths.
            Dim hatch As DxfHatch = New DxfHatch
            hatch.Color = EntityColors.Green

            ' A boundary path bounded by lines.
            Dim boundaryPath1 As DxfHatch.BoundaryPath = New DxfHatch.BoundaryPath
            boundaryPath1.Type = BoundaryPathType.None
            hatch.BoundaryPaths.Add(boundaryPath1)
            boundaryPath1.Edges.Add(New DxfHatch.BoundaryPath.LineEdge(New Point2D(0, 0), New Point2D(1, 0)))
            boundaryPath1.Edges.Add(New DxfHatch.BoundaryPath.LineEdge(New Point2D(1, 0), New Point2D(1, 1)))
            boundaryPath1.Edges.Add(New DxfHatch.BoundaryPath.LineEdge(New Point2D(1, 1), New Point2D(0, 1)))
            boundaryPath1.Edges.Add(New DxfHatch.BoundaryPath.LineEdge(New Point2D(0, 1), New Point2D(0, 0)))

            ' A boundary path bounded by a polyline.
            Dim boundaryPath2 As DxfHatch.BoundaryPath = New DxfHatch.BoundaryPath
            boundaryPath2.Type = BoundaryPathType.Polyline
            hatch.BoundaryPaths.Add(boundaryPath2)
            boundaryPath2.PolylineData =
                New DxfHatch.BoundaryPath.Polyline(
                    New DxfHatch.BoundaryPath.Polyline.Vertex() {
                        New DxfHatch.BoundaryPath.Polyline.Vertex(0.5, -0.5),
                        New DxfHatch.BoundaryPath.Polyline.Vertex(0.5, 0.5),
                        New DxfHatch.BoundaryPath.Polyline.Vertex(1.5, 0.5),
                        New DxfHatch.BoundaryPath.Polyline.Vertex(1.5, -0.25),
                        New DxfHatch.BoundaryPath.Polyline.Vertex(0.75, -0.25),
                        New DxfHatch.BoundaryPath.Polyline.Vertex(0.75, 0.25),
                        New DxfHatch.BoundaryPath.Polyline.Vertex(1.25, 0.25),
                        New DxfHatch.BoundaryPath.Polyline.Vertex(1.25, -0.5)
                    })
            boundaryPath2.PolylineData.Closed = True

            ' A boundary path bounded by an ellipse.
            Dim boundaryPath3 As DxfHatch.BoundaryPath = New DxfHatch.BoundaryPath
            boundaryPath3.Type = BoundaryPathType.None
            hatch.BoundaryPaths.Add(boundaryPath3)
            Dim edge As DxfHatch.BoundaryPath.EllipseEdge = New DxfHatch.BoundaryPath.EllipseEdge
            edge.CounterClockWise = True
            edge.Center = New Point2D(2, 1)
            edge.MajorAxisEndPoint = New Vector2D(0.4D, -0.2D)
            edge.MinorToMajorRatio = 0.7
            boundaryPath3.Edges.Add(edge)

            ' A boundary path bounded by lines and an arc.
            Dim boundaryPath4 As DxfHatch.BoundaryPath = New DxfHatch.BoundaryPath
            boundaryPath4.Type = BoundaryPathType.Outermost
            hatch.BoundaryPaths.Add(boundaryPath4)
            Dim arcEdge As DxfHatch.BoundaryPath.ArcEdge = New DxfHatch.BoundaryPath.ArcEdge
            arcEdge.Center = New Point2D(3, 0)
            arcEdge.Radius = 0.5D
            arcEdge.StartAngle = 0
            arcEdge.EndAngle = Math.PI / 2D
            arcEdge.CounterClockWise = True
            boundaryPath4.Edges.Add(arcEdge)
            boundaryPath4.Edges.Add(New DxfHatch.BoundaryPath.LineEdge(New Point2D(3D, 0.5D), New Point2D(2.5D, 0D)))
            boundaryPath4.Edges.Add(New DxfHatch.BoundaryPath.LineEdge(New Point2D(2.5D, 0D), New Point2D(3D, -0.5D)))
            boundaryPath4.Edges.Add(New DxfHatch.BoundaryPath.LineEdge(New Point2D(3D, -0.5D), New Point2D(3.5D, 0D)))

            ' Define the hatch fill pattern.
            Dim pattern As DxfPattern = New DxfPattern
            Dim patternLine As DxfPattern.Line = New DxfPattern.Line
            pattern.Lines.Add(patternLine)
            patternLine.Angle = Math.PI / 4D
            patternLine.Offset = New Vector2D(0.02, -0.01D)
            patternLine.DashLengths.Add(0.02D)
            patternLine.DashLengths.Add(-0.01D)
            patternLine.DashLengths.Add(0D)
            patternLine.DashLengths.Add(-0.01D)
            hatch.Pattern = pattern

            model.Entities.Add(hatch)

            model.ZoomExtents()

            DxfWriter.Write("DxfWriteExample-R14-ascii.dxf", model, False)
            DxfWriter.Write("DxfWriteExample-R14-bin.dxf", model, True)
        End Sub
    End Class
End Namespace
