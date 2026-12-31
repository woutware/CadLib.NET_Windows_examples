' (C) Wout Ware 2005-2026
'
' File: CadViewForm.vb
'
' (c) 2005-2026 Wout Ware All Rights Reserved.

Imports System
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.IO
Imports System.Windows.Forms
Imports WW.Actions

Imports WW.Cad.Drawing
Imports WW.Cad.Drawing.GDI
Imports WW.Cad.Drawing.Wireframe
Imports WW.Cad.Drawing.Wireframe.Gdi
Imports WW.Cad.IO
Imports WW.Cad.Model
Imports WW.Cad.Model.Objects
Imports WW.Drawing
Imports WW.Math
Imports WW.Math.Geometry

' <summary>
' A basic DWG/DXF viewer example without zooming/panning.
' For zooming and panning, see the WinFormsExtendedViewExampleCS example.
' </summary>
Public Class CadViewForm

    Private model As DxfModel
    Private layout As DxfLayout
    Private graphicsConfig As GraphicsConfig

#If USE_CLASSIC_RENDERING Then
    Private gdiGraphics3D As GDIGraphics3D
#Else
    Private drawableList As IDrawable = New DrawableList()
    Private drawableInstance As IDrawableInstance
    Private drawer As GdiDrawer
    Private drawContext As DrawableDrawContext
#End If

    Private bounds As Bounds3D

    Private modelTransform As Matrix4D = Matrix4D.Identity
    ' Transform from the (-1, -1) normalized coordinates to the Blinn clipper coordinate system (0, 1).
    Private toBlinnCs As Matrix4D = Transformation4D.Scaling(0.5R) * Transformation4D.Translation(1, 1, 0)
    Private fromBlinnCs As Matrix4D = Transformation4D.Translation(-1, -1, 0) * Transformation4D.Scaling(2.0R)
    Private transformationProvider As SimpleTransformationProvider3D

    Public Sub New(ByVal filename As String)
        MyBase.New()
        '
        ' The InitializeComponent() call is required for Windows Forms designer support.
        '
        InitializeComponent()
        ' To prevent flicker.
        SetStyle(ControlStyles.AllPaintingInWmPaint, True)
        SetStyle(ControlStyles.DoubleBuffer, True)
        SetStyle(ControlStyles.UserPaint, True)
        BackColor = System.Drawing.Color.Black
        graphicsConfig = New GraphicsConfig(BackColor) With {
                .RelativeShapeFlattenEpsilon = -0.05,
                .ShapeFlattenEpsilon = 2
            }
        Try
            Dim extension As String = Path.GetExtension(filename)
            If (String.Compare(extension, ".dwg", True) = 0) Then
                model = DwgReader.Read(filename)
            Else
                model = DxfReader.Read(filename)
            End If
        Catch e As Exception
            MessageBox.Show(("Error occurred: " + e.Message))
            Environment.Exit(1)
        End Try

        bounds = New Bounds3D()

#If USE_CLASSIC_RENDERING Then
        GDIGraphics3D = New GDIGraphics3D(graphicsConfig)
        If model.Header.ShowModelSpace OrElse model.ActiveLayout Is Nothing OrElse model.ActiveLayout Is model.ModelLayout Then
            GDIGraphics3D.CreateDrawables(model)
        Else
            GDIGraphics3D.CreateDrawables(model, model.ActiveLayout, Nothing)
        End If
        ' Uncomment for rotation example.
        '            modelTransform = Transformation4D.RotateX(-30d * Math.PI / 180d) *
        '                Transformation4D.RotateZ(150d * Math.PI / 180d);
        bounds = New Bounds3D
        GDIGraphics3D.BoundingBox(bounds, modelTransform)
#Else
        Dim drawableStore As DrawableStore = New DrawableStore()

        If model.Header.ShowModelSpace OrElse model.ActiveLayout Is Nothing OrElse model.ActiveLayout Is model.ModelLayout Then
            layout = model.ModelLayout
            drawableList = DrawableUtil.CreateDrawables(drawableStore, graphicsConfig, model, Matrix4D.Identity)
            CreateDrawContext()
            drawableList.GetWorldBounds(drawContext, bounds, False)
        Else
            layout = model.ActiveLayout
            drawableList = DrawableUtil.CreateDrawables(drawableStore, graphicsConfig, model, model.ActiveLayout)
            Dim plotAreaBounds = layout.GetPlotAreaBounds()
            CreateDrawContext()

            If plotAreaBounds.Initialized Then
                bounds.Update(plotAreaBounds)
            Else
                drawableList.GetWorldBounds(drawContext, bounds, False)
            End If
        End If

        drawableInstance = DrawableUtil.CreateDrawableInstance(drawContext, drawableList)
#End If

        transformationProvider = New SimpleTransformationProvider3D() With {
                .ModelBoundsFitType = ModelBoundsFitType.BoundsDiagonalXY
            }
        AddHandler transformationProvider.TransformsChanged, New EventHandler(AddressOf transformationProvider_TransformsChanged)
        transformationProvider.ResetTransforms(bounds)
        CalculateTo2DTransform()
    End Sub

#If Not USE_CLASSIC_RENDERING Then
    Private Sub CreateDrawContext()
        drawContext = New DrawableDrawContext(model, layout, graphicsConfig) With {
                .ClipSquare = New ClipSquare(),
                .ShowDrawableBounds = False
            }
        drawContext.SetTransforms(Matrix4D.Identity, Matrix4D.Identity)
    End Sub
#End If

    Private Function CalculateTo2DTransform() As Matrix4D
        transformationProvider.ViewWindow = GetClientRectangle2D()
        Dim to2DTransform As Matrix4D = Matrix4D.Identity

        If model IsNot Nothing AndAlso bounds IsNot Nothing Then
            to2DTransform = transformationProvider.CompleteTransform

#If USE_CLASSIC_RENDERING Then
            GDIGraphics3D.To2DTransform = (to2DTransform * modelTransform)
#End If
        End If

        Return to2DTransform
    End Function

    Private Function GetClientRectangle2D() As Rectangle2D
        Return New Rectangle2D(ClientRectangle.Left, ClientRectangle.Top, ClientRectangle.Right, ClientRectangle.Bottom)
    End Function

    Protected Overrides Sub OnResize(ByVal e As EventArgs)
        MyBase.OnResize(e)

        If transformationProvider IsNot Nothing Then
            CalculateTo2DTransform()
            Invalidate()
        End If
    End Sub

    Protected Overrides Sub OnPaint(ByVal e As PaintEventArgs)
        e.Graphics.SmoothingMode = Drawing2D.SmoothingMode.HighQuality
#If USE_CLASSIC_RENDERING Then
        GDIGraphics3D.Draw(e.Graphics, ClientRectangle)

#Else
        Dim gr As Graphics = e.Graphics
        gr.InterpolationMode = InterpolationMode.NearestNeighbor

        If drawContext Is Nothing Then
            CreateDrawContext()
        End If

        drawContext.SetTransforms(toBlinnCs * transformationProvider.CanonicalProjectionTransform * transformationProvider.WorldTransform, transformationProvider.DecanonicalProjectionTransform * fromBlinnCs)
        drawer = New GdiDrawer(drawContext, gr)
        drawer.Graphics = gr
        drawableInstance.Draw(drawContext, drawer, skipClipTest:=False)
#End If
    End Sub


    Private Sub transformationProvider_TransformsChanged(ByVal sender As Object, ByVal e As EventArgs)
        CalculateTo2DTransform()
        Invalidate()
    End Sub
End Class
