Imports System.Reflection
Imports System.Runtime

Public Class winUpdate
    Public ReadOnly Property VersionInfo As String
        Get
            Return Recnik.DajRec("Dostupna je verzija", Kineski) & $" {UpdateResult.LatestVersion} (" & Recnik.DajRec("trenutna verzija", Kineski) & $": {GetCurrentVersion()})"
        End Get
    End Property

    Public ReadOnly Property ReleaseDate As String
        Get
            Return Recnik.DajRec("Objavljena:", Kineski) & " " & UpdateResult.PublishedDate.ToShortDateString()
        End Get
    End Property
    Private Sub Window_Loaded(sender As Object, e As RoutedEventArgs)
        tbAzuriraj.Text = Recnik.DajRec("Ažuriraj", Kineski)
        tbKasnije.Text = Recnik.DajRec("Kasnije", Kineski)
        chkSkip.Content = Recnik.DajRec("Preskoči ovu verziju", Kineski)
        lblNVer.Content = Recnik.DajRec("Nova verzija je dostupna", Kineski)
        lblRNotes.Content = Recnik.DajRec("Napomene o verziji:", Kineski)
        lblVer.Content = VersionInfo
        lblRelease.Content = ReleaseDate
        If UpdateResult.IsMandatory Then
            chkSkip.Visibility = Visibility.Collapsed
            cmdKasnije.IsEnabled = False
            DialogResult = DialogResult.Value
        End If
    End Sub

    Private Function GetCurrentVersion() As Version
        Return Assembly.GetExecutingAssembly().GetName().Version
    End Function

    Private Sub cmdKasnije_Click(sender As Object, e As RoutedEventArgs) Handles cmdKasnije.Click
        DialogResult = False
        Close()
    End Sub

    Private Sub cmdUpdate_Click(sender As Object, e As RoutedEventArgs) Handles cmdUpdate.Click
        DialogResult = True
        Close()
    End Sub
End Class
