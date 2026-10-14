Imports System.ComponentModel
Imports System.Data
Imports System.Runtime.CompilerServices
Imports System.Text.RegularExpressions
Imports Newtonsoft.Json

Class MainWindow
    Implements INotifyPropertyChanged

    Dim Dict As New List(Of Translated)
    Dim WithEvents pf As New ProdavnicaFront
    Dim Proizvodi As New List(Of Artikal)
    Dim Postavke As New Setovanja
    Dim af As New ArtikliFront
    Dim popis As New PopisFront
    Dim _wsClient As New WebSocketAPI3()

    Dim sPopisa As New List(Of ArtikalPopis)
    Dim promet As New PrometFront
    Dim rep As New ReportsFront
    Dim vauceri As New VauceriFront
    Dim PrometOdradjen As Boolean = False


    Private _isAiLoading As Boolean

    Public Property IsAiLoading As Boolean
        Get
            Return _isAiLoading
        End Get
        Set(ByVal value As Boolean)
            _isAiLoading = value
            OnPropertyChanged()
        End Set
    End Property

    Public Sub New()
        ' Ova linija je obavezna za inicijalizaciju WPF komponenti
        InitializeComponent()

        ' VAŽNO: Govorimo prozoru da podatke za Binding traži u ovoj istoj VB klasi
        Me.DataContext = Me
    End Sub

    Private Async Sub Window_Loaded(sender As Object, e As RoutedEventArgs)
        Me.Title = "FOXTECH Prodavnica V" & My.Application.Info.Version.ToString()
        If HelpSQL Then
            cmdReports.Visibility = Visibility.Visible
        Else
            cmdReports.Visibility = Visibility.Collapsed
        End If
        tbArtikli.Text = Recnik.DajRec("Artikli", Kineski)
        tbUlaz.Text = Recnik.DajRec("Ulaz/Print", Kineski)
        tbRgp.Text = Recnik.DajRec("Kategorije", Kineski)
        tbPromet.Text = Recnik.DajRec("Promet", Kineski)
        tbPopis.Text = Recnik.DajRec("Popis", Kineski)
        tbIzvestaji.Text = Recnik.DajRec("Izveštaji", Kineski)
        tbPodesavanja.Text = Recnik.DajRec("Podešavanja", Kineski)
        lblCurrentFunc.Content = Recnik.DajRec("FOXTECH Prodavnica", Kineski)

        StampaNalepnicaPriUnosu = GetSetting(My.Application.Info.Title, "Settings", "StampaNalepnicaPriUnosu", False)
        LokacijaProdajaDBF = GetSetting(My.Application.Info.Title, "Settings", "LokacijaProdajaDBF", My.Computer.FileSystem.SpecialDirectories.MyDocuments & "\")

        cmdProducts.ToolTip = Recnik.DajRec("Lista artikala sa cenama i lagerom", Kineski)
        cmdUlazStampa.ToolTip = Recnik.DajRec("Ulaz robe i štampa nalepnica", Kineski)
        cmdReports.ToolTip = Recnik.DajRec("Generisanje izveštaja", Kineski)
        cmdCategories.ToolTip = Recnik.DajRec("Lista robnih grupa / kategorija", Kineski)
        cmdPromet.ToolTip = Recnik.DajRec("Pregled prometa za datum", Kineski)
        cmdPopis.ToolTip = Recnik.DajRec("Popis robe u magacinu", Kineski)
        cmdPodesavanja.ToolTip = Recnik.DajRec("Podešavanja aplikacije", Kineski)
        cmdBack.ToolTip = Recnik.DajRec("Nazad na prethodni dokument", Kineski)

        DajKljuceveZaNalepnicu()

        TekuciDokument = ""

        af.Prodavnica = PrijavljenaProdavnica
        af.modulGrid = modulGrid
        af.grdUlaz = grdUlaz
        af.sPanel = tbPanel
        af.mainPanel = mainPanel
        af.Artikli = Proizvodi
        af.SetInterface()

        Postavke = Await DajSetovanjaZaProdavnicu(True)

        Proizvodi = Await DajArtikle(PrijavljenaProdavnica, True)

        Dim r As Response = Await DajNoviTCPID()
        WSClientID = r.Message

        _wsClient.LokalnaKonekcija = LocalHost
        _wsClient.KonekcijaServer = KonekcijaAPI.Replace("http", "ws")

        AddHandler _wsClient.MsgReceived, AddressOf StiglaPoruka2
        _wsClient.MsgDisplay = TxtWS
        r = Await _wsClient.Connect(WSClientID)

    End Sub

    Private Sub Window_Closed(sender As Object, e As EventArgs)
        SaveSetting(My.Application.Info.Title, "Settings", "LozinkaPromet", LozinkaPromet)
        SaveSetting(My.Application.Info.Title, "Settings", "ValutaZaNalepnicu", ValutaZaNalepnicu)
        SaveSetting(My.Application.Info.Title, "Settings", "HelpSQL", HelpSQL)
        SaveSetting(My.Application.Info.Title, "Settings", "LokacijaProdajaDBF", LokacijaProdajaDBF)
        SnimiKljuceveZaNalepnicu()

        _wsClient.Disconnect()

    End Sub

    Private Async Sub cmdProducts_Click_1(sender As Object, e As RoutedEventArgs) Handles cmdProducts.Click
        Cursor = Cursors.Wait
        Proizvodi = Await DajArtikle(PrijavljenaProdavnica, True)
        'Proizvodi = Await DajSveArtikleAsync(PrijavljenaProdavnica)

        TekuciDokument = "Artikli"
        DokumentacioniPut.Add(TekuciDokument)
        txtTrazi.Width = 350

        af.Prodavnica = PrijavljenaProdavnica
        af.modulGrid = modulGrid
        af.grdUlaz = grdUlaz
        af.sPanel = tbPanel
        af.mainPanel = mainPanel
        af.Artikli = Proizvodi
        af.SetInterface()
        PrometOdradjen = False

        Cursor = Cursors.Arrow
    End Sub

    Private Async Sub cmdCategories_Click(sender As Object, e As RoutedEventArgs) Handles cmdCategories.Click
        Cursor = Cursors.Wait
        txtTrazi.Width = 350
        Dim rGrupe As List(Of Sifarnik) = Await DajSifarnikRobnihGrupa(True)
        'grdDataGrid.ItemsSource = rGrupe

        TekuciDokument = "Robne Grupe"
        DokumentacioniPut.Add(TekuciDokument)

        Dim cf As New CategoriesFront
        cf.modulGrid = modulGrid
        cf.sPanel = tbPanel
        cf.mainPanel = mainPanel
        cf.grdUlaz = grdUlaz
        cf.Categories = rGrupe
        cf.SetInterface()
        PrometOdradjen = False

        Cursor = Cursors.Arrow
    End Sub

    Private Sub cmdPromet_Click(sender As Object, e As RoutedEventArgs) Handles cmdPromet.Click
        txtTrazi.Width = 350

        Dim resp = InputBox(Recnik.DajRec("Unesite lozinku za pristup prometu", Kineski), Recnik.DajRec("Pristup Prometu", Kineski), "")
        If resp = "" Then Exit Sub
        If resp <> LozinkaPromet Then
            MessageBox.Show(Recnik.DajRec("Pogrešna lozinka za pristup prometu!", Kineski), Recnik.DajRec("Pristup Prometu", Kineski), MessageBoxButton.OK, MessageBoxImage.Error)
            Exit Sub
        End If


        TekuciDokument = "Promet"
        DokumentacioniPut.Add(TekuciDokument)

        tbPanel.Children.Clear()
        promet.prozor = Me
        promet.modulGrid = modulGrid
        promet.grdSrednji = grdUlaz
        promet.sPanel = tbPanel
        promet.mainPanel = mainPanel

        promet.pKasa = PrijavljenaKasa
        promet.pProdavnica = PrijavljenaProdavnica

        promet.SetInterface()

        promet.PrometZaDatum(Date.Now)
        PrometOdradjen = True
    End Sub

    Private Async Sub cmdVauceri_Click(sender As Object, e As RoutedEventArgs) Handles cmdVauceri.Click
        txtTrazi.Width = 350

        TekuciDokument = "Vauceri"
        DokumentacioniPut.Add(TekuciDokument)

        vauceri.KarticePopust = Await DajKarticePopust()

        tbPanel.Children.Clear()
        vauceri.modulGrid = modulGrid
        vauceri.grdSrednji = grdUlaz
        vauceri.sPanel = tbPanel
        vauceri.mainPanel = mainPanel

        vauceri.pKasa = PrijavljenaKasa
        vauceri.pProdavnica = PrijavljenaProdavnica

        vauceri.SetInterface()
    End Sub

    Private Async Sub cmdSendMail_Click(sender As Object, e As RoutedEventArgs) Handles cmdSendMail.Click
        txtTrazi.Width = 350
        If PrometOdradjen = False Then
            MessageBox.Show(Recnik.DajRec("Morate prvo aktivirati Promet, pa onda slanje na mail.", Kineski), "Promet", MessageBoxButton.OK, MessageBoxImage.Information)
            Exit Sub
        End If

        Dim selectedDate As DateTime? = promet.DatDatumOd.SelectedDate
        Dim r As Response = Await SaljiPrometMail(PrijavljenaProdavnica, selectedDate, EMailZaPromet)

        MessageBox.Show(Recnik.DajRec(r.Message, Kineski), "Promet", MessageBoxButton.OK, MessageBoxImage.Information)
    End Sub

    Private Async Sub cmdSendKnjigo_Click(sender As Object, e As RoutedEventArgs) Handles cmdSendKnjigo.Click
        txtTrazi.Width = 350
        If PrometOdradjen = False Then
            MessageBox.Show(Recnik.DajRec("Morate prvo aktivirati Promet, pa onda slanje na mail.", Kineski), "Promet", MessageBoxButton.OK, MessageBoxImage.Information)
            Exit Sub
        End If

        Cursor = Cursors.Wait

        Dim selectedDate As DateTime? = promet.DatDatumOd.SelectedDate
        Dim r As Response = Await SaljiPrometZaKnjigovodjuMail(PrijavljenaProdavnica, selectedDate, EMailZaKnjigovodju)

        If r.Status = "OK" Then
            MessageBox.Show(Recnik.DajRec("Promet uspešno poslat knjigovodstvu.", Kineski), "Promet", MessageBoxButton.OK, MessageBoxImage.Information)
        Else
            MessageBox.Show(Recnik.DajRec(r.Message, Kineski), "Promet", MessageBoxButton.OK, MessageBoxImage.Error)
        End If

        Cursor = Cursors.Arrow
    End Sub

    Private Async Sub cmdPopis_Click(sender As Object, e As RoutedEventArgs) Handles cmdPopis.Click
        txtTrazi.Width = 350
        TekuciDokument = "Popis"
        DokumentacioniPut.Add(TekuciDokument)
        tbPanel.Children.Clear()

        Dim rPopisi As List(Of Popis) = Await DajPopise()

        popis.modulGrid = modulGrid
        popis.sPanel = tbPanel
        popis.mainPanel = mainPanel
        popis.grdUlaz = grdUlaz
        popis.Popisi = rPopisi
        popis.SetInterface()
        PrometOdradjen = False
    End Sub

    Private Async Sub cmdPodesavanja_Click(sender As Object, e As RoutedEventArgs) Handles cmdPodesavanja.Click
        txtTrazi.Width = 350
        Dict = Await DajRecnik(True)
        KonekcijaAPI = GetSetting(My.Application.Info.Title, "Settings", "KonekcijaAPI", "http://192.168.1.11:7036/MPLocal")
        KonekcijaWeb = GetSetting(My.Application.Info.Title, "Settings", "KonekcijaWeb", "http://185.190.153.249/:7270/Maloprodaja")
        PrijavljeniBCPrinter = GetSetting(My.Application.Info.Title, "Settings", "PrijavljeniBCPrinter", "")


        TekuciDokument = "Podesavanja"
        DokumentacioniPut.Add(TekuciDokument)

        Dim pf As New PodesavanjaFront
        pf.modulGrid = modulGrid
        pf.sPanel = tbPanel
        pf.mainPanel = mainPanel
        pf.PrevedeneReci = Dict
        pf.ListaKasira = Await DajKasire()
        pf.grdUlaz = grdUlaz
        pf.Postavke = Postavke
        pf.TekucaNalepnica = KojaNalepnica
        pf.SetInterface()

        pf.TxtIPLanServer.Text = KonekcijaAPI
        pf.TxtIPWebServer.Text = KonekcijaWeb
        pf.TxtStampac.Text = PrijavljeniBCPrinter
        pf.TxtUserName.Text = UserName
        pf.TxtPassword.Password = Password
        pf.txtEMailZaPromet.Text = EMailZaPromet
        pf.txtEMailZaKnjigovodju.Text = EMailZaKnjigovodju
        pf.txtTermin.Text = TerminZaPromet
        PrometOdradjen = False
    End Sub

    Private Async Sub cmdTrazi_Click(sender As Object, e As RoutedEventArgs)
        Dim aiAsistent As New OllamaChatService

        SekvencaZaTrazenje = txtTrazi.Text
        If TekuciDokument = "Artikli" Or TekuciDokument = "NoviArtikli" Then
            Dim tmpArts As New List(Of Artikal)
            tmpArts = Proizvodi.Where(Function(x) x.Sifra.ToString Like txtTrazi.Text & "*").ToList()
            If tmpArts.Count > 0 Then
                Dim af As New ArtikliFront
                af.Prodavnica = PrijavljenaProdavnica
                af.modulGrid = modulGrid
                af.sPanel = tbPanel
                af.mainPanel = mainPanel
                af.Artikli = tmpArts
                af.SetInterface()
            Else
                tmpArts = Proizvodi.Where(Function(x) x.NazivSrpski.ToLower Like txtTrazi.Text.ToLower & "*").ToList()
                If tmpArts.Count > 0 Then
                    Dim af As New ArtikliFront
                    af.Prodavnica = PrijavljenaProdavnica
                    af.modulGrid = modulGrid
                    af.sPanel = tbPanel
                    af.mainPanel = mainPanel
                    af.Artikli = tmpArts
                    af.SetInterface()
                Else
                    tmpArts = Proizvodi.Where(Function(x) x.NazivKineski Like txtTrazi.Text & "*").ToList()
                    If tmpArts.Count > 0 Then
                        Dim af As New ArtikliFront
                        af.Prodavnica = PrijavljenaProdavnica
                        af.modulGrid = modulGrid
                        af.sPanel = tbPanel
                        af.mainPanel = mainPanel
                        af.Artikli = tmpArts
                        af.SetInterface()
                    Else
                        MessageBox.Show(Recnik.DajRec("Nema rezultata pretrage", Kineski), "Pretraga", MessageBoxButton.OK, MessageBoxImage.Information)
                    End If
                End If
            End If
        End If

        If TekuciDokument = "Reports" Then
            IsAiLoading = True
            cmdTrazi.IsEnabled = False
            txtTrazi.IsEnabled = False

            Dim odgovor As String = Await aiAsistent.PosaljiPorukuAsync(SekvencaZaTrazenje)

            Dim upit As New ExecSqlRequest
            upit.SQL = aiAsistent.IzdvojiSqlIzOdgovora(odgovor)
            Dim r As String = Await ExecSqlQueryAsync(upit)

            rep.txtSQL.Text = upit.SQL

            If r.Contains("Internal Server Error") Then
                MessageBox.Show(Recnik.DajRec("Greška u SQL upitu!", Kineski), "SQL", MessageBoxButton.OK, MessageBoxImage.Error)

                IsAiLoading = False
                cmdTrazi.IsEnabled = True
                txtTrazi.IsEnabled = True

                Exit Sub
            End If

            Dim dt As DataTable = JsonConvert.DeserializeObject(Of DataTable)(r)
            rep.GrdStavke.ItemsSource = dt.DefaultView

            IsAiLoading = False
            cmdTrazi.IsEnabled = True
            txtTrazi.IsEnabled = True

            Await aiAsistent.OslobodiVramServeraAsync()
        End If

        If TekuciDokument = "Promet" Then

            If IsNumeric(txtTrazi.Text) Then
                Dim tmpPromet As List(Of PrometPeriod) = promet.prometzaperiod.Where(Function(x) x.Sifra = txtTrazi.Text).ToList
                promet.GrdStavke.ItemsSource = tmpPromet
            Else
                If txtTrazi.Text = "" Then
                    promet.GrdStavke.ItemsSource = promet.prometzaperiod
                Else
                    If KineskiTekst(txtTrazi.Text) Then
                        Dim tmpPromet As List(Of PrometPeriod) = promet.prometzaperiod.Where(Function(x) x.NazivKineski = txtTrazi.Text).ToList
                        If tmpPromet.Count = 0 Then
                            tmpPromet = promet.prometzaperiod.Where(Function(x) x.NazivKineski.Contains(txtTrazi.Text)).ToList
                        End If
                        promet.GrdStavke.ItemsSource = tmpPromet
                    Else
                        Dim tmpPromet As List(Of PrometPeriod) = promet.prometzaperiod.Where(Function(x) x.NazivSrpski = txtTrazi.Text).ToList
                        If tmpPromet.Count = 0 Then
                            tmpPromet = promet.prometzaperiod.Where(Function(x) x.NazivSrpski.Contains(txtTrazi.Text)).ToList
                        End If
                        promet.GrdStavke.ItemsSource = tmpPromet
                    End If
                End If
            End If

        End If
    End Sub

    Private Sub cmdReports_Click(sender As Object, e As RoutedEventArgs)
        TekuciDokument = "Reports"
        DokumentacioniPut.Add(TekuciDokument)

        tbPanel.Children.Clear()
        rep.prozor = Me
        rep.txtSearch = txtTrazi
        rep.modulGrid = modulGrid
        rep.grdSrednji = grdUlaz
        rep.sPanel = tbPanel
        rep.mainPanel = mainPanel
        rep.SetInterface()

    End Sub

    Private Sub txtTrazi_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If e.Key = Key.Enter Then
            e.Handled = True ' Prevents the default behavior of the Enter key
            cmdTrazi_Click(sender, e)
        End If
    End Sub

    Private Sub cmdUlazStampa_Click(sender As Object, e As RoutedEventArgs) Handles cmdUlazStampa.Click
        txtTrazi.Width = 350
        Dim Nalepnice As List(Of Nalepnica) = New List(Of Nalepnica)
        'Dim suf As StampaUlazFront = New StampaUlazFront()

        TekuciDokument = "UlazStampa"
        DokumentacioniPut.Add(TekuciDokument)

        tbPanel.Children.Clear()
        sufMain.modulGrid = modulGrid
        sufMain.grdSrednji = grdUlaz
        sufMain.sPanel = tbPanel
        sufMain.Artikli = Proizvodi
        sufMain.mainPanel = mainPanel
        sufMain.Stavke = Nalepnice
        sufMain.Artikli = Proizvodi
        sufMain.borderPreview = boPreview
        sufMain.contentPreview = PreviewContainer
        sufMain.SetInterface()
        sufMain.ArtikliFront = af
        PrometOdradjen = False
    End Sub

    Private Sub cmdBack_Click(sender As Object, e As RoutedEventArgs)
        Cursor = Cursors.Wait

        If DokumentacioniPut.Count > 1 Then
            Select Case DokumentacioniPut(DokumentacioniPut.Count - 2)
                Case "Artikli", "NoviArtikli"
                    cmdProducts_Click_1(sender, e)
                Case "Robne Grupe"
                    cmdCategories_Click(sender, e)
                Case "Podesavanja"
                    cmdPodesavanja_Click(sender, e)
                Case "UlazStampa", "NoviUlazStampa"
                    cmdUlazStampa_Click(sender, e)
                Case "Popis", "PopisStavke"
                    cmdPopis_Click(sender, e)
                Case "Promet"
                    cmdPromet_Click(sender, e)
            End Select
            DokumentacioniPut.RemoveAt(DokumentacioniPut.Count - 1)
            DokumentacioniPut.RemoveAt(DokumentacioniPut.Count - 1)
        End If
        PrometOdradjen = False

        Cursor = Cursors.Arrow
    End Sub

    Public Sub DajKljuceveZaNalepnicu()
        XNaziv = GetSetting(My.Application.Info.Title, "Nalepnica", "XNaziv", 10)
        YNaziv = GetSetting(My.Application.Info.Title, "Nalepnica", "YNaziv", 0)
        XBarCod = GetSetting(My.Application.Info.Title, "Nalepnica", "XBarCod", 10)
        YBarCod = GetSetting(My.Application.Info.Title, "Nalepnica", "YBarCod", 17)
        XBCTTekst = GetSetting(My.Application.Info.Title, "Nalepnica", "XBCTTekst", 10)
        YBCTekst = GetSetting(My.Application.Info.Title, "Nalepnica", "YBCTekst", 46)
        XLokacija = GetSetting(My.Application.Info.Title, "Nalepnica", "XLokacija", 128)
        YLokacija = GetSetting(My.Application.Info.Title, "Nalepnica", "YLokacija", 0)
        XValuta = GetSetting(My.Application.Info.Title, "Nalepnica", "XValuta", 128)
        YValuta = GetSetting(My.Application.Info.Title, "Nalepnica", "YValuta", 47)
        XCena = GetSetting(My.Application.Info.Title, "Nalepnica", "XCena", 128)
        YCena = GetSetting(My.Application.Info.Title, "Nalepnica", "YCena", 53)
        XNazivKineski = GetSetting(My.Application.Info.Title, "Nalepnica", "XNazivKineski", 10)
        YNazivKineski = GetSetting(My.Application.Info.Title, "Nalepnica", "YNazivKineski", 55)

        HorizontalGap = GetSetting(My.Application.Info.Title, "Nalepnica", "HorizontalGap", 137)
        DeltaGap = GetSetting(My.Application.Info.Title, "Nalepnica", "DeltaGap_mm", 0)
        VerticalGap = GetSetting(My.Application.Info.Title, "Nalepnica", "VerticalGap", 35)
        SirinaNalepnice_mm = GetSetting(My.Application.Info.Title, "Nalepnica", "SirinaNalepnice_mm", 33)
        VisinaNalepnice_mm = GetSetting(My.Application.Info.Title, "Nalepnica", "VisinaNalepnice_mm", 19)

        FontNazivKineski = GetSetting(My.Application.Info.Title, "Nalepnica", "FontNazivKineski", 10)
        FontNaziv = GetSetting(My.Application.Info.Title, "Nalepnica", "FontNaziv", 12)
        FontBCTekst = GetSetting(My.Application.Info.Title, "Nalepnica", "FontBCTekst", 8)
        FontLokacija = GetSetting(My.Application.Info.Title, "Nalepnica", "FontLokacija", 10)
        FontValuta = GetSetting(My.Application.Info.Title, "Nalepnica", "FontValuta", 8)
        FontCena = GetSetting(My.Application.Info.Title, "Nalepnica", "FontCena", 16)

        BCVisina = GetSetting(My.Application.Info.Title, "Nalepnica", "BCVisina", 80)
        BCSirina = GetSetting(My.Application.Info.Title, "Nalepnica", "BCSirina", 270)

        XDatum = GetSetting(My.Application.Info.Title, "Nalepnica", "XDatum", 55)
        YDatum = GetSetting(My.Application.Info.Title, "Nalepnica", "YDatum", 80)
        FontDatum = GetSetting(My.Application.Info.Title, "Nalepnica", "FontDatum", 8)
        NalepnicaDatum = GetSetting(My.Application.Info.Title, "Nalepnica", "NalepnicaDatum", False)

        GapNazivSrpskiLokacija = GetSetting(My.Application.Info.Title, "Nalepnica", "GapNazivSrpskiLokacija", 2)
        GapNazivKineskiCena = GetSetting(My.Application.Info.Title, "Nalepnica", "GapNazivKineskiCena", 2)

        KojaNalepnica = GetSetting(My.Application.Info.Title, "Nalepnica", "KojaNalepnica", "A")

        XNaziv_B = GetSetting(My.Application.Info.Title, "Nalepnica_B", "XNaziv_B", 10)
        YNaziv_B = GetSetting(My.Application.Info.Title, "Nalepnica_B", "YNaziv_B", 0)
        XBarCod_B = GetSetting(My.Application.Info.Title, "Nalepnica_B", "XBarCod_B", 10)
        YBarCod_B = GetSetting(My.Application.Info.Title, "Nalepnica_B", "YBarCod_B", 17)
        XBCTTekst_B = GetSetting(My.Application.Info.Title, "Nalepnica_B", "XBCTTekst_B", 10)
        YBCTekst_B = GetSetting(My.Application.Info.Title, "Nalepnica_B", "YBCTekst_B", 46)
        XLokacija_B = GetSetting(My.Application.Info.Title, "Nalepnica_B", "XLokacija_B", 128)
        YLokacija_B = GetSetting(My.Application.Info.Title, "Nalepnica_B", "YLokacija_B", 0)
        XValuta_B = GetSetting(My.Application.Info.Title, "Nalepnica_B", "XValuta_B", 128)
        YValuta_B = GetSetting(My.Application.Info.Title, "Nalepnica_B", "YValuta_B", 47)
        XCena_B = GetSetting(My.Application.Info.Title, "Nalepnica_B", "XCena_B", 128)
        YCena_B = GetSetting(My.Application.Info.Title, "Nalepnica_B", "YCena_B", 53)
        XNazivKineski_B = GetSetting(My.Application.Info.Title, "Nalepnica_B", "XNazivKineski_B", 10)
        YNazivKineski_B = GetSetting(My.Application.Info.Title, "Nalepnica_B", "YNazivKineski_B", 55)
        XDatum_B = GetSetting(My.Application.Info.Title, "Nalepnica_B", "XDatum_B", 55)
        YDatum_B = GetSetting(My.Application.Info.Title, "Nalepnica_B", "YDatum_B", 80)
        FontDatum_B = GetSetting(My.Application.Info.Title, "Nalepnica_B", "FontDatum_B", 8)
        HorizontalGap_B = GetSetting(My.Application.Info.Title, "Nalepnica_B", "HorizontalGap_B", 137)
        DeltaGap_B = GetSetting(My.Application.Info.Title, "Nalepnica_B", "DeltaGap_mm_B", 0)
        VerticalGap_B = GetSetting(My.Application.Info.Title, "Nalepnica_B", "VerticalGap_B", 70)
        SirinaNalepnice_mm_B = GetSetting(My.Application.Info.Title, "Nalepnica_B", "SirinaNalepnice_mm_B", 33)
        VisinaNalepnice_mm_B = GetSetting(My.Application.Info.Title, "Nalepnica_B", "VisinaNalepnice_mm_B", 19)
        FontNazivKineski_B = GetSetting(My.Application.Info.Title, "Nalepnica_B", "FontNazivKineski_B", 10)
        FontNaziv_B = GetSetting(My.Application.Info.Title, "Nalepnica_B", "FontNaziv_B", 12)
        FontBCTekst_B = GetSetting(My.Application.Info.Title, "Nalepnica_B", "FontBCTekst_B", 8)
        FontLokacija_B = GetSetting(My.Application.Info.Title, "Nalepnica_B", "FontLokacija_B", 10)
        FontValuta_B = GetSetting(My.Application.Info.Title, "Nalepnica_B", "FontValuta_B", 8)
        FontCena_B = GetSetting(My.Application.Info.Title, "Nalepnica_B", "FontCena_B", 16)
        XSifra_B = GetSetting(My.Application.Info.Title, "Nalepnica_B", "XSifra_B", 10)
        YSifra_B = GetSetting(My.Application.Info.Title, "Nalepnica_B", "YSifra_B", 80)

        BCVisina_B = GetSetting(My.Application.Info.Title, "Nalepnica_B", "BCVisina_B", 80)
        BCSirina_B = GetSetting(My.Application.Info.Title, "Nalepnica_B", "BCSirina_B", 270)

        XNaziv_C = GetSetting(My.Application.Info.Title, "Nalepnica_C", "XNaziv_C", 5)
        YNaziv_C = GetSetting(My.Application.Info.Title, "Nalepnica_C", "YNaziv_C", 10)
        XBarCod_C = GetSetting(My.Application.Info.Title, "Nalepnica_C", "XBarCod_C", 20)
        YBarCod_C = GetSetting(My.Application.Info.Title, "Nalepnica_C", "YBarCod_C", 35)
        XBCTekst_C = GetSetting(My.Application.Info.Title, "Nalepnica_C", "XBCTekst_C", 10)
        YBCTekst_C = GetSetting(My.Application.Info.Title, "Nalepnica_C", "YBCTekst_C", 90)
        XLokacija_C = GetSetting(My.Application.Info.Title, "Nalepnica_C", "XLokacija_C", 140)
        YLokacija_C = GetSetting(My.Application.Info.Title, "Nalepnica_C", "YLokacija_C", 20)
        XValuta_C = GetSetting(My.Application.Info.Title, "Nalepnica_C", "XValuta_C", 115)
        YValuta_C = GetSetting(My.Application.Info.Title, "Nalepnica_C", "YValuta_C", 115)
        XCena_C = GetSetting(My.Application.Info.Title, "Nalepnica_C", "XCena_C", 115)
        YCena_C = GetSetting(My.Application.Info.Title, "Nalepnica_C", "YCena_C", 123)
        XNazivKineski_C = GetSetting(My.Application.Info.Title, "Nalepnica_C", "XNazivKineski_C", 5)
        YNazivKineski_C = GetSetting(My.Application.Info.Title, "Nalepnica_C", "YNazivKineski_C", 120)
        XDatum_C = GetSetting(My.Application.Info.Title, "Nalepnica_C", "XDatum_C", 55)
        YDatum_C = GetSetting(My.Application.Info.Title, "Nalepnica_C", "YDatum_C", 80)
        FontDatum_C = GetSetting(My.Application.Info.Title, "Nalepnica_C", "FontDatum_C", 8)
        HorizontalGap_C = GetSetting(My.Application.Info.Title, "Nalepnica_C", "HorizontalGap_C", 130)
        DeltaGap_C = GetSetting(My.Application.Info.Title, "Nalepnica_C", "DeltaGap_mm_C", 0)
        VerticalGap_C = GetSetting(My.Application.Info.Title, "Nalepnica_C", "VerticalGap_C", 35)
        SirinaNalepnice_mm_C = GetSetting(My.Application.Info.Title, "Nalepnica_C", "SirinaNalepnice_mm_C", 50)
        VisinaNalepnice_mm_C = GetSetting(My.Application.Info.Title, "Nalepnica_C", "VisinaNalepnice_mm_C", 40)
        FontNazivKineski_C = GetSetting(My.Application.Info.Title, "Nalepnica_C", "FontNazivKineski_C", 15)
        FontNaziv_C = GetSetting(My.Application.Info.Title, "Nalepnica_C", "FontNaziv_C", 15)
        FontBCTekst_C = GetSetting(My.Application.Info.Title, "Nalepnica_C", "FontBCTekst_C", 12)
        FontLokacija_C = GetSetting(My.Application.Info.Title, "Nalepnica_C", "FontLokacija_C", 10)
        FontValuta_C = GetSetting(My.Application.Info.Title, "Nalepnica_C", "FontValuta_C", 8)
        FontCena_C = GetSetting(My.Application.Info.Title, "Nalepnica_C", "FontCena_C", 20)
        XSifra_C = GetSetting(My.Application.Info.Title, "Nalepnica_C", "XSifra_C", 10)
        YSifra_C = GetSetting(My.Application.Info.Title, "Nalepnica_C", "YSifra_C", 100)
        FontSifra_C = GetSetting(My.Application.Info.Title, "Nalepnica_C", "FontSifra_C", 8)

        BCVisina_C = GetSetting(My.Application.Info.Title, "Nalepnica_C", "BCVisina_C", 50)
        BCSirina_C = GetSetting(My.Application.Info.Title, "Nalepnica_C", "BCSirina_C", 120)
    End Sub

    Public Sub SnimiKljuceveZaNalepnicu()
        SaveSetting(My.Application.Info.Title, "Nalepnica", "XNaziv", XNaziv)
        SaveSetting(My.Application.Info.Title, "Nalepnica", "YNaziv", YNaziv)
        SaveSetting(My.Application.Info.Title, "Nalepnica", "XBarCod", XBarCod)
        SaveSetting(My.Application.Info.Title, "Nalepnica", "YBarCod", YBarCod)
        SaveSetting(My.Application.Info.Title, "Nalepnica", "XBCTTekst", XBCTTekst)
        SaveSetting(My.Application.Info.Title, "Nalepnica", "YBCTekst", YBCTekst)
        SaveSetting(My.Application.Info.Title, "Nalepnica", "XLokacija", XLokacija)
        SaveSetting(My.Application.Info.Title, "Nalepnica", "YLokacija", YLokacija)
        SaveSetting(My.Application.Info.Title, "Nalepnica", "XValuta", XValuta)
        SaveSetting(My.Application.Info.Title, "Nalepnica", "YValuta", YValuta)
        SaveSetting(My.Application.Info.Title, "Nalepnica", "XCena", XCena)
        SaveSetting(My.Application.Info.Title, "Nalepnica", "YCena", YCena)
        SaveSetting(My.Application.Info.Title, "Nalepnica", "XNazivKineski", XNazivKineski)
        SaveSetting(My.Application.Info.Title, "Nalepnica", "YNazivKineski", YNazivKineski)

        SaveSetting(My.Application.Info.Title, "Nalepnica", "HorizontalGap", HorizontalGap)
        SaveSetting(My.Application.Info.Title, "Nalepnica", "DeltaGap_mm", DeltaGap)
        SaveSetting(My.Application.Info.Title, "Nalepnica", "VerticalGap", VerticalGap)
        SaveSetting(My.Application.Info.Title, "Nalepnica", "SirinaNalepnice_mm", SirinaNalepnice_mm)
        SaveSetting(My.Application.Info.Title, "Nalepnica", "VisinaNalepnice_mm", VisinaNalepnice_mm)

        SaveSetting(My.Application.Info.Title, "Nalepnica", "FontNazivKineski", FontNazivKineski)
        SaveSetting(My.Application.Info.Title, "Nalepnica", "FontNaziv", FontNaziv)
        SaveSetting(My.Application.Info.Title, "Nalepnica", "FontBCTekst", FontBCTekst)
        SaveSetting(My.Application.Info.Title, "Nalepnica", "FontLokacija", FontLokacija)
        SaveSetting(My.Application.Info.Title, "Nalepnica", "FontValuta", FontValuta)
        SaveSetting(My.Application.Info.Title, "Nalepnica", "FontCena", FontCena)

        SaveSetting(My.Application.Info.Title, "Nalepnica", "BCVisina", BCVisina)
        SaveSetting(My.Application.Info.Title, "Nalepnica", "BCSirina", BCSirina)

        SaveSetting(My.Application.Info.Title, "Nalepnica", "XDatum", XDatum)
        SaveSetting(My.Application.Info.Title, "Nalepnica", "YDatum", YDatum)
        SaveSetting(My.Application.Info.Title, "Nalepnica", "FontDatum", FontDatum)
        SaveSetting(My.Application.Info.Title, "Nalepnica", "NalepnicaDatum", NalepnicaDatum)

        SaveSetting(My.Application.Info.Title, "Nalepnica", "GapNazivSrpskiLokacija", GapNazivSrpskiLokacija)
        SaveSetting(My.Application.Info.Title, "Nalepnica", "GapNazivKineskiCena", GapNazivKineskiCena)

        SaveSetting(My.Application.Info.Title, "Nalepnica_B", "XNaziv_B", XNaziv_B)
        SaveSetting(My.Application.Info.Title, "Nalepnica_B", "YNaziv_B", YNaziv_B)
        SaveSetting(My.Application.Info.Title, "Nalepnica_B", "XBarCod_B", XBarCod_B)
        SaveSetting(My.Application.Info.Title, "Nalepnica_B", "YBarCod_B", YBarCod_B)
        SaveSetting(My.Application.Info.Title, "Nalepnica_B", "XBCTTekst_B", XBCTTekst_B)
        SaveSetting(My.Application.Info.Title, "Nalepnica_B", "YBCTTekst_B", YBCTekst_B)
        SaveSetting(My.Application.Info.Title, "Nalepnica_B", "XLokacija_B", XLokacija_B)
        SaveSetting(My.Application.Info.Title, "Nalepnica_B", "YLokacija_B", YLokacija_B)
        SaveSetting(My.Application.Info.Title, "Nalepnica_B", "XValuta_B", XValuta_B)
        SaveSetting(My.Application.Info.Title, "Nalepnica_B", "YValuta_B", YValuta_B)
        SaveSetting(My.Application.Info.Title, "Nalepnica_B", "XCena_B", XCena_B)
        SaveSetting(My.Application.Info.Title, "Nalepnica_B", "YCena_B", YCena_B)
        SaveSetting(My.Application.Info.Title, "Nalepnica_B", "XNazivKineski_B", XNazivKineski_B)
        SaveSetting(My.Application.Info.Title, "Nalepnica_B", "YNazivKineski_B", YNazivKineski_B)
        SaveSetting(My.Application.Info.Title, "Nalepnica_B", "XDatum_B", XDatum_B)
        SaveSetting(My.Application.Info.Title, "Nalepnica_B", "YDatum_B", YDatum_B)
        SaveSetting(My.Application.Info.Title, "Nalepnica_B", "FontDatum_B", FontDatum_B)
        SaveSetting(My.Application.Info.Title, "Nalepnica_B", "HorizontalGap_B", HorizontalGap_B)
        SaveSetting(My.Application.Info.Title, "Nalepnica_B", "VerticalGap_B", VerticalGap_B)
        SaveSetting(My.Application.Info.Title, "Nalepnica_B", "SirinaNalepnice_mm_B", SirinaNalepnice_mm_B)
        SaveSetting(My.Application.Info.Title, "Nalepnica_B", "VisinaNalepnice_mm_B", VisinaNalepnice_mm_B)
        SaveSetting(My.Application.Info.Title, "Nalepnica_B", "FontNazivKineski_B", FontNazivKineski_B)
        SaveSetting(My.Application.Info.Title, "Nalepnica_B", "FontNaziv_B", FontNaziv_B)
        SaveSetting(My.Application.Info.Title, "Nalepnica_B", "FontBCTekst_B", FontBCTekst_B)
        SaveSetting(My.Application.Info.Title, "Nalepnica_B", "FontLokacija_B", FontLokacija_B)
        SaveSetting(My.Application.Info.Title, "Nalepnica_B", "FontValuta_B", FontValuta_B)
        SaveSetting(My.Application.Info.Title, "Nalepnica_B", "FontCena_B", FontCena_B)
        SaveSetting(My.Application.Info.Title, "Nalepnica_B", "XSifra_B", XSifra_B)
        SaveSetting(My.Application.Info.Title, "Nalepnica_B", "YSifra_B", YSifra_B)

        SaveSetting(My.Application.Info.Title, "Nalepnica_B", "BCVisina_B", BCVisina_B)
        SaveSetting(My.Application.Info.Title, "Nalepnica_B", "BCSirina_B", BCSirina_B)
        SaveSetting(My.Application.Info.Title, "Nalepnica_B", "DeltaGap_mm_B", DeltaGap_B)

        SaveSetting(My.Application.Info.Title, "Nalepnica_C", "XNaziv_C", XNaziv_C)
        SaveSetting(My.Application.Info.Title, "Nalepnica_C", "YNaziv_C", YNaziv_C)
        SaveSetting(My.Application.Info.Title, "Nalepnica_C", "XBarCod_C", XBarCod_C)
        SaveSetting(My.Application.Info.Title, "Nalepnica_C", "YBarCod_C", YBarCod_C)
        SaveSetting(My.Application.Info.Title, "Nalepnica_C", "XBCTekst_C", XBCTekst_C)
        SaveSetting(My.Application.Info.Title, "Nalepnica_C", "YBCTekst_C", YBCTekst_C)
        SaveSetting(My.Application.Info.Title, "Nalepnica_C", "XLokacija_C", XLokacija_C)
        SaveSetting(My.Application.Info.Title, "Nalepnica_C", "YLokacija_C", YLokacija_C)
        SaveSetting(My.Application.Info.Title, "Nalepnica_C", "XValuta_C", XValuta_C)
        SaveSetting(My.Application.Info.Title, "Nalepnica_C", "YValuta_C", YValuta_C)
        SaveSetting(My.Application.Info.Title, "Nalepnica_C", "XCena_C", XCena_C)
        SaveSetting(My.Application.Info.Title, "Nalepnica_C", "YCena_C", YCena_C)
        SaveSetting(My.Application.Info.Title, "Nalepnica_C", "XNazivKineski_C", XNazivKineski_C)
        SaveSetting(My.Application.Info.Title, "Nalepnica_C", "YNazivKineski_C", YNazivKineski_C)
        SaveSetting(My.Application.Info.Title, "Nalepnica_C", "XDatum_C", XDatum_C)
        SaveSetting(My.Application.Info.Title, "Nalepnica_C", "YDatum_C", YDatum_C)
        SaveSetting(My.Application.Info.Title, "Nalepnica_C", "FontDatum_C", FontDatum_C)
        SaveSetting(My.Application.Info.Title, "Nalepnica_C", "HorizontalGap_C", HorizontalGap_C)
        SaveSetting(My.Application.Info.Title, "Nalepnica_C", "VerticalGap_C", VerticalGap_C)
        SaveSetting(My.Application.Info.Title, "Nalepnica_C", "SirinaNalepnice_mm_C", SirinaNalepnice_mm_C)
        SaveSetting(My.Application.Info.Title, "Nalepnica_C", "VisinaNalepnice_mm_C", VisinaNalepnice_mm_C)
        SaveSetting(My.Application.Info.Title, "Nalepnica_C", "FontNazivKineski_C", FontNazivKineski_C)
        SaveSetting(My.Application.Info.Title, "Nalepnica_C", "FontNaziv_C", FontNaziv_C)
        SaveSetting(My.Application.Info.Title, "Nalepnica_C", "FontBCTekst_C", FontBCTekst_C)
        SaveSetting(My.Application.Info.Title, "Nalepnica_C", "FontLokacija_C", FontLokacija_C)
        SaveSetting(My.Application.Info.Title, "Nalepnica_C", "FontValuta_C", FontValuta_C)
        SaveSetting(My.Application.Info.Title, "Nalepnica_C", "FontCena_C", FontCena_C)
        SaveSetting(My.Application.Info.Title, "Nalepnica_C", "XSifra_C", XSifra_C)
        SaveSetting(My.Application.Info.Title, "Nalepnica_C", "YSifra_C", YSifra_C)
        SaveSetting(My.Application.Info.Title, "Nalepnica_C", "FontSifra_C", FontSifra_C)

        SaveSetting(My.Application.Info.Title, "Nalepnica_C", "BCVisina_C", BCVisina_C)
        SaveSetting(My.Application.Info.Title, "Nalepnica_C", "BCSirina_C", BCSirina_C)
        SaveSetting(My.Application.Info.Title, "Nalepnica_C", "DeltaGap_mm_C", DeltaGap_C)

    End Sub

    Private Async Sub StiglaPoruka2(sender As Object, e As MessageWS)
        Select Case e.MsgCode
            Case "PopisNovaStavka"
                If TekuciDokument = "PopisStavke" Then
                    Dispatcher.Invoke(Sub()
                                          TxtWS.Text = Recnik.DajRec("Nova stavka popisa ", Kineski) & e.ArtPopis.SifraArtikla
                                      End Sub)

                    If popis.IzabraniPopis = e.ArtPopis.BrojPopisa Then
                        popis.DodajNovuStavkuPopisa(e.ArtPopis)
                    End If

                    'Await popis.DajStavke(popis.IzabraniPopis)
                End If

            Case "PopisNoviPopis"
                If TekuciDokument = "Popis" Then
                    Dim rPopisi As List(Of Popis) = Await DajPopise()
                    popis.Popisi = rPopisi
                    popis.OsveziPopisnuListu()
                End If

            Case "PopisStavkaAzurirana"
                If TekuciDokument = "PopisStavke" Then

                    If popis.IzabraniPopis = e.ArtPopis.BrojPopisa Then
                        popis.AzurirajStavkuPopisa(e.ArtPopis)
                    End If

                    Dispatcher.Invoke(Sub()
                                          TxtWS.Text = Recnik.DajRec("Ažurirana stavka ", Kineski) & e.ArtPopis.SifraArtikla
                                      End Sub)
                End If
        End Select
    End Sub

    Private Function KineskiTekst(text As String) As Boolean
        Return Regex.IsMatch(text, "[\u3400-\u4DBF\u4E00-\u9FFF\uF900-\uFAFF]")
    End Function

    Public Event PropertyChanged As PropertyChangedEventHandler Implements INotifyPropertyChanged.PropertyChanged
    Protected Shadows Sub OnPropertyChanged(<CallerMemberName> Optional ByVal name As String = Nothing)
        RaiseEvent PropertyChanged(Me, New PropertyChangedEventArgs(name))
    End Sub
End Class
