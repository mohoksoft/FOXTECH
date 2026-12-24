' Promet - statisticki izvestaji, organizovani u grupe (kao Lojalnost):
' desno gore grupe (Prodaja i promet, Artikli, Popusti, Lojalnost, Kontrolni), ispod linije izvestaji izabrane grupe.
' Bela traka: naziv izvestaja, period Od-Do, "Samo fiskalizovani racuni", Prikazi, Excel, Stampa.
' Novi izvestaji dolaze sa API-ja (api/izvestaj/...) kao tabela sa srpskim nazivima kolona - ovde se prevode.
' Postojeci izvestaji (Za dan, Za period, Prodaja DBF) rade kao ranije (PrometFront.vb).
Imports System.Data
Imports System.Globalization
Imports System.IO
Imports System.Windows.Shapes
Imports Microsoft.Win32

Partial Public Class PrometFront

    Private Shared ReadOnly GrupeIzvestaja As (Kod As String, Naziv As String, Opis As String, Ikona As String)() = {
        ("PROMET", "Prodaja i promet", "Promet po danima, satima, kasama, kasirima i načinu plaćanja", "Fiskalizacija.png"),
        ("ARTIKLI", "Artikli", "Najprodavaniji artikli, artikli bez prodaje, robne grupe, ABC analiza i obrt zaliha", "Artikal.png"),
        ("POPUSTI", "Popusti", "Popusti po vrsti, efekat akcija i ručni rabati po kasiru", "Akcije.png"),
        ("LOJALNOST", "Lojalnost", "Kupci sa karticom: udeo u prometu, najbolji, neaktivni i novi kupci, nivoi", "Lojalnost.png"),
        ("KONTROLNI", "Kontrolni", "* računi, storna, refundacije, razlike popisa i praćenje ispravki", "Kontrolni.png")
    }

    Private Shared ReadOnly Definicije As List(Of IzvestajDefinicija) = NapraviDefinicije()

    ' puni ga NapraviDefinicije (preko Dodaj) - pravi se tamo, jer se Definicije inicijalizuje pre ovog polja
    Private Shared lista As List(Of IzvestajDefinicija)

    Private Shared Sub Dodaj(grupa As String, kod As String, naziv As String, opis As String, zbir As String(),
                         Optional grafOznaka As String = Nothing, Optional grafVrednost As String = Nothing,
                         Optional prevod As String() = Nothing, Optional grafNajvise As Integer = 40, Optional jedanDatum As Boolean = False)
        lista.Add(New IzvestajDefinicija With {.Grupa = grupa, .Kod = kod, .Naziv = naziv, .Opis = opis, .Zbir = zbir,
                  .GrafOznaka = grafOznaka, .GrafVrednost = grafVrednost, .PrevodVrednosti = prevod,
                  .GrafNajvise = grafNajvise, .SamoJedanDatum = jedanDatum})
    End Sub

    Private Shared Function NapraviDefinicije() As List(Of IzvestajDefinicija)
        lista = New List(Of IzvestajDefinicija)
        Dim l As List(Of IzvestajDefinicija) = lista

        ' ---- Prodaja i promet ----
        Dodaj("PROMET", "za_dan", "Za dan", "Pregled prometa za dan po kasama (datum Od)",
          {"*", "Fiskalizovano", "Ukupno po kasi"}, jedanDatum:=True)
        Dodaj("PROMET", "po_danima", "Po danima", "Promet, broj računa i prosečan račun za svaki dan perioda",
          {"Broj računa", "Promet", "Refundacije"}, "Datum", "Promet", {"Dan"}, 62)
        Dodaj("PROMET", "po_satima", "Po satima", "U kojim satima se najviše prodaje",
          {"Broj računa", "Promet"}, "Sat", "Promet")
        Dodaj("PROMET", "dani_nedelje", "Dani u nedelji", "Prosečan promet po danu u nedelji za izabrani period",
          {"Broj dana", "Broj računa", "Promet"}, "Dan", "Prosek po danu", {"Dan"})
        Dodaj("PROMET", "poredjenje", "Poređenje perioda", "Izabrani period u odnosu na prethodni period iste dužine i isti period prošle godine",
          Nothing, "Period", "Promet", {"Period"})
        Dodaj("PROMET", "kase_kasiri", "Kase i kasiri", "Promet, broj računa, refundacije i stornirane stavke po kasi i kasiru",
          {"Broj računa", "Promet", "Fiskalizovano", "*", "Refundacije", "Stornirane stavke"})
        Dodaj("PROMET", "placanje", "Način plaćanja", "Promet po načinu plaćanja (gotovina, kartica...) - samo računi sa upisanim plaćanjem",
          {"Iznos"}, "Način plaćanja", "Iznos", {"Način plaćanja"})
        Dodaj("PROMET", "dbf", "Prodaja DBF", "Pravi DBF fajl sa prodajom za period", Nothing)

        ' ---- Artikli ----
        Dodaj("ARTIKLI", "za_period", "Za period", "Pregled prometa za period po artiklu: ulaz, prodaja i stanje",
          {"Prodaja", "Prodaja iznos"})
        Dodaj("ARTIKLI", "top_artikli", "Najprodavaniji", "Artikli po iznosu prodaje (klik na zaglavlje kolone menja redosled)",
          {"Količina", "Iznos"}, "Naziv srpski", "Iznos", Nothing, 20)
        Dodaj("ARTIKLI", "bez_prodaje", "Bez prodaje", "Artikli sa stanjem koji se nisu prodavali u izabranom periodu",
          {"Stanje"})
        Dodaj("ARTIKLI", "grupe", "Robne grupe", "Prodaja po robnim grupama i njihov udeo u prometu",
          {"Broj artikala", "Količina", "Iznos"}, "Robna grupa", "Iznos", {"Robna grupa"}, 25)
        Dodaj("ARTIKLI", "abc", "ABC analiza", "A = artikli koji donose 80% prometa, B = sledećih 15%, C = ostalih 5%",
          {"Količina", "Iznos"})
        Dodaj("ARTIKLI", "obrt", "Obrt zaliha", "Za koliko dana se rasproda trenutno stanje pri prodaji iz izabranog perioda",
          {"Stanje", "Prodato u periodu"})

        ' ---- Popusti ----
        Dodaj("POPUSTI", "popusti_vrsta", "Po vrsti", "Koliko je popusta dato kroz akciju, lojalnost, ručni rabat, rabat na sve i vaučer",
          {"Broj stavki", "Količina", "Iznos prodaje", "Iznos popusta"}, "Vrsta popusta", "Iznos popusta", {"Vrsta popusta"})
        Dodaj("POPUSTI", "akcije_efekat", "Efekat akcija", "Prodaja artikala na akciji u izabranom periodu i u prethodnom periodu iste dužine",
          {"Količina prethodni period", "Količina u periodu", "Od toga po akciji", "Iznos prethodni period", "Iznos u periodu"},
          Nothing, Nothing, {"Akcija aktivna"})
        Dodaj("POPUSTI", "rucni_rabati", "Ručni rabati", "Ručni rabati i rabat na sve po kasiru",
          {"Broj stavki", "Iznos prodaje", "Iznos popusta"}, Nothing, Nothing, {"Vrsta popusta"})

        ' ---- Lojalnost ----
        Dodaj("LOJALNOST", "loj_udeo", "Udeo kartica", "Koliki deo računa i prometa ide preko kartice lojalnosti, po danima",
          {"Broj računa", "Računi sa karticom", "Promet", "Promet sa karticom"}, "Datum", "Udeo prometa %", Nothing, 62)
        Dodaj("LOJALNOST", "loj_top", "Najbolji kupci", "Kupci sa karticom po iznosu kupovine u izabranom periodu",
          {"Broj kupovina", "Iznos", "Tokeni"}, "Kupac", "Iznos", {"Kupac"}, 20)
        Dodaj("LOJALNOST", "loj_neaktivni", "Neaktivni kupci", "Aktivni kupci koji nisu kupovali u izabranom periodu",
          Nothing, Nothing, Nothing, {"Kupac"})
        Dodaj("LOJALNOST", "loj_nivoi", "Po nivoima", "Broj kupaca po važećem nivou i njihov promet u izabranom periodu",
          {"Broj kupaca", "Broj kupovina", "Promet"}, "Nivo", "Broj kupaca", {"Nivo"})
        Dodaj("LOJALNOST", "loj_novi", "Novi kupci", "Broj novih kupaca po danu registracije",
          {"Novi kupci", "Od toga kupovali"}, "Datum", "Novi kupci", Nothing, 62)

        ' ---- Kontrolni ----
        Dodaj("KONTROLNI", "nefiskalizovani", "*", "Računi *",
          {"Broj stavki", "Iznos"}, Nothing, Nothing, {"Vrsta računa", "Transakcija"})
        Dodaj("KONTROLNI", "storna", "Storna", "Stornirane stavke i refundacije sa kasirom i vremenom",
          {"Količina", "Iznos"}, Nothing, Nothing, {"Vrsta"})
        Dodaj("KONTROLNI", "popis", "Razlike popisa", "Artikli kod kojih se popisana količina razlikuje od stanja u sistemu",
          {"Vrednost razlike"}, Nothing, Nothing, {"Proknjiženo"})
        Dodaj("KONTROLNI", "pracenje_ispravki", "Praćenje ispravki", "Stavke računa koje su više puta poslate na server (ista šifra, kasa, redni broj i broj računa)",
          {"Iznos"})
        Dodaj("KONTROLNI", "pracenje_ispravki2", "Praćenje ispravki 2", "Naknadne izmene: kasir se vratio na raniji račun i izmenio, obrisao ili dodao stavku",
          {"Iznos pre", "Iznos", "Razlika"}, Nothing, Nothing, {"Izmena"})
        Return l
    End Function

    ' Kolone tipa "broj" koje se prikazuju bez razdvajanja hiljada (sifre i brojevi dokumenata)
    Private Shared ReadOnly KoloneBezRazdvajanja As String() = {"Kasa", "Broj", "Šifra", "Rb", "Popis"}

    Private grupa As String = "PROMET"
    Private tekuci As IzvestajDefinicija
    Private opstiPodaci As DataTable          ' podaci novog izvestaja (Nothing = prikazan je postojeci izvestaj)
    Private opstiKolone As New List(Of String) ' srpski nazivi kolona opstiPodaci (c0, c1...)
    Private opstiTipovi As New List(Of String)
    Private brojZahteva As Integer = 0          ' da stariji odgovor ne pregazi noviji (brzi klikovi)

    Private raspored As Grid
    Private grafOkvir As Border
    Private grafCanvas As Canvas
    Private txtPodnozje As TextBlock
    Private lblNaslov As TextBlock
    Private lblOpis As TextBlock
    Private chkFisk As CheckBox
    Private tasteriIzvestaja As New List(Of Button)

    Public Sub SetInterface()
        mainPanel.Children.Clear()
        grdSrednji.Children.Clear()
        sPanel.Children.Clear()
        ' ista podloga trake kao kod Artikala / Ulaza
        sPanel.Background = New SolidColorBrush(ColorConverter.ConvertFromString("#D6E5EA"))

        datumOD = Now.ToString("yyyy-MM-dd")
        datumDO = datumOD
        grupa = "PROMET"
        tekuci = Definicije.First(Function(x) x.Kod = "za_dan")
        opstiPodaci = Nothing

        NapraviRaspored()
        NapraviTraku()
        ButtonPanel()
        PrikaziZaglavlje()
        DBGridKolonePrometZaDan()
    End Sub

#Region "Interfejs"
    Private Sub NapraviRaspored()
        GrdStavke = New DataGrid With {
            .Name = "GrdStavke",
            .AutoGenerateColumns = False,
            .CanUserAddRows = False,
            .CanUserDeleteRows = False,
            .IsReadOnly = True,
            .SelectionMode = DataGridSelectionMode.Extended,
            .SelectionUnit = DataGridSelectionUnit.FullRow,
            .Margin = New Thickness(1, 1, 1, 1)
        }

        raspored = New Grid
        raspored.RowDefinitions.Add(New RowDefinition With {.Height = New GridLength(1, GridUnitType.Star)})
        raspored.RowDefinitions.Add(New RowDefinition With {.Height = GridLength.Auto})
        raspored.RowDefinitions.Add(New RowDefinition With {.Height = GridLength.Auto})

        Grid.SetRow(GrdStavke, 0)
        raspored.Children.Add(GrdStavke)

        grafCanvas = New Canvas With {.Height = 190, .ClipToBounds = True}
        AddHandler grafCanvas.SizeChanged, Sub(s, e) NacrtajGrafikon()
        grafOkvir = New Border With {
            .Background = Brushes.White,
            .CornerRadius = New CornerRadius(6),
            .Margin = New Thickness(1, 4, 1, 0),
            .Padding = New Thickness(10, 6, 10, 4),
            .Child = grafCanvas,
            .Visibility = Visibility.Collapsed
        }
        Grid.SetRow(grafOkvir, 1)
        raspored.Children.Add(grafOkvir)

        txtPodnozje = New TextBlock With {
            .Foreground = Brushes.White,
            .FontSize = 14,
            .Margin = New Thickness(8, 6, 8, 6),
            .TextWrapping = TextWrapping.Wrap
        }
        Grid.SetRow(txtPodnozje, 2)
        raspored.Children.Add(txtPodnozje)

        mainPanel.Children.Add(raspored)
    End Sub

    ' Traka (podloga kao kod Artikala): red 1 naziv i opis izvestaja, red 2 period i fiskalizovani;
    ' desno, preko oba reda, tasteri u grupama odvojenim tankom linijom: Prikazi | Excel / Stampa
    Private Sub NapraviTraku()
        Dim boja As Brush = New SolidColorBrush(ColorConverter.ConvertFromString("#FF4F6D7A"))

        ' DockPanel: opis se skracuje (...) pre tastera desno
        Dim red1 As New DockPanel With {.LastChildFill = True, .Margin = New Thickness(10, 5, 0, 0), .Height = 35}
        lblNaslov = New TextBlock With {.FontSize = 17, .FontWeight = FontWeights.SemiBold, .Foreground = boja, .VerticalAlignment = VerticalAlignment.Center}
        lblOpis = New TextBlock With {.FontSize = 12, .Foreground = Brushes.DimGray, .Margin = New Thickness(14, 2, 0, 0), .VerticalAlignment = VerticalAlignment.Center, .TextTrimming = TextTrimming.CharacterEllipsis}
        DockPanel.SetDock(lblNaslov, Dock.Left)
        red1.Children.Add(lblNaslov)
        red1.Children.Add(lblOpis)

        Dim red2 As New StackPanel With {.Orientation = Orientation.Horizontal, .Margin = New Thickness(6, 0, 0, 0), .Height = 40}

        red2.Children.Add(New TextBlock With {.Text = Recnik.DajRec("Od", Kineski), .FontSize = 13, .Foreground = boja, .VerticalAlignment = VerticalAlignment.Center, .Margin = New Thickness(4, 0, 6, 0)})
        DatDatumOd = New DatePicker With {
            .Name = "DtpDatumOd",
            .Height = 25,
            .Width = 130,
            .SelectedDate = Date.Today,
            .SelectedDateFormat = DatePickerFormat.Short,
            .VerticalAlignment = VerticalAlignment.Center
        }
        AddHandler DatDatumOd.SelectedDateChanged, AddressOf DatumOdPromenjen
        red2.Children.Add(DatDatumOd)

        red2.Children.Add(New TextBlock With {.Text = Recnik.DajRec("Do", Kineski), .FontSize = 13, .Foreground = boja, .VerticalAlignment = VerticalAlignment.Center, .Margin = New Thickness(14, 0, 6, 0)})
        DatDatumDo = New DatePicker With {
            .Name = "DtpDatumDo",
            .Height = 25,
            .Width = 130,
            .SelectedDate = Date.Today,
            .SelectedDateFormat = DatePickerFormat.Short,
            .VerticalAlignment = VerticalAlignment.Center
        }
        AddHandler DatDatumDo.SelectedDateChanged, AddressOf DatumDoPromenjen
        red2.Children.Add(DatDatumDo)

        chkFisk = New CheckBox With {
            .Content = Recnik.DajRec("Samo fiskalizovani računi", Kineski),
            .FontSize = 13,
            .Foreground = boja,
            .VerticalAlignment = VerticalAlignment.Center,
            .VerticalContentAlignment = VerticalAlignment.Center,
            .Margin = New Thickness(18, 0, 6, 0)
        }
        red2.Children.Add(chkFisk)

        ' levo naziv/opis iznad perioda; tasteri odmah iza njih (kao kod Artikala posle polja):
        ' | Prikazi (u sredini visine) | Excel gore / Stampa dole
        ' MinWidth: tasteri ostaju na istom mestu kad se menja izvestaj (opisi su razlicite duzine);
        ' MaxWidth: predugacak opis se skracuje (...)
        Dim levo As New StackPanel With {.MinWidth = 780, .MaxWidth = 900}
        levo.Children.Add(red1)
        levo.Children.Add(red2)

        Dim tasteri As New StackPanel With {
            .Orientation = Orientation.Horizontal,
            .HorizontalAlignment = HorizontalAlignment.Left
        }
        Grid.SetRowSpan(tasteri, 2)
        tasteri.Children.Add(levo)
        tasteri.Children.Add(New Border With {.Width = 20})
        tasteri.Children.Add(Linija())
        Dim prikazi = MaliTaster("cmdPrikazi", Recnik.DajRec("Prikaži izveštaj", Kineski), "Osvezi.png", AddressOf cmdPrikazi_Click)
        prikazi.Margin = New Thickness(12, 0, 12, 0)
        prikazi.VerticalAlignment = VerticalAlignment.Center
        tasteri.Children.Add(prikazi)
        tasteri.Children.Add(Linija())

        Dim izvoz As New Grid With {.Margin = New Thickness(12, 0, 0, 0)}
        Dim excel = MaliTaster("cmdExcel", Recnik.DajRec("Izvoz u Excel", Kineski), "ExcelIzvoz.png", AddressOf cmdExcel_Click)
        excel.Margin = New Thickness(0, 5, 0, 0)
        Dim stampa = MaliTaster("cmdStampa", Recnik.DajRec("Štampa izveštaja", Kineski), "STAMPA.png", AddressOf cmdStampa_Click)
        stampa.Margin = New Thickness(0, 40, 0, 0)
        izvoz.Children.Add(excel)
        izvoz.Children.Add(stampa)
        tasteri.Children.Add(izvoz)

        sPanel.Children.Add(tasteri)
    End Sub

    ' tanka uspravna linija izmedju grupa tastera (kao u traci Artikala)
    Private Function Linija() As Border
        Return New Border With {
            .Width = 1,
            .Background = New SolidColorBrush(ColorConverter.ConvertFromString("#FF9FB6C0")),
            .Margin = New Thickness(0, 8, 0, 8)
        }
    End Function

    Private Function MaliTaster(ime As String, opis As String, ikona As String, klik As RoutedEventHandler) As Button
        Dim t As Button = (New Taster()).DajTasterManji(ime, "", opis, "pack://application:,,,/icons/" & ikona, klik, 0, 0)
        t.HorizontalAlignment = HorizontalAlignment.Left
        t.VerticalAlignment = VerticalAlignment.Top
        Return t
    End Function

    ' Desni deo: grupe gore, ispod linije izvestaji izabrane grupe (sa klizacem ako ne stanu)
    Private Sub ButtonPanel()
        modulGrid.Children.Clear()
        tasteriIzvestaja.Clear()

        modulGrid.Children.Add(New Label With {
            .Content = Recnik.DajRec("Promet", Kineski),
            .FontSize = 20,
            .Foreground = Brushes.White,
            .Margin = New Thickness(15, 140, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top
        })

        ' Stablo u levom meniju: Promet > grupa (sa strelicom) > izvestaji izabrane grupe.
        For Each g In GrupeIzvestaja
            Dim otvorena As Boolean = (g.Kod = grupa)
            Dim t = NapraviTaster("cmdGrupa" & g.Kod, g.Naziv, g.Opis, g.Ikona, AddressOf cmdGrupa_Click, 0)
            t.Tag = g.Kod
            If otvorena Then
                t.Foreground = Brushes.White
                t.FontWeight = FontWeights.SemiBold
            End If
            Taster.DodajStrelicu(t, otvorena)
            modulGrid.Children.Add(t)
            If otvorena Then modulGrid.Children.Add(NapraviPanelIzvestaja())
        Next

        ' slanje prometa (radnje MainWindow-a, ranije posebni tasteri glavnog menija)
        If SlanjeNaMail IsNot Nothing OrElse SlanjeKnjigovodji IsNot Nothing Then
            modulGrid.Children.Add(New Border With {.Height = 1, .Background = New SolidColorBrush(Color.FromArgb(70, 255, 255, 255))})
            If SlanjeNaMail IsNot Nothing Then
                modulGrid.Children.Add(NapraviTaster("cmdMailPromet", "Mail promet", "Slanje prometa na mail", "ok.png", SlanjeNaMail, 0))
            End If
            If SlanjeKnjigovodji IsNot Nothing Then
                modulGrid.Children.Add(NapraviTaster("cmdMailKnjigo", "Mail knjigo.", "Slanje prometa na knjigovodstvo", "ok.png", SlanjeKnjigovodji, 0))
            End If
        End If
        OznaciTasterIzvestaja()
    End Sub

    ' Slanje prometa na mail / knjigovodstvu - postavlja MainWindow (podmeni Prometa)
    Public Property SlanjeNaMail As RoutedEventHandler
    Public Property SlanjeKnjigovodji As RoutedEventHandler

    ' Izvestaji izabrane grupe: grana stabla ispod grupe (tanka linija levo, uvuceno)
    Private Function NapraviPanelIzvestaja() As Border
        Dim lista As New StackPanel
        For Each d In Definicije.Where(Function(x) x.Grupa = grupa)
            Dim t = NapraviTaster("cmdIzv_" & d.Kod, d.Naziv, d.Opis, "ok.png", AddressOf cmdIzvestaj_Click, 0)
            t.Tag = d.Kod
            t.MinHeight = 28
            t.Margin = New Thickness(0, 0, 0, 1)
            lista.Children.Add(t)
            tasteriIzvestaja.Add(t)
        Next
        Return New Border With {
            .Child = lista,
            .BorderBrush = New SolidColorBrush(Color.FromArgb(89, 255, 255, 255)),
            .BorderThickness = New Thickness(1, 0, 0, 0),
            .Padding = New Thickness(6, 0, 0, 0)
        }
    End Function

    Private Function NapraviTaster(ime As String, naziv As String, opis As String, ikona As String, klik As RoutedEventHandler, y As Double) As Button
        Dim t = (New Taster()).DajTasterVeci(ime, Recnik.DajRec(naziv, Kineski), Recnik.DajRec(opis, Kineski), "pack://application:,,,/icons/" & ikona, klik, y)
        ' duzi nazivi prelaze u drugi red umesto da se odseku
        Dim sp = TryCast(t.Content, StackPanel)
        If sp IsNot Nothing Then
            For Each tb In sp.Children.OfType(Of TextBlock)()
                tb.TextWrapping = TextWrapping.Wrap
                tb.LineHeight = 17
                tb.LineStackingStrategy = LineStackingStrategy.BlockLineHeight
            Next
        End If
        Return t
    End Function

    ' Otvoreni izvestaj = bela crtica levo i svetlija podloga (BorderBrush = White, vidi PodmeniTasterStil)
    Private Sub OznaciTasterIzvestaja()
        For Each t In tasteriIzvestaja
            If tekuci IsNot Nothing AndAlso CStr(t.Tag) = tekuci.Kod Then
                t.BorderBrush = Brushes.White
                t.Foreground = Brushes.White
            Else
                t.ClearValue(Button.BorderBrushProperty)
                t.ClearValue(Button.ForegroundProperty)
            End If
        Next
    End Sub

    Private Shared Function NazivGrupe(kod As String) As String
        For Each g In GrupeIzvestaja
            If g.Kod = kod Then Return g.Naziv
        Next
        Return ""
    End Function

    Private Sub PrikaziZaglavlje()
        If tekuci Is Nothing Then Return
        lblNaslov.Text = Recnik.DajRec(NazivGrupe(tekuci.Grupa), Kineski) & "  –  " & Recnik.DajRec(tekuci.Naziv, Kineski)
        lblOpis.Text = Recnik.DajRec(tekuci.Opis, Kineski)
        DatDatumDo.IsEnabled = Not tekuci.SamoJedanDatum
        ' postojeci izvestaji i pracenje ispravki ne razlikuju fiskalizovane racune
        chkFisk.IsEnabled = Not JePostojeciIzvestaj(tekuci.Kod) AndAlso Not tekuci.Kod.StartsWith("pracenje_ispravki")
    End Sub

    Private Shared Function JePostojeciIzvestaj(kod As String) As Boolean
        Return kod = "za_dan" OrElse kod = "za_period" OrElse kod = "dbf"
    End Function
#End Region

#Region "Tasteri"
    Private Async Sub cmdGrupa_Click(sender As Object, e As RoutedEventArgs)
        Dim kod As String = CStr(CType(sender, Button).Tag)
        If kod = grupa Then Return
        grupa = kod
        tekuci = Definicije.First(Function(x) x.Grupa = grupa)
        ButtonPanel()
        Await Prikazi()
    End Sub

    Private Async Sub cmdIzvestaj_Click(sender As Object, e As RoutedEventArgs)
        Dim kod As String = CStr(CType(sender, Button).Tag)
        tekuci = Definicije.First(Function(x) x.Kod = kod)
        OznaciTasterIzvestaja()
        Await Prikazi()
    End Sub

    Private Async Sub cmdPrikazi_Click(sender As Object, e As RoutedEventArgs)
        Await Prikazi()
    End Sub

    Private Async Sub cmdExcel_Click(sender As Object, e As RoutedEventArgs)
        Await IzvozUExcelAsync()
    End Sub

    Private Sub cmdStampa_Click(sender As Object, e As RoutedEventArgs)
        Stampaj()
    End Sub
#End Region

#Region "Prikaz"
    Private Function IzabraniOd() As Date
        Return If(DatDatumOd.SelectedDate, Date.Today).Date
    End Function

    Private Function IzabraniDo() As Date
        Dim d As Date = If(DatDatumDo.SelectedDate, Date.Today).Date
        Return If(d < IzabraniOd(), IzabraniOd(), d)
    End Function

    Private Async Function Prikazi() As Task
        If tekuci Is Nothing Then Return
        PrikaziZaglavlje()
        prozor.Cursor = Cursors.Wait
        Try
            Select Case tekuci.Kod
                Case "za_dan"
                    Await PrometZaDanAsync(IzabraniOd())
                Case "za_period"
                    Await PrometZaPeriodAsync()
                Case "dbf"
                    Await ProdajaDBFAsync()
                Case Else
                    Await OpstiIzvestajAsync()
            End Select
        Finally
            prozor.Cursor = Cursors.Arrow
        End Try
        OsveziPodnozje()
        NacrtajGrafikon()
    End Function

    ' Postojeci izvestaj je na ekranu - bez grafikona
    Private Sub PrikazanPostojeci()
        opstiPodaci = Nothing
        If grafOkvir IsNot Nothing Then grafOkvir.Visibility = Visibility.Collapsed
    End Sub

    Private Async Function OpstiIzvestajAsync() As Task
        Dim def As IzvestajDefinicija = tekuci
        Dim moj As Integer = Threading.Interlocked.Increment(brojZahteva)
        Dim p As IzvestajPodaci = Await DajIzvestaj(pProdavnica, def.Kod, IzabraniOd(), IzabraniDo(), chkFisk.IsChecked = True)
        If moj <> brojZahteva OrElse def IsNot tekuci Then Return

        If Not String.IsNullOrEmpty(p.Poruka) Then
            MessageBox.Show(Recnik.DajRec("Izveštaj nije moguće prikazati.", Kineski) & vbCrLf & p.Poruka,
                            Recnik.DajRec("Greška", Kineski), MessageBoxButton.OK, MessageBoxImage.Error)
        End If

        opstiKolone = If(p.Kolone, New List(Of String))
        opstiTipovi = If(p.Tipovi, New List(Of String))
        opstiPodaci = NapraviTabelu(p, def)
        PostaviKolone()
        GrdStavke.ItemsSource = opstiPodaci.DefaultView
        If Not String.IsNullOrEmpty(TrenutnaPretraga) Then FiltrirajIzvestaj(TrenutnaPretraga)
    End Function

    Private Function TipKolone(i As Integer) As String
        If i < opstiTipovi.Count AndAlso Not String.IsNullOrEmpty(opstiTipovi(i)) Then Return opstiTipovi(i)
        Return "tekst"
    End Function

    Private Function NapraviTabelu(p As IzvestajPodaci, def As IzvestajDefinicija) As DataTable
        Dim t As New DataTable
        For i As Integer = 0 To opstiKolone.Count - 1
            Dim tip As Type
            Select Case TipKolone(i)
                Case "broj" : tip = GetType(Long)
                Case "iznos", "procenat" : tip = GetType(Decimal)
                Case "datum" : tip = GetType(Date)
                Case "logicki" : tip = GetType(Boolean)
                Case Else : tip = GetType(String)
            End Select
            t.Columns.Add("c" & i, tip)
        Next

        Dim prevod As New HashSet(Of Integer)
        If def.PrevodVrednosti IsNot Nothing Then
            For Each k In def.PrevodVrednosti
                Dim idx As Integer = opstiKolone.IndexOf(k)
                If idx >= 0 Then prevod.Add(idx)
            Next
        End If

        If p.Redovi IsNot Nothing Then
            For Each red In p.Redovi
                Dim dr As DataRow = t.NewRow()
                For i As Integer = 0 To opstiKolone.Count - 1
                    Dim v As Object = If(red IsNot Nothing AndAlso i < red.Length, red(i), Nothing)
                    dr(i) = Pretvori(v, TipKolone(i), prevod.Contains(i))
                Next
                t.Rows.Add(dr)
            Next
        End If
        Return t
    End Function

    Private Shared Function Pretvori(v As Object, tip As String, prevedi As Boolean) As Object
        If v Is Nothing Then Return DBNull.Value
        Try
            Select Case tip
                Case "broj" : Return Convert.ToInt64(v, CultureInfo.InvariantCulture)
                Case "iznos", "procenat" : Return Convert.ToDecimal(v, CultureInfo.InvariantCulture)
                Case "logicki" : Return Convert.ToBoolean(v, CultureInfo.InvariantCulture)
                Case "datum"
                    If TypeOf v Is Date Then Return CDate(v)
                    Return Date.Parse(Convert.ToString(v, CultureInfo.InvariantCulture), CultureInfo.InvariantCulture)
                Case Else
                    Dim s As String = Convert.ToString(v, CultureInfo.InvariantCulture)
                    Return If(prevedi, Recnik.DajRec(s, Kineski), s)
            End Select
        Catch
            Return DBNull.Value
        End Try
    End Function

    Private Sub PostaviKolone()
        GrdStavke.Columns.Clear()
        GrdStavke.Visibility = Visibility.Visible
        GrdStavke.AutoGenerateColumns = False
        GrdStavke.RowHeight = 20

        Dim desno As New Style(GetType(TextBlock))
        desno.Setters.Add(New Setter(TextBlock.TextAlignmentProperty, TextAlignment.Right))

        For i As Integer = 0 To opstiKolone.Count - 1
            Dim naziv As String = opstiKolone(i)
            Dim tip As String = TipKolone(i)
            Dim b As New Binding("c" & i)

            ' da/ne kolona (npr. Brisanje) - checkbox, samo za pregled
            If tip = "logicki" Then
                GrdStavke.Columns.Add(New DataGridCheckBoxColumn With {
                    .Header = Recnik.DajRec(naziv, Kineski),
                    .Binding = b,
                    .SortMemberPath = "c" & i,
                    .MinWidth = 60,
                    .Width = DataGridLength.Auto
                })
                Continue For
            End If

            Select Case tip
                Case "broj"
                    If Not KoloneBezRazdvajanja.Contains(naziv) Then b.StringFormat = "N0"
                Case "iznos", "procenat"
                    b.StringFormat = "N2"
                Case "datum"
                    b.StringFormat = "dd.MM.yyyy"
            End Select

            Dim col As New DataGridTextColumn With {
                .Header = Recnik.DajRec(naziv, Kineski),
                .Binding = b,
                .SortMemberPath = "c" & i,
                .MinWidth = 60,
                .Width = DataGridLength.Auto
            }
            If tip = "tekst" Then
                col.MaxWidth = 320
            ElseIf tip <> "datum" Then
                col.ElementStyle = desno
            End If
            GrdStavke.Columns.Add(col)
        Next
    End Sub
#End Region

#Region "Pretraga (txtTrazi)"
    Private TrenutnaPretraga As String = ""

    ' Da li je na ekranu novi izvestaj (pretraga, podnozje i grafikon rade nad njim)
    Public ReadOnly Property JeOpstiIzvestaj As Boolean
        Get
            Return opstiPodaci IsNot Nothing AndAlso GrdStavke IsNot Nothing AndAlso GrdStavke.ItemsSource Is opstiPodaci.DefaultView
        End Get
    End Property

    Public ReadOnly Property TekuciIzvestaj As String
        Get
            Return If(tekuci Is Nothing, "", tekuci.Kod)
        End Get
    End Property

    ' Pretraga po svim tekstualnim kolonama i siframa (deo teksta, bez obzira na velika/mala slova)
    Public Sub FiltrirajIzvestaj(tekst As String)
        TrenutnaPretraga = If(tekst, "").Trim()
        If opstiPodaci Is Nothing Then Return
        If TrenutnaPretraga = "" Then
            opstiPodaci.DefaultView.RowFilter = ""
        Else
            ' RowFilter LIKE: apostrof se udvaja, a [ ] * % se stavljaju u zagrade
            Dim sb As New System.Text.StringBuilder
            For Each ch As Char In TrenutnaPretraga
                Select Case ch
                    Case "'"c : sb.Append("''")
                    Case "["c, "]"c, "*"c, "%"c : sb.Append("["c).Append(ch).Append("]"c)
                    Case Else : sb.Append(ch)
                End Select
            Next
            Dim e As String = sb.ToString()
            Dim uslovi As New List(Of String)
            For Each c As DataColumn In opstiPodaci.Columns
                If c.DataType Is GetType(String) OrElse c.DataType Is GetType(Long) Then
                    uslovi.Add("Convert(" & c.ColumnName & ", 'System.String') LIKE '%" & e & "%'")
                End If
            Next
            Try
                opstiPodaci.DefaultView.RowFilter = If(uslovi.Count = 0, "", String.Join(" OR ", uslovi))
            Catch
                opstiPodaci.DefaultView.RowFilter = ""
            End Try
        End If
        OsveziPodnozje()
        NacrtajGrafikon()
    End Sub
#End Region

#Region "Tabela sa ekrana (podnozje, Excel, stampa)"
    Private Class EkranTabela
        Public Naslovi As New List(Of String)
        Public Tipovi As New List(Of String)
        Public Formati As New List(Of String)
        Public Redovi As New List(Of Object())
    End Class

    ' Kolone i redovi tacno kako su na ekranu (redosled kolona, sortiranje, pretraga)
    Private Function TabelaSaEkrana() As EkranTabela
        Dim t As New EkranTabela
        If GrdStavke Is Nothing Then Return t
        Dim putanje As New List(Of String)
        For Each col In GrdStavke.Columns.OrderBy(Function(c) c.DisplayIndex)
            Dim bc = TryCast(col, DataGridBoundColumn)
            If bc Is Nothing Then Continue For
            Dim b = TryCast(bc.Binding, Binding)
            If b Is Nothing OrElse b.Path Is Nothing Then Continue For
            t.Naslovi.Add(Convert.ToString(col.Header))
            putanje.Add(b.Path.Path)
            t.Formati.Add(b.StringFormat)
        Next

        For Each item In GrdStavke.Items
            If item Is Nothing OrElse item Is CollectionView.NewItemPlaceholder Then Continue For
            Dim red(putanje.Count - 1) As Object
            For i As Integer = 0 To putanje.Count - 1
                red(i) = Vrednost(item, putanje(i))
            Next
            t.Redovi.Add(red)
        Next

        For i As Integer = 0 To putanje.Count - 1
            Dim tip As String = "tekst"
            For Each r In t.Redovi
                Dim v = r(i)
                If v Is Nothing Then Continue For
                If TypeOf v Is Date Then
                    tip = "datum"
                ElseIf TypeOf v Is Integer OrElse TypeOf v Is Long OrElse TypeOf v Is Short OrElse TypeOf v Is Byte Then
                    tip = "broj"
                ElseIf TypeOf v Is Decimal OrElse TypeOf v Is Double OrElse TypeOf v Is Single Then
                    tip = If(t.Naslovi(i).TrimEnd().EndsWith("%"), "procenat", "iznos")
                End If
                Exit For
            Next
            t.Tipovi.Add(tip)
        Next
        Return t
    End Function

    Private Shared Function Vrednost(item As Object, putanja As String) As Object
        Try
            Dim drv = TryCast(item, DataRowView)
            Dim v As Object
            If drv IsNot Nothing Then
                v = drv.Row(putanja)
            Else
                Dim pi = item.GetType().GetProperty(putanja)
                v = If(pi Is Nothing, Nothing, pi.GetValue(item))
            End If
            If v Is DBNull.Value Then Return Nothing
            If TypeOf v Is Boolean Then Return If(CBool(v), "T", "F") ' Excel i stampa nemaju checkbox
            Return v
        Catch
            Return Nothing
        End Try
    End Function

    Private Function Kultura() As CultureInfo
        Try
            Return GrdStavke.Language.GetSpecificCulture()
        Catch
            Return CultureInfo.InvariantCulture
        End Try
    End Function

    Private Function Formatiraj(v As Object, format As String) As String
        If v Is Nothing Then Return ""
        If Not String.IsNullOrEmpty(format) Then
            Try
                Return String.Format(Kultura(), "{0:" & format & "}", v)
            Catch
            End Try
        End If
        If TypeOf v Is Date Then Return CDate(v).ToString("dd.MM.yyyy")
        Return Convert.ToString(v, Kultura())
    End Function

    ' Podnozje: broj redova i zbirovi kolona iz definicije izvestaja (za redove koji se vide)
    Public Sub OsveziPodnozje()
        If txtPodnozje Is Nothing OrElse tekuci Is Nothing Then Return
        Dim t = TabelaSaEkrana()
        Dim delovi As New List(Of String) From {Recnik.DajRec("Redova", Kineski) & ": " & t.Redovi.Count.ToString("N0", Kultura())}
        If tekuci.Zbir IsNot Nothing AndAlso t.Redovi.Count > 0 Then
            For Each z In tekuci.Zbir
                Dim naslov As String = Recnik.DajRec(z, Kineski)
                Dim idx As Integer = t.Naslovi.IndexOf(naslov)
                If idx < 0 Then Continue For
                Dim zbir As Decimal = 0
                For Each r In t.Redovi
                    If r(idx) IsNot Nothing AndAlso IsNumeric(r(idx)) Then zbir += Convert.ToDecimal(r(idx))
                Next
                Dim f As String = If(t.Tipovi(idx) = "broj", "N0", "N2")
                delovi.Add(naslov & ": " & zbir.ToString(f, Kultura()))
            Next
        End If
        txtPodnozje.Text = String.Join("      ", delovi)
    End Sub

    Private Function NaslovIzvestaja() As String
        If tekuci Is Nothing Then Return Recnik.DajRec("Promet", Kineski)
        Return Recnik.DajRec(NazivGrupe(tekuci.Grupa), Kineski) & " - " & Recnik.DajRec(tekuci.Naziv, Kineski)
    End Function

    Private Function Podnaslov() As String
        Dim s As String
        If tekuci IsNot Nothing AndAlso tekuci.SamoJedanDatum Then
            s = Recnik.DajRec("Datum", Kineski) & ": " & IzabraniOd().ToString("dd.MM.yyyy")
        Else
            s = Recnik.DajRec("Period", Kineski) & ": " & IzabraniOd().ToString("dd.MM.yyyy") & " - " & IzabraniDo().ToString("dd.MM.yyyy")
        End If
        If chkFisk IsNot Nothing AndAlso chkFisk.IsEnabled AndAlso chkFisk.IsChecked = True Then
            s &= "  (" & Recnik.DajRec("samo fiskalizovani računi", Kineski) & ")"
        End If
        If Not String.IsNullOrEmpty(TrenutnaPretraga) AndAlso JeOpstiIzvestaj Then
            s &= "  " & Recnik.DajRec("Pretraga", Kineski) & ": " & TrenutnaPretraga
        End If
        Return s
    End Function
#End Region

#Region "Excel i stampa"
    Private Async Function IzvozUExcelAsync() As Task
        Dim t = TabelaSaEkrana()
        If t.Naslovi.Count = 0 OrElse t.Redovi.Count = 0 Then
            MessageBox.Show(Recnik.DajRec("Nema podataka za izvoz.", Kineski), Recnik.DajRec("Informacija", Kineski), MessageBoxButton.OK, MessageBoxImage.Information)
            Return
        End If

        Dim ime As String = NaslovIzvestaja() & " " & IzabraniOd().ToString("dd.MM.yyyy")
        If tekuci IsNot Nothing AndAlso Not tekuci.SamoJedanDatum Then ime &= " - " & IzabraniDo().ToString("dd.MM.yyyy")
        For Each c In IO.Path.GetInvalidFileNameChars()
            ime = ime.Replace(c, "_"c)
        Next
        Dim dlg As New SaveFileDialog With {.Filter = "Excel (*.xlsx)|*.xlsx", .FileName = ime & ".xlsx", .AddExtension = True}
        If dlg.ShowDialog(prozor) <> True Then Return

        Dim zahtev As New IzvestajExcelZahtev With {
            .Naslov = NaslovIzvestaja(),
            .Podnaslov = Podnaslov(),
            .Kolone = t.Naslovi,
            .Tipovi = t.Tipovi
        }
        For Each r In t.Redovi
            Dim red(r.Length - 1) As Object
            For i As Integer = 0 To r.Length - 1
                Dim v = r(i)
                If v Is Nothing Then
                    red(i) = Nothing
                ElseIf TypeOf v Is Date Then
                    red(i) = CDate(v).ToString("yyyy-MM-dd")
                ElseIf t.Tipovi(i) = "tekst" Then
                    red(i) = Convert.ToString(v, CultureInfo.InvariantCulture)
                Else
                    red(i) = v
                End If
            Next
            zahtev.Redovi.Add(red)
        Next

        prozor.Cursor = Cursors.Wait
        Dim fajl As Byte()
        Try
            fajl = Await DajIzvestajExcel(zahtev)
        Finally
            prozor.Cursor = Cursors.Arrow
        End Try
        If fajl Is Nothing Then
            MessageBox.Show(Recnik.DajRec("Excel fajl nije napravljen. Proverite vezu sa serverom.", Kineski), Recnik.DajRec("Greška", Kineski), MessageBoxButton.OK, MessageBoxImage.Error)
            Return
        End If

        Try
            File.WriteAllBytes(dlg.FileName, fajl)
        Catch ex As Exception
            MessageBox.Show(Recnik.DajRec("Fajl nije moguće sačuvati (možda je otvoren u Excel-u).", Kineski) & vbCrLf & ex.Message,
                            Recnik.DajRec("Greška", Kineski), MessageBoxButton.OK, MessageBoxImage.Error)
            Return
        End Try

        If MessageBox.Show(Recnik.DajRec("Excel fajl je sačuvan. Da li želite da ga otvorite?", Kineski), Recnik.DajRec("Informacija", Kineski),
                           MessageBoxButton.YesNo, MessageBoxImage.Question) = MessageBoxResult.Yes Then
            Try
                Process.Start(dlg.FileName)
            Catch
            End Try
        End If
    End Function

    Private Sub Stampaj()
        Dim t = TabelaSaEkrana()
        If t.Naslovi.Count = 0 OrElse t.Redovi.Count = 0 Then
            MessageBox.Show(Recnik.DajRec("Nema podataka za štampu.", Kineski), Recnik.DajRec("Informacija", Kineski), MessageBoxButton.OK, MessageBoxImage.Information)
            Return
        End If
        If t.Redovi.Count > 1000 AndAlso MessageBox.Show(Recnik.DajRec("Izveštaj ima mnogo redova. Da li ste sigurni da želite da ga štampate?", Kineski) &
                                                          " (" & t.Redovi.Count.ToString("N0", Kultura()) & ")",
                                                          Recnik.DajRec("Štampa izveštaja", Kineski), MessageBoxButton.YesNo, MessageBoxImage.Question) <> MessageBoxResult.Yes Then
            Return
        End If

        Dim pd As New PrintDialog
        If pd.ShowDialog() <> True Then Return

        prozor.Cursor = Cursors.Wait
        Try
            Dim doc As New FlowDocument With {
                .PageWidth = pd.PrintableAreaWidth,
                .PageHeight = pd.PrintableAreaHeight,
                .PagePadding = New Thickness(40),
                .ColumnWidth = Double.PositiveInfinity,
                .FontFamily = New FontFamily("Verdana"),
                .FontSize = 9
            }
            doc.Blocks.Add(New Paragraph(New Run(NaslovIzvestaja())) With {.FontSize = 14, .FontWeight = FontWeights.Bold, .Margin = New Thickness(0, 0, 0, 2)})
            doc.Blocks.Add(New Paragraph(New Run(Podnaslov())) With {.FontSize = 10, .Margin = New Thickness(0, 0, 0, 10)})

            Dim tabela As New Table With {.CellSpacing = 0, .BorderBrush = Brushes.Gray, .BorderThickness = New Thickness(0.5)}
            For i As Integer = 0 To t.Naslovi.Count - 1
                tabela.Columns.Add(New TableColumn)
            Next
            Dim grupaRedova As New TableRowGroup

            Dim zaglavlje As New TableRow With {.Background = New SolidColorBrush(ColorConverter.ConvertFromString("#D6E5EA")), .FontWeight = FontWeights.Bold}
            For i As Integer = 0 To t.Naslovi.Count - 1
                zaglavlje.Cells.Add(Celija(t.Naslovi(i), t.Tipovi(i) <> "tekst" AndAlso t.Tipovi(i) <> "datum"))
            Next
            grupaRedova.Rows.Add(zaglavlje)

            For Each r In t.Redovi
                Dim tr As New TableRow
                For i As Integer = 0 To t.Naslovi.Count - 1
                    tr.Cells.Add(Celija(Formatiraj(r(i), t.Formati(i)), t.Tipovi(i) <> "tekst" AndAlso t.Tipovi(i) <> "datum"))
                Next
                grupaRedova.Rows.Add(tr)
            Next
            tabela.RowGroups.Add(grupaRedova)
            doc.Blocks.Add(tabela)

            doc.Blocks.Add(New Paragraph(New Run(txtPodnozje.Text)) With {.FontSize = 10, .FontWeight = FontWeights.SemiBold, .Margin = New Thickness(0, 10, 0, 0)})

            pd.PrintDocument(CType(doc, IDocumentPaginatorSource).DocumentPaginator, NaslovIzvestaja())
        Catch ex As Exception
            MessageBox.Show(Recnik.DajRec("Štampa nije uspela.", Kineski) & vbCrLf & ex.Message, Recnik.DajRec("Greška", Kineski), MessageBoxButton.OK, MessageBoxImage.Error)
        Finally
            prozor.Cursor = Cursors.Arrow
        End Try
    End Sub

    Private Shared Function Celija(tekst As String, desno As Boolean) As TableCell
        Return New TableCell(New Paragraph(New Run(tekst)) With {.TextAlignment = If(desno, TextAlignment.Right, TextAlignment.Left), .Margin = New Thickness(0)}) With {
            .Padding = New Thickness(3, 1, 3, 1),
            .BorderBrush = Brushes.LightGray,
            .BorderThickness = New Thickness(0, 0, 0.5, 0.5)
        }
    End Function
#End Region

#Region "Grafikon"
    ' Jednostavan stubicasti grafikon ispod tabele: oznaka i vrednost iz kolona definicije, redosled kao u tabeli
    Private Sub NacrtajGrafikon()
        If grafCanvas Is Nothing Then Return
        grafCanvas.Children.Clear()

        If tekuci Is Nothing OrElse opstiPodaci Is Nothing OrElse Not JeOpstiIzvestaj OrElse String.IsNullOrEmpty(tekuci.GrafVrednost) Then
            grafOkvir.Visibility = Visibility.Collapsed
            Return
        End If
        Dim io As Integer = opstiKolone.IndexOf(tekuci.GrafOznaka)
        Dim iv As Integer = opstiKolone.IndexOf(tekuci.GrafVrednost)
        If io < 0 OrElse iv < 0 OrElse opstiPodaci.DefaultView.Count = 0 Then
            grafOkvir.Visibility = Visibility.Collapsed
            Return
        End If
        grafOkvir.Visibility = Visibility.Visible

        Dim tacke As New List(Of (Oznaka As String, Vrednost As Decimal))
        For Each drv As DataRowView In opstiPodaci.DefaultView
            If tacke.Count >= tekuci.GrafNajvise Then Exit For
            Dim o As Object = drv.Row(io)
            Dim v As Object = drv.Row(iv)
            Dim oznaka As String = If(o Is DBNull.Value, "", If(TypeOf o Is Date, CDate(o).ToString("dd.MM."), Convert.ToString(o, Kultura())))
            tacke.Add((oznaka, If(v Is DBNull.Value, 0D, Convert.ToDecimal(v))))
        Next

        Dim w As Double = grafCanvas.ActualWidth
        Dim h As Double = grafCanvas.Height
        If w < 60 OrElse tacke.Count = 0 Then Return ' crta se ponovo kad dobije sirinu (SizeChanged)

        Dim boja As Brush = New SolidColorBrush(ColorConverter.ConvertFromString("#FF4F6D7A"))
        Dim procenat As Boolean = TipKolone(iv) = "procenat"

        Dim naslov As New TextBlock With {.Text = Recnik.DajRec(tekuci.GrafVrednost, Kineski), .FontSize = 11, .Foreground = Brushes.Gray}
        Canvas.SetLeft(naslov, 0)
        Canvas.SetTop(naslov, 0)
        grafCanvas.Children.Add(naslov)

        Const vrh As Double = 34
        Const dno As Double = 32
        Dim maks As Decimal = tacke.Max(Function(x) Math.Abs(x.Vrednost))
        If maks = 0 Then maks = 1
        Dim n As Integer = tacke.Count
        Dim slot As Double = w / n
        Dim sirina As Double = Math.Max(2, Math.Min(56, slot * 0.7))
        ' kad je mnogo stubica, oznaka ispod samo na svakom k-tom
        Dim korak As Integer = Math.Max(1, CInt(Math.Ceiling(n / Math.Max(1, w / 48))))
        Dim visinaPolja As Double = h - vrh - dno

        For i As Integer = 0 To n - 1
            Dim v As Decimal = Math.Max(0D, tacke(i).Vrednost)
            Dim visina As Double = CDbl(v / maks) * visinaPolja
            Dim x As Double = i * slot
            Dim tekstVrednosti As String = If(procenat, tacke(i).Vrednost.ToString("N2", Kultura()) & " %", tacke(i).Vrednost.ToString("N2", Kultura()))

            Dim stub As New Rectangle With {
                .Width = sirina,
                .Height = Math.Max(1, visina),
                .Fill = boja,
                .RadiusX = 2,
                .RadiusY = 2,
                .ToolTip = tacke(i).Oznaka & ": " & tekstVrednosti
            }
            Canvas.SetLeft(stub, x + (slot - sirina) / 2)
            Canvas.SetTop(stub, vrh + visinaPolja - Math.Max(1, visina))
            grafCanvas.Children.Add(stub)

            If slot >= 44 Then
                Dim tv As New TextBlock With {.Text = Kratko(tacke(i).Vrednost, procenat), .FontSize = 10, .Foreground = Brushes.DimGray, .Width = slot, .TextAlignment = TextAlignment.Center}
                Canvas.SetLeft(tv, x)
                Canvas.SetTop(tv, vrh + visinaPolja - Math.Max(1, visina) - 14)
                grafCanvas.Children.Add(tv)
            End If

            If i Mod korak = 0 Then
                Dim sirinaOznake As Double = slot * korak
                Dim tl As New TextBlock With {
                    .Text = tacke(i).Oznaka,
                    .FontSize = 10,
                    .Foreground = Brushes.DimGray,
                    .Width = sirinaOznake,
                    .Height = dno - 4,
                    .TextAlignment = TextAlignment.Center,
                    .TextWrapping = TextWrapping.Wrap,
                    .TextTrimming = TextTrimming.CharacterEllipsis,
                    .ToolTip = tacke(i).Oznaka
                }
                Canvas.SetLeft(tl, x + slot / 2 - sirinaOznake / 2)
                Canvas.SetTop(tl, vrh + visinaPolja + 3)
                grafCanvas.Children.Add(tl)
            End If
        Next

        Dim osnova As New Line With {.X1 = 0, .X2 = w, .Y1 = vrh + visinaPolja + 0.5, .Y2 = vrh + visinaPolja + 0.5, .Stroke = Brushes.LightGray, .StrokeThickness = 1}
        grafCanvas.Children.Add(osnova)
    End Sub

    Private Function Kratko(v As Decimal, procenat As Boolean) As String
        If procenat Then Return v.ToString("0.#", Kultura()) & "%"
        Dim a As Decimal = Math.Abs(v)
        If a >= 1000000D Then Return (v / 1000000D).ToString("0.#", Kultura()) & "M"
        If a >= 10000D Then Return (v / 1000D).ToString("0", Kultura()) & "k"
        Return v.ToString("N0", Kultura())
    End Function
#End Region

End Class
