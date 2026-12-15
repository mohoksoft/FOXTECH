Imports System.IO
Imports System.Windows.Media.Imaging
Imports Microsoft.Win32

' Lojalnost -> Promo: sadrzaj za aplikaciju na telefonu (tabele LoyaltyPromo, LoyaltyUputstva, LoyaltySaglasnosti).
' - Reklame: strana "Novosti" - slika (smanjuje se na 800 px sirine, JPEG), naslov, opis, period prikazivanja
'   (od - do, nije obavezan), prikazi / sakrij i redosled
' - Uputstva: odeljci strane "Uputstva" (naslov, tekst, redosled, prikazi / sakrij);
'   odeljak sa nivoima aplikacija dodaje sama iz Lojalnost -> Nivoi
' - Saglasnost: verzije teksta saglasnosti za obradu podataka o licnosti. Na verziju na koju je pristao
'   bar jedan kupac tekst se vise ne menja - pravi se nova verzija. Novi kupac pristaje na vazecu verziju.
' Za sada se sve cuva u bazi prodavnice (kasnije prenos na centralni server, odakle cita aplikacija).
Partial Public Class LojalnostFront
    Private snimanjePromoUToku As Boolean

    Private Const MaxSirinaSlike As Integer = 800

    ' ---- Reklame ----
    Private Reklame As New List(Of LoyaltyPromo)
    Private izabranaReklama As LoyaltyPromo = Nothing   ' Nothing = nova reklama
    Private novaSlika As Byte() = Nothing                ' izabrana slika koja jos nije snimljena
    Private novaSlikaSirina As Integer
    Private novaSlikaVisina As Integer
    Private LblRezimPromo As New Label()
    Private TxtPromoNaslov As New TextBox()
    Private TxtPromoOpis As New TextBox()
    Private DatPromoOd As New DatePicker()
    Private DatPromoDo As New DatePicker()
    Private ChkPromoAktivan As New CheckBox()
    Private ImgPromoMala As New Image()
    Private GrdReklame As New DataGrid()
    Private ImgPregled As New Image()
    Private TbPregledNaslov As New TextBlock()
    Private TbPregledOpis As New TextBlock()

    ' ---- Uputstva ----
    Private Uputstva As New List(Of LoyaltyUputstvo)
    Private izabranoUputstvo As LoyaltyUputstvo = Nothing
    Private LblRezimUputstva As New Label()
    Private TxtUpNaslov As New TextBox()
    Private ChkUpAktivan As New CheckBox()
    Private TxtUpTekst As New TextBox()
    Private GrdUputstva As New DataGrid()
    Private TbNivoiUApp As New TextBlock()

    ' ---- Saglasnost ----
    Private Saglasnosti As New List(Of LoyaltySaglasnost)
    Private izabranaSaglasnost As LoyaltySaglasnost = Nothing
    Private LblRezimSaglasnosti As New Label()
    Private TxtSagVerzija As New TextBox()
    Private TxtSagNaslov As New TextBox()
    Private DatSagOd As New DatePicker()
    Private TxtSagTekst As New TextBox()
    Private GrdSaglasnosti As New DataGrid()
    Private TbSagNapomena As New TextBlock()

    Private Function UPromo() As Boolean
        Return prikaz = "REKLAME" OrElse prikaz = "UPUTSTVA" OrElse prikaz = "SAGLASNOST"
    End Function

#Region "Promo - zajednicko"
    ' Aplikacija otvara prvi deo (Reklame)
    Private Sub cmdAplikacija_Click(sender As Object, e As RoutedEventArgs)
        cmdReklame_Click(sender, e)
    End Sub

    Private Sub cmdReklame_Click(sender As Object, e As RoutedEventArgs)
        prikaz = "REKLAME"
        ButtonPanel()
        PrikaziReklame()
    End Sub

    Private Sub cmdUputstva_Click(sender As Object, e As RoutedEventArgs)
        prikaz = "UPUTSTVA"
        ButtonPanel()
        PrikaziUputstva()
    End Sub

    Private Sub cmdSaglasnost_Click(sender As Object, e As RoutedEventArgs)
        prikaz = "SAGLASNOST"
        ButtonPanel()
        PrikaziSaglasnosti()
    End Sub

    Private Sub cmdPromoNovo_Click(sender As Object, e As RoutedEventArgs)
        Select Case prikaz
            Case "REKLAME" : NovaReklama()
            Case "UPUTSTVA" : NovoUputstvo()
            Case "SAGLASNOST" : NovaSaglasnost()
        End Select
    End Sub

    Private Sub cmdPromoObrisi_Click(sender As Object, e As RoutedEventArgs)
        Select Case prikaz
            Case "REKLAME" : ObrisiReklamu()
            Case "UPUTSTVA" : ObrisiUputstvo()
            Case "SAGLASNOST" : ObrisiSaglasnost()
        End Select
    End Sub

    ' Labela + tekst polje u gornjoj traci (levo poravnat tekst), iznad kolone grida
    Private Function PoljePromo(naziv As String, labela As String, kolona As Integer, tab As Integer) As TextBox
        DodajLabelu(labela, kolona)
        Dim t As TextBox = DodajPolje(naziv, kolona, tab)
        t.TextAlignment = TextAlignment.Left
        Return t
    End Function

    Private Function NaslovDela(tekst As String) As Label
        Return New Label With {
            .Content = tekst,
            .FontSize = 14,
            .FontWeight = FontWeights.Bold,
            .Foreground = Brushes.White,
            .Margin = New Thickness(5, 4, 0, 0)
        }
    End Function

    ' Tasteri za redosled (iznad liste): samo strelice, okrugle ikonice kao Snimi / Odustani
    Private Function TasteriRedosleda(gore As RoutedEventHandler, dole As RoutedEventHandler) As StackPanel
        Dim sp As New StackPanel With {.Orientation = Orientation.Horizontal, .HorizontalAlignment = HorizontalAlignment.Right, .Margin = New Thickness(0, 1, 6, 0)}
        Dim bGore As Button = (New Taster()).DajTasterManji("cmdGore", "", Recnik.DajRec("Pomeri izabrani red jedno mesto gore", Kineski), "pack://application:,,,/icons/Gore.png", gore, 0, 0)
        Dim bDole As Button = (New Taster()).DajTasterManji("cmdDole", "", Recnik.DajRec("Pomeri izabrani red jedno mesto dole", Kineski), "pack://application:,,,/icons/Dole.png", dole, 0, 0)
        bGore.Margin = New Thickness(0, 0, 6, 0)
        bDole.Margin = New Thickness(0)
        sp.Children.Add(bGore)
        sp.Children.Add(bDole)
        Return sp
    End Function

    ' Tasteri gornje trake tacno iznad strelica Gore / Dole (desni kraj liste, vidi TasteriRedosleda):
    ' Snimi / Odustani iznad strelice gore, Novo / Obrisi iznad strelice dole, tanka linija izmedju.
    ' Vracaju se elementi sa pomakom od desne ivice liste; PratiDesnuIvicu ih postavlja kad lista dobije mesto.
    ' (vezani za ivicu liste, ne za kolonu - kolone se suze kad se pojavi klizac, a strelice ne)
    Private Function TasteriIznadRedosleda(snimi As RoutedEventHandler, odustani As RoutedEventHandler, opisSnimi As String,
                                           novo As Tuple(Of String, String, RoutedEventHandler, String),
                                           obrisi As Tuple(Of String, String, RoutedEventHandler, String)) As List(Of Tuple(Of FrameworkElement, Double))
        Dim elementi As New List(Of Tuple(Of FrameworkElement, Double))
        Dim uTraku = Sub(el As FrameworkElement, odDesno As Double)
                         Grid.SetRowSpan(el, 2)
                         el.HorizontalAlignment = HorizontalAlignment.Left
                         sPanel.Children.Add(el)
                         elementi.Add(Tuple.Create(el, odDesno))
                     End Sub
        ' Dole: 5 px od desne ivice liste (Margin strelica 6, Margin liste 1), Gore 6 px levo od Dole
        Const DoleX As Double = -37, GoreX As Double = -75
        uTraku((New Taster()).DajTasterManji("cmdSnimi", "", opisSnimi, "pack://application:,,,/icons/ok.png", snimi, TasterGore, 0), GoreX)
        uTraku((New Taster()).DajTasterManji("cmdOdustani", "", Recnik.DajRec("Odustani", Kineski), "pack://application:,,,/icons/cancel.png", odustani, TasterDole, 0), GoreX)
        Dim linija As Border = Taster.DajLiniju(0)
        linija.Height = 64
        linija.VerticalAlignment = VerticalAlignment.Top
        uTraku(linija, DoleX - 3)
        uTraku(IkonaRadnje(novo, TasterGore), DoleX)
        uTraku(IkonaRadnje(obrisi, TasterDole), DoleX)
        Return elementi
    End Function

    Private Sub PratiDesnuIvicu(lista As DataGrid, elementi As List(Of Tuple(Of FrameworkElement, Double)))
        Dim poslednjeDesno As Double = Double.NaN
        Dim pratiDesno As EventHandler =
            Sub(s, e)
                If Not lista.IsLoaded OrElse elementi(0).Item1.Parent IsNot sPanel Then Exit Sub
                Dim desnaIvica As Double
                Try
                    desnaIvica = lista.TranslatePoint(New System.Windows.Point(lista.ActualWidth, 0), sPanel).X
                Catch
                    Exit Sub
                End Try
                If Math.Abs(desnaIvica - poslednjeDesno) < 0.5 Then Exit Sub
                poslednjeDesno = desnaIvica
                For Each el In elementi
                    el.Item1.Margin = New Thickness(desnaIvica + el.Item2, el.Item1.Margin.Top, 0, 0)
                Next
            End Sub
        AddHandler lista.LayoutUpdated, pratiDesno
        AddHandler lista.Unloaded, Sub(s, e) RemoveHandler lista.LayoutUpdated, pratiDesno
    End Sub

    ' Glavni deo: levo lista (sa naslovom i tasterima), desno panel
    Private Sub RasporedListaDesno(naslovListe As String, lista As DataGrid, tasteri As UIElement, desno As UIElement, odnos As Double)
        Dim raspored As New Grid()
        raspored.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(odnos, GridUnitType.Star)})
        raspored.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1 - odnos, GridUnitType.Star)})

        Dim levo As New Grid()
        levo.RowDefinitions.Add(New RowDefinition With {.Height = GridLength.Auto})
        levo.RowDefinitions.Add(New RowDefinition With {.Height = New GridLength(1, GridUnitType.Star)})
        Dim zaglavlje As New Grid()
        zaglavlje.Children.Add(NaslovDela(naslovListe))
        If tasteri IsNot Nothing Then zaglavlje.Children.Add(tasteri)
        levo.Children.Add(zaglavlje)
        Grid.SetRow(lista, 1)
        levo.Children.Add(lista)

        Grid.SetColumn(desno, 1)
        raspored.Children.Add(levo)
        raspored.Children.Add(desno)
        mainPanel.Children.Add(raspored)
    End Sub

    Private Function Poruka(tekst As String, Optional slika As MessageBoxImage = MessageBoxImage.Information) As MessageBoxResult
        Return MessageBox.Show(Recnik.DajRec(tekst, Kineski), Recnik.DajRec("Aplikacija", Kineski), MessageBoxButton.OK, slika)
    End Function

    Private Function Pitanje(tekst As String) As Boolean
        Return MessageBox.Show(tekst, Recnik.DajRec("Aplikacija", Kineski), MessageBoxButton.YesNo, MessageBoxImage.Question) = MessageBoxResult.Yes
    End Function
#End Region

#Region "Promo - reklame"
    Private Sub PrikaziReklame()
        sPanel.Children.Clear()
        mainPanel.Children.Clear()

        ' ---- Gornja traka: podaci reklame iznad kolona liste reklama ----
        ' kolone GrdReklame: 0 Slika, 1 Naslov, 2 Opis, 3 Period (od i do), 4 Status (iznad nje Prikazi)
        Pk = New PoljaIznadKolona(sPanel)
        Const R As Double = PoljaIznadKolona.Razmak

        DodajLabelu(Recnik.DajRec("Slika", Kineski), 0)
        ' taster za sliku: okrugla ikonica kao i ostali tasteri trake, u visini polja; desno od njega umanjena slika
        Const SirinaSlika As Double = 32
        Dim cmdSlika As Button = (New Taster()).DajTasterManji("cmdIzaberiSliku", "", Recnik.DajRec("Izbor slike sa diska (preporučeno u odnosu 2:1, npr. 1600 x 800 px)", Kineski),
                                                               "pack://application:,,,/icons/Slika.png", AddressOf cmdIzaberiSliku_Click, PoljaIznadKolona.PoljeGore - 4, 0)
        cmdSlika.TabIndex = 5
        Grid.SetRowSpan(cmdSlika, 2)
        sPanel.Children.Add(cmdSlika)
        Pk.Poravnaj(0, cmdSlika)
        ImgPromoMala = New Image With {
            .Height = 25, .Stretch = Stretch.UniformToFill,
            .Margin = New Thickness(0, PoljaIznadKolona.PoljeGore, 0, 0), .HorizontalAlignment = HorizontalAlignment.Left, .VerticalAlignment = VerticalAlignment.Top}
        Grid.SetRowSpan(ImgPromoMala, 2)
        sPanel.Children.Add(ImgPromoMala)
        Pk.Poravnaj(0, ImgPromoMala, Function(w) SirinaSlika + R, Function(w) w - SirinaSlika - 2 * R)

        TxtPromoNaslov = PoljePromo("TxtPromoNaslov", Recnik.DajRec("Naslov", Kineski), 1, 0)
        TxtPromoOpis = PoljePromo("TxtPromoOpis", Recnik.DajRec("Opis", Kineski), 2, 1)

        ' period: dva datuma jedan pored drugog, svaki pola kolone
        Dim polaPerioda As Func(Of Double, Double) = Function(w) (w - 2 * R) / 2
        DodajLabelu(Recnik.DajRec("Prikazuje se od", Kineski), 3)
        DatPromoOd = DodajDatum(3, 2, Nothing, polaPerioda)
        DodajLabelu(Recnik.DajRec("do", Kineski), 3, Function(w) polaPerioda(w) + R)
        DatPromoDo = DodajDatum(3, 3, Function(w) polaPerioda(w) + R, polaPerioda)

        DodajLabelu(Recnik.DajRec("Prikaži", Kineski), 4)
        ChkPromoAktivan = DodajKvacicu(4, 4, Recnik.DajRec("Reklama se prikazuje u aplikaciji (u periodu od - do, ako je unet)", Kineski))

        ' Tasteri trake tacno iznad strelica Gore / Dole liste (kao kod Uputstava); prvi je Snimi
        Dim tasteriIznad = TasteriIznadRedosleda(AddressOf cmdSnimiReklamu_Click, AddressOf cmdOdustaniReklama_Click, Recnik.DajRec("Snimi reklamu", Kineski),
                                                 Radnja("Nova reklama", "Unos nove reklame", AddressOf cmdPromoNovo_Click, "NEW.png"),
                                                 Radnja("Obriši reklamu", "Brisanje izabrane reklame", AddressOf cmdPromoObrisi_Click, "Brisanje.png"))
        Dim cmdSnimiReklamu As Button = CType(tasteriIznad(0).Item1, Button)
        LblRezimPromo = RezimLabela()

        ' Enter: Naslov -> Opis -> od -> do -> Snimi
        PoljaIznadKolona.EnterLanac(TxtPromoNaslov, TxtPromoOpis, DatPromoOd, DatPromoDo, cmdSnimiReklamu)

        AddHandler TxtPromoNaslov.TextChanged, Sub(s, e) OsveziPregledReklame()
        AddHandler TxtPromoOpis.TextChanged, Sub(s, e) OsveziPregledReklame()

        ' ---- Lista reklama ----
        GrdReklame = NoviGrid("GrdReklame")
        Pk.PratiGrid(GrdReklame)
        PratiDesnuIvicu(GrdReklame, tasteriIznad)
        GrdReklame.RowHeight = 64
        Dim kolonaSlika As New DataGridTemplateColumn With {.Header = Recnik.DajRec("Slika", Kineski), .Width = New DataGridLength(130)}
        Dim fabrika As New FrameworkElementFactory(GetType(Image))
        fabrika.SetBinding(Image.SourceProperty, New Binding("SlikaPrikaz"))
        fabrika.SetValue(Image.StretchProperty, Stretch.UniformToFill)
        fabrika.SetValue(FrameworkElement.WidthProperty, 120.0)
        fabrika.SetValue(FrameworkElement.HeightProperty, 60.0)
        kolonaSlika.CellTemplate = New DataTemplate With {.VisualTree = fabrika}
        GrdReklame.Columns.Add(kolonaSlika)
        Dim prelom As New Style(GetType(TextBlock))
        prelom.Setters.Add(New Setter(TextBlock.TextWrappingProperty, TextWrapping.Wrap))
        prelom.Setters.Add(New Setter(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center))
        GrdReklame.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Naslov", Kineski), .Binding = New Binding("Naslov"), .Width = New DataGridLength(180), .ElementStyle = prelom})
        GrdReklame.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Opis", Kineski), .Binding = New Binding("Opis"), .Width = New DataGridLength(1, DataGridLengthUnitType.Star), .ElementStyle = prelom})
        GrdReklame.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Period", Kineski), .Binding = New Binding("PeriodPrikaz"), .Width = New DataGridLength(265), .ElementStyle = prelom})   ' 265: iznad nje dva cela datuma
        GrdReklame.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Status", Kineski), .Binding = New Binding("StatusPrikaz"), .Width = New DataGridLength(150), .ElementStyle = prelom})   ' 150: iznad nje Prikazi + tasteri iznad strelica

        Dim stilReda As New Style(GetType(DataGridRow))
        For Each st As String In {"SAKRIVENA", "ISTEKLA"}
            Dim t As New DataTrigger With {.Binding = New Binding("Status"), .Value = st}
            t.Setters.Add(New Setter(DataGridRow.ForegroundProperty, Brushes.Gray))
            stilReda.Triggers.Add(t)
        Next
        Dim ceka As New DataTrigger With {.Binding = New Binding("Status"), .Value = "CEKA"}
        ceka.Setters.Add(New Setter(DataGridRow.FontStyleProperty, FontStyles.Italic))
        stilReda.Triggers.Add(ceka)
        stilReda.Triggers.Add(SelektovanTrigger())
        GrdReklame.RowStyle = stilReda
        AddHandler GrdReklame.SelectionChanged, Sub(s, e)
                                                    Dim p As LoyaltyPromo = TryCast(GrdReklame.SelectedItem, LoyaltyPromo)
                                                    If p IsNot Nothing Then UcitajReklamuUFormu(p)
                                                End Sub

        ' ---- Desno: pregled kako reklama izgleda na telefonu ----
        Dim desno As New StackPanel With {.Margin = New Thickness(10, 0, 10, 0)}
        desno.Children.Add(NaslovDela(Recnik.DajRec("Pregled u aplikaciji (Novosti)", Kineski)))
        ImgPregled = New Image With {.Width = 340, .Height = 170, .Stretch = Stretch.UniformToFill}
        Dim okvirSlike As New Border With {.Width = 340, .Height = 170, .ClipToBounds = True, .Background = Brushes.LightGray, .Child = ImgPregled}
        TbPregledNaslov = New TextBlock With {.FontSize = 15, .FontWeight = FontWeights.Bold, .TextWrapping = TextWrapping.Wrap, .Margin = New Thickness(10, 8, 10, 2)}
        TbPregledOpis = New TextBlock With {.FontSize = 13, .Foreground = Brushes.DimGray, .TextWrapping = TextWrapping.Wrap, .Margin = New Thickness(10, 0, 10, 10)}
        Dim kartica As New StackPanel()
        kartica.Children.Add(okvirSlike)
        kartica.Children.Add(TbPregledNaslov)
        kartica.Children.Add(TbPregledOpis)
        desno.Children.Add(New Border With {
            .Width = 342, .HorizontalAlignment = HorizontalAlignment.Left, .Background = Brushes.White, .CornerRadius = New CornerRadius(12),
            .BorderBrush = Brushes.Gainsboro, .BorderThickness = New Thickness(1), .Margin = New Thickness(5, 4, 0, 0), .Child = kartica})
        desno.Children.Add(New TextBlock With {
            .Text = Recnik.DajRec("Aplikacija prikazuje reklame redom kao u listi: samo one koje su označene za prikaz i čiji je period u toku. " &
                                  "Slika se prikazuje u odnosu 2:1 (širina dva puta veća od visine) i program je smanjuje na 800 px širine.", Kineski),
            .FontSize = 13, .Foreground = Brushes.White, .TextWrapping = TextWrapping.Wrap, .Margin = New Thickness(5, 10, 0, 0)})

        RasporedListaDesno(Recnik.DajRec("Reklame (redosled kao u aplikaciji)", Kineski), GrdReklame,
                           TasteriRedosleda(Sub(s, e) PomeriReklamu(-1), Sub(s, e) PomeriReklamu(1)), desno, 0.62)

        OsveziReklame()
    End Sub

    Private Async Sub OsveziReklame(Optional selektujId As Integer = 0, Optional selektujPrvu As Boolean = False)
        Mouse.OverrideCursor = Cursors.Wait
        Reklame = Await DajLoyaltyPromo(Prodavnica)
        Mouse.OverrideCursor = Nothing
        GrdReklame.ItemsSource = Nothing
        GrdReklame.ItemsSource = Reklame

        Dim p As LoyaltyPromo = Nothing
        If selektujPrvu Then p = Reklame.FirstOrDefault()
        If p Is Nothing AndAlso selektujId > 0 Then p = Reklame.FirstOrDefault(Function(x) x.Id = selektujId)
        If p IsNot Nothing Then
            GrdReklame.SelectedItem = p
            GrdReklame.ScrollIntoView(p)
        Else
            NovaReklama()
        End If
    End Sub

    Private Sub NovaReklama()
        izabranaReklama = Nothing
        novaSlika = Nothing
        GrdReklame.UnselectAll()
        LblRezimPromo.Content = Recnik.DajRec("Nova reklama", Kineski)
        TxtPromoNaslov.Text = ""
        TxtPromoOpis.Text = ""
        DatPromoOd.SelectedDate = Nothing
        DatPromoDo.SelectedDate = Nothing
        ChkPromoAktivan.IsChecked = True
        ImgPromoMala.Source = Nothing
        OsveziPregledReklame()
        TxtPromoNaslov.Focus()
    End Sub

    Private Sub UcitajReklamuUFormu(p As LoyaltyPromo)
        izabranaReklama = p
        novaSlika = Nothing
        LblRezimPromo.Content = Recnik.DajRec("Izmena reklame", Kineski)
        TxtPromoNaslov.Text = p.Naslov
        TxtPromoOpis.Text = p.Opis
        DatPromoOd.SelectedDate = p.VaziOd
        DatPromoDo.SelectedDate = p.VaziDo
        ChkPromoAktivan.IsChecked = p.Aktivan
        ImgPromoMala.Source = p.SlikaPrikaz
        OsveziPregledReklame()
    End Sub

    ' Pregled prikazuje ono sto je trenutno u formi (i nesnimljenu sliku)
    Private Sub OsveziPregledReklame()
        Dim slika As ImageSource = Nothing
        If novaSlika IsNot Nothing Then
            slika = LoyaltyPromo.SlikaIzBajtova(novaSlika)
        ElseIf izabranaReklama IsNot Nothing Then
            slika = izabranaReklama.SlikaPrikaz
        End If
        ImgPregled.Source = slika
        TbPregledNaslov.Text = If(TxtPromoNaslov.Text.Trim() = "", Recnik.DajRec("Naslov reklame", Kineski), TxtPromoNaslov.Text.Trim())
        TbPregledOpis.Text = TxtPromoOpis.Text.Trim()
    End Sub

    Private Sub cmdIzaberiSliku_Click(sender As Object, e As RoutedEventArgs)
        Dim dlg As New OpenFileDialog With {
            .Title = Recnik.DajRec("Slika reklame", Kineski),
            .Filter = Recnik.DajRec("Slike", Kineski) & " (*.jpg;*.jpeg;*.png;*.bmp;*.gif)|*.jpg;*.jpeg;*.png;*.bmp;*.gif"
        }
        If dlg.ShowDialog() <> True Then Exit Sub
        Try
            novaSlika = PripremiSliku(dlg.FileName, novaSlikaSirina, novaSlikaVisina)
            ImgPromoMala.Source = LoyaltyPromo.SlikaIzBajtova(novaSlika)
            OsveziPregledReklame()
        Catch ex As Exception
            novaSlika = Nothing
            Poruka(Recnik.DajRec("Slika ne može da se otvori.", Kineski) & vbCrLf & ex.Message, MessageBoxImage.Warning)
        End Try
    End Sub

    ' Slika se smanjuje na najvise 800 px sirine i snima kao JPEG (providni delovi postaju beli)
    Private Function PripremiSliku(putanja As String, ByRef sirina As Integer, ByRef visina As Integer) As Byte()
        Dim izvor As New BitmapImage()
        izvor.BeginInit()
        izvor.CacheOption = BitmapCacheOption.OnLoad
        izvor.UriSource = New Uri(putanja)
        izvor.EndInit()

        Dim razmera As Double = Math.Min(1.0, MaxSirinaSlike / CDbl(izvor.PixelWidth))
        sirina = Math.Max(1, CInt(Math.Round(izvor.PixelWidth * razmera)))
        visina = Math.Max(1, CInt(Math.Round(izvor.PixelHeight * razmera)))

        Dim dv As New DrawingVisual()
        Using dc As DrawingContext = dv.RenderOpen()
            dc.DrawRectangle(Brushes.White, Nothing, New Rect(0, 0, sirina, visina))
            dc.DrawImage(izvor, New Rect(0, 0, sirina, visina))
        End Using
        Dim rtb As New RenderTargetBitmap(sirina, visina, 96, 96, PixelFormats.Pbgra32)
        rtb.Render(dv)

        Dim enc As New JpegBitmapEncoder With {.QualityLevel = 82}
        enc.Frames.Add(BitmapFrame.Create(rtb))
        Using ms As New MemoryStream()
            enc.Save(ms)
            Return ms.ToArray()
        End Using
    End Function

    Private Sub cmdOdustaniReklama_Click(sender As Object, e As RoutedEventArgs)
        If izabranaReklama IsNot Nothing Then UcitajReklamuUFormu(izabranaReklama) Else NovaReklama()
    End Sub

    ' dupli klik / drzan Enter ne sme dva puta da snimi (duplikat)
    Private Async Sub cmdSnimiReklamu_Click(sender As Object, e As RoutedEventArgs)
        If snimanjePromoUToku Then Return
        snimanjePromoUToku = True
        Try
            Await cmdSnimiReklamu_ClickPosao()
        Finally
            snimanjePromoUToku = False
        End Try
    End Sub

    Private Async Function cmdSnimiReklamu_ClickPosao() As Task
        If TxtPromoNaslov.Text.Trim() = "" Then
            Poruka("Unesite naslov reklame.", MessageBoxImage.Warning)
            TxtPromoNaslov.Focus()
            Return
        End If
        If izabranaReklama Is Nothing AndAlso novaSlika Is Nothing Then
            Poruka("Izaberite sliku reklame.", MessageBoxImage.Warning)
            Return
        End If
        If DatPromoOd.SelectedDate.HasValue AndAlso DatPromoDo.SelectedDate.HasValue AndAlso DatPromoOd.SelectedDate.Value > DatPromoDo.SelectedDate.Value Then
            Poruka("Datum početka prikazivanja mora biti pre datuma kraja.", MessageBoxImage.Warning)
            Return
        End If

        Dim p As New LoyaltyPromo With {
            .Id = If(izabranaReklama IsNot Nothing, izabranaReklama.Id, 0),
            .Prodavnica = Prodavnica,
            .Naslov = TxtPromoNaslov.Text.Trim(),
            .Opis = TxtPromoOpis.Text.Trim(),
            .Slika = novaSlika,
            .SlikaTip = "image/jpeg",
            .Sirina = If(novaSlika IsNot Nothing, novaSlikaSirina, CType(Nothing, Integer?)),
            .Visina = If(novaSlika IsNot Nothing, novaSlikaVisina, CType(Nothing, Integer?)),
            .VaziOd = DatPromoOd.SelectedDate,
            .VaziDo = DatPromoDo.SelectedDate,
            .Aktivan = ChkPromoAktivan.IsChecked = True,
            .Korisnik = UserName
        }
        Mouse.OverrideCursor = Cursors.Wait
        Dim r As Response = Await SnimiLoyaltyPromo(p)
        Mouse.OverrideCursor = Nothing
        If r.Status = "OK" Then
            OsveziReklame(p.Id, p.Id = 0)   ' nova reklama je prva u listi
        Else
            Poruka(Recnik.DajRec("Reklama nije snimljena.", Kineski) & vbCrLf & Recnik.DajRec(r.Message, Kineski), MessageBoxImage.Error)
        End If
    End Function

    Private Async Sub ObrisiReklamu()
        Dim p As LoyaltyPromo = TryCast(GrdReklame.SelectedItem, LoyaltyPromo)
        If p Is Nothing Then
            Poruka("Izaberite reklamu u listi.")
            Exit Sub
        End If
        If Not Pitanje(Recnik.DajRec("Obrisati reklamu", Kineski) & " """ & p.Naslov & """? " &
                       Recnik.DajRec("Ako želite samo da je privremeno uklonite iz aplikacije, isključite polje Prikaži.", Kineski)) Then Exit Sub
        Dim r As Response = Await ObrisiLoyaltyPromo(Prodavnica, p.Id)
        If r.Status = "OK" Then
            OsveziReklame()
        Else
            Poruka(Recnik.DajRec(r.Message, Kineski), MessageBoxImage.Error)
        End If
    End Sub

    Private Async Sub PomeriReklamu(smer As Integer)
        Dim p As LoyaltyPromo = TryCast(GrdReklame.SelectedItem, LoyaltyPromo)
        If p Is Nothing Then
            Poruka("Izaberite reklamu u listi.")
            Exit Sub
        End If
        Dim r As Response = Await PomeriLoyaltyPromo(Prodavnica, p.Id, smer)
        If r.Status = "OK" Then
            OsveziReklame(p.Id)
        Else
            Poruka(Recnik.DajRec(r.Message, Kineski), MessageBoxImage.Error)
        End If
    End Sub
#End Region

#Region "Promo - uputstva"
    Private Sub PrikaziUputstva()
        sPanel.Children.Clear()
        mainPanel.Children.Clear()

        ' ---- Gornja traka iznad kolona liste odeljaka ----
        ' kolone GrdUputstva: 0 #, 1 Naslov, 2 Status (iznad nje Prikazi), 3 Izmenjeno
        Pk = New PoljaIznadKolona(sPanel)
        TxtUpNaslov = PoljePromo("TxtUpNaslov", Recnik.DajRec("Naslov odeljka", Kineski), 1, 0)
        DodajLabelu(Recnik.DajRec("Prikaži", Kineski), 2)
        ChkUpAktivan = DodajKvacicu(2, 1, Recnik.DajRec("Odeljak se prikazuje u aplikaciji", Kineski))
        ' Tasteri trake tacno iznad strelica Gore / Dole liste (vidi TasteriIznadRedosleda)
        Dim tasteriIznad = TasteriIznadRedosleda(AddressOf cmdSnimiUputstvo_Click, AddressOf cmdOdustaniUputstvo_Click, Recnik.DajRec("Snimi odeljak", Kineski),
                                                 Radnja("Novi odeljak", "Unos novog odeljka uputstva", AddressOf cmdPromoNovo_Click, "NEW.png"),
                                                 Radnja("Obriši odeljak", "Brisanje izabranog odeljka", AddressOf cmdPromoObrisi_Click, "Brisanje.png"))
        LblRezimUputstva = RezimLabela()

        GrdUputstva = NoviGrid("GrdUputstva")
        Pk.PratiGrid(GrdUputstva)
        PratiDesnuIvicu(GrdUputstva, tasteriIznad)
        GrdUputstva.Columns.Add(New DataGridTextColumn With {.Header = "#", .Binding = New Binding("Redosled"), .Width = New DataGridLength(40)})
        GrdUputstva.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Naslov", Kineski), .Binding = New Binding("Naslov"), .Width = New DataGridLength(1, DataGridLengthUnitType.Star)})
        GrdUputstva.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Status", Kineski), .Binding = New Binding("StatusPrikaz"), .Width = New DataGridLength(110)})
        GrdUputstva.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Izmenjeno", Kineski), .Binding = New Binding("VremeIzmene") With {.StringFormat = "dd.MM.yyyy HH:mm"}, .Width = New DataGridLength(130)})
        Dim stilReda As New Style(GetType(DataGridRow))
        Dim sakriven As New DataTrigger With {.Binding = New Binding("Aktivan"), .Value = False}
        sakriven.Setters.Add(New Setter(DataGridRow.ForegroundProperty, Brushes.Gray))
        stilReda.Triggers.Add(sakriven)
        stilReda.Triggers.Add(SelektovanTrigger())
        GrdUputstva.RowStyle = stilReda
        AddHandler GrdUputstva.SelectionChanged, Sub(s, e)
                                                     Dim u As LoyaltyUputstvo = TryCast(GrdUputstva.SelectedItem, LoyaltyUputstvo)
                                                     If u IsNot Nothing Then UcitajUputstvoUFormu(u)
                                                 End Sub

        ' desno: tekst odeljka i napomena o odeljku sa nivoima
        Dim desno As New Grid With {.Margin = New Thickness(10, 0, 10, 0)}
        desno.RowDefinitions.Add(New RowDefinition With {.Height = GridLength.Auto})
        desno.RowDefinitions.Add(New RowDefinition With {.Height = New GridLength(1, GridUnitType.Star)})
        desno.RowDefinitions.Add(New RowDefinition With {.Height = GridLength.Auto})
        desno.Children.Add(NaslovDela(Recnik.DajRec("Tekst odeljka", Kineski)))
        TxtUpTekst = New TextBox With {
            .FontSize = 14, .TextWrapping = TextWrapping.Wrap, .AcceptsReturn = True, .TabIndex = 2,
            .VerticalScrollBarVisibility = ScrollBarVisibility.Auto, .Margin = New Thickness(5, 0, 0, 0)}
        Grid.SetRow(TxtUpTekst, 1)
        desno.Children.Add(TxtUpTekst)
        ' Enter u naslovu -> tekst odeljka (u tekstu Enter pravi novi red)
        PoljaIznadKolona.EnterLanac(TxtUpNaslov, TxtUpTekst)
        TbNivoiUApp = New TextBlock With {.FontSize = 13, .Foreground = Brushes.White, .TextWrapping = TextWrapping.Wrap, .Margin = New Thickness(5, 8, 0, 4)}
        Grid.SetRow(TbNivoiUApp, 2)
        desno.Children.Add(TbNivoiUApp)

        RasporedListaDesno(Recnik.DajRec("Odeljci uputstava (redosled kao u aplikaciji)", Kineski), GrdUputstva,
                           TasteriRedosleda(Sub(s, e) PomeriUputstvo(-1), Sub(s, e) PomeriUputstvo(1)), desno, 0.42)

        PrikaziNivoeUAplikaciji()
        OsveziUputstva()
    End Sub

    ' Odeljak "Nivoi" aplikacija pravi sama iz nivoa tekuceg perioda (Lojalnost -> Nivoi)
    Private Async Sub PrikaziNivoeUAplikaciji()
        Dim periodi As List(Of LoyaltyPeriod) = Await DajLoyaltyPeriode(Prodavnica)
        Dim tekuci As LoyaltyPeriod = periodi.FirstOrDefault(Function(x) x.Status = "TEKUCI")
        Dim tekst As String = Recnik.DajRec("Posle ovih odeljaka aplikacija sama prikazuje odeljak Nivoi (iz Lojalnost → Nivoi, tekući period):", Kineski)
        If tekuci Is Nothing OrElse tekuci.Nivoi.Count = 0 Then
            tekst &= vbCrLf & Recnik.DajRec("danas nije ni u jednom obračunskom periodu", Kineski)
        Else
            tekst &= vbCrLf & tekuci.DatumOd.ToString("dd.MM.yyyy") & " - " & tekuci.DatumDo.ToString("dd.MM.yyyy") & ": " &
                     String.Join(",  ", tekuci.Nivoi.OrderBy(Function(n) n.Redosled).Select(Function(n) n.Naziv & " " & Recnik.DajRec("od", Kineski) & " " & n.PragTokena.ToString("N0") & " " & Recnik.DajRec("tokena", Kineski) & " - " & n.Popust.ToString("0.##") & "%"))
        End If
        TbNivoiUApp.Text = tekst
    End Sub

    Private Async Sub OsveziUputstva(Optional selektujId As Integer = 0, Optional selektujPoslednje As Boolean = False)
        Uputstva = Await DajLoyaltyUputstva(Prodavnica)
        GrdUputstva.ItemsSource = Nothing
        GrdUputstva.ItemsSource = Uputstva

        Dim u As LoyaltyUputstvo = Nothing
        If selektujPoslednje Then u = Uputstva.LastOrDefault()
        If u Is Nothing AndAlso selektujId > 0 Then u = Uputstva.FirstOrDefault(Function(x) x.Id = selektujId)
        If u Is Nothing AndAlso selektujId = 0 AndAlso Not selektujPoslednje Then u = Uputstva.FirstOrDefault()
        If u IsNot Nothing Then
            GrdUputstva.SelectedItem = u
            GrdUputstva.ScrollIntoView(u)
        Else
            NovoUputstvo()
        End If
    End Sub

    Private Sub NovoUputstvo()
        izabranoUputstvo = Nothing
        GrdUputstva.UnselectAll()
        LblRezimUputstva.Content = Recnik.DajRec("Novi odeljak", Kineski)
        TxtUpNaslov.Text = ""
        TxtUpTekst.Text = ""
        ChkUpAktivan.IsChecked = True
        TxtUpNaslov.Focus()
    End Sub

    Private Sub UcitajUputstvoUFormu(u As LoyaltyUputstvo)
        izabranoUputstvo = u
        LblRezimUputstva.Content = Recnik.DajRec("Izmena odeljka", Kineski)
        TxtUpNaslov.Text = u.Naslov
        TxtUpTekst.Text = u.Tekst
        ChkUpAktivan.IsChecked = u.Aktivan
    End Sub

    Private Sub cmdOdustaniUputstvo_Click(sender As Object, e As RoutedEventArgs)
        If izabranoUputstvo IsNot Nothing Then UcitajUputstvoUFormu(izabranoUputstvo) Else NovoUputstvo()
    End Sub

    ' dupli klik / drzan Enter ne sme dva puta da snimi (duplikat)
    Private Async Sub cmdSnimiUputstvo_Click(sender As Object, e As RoutedEventArgs)
        If snimanjePromoUToku Then Return
        snimanjePromoUToku = True
        Try
            Await cmdSnimiUputstvo_ClickPosao()
        Finally
            snimanjePromoUToku = False
        End Try
    End Sub

    Private Async Function cmdSnimiUputstvo_ClickPosao() As Task
        If TxtUpNaslov.Text.Trim() = "" Then
            Poruka("Unesite naslov odeljka.", MessageBoxImage.Warning)
            TxtUpNaslov.Focus()
            Return
        End If
        If TxtUpTekst.Text.Trim() = "" Then
            Poruka("Unesite tekst odeljka.", MessageBoxImage.Warning)
            TxtUpTekst.Focus()
            Return
        End If
        Dim u As New LoyaltyUputstvo With {
            .Id = If(izabranoUputstvo IsNot Nothing, izabranoUputstvo.Id, 0),
            .Prodavnica = Prodavnica,
            .Naslov = TxtUpNaslov.Text.Trim(),
            .Tekst = TxtUpTekst.Text.Trim(),
            .Aktivan = ChkUpAktivan.IsChecked = True,
            .Korisnik = UserName
        }
        Dim r As Response = Await SnimiLoyaltyUputstvo(u)
        If r.Status = "OK" Then
            OsveziUputstva(u.Id, u.Id = 0)   ' novi odeljak je poslednji
        Else
            Poruka(Recnik.DajRec("Odeljak nije snimljen.", Kineski) & vbCrLf & Recnik.DajRec(r.Message, Kineski), MessageBoxImage.Error)
        End If
    End Function

    Private Async Sub ObrisiUputstvo()
        Dim u As LoyaltyUputstvo = TryCast(GrdUputstva.SelectedItem, LoyaltyUputstvo)
        If u Is Nothing Then
            Poruka("Izaberite odeljak u listi.")
            Exit Sub
        End If
        If Not Pitanje(Recnik.DajRec("Obrisati odeljak", Kineski) & " """ & u.Naslov & """?") Then Exit Sub
        Dim r As Response = Await ObrisiLoyaltyUputstvo(Prodavnica, u.Id)
        If r.Status = "OK" Then
            OsveziUputstva()
        Else
            Poruka(Recnik.DajRec(r.Message, Kineski), MessageBoxImage.Error)
        End If
    End Sub

    Private Async Sub PomeriUputstvo(smer As Integer)
        Dim u As LoyaltyUputstvo = TryCast(GrdUputstva.SelectedItem, LoyaltyUputstvo)
        If u Is Nothing Then
            Poruka("Izaberite odeljak u listi.")
            Exit Sub
        End If
        Dim r As Response = Await PomeriLoyaltyUputstvo(Prodavnica, u.Id, smer)
        If r.Status = "OK" Then
            OsveziUputstva(u.Id)
        Else
            Poruka(Recnik.DajRec(r.Message, Kineski), MessageBoxImage.Error)
        End If
    End Sub
#End Region

#Region "Promo - saglasnost"
    Private Sub PrikaziSaglasnosti()
        sPanel.Children.Clear()
        mainPanel.Children.Clear()

        ' ---- Gornja traka iznad kolona liste verzija ----
        ' kolone GrdSaglasnosti: 0 Verzija, 1 Naslov, 2 Vazi od, 3 Status, 4 Kupaca
        Pk = New PoljaIznadKolona(sPanel)
        TxtSagVerzija = PoljePromo("TxtSagVerzija", Recnik.DajRec("Verzija", Kineski), 0, 0)
        TxtSagNaslov = PoljePromo("TxtSagNaslov", Recnik.DajRec("Naslov", Kineski), 1, 1)
        DodajLabelu(Recnik.DajRec("Važi od", Kineski), 2)
        DatSagOd = DodajDatum(2, 2)
        DodajSnimiOdustani(2, AddressOf cmdSnimiSaglasnost_Click, AddressOf cmdOdustaniSaglasnost_Click, Recnik.DajRec("Snimi verziju saglasnosti", Kineski))
        DodajRadnjeUTraci(2, Radnja("Nova verzija", "Nova verzija teksta saglasnosti", AddressOf cmdPromoNovo_Click, "NEW.png"),
                             Radnja("Obriši verziju", "Brisanje izabrane verzije", AddressOf cmdPromoObrisi_Click, "Brisanje.png"))
        LblRezimSaglasnosti = RezimLabela()

        GrdSaglasnosti = NoviGrid("GrdSaglasnosti")
        Pk.PratiGrid(GrdSaglasnosti)
        Dim desnoP As New Style(GetType(TextBlock))
        desnoP.Setters.Add(New Setter(TextBlock.TextAlignmentProperty, TextAlignment.Right))
        GrdSaglasnosti.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Verzija", Kineski), .Binding = New Binding("Verzija"), .Width = New DataGridLength(70)})
        GrdSaglasnosti.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Naslov", Kineski), .Binding = New Binding("Naslov"), .Width = New DataGridLength(1, DataGridLengthUnitType.Star)})
        GrdSaglasnosti.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Važi od", Kineski), .Binding = New Binding("VaziOd") With {.StringFormat = "dd.MM.yyyy HH:mm"}, .Width = New DataGridLength(130)})
        GrdSaglasnosti.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Status", Kineski), .Binding = New Binding("StatusPrikaz"), .Width = New DataGridLength(80)})
        GrdSaglasnosti.Columns.Add(New DataGridTextColumn With {.Header = Recnik.DajRec("Kupaca", Kineski), .Binding = New Binding("BrojKupaca") With {.StringFormat = "N0"}, .Width = New DataGridLength(70), .ElementStyle = desnoP})
        Dim stilReda As New Style(GetType(DataGridRow))
        Dim vazeca As New DataTrigger With {.Binding = New Binding("Status"), .Value = "VAZECA"}
        vazeca.Setters.Add(New Setter(DataGridRow.FontWeightProperty, FontWeights.Bold))
        vazeca.Setters.Add(New Setter(DataGridRow.BackgroundProperty, New SolidColorBrush(ColorConverter.ConvertFromString("#FFDDEFD9"))))
        stilReda.Triggers.Add(vazeca)
        Dim ranija As New DataTrigger With {.Binding = New Binding("Status"), .Value = "RANIJA"}
        ranija.Setters.Add(New Setter(DataGridRow.ForegroundProperty, Brushes.Gray))
        stilReda.Triggers.Add(ranija)
        stilReda.Triggers.Add(SelektovanTrigger())
        GrdSaglasnosti.RowStyle = stilReda
        AddHandler GrdSaglasnosti.SelectionChanged, Sub(s, e)
                                                        Dim sg As LoyaltySaglasnost = TryCast(GrdSaglasnosti.SelectedItem, LoyaltySaglasnost)
                                                        If sg IsNot Nothing Then UcitajSaglasnostUFormu(sg)
                                                    End Sub

        Dim desno As New Grid With {.Margin = New Thickness(10, 0, 10, 0)}
        desno.RowDefinitions.Add(New RowDefinition With {.Height = GridLength.Auto})
        desno.RowDefinitions.Add(New RowDefinition With {.Height = New GridLength(1, GridUnitType.Star)})
        desno.RowDefinitions.Add(New RowDefinition With {.Height = GridLength.Auto})
        desno.Children.Add(NaslovDela(Recnik.DajRec("Tekst saglasnosti", Kineski)))
        TxtSagTekst = New TextBox With {
            .FontSize = 14, .TextWrapping = TextWrapping.Wrap, .AcceptsReturn = True, .TabIndex = 3,
            .VerticalScrollBarVisibility = ScrollBarVisibility.Auto, .Margin = New Thickness(5, 0, 0, 0)}
        Grid.SetRow(TxtSagTekst, 1)
        desno.Children.Add(TxtSagTekst)
        ' Enter: Verzija -> Naslov -> Vazi od -> tekst (u tekstu Enter pravi novi red)
        PoljaIznadKolona.EnterLanac(TxtSagVerzija, TxtSagNaslov, DatSagOd, TxtSagTekst)
        TbSagNapomena = New TextBlock With {.FontSize = 13, .Foreground = Brushes.White, .TextWrapping = TextWrapping.Wrap, .Margin = New Thickness(5, 8, 0, 4)}
        Grid.SetRow(TbSagNapomena, 2)
        desno.Children.Add(TbSagNapomena)

        RasporedListaDesno(Recnik.DajRec("Verzije saglasnosti (novi kupac pristaje na važeću)", Kineski), GrdSaglasnosti, Nothing, desno, 0.5)

        OsveziSaglasnosti()
    End Sub

    Private Async Sub OsveziSaglasnosti(Optional selektujVerziju As String = Nothing)
        Saglasnosti = Await DajLoyaltySaglasnosti(Prodavnica)
        GrdSaglasnosti.ItemsSource = Nothing
        GrdSaglasnosti.ItemsSource = Saglasnosti

        Dim sg As LoyaltySaglasnost = Nothing
        If selektujVerziju IsNot Nothing Then sg = Saglasnosti.FirstOrDefault(Function(x) x.Verzija = selektujVerziju)
        If sg Is Nothing Then sg = Saglasnosti.FirstOrDefault(Function(x) x.Status = "VAZECA")
        If sg Is Nothing Then sg = Saglasnosti.FirstOrDefault()
        If sg IsNot Nothing Then
            GrdSaglasnosti.SelectedItem = sg
            GrdSaglasnosti.ScrollIntoView(sg)
        Else
            NovaSaglasnost()
        End If
    End Sub

    ' Nova verzija: predlaze se sledeci broj verzije, a naslov i tekst se prepisuju iz vazece (pa se menjaju)
    Private Sub NovaSaglasnost()
        Dim osnova As LoyaltySaglasnost = If(Saglasnosti.FirstOrDefault(Function(x) x.Status = "VAZECA"), Saglasnosti.FirstOrDefault())
        izabranaSaglasnost = Nothing
        GrdSaglasnosti.UnselectAll()
        LblRezimSaglasnosti.Content = Recnik.DajRec("Nova verzija", Kineski)
        TxtSagVerzija.Text = SledecaVerzija()
        TxtSagNaslov.Text = If(osnova IsNot Nothing, osnova.Naslov, Recnik.DajRec("Saglasnost za obradu podataka o ličnosti", Kineski))
        TxtSagTekst.Text = If(osnova IsNot Nothing, osnova.Tekst, "")
        DatSagOd.SelectedDate = Today
        PostaviIzmenuSaglasnosti(True)
        TbSagNapomena.Text = Recnik.DajRec("Nova verzija važi od izabranog dana (danas = odmah). Od tada novi kupci pristaju na nju; kupci koji su pristali na raniju verziju ostaju vezani za nju.", Kineski)
        TxtSagTekst.Focus()
    End Sub

    ' Sledeca verzija: 1.0 -> 1.1, 1.9 -> 1.10; ako oznake nisu brojevi, predlaze se 1.0
    Private Function SledecaVerzija() As String
        Dim najveca As Version = Nothing
        For Each sg As LoyaltySaglasnost In Saglasnosti
            Dim v As Version = Nothing
            If Version.TryParse(If(sg.Verzija, ""), v) AndAlso (najveca Is Nothing OrElse v > najveca) Then najveca = v
        Next
        If najveca Is Nothing Then Return If(Saglasnosti.Count = 0, "1.0", "")
        Return najveca.Major & "." & (Math.Max(najveca.Minor, 0) + 1)
    End Function

    Private Sub UcitajSaglasnostUFormu(sg As LoyaltySaglasnost)
        izabranaSaglasnost = sg
        LblRezimSaglasnosti.Content = Recnik.DajRec("Verzija", Kineski) & " " & sg.Verzija & " (" & sg.StatusPrikaz & ")"
        TxtSagVerzija.Text = sg.Verzija
        TxtSagNaslov.Text = sg.Naslov
        TxtSagTekst.Text = sg.Tekst
        DatSagOd.SelectedDate = sg.VaziOd.Date
        PostaviIzmenuSaglasnosti(Not sg.Zakljucana)
        If sg.Zakljucana Then
            TbSagNapomena.Text = Recnik.DajRec("Na ovu verziju je pristalo kupaca", Kineski) & ": " & sg.BrojKupaca & ". " &
                                 Recnik.DajRec("Tekst više ne može da se menja - za izmenu napravite novu verziju (taster Nova verzija).", Kineski)
        Else
            TbSagNapomena.Text = Recnik.DajRec("Na ovu verziju još nije pristao nijedan kupac, pa može da se menja i briše.", Kineski)
        End If
    End Sub

    Private Sub PostaviIzmenuSaglasnosti(moze As Boolean)
        TxtSagVerzija.IsReadOnly = Not moze
        TxtSagNaslov.IsReadOnly = Not moze
        TxtSagTekst.IsReadOnly = Not moze
        DatSagOd.IsEnabled = moze
        Dim pozadina As Brush = If(moze, Brushes.White, Brushes.WhiteSmoke)
        TxtSagVerzija.Background = pozadina
        TxtSagNaslov.Background = pozadina
        TxtSagTekst.Background = pozadina
    End Sub

    Private Sub cmdOdustaniSaglasnost_Click(sender As Object, e As RoutedEventArgs)
        If izabranaSaglasnost IsNot Nothing Then UcitajSaglasnostUFormu(izabranaSaglasnost) Else NovaSaglasnost()
    End Sub

    ' dupli klik / drzan Enter ne sme dva puta da snimi (duplikat)
    Private Async Sub cmdSnimiSaglasnost_Click(sender As Object, e As RoutedEventArgs)
        If snimanjePromoUToku Then Return
        snimanjePromoUToku = True
        Try
            Await cmdSnimiSaglasnost_ClickPosao()
        Finally
            snimanjePromoUToku = False
        End Try
    End Sub

    Private Async Function cmdSnimiSaglasnost_ClickPosao() As Task
        If izabranaSaglasnost IsNot Nothing AndAlso izabranaSaglasnost.Zakljucana Then
            Poruka("Na ovu verziju su pristali kupci i tekst ne može da se menja. Za izmenu napravite novu verziju.", MessageBoxImage.Information)
            Return
        End If
        If TxtSagVerzija.Text.Trim() = "" Then
            Poruka("Unesite oznaku verzije (npr. 1.1).", MessageBoxImage.Warning)
            TxtSagVerzija.Focus()
            Return
        End If
        If TxtSagNaslov.Text.Trim() = "" OrElse TxtSagTekst.Text.Trim() = "" Then
            Poruka("Unesite naslov i tekst saglasnosti.", MessageBoxImage.Warning)
            Return
        End If
        If Not DatSagOd.SelectedDate.HasValue Then DatSagOd.SelectedDate = Today
        If izabranaSaglasnost Is Nothing Then
            Dim kada As String = If(DatSagOd.SelectedDate.Value.Date <= Today, Recnik.DajRec("odmah", Kineski),
                                    Recnik.DajRec("od", Kineski) & " " & DatSagOd.SelectedDate.Value.ToString("dd.MM.yyyy"))
            If Not Pitanje(Recnik.DajRec("Snimiti verziju saglasnosti", Kineski) & " " & TxtSagVerzija.Text.Trim() & "? " &
                           Recnik.DajRec("Važi", Kineski) & " " & kada & ". " &
                           Recnik.DajRec("Kada na nju pristane prvi kupac, tekst više ne može da se menja.", Kineski)) Then Return
        End If

        Dim sg As New LoyaltySaglasnost With {
            .Id = If(izabranaSaglasnost IsNot Nothing, izabranaSaglasnost.Id, 0),
            .Prodavnica = Prodavnica,
            .Verzija = TxtSagVerzija.Text.Trim(),
            .Naslov = TxtSagNaslov.Text.Trim(),
            .Tekst = TxtSagTekst.Text.Trim(),
            .VaziOd = DatSagOd.SelectedDate.Value.Date,
            .Korisnik = UserName
        }
        Dim r As Response = Await SnimiLoyaltySaglasnost(sg)
        If r.Status = "OK" Then
            OsveziSaglasnosti(sg.Verzija)
        Else
            Poruka(Recnik.DajRec("Saglasnost nije snimljena.", Kineski) & vbCrLf & Recnik.DajRec(r.Message, Kineski), MessageBoxImage.Error)
        End If
    End Function

    Private Async Sub ObrisiSaglasnost()
        Dim sg As LoyaltySaglasnost = TryCast(GrdSaglasnosti.SelectedItem, LoyaltySaglasnost)
        If sg Is Nothing Then
            Poruka("Izaberite verziju u listi.")
            Exit Sub
        End If
        If sg.Zakljucana Then
            Poruka(Recnik.DajRec("Na ovu verziju je pristalo kupaca", Kineski) & ": " & sg.BrojKupaca & ". " & Recnik.DajRec("Ne može da se obriše.", Kineski), MessageBoxImage.Information)
            Exit Sub
        End If
        If Not Pitanje(Recnik.DajRec("Obrisati verziju saglasnosti", Kineski) & " " & sg.Verzija & "?") Then Exit Sub
        Dim r As Response = Await ObrisiLoyaltySaglasnost(Prodavnica, sg.Id)
        If r.Status = "OK" Then
            OsveziSaglasnosti()
        Else
            Poruka(Recnik.DajRec(r.Message, Kineski), MessageBoxImage.Error)
        End If
    End Sub
#End Region

End Class
