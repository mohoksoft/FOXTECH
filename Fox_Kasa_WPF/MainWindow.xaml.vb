Imports System.Data
Imports System.Data.SqlClient
Imports System.Globalization
Imports System.IO
Imports System.IO.Ports
Imports System.Net.Http.Headers
Imports System.Printing
Imports System.Reflection
Imports System.Threading
Imports System.Windows.Controls.Primitives
Imports System.Windows.Markup
Imports System.Windows.Threading
Imports System.Windows.Xps
Imports PdfSharp.Drawing

Class MainWindow
    Dim _wsClient As New WebSocketAPI2()
    Dim dPort As New SerialPort With {
        .PortName = "COM1",
        .BaudRate = 9600,
        .DataBits = 8,
        .StopBits = StopBits.One,
        .Parity = Parity.None
    }

    Dim RacuniZaBekap As New List(Of FiskalniRacun)
    Dim StavkeZaBekap As New List(Of FiskalniRacunStavka)
    Dim RacuniZaBekapIndeks As Integer = 0
    Dim VrstePlacanjaZaFR As New List(Of VrstePlacanjaFR)
    Dim PFRBrojevi As New List(Of Suf)
    Dim VrstePlacanjaZaFRIndeks As Integer = 0

    Private WithEvents _wsManager As WebSocketManager

    Private appMutex As Mutex

    Dim artBC_Sifra As New Artikal

    Private ApiBaseUrl As String = KonekcijaAPI
    Private Const AppName As String = "Fox_Kasa_WPF"
    Private _updateService As UpdateService = New UpdateService(ApiBaseUrl, AppName)

    Sub New()
        InitializeComponent()
    End Sub

#Region "FRM"
    Private Async Sub Window_Loaded(sender As Object, e As RoutedEventArgs)
        If IsAlreadyRunning() Then
            MessageBox.Show(Recnik.DajRec("Aplikacija je vec pokrenuta.", Kineski), "FOXTECH Kasa", MessageBoxButton.OK, MessageBoxImage.Exclamation)
            End
        End If

        Await CheckForUpdatesAsync()

        'Dim lFont As Font
        Dim version As Version = Assembly.GetExecutingAssembly().GetName().Version
        Title = "FISKALNI RAČUN   V" & version.ToString

        httpClient.DefaultRequestHeaders.Accept.Clear()
        httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))

        Displej.DisplayPort = dPort
        Displej.OpenPort(DisplayPort)
        Displej.BrisiDisplej()

        'If My.Computer.Name = "MOHOK-NINO" Then
        '    cmdSend.Visible = True
        'End If

        APIFunkcije.txtmsg = TxtSistem

        Top = 0
        Left = 0
        Height = System.Windows.SystemParameters.PrimaryScreenHeight
        Width = System.Windows.SystemParameters.PrimaryScreenWidth

        ArtikliStavke = New List(Of Artikal)

        DajNoviBrojFiskalnog()

        txtKasa.Text = PrijavljenaKasaSifra

        txtDatum.Text = Now.ToString("dd.MM.yyyy")

        GrdDnevniPromet.Visibility = Visibility.Hidden

        ProveriIKreirajTabelu()

        ArtikliZaBrisanje()

        Prevod()

        SnimiNoveArtikle()
        SnimiNovePrevode()
        SnimiNoveKasire()

        BekapZaostalihRacuna()
        BekapZaostalihVrstaPlacanja()
        BekapZaostalihPFRBrojeva()

        GrdFiskalniRacuni.Visibility = Visibility.Hidden
        GrdDnevniPromet.Visibility = Visibility.Hidden

        IPAdresaPOS = GetSetting(My.Application.Info.Title, "Settings", "IPAdresaPOS", "192.168.1.69")
        PortPOS = GetSetting(My.Application.Info.Title, "Settings", "PortPOS", 3000)
        POSStampaSlip = GetSetting(My.Application.Info.Title, "Settings", "POSStampaSlip", True)
        POSUredjajPrikljucen = GetSetting(My.Application.Info.Title, "Settings", "POSUredjajPrikljucen", False)

        AnyDeskPath = GetSetting(My.Application.Info.Title, "Settings", "AnyDeskPath", "C:\Program Files (x86)\AnyDesk\AnyDesk.exe")
        LokacijaSufOutFajla = GetSetting(My.Application.Info.Title, "Settings", "LokacijaSufOutFajla", "C:\Fis4InMid\Transfer\suf.out")
        LokacijaSufInFajla = GetSetting(My.Application.Info.Title, "Settings", "LokacijaSufInFajla", "C:\Fis4InMid\Transfer\suf.in")

        Cena1Din = GetSetting(My.Application.Info.Title, "Settings", "Cena1Din", False)
        Vaucer = GetSetting(My.Application.Info.Title, "Settings", "Vaucer", False)
        SufTimOut = GetSetting(My.Application.Info.Title, "Settings", "SufTimOut", 9)

        Valuta = GetSetting(My.Application.Info.Title, "Settings", "Valuta", "RSD")
        PIB = GetSetting(My.Application.Info.Title, "Settings", "PIB", "PIB")

        If POSUredjajPrikljucen Then
            CmdKrajDanaPOS.Visibility = Visibility.Visible
        Else
            CmdKrajDanaPOS.Visibility = Visibility.Hidden
        End If

        If LogovanjeKasira Then
            cmdKasir.Visibility = Visibility.Visible
            tbKasir.Text = PrijavljeniKasirIme
        Else
            cmdKasir.Visibility = Visibility.Hidden
            PrijavljeniKasirIme = "RADNIK"
        End If

        If Vaucer Then
            TxtVaucer.Visibility = Visibility.Visible
            TblVaucer.Visibility = Visibility.Visible
        Else
            TxtVaucer.Visibility = Visibility.Hidden
            TblVaucer.Visibility = Visibility.Hidden
        End If

        AddHandler Me.PreviewKeyDown, AddressOf Window_PreviewKeyDown

        txtSifraArtikla.Focus()

        'RemoveHandler ApiTaskManager.Instance.ApiTaskFinished, AddressOf ApiMgr_ApiTaskFinished
        'AddHandler ApiTaskManager.Instance.ApiTaskFinished, AddressOf ApiMgr_ApiTaskFinished

        '_wsClient.LokalnaKonekcija = LocalHost
        '_wsClient.KonekcijaServer = KonekcijaAPI.Replace("http", "ws")

        Dim konn As String
        If LocalHost Then
            konn = "wss://localhost:7040/MPLocal/api/websocket/connect/" & PrijavljenaKasaSifra
        Else
            konn = KonekcijaAPI.Replace("http", "ws") & "/api/websocket/connect/" & PrijavljenaKasaSifra
        End If
        _wsManager = New WebSocketManager(konn)
        _wsManager.Start()

        'AddHandler _wsClient.MsgReceived, AddressOf StiglaPoruka2
        '_wsClient.MsgDisplay = TxtWS
        '_wsClient.SlicicaZaKonekciju = imageWebSocket
        'Dim r As Response = Await _wsClient.ConnectWSAPI(PrijavljenaKasaSifra)
    End Sub

    Private Sub Window_Closed(sender As Object, e As EventArgs)
        _wsManager.Stop()
        '_wsClient.Disconnect()
        dPort.Close()

        SaveSetting(My.Application.Info.Title, "Settings", "IPAdresaPOS", IPAdresaPOS)
        SaveSetting(My.Application.Info.Title, "Settings", "PortPOS", PortPOS)
        SaveSetting(My.Application.Info.Title, "Settings", "POSStampaSlip", POSStampaSlip)
        SaveSetting(My.Application.Info.Title, "Settings", "POSUredjajPrikljucen", POSUredjajPrikljucen)

        SaveSetting(My.Application.Info.Title, "Settings", "AnyDeskPath", AnyDeskPath)
        SaveSetting(My.Application.Info.Title, "Settings", "LokacijaSufOutFajla", LokacijaSufOutFajla)
        SaveSetting(My.Application.Info.Title, "Settings", "LokacijaSufInFajla", LokacijaSufInFajla)

        SaveSetting(My.Application.Info.Title, "Settings", "Cena1Din", Cena1Din)
        SaveSetting(My.Application.Info.Title, "Settings", "Vaucer", Vaucer)
        SaveSetting(My.Application.Info.Title, "Settings", "SufTimOut", SufTimOut)

        SaveSetting(My.Application.Info.Title, "Settings", "Valuta", Valuta)
        SaveSetting(My.Application.Info.Title, "Settings", "PIB", PIB)


    End Sub

    Private Sub txtBroj_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If e.Key = Key.Enter Then
            If IsNumeric(txtBroj.Text) Then
                Parametri.Broj = CLng(txtBroj.Text)
                Dim fracun As FiskalniRacun = DajFRacunZaBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra, Parametri.Broj)

                If fracun.Broj = 0 Then Exit Sub

                DajStavkeZaGrid(fracun.Stavke)
                DajSume()

                txtBroj.Text = fracun.Broj
                chkFiskalizovano.IsChecked = fracun.Fiskalizovano
                TxtUkupno.Text = FormatNumber(fracun.Iznos, 2,,, TriState.True)
                txtDatum.Text = Format(CDate(fracun.Datum), "dd.MM.yyyy")

            End If
        End If
    End Sub

#End Region



#Region "FUNKCIJE"
    Sub DajStavkeZaGrid(fstavke As List(Of FiskalniRacunStavka))

        GrdStavke.ItemsSource = fstavke

        'Dim sifra As DataGridColumn = GrdStavke.Columns.FirstOrDefault(Function(c) TryCast(c, DataGridBoundColumn)?.SortMemberPath = "SifraArtikla")
        'sifra.CellStyle = New Style(GetType(TextBlock))
        'Dim naziv As DataGridColumn = GrdStavke.Columns.FirstOrDefault(Function(c) TryCast(c, DataGridBoundColumn)?.SortMemberPath = "NazivArtikla")
        'naziv.CellStyle = New Style(GetType(TextBlock))
        'Dim jm As DataGridColumn = GrdStavke.Columns.FirstOrDefault(Function(c) TryCast(c, DataGridBoundColumn)?.SortMemberPath = "JM")
        'jm.CellStyle = New Style(GetType(TextBlock))
        'Dim ckolicina As DataGridColumn = GrdStavke.Columns.FirstOrDefault(Function(c) TryCast(c, DataGridBoundColumn)?.SortMemberPath = "Kolicina")
        'ckolicina.CellStyle = New Style(GetType(TextBlock))
        'Dim crabat As DataGridColumn = GrdStavke.Columns.FirstOrDefault(Function(c) TryCast(c, DataGridBoundColumn)?.SortMemberPath = "Rabat")
        'crabat.CellStyle = New Style(GetType(TextBlock))
        'Dim cprodajnaCena As DataGridColumn = GrdStavke.Columns.FirstOrDefault(Function(c) TryCast(c, DataGridBoundColumn)?.SortMemberPath = "Cena")
        'cprodajnaCena.CellStyle = New Style(GetType(TextBlock))
        'Dim ciznos As DataGridColumn = GrdStavke.Columns.FirstOrDefault(Function(c) TryCast(c, DataGridBoundColumn)?.SortMemberPath = "Iznos")
        'ciznos.CellStyle = New Style(GetType(TextBlock))

        'GrdStavke.Columns(0).Visibility = Visibility.Hidden
        'GrdStavke.Columns("Kasa").Visibility = Visibility.Hidden
        'GrdStavke.Columns("Broj").Visibility = Visibility.Hidden
        'GrdStavke.Columns("PDVTarifa").Visibility = Visibility.Hidden
        'GrdStavke.Columns("VremeUnosa").Visibility = Visibility.Hidden
        'GrdStavke.Columns("Brisanje").Visibility = Visibility.Hidden
        'GrdStavke.Columns("Rbr").Visibility = Visibility.Hidden
        'GrdStavke.Columns("Cena").Visibility = Visibility.Hidden

        'With sifra
        '    .CellStyle.Setters.Add(New Setter(TextBlock.TextAlignmentProperty, TextAlignment.Left))
        '    .Header = Recnik.DajRec("SifraArtikla", Kineski)
        '    .Width = 90
        '    .DisplayIndex = 0
        '    .IsReadOnly = True
        'End With
        'With naziv
        '    .CellStyle.Setters.Add(New Setter(TextBlock.TextAlignmentProperty, TextAlignment.Left))
        '    .Header = Recnik.DajRec("NazivArtikla", Kineski)
        '    .Width = 250
        '    .DisplayIndex = 1
        '    .IsReadOnly = True
        'End With
        'With jm
        '    .CellStyle.Setters.Add(New Setter(TextBlock.TextAlignmentProperty, TextAlignment.Center))
        '    .Header = Recnik.DajRec("JedinicaMere", Kineski)
        '    .Width = 55
        '    .DisplayIndex = 2
        '    .IsReadOnly = True
        'End With
        'With ckolicina
        '    .CellStyle.Setters.Add(New Setter(TextBlock.TextAlignmentProperty, TextAlignment.Right))
        '    .Header = Recnik.DajRec("Količina", Kineski)
        '    .Width = 110
        '    .DisplayIndex = 3
        '    .IsReadOnly = False
        'End With
        ''Dim kolicina As DataGridColumn = GrdStavke.Columns.FirstOrDefault(Function(c) TryCast(c, DataGridBoundColumn)?.SortMemberPath = "Kolicina")
        ''kolicina.Binding = New Binding("Kolicina") With {
        ''    .StringFormat = "###,###0.000"
        ''}
        'With crabat
        '    .CellStyle.Setters.Add(New Setter(TextBlock.TextAlignmentProperty, TextAlignment.Right))
        '    .Header = Recnik.DajRec("Rabat %", Kineski)
        '    .Width = 80
        '    .DisplayIndex = 4
        '    .IsReadOnly = False
        'End With
        ''Dim rabat As DataGridTextColumn = GrdStavke.Columns.FirstOrDefault(Function(c) TryCast(c, DataGridBoundColumn)?.SortMemberPath = "Rabat")
        ''rabat.Binding = New Binding("Rabat") With {
        ''    .StringFormat = "###,###0.000"
        ''}
        'With cprodajnaCena
        '    .CellStyle.Setters.Add(New Setter(TextBlock.TextAlignmentProperty, TextAlignment.Right))
        '    .Header = Recnik.DajRec("Prod.cena", Kineski)
        '    .Width = 120
        '    .DisplayIndex = 5
        '    .IsReadOnly = False
        'End With
        ''Dim prodajnaCena As DataGridTextColumn = GrdStavke.Columns.FirstOrDefault(Function(c) TryCast(c, DataGridBoundColumn)?.SortMemberPath = "Cena")
        ''prodajnaCena.Binding = New Binding("Cena") With {
        ''    .StringFormat = "###,###0.000"
        ''}
        'With ciznos
        '    .CellStyle.Setters.Add(New Setter(TextBlock.TextAlignmentProperty, TextAlignment.Right))
        '    .Header = Recnik.DajRec("Iznos", Kineski)
        '    .Width = 120
        '    .DisplayIndex = 6
        '    .IsReadOnly = True
        'End With
        'Dim iznos As DataGridTextColumn = GrdStavke.Columns.FirstOrDefault(Function(c) TryCast(c, DataGridBoundColumn)?.SortMemberPath = "Iznos")
        'iznos.Binding = New Binding("Iznos") With {
        '    .StringFormat = "###,###0.000"
        '}

        'GrdStavke.Columns("Prodavnica").DisplayIndex = 7
        'GrdStavke.Columns("Kasa").DisplayIndex = 8
        'GrdStavke.Columns("Broj").DisplayIndex = 9
        'GrdStavke.Columns("PDVTarifa").DisplayIndex = 10
        'GrdStavke.Columns("VremeUnosa").DisplayIndex = 11
        'GrdStavke.Columns("Brisanje").DisplayIndex = 12
        'GrdStavke.Columns("Rbr").DisplayIndex = 13
        'GrdStavke.Columns("Cena").DisplayIndex = 14

    End Sub
    Sub DajNefiskalizovaneRacune(Datum As Date)
        Dim fracuni As New List(Of FiskalniRacun)
        fracuni = DajFRacuneZaPeriod(PrijavljenaProdavnica, PrijavljenaKasaSifra, Now.ToString("yyyy-MM-dd"), Now.ToString("yyyy-MM-dd"))
        fracuni = fracuni.Where(Function(x) x.Fiskalizovano = False).OrderByDescending(Function(x) x.Broj).ToList

        GrdFiskalniRacuni.ItemsSource = fracuni
        Dim ukupno As Decimal = fracuni.Sum(Function(x) x.Iznos)

        lblSumaNefiskalizovani.Content = ukupno.ToString("###,###,##0.00")

    End Sub
    Sub DajStavkeZaListu()

        GrdListaStavki.ItemsSource = ArtikliStavke

        GrdStavke.Columns("Prodavnica").Visibility = Visibility.Hidden
        GrdStavke.Columns("Grupa").Visibility = Visibility.Hidden
        GrdStavke.Columns("Opis").Visibility = Visibility.Hidden
        GrdStavke.Columns("KataloskiBroj").Visibility = Visibility.Hidden
        GrdStavke.Columns("JedinicaMere").Visibility = Visibility.Hidden
        GrdStavke.Columns("TipPoreskeStope").Visibility = Visibility.Hidden
        GrdStavke.Columns("Pasivan").Visibility = Visibility.Hidden
        GrdStavke.Columns("Zaliha").Visibility = Visibility.Hidden

        With GrdListaStavki.Columns("Sifra")
            .CellStyle.Setters.Add(New Setter(TextBlock.TextAlignmentProperty, TextAlignment.Left))
            .Header = Recnik.DajRec("Sifra", Kineski)
            .Width = 120
            .DisplayIndex = 0
            .IsReadOnly = True
        End With
        With GrdListaStavki.Columns("BarCod")
            .CellStyle.Setters.Add(New Setter(TextBlock.TextAlignmentProperty, TextAlignment.Center))
            .Header = Recnik.DajRec("BarCod", Kineski)
            .Width = 180
            .DisplayIndex = 1
            .IsReadOnly = True
        End With
        With GrdListaStavki.Columns("NazivSrpski")
            .CellStyle.Setters.Add(New Setter(TextBlock.TextAlignmentProperty, TextAlignment.Left))
            .Header = Recnik.DajRec("Naziv artikla", Kineski)
            .Width = 220
            .DisplayIndex = 2
            .IsReadOnly = True
        End With
        With GrdListaStavki.Columns("NazivKineski")
            .CellStyle.Setters.Add(New Setter(TextBlock.TextAlignmentProperty, TextAlignment.Left))
            .Header = Recnik.DajRec("Naziv artikla", Kineski)
            .Width = 220
            .DisplayIndex = 3
            .IsReadOnly = True
        End With
        With GrdListaStavki.Columns("Cena")
            .CellStyle.Setters.Add(New Setter(TextBlock.TextAlignmentProperty, TextAlignment.Right))
            .Header = Recnik.DajRec("Cena", Kineski)
            .Width = 150
            .DisplayIndex = 4
            .IsReadOnly = False
        End With
        Dim cena As DataGridTextColumn = GrdListaStavki.Columns("Cena")
        cena.Binding = New Binding("Cena") With {
            .StringFormat = "###,###0.000"
        }

        GrdStavke.Columns("Prodavnica").DisplayIndex = 5
        GrdStavke.Columns("Grupa").DisplayIndex = 6
        GrdStavke.Columns("Opis").DisplayIndex = 7
        GrdStavke.Columns("KataloskiBroj").DisplayIndex = 8
        GrdStavke.Columns("JedinicaMere").DisplayIndex = 9
        GrdStavke.Columns("TipPoreskeStope").DisplayIndex = 10
        GrdStavke.Columns("Pasivan").DisplayIndex = 11
        GrdStavke.Columns("Zaliha").DisplayIndex = 12

    End Sub

    Sub DajSume()
        Dim Ukupno As Double
        Dim kolicina As Double

        TxtUkupno.Text = "0.00"
        TxtSumaKolicina.Text = "0"

        For Each item In GrdStavke.Items
            Ukupno += item.Iznos
            kolicina += item.Kolicina
        Next

        TxtUkupno.Text = FormatNumber(Ukupno, 2,,, TriState.True)
        TxtSumaKolicina.Text = FormatNumber(kolicina, 2,,, TriState.True)

    End Sub
    Sub BrisiPolja()
        txtSifraArtikla.Text = ""
        TxtNazivArtikla.Text = ""
        txtJM.Text = ""
        txtKolicina.Text = ""
        TxtCena.Text = ""
        TxtRabat.Text = ""
        TxtIznos.Text = ""
        TxtRabatNaCeoRacun.Text = ""
        chkFiskalizovano.IsChecked = False
    End Sub

    Sub DajNoviBrojFiskalnog()

        Dim resp As New Response
        resp = DajFRacunNoviBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra)
        txtDatum.Text = Now.ToString("dd.MM.yyyy")
        txtBroj.Text = resp.Message

    End Sub

    Function SnimiStavku(Prodavnica As Integer, Kasa As Integer, Broj As Integer, SifraArtikla As Integer,
                               NazivArtikla As String, JedinicaMere As String, PDVTarifa As Integer, Cena As Double, Kolicina As Double, Rabat As Double,
                               ProdajnaCena As Double, Iznos As Double, Vreme As String, Brisanje As Boolean) As Response

        Dim stavka As New FiskalniRacunStavka
        stavka.Prodavnica = Prodavnica
        stavka.Kasa = Kasa
        stavka.Broj = Broj
        stavka.SifraArtikla = SifraArtikla
        stavka.NazivArtikla = NazivArtikla
        stavka.JedinicaMere = JedinicaMere
        stavka.PDVTarifa = PDVTarifa
        stavka.Cena = Cena
        stavka.Kolicina = Kolicina
        stavka.Rabat = Rabat
        stavka.ProdajnaCena = ProdajnaCena
        stavka.Iznos = Iznos
        stavka.VremeUnosa = Vreme
        stavka.Brisanje = Brisanje

        Dim resp As New Response
        resp = SnimiFRStavku(stavka)

        If resp.Status = "OK" Then
            stavka.Rbr = resp.Message
            Application.ApiSender.Enqueue(stavka)
        End If

        Return resp
    End Function
    Function UpdateStavke(Prodavnica As Integer, Kasa As Integer, Broj As Integer, SifraArtikla As Integer,
                               Kolicina As Double, Rabat As Double, Cena As Double, ProdajnaCena As Double, Iznos As Double, Rbr As Integer) As Response

        Dim stavka As New FiskalniRacunStavka
        stavka.Prodavnica = Prodavnica
        stavka.Kasa = Kasa
        stavka.Broj = Broj
        stavka.SifraArtikla = SifraArtikla
        stavka.Kolicina = Kolicina
        stavka.Rabat = Rabat
        stavka.Cena = Cena
        stavka.ProdajnaCena = ProdajnaCena
        stavka.Iznos = Iznos
        stavka.Rbr = Rbr

        Dim resp As New Response
        resp = UpdateFRStavke(stavka)

        Return resp
    End Function
    Function SnimiFiskalniRacun(Optional VrstaIdentifikacije As Integer = 0, Optional Identifikacija As String = "") As Response
        Dim resp As New Response

        Dim zaglavlje As New FiskalniRacun
        zaglavlje.Prodavnica = PrijavljenaProdavnica
        zaglavlje.Kasa = PrijavljenaKasaSifra
        zaglavlje.Broj = txtBroj.Text
        zaglavlje.Datum = CDate(txtDatum.Text).ToString("yyyy-MM-dd")
        zaglavlje.VrstaRacuna = OsnovnaVrstaRacuna
        zaglavlje.Transakcija = OsnovnaTransakcija
        zaglavlje.ReferentniDokument = ""
        zaglavlje.ReferentnoVreme = ""
        zaglavlje.VrstaIdentifikacije = If(VrstaIdentifikacije > 0, VrstaIdentifikacije, OsnovnaIdentifikacija)
        zaglavlje.Identifikacija = If(Identifikacija, "")
        zaglavlje.VremeFiskalizacije = Now.ToString("HH:mm")
        zaglavlje.Kasir = PrijavljeniKasirSifra

        resp = SnimiFRZaglavlje(zaglavlje)

        If resp.Message.Contains("Fiskalni račun sa tim brojem već postoji") = False Then Application.ApiSender.Enqueue(zaglavlje)

        Return resp
    End Function

    Function PretragaPoBarCodu(BarCod As String) As Boolean
        Dim art As Boolean = False
        Dim resp As New Response

        artBC_Sifra = New Artikal
        artBC_Sifra = DajArtikalPoBarCodu(PrijavljenaProdavnica, txtSifraArtikla.Text)

        If artBC_Sifra.Sifra > 0 Then
            art = True
        End If

        Return art
    End Function

    Function PretragaPoBarCoduLista(BarCod As String) As List(Of Artikal)
        Dim art As New List(Of Artikal)

        art = DajArtikalPoBarCoduLista(PrijavljenaProdavnica, txtSifraArtikla.Text)

        Return art
    End Function
    Function PretragaPoSifri(Sifra As Long) As Boolean
        Dim art As Boolean = False
        Dim resp As New Response

        artBC_Sifra = New Artikal
        artBC_Sifra = DajArtikalPoSifri(PrijavljenaProdavnica, txtSifraArtikla.Text)

        If artBC_Sifra.Sifra > 0 Then
            art = True
        End If

        Return art
    End Function

    Function ProveraPoljaArtikla() As Boolean

        If txtSifraArtikla.Text = "" Or TxtNazivArtikla.Text = "" Then
            MsgBox(Recnik.DajRec("Greška pri unosu artikla!", Kineski), MsgBoxStyle.Exclamation)
            txtSifraArtikla.Focus()
            Return True
        End If

        If txtKolicina.Text = "" Or IsNumeric(txtKolicina.Text) = False Then
            MsgBox(Recnik.DajRec("Greška pri unosu količine!", Kineski), MsgBoxStyle.Exclamation)
            txtKolicina.Focus()
            Return True
        End If

        If TxtCena.Text = "" Or IsNumeric(TxtCena.Text) = False Then
            'MsgBox(Recnik.DajRec("Greška pri unosu cene!", Kineski), MsgBoxStyle.Exclamation)
            TxtCena.Text = 1
            TxtCena.Focus()
            Return True
        End If

        If TxtRabat.Text = "" Or IsNumeric(TxtRabat.Text) = False Then TxtRabat.Text = 0

        If TxtIznos.Text = "" Or IsNumeric(TxtIznos.Text) = False Then
            TxtIznos.Text = FormatNumber(txtKolicina.Text * TxtCena.Text, 2,,, TriState.False)
        End If

        Return False
    End Function
    Function ProveraStavki() As Boolean
        If GrdStavke.Items.Count = 0 Then
            MsgBox(Recnik.DajRec("Nema unetih stavki na računu!", Kineski), MsgBoxStyle.Exclamation)
            txtSifraArtikla.Focus()
            Return True
        End If
        If AreColumnsNumericLive(GrdStavke, "Kolicina", "Rabat", "ProdajnaCena", "Iznos") = False Then
            MsgBox(Recnik.DajRec("Greška pri unosu numeričkih vrerdnosti!", Kineski), MsgBoxStyle.Exclamation)
            GrdStavke.Focus()
            Return True
        End If
        Return False
    End Function

    'Private Sub ApiMgr_ApiTaskFinished(result As ApiTaskResult)
    '    Select Case result.FunctionName
    '        Case "Snimi VPlacanja"
    '            Console.WriteLine($"{result.FunctionName} finished. Success={result.Success}, Msg={result.Message}, Broj={result.Broj}")
    '            Dim r As Response = AzurirajBekapMarkerVPlacanja(PrijavljenaProdavnica, PrijavljenaKasaSifra, result.Broj)
    '            VrstePlacanjaZaFRIndeks += 1
    '            If VrstePlacanjaZaFR.Count > VrstePlacanjaZaFRIndeks Then
    '                BekapVrstaPlacanja(VrstePlacanjaZaFR(VrstePlacanjaZaFRIndeks).Prodavnica,
    '                VrstePlacanjaZaFR(VrstePlacanjaZaFRIndeks).Kasa, VrstePlacanjaZaFR(VrstePlacanjaZaFRIndeks).Broj,
    '                VrstePlacanjaZaFR(VrstePlacanjaZaFRIndeks).VrstaPlacanja, VrstePlacanjaZaFR(VrstePlacanjaZaFRIndeks).Iznos,
    '                VrstePlacanjaZaFR(VrstePlacanjaZaFRIndeks).Datum)
    '            End If
    '        Case "Snimi FRacun"
    '            Console.WriteLine($"{result.FunctionName} finished. Success={result.Success}, Msg={result.Message}, Broj={result.Broj}")
    '            Dim r As Response = AzurirajBekapMarkerFRacun(PrijavljenaProdavnica, PrijavljenaKasaSifra, result.Broj, 1)
    '            RacuniZaBekapIndeks += 1
    '            If RacuniZaBekap.Count > RacuniZaBekapIndeks Then BekapFiskalniRacun(RacuniZaBekap(RacuniZaBekapIndeks))
    '        Case "Fiskalizacija"
    '            AzurirajBekapMarkerFRacun(PrijavljenaProdavnica, PrijavljenaKasaSifra, result.Broj, 0)
    '            Console.WriteLine($"{result.FunctionName} finished. Success={result.Success}, Msg={result.Message}, Broj={result.Broj}")
    '    End Select
    'End Sub

    Public Function IsAlreadyRunning() As Boolean
        Dim createdNew As Boolean
        If appMutex Is Nothing Then
            appMutex = New Mutex(True, "FOXTECH_Kasa", createdNew)
            Return Not createdNew
        Else
            ' Ako smo već kreirali Mutex, već radimo
            Return True
        End If
    End Function

    Public Async Function PretraziArtiklePoNazivuAsync(deoNaziva As String) As Task(Of List(Of Artikal))
        Dim lista As New List(Of Artikal)()
        Dim sql As String '= "SELECT TOP 100 Sifra, NazivSrpski FROM dbo.SifarnikArtikli WHERE NazivSrpski LIKE @filter ORDER BY NazivSrpski"

        sql = "SELECT dbo.SifarnikArtikli.Sifra, dbo.SifarnikArtikli.NazivSrpski, dbo.SifarnikArtikli.NazivKineski, dbo.Lager.BarCod, dbo.Lager.Cena
                FROM dbo.Lager INNER JOIN dbo.SifarnikArtikli ON dbo.Lager.SifraArtikla = dbo.SifarnikArtikli.Sifra
                WHERE dbo.SifarnikArtikli.NazivSrpski LIKE @filter OR dbo.SifarnikArtikli.NazivKineski LIKE @filter ORDER BY Cena,NazivSrpski"

        Try
            Using conn As New SqlConnection(Veza.ConnectionString)
                Using cmd As New SqlCommand(sql, conn)
                    cmd.Parameters.AddWithValue("@filter", deoNaziva & "%")
                    Await conn.OpenAsync()

                    Using reader As SqlDataReader = Await cmd.ExecuteReaderAsync()
                        Dim idxSifra As Integer = reader.GetOrdinal("Sifra")
                        Dim idxBarCod As Integer = reader.GetOrdinal("BarCod")
                        Dim idxNazivSrpski As Integer = reader.GetOrdinal("NazivSrpski")
                        Dim idxNazivKineski As Integer = reader.GetOrdinal("NazivKineski")
                        Dim idxCena As Integer = reader.GetOrdinal("Cena")

                        While Await reader.ReadAsync()
                            lista.Add(New Artikal With {
                                .Sifra = reader.GetInt32(idxSifra),
                                .BarCod = reader.GetString(idxBarCod),
                                .NazivSrpski = reader.GetString(idxNazivSrpski),
                                .NazivKineski = reader.GetString(idxNazivKineski),
                                .Cena = reader.GetDecimal(idxCena)
                            })
                        End While
                    End Using
                End Using
            End Using

        Catch ex As Exception
            Console.WriteLine("Greška u pretrazi: " & ex.Message)
        End Try

        Return lista
    End Function

    Private Async Function CheckForUpdatesAsync() As Task

        ApiBaseUrl = "http://185.190.153.249:7270/Maloprodaja/api" 'GetSetting(My.Application.Info.Title, "Settings", "KonekcijaAPI", "http://185.190.153.249:7270/Maloprodaja/api")
        _updateService = New UpdateService(ApiBaseUrl, AppName)
        Try
            Dim version As Version = Assembly.GetExecutingAssembly().GetName().Version
            UpdateResult = Await _updateService.CheckForUpdatesAsync(version)

            If UpdateResult.UpdateAvailable Then

                ' Show update dialog
                Dim dialog = New winUpdate()
                If dialog.ShowDialog() = True Then
                    If File.Exists("Update_Agent.exe") = False Then
                        _updateService.DownloadFile("ftp_user", "Dimitrije32!", "Update_Agent.exe")
                    End If

                    Dim startInfo = New ProcessStartInfo With {
                                                                .FileName = "Update_Agent.exe",
                                                                .UseShellExecute = True,
                                                                .Arguments = "--updated" ' Optional flag to handle post-update
                                                              }

                    ' Step 4: Start update_agent
                    Process.Start(startInfo)


                    ' User accepted the update
                    'Dim progressDialog = New winProgress()
                    'progressDialog.Show()

                    'Dim progress = New Progress(Of Double)(Sub(p) progressDialog.ProgressValue = p)
                    'Try
                    '    '_updateService.DownloadReleaseNotes("ftp_user", "Dimitrije32!", AppName)
                    '    Dim success = Await _updateService.DownloadAndApplyUpdateAsync(UpdateResult, progress)

                    '    If success Then
                    '        progressDialog.Close()
                    '        MessageBox.Show(Recnik.DajRec("Nova verzija instalisana. Restartujte aplikaciju.", Kineski))
                    '        'App.Current.Shutdown();
                    '    End If
                    'Catch ex As Exception
                    '    progressDialog.Close()
                    '    MessageBox.Show(Recnik.DajRec($"Greska: {ex.Message}", Kineski))
                    '    Debug.WriteLine(Recnik.DajRec($"Greska prilikom instalacije nove verzije: {ex.Message}", Kineski))
                    'End Try
                ElseIf UpdateResult.IsMandatory Then
                    MessageBox.Show(Recnik.DajRec("Ovo azuriranje je obavezno. Aplikacija ce se zatvoriti.", Kineski))
                    End
                End If
            End If
        Catch ex As Exception
            ' Log error but don't prevent app from running
            Debug.WriteLine(Recnik.DajRec($"Provera nove verzije nije uspela: {ex.Message}", Kineski))
        End Try

        'Dim login = New FrmLogIn()
        ''If login.ShowDialog() = DialogResult.OK Then
        '    ' If login successful, show main form
        '    Dim main = New FrmLogIn()
        '    main.Show()
        'Else
        '    End ' Exit app if login failed
        'End If

    End Function
#End Region


#Region "GRID"
    Private Sub GrdStavke_CellEditEnding(sender As Object, e As DataGridCellEditEndingEventArgs) Handles GrdStavke.CellEditEnding
        Dim cc = GrdStavke.CurrentCell
        Dim fracun As FiskalniRacun = DajFRacunZaBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text)

        If fracun.Fiskalizovano = True Then
            MsgBox(Recnik.DajRec("Račun je fiskalizovan!", Kineski), MsgBoxStyle.Exclamation)
            Exit Sub
        End If

        If IsNumeric(TryCast(e.EditingElement, TextBox).Text) = False Then Exit Sub

        Dim textBox = TryCast(e.EditingElement, TextBox)
        Dim kolonaIme As String = ""
        If textBox Is Nothing Then Exit Sub

        Dim binding As Binding = TryCast(DirectCast(e.Column, DataGridBoundColumn).Binding, Binding)
        If binding IsNot Nothing Then
            kolonaIme = binding.Path.Path
        End If

        Dim red As FiskalniRacunStavka = TryCast(e.Row.Item, FiskalniRacunStavka)
        Dim Rabat As Double
        Dim Cena As Double = red.Cena

        Select Case kolonaIme
            Case "ProdajnaCena"
                red.ProdajnaCena = textBox.Text
            Case "Rabat"
                red.Rabat = textBox.Text
                If red.Rabat > 0 Then
                    Rabat = red.Cena * (red.Rabat / 100)
                    red.ProdajnaCena = red.Cena - Rabat
                Else
                    red.ProdajnaCena = red.Cena
                End If
            Case "Kolicina"
                red.Kolicina = textBox.Text
        End Select

        red.Iznos = red.Kolicina * red.ProdajnaCena

        Dim resp As New Response
        resp = UpdateStavke(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text, red.SifraArtikla, red.Kolicina,
                            red.Rabat, Cena, red.ProdajnaCena, red.Iznos, red.Rbr)

        If resp.Status = "OK" Then
            Dim stavke As List(Of FiskalniRacunStavka) = DajFRStavkeZaBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text)
            DajStavkeZaGrid(stavke)

            ReSetujBekapMarkerFRStavka(red)
            Application.ApiSender.Enqueue(red)
        Else
            MsgBox(resp.Message)
        End If

        DajSume()

        Displej.BrisiDisplej()
        Displej.PisiPrviRed(red.NazivArtikla)
        Displej.PisiDrugiRed("KOLICINA: " & FormatNumber(red.Kolicina, 2,,, TriState.False))
        Displej.PisiTreciRed("CENA: " & FormatNumber(red.ProdajnaCena, 2,,, TriState.False))
        Displej.PisiCetvrtiRed("IZNOS: " & TxtUkupno.Text)

        txtSifraArtikla.Focus()

    End Sub

    Private Sub GrdStavke_PreviewMouseLeftButtonDown(sender As Object, e As MouseButtonEventArgs)
        Dim dep As DependencyObject = TryCast(e.OriginalSource, DependencyObject)

        ' Proveri da li je kliknut RowHeader
        While dep IsNot Nothing AndAlso Not (TypeOf dep Is DataGridRowHeader)
            dep = VisualTreeHelper.GetParent(dep)
        End While

        If TypeOf dep Is DataGridRowHeader Then
            Dim rowHeader = DirectCast(dep, DataGridRowHeader)
            Dim row = TryCast(rowHeader.DataContext, Object)
            If row IsNot Nothing Then
                GrdStavke.SelectionUnit = DataGridSelectionUnit.FullRow
                GrdStavke.SelectedItem = row
                Dim red As FiskalniRacunStavka = TryCast(GrdStavke.SelectedItem, FiskalniRacunStavka)
                Parametri.Rbr = red.Rbr
            End If
        End If
    End Sub
    Private Sub GrdStavke_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If e.Key = Key.Enter Then

            Dim fracun As FiskalniRacun = DajFRacunZaBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text)

            If fracun.Fiskalizovano = True Then
                MsgBox(Recnik.DajRec("Račun je fiskalizovan!", Kineski), MsgBoxStyle.Exclamation)
                Exit Sub
            End If

            Dim textBox = TryCast(GrdStavke.CurrentItem, TextBox)
            Dim kolonaIme As String = ""
            If textBox Is Nothing Then Exit Sub

            Dim binding As Binding = TryCast(DirectCast(GrdStavke.CurrentItem.Column, DataGridBoundColumn).Binding, Binding)
            If binding IsNot Nothing Then
                kolonaIme = binding.Path.Path
            End If

            Dim red As FiskalniRacunStavka = TryCast(GrdStavke.CurrentItem, FiskalniRacunStavka)

            Dim Rabat As Double = red.Cena * (red.Rabat / 100)
            Dim Cena As Double = red.Cena

            Select Case kolonaIme
                Case "ProdajnaCena"
                    red.ProdajnaCena = textBox.Text
                Case "Rabat"
                    red.Rabat = textBox.Text
                    Cena = red.ProdajnaCena
                    red.ProdajnaCena = red.Cena - Rabat
                Case "Kolicina"
                    red.Kolicina = textBox.Text
            End Select

            red.Iznos = red.Kolicina * red.ProdajnaCena

            Dim resp As New Response
            resp = UpdateStavke(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text, red.SifraArtikla, red.Kolicina,
                            red.Rabat, Cena, red.ProdajnaCena, red.Iznos, red.Rbr)

            If resp.Status = "OK" Then
                Dim stavke As List(Of FiskalniRacunStavka) = DajFRStavkeZaBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text)
                'Me.BeginInvoke(Sub()
                DajStavkeZaGrid(stavke)
                'End Sub)
            Else
                MsgBox(resp.Message)
            End If

            DajSume()
            txtSifraArtikla.Focus()
        End If
    End Sub

    Private Sub GrdStavke_KeyDown(sender As Object, e As KeyEventArgs) Handles GrdStavke.KeyDown


    End Sub
    'Private Sub GrdStavke_MouseClick(sender As Object, e As MouseEventArgs) Handles GrdStavke.MouseDown
    '    Dim hit As DataGridView.HitTestInfo = GrdStavke.HitTest(e.X, e.Y)

    '    If hit.RowIndex < 0 Then Exit Sub

    '    Parametri.Rbr = GrdStavke.Rows(hit.RowIndex).Cells("Rbr").Value

    'End Sub
    'Private Sub GrdStavke_DataError(sender As Object, e As DataGridViewDataErrorEventArgs) Handles GrdStavke.DataError
    '    e.ThrowException = False
    '    e.Cancel = True

    '    MessageBox.Show("Uneta vrednost nije validna .", "Greška", MessageBoxButtons.OK, MessageBoxIcon.Warning)
    'End Sub
    Private Sub GrdFiskalniRacuni_SelectionChanged(sender As Object, e As SelectionChangedEventArgs) Handles GrdFiskalniRacuni.SelectionChanged
        Dim grid As DataGrid = CType(sender, DataGrid)

        If grid.SelectedItem Is Nothing Then Exit Sub

        ' Selektovani red kao objekat iz kolekcije (npr. FiskalniRacun)
        Dim selektovaniRacun As FiskalniRacun = TryCast(grid.SelectedItem, FiskalniRacun)
        If selektovaniRacun Is Nothing Then Exit Sub

        Parametri.Broj = selektovaniRacun.Broj
        txtBroj.Text = Parametri.Broj.ToString()

        chkFiskalizovano.IsChecked = selektovaniRacun.Fiskalizovano
        TxtUkupno.Text = FormatNumber(selektovaniRacun.Iznos, 2,,, TriState.True)
        txtDatum.Text = Format(CDate(selektovaniRacun.Datum), "dd.MM.yyyy")

        Dim stavke As List(Of FiskalniRacunStavka) = DajFRStavkeZaBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text)
        DajStavkeZaGrid(stavke)
        DajSume()

        txtSifraArtikla.Focus()
    End Sub


#End Region


#Region "ARTIKAL"

    Private Async Sub Window_PreviewKeyDown(sender As Object, e As KeyEventArgs) Handles Me.PreviewKeyDown
        Dim tb = TryCast(Keyboard.FocusedElement, TextBox)

        Dim keyPressed As Key = e.Key

        If keyPressed = Key.System Then
            keyPressed = e.SystemKey
        End If

        Select Case keyPressed
            Case Key.F1
                e.Handled = True
                DajNefiskalizovaneRacune(Now)
                DajNoviBrojFiskalnog()
                GrdStavke.ItemsSource = Nothing
                DajSume()
                txtSifraArtikla.Focus()
            Case Key.F2
                e.Handled = True
                If chkFiskalizovano.IsChecked Then
                    MsgBox(Recnik.DajRec("Račun je fiskalizovan!", Kineski), MsgBoxStyle.Exclamation)
                    Exit Sub
                Else
                    CmdBrisiSveStavke_Click(sender, e)
                End If
            Case Key.F3
                e.Handled = True
                If chkFiskalizovano.IsChecked Then
                    MsgBox(Recnik.DajRec("Račun je fiskalizovan!", Kineski), MsgBoxStyle.Exclamation)
                    Exit Sub
                Else
                    CmdBrisiPoslednjuStavku_Click(sender, e)
                End If
            Case Key.F11
                'cena
                e.Handled = True
                If GrdStavke.SelectedItems.Count = 0 Then GrdStavke.SelectedCells.Clear()
                If GrdStavke.Items.Count = 0 Then Exit Sub
                GrdStavke.SelectionUnit = DataGridSelectionUnit.Cell
                Dim item = GrdStavke.Items(GrdStavke.Items.Count - 1)
                Dim column As DataGridColumn = GrdStavke.Columns(6)
                Dim cellInfo As DataGridCellInfo = New DataGridCellInfo(item, column)
                GrdStavke.SelectedCells.Add(cellInfo)
                Dim cell As DataGridCell = GetDataGridCell(GrdStavke.SelectedCells(0))
                If cell IsNot Nothing Then
                    cell.Focus()
                End If
            Case Key.F12
                'kolicina
                e.Handled = True
                If GrdStavke.SelectedItems.Count = 0 Then GrdStavke.SelectedCells.Clear()
                If GrdStavke.Items.Count = 0 Then Exit Sub
                GrdStavke.SelectionUnit = DataGridSelectionUnit.Cell
                Dim item = GrdStavke.Items(GrdStavke.Items.Count - 1)
                Dim column As DataGridColumn = GrdStavke.Columns(3)
                Dim cellInfo As DataGridCellInfo = New DataGridCellInfo(item, column)
                GrdStavke.SelectedCells.Add(cellInfo)
                Dim cell As DataGridCell = GetDataGridCell(GrdStavke.SelectedCells(0))
                If cell IsNot Nothing Then
                    'cell.Background = New SolidColorBrush(ColorConverter.ConvertFromString("#FF4F6D7A"))
                    cell.Focus()
                End If
                'GrdStavke.SelectionUnit = DataGridSelectionUnit.FullRow
            Case Key.F10
                'rabat
                e.Handled = True
                If GrdStavke.SelectedItems.Count = 0 Then GrdStavke.SelectedCells.Clear()
                If GrdStavke.Items.Count = 0 Then Exit Sub
                GrdStavke.SelectionUnit = DataGridSelectionUnit.Cell
                Dim item = GrdStavke.Items(GrdStavke.Items.Count - 1)
                Dim column As DataGridColumn = GrdStavke.Columns(5)
                Dim cellInfo As DataGridCellInfo = New DataGridCellInfo(item, column)

                GrdStavke.SelectedCells.Add(cellInfo)
                Dim cell As DataGridCell = GetDataGridCell(GrdStavke.SelectedCells(0))
                If cell IsNot Nothing Then
                    'cell.Background = New SolidColorBrush(ColorConverter.ConvertFromString("#FF4F6D7A"))
                    cell.Focus()
                End If
                'GrdStavke.SelectionUnit = DataGridSelectionUnit.FullRow
            Case Key.Enter

                If tb Is Nothing Then Return
                If tb.Name <> "txtSifraArtikla" Then Return
                If tb.Text = "" Then Return

                If txtBroj.Text = "" Then
                    DajNoviBrojFiskalnog()
                    Return
                End If

                e.Handled = True
                Dim fracun As FiskalniRacun = DajFRacunZaBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text)

                If fracun.Fiskalizovano = True Then
                    MsgBox(Recnik.DajRec("Račun je fiskalizovan!", Kineski), MsgBoxStyle.Exclamation)
                    txtSifraArtikla.Text = ""
                    txtSifraArtikla.Focus()
                    Exit Sub
                End If

                Dim resp As New Response

                Dim UnosSifre As Boolean = False
                Dim viseSifaraSaIstimBC As Boolean = False
                Dim nadjeniArtikliPoBC As New List(Of Artikal)
                nadjeniArtikliPoBC = PretragaPoBarCoduLista(txtSifraArtikla.Text)

                If nadjeniArtikliPoBC.Count = 0 Then
                    UnosSifre = False
                    If IsNumeric(txtSifraArtikla.Text) Then
                        If txtSifraArtikla.Text.Length > 17 Then
                            MsgBox(Recnik.DajRec("Uneli ste preveliki broj", Kineski))
                            txtSifraArtikla.Text = ""
                        Else
                            UnosSifre = PretragaPoSifri(txtSifraArtikla.Text)
                        End If
                        If UnosSifre = False Then
                            txtSifraArtikla.Text = ""
                        End If
                    End If
                Else

                    'lista ima artikala sa ovim barcodom
                    If nadjeniArtikliPoBC.Count > 1 Then
                        GrdListaStavki.Visibility = Visibility.Visible
                        GrdListaStavki.ItemsSource = nadjeniArtikliPoBC
                        viseSifaraSaIstimBC = True
                    Else
                        UnosSifre = True
                        artBC_Sifra = nadjeniArtikliPoBC(0)
                    End If
                End If

                If UnosSifre Then
                    If artBC_Sifra.Cena = 0 Then
                        TxtNazivArtikla.Text = artBC_Sifra.NazivSrpski
                        txtJM.Text = artBC_Sifra.JedinicaMere
                        txtKolicina.Text = "1.00"
                        TxtCena.Text = FormatNumber(artBC_Sifra.Cena, 2,, TriState.False)
                        TxtRabat.Text = "0.00"
                        TxtIznos.Text = FormatNumber(artBC_Sifra.Cena, 2,, TriState.False)
                        txtKolicina.Focus()
                        txtKolicina.SelectAll()
                    ElseIf artBC_Sifra.Cena = 1 And Cena1Din = False Then
                        TxtNazivArtikla.Text = artBC_Sifra.NazivSrpski
                        txtJM.Text = artBC_Sifra.JedinicaMere
                        txtKolicina.Text = "1.00"
                        TxtCena.Text = FormatNumber(artBC_Sifra.Cena, 2,, TriState.False)
                        TxtRabat.Text = "0.00"
                        TxtIznos.Text = FormatNumber(artBC_Sifra.Cena, 2,, TriState.False)
                        txtKolicina.Focus()
                        txtKolicina.SelectAll()
                    ElseIf artBC_Sifra.Cena = 1 And Cena1Din = True Then
                        resp = SnimiStavku(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text, artBC_Sifra.Sifra, artBC_Sifra.NazivSrpski,
                                                artBC_Sifra.JedinicaMere, artBC_Sifra.TipPoreskeStope, artBC_Sifra.Cena, 1, 0, artBC_Sifra.Cena, artBC_Sifra.Cena, Now, False)

                        Dim resp1 As Response = SnimiFiskalniRacun()
                        If resp1.Status <> "OK" Then
                            MsgBox(resp1.Message)
                        Else
                            If resp.Status = "OK" Then
                                Dim stavke As List(Of FiskalniRacunStavka) = DajFRStavkeZaBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text)
                                DajStavkeZaGrid(stavke)
                                DajSume()

                                Displej.BrisiDisplej()
                                Displej.PisiPrviRed(artBC_Sifra.NazivSrpski)
                                Displej.PisiDrugiRed("KOLICINA: " & FormatNumber(1, 2,,, TriState.False))
                                Displej.PisiTreciRed("CENA: " & FormatNumber(artBC_Sifra.Cena, 2,,, TriState.False))
                                Displej.PisiCetvrtiRed("IZNOS: " & TxtUkupno.Text)
                            Else
                                MsgBox(resp.Message)
                            End If
                        End If

                        Dim lastIndex = GrdStavke.Items.Count - 1
                        GrdStavke.ScrollIntoView(GrdStavke.Items(lastIndex))

                        txtSifraArtikla.Text = ""
                        txtSifraArtikla.Focus()
                    Else
                        resp = SnimiStavku(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text, artBC_Sifra.Sifra, artBC_Sifra.NazivSrpski,
                                                artBC_Sifra.JedinicaMere, artBC_Sifra.TipPoreskeStope, artBC_Sifra.Cena, 1, 0, artBC_Sifra.Cena, artBC_Sifra.Cena, Now, False)

                        Dim resp1 As Response = SnimiFiskalniRacun()
                        If resp1.Status <> "OK" Then
                            MsgBox(resp1.Message)
                        Else
                            If resp.Status = "OK" Then
                                Dim stavke As List(Of FiskalniRacunStavka) = DajFRStavkeZaBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text)
                                DajStavkeZaGrid(stavke)
                                DajSume()

                                Displej.BrisiDisplej()
                                Displej.PisiPrviRed(artBC_Sifra.NazivSrpski)
                                Displej.PisiDrugiRed("KOLICINA: " & FormatNumber(1, 2,,, TriState.False))
                                Displej.PisiTreciRed("CENA: " & FormatNumber(artBC_Sifra.Cena, 2,,, TriState.False))
                                Displej.PisiCetvrtiRed("IZNOS: " & TxtUkupno.Text)
                            Else
                                MsgBox(resp.Message)
                            End If
                        End If

                        Dim lastIndex = GrdStavke.Items.Count - 1
                        GrdStavke.ScrollIntoView(GrdStavke.Items(lastIndex))

                        txtSifraArtikla.Text = ""
                        txtSifraArtikla.Focus()
                    End If
                Else
                    If txtSifraArtikla.Text <> "" And viseSifaraSaIstimBC = False Then
                        GrdListaStavki.Visibility = Visibility.Visible
                        Dim stavke As List(Of Artikal) = Await PretraziArtiklePoNazivuAsync(txtSifraArtikla.Text)
                        'Dim stavke = ArtikliStavke.Where(Function(x) x.NazivSrpski.IndexOf(txtSifraArtikla.Text, StringComparison.OrdinalIgnoreCase) >= 0).OrderBy(Function(x) x.NazivSrpski).ThenBy(Function(x) x.Cena).ToList

                        If stavke.Count = 0 Then
                            GrdListaStavki.ItemsSource = ArtikliStavke.Where(Function(x) x.NazivKineski.IndexOf(txtSifraArtikla.Text, StringComparison.OrdinalIgnoreCase) >= 0).OrderBy(Function(x) x.NazivKineski).ThenBy(Function(x) x.Cena).ToList
                        Else
                            GrdListaStavki.ItemsSource = stavke
                        End If

                    End If
                End If
            Case Key.Escape
                If tb Is Nothing Then
                    Dim cb = TryCast(Keyboard.FocusedElement, Button)
                    If cb Is Nothing Then Return
                Else
                    If tb.Name <> "txtSifraArtikla" Then Return
                End If

                e.Handled = True
                If ProveraStavki() = False Then
                    If txtSifraArtikla.Text = "" And GrdStavke.Items.Count > 0 Then
                        Parametri.BrojFiskalnogRacuna = txtBroj.Text
                        Parametri.IznosFiskalnogRacuna = TxtUkupno.Text
                        Parametri.DatumFiskalnogRacuna = txtDatum.Text

                        'snimanje zaglavlja prebaceno u unos artikla

                        Dim FrmF As New winFiskalizacija
                        'FrmF.Topmost = True
                        Parametri.OdustaniOdFiskalizacije = False
                        FrmF.ShowDialog()

                        If Parametri.OdustaniOdFiskalizacije = False Then
                            DajNoviBrojFiskalnog()
                            DajNefiskalizovaneRacune(Now)
                            GrdStavke.ItemsSource = Nothing
                            GrdStavke.Items.Clear()
                        End If

                        DajSume()
                        txtSifraArtikla.Focus()
                    End If
                Else
                    MsgBox(Recnik.DajRec("Stavke nisu pravilno popunjene!", Kineski), MsgBoxStyle.Exclamation)
                End If
            Case Key.Down
                If tb Is Nothing Then Return
                If tb.Name <> "txtSifraArtikla" Then Return
                If GrdListaStavki.Items.Count = 0 Then
                    Return
                End If

                e.Handled = True
                If GrdListaStavki.Visibility = Visibility.Visible Then
                    e.Handled = True
                    GrdListaStavki.SelectedIndex = 0
                    GrdListaStavki.ScrollIntoView(GrdListaStavki.SelectedItem)
                    GrdListaStavki.Focus()

                    Dim row = CType(GrdListaStavki.ItemContainerGenerator.ContainerFromIndex(0), DataGridRow)
                    If row IsNot Nothing Then
                        GrdListaStavki.CurrentCell = New DataGridCellInfo(GrdListaStavki.SelectedItem, GrdListaStavki.Columns(0))
                        row.MoveFocus(New TraversalRequest(FocusNavigationDirection.Next))
                    End If
                End If
        End Select
    End Sub

    Private Function GetDataGridCell(cellInfo As DataGridCellInfo) As DataGridCell
        If cellInfo.IsValid Then
            Dim cellContent = cellInfo.Column.GetCellContent(cellInfo.Item)
            If cellContent IsNot Nothing Then
                Return TryCast(cellContent.Parent, DataGridCell)
            End If
        End If
        Return Nothing
    End Function
    Private Sub txtSifraArtikla_TextChanged(sender As Object, e As TextChangedEventArgs) Handles txtSifraArtikla.TextChanged

        If txtSifraArtikla.Text = "" Then
            TxtNazivArtikla.Text = ""
            txtJM.Text = ""
            txtKolicina.Text = ""
            TxtCena.Text = ""
            TxtRabat.Text = ""
            TxtIznos.Text = ""
            GrdListaStavki.Visibility = Visibility.Hidden
        End If

    End Sub
    Private Sub txtSifraArtikla_GotFocus(sender As Object, e As RoutedEventArgs) Handles txtSifraArtikla.GotFocus

        txtSifraArtikla.Background = New SolidColorBrush(CType(ColorConverter.ConvertFromString("#e6a0a0"), Color))

    End Sub
    Private Sub txtSifraArtikla_LostFocus(sender As Object, e As RoutedEventArgs) Handles txtSifraArtikla.LostFocus

        txtSifraArtikla.Background = Brushes.White

    End Sub

    Private Sub GrdListaStavki_KeyDown(sender As Object, e As KeyEventArgs)

        If e.Key = Key.Enter Or e.Key = Key.Escape Then
            e.Handled = True
            Dim art As Artikal

            Dim redListe As Artikal = TryCast(GrdListaStavki.CurrentItem, Artikal)

            art = DajArtikalPoSifri(PrijavljenaProdavnica, redListe.Sifra)
            If art.Sifra > 0 Then
                If art.Cena = 0 Then
                    txtSifraArtikla.Text = art.Sifra
                    TxtNazivArtikla.Text = art.NazivSrpski
                    txtJM.Text = art.JedinicaMere
                    txtKolicina.Text = "1.00"
                    TxtCena.Text = FormatNumber(art.Cena, 2,, TriState.False)
                    TxtRabat.Text = "0.00"
                    TxtIznos.Text = FormatNumber(art.Cena, 2,, TriState.False)
                    txtKolicina.Focus()
                    txtKolicina.SelectAll()
                ElseIf art.Cena = 1 And Cena1Din = False Then
                    txtSifraArtikla.Text = art.Sifra
                    TxtNazivArtikla.Text = art.NazivSrpski
                    txtJM.Text = art.JedinicaMere
                    txtKolicina.Text = "1.00"
                    TxtCena.Text = FormatNumber(art.Cena, 2,, TriState.False)
                    TxtRabat.Text = "0.00"
                    TxtIznos.Text = FormatNumber(art.Cena, 2,, TriState.False)
                    txtKolicina.Focus()
                    txtKolicina.SelectAll()
                ElseIf art.Cena = 1 And Cena1Din = True Then
                    Dim resp As New Response
                    resp = SnimiStavku(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text, art.Sifra, art.NazivSrpski,
                                             art.JedinicaMere, art.TipPoreskeStope, art.Cena, 1, 0, art.Cena, art.Cena, Now, False)
                    resp = SnimiFiskalniRacun()
                    If resp.Status = "OK" Then
                        Dim stavke As List(Of FiskalniRacunStavka) = DajFRStavkeZaBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text)
                        DajStavkeZaGrid(stavke)
                        DajSume()
                        Displej.BrisiDisplej()
                        Displej.PisiPrviRed(art.NazivSrpski)
                        Displej.PisiDrugiRed("KOLICINA: " & 1)
                        Displej.PisiTreciRed("CENA: " & FormatNumber(art.Cena, 2,,, TriState.False))
                        Displej.PisiCetvrtiRed("IZNOS: " & TxtUkupno.Text)
                    Else
                        MsgBox(resp.Message)
                    End If

                    txtSifraArtikla.Text = ""
                    txtSifraArtikla.Focus()
                Else
                    Dim resp As New Response
                    resp = SnimiStavku(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text, art.Sifra, art.NazivSrpski,
                                             art.JedinicaMere, art.TipPoreskeStope, art.Cena, 1, 0, art.Cena, art.Cena, Now, False)
                    resp = SnimiFiskalniRacun()
                    If resp.Status = "OK" Then
                        Dim stavke As List(Of FiskalniRacunStavka) = DajFRStavkeZaBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text)
                        DajStavkeZaGrid(stavke)
                        DajSume()
                        Displej.BrisiDisplej()
                        Displej.PisiPrviRed(art.NazivSrpski)
                        Displej.PisiDrugiRed("KOLICINA: " & 1)
                        Displej.PisiTreciRed("CENA: " & FormatNumber(art.Cena, 2,,, TriState.False))
                        Displej.PisiCetvrtiRed("IZNOS: " & TxtUkupno.Text)
                    Else
                        MsgBox(resp.Message)
                    End If

                    txtSifraArtikla.Text = ""
                    txtSifraArtikla.Focus()
                End If
            End If

            GrdListaStavki.Visibility = Visibility.Hidden

        End If

    End Sub

    Private Sub GrdListaStavki_MouseLeftButtonUp(sender As Object, e As MouseButtonEventArgs)
        Dim grid As DataGrid = CType(sender, DataGrid)

        ' Proverava da li je selektovan neki red
        If grid.SelectedItem Is Nothing Then Exit Sub

        Dim redliste As Artikal = TryCast(GrdListaStavki.CurrentItem, Artikal)
        If redliste Is Nothing Then Exit Sub

        Dim art As Artikal
        art = DajArtikalPoSifri(PrijavljenaProdavnica, redliste.Sifra)
        If art.Sifra > 0 Then
            If art.Cena = 0 Then
                txtSifraArtikla.Text = art.Sifra
                TxtNazivArtikla.Text = art.NazivSrpski
                txtJM.Text = art.JedinicaMere
                txtKolicina.Text = "1.00"
                TxtCena.Text = FormatNumber(art.Cena, 2,, TriState.False)
                TxtRabat.Text = "0.00"
                TxtIznos.Text = FormatNumber(art.Cena, 2,, TriState.False)
                txtKolicina.Focus()
                txtKolicina.SelectAll()
            ElseIf art.Cena = 1 And Cena1Din = False Then
                txtSifraArtikla.Text = art.Sifra
                TxtNazivArtikla.Text = art.NazivSrpski
                txtJM.Text = art.JedinicaMere
                txtKolicina.Text = "1.00"
                TxtCena.Text = FormatNumber(art.Cena, 2,, TriState.False)
                TxtRabat.Text = "0.00"
                TxtIznos.Text = FormatNumber(art.Cena, 2,, TriState.False)
                txtKolicina.Focus()
                txtKolicina.SelectAll()
            ElseIf art.Cena = 1 And Cena1Din = True Then
                Dim resp As New Response
                resp = SnimiStavku(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text, art.Sifra, art.NazivSrpski,
                                             art.JedinicaMere, art.TipPoreskeStope, art.Cena, 1, 0, art.Cena, art.Cena, Now, False)
                resp = SnimiFiskalniRacun()
                If resp.Status = "OK" Then
                    Dim stavke As List(Of FiskalniRacunStavka) = DajFRStavkeZaBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text)
                    DajStavkeZaGrid(stavke)
                    DajSume()
                    Displej.BrisiDisplej()
                    Displej.PisiPrviRed(art.NazivSrpski)
                    Displej.PisiDrugiRed("KOLICINA: " & 1)
                    Displej.PisiTreciRed("CENA: " & FormatNumber(art.Cena, 2,,, TriState.False))
                    Displej.PisiCetvrtiRed("IZNOS: " & TxtUkupno.Text)
                Else
                    MsgBox(resp.Message)
                End If
                txtSifraArtikla.Text = ""
                txtSifraArtikla.Focus()
            Else
                Dim resp As New Response
                resp = SnimiStavku(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text, art.Sifra, art.NazivSrpski,
                                             art.JedinicaMere, art.TipPoreskeStope, art.Cena, 1, 0, art.Cena, art.Cena, Now, False)
                resp = SnimiFiskalniRacun()
                If resp.Status = "OK" Then
                    Dim stavke As List(Of FiskalniRacunStavka) = DajFRStavkeZaBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text)
                    DajStavkeZaGrid(stavke)
                    DajSume()
                    Displej.BrisiDisplej()
                    Displej.PisiPrviRed(art.NazivSrpski)
                    Displej.PisiDrugiRed("KOLICINA: " & 1)
                    Displej.PisiTreciRed("CENA: " & FormatNumber(art.Cena, 2,,, TriState.False))
                    Displej.PisiCetvrtiRed("IZNOS: " & TxtUkupno.Text)
                Else
                    MsgBox(resp.Message)
                End If
                txtSifraArtikla.Text = ""
                txtSifraArtikla.Focus()
            End If
        End If
        GrdListaStavki.Visibility = Visibility.Hidden
    End Sub

    Private Sub TxtCena_KeyDown(sender As Object, e As KeyEventArgs) Handles TxtCena.KeyDown

        If e.Key = Key.Enter Or e.Key = Key.Escape Then

            If ProveraPoljaArtikla() = True Then Exit Sub

            txtKolicina.Text = FormatNumber(txtKolicina.Text, 3,,, TriState.False)
            TxtCena.Text = FormatNumber(TxtCena.Text, 2,,, TriState.False)
            TxtRabat.Text = FormatNumber(TxtRabat.Text, 2,,, TriState.False)
            TxtIznos.Text = FormatNumber(txtKolicina.Text * TxtCena.Text, 2,,, TriState.False)

            If IsNumeric(txtBroj.Text) = False Then DajNoviBrojFiskalnog()

            Dim art As New Artikal
            art = DajArtikalPoSifri(PrijavljenaProdavnica, txtSifraArtikla.Text)

            Dim resp As New Response
            resp = SnimiStavku(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text, txtSifraArtikla.Text, TxtNazivArtikla.Text,
                                     txtJM.Text, art.TipPoreskeStope, TxtCena.Text, txtKolicina.Text, TxtRabat.Text, TxtCena.Text, TxtIznos.Text, Now, False)

            Dim resp1 As Response = SnimiFiskalniRacun()
            If resp1.Status <> "OK" Then
                MsgBox(resp1.Message)
            Else
                If resp.Status = "OK" Then
                    Dim stavke As List(Of FiskalniRacunStavka) = DajFRStavkeZaBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text)
                    DajStavkeZaGrid(stavke)
                    DajSume()

                    Displej.BrisiDisplej()
                    Displej.PisiPrviRed(TxtNazivArtikla.Text)
                    Displej.PisiDrugiRed("KOLICINA: " & FormatNumber(txtKolicina.Text, 2,,, TriState.False))
                    Displej.PisiTreciRed("CENA: " & FormatNumber(TxtCena.Text, 2,,, TriState.False))
                    Displej.PisiCetvrtiRed("IZNOS: " & TxtUkupno.Text)
                Else
                    MsgBox(resp.Message)
                End If
            End If

            BrisiPolja()

            Dim lastIndex = GrdStavke.Items.Count - 1
            GrdStavke.ScrollIntoView(GrdStavke.Items(lastIndex))

            txtSifraArtikla.Focus()

        End If
    End Sub

    Private Sub txtKolicina_PreviewKeyDown(sender As Object, e As KeyEventArgs)

        If e.Key = Key.Enter Then
            e.Handled = True
            TxtCena.Focus()
            TxtCena.SelectAll()
        End If
    End Sub

    Private Sub TxtRabatNaCeoRacun_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If e.Key = Key.Enter And IsNumeric(TxtRabatNaCeoRacun.Text) Then
            If chkFiskalizovano.IsChecked Then
                MsgBox(Recnik.DajRec("Račun je fiskalizovan!", Kineski), MsgBoxStyle.Exclamation)
                TxtRabatNaCeoRacun.Text = "0.00"
                Exit Sub
            End If
            For n = 0 To GrdStavke.Items.Count - 1
                Dim red As FiskalniRacunStavka = TryCast(GrdStavke.Items(n), FiskalniRacunStavka)
                Dim Cena As Double = red.Cena
                red.Rabat = TxtRabatNaCeoRacun.Text

                If TxtRabatNaCeoRacun.Text > 0 Then
                    Dim Rabat As Double = red.Cena * (TxtRabatNaCeoRacun.Text / 100)
                    red.ProdajnaCena = Cena - Rabat
                Else
                    red.ProdajnaCena = Cena
                End If

                red.Iznos = red.Kolicina * red.ProdajnaCena

                Dim resp As New Response
                resp = UpdateStavke(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text, red.SifraArtikla, red.Kolicina,
                                              red.Rabat, Cena, red.ProdajnaCena, red.Iznos, red.Rbr)

                ReSetujBekapMarkerFRStavka(red)
                Application.ApiSender.Enqueue(red)

                If resp.Status = "OK" Then
                    'Dim stavke As List(Of FiskalniRacunStavka) = DajFRStavkeZaBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text)
                    'DajStavkeZaGrid(stavke)
                    'DajSume()
                Else
                    MsgBox(resp.Message)
                End If

                DajSume()
                Displej.BrisiDisplej()
                Displej.PisiPrviRed("Popust na ceo racun:")
                Displej.PisiDrugiRed(TxtRabatNaCeoRacun.Text & "%")
                Displej.PisiCetvrtiRed("IZNOS: " & TxtUkupno.Text)
                'GrdStavke.SelectedItems.Clear()
            Next

            Dim stavke As List(Of FiskalniRacunStavka) = DajFRStavkeZaBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text)
            DajStavkeZaGrid(stavke)
            DajSume()

            TxtRabatNaCeoRacun.Text = 0
            txtSifraArtikla.Focus()

        End If
    End Sub

    Private Sub TxtVaucer_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If e.Key = Key.Enter And IsNumeric(TxtVaucer.Text) And IsNumeric(TxtUkupno.Text) Then
            If chkFiskalizovano.IsChecked Then
                MsgBox(Recnik.DajRec("Račun je fiskalizovan!", Kineski), MsgBoxStyle.Exclamation)
                TxtVaucer.Text = "0.00"
                Exit Sub
            End If
            Dim rabatVaucer As Double = (TxtVaucer.Text / TxtUkupno.Text) * 100

            For n = 0 To GrdStavke.Items.Count - 1
                Dim red As FiskalniRacunStavka = TryCast(GrdStavke.Items(n), FiskalniRacunStavka)
                Dim Cena As Double = red.Cena
                red.Rabat = rabatVaucer

                If rabatVaucer > 0 Then
                    Dim Rabat As Double = red.Cena * (rabatVaucer / 100)
                    red.ProdajnaCena = Cena - Rabat
                Else
                    red.ProdajnaCena = Cena
                End If

                red.Iznos = red.Kolicina * red.ProdajnaCena

                Dim resp As New Response
                resp = UpdateStavke(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text, red.SifraArtikla, red.Kolicina,
                                              red.Rabat, Cena, red.ProdajnaCena, red.Iznos, red.Rbr)

                ReSetujBekapMarkerFRStavka(red)
                Application.ApiSender.Enqueue(red)

                If resp.Status = "OK" Then
                    'Dim stavke As List(Of FiskalniRacunStavka) = DajFRStavkeZaBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text)
                    'DajStavkeZaGrid(stavke)
                    'DajSume()
                Else
                    MsgBox(resp.Message)
                End If

                DajSume()
                Displej.BrisiDisplej()
                Displej.PisiPrviRed("Popust na ceo racun:")
                Displej.PisiDrugiRed(FormatNumber(rabatVaucer, 2) & "% " & TxtVaucer.Text & "DIN")
                Displej.PisiCetvrtiRed("IZNOS: " & TxtUkupno.Text)
                'GrdStavke.SelectedItems.Clear()
            Next

            Dim stavke As List(Of FiskalniRacunStavka) = DajFRStavkeZaBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text)
            DajStavkeZaGrid(stavke)
            DajSume()

            TxtRabatNaCeoRacun.Text = 0
            txtSifraArtikla.Focus()
        End If
    End Sub

    Async Sub SnimiNoveArtikle()
        Dim nArtikli As List(Of Artikal)
        Dim Greska As String = ""

        nArtikli = Await DajNoveArtikle(PrijavljenaProdavnica, PrijavljenaKasaSifra)

        If nArtikli.Count > 10 Then
            TxtMsg.Text = Recnik.DajRec("Novi artikli se unose...", Kineski)
        End If

        PgbMain1.Visibility = Visibility.Visible
        PgbMain1.Minimum = 0
        PgbMain1.Maximum = nArtikli.Count

        For Each art As Artikal In nArtikli
            SnimiArtikal(art)
            ArtikliStavke.Add(art)
            Dim nArt As List(Of Artikal) = New List(Of Artikal) From {art}
            Await PotvrdaNovihArtikalaZaKasu(nArt, PrijavljenaProdavnica, PrijavljenaKasaSifra)
            If PgbMain1.Value < PgbMain1.Maximum - 1 Then PgbMain1.Value += 1
            'Thread.Sleep(10)
        Next

        If Greska = "" Then
            If nArtikli.Count = 0 Then
                TxtMsg.Text = Recnik.DajRec("Nema novih artikala", Kineski)
            Else
                TxtMsg.Text = Recnik.DajRec("Uneti novi artikli", Kineski)
            End If
        End If

        PgbMain1.Visibility = Visibility.Hidden
    End Sub

    Public Async Sub ArtikliZaBrisanje()
        Dim bArtikli As List(Of Long)
        bArtikli = Await DajArtikleZaBrisanjeAsync(PrijavljenaKasaSifra)
        Dim Greska As String = ""

        If bArtikli.Count > 10 Then
            TxtMsg.Text = Recnik.DajRec("Artikli za brisanje...", Kineski)
        End If

        PgbMain1.Visibility = Visibility.Visible
        PgbMain1.Minimum = 0
        PgbMain1.Maximum = bArtikli.Count

        For Each art As Long In bArtikli
            BrisiArtikal(art)
            Await PotvrdaObrisanogArtiklaZaKasu(art, PrijavljenaKasaSifra)
            If PgbMain1.Value < PgbMain1.Maximum - 1 Then PgbMain1.Value += 1
            'Thread.Sleep(10)
        Next

        If Greska = "" Then
            If bArtikli.Count = 0 Then
                TxtMsg.Text = Recnik.DajRec("Nema artikala za brisanje", Kineski)
            Else
                TxtMsg.Text = Recnik.DajRec("Uneti artikli za brisanje", Kineski)
            End If
        End If

        PgbMain1.Visibility = Visibility.Hidden
    End Sub

    Async Sub SnimiNovePrevode()
        Dim nPrevodi As List(Of Translated)
        Dim Greska As String = ""

        nPrevodi = Await DajNovePrevode(PrijavljenaProdavnica, PrijavljenaKasaSifra)

        If nPrevodi.Count > 10 Then
            TxtMsg2.Text = Recnik.DajRec("Novi prevodi se unose...", Kineski)
        End If

        PgbMain.Visibility = Visibility.Visible
        PgbMain.Minimum = 0
        PgbMain.Maximum = 100
        Dim x = 100.0 / nPrevodi.Count

        For Each art As Translated In nPrevodi
            Await SnimiPrevod(art.Srpski, art.Kineski)
            Recnik.Prevodi.Add(art)
            Dim nArt As List(Of Translated) = New List(Of Translated) From {art}
            Await PotvrdaNovihPrevodaZaKasu(nArt, PrijavljenaProdavnica, PrijavljenaKasaSifra)
            If PgbMain.Value < PgbMain.Maximum - x Then PgbMain.Value += x
        Next

        If Greska = "" Then
            If nPrevodi.Count = 0 Then
                TxtMsg2.Text = Recnik.DajRec("Nema novih prevoda", Kineski)
            Else

                TxtMsg2.Text = Recnik.DajRec("Uneti novi prevodi", Kineski)
            End If

        End If

        PgbMain.Visibility = Visibility.Hidden
    End Sub

    Sub BekapZaostalihRacuna()
        RacuniZaBekap = DajZaostaleRacuneZaBekap()

        For Each fracun As FiskalniRacun In RacuniZaBekap
            Application.ApiSender.Enqueue(fracun)
        Next

        StavkeZaBekap = DajZaostaleStavkeZaBekap()
        For Each stavka As FiskalniRacunStavka In StavkeZaBekap
            Application.ApiSender.Enqueue(stavka)
        Next

    End Sub

    Sub BekapZaostalihVrstaPlacanja()
        VrstePlacanjaZaFR = DajZaostaleVPZaBekap()

        For Each vp As VrstePlacanjaFR In VrstePlacanjaZaFR
            Application.ApiSender.Enqueue(vp)
        Next
    End Sub

    Sub BekapZaostalihPFRBrojeva()
        PFRBrojevi = DajZaostalePFRBrojeveZaBekap()


        For Each sf As Suf In PFRBrojevi
            Application.ApiSender.Enqueue(sf)
        Next
    End Sub

    Public Sub LogMsg(msg As String)
        TxtSistem.Text = msg

    End Sub

    Public Sub ProveriIKreirajTabelu()
        Veza.Open()

        Dim createTableSQL As String = "IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'FiskalniRacunPFR' AND schema_id = SCHEMA_ID('dbo'))
            BEGIN
                CREATE TABLE [dbo].[FiskalniRacunPFR](
	                        [Prodavnica] [int] NULL,
	                        [Kasa] [int] NULL,
	                        [Broj] [int] NULL,
	                        [field] [nvarchar](250) NULL,
	                        [error] [nvarchar](250) NULL,
	                        [InvoiceNumber] [nvarchar](50) NULL,
	                        [sdcDateTime] [nvarchar](50) NULL,
	                        [invoiceCounter] [nvarchar](50) NULL,
	                        [verificationUrl] [nvarchar](max) NULL,
	                        [Status] [nvarchar](50) NULL,
	                        [Iznos] [decimal](10, 2) NULL,
                            [Refundacija] [bit] NULL,
	                        [Bekap] [bit] NULL)
            END"

        Using command As New SqlCommand(createTableSQL, Veza)
            command.ExecuteNonQuery()
        End Using

        Dim createTableSQLKupci As String = "IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'SifarnikKomitenti' AND schema_id = SCHEMA_ID('dbo'))
            BEGIN
                CREATE TABLE [dbo].[SifarnikKomitenti](
	                        [Prodavnica] [int] NULL,
	                        [Sifra] [int] NULL,
	                        [Naziv] [nvarchar](250) NULL,
	                        [Adresa] [nvarchar](250) NULL,
	                        [Mesto] [nvarchar](250) NULL,
	                        [PIB] [nvarchar](50) NULL,
                            [StatusKupac] [bit] NULL,
                            [StatusDobavljac] [bit] NULL,
                            [Pasivan] [bit] NULL,
	                        [Bekap] [bit] NULL)
            END"

        Using command As New SqlCommand(createTableSQLKupci, Veza)
            command.ExecuteNonQuery()
        End Using

        Dim createTableKasiri As String = "IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'SifarnikKasira' AND schema_id = SCHEMA_ID('dbo'))
            BEGIN
                CREATE TABLE [dbo].[SifarnikKasira](
	                        [Prodavnica] [int] NULL,
	                        [Sifra] [int] NULL,
	                        [Ime] [nvarchar](100) NULL,
	                        [Lozinka] [nvarchar](20) NULL,
	                        [Pasivan] [bit] NULL)
            END"

        Using command As New SqlCommand(createTableKasiri, Veza)
            command.ExecuteNonQuery()
        End Using

        Dim kreirajKolonu As String = "IF NOT EXISTS ( SELECT 1 FROM sys.columns c INNER JOIN sys.tables t ON c.object_id = t.object_id
								INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
								WHERE t.name = 'FiskalniRacun'
								AND s.name = 'dbo'
								AND c.name = 'Kasir' )
                BEGIN
								ALTER TABLE [dbo].[FiskalniRacun]
								ADD [Kasir] INT NULL DEFAULT (0);

                                UPDATE [dbo].[FiskalniRacun]
                                SET [Kasir] = 0
                                WHERE [Kasir] IS NULL;
								END"

        Using command As New SqlCommand(kreirajKolonu, Veza)
            command.ExecuteNonQuery()
        End Using

        'indeksiranje tabela
        Dim IndexSifarnikArtikli As String = "IF NOT EXISTS (SELECT 1 FROM sys.indexes i INNER JOIN sys.index_columns ic 
                                ON i.object_id = ic.object_id AND i.index_id = ic.index_id 
                                INNER JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id 
                                WHERE i.object_id = OBJECT_ID('dbo.SifarnikArtikli') AND ic.key_ordinal = 1 AND c.name = 'Sifra') 
                BEGIN 
                                CREATE NONCLUSTERED INDEX SifarnikArtikli_Sifra 
                                ON dbo.SifarnikArtikli (Sifra)
                                END"

        Using command As New SqlCommand(IndexSifarnikArtikli, Veza)
            command.ExecuteNonQuery()
        End Using

        Dim IndexFiskalniRacun As String = "IF NOT EXISTS (SELECT 1 FROM sys.indexes i INNER JOIN sys.index_columns ic 
                                ON i.object_id = ic.object_id AND i.index_id = ic.index_id 
                                INNER JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id 
                                WHERE i.object_id = OBJECT_ID('dbo.FiskalniRacun') AND ic.key_ordinal = 1 AND c.name = 'Broj') 
                BEGIN 
                                CREATE NONCLUSTERED INDEX FiskalniRacun_Broj 
                                ON dbo.FiskalniRacun (Broj)
                                END"

        Using command As New SqlCommand(IndexFiskalniRacun, Veza)
            command.ExecuteNonQuery()
        End Using

        Dim IndexFiskalniRacunStavkeBroj As String = "IF NOT EXISTS (SELECT 1 FROM sys.indexes i INNER JOIN sys.index_columns ic 
                                ON i.object_id = ic.object_id AND i.index_id = ic.index_id 
                                INNER JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id 
                                WHERE i.object_id = OBJECT_ID('dbo.FiskalniRacunStavke') AND ic.key_ordinal = 1 AND c.name = 'Broj') 
                BEGIN 
                                CREATE NONCLUSTERED INDEX FiskalniRacunStavke_Broj 
                                ON dbo.FiskalniRacunStavke (Broj)
                                END"

        Using command As New SqlCommand(IndexFiskalniRacunStavkeBroj, Veza)
            command.ExecuteNonQuery()
        End Using

        Dim IndexFiskalniRacunStavkeSifra As String = "IF NOT EXISTS (SELECT 1 FROM sys.indexes i INNER JOIN sys.index_columns ic 
                                ON i.object_id = ic.object_id AND i.index_id = ic.index_id 
                                INNER JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id 
                                WHERE i.object_id = OBJECT_ID('dbo.FiskalniRacunStavke') AND ic.key_ordinal = 1 AND c.name = 'SifraArtikla') 
                BEGIN 
                                CREATE NONCLUSTERED INDEX FiskalniRacunStavke_SifraArtikla 
                                ON dbo.FiskalniRacunStavke (SifraArtikla)
                                END"

        Using command As New SqlCommand(IndexFiskalniRacunStavkeSifra, Veza)
            command.ExecuteNonQuery()
        End Using

        Veza.Close()
    End Sub

    Async Sub SnimiNoveKasire()
        Dim nKasiri As List(Of Kasir)
        Dim Greska As String = ""

        nKasiri = Await DajNoveKasire()

        If nKasiri.Count > 10 Then
            TxtMsg.Text = Recnik.DajRec("Novi kasiri se unose...", Kineski)
        End If

        PgbMain1.Visibility = Visibility.Visible
        PgbMain1.Minimum = 0
        PgbMain1.Maximum = nKasiri.Count

        For Each kasir As Kasir In nKasiri
            SnimiKasira(kasir)
            Dim nKas As List(Of Kasir) = New List(Of Kasir) From {kasir}
            Await PotvrdaKasiraZaKasu(PrijavljenaProdavnica, PrijavljenaKasaSifra, kasir.Sifra)
            If PgbMain1.Value < PgbMain1.Maximum - 1 Then PgbMain1.Value += 1
            'Thread.Sleep(10)
        Next

        If Greska = "" Then
            If nKasiri.Count = 0 Then
                TxtMsg.Text = Recnik.DajRec("Nema novih kasira", Kineski)
            Else
                TxtMsg.Text = Recnik.DajRec("Uneti novi kasiri", Kineski)
            End If
        End If

        PgbMain1.Visibility = Visibility.Hidden
    End Sub

#End Region


#Region "TASTERI"
    Private Sub cmdNovi_Click(sender As Object, e As RoutedEventArgs) Handles cmdNovi.Click
        DajNoviBrojFiskalnog()
        txtDatum.Text = Format(Now, "dd.MM.yyyy")
        GrdStavke.ItemsSource = Nothing
        BrisiPolja()
        DajSume()
        txtSifraArtikla.Focus()
    End Sub

    Private Sub CmdBrisiSelektovanuStavku_Click(sender As Object, e As RoutedEventArgs) Handles CmdBrisiSelektovanuStavku.Click

        Dim fracun As FiskalniRacun = DajFRacunZaBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text)
        If fracun.Fiskalizovano = True Then
            MsgBox(Recnik.DajRec("Račun je fiskalizovan!", Kineski), MsgBoxStyle.Exclamation)
            txtSifraArtikla.Text = ""
            txtSifraArtikla.Focus()
            Exit Sub
        End If

        Dim red As FiskalniRacunStavka = TryCast(GrdStavke.SelectedItem, FiskalniRacunStavka)
        If red Is Nothing Then
            MsgBox(Recnik.DajRec("Nije selektovana stavka!", Kineski), MsgBoxStyle.Exclamation)
            Exit Sub
        End If

        Dim resp As New Response
        resp = UpdateBrisanjeFRStavke(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text, Parametri.Rbr)


        If resp.Status = "OK" Then
            Dim stavke As List(Of FiskalniRacunStavka) = DajFRStavkeZaBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text)
            DajStavkeZaGrid(stavke)
            DajSume()

            red.Brisanje = True
            ReSetujBekapMarkerFRStavka(red)
            Application.ApiSender.Enqueue(red)

            Dim PoslednjaStavka As New FiskalniRacunStavka

            If stavke.Count > 0 Then
                PoslednjaStavka = stavke(stavke.Count - 1)

                Displej.BrisiDisplej()
                Displej.PisiPrviRed(PoslednjaStavka.NazivArtikla)
                Displej.PisiDrugiRed("KOLICINA: " & FormatNumber(PoslednjaStavka.Kolicina, 2,,, TriState.False))
                Displej.PisiTreciRed("CENA: " & FormatNumber(PoslednjaStavka.ProdajnaCena, 2,,, TriState.False))
                Displej.PisiCetvrtiRed("IZNOS: " & TxtUkupno.Text)
            Else
                Displej.BrisiDisplej()
            End If

            txtSifraArtikla.Text = ""
            txtSifraArtikla.Focus()
        Else
            MsgBox(resp.Message)
        End If

    End Sub
    Private Sub CmdBrisiPoslednjuStavku_Click(sender As Object, e As EventArgs) Handles CmdBrisiPoslednjuStavku.Click

        Dim fracun As FiskalniRacun = DajFRacunZaBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text)
        If fracun.Fiskalizovano = True Then
            MsgBox(Recnik.DajRec("Račun je fiskalizovan!", Kineski), MsgBoxStyle.Exclamation)
            txtSifraArtikla.Text = ""
            txtSifraArtikla.Focus()
            Exit Sub
        End If

        Dim stavke As List(Of FiskalniRacunStavka) = DajFRStavkeZaBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text)

        If stavke.Count = 0 Then Exit Sub

        stavke.OrderBy(Function(x) x.Rbr)

        Dim PoslednjaStavka As New FiskalniRacunStavka
        PoslednjaStavka = stavke(stavke.Count - 1)

        Dim resp As New Response
        resp = UpdateBrisanjeFRStavke(PoslednjaStavka.Prodavnica, PoslednjaStavka.Kasa, PoslednjaStavka.Broj, PoslednjaStavka.Rbr)


        If resp.Status = "OK" Then
            PoslednjaStavka.Brisanje = True
            ReSetujBekapMarkerFRStavka(PoslednjaStavka)
            Application.ApiSender.Enqueue(PoslednjaStavka)

            stavke = DajFRStavkeZaBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text)
            DajStavkeZaGrid(stavke)
            DajSume()

            If stavke.Count > 0 Then
                PoslednjaStavka = stavke(stavke.Count - 1)

                Displej.BrisiDisplej()
                Displej.PisiPrviRed(PoslednjaStavka.NazivArtikla)
                Displej.PisiDrugiRed("KOLICINA: " & FormatNumber(PoslednjaStavka.Kolicina, 2,,, TriState.False))
                Displej.PisiTreciRed("CENA: " & FormatNumber(PoslednjaStavka.ProdajnaCena, 2,,, TriState.False))
                Displej.PisiCetvrtiRed("IZNOS: " & TxtUkupno.Text)
            Else
                Displej.BrisiDisplej()
            End If

            txtSifraArtikla.Text = ""
            txtSifraArtikla.Focus()
        Else
            MsgBox(resp.Message)
        End If

    End Sub
    Private Sub CmdBrisiSveStavke_Click(sender As Object, e As EventArgs) Handles CmdBrisiSveStavke.Click

        Dim fracun As FiskalniRacun = DajFRacunZaBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text)
        If fracun.Fiskalizovano = True Then
            MsgBox(Recnik.DajRec("Račun je fiskalizovan!", Kineski), MsgBoxStyle.Exclamation)
            txtSifraArtikla.Text = ""
            txtSifraArtikla.Focus()
            Exit Sub
        End If

        If MsgBox(Recnik.DajRec("Brisanje svih stavki?", Kineski), vbQuestion + vbYesNo, "FISKALNI RAČUN") = vbNo Then
            Mouse.OverrideCursor = Nothing
            Exit Sub
        End If

        Dim resp As New Response
        resp = UpdateBrisanjeSveFRStavke(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text)

        If resp.Status = "OK" Then
            Dim stavke As List(Of FiskalniRacunStavka) = DajFRStavkeZaBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text)

            For Each stavka As FiskalniRacunStavka In fracun.Stavke
                stavka.Brisanje = True
                ReSetujBekapMarkerFRStavka(stavka)
                Application.ApiSender.Enqueue(stavka)
            Next

            DajStavkeZaGrid(stavke)
            DajSume()

            Displej.BrisiDisplej()

            txtSifraArtikla.Text = ""
            txtSifraArtikla.Focus()
        Else
            MsgBox(resp.Message)
        End If

        DajNefiskalizovaneRacune(Now)

    End Sub

    Private Sub CmdDnevniPromet_Click(sender As Object, e As RoutedEventArgs)
        If GrdDnevniPromet.Visibility = Visibility.Hidden Then
            Dim Dpromet As List(Of DnevniPromet) = DajDnevniPromet(PrijavljenaProdavnica, PrijavljenaKasaSifra, Format(CDate(txtDatum.Text), "yyyy-MM-dd"))

            GrdDnevniPromet.Visibility = Visibility.Visible
            GrdDnevniPromet.ItemsSource = Dpromet

            'With GrdDnevniPromet.Columns("Naziv")
            '    .CellStyle.Setters.Add(New Setter(TextBlock.TextAlignmentProperty, TextAlignment.Right))
            '    .Header = Recnik.DajRec("Vrsta plaćanja", Kineski)
            '    .Width = 160
            '    .IsReadOnly = False
            'End With
            'With GrdStavke.Columns("Iznos")
            '    .CellStyle.Setters.Add(New Setter(TextBlock.TextAlignmentProperty, TextAlignment.Right))
            '    .Header = Recnik.DajRec("Iznos", Kineski)
            '    .Width = 150
            '    .IsReadOnly = True
            'End With
            'Dim iznos As DataGridTextColumn = GrdStavke.Columns("Iznos")
            'iznos.Binding = New Binding("Iznos") With {
            '.StringFormat = "###,###0.000"
            '}
        Else
            GrdDnevniPromet.Visibility = Visibility.Hidden
        End If
    End Sub

    Private Sub CmdPredhodniFR_Click(sender As Object, e As EventArgs) Handles CmdPredhodniFR.Click
        If IsNumeric(txtBroj.Text) Then
            Parametri.Broj = CLng(txtBroj.Text) - 1
            Dim fracun As FiskalniRacun = DajFRacunZaBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra, Parametri.Broj)

            If fracun.Broj = 0 Then Exit Sub

            DajStavkeZaGrid(fracun.Stavke)
            DajSume()

            txtBroj.Text = fracun.Broj
            chkFiskalizovano.IsChecked = fracun.Fiskalizovano
            TxtUkupno.Text = FormatNumber(fracun.Iznos, 2,,, TriState.True)
            txtDatum.Text = Format(CDate(fracun.Datum), "dd.MM.yyyy")

        End If

    End Sub
    Private Sub CmdSledeciFR_Click(sender As Object, e As EventArgs) Handles CmdSledeciFR.Click

        If IsNumeric(txtBroj.Text) Then
            Parametri.Broj = CLng(txtBroj.Text) + 1
            Dim fracun As FiskalniRacun = DajFRacunZaBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra, Parametri.Broj)

            If fracun.Broj = 0 Then
                DajNoviBrojFiskalnog()
                GrdStavke.ItemsSource = Nothing
                BrisiPolja()
                DajSume()
                txtSifraArtikla.Focus()
                Exit Sub
            End If

            DajStavkeZaGrid(fracun.Stavke)
            DajSume()

            txtBroj.Text = fracun.Broj
            chkFiskalizovano.IsChecked = fracun.Fiskalizovano
            TxtUkupno.Text = FormatNumber(fracun.Iznos, 2,,, TriState.True)
            txtDatum.Text = Format(CDate(fracun.Datum), "dd.MM.yyyy")

        End If

    End Sub
    'Private Sub CmdNefiskalizovani_Click(sender As Object, e As EventArgs) Handles cmdNefiskalizovani.Click

    '    DajNefiskalizovaneRacune(Now)

    '    'If GrdFiskalniRacuni.Visibility = Visibility.Visible Then
    '    '    GrdFiskalniRacuni.Visibility = Visibility.Hidden
    '    'Else
    '    '    GrdFiskalniRacuni.Visibility = Visibility.Visible

    '    'End If

    'End Sub
    Private Sub cmdNefiskalizovani_Click(sender As Object, e As RoutedEventArgs)
        DajNefiskalizovaneRacune(Now)

        If GrdFiskalniRacuni.Visibility = Visibility.Visible Then
            GrdFiskalniRacuni.Visibility = Visibility.Hidden
            lblSumaNefiskalizovani.Visibility = Visibility.Hidden
        Else
            GrdFiskalniRacuni.Visibility = Visibility.Visible
            lblSumaNefiskalizovani.Visibility = Visibility.Hidden

        End If
    End Sub
    Private Sub cmdNefiskalizovaniSuma_Click(sender As Object, e As RoutedEventArgs)
        Dim lozinka As String = ""

        If GrdFiskalniRacuni.Visibility = Visibility.Visible Then
            GrdFiskalniRacuni.Visibility = Visibility.Hidden
            lblSumaNefiskalizovani.Visibility = Visibility.Hidden
        Else
            lozinka = InputBox(Recnik.DajRec("Lozinka:", Kineski), Recnik.DajRec("_fiskalizovani računi", Kineski), "")

            If lozinka = LozinkaSumaNefiskalizovani Then
                DajNefiskalizovaneRacune(Now)
                If GrdFiskalniRacuni.Visibility = Visibility.Visible Then
                    GrdFiskalniRacuni.Visibility = Visibility.Hidden
                    lblSumaNefiskalizovani.Visibility = Visibility.Hidden
                Else
                    GrdFiskalniRacuni.Visibility = Visibility.Visible
                    lblSumaNefiskalizovani.Visibility = Visibility.Visible
                End If
            ElseIf lozinka <> "" Then
                MsgBox(Recnik.DajRec("Pogrešna lozinka!", Kineski), MsgBoxStyle.Exclamation)
            End If
        End If

    End Sub
    Private Async Sub CmdKrajDanaPOS_Click(sender As Object, e As RoutedEventArgs)
        If POSUredjajPrikljucen Then
            Dim _ecr As IngenicoEcrClient
            _ecr = New IngenicoEcrClient(IPAdresaPOS, PortPOS)

            Dim cmd As String = "<STX><STX>000000000030100<FS>1<FS><FS>+0<FS>941<FS><FS><FS><FS><FS><FS><FS><FS><FS><FS><FS>00<FS><FS><FS><FS><FS><FS><FS><FS><ETX>"

            Await _ecr.SendAndReceiveAsync(cmd)
            '    Dim _ecr As New EcrTcpClient()
            '    Await _ecr.ConnectAsync(IPAdresaPOS, PortPOS)

            '    Dim sJson As EcrRequestRoot = New EcrRequestRoot

            '    sJson.header = New Header With {.length = 0, .hash = "", .version = "02"}
            '    sJson.request = New Request With {
            '    .financial = New Financial With {
            '        .transaction = "settlement",
            '        .useIntermediateMessages = True
            '    }
            '}

            '    Await _ecr.SendAsync(sJson)
            '    _ecr.Disconnect()
        End If
    End Sub
    Private Sub cmdFiskalizacija_Click(sender As Object, e As RoutedEventArgs)

        If ProveraStavki() = False Then
            If txtSifraArtikla.Text = "" And GrdStavke.Items.Count > 0 Then
                Parametri.BrojFiskalnogRacuna = txtBroj.Text
                Parametri.IznosFiskalnogRacuna = TxtUkupno.Text
                Parametri.DatumFiskalnogRacuna = txtDatum.Text

                Dim FrmF As New winFiskalizacija
                'FrmF.Topmost = True
                Parametri.OdustaniOdFiskalizacije = False
                FrmF.ShowDialog()

                If Parametri.OdustaniOdFiskalizacije = False Then
                    DajNoviBrojFiskalnog()
                    DajNefiskalizovaneRacune(Now)
                    GrdStavke.ItemsSource = Nothing
                End If
                DajSume()
                txtSifraArtikla.Focus()
            End If
        Else
            MsgBox(Recnik.DajRec("Stavke nisu pravilno popunjene!", Kineski), MsgBoxStyle.Exclamation)
        End If

    End Sub


    Private Sub CmdAnyDesk_Click(sender As Object, e As RoutedEventArgs)

        Process.Start(AnyDeskPath)

    End Sub

    Private Sub CmdRefundacija_Click(sender As Object, e As RoutedEventArgs)

        Dim FrmR As New winRefundacija
        FrmR.ShowDialog()

        If IsNumeric(Parametri.RefundacijaBrojFiskalnogRacuna) And Parametri.RefundacijaBrojFiskalnogRacuna > 0 Then

            'Dim fracun As FiskalniRacun = DajFRacunZaBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra, Parametri.RefundacijaBrojFiskalnogRacuna)

            DajNoviBrojFiskalnog()
            BrisiPolja()

            Dim respSR As New Response
            respSR = SnimiStavkeRefundacija(PrijavljenaProdavnica, PrijavljenaKasaSifra, Parametri.RefundacijaBrojFiskalnogRacuna, txtBroj.Text)
            Dim resp As New Response
            resp = SnimiFiskalniRacun()
            Dim respR As New Response
            respR = UpdatePFR(PrijavljenaProdavnica, PrijavljenaKasaSifra, Parametri.RefundacijaBrojFiskalnogRacuna)

            If resp.Status = "OK" And respSR.Status = "OK" Then
                Dim stavke As List(Of FiskalniRacunStavka) = DajFRStavkeZaBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text)
                DajStavkeZaGrid(stavke)
                DajSume()
                Displej.BrisiDisplej()
                Displej.PisiPrviRed("REFUNDACIJA")
                Displej.PisiCetvrtiRed("IZNOS: " & TxtUkupno.Text)
            Else
                MsgBox(resp.Message & vbCrLf & respSR.Message)
            End If

            Parametri.Refundacija = True
        End If

    End Sub

    Private Sub CmdPredracun_Click(sender As Object, e As RoutedEventArgs)

        Dim FrmP As New winPredracun
        FrmP.ShowDialog()

        If IsNumeric(Parametri.PredracunBrojFiskalnogRacuna) And Parametri.PredracunBrojFiskalnogRacuna > 0 Then

            Dim predracun As FiskalniRacun = DajFRacunZaBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra, Parametri.PredracunBrojFiskalnogRacuna)

            DajNoviBrojFiskalnog()
            BrisiPolja()

            Dim respSP As New Response
            respSP = SnimiStavkePredracun(PrijavljenaProdavnica, PrijavljenaKasaSifra, Parametri.PredracunBrojFiskalnogRacuna, txtBroj.Text)
            Dim resp As New Response
            resp = SnimiFiskalniRacun(predracun.VrstaIdentifikacije, predracun.Identifikacija)
            Parametri.PredracunNoviBroj = txtBroj.Text
            Dim respR As New Response
            respR = UpdatePFR(PrijavljenaProdavnica, PrijavljenaKasaSifra, Parametri.PredracunBrojFiskalnogRacuna)

            If resp.Status = "OK" And respSP.Status = "OK" Then
                Dim stavke As List(Of FiskalniRacunStavka) = DajFRStavkeZaBroj(PrijavljenaProdavnica, PrijavljenaKasaSifra, txtBroj.Text)
                DajStavkeZaGrid(stavke)
                DajSume()
                Displej.BrisiDisplej()
                Displej.PisiPrviRed("PREDRAČUN - RAČUN")
                Displej.PisiCetvrtiRed("IZNOS: " & TxtUkupno.Text)
            Else
                MsgBox(resp.Message & vbCrLf & respSP.Message)
            End If

            Parametri.Refundacija = False
        End If

    End Sub

    Private Sub CmdPregledPrometa_Click(sender As Object, e As RoutedEventArgs)

    End Sub

    Private Sub CmdPregledFiskalnih_Click(sender As Object, e As RoutedEventArgs)
        dtpDatumPregleda.Visibility = Visibility.Visible
    End Sub

    'Private Sub dtpDatumPregleda_SelectedDateChanged(sender As Object, e As SelectionChangedEventArgs)
    '    Dim lp As List(Of VPDnevnik) = New List(Of VPDnevnik)()

    '    dtpDatumPregleda.Visibility = Visibility.Hidden

    '    Veza.Open()
    '    Dim cmd As New SqlCommand("SELECT dbo.FiskalniRacun.VremeFiskalizacije, dbo.FiskalniRacun.Broj, dbo.FiskalniRacunVrstePlacanja.Iznos, 
    '                    dbo.SifarnikVrstaPlacanja.Naziv AS VrstaPlacanja, dbo.FiskalniRacun.Datum, 
    '                 dbo.SetovanjaZaProdavnicu.NazivProdavnice, dbo.FiskalniRacun.Kasa
    '                    FROM dbo.FiskalniRacunVrstePlacanja INNER JOIN
    '                 dbo.SifarnikVrstaPlacanja ON dbo.FiskalniRacunVrstePlacanja.VrstaPlacanja = dbo.SifarnikVrstaPlacanja.Sifra INNER JOIN
    '                 dbo.FiskalniRacun ON dbo.FiskalniRacunVrstePlacanja.Prodavnica = dbo.FiskalniRacun.Prodavnica AND dbo.FiskalniRacunVrstePlacanja.Kasa = 
    '                    dbo.FiskalniRacun.Kasa AND 
    '                 dbo.FiskalniRacunVrstePlacanja.Broj = dbo.FiskalniRacun.Broj INNER JOIN
    '                 dbo.SetovanjaZaProdavnicu ON dbo.FiskalniRacunVrstePlacanja.Prodavnica = dbo.SetovanjaZaProdavnicu.Prodavnica
    '                    GROUP BY dbo.FiskalniRacun.VremeFiskalizacije, dbo.FiskalniRacun.Broj, dbo.FiskalniRacunVrstePlacanja.Iznos, 
    '                    dbo.SifarnikVrstaPlacanja.Naziv, dbo.FiskalniRacun.Datum, dbo.SetovanjaZaProdavnicu.NazivProdavnice, 
    '                 dbo.FiskalniRacun.Kasa
    '                    HAVING (dbo.FiskalniRacun.Datum = '" & Format(dtpDatumPregleda.SelectedDate, "yyyy-MM-dd") & "')
    '                    ORDER BY VrstaPlacanja, dbo.FiskalniRacun.Broj", Veza)
    '    Dim dr As SqlDataReader = cmd.ExecuteReader()
    '    If dr.HasRows = False Then Exit Sub
    '    While dr.Read()
    '        Dim p As New VPDnevnik With {
    '            .VremeFiskalizacije = dr("VremeFiskalizacije"),
    '            .Broj = dr("Broj"),
    '            .Iznos = dr("Iznos"),
    '            .VrstaPlacanja = dr("VrstaPlacanja"),
    '            .Datum = dr("Datum"),
    '            .NazivProdavnice = dr("NazivProdavnice"),
    '            .Kasa = dr("Kasa")
    '        }
    '        lp.Add(p)
    '    End While
    '    dr.Close()
    '    Veza.Close()

    '    StampajVPDnevnik(lp)

    'End Sub
    'Public Sub StampajVPDnevnik(Stavke As List(Of VPDnevnik))
    '    ' Uzimanje podrazumevanog štampača
    '    Dim server As New LocalPrintServer()
    '    Dim queue As PrintQueue = server.DefaultPrintQueue

    '    Dim dlg As New PrintDialog()
    '    If StampaPrilogaDirektnoNaStampac = False Then
    '        If dlg.ShowDialog() <> True Then Return
    '    End If

    '    ' Kreiranje "papira" za štampu
    '    Dim visual As New DrawingVisual()
    '    Dim pixelsPerDip As Double = VisualTreeHelper.GetDpi(visual).PixelsPerDip

    '    Dim y As Double = 50 ' početna pozicija po Y osi
    '    Dim pages As New List(Of DrawingVisual)

    '    Dim dc As DrawingContext = Nothing


    '    visual = NovaStrana(pages, pixelsPerDip, dc, y, True)

    '    Const DonjaMargina As Double = 1000

    '    Dim rbr As Integer = 1

    '    Dim Ukupno As Double
    '    Dim UkupnoZaVrstu As Double = 0
    '    Dim LRM As String = ChrW(&H200E)

    '    Dim pen As New Pen(Brushes.Black, 1)
    '    'dc.DrawLine(pen, New Point(50, y), New Point(800, y))

    '    CrtajTekst(Stavke(0).VrstaPlacanja, 18, pixelsPerDip, dc, 50, y, True)
    '    Dim TekucaVrsta As String = Stavke(0).VrstaPlacanja

    '    y += 30

    '    Dim pen2 As New Pen(Brushes.Black, 1)
    '    dc.DrawLine(pen2, New Point(50, y), New Point(800, y))

    '    y += 10

    '    For Each s In Stavke

    '        If y > DonjaMargina Then

    '            visual = NovaStrana(pages, pixelsPerDip, dc, y, True)

    '        End If

    '        If s.VrstaPlacanja <> TekucaVrsta Then
    '            Dim pen5 As New Pen(Brushes.Black, 0.8)
    '            dc.DrawLine(pen5, New Point(50, y), New Point(800, y))
    '            y += 5
    '            CrtajTekst("Ukupno za vrstu: " & $"{LRM}{UkupnoZaVrstu:N2}", 18, pixelsPerDip, dc, 50, y, True)
    '            UkupnoZaVrstu = 0
    '            y += 40
    '            CrtajTekst(s.VrstaPlacanja, 18, pixelsPerDip, dc, 50, y, True)
    '            dc.DrawLine(pen5, New Point(50, y), New Point(800, y))
    '            y += 30
    '            TekucaVrsta = s.VrstaPlacanja
    '        End If

    '        CrtajTekst(s.VremeFiskalizacije, 14, pixelsPerDip, dc, 100, y, False)
    '        CrtajTekst(s.Broj, 14, pixelsPerDip, dc, 300, y, False)
    '        CrtajTekst($"{LRM}{s.Iznos:N2}", 14, pixelsPerDip, dc, 550, y, False, FlowDirection.RightToLeft)
    '        Ukupno += s.Iznos

    '        UkupnoZaVrstu += s.Iznos

    '        y += 20

    '        rbr += 1

    '    Next

    '    y += 20

    '    Dim pen3 As New Pen(Brushes.Black, 0.8)
    '    dc.DrawLine(pen3, New Point(50, y), New Point(800, y))

    '    CrtajTekst("Ukupno za vrstu: " & $"{LRM}{UkupnoZaVrstu:N2}", 18, pixelsPerDip, dc, 50, y, True)
    '    y += 30

    '    Dim pen4 As New Pen(Brushes.Black, 1.5)
    '    dc.DrawLine(pen4, New Point(50, y), New Point(800, y))

    '    y += 20
    '    CrtajTekst("UKUPNO   (RSD): " & $"{LRM}{Ukupno:N2}", 18, pixelsPerDip, dc, 50, y, True)
    '    'CrtajTekst(FormatNumber(Ukupno, 2,,, TriState.True), 18, pixelsPerDip, dc, 400, y, True, FlowDirection.RightToLeft)


    '    dc.Close()

    '    Dim doc As New FixedDocument()

    '    For Each v In pages

    '        Dim page As New FixedPage()

    '        page.Width = 816
    '        page.Height = 1056

    '        page.Children.Add(New VisualHost(v))

    '        Dim content As New PageContent()

    '        CType(content, IAddChild).AddChild(page)

    '        doc.Pages.Add(content)

    '    Next

    '    If StampaPrilogaDirektnoNaStampac Then

    '        Dim writer As XpsDocumentWriter = PrintQueue.CreateXpsDocumentWriter(queue)

    '        writer.Write(doc.DocumentPaginator)

    '    Else

    '        dlg.PrintDocument(doc.DocumentPaginator, "Štampa priloga")

    '    End If
    'End Sub

    'Sub CrtajTekst(tekst As String, fntSize As Double, pxslPerDip As Double, dc As DrawingContext, x As Double, y As Double, Optional fBold As Boolean = False, Optional ravnanje As FlowDirection = FlowDirection.LeftToRight)
    '    Dim kojifont As String = "Segoe UI"
    '    If fBold Then
    '        kojifont = "Segoe UI Semibold"
    '    End If

    '    Dim tf As Typeface = New Typeface(kojifont)

    '    Dim paragraf As New FormattedText(
    '            tekst,
    '            CultureInfo.CurrentCulture,
    '            ravnanje,
    '            tf,
    '            fntSize,
    '            Brushes.Black,
    '            pxslPerDip)

    '    dc.DrawText(paragraf, New Point(x, y))

    'End Sub

    'Private Sub CrtajZaglavljeTabele(
    '    dc As DrawingContext,
    '    pixelsPerDip As Double,
    '    ByRef y As Double)

    '    CrtajTekst("Rbr", 14, pixelsPerDip, dc, 50, y, True)
    '    CrtajTekst("Šifra", 14, pixelsPerDip, dc, 100, y, True)
    '    CrtajTekst("Naziv", 14, pixelsPerDip, dc, 200, y, True)
    '    CrtajTekst("JM", 14, pixelsPerDip, dc, 450, y, True)
    '    CrtajTekst("Količina", 14, pixelsPerDip, dc, 520, y, True)
    '    CrtajTekst("Cena", 14, pixelsPerDip, dc, 630, y, True)
    '    CrtajTekst("Iznos", 14, pixelsPerDip, dc, 730, y, True)

    '    y += 20

    '    Dim pen As New Pen(Brushes.Black, 1.5)
    '    dc.DrawLine(pen, New Point(50, y), New Point(800, y))

    '    y += 20
    'End Sub

    'Private Function NovaStrana(pages As List(Of DrawingVisual), pixelsPerDip As Double, ByRef dc As DrawingContext, ByRef y As Double, heder As Boolean) As DrawingVisual

    '    If dc IsNot Nothing Then
    '        dc.Close()
    '    End If

    '    Dim visual As New DrawingVisual()

    '    pages.Add(visual)

    '    dc = visual.RenderOpen()

    '    y = 50

    '    If heder Then CrtajHeder(pixelsPerDip, dc, y)

    '    y += 50

    '    'CrtajZaglavljeTabele(dc, pixelsPerDip, y)

    '    Return visual

    'End Function

    'Sub CrtajHeder(pixelsPerDip As Double, ByRef dc As DrawingContext, ByRef y As Double)

    '    CrtajTekst(SetProdavnice.NazivProdavnice, 20, pixelsPerDip, dc, 100, y, True)

    '    y += 30

    '    CrtajTekst("Adresa: " & SetProdavnice.Adresa, 16, pixelsPerDip, dc, 100, y, True)

    '    y += 30

    '    CrtajTekst("PREGLED FISKALNIH RAČUNA ", 16, pixelsPerDip, dc, 100, y, True)

    'End Sub


    Private Sub cmdKasir_Click(sender As Object, e As RoutedEventArgs)

        PrijavljeniKasirSifra = Nothing
        PrijavljeniKasirIme = Nothing
        PrijavljeniKasirLozinka = Nothing

        tbKasir.Text = Nothing

        Dim FrmLog As New winLogInKasira
        FrmLog.Topmost = True
        FrmLog.ShowDialog()

        tbKasir.Text = PrijavljeniKasirIme
        txtSifraArtikla.Focus()

    End Sub
#End Region


#Region "PREVOD"
    Sub Prevod()
        tblKasa.Text = Recnik.DajRec("Kasa", Kineski)
        tblBroj.Text = Recnik.DajRec("Broj", Kineski)
        tblDatum.Text = Recnik.DajRec("Datum", Kineski)
        lblSifraArtikla.Content = Recnik.DajRec("Artikal", Kineski)
        lblNazivArtikla.Content = Recnik.DajRec("Naziv artikla", Kineski)
        lblJM.Content = Recnik.DajRec("J.mere", Kineski)
        lblKolicina.Content = Recnik.DajRec("Količina", Kineski)
        lblCena.Content = Recnik.DajRec("Cena", Kineski)
        lblRabat.Content = Recnik.DajRec("Rabat%", Kineski)
        lblIznos.Content = Recnik.DajRec("Iznos", Kineski)
        lblUkupno.Text = Recnik.DajRec("UKUPNO", Kineski)
        TxtRabatNaSve.Text = Recnik.DajRec("Rabat na sve", Kineski)

        tbNovi.Text = Recnik.DajRec("Novi", Kineski)
        cmdNovi.ToolTip = Recnik.DajRec("Novi fiskalni račun", Kineski)
        tbFiskalizacija.Text = Recnik.DajRec("Fiskalizacija", Kineski)
        cmdFiskalizacija.ToolTip = Recnik.DajRec("Fiskalizacija računa", Kineski)
        tbDnevniPromet.Text = Recnik.DajRec("Dnevni promet", Kineski)
        CmdDnevniPromet.ToolTip = Recnik.DajRec("Dnevni promet po vrstama plaćanja", Kineski)
        tbKrajDanaPOS.Text = Recnik.DajRec("Kraj dana POS", Kineski)
        CmdKrajDanaPOS.ToolTip = Recnik.DajRec("Štampanje izveštaja za kraj dana na POS uređaju", Kineski)
        tbPregledFiskalnih.Text = Recnik.DajRec("Pregled fiskalnih", Kineski)
        CmdPregledFiskalnih.ToolTip = Recnik.DajRec("Pregled fiskalnih računa - PDF", Kineski)

        CmdPredhodniFR.ToolTip = Recnik.DajRec("Listanje unazad", Kineski)
        CmdSledeciFR.ToolTip = Recnik.DajRec("Listanje unapred", Kineski)

        GrdStavke.Columns(0).Header = Recnik.DajRec("Šifra", Kineski)
        GrdStavke.Columns(1).Header = Recnik.DajRec("Naziv artikla", Kineski)
        GrdStavke.Columns(2).Header = Recnik.DajRec("J.mere", Kineski)
        GrdStavke.Columns(3).Header = Recnik.DajRec("Količina", Kineski)
        GrdStavke.Columns(4).Header = Recnik.DajRec("Cena", Kineski)
        GrdStavke.Columns(5).Header = Recnik.DajRec("Rabat%", Kineski)
        GrdStavke.Columns(6).Header = Recnik.DajRec("Prodajna cena", Kineski)
        GrdStavke.Columns(7).Header = Recnik.DajRec("Iznos", Kineski)

        GrdListaStavki.Columns(0).Header = Recnik.DajRec("Šifra", Kineski)
        GrdListaStavki.Columns(1).Header = Recnik.DajRec("BarCod", Kineski)
        GrdListaStavki.Columns(2).Header = Recnik.DajRec("Naziv artikla", Kineski)
        GrdListaStavki.Columns(3).Header = Recnik.DajRec("Naziv artikla", Kineski)
        GrdListaStavki.Columns(4).Header = Recnik.DajRec("Cena", Kineski)

        GrdFiskalniRacuni.Columns(0).Header = Recnik.DajRec("Broj računa", Kineski)
        GrdFiskalniRacuni.Columns(1).Header = Recnik.DajRec("Iznos", Kineski)

        GrdDnevniPromet.Columns(0).Header = Recnik.DajRec("Vrsta plaćanja", Kineski)
        GrdDnevniPromet.Columns(1).Header = Recnik.DajRec("Iznos", Kineski)

        tbBrisiSelektovano.Text = Recnik.DajRec("Brisanje selektovane stavke", Kineski)
        tbBrisiPoslednju.Text = Recnik.DajRec("Brisanje poslednje stavke - F3", Kineski)
        tbBrisiSve.Text = Recnik.DajRec("Brisanje svih stavki - F2", Kineski)

        TxtRabatNaSve.Text = Recnik.DajRec("Rabat na sve", Kineski)
        TxtKolicina2.Text = Recnik.DajRec("Količina", Kineski)
        lblUkupno.Text = Recnik.DajRec("UKUPNO", Kineski)

        TblVaucer.Text = Recnik.DajRec("Vaučer", Kineski)



    End Sub


#End Region

#Region "WEBSOCKET"
    Private Sub Ws_StateChanged(state As WebSocketManager.WsState) Handles _wsManager.StateChanged

        Dispatcher.Invoke(Sub()
                              'TxtMsg.Text = state.ToString()
                              If state = 2 Then
                                  imageWebSocket.Visibility = Visibility.Hidden
                              Else
                                  imageWebSocket.Visibility = Visibility.Visible
                              End If
                          End Sub)

    End Sub

    Private Async Sub Ws_MessageReceived(e As MessageWS) Handles _wsManager.MessageReceived
        Select Case e.MsgCode
            Case "NoviArtikal"
                Dim nArtikli As List(Of Artikal) = New List(Of Artikal)
                e.Art.Prodavnica = PrijavljenaProdavnica
                Dim r As Response = SnimiArtikal(e.Art)
                If r.Status = "OK" Then
                    ArtikliStavke.Add(e.Art)
                    nArtikli.Add(e.Art)
                    r = Await PotvrdaNovihArtikalaZaKasu(nArtikli, PrijavljenaProdavnica, PrijavljenaKasaSifra)
                    If r.Status = "OK" Then
                        Dispatcher.Invoke(Sub()
                                              TxtMsg.Text = Recnik.DajRec("Unet novi artikal: ", Kineski) & e.Art.NazivSrpski
                                          End Sub)

                    End If
                End If
            Case "AzurirajArtikal"
                Dim r As Response = AzurirajArtikal(e.Art)
                If r.Status = "OK" Then
                    Dispatcher.Invoke(Sub()
                                          TxtMsg.Text = Recnik.DajRec("Ažuriran artikal: ", Kineski) & e.Art.Sifra & " - " & e.Art.NazivSrpski
                                      End Sub)
                End If
            Case "NovaRobnaGrupa"
            Case "NoviPrevodi"
            Case "Personal"
                Dispatcher.Invoke(Sub()
                                      TxtMsg.Text = e.Message
                                  End Sub)
        End Select
        'Dispatcher.Invoke(Sub()
        '                      TxtMsg.AppendText(e.MsgCode & Environment.NewLine)
        '                  End Sub)

    End Sub

    Private Async Sub StiglaPoruka2(sender As Object, e As MessageWS)

        Select Case e.MsgCode
            Case "NoviArtikal"
                Dim nArtikli As List(Of Artikal) = New List(Of Artikal)
                e.Art.Prodavnica = PrijavljenaProdavnica
                Dim r As Response = SnimiArtikal(e.Art)
                If r.Status = "OK" Then
                    ArtikliStavke.Add(e.Art)
                    nArtikli.Add(e.Art)
                    r = Await PotvrdaNovihArtikalaZaKasu(nArtikli, PrijavljenaProdavnica, PrijavljenaKasaSifra)
                    If r.Status = "OK" Then
                        Dispatcher.Invoke(Sub()
                                              TxtMsg.Text = Recnik.DajRec("Unet novi artikal: ", Kineski) & e.Art.NazivSrpski
                                          End Sub)

                    End If
                End If
            Case "AzurirajArtikal"
                Dim r As Response = AzurirajArtikal(e.Art)
                If r.Status = "OK" Then
                    Dispatcher.Invoke(Sub()
                                          TxtMsg.Text = Recnik.DajRec("Ažuriran artikal: ", Kineski) & e.Art.Sifra & " - " & e.Art.NazivSrpski
                                      End Sub)
                End If
            Case "NovaRobnaGrupa"
            Case "NoviPrevodi"
            Case "Personal"
                Dispatcher.Invoke(Sub()
                                      TxtMsg.Text = e.Message
                                  End Sub)
        End Select
    End Sub



#End Region

#Region "PDF Dnevnik"
    Public Sub StampajVPDnevnik(Stavke As List(Of VPDnevnik))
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

        Dim Ukupno As Double
        Dim UkupnoZaVrstu As Double = 0
        Dim LRM As String = ChrW(&H200E)

        Dim pen As New Pen(Brushes.Black, 1.5)
        dc.DrawLine(pen, New Point(50, y), New Point(800, y))

        CrtajTekst(Stavke(0).VrstaPlacanja, 18, pixelsPerDip, dc, 10, y, True)
        Dim TekucaVrsta As String = Stavke(0).VrstaPlacanja

        y += 30

        Dim pen2 As New Pen(Brushes.Black, 1.5)
        dc.DrawLine(pen2, New Point(50, y), New Point(800, y))

        y += 10

        For Each s In Stavke

            If y > DonjaMargina Then

                visual = NovaStrana(pages, pixelsPerDip, dc, y, True)

            End If

            If s.VrstaPlacanja <> TekucaVrsta Then
                Dim pen5 As New Pen(Brushes.Black, 0.8)
                dc.DrawLine(pen5, New Point(50, y), New Point(800, y))
                y += 10
                CrtajTekst("Ukupno za vrstu: " & $"{LRM}{UkupnoZaVrstu:N2}", 18, pixelsPerDip, dc, 10, y, True)
                UkupnoZaVrstu = 0
                y += 40
                CrtajTekst(s.VrstaPlacanja, 18, pixelsPerDip, dc, 10, y, True)
                y += 30
                TekucaVrsta = s.VrstaPlacanja
            End If

            CrtajTekst(s.VremeFiskalizacije, 14, pixelsPerDip, dc, 100, y, False)
            CrtajTekst(s.Broj, 14, pixelsPerDip, dc, 300, y, False)
            CrtajTekst($"{LRM}{s.Iznos:N2}", 14, pixelsPerDip, dc, 550, y, False, FlowDirection.RightToLeft)

            Ukupno += s.Iznos

            UkupnoZaVrstu += s.Iznos

            y += 20

            rbr += 1

        Next

        y += 20

        Dim pen3 As New Pen(Brushes.Black, 0.8)
        dc.DrawLine(pen3, New Point(50, y), New Point(800, y))

        CrtajTekst("Ukupno za vrstu: " & $"{LRM}{UkupnoZaVrstu:N2}", 18, pixelsPerDip, dc, 10, y, True)
        y += 30

        Dim pen4 As New Pen(Brushes.Black, 1.5)
        dc.DrawLine(pen4, New Point(50, y), New Point(800, y))

        y += 20
        CrtajTekst("UKUPNO   (RSD): ", 14, pixelsPerDip, dc, 250, y, True)
        CrtajTekst(FormatNumber(Ukupno, 2,,, TriState.True), 14, pixelsPerDip, dc, 550, y, True, FlowDirection.RightToLeft)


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

            Dim writer As XpsDocumentWriter = PrintQueue.CreateXpsDocumentWriter(queue)

            writer.Write(doc.DocumentPaginator)

        Else

            dlg.PrintDocument(doc.DocumentPaginator, "Štampa priloga")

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

        Dim pen As New Pen(Brushes.Black, 1.5)
        dc.DrawLine(pen, New Point(50, y), New Point(800, y))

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

        'CrtajZaglavljeTabele(dc, pixelsPerDip, y)

        Return visual

    End Function

    Sub CrtajHeder(pixelsPerDip As Double, ByRef dc As DrawingContext, ByRef y As Double)

        CrtajTekst(SetProdavnice.NazivProdavnice, 20, pixelsPerDip, dc, 250, y, True)

        y += 30

        CrtajTekst("Adresa: " & SetProdavnice.Adresa, 16, pixelsPerDip, dc, 250, y, True)

        y += 30

        CrtajTekst("KARTICA FISKALNE NAPLATE ", 16, pixelsPerDip, dc, 250, y, True)

    End Sub

    Private Sub dtpDatumPregleda_SelectedDateChanged(sender As Object, e As SelectionChangedEventArgs)
        Dim lp As List(Of VPDnevnik) = New List(Of VPDnevnik)()

        Veza.Open()
        Dim cmd As New SqlCommand("SELECT dbo.FiskalniRacun.VremeFiskalizacije, dbo.FiskalniRacun.Broj, dbo.FiskalniRacunVrstePlacanja.Iznos, 
                            dbo.SifarnikVrstaPlacanja.Naziv AS VrstaPlacanja, dbo.FiskalniRacun.Datum, 
                         dbo.SetovanjaZaProdavnicu.NazivProdavnice, dbo.FiskalniRacun.Kasa
                            FROM dbo.FiskalniRacunVrstePlacanja INNER JOIN
                         dbo.SifarnikVrstaPlacanja ON dbo.FiskalniRacunVrstePlacanja.VrstaPlacanja = dbo.SifarnikVrstaPlacanja.Sifra INNER JOIN
                         dbo.FiskalniRacun ON dbo.FiskalniRacunVrstePlacanja.Prodavnica = dbo.FiskalniRacun.Prodavnica AND dbo.FiskalniRacunVrstePlacanja.Kasa = 
                            dbo.FiskalniRacun.Kasa AND 
                         dbo.FiskalniRacunVrstePlacanja.Broj = dbo.FiskalniRacun.Broj INNER JOIN
                         dbo.SetovanjaZaProdavnicu ON dbo.FiskalniRacunVrstePlacanja.Prodavnica = dbo.SetovanjaZaProdavnicu.Prodavnica
                            GROUP BY dbo.FiskalniRacun.VremeFiskalizacije, dbo.FiskalniRacun.Broj, dbo.FiskalniRacunVrstePlacanja.Iznos, 
                            dbo.SifarnikVrstaPlacanja.Naziv, dbo.FiskalniRacun.Datum, dbo.SetovanjaZaProdavnicu.NazivProdavnice, 
                         dbo.FiskalniRacun.Kasa
                            HAVING (dbo.FiskalniRacun.Datum = '" & Format(dtpDatumPregleda.SelectedDate, "yyyy-MM-dd") & "')
                            ORDER BY VrstaPlacanja, dbo.FiskalniRacun.Broj", Veza)
        Dim dr As SqlDataReader = cmd.ExecuteReader()
        While dr.Read()
            Dim p As New VPDnevnik With {
                    .VremeFiskalizacije = dr("VremeFiskalizacije"),
                    .Broj = dr("Broj"),
                    .Iznos = dr("Iznos"),
                    .VrstaPlacanja = dr("VrstaPlacanja"),
                    .Datum = dr("Datum"),
                    .NazivProdavnice = dr("NazivProdavnice"),
                    .Kasa = dr("Kasa")
                }
            lp.Add(p)
        End While
        dr.Close()
        Veza.Close()

        'StampajVPDnevnik(lp)

        If lp.Count = 0 Then
            MsgBox("Za ovaj datum nema podataka.")
            Exit Sub
        End If
        PDFDnevnik(lp)

        dtpDatumPregleda.IsDropDownOpen = False
        dtpDatumPregleda.Visibility = Visibility.Hidden
    End Sub

    Public Sub PDFDnevnik(Stavke As List(Of VPDnevnik))
        Dim PDFExport As New PDFDokument
        PDFExport.NazivPDFFajla = "Pregled " & Format(Now, "dd-MM-yy_HHmm") & ".pdf"
        PDFExport.LokacijaExporta = System.IO.Path.GetTempPath() 'Path.Combine(Path.GetTempPath(), "Dokument.pdf")

        PDFExport.PageHeader.Tekst(SetProdavnice.NazivProdavnice, 100, 10, New XFont("Arial", 11, XFontStyleEx.Bold))
        PDFExport.PageHeader.Tekst("Adresa:  " & SetProdavnice.Adresa, 100, 30, New XFont("Arial", 11, XFontStyleEx.Bold))
        PDFExport.PageHeader.Tekst("KARTICA FISKALNE NAPLATE", 100, 50, New XFont("Arial", 12, XFontStyleEx.Bold))
        PDFExport.PageHeader.Visina = 80
        PDFExport.PageHeader.PonavljanjePageHeadera = True

        PDFExport.Detalji.DefinisiPolje("Vrsta placanja", "VrstaPlacanja", 20)
        PDFExport.Detalji.DefinisiPolje("Datum i vreme", "VremeFiskalizacije", 100)
        PDFExport.Detalji.DefinisiPolje("Broj", "Broj", 300)
        PDFExport.Detalji.DefinisiPolje("Iznos", "Iznos", 450, "###,###,###,##0.00", DbType.Double, True, DrawHelper.Poravnanje.Desno)

        PDFExport.Detalji.DataSource = Stavke.ToDataTable

        PDFExport.Detalji.GroupingField = "VrstaPlacanja"
        PDFExport.Detalji.GroupingFieldPozition = New XPoint(20, 5)
        PDFExport.Detalji.GroupingVisina = 25
        PDFExport.Detalji.GroupingFieldFont = New XFont("Arial", 10, XFontStyleEx.Bold)
        PDFExport.Detalji.GrupingLinija(20, 0, 550, 0, 1)
        PDFExport.Detalji.GrupingLinija(20, 20, 550, 20, 1)
        PDFExport.Detalji.GroupingFuterVisina = 25
        PDFExport.Detalji.GrupingFuterLinija(20, 0, 550, 0, 1)
        PDFExport.Detalji.GroupingFuterTekst("UKUPNO ZA VRSTU: ", 20, 5, New XFont("Arial", 11, XFontStyleEx.Bold))
        PDFExport.Detalji.GroupingFuterSumaPozition = New XPoint(440, 5)

        PDFExport.Detalji.PrikaziSume = True
        PDFExport.Detalji.PrikaziNazivePolja = False

        PDFExport.PageFutter.Numeracija = True
        PDFExport.PageFutter.XPozicijaNumeracije = 300
        PDFExport.PageFutter.YPozicijaNumeracije = 10
        PDFExport.PageFutter.Visina = 30

        PDFExport.ReportFutter.GornjaMargina = 0
        PDFExport.ReportFutter.Visina = 10
        PDFExport.ReportFutter.SumaField = "Iznos"
        PDFExport.ReportFutter.SumaPozition = New XPoint(450, 5)
        PDFExport.ReportFutter.SumaFont = New XFont("Arial", 11, XFontStyleEx.Bold)
        PDFExport.ReportFutter.Tekst("UKUPNO ZA DATUM: ", 20, 5, New XFont("Arial", 11, XFontStyleEx.Bold))

        PDFExport.SnimiPDF(IO.Path.GetTempPath())

        Process.Start(IO.Path.Combine(IO.Path.GetTempPath(), PDFExport.NazivPDFFajla))

    End Sub



#End Region


End Class

Public Class VPDnevnik
    Public Property VremeFiskalizacije As String
    Public Property Broj As Integer
    Public Property Iznos As Double
    Public Property VrstaPlacanja As String
    Public Property Datum As String
    Public Property NazivProdavnice As String
    Public Property Kasa As Integer
End Class
