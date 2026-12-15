Imports System.Reflection
Imports System.Runtime

Public Class winUpdate
    Public ReadOnly Property VersionInfo As String
        Get
            Return Recnik.DajRec($"Version {UpdateResult.LatestVersion} is available. (Current version: {GetCurrentVersion()})", Kineski)
        End Get
    End Property

    Public ReadOnly Property ReleaseDate As String
        Get
            Return Recnik.DajRec($"Released on: {UpdateResult.PublishedDate.ToShortDateString()}", Kineski)
        End Get
    End Property
    Private Sub Window_Loaded(sender As Object, e As RoutedEventArgs)
        tbAzuriraj.Text = Recnik.DajRec("Ažuriraj", Kineski)
        tbKasnije.Text = Recnik.DajRec("Kasnije", Kineski)
        chkSkip.Content = Recnik.DajRec("Preskoči ovu verziju", Kineski)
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
