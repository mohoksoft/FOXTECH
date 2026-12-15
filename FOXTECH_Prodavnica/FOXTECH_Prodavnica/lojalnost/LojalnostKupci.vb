' Lojalnost -> Kupci
' Unos, izmena, pretraga, aktivacija / deaktivacija kupaca (tabela LoyaltyKupci, preko MPLocal API-ja).
' - kupac se ne brise: deaktiviran kupac ne dobija popust, ali racuni ostaju vezani za njega
' - obavezno: ime, prezime i telefon ili e-mail; telefon i e-mail ne smeju da se ponove
' - saglasnost (ZZPL) je obavezna pri unosu novog kupca; pamte se datum i verzija saglasnosti
' - loyalty kod (FXK + prodavnica 3 cifre + 7 cifara) dodeljuje API
' - pretraga: polje za pretragu u glavnom prozoru (kod, ime, prezime, telefon, e-mail)
' - tokeni i nivo kupca racuna API iz racuna vezanih za kupca (LoyaltyRacuni, pogled vLoyaltyTokeni);
'   ispod liste: stanje izabranog kupca, njegove kupovine (racuni sa tokenima) i istorija izmena
Partial Public Class LojalnostFront
    Private snimanjeKupcaUToku As Boolean

    ' Verzija teksta saglasnosti koju kupac potpisuje = vazeca verzija iz Lojalnost -> Aplikacija -> Saglasnost
    Private VazecaSaglasnost As LoyaltySaglasnost = Nothing

    Private Kupci As New List(Of LoyaltyKupac)
    Private izabraniKupac As LoyaltyKupac = Nothing   ' Nothing = unos novog kupca
    Private filterKupaca As String = ""

    Private LblRezimKupca As New Label()
    Private TbNapomenaKupca As New TextBlock()
    Private TxtKod As New TextBox()
    Private TxtIme As New TextBox()
    Private TxtPrezime As New TextBox()
    Private TxtTelefon As New TextBox()
    Private TxtEmail As New TextBox()
    Private ChkSaglasnost As New CheckBox()
    Private CmdSnimiKupca As Button
    Private GrdKupci As New DataGrid()
    Private LblIstorijaKupca As New Label()
    Private GrdIstorijaKupca As New DataGrid()
    Private istorijaKupcaZahtev As Integer = 0
    Private TbStanjeKupca As New TextBlock()
    Private LblKupovine As New Label()
    Private GrdKupovine As New DataGrid()

    ' Poziva se iz glavnog prozora (polje za pretragu, Enter). Prazan tekst = svi kupci.
    Public Sub Filtriraj(tekst As String)
        filterKupaca = If(tekst, "").Trim()
        If prikaz <> "KUPCI" Then
            prikaz = "KUPCI"
            ButtonPanel()
            PrikaziKupce()
        Else
            OsveziKupce()
        End If
    End Sub

#Region "Kupci - interfejs"
    Private Sub cmdKupci_Click(sender As Object, e As RoutedEventArgs)
        prikaz = "KUPCI"
        filterKupaca = ""
        ButtonPanel()
        PrikaziKupce()
    End Sub

    Private Sub PrikaziKupce()
        sPanel.Children.Clear()
        mainPanel.Children.Clear()

        ' ---- Gornja traka: polja kupca iznad kolona liste kupaca ----
        ' kolone GrdKupci: 0 Kod, 1 Ime, 2 Prezime, 3 Telefon, 4 E-mail, 5 Registrovan (iznad nje Saglasnost), ...
        Pk = New PoljaIznadKolona(sPanel)

        DodajLabelu(Recnik.DajRec("Kod", Kineski), 0)
        TxtKod = PoljeKupca("TxtKod", 0, 0)
        TxtKod.IsReadOnly = True
        TxtKod.IsTabStop = False
        TxtKod.Background = Brushes.WhiteSmoke

        DodajLabelu(Recnik.DajRec("Ime", Kineski), 1)
        TxtIme = PoljeKupca("TxtIme", 1, 1)
        DodajLabelu(Recnik.DajRec("Prezime", Kineski), 2)
        TxtPrezime = PoljeKupca("TxtPrezime", 2, 2)
        DodajLabelu(Recnik.DajRec("Telefon", Kineski), 3)
        TxtTelefon = PoljeKupca("TxtTelefon", 3, 3)
        DodajLabelu(Recnik.DajRec("E-mail", Kineski), 4)
        TxtEmail = PoljeKupca("TxtEmail", 4, 4)

        DodajLabelu(Recnik.DajRec("Saglasnost", Kineski), 5)
        ChkSaglasnost = DodajKvacicu(5, 5, Recnik.DajRec("Kupac je potpisao saglasnost za obradu podataka o ličnosti (ZZPL)", Kineski))

        CmdSnimiKupca = DodajSnimiOdustani(5, AddressOf cmdSnimiKupca_Click, AddressOf cmdOdustaniKupac_Click, Recnik.DajRec("Snimi kupca", Kineski))
        ' radnje (ranije u podmeniju Kupci), kao kod Aplikacije
        DodajRadnjeUTraci(5, Radnja("Novi kupac", "Unos novog kupca", AddressOf cmdNoviKupac_Click, "NEW.png"),
                             Radnja("Aktiviraj", "Aktivacija izabranog kupca", AddressOf cmdAktivirajKupca_Click, "Ukljuci.png"),
                             Radnja("Deaktiviraj", "Deaktivacija izabranog kupca (ne dobija popust, računi ostaju)", AddressOf cmdDeaktivirajKupca_Click, "Iskljuci.png"))

        ' ispod polja: rezim i napomena (obavezna polja / datum registracije i saglasnosti)
        TbNapomenaKupca = New TextBlock With {
            .FontSize = 11,
            .Foreground = Brushes.DimGray,
            .VerticalAlignment = VerticalAlignment.Center
        }
        LblRezimKupca = RezimLabela(TbNapomenaKupca)

        ' Enter: Ime -> Prezime -> Telefon -> E-mail -> Saglasnost (samo novi kupac) -> Snimi
        PoljaIznadKolona.EnterLanac(TxtIme, TxtPrezime, TxtTelefon, TxtEmail, ChkSaglasnost, CmdSnimiKupca)

        ' ---- Glavni deo: lista kupaca / istorija izmena izabranog kupca ----
        GrdKupci = NoviGrid("GrdKupci")
        Pk.PratiGrid(GrdKupci)
        Dim desnoK As New Style(GetType(TextBlock))
        desnoK.Setters.Add(New Setter(TextBlock.TextAlignmentProperty, TextAlignment.Right))
        GrdKupci.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Kod", Kineski), .Binding = New Binding("LoyaltyKod"), .Width = New DataGridLength(130)})
        GrdKupci.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Ime", Kineski), .Binding = New Binding("Ime"), .Width = New DataGridLength(120)})
        GrdKupci.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Prezime", Kineski), .Binding = New Binding("Prezime"), .Width = New DataGridLength(150)})
        GrdKupci.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Telefon", Kineski), .Binding = New Binding("Telefon"), .Width = New DataGridLength(120)})
        GrdKupci.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("E-mail", Kineski), .Binding = New Binding("Email"), .Width = New DataGridLength(190)})
        GrdKupci.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Registrovan", Kineski), .Binding = New Binding("DatumRegistracije") With {.StringFormat = "dd.MM.yyyy"}, .Width = New DataGridLength(95)})
        GrdKupci.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Tokeni prošli", Kineski), .Binding = New Binding("TokeniProsli") With {.StringFormat = "N0"}, .Width = New DataGridLength(105), .ElementStyle = desnoK})
        GrdKupci.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Tokeni tekući", Kineski), .Binding = New Binding("TokeniTekuci") With {.StringFormat = "N0"}, .Width = New DataGridLength(105), .ElementStyle = desnoK})
        GrdKupci.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Nivo", Kineski), .Binding = New Binding("NivoPrikaz"), .Width = New DataGridLength(95)})
        GrdKupci.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Popust %", Kineski), .Binding = New Binding("Popust") With {.StringFormat = "0.##"}, .Width = New DataGridLength(80), .ElementStyle = desnoK})
        GrdKupci.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Status", Kineski), .Binding = New Binding("StatusPrikaz"), .Width = New DataGridLength(1, DataGridLengthUnitType.Star)})

        Dim rowStyleKupci As New Style(GetType(DataGridRow))
        Dim neaktivan As New DataTrigger With {.Binding = New Binding("Aktivan"), .Value = False}
        neaktivan.Setters.Add(New Setter(DataGridRow.ForegroundProperty, Brushes.Gray))
        rowStyleKupci.Triggers.Add(neaktivan)
        rowStyleKupci.Triggers.Add(SelektovanTrigger())
        GrdKupci.RowStyle = rowStyleKupci
        AddHandler GrdKupci.SelectionChanged, Sub(s, e)
                                                  Dim k As LoyaltyKupac = TryCast(GrdKupci.SelectedItem, LoyaltyKupac)
                                                  If k IsNot Nothing Then UcitajKupcaUFormu(k)
                                              End Sub

        LblIstorijaKupca = New Label With {
            .FontSize = 14,
            .FontWeight = FontWeights.Bold,
            .Foreground = Brushes.White,
            .Margin = New Thickness(5, 4, 0, 0)
        }

        GrdIstorijaKupca = NoviGrid("GrdIstorijaKupca")
        Dim wrap As New Style(GetType(TextBlock))
        wrap.Setters.Add(New Setter(TextBlock.TextWrappingProperty, TextWrapping.Wrap))
        GrdIstorijaKupca.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Vreme", Kineski), .Binding = New Binding("VremeIzmene") With {.StringFormat = "dd.MM.yyyy HH:mm:ss"}, .Width = New DataGridLength(150)})
        GrdIstorijaKupca.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Vrsta", Kineski), .Binding = New Binding("VrstaPrikaz"), .Width = New DataGridLength(110)})
        GrdIstorijaKupca.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Izmena", Kineski), .Binding = New Binding("Opis"), .Width = New DataGridLength(1, DataGridLengthUnitType.Star), .ElementStyle = wrap})
        GrdIstorijaKupca.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Korisnik", Kineski), .Binding = New Binding("Korisnik"), .Width = New DataGridLength(100)})
        GrdIstorijaKupca.RowStyle = New Style(GetType(DataGridRow))
        GrdIstorijaKupca.RowStyle.Triggers.Add(SelektovanTrigger())

        ' Stanje izabranog kupca (tokeni, nivo, do sledeceg nivoa)
        TbStanjeKupca = New TextBlock With {
            .FontSize = 13,
            .Foreground = Brushes.White,
            .TextWrapping = TextWrapping.Wrap,
            .Margin = New Thickness(8, 4, 8, 2)
        }

        ' Kupovine izabranog kupca: racuni sa tokenima
        LblKupovine = New Label With {
            .Content = Recnik.DajRec("Kupovine", Kineski),
            .FontSize = 14,
            .FontWeight = FontWeights.Bold,
            .Foreground = Brushes.White,
            .Margin = New Thickness(5, 0, 0, 0)
        }
        GrdKupovine = NoviGrid("GrdKupovine")
        GrdKupovine.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Datum", Kineski), .Binding = New Binding("Datum") With {.StringFormat = "dd.MM.yyyy"}, .Width = New DataGridLength(90)})
        GrdKupovine.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Kasa", Kineski), .Binding = New Binding("Kasa"), .Width = New DataGridLength(50)})
        GrdKupovine.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Broj", Kineski), .Binding = New Binding("Broj"), .Width = New DataGridLength(70)})
        GrdKupovine.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Vrsta", Kineski), .Binding = New Binding("VrstaPrikaz"), .Width = New DataGridLength(130)})
        GrdKupovine.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Iznos", Kineski), .Binding = New Binding("Iznos") With {.StringFormat = "N2"}, .Width = New DataGridLength(95), .ElementStyle = desnoK})
        GrdKupovine.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Tokeni", Kineski), .Binding = New Binding("Tokeni") With {.StringFormat = "N0"}, .Width = New DataGridLength(80), .ElementStyle = desnoK})
        GrdKupovine.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Period", Kineski), .Binding = New Binding("PeriodPrikaz"), .Width = New DataGridLength(140)})
        GrdKupovine.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Nivo na računu", Kineski), .Binding = New Binding("NivoNaRacunu"), .Width = New DataGridLength(110)})
        GrdKupovine.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Napomena", Kineski), .Binding = New Binding("Napomena"), .Width = New DataGridLength(1, DataGridLengthUnitType.Star)})
        Dim rowStyleKupovine As New Style(GetType(DataGridRow))
        Dim refundacija As New DataTrigger With {.Binding = New Binding("Transakcija"), .Value = 2}
        refundacija.Setters.Add(New Setter(DataGridRow.ForegroundProperty, Brushes.Firebrick))
        rowStyleKupovine.Triggers.Add(refundacija)
        rowStyleKupovine.Triggers.Add(SelektovanTrigger())
        GrdKupovine.RowStyle = rowStyleKupovine

        ' Donji deo: levo kupovine, desno istorija izmena kupca
        Dim donji As New Grid()
        donji.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(3, GridUnitType.Star)})
        donji.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(2, GridUnitType.Star)})
        donji.RowDefinitions.Add(New RowDefinition With {.Height = GridLength.Auto})
        donji.RowDefinitions.Add(New RowDefinition With {.Height = New GridLength(1, GridUnitType.Star)})
        Grid.SetRow(LblKupovine, 0) : Grid.SetColumn(LblKupovine, 0)
        Grid.SetRow(GrdKupovine, 1) : Grid.SetColumn(GrdKupovine, 0)
        Grid.SetRow(LblIstorijaKupca, 0) : Grid.SetColumn(LblIstorijaKupca, 1)
        Grid.SetRow(GrdIstorijaKupca, 1) : Grid.SetColumn(GrdIstorijaKupca, 1)
        donji.Children.Add(LblKupovine)
        donji.Children.Add(GrdKupovine)
        donji.Children.Add(LblIstorijaKupca)
        donji.Children.Add(GrdIstorijaKupca)

        Dim raspored As New Grid()
        raspored.RowDefinitions.Add(New RowDefinition With {.Height = New GridLength(3, GridUnitType.Star)})
        raspored.RowDefinitions.Add(New RowDefinition With {.Height = GridLength.Auto})
        raspored.RowDefinitions.Add(New RowDefinition With {.Height = New GridLength(2, GridUnitType.Star)})
        Grid.SetRow(GrdKupci, 0)
        Grid.SetRow(TbStanjeKupca, 1)
        Grid.SetRow(donji, 2)
        raspored.Children.Add(GrdKupci)
        raspored.Children.Add(TbStanjeKupca)
        raspored.Children.Add(donji)
        mainPanel.Children.Add(raspored)

        NoviKupac()
        OsveziKupce()
    End Sub

    ' Polje za tekst kupca (levo poravnato), preko cele kolone
    Private Function PoljeKupca(naziv As String, kolona As Integer, tab As Integer) As TextBox
        Dim t As TextBox = DodajPolje(naziv, kolona, tab)
        t.TextAlignment = TextAlignment.Left
        Return t
    End Function
#End Region

#Region "Kupci - podaci"
    ' selektujId > 0: posle ucitavanja izabrati i prikazati tog kupca
    Private Async Sub OsveziKupce(Optional selektujId As Integer = 0)
        Kupci = Await DajLoyaltyKupce(Prodavnica, filterKupaca)
        GrdKupci.ItemsSource = Nothing
        GrdKupci.ItemsSource = Kupci

        If selektujId > 0 Then
            Dim k = Kupci.FirstOrDefault(Function(x) x.Id = selektujId)
            If k IsNot Nothing Then
                GrdKupci.SelectedItem = k   ' ucitava formu i istoriju
                GrdKupci.ScrollIntoView(k)
                Exit Sub
            End If
        End If
        If izabraniKupac Is Nothing Then PrikaziNaslovIstorije()
    End Sub

    ' Nijedan kupac nije izabran: broj kupaca i uputstvo
    Private Sub PrikaziNaslovIstorije()
        Dim broj As String = Recnik.DajRec("Kupaca", Kineski) & ": " & Kupci.Count &
                             If(filterKupaca <> "", "  (" & Recnik.DajRec("pretraga", Kineski) & ": " & filterKupaca & ")", "")
        TbStanjeKupca.Text = broj & "   -   " & Recnik.DajRec("izaberite kupca za tokene, kupovine i istoriju izmena", Kineski)
        LblKupovine.Content = Recnik.DajRec("Kupovine", Kineski)
        LblIstorijaKupca.Content = Recnik.DajRec("Istorija izmena kupca", Kineski)
        GrdKupovine.ItemsSource = Nothing
        GrdIstorijaKupca.ItemsSource = Nothing
    End Sub

    ' Tokeni po periodima, nivo i koliko fali do sledeceg nivoa
    Private Function StanjeKupcaTekst(k As LoyaltyKupac) As String
        Dim delovi As New List(Of String)
        delovi.Add(k.LoyaltyKod & "  " & k.Ime & " " & k.Prezime)
        If k.TekuciPeriodOd.HasValue Then
            delovi.Add(Recnik.DajRec("Tekući period", Kineski) & " " & k.TekuciPeriodOd.Value.ToString("dd.MM.yyyy") & " - " & k.TekuciPeriodDo.Value.ToString("dd.MM.yyyy") & ": " & k.TokeniTekuci.ToString("N0") & " " & Recnik.DajRec("tokena", Kineski))
        Else
            delovi.Add(Recnik.DajRec("Danas nije ni u jednom obračunskom periodu", Kineski))
        End If
        If k.ProsliPeriodOd.HasValue Then
            delovi.Add(Recnik.DajRec("Prošli period", Kineski) & " " & k.ProsliPeriodOd.Value.ToString("dd.MM.yyyy") & " - " & k.ProsliPeriodDo.Value.ToString("dd.MM.yyyy") & ": " & k.TokeniProsli.ToString("N0") & " " & Recnik.DajRec("tokena", Kineski))
        End If
        If String.IsNullOrEmpty(k.Nivo) Then
            delovi.Add(Recnik.DajRec("Nivo: još nema", Kineski))
        Else
            Dim izvor As String = If(k.NivoIzPerioda = "PROSLI", Recnik.DajRec("zarađen u prošlom periodu", Kineski), Recnik.DajRec("zarađen u tekućem periodu", Kineski))
            delovi.Add(Recnik.DajRec("Nivo", Kineski) & ": " & k.Nivo & " " & k.Popust.ToString("0.##") & "% (" & izvor &
                       If(k.NivoVaziDo.HasValue, ", " & Recnik.DajRec("važi do", Kineski) & " " & k.NivoVaziDo.Value.ToString("dd.MM.yyyy"), "") & ")" &
                       If(k.Aktivan, "", " - " & Recnik.DajRec("kupac je neaktivan, nema popust", Kineski)))
        End If
        If Not String.IsNullOrEmpty(k.SledeciNivo) Then
            delovi.Add(Recnik.DajRec("još", Kineski) & " " & k.DoSledecegNivoa.ToString("N0") & " " & Recnik.DajRec("tokena do", Kineski) & " " & k.SledeciNivo)
        End If
        Return String.Join("     |     ", delovi)
    End Function

    Private Sub NoviKupac()
        izabraniKupac = Nothing
        GrdKupci.UnselectAll()
        LblRezimKupca.Content = Recnik.DajRec("Novi kupac", Kineski)
        TxtKod.Text = ""
        TxtIme.Text = ""
        TxtPrezime.Text = ""
        TxtTelefon.Text = ""
        TxtEmail.Text = ""
        ChkSaglasnost.IsChecked = False
        ChkSaglasnost.IsEnabled = True
        TbNapomenaKupca.Text = Recnik.DajRec("Obavezno: ime, prezime, telefon ili e-mail i saglasnost kupca. Kod dodeljuje program.", Kineski)
        PrikaziVerzijuSaglasnosti()
        istorijaKupcaZahtev += 1   ' ponistava ucitavanje prethodno izabranog kupca
        If Kupci IsNot Nothing Then PrikaziNaslovIstorije()
        TxtIme.Focus()
    End Sub

    ' Uz polje Saglasnost: koja verzija vazi danas (na nju pristaje novi kupac)
    Private Async Sub PrikaziVerzijuSaglasnosti()
        VazecaSaglasnost = Await DajVazecuLoyaltySaglasnost(Prodavnica)
        If izabraniKupac IsNot Nothing Then Exit Sub   ' u medjuvremenu je izabran postojeci kupac
        If VazecaSaglasnost Is Nothing Then
            ChkSaglasnost.ToolTip = Recnik.DajRec("Nije definisan tekst saglasnosti koji važi danas (Lojalnost → Aplikacija → Saglasnost)", Kineski)
            TbNapomenaKupca.Text &= " " & Recnik.DajRec("Saglasnost nije definisana!", Kineski)
        Else
            ChkSaglasnost.ToolTip = Recnik.DajRec("Kupac je potpisao saglasnost za obradu podataka o ličnosti", Kineski) & " - " &
                                    Recnik.DajRec("verzija", Kineski) & " " & VazecaSaglasnost.Verzija & ": " & VazecaSaglasnost.Naslov
            TbNapomenaKupca.Text &= " " & Recnik.DajRec("Saglasnost", Kineski) & " v" & VazecaSaglasnost.Verzija & "."
        End If
    End Sub

    Private Sub UcitajKupcaUFormu(k As LoyaltyKupac)
        izabraniKupac = k
        LblRezimKupca.Content = If(k.Aktivan, Recnik.DajRec("Izmena kupca", Kineski), Recnik.DajRec("Izmena kupca (neaktivan)", Kineski))
        TxtKod.Text = k.LoyaltyKod
        TxtIme.Text = k.Ime
        TxtPrezime.Text = k.Prezime
        TxtTelefon.Text = k.Telefon
        TxtEmail.Text = k.Email
        ChkSaglasnost.IsChecked = k.SaglasnostDatum.HasValue
        ChkSaglasnost.IsEnabled = False
        TbNapomenaKupca.Text = Recnik.DajRec("Registrovan", Kineski) & " " & If(k.DatumRegistracije.HasValue, k.DatumRegistracije.Value.ToString("dd.MM.yyyy"), "-") &
                               ", " & Recnik.DajRec("saglasnost", Kineski) & " " & If(k.SaglasnostDatum.HasValue, k.SaglasnostDatum.Value.ToString("dd.MM.yyyy"), "-") &
                               If(String.IsNullOrEmpty(k.SaglasnostVerzija), "", " (v" & k.SaglasnostVerzija & ")")
        UcitajIstorijuKupca(k)
    End Sub

    ' Stanje, kupovine i istorija izmena izabranog kupca
    Private Async Sub UcitajIstorijuKupca(k As LoyaltyKupac)
        istorijaKupcaZahtev += 1
        Dim mojZahtev As Integer = istorijaKupcaZahtev
        TbStanjeKupca.Text = StanjeKupcaTekst(k)
        LblIstorijaKupca.Content = Recnik.DajRec("Istorija izmena kupca", Kineski)
        LblKupovine.Content = Recnik.DajRec("Kupovine", Kineski)
        GrdKupovine.ItemsSource = Nothing
        GrdIstorijaKupca.ItemsSource = Nothing

        Dim kupovine = Await DajKupovineLoyaltyKupca(Prodavnica, k.Id)
        Dim istorija = Await DajIstorijuLoyaltyKupca(Prodavnica, k.Id)
        If mojZahtev <> istorijaKupcaZahtev Then Exit Sub   ' u medjuvremenu je izabran drugi kupac

        LblKupovine.Content = Recnik.DajRec("Kupovine", Kineski) & ": " & kupovine.Count & " " & Recnik.DajRec("računa", Kineski)
        GrdKupovine.ItemsSource = kupovine
        GrdIstorijaKupca.ItemsSource = istorija
    End Sub
#End Region

#Region "Kupci - akcije"
    Private Sub cmdNoviKupac_Click(sender As Object, e As RoutedEventArgs)
        NoviKupac()
    End Sub

    Private Sub cmdOdustaniKupac_Click(sender As Object, e As RoutedEventArgs)
        If izabraniKupac IsNot Nothing Then
            UcitajKupcaUFormu(izabraniKupac)
        Else
            NoviKupac()
        End If
    End Sub

    ' dupli klik / drzan Enter ne sme dva puta da snimi (duplikat)
    Private Async Sub cmdSnimiKupca_Click(sender As Object, e As RoutedEventArgs)
        If snimanjeKupcaUToku Then Return
        snimanjeKupcaUToku = True
        Try
            Await cmdSnimiKupca_ClickPosao()
        Finally
            snimanjeKupcaUToku = False
        End Try
    End Sub

    Private Async Function cmdSnimiKupca_ClickPosao() As Task
        Dim naslov As String = Recnik.DajRec("Kupci", Kineski)

        If TxtIme.Text.Trim() = "" OrElse TxtPrezime.Text.Trim() = "" Then
            MessageBox.Show(Recnik.DajRec("Ime i prezime su obavezni.", Kineski), naslov, MessageBoxButton.OK, MessageBoxImage.Warning)
            If TxtIme.Text.Trim() = "" Then TxtIme.Focus() Else TxtPrezime.Focus()
            Return
        End If
        If TxtTelefon.Text.Trim() = "" AndAlso TxtEmail.Text.Trim() = "" Then
            MessageBox.Show(Recnik.DajRec("Unesite telefon ili e-mail kupca.", Kineski), naslov, MessageBoxButton.OK, MessageBoxImage.Warning)
            TxtTelefon.Focus()
            Return
        End If
        If izabraniKupac Is Nothing AndAlso ChkSaglasnost.IsChecked <> True Then
            MessageBox.Show(Recnik.DajRec("Kupac mora dati saglasnost za obradu podataka o ličnosti. Označite polje Saglasnost kada kupac potpiše saglasnost.", Kineski), naslov, MessageBoxButton.OK, MessageBoxImage.Warning)
            ChkSaglasnost.Focus()
            Return
        End If
        If izabraniKupac Is Nothing Then
            VazecaSaglasnost = Await DajVazecuLoyaltySaglasnost(Prodavnica)
            If VazecaSaglasnost Is Nothing Then
                MessageBox.Show(Recnik.DajRec("Nije definisan tekst saglasnosti koji važi danas. Unesite ga u Lojalnost → Aplikacija → Saglasnost.", Kineski), naslov, MessageBoxButton.OK, MessageBoxImage.Warning)
                Return
            End If
        End If

        Dim kupac As New LoyaltyKupac With {
            .Id = If(izabraniKupac IsNot Nothing, izabraniKupac.Id, 0),
            .Prodavnica = Prodavnica,
            .Ime = TxtIme.Text.Trim(),
            .Prezime = TxtPrezime.Text.Trim(),
            .Telefon = TxtTelefon.Text.Trim(),
            .Email = TxtEmail.Text.Trim(),
            .SaglasnostVerzija = If(izabraniKupac Is Nothing, VazecaSaglasnost.Verzija, Nothing),
            .Korisnik = UserName
        }

        Mouse.OverrideCursor = Cursors.Wait
        Dim r As LoyaltyKupacResponse = Await SnimiLoyaltyKupca(kupac)
        Mouse.OverrideCursor = Nothing

        If r.Status = "OK" Then
            If kupac.Id = 0 Then
                MessageBox.Show(Recnik.DajRec("Kupac je snimljen. Loyalty kod kupca", Kineski) & ": " & r.LoyaltyKod, naslov, MessageBoxButton.OK, MessageBoxImage.Information)
                ' novi kupac mozda ne odgovara trenutnoj pretrazi - pretraga se ponistava da bi se video
                filterKupaca = ""
            End If
            OsveziKupce(r.KupacId)
        Else
            MessageBox.Show(Recnik.DajRec("Kupac nije snimljen.", Kineski) & vbCrLf & Recnik.DajRec(r.Message, Kineski), naslov, MessageBoxButton.OK, MessageBoxImage.Error)
        End If
    End Function

    Private Sub cmdAktivirajKupca_Click(sender As Object, e As RoutedEventArgs)
        PromeniStatusKupca(True)
    End Sub

    Private Sub cmdDeaktivirajKupca_Click(sender As Object, e As RoutedEventArgs)
        PromeniStatusKupca(False)
    End Sub

    Private Async Sub PromeniStatusKupca(status As Boolean)
        Dim naslov As String = Recnik.DajRec("Kupci", Kineski)
        Dim k As LoyaltyKupac = TryCast(GrdKupci.SelectedItem, LoyaltyKupac)
        If k Is Nothing Then
            MessageBox.Show(Recnik.DajRec("Izaberite kupca u listi.", Kineski), naslov, MessageBoxButton.OK, MessageBoxImage.Information)
            Exit Sub
        End If
        If k.Aktivan = status Then Exit Sub
        If Not status AndAlso MessageBox.Show(Recnik.DajRec("Deaktivirati kupca", Kineski) & " " & k.Ime & " " & k.Prezime & " (" & k.LoyaltyKod & ")? " &
                                              Recnik.DajRec("Neće dobijati popust, a njegovi računi ostaju zapamćeni.", Kineski),
                                              naslov, MessageBoxButton.YesNo, MessageBoxImage.Question) <> MessageBoxResult.Yes Then Exit Sub

        Dim r As Response = Await SetujStatusLoyaltyKupca(Prodavnica, k.Id, status)
        If r.Status = "OK" Then
            OsveziKupce(k.Id)
        Else
            MessageBox.Show(Recnik.DajRec(r.Message, Kineski), naslov, MessageBoxButton.OK, MessageBoxImage.Error)
        End If
    End Sub
#End Region
End Class
