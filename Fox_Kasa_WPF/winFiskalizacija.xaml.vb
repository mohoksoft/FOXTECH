Imports System.Globalization
Imports System.IO
Imports System.Printing
Imports System.Text
Imports System.Windows.Markup
Imports System.Windows.Xps
Imports PdfSharp.Fonts


Public Class winFiskalizacija
    Dim brojac As Integer = 1
    Dim Fiskalizacija As Boolean = False
    Dim FRacun As New FiskalniRacun
    Dim PDH As New PrinterDrawingHelper
    'zastita od dvostrukog formiranja suf.in fajla (F5/F6 auto-repeat, dupli pritisak dok se ceka suf.out)
    Dim FiskalizacijaUToku As Boolean = False



    Private Sub Window_Loaded(sender As Object, e As RoutedEventArgs)
        GlobalFontSettings.UseWindowsFontsUnderWindows = True

        FRacun = DajFRacunZaBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra, Parametri.BrojFiskalnogRacuna)

        Dim VrstaRacuna As List(Of Sifarnik) = DajVrsteRacuna()
        CmbVrstaRacuna.ItemsSource = Nothing
        CmbVrstaRacuna.Items.Clear()
        CmbVrstaRacuna.ItemsSource = VrstaRacuna.Where(Function(p) Not p.Pasivan).ToList()
        CmbVrstaRacuna.DisplayMemberPath = "NazivSrpski"
        CmbVrstaRacuna.SelectedValuePath = "Sifra"
        CmbVrstaRacuna.SelectedValue = FRacun.VrstaRacuna
        TxtSifraVrsteRacuna.Text = FRacun.VrstaRacuna

        Dim Transakcija As List(Of Sifarnik) = DajTransakcije()
        CmbTransakcija.ItemsSource = Nothing
        CmbTransakcija.Items.Clear()
        CmbTransakcija.ItemsSource = Transakcija.Where(Function(p) Not p.Pasivan).ToList()
        CmbTransakcija.DisplayMemberPath = "NazivSrpski"
        CmbTransakcija.SelectedValuePath = "Sifra"
        CmbTransakcija.SelectedValue = FRacun.Transakcija
        TxtSifraTransakcije.Text = FRacun.Transakcija

        Dim Identifikacija As List(Of Sifarnik) = DajIdentifikacije()
        CmbIdentifikacije.ItemsSource = Nothing
        CmbIdentifikacije.Items.Clear()
        CmbIdentifikacije.ItemsSource = Identifikacija.Where(Function(p) Not p.Pasivan).ToList()
        CmbIdentifikacije.DisplayMemberPath = "NazivSrpski"
        CmbIdentifikacije.SelectedValuePath = "Sifra"
        CmbIdentifikacije.SelectedValue = FRacun.VrstaIdentifikacije
        TxtSifraIdentifikacije.Text = FRacun.VrstaIdentifikacije

        TxtIdentifikacija.Text = FRacun.Identifikacija
        If TxtIdentifikacija.Text <> "" Then
            Dim kupac As Kupci = DajKupca(PrijavljenaProdavnica, TxtIdentifikacija.Text)
            If kupac IsNot Nothing Then
                TxtNazivKupca.Text = kupac.Naziv
                TxtAdresa.Text = kupac.Adresa
                TxtMesto.Text = kupac.Mesto
            End If
        End If

        If Parametri.Refundacija Then
            TxtReferentniDokument.Text = Parametri.RefundacijaReferentniDokument
            TxtReferentnoVreme.Text = Parametri.RefundacijaReferentnoVreme
            CmbTransakcija.SelectedValue = 2
        Else
            TxtReferentniDokument.Text = FRacun.ReferentniDokument
            TxtReferentnoVreme.Text = FRacun.ReferentnoVreme
        End If

        cmdFiskalniRacun.IsEnabled = True

        TxtGotovina.Text = "0.00"
        TxtKartica.Text = "0.00"
        TxtCek.Text = "0.00"
        TxtVirman.Text = "0.00"
        TxtVaucer.Text = "0.00"
        TxtIPS.Text = "0.00"
        TxtOstalo.Text = "0.00"
        TxtAvans.Text = "0.00"

        TxtUkupno.Text = FormatNumber(Parametri.IznosFiskalnogRacuna, 2,,, TriState.True)

        Dim vrsteplacanjaFR As List(Of VrstePlacanjaFR)
        If Parametri.Refundacija Then
            vrsteplacanjaFR = DajVrstePlacanjaZaFR(PrijavljenaProdavnica, PrijavljenaKasaSifra, Parametri.RefundacijaBrojFiskalnogRacuna)
        ElseIf Parametri.PredracunNoviBroj > 0 And Parametri.PredracunNoviBroj = Parametri.BrojFiskalnogRacuna Then
            vrsteplacanjaFR = DajVrstePlacanjaZaFR(PrijavljenaProdavnica, PrijavljenaKasaSifra, Parametri.PredracunBrojFiskalnogRacuna)
        Else
            vrsteplacanjaFR = DajVrstePlacanjaZaFR(PrijavljenaProdavnica, PrijavljenaKasaSifra, Parametri.BrojFiskalnogRacuna)
        End If

        If vrsteplacanjaFR.Count > 0 Then
            Dim vp As VrstePlacanjaFR
            vp = vrsteplacanjaFR.Where(Function(x) x.VrstaPlacanja = 1).FirstOrDefault
            If IsNothing(vp) = False Then
                If Parametri.Refundacija Then vp.Iznos *= -1
                TxtGotovina.Text = vp.Iznos
            Else
                TxtGotovina.Text = "0.00"
            End If

            vp = vrsteplacanjaFR.Where(Function(x) x.VrstaPlacanja = 2).FirstOrDefault
            If IsNothing(vp) = False Then
                If Parametri.Refundacija Then vp.Iznos *= -1
                TxtKartica.Text = vp.Iznos
            Else
                TxtKartica.Text = "0.00"
            End If

            vp = vrsteplacanjaFR.Where(Function(x) x.VrstaPlacanja = 3).FirstOrDefault
            If IsNothing(vp) = False Then
                If Parametri.Refundacija Then vp.Iznos *= -1
                TxtCek.Text = vp.Iznos
            Else
                TxtCek.Text = "0.00"
            End If

            vp = vrsteplacanjaFR.Where(Function(x) x.VrstaPlacanja = 4).FirstOrDefault
            If IsNothing(vp) = False Then
                If Parametri.Refundacija Then vp.Iznos *= -1
                TxtVirman.Text = vp.Iznos
            Else
                TxtVirman.Text = "0.00"
            End If

            vp = vrsteplacanjaFR.Where(Function(x) x.VrstaPlacanja = 5).FirstOrDefault
            If IsNothing(vp) = False Then
                If Parametri.Refundacija Then vp.Iznos *= -1
                TxtVaucer.Text = vp.Iznos
            Else
                TxtVaucer.Text = "0.00"
            End If

            vp = vrsteplacanjaFR.Where(Function(x) x.VrstaPlacanja = 6).FirstOrDefault
            If IsNothing(vp) = False Then
                If Parametri.Refundacija Then vp.Iznos *= -1
                TxtIPS.Text = vp.Iznos
            Else
                TxtIPS.Text = "0.00"
            End If

            vp = vrsteplacanjaFR.Where(Function(x) x.VrstaPlacanja = 7).FirstOrDefault
            If IsNothing(vp) = False Then
                If Parametri.Refundacija Then vp.Iznos *= -1
                TxtOstalo.Text = vp.Iznos
            Else
                TxtOstalo.Text = "0.00"
            End If
        End If

        IzracunajPovracaj()

        Prevod()

        TxtGotovina.Focus()
        TxtGotovina.SelectAll()

    End Sub
    Private Sub Window_PreviewKeyDown(sender As Object, e As KeyEventArgs)

        If e.Key = Key.F5 Or e.Key = Key.F6 Or e.Key = Key.F8 Then
            'drzanje tastera (auto-repeat) ili pritisak dok fiskalizacija vec traje se ignorise
            If e.IsRepeat Or FiskalizacijaUToku Or Not cmdFiskalniRacun.IsEnabled Then
                e.Handled = True
                Exit Sub
            End If
        End If

        'drzanje Entera (auto-repeat) ne sme samo da pokrene fiskalizaciju preko fokusiranog dugmeta
        If e.Key = Key.Enter And e.IsRepeat And Keyboard.FocusedElement Is cmdFiskalniRacun Then
            e.Handled = True
            Exit Sub
        End If

        If e.Key = Key.F5 Then
            TxtKartica.Text = "0.00"
            TxtCek.Text = "0.00"
            TxtVirman.Text = "0.00"
            TxtVaucer.Text = "0.00"
            TxtIPS.Text = "0.00"
            TxtOstalo.Text = "0.00"
            TxtAvans.Text = "0.00"
            TxtPovracaj.Text = "0.00"
            TxtGotovina.Text = FormatNumber(TxtUkupno.Text, 2,,, TriState.True)

            cmdFiskalniRacun_Click(sender, e)
        End If

        If e.Key = Key.F6 Then
            TxtGotovina.Text = "0.00"
            TxtCek.Text = "0.00"
            TxtVirman.Text = "0.00"
            TxtVaucer.Text = "0.00"
            TxtIPS.Text = "0.00"
            TxtOstalo.Text = "0.00"
            TxtAvans.Text = "0.00"
            TxtPovracaj.Text = "0.00"
            TxtKartica.Text = FormatNumber(TxtUkupno.Text, 2,,, TriState.True)

            cmdFiskalniRacun_Click(sender, e)
        End If

        If e.Key = Key.F8 Then
            CmdOdustajanje_Click(sender, e)
        End If
    End Sub


#Region "Nacin placanja"
    Private Sub TxtGotovina_KeyDown(sender As Object, e As KeyEventArgs)

        If e.Key = Key.Enter And IsNumeric(TxtGotovina.Text) Then
            If CmbTransakcija.SelectedValue = 2 Then
                Refundacija()
            Else
                IzracunajPovracaj()
            End If

            TxtGotovina.Text = FormatNumber(TxtGotovina.Text, 2,,, TriState.True)
            TxtKartica.Focus()
            TxtKartica.SelectAll()
        End If

    End Sub
    Private Sub TxtGotovina_PreviewMouseDown(sender As Object, e As MouseButtonEventArgs)
        Dim tb As TextBox = TryCast(sender, TextBox)
        If tb IsNot Nothing AndAlso Not tb.IsKeyboardFocusWithin Then
            tb.Focus()
            tb.SelectAll()
            e.Handled = True
        End If
    End Sub
    Private Sub TxtGotovina_LostFocus(sender As Object, e As RoutedEventArgs)
        If IsNumeric(TxtGotovina.Text) Then
            TxtGotovina.Text = FormatNumber(TxtGotovina.Text, 2,,, TriState.True)
        Else
            TxtGotovina.Text = "0.00"
        End If
    End Sub
    Private Sub TxtKartica_KeyDown(sender As Object, e As KeyEventArgs)

        If e.Key = Key.Enter And IsNumeric(TxtKartica.Text) Then

            If CmbTransakcija.SelectedValue = 2 Then
                Refundacija()
            Else
                If TxtKartica.Text > CDbl(TxtUkupno.Text) Then
                    TxtKartica.Text = TxtUkupno.Text
                    IzracunajPovracaj()
                Else
                    IzracunajPovracaj()
                End If
            End If

            TxtKartica.Text = FormatNumber(TxtKartica.Text, 2,,, TriState.True)
            TxtCek.Focus()
            TxtCek.SelectAll()
        End If

    End Sub
    Private Sub TxtKartica_PreviewMouseDown(sender As Object, e As MouseButtonEventArgs) Handles TxtKartica.PreviewMouseDown
        Dim tb As TextBox = TryCast(sender, TextBox)
        If tb IsNot Nothing AndAlso Not tb.IsKeyboardFocusWithin Then
            tb.Focus()
            tb.SelectAll()
            e.Handled = True
        End If
    End Sub
    Private Sub TxtKartica_LostFocus(sender As Object, e As RoutedEventArgs)
        If IsNumeric(TxtKartica.Text) Then
            TxtKartica.Text = FormatNumber(TxtKartica.Text, 2,,, TriState.True)
        Else
            TxtKartica.Text = "0.00"
        End If
    End Sub
    Private Sub TxtCek_KeyDown(sender As Object, e As KeyEventArgs)

        If e.Key = Key.Enter And IsNumeric(TxtCek.Text) Then

            If CmbTransakcija.SelectedValue = 2 Then
                Refundacija()
            Else
                If TxtCek.Text > CDbl(TxtUkupno.Text) - CDbl(TxtGotovina.Text) - CDbl(TxtKartica.Text) Then
                    TxtCek.Text = CDbl(TxtUkupno.Text) - CDbl(TxtGotovina.Text) - CDbl(TxtKartica.Text)
                    If TxtCek.Text < 0 Then TxtCek.Text = 0
                    IzracunajPovracaj()
                End If
            End If

            TxtCek.Text = FormatNumber(TxtCek.Text, 2,,, TriState.True)
            cmdFiskalniRacun.Focus()
        End If

    End Sub
    Private Sub TxtCek_PreviewMouseDown(sender As Object, e As MouseButtonEventArgs)
        Dim tb As TextBox = TryCast(sender, TextBox)
        If tb IsNot Nothing AndAlso Not tb.IsKeyboardFocusWithin Then
            tb.Focus()
            tb.SelectAll()
            e.Handled = True
        End If
    End Sub
    Private Sub TxtCek_LostFocus(sender As Object, e As RoutedEventArgs)
        If IsNumeric(TxtCek.Text) Then
            TxtCek.Text = FormatNumber(TxtCek.Text, 2,,, TriState.True)
        Else
            TxtCek.Text = "0.00"
        End If

        If TxtCek.Text > CDbl(TxtUkupno.Text) - CDbl(TxtGotovina.Text) - CDbl(TxtKartica.Text) Then
            TxtCek.Text = CDbl(TxtUkupno.Text) - CDbl(TxtGotovina.Text) - CDbl(TxtKartica.Text)
            If TxtCek.Text < 0 Then TxtCek.Text = 0
            IzracunajPovracaj()
        End If

    End Sub
    Private Sub TxtVirman_KeyDown(sender As Object, e As KeyEventArgs)

        If e.Key = Key.Enter And IsNumeric(TxtVirman.Text) Then
            IzracunajPovracaj()

            TxtVaucer.Focus()
            TxtVaucer.SelectAll()
        End If

    End Sub
    Private Sub TxtVirman_PreviewMouseDown(sender As Object, e As MouseButtonEventArgs)
        Dim tb As TextBox = TryCast(sender, TextBox)
        If tb IsNot Nothing AndAlso Not tb.IsKeyboardFocusWithin Then
            tb.Focus()
            tb.SelectAll()
            e.Handled = True
        End If
    End Sub
    Private Sub TxtVirman_LostFocus(sender As Object, e As RoutedEventArgs)
        If IsNumeric(TxtVirman.Text) Then
            TxtVirman.Text = FormatNumber(TxtVirman.Text, 2,,, TriState.True)
        Else
            TxtVirman.Text = "0.00"
        End If
    End Sub
    Private Sub TxtVaucer_KeyDown(sender As Object, e As KeyEventArgs)

        If e.Key = Key.Enter And IsNumeric(TxtVaucer.Text) Then
            IzracunajPovracaj()

            TxtIPS.Focus()
            TxtIPS.SelectAll()
        End If

    End Sub
    Private Sub TxtVaucer_PreviewMouseDown(sender As Object, e As MouseButtonEventArgs)
        Dim tb As TextBox = TryCast(sender, TextBox)
        If tb IsNot Nothing AndAlso Not tb.IsKeyboardFocusWithin Then
            tb.Focus()
            tb.SelectAll()
            e.Handled = True
        End If
    End Sub
    Private Sub TxtVaucer_LostFocus(sender As Object, e As RoutedEventArgs)
        If IsNumeric(TxtVaucer.Text) Then
            TxtVaucer.Text = FormatNumber(TxtVaucer.Text, 2,,, TriState.True)
        Else
            TxtVaucer.Text = "0.00"
        End If
    End Sub
    Private Sub TxtIPS_KeyDown(sender As Object, e As KeyEventArgs)

        If e.Key = Key.Enter And IsNumeric(TxtIPS.Text) Then
            IzracunajPovracaj()

            TxtOstalo.Focus()
            TxtOstalo.SelectAll()
        End If

    End Sub
    Private Sub TxtIPS_PreviewMouseDown(sender As Object, e As MouseButtonEventArgs)
        Dim tb As TextBox = TryCast(sender, TextBox)
        If tb IsNot Nothing AndAlso Not tb.IsKeyboardFocusWithin Then
            tb.Focus()
            tb.SelectAll()
            e.Handled = True
        End If
    End Sub
    Private Sub TxtIPS_LostFocus(sender As Object, e As RoutedEventArgs)
        If IsNumeric(TxtIPS.Text) Then
            TxtIPS.Text = FormatNumber(TxtIPS.Text, 2,,, TriState.True)
        Else
            TxtIPS.Text = "0.00"
        End If
    End Sub
    Private Sub TxtOstalo_KeyDown(sender As Object, e As KeyEventArgs)

        If e.Key = Key.Enter And IsNumeric(TxtOstalo.Text) Then
            IzracunajPovracaj()

            TxtAvans.Focus()
            TxtAvans.SelectAll()
        End If

    End Sub
    Private Sub TxtOstalo_PreviewMouseDown(sender As Object, e As MouseButtonEventArgs)
        Dim tb As TextBox = TryCast(sender, TextBox)
        If tb IsNot Nothing AndAlso Not tb.IsKeyboardFocusWithin Then
            tb.Focus()
            tb.SelectAll()
            e.Handled = True
        End If
    End Sub
    Private Sub TxtOstalo_LostFocus(sender As Object, e As RoutedEventArgs)
        If IsNumeric(TxtOstalo.Text) Then
            TxtOstalo.Text = FormatNumber(TxtOstalo.Text, 2,,, TriState.True)
        Else
            TxtOstalo.Text = "0.00"
        End If
    End Sub
    Private Sub TxtAvans_KeyDown(sender As Object, e As KeyEventArgs)

        If e.Key = Key.Enter And IsNumeric(TxtAvans.Text) Then
            IzracunajPovracaj()

            TxtGotovina.Focus()
            TxtGotovina.SelectAll()
        End If

    End Sub
    Private Sub TxtAvans_PreviewMouseDown(sender As Object, e As MouseButtonEventArgs)
        Dim tb As TextBox = TryCast(sender, TextBox)
        If tb IsNot Nothing AndAlso Not tb.IsKeyboardFocusWithin Then
            tb.Focus()
            tb.SelectAll()
            e.Handled = True
        End If
    End Sub
    Private Sub TxtAvans_LostFocus(sender As Object, e As RoutedEventArgs)
        If IsNumeric(TxtAvans.Text) Then
            TxtAvans.Text = FormatNumber(TxtAvans.Text, 2,,, TriState.True)
        Else
            TxtAvans.Text = "0.00"
        End If
    End Sub

#End Region


#Region "Parametri fiskalnog"
    Private Sub CmbVrstaRacuna_SelectionChanged(sender As Object, e As SelectionChangedEventArgs)

        If CmbVrstaRacuna.SelectedIndex > -1 Then TxtSifraVrsteRacuna.Text = CmbVrstaRacuna.SelectedValue

    End Sub

    Private Sub CmbTransakcija_SelectionChanged(sender As Object, e As SelectionChangedEventArgs)

        If CmbTransakcija.SelectedIndex > -1 Then TxtSifraTransakcije.Text = CmbTransakcija.SelectedValue

        'If CmbTransakcija.SelectedValue = 2 And FRacun.Fiskalizovano = False Then
        '    If IsNumeric(TxtUkupno.Text) And TxtUkupno.Text > 0 Then
        '        MsgBox("Iznos mora biti u minusu!", MsgBoxStyle.Exclamation)
        '        CmbTransakcija.SelectedValue = 1
        '        Exit Sub
        '    Else
        '        Refundacija()
        '        IzracunajPovracaj()
        '    End If


        'End If

    End Sub

    Private Sub CmbIdentifikacije_SelectionChanged(sender As Object, e As SelectionChangedEventArgs)

        If CmbIdentifikacije.SelectedIndex > -1 Then TxtSifraIdentifikacije.Text = CmbIdentifikacije.SelectedValue

    End Sub

    Private Sub TxtIdentifikacija_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If e.Key = Key.Enter Then
            e.Handled = True

            Dim kupac As Kupci = DajKupca(PrijavljenaProdavnica, TxtIdentifikacija.Text)
            If kupac IsNot Nothing Then
                TxtNazivKupca.Text = kupac.Naziv
                TxtAdresa.Text = kupac.Adresa
                TxtMesto.Text = kupac.Mesto
            Else
                MsgBox("Kupac sa unetom identifikacijom ne postoji!", MsgBoxStyle.Exclamation)
                TxtNazivKupca.Text = ""
                TxtAdresa.Text = ""
                TxtMesto.Text = ""
            End If
        End If
    End Sub
    Private Sub TxtNazivKupca_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If e.Key = Key.Enter Then TxtAdresa.Focus()

    End Sub

    Private Sub TxtAdresa_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If e.Key = Key.Enter Then TxtMesto.Focus()
    End Sub

    Private Sub TxtMesto_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If e.Key = Key.Enter Then CmdSnimiKupca.Focus()
    End Sub

#End Region


#Region "FUNKCIJE"
    Function IzracunajPovracaj() As Double
        Dim OstaloZaGotovinu As Double
        Dim OstalaPlacanjaUkupno As Double
        Dim Povracaj As Double

        OstalaPlacanjaUkupno = CDbl(TxtKartica.Text) + CDbl(TxtCek.Text) + CDbl(TxtVirman.Text) + CDbl(TxtVaucer.Text) + CDbl(TxtIPS.Text) + CDbl(TxtOstalo.Text) + CDbl(TxtAvans.Text)

        OstaloZaGotovinu = CDbl(TxtUkupno.Text) - OstalaPlacanjaUkupno
        Povracaj = CDbl(TxtGotovina.Text) - OstaloZaGotovinu

        TxtGotovina.Text = FormatNumber(TxtGotovina.Text, 2,,, TriState.True)

        TxtKartica.Text = FormatNumber(TxtKartica.Text, 2,,, TriState.True)
        TxtCek.Text = FormatNumber(TxtCek.Text, 2,,, TriState.True)
        TxtVirman.Text = FormatNumber(TxtVirman.Text, 2,,, TriState.True)
        TxtVaucer.Text = FormatNumber(TxtVaucer.Text, 2,,, TriState.True)
        TxtIPS.Text = FormatNumber(TxtIPS.Text, 2,,, TriState.True)
        TxtOstalo.Text = FormatNumber(TxtOstalo.Text, 2,,, TriState.True)
        TxtAvans.Text = FormatNumber(TxtAvans.Text, 2,,, TriState.True)

        TxtPovracaj.Text = FormatNumber(Povracaj, 2,,, TriState.True)

        Return Povracaj

    End Function
    Sub Refundacija()
        If IsNumeric(TxtGotovina.Text) And TxtGotovina.Text > 0 Then
            TxtGotovina.Text *= -1
            TxtGotovina.Text = FormatNumber(TxtGotovina.Text, 2,,, TriState.True)
        End If
        If IsNumeric(TxtKartica.Text) And TxtKartica.Text > 0 Then
            TxtKartica.Text *= -1
            TxtKartica.Text = FormatNumber(TxtKartica.Text, 2,,, TriState.True)
        End If
        If IsNumeric(TxtCek.Text) And TxtCek.Text > 0 Then
            TxtCek.Text *= -1
            TxtCek.Text = FormatNumber(TxtCek.Text, 2,,, TriState.True)
        End If
        If IsNumeric(TxtVirman.Text) And TxtVirman.Text > 0 Then
            TxtVirman.Text *= -1
            TxtVirman.Text = FormatNumber(TxtVirman.Text, 2,,, TriState.True)
        End If
        If IsNumeric(TxtVaucer.Text) And TxtVaucer.Text > 0 Then
            TxtVaucer.Text *= -1
            TxtVaucer.Text = FormatNumber(TxtVaucer.Text, 2,,, TriState.True)
        End If
        If IsNumeric(TxtIPS.Text) And TxtIPS.Text > 0 Then
            TxtIPS.Text *= -1
            TxtIPS.Text = FormatNumber(TxtIPS.Text, 2,,, TriState.True)
        End If
        If IsNumeric(TxtOstalo.Text) And TxtOstalo.Text > 0 Then
            TxtOstalo.Text *= -1
            TxtOstalo.Text = FormatNumber(TxtOstalo.Text, 2,,, TriState.True)
        End If
        If IsNumeric(TxtAvans.Text) And TxtAvans.Text > 0 Then
            TxtAvans.Text *= -1
            TxtAvans.Text = FormatNumber(TxtAvans.Text, 2,,, TriState.True)
        End If

        Dim Suma As Double
        Suma = CDbl(TxtUkupno.Text) - (CDbl(TxtGotovina.Text) + CDbl(TxtKartica.Text) + CDbl(TxtCek.Text) + CDbl(TxtVaucer.Text) + CDbl(TxtVirman.Text) + CDbl(TxtIPS.Text) + CDbl(TxtOstalo.Text) + CDbl(TxtAvans.Text))
        TxtPovracaj.Text = FormatNumber(Suma, 2,,, TriState.True)

        If Suma <> 0 Then
            MsgBox("Proverite unete vrednosi za plaćanja", MsgBoxStyle.Exclamation)
        End If

    End Sub
    Function DajPovracaj(iznos As Double, gotovina As Double) As Double
        Dim resp As Double

        If gotovina >= iznos Then
            TxtGotovina.Text = FormatNumber(iznos, 2,,, TriState.True)
            resp = 0
        End If

        Return resp
    End Function
    Function SnimanjeVrstePlacanja() As Response
        Dim resp As New Response

        If CmbTransakcija.SelectedValue = 2 Then
            Refundacija()
            IzracunajPovracaj()

            If TxtGotovina.Text < 0 Then
                resp = SnimiVrstuPlacanja(PrijavljenaProdavnica, PrijavljenaKasaSifra, Parametri.BrojFiskalnogRacuna, 1, TxtGotovina.Text)
            End If
            If TxtKartica.Text < 0 Then
                resp = SnimiVrstuPlacanja(PrijavljenaProdavnica, PrijavljenaKasaSifra, Parametri.BrojFiskalnogRacuna, 2, TxtKartica.Text)
            End If
            If TxtCek.Text < 0 Then
                resp = SnimiVrstuPlacanja(PrijavljenaProdavnica, PrijavljenaKasaSifra, Parametri.BrojFiskalnogRacuna, 3, TxtCek.Text)
            End If
            If TxtVirman.Text < 0 Then
                resp = SnimiVrstuPlacanja(PrijavljenaProdavnica, PrijavljenaKasaSifra, Parametri.BrojFiskalnogRacuna, 4, TxtVirman.Text)
            End If
            If TxtVaucer.Text < 0 Then
                resp = SnimiVrstuPlacanja(PrijavljenaProdavnica, PrijavljenaKasaSifra, Parametri.BrojFiskalnogRacuna, 5, TxtVaucer.Text)
            End If
            If TxtIPS.Text < 0 Then
                resp = SnimiVrstuPlacanja(PrijavljenaProdavnica, PrijavljenaKasaSifra, Parametri.BrojFiskalnogRacuna, 6, TxtIPS.Text)
            End If
            If TxtOstalo.Text < 0 Then
                resp = SnimiVrstuPlacanja(PrijavljenaProdavnica, PrijavljenaKasaSifra, Parametri.BrojFiskalnogRacuna, 7, TxtOstalo.Text)
            End If
        Else
            If TxtGotovina.Text > 0 Then
                Dim Gotovina As Double = 0
                Gotovina = TxtUkupno.Text - TxtKartica.Text - TxtCek.Text - TxtVaucer.Text - TxtVirman.Text - TxtIPS.Text - TxtOstalo.Text - TxtAvans.Text
                resp = SnimiVrstuPlacanja(PrijavljenaProdavnica, PrijavljenaKasaSifra, Parametri.BrojFiskalnogRacuna, 1, Gotovina)
            End If
            If TxtKartica.Text > 0 Then
                resp = SnimiVrstuPlacanja(PrijavljenaProdavnica, PrijavljenaKasaSifra, Parametri.BrojFiskalnogRacuna, 2, TxtKartica.Text)
            End If
            If TxtCek.Text > 0 Then
                resp = SnimiVrstuPlacanja(PrijavljenaProdavnica, PrijavljenaKasaSifra, Parametri.BrojFiskalnogRacuna, 3, TxtCek.Text)
            End If
            If TxtVirman.Text > 0 Then
                resp = SnimiVrstuPlacanja(PrijavljenaProdavnica, PrijavljenaKasaSifra, Parametri.BrojFiskalnogRacuna, 4, TxtVirman.Text)
            End If
            If TxtVaucer.Text > 0 Then
                resp = SnimiVrstuPlacanja(PrijavljenaProdavnica, PrijavljenaKasaSifra, Parametri.BrojFiskalnogRacuna, 5, TxtVaucer.Text)
            End If
            If TxtIPS.Text > 0 Then
                resp = SnimiVrstuPlacanja(PrijavljenaProdavnica, PrijavljenaKasaSifra, Parametri.BrojFiskalnogRacuna, 6, TxtIPS.Text)
            End If
            If TxtOstalo.Text > 0 Then
                resp = SnimiVrstuPlacanja(PrijavljenaProdavnica, PrijavljenaKasaSifra, Parametri.BrojFiskalnogRacuna, 7, TxtOstalo.Text)
            End If
        End If


        Return resp
    End Function
    Function UpdateZaglavlje(Prodavnica As Integer, Kasa As Integer, Broj As Integer, VrstaRacuna As Integer, Transakcija As Integer,
                                   ReferentniDokument As String, ReferentnoVreme As String, VrstaIdentifikacije As Integer, Identifikacija As String) As Response

        Dim fracun As New FiskalniRacun
        fracun.Prodavnica = Prodavnica
        fracun.Kasa = Kasa
        fracun.Broj = Broj
        fracun.VrstaRacuna = VrstaRacuna
        fracun.Transakcija = Transakcija
        fracun.ReferentniDokument = ReferentniDokument
        fracun.ReferentnoVreme = ReferentnoVreme
        fracun.VrstaIdentifikacije = VrstaIdentifikacije
        fracun.Identifikacija = Identifikacija

        Dim resp As New Response
        resp = UpdateFRZaglavlje(fracun)

        Return resp
    End Function
    Function Lager() As Response
        Dim resp As New Response
        resp.Status = "OK"
        Dim stavke As List(Of FiskalniRacunStavka) = DajFRStavkeZaBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra, Parametri.BrojFiskalnogRacuna)

        For n = 0 To stavke.Count - 1
            resp = SkidanjeSaStanja(PrijavljenaProdavnica, stavke(n).SifraArtikla, stavke(n).Kolicina)
        Next

        Return resp
    End Function
    Public Function FiskalniFajl(directoryPath As String, fileName As String, content As String) As String
        Try
            If Not Directory.Exists(directoryPath) Then
                Directory.CreateDirectory(directoryPath)
            End If

            Dim fullPath As String = Path.Combine(directoryPath, fileName)

            File.WriteAllText(fullPath, content, Encoding.ASCII)
            Return "OK"
        Catch ex As Exception
            Return ex.Message
        End Try

    End Function
    Function TxtZaglavlje(FRBroj As Integer, FRVrstaRacuna As Integer, FRTransakcija As Integer, FRGotovina As Double, FRKartica As Double, FRCek As Double,
                      FRVirman As Double, FRVaucer As Double, FRIPS As Double, FROstalo As Double, FRIdentifikacija As String, FRReferentniDokument As String,
                      FRReferentnoVreme As String, FRAvans As Double, FRAvansPDV As Double) As String
        Dim zaglavlje As String

        Dim frgot As Double = FRGotovina
        If frgot < 0 Then frgot *= -1
        Dim frkar As Double = FRKartica
        If frkar < 0 Then frkar *= -1
        Dim frcek_ As Double = FRCek
        If frcek_ < 0 Then frcek_ *= -1
        Dim frvir As Double = FRVirman
        If frvir < 0 Then frvir *= -1
        Dim frvau As Double = FRVaucer
        If frvau < 0 Then frvau *= -1
        Dim frips_ As Double = FRIPS
        If frips_ < 0 Then frips_ *= -1
        Dim frost As Double = FROstalo
        If frost < 0 Then frost *= -1
        Dim fravans_ As Double = FRAvans
        If fravans_ < 0 Then fravans_ *= -1
        Dim fravanspdv_ As Double = FRAvansPDV
        If fravanspdv_ < 0 Then fravanspdv_ *= -1

        zaglavlje = "dateAndTimeOfIssue:" & vbCrLf _
                    & "invoiceNumber:350/Perfect-MP v1.0" & vbCrLf _
                    & "invoiceType:" & FRVrstaRacuna & vbCrLf _
                    & "transactionType:" & FRTransakcija & vbCrLf _
                    & "payment:1;" & FormatNumber(frgot, 2,,, TriState.False) & vbCrLf _
                    & "payment:2;" & FormatNumber(frkar, 2,,, TriState.False) & vbCrLf _
                    & "payment:3;" & FormatNumber(frcek_, 2,,, TriState.False) & vbCrLf _
                    & "payment:4;" & FormatNumber(frvir, 2,,, TriState.False) & vbCrLf _
                    & "payment:5;" & FormatNumber(frvau, 2,,, TriState.False) & vbCrLf _
                    & "payment:6;" & FormatNumber(frips_, 2,,, TriState.False) & vbCrLf _
                    & "payment:7;" & FormatNumber(frost, 2,,, TriState.False) & vbCrLf _
                    & "cashier: " & PrijavljeniKasirIme & vbCrLf _
                    & "buyerId:" & FRIdentifikacija & vbCrLf _
                    & "buyerCostCenterId:" & vbCrLf _
                    & "referentDocumentNumber:" & FRReferentniDokument & vbCrLf _
                    & "referentDocumentDT:" & FRReferentnoVreme & vbCrLf _
                    & "advance:" & FormatNumber(fravans_, 2,,, TriState.False) & vbCrLf _
                    & "advanceTax:" & FormatNumber(fravanspdv_, 2,,, TriState.False)


        Return zaglavlje
    End Function
    Function TxtStavke() As String
        Dim stavkeFR As List(Of FiskalniRacunStavka) = DajStavkeZaFR(PrijavljenaProdavnica, PrijavljenaKasaSifra, Parametri.BrojFiskalnogRacuna)

        Dim stavke As String = ""

        For n = 0 To stavkeFR.Count - 1
            Dim kolicina As Double = stavkeFR(n).Kolicina
            If kolicina < 0 Then kolicina *= -1
            Dim iznos As Double = stavkeFR(n).Iznos
            If iznos < 0 Then iznos *= -1

            stavke += "items:;" & stavkeFR(n).NazivArtikla & "-" & stavkeFR(n).SifraArtikla & ";" & stavkeFR(n).JedinicaMere _
                    & ";" & FormatNumber(kolicina, 3,,, TriState.False) & ";" & FormatNumber(stavkeFR(n).ProdajnaCena, 2,,, TriState.False) _
                    & ";" & stavkeFR(n).PDVTarifa & ";" & FormatNumber(iznos, 2,,, TriState.False) & vbCrLf
        Next

        Return stavke
    End Function
    Function TxtFajlAsync() As String
        Dim tekst As String
        Dim tekstIdentifikacije As String, ReferentnoVreme As String, AvansPDV As Double

        If TxtIdentifikacija.Text = "" Then
            tekstIdentifikacije = ""
        Else
            tekstIdentifikacije = TxtSifraIdentifikacije.Text & ":" & TxtIdentifikacija.Text
        End If

        'If TxtReferentniDokument.Text = "" Then
        ReferentnoVreme = TxtReferentnoVreme.Text
        'Else
        '    ReferentnoVreme = Format(Now, "yyyy-MM-dd") & "T" & Format(TimeOfDay, "HH:MM:SS") & "+0002"
        'End If

        If TxtAvans.Text = 0 Then
            AvansPDV = 0
        Else
            AvansPDV = TxtAvans.Text / 6
        End If

        tekst = TxtZaglavlje(Parametri.BrojFiskalnogRacuna, TxtSifraVrsteRacuna.Text, TxtSifraTransakcije.Text, TxtGotovina.Text, TxtKartica.Text, TxtCek.Text,
                            TxtVirman.Text, TxtVaucer.Text, TxtIPS.Text, TxtOstalo.Text, tekstIdentifikacije, TxtReferentniDokument.Text,
                            ReferentnoVreme, TxtAvans.Text, AvansPDV) & vbCrLf
        tekst &= TxtStavke()
        tekst += "*END RECEIPT*"

        Return tekst
    End Function

    Async Function SnimiPFR() As Task(Of String)

        Dim podaci As New Suf
        podaci = Await DajPodatkeIzFajlaAsync(LokacijaSufOutFajla)

        If podaci.Status = "OK" Then
            podaci.Prodavnica = PrijavljenaProdavnica
            podaci.Kasa = PrijavljenaKasaSifra
            podaci.Broj = Parametri.BrojFiskalnogRacuna
            podaci.Iznos = Parametri.IznosFiskalnogRacuna

            Dim r As Response = SnimiPFRFiskalnog(podaci)
            Application.ApiSender.Enqueue(podaci)
        End If

        Return podaci.Status
    End Function

    Function SnimiNovogKupca(Prodavnica As Integer, Naziv As String, Adresa As String, Mesto As String, PIB As String,
                               StatusKupac As Boolean, StatusDobavljac As Boolean, Pasivan As Boolean, Bekap As Boolean) As Response

        Dim kupac As New Kupci
        kupac.Prodavnica = Prodavnica
        kupac.Naziv = Naziv
        kupac.Adresa = Adresa
        kupac.Mesto = Mesto
        kupac.PIB = PIB
        kupac.StatusKupac = StatusKupac
        kupac.StatusDobavljac = StatusDobavljac
        kupac.Pasivan = Pasivan
        kupac.Bekap = Bekap

        Dim resp As New Response
        resp = SnimiKupca(kupac)

        If resp.Status = "OK" Then
            'Application.ApiSender.Enqueue(kupac)

        ElseIf resp.Status = "pib" Then
            MsgBox(resp.Message, MsgBoxStyle.Exclamation)
        Else
            MsgBox("Greška prilikom snimanja kupca!", MsgBoxStyle.Exclamation)
        End If

        Return resp
    End Function

#End Region

#Region "Tasteri"
    Private Async Sub cmdFiskalniRacun_Click(sender As Object, e As RoutedEventArgs)
        'ako je fiskalizacija vec pokrenuta (F5/F6/klik), ne sme se ponovo formirati suf.in
        If FiskalizacijaUToku Then Exit Sub
        FiskalizacijaUToku = True
        Try
            Await FiskalniRacunObrada()
        Finally
            FiskalizacijaUToku = False
            Cursor = Cursors.Arrow
        End Try
    End Sub
    Private Async Function FiskalniRacunObrada() As Task
        Dim resp As New Response

        cmdFiskalniRacun.IsEnabled = False

        If CmbTransakcija.SelectedValue = 2 Then
            If TxtPovracaj.Text <> 0 Then
                MsgBox("Proverite unete vrednosi za plaćanja", MsgBoxStyle.Exclamation)
                cmdFiskalniRacun.IsEnabled = True
                Exit Function
            End If
        End If

        If IzracunajPovracaj() = TxtUkupno.Text * -1 Then
            TxtGotovina.Text = FormatNumber(TxtUkupno.Text, 2,,, TriState.False)
        End If

        If IzracunajPovracaj() < 0 Then
            MsgBox("Greška u naplati!", MsgBoxStyle.Exclamation)
            TxtGotovina.Focus()
            TxtGotovina.SelectAll()
            cmdFiskalniRacun.IsEnabled = True
            Exit Function
        End If

        File.Delete(LokacijaSufOutFajla)

        Dim fracun As FiskalniRacun = DajFRacunZaBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra, Parametri.BrojFiskalnogRacuna)

        If POSUredjajPrikljucen Then
            KarticaStatus = ""
            If IsNumeric(TxtKartica.Text) And fracun.Fiskalizovano = False Then
                If CDbl(TxtKartica.Text) > 0 Then
                    KarticaIznos = CDbl(TxtKartica.Text)
                    Dim winP As New winPOS
                    Me.Topmost = False
                    winP.Topmost = True
                    winP.ShowDialog()

                    Me.Topmost = True

                    If KarticaStatus <> "OK" Then
                        cmdFiskalniRacun.IsEnabled = True
                        Exit Function
                    End If
                End If
            End If
        End If

        If fracun.Fiskalizovano = False Then
            resp = Lager()
            If resp.Status = "OK" Then
                fracun.Fiskalizovano = True
                'resp = BekapFiskalniRacun(fracun)
            End If
        End If

        Dim tekst As String = TxtFajlAsync()
        FiskalniFajl(LokacijaFiskalnogTXT, NazivFajla, tekst)
        FiskalniFajl(LokacijaFiskalnogTXT2, NazivFajla, tekst)

        Cursor = Cursors.Wait
        If Await SnimiPFR() = "OK" Then
            Parametri.Refundacija = False
            Parametri.PredracunNoviBroj = 0

            resp = SnimanjeVrstePlacanja()
            resp = UpdateZaglavlje(PrijavljenaProdavnica, PrijavljenaKasaSifra, Parametri.BrojFiskalnogRacuna,
                                    TxtSifraVrsteRacuna.Text, TxtSifraTransakcije.Text, TxtReferentniDokument.Text, TxtReferentnoVreme.Text,
                                    TxtSifraIdentifikacije.Text, TxtIdentifikacija.Text)
            resp = FiskalizacijaRacuna(PrijavljenaProdavnica, PrijavljenaKasaSifra, Parametri.BrojFiskalnogRacuna)

            Application.ApiSender.Enqueue(fracun)

            Displej.BrisiDisplej()

            Close()
        Else
            File.Delete(LokacijaSufInFajla)
            MsgBox("Greška u fiskalizaciji!", MsgBoxStyle.Exclamation)
            cmdFiskalniRacun.IsEnabled = True
        End If
        Cursor = Cursors.Arrow

    End Function
    Private Sub CmdOdustajanje_Click(sender As Object, e As RoutedEventArgs)
        Parametri.OdustaniOdFiskalizacije = True
        Close()
    End Sub
    Private Sub CmdPrilogUzRacunA4_Click(sender As Object, e As RoutedEventArgs)

        Me.Topmost = False
        StampajPrilogA42()
        Me.Topmost = True
    End Sub

    Private Sub CmdPrilogUzRacun_Click(sender As Object, e As RoutedEventArgs)
        Me.Topmost = False
        StampajPrilog80mm()
        Me.Topmost = True
    End Sub

    Private Sub CmdSnimiKupca_Click(sender As Object, e As RoutedEventArgs)

        Dim resp As New Response
        resp = SnimiNovogKupca(PrijavljenaProdavnica, TxtNazivKupca.Text, TxtAdresa.Text, TxtMesto.Text, TxtIdentifikacija.Text, True, False, False, False)

        If resp.Status = "Error" Then
            MsgBox("Greška prilikom snimanja kupca!", MsgBoxStyle.Exclamation)
        End If

    End Sub

#End Region

#Region "Prevod"
    Sub Prevod()

        LblVrstaRacuna.Content = Recnik.DajRec("Vrsta računa", Kineski)
        LblTransakcija.Content = Recnik.DajRec("Transakcija", Kineski)
        LblVrstaIdentifikacije.Text = Recnik.DajRec("Vrsta identifikacije", Kineski)
        LblPIBiliJMBG.Content = Recnik.DajRec("PIB ili JMBG", Kineski)
        LblReferentniDokument.Content = Recnik.DajRec("Referentni dokument", Kineski)
        LblReferentnoVreme.Content = Recnik.DajRec("Referentno vreme", Kineski)
        lblUkupno.Content = Recnik.DajRec("UKUPNO", Kineski)
        lblGotovina.Content = Recnik.DajRec("GOTOVINA (Cash)", Kineski)
        lblKartica.Content = Recnik.DajRec("KARTICA (Card)", Kineski)
        lblCek.Content = Recnik.DajRec("ČEK (Check)", Kineski)
        LblVirman.Content = Recnik.DajRec("Wire Transfer VIRMAN", Kineski)
        LblVaucer.Content = Recnik.DajRec("Voucher", Kineski)
        LblIPS.Content = Recnik.DajRec("Mobile Money IPS", Kineski)
        LblOstalo.Content = Recnik.DajRec("Other", Kineski)
        LblAvans.Content = Recnik.DajRec("AVANS", Kineski)
        lblPovracaj.Content = Recnik.DajRec("POVRAĆAJ", Kineski)

        tbFiskalniRacun_.Text = Recnik.DajRec("FISKALNI RAČUN", Kineski)
        cmdFiskalniRacun.ToolTip = Recnik.DajRec("FISKALNI RAČUN", Kineski)
        tbOdustajanje.Text = Recnik.DajRec("ODUSTANI", Kineski)
        CmdOdustajanje.ToolTip = Recnik.DajRec("ODUSTANI OD ŠTAMPE", Kineski)
        tbPrilogA4.Text = Recnik.DajRec("PRILOG UZ FISKALNI RAČUN A4", Kineski)
        CmdPrilogUzRacunA4.ToolTip = Recnik.DajRec("PRILOG UZ FISKALNI RAČUN A4", Kineski)
        tbPrilog.Text = Recnik.DajRec("PRILOG UZ FISKALNI RAČUN", Kineski)
        CmdPrilogUzRacun.ToolTip = Recnik.DajRec("PRILOG UZ FISKALNI RAČUN", Kineski)

    End Sub

    Public Sub StampajPrilogA4()
        ' Uzimanje podrazumevanog štampača
        Dim server As New LocalPrintServer()
        Dim queue As PrintQueue = server.DefaultPrintQueue

        Dim dlg As New PrintDialog()
        If StampaPrilogaDirektnoNaStampac = False Then
            If dlg.ShowDialog() <> True Then Return
        End If

        'Dim OsnovniPodaciProdavnice As OsnovniPodaci = DajOsnovnePodatke(PrijavljenaProdavnica)


        ' Kreiranje "papira" za štampu
        Dim visual As New DrawingVisual()
        Dim pixelsPerDip As Double = VisualTreeHelper.GetDpi(visual).PixelsPerDip

        Using dc As DrawingContext = visual.RenderOpen()
            Dim y As Double = 50 ' početna pozicija po Y osi
            Dim x As Double = 50

            CrtajTekst("* * * * * * * * * * OVO NIJE FISKALNI RAČUN * * * * * * * * * * *", 16, pixelsPerDip, dc, 50, y, True)

            y += 50

            CrtajTekst(SetProdavnice.NazivProdavnice, 20, pixelsPerDip, dc, 50, y, True)

            y += 30

            CrtajTekst("PIB: " & SetProdavnice.PIB & ", Žiro račun: " & SetProdavnice.MaticniBroj, 16, pixelsPerDip, dc, 50, y, True)

            y += 30

            CrtajTekst("PIB kupca: " & TxtIdentifikacija.Text, 16, pixelsPerDip, dc, 50, y, True)

            y += 50

            'CrtajTekst("Prilog uz fiskalni račun br: " & Parametri.BrojFiskalnogRacuna & "/" & Parametri.BrojFiskalnogRacuna & " PP", 20, pixelsPerDip, dc, 50, y, True)
            CrtajTekst("Prilog uz fiskalni račun ", 20, pixelsPerDip, dc, 50, y, True)

            y += 40

            CrtajTekst("Mesto i datum izdavanja: " & SetProdavnice.Mesto & ", " & Format(Parametri.DatumFiskalnogRacuna, "dd-MM-yyyy"), 14, pixelsPerDip, dc, 50, y, True)

            y += 50

            CrtajTekst("Rbr", 14, pixelsPerDip, dc, 50, y, True)
            CrtajTekst("Šifra", 14, pixelsPerDip, dc, 100, y, True)
            CrtajTekst("Naziv", 14, pixelsPerDip, dc, 200, y, True)
            CrtajTekst("JM", 14, pixelsPerDip, dc, 450, y, True)
            CrtajTekst("Količina", 14, pixelsPerDip, dc, 520, y, True)
            CrtajTekst("Cena", 14, pixelsPerDip, dc, 630, y, True)
            CrtajTekst("Iznos", 14, pixelsPerDip, dc, 730, y, True)
            y += 20
            Dim pen As New Pen(Brushes.Black, 1.5)
            dc.DrawLine(pen, New Point(x, y), New Point(x + 750, y))

            y += 20
            Dim rbr As Integer = 1
            For Each s In FRacun.Stavke

                CrtajTekst(rbr, 14, pixelsPerDip, dc, 50, y, False)
                CrtajTekst(s.SifraArtikla, 14, pixelsPerDip, dc, 100, y, False)
                CrtajTekst(s.NazivArtikla, 14, pixelsPerDip, dc, 200, y, False)
                CrtajTekst(s.JedinicaMere, 14, pixelsPerDip, dc, 450, y, False)
                CrtajTekst(s.Kolicina.ToString("###,##0"), 14, pixelsPerDip, dc, 570, y, False, FlowDirection.RightToLeft)
                CrtajTekst(s.ProdajnaCena.ToString("###,##0.00"), 14, pixelsPerDip, dc, 660, y, False, FlowDirection.RightToLeft)
                CrtajTekst(s.Iznos.ToString("###,##0.00"), 14, pixelsPerDip, dc, 760, y, False, FlowDirection.RightToLeft)

                y += 20
                rbr += 1
            Next

            y += 20
            dc.DrawLine(pen, New Point(x, y), New Point(x + 750, y))

            y += 20
            CrtajTekst("UKUPNO   (" & Valuta & "): ", 14, pixelsPerDip, dc, 550, y, True)
            CrtajTekst(FormatNumber(TxtUkupno.Text, 2,,, TriState.True), 14, pixelsPerDip, dc, 760, y, True, FlowDirection.RightToLeft)
            y += 40
            'CrtajTekst("PFR broj: " & PFRBrojKase & " " & Parametri.BrojFiskalnogRacuna, 14, pixelsPerDip, dc, 50, y, True)
            CrtajTekst("NAPOMENA:", 14, pixelsPerDip, dc, 50, y, True)
            y += 18
            CrtajTekst("Ovaj dokument je prilog uz izdati fiskalni račun i ne može se samostalno koristiti za odbitak predhodnog PDV-a", 14, pixelsPerDip, dc, 50, y, False)
            y += 25
            CrtajTekst(PrijavljenaKasa & " / " & Parametri.BrojFiskalnogRacuna, 16, pixelsPerDip, dc, 50, y, False)

            y += 50

            CrtajTekst("* * * * * * * * * * OVO NIJE FISKALNI RAČUN * * * * * * * * * * *", 16, pixelsPerDip, dc, 50, y, True)

        End Using

        ' Štampa
        If StampaPrilogaDirektnoNaStampac Then
            Dim writer As XpsDocumentWriter = PrintQueue.CreateXpsDocumentWriter(queue)
            writer.Write(visual)
        Else
            dlg.PrintVisual(visual, "Štampa priloga")
        End If



    End Sub

    Public Sub StampajPrilogA42()
        ' Uzimanje podrazumevanog štampača
        Dim server As New LocalPrintServer()
        Dim queue As PrintQueue = server.DefaultPrintQueue

        Dim dlg As New PrintDialog()
        If StampaPrilogaDirektnoNaStampac = False Then
            If dlg.ShowDialog() <> True Then Return
        End If

        ' Kreiranje "papira" za štampu
        Dim visual As New DrawingVisual()
        Dim pixelsPerDip As Double = VisualTreeHelper.GetDpi(visual).PixelsPerDip

        Dim y As Double = 50 ' početna pozicija po Y osi
        Dim pages As New List(Of DrawingVisual)

        Dim dc As DrawingContext = Nothing

        visual = NovaStrana(pages, pixelsPerDip, dc, y, True)

        Const DonjaMargina As Double = 1000

        Dim rbr As Integer = 1

        For Each s In FRacun.Stavke

            If y > DonjaMargina Then

                visual = NovaStrana(pages, pixelsPerDip, dc, y, False)

            End If

            CrtajTekst(rbr, 14, pixelsPerDip, dc, 50, y, False)
            CrtajTekst(s.SifraArtikla, 14, pixelsPerDip, dc, 100, y, False)
            CrtajTekst(s.NazivArtikla, 14, pixelsPerDip, dc, 200, y, False)
            CrtajTekst(s.JedinicaMere, 14, pixelsPerDip, dc, 450, y, False)

            CrtajTekst(s.Kolicina.ToString("###,##0"), 14, pixelsPerDip, dc, 570, y, False, FlowDirection.RightToLeft)

            CrtajTekst(s.ProdajnaCena.ToString("###,##0.00"), 14, pixelsPerDip, dc, 660, y, False, FlowDirection.RightToLeft)

            CrtajTekst(s.Iznos.ToString("###,##0.00"), 14, pixelsPerDip, dc, 760, y, False, FlowDirection.RightToLeft)

            y += 20

            rbr += 1

        Next

        y += 20
        'dc.DrawLine(Pen, New Point(x, y), New Point(x + 750, y))
        Dim pen As New Pen(Brushes.Black, 1)
        dc.DrawLine(pen, New Point(50, y), New Point(780, y))

        y += 20
        CrtajTekst("UKUPNO   (" & Valuta & "): ", 14, pixelsPerDip, dc, 550, y, True)
        CrtajTekst(FormatNumber(TxtUkupno.Text, 2,,, TriState.True), 14, pixelsPerDip, dc, 760, y, True, FlowDirection.RightToLeft)
        y += 40
        'CrtajTekst("PFR broj: " & PFRBrojKase & " " & Parametri.BrojFiskalnogRacuna, 14, pixelsPerDip, dc, 50, y, True)
        CrtajTekst("NAPOMENA:", 14, pixelsPerDip, dc, 50, y, True)
        y += 18
        CrtajTekst("Ovaj dokument je prilog uz izdati fiskalni račun i ne može se samostalno koristiti za odbitak predhodnog PDV-a", 14, pixelsPerDip, dc, 50, y, False)
        y += 25
        CrtajTekst(PrijavljenaKasa & " / " & Parametri.BrojFiskalnogRacuna, 16, pixelsPerDip, dc, 50, y, False)

        y += 100
        dc.DrawLine(pen, New Point(50, y), New Point(250, y))
        dc.DrawLine(pen, New Point(550, y), New Point(780, y))

        y += 15
        CrtajTekst("Račun primio", 14, pixelsPerDip, dc, 50, y, False)
        CrtajTekst("Fakturisao", 14, pixelsPerDip, dc, 550, y, False)

        y += 75
        CrtajTekst("* * * * * * * * * * OVO NIJE FISKALNI RAČUN * * * * * * * * * * *", 16, pixelsPerDip, dc, 50, y, True)

        dc.Close()

        Dim doc As New FixedDocument()

        For Each v In pages

            Dim page As New FixedPage()

            page.Width = 816
            page.Height = 1056

            page.Children.Add(New VisualHost(v))

            Dim content As New PageContent()

            CType(content, IAddChild).AddChild(page)

            doc.Pages.Add(content)

        Next

        If StampaPrilogaDirektnoNaStampac Then

            Dim writer As XpsDocumentWriter =
                PrintQueue.CreateXpsDocumentWriter(queue)

            writer.Write(doc.DocumentPaginator)

        Else

            dlg.PrintDocument(
                doc.DocumentPaginator,
                "Štampa priloga")

        End If
    End Sub

    Public Sub StampajPrilog80mm()
        ' Uzimanje podrazumevanog štampača
        Dim server As New LocalPrintServer()
        Dim queue As PrintQueue = server.DefaultPrintQueue

        Dim dlg As New PrintDialog()
        If StampaPrilogaDirektnoNaStampac = False Then
            If dlg.ShowDialog() <> True Then Return
        End If

        'Dim OsnovniPodaciProdavnice As OsnovniPodaci = DajOsnovnePodatke(PrijavljenaProdavnica)


        ' Kreiranje "papira" za štampu
        Dim visual As New DrawingVisual()
        Dim pixelsPerDip As Double = VisualTreeHelper.GetDpi(visual).PixelsPerDip

        Using dc As DrawingContext = visual.RenderOpen()
            Dim y As Double = 10 ' početna pozicija po Y osi
            Dim x As Double = 4
            Dim SirinaPapira As Double = 72

            PDH.DrawTextMM(dc, "***** OVO NIJE FISKALNI RAČUN *****", "Arial", 12, x, y, SirinaPapira, "center", pixelsPerDip)

            y += 10

            PDH.DrawTextMM(dc, SetProdavnice.NazivProdavnice, "Arial", 16, x, y, SirinaPapira, "center", pixelsPerDip)

            y += 5

            PDH.DrawTextMM(dc, "PIB: " & SetProdavnice.PIB, "Arial", 12, x, y, SirinaPapira, "center", pixelsPerDip)

            y += 5

            PDH.DrawTextMM(dc, "Žiro račun: " & SetProdavnice.MaticniBroj, "Arial", 12, x, y, SirinaPapira, "center", pixelsPerDip)

            y += 10

            PDH.DrawTextMM(dc, "PIB kupca: " & TxtIdentifikacija.Text, "Arial", 12, x, y, SirinaPapira, "center", pixelsPerDip)

            y += 10

            PDH.DrawTextMM(dc, "Prilog uz fiskalni račun", "Arial", 16, x, y, SirinaPapira, "center", pixelsPerDip)

            y += 5

            PDH.DrawTextMM(dc, "Mesto i datum izdavanja: " & SetProdavnice.Mesto & ", " & Format(Parametri.DatumFiskalnogRacuna, "dd-MM-yyyy"), "Arial", 12, x, y, SirinaPapira, "center", pixelsPerDip)

            y += 15

            'PDH.DrawTextMM(dc, "Rbr", "Arial", 10, 4, y, SirinaPapira, "left", pixelsPerDip)
            PDH.DrawTextMM(dc, "Šifra", "Arial", 10, 8, y, SirinaPapira, "left", pixelsPerDip)
            PDH.DrawTextMM(dc, "Naziv", "Arial", 10, 17, y, SirinaPapira, "left", pixelsPerDip)
            'PDH.DrawTextMM(dc, "JM", "Arial", 10, 40, y, SirinaPapira, "left", pixelsPerDip)
            PDH.DrawTextMM(dc, "Kol", "Arial", 10, 40, y, SirinaPapira, "left", pixelsPerDip)
            PDH.DrawTextMM(dc, "Cena", "Arial", 10, 50, y, SirinaPapira, "left", pixelsPerDip)
            PDH.DrawTextMM(dc, "Iznos", "Arial", 10, 65, y, SirinaPapira, "left", pixelsPerDip)

            y += 4
            Dim pen As New Pen(Brushes.Black, 0.5)
            PDH.DrawLineMM(dc, 3, y, 72, y, pen)

            y += 2
            Dim rbr As Integer = 1
            For Each s In FRacun.Stavke
                'PDH.DrawTextMM(dc, rbr, "Arial", 10, 4, y, SirinaPapira, "left", pixelsPerDip)
                PDH.DrawTextMM(dc, s.SifraArtikla, "Arial", 10, 8, y, SirinaPapira, "left", pixelsPerDip)
                PDH.DrawTextMM(dc, s.NazivArtikla, "Arial", 10, 17, y, 23, "left", pixelsPerDip)
                'PDH.DrawTextMM(dc, s.JedinicaMere, "Arial", 10, 40, y, SirinaPapira, "left", pixelsPerDip)
                PDH.DrawTextMM(dc, s.Kolicina, "Arial", 10, 40, y, SirinaPapira, "left", pixelsPerDip)
                PDH.DrawTextMM(dc, s.ProdajnaCena.ToString("###,##0.00"), "Arial", 10, -12, y, SirinaPapira, "right", pixelsPerDip)
                PDH.DrawTextMM(dc, s.Iznos.ToString("###,##0.00"), "Arial", 10, 0, y, SirinaPapira, "right", pixelsPerDip)

                y += 6
                rbr += 1
            Next

            y += 5
            PDH.DrawLineMM(dc, 3, y, 72, y, pen)

            y += 5
            PDH.DrawTextMM(dc, "UKUPNO   (" & Valuta & "): ", "Arial", 14, 8, y, SirinaPapira, "left", pixelsPerDip)
            PDH.DrawTextMM(dc, FormatNumber(TxtUkupno.Text, 2,,, TriState.True), "Arial", 14, 0, y, SirinaPapira, "right", pixelsPerDip)

            y += 15

            PDH.DrawTextMM(dc, "NAPOMENA:", "Arial", 10, 8, y, SirinaPapira, "left", pixelsPerDip)
            y += 5
            PDH.DrawTextMM(dc, "Ovaj dokument je prilog uz izdati fiskalni račun i ne može se samostalno koristiti za odbitak predhodnog PDV-a", "Arial", 10, 8, y, SirinaPapira - 5, "left", pixelsPerDip)
            y += 10
            PDH.DrawTextMM(dc, PrijavljenaKasa & " / " & Parametri.BrojFiskalnogRacuna, "Arial", 12, 8, y, SirinaPapira, "left", pixelsPerDip)
            y += 10
            PDH.DrawTextMM(dc, "***** OVO NIJE FISKALNI RAČUN *****", "Arial", 12, x, y, SirinaPapira, "center", pixelsPerDip)

        End Using

        ' Štampa
        If StampaPrilogaDirektnoNaStampac Then
            Dim writer As XpsDocumentWriter = PrintQueue.CreateXpsDocumentWriter(queue)
            writer.Write(visual)
        Else
            dlg.PrintVisual(visual, "Štampa priloga")
        End If



    End Sub

    Sub CrtajTekst(tekst As String, fntSize As Double, pxslPerDip As Double, dc As DrawingContext, x As Double, y As Double, Optional fBold As Boolean = False, Optional ravnanje As FlowDirection = FlowDirection.LeftToRight)
        Dim kojifont As String = "Segoe UI"
        If fBold Then
            kojifont = "Segoe UI Semibold"
        End If

        Dim tf As Typeface = New Typeface(kojifont)

        Dim paragraf As New FormattedText(
                tekst,
                CultureInfo.CurrentCulture,
                ravnanje,
                tf,
                fntSize,
                Brushes.Black,
                pxslPerDip)

        dc.DrawText(paragraf, New Point(x, y))

    End Sub


    ' Pretvara milimetre u WPF jedinice (1/96 inča)
    Public Function MmToUnits(mm As Double) As Double
        Return mm * 96.0 / 25.4
    End Function

    ' Pretvara WPF jedinice u milimetre
    Public Function UnitsToMm(units As Double) As Double
        Return units * 25.4 / 96.0
    End Function

    Private Sub CrtajZaglavljeTabele(
        dc As DrawingContext,
        pixelsPerDip As Double,
        ByRef y As Double)

        CrtajTekst("Rbr", 14, pixelsPerDip, dc, 50, y, True)
        CrtajTekst("Šifra", 14, pixelsPerDip, dc, 100, y, True)
        CrtajTekst("Naziv", 14, pixelsPerDip, dc, 200, y, True)
        CrtajTekst("JM", 14, pixelsPerDip, dc, 450, y, True)
        CrtajTekst("Količina", 14, pixelsPerDip, dc, 520, y, True)
        CrtajTekst("Cena", 14, pixelsPerDip, dc, 630, y, True)
        CrtajTekst("Iznos", 14, pixelsPerDip, dc, 730, y, True)

        y += 20

        Dim pen As New Pen(Brushes.Black, 1)
        dc.DrawLine(pen, New Point(50, y), New Point(780, y))

        y += 20
    End Sub

    Private Function NovaStrana(pages As List(Of DrawingVisual), pixelsPerDip As Double, ByRef dc As DrawingContext, ByRef y As Double, heder As Boolean) As DrawingVisual

        If dc IsNot Nothing Then
            dc.Close()
        End If

        Dim visual As New DrawingVisual()

        pages.Add(visual)

        dc = visual.RenderOpen()

        y = 50

        If heder Then CrtajHeder(pixelsPerDip, dc, y)

        y += 50

        CrtajZaglavljeTabele(dc, pixelsPerDip, y)

        Return visual

    End Function

    Sub CrtajHeder(pixelsPerDip As Double, ByRef dc As DrawingContext, ByRef y As Double)
        CrtajTekst("* * * * * * * * * * OVO NIJE FISKALNI RAČUN * * * * * * * * * * *", 16, pixelsPerDip, dc, 50, y, True)

        y += 50

        CrtajTekst(SetProdavnice.NazivProdavnice, 20, pixelsPerDip, dc, 50, y, True)
        CrtajTekst(TxtNazivKupca.Text, 20, pixelsPerDip, dc, 450, y, True)

        y += 30

        CrtajTekst(PIB & ": " & SetProdavnice.PIB, 16, pixelsPerDip, dc, 50, y, True)
        CrtajTekst(TxtAdresa.Text, 16, pixelsPerDip, dc, 450, y, True)

        y += 30

        CrtajTekst("Žiro račun: " & SetProdavnice.MaticniBroj, 16, pixelsPerDip, dc, 50, y, True)
        CrtajTekst(TxtMesto.Text & " " & CmbIdentifikacije.Text & " : " & TxtIdentifikacija.Text, 16, pixelsPerDip, dc, 450, y, True)

        y += 50

        'CrtajTekst("Prilog uz fiskalni račun br: " & Parametri.BrojFiskalnogRacuna & "/" & Parametri.BrojFiskalnogRacuna & " PP", 20, pixelsPerDip, dc, 50, y, True)
        CrtajTekst("Prilog uz fiskalni račun ", 20, pixelsPerDip, dc, 50, y, True)

        y += 40

        CrtajTekst("Mesto i datum izdavanja: " & SetProdavnice.Mesto & ", " & Format(Parametri.DatumFiskalnogRacuna, "dd-MM-yyyy"), 14, pixelsPerDip, dc, 50, y, True)
    End Sub


#End Region


End Class


Public Class VisualHost
    Inherits FrameworkElement

    Private ReadOnly _visual As Visual

    Public Sub New(v As Visual)
        _visual = v
        AddVisualChild(v)
    End Sub

    Protected Overrides ReadOnly Property VisualChildrenCount As Integer
        Get
            Return 1
        End Get
    End Property

    Protected Overrides Function GetVisualChild(index As Integer) As Visual
        Return _visual
    End Function
End Class