Public Class winLogInKasira
    Private Sub Window_Loaded(sender As Object, e As RoutedEventArgs)
        txtLozinkaKasira.Focus()
    End Sub

    Private Sub txtLozinkaKasira_KeyDown(sender As Object, e As KeyEventArgs)
        If e.Key = Key.Enter Then
            cmdOK_Click(Nothing, Nothing)
        End If
    End Sub

    Private proveraUToku As Boolean = False

    Private Async Sub cmdOK_Click(sender As Object, e As RoutedEventArgs)
        If proveraUToku Then Return
        Dim visestruka As Boolean = False
        Dim kasir As Kasir = DajKasira(PrijavljenaProdavnica, txtLozinkaKasira.Password, visestruka)
        If Not visestruka AndAlso kasir.Ime Is Nothing Then
            ' mozda je kasir upravo unet u Prodavnici, a poruka sa API-ja jos nije stigla (ili kasa nije povezana)
            proveraUToku = True
            Try
                If Await PreuzmiNoveKasireZaPrijavu() > 0 Then
                    kasir = DajKasira(PrijavljenaProdavnica, txtLozinkaKasira.Password, visestruka)
                End If
            Finally
                proveraUToku = False
            End Try
        End If
        If visestruka Then
            MessageBox.Show(Recnik.DajRec("Više kasira ima istu lozinku. Obratite se administratoru.", Kineski), "LogIn", MessageBoxButton.OK, MessageBoxImage.Error)
            txtLozinkaKasira.Focus()
            txtLozinkaKasira.SelectAll()
        ElseIf kasir.Ime Is Nothing Then
            MessageBox.Show(Recnik.DajRec("Lozinka kasira nije ispravna", Kineski), "LogIn", MessageBoxButton.OK, MessageBoxImage.Error)
            txtLozinkaKasira.Focus()
            txtLozinkaKasira.SelectAll()
        Else
            PrijavljeniKasirSifra = kasir.Sifra
            PrijavljeniKasirIme = kasir.Ime
            PrijavljeniKasirLozinka = kasir.Lozinka
            ' DialogResult = True zatvara prozor i javlja pozivaocu da je prijava uspela
            DialogResult = True
        End If
    End Sub


End Class
