Imports System.Data.Odbc
'Imports System.Drawing
Imports System.Globalization
Imports Microsoft.WindowsAPICodePack.Dialogs
Imports Microsoft.WindowsAPICodePack.Shell.PropertySystem.SystemProperties.System


Public Class ArtikliFront
    Public Property sptMain As GridSplitter = New GridSplitter()
    Public Property Artikli As List(Of Artikal)
    Public Property modulGrid As Grid
    Public Property mainPanel As Grid
    Public Property grdUlaz As New Grid
    Public Property sPanel As Grid
    Public Property Prodavnica As Integer = 1
    Public Property UnosIzUlaza As Boolean = False
    Public Property UnosIzUlazaBroj As Integer
    Public Property txtTraziArt As New TextBox

    Private Action As String = ""

    Dim TxtSifra As New TextBox()
    Dim TxtNazivSrpski As New TextBox()
    Dim TxtNazivKineski As New TextBox()
    Dim TxtCena As New TextBox()
    Dim TxtZaliha As New TextBox()
    Dim TxtBarKod As New TextBox()
    Dim TxtGrupa As New TextBox()
    Dim TxtPoreskaStopa As New TextBox()
    ' poreska stopa artikla otvorenog za izmenu (za nju se ne trazi PIN ako se ne menja)
    Dim OriginalnaPoreskaStopa As Integer = 0
    Dim TxtJM As New TextBox()
    Dim TxtOpis As New TextBox()
    Dim ChkPasivan As New CheckBox()
    Dim ChkPopustAktivan As New CheckBox()
    Dim TxtPopust As New TextBox
    Dim dGrid1 As DataGrid
    Dim selektovaniIndex As Integer
    Dim BarCodStampac As New QRCodePrinter(PrijavljeniBCPrinter)
    Dim TxtBrojKomada As New TextBox()

    Private _sticker As NalepnicaPrint
    Private _printer As NalepnicaPrinter

    Public Sub New()
        Artikli = New List(Of Artikal)()
    End Sub

    Public Sub SetInterface()
        mainPanel.Children.Clear()
        grdUlaz.Children.Clear()

        dGrid1 = New DataGrid With {
            .Name = "dGrid1",
            .AutoGenerateColumns = False,
            .CanUserAddRows = False,
            .CanUserDeleteRows = False,
            .SelectionMode = DataGridSelectionMode.Extended,
            .SelectionUnit = DataGridSelectionUnit.FullRow,
            .Margin = New Thickness(1, 1, 1, 1)
        }
        AddHandler dGrid1.SelectionChanged, Sub(s, e)
                                                If dGrid1.SelectedItem IsNot Nothing Then
                                                    If dGrid1.SelectedItems.Count = 1 Then
                                                        sPanel.Children.Clear()
                                                        SetTextBoxes()
                                                        Action = "Edit"
                                                        Dim selectedCategory As Artikal = CType(dGrid1.SelectedItem, Artikal)
                                                        TxtSifra.Text = selectedCategory.Sifra.ToString()
                                                        TxtNazivKineski.Text = selectedCategory.NazivKineski
                                                        TxtNazivSrpski.Text = selectedCategory.NazivSrpski
                                                        TxtCena.Text = selectedCategory.Cena.ToString("F2", CultureInfo.InvariantCulture)
                                                        TxtZaliha.Text = selectedCategory.Zaliha.ToString()
                                                        TxtBarKod.Text = selectedCategory.BarCod
                                                        TxtPoreskaStopa.Text = selectedCategory.TipPoreskeStope.ToString()
                                                        OriginalnaPoreskaStopa = selectedCategory.TipPoreskeStope
                                                        TxtJM.Text = selectedCategory.JedinicaMere
                                                        TxtOpis.Text = selectedCategory.Opis
                                                        ChkPasivan.IsChecked = selectedCategory.Pasivan
                                                        sPanel.Background = New SolidColorBrush(ColorConverter.ConvertFromString("#D6E5EA"))
                                                        selektovaniIndex = dGrid1.SelectedIndex
                                                        TxtPopust.Text = selectedCategory.Popust
                                                        ChkPopustAktivan.IsChecked = selectedCategory.PopustAktivan
                                                    Else
                                                        ' vise izabranih artikala (npr. za stampu): traka ostaje, prazna
                                                        PrikaziPraznuTraku()
                                                    End If

                                                End If

                                            End Sub
        AddHandler dGrid1.CellEditEnding, Async Sub(s, e)
                                              If e.EditAction = DataGridEditAction.Commit Then
                                                  If dGrid1.SelectedItem IsNot Nothing AndAlso dGrid1.SelectedItems.Count = 1 Then
                                                      Dim editedTextbox As TextBox = TryCast(e.EditingElement, TextBox)
                                                      If editedTextbox IsNot Nothing Then
                                                          Dim noviTekst As String = editedTextbox.Text

                                                          Dim item As Artikal = CType(e.Row.Item, Artikal)

                                                          ' naziv polja iz vezivanja kolone (ne zavisi od redosleda kolona -
                                                          ' korisnik moze da prevuce kolonu na drugo mesto)
                                                          Dim columnName As String = CType(e.Column.Header, String)
                                                          Dim kol = TryCast(e.Column, DataGridBoundColumn)
                                                          Dim veza = If(kol Is Nothing, Nothing, TryCast(kol.Binding, Binding))
                                                          Dim dozvoljena As String() = {"NazivSrpski", "NazivKineski", "Opis", "JedinicaMere", "BarCod", "TipPoreskeStope", "Cena", "Zaliha", "Pasivan"}
                                                          If veza Is Nothing OrElse veza.Path Is Nothing OrElse Not dozvoljena.Contains(veza.Path.Path) Then
                                                              ' npr. Sifra se ne menja u tabeli
                                                              e.Cancel = True
                                                              MsgBox(Recnik.DajRec("Polje ", Kineski) & columnName & Recnik.DajRec(" se ne moze korigovati", Kineski), MsgBoxStyle.Critical)
                                                              Return
                                                          End If
                                                          columnName = veza.Path.Path

                                                          If columnName = "TipPoreskeStope" Then
                                                              Dim t As String = noviTekst.Trim()
                                                              If t <> "1" AndAlso t <> "2" AndAlso t <> "3" AndAlso t <> "4" Then
                                                                  e.Cancel = True
                                                                  MessageBox.Show(Recnik.DajRec("Poreska stopa može biti 1, 2, 3 ili 4.", Kineski))
                                                                  Return
                                                              End If
                                                              ' item jos ima staru stopu (nova se upisuje tek ispod)
                                                              If Not DozvoljenaPoreskaStopa(Convert.ToInt32(t), item.TipPoreskeStope) Then
                                                                  e.Cancel = True
                                                                  Return
                                                              End If
                                                              noviTekst = t
                                                          End If

                                                          Try
                                                              Dim origArt As Artikal = Await DajArtikalPoSifri(PrijavljenaProdavnica, item.Sifra, True)
                                                              CallByName(item, columnName, CallType.Let, noviTekst)
                                                              Dim sifra = item.Sifra
                                                              Dim ln As List(Of Nalepnica) = Await DajNalepniceZaSifruArtikla(PrijavljenaProdavnica, sifra)
                                                              If ln.Count > 0 Then
                                                                  Select Case MessageBox.Show(Recnik.DajRec("Za ovaj artikal već postoji nalepnica." & vbCrLf &
                                                                                                            "Da li želite da kreirate novi artikal?" & vbCrLf &
                                                                                                            "Yes - novi artikal" & vbCrLf &
                                                                                                            "No - unos cene" & vbCrLf &
                                                                                                            "Cancel - odustajanje", Kineski), Recnik.DajRec("Upozorenje", Kineski),
                                                                    MessageBoxButton.YesNoCancel, MessageBoxImage.Warning)
                                                                      Case MessageBoxResult.Yes
                                                                          e.Row.Item = origArt
                                                                          cmdNew_Click(Nothing, Nothing)
                                                                      Case MessageBoxResult.No
                                                                          Dim r = Await UpdateArtikal(item, True)
                                                                      Case MessageBoxResult.Cancel
                                                                          e.Row.Item = origArt
                                                                          Exit Sub
                                                                  End Select
                                                              Else
                                                                  Dim r = Await UpdateArtikal(item, True)
                                                                  MessageBox.Show(Recnik.DajRec("Artikal je ažuriran.", Kineski), Recnik.DajRec("Informacija", Kineski),
                                                                                  MessageBoxButton.OK, MessageBoxImage.Information)
                                                              End If

                                                          Catch ex As Exception
                                                              MsgBox(Recnik.DajRec("Polje ", Kineski) & columnName & Recnik.DajRec(" se ne moze korigovati", Kineski), MsgBoxStyle.Critical)
                                                          End Try

                                                      End If
                                                  Else
                                                      PrikaziPraznuTraku()
                                                  End If
                                              End If
                                          End Sub

        mainPanel.Children.Add(dGrid1)

        dGrid1.Visibility = Visibility.Visible
        sptMain.Visibility = Visibility.Collapsed
        Grid.SetRowSpan(dGrid1, 3)

        sPanel.Children.Clear()
        dGrid1.ItemsSource = Nothing
        dGrid1.Columns.Clear()
        dGrid1.AutoGenerateColumns = False


        Artikli = Artikli.OrderByDescending(Function(x) x.Sifra).ToList()
        dGrid1.ItemsSource = Artikli
        ConfigureDataGridColumns()
        ButtonPanel()

        ' traka za unos (gore) se vidi odmah, prazna; unos novog artikla tek tasterom Novi,
        ' izmena izborom artikla u tabeli
        PrikaziPraznuTraku()

    End Sub

    ' tanka uspravna linija izmedju grupa tastera u traci za unos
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

    Private Sub PrikaziPraznuTraku()
        SetTextBoxes()
        Action = ""
        sPanel.Background = New SolidColorBrush(ColorConverter.ConvertFromString("#D6E5EA"))
    End Sub

    ' Traka za unos u rezimu "novi artikal" (taster Novi): prazna polja, nova sifra (sledeca slobodna)
    ' stize sa servera, kursor u polju Sifra.
    Private Async Sub PripremiNoviUnos(fokus As Boolean)
        SetTextBoxes()
        Action = "New"
        sPanel.Background = New SolidColorBrush(ColorConverter.ConvertFromString("#D6E5EA"))
        Dim poljeSifra As TextBox = TxtSifra
        ' novi artikal dobija osnovnu poresku stopu; druga stopa trazi PIN (DozvoljenaPoreskaStopa)
        TxtPoreskaStopa.Text = OsnovnaPoreskaStopa.ToString()
        If fokus Then poljeSifra.Focus()

        Dim r As Response = Await DajNovuSifruArtikla(True)
        ' u medjuvremenu je traka mozda ponovo napravljena (izbor artikla u gridu, drugi modul...)
        If poljeSifra IsNot TxtSifra OrElse Action <> "New" Then Return
        If r IsNot Nothing AndAlso r.Status = "OK" Then
            If poljeSifra.Text = "" Then poljeSifra.Text = r.Message
        ElseIf fokus Then
            MessageBox.Show(If(r Is Nothing, "", r.Message), Recnik.DajRec("Greška", Kineski), MessageBoxButton.OK, MessageBoxImage.Error)
        End If
    End Sub

    Public Sub ButtonPanel()
        modulGrid.Children.Clear()

        Dim lblImports As New Label With {
            .Content = Recnik.DajRec("Artikli", Kineski),
            .FontSize = 20,
            .Foreground = Brushes.White,
            .Margin = New Thickness(15, 140, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top
        }
        modulGrid.Children.Add(lblImports)

        ' Novi, Print i Broj komada za stampu su u traci za unos (SetTextBoxes), pored OK i Cancel
        Dim cmdImport As Button = (New Taster()).DajTasterVeci("cmdImport", Recnik.DajRec("Import DBF", Kineski), Recnik.DajRec("Uvoz novih artikala iz DBF tabele", Kineski), "pack://application:,,,/icons/Import.png", AddressOf cmdImport_Click, 255)
        modulGrid.Children.Add(cmdImport)

        Dim cmdImportExcel As Button = (New Taster()).DajTasterVeci("cmdImportExcel", Recnik.DajRec("Import Excel", Kineski), Recnik.DajRec("Uvoz novih artikala iz Excel tabele", Kineski), "pack://application:,,,/icons/Import.png", AddressOf cmdImportExcel_Click, 310)
        modulGrid.Children.Add(cmdImportExcel)
        ' Brisanje je u traci za unos (SetTextBoxes)
    End Sub

    Public Sub cmdNew_Click(sender As Object, e As RoutedEventArgs)
        TekuciDokument = "NoviArtikli"
        DokumentacioniPut.Add(TekuciDokument)

        ' izabrani artikal u gridu se otpusta da se ne bi mislilo da se on menja
        If dGrid1 IsNot Nothing Then dGrid1.UnselectAll()
        PripremiNoviUnos(True)
    End Sub

    Public Sub cmdEdit_Click(sender As Object, e As RoutedEventArgs)
        sPanel.Children.Clear()
        SetTextBoxes()
        Action = "Edit"

        If dGrid1.SelectedItem IsNot Nothing Then
            Dim selectedCategory As Artikal = CType(dGrid1.SelectedItem, Artikal)
            TxtNazivKineski.Text = selectedCategory.NazivKineski
            TxtNazivSrpski.Text = selectedCategory.NazivSrpski
            TxtSifra.Text = selectedCategory.Sifra.ToString()
            TxtCena.Text = selectedCategory.Cena.ToString("F2", CultureInfo.InvariantCulture)
            TxtZaliha.Text = selectedCategory.Zaliha.ToString()
            TxtBarKod.Text = selectedCategory.BarCod
            TxtPoreskaStopa.Text = selectedCategory.TipPoreskeStope.ToString()
            OriginalnaPoreskaStopa = selectedCategory.TipPoreskeStope
            TxtJM.Text = selectedCategory.JedinicaMere
            TxtOpis.Text = selectedCategory.Opis
            ChkPasivan.IsChecked = selectedCategory.Pasivan
            TxtSifra.Focus()
        Else
            MessageBox.Show(Recnik.DajRec("Izaberite artikal za izmenu.", Kineski))
        End If
    End Sub

    Private Sub ConfigureDataGridColumns()
        Dim s = GetWindowsScaling()

        Dim idColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Šifra", Kineski),
            .Binding = New Binding("Sifra"),
            .Width = New DataGridLength(70, DataGridLengthUnitType.Pixel)
        }
        dGrid1.Columns.Add(idColumn)

        Dim srpskiColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Naziv srpski", Kineski),
            .Binding = New Binding("NazivSrpski"),
            .Width = New DataGridLength(200, DataGridLengthUnitType.Pixel)
        }
        dGrid1.Columns.Add(srpskiColumn)

        Dim nameColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Naziv kineski", Kineski),
            .Binding = New Binding("NazivKineski"),
            .Width = New DataGridLength(200, DataGridLengthUnitType.Pixel)
        }
        dGrid1.Columns.Add(nameColumn)

        Dim opisColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Opis", Kineski),
            .Binding = New Binding("Opis"),
            .Width = New DataGridLength(200, DataGridLengthUnitType.Pixel)
        }
        dGrid1.Columns.Add(opisColumn)

        Dim jmColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("J.mere", Kineski),
            .Binding = New Binding("JedinicaMere"),
            .Width = New DataGridLength(60, DataGridLengthUnitType.Pixel)
        }
        dGrid1.Columns.Add(jmColumn)

        Dim bcColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("BarCod", Kineski),
            .Binding = New Binding("BarCod"),
            .Width = New DataGridLength(120, DataGridLengthUnitType.Pixel)
        }
        dGrid1.Columns.Add(bcColumn)

        Dim psColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("P. stopa", Kineski),
            .Binding = New Binding("TipPoreskeStope"),
            .Width = New DataGridLength(60, DataGridLengthUnitType.Pixel)
        }
        dGrid1.Columns.Add(psColumn)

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

        dGrid1.Columns.Add(cenaColumn)


        'Dim popustBinding As New Binding("Popust") With {
        '    .StringFormat = "N2" ' Or "N2" for comma-separated thousands (e.g., 1,234.00)
        '}

        'Dim popustColumn As New DataGridTextColumn With {
        '    .Header = Recnik.DajRec("Popust", Kineski),
        '    .Binding = popustBinding,
        '    .Width = New DataGridLength(70, DataGridLengthUnitType.Pixel),
        '    .ElementStyle = rightAlignStyle
        '}

        'dGrid1.Columns.Add(popustColumn)

        'Dim popustactiveColumn As New DataGridCheckBoxColumn With {
        '    .Header = Recnik.DajRec("Pop. aktivan", Kineski),
        '    .Binding = New Binding("PopustAktivan"),
        '    .Width = New DataGridLength(70, DataGridLengthUnitType.Pixel)
        '}
        'dGrid1.Columns.Add(popustactiveColumn)


        Dim lagerColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Lager", Kineski),
            .Binding = New Binding("Zaliha"),
            .Width = New DataGridLength(70, DataGridLengthUnitType.Pixel),
            .ElementStyle = rightAlignStyle
        }
        dGrid1.Columns.Add(lagerColumn)

        Dim activeColumn As New DataGridCheckBoxColumn With {
            .Header = Recnik.DajRec("Pasivan", Kineski),
            .Binding = New Binding("Pasivan"),
            .Width = New DataGridLength(70, DataGridLengthUnitType.Pixel)
        }
        dGrid1.Columns.Add(activeColumn)

    End Sub

    Public Sub SetTextBoxes()
        sPanel.Children.Clear()

        ' Sifra
        sPanel.Children.Add(New Label With {
            .Content = Recnik.DajRec("Šifra", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Margin = New Thickness(5, 5, 0, 0)
        })
        TxtSifra = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(5, 0, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 70,
            .Name = "TxtSifra",
            .TabIndex = 1
        }
        AddHandler TxtSifra.KeyDown, Sub(s, e)
                                         If e.Key = Key.Enter Then
                                             TxtBarKod.Text = TxtSifra.Text
                                             TxtNazivSrpski.Focus()
                                             TxtNazivSrpski.SelectAll()
                                         End If
                                     End Sub
        Grid.SetRow(TxtSifra, 1)
        sPanel.Children.Add(TxtSifra)

        ' Srpski
        sPanel.Children.Add(New Label With {
            .Content = Recnik.DajRec("Naziv srpski", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Margin = New Thickness(80, 5, 0, 0)
        })
        TxtNazivSrpski = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(80, 0, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 190,
            .Name = "TxtNazivSrpski",
            .TabIndex = 1
        }
        AddHandler TxtNazivSrpski.KeyDown, Sub(s, e)
                                               If e.Key = Key.Enter Then
                                                   TxtNazivKineski.Focus()
                                                   TxtNazivKineski.SelectAll()
                                               End If
                                           End Sub
        Grid.SetRow(TxtNazivSrpski, 1)
        sPanel.Children.Add(TxtNazivSrpski)

        ' Label and TextBox for Name
        sPanel.Children.Add(New Label With {
            .Content = Recnik.DajRec("Naziv kineski", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Margin = New Thickness(275, 5, 0, 0)
        })

        TxtNazivKineski = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(275, 0, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 195,
            .Name = "TxtNazivKineski",
            .TabIndex = 2
        }
        AddHandler TxtNazivKineski.KeyDown, Sub(s, e)
                                                If e.Key = Key.Enter Then
                                                    TxtOpis.Focus()
                                                    TxtOpis.SelectAll()
                                                End If
                                            End Sub
        Grid.SetRow(TxtNazivKineski, 1)
        sPanel.Children.Add(TxtNazivKineski)

        ' Opis
        sPanel.Children.Add(New Label With {
            .Content = Recnik.DajRec("Opis", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Margin = New Thickness(475, 5, 0, 0)
        })

        TxtOpis = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(475, 0, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 195,
            .Name = "TxtOpis",
            .TabIndex = 2
        }
        AddHandler TxtOpis.KeyDown, Sub(s, e)
                                        If e.Key = Key.Enter Then
                                            TxtJM.Focus()
                                            TxtJM.SelectAll()
                                        End If
                                    End Sub
        Grid.SetRow(TxtOpis, 1)
        sPanel.Children.Add(TxtOpis)

        ' JM
        sPanel.Children.Add(New Label With {
            .Content = Recnik.DajRec("J.mere", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Margin = New Thickness(675, 5, 0, 0)
        })

        TxtJM = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(675, 0, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 55,
            .Name = "TxtJM",
            .TabIndex = 2
        }
        AddHandler TxtJM.KeyDown, Sub(s, e)
                                      If e.Key = Key.Enter Then
                                          TxtBarKod.Focus()
                                          TxtBarKod.SelectAll()
                                      End If
                                  End Sub
        Grid.SetRow(TxtJM, 1)
        sPanel.Children.Add(TxtJM)

        ' BAR CODE
        sPanel.Children.Add(New Label With {
            .Content = Recnik.DajRec("BarCod", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Margin = New Thickness(735, 5, 0, 0)
        })

        TxtBarKod = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(735, 0, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 110,
            .Name = "TxtBarKod",
            .TabIndex = 2
        }
        AddHandler TxtBarKod.KeyDown, Sub(s, e)
                                          If e.Key = Key.Enter Then
                                              TxtPoreskaStopa.Focus()
                                              TxtPoreskaStopa.SelectAll()
                                          End If
                                      End Sub
        Grid.SetRow(TxtBarKod, 1)
        sPanel.Children.Add(TxtBarKod)

        ' Poreska stopa
        sPanel.Children.Add(New Label With {
            .Content = Recnik.DajRec("P. stopa", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Margin = New Thickness(845, 5, 0, 0)
        })

        TxtPoreskaStopa = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(850, 0, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 60,
            .Name = "TxtPoreskaStopa",
            .TabIndex = 2
        }
        AddHandler TxtPoreskaStopa.KeyDown, Sub(s, e)
                                                If e.Key = Key.Enter Then
                                                    TxtCena.Focus()
                                                    TxtCena.SelectAll()
                                                End If
                                            End Sub
        Grid.SetRow(TxtPoreskaStopa, 1)
        sPanel.Children.Add(TxtPoreskaStopa)

        ' Cena
        sPanel.Children.Add(New Label With {
            .Content = Recnik.DajRec("Cena", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Margin = New Thickness(915, 5, 0, 0)
        })

        TxtCena = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(915, 0, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 70,
            .Name = "TxtCena",
            .TabIndex = 2
        }
        AddHandler TxtCena.KeyDown, Sub(s, e)
                                        If e.Key = Key.Enter Then
                                            TxtZaliha.Focus()
                                            TxtZaliha.SelectAll()
                                        End If
                                    End Sub
        Grid.SetRow(TxtCena, 1)
        sPanel.Children.Add(TxtCena)

        '' Popust
        'sPanel.Children.Add(New Label With {
        '    .Content = Recnik.DajRec("Popust", Kineski),
        '    .FontSize = 14,
        '    .Foreground = Brushes.Black,
        '    .Margin = New Thickness(980, 0, 0, 0)
        '})

        'TxtPopust = New TextBox With {
        '    .FontSize = 14,
        '    .Foreground = Brushes.Black,
        '    .Padding = New Thickness(0, 3, 0, 0),
        '    .Margin = New Thickness(980, 0, 0, 0),
        '    .HorizontalAlignment = HorizontalAlignment.Left,
        '    .VerticalAlignment = VerticalAlignment.Top,
        '    .Height = 25,
        '    .Width = 60,
        '    .Name = "TxtPopust",
        '    .TabIndex = 2
        '}
        'AddHandler TxtPopust.KeyDown, Sub(s, e)
        '                                  If e.Key = Key.Enter Then
        '                                      TxtZaliha.Focus()
        '                                      TxtZaliha.SelectAll()
        '                                  End If
        '                              End Sub
        'Grid.SetRow(TxtPopust, 1)
        'sPanel.Children.Add(TxtPopust)

        '' Popust aktivan
        'sPanel.Children.Add(New Label With {
        '    .Content = Recnik.DajRec("Pop. aktivan", Kineski),
        '    .FontSize = 14,
        '    .Foreground = Brushes.Black,
        '    .Margin = New Thickness(1030, 0, 0, 0)
        '})
        'ChkPopustAktivan = New CheckBox With {
        '    .Margin = New Thickness(1070, 0, 0, 0),
        '    .IsChecked = False,
        '    .HorizontalAlignment = HorizontalAlignment.Left,
        '    .VerticalAlignment = VerticalAlignment.Top,
        '    .Height = 25,
        '    .Width = 30,
        '    .Name = "ChkPAktivan"
        '}
        'Grid.SetRow(ChkPopustAktivan, 1)
        'sPanel.Children.Add(ChkPopustAktivan)

        ' Zaliha
        sPanel.Children.Add(New Label With {
            .Content = Recnik.DajRec("Lager", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Margin = New Thickness(990, 5, 0, 0)
        })

        TxtZaliha = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(990, 0, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 60,
            .Name = "TxtZaliha",
            .TabIndex = 2
        }
        AddHandler TxtZaliha.KeyDown, Sub(s, e)
                                          If e.Key = Key.Enter Then cmdOK_Click(Nothing, Nothing)
                                      End Sub
        Grid.SetRow(TxtZaliha, 1)
        sPanel.Children.Add(TxtZaliha)

        ' Active
        sPanel.Children.Add(New Label With {
            .Content = Recnik.DajRec("Pasivan", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Margin = New Thickness(1070, 5, 0, 0)
        })
        ChkPasivan = New CheckBox With {
            .Margin = New Thickness(1080, 0, 0, 0),
            .IsChecked = False,
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 30,
            .Name = "ChkPasivan"
        }
        Grid.SetRow(ChkPasivan, 1)
        sPanel.Children.Add(ChkPasivan)

        ' OK and Cancel Buttons
        Dim cmdOK As Button = (New Taster()).DajTasterManji("cmdOK", "", Recnik.DajRec("Snimi podatke u bazu", Kineski), "pack://application:,,,/icons/ok.png", AddressOf cmdOK_Click, 5, 1140)
        Dim cmdCancel As Button = (New Taster()).DajTasterManji("cmdCancel", "", Recnik.DajRec("Odustani", Kineski), "pack://application:,,,/icons/cancel.png", AddressOf cmdCancel_Click, 40, 1140)

        Grid.SetRow(cmdOK, 0)
        Grid.SetRow(cmdCancel, 0)
        Grid.SetRowSpan(cmdOK, 2)
        Grid.SetRowSpan(cmdCancel, 2)
        sPanel.Children.Add(cmdOK)
        sPanel.Children.Add(cmdCancel)

        ' Raspored desno od polja, u tri grupe odvojene tankom linijom:
        '   OK / Cancel (snimanje unosa) | Novi / Brisanje (artikal) | Komada + Print + QR (nalepnice)
        DodajLiniju(1184)

        Dim cmdNovi As Button = (New Taster()).DajTasterManji("cmdNew", "", Recnik.DajRec("Novi artikal", Kineski), "pack://application:,,,/icons/NEW.png", AddressOf cmdNew_Click, 5, 1196)
        Dim cmdBrisi As Button = (New Taster()).DajTasterManji("cmdBrisanje", "", Recnik.DajRec("Brisanje artikla iz šifarnika", Kineski), "pack://application:,,,/icons/Brisanje.png", AddressOf cmdBrisanje_Click, 40, 1196)
        Grid.SetRowSpan(cmdNovi, 2)
        Grid.SetRowSpan(cmdBrisi, 2)
        sPanel.Children.Add(cmdNovi)
        sPanel.Children.Add(cmdBrisi)

        DodajLiniju(1240)

        ' broj komada: vrednost se pamti i kad se traka ponovo napravi (izbor drugog artikla)
        Dim brojKomada As String = If(TxtBrojKomada IsNot Nothing AndAlso TxtBrojKomada.Text <> "", TxtBrojKomada.Text, "1")
        lblBrojKomada = New Label With {
            .Content = Recnik.DajRec("Broj komada za štampu", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Margin = New Thickness(1248, 5, 0, 0)
        }
        sPanel.Children.Add(lblBrojKomada)
        ' Print desno od broja komada, u visini polja
        Dim cmdStampa As Button = (New Taster()).DajTasterManji("cmdPrint", "", Recnik.DajRec("Štampa nalepnica za izabrane artikle", Kineski), "pack://application:,,,/icons/STAMPA.png", AddressOf cmdPrint_Click, 40, 1310)
        Grid.SetRowSpan(cmdStampa, 2)
        sPanel.Children.Add(cmdStampa)
        ' QR kod sa sifrom artikla, desno od Print
        Dim cmdStampaQR As Button = (New Taster()).DajTasterManji("cmdPrintQR", "", Recnik.DajRec("Štampa QR koda sa šifrom za izabrane artikle", Kineski), "pack://application:,,,/icons/StampaQR.png", AddressOf cmdPrintQR_Click, 40, 1346)
        Grid.SetRowSpan(cmdStampaQR, 2)
        sPanel.Children.Add(cmdStampaQR)

        TxtBrojKomada = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(1252, 0, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 50,
            .Text = brojKomada,
            .Name = "TxtBrojKomada",
            .ToolTip = Recnik.DajRec("Broj komada za štampu", Kineski)
        }
        AddHandler TxtBrojKomada.GotFocus, Sub(s, e) CType(s, TextBox).SelectAll()
        Grid.SetRow(TxtBrojKomada, 1)
        sPanel.Children.Add(TxtBrojKomada)

        ' pozicije iznad su za siroki ekran; na uzem se traka sabija da svi tasteri ostanu vidljivi
        pocetneX.Clear()
        For Each el As UIElement In sPanel.Children
            Dim fe = TryCast(el, FrameworkElement)
            If fe IsNot Nothing Then pocetneX(fe) = fe.Margin.Left
        Next
        If Not sabijanjePovezano Then
            sabijanjePovezano = True
            AddHandler sPanel.SizeChanged, Sub(s, e) RasporediTraku()
        End If
        RasporediTraku()
    End Sub

    ' ---- Traka na manjim ekranima ----
    ' Polja i tasteri su postavljeni za sirinu ~1410 px. Kad je traka uza, nazivi (srpski, kineski, opis)
    ' se suzavaju, ostala polja i tasteri se pomeraju ulevo, a "Broj komada za štampu" postaje "Komada".
    Private lblBrojKomada As Label
    Private ReadOnly pocetneX As New Dictionary(Of FrameworkElement, Double)
    Private sabijanjePovezano As Boolean
    Private ReadOnly SirinaNaziva As Double() = {190, 195, 195}        ' srpski, kineski, opis (pocetna sirina)
    Private ReadOnly PocetakNaziva As Double() = {80, 275, 475}        ' x pocetak te kolone
    Private Const MinSirinaNaziva As Double = 80

    Private Shared Function SirinaTeksta(lbl As Label, tekst As String) As Double
        Dim l As New Label With {.Content = tekst, .FontSize = lbl.FontSize, .Padding = lbl.Padding}
        l.Measure(New Size(Double.PositiveInfinity, Double.PositiveInfinity))
        Return l.DesiredSize.Width
    End Function

    Private Sub RasporediTraku()
        ' traka trenutno pripada drugom modulu ili jos nije izmerena
        If TxtSifra Is Nothing OrElse TxtSifra.Parent IsNot sPanel OrElse lblBrojKomada Is Nothing Then Return
        Dim w As Double = sPanel.ActualWidth
        If w <= 0 Then Return

        Dim punNaziv As String = Recnik.DajRec("Broj komada za štampu", Kineski)
        Dim kratakNaziv As String = Recnik.DajRec("Komada", Kineski)
        Dim xKomada As Double = 1248, krajTastera As Double = 1378, rezerva As Double = 8

        Dim treba As Double = Math.Max(krajTastera, xKomada + SirinaTeksta(lblBrojKomada, punNaziv)) + rezerva
        Dim sabij As Double = 0
        If w >= treba Then
            lblBrojKomada.Content = punNaziv
        Else
            lblBrojKomada.Content = kratakNaziv
            treba = Math.Max(krajTastera, xKomada + SirinaTeksta(lblBrojKomada, kratakNaziv)) + rezerva
            sabij = Math.Max(0, treba - w)
        End If

        ' koliko se suzava svaka kolona naziva (srazmerno, ne ispod minimuma)
        Dim ukupno As Double = SirinaNaziva.Sum()
        Dim suzenje(2) As Double
        For i As Integer = 0 To 2
            suzenje(i) = Math.Min(SirinaNaziva(i) - MinSirinaNaziva, sabij * SirinaNaziva(i) / ukupno)
        Next

        For Each par In pocetneX
            Dim fe As FrameworkElement = par.Key
            Dim x As Double = par.Value
            Dim pomak As Double = 0
            For i As Integer = 0 To 2
                ' elementi desno od kolone i se pomeraju za njeno suzenje
                If x >= PocetakNaziva(i) + SirinaNaziva(i) Then pomak += suzenje(i)
            Next
            Dim m As Thickness = fe.Margin
            fe.Margin = New Thickness(x - pomak, m.Top, m.Right, m.Bottom)
        Next
        TxtNazivSrpski.Width = SirinaNaziva(0) - suzenje(0)
        TxtNazivKineski.Width = SirinaNaziva(1) - suzenje(1)
        TxtOpis.Width = SirinaNaziva(2) - suzenje(2)
    End Sub

    Public Async Sub cmdOK_Click(sender As Object, e As RoutedEventArgs)
        If Action = "" Then
            MessageBox.Show(Recnik.DajRec("Kliknite Novi za unos novog artikla ili izaberite artikal u tabeli za izmenu.", Kineski),
                            Recnik.DajRec("Informacija", Kineski), MessageBoxButton.OK, MessageBoxImage.Information)
            Return
        End If

        If TxtNazivSrpski.Text = "" Then
            MessageBox.Show(Recnik.DajRec("Srpski naziv je obavezan.", Kineski))
            Return
        End If

        If TxtPoreskaStopa.Text = "" Then
            MessageBox.Show(Recnik.DajRec("Poreska stopa je obavezna.", Kineski))
            TxtPoreskaStopa.Focus()
            Return
        ElseIf TxtPoreskaStopa.Text = "0" Then
            MessageBox.Show(Recnik.DajRec("Poreska stopa može biti 1, 2, 3 ili 4.", Kineski))
            TxtPoreskaStopa.Focus()
            Return
        ElseIf TxtPoreskaStopa.Text <> "1" And TxtPoreskaStopa.Text <> "2" And TxtPoreskaStopa.Text <> "3" And TxtPoreskaStopa.Text <> "4" Then
            MessageBox.Show(Recnik.DajRec("Poreska stopa može biti 1, 2, 3 ili 4.", Kineski))
            TxtPoreskaStopa.Focus()
            Return
        End If

        ' stopa razlicita od osnovne trazi PIN (kod izmene samo ako je stopa promenjena)
        Dim staraStopa As Integer? = Nothing
        If Action = "Edit" Then staraStopa = OriginalnaPoreskaStopa
        If Not DozvoljenaPoreskaStopa(Convert.ToInt32(TxtPoreskaStopa.Text), staraStopa) Then
            TxtPoreskaStopa.Focus()
            TxtPoreskaStopa.SelectAll()
            Return
        End If

        Dim art As New Artikal With {
            .Sifra = If(String.IsNullOrEmpty(TxtSifra.Text), 0, Convert.ToInt32(TxtSifra.Text)),
            .NazivKineski = TxtNazivKineski.Text,
            .NazivSrpski = TxtNazivSrpski.Text,
            .Opis = TxtOpis.Text,
            .JedinicaMere = TxtJM.Text,
            .BarCod = TxtBarKod.Text,
            .TipPoreskeStope = If(String.IsNullOrEmpty(TxtPoreskaStopa.Text), 0, Convert.ToInt32(TxtPoreskaStopa.Text)),
            .Cena = If(String.IsNullOrEmpty(TxtCena.Text), 0D, Convert.ToDecimal(TxtCena.Text, CultureInfo.InvariantCulture)),
            .Zaliha = If(String.IsNullOrEmpty(TxtZaliha.Text), 0D, Convert.ToDecimal(TxtZaliha.Text, CultureInfo.InvariantCulture)),
            .Pasivan = ChkPasivan.IsChecked,
            .KataloskiBroj = If(String.IsNullOrEmpty(TxtSifra.Text), 0, Convert.ToInt32(TxtSifra.Text)),
            .Prodavnica = PrijavljenaProdavnica
        }

        Dim r As Response = Nothing
        If Action = "New" Then
            r = Await SnimiArtikal(art, True)
            If r.Status <> "OK" Then
                MsgBox(Recnik.DajRec("Greška prilikom snimanja artikla: ", Kineski) & Recnik.DajRec(r.Message, Kineski), MsgBoxStyle.Critical)
                Return
            End If
        ElseIf Action = "Edit" Then
            Dim ln As List(Of Nalepnica) = Await DajNalepniceZaSifruArtikla(PrijavljenaProdavnica, TxtSifra.Text)
            If ln.Count > 0 Then
                Select Case MessageBox.Show(Recnik.DajRec("Za ovaj artikal već postoji nalepnica." & vbCrLf &
                                                          "Da li želite da kreirate novi artikal?" & vbCrLf &
                                                          "Yes - novi artikal" & vbCrLf &
                                                          "No - unos cene" & vbCrLf &
                                                          "Cancel - odustajanje", Kineski), Recnik.DajRec("Greška", Kineski),
                  MessageBoxButton.YesNoCancel, MessageBoxImage.Question)
                    Case MessageBoxResult.Yes
                        ' uneti podaci se snimaju kao novi artikal, sa sledecom slobodnom sifrom
                        Dim ns As Response = Await DajNovuSifruArtikla(True)
                        Dim novaSifra As Integer
                        If ns Is Nothing OrElse ns.Status <> "OK" OrElse Not Integer.TryParse(ns.Message, novaSifra) Then
                            MessageBox.Show(If(ns Is Nothing, "", Recnik.DajRec(ns.Message, Kineski)), Recnik.DajRec("Greška", Kineski), MessageBoxButton.OK, MessageBoxImage.Error)
                            Return
                        End If
                        art.Sifra = novaSifra
                        art.KataloskiBroj = novaSifra
                        Action = "New"
                        r = Await SnimiArtikal(art, True)
                        If r.Status <> "OK" Then
                            MsgBox(Recnik.DajRec("Greška prilikom snimanja artikla: ", Kineski) & Recnik.DajRec(r.Message, Kineski), MsgBoxStyle.Critical)
                            Return
                        End If
                    Case MessageBoxResult.No
                        r = Await UpdateArtikal(art, True)
                    Case MessageBoxResult.Cancel
                        Exit Sub
                End Select
            Else
                ' artikal jos nema nalepnicu: izmena se snima bez pitanja
                r = Await UpdateArtikal(art, True)
            End If
        End If

        If r IsNot Nothing Then

            If r.Status <> "OK" Then
                MessageBox.Show(Recnik.DajRec(r.Message, Kineski), Recnik.DajRec("Greška", Kineski), MessageBoxButton.OK, MessageBoxImage.Error)
            Else
                MessageBox.Show(Recnik.DajRec(r.Message, Kineski), Recnik.DajRec("Informacija", Kineski), MessageBoxButton.OK, MessageBoxImage.Information)
            End If
        End If

        sPanel.Children.Clear()

        If SekvencaZaTrazenje <> "" Then
            Artikli = Await DajArtikle(Prodavnica, True)
            Artikli = TraziArtikle(Artikli, SekvencaZaTrazenje)
        Else
            Artikli = Await DajArtikle(Prodavnica, True)
        End If
        Artikli = Artikli.OrderByDescending(Function(x) x.Sifra).ToList()

        dGrid1.ItemsSource = Nothing
        dGrid1.Columns.Clear()
        dGrid1.AutoGenerateColumns = False
        ConfigureDataGridColumns()
        'Artikli = Artikli.OrderBy(Function(x) x.Sifra).ToList()
        dGrid1.ItemsSource = Artikli

        ' snimljeni artikal ostaje izabran (traka prikazuje njega, Print stampa njega);
        ' ako ga trenutna pretraga ne prikazuje, traka je prazna
        Dim snimljen As Artikal = Artikli.FirstOrDefault(Function(x) x.Sifra = art.Sifra)
        If snimljen IsNot Nothing Then
            dGrid1.SelectedItem = snimljen   ' SelectionChanged puni traku (izmena)
            dGrid1.ScrollIntoView(snimljen)
        Else
            dGrid1.UnselectAll()
            PrikaziPraznuTraku()
        End If
        If UnosIzUlaza Then

            'sufMain.modulGrid = modulGrid
            'sufMain.sPanel = sPanel
            'sufMain.mainPanel = mainPanel
            sufMain.Stavke = New List(Of Nalepnica)()
            sufMain.Artikli = Artikli
            sufMain.grdSrednji = grdUlaz
            sufMain.UnosIzUlaza = True
            sufMain.UnosIzUlazaBroj = UnosIzUlazaBroj

            sufMain.SetInterface()
            'suf.cmdNew_Click(Nothing, Nothing)
            sufMain.TxtSifra.Text = art.Sifra.ToString()
            NovaSifraIzUlaza = art.Sifra
            TekuciDokument = "UlazStampa"
        End If
    End Sub

    ' Cancel ne sklanja traku, nego je prazni (bez izabranog artikla)
    Public Sub cmdCancel_Click(sender As Object, e As RoutedEventArgs)
        If dGrid1 IsNot Nothing AndAlso sender IsNot Nothing Then dGrid1.UnselectAll()
        PrikaziPraznuTraku()
    End Sub

    Public Async Sub cmdImport_Click(sender As Object, e As RoutedEventArgs)
        VrstaImporta = "DB"
        Dim wImp As New winImport
        wImp.ShowDialog()
        Artikli = Await DajArtikle(Prodavnica, True)
        Artikli = Artikli.OrderByDescending(Function(x) x.Sifra).ToList()
        dGrid1.ItemsSource = Artikli
    End Sub

    Public Async Sub cmdImportExcel_Click(sender As Object, e As RoutedEventArgs)
        VrstaImporta = "Excel"
        Dim wImp As New winImport
        wImp.ShowDialog()
        Artikli = Await DajArtikle(Prodavnica, True)
        Artikli = Artikli.OrderByDescending(Function(x) x.Sifra).ToList()
        dGrid1.ItemsSource = Artikli
    End Sub

    Public Sub cmdPrint_Click(sender As Object, e As RoutedEventArgs)
        Dim sirina As Double = 33.5
        Dim visina As Double = 19
        Dim gap As Double = 2
        Dim dg As Double = 0

        Dim komada As Integer
        If Not Integer.TryParse(TxtBrojKomada.Text.Trim(), komada) OrElse komada < 1 Then
            MessageBox.Show(Recnik.DajRec("Broj komada za štampu mora biti ceo broj veći od nule.", Kineski),
                            Recnik.DajRec("Greška", Kineski), MessageBoxButton.OK, MessageBoxImage.Warning)
            TxtBrojKomada.Focus()
            Return
        End If

        If dGrid1.SelectedItem IsNot Nothing Then
            'Dim stikeri As New List(Of NalepnicaPrint)
            Dim stikeri As New Dictionary(Of NalepnicaPrint, Integer)
            For Each item As Artikal In dGrid1.SelectedItems
                If item IsNot Nothing Then
                    Dim art As Artikal = CType(item, Artikal)
                    Select Case KojaNalepnica
                        Case "A"
                            gap = HorizontalGap
                            sirina = SirinaNalepnice_mm
                            visina = VisinaNalepnice_mm
                            dg = DeltaGap
                            If NalepnicaDatum Then
                                _sticker = New NalepnicaPrint With {
                                    .Naziv = New Polje With {.Tekst = art.NazivSrpski, .X = XNaziv, .Y = YNaziv, .FontSize = FontNaziv, .Poravnanje = HorizontalAlignment.Left},
                                    .NazivKineski = New Polje With {.Tekst = art.NazivKineski, .X = XNazivKineski, .Y = YNazivKineski, .FontSize = FontNazivKineski, .Poravnanje = HorizontalAlignment.Left},
                                    .BarCode = New Polje With {.Tekst = art.BarCod, .X = XBarCod, .Y = YBarCod, .FontSize = 10, .Sirina = BCSirina, .Visina = BCVisina, .Poravnanje = HorizontalAlignment.Left},
                                    .BCTekst = New Polje With {.Tekst = art.BarCod, .X = XBCTTekst, .Y = YBCTekst, .FontSize = FontBCTekst, .Poravnanje = HorizontalAlignment.Left},
                                    .Lokacija = New Polje With {.Tekst = art.Opis, .X = XLokacija, .Y = YLokacija, .FontSize = FontLokacija, .Poravnanje = HorizontalAlignment.Right},
                                    .Valuta = New Polje With {.Tekst = ValutaZaNalepnicu, .X = XValuta, .Y = YValuta, .FontSize = FontValuta, .Poravnanje = HorizontalAlignment.Right},
                                    .Cena = New Polje With {.Tekst = art.Cena.ToString("F2", CultureInfo.InvariantCulture), .X = XCena, .Y = YCena, .FontSize = FontCena, .Poravnanje = HorizontalAlignment.Right},
                                    .Datum = New Polje With {.Tekst = Now.ToString("dd-MM-yy"), .X = XDatum, .Y = YDatum, .FontSize = FontDatum, .Poravnanje = HorizontalAlignment.Right}
                                }
                            Else
                                _sticker = New NalepnicaPrint With {
                                    .Naziv = New Polje With {.Tekst = art.NazivSrpski, .X = XNaziv, .Y = YNaziv, .FontSize = FontNaziv, .Poravnanje = HorizontalAlignment.Left},
                                    .NazivKineski = New Polje With {.Tekst = art.NazivKineski, .X = XNazivKineski, .Y = YNazivKineski, .FontSize = FontNazivKineski, .Poravnanje = HorizontalAlignment.Left},
                                    .BarCode = New Polje With {.Tekst = art.BarCod, .X = XBarCod, .Y = YBarCod, .FontSize = 10, .Sirina = BCSirina, .Visina = BCVisina, .Poravnanje = HorizontalAlignment.Left},
                                    .BCTekst = New Polje With {.Tekst = art.BarCod, .X = XBCTTekst, .Y = YBCTekst, .FontSize = FontBCTekst, .Poravnanje = HorizontalAlignment.Left},
                                    .Lokacija = New Polje With {.Tekst = art.Opis, .X = XLokacija, .Y = YLokacija, .FontSize = FontLokacija, .Poravnanje = HorizontalAlignment.Right},
                                    .Valuta = New Polje With {.Tekst = ValutaZaNalepnicu, .X = XValuta, .Y = YValuta, .FontSize = FontValuta, .Poravnanje = HorizontalAlignment.Right},
                                    .Cena = New Polje With {.Tekst = art.Cena.ToString("F2", CultureInfo.InvariantCulture), .X = XCena, .Y = YCena, .FontSize = FontCena, .Poravnanje = HorizontalAlignment.Right}
                                }
                            End If

                            stikeri.Add(_sticker, komada)
                        Case "B"
                            gap = HorizontalGap_B
                            sirina = SirinaNalepnice_mm_B
                            visina = VisinaNalepnice_mm_B
                            dg = DeltaGap_B
                            _sticker = New NalepnicaPrint With {
                                    .Naziv = New Polje With {.Tekst = art.NazivSrpski, .X = XNaziv_B, .Y = YNaziv_B, .FontSize = FontNaziv_B, .Poravnanje = HorizontalAlignment.Left},
                                    .NazivKineski = New Polje With {.Tekst = art.NazivKineski, .X = XNazivKineski_B, .Y = YNazivKineski_B, .FontSize = FontNazivKineski_B, .Poravnanje = HorizontalAlignment.Left},
                                    .BarCode = New Polje With {.Tekst = art.BarCod, .X = XBarCod_B, .Y = YBarCod_B, .FontSize = 10, .Sirina = BCSirina_B, .Visina = BCVisina_B, .Poravnanje = HorizontalAlignment.Left},
                                    .BCTekst = New Polje With {.Tekst = art.BarCod, .X = XBCTTekst_B, .Y = YBCTekst_B, .FontSize = FontBCTekst_B, .Poravnanje = HorizontalAlignment.Left},
                                    .Lokacija = New Polje With {.Tekst = art.Opis, .X = XLokacija_B, .Y = YLokacija_B, .FontSize = FontLokacija_B, .Poravnanje = HorizontalAlignment.Left},
                                    .Valuta = New Polje With {.Tekst = "CENA", .X = XValuta_B, .Y = YValuta_B, .FontSize = FontValuta_B, .Poravnanje = HorizontalAlignment.Left},
                                    .Cena = New Polje With {.Tekst = art.Cena.ToString("F2", CultureInfo.InvariantCulture), .X = XCena_B, .Y = YCena_B, .FontSize = FontCena_B, .Poravnanje = HorizontalAlignment.Left},
                                    .Datum = New Polje With {.Tekst = Now.ToString("dd-MM-yy"), .X = XDatum_B, .Y = YDatum_B, .FontSize = FontDatum_B, .Poravnanje = HorizontalAlignment.Right},
                                    .Sifra = New Polje With {.Tekst = art.Sifra, .X = XSifra_B, .Y = YSifra_B, .FontSize = FontSifra_B, .Poravnanje = HorizontalAlignment.Left}
                    }
                            stikeri.Add(_sticker, komada)
                    End Select

                End If
            Next

            _printer = New NalepnicaPrinter(sirina, visina, gap, 3, dg) ' 32x20mm, gap 2mm, 3 po redu
            _printer.PrintLabels(stikeri, KojaNalepnica)

        Else
            MessageBox.Show(Recnik.DajRec("Izaberite artikal za BarCod.", Kineski))
        End If

    End Sub

    ' Stampa QR koda koji sadrzi samo sifru artikla, za izabrane artikle (broj komada iz polja Komada).
    ' Nalepnica iste velicine i na istom stampacu kao obicne nalepnice (KojaNalepnica), 3 u redu.
    Public Sub cmdPrintQR_Click(sender As Object, e As RoutedEventArgs)
        Dim komada As Integer
        If Not Integer.TryParse(TxtBrojKomada.Text.Trim(), komada) OrElse komada < 1 Then
            MessageBox.Show(Recnik.DajRec("Broj komada za štampu mora biti ceo broj veći od nule.", Kineski),
                            Recnik.DajRec("Greška", Kineski), MessageBoxButton.OK, MessageBoxImage.Warning)
            TxtBrojKomada.Focus()
            Return
        End If

        If dGrid1.SelectedItem Is Nothing Then
            MessageBox.Show(Recnik.DajRec("Izaberite artikal za QR kod.", Kineski))
            Return
        End If

        Dim sirina As Double, visina As Double, gap As Double, dg As Double
        Select Case KojaNalepnica
            Case "B"
                sirina = SirinaNalepnice_mm_B : visina = VisinaNalepnice_mm_B : gap = HorizontalGap_B : dg = DeltaGap_B
            Case "C"
                sirina = SirinaNalepnice_mm_C : visina = VisinaNalepnice_mm_C : gap = HorizontalGap_C : dg = DeltaGap_C
            Case Else
                sirina = SirinaNalepnice_mm : visina = VisinaNalepnice_mm : gap = HorizontalGap : dg = DeltaGap
        End Select

        Dim stikeri As New Dictionary(Of NalepnicaPrint, Integer)
        For Each item In dGrid1.SelectedItems
            Dim art As Artikal = TryCast(item, Artikal)
            If art IsNot Nothing Then
                stikeri.Add(New NalepnicaPrint With {.Sifra = New Polje With {.Tekst = art.Sifra.ToString()}}, komada)
            End If
        Next
        If stikeri.Count = 0 Then Return

        _printer = New NalepnicaPrinter(sirina, visina, gap, 3, dg)
        _printer.PrintLabels(stikeri, "QR")
    End Sub

    Public Sub cmdStampaUlaz_Click(sender As Object, e As RoutedEventArgs)
        Dim Nalepnice As List(Of Nalepnica) = New List(Of Nalepnica)
        Dim suf As StampaUlazFront = New StampaUlazFront()
        suf.modulGrid = modulGrid
        suf.sPanel = sPanel
        suf.mainPanel = mainPanel
        suf.Stavke = Nalepnice
        suf.Artikli = Artikli
        suf.SetInterface()
    End Sub

    ' Poreska stopa razlicita od osnovne (OsnovnaPoreskaStopa) moze da se unese samo uz PIN (OsnovnaPoreskaStopaPIN).
    ' staraStopa: stopa artikla pre izmene - ako se ne menja, PIN se ne trazi (Nothing za novi artikal).
    Private Function DozvoljenaPoreskaStopa(novaStopa As Integer, staraStopa As Integer?) As Boolean
        If novaStopa = OsnovnaPoreskaStopa Then Return True
        If staraStopa.HasValue AndAlso novaStopa = staraStopa.Value Then Return True
        Return winLozinka.Proveri(Application.Current.MainWindow,
                                  Recnik.DajRec("Poreska stopa", Kineski),
                                  Recnik.DajRec("Unesite PIN za poresku stopu različitu od osnovne", Kineski),
                                  OsnovnaPoreskaStopaPIN.ToString())
    End Function

    Public Async Sub cmdBrisanje_Click(sender As Object, e As RoutedEventArgs)
        If dGrid1.SelectedItem IsNot Nothing Then
            Dim art As Artikal = CType(dGrid1.SelectedItem, Artikal)
            Select Case MessageBox.Show(Recnik.DajRec("Da li ste sigurni da želite da obrišete artikal: ", Kineski) & art.NazivSrpski & "?", Recnik.DajRec("Brisanje artikla", Kineski),
                  MessageBoxButton.YesNo, MessageBoxImage.Question)
                Case MessageBoxResult.Yes
                    Dim r As Response = Await BrisiArtikal(art)
                    If r.Status <> "OK" Then
                        MsgBox(Recnik.DajRec("Greška prilikom brisanja artikla: ", Kineski) & Recnik.DajRec(r.Message, Kineski), MsgBoxStyle.Critical)
                        Return
                    End If
                    Artikli = Await DajArtikle(Prodavnica, True)
                    Artikli = Artikli.OrderByDescending(Function(x) x.Sifra).ToList()
                    dGrid1.ItemsSource = Artikli
                    cmdCancel_Click(Nothing, Nothing)
            End Select
        Else
            MessageBox.Show(Recnik.DajRec("Selektujte artikal za brisanje.", Kineski))
        End If
    End Sub

    Public Function DajDBFArtikle(conString As String) As List(Of Artikal)
        Dim resp As List(Of Artikal) = New List(Of Artikal)
        Dim negativ As Integer = -1
        Try
            Dim command As OdbcCommand = New OdbcCommand("SELECT * FROM Lager ")

            Using connection As OdbcConnection = New OdbcConnection(conString)
                command.Connection = connection
                connection.Open()
                Using reader As OdbcDataReader = command.ExecuteReader()
                    If reader.HasRows Then
                        While reader.Read()
                            Dim art As New Artikal
                            art.Prodavnica = PrijavljenaProdavnica
                            If IsNumeric(reader("sifra_art").ToString.Trim) Then
                                art.Sifra = Convert.ToInt32(reader("sifra_art").ToString.Trim)
                            Else
                                art.Sifra = negativ
                                negativ -= 1
                            End If

                            art.BarCod = reader("barkod").ToString().Trim
                            art.Cena = Convert.ToDouble(reader("cena"))
                            art.KataloskiBroj = reader("kataloski").ToString().Trim
                            art.NazivKineski = reader("naziv1").ToString().Trim
                            art.NazivSrpski = reader("naziv_art").ToString().Trim
                            art.JedinicaMere = reader("jm").ToString().Trim
                            art.Zaliha = Convert.ToDouble(reader("stanje"))
                            ' DBF tarifa -> poreska stopa (import namerno bez PIN provere)
                            Select Case reader("tarifa").ToString.Trim.ToUpper
                                Case "0", "A"
                                    art.TipPoreskeStope = 0
                                Case "D"
                                    art.TipPoreskeStope = OsnovnaPoreskaStopa
                                Case "E"
                                    art.TipPoreskeStope = 3
                            End Select
                            resp.Add(art)
                        End While
                    Else
                        Console.WriteLine("No rows found.")
                    End If
                    reader.Close()
                End Using
            End Using
        Catch ex As Exception
            Console.WriteLine(ex.Message)
        End Try

        Return resp
    End Function

    Public Function GetWindowsScaling() As Integer
        Return 100 * Forms.Screen.PrimaryScreen.Bounds.Width / SystemParameters.PrimaryScreenWidth
    End Function

    Sub PrintStari()
        Dim xGap As Integer = 0
        Dim yGap As Integer = 0
        Dim rowCntr As Integer = 1

        If dGrid1.SelectedItem IsNot Nothing Then
            For Each item As Artikal In dGrid1.SelectedItems
                If item IsNot Nothing Then
                    Dim art As Artikal = CType(item, Artikal)
                    For n = 1 To CInt(TxtBrojKomada.Text)

                        'BarCodStampac.PrintQRCodeAndText(art.NazivSrpski, art.BarCod, "Arial", 10, xGap + 0, yGap + 17, xGap + 3, yGap + 0, 90, 110, 30, False, False)
                        'If art.BarCod <> "" Then BarCodStampac.PrintText(art.BarCod, "Arial", 8, xGap + 30, yGap + 46, 120, False)
                        'BarCodStampac.PrintText(art.Opis, "Arial", 8, xGap + 87, yGap + 0, 43, System.Drawing.StringAlignment.Far, False, False)
                        'BarCodStampac.PrintText("RSD", "Arial", 6, xGap + 103, yGap + 45, 120, False)
                        'Dim sirina As Integer = BarCodStampac.PrintText(art.Cena.ToString("F2", CultureInfo.InvariantCulture), "Arial", 12,
                        '                                                             xGap + 50, yGap + 55, 80, System.Drawing.StringAlignment.Far, False, False)
                        'Dim kSirina As Integer = 130 - sirina
                        'BarCodStampac.PrintText(art.NazivKineski, "Arial", 10, xGap + 2, yGap + 59, kSirina, False, False)

                        'xGap += 137
                        'rowCntr += 1

                        'If rowCntr > 3 Then
                        '    BarCodStampac.PrintNow()
                        '    xGap = 0
                        '    rowCntr = 1
                        'End If
                        BarCodStampac.PrintQRCodeAndText(art.NazivSrpski, art.BarCod, "Arial", FontNaziv, xGap + XBarCod, yGap + YBarCod, xGap + XNaziv, yGap + YNaziv, 90, 110, 30, False, False)
                        BarCodStampac.PrintText(art.BarCod, "Arial", FontBCTekst, xGap + XBCTTekst, yGap + YBCTekst, 120, False)
                        BarCodStampac.PrintText(art.Opis, "Arial", FontLokacija, xGap + XLokacija, yGap + YLokacija, 43, System.Drawing.StringAlignment.Far, False, False)
                        BarCodStampac.PrintText(ValutaZaNalepnicu, "Arial", FontValuta, xGap + XValuta, yGap + YValuta, 120, False)
                        Dim sirina As Integer = BarCodStampac.PrintText(art.Cena.ToString("F2", CultureInfo.InvariantCulture), "Arial", FontCena,
                                                                                             xGap + XCena, yGap + YCena, 80, System.Drawing.StringAlignment.Far, False, False)
                        Dim kSirina As Integer = 130 - sirina
                        BarCodStampac.PrintText(art.NazivKineski, "Arial", FontNazivKineski, xGap + XNazivKineski, yGap + YNazivKineski, kSirina, False, False)

                        xGap += HorizontalGap
                        rowCntr += 1

                        If rowCntr > 3 Then
                            BarCodStampac.PrintNow()
                            xGap = 0
                            rowCntr = 1
                            'yGap += VerticalGap
                        End If
                    Next
                End If
            Next
            'BarCodStampac.PrintNow()
            If rowCntr <= 3 Then
                BarCodStampac.PrintNow()
            End If
        Else
            MessageBox.Show(Recnik.DajRec("Izaberite artikal za BarCod.", Kineski))
        End If
    End Sub
End Class

