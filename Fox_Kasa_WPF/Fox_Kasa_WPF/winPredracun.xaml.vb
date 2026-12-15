Public Class winPredracun
    Dim ListaPredracuna As New List(Of Predracuni)
    Private Sub Window_Loaded(sender As Object, e As RoutedEventArgs)
        Parametri.PredracunBrojFiskalnogRacuna = 0

        ListaPredracuna = DajPredracune(PrijavljenaProdavnica, PrijavljenaKasaSifra)
        GrdPredracuni.ItemsSource = ListaPredracuna

    End Sub

    Sub SelektujNadjeniRacun(pfr As Predracuni)
        GrdPredracuni.SelectedItem = pfr
        GrdPredracuni.ScrollIntoView(pfr)
    End Sub

    Private Sub GrdPredracuni_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If e.Key = Key.Enter Then
            e.Handled = True
            Dim pr As Predracuni = GrdPredracuni.SelectedItem

            If pr.Predracun = False Then
                Parametri.PredracunBrojFiskalnogRacuna = pr.Broj
                Parametri.PredracunReferentniDokument = pr.InvoiceNumber
                Parametri.PredracunReferentnoVreme = pr.sdcDateTime
                Close()
            Else
                MessageBox.Show("Fiskalni račun je refundiran/predračun!", "Greška", MessageBoxButton.OK, MessageBoxImage.Error)
                Exit Sub
            End If

        End If
    End Sub

    Private Sub GrdPredracuni_MouseLeftButtonUp(sender As Object, e As MouseButtonEventArgs)
        Dim pr As Predracuni = GrdPredracuni.SelectedItem

        If pr Is Nothing Then Exit Sub

        'Dim redListe As Suf = TryCast(GrdRefundacija.CurrentItem, Suf)
        'If redListe Is Nothing Then Exit Sub

        If pr.Predracun = False Then
            Parametri.PredracunBrojFiskalnogRacuna = pr.Broj
            Parametri.PredracunReferentniDokument = pr.InvoiceNumber
            Parametri.PredracunReferentnoVreme = pr.sdcDateTime
            Close()
        Else
            MessageBox.Show("Fiskalni račun je refundiran/predračun!", "Greška", MessageBoxButton.OK, MessageBoxImage.Error)
            Exit Sub
        End If
    End Sub
End Class
