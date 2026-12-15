Public Class Window1
    Dim Dict As New List(Of Translated)
    Dim WithEvents pf As New ProdavnicaFront
    Dim Proizvodi As New List(Of Artikal)
    Dim Postavke As New Setovanja


    Private Async Sub Window_Loaded(sender As Object, e As RoutedEventArgs)
        Me.Title = "FOXTECH Prodavnica V" & My.Application.Info.Version.ToString()
        tbArtikli.Text = Recnik.DajRec("Artikli", Kineski)
        tbRgp.Text = Recnik.DajRec("Kategorije", Kineski)
        tbProdavnica.Text = Recnik.DajRec("Prodavnica", Kineski)
        tbPodesavanja.Text = Recnik.DajRec("Podešavanja", Kineski)
        tbUlaz.Text = Recnik.DajRec("Ulaz/Print", Kineski)
        lblCurrentFunc.Content = Recnik.DajRec("FOXTECH Prodavnica", Kineski)


        StampaNalepnicaPriUnosu = GetSetting(My.Application.Info.Title, "Settings", "StampaNalepnicaPriUnosu", False)

        cmdProducts.ToolTip = Recnik.DajRec("Lista artikala sa cenama i lagerom", Kineski)
        cmdUlazStampa.ToolTip = Recnik.DajRec("Ulaz robe i štampa nalepnica", Kineski)
        cmdProdavnice.ToolTip = Recnik.DajRec("Lista prodavnica i kasa", Kineski)
        cmdCategories.ToolTip = Recnik.DajRec("Lista robnih grupa", Kineski)
        cmdPodesavanja.ToolTip = Recnik.DajRec("Podešavanja aplikacije", Kineski)
        cmdBack.ToolTip = Recnik.DajRec("Nazad na prethodni dokument", Kineski)

        TekuciDokument = ""

        Postavke = Await DajSetovanjaZaProdavnicu(True)

        Proizvodi = Await DajArtikle(PrijavljenaProdavnica, True)
    End Sub

    Private Sub Window_Closed(sender As Object, e As EventArgs)

    End Sub

    Private Async Sub cmdProducts_Click_1(sender As Object, e As RoutedEventArgs) Handles cmdProducts.Click
        Cursor = Cursors.Wait
        Proizvodi = Await DajArtikle(PrijavljenaProdavnica, True)
        'Proizvodi = Await DajSveArtikleAsync(PrijavljenaProdavnica)

        TekuciDokument = "Artikli"
        DokumentacioniPut.Add(TekuciDokument)

        Dim af As New ArtikliFront
        af.Prodavnica = PrijavljenaProdavnica
        af.modulGrid = modulGrid
        af.grdUlaz = grdUlaz
        af.sPanel = tbPanel
        af.mainPanel = mainPanel
        af.Artikli = Proizvodi
        af.SetInterface()

        Cursor = Cursors.Arrow
    End Sub

    Private Async Sub cmdCategories_Click(sender As Object, e As RoutedEventArgs) Handles cmdCategories.Click
        Cursor = Cursors.Wait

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

        Cursor = Cursors.Arrow
    End Sub

    Private Async Sub cmdPodesavanja_Click(sender As Object, e As RoutedEventArgs) Handles cmdPodesavanja.Click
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
        pf.grdUlaz = grdUlaz
        pf.Postavke = Postavke
        pf.SetInterface()

        pf.TxtIPLanServer.Text = KonekcijaAPI
        pf.TxtIPWebServer.Text = KonekcijaWeb
        pf.TxtStampac.Text = PrijavljeniBCPrinter
        pf.TxtUserName.Text = UserName
        pf.TxtPassword.Password = Password
    End Sub

    Private Sub cmdTrazi_Click(sender As Object, e As RoutedEventArgs)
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
            tmpArts = Proizvodi.Where(Function(x) SadrziDeo(x.NazivSrpski, txtTrazi.Text)).ToList()
            If tmpArts.Count > 0 Then
                Dim af As New ArtikliFront
                af.Prodavnica = PrijavljenaProdavnica
                af.modulGrid = modulGrid
                af.sPanel = tbPanel
                af.mainPanel = mainPanel
                af.Artikli = tmpArts
                af.SetInterface()
            Else
                tmpArts = Proizvodi.Where(Function(x) SadrziDeo(x.NazivKineski, txtTrazi.Text)).ToList()
                If tmpArts.Count > 0 Then
                    Dim af As New ArtikliFront
                    af.Prodavnica = PrijavljenaProdavnica
                    af.modulGrid = modulGrid
                    af.sPanel = tbPanel
                    af.mainPanel = mainPanel
                    af.Artikli = tmpArts
                    af.SetInterface()
                Else
                    MessageBox.Show(Recnik.DajRec("Nema rezultata pretrage", Kineski), Recnik.DajRec("Pretraga", Kineski), MessageBoxButton.OK, MessageBoxImage.Information)
                End If
            End If
        End If
    End Sub

    Private Sub txtTrazi_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If e.Key = Key.Enter Then
            e.Handled = True ' Prevents the default behavior of the Enter key
            cmdTrazi_Click(sender, e)
        End If
    End Sub

    Private Sub cmdUlazStampa_Click(sender As Object, e As RoutedEventArgs) Handles cmdUlazStampa.Click
        Dim Nalepnice As List(Of Nalepnica) = New List(Of Nalepnica)
        Dim suf As StampaUlazFront = New StampaUlazFront()

        TekuciDokument = "UlazStampa"
        DokumentacioniPut.Add(TekuciDokument)

        tbPanel.Children.Clear()
        suf.modulGrid = modulGrid
        suf.grdSrednji = grdUlaz
        suf.sPanel = tbPanel
        suf.Artikli = Proizvodi
        suf.mainPanel = mainPanel
        suf.Stavke = Nalepnice
        suf.Artikli = Proizvodi
        suf.SetInterface()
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
            End Select
            DokumentacioniPut.RemoveAt(DokumentacioniPut.Count - 1)
            DokumentacioniPut.RemoveAt(DokumentacioniPut.Count - 1)
        End If

        Cursor = Cursors.Arrow
    End Sub
End Class
