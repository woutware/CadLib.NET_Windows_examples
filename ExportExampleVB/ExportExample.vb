#Region "(C) Wout Ware 2005-2026"
'
' File: DxfExportExample.cs
'
' (c) 2005-2026 Wout Ware All Rights Reserved.
'
#End Region
Imports System
Imports System.Drawing
Imports System.IO

Imports WW.Cad.Drawing
Imports WW.Cad.Drawing.GDI
Imports WW.Cad.Drawing.Wireframe
Imports WW.Cad.IO
Imports WW.Cad.Model
Imports WW.Cad.Model.Objects
Imports WW.Math

Namespace ExportExampleVB

    Class DxfExportExample
        Public Shared Sub Main(args As String())
            If args.Length <> 2 Then
                Console.WriteLine("Usage: ExportExample [png|tiff|jpeg|bmp|gif] <DXF or DWG file>")
                Environment.Exit(0)
            End If
            Dim format As String = args(0)
            Dim filename As String = args(1)

            ' For this application to work you will need a trial license.
            ' Open File MyWWLicense.cs and follow the instructions on how to obtain and use a trial license.
            WW.MyWWLicense.SetLicense()

            Dim model As DxfModel = Nothing
            Try
                model = CadReader.Read(filename)
            Catch e As Exception
                Console.Error.WriteLine("Error occurred: " & e.Message)
                Environment.Exit(1)
            End Try
            Dim outfile As String = Path.GetFileNameWithoutExtension(Path.GetFullPath(filename))
            Dim stream As Stream
            Dim graphicsConfig As GraphicsConfig = GraphicsConfig.AcadLikeWithBlackBackground
            Dim maxSize As New Size(500, 500)

            Dim layout As DxfLayout
            If model.ActiveLayout Is Nothing OrElse model.Header.ShowModelSpace Then
                layout = model.ModelLayout
            Else
                layout = model.ActiveLayout
            End If
            Dim bitmap As Bitmap
#If USE_LEGACY_RENDERING Then
            If layout.PaperSpace Then
                bitmap = ImageExporter.CreateAutoSizedBitmap(
                    model,
                    layout,
                    Nothing,
                    Matrix4D.Identity,
                    graphicsConfig,
                    maxSize
                )
            Else
                bitmap = ImageExporter.CreateAutoSizedBitmap(
                    model,
                    Matrix4D.Identity,
                    graphicsConfig,
                    maxSize
                )
            End If
#Else
            Dim drawableStore As New DrawableStore()
            Dim drawable As IDrawable
            If layout.PaperSpace Then
                drawable = DrawableUtil.CreateDrawables(drawableStore, graphicsConfig, model, layout)
            Else
                drawable = DrawableUtil.CreateDrawables(drawableStore, graphicsConfig, model, Matrix4D.Identity)
            End If
            Dim drawContext = New DrawableDrawContext(model, layout, graphicsConfig)
            Dim drawableInstance = DrawableUtil.CreateDrawableInstance(drawContext, drawable)
            bitmap = ImageExporterV2.CreateAutoSizedBitmap(
                model,
                layout,
                drawable,
                drawableInstance,
                graphicsConfig,
                Matrix4D.Identity,
                maxSize
            )
#End If
            Select Case format
                Case "bmp"
                    stream = File.Create((outfile + ".bmp"))
                    ImageExporter.EncodeImageToBmp(bitmap, stream)
                Case "gif"
                    stream = File.Create((outfile + ".gif"))
                    ImageExporter.EncodeImageToGif(bitmap, stream)
                Case "tiff"
                    stream = File.Create((outfile + ".tiff"))
                    ImageExporter.EncodeImageToTiff(bitmap, stream)
                Case "png"
                    stream = File.Create((outfile + ".png"))
                    ImageExporter.EncodeImageToPng(bitmap, stream)
                Case "jpg"
                    stream = File.Create((outfile + ".jpg"))
                    ImageExporter.EncodeImageToJpeg(bitmap, stream)
                Case Else
                    Console.WriteLine("Unknown format " & format & ".")
            End Select
        End Sub
    End Class
End Namespace