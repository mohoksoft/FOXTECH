Imports System.Globalization

' Lojalnost (loyalty program)
' Podmeniji: Nivoi, Kupci (lojalnost\LojalnostKupci.vb), Promo - reklame, uputstva, saglasnost (lojalnost\LojalnostPromo.vb).
'
' Nivoi su definisani po obracunskim periodima (tabele LoyaltyPeriodi, LoyaltyNivoi):
' - podrazumevano dva perioda godisnje, 01.01-30.06 i 01.07-31.12 (API ih sam pravi za tekucu godinu)
' - svaki period ima svoje pragove tokena i popuste za SILVER, GOLD i PLATINUM
' - zavrsen period je zakljucan; tekucem periodu moze da se promeni samo datum kraja;
'   buduci period moze da se menja i brise; periodi se ne preklapaju
' - izmena nivoa ne menja stare redove: snima se nova verzija nivoa za period (istorija izmena)
' - 1 token = 1 dinar placen na racunima PROMET PRODAJA, umanjen za PROMET REFUNDACIJA
' - tokene donose SAMO FISKALIZOVANI racuni (nefiskalizovan racun kupca ima 0 tokena - upisuje kasa)
Partial Public Class LojalnostFront
    Private snimanjePeriodaUToku As Boolean
    Public Property modulGrid As Grid
    Public Property sPanel As Grid
    Public Property mainPanel As Grid
    Public Property grdUlaz As Grid
    Public Property Prodavnica As Integer = 1

    Private ReadOnly NaziviNivoa As String() = {"SILVER", "GOLD", "PLATINUM"}
    Private ReadOnly PredlogPrag As Integer() = {10000, 15000, 30000}
    Private ReadOnly PredlogPopust As Decimal() = {5D, 10D, 15D}

    Private Periodi As New List(Of LoyaltyPeriod)
    Private izabraniPeriod As LoyaltyPeriod = Nothing   ' Nothing = unos novog perioda

    Private Pk As PoljaIznadKolona   ' polja gornje trake iznad kolona grida otvorenog podmenija
    Private LblRezim As New Label()
    Private DatOd As New DatePicker()
    Private DatDo As New DatePicker()
    Private TxtPrag(2) As TextBox
    Private TxtPopust(2) As TextBox
    Private CmdSnimi As Button
    Private GrdPeriodi As New DataGrid()
    Private TbInfo As New TextBlock()
    Private LblIstorija As New Label()
    Private GrdIstorija As New DataGrid()
    Private istorijaZahtev As Integer = 0

    ' Koji podmeni je otvoren: NIVOI, KUPCI ili Promo (REKLAME / UPUTSTVA / SAGLASNOST)
    Private prikaz As String = "NIVOI"

    Public Sub SetInterface()
        mainPanel.Children.Clear()
        grdUlaz.Children.Clear()
        sPanel.Children.Clear()
        sPanel.Background = New SolidColorBrush(ColorConverter.ConvertFromString("#D6E5EA"))

        prikaz = "NIVOI"
        ButtonPanel()
        PrikaziNivoe()
    End Sub

#Region "Interfejs"
    Private Sub ButtonPanel()
        modulGrid.Children.Clear()

        modulGrid.Children.Add(New Label With {
            .Content = Recnik.DajRec("Lojalnost", Kineski),
            .FontSize = 20,
            .Foreground = Brushes.White,
            .Margin = New Thickness(15, 140, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top
        })

        ' Stablo u levom meniju: Lojalnost > ekran (Nivoi / Kupci / Aplikacija, sa strelicom) >
        ' radnje otvorenog ekrana odmah ispod njega. Kod Aplikacije su to delovi Reklame / Uputstva /
        ' Saglasnost; njihove radnje (Nova reklama, Obrisi reklamu...) su u gornjoj traci, pored Snimi i Odustani.
        Dim kupci As Boolean = (prikaz = "KUPCI"), aplikacija As Boolean = UPromo()
        Dim nivoi As Boolean = Not kupci AndAlso Not aplikacija

        ' Nivoi i Kupci nemaju granu: njihove radnje (Novi period, Obriši period / Novi kupac, Aktiviraj,
        ' Deaktiviraj) su tasteri u gornjoj traci. Zato nemaju ni strelicu, samo oznaku otvorenog ekrana.
        DodajEkran("cmdNivoi", "Nivoi", "Obračunski periodi, pragovi tokena i popusti za nivoe", AddressOf cmdNivoi_Click, nivoi, False)
        DodajEkran("cmdKupci", "Kupci", "Kupci u loyalty programu", AddressOf cmdKupci_Click, kupci, False)

        DodajEkran("cmdAplikacija", "Aplikacija", "Reklame, uputstva i saglasnost za aplikaciju na telefonu", AddressOf cmdAplikacija_Click, aplikacija)
        If aplikacija Then
            Dim grana = NovaGrana()
            DodajTaster("cmdReklame", "Reklame", "Reklamne strane (Novosti u aplikaciji)", "Novosti.png", AddressOf cmdReklame_Click, 0, prikaz = "REKLAME", grana)
            DodajTaster("cmdUputstva", "Uputstva", "Odeljci strane Uputstva u aplikaciji", "edit.png", AddressOf cmdUputstva_Click, 0, prikaz = "UPUTSTVA", grana)
            DodajTaster("cmdSaglasnost", "Saglasnost", "Verzije teksta saglasnosti za obradu podataka o ličnosti", "ok.png", AddressOf cmdSaglasnost_Click, 0, prikaz = "SAGLASNOST", grana)
        End If
    End Sub

    ' Ekran Lojalnosti u podmeniju: strelica desno (˅ otvoren, › zatvoren), otvoren je beo i podebljan
    ' imaGranu = False: ekran bez stavki ispod sebe (radnje su u traci) - bez strelice, otvoren ima belu crticu levo
    Private Sub DodajEkran(ime As String, naziv As String, opis As String, klik As RoutedEventHandler, otvoren As Boolean, Optional imaGranu As Boolean = True)
        Dim t = DodajTaster(ime, naziv, opis, "ok.png", klik, 0, otvoren AndAlso Not imaGranu)
        If otvoren Then
            t.Foreground = Brushes.White
            t.FontWeight = FontWeights.SemiBold
        End If
        If imaGranu Then Taster.DodajStrelicu(t, otvoren)
    End Sub

    ' Grana stabla ispod otvorenog ekrana (tanka linija levo, uvuceno); vraca panel za njene stavke
    Private Function NovaGrana() As StackPanel
        Dim lista As New StackPanel
        modulGrid.Children.Add(New Border With {
            .Child = lista,
            .BorderBrush = New SolidColorBrush(Color.FromArgb(89, 255, 255, 255)),
            .BorderThickness = New Thickness(1, 0, 0, 0),
            .Padding = New Thickness(6, 0, 0, 0)
        })
        Return lista
    End Function

    ' Stavka podmenija; aktivan = ovaj deo je otvoren (bela crtica levo). Bez cilja ide direktno u podmeni.
    Private Function DodajTaster(ime As String, naziv As String, opis As String, ikona As String, klik As RoutedEventHandler, y As Double,
                                 Optional aktivan As Boolean = False, Optional cilj As Panel = Nothing) As Button
        Dim t = (New Taster()).DajTasterVeci(ime, Recnik.DajRec(naziv, Kineski), Recnik.DajRec(opis, Kineski), "pack://application:,,,/icons/" & ikona, klik, y)
        ' duzi nazivi (npr. "Obriši reklamu") prelaze u drugi red umesto da se odseku
        Dim sp = TryCast(t.Content, StackPanel)
        If sp IsNot Nothing Then
            For Each tb In sp.Children.OfType(Of TextBlock)()
                tb.TextWrapping = TextWrapping.Wrap
                tb.LineHeight = 17
                tb.LineStackingStrategy = LineStackingStrategy.BlockLineHeight
            Next
        End If
        If aktivan Then t.BorderBrush = Brushes.White
        If cilj Is Nothing Then
            modulGrid.Children.Add(t)
        Else
            ' u grani stabla: bez Margin-a koji je DajTasterVeci zadao za stari raspored
            t.Margin = New Thickness(0, 0, 0, 1)
            t.MinHeight = 28
            cilj.Children.Add(t)
        End If
        Return t
    End Function

    ' Mali naslov grupe tastera u desnom delu
    Private Sub DodajNaslov(tekst As String, y As Double)
        modulGrid.Children.Add(New Label With {
            .Content = Recnik.DajRec(tekst, Kineski),
            .FontSize = 14,
            .Foreground = New SolidColorBrush(Color.FromArgb(210, 255, 255, 255)),
            .Padding = New Thickness(0),
            .Margin = New Thickness(14, y, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top
        })
    End Sub

    Private Sub PrikaziNivoe()
        sPanel.Children.Clear()
        mainPanel.Children.Clear()

        ' ---- Gornja traka: polja iznad kolona grida periodi (isto pravilo kao Akcije artikala) ----
        ' kolone GrdPeriodi: 0 Od, 1 Do, 2 Status, 3 SILVER, 4 GOLD, 5 PLATINUM, 6 Korisnik
        ' u koloni nivoa: [prag] razmak [% popust] razmak
        Pk = New PoljaIznadKolona(sPanel)
        DodajLabelu(Recnik.DajRec("Period od", Kineski), 0)
        DatOd = DodajDatum(0, 0)
        DodajLabelu(Recnik.DajRec("do", Kineski), 1)
        DatDo = DodajDatum(1, 1)

        Const sirinaPopusta As Double = 55
        Const R As Double = PoljaIznadKolona.Razmak
        For i As Integer = 0 To 2
            Dim kol As Integer = 3 + i
            DodajLabelu(NaziviNivoa(i) & " - " & Recnik.DajRec("prag", Kineski), kol)
            TxtPrag(i) = DodajPolje("TxtPrag" & i, kol, 2 + i * 2, Nothing, Function(w) w - sirinaPopusta - 2 * R)
            DodajLabelu("%", kol, Function(w) w - sirinaPopusta - R)
            TxtPopust(i) = DodajPolje("TxtPopust" & i, kol, 3 + i * 2, Function(w) w - sirinaPopusta - R, Function(w) sirinaPopusta)
        Next

        CmdSnimi = DodajSnimiOdustani(5, AddressOf cmdSnimi_Click, AddressOf cmdOdustani_Click, Recnik.DajRec("Snimi period i nivoe", Kineski), Recnik.DajRec("Odustani (vrati snimljene vrednosti)", Kineski))
        ' radnje (ranije u podmeniju Nivoi), kao kod Aplikacije
        DodajRadnjeUTraci(5, Radnja("Novi period", "Dodavanje novog obračunskog perioda", AddressOf cmdNoviPeriod_Click, "NEW.png"),
                             Radnja("Obriši period", "Brisanje budućeg perioda (period koji još nije počeo)", AddressOf cmdObrisiPeriod_Click, "Brisanje.png"))
        LblRezim = RezimLabela()

        ' Enter: Od -> Do -> prag / popust po nivoima -> Snimi (zakljucana polja se preskacu)
        PoljaIznadKolona.EnterLanac(DatOd, DatDo, TxtPrag(0), TxtPopust(0), TxtPrag(1), TxtPopust(1), TxtPrag(2), TxtPopust(2), CmdSnimi)

        ' ---- Glavni deo: periodi / pravila / istorija nivoa izabranog perioda ----
        Dim lblPeriodi As New Label With {
            .Content = Recnik.DajRec("Obračunski periodi", Kineski),
            .FontSize = 14,
            .FontWeight = FontWeights.Bold,
            .Foreground = Brushes.White,
            .Margin = New Thickness(5, 4, 0, 0)
        }

        GrdPeriodi = NoviGrid("GrdPeriodi")
        Pk.PratiGrid(GrdPeriodi)
        Dim desno As New Style(GetType(TextBlock))
        desno.Setters.Add(New Setter(TextBlock.TextAlignmentProperty, TextAlignment.Right))
        ' Od / Do 135 da u polju stane ceo datum
        GrdPeriodi.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Od", Kineski), .Binding = New Binding("DatumOd") With {.StringFormat = "dd.MM.yyyy"}, .Width = New DataGridLength(135)})
        GrdPeriodi.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Do", Kineski), .Binding = New Binding("DatumDo") With {.StringFormat = "dd.MM.yyyy"}, .Width = New DataGridLength(135)})
        GrdPeriodi.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Status", Kineski), .Binding = New Binding("StatusPrikaz"), .Width = New DataGridLength(100)})
        GrdPeriodi.Columns.Add(New DataGridTextColumn With {.Header = "SILVER (" & Recnik.DajRec("prag / popust", Kineski) & ")", .Binding = New Binding("Silver"), .Width = New DataGridLength(190), .ElementStyle = desno})
        GrdPeriodi.Columns.Add(New DataGridTextColumn With {.Header = "GOLD (" & Recnik.DajRec("prag / popust", Kineski) & ")", .Binding = New Binding("Gold"), .Width = New DataGridLength(190), .ElementStyle = desno})
        GrdPeriodi.Columns.Add(New DataGridTextColumn With {.Header = "PLATINUM (" & Recnik.DajRec("prag / popust", Kineski) & ")", .Binding = New Binding("Platinum"), .Width = New DataGridLength(190), .ElementStyle = desno})
        GrdPeriodi.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Korisnik", Kineski), .Binding = New Binding("Korisnik"), .Width = New DataGridLength(1, DataGridLengthUnitType.Star)})

        Dim rowStylePeriodi As New Style(GetType(DataGridRow))
        Dim tekuci As New DataTrigger With {.Binding = New Binding("Status"), .Value = "TEKUCI"}
        tekuci.Setters.Add(New Setter(DataGridRow.FontWeightProperty, FontWeights.Bold))
        tekuci.Setters.Add(New Setter(DataGridRow.BackgroundProperty, New SolidColorBrush(ColorConverter.ConvertFromString("#FFDDEFD9"))))
        rowStylePeriodi.Triggers.Add(tekuci)
        Dim zavrsen As New DataTrigger With {.Binding = New Binding("Status"), .Value = "ZAVRSEN"}
        zavrsen.Setters.Add(New Setter(DataGridRow.ForegroundProperty, Brushes.Gray))
        rowStylePeriodi.Triggers.Add(zavrsen)
        rowStylePeriodi.Triggers.Add(SelektovanTrigger())
        GrdPeriodi.RowStyle = rowStylePeriodi
        AddHandler GrdPeriodi.SelectionChanged, Sub(s, e)
                                                    Dim p As LoyaltyPeriod = TryCast(GrdPeriodi.SelectedItem, LoyaltyPeriod)
                                                    If p IsNot Nothing Then UcitajUFormu(p)
                                                End Sub

        TbInfo = New TextBlock With {
            .FontSize = 13,
            .Foreground = Brushes.White,
            .TextWrapping = TextWrapping.Wrap,
            .Margin = New Thickness(10, 6, 10, 6)
        }

        LblIstorija = New Label With {
            .FontSize = 14,
            .FontWeight = FontWeights.Bold,
            .Foreground = Brushes.White,
            .Margin = New Thickness(5, 4, 0, 0)
        }

        GrdIstorija = NoviGrid("GrdIstorijaNivoa")
        GrdIstorija.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Snimljeno", Kineski), .Binding = New Binding("VaziOd") With {.StringFormat = "dd.MM.yyyy HH:mm:ss"}, .Width = New DataGridLength(160)})
        GrdIstorija.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Nivo", Kineski), .Binding = New Binding("Naziv"), .Width = New DataGridLength(120)})
        GrdIstorija.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Prag tokena", Kineski), .Binding = New Binding("PragTokena") With {.StringFormat = "N0"}, .Width = New DataGridLength(120), .ElementStyle = desno})
        GrdIstorija.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Popust %", Kineski), .Binding = New Binding("Popust") With {.StringFormat = "N2"}, .Width = New DataGridLength(100), .ElementStyle = desno})
        GrdIstorija.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Korisnik", Kineski), .Binding = New Binding("Korisnik"), .Width = New DataGridLength(1, DataGridLengthUnitType.Star)})

        ' Vazeca verzija: podebljano, a boja po nivou (SILVER svetlosiva, GOLD zlatna, PLATINUM plava)
        Dim rowStyleIstorija As New Style(GetType(DataGridRow))
        Dim vazeci As New DataTrigger With {.Binding = New Binding("Vazeci"), .Value = True}
        vazeci.Setters.Add(New Setter(DataGridRow.FontWeightProperty, FontWeights.Bold))
        rowStyleIstorija.Triggers.Add(vazeci)
        Dim bojeNivoa As New Dictionary(Of String, String) From {
            {"SILVER", "#FFE4E7EB"},
            {"GOLD", "#FFF6E3A6"},
            {"PLATINUM", "#FFCFE2F6"}
        }
        For Each b In bojeNivoa
            Dim boja As New MultiDataTrigger()
            boja.Conditions.Add(New Condition(New Binding("Vazeci"), True))
            boja.Conditions.Add(New Condition(New Binding("Naziv"), b.Key))
            boja.Setters.Add(New Setter(DataGridRow.BackgroundProperty, New SolidColorBrush(ColorConverter.ConvertFromString(b.Value))))
            rowStyleIstorija.Triggers.Add(boja)
        Next
        rowStyleIstorija.Triggers.Add(SelektovanTrigger())
        GrdIstorija.RowStyle = rowStyleIstorija

        Dim raspored As New Grid()
        raspored.RowDefinitions.Add(New RowDefinition With {.Height = GridLength.Auto})
        raspored.RowDefinitions.Add(New RowDefinition With {.Height = New GridLength(2, GridUnitType.Star)})
        raspored.RowDefinitions.Add(New RowDefinition With {.Height = GridLength.Auto})
        raspored.RowDefinitions.Add(New RowDefinition With {.Height = GridLength.Auto})
        raspored.RowDefinitions.Add(New RowDefinition With {.Height = New GridLength(2, GridUnitType.Star)})
        Grid.SetRow(lblPeriodi, 0)
        Grid.SetRow(GrdPeriodi, 1)
        Grid.SetRow(TbInfo, 2)
        Grid.SetRow(LblIstorija, 3)
        Grid.SetRow(GrdIstorija, 4)
        raspored.Children.Add(lblPeriodi)
        raspored.Children.Add(GrdPeriodi)
        raspored.Children.Add(TbInfo)
        raspored.Children.Add(LblIstorija)
        raspored.Children.Add(GrdIstorija)
        mainPanel.Children.Add(raspored)

        OsveziPeriode()
    End Sub

    Private Function NoviGrid(naziv As String) As DataGrid
        Return New DataGrid With {
            .Name = naziv,
            .AutoGenerateColumns = False,
            .CanUserAddRows = False,
            .CanUserDeleteRows = False,
            .IsReadOnly = True,
            .SelectionMode = DataGridSelectionMode.Single,
            .SelectionUnit = DataGridSelectionUnit.FullRow,
            .Margin = New Thickness(1, 1, 1, 1)
        }
    End Function

    Private Function SelektovanTrigger() As Trigger
        Dim selektovan As New Trigger With {.Property = DataGridRow.IsSelectedProperty, .Value = True}
        selektovan.Setters.Add(New Setter(DataGridRow.BackgroundProperty, New SolidColorBrush(ColorConverter.ConvertFromString("#8399a2"))))
        selektovan.Setters.Add(New Setter(DataGridRow.ForegroundProperty, Brushes.White))
        Return selektovan
    End Function

    ' ---- Gornja traka (svi podmeniji): polja stoje iznad kolona grida ispod (utils\PoljaIznadKolona.vb).
    ' Elementi se vezuju za kolonu: pomak = koliko je od leve ivice kolone, sirina = sirina za sirinu kolone w
    ' (bez sirine: polje preko cele kolone, umanjeno za razmak izmedju polja).

    Private Sub DodajLabelu(tekst As String, kolona As Integer, Optional pomak As Func(Of Double, Double) = Nothing)
        Dim l As New Label With {
            .Content = tekst,
            .FontSize = 14,
            .Foreground = Brushes.Black
        }
        sPanel.Children.Add(l)
        Pk.Poravnaj(kolona, l, pomak)
    End Sub

    Private Function DodajDatum(kolona As Integer, tab As Integer, Optional pomak As Func(Of Double, Double) = Nothing, Optional sirina As Func(Of Double, Double) = Nothing) As DatePicker
        Dim d As New DatePicker With {
            .FontSize = 14,
            .Margin = New Thickness(0, PoljaIznadKolona.PoljeGore - 1, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 27,
            .TabIndex = tab,
            .SelectedDateFormat = DatePickerFormat.Short
        }
        Grid.SetRowSpan(d, 2)
        sPanel.Children.Add(d)
        Pk.Poravnaj(kolona, d, pomak, If(sirina, Function(w) w - PoljaIznadKolona.Razmak))
        Return d
    End Function

    Private Function DodajPolje(naziv As String, kolona As Integer, tab As Integer, Optional pomak As Func(Of Double, Double) = Nothing, Optional sirina As Func(Of Double, Double) = Nothing) As TextBox
        Dim t As New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(0, PoljaIznadKolona.PoljeGore, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Name = naziv,
            .TabIndex = tab,
            .TextAlignment = TextAlignment.Right
        }
        AddHandler t.GotFocus, Sub(s, e) t.SelectAll()
        Grid.SetRowSpan(t, 2)
        sPanel.Children.Add(t)
        Pk.Poravnaj(kolona, t, pomak, If(sirina, Function(w) w - PoljaIznadKolona.Razmak))
        Return t
    End Function

    Private Function DodajKvacicu(kolona As Integer, tab As Integer, opis As String) As CheckBox
        Dim c As New CheckBox With {
            .Margin = New Thickness(0, PoljaIznadKolona.PoljeGore + 5, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .TabIndex = tab,
            .ToolTip = opis
        }
        Grid.SetRowSpan(c, 2)
        sPanel.Children.Add(c)
        Pk.Poravnaj(kolona, c, Function(w) 6)
        Return c
    End Function

    ' Tasteri u gornjoj traci - isti izgled i raspored kao u ostalim modulima (Artikli, Akcije...):
    ' okrugle ikonice, po dva jedan ispod drugog, grupe odvojene tankom uspravnom linijom:
    '   Snimi / Odustani | radnje ekrana (Novi / Obriši, ili Novi | Aktiviraj / Deaktiviraj)
    ' Sve stoji desno od zadate kolone grida i prati je kad se kolona razvuce.
    Private Const TasterGore As Double = 5, TasterDole As Double = 40

    ' Snimi / Odustani jedan ispod drugog, desno od kolone; vraca taster Snimi (kraj lanca za Enter)
    Private Function DodajSnimiOdustani(kolona As Integer, snimi As RoutedEventHandler, odustani As RoutedEventHandler, opisSnimi As String, Optional opisOdustani As String = Nothing) As Button
        Dim cmdOK As Button = (New Taster()).DajTasterManji("cmdSnimi", "", opisSnimi, "pack://application:,,,/icons/ok.png", snimi, TasterGore, 0)
        Dim cmdCancel As Button = (New Taster()).DajTasterManji("cmdOdustani", "", If(opisOdustani, Recnik.DajRec("Odustani", Kineski)), "pack://application:,,,/icons/cancel.png", odustani, TasterDole, 0)
        TasterUTraku(kolona, cmdOK, 8)
        TasterUTraku(kolona, cmdCancel, 8)
        Return cmdOK
    End Function

    ' Radnje ekrana desno od Snimi / Odustani (iza linije). Dve radnje = par jedan ispod drugog;
    ' tri = prva sama (u sredini visine), pa linija, pa par (npr. Novi kupac | Aktiviraj / Deaktiviraj).
    Private Sub DodajRadnjeUTraci(kolona As Integer, ParamArray radnje As Tuple(Of String, String, RoutedEventHandler, String)())
        Dim x As Double = 52
        Dim i As Integer = 0
        Dim ostalo As Integer = radnje.Length
        While ostalo > 0
            LinijaUTraku(kolona, x)
            x += 12
            If ostalo = 1 OrElse ostalo = 3 Then
                ' sama radnja, u sredini visine trake
                TasterUTraku(kolona, IkonaRadnje(radnje(i), 22), x)
                i += 1 : ostalo -= 1
            Else
                TasterUTraku(kolona, IkonaRadnje(radnje(i), TasterGore), x)
                TasterUTraku(kolona, IkonaRadnje(radnje(i + 1), TasterDole), x)
                i += 2 : ostalo -= 2
            End If
            x += 44
        End While
    End Sub

    Private Function IkonaRadnje(r As Tuple(Of String, String, RoutedEventHandler, String), gore As Double) As Button
        Return (New Taster()).DajTasterManji("cmdRadnja", "", Recnik.DajRec(r.Item1, Kineski) & " – " & Recnik.DajRec(r.Item2, Kineski),
                                             "pack://application:,,,/icons/" & r.Item4, r.Item3, gore, 0)
    End Function

    Private Sub TasterUTraku(kolona As Integer, t As Button, pomak As Double)
        Grid.SetRowSpan(t, 2)
        sPanel.Children.Add(t)
        Pk.Poravnaj(kolona, t, Function(w) w + pomak)
    End Sub

    Private Sub LinijaUTraku(kolona As Integer, pomak As Double)
        Dim l As Border = Taster.DajLiniju(0)
        l.Height = 64
        l.VerticalAlignment = VerticalAlignment.Top
        sPanel.Children.Add(l)
        Pk.Poravnaj(kolona, l, Function(w) w + pomak)
    End Sub

    ' ikona: NEW.png (novo), Brisanje.png (brisanje), Ukljuci.png / Iskljuci.png (aktiviranje)
    Private Shared Function Radnja(naziv As String, opis As String, klik As RoutedEventHandler, ikona As String) As Tuple(Of String, String, RoutedEventHandler, String)
        Return Tuple.Create(naziv, opis, klik, ikona)
    End Function

    ' Rezim (Novi / Izmena...) u redu ispod polja, iza njega napomena ako je ima
    Private Function RezimLabela(Optional napomena As UIElement = Nothing) As Label
        Dim l As New Label With {
            .FontSize = 12,
            .FontWeight = FontWeights.Bold,
            .Foreground = New SolidColorBrush(ColorConverter.ConvertFromString("#FF4F6D7A")),
            .Padding = New Thickness(0),
            .Margin = New Thickness(0, 0, 10, 0),
            .VerticalAlignment = VerticalAlignment.Center
        }
        If napomena Is Nothing Then Pk.DonjiRed(l) Else Pk.DonjiRed(l, napomena)
        Return l
    End Function
#End Region

#Region "Podaci"
    ' selektujId > 0: posle ucitavanja izabrati taj period; inace tekuci (ili prvi buduci)
    Private Async Sub OsveziPeriode(Optional selektujId As Integer = 0)
        Periodi = Await DajLoyaltyPeriode(Prodavnica)
        GrdPeriodi.ItemsSource = Nothing
        GrdPeriodi.ItemsSource = Periodi
        PrikaziInfo()

        Dim p As LoyaltyPeriod = Nothing
        If selektujId > 0 Then p = Periodi.FirstOrDefault(Function(x) x.Id = selektujId)
        If p Is Nothing Then p = Periodi.FirstOrDefault(Function(x) x.Status = "TEKUCI")
        If p Is Nothing Then p = Periodi.FirstOrDefault(Function(x) x.Status = "BUDUCI")
        If p Is Nothing Then p = Periodi.LastOrDefault()

        If p IsNot Nothing Then
            GrdPeriodi.SelectedItem = p   ' ucitava formu i istoriju
            GrdPeriodi.ScrollIntoView(p)
        Else
            NoviPeriod()
        End If
    End Sub

    Private Sub UcitajUFormu(p As LoyaltyPeriod)
        izabraniPeriod = p
        DatOd.SelectedDate = p.DatumOd.Date
        DatDo.SelectedDate = p.DatumDo.Date
        For i As Integer = 0 To 2
            Dim n = p.Nivoi.FirstOrDefault(Function(x) x.Redosled = i + 1)
            TxtPrag(i).Text = If(n IsNot Nothing, n.PragTokena, PredlogPrag(i)).ToString("N0")
            TxtPopust(i).Text = If(n IsNot Nothing, n.Popust, PredlogPopust(i)).ToString("0.##")
        Next

        Dim naslovPerioda As String = p.DatumOd.ToString("dd.MM.yyyy") & " - " & p.DatumDo.ToString("dd.MM.yyyy")
        Select Case p.Status
            Case "ZAVRSEN"
                LblRezim.Content = Recnik.DajRec("Završen period", Kineski)
                PostaviIzmenu(False, False, False)
            Case "TEKUCI"
                LblRezim.Content = Recnik.DajRec("Tekući period", Kineski)
                PostaviIzmenu(False, True, True)
            Case Else
                LblRezim.Content = Recnik.DajRec("Budući period", Kineski)
                PostaviIzmenu(True, True, True)
        End Select

        UcitajIstoriju(p.Id, naslovPerioda)
    End Sub

    ' Sta sme da se menja: pocetak perioda, kraj perioda, nivoi (i snimanje)
    Private Sub PostaviIzmenu(od As Boolean, [do] As Boolean, nivoi As Boolean)
        DatOd.IsEnabled = od
        DatDo.IsEnabled = [do]
        For i As Integer = 0 To 2
            TxtPrag(i).IsReadOnly = Not nivoi
            TxtPopust(i).IsReadOnly = Not nivoi
            Dim pozadina As Brush = If(nivoi, Brushes.White, Brushes.WhiteSmoke)
            TxtPrag(i).Background = pozadina
            TxtPopust(i).Background = pozadina
        Next
        CmdSnimi.IsEnabled = od OrElse [do] OrElse nivoi
    End Sub

    ' Novi period: pocinje dan posle poslednjeg perioda (ne pre danas), traje do kraja te godine;
    ' nivoi se prepisuju iz poslednjeg perioda
    Private Sub NoviPeriod()
        izabraniPeriod = Nothing
        GrdPeriodi.UnselectAll()

        Dim poslednji As LoyaltyPeriod = Periodi.OrderBy(Function(x) x.DatumDo).LastOrDefault()
        Dim od As Date = If(poslednji IsNot Nothing, poslednji.DatumDo.Date.AddDays(1), Date.Today)
        If od < Date.Today Then od = Date.Today
        DatOd.SelectedDate = od
        DatDo.SelectedDate = New Date(od.Year, 12, 31)

        For i As Integer = 0 To 2
            Dim n = If(poslednji IsNot Nothing, poslednji.Nivoi.FirstOrDefault(Function(x) x.Redosled = i + 1), Nothing)
            TxtPrag(i).Text = If(n IsNot Nothing, n.PragTokena, PredlogPrag(i)).ToString("N0")
            TxtPopust(i).Text = If(n IsNot Nothing, n.Popust, PredlogPopust(i)).ToString("0.##")
        Next

        LblRezim.Content = Recnik.DajRec("Novi period", Kineski)
        PostaviIzmenu(True, True, True)
        LblIstorija.Content = Recnik.DajRec("Istorija izmena nivoa", Kineski)
        GrdIstorija.ItemsSource = Nothing
        DatOd.Focus()
    End Sub

    Private Async Sub UcitajIstoriju(periodId As Integer, naslovPerioda As String)
        istorijaZahtev += 1
        Dim mojZahtev As Integer = istorijaZahtev
        LblIstorija.Content = Recnik.DajRec("Istorija izmena nivoa - period", Kineski) & " " & naslovPerioda

        Dim istorija As List(Of LoyaltyNivo) = Await DajIstorijuLoyaltyNivoa(Prodavnica, periodId)
        If mojZahtev <> istorijaZahtev Then Exit Sub   ' u medjuvremenu je izabran drugi period

        Dim poslednja As DateTime? = If(istorija.Count > 0, istorija.Max(Function(x) x.VaziOd), Nothing)
        For Each n In istorija
            n.Vazeci = poslednja.HasValue AndAlso n.VaziOd = poslednja
        Next
        GrdIstorija.ItemsSource = istorija
    End Sub

    ' Tekuci i prosli period, upozorenja (danas nije u periodu, praznine izmedju perioda) i pravila
    Private Sub PrikaziInfo()
        Dim info As New List(Of String)
        Dim danas As Date = Date.Today
        Dim tekuci As LoyaltyPeriod = Periodi.FirstOrDefault(Function(x) x.Status = "TEKUCI")

        If tekuci IsNot Nothing Then
            Dim prosli As LoyaltyPeriod = Periodi.Where(Function(x) x.DatumDo < tekuci.DatumOd).OrderBy(Function(x) x.DatumDo).LastOrDefault()
            info.Add(Recnik.DajRec("Tekući period", Kineski) & ": " & Opseg(tekuci) & "   " &
                     Recnik.DajRec("Prošli period", Kineski) & ": " & If(prosli IsNot Nothing, Opseg(prosli), Recnik.DajRec("nema", Kineski)))
        Else
            info.Add("⚠ " & Recnik.DajRec("Današnji dan nije ni u jednom periodu - kupci trenutno ne skupljaju tokene. Dodajte period.", Kineski))
        End If

        Dim sortirani = Periodi.OrderBy(Function(x) x.DatumOd).ToList()
        For i As Integer = 1 To sortirani.Count - 1
            If sortirani(i).DatumOd.Date > sortirani(i - 1).DatumDo.Date.AddDays(1) Then
                info.Add("⚠ " & Recnik.DajRec("Praznina između perioda", Kineski) & ": " &
                         sortirani(i - 1).DatumDo.Date.AddDays(1).ToString("dd.MM.yyyy") & " - " & sortirani(i).DatumOd.Date.AddDays(-1).ToString("dd.MM.yyyy") &
                         " (" & Recnik.DajRec("kupovine u tim danima ne donose tokene", Kineski) & ")")
            End If
        Next

        info.Add(Recnik.DajRec("Završen period se ne može menjati. Tekućem periodu može da se promeni datum kraja i nivoi. Budući period može da se menja i briše.", Kineski))
        info.Add(Recnik.DajRec("1 token = 1 dinar plaćen na računima PROMET PRODAJA, umanjen za PROMET REFUNDACIJA. Kupac dobija bolji od dva nivoa: nivo zarađen u prošlom periodu (važi do kraja tekućeg) i nivo zarađen u tekućem periodu (važi odmah po prelasku praga, do kraja sledećeg perioda).", Kineski))
        TbInfo.Text = String.Join(vbCrLf, info)
    End Sub

    Private Function Opseg(p As LoyaltyPeriod) As String
        Return p.DatumOd.ToString("dd.MM.yyyy") & " - " & p.DatumDo.ToString("dd.MM.yyyy")
    End Function

    ' Prag: ceo broj, dozvoljeni separatori hiljada ("10.000", "10 000", "10,000")
    Private Function ParsirajPrag(tekst As String, ByRef vrednost As Integer) As Boolean
        Dim t As String = (If(tekst, "")).Replace(".", "").Replace(",", "").Replace(" ", "").Trim()
        Return Integer.TryParse(t, NumberStyles.None, CultureInfo.InvariantCulture, vrednost)
    End Function

    ' Popust: decimalni zarez ili tacka
    Private Function ParsirajPopust(tekst As String, ByRef vrednost As Decimal) As Boolean
        Dim t As String = (If(tekst, "")).Trim().Replace(",", ".")
        Return Decimal.TryParse(t, NumberStyles.Number, CultureInfo.InvariantCulture, vrednost)
    End Function
#End Region

#Region "Akcije"
    Private Sub cmdNivoi_Click(sender As Object, e As RoutedEventArgs)
        prikaz = "NIVOI"
        ButtonPanel()
        PrikaziNivoe()
    End Sub

    Private Sub cmdNoviPeriod_Click(sender As Object, e As RoutedEventArgs)
        NoviPeriod()
    End Sub

    Private Sub cmdOdustani_Click(sender As Object, e As RoutedEventArgs)
        ' kao kod Kupaca i Aplikacije: izmena se vraca na snimljeno stanje, a novi period se prazni
        If izabraniPeriod IsNot Nothing Then
            UcitajUFormu(izabraniPeriod)
        Else
            NoviPeriod()
        End If
    End Sub

    Private Async Sub cmdObrisiPeriod_Click(sender As Object, e As RoutedEventArgs)
        Dim naslov As String = Recnik.DajRec("Obračunski periodi", Kineski)
        Dim p As LoyaltyPeriod = TryCast(GrdPeriodi.SelectedItem, LoyaltyPeriod)
        If p Is Nothing Then
            MessageBox.Show(Recnik.DajRec("Izaberite period u listi.", Kineski), naslov, MessageBoxButton.OK, MessageBoxImage.Information)
            Exit Sub
        End If
        If p.Status <> "BUDUCI" Then
            MessageBox.Show(Recnik.DajRec("Može da se obriše samo budući period (period koji još nije počeo).", Kineski), naslov, MessageBoxButton.OK, MessageBoxImage.Warning)
            Exit Sub
        End If
        If MessageBox.Show(Recnik.DajRec("Obrisati period", Kineski) & " " & Opseg(p) & "?", naslov, MessageBoxButton.YesNo, MessageBoxImage.Question) <> MessageBoxResult.Yes Then Exit Sub

        Dim r As Response = Await ObrisiLoyaltyPeriod(Prodavnica, p.Id)
        If r.Status = "OK" Then
            OsveziPeriode()
        Else
            MessageBox.Show(Recnik.DajRec(r.Message, Kineski), naslov, MessageBoxButton.OK, MessageBoxImage.Error)
        End If
    End Sub

    ' dupli klik / drzan Enter ne sme dva puta da snimi (duplikat)
    Private Async Sub cmdSnimi_Click(sender As Object, e As RoutedEventArgs)
        If snimanjePeriodaUToku Then Return
        snimanjePeriodaUToku = True
        Try
            Await cmdSnimi_ClickPosao()
        Finally
            snimanjePeriodaUToku = False
        End Try
    End Sub

    Private Async Function cmdSnimi_ClickPosao() As Task
        Dim naslov As String = Recnik.DajRec("Obračunski periodi", Kineski)

        If Not DatOd.SelectedDate.HasValue OrElse Not DatDo.SelectedDate.HasValue Then
            MessageBox.Show(Recnik.DajRec("Unesite datum početka i kraja perioda.", Kineski), naslov, MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If
        Dim od As Date = DatOd.SelectedDate.Value.Date
        Dim [do] As Date = DatDo.SelectedDate.Value.Date
        If od > [do] Then
            MessageBox.Show(Recnik.DajRec("Datum početka perioda mora biti pre datuma kraja.", Kineski), naslov, MessageBoxButton.OK, MessageBoxImage.Warning)
            DatOd.Focus()
            Return
        End If

        Dim nivoi As New List(Of LoyaltyNivo)
        For i As Integer = 0 To 2
            Dim prag As Integer, popust As Decimal
            If Not ParsirajPrag(TxtPrag(i).Text, prag) OrElse prag <= 0 Then
                MessageBox.Show(Recnik.DajRec("Prag tokena mora biti ceo broj veći od 0", Kineski) & " (" & NaziviNivoa(i) & ").", naslov, MessageBoxButton.OK, MessageBoxImage.Warning)
                TxtPrag(i).Focus()
                Return
            End If
            If Not ParsirajPopust(TxtPopust(i).Text, popust) OrElse popust <= 0 OrElse popust >= 100 Then
                MessageBox.Show(Recnik.DajRec("Popust mora biti veći od 0 i manji od 100%", Kineski) & " (" & NaziviNivoa(i) & ").", naslov, MessageBoxButton.OK, MessageBoxImage.Warning)
                TxtPopust(i).Focus()
                Return
            End If
            If i > 0 AndAlso (prag <= nivoi(i - 1).PragTokena OrElse popust < nivoi(i - 1).Popust) Then
                MessageBox.Show(Recnik.DajRec("Svaki sledeći nivo mora imati veći prag i bar isti popust kao prethodni.", Kineski), naslov, MessageBoxButton.OK, MessageBoxImage.Warning)
                TxtPrag(i).Focus()
                Return
            End If
            nivoi.Add(New LoyaltyNivo With {
                .Prodavnica = Prodavnica,
                .Redosled = i + 1,
                .Naziv = NaziviNivoa(i),
                .PragTokena = prag,
                .Popust = Math.Round(popust, 2),
                .Korisnik = UserName
            })
        Next

        Dim period As New LoyaltyPeriod With {
            .Id = If(izabraniPeriod IsNot Nothing, izabraniPeriod.Id, 0),
            .Prodavnica = Prodavnica,
            .DatumOd = od,
            .DatumDo = [do],
            .Korisnik = UserName,
            .Nivoi = nivoi
        }

        Mouse.OverrideCursor = Cursors.Wait
        Dim r As Response = Await SnimiLoyaltyPeriod(period)
        Mouse.OverrideCursor = Nothing

        If r.Status = "OK" Then
            ' novi period nema Id u odgovoru - posle osvezavanja trazi se po datumima
            Dim id As Integer = period.Id
            Periodi = Await DajLoyaltyPeriode(Prodavnica)
            If id = 0 Then
                Dim novi = Periodi.FirstOrDefault(Function(x) x.DatumOd.Date = od AndAlso x.DatumDo.Date = [do])
                If novi IsNot Nothing Then id = novi.Id
            End If
            OsveziPeriode(id)
            If r.Message <> "" Then MessageBox.Show(Recnik.DajRec(r.Message, Kineski), naslov, MessageBoxButton.OK, MessageBoxImage.Information)
        Else
            MessageBox.Show(Recnik.DajRec("Period nije snimljen.", Kineski) & vbCrLf & Recnik.DajRec(r.Message, Kineski), naslov, MessageBoxButton.OK, MessageBoxImage.Error)
        End If
    End Function
#End Region
End Class
