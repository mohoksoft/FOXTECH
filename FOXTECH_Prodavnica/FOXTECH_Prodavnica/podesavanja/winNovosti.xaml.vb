Imports System.IO

Public Class winNovosti
    Private Sub Window_Loaded(sender As Object, e As RoutedEventArgs)
        Title = Recnik.DajRec("Novo u poslednjoj verziji", Kineski)
        LoadAsciiFileToRichTextBox(My.Application.Info.DirectoryPath & "\ReleaseNotes.txt", txtNews)

    End Sub

    Public Sub LoadAsciiFileToRichTextBox(filePath As String, rtb As RichTextBox)
        If File.Exists(filePath) Then
            ' Read file as ASCII text
            Dim text As String = File.ReadAllText(filePath, System.Text.Encoding.ASCII)
            rtb.AppendText(text)
        Else
            MessageBox.Show(Recnik.DajRec("Fajl nije pronađen: ", Kineski) & filePath)
        End If
    End Sub
End Class
