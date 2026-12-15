Public Class winRefundacija
    Dim PFRlista As New List(Of Suf)
    Private Sub Window_Loaded(sender As Object, e As RoutedEventArgs)

        Parametri.RefundacijaBrojFiskalnogRacuna = 0

        PFRlista = DajPFRListu(PrijavljenaProdavnica, PrijavljenaKasaSifra)
        GrdRefundacija.ItemsSource = PFRlista

        TxtTrazi.Focus()

    End Sub

    Private Sub TxtTrazi_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If e.Key = Key.Enter Then
            Dim sf As Suf = PFRlista.Where(Function(x) x.InvoiceNumber.Contains(TxtTrazi.Text)).FirstOrDefault()
            If IsNothing(sf) Then
                sf = PFRlista.Where(Function(x) x.verificationUrl.Contains(TxtTrazi.Text)).FirstOrDefault()
                If IsNothing(sf) Then
                    MessageBox.Show("Ne postoji fiskalni račun sa unetim brojem!", "Greška", MessageBoxButton.OK, MessageBoxImage.Error)
                Else
                    SelektujNadjeniRacun(sf)
                    GrdRefundacija.Focus()
                End If
            Else
                SelektujNadjeniRacun(sf)
                GrdRefundacija.Focus()
            End If
        End If
    End Sub

    Sub SelektujNadjeniRacun(pfr As Suf)
        GrdRefundacija.SelectedItem = pfr
        GrdRefundacija.ScrollIntoView(pfr)
    End Sub

    Private Sub GrdRefundacija_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If e.Key = Key.Enter Then
            e.Handled = True
            Dim sf As Suf = GrdRefundacija.SelectedItem

            If sf.Refundacija = False Then
                Parametri.RefundacijaBrojFiskalnogRacuna = sf.Broj
                Parametri.RefundacijaReferentniDokument = sf.InvoiceNumber
                Parametri.RefundacijaReferentnoVreme = sf.sdcDateTime
                Close()
            Else
                MessageBox.Show("Fiskalni račun je već refundiran!", "Greška", MessageBoxButton.OK, MessageBoxImage.Error)
                Exit Sub
            End If

        End If
    End Sub

    Private Sub GrdRefundacija_MouseLeftButtonUp(sender As Object, e As MouseButtonEventArgs)
        Dim sf As Suf = GrdRefundacija.SelectedItem

        If sf Is Nothing Then Exit Sub

        'Dim redListe As Suf = TryCast(GrdRefundacija.CurrentItem, Suf)
        'If redListe Is Nothing Then Exit Sub

        If sf.Refundacija = False Then
            Parametri.RefundacijaBrojFiskalnogRacuna = sf.Broj
            Parametri.RefundacijaReferentniDokument = sf.InvoiceNumber
            Parametri.RefundacijaReferentnoVreme = sf.sdcDateTime
            Close()
        Else
            MessageBox.Show("Fiskalni račun je već refundiran!", "Greška", MessageBoxButton.OK, MessageBoxImage.Error)
            Exit Sub
        End If
    End Sub
End Class
