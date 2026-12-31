'
' File: GetCoordinatesCS.vb
'
' (c) 2005-2011 Wout Ware All Rights Reserved.
'
Imports System.Collections
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Text

Imports WW
Imports WW.Cad.Drawing
Imports WW.Cad.Model
Imports WW.Cad.Model.Entities
Imports WW.Drawing
Imports WW.Math
Imports WW.Math.Geometry

Namespace GetCoordinates
    '/ <summary>
    '/ Create an example <see cref="DxfModel"/> and show all involved coordinates.
    '/ </summary>
    Class Program
        Public Shared Sub Main()
            ' For this application to work you will need a trial license.
            ' Open File MyWWLicense.cs and follow the instructions on how to obtain and use a trial license.
            WW.MyWWLicense.SetLicense()

            Dim model As New DxfModel()
            model.Entities.Add(New DxfCircle(New Point3D(3, 0, 1), 1))
            model.Entities.Add(New DxfLine(New Point3D(3, 0, 1), New Point3D(5, 2, 1)))

            Dim coordinatesCollector As New CoordinatesCollector()
            Dim drawContext As New DrawContext.Wireframe.ModelSpace(
                model,
                GraphicsConfig.AcadLikeWithBlackBackground,
                Matrix4D.Identity
            )
            model.Draw(drawContext, coordinatesCollector)

            Console.WriteLine("Press enter...")
            Console.ReadLine()
        End Sub
    End Class

    '/ <summary>
    '/ Entities are drawn onto the coordinates collector, which writes the coordinates
    '/ of the line segments to the console.
    '/ </summary>
    '/ <remarks>
    '/ Serves as an example <see cref="IWireframeGraphicsFactory"/> implementation.
    '/ </remarks>
    '/ <seealso cref="IWireframeGraphicsFactory"/>
    Class CoordinatesCollector
        Inherits BaseWireframeGraphicsFactory

        Public Overrides Sub CreateDot(
            ByVal entity As DxfEntity,
            ByVal drawContext As DrawContext.Wireframe,
            ByVal color As ArgbColor,
            ByVal forText As Boolean,
            ByVal position As Vector4D
        )
            Dim point As Point3D = CType(position, Point3D)
            Console.WriteLine("Dot: {0}", point.ToString())
        End Sub


        Public Overrides Sub CreateLine(
            ByVal entity As DxfEntity,
            ByVal drawContext As DrawContext.Wireframe,
            ByVal color As ArgbColor,
            ByVal forText As Boolean,
            ByVal start As Vector4D,
            ByVal [end] As Vector4D
        )
            Dim point1 As Point3D = CType(start, Point3D)
            Dim point2 As Point3D = CType([end], Point3D)
            Console.WriteLine("Line, start: {0}, end: {1}", start.ToString(), [end].ToString())
        End Sub


        Public Overrides Sub CreatePath(
            ByVal entity As DxfEntity,
            ByVal drawContext As DrawContext.Wireframe,
            ByVal color As ArgbColor,
            ByVal forText As Boolean,
            ByVal polylines As IList(Of Polyline4D),
            ByVal fill As Boolean
        )
            WritePolylines(polylines)
        End Sub

        Public Overrides Sub CreatePathAsOne(
            ByVal entity As DxfEntity,
            ByVal drawContext As DrawContext.Wireframe,
            ByVal color As ArgbColor,
            ByVal forText As Boolean,
            ByVal polylines As IList(Of Polyline4D),
            ByVal fill As Boolean
        )
            WritePolylines(polylines)
        End Sub

        Public Overrides Sub CreateShape(entity As DxfEntity, drawContext As DrawContext.Wireframe, color As ArgbColor, forText As Boolean, shape As IShape4D)
            WritePolylines(shape.ToPolylines4D(ShapeTool.DefaultEpsilon))
        End Sub

        Public Sub WritePolylines(ByVal polylines As IList(Of Polyline4D))
            Dim polyline As Polyline4D
            For Each polyline In polylines
                Console.WriteLine("Polyline: {")
                Dim vector As Vector4D
                For Each vector In polyline
                    Dim point As Point3D = CType(vector, Point3D)
                    Console.WriteLine("   {0}", point.ToString())
                Next vector
                Console.WriteLine("}")
            Next polyline
        End Sub
    End Class
End Namespace
