Imports System.Globalization

Public Class StampaUlazFront
    Public Property modulGrid As Grid
    Public Property sPanel As Grid
    Public Property grdSrednji As Grid
    Public Property mainPanel As Grid
    Public Property Stavke As List(Of Nalepnica)
    Public Property Artikli As List(Of Artikal)
    Public Property UnosIzUlaza As Boolean = False
    Public Property UnosIzUlazaBroj As Integer
    Public Property borderPreview As Border
    Public Property contentPreview As ContentControl
    Public Property ArtikliFront As ArtikliFront

    Private GrdStavke As New DataGrid()
    Private GrdFind As New DataGrid
    Private TxtBroj As New TextBox()
    Private TxtNazivSrpski As New TextBox()
    Private TxtNazivKineski As New TextBox()
    Private TxtDatum As New TextBox()
    Public TxtSifra As New TextBox
    Private TxtCena As New TextBox()
    Private TxtKolicinaZaStampu As New TextBox()
    Private TxtKolicinaUlaz As New TextBox()
    Private TxtLokacija As New TextBox()
    Private TxtVreme As New TextBox()
    Private TxtProdavnica As New TextBox()
    Private CmbProdavnica As New ComboBox()
    Private Action As String
    Private selektovaniIndex As Integer = -1
    Private Brojevi As List(Of Integer) = New List(Of Integer)()
    Private TekuciIndeks As Integer
    Dim BarCodStampac As New QRCodePrinter(PrijavljeniBCPrinter)

    Private _sticker As NalepnicaPrint
    Private _printer As NalepnicaPrinter

    Public Async Sub SetInterface()
        mainPanel.Children.Clear()
        grdSrednji.Children.Clear()
        If Stavke Is Nothing Then Stavke = New List(Of Nalepnica)()


        GrdStavke = New DataGrid With {
            .Name = "GrdStavke",
            .AutoGenerateColumns = False,
            .CanUserAddRows = False,
            .CanUserDeleteRows = False,
            .SelectionMode = DataGridSelectionMode.Extended,
            .SelectionUnit = DataGridSelectionUnit.FullRow,
            .Margin = New Thickness(1, 1, 1, 1)
        }
        AddHandler GrdStavke.SelectionChanged, Sub(s, e)
                                               End Sub
        AddHandler GrdStavke.MouseDown, Sub(s, e)
                                            If e.RightButton Then
                                                GrdStavke.SelectedItems.Clear()
                                            End If
                                        End Sub
        AddHandler GrdStavke.PreviewKeyDown, Async Sub(s, e)
                                                 If e.Key = Key.Delete Then
                                                     If GrdStavke.SelectedItem IsNot Nothing Then
                                                         If MessageBox.Show(Recnik.DajRec("Da li ste sigurni da želite da obrišete ovu stavku?", Kineski), Recnik.DajRec("Brisanje stavke", Kineski), MessageBoxButton.YesNo, MessageBoxImage.Question) = MessageBoxResult.Yes Then
                                                             Dim selectedItem As Nalepnica = CType(GrdStavke.SelectedItem, Nalepnica)
                                                             Dim r As Response = Await BrisiArtikalNalepnice(selectedItem, True)
                                                             Stavke.Remove(selectedItem)
                                                             GrdStavke.ItemsSource = Nothing
                                                             GrdStavke.ItemsSource = Stavke
                                                         End If
                                                     End If
                                                 End If
                                             End Sub
        AddHandler GrdStavke.CellEditEnding, Async Sub(s, e)
                                                 If e.EditAction = DataGridEditAction.Commit Then
                                                     If GrdStavke.SelectedItem IsNot Nothing AndAlso GrdStavke.SelectedItems.Count = 1 Then
                                                         Dim editedTextbox As TextBox = TryCast(e.EditingElement, TextBox)
                                                         If editedTextbox IsNot Nothing Then
                                                             Dim noviTekst As String = editedTextbox.Text

                                                             Dim item As Nalepnica = CType(e.Row.Item, Nalepnica)

                                                             ' naziv polja iz vezivanja kolone (ne zavisi od redosleda kolona)
                                                             Dim columnName As String = CType(e.Column.Header, String)
                                                             Dim kol = TryCast(e.Column, DataGridBoundColumn)
                                                             Dim veza = If(kol Is Nothing, Nothing, TryCast(kol.Binding, Binding))
                                                             ' kao i ranije, menjaju se samo Cena, Kol. print i Kol. ulaz
                                                             If veza IsNot Nothing AndAlso veza.Path IsNot Nothing AndAlso
                                                                {"Cena", "KolicinaZaStampu", "KolicinaUlaz"}.Contains(veza.Path.Path) Then columnName = veza.Path.Path

                                                             Try
                                                                 CallByName(item, columnName, CallType.Let, noviTekst)
                                                                 Dim r = Await UpdateNalepnica(item, True)
                                                             Catch ex As Exception
                                                                 MsgBox(Recnik.DajRec("Polje ", Kineski) & columnName & Recnik.DajRec(" se ne moze korigovati", Kineski), MsgBoxStyle.Critical)
                                                             End Try

                                                         End If
                                                     End If
                                                 End If
                                             End Sub
        mainPanel.Children.Add(GrdStavke)

        GrdStavke.Visibility = Visibility.Visible
        Grid.SetRowSpan(GrdStavke, 3)
        ' sirina po kolonama (ne fiksna desna margina, koja je na uzem ekranu tabelu skoro gasila)
        GrdFind = New DataGrid With {
            .Name = "GrdFind",
            .AutoGenerateColumns = False,
            .CanUserAddRows = False,
            .CanUserDeleteRows = False,
            .SelectionMode = DataGridSelectionMode.Single,
            .SelectionUnit = DataGridSelectionUnit.FullRow,
            .IsReadOnly = True,
            .Margin = New Thickness(50, 10, 10, 10),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .Background = Brushes.AliceBlue,
            .Visibility = Visibility.Hidden
        }
        ' Izbor artikla iz liste nadjenih (kao na Kasi): strelica dole iz polja pretrage ulazi u listu,
        ' gore/dole kretanje, Enter ili klik misem bira artikal, Esc (ili gore na prvom redu) vraca u polje.
        ' Ranije se birao vec pri promeni izbora, pa se kroz listu nije moglo kretati strelicama.
        AddHandler GrdFind.PreviewKeyDown, Sub(s, e)
                                               Select Case e.Key
                                                   Case Key.Enter
                                                       e.Handled = True
                                                       IzaberiIzListe(TryCast(If(GrdFind.SelectedItem, GrdFind.CurrentItem), Artikal))
                                                   Case Key.Escape
                                                       e.Handled = True
                                                       NazadUPoljePretrage(True)
                                                   Case Key.Up
                                                       If GrdFind.SelectedIndex <= 0 Then
                                                           e.Handled = True
                                                           NazadUPoljePretrage(False)
                                                       End If
                                               End Select
                                           End Sub
        AddHandler GrdFind.PreviewMouseLeftButtonUp, Sub(s, e)
                                                         Dim red = TryCast(ItemsControl.ContainerFromElement(GrdFind, TryCast(e.OriginalSource, DependencyObject)), DataGridRow)
                                                         If red IsNot Nothing Then IzaberiIzListe(TryCast(red.Item, Artikal))
                                                     End Sub
        mainPanel.Children.Add(GrdFind)

        GrdStavke.Visibility = Visibility.Visible
        Grid.SetRowSpan(GrdFind, 3)

        buttonPanel()
        ConfigureDataGridColumns()
        ConfigureGrdFindColumns()

        ' traka za unos se vidi odmah, prazna (novi ulaz tek tasterom Novi, dodavanje stavki tasterom Izmeni)
        TekuciIndeks = 0
        PrikaziPraznuTraku()

        CmbProdavnica.ItemsSource = Await DajSifarnikProdavnica(True)

        CmbProdavnica.DisplayMemberPath = "Naziv"
        CmbProdavnica.SelectedValuePath = "Sifra"
        CmbProdavnica.SelectedIndex = PrijavljenaProdavnica - 1

        Brojevi = Await DajBrojeveNalepnica(PrijavljenaProdavnica, UserName)

        TekuciIndeks = 0
        If UnosIzUlaza Then
            ' povratak iz unosa novog artikla (Ulaz -> Artikli -> OK): nastavlja se unos u isti dokument
            cmdNew_Click(Nothing, Nothing)
        ElseIf Brojevi.Count > 0 Then
            Stavke = Await DajNalepniceZaBroj(PrijavljenaProdavnica, Brojevi(TekuciIndeks), UserName)
            GrdStavke.ItemsSource = Stavke
            If Action = "" Then PrikaziPraznuTraku()
        End If

    End Sub

    Sub ConfigureGrdFindColumns()
        Dim idColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Šifra", Kineski),
            .Binding = New Binding("Sifra"),
            .Width = New DataGridLength(80, DataGridLengthUnitType.Pixel)
        }
        GrdFind.Columns.Add(idColumn)

        Dim srpskiColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Naziv srpski", Kineski),
            .Binding = New Binding("NazivSrpski"),
            .Width = New DataGridLength(200, DataGridLengthUnitType.Pixel)
        }
        GrdFind.Columns.Add(srpskiColumn)

        Dim nameColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Naziv kineski", Kineski),
            .Binding = New Binding("NazivKineski"),
            .Width = New DataGridLength(200, DataGridLengthUnitType.Pixel)
        }
        GrdFind.Columns.Add(nameColumn)

        Dim rightAlignStyle As New Style(GetType(TextBlock))
        rightAlignStyle.Setters.Add(New Setter(TextBlock.TextAlignmentProperty, TextAlignment.Right))

        Dim cenaBinding As New Binding("Cena") With {
            .StringFormat = "N2" ' Or "N2" for comma-separated thousands (e.g., 1,234.00)
        }

        Dim cenaColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Cena", Kineski),
            .Binding = cenaBinding,
            .Width = New DataGridLength(70, DataGridLengthUnitType.Pixel),
            .ElementStyle = rightAlignStyle
        }

        GrdFind.Columns.Add(cenaColumn)
    End Sub

    Private Sub ConfigureDataGridColumns()

        GrdStavke.Columns.Clear()
        GrdStavke.Visibility = Visibility.Visible
        GrdStavke.AutoGenerateColumns = False
        GrdStavke.RowHeight = 20

        GrdStavke.ItemsSource = Stavke

        Dim brojColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Broj", Kineski),
            .Binding = New Binding("Broj"),
            .Width = New DataGridLength(70, DataGridLengthUnitType.Pixel)
        }
        GrdStavke.Columns.Add(brojColumn)

        Dim datColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Datum", Kineski),
            .Binding = New Binding("Datum") With {
                .StringFormat = "dd.MM.yyyy"
            },
            .Width = New DataGridLength(100, DataGridLengthUnitType.Pixel)
        }
        GrdStavke.Columns.Add(datColumn)

        ' Vreme odmah posle Datuma (isti redosled kao polja u traci za unos)
        Dim vremeColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Vreme", Kineski),
            .Binding = New Binding("Vreme") With {
                .StringFormat = "HH:mm"
            },
            .Width = New DataGridLength(70, DataGridLengthUnitType.Pixel)
        }
        GrdStavke.Columns.Add(vremeColumn)

        Dim idColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Šifra", Kineski),
            .Binding = New Binding("Sifra"),
            .Width = New DataGridLength(80, DataGridLengthUnitType.Pixel)
        }
        GrdStavke.Columns.Add(idColumn)

        Dim srpskiColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Naziv srpski", Kineski),
            .Binding = New Binding("NazivSrpski"),
            .Width = New DataGridLength(200, DataGridLengthUnitType.Pixel)
        }
        GrdStavke.Columns.Add(srpskiColumn)

        Dim nameColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Naziv kineski", Kineski),
            .Binding = New Binding("NazivKineski"),
            .Width = New DataGridLength(200, DataGridLengthUnitType.Pixel)
        }
        GrdStavke.Columns.Add(nameColumn)

        Dim rightAlignStyle As New Style(GetType(TextBlock))
        rightAlignStyle.Setters.Add(New Setter(TextBlock.TextAlignmentProperty, TextAlignment.Right))

        Dim cenaBinding As New Binding("Cena") With {
            .StringFormat = "N2" ' Or "N2" for comma-separated thousands (e.g., 1,234.00)
        }

        Dim cenaColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Cena", Kineski),
            .Binding = cenaBinding,
            .Width = New DataGridLength(70, DataGridLengthUnitType.Pixel),
            .ElementStyle = rightAlignStyle
        }

        GrdStavke.Columns.Add(cenaColumn)


        Dim lagerColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Kol. print", Kineski),
            .Binding = New Binding("KolicinaZaStampu"),
            .Width = New DataGridLength(70, DataGridLengthUnitType.Pixel),
            .ElementStyle = rightAlignStyle
        }
        GrdStavke.Columns.Add(lagerColumn)

        Dim activeColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Kol. ulaz", Kineski),
            .Binding = New Binding("KolicinaUlaz"),
            .Width = New DataGridLength(70, DataGridLengthUnitType.Pixel),
            .ElementStyle = rightAlignStyle
        }
        GrdStavke.Columns.Add(activeColumn)

        Dim lokColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Lokacija", Kineski),
            .Binding = New Binding("Lokacija"),
            .Width = New DataGridLength(80, DataGridLengthUnitType.Pixel)
        }
        GrdStavke.Columns.Add(lokColumn)

        Dim shopColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Prodavnica", Kineski),
            .Binding = New Binding("Prodavnica"),
            .Width = New DataGridLength(80, DataGridLengthUnitType.Pixel),
            .ElementStyle = rightAlignStyle,
            .Visibility = Visibility.Collapsed
        }
        GrdStavke.Columns.Add(shopColumn)

    End Sub

    ' Traka za unos (izgled kao kod Artikala): nazivi polja gore (5 px od vrha), polja ispod.
    ' Desno od polja tri grupe tastera odvojene tankom linijom:
    '   OK / Cancel (unos stavke) | Novi / Izmeni (dokument) | Nazad / Napred (listanje) | Štampaj / Štampaj Q
    Private Function DodajNaslov(tekst As String, x As Double) As Label
        Dim l As New Label With {
            .Content = Recnik.DajRec(tekst, Kineski),
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Margin = New Thickness(x, 5, 0, 0)
        }
        sPanel.Children.Add(l)
        Return l
    End Function

    Private Function NovoPolje(ime As String, x As Double, sirina As Double) As TextBox
        Dim t As New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(x, 0, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = sirina,
            .Name = ime,
            .TabIndex = 1
        }
        Grid.SetRow(t, 1)
        sPanel.Children.Add(t)
        Return t
    End Function

    ' tanka uspravna linija izmedju grupa tastera
    Private Sub DodajLiniju(x As Double)
        Dim linija As New Border With {
            .Width = 1,
            .Background = New SolidColorBrush(ColorConverter.ConvertFromString("#FF9FB6C0")),
            .Margin = New Thickness(x, 8, 0, 8),
            .HorizontalAlignment = HorizontalAlignment.Left
        }
        Grid.SetRowSpan(linija, 2)
        sPanel.Children.Add(linija)
    End Sub

    Private Sub DodajTaster(ime As String, opis As String, ikona As String, klik As RoutedEventHandler, gore As Boolean, x As Double)
        Dim t As Button = (New Taster()).DajTasterManji(ime, "", Recnik.DajRec(opis, Kineski), "pack://application:,,,/icons/" & ikona, klik, If(gore, 5, 40), x)
        Grid.SetRowSpan(t, 2)
        sPanel.Children.Add(t)
    End Sub

    ' ---- Lista nadjenih artikala (GrdFind) ----
    Private poljePretrage As TextBox   ' polje iz kog se uslo u listu (Esc vraca u njega)

    ' strelica dole u polju pretrage ulazi u listu nadjenih (ako je otvorena)
    Private Sub PoveziSaListom(polje As TextBox)
        AddHandler polje.PreviewKeyDown, Sub(s, e)
                                             If e.Key = Key.Down AndAlso GrdFind.Visibility = Visibility.Visible AndAlso GrdFind.Items.Count > 0 Then
                                                 e.Handled = True
                                                 poljePretrage = polje
                                                 UdjiUListu()
                                             End If
                                         End Sub
    End Sub

    ' prvi red izabran i sa fokusom, da strelice gore/dole odmah rade (isto kao na Kasi)
    Private Sub UdjiUListu()
        GrdFind.SelectedIndex = 0
        GrdFind.ScrollIntoView(GrdFind.SelectedItem)
        GrdFind.UpdateLayout()
        GrdFind.Focus()
        Dim red = TryCast(GrdFind.ItemContainerGenerator.ContainerFromIndex(0), DataGridRow)
        If red IsNot Nothing Then
            GrdFind.CurrentCell = New DataGridCellInfo(GrdFind.SelectedItem, GrdFind.Columns(0))
            red.MoveFocus(New TraversalRequest(FocusNavigationDirection.Next))
        End If
    End Sub

    ' Esc: lista se zatvara; gore na prvom redu: lista ostaje otvorena. U oba slucaja nazad u polje pretrage.
    Private Sub NazadUPoljePretrage(zatvoriListu As Boolean)
        If zatvoriListu Then GrdFind.Visibility = Visibility.Hidden
        GrdFind.UnselectAll()
        Dim polje As TextBox = If(poljePretrage IsNot Nothing AndAlso poljePretrage.Parent Is sPanel, poljePretrage, TxtSifra)
        polje.Focus()
        polje.CaretIndex = polje.Text.Length
    End Sub

    Private Sub IzaberiIzListe(art As Artikal)
        If art Is Nothing Then Return
        TxtSifra.Text = art.Sifra.ToString()
        TxtNazivKineski.Text = art.NazivKineski
        TxtNazivSrpski.Text = art.NazivSrpski
        TxtCena.Text = art.Cena.ToString("F2", CultureInfo.InvariantCulture)
        GrdFind.Visibility = Visibility.Collapsed
        TxtCena.Focus()
        TxtCena.SelectAll()
    End Sub

    Sub SetTextBoxes()
        sPanel.Children.Clear()
        sPanel.Background = New SolidColorBrush(ColorConverter.ConvertFromString("#D6E5EA"))

        ' Broj, datum i vreme dokumenta (ranije iznad trake)
        DodajNaslov("Broj", 5)
        TxtBroj = NovoPolje("TxtBroj", 5, 70)
        AddHandler TxtBroj.KeyDown, Sub(s, e)
                                        If e.Key = Key.Enter Then
                                            TxtDatum.Focus()
                                            TxtDatum.SelectAll()
                                        End If
                                    End Sub

        DodajNaslov("Datum", 80)
        TxtDatum = NovoPolje("TxtDatum", 80, 100)

        DodajNaslov("Vreme", 185)
        TxtVreme = NovoPolje("TxtVreme", 185, 65)

        ' Sifra
        DodajNaslov("Šifra", 255)
        TxtSifra = NovoPolje("TxtSifra", 255, 70)
        PoveziSaListom(TxtSifra)
        AddHandler TxtSifra.KeyDown, Async Sub(s, e)
                                         If e.Key = Key.Enter Then
                                             ' bez Novi / Izmeni nema unosa stavki (inace bi se stavke dodale u prikazani dokument)
                                             If Action <> "New" AndAlso Action <> "Edit" Then
                                                 PorukaNemaUnosa()
                                                 Return
                                             End If
                                             GrdFind.UnselectAll()
                                             If IsNumeric(TxtSifra.Text) Then
                                                 If Await PostojiLiArtikal(TxtSifra.Text) Then
                                                     TxtCena.Focus()
                                                     TxtCena.SelectAll()
                                                 Else
                                                     Dim ta As List(Of Artikal) = Artikli.Where(Function(x) x.Sifra.ToString.Contains(TxtSifra.Text)).ToList
                                                     ta = ta.OrderBy(Function(x) x.NazivSrpski).ThenBy(Function(y) y.Cena).ToList()
                                                     GrdFind.ItemsSource = ta
                                                     GrdFind.Visibility = Visibility.Visible
                                                     Dim lok = TxtLokacija.Text
                                                     If ta.Count = 0 Then
                                                         If MessageBox.Show(Recnik.DajRec("Artikal sa ovom šifrom ne postoji. Da li želite da ga unesete?", Kineski), Recnik.DajRec("Greška", Kineski), MessageBoxButton.YesNo, MessageBoxImage.Question) = MessageBoxResult.Yes Then
                                                             TekuciDokument = "Artikli"
                                                             Dim af As New ArtikliFront
                                                             af.Prodavnica = PrijavljenaProdavnica
                                                             af.modulGrid = modulGrid
                                                             af.sPanel = sPanel
                                                             af.mainPanel = mainPanel
                                                             af.grdUlaz = grdSrednji
                                                             af.Artikli = Artikli
                                                             af.UnosIzUlaza = True
                                                             If IsNumeric(TxtBroj.Text) Then af.UnosIzUlazaBroj = TxtBroj.Text
                                                             af.SetInterface()
                                                             LokacijaIzUlaza = TxtLokacija.Text
                                                             af.cmdNew_Click(Nothing, Nothing)
                                                         Else
                                                             TxtSifra.Text = ""
                                                         End If

                                                         TxtSifra.Focus()
                                                     End If
                                                     TxtLokacija.Text = lok
                                                 End If
                                             Else
                                                 TxtNazivSrpski.Focus()
                                             End If
                                         End If
                                     End Sub
        AddHandler TxtSifra.TextChanged, Sub(s, e)
                                             If Action = "New" OrElse Action = "Edit" Then
                                                 If TxtSifra.Text = "" Then
                                                     GrdFind.Visibility = Visibility.Hidden
                                                 End If
                                             End If
                                         End Sub

        ' Naziv srpski
        DodajNaslov("Naziv srpski", 330)
        TxtNazivSrpski = NovoPolje("TxtNazivSrpski", 330, 190)
        PoveziSaListom(TxtNazivSrpski)
        AddHandler TxtNazivSrpski.KeyDown, Sub(s, e)
                                               If e.Key = Key.Enter Then
                                                   GrdFind.UnselectAll()
                                                   If Action = "New" OrElse Action = "Edit" Then
                                                       Dim ta As List(Of Artikal) = Artikli.Where(Function(x) SadrziDeo(x.NazivSrpski, TxtNazivSrpski.Text)).ToList
                                                       ta = ta.OrderBy(Function(x) x.NazivSrpski).ThenBy(Function(y) y.Cena).ToList()
                                                       GrdFind.ItemsSource = ta
                                                       GrdFind.Visibility = Visibility.Visible

                                                       If ta.Count = 0 Then
                                                           TxtNazivKineski.Focus()
                                                           TxtNazivKineski.SelectAll()
                                                       End If

                                                   End If
                                               End If
                                           End Sub
        AddHandler TxtNazivSrpski.TextChanged, Sub(s, e)
                                                   If Action = "New" OrElse Action = "Edit" Then
                                                       If TxtNazivSrpski.Text = "" Then
                                                           GrdFind.Visibility = Visibility.Hidden
                                                       End If
                                                   End If
                                               End Sub

        ' Naziv kineski
        DodajNaslov("Naziv kineski", 525)
        TxtNazivKineski = NovoPolje("TxtNazivKineski", 525, 195)
        PoveziSaListom(TxtNazivKineski)
        AddHandler TxtNazivKineski.KeyDown, Sub(s, e)
                                                If e.Key = Key.Enter Then
                                                    If Action = "New" OrElse Action = "Edit" Then
                                                        Dim ta = Artikli.Where(Function(x) SadrziDeo(x.NazivKineski, TxtNazivKineski.Text)).ToList
                                                        ta = ta.OrderBy(Function(x) x.NazivKineski).ThenBy(Function(y) y.Cena).ToList()
                                                        GrdFind.ItemsSource = ta
                                                        GrdFind.Visibility = Visibility.Visible

                                                        If ta.Count = 0 Then
                                                            TxtNazivKineski.Focus()
                                                            TxtNazivKineski.SelectAll()
                                                        End If
                                                    End If
                                                End If
                                            End Sub
        AddHandler TxtNazivKineski.TextChanged, Sub(s, e)
                                                    If Action = "New" OrElse Action = "Edit" Then
                                                        If TxtNazivKineski.Text = "" Then
                                                            GrdFind.Visibility = Visibility.Hidden
                                                        End If
                                                    End If
                                                End Sub

        ' Cena
        DodajNaslov("Cena", 725)
        TxtCena = NovoPolje("TxtCena", 725, 70)
        AddHandler TxtCena.KeyDown, Sub(s, e)
                                        If e.Key = Key.Enter Then
                                            TxtKolicinaZaStampu.Focus()
                                            TxtKolicinaZaStampu.SelectAll()
                                        End If
                                    End Sub

        ' Kolicina za stampu
        DodajNaslov("Kol print", 800)
        TxtKolicinaZaStampu = NovoPolje("TxtKolicinaZaStampu", 800, 65)
        AddHandler TxtKolicinaZaStampu.KeyDown, Sub(s, e)
                                                    If e.Key = Key.Enter Then
                                                        If TxtKolicinaZaStampu.Text = "" Then
                                                            TxtKolicinaZaStampu.Text = "0"
                                                        End If
                                                        TxtKolicinaUlaz.Focus()
                                                        TxtKolicinaUlaz.SelectAll()
                                                    End If
                                                End Sub

        ' Kolicina ulaz
        DodajNaslov("Kol ulaz", 870)
        TxtKolicinaUlaz = NovoPolje("TxtKolicinaUlaz", 870, 65)
        AddHandler TxtKolicinaUlaz.KeyDown, Sub(s, e)
                                                If e.Key = Key.Enter Then
                                                    If TxtKolicinaUlaz.Text = "" Then
                                                        TxtKolicinaUlaz.Text = "0"
                                                    End If
                                                    TxtLokacija.Focus()
                                                    TxtLokacija.SelectAll()
                                                End If
                                            End Sub

        ' Lokacija (Enter = snimanje stavke, isto kao OK)
        DodajNaslov("Lokacija", 940)
        TxtLokacija = NovoPolje("TxtLokacija", 940, 75)
        AddHandler TxtLokacija.KeyDown, Sub(s, e)
                                            If e.Key = Key.Enter Then cmdOK_Click(Nothing, Nothing)
                                        End Sub

        ' Tasteri (ranije u podmeniju), u grupama
        DodajTaster("cmdOK", "Snimi stavku", "ok.png", AddressOf cmdOK_Click, True, 1030)
        DodajTaster("cmdCancel", "Odustani", "cancel.png", AddressOf cmdCancel_Click, False, 1030)
        DodajLiniju(1074)
        DodajTaster("cmdNew", "Novi ulaz", "NEW.png", AddressOf cmdNew_Click, True, 1086)
        DodajTaster("cmdEdit", "Izmena dokumenta", "edit.png", AddressOf cmdEdit_Click, False, 1086)
        DodajLiniju(1130)
        DodajTaster("cmdNazad", "Prethodni dokument", "Nazad.png", AddressOf cmdNazad_Click, True, 1142)
        DodajTaster("cmdNapred", "Sledeći dokument", "Napred.png", AddressOf cmdNapred_Click, False, 1142)
        DodajLiniju(1186)
        DodajTaster("cmdPrint", "Štampaj nalepnice svih stavki", "STAMPA.png", AddressOf cmdPrint_Click, True, 1198)
        DodajTaster("cmdPrintQ", "Štampaj Q nalepnice (izbor štampača)", "StampaQ.png", AddressOf cmdPrintQ_Click, False, 1198)

        ' na uzem ekranu (npr. 1366x768) nazivi se suzavaju, a ostalo pomera ulevo da se vide svi tasteri
        SabijanjeTrake.Primeni(sPanel, 1198 + 32, TxtNazivSrpski, TxtNazivKineski)
    End Sub

    ' Traka bez aktivnog unosa: polja prazna, u Broj / Datum je prikazani dokument (ako postoji)
    Private Sub PrikaziPraznuTraku()
        Action = ""
        SetTextBoxes()
        If Brojevi IsNot Nothing AndAlso TekuciIndeks >= 0 AndAlso TekuciIndeks < Brojevi.Count Then
            TxtBroj.Text = Brojevi(TekuciIndeks).ToString()
            If Stavke IsNot Nothing AndAlso Stavke.Count > 0 Then TxtDatum.Text = If(IsDate(Stavke(0).Datum), CDate(Stavke(0).Datum).ToString("dd.MM.yyyy"), Stavke(0).Datum)
        End If
    End Sub

    ' OK = snimanje stavke (isto kao Enter u polju Lokacija)
    Async Sub cmdOK_Click(sender As Object, e As RoutedEventArgs)
        If Action <> "New" AndAlso Action <> "Edit" Then
            PorukaNemaUnosa()
            Return
        End If
        ' polja se brisu samo ako je stavka stvarno snimljena (inace korisnik ispravlja unos)
        If Await SnimiNovuNalepnicu() Then BrisiPolja()
    End Sub

    Private Sub PorukaNemaUnosa()
        MessageBox.Show(Recnik.DajRec("Kliknite Novi za novi ulaz ili Izmeni za dodavanje stavki u prikazani dokument.", Kineski),
                        Recnik.DajRec("Informacija", Kineski), MessageBoxButton.OK, MessageBoxImage.Information)
    End Sub

    ' Cancel zavrsava unos: traka ostaje, prazna
    Sub cmdCancel_Click(sender As Object, e As RoutedEventArgs)
        GrdFind.Visibility = Visibility.Hidden
        PrikaziPraznuTraku()
    End Sub


    Sub buttonPanel()
        modulGrid.Children.Clear()

        Dim lblImports As New Label With {
            .Content = Recnik.DajRec("Ulaz/Print", Kineski),
            .FontSize = 20,
            .Foreground = Brushes.White,
            .Margin = New Thickness(15, 140, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top
        }
        modulGrid.Children.Add(lblImports)

        ' Novi, Izmeni, Nazad, Napred, Štampaj i Štampaj Q su u traci za unos (SetTextBoxes),
        ' pa Ulaz/Print nema podmeni

        'Dim cmdPreview As Button = (New Taster()).DajTasterVeci("cmdPreview", Recnik.DajRec("Preview", Kineski), Recnik.DajRec("Pregled pre štampe", Kineski), "pack://application:,,,/icons/preview32.png", AddressOf cmdPreview_Click, 310)
        'modulGrid.Children.Add(cmdPreview)
    End Sub

    Async Sub cmdNew_Click(sender As Object, e As RoutedEventArgs)
        Action = "New"
        'sPanel.Children.Clear()
        SetTextBoxes()

        TekuciDokument = "NoviUlazStampa"
        DokumentacioniPut.Add(TekuciDokument)

        If UnosIzUlaza = False Then

            BrisiPolja()
            GrdStavke.ItemsSource = Nothing
            GrdStavke.Items.Clear()
            Stavke.Clear()

            Dim r As Response = Await DajNoviBrojNalepnice(PrijavljenaProdavnica, UserName)
            If r.Status = "OK" Then
                TxtBroj.Text = r.Message
                Brojevi.Add(r.Message)
                TekuciIndeks = 0
                Brojevi = Brojevi.OrderByDescending(Function(x) x).ToList()

            Else
                MessageBox.Show(Recnik.DajRec("Greška pri dobijanju broja nalepnice", Kineski), Recnik.DajRec("Greška", Kineski), MessageBoxButton.OK, MessageBoxImage.Error)
            End If
        Else
            BrisiPolja()
            TxtBroj.Text = UnosIzUlazaBroj
            TxtSifra.Text = NovaSifraIzUlaza
            TxtLokacija.Text = LokacijaIzUlaza
            Stavke = Await DajNalepniceZaBroj(PrijavljenaProdavnica, UnosIzUlazaBroj, UserName)
            GrdStavke.ItemsSource = Stavke
            UnosIzUlaza = False
        End If

    End Sub

    Async Sub cmdEdit_Click(sender As Object, e As RoutedEventArgs)
        If UnosIzUlaza = False AndAlso (Brojevi Is Nothing OrElse TekuciIndeks < 0 OrElse TekuciIndeks >= Brojevi.Count) Then
            MessageBox.Show(Recnik.DajRec("Nema dokumenta za izmenu. Kliknite Novi za novi ulaz.", Kineski),
                            Recnik.DajRec("Informacija", Kineski), MessageBoxButton.OK, MessageBoxImage.Information)
            Return
        End If
        Action = "Edit"
        'sPanel.Children.Clear()
        SetTextBoxes()

        TekuciDokument = "EditUlazStampa"
        DokumentacioniPut.Add(TekuciDokument)

        If UnosIzUlaza = False Then
            TxtBroj.Text = Brojevi(TekuciIndeks)
            BrisiPolja()
            If Stavke.Count > 0 Then TxtDatum.Text = Stavke(0).Datum.ToString()
        Else
                BrisiPolja()
            TxtBroj.Text = UnosIzUlazaBroj
            Stavke = Await DajNalepniceZaBroj(PrijavljenaProdavnica, UnosIzUlazaBroj, UserName)
            GrdStavke.ItemsSource = Stavke
            UnosIzUlaza = False
        End If

    End Sub

    Sub BrisiPolja()
        'TxtBroj.Text = "0"
        TxtDatum.Text = Now.ToString("dd.MM.yyyy")
        TxtSifra.Text = ""
        TxtNazivSrpski.Text = ""
        TxtNazivKineski.Text = ""
        TxtCena.Text = ""
        TxtKolicinaZaStampu.Text = ""
        TxtKolicinaUlaz.Text = ""
        'TxtLokacija.Text = ""
        TxtVreme.Text = Now.ToString("HH:mm")
        'CmbProdavnica.SelectedIndex = PrijavljenaProdavnica - 1
        TxtSifra.Focus()
    End Sub

    Async Sub cmdNapred_Click(sender As Object, e As RoutedEventArgs)
        If Brojevi Is Nothing OrElse Brojevi.Count = 0 Then Return
        If TekuciIndeks > 0 Then
            TekuciIndeks -= 1
        End If

        Stavke = Await DajNalepniceZaBroj(PrijavljenaProdavnica, Brojevi(TekuciIndeks), UserName)
        GrdStavke.ItemsSource = Stavke
        GrdFind.Visibility = Visibility.Hidden
        ' traka ostaje (prazna), sa brojem i datumom prikazanog dokumenta
        PrikaziPraznuTraku()
    End Sub

    Async Sub cmdNazad_Click(sender As Object, e As RoutedEventArgs)
        If Brojevi Is Nothing OrElse Brojevi.Count = 0 Then Return
        If TekuciIndeks < Brojevi.Count - 1 Then
            TekuciIndeks += 1
        End If

        Stavke = Await DajNalepniceZaBroj(PrijavljenaProdavnica, Brojevi(TekuciIndeks), UserName)
        GrdStavke.ItemsSource = Stavke
        GrdFind.Visibility = Visibility.Hidden
        PrikaziPraznuTraku()
    End Sub

    Async Sub cmdPrint_Click(sender As Object, e As RoutedEventArgs)
        Dim Kolicina As Integer = 0
        Dim sirina As Double = 33.5
        Dim visina As Double = 19
        Dim gap As Double = 2
        Dim dg As Double = 0

        borderPreview.Visibility = Visibility.Hidden
        If GrdStavke.SelectedItems.Count > 0 Then
            Dim stikeri As New Dictionary(Of NalepnicaPrint, Integer)
            For Each item In GrdStavke.SelectedItems
                Dim nalepnica As Nalepnica = CType(item, Nalepnica)
                If nalepnica.KolicinaZaStampu > 0 Then
                    Kolicina = nalepnica.KolicinaZaStampu
                    Dim art As Artikal = Await DajArtikalPoSifri(PrijavljenaProdavnica, nalepnica.Sifra, True)
                    If art IsNot Nothing Then
                        Select Case KojaNalepnica
                            Case "A"
                                sirina = SirinaNalepnice_mm
                                visina = VisinaNalepnice_mm
                                gap = HorizontalGap
                                dg = DeltaGap
                                If NalepnicaDatum Then
                                    _sticker = New NalepnicaPrint With {
                                    .Naziv = New Polje With {.Tekst = art.NazivSrpski, .X = XNaziv, .Y = YNaziv, .FontSize = FontNaziv, .Poravnanje = HorizontalAlignment.Left},
                                    .NazivKineski = New Polje With {.Tekst = art.NazivKineski, .X = XNazivKineski, .Y = YNazivKineski, .FontSize = FontNazivKineski, .Poravnanje = HorizontalAlignment.Left},
                                    .BarCode = New Polje With {.Tekst = art.BarCod, .X = XBarCod, .Y = YBarCod, .FontSize = 10, .Sirina = BCSirina, .Visina = BCVisina, .Poravnanje = HorizontalAlignment.Left},
                                    .BCTekst = New Polje With {.Tekst = art.BarCod, .X = XBCTTekst, .Y = YBCTekst, .FontSize = FontBCTekst, .Poravnanje = HorizontalAlignment.Left},
                                    .Datum = New Polje With {.Tekst = nalepnica.Datum, .X = XDatum, .Y = YDatum, .FontSize = FontDatum, .Poravnanje = HorizontalAlignment.Right},
                                    .Lokacija = New Polje With {.Tekst = nalepnica.Lokacija, .X = XLokacija, .Y = YLokacija, .FontSize = FontLokacija, .Poravnanje = HorizontalAlignment.Right},
                                    .Valuta = New Polje With {.Tekst = ValutaZaNalepnicu, .X = XValuta, .Y = YValuta, .FontSize = FontValuta, .Poravnanje = HorizontalAlignment.Right},
                                    .Cena = New Polje With {.Tekst = nalepnica.Cena.ToString("F2", CultureInfo.InvariantCulture), .X = XCena, .Y = YCena, .FontSize = FontCena, .Poravnanje = HorizontalAlignment.Right}
                                }
                                Else
                                    _sticker = New NalepnicaPrint With {
                                    .Naziv = New Polje With {.Tekst = art.NazivSrpski, .X = XNaziv, .Y = YNaziv, .FontSize = FontNaziv, .Poravnanje = HorizontalAlignment.Left},
                                    .NazivKineski = New Polje With {.Tekst = art.NazivKineski, .X = XNazivKineski, .Y = YNazivKineski, .FontSize = FontNazivKineski, .Poravnanje = HorizontalAlignment.Left},
                                    .BarCode = New Polje With {.Tekst = art.BarCod, .X = XBarCod, .Y = YBarCod, .FontSize = 10, .Sirina = BCSirina, .Visina = BCVisina, .Poravnanje = HorizontalAlignment.Left},
                                    .BCTekst = New Polje With {.Tekst = art.BarCod, .X = XBCTTekst, .Y = YBCTekst, .FontSize = FontBCTekst, .Poravnanje = HorizontalAlignment.Left},
                                    .Lokacija = New Polje With {.Tekst = nalepnica.Lokacija, .X = XLokacija, .Y = YLokacija, .FontSize = FontLokacija, .Poravnanje = HorizontalAlignment.Right},
                                    .Valuta = New Polje With {.Tekst = ValutaZaNalepnicu, .X = XValuta, .Y = YValuta, .FontSize = FontValuta, .Poravnanje = HorizontalAlignment.Right},
                                    .Cena = New Polje With {.Tekst = nalepnica.Cena.ToString("F2", CultureInfo.InvariantCulture), .X = XCena, .Y = YCena, .FontSize = FontCena, .Poravnanje = HorizontalAlignment.Right}
                                }
                                End If

                                stikeri.Add(_sticker, Kolicina)
                            Case "B"
                                sirina = SirinaNalepnice_mm_B
                                visina = VisinaNalepnice_mm_B
                                gap = HorizontalGap_B
                                dg = DeltaGap_B
                                _sticker = New NalepnicaPrint With {
                                    .Naziv = New Polje With {.Tekst = art.NazivSrpski, .X = XNaziv_B, .Y = YNaziv_B, .FontSize = FontNaziv_B, .Poravnanje = HorizontalAlignment.Left},
                                    .NazivKineski = New Polje With {.Tekst = art.NazivKineski, .X = XNazivKineski_B, .Y = YNazivKineski_B, .FontSize = FontNazivKineski_B, .Poravnanje = HorizontalAlignment.Left},
                                    .BarCode = New Polje With {.Tekst = art.BarCod, .X = XBarCod_B, .Y = YBarCod_B, .FontSize = 10, .Sirina = BCSirina_B, .Visina = BCVisina_B, .Poravnanje = HorizontalAlignment.Left},
                                    .BCTekst = New Polje With {.Tekst = art.BarCod, .X = XBCTTekst_B, .Y = YBCTekst_B, .FontSize = FontBCTekst_B, .Poravnanje = HorizontalAlignment.Left},
                                    .Lokacija = New Polje With {.Tekst = nalepnica.Lokacija, .X = XLokacija_B, .Y = YLokacija_B, .FontSize = FontLokacija_B, .Poravnanje = HorizontalAlignment.Left},
                                    .Valuta = New Polje With {.Tekst = "CENA", .X = XValuta_B, .Y = YValuta_B, .FontSize = FontValuta_B, .Poravnanje = HorizontalAlignment.Left},
                                    .Cena = New Polje With {.Tekst = nalepnica.Cena.ToString("F2", CultureInfo.InvariantCulture), .X = XCena_B, .Y = YCena_B, .FontSize = FontCena_B, .Poravnanje = HorizontalAlignment.Left},
                                    .Datum = New Polje With {.Tekst = nalepnica.Datum, .X = XDatum_B, .Y = YDatum_B, .FontSize = FontDatum_B, .Poravnanje = HorizontalAlignment.Right},
                                    .Sifra = New Polje With {.Tekst = nalepnica.Sifra, .X = XSifra_B, .Y = YSifra_B, .FontSize = FontSifra_B, .Poravnanje = HorizontalAlignment.Left}
                                }
                                stikeri.Add(_sticker, Kolicina)
                        End Select
                    Else
                        MessageBox.Show(Recnik.DajRec("Artikal sa ovom šifrom ne postoji", Kineski), Recnik.DajRec("Greška", Kineski), MessageBoxButton.OK, MessageBoxImage.Error)
                    End If
                End If
            Next
            _printer = New NalepnicaPrinter(sirina, visina, gap, 3, dg) ' 32x20mm, gap 2mm, 3 po redu
            _printer.PrintLabels(stikeri, KojaNalepnica)
        Else
            Dim stikeri As New Dictionary(Of NalepnicaPrint, Integer)
            For Each item In GrdStavke.Items

                Dim nalepnica As Nalepnica = CType(item, Nalepnica)
                If nalepnica.KolicinaZaStampu > 0 Then
                    Kolicina = nalepnica.KolicinaZaStampu
                    Dim art As Artikal = Await DajArtikalPoSifri(PrijavljenaProdavnica, nalepnica.Sifra, True)
                    If art IsNot Nothing Then
                        Select Case KojaNalepnica
                            Case "A"
                                sirina = SirinaNalepnice_mm
                                visina = VisinaNalepnice_mm
                                gap = HorizontalGap
                                dg = DeltaGap
                                If NalepnicaDatum Then
                                    _sticker = New NalepnicaPrint With {
                                    .Naziv = New Polje With {.Tekst = art.NazivSrpski, .X = XNaziv, .Y = YNaziv, .FontSize = FontNaziv, .Poravnanje = HorizontalAlignment.Left},
                                    .NazivKineski = New Polje With {.Tekst = art.NazivKineski, .X = XNazivKineski, .Y = YNazivKineski, .FontSize = FontNazivKineski, .Poravnanje = HorizontalAlignment.Left},
                                    .BarCode = New Polje With {.Tekst = art.BarCod, .X = XBarCod, .Y = YBarCod, .FontSize = 10, .Sirina = BCSirina, .Visina = BCVisina, .Poravnanje = HorizontalAlignment.Left},
                                    .BCTekst = New Polje With {.Tekst = art.BarCod, .X = XBCTTekst, .Y = YBCTekst, .FontSize = FontBCTekst, .Poravnanje = HorizontalAlignment.Left},
                                    .Lokacija = New Polje With {.Tekst = nalepnica.Lokacija, .X = XLokacija, .Y = YLokacija, .FontSize = FontLokacija, .Poravnanje = HorizontalAlignment.Right},
                                    .Valuta = New Polje With {.Tekst = ValutaZaNalepnicu, .X = XValuta, .Y = YValuta, .FontSize = FontValuta, .Poravnanje = HorizontalAlignment.Right},
                                    .Cena = New Polje With {.Tekst = nalepnica.Cena.ToString("F2", CultureInfo.InvariantCulture), .X = XCena, .Y = YCena, .FontSize = FontCena, .Poravnanje = HorizontalAlignment.Right},
                                    .Datum = New Polje With {.Tekst = nalepnica.Datum, .X = XDatum, .Y = YDatum, .FontSize = FontDatum, .Poravnanje = HorizontalAlignment.Right}
                                }
                                Else

                                    _sticker = New NalepnicaPrint With {
                                    .Naziv = New Polje With {.Tekst = art.NazivSrpski, .X = XNaziv, .Y = YNaziv, .FontSize = FontNaziv, .Poravnanje = HorizontalAlignment.Left},
                                    .NazivKineski = New Polje With {.Tekst = art.NazivKineski, .X = XNazivKineski, .Y = YNazivKineski, .FontSize = FontNazivKineski, .Poravnanje = HorizontalAlignment.Left},
                                    .BarCode = New Polje With {.Tekst = art.BarCod, .X = XBarCod, .Y = YBarCod, .FontSize = 10, .Sirina = BCSirina, .Visina = BCVisina, .Poravnanje = HorizontalAlignment.Left},
                                    .BCTekst = New Polje With {.Tekst = art.BarCod, .X = XBCTTekst, .Y = YBCTekst, .FontSize = FontBCTekst, .Poravnanje = HorizontalAlignment.Left},
                                    .Lokacija = New Polje With {.Tekst = nalepnica.Lokacija, .X = XLokacija, .Y = YLokacija, .FontSize = FontLokacija, .Poravnanje = HorizontalAlignment.Right},
                                    .Valuta = New Polje With {.Tekst = ValutaZaNalepnicu, .X = XValuta, .Y = YValuta, .FontSize = FontValuta, .Poravnanje = HorizontalAlignment.Right},
                                    .Cena = New Polje With {.Tekst = nalepnica.Cena.ToString("F2", CultureInfo.InvariantCulture), .X = XCena, .Y = YCena, .FontSize = FontCena, .Poravnanje = HorizontalAlignment.Right}
                                }
                                End If


                                stikeri.Add(_sticker, Kolicina)
                            Case "B"
                                sirina = SirinaNalepnice_mm_B
                                visina = VisinaNalepnice_mm_B
                                gap = HorizontalGap_B
                                dg = DeltaGap_B
                                _sticker = New NalepnicaPrint With {
                                    .Naziv = New Polje With {.Tekst = art.NazivSrpski, .X = XNaziv_B, .Y = YNaziv_B, .FontSize = FontNaziv_B, .Poravnanje = HorizontalAlignment.Left},
                                    .NazivKineski = New Polje With {.Tekst = art.NazivKineski, .X = XNazivKineski_B, .Y = YNazivKineski_B, .FontSize = FontNazivKineski_B, .Poravnanje = HorizontalAlignment.Left},
                                    .BarCode = New Polje With {.Tekst = art.BarCod, .X = XBarCod_B, .Y = YBarCod_B, .FontSize = 10, .Sirina = BCSirina_B, .Visina = BCVisina_B, .Poravnanje = HorizontalAlignment.Left},
                                    .BCTekst = New Polje With {.Tekst = art.BarCod, .X = XBCTTekst_B, .Y = YBCTekst_B, .FontSize = FontBCTekst_B, .Poravnanje = HorizontalAlignment.Left},
                                    .Lokacija = New Polje With {.Tekst = nalepnica.Lokacija, .X = XLokacija_B, .Y = YLokacija_B, .FontSize = FontLokacija_B, .Poravnanje = HorizontalAlignment.Left},
                                    .Valuta = New Polje With {.Tekst = "CENA", .X = XValuta_B, .Y = YValuta_B, .FontSize = FontValuta_B, .Poravnanje = HorizontalAlignment.Left},
                                    .Cena = New Polje With {.Tekst = nalepnica.Cena.ToString("F2", CultureInfo.InvariantCulture), .X = XCena_B, .Y = YCena_B, .FontSize = FontCena_B, .Poravnanje = HorizontalAlignment.Left},
                                    .Datum = New Polje With {.Tekst = nalepnica.Datum, .X = XDatum_B, .Y = YDatum_B, .FontSize = FontDatum_B, .Poravnanje = HorizontalAlignment.Right},
                                    .Sifra = New Polje With {.Tekst = nalepnica.Sifra, .X = XSifra_B, .Y = YSifra_B, .FontSize = FontSifra_B, .Poravnanje = HorizontalAlignment.Left}
                                }

                                stikeri.Add(_sticker, Kolicina)
                        End Select

                    Else
                        MessageBox.Show(Recnik.DajRec("Artikal sa ovom šifrom ne postoji", Kineski), Recnik.DajRec("Greška", Kineski), MessageBoxButton.OK, MessageBoxImage.Error)
                    End If
                End If
            Next
            _printer = New NalepnicaPrinter(sirina, visina, gap, 3, dg) ' 32x20mm, gap 2mm, 3 po redu
            _printer.PrintLabels(stikeri, KojaNalepnica)
        End If
    End Sub

    Async Sub cmdPrintQ_Click(sender As Object, e As RoutedEventArgs)
        Dim Kolicina As Integer = 0
        Dim sirina As Double = 50
        Dim visina As Double = 40
        Dim gap As Double = 2
        Dim dg As Double = 0
        Dim NazivPrintera As String = ""
        'KojaNalepnica = "C"

        Dim printDialog As New PrintDialog()
        If printDialog.ShowDialog() = False Then
            Exit Sub
        Else
            NazivPrintera = printDialog.PrintQueue.FullName
        End If

        borderPreview.Visibility = Visibility.Hidden
        If GrdStavke.SelectedItems.Count > 0 Then
            Dim stikeri As New Dictionary(Of NalepnicaPrint, Integer)
            For Each item In GrdStavke.SelectedItems
                Dim nalepnica As Nalepnica = CType(item, Nalepnica)
                If nalepnica.KolicinaZaStampu > 0 Then
                    Kolicina = nalepnica.KolicinaZaStampu
                    Dim art As Artikal = Await DajArtikalPoSifri(PrijavljenaProdavnica, nalepnica.Sifra, True)
                    If art IsNot Nothing Then
                        sirina = SirinaNalepnice_mm_C
                        visina = VisinaNalepnice_mm_C
                        gap = HorizontalGap
                        dg = DeltaGap
                        If NalepnicaDatum Then
                            _sticker = New NalepnicaPrint With {
                                    .Naziv = New Polje With {.Tekst = art.NazivSrpski, .X = XNaziv_C, .Y = YNaziv_C, .FontSize = FontNaziv_C, .Poravnanje = HorizontalAlignment.Left},
                                    .NazivKineski = New Polje With {.Tekst = art.NazivKineski, .X = XNazivKineski_C, .Y = YNazivKineski_C, .FontSize = FontNazivKineski_C, .Poravnanje = HorizontalAlignment.Left},
                                    .BarCode = New Polje With {.Tekst = art.BarCod, .X = XBarCod_C, .Y = YBarCod_C, .FontSize = 10, .Sirina = BCSirina_C, .Visina = BCVisina_C, .Poravnanje = HorizontalAlignment.Left},
                                    .BCTekst = New Polje With {.Tekst = art.BarCod, .X = XBCTekst_C, .Y = YBCTekst_C, .FontSize = FontBCTekst_C, .Poravnanje = HorizontalAlignment.Left},
                                    .Lokacija = New Polje With {.Tekst = nalepnica.Lokacija, .X = XLokacija_C, .Y = YLokacija_C, .FontSize = FontLokacija_C, .Poravnanje = HorizontalAlignment.Left},
                                    .Valuta = New Polje With {.Tekst = ValutaZaNalepnicu, .X = XValuta_C, .Y = YValuta_C, .FontSize = FontValuta_C, .Poravnanje = HorizontalAlignment.Left},
                                    .Cena = New Polje With {.Tekst = nalepnica.Cena.ToString("F2", CultureInfo.InvariantCulture), .X = XCena_C, .Y = YCena_C, .FontSize = FontCena_C, .Poravnanje = HorizontalAlignment.Left},
                                    .Datum = New Polje With {.Tekst = nalepnica.Datum, .X = XDatum_C, .Y = YDatum_C, .FontSize = FontDatum_C, .Poravnanje = HorizontalAlignment.Right},
                                    .Sifra = New Polje With {.Tekst = nalepnica.Sifra, .X = XSifra_C, .Y = YSifra_C, .FontSize = FontSifra_C, .Poravnanje = HorizontalAlignment.Left}
                                }
                        Else
                            _sticker = New NalepnicaPrint With {
                                    .Naziv = New Polje With {.Tekst = art.NazivSrpski, .X = XNaziv_C, .Y = YNaziv_C, .FontSize = FontNaziv_C, .Poravnanje = HorizontalAlignment.Left},
                                    .NazivKineski = New Polje With {.Tekst = art.NazivKineski, .X = XNazivKineski_C, .Y = YNazivKineski_C, .FontSize = FontNazivKineski_C, .Poravnanje = HorizontalAlignment.Left},
                                    .BarCode = New Polje With {.Tekst = art.BarCod, .X = XBarCod_C, .Y = YBarCod_C, .FontSize = 10, .Sirina = BCSirina_C, .Visina = BCVisina_C, .Poravnanje = HorizontalAlignment.Left},
                                    .BCTekst = New Polje With {.Tekst = art.BarCod, .X = XBCTekst_C, .Y = YBCTekst_C, .FontSize = FontBCTekst_C, .Poravnanje = HorizontalAlignment.Left},
                                    .Lokacija = New Polje With {.Tekst = nalepnica.Lokacija, .X = XLokacija_C, .Y = YLokacija_C, .FontSize = FontLokacija_C, .Poravnanje = HorizontalAlignment.Left},
                                    .Valuta = New Polje With {.Tekst = ValutaZaNalepnicu, .X = XValuta_C, .Y = YValuta_C, .FontSize = FontValuta_C, .Poravnanje = HorizontalAlignment.Left},
                                    .Cena = New Polje With {.Tekst = nalepnica.Cena.ToString("F2", CultureInfo.InvariantCulture), .X = XCena_C, .Y = YCena_C, .FontSize = FontCena_C, .Poravnanje = HorizontalAlignment.Left},
                                    .Sifra = New Polje With {.Tekst = nalepnica.Sifra, .X = XSifra_C, .Y = YSifra_C, .FontSize = FontSifra_C, .Poravnanje = HorizontalAlignment.Left}
                                }
                        End If

                        stikeri.Add(_sticker, Kolicina)
                    Else
                        MessageBox.Show(Recnik.DajRec("Artikal sa ovom šifrom ne postoji", Kineski), Recnik.DajRec("Greška", Kineski), MessageBoxButton.OK, MessageBoxImage.Error)
                    End If
                End If
            Next
            _printer = New NalepnicaPrinter(sirina, visina, gap, 2, dg) ' 32x20mm, gap 2mm, 3 po redu
            _printer.PrintLabels(stikeri, "C",, NazivPrintera)
        Else
            Dim stikeri As New Dictionary(Of NalepnicaPrint, Integer)
            For Each item In GrdStavke.Items

                Dim nalepnica As Nalepnica = CType(item, Nalepnica)
                If nalepnica.KolicinaZaStampu > 0 Then
                    Kolicina = nalepnica.KolicinaZaStampu
                    Dim art As Artikal = Await DajArtikalPoSifri(PrijavljenaProdavnica, nalepnica.Sifra, True)
                    If art IsNot Nothing Then
                        sirina = SirinaNalepnice_mm_C
                        visina = VisinaNalepnice_mm_C
                        gap = HorizontalGap
                        dg = DeltaGap
                        If NalepnicaDatum Then
                            _sticker = New NalepnicaPrint With {
                                    .Naziv = New Polje With {.Tekst = art.NazivSrpski, .X = XNaziv_C, .Y = YNaziv_C, .FontSize = FontNaziv_C, .Poravnanje = HorizontalAlignment.Left},
                                    .NazivKineski = New Polje With {.Tekst = art.NazivKineski, .X = XNazivKineski_C, .Y = YNazivKineski_C, .FontSize = FontNazivKineski_C, .Poravnanje = HorizontalAlignment.Left},
                                    .BarCode = New Polje With {.Tekst = art.BarCod, .X = XBarCod_C, .Y = YBarCod_C, .FontSize = 10, .Sirina = BCSirina_C, .Visina = BCVisina_C, .Poravnanje = HorizontalAlignment.Left},
                                    .BCTekst = New Polje With {.Tekst = art.BarCod, .X = XBCTekst_C, .Y = YBCTekst_C, .FontSize = FontBCTekst_C, .Poravnanje = HorizontalAlignment.Left},
                                    .Lokacija = New Polje With {.Tekst = nalepnica.Lokacija, .X = XLokacija_C, .Y = YLokacija_C, .FontSize = FontLokacija_C, .Poravnanje = HorizontalAlignment.Left},
                                    .Valuta = New Polje With {.Tekst = ValutaZaNalepnicu, .X = XValuta_C, .Y = YValuta_C, .FontSize = FontValuta_C, .Poravnanje = HorizontalAlignment.Left},
                                    .Datum = New Polje With {.Tekst = nalepnica.Datum, .X = XDatum_C, .Y = YDatum_C, .FontSize = FontDatum_C, .Poravnanje = HorizontalAlignment.Right},
                                    .Cena = New Polje With {.Tekst = nalepnica.Cena.ToString("F2", CultureInfo.InvariantCulture), .X = XCena_C, .Y = YCena_C, .FontSize = FontCena_C, .Poravnanje = HorizontalAlignment.Left},
                                    .Sifra = New Polje With {.Tekst = nalepnica.Sifra, .X = XSifra_C, .Y = YSifra_C, .FontSize = FontSifra_C, .Poravnanje = HorizontalAlignment.Left}
                                }
                        Else

                            _sticker = New NalepnicaPrint With {
                                    .Naziv = New Polje With {.Tekst = art.NazivSrpski, .X = XNaziv_C, .Y = YNaziv_C, .FontSize = FontNaziv_C, .Poravnanje = HorizontalAlignment.Left},
                                    .NazivKineski = New Polje With {.Tekst = art.NazivKineski, .X = XNazivKineski_C, .Y = YNazivKineski_C, .FontSize = FontNazivKineski_C, .Poravnanje = HorizontalAlignment.Left},
                                    .BarCode = New Polje With {.Tekst = art.BarCod, .X = XBarCod_C, .Y = YBarCod_C, .FontSize = 10, .Sirina = BCSirina_C, .Visina = BCVisina_C, .Poravnanje = HorizontalAlignment.Left},
                                    .BCTekst = New Polje With {.Tekst = art.BarCod, .X = XBCTekst_C, .Y = YBCTekst_C, .FontSize = FontBCTekst_C, .Poravnanje = HorizontalAlignment.Left},
                                    .Lokacija = New Polje With {.Tekst = nalepnica.Lokacija, .X = XLokacija_C, .Y = YLokacija_C, .FontSize = FontLokacija_C, .Poravnanje = HorizontalAlignment.Left},
                                    .Valuta = New Polje With {.Tekst = ValutaZaNalepnicu, .X = XValuta_C, .Y = YValuta_C, .FontSize = FontValuta_C, .Poravnanje = HorizontalAlignment.Left},
                                    .Cena = New Polje With {.Tekst = nalepnica.Cena.ToString("F2", CultureInfo.InvariantCulture), .X = XCena_C, .Y = YCena_C, .FontSize = FontCena_C, .Poravnanje = HorizontalAlignment.Left},
                                    .Sifra = New Polje With {.Tekst = nalepnica.Sifra, .X = XSifra_C, .Y = YSifra_C, .FontSize = FontSifra_C, .Poravnanje = HorizontalAlignment.Left}
                                }
                        End If


                        stikeri.Add(_sticker, Kolicina)

                    Else
                        MessageBox.Show(Recnik.DajRec("Artikal sa ovom šifrom ne postoji", Kineski), Recnik.DajRec("Greška", Kineski), MessageBoxButton.OK, MessageBoxImage.Error)
                    End If
                End If
            Next
            _printer = New NalepnicaPrinter(sirina, visina, gap, 2, dg) ' 32x20mm, gap 2mm, 3 po redu
            _printer.PrintLabels(stikeri, "C",, NazivPrintera)
        End If
    End Sub

    Async Sub cmdPreview_Click(sender As Object, e As RoutedEventArgs)

        Dim sirina As Double = 33.5
        Dim visina As Double = 19
        Dim gap As Double = 2

        If GrdStavke.SelectedItems.Count > 0 Then
            For Each item In GrdStavke.SelectedItems
                Dim nalepnica As Nalepnica = CType(item, Nalepnica)
                If nalepnica.KolicinaZaStampu > 0 Then
                    Dim art As Artikal = Await DajArtikalPoSifri(PrijavljenaProdavnica, nalepnica.Sifra, True)
                    If art IsNot Nothing Then
                        _sticker = New NalepnicaPrint With {
                        .Naziv = New Polje With {.Tekst = art.NazivSrpski, .X = XNaziv, .Y = YNaziv, .FontSize = FontNaziv},
                        .NazivKineski = New Polje With {.Tekst = art.NazivKineski, .X = XNazivKineski, .Y = YNazivKineski, .FontSize = FontNazivKineski},
                        .BarCode = New Polje With {.Tekst = art.BarCod, .X = XBarCod, .Y = YBarCod, .FontSize = 10},
                        .BCTekst = New Polje With {.Tekst = art.BarCod, .X = XBCTTekst, .Y = YBCTekst, .FontSize = FontBCTekst},
                        .Lokacija = New Polje With {.Tekst = nalepnica.Lokacija, .X = XLokacija, .Y = YLokacija, .FontSize = FontLokacija},
                        .Valuta = New Polje With {.Tekst = ValutaZaNalepnicu, .X = XValuta, .Y = YValuta, .FontSize = FontValuta},
                        .Cena = New Polje With {.Tekst = nalepnica.Cena.ToString("F2", CultureInfo.InvariantCulture), .X = XCena, .Y = YCena, .FontSize = FontCena}
                    }
                        Dim scroll = _printer.GeneratePreview(_sticker, 8)
                        borderPreview.Visibility = Visibility.Visible
                        contentPreview.Content = scroll
                        '_printer = New NalepnicaPrinter(33.5, 19, 2, 3) ' 32x20mm, gap 2mm, 3 po redu
                        '_printer.PrintLabels(_sticker, nalepnica.KolicinaZaStampu)
                    Else
                        MessageBox.Show(Recnik.DajRec("Artikal sa ovom šifrom ne postoji", Kineski), Recnik.DajRec("Greška", Kineski), MessageBoxButton.OK, MessageBoxImage.Error)
                    End If
                End If
            Next
        Else
            For Each item In GrdStavke.Items
                Dim nalepnica As Nalepnica = CType(item, Nalepnica)
                If nalepnica.KolicinaZaStampu > 0 Then
                    Dim art As Artikal = Await DajArtikalPoSifri(PrijavljenaProdavnica, nalepnica.Sifra, True)
                    If art IsNot Nothing Then
                        _sticker = New NalepnicaPrint With {
                        .Naziv = New Polje With {.Tekst = art.NazivSrpski, .X = XNaziv, .Y = YNaziv, .FontSize = FontNaziv},
                        .NazivKineski = New Polje With {.Tekst = art.NazivKineski, .X = XNazivKineski, .Y = YNazivKineski, .FontSize = FontNazivKineski},
                        .BarCode = New Polje With {.Tekst = art.BarCod, .X = XBarCod, .Y = YBarCod, .FontSize = 10},
                        .BCTekst = New Polje With {.Tekst = art.BarCod, .X = XBCTTekst, .Y = YBCTekst, .FontSize = FontBCTekst},
                        .Lokacija = New Polje With {.Tekst = nalepnica.Lokacija, .X = XLokacija, .Y = YLokacija, .FontSize = FontLokacija},
                        .Valuta = New Polje With {.Tekst = ValutaZaNalepnicu, .X = XValuta, .Y = YValuta, .FontSize = FontValuta},
                        .Cena = New Polje With {.Tekst = nalepnica.Cena.ToString("F2", CultureInfo.InvariantCulture), .X = XCena, .Y = YCena, .FontSize = FontCena}
                    }
                        _printer = New NalepnicaPrinter(33.5, 19, 2, 3) ' 32x20mm, gap 2mm, 3 po redu
                        Dim scroll = _printer.GeneratePreview(_sticker, nalepnica.KolicinaZaStampu)
                        borderPreview.Visibility = Visibility.Visible
                        contentPreview.Content = scroll

                        '_printer.PrintLabels(_sticker, nalepnica.KolicinaZaStampu)
                    Else
                        MessageBox.Show(Recnik.DajRec("Artikal sa ovom šifrom ne postoji", Kineski), Recnik.DajRec("Greška", Kineski), MessageBoxButton.OK, MessageBoxImage.Error)
                    End If
                End If
            Next
        End If
    End Sub

    ' True = stavka je snimljena
    Async Function SnimiNovuNalepnicu() As Task(Of Boolean)
        Dim snimljeno As Boolean = False
        If Action = "New" Or Action = "Edit" Then
            Try

                Dim newNalepnica As New Nalepnica With {
                .Broj = CInt(TxtBroj.Text),
                .Datum = CDate(TxtDatum.Text).ToString("yyyy-MM-dd"),
                .Sifra = Integer.Parse(TxtSifra.Text),
                .NazivSrpski = TxtNazivSrpski.Text,
                .NazivKineski = TxtNazivKineski.Text,
                .Cena = TxtCena.Text,
                .KolicinaZaStampu = CInt(TxtKolicinaZaStampu.Text),
                .KolicinaUlaz = CInt(TxtKolicinaUlaz.Text),
                .Lokacija = TxtLokacija.Text,
                .Vreme = CDate(TxtVreme.Text).ToString("HH:mm"),
                .Prodavnica = PrijavljenaProdavnica,
                .UserName = UserName
            }
                Dim r As Response = Await SnimiNalepnicu(newNalepnica, True)
                ' lokalni API prvo snima u bazu prodavnice, pa salje centrali; greska moze biti i samo
                ' u slanju centrali (stavka je ipak snimljena), pa se stavka prikazuje uz upozorenje -
                ' ponovno snimanje bi napravilo duplikat
                If r Is Nothing OrElse r.Status <> "OK" Then
                    MessageBox.Show(Recnik.DajRec("Upozorenje pri snimanju stavke: ", Kineski) & If(r Is Nothing, "", Recnik.DajRec(r.Message, Kineski)),
                                    Recnik.DajRec("Upozorenje", Kineski), MessageBoxButton.OK, MessageBoxImage.Warning)
                End If
                Stavke.Add(newNalepnica)
                snimljeno = True
                If StampaNalepnicaPriUnosu Then
                    Dim art As Artikal = Await DajArtikalPoSifri(PrijavljenaProdavnica, newNalepnica.Sifra, True)
                    If art IsNot Nothing Then
                        StampajNalepnicu(art, newNalepnica, newNalepnica.KolicinaZaStampu)
                    Else
                        MessageBox.Show(Recnik.DajRec("Artikal sa ovom šifrom ne postoji", Kineski), Recnik.DajRec("Greška", Kineski), MessageBoxButton.OK, MessageBoxImage.Error)
                    End If
                End If
            Catch ex As Exception
                MessageBox.Show(ex.Message, Recnik.DajRec("Greška", Kineski), MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        End If
        GrdStavke.ItemsSource = Nothing
        GrdStavke.ItemsSource = Stavke
        Return snimljeno
    End Function

    Function NadjiArtikalPoSifri(sifra As Integer) As Artikal
        Return Artikli.FirstOrDefault(Function(x) x.Sifra = sifra)
    End Function

    Async Function PostojiLiArtikal(sifra As Integer) As Task(Of Boolean)
        Dim resp As Boolean = False
        Dim art As Artikal = Await DajArtikalPoSifri(PrijavljenaProdavnica, sifra, True)
        If art.Sifra > 0 Then
            TxtSifra.Text = art.Sifra.ToString()
            TxtNazivSrpski.Text = art.NazivSrpski
            TxtNazivKineski.Text = art.NazivKineski
            TxtCena.Text = art.Cena.ToString("F2", CultureInfo.InvariantCulture)
            TxtKolicinaZaStampu.Text = "1"
            TxtKolicinaUlaz.Text = "0"
            'TxtLokacija.Text = ""
            TxtVreme.Text = DateTime.Now.ToString("HH:mm:ss")
            TxtProdavnica.Text = PrijavljenaProdavnica
            resp = True
        End If

        Return resp
    End Function

    Sub StampajNalepnicu(art As Artikal, stiker As Nalepnica, brojKomada As Integer)
        Dim xGap As Integer = 0
        Dim yGap As Integer = 0
        Dim rowCntr As Integer = 1

        For n = 1 To brojKomada
            Select Case KojaNalepnica
                Case "A"
                    BarCodStampac.PrintQRCodeAndText(art.NazivSrpski, art.BarCod, "Arial", FontNaziv, xGap + XBarCod, yGap + YBarCod, xGap + XNaziv, yGap + YNaziv, 90, 110, 30, False, False)
                    BarCodStampac.PrintText(art.BarCod, "Arial", FontBCTekst, xGap + XBCTTekst, yGap + YBCTekst, 120, False)
                    BarCodStampac.PrintText(stiker.Lokacija, "Arial", FontLokacija, xGap + XLokacija, yGap + YLokacija, 43, System.Drawing.StringAlignment.Far, False, False)
                    BarCodStampac.PrintText(ValutaZaNalepnicu, "Arial", FontValuta, xGap + XValuta, yGap + YValuta, 120, False)
                    Dim sirina As Integer = BarCodStampac.PrintText(stiker.Cena.ToString("F2", CultureInfo.InvariantCulture), "Arial", FontCena,
                                                                                         xGap + XCena, yGap + YCena, 80, System.Drawing.StringAlignment.Far, False, False)
                    Dim kSirina As Integer = 130 - sirina
                    BarCodStampac.PrintText(art.NazivKineski, "Arial", FontNazivKineski, xGap + XNazivKineski, yGap + YNazivKineski, kSirina, False, False)
                Case "B"

            End Select


            xGap += HorizontalGap
            rowCntr += 1

            If rowCntr > 3 Then
                BarCodStampac.PrintNow()
                xGap = 0
                rowCntr = 1
            End If
        Next
        If rowCntr <= 3 Then
            BarCodStampac.PrintNow()
        End If
    End Sub

    Public Function GetWindowsScaling() As Integer
        Return 100 * Forms.Screen.PrimaryScreen.Bounds.Width / SystemParameters.PrimaryScreenWidth
    End Function

    Async Sub StariPrint()
        If GrdStavke.SelectedItems.Count > 0 Then
            For Each item In GrdStavke.SelectedItems
                Dim nalepnica As Nalepnica = CType(item, Nalepnica)
                If nalepnica.KolicinaZaStampu > 0 Then
                    Dim art As Artikal = Await DajArtikalPoSifri(PrijavljenaProdavnica, nalepnica.Sifra, True)
                    If art IsNot Nothing Then
                        StampajNalepnicu(art, nalepnica, nalepnica.KolicinaZaStampu)
                    Else
                        MessageBox.Show(Recnik.DajRec("Artikal sa ovom šifrom ne postoji", Kineski), Recnik.DajRec("Greška", Kineski), MessageBoxButton.OK, MessageBoxImage.Error)
                    End If
                End If
            Next
        Else
            For Each item In GrdStavke.Items
                Dim nalepnica As Nalepnica = CType(item, Nalepnica)
                If nalepnica.KolicinaZaStampu > 0 Then
                    Dim art As Artikal = Await DajArtikalPoSifri(PrijavljenaProdavnica, nalepnica.Sifra, True)
                    If art IsNot Nothing Then
                        StampajNalepnicu(art, nalepnica, nalepnica.KolicinaZaStampu)
                    Else
                        MessageBox.Show(Recnik.DajRec("Artikal sa ovom šifrom ne postoji", Kineski), Recnik.DajRec("Greška", Kineski), MessageBoxButton.OK, MessageBoxImage.Error)
                    End If
                End If
            Next
        End If
    End Sub

End Class
