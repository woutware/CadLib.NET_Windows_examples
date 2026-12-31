Imports System.Windows.Forms

Imports WW

Public Class Program
    <STAThread()>
    Public Shared Sub Main(ByVal args() As String)
        ' For this application to work you will need a trial license.
        ' Open File MyWWLicense.cs and follow the instructions on how to obtain and use a trial license.
        WW.MyWWLicense.SetLicense()

        Dim filename As String
        filename = Nothing
        If (args.Length <> 1) Then
            Dim dialog As OpenFileDialog
            dialog = New OpenFileDialog
            dialog.Filter = "AutoCad files (*.dwg, *.dxf)|*.dxf;*.dwg"
            If (dialog.ShowDialog() = DialogResult.OK) Then
                filename = dialog.FileName
            End If
        Else
            filename = args(0)
        End If

        If (Not String.IsNullOrEmpty(filename)) Then
            Application.Run(New CadViewForm(filename))
        End If
    End Sub
End Class
