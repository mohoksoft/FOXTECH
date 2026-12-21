Imports System.Globalization

' Akcije artikala: fiksni popust
' Unos i evidencija artikala na popustu (tabela ArtikliPopust, preko MPLocal API-ja).
' - jedan zapis po artiklu i prodavnici; zapisi se ne brisu, samo se menjaju i ukljucuju / iskljucuju
' - unosi se rabat % ili prodajna cena, drugo polje se racuna samo
' - status: AKTIVAN (omogucen i datum aktivacije je prosao), ZAKAZAN (omogucen, aktivacija u buducnosti), ISKLJUCEN
Public Class AkcijeFront
    Public Property modulGrid As Grid
    Public Property sPanel As Grid
    Public Property mainPanel As Grid
    Public Property grdUlaz As Grid
    Public Property Prodavnica As Integer = 1
    Public Property Artikli As New List(Of Artikal)
    Public Property Popusti As New List(Of ArtikalPopust)

    Private GrdPopusti As New DataGrid()
    Private GrdIstorija As New DataGrid()
    Private LblIstorija As New Label()
    Private istorijaZaSifru As Integer = -1
    Private istorijaZahtev As Integer = 0
    Private filterTekst As String = ""   ' pretraga iz glavnog prozora (txtTrazi)

    Private TxtSifra As New TextBox()
    Private TxtNaziv As New TextBox()
    Private TxtCena As New TextBox()
    Private TxtRabat As New TextBox()
    Private TxtProdajnaCena As New TextBox()
    Private DatAktivacija As New DatePicker()
    Private TxtVreme As New TextBox()
    Private ChkAktivan As New CheckBox()
    Private LblRezim As New Label()
    Private CmdSnimi As Button

    Private izabraniArtikal As Artikal = Nothing
    Private izmenaPostojeceg As Boolean = False
    Private racunam As Boolean = False

    Public Sub SetInterface()
        mainPanel.Children.Clear()
        grdUlaz.Children.Clear()
        sPanel.Children.Clear()
        sPanel.Background = New SolidColorBrush(ColorConverter.ConvertFromString("#D6E5EA"))

        filterTekst = ""
        ButtonPanel()
        PostaviFormu()
        PostaviGrid()

        OsveziGrid()
        NoviUnos()
    End Sub

#Region "Interfejs"
    Private Sub ButtonPanel()
        modulGrid.Children.Clear()

        modulGrid.Children.Add(New Label With {
            .Content = Recnik.DajRec("Akcije artikala", Kineski),
            .FontSize = 20,
            .Foreground = Brushes.White,
            .Margin = New Thickness(15, 140, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top
        })
        ' Novi, Uključi, Isključi i Osveži su u traci (PostaviFormu), pa Akcije nemaju podmeni
    End Sub

    ' Raspored kao u prototipu: labele gore, polja odmah ispod, a ispod polja rezim (Novi / Izmena) i napomena.
    ' Svako polje stoji tacno iznad svoje kolone u gridu i iste je sirine kao kolona
    ' (prati kolonu i kada se ona razvuce misem) - vidi utils\PoljaIznadKolona.vb.
    ' Enter: Sifra -> Rabat -> Prodajna cena -> Datum -> Vreme -> taster Snimi
    Private Const PoljeGore As Double = PoljaIznadKolona.PoljeGore   ' vrh polja (ispod labela)

    ' Kolone grida GrdPopusti (redosled kao u PostaviGrid)
    Private Const KolSifra As Integer = 0, KolNazivSrpski As Integer = 1, KolNazivKineski As Integer = 2, KolCena As Integer = 3,
                  KolRabat As Integer = 4, KolProdajna As Integer = 5, KolAktivno As Integer = 6, KolStatus As Integer = 7
    Private Const SirinaVreme As Double = 55, SirinaStrelice As Double = 16
    Private Const Razmak As Double = PoljaIznadKolona.Razmak   ' razmak izmedju susednih polja (polje = sirina kolone - razmak)
    ' u koloni Aktivno od: [datum] 3 [vreme] 2 [strelice] razmak
    Private Const VremeOdDesno As Double = Razmak + SirinaStrelice + 2 + SirinaVreme

    Private Pk As PoljaIznadKolona   ' polja iznad kolona grida GrdPopusti
    Private TxtNazivKineski As New TextBox()
    Private CmdOdustani As Button

    Private Sub PostaviFormu()
        Pk = New PoljaIznadKolona(sPanel)

        ' Sifra
        DodajLabelu("Šifra / BarCod", KolSifra)
        TxtSifra = DodajPolje("TxtSifra", KolSifra, 1)
        AddHandler TxtSifra.KeyDown, Sub(s, e)
                                         If e.Key = Key.Enter Then
                                             e.Handled = True
                                             PronadjiArtikal()
                                         End If
                                     End Sub

        ' Naziv srpski i kineski (samo prikaz)
        DodajLabelu("Naziv srpski", KolNazivSrpski)
        TxtNaziv = DodajPolje("TxtNaziv", KolNazivSrpski, 0)
        SamoPrikaz(TxtNaziv)

        DodajLabelu("Naziv kineski", KolNazivKineski)
        TxtNazivKineski = DodajPolje("TxtNazivKineski", KolNazivKineski, 0)
        SamoPrikaz(TxtNazivKineski)

        ' Cena (Lager)
        DodajLabelu("Cena", KolCena)
        TxtCena = DodajPolje("TxtCena", KolCena, 0)
        SamoPrikaz(TxtCena)
        TxtCena.TextAlignment = TextAlignment.Right

        ' Rabat %
        DodajLabelu("Rabat %", KolRabat)
        TxtRabat = DodajPolje("TxtRabat", KolRabat, 2)
        TxtRabat.TextAlignment = TextAlignment.Right
        AddHandler TxtRabat.TextChanged, Sub(s, e) RabatPromenjen()

        ' Prodajna cena
        DodajLabelu("Prodajna cena", KolProdajna)
        TxtProdajnaCena = DodajPolje("TxtProdajnaCena", KolProdajna, 3)
        TxtProdajnaCena.TextAlignment = TextAlignment.Right
        AddHandler TxtProdajnaCena.TextChanged, Sub(s, e) ProdajnaCenaPromenjena()

        ' Aktivno od: u jednoj koloni datum, vreme i strelice za vreme
        DodajLabelu("Aktivno od", KolAktivno)
        DatAktivacija = New DatePicker With {
            .FontSize = 14,
            .Margin = New Thickness(0, PoljeGore - 1, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 27,
            .TabIndex = 4,
            .SelectedDateFormat = DatePickerFormat.Short
        }
        Grid.SetRowSpan(DatAktivacija, 2)
        sPanel.Children.Add(DatAktivacija)
        Poravnaj(KolAktivno, DatAktivacija, Function(w) 0, Function(w) w - VremeOdDesno - 3)

        ' Vreme: upis ili listanje (strelice gore/dole, tockic misa, tasteri pored polja)
        TxtVreme = DodajPolje("TxtVreme", -1, 5)
        TxtVreme.Width = SirinaVreme
        Poravnaj(KolAktivno, TxtVreme, Function(w) w - VremeOdDesno)
        TxtVreme.ToolTip = Recnik.DajRec("Vreme u formatu HH:mm, npr. 08:00. Strelice gore/dole ili točkić miša menjaju vreme: sate ako je kursor na satima, inače minute po 15.", Kineski)
        AddHandler TxtVreme.PreviewKeyDown, Sub(s, e)
                                                Select Case e.Key
                                                    Case Key.Up
                                                        e.Handled = True
                                                        PomeriVreme(1)
                                                    Case Key.Down
                                                        e.Handled = True
                                                        PomeriVreme(-1)
                                                End Select
                                            End Sub
        AddHandler TxtVreme.PreviewMouseWheel, Sub(s, e)
                                                   e.Handled = True
                                                   PomeriVreme(If(e.Delta > 0, 1, -1))
                                               End Sub
        DodajTasterVreme("▲", 1, PoljeGore)
        DodajTasterVreme("▼", -1, PoljeGore + 12.5)

        ' Omogucen (kolona Status)
        DodajLabelu("Omogućen", KolStatus)
        ChkAktivan = New CheckBox With {
            .Margin = New Thickness(0, PoljeGore + 5, 0, 0),
            .IsChecked = True,
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .TabIndex = 6
        }
        Grid.SetRowSpan(ChkAktivan, 2)
        sPanel.Children.Add(ChkAktivan)
        Poravnaj(KolStatus, ChkAktivan, Function(w) 6)

        ' Tasteri desno od poslednje kolone (kao u traci Artikala), u grupama odvojenim tankom linijom:
        '   Snimi / Odustani | Novi / Osveži | Uključi / Isključi   (Novi, Uključi, Isključi, Osveži ranije u podmeniju)
        ' (po dva tastera jedan ispod drugog, da traka ne bude preduga posle poslednje kolone)
        CmdSnimi = (New Taster()).DajTasterManji("cmdSnimiPopust", "", Recnik.DajRec("Snimi popust", Kineski), "pack://application:,,,/icons/ok.png", AddressOf cmdSnimi_Click, 5, 0)
        CmdOdustani = (New Taster()).DajTasterManji("cmdOdustaniPopust", "", Recnik.DajRec("Odustani", Kineski), "pack://application:,,,/icons/cancel.png", AddressOf cmdOdustani_Click, 40, 0)
        CmdSnimi.TabIndex = 7
        DodajTasterTrake(CmdSnimi, 8)
        DodajTasterTrake(CmdOdustani, 8)

        DodajLinijuTrake(52)
        DodajTasterTrake((New Taster()).DajTasterManji("cmdNoviPopust", "", Recnik.DajRec("Unos novog popusta", Kineski), "pack://application:,,,/icons/NEW.png", AddressOf cmdNovi_Click, 5, 0), 64)
        DodajTasterTrake((New Taster()).DajTasterManji("cmdOsvezi", "", Recnik.DajRec("Ponovno učitavanje liste popusta", Kineski), "pack://application:,,,/icons/Osvezi.png", AddressOf cmdOsvezi_Click, 40, 0), 64)

        DodajLinijuTrake(108)
        DodajTasterTrake((New Taster()).DajTasterManji("cmdUkljuci", "", Recnik.DajRec("Uključivanje popusta za selektovani artikal", Kineski), "pack://application:,,,/icons/Ukljuci.png", AddressOf cmdUkljuci_Click, 5, 0), 120)
        DodajTasterTrake((New Taster()).DajTasterManji("cmdIskljuci", "", Recnik.DajRec("Isključivanje popusta za selektovani artikal", Kineski), "pack://application:,,,/icons/Iskljuci.png", AddressOf cmdIskljuci_Click, 40, 0), 120)

        ' Ispod polja: rezim (Novi popust / Izmena popusta) i napomena
        LblRezim = New Label With {
            .FontSize = 12,
            .FontWeight = FontWeights.Bold,
            .Foreground = New SolidColorBrush(ColorConverter.ConvertFromString("#FF4F6D7A")),
            .Padding = New Thickness(0),
            .Margin = New Thickness(0, 0, 10, 0),
            .VerticalAlignment = VerticalAlignment.Center
        }
        Dim tbNapomena As New TextBlock With {
            .Text = Recnik.DajRec("Unesite rabat ili prodajnu cenu, drugo polje se računa samo.", Kineski),
            .FontSize = 11,
            .Foreground = Brushes.DimGray,
            .VerticalAlignment = VerticalAlignment.Center
        }
        Pk.DonjiRed(LblRezim, tbNapomena)

        ' Enter: Rabat -> Prodajna cena -> Datum -> Vreme -> Snimi (Enter u sifri trazi artikal i ide na rabat)
        PoljaIznadKolona.EnterLanac(TxtRabat, TxtProdajnaCena, DatAktivacija, TxtVreme, CmdSnimi)
    End Sub

    ' taster u traci, "pomak" px desno od kraja poslednje kolone grida (prati kolonu kad se razvuce)
    Private Sub DodajTasterTrake(t As Button, pomak As Double)
        Grid.SetRowSpan(t, 2)
        sPanel.Children.Add(t)
        Poravnaj(KolStatus, t, Function(w) w + pomak)
    End Sub

    Private Sub DodajLinijuTrake(pomak As Double)
        Dim l As Border = Taster.DajLiniju(0)
        l.Height = 64
        l.VerticalAlignment = VerticalAlignment.Top
        sPanel.Children.Add(l)
        Poravnaj(KolStatus, l, Function(w) w + pomak)
    End Sub

    Private Sub SamoPrikaz(t As TextBox)
        t.IsReadOnly = True
        t.IsTabStop = False
        t.Background = Brushes.WhiteSmoke
    End Sub

    Private Sub Poravnaj(kolona As Integer, el As FrameworkElement, Optional pomak As Func(Of Double, Double) = Nothing, Optional sirina As Func(Of Double, Double) = Nothing)
        Pk.Poravnaj(kolona, el, pomak, sirina)
    End Sub

    Private Sub DodajLabelu(tekst As String, kolona As Integer)
        Dim l As New Label With {
            .Content = Recnik.DajRec(tekst, Kineski),
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Margin = New Thickness(0, 0, 0, 0)
        }
        sPanel.Children.Add(l)
        Poravnaj(kolona, l)
    End Sub

    ' kolona = -1: polje se ne vezuje automatski za kolonu (poravnava ga pozivalac)
    Private Function DodajPolje(naziv As String, kolona As Integer, tab As Integer) As TextBox
        Dim t As New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(0, PoljeGore, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Name = naziv,
            .TabIndex = tab
        }
        AddHandler t.GotFocus, Sub(s, e) t.SelectAll()
        Grid.SetRowSpan(t, 2)
        sPanel.Children.Add(t)
        If kolona >= 0 Then Poravnaj(kolona, t, Nothing, Function(w) w - Razmak)
        Return t
    End Function

    ' Mali taster gore/dole desno od polja za vreme (drzanjem tastera vreme se lista dalje)
    Private Sub DodajTasterVreme(znak As String, smer As Integer, vrh As Double)
        Dim t As New Primitives.RepeatButton With {
            .Content = znak,
            .FontSize = 7,
            .Padding = New Thickness(0),
            .Width = SirinaStrelice,
            .Height = 12.5,
            .Margin = New Thickness(0, vrh, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .IsTabStop = False,
            .Focusable = False,
            .Delay = 400,
            .Interval = 120
        }
        AddHandler t.Click, Sub(s, e) PomeriVreme(smer)
        Grid.SetRowSpan(t, 2)
        sPanel.Children.Add(t)
        Poravnaj(KolAktivno, t, Function(w) w - Razmak - SirinaStrelice)
    End Sub

    ' Pomeranje vremena za jedan korak: sat ako je kursor na satima, inace minuti po 15 (08:00 -> 08:15 -> 08:30...)
    Private Sub PomeriVreme(smer As Integer)
        Dim tekst As String = TxtVreme.Text.Trim()
        Dim t As DateTime
        Dim minuti As Integer = 8 * 60
        If DateTime.TryParseExact(tekst, {"H:mm", "HH:mm", "H.mm", "HH.mm"}, CultureInfo.InvariantCulture, DateTimeStyles.None, t) Then
            minuti = t.Hour * 60 + t.Minute
        End If

        Dim dvotacka As Integer = tekst.IndexOfAny({":"c, "."c})
        Dim naSatima As Boolean = TxtVreme.IsKeyboardFocused AndAlso TxtVreme.SelectionLength = 0 AndAlso
                                  dvotacka >= 0 AndAlso TxtVreme.CaretIndex <= dvotacka
        If naSatima Then
            minuti += smer * 60
        ElseIf smer > 0 Then
            minuti = (minuti \ 15 + 1) * 15
        Else
            minuti = ((minuti + 14) \ 15 - 1) * 15
        End If
        minuti = ((minuti Mod 1440) + 1440) Mod 1440

        Dim kursor As Integer = TxtVreme.CaretIndex
        TxtVreme.Text = (minuti \ 60).ToString("00") & ":" & (minuti Mod 60).ToString("00")
        TxtVreme.CaretIndex = If(naSatima, Math.Min(kursor, 2), TxtVreme.Text.Length)
    End Sub

    Private Sub PostaviGrid()
        GrdPopusti = New DataGrid With {
            .Name = "GrdPopusti",
            .AutoGenerateColumns = False,
            .CanUserAddRows = False,
            .CanUserDeleteRows = False,
            .IsReadOnly = True,
            .SelectionMode = DataGridSelectionMode.Single,
            .SelectionUnit = DataGridSelectionUnit.FullRow,
            .Margin = New Thickness(1, 1, 1, 1)
        }
        AddHandler GrdPopusti.SelectionChanged, Sub(s, e)
                                                    Dim ap As ArtikalPopust = TryCast(GrdPopusti.SelectedItem, ArtikalPopust)
                                                    If ap IsNot Nothing Then UcitajUFormu(ap)
                                                End Sub

        Dim desno As New Style(GetType(TextBlock))
        desno.Setters.Add(New Setter(TextBlock.TextAlignmentProperty, TextAlignment.Right))

        ' polja forme stoje iznad ovih kolona i iste su sirine (PoravnajPolja)
        Pk.PratiGrid(GrdPopusti)

        ' Sifra 110 da stane i bar kod; Aktivno od 215 da stanu ceo datum, vreme i strelice
        GrdPopusti.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Šifra", Kineski), .Binding = New Binding("SifraArtikla"), .Width = New DataGridLength(110)})
        GrdPopusti.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Naziv srpski", Kineski), .Binding = New Binding("NazivSrpski"), .Width = New DataGridLength(250)})
        GrdPopusti.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Naziv kineski", Kineski), .Binding = New Binding("NazivKineski"), .Width = New DataGridLength(200)})
        GrdPopusti.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Cena", Kineski), .Binding = New Binding("Cena") With {.StringFormat = "N2"}, .Width = New DataGridLength(100), .ElementStyle = desno})
        GrdPopusti.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Rabat %", Kineski), .Binding = New Binding("Rabat") With {.StringFormat = "N2"}, .Width = New DataGridLength(80), .ElementStyle = desno})
        GrdPopusti.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Prodajna cena", Kineski), .Binding = New Binding("ProdajnaCena") With {.StringFormat = "N2"}, .Width = New DataGridLength(110), .ElementStyle = desno})
        GrdPopusti.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Aktivno od", Kineski), .Binding = New Binding("Aktivacija") With {.StringFormat = "dd.MM.yyyy HH:mm"}, .Width = New DataGridLength(215)})
        GrdPopusti.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Status", Kineski), .Binding = New Binding("StatusPrikaz"), .Width = New DataGridLength(110)})

        ' na uzem ekranu (npr. 1366x768) suzavaju se nazivi, da tasteri desno od kolone Status (do 160 px) ostanu vidljivi
        Pk.SuzavajKolone(160, KolNazivSrpski, KolNazivKineski)

        ' Boja reda po statusu
        Dim rowStyle As New Style(GetType(DataGridRow))
        Dim zakazan As New DataTrigger With {.Binding = New Binding("Status"), .Value = "ZAKAZAN"}
        zakazan.Setters.Add(New Setter(DataGridRow.BackgroundProperty, New SolidColorBrush(ColorConverter.ConvertFromString("#FFF6E7B8"))))
        rowStyle.Triggers.Add(zakazan)
        Dim iskljucen As New DataTrigger With {.Binding = New Binding("Status"), .Value = "ISKLJUČEN"}
        iskljucen.Setters.Add(New Setter(DataGridRow.ForegroundProperty, Brushes.Gray))
        rowStyle.Triggers.Add(iskljucen)
        Dim selektovan As New Trigger With {.Property = DataGridRow.IsSelectedProperty, .Value = True}
        selektovan.Setters.Add(New Setter(DataGridRow.BackgroundProperty, New SolidColorBrush(ColorConverter.ConvertFromString("#8399a2"))))
        selektovan.Setters.Add(New Setter(DataGridRow.ForegroundProperty, Brushes.White))
        rowStyle.Triggers.Add(selektovan)
        GrdPopusti.RowStyle = rowStyle

        ' Istorija izmena (ispod liste popusta)
        LblIstorija = New Label With {
            .FontSize = 14,
            .FontWeight = FontWeights.Bold,
            .Foreground = Brushes.White,
            .Margin = New Thickness(5, 4, 0, 0)
        }

        GrdIstorija = New DataGrid With {
            .Name = "GrdIstorija",
            .AutoGenerateColumns = False,
            .CanUserAddRows = False,
            .CanUserDeleteRows = False,
            .IsReadOnly = True,
            .SelectionMode = DataGridSelectionMode.Single,
            .SelectionUnit = DataGridSelectionUnit.FullRow,
            .Margin = New Thickness(1, 1, 1, 1)
        }
        GrdIstorija.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Vreme", Kineski), .Binding = New Binding("VremeIzmene") With {.StringFormat = "dd.MM.yyyy HH:mm:ss"}, .Width = New DataGridLength(150)})
        GrdIstorija.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Šifra", Kineski), .Binding = New Binding("SifraArtikla"), .Width = New DataGridLength(80)})
        GrdIstorija.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Naziv srpski", Kineski), .Binding = New Binding("NazivSrpski"), .Width = New DataGridLength(220)})
        GrdIstorija.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Vrsta", Kineski), .Binding = New Binding("VrstaPrikaz"), .Width = New DataGridLength(100)})
        Dim wrap As New Style(GetType(TextBlock))
        wrap.Setters.Add(New Setter(TextBlock.TextWrappingProperty, TextWrapping.Wrap))
        GrdIstorija.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Izmena", Kineski), .Binding = New Binding("Opis"), .Width = New DataGridLength(1, DataGridLengthUnitType.Star), .ElementStyle = wrap})
        GrdIstorija.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Korisnik", Kineski), .Binding = New Binding("Korisnik"), .Width = New DataGridLength(100)})

        ' Boja reda: izmena kojom je rabat povecan
        Dim rowStyleIstorija As New Style(GetType(DataGridRow))
        Dim rabatPovecan As New DataTrigger With {.Binding = New Binding("RabatPovecan"), .Value = True}
        rabatPovecan.Setters.Add(New Setter(DataGridRow.BackgroundProperty, New SolidColorBrush(ColorConverter.ConvertFromString("#FFF8CBCB"))))
        rowStyleIstorija.Triggers.Add(rabatPovecan)
        Dim selektovanIstorija As New Trigger With {.Property = DataGridRow.IsSelectedProperty, .Value = True}
        selektovanIstorija.Setters.Add(New Setter(DataGridRow.BackgroundProperty, New SolidColorBrush(ColorConverter.ConvertFromString("#8399a2"))))
        selektovanIstorija.Setters.Add(New Setter(DataGridRow.ForegroundProperty, Brushes.White))
        rowStyleIstorija.Triggers.Add(selektovanIstorija)
        GrdIstorija.RowStyle = rowStyleIstorija

        ' Raspored: popusti (gore) / naslov istorije / istorija (dole)
        Dim raspored As New Grid()
        raspored.RowDefinitions.Add(New RowDefinition With {.Height = New GridLength(3, GridUnitType.Star)})
        raspored.RowDefinitions.Add(New RowDefinition With {.Height = GridLength.Auto})
        raspored.RowDefinitions.Add(New RowDefinition With {.Height = New GridLength(2, GridUnitType.Star)})
        Grid.SetRow(GrdPopusti, 0)
        Grid.SetRow(LblIstorija, 1)
        Grid.SetRow(GrdIstorija, 2)
        raspored.Children.Add(GrdPopusti)
        raspored.Children.Add(LblIstorija)
        raspored.Children.Add(GrdIstorija)

        mainPanel.Children.Add(raspored)
    End Sub

    ' sifra = 0 -> poslednje izmene za sve artikle (ili, ako je ukljucena pretraga, izmene svih pronadjenih artikala)
    Private Async Sub OsveziIstoriju(sifra As Integer, Optional uvek As Boolean = False)
        If sifra = istorijaZaSifru AndAlso Not uvek Then Exit Sub
        istorijaZaSifru = sifra
        istorijaZahtev += 1
        Dim mojZahtev As Integer = istorijaZahtev

        Dim lista As List(Of ArtikalPopustIstorija)
        If sifra = 0 AndAlso filterTekst <> "" Then
            LblIstorija.Content = Recnik.DajRec("Istorija izmena - pretraga", Kineski) & ": " & filterTekst
            Dim sifre = FiltriraniPopusti().Select(Function(x) x.SifraArtikla).Distinct().ToList()
            Dim rezultati = Await Task.WhenAll(sifre.Select(Function(s) DajIstorijuArtikliPopust(Prodavnica, s)))
            lista = rezultati.SelectMany(Function(l) l).OrderByDescending(Function(x) x.VremeIzmene).ThenByDescending(Function(x) x.Id).ToList()
        Else
            If sifra = 0 Then
                LblIstorija.Content = Recnik.DajRec("Istorija izmena - poslednje izmene", Kineski)
            Else
                LblIstorija.Content = Recnik.DajRec("Istorija izmena - šifra", Kineski) & " " & sifra
            End If
            lista = Await DajIstorijuArtikliPopust(Prodavnica, sifra)
        End If

        ' u medjuvremenu je mozda izabran drugi artikal ili promenjena pretraga
        If mojZahtev <> istorijaZahtev Then Exit Sub
        GrdIstorija.ItemsSource = lista
    End Sub
#End Region

#Region "Pretraga"
    ' Poziva se iz glavnog prozora (polje txtTrazi, Enter). Prazan tekst = prikaz svih popusta.
    ' Trazi po sifri, srpskom i kineskom nazivu - artikal se prikazuje ako bilo koje polje sadrzi uneti tekst.
    Public Sub Filtriraj(tekst As String)
        filterTekst = If(tekst, "").Trim()
        GrdPopusti.ItemsSource = Nothing
        GrdPopusti.ItemsSource = FiltriraniPopusti()
        istorijaZaSifru = -1
        NoviUnos()   ' ponistava izbor i ucitava istoriju pronadjenih artikala
    End Sub

    Private Function FiltriraniPopusti() As List(Of ArtikalPopust)
        If filterTekst = "" OrElse Popusti Is Nothing Then Return Popusti
        Dim t As String = filterTekst.ToLower()
        Return Popusti.Where(Function(x) x.SifraArtikla.ToString().Contains(t) OrElse
                                         (x.NazivSrpski IsNot Nothing AndAlso x.NazivSrpski.ToLower().Contains(t)) OrElse
                                         (x.NazivKineski IsNot Nothing AndAlso x.NazivKineski.ToLower().Contains(t))).ToList()
    End Function
#End Region

#Region "Podaci"
    ' prikaziSifru: red se samo prikaze (scroll); selektuj = True: red se i selektuje (ucitava se u formu)
    Public Async Sub OsveziGrid(Optional prikaziSifru As Integer = 0, Optional selektuj As Boolean = False)
        Popusti = Await DajArtiklePopust(Prodavnica)
        Dim prikazani As List(Of ArtikalPopust) = FiltriraniPopusti()   ' pretraga ostaje ukljucena
        GrdPopusti.ItemsSource = Nothing
        GrdPopusti.ItemsSource = prikazani

        ' posle svake izmene istorija mora ponovo da se ucita
        istorijaZaSifru = -1
        Dim selektovano As Boolean = False

        If prikaziSifru > 0 Then
            Dim ap = prikazani.FirstOrDefault(Function(x) x.SifraArtikla = prikaziSifru)
            If ap IsNot Nothing Then
                If selektuj Then
                    GrdPopusti.SelectedItem = ap   ' ucitava formu i istoriju artikla
                    selektovano = True
                End If
                GrdPopusti.ScrollIntoView(ap)
            End If
        End If

        If Not selektovano Then OsveziIstoriju(0)
    End Sub

    Private Sub NoviUnos()
        izmenaPostojeceg = False
        izabraniArtikal = Nothing
        LblRezim.Content = Recnik.DajRec("Novi popust", Kineski)

        racunam = True
        TxtSifra.Text = ""
        TxtNaziv.Text = ""
        TxtNazivKineski.Text = ""
        TxtCena.Text = ""
        TxtRabat.Text = ""
        TxtProdajnaCena.Text = ""
        racunam = False

        TxtSifra.IsReadOnly = False
        TxtSifra.Background = Brushes.White
        DatAktivacija.SelectedDate = Date.Today
        TxtVreme.Text = "08:00"
        ChkAktivan.IsChecked = True

        GrdPopusti.UnselectAll()
        OsveziIstoriju(0)
        TxtSifra.Focus()
    End Sub

    Private Sub UcitajUFormu(ap As ArtikalPopust)
        izmenaPostojeceg = True
        izabraniArtikal = Artikli.FirstOrDefault(Function(x) x.Sifra = ap.SifraArtikla)
        LblRezim.Content = Recnik.DajRec("Izmena popusta", Kineski)

        racunam = True
        TxtSifra.Text = ap.SifraArtikla.ToString()
        TxtNaziv.Text = ap.NazivSrpski
        TxtNazivKineski.Text = ap.NazivKineski
        ' Cena: tekuca cena sa Lagera, ako artikal postoji u listi; inace cena zapamcena u popustu
        Dim cena As Decimal = If(izabraniArtikal IsNot Nothing, CDec(izabraniArtikal.Cena), ap.Cena)
        TxtCena.Text = cena.ToString("N2")
        TxtRabat.Text = ap.Rabat.ToString("0.##")
        TxtProdajnaCena.Text = ap.ProdajnaCena.ToString("0.00")
        racunam = False

        TxtSifra.IsReadOnly = True
        TxtSifra.Background = Brushes.WhiteSmoke
        If ap.Aktivacija.HasValue Then
            DatAktivacija.SelectedDate = ap.Aktivacija.Value.Date
            TxtVreme.Text = ap.Aktivacija.Value.ToString("HH:mm")
        Else
            DatAktivacija.SelectedDate = Date.Today
            TxtVreme.Text = "08:00"
        End If
        ChkAktivan.IsChecked = ap.Aktivan

        OsveziIstoriju(ap.SifraArtikla)
    End Sub

    Private Sub PronadjiArtikal()
        Dim unos As String = TxtSifra.Text.Trim()
        If unos = "" Then Exit Sub

        Dim art As Artikal = Nothing
        Dim sifra As Integer
        If Integer.TryParse(unos, sifra) Then
            art = Artikli.FirstOrDefault(Function(x) x.Sifra = sifra)
        End If
        If art Is Nothing Then
            art = Artikli.FirstOrDefault(Function(x) x.BarCod IsNot Nothing AndAlso x.BarCod.Trim() = unos)
        End If

        If art Is Nothing Then
            MessageBox.Show(Recnik.DajRec("Artikal nije pronađen.", Kineski), Recnik.DajRec("Akcije artikala", Kineski), MessageBoxButton.OK, MessageBoxImage.Warning)
            TxtSifra.SelectAll()
            Exit Sub
        End If

        ' Artikal vec ima zapis - zapisi se ne brisu, pa se menja postojeci
        Dim postojeci = Popusti.FirstOrDefault(Function(x) x.SifraArtikla = art.Sifra)
        If postojeci IsNot Nothing Then
            MessageBox.Show(Recnik.DajRec("Artikal već ima zapis o popustu. Otvoren je postojeći zapis za izmenu.", Kineski), Recnik.DajRec("Akcije artikala", Kineski), MessageBoxButton.OK, MessageBoxImage.Information)
            GrdPopusti.SelectedItem = postojeci
            GrdPopusti.ScrollIntoView(postojeci)
            TxtRabat.Focus()
            Exit Sub
        End If

        If art.Cena <= 0 Then
            MessageBox.Show(Recnik.DajRec("Artikal nema cenu na lageru. Popust ne može da se unese.", Kineski), Recnik.DajRec("Akcije artikala", Kineski), MessageBoxButton.OK, MessageBoxImage.Warning)
            Exit Sub
        End If

        izabraniArtikal = art
        TxtSifra.Text = art.Sifra.ToString()
        TxtNaziv.Text = art.NazivSrpski
        TxtNazivKineski.Text = art.NazivKineski
        TxtCena.Text = CDec(art.Cena).ToString("N2")
        TxtRabat.Focus()
    End Sub

    Private Function TrenutnaCena() As Decimal
        If izabraniArtikal IsNot Nothing Then Return CDec(izabraniArtikal.Cena)
        Dim c As Decimal
        If ParsirajBroj(TxtCena.Text, c) Then Return c
        Return 0
    End Function

    Private Sub RabatPromenjen()
        If racunam Then Exit Sub
        Dim cena = TrenutnaCena()
        Dim rabat As Decimal
        racunam = True
        If cena > 0 AndAlso ParsirajBroj(TxtRabat.Text, rabat) Then
            TxtProdajnaCena.Text = Math.Round(cena * (1 - rabat / 100D), 2).ToString("0.00")
        Else
            TxtProdajnaCena.Text = ""
        End If
        racunam = False
    End Sub

    Private Sub ProdajnaCenaPromenjena()
        If racunam Then Exit Sub
        Dim cena = TrenutnaCena()
        Dim pc As Decimal
        racunam = True
        If cena > 0 AndAlso ParsirajBroj(TxtProdajnaCena.Text, pc) Then
            TxtRabat.Text = Math.Round((1 - pc / cena) * 100D, 2).ToString("0.##")
        Else
            TxtRabat.Text = ""
        End If
        racunam = False
    End Sub

    ' Prihvata i zarez i tacku kao decimalni separator
    Private Function ParsirajBroj(tekst As String, ByRef vrednost As Decimal) As Boolean
        If String.IsNullOrWhiteSpace(tekst) Then Return False
        Dim t = tekst.Trim().Replace(" ", "")
        ' "1.234,56" -> "1234.56"; "1234,56" -> "1234.56"
        If t.Contains(",") AndAlso t.Contains(".") Then
            If t.LastIndexOf(",") > t.LastIndexOf(".") Then
                t = t.Replace(".", "").Replace(",", ".")
            Else
                t = t.Replace(",", "")
            End If
        Else
            t = t.Replace(",", ".")
        End If
        Return Decimal.TryParse(t, NumberStyles.Number, CultureInfo.InvariantCulture, vrednost)
    End Function
#End Region

#Region "Tasteri"
    Private Async Sub cmdSnimi_Click(sender As Object, e As RoutedEventArgs)
        Dim naslov = Recnik.DajRec("Akcije artikala", Kineski)

        Dim sifra As Integer
        If Not Integer.TryParse(TxtSifra.Text.Trim(), sifra) OrElse TxtNaziv.Text = "" Then
            MessageBox.Show(Recnik.DajRec("Unesite šifru artikla i pritisnite Enter.", Kineski), naslov, MessageBoxButton.OK, MessageBoxImage.Warning)
            TxtSifra.Focus()
            Exit Sub
        End If

        Dim cena = TrenutnaCena()
        Dim rabat As Decimal, prodajna As Decimal
        If Not ParsirajBroj(TxtRabat.Text, rabat) OrElse rabat <= 0 OrElse rabat >= 100 Then
            MessageBox.Show(Recnik.DajRec("Rabat mora biti veći od 0 i manji od 100%.", Kineski), naslov, MessageBoxButton.OK, MessageBoxImage.Warning)
            TxtRabat.Focus()
            Exit Sub
        End If
        If Not ParsirajBroj(TxtProdajnaCena.Text, prodajna) OrElse prodajna <= 0 OrElse prodajna >= cena Then
            MessageBox.Show(Recnik.DajRec("Prodajna cena mora biti veća od 0 i manja od cene artikla.", Kineski), naslov, MessageBoxButton.OK, MessageBoxImage.Warning)
            TxtProdajnaCena.Focus()
            Exit Sub
        End If

        If Not DatAktivacija.SelectedDate.HasValue Then
            MessageBox.Show(Recnik.DajRec("Unesite datum aktivacije.", Kineski), naslov, MessageBoxButton.OK, MessageBoxImage.Warning)
            DatAktivacija.Focus()
            Exit Sub
        End If
        Dim vreme As DateTime
        If Not DateTime.TryParseExact(TxtVreme.Text.Trim(), {"H:mm", "HH:mm", "H.mm", "HH.mm"}, CultureInfo.InvariantCulture, DateTimeStyles.None, vreme) Then
            MessageBox.Show(Recnik.DajRec("Vreme aktivacije unesite u formatu HH:mm (npr. 08:00).", Kineski), naslov, MessageBoxButton.OK, MessageBoxImage.Warning)
            TxtVreme.Focus()
            Exit Sub
        End If
        Dim aktivacija As DateTime = DatAktivacija.SelectedDate.Value.Date.Add(vreme.TimeOfDay)

        Dim ap As New ArtikalPopust With {
            .Prodavnica = Prodavnica,
            .SifraArtikla = sifra,
            .Cena = Math.Round(cena, 2),
            .Rabat = Math.Round(rabat, 2),
            .ProdajnaCena = Math.Round(prodajna, 2),
            .Aktivacija = aktivacija,
            .Aktivan = ChkAktivan.IsChecked.GetValueOrDefault(),
            .Korisnik = UserName
        }

        Mouse.OverrideCursor = Cursors.Wait
        Dim r As Response = Await SnimiArtikalPopust(ap)
        Mouse.OverrideCursor = Nothing

        If r.Status = "OK" Then
            NoviUnos()
            OsveziGrid(sifra)
        Else
            MessageBox.Show(Recnik.DajRec("Popust nije snimljen.", Kineski) & vbCrLf & r.Message, naslov, MessageBoxButton.OK, MessageBoxImage.Error)
        End If
    End Sub

    Private Sub cmdOdustani_Click(sender As Object, e As RoutedEventArgs)
        NoviUnos()
    End Sub

    Private Sub cmdNovi_Click(sender As Object, e As RoutedEventArgs)
        NoviUnos()
    End Sub

    Private Sub cmdUkljuci_Click(sender As Object, e As RoutedEventArgs)
        PromeniStatus(True)
    End Sub

    Private Sub cmdIskljuci_Click(sender As Object, e As RoutedEventArgs)
        PromeniStatus(False)
    End Sub

    Private Sub cmdOsvezi_Click(sender As Object, e As RoutedEventArgs)
        NoviUnos()
        OsveziGrid()
    End Sub

    Private Async Sub PromeniStatus(status As Boolean)
        Dim ap As ArtikalPopust = TryCast(GrdPopusti.SelectedItem, ArtikalPopust)
        If ap Is Nothing Then
            MessageBox.Show(Recnik.DajRec("Izaberite artikal u listi.", Kineski), Recnik.DajRec("Akcije artikala", Kineski), MessageBoxButton.OK, MessageBoxImage.Information)
            Exit Sub
        End If
        If ap.Aktivan = status Then Exit Sub

        Dim r As Response = Await SetujStatusArtiklaPopust(Prodavnica, ap.SifraArtikla, status)
        If r.Status = "OK" Then
            OsveziGrid(ap.SifraArtikla, True)
        Else
            MessageBox.Show(r.Message, Recnik.DajRec("Akcije artikala", Kineski), MessageBoxButton.OK, MessageBoxImage.Error)
        End If
    End Sub
#End Region
End Class
