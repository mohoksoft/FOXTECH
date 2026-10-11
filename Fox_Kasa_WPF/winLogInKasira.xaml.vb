Public Class winLogInKasira
    Private Sub Window_Loaded(sender As Object, e As RoutedEventArgs)
        txtLozinkaKasira.Focus()
    End Sub

    Private Sub txtLozinkaKasira_KeyDown(sender As Object, e As KeyEventArgs)
        If e.Key = Key.Enter Then
            cmdOK_Click(Nothing, Nothing)
        End If
    End Sub

    Private Sub cmdOK_Click(sender As Object, e As RoutedEventArgs)
        Dim kasir As Kasir = DajKasira(PrijavljenaProdavnica, txtLozinkaKasira.Password)
        If kasir.Ime Is Nothing Then
            MessageBox.Show(Recnik.DajRec("Lozinka kasira nije ispravna", Kineski), "LogIn", MessageBoxButton.OK, MessageBoxImage.Error)
            txtLozinkaKasira.Focus()
            txtLozinkaKasira.SelectAll()
        Else
            PrijavljeniKasirSifra = kasir.Sifra
            PrijavljeniKasirIme = kasir.Ime
            PrijavljeniKasirLozinka = kasir.Lozinka
            Close()
        End If
    End Sub


End Class
