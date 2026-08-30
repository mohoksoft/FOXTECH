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
        sPanel.Background = Brushes.White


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

                                                             Dim columnName As String = CType(e.Column.Header, String)
                                                             Select Case e.Column.DisplayIndex
                                                                 Case 5
                                                                     columnName = "Cena"
                                                                 Case 6
                                                                     columnName = "KolicinaZaStampu"
                                                                 Case 7
                                                                     columnName = "KolicinaUlaz"
                                                             End Select

                                                             Try
                                                                 CallByName(item, columnName, CallType.Let, noviTekst)
                                                                 Dim r = Await UpdateNalepnica(item, True)
                                                             Catch ex As Exception
                                                                 MsgBox("Polje " & columnName & " se ne moze korigovati", MsgBoxStyle.Critical)
                                                             End Try

                                                         End If
                                                     Else
                                                         sPanel.Children.Clear()
                                                     End If
                                                 End If
                                             End Sub
        mainPanel.Children.Add(GrdStavke)

        GrdStavke.Visibility = Visibility.Visible
        Grid.SetRowSpan(GrdStavke, 3)
        Dim gf As Integer
        If GetWindowsScaling() = 125 Then
            gf = 500
        Else
            gf = 870
        End If
        GrdFind = New DataGrid With {
            .Name = "GrdFind",
            .AutoGenerateColumns = False,
            .CanUserAddRows = False,
            .CanUserDeleteRows = False,
            .SelectionMode = DataGridSelectionMode.Extended,
            .SelectionUnit = DataGridSelectionUnit.FullRow,
            .Margin = New Thickness(50, 10, gf, 10),
            .Background = Brushes.AliceBlue,
            .Visibility = Visibility.Hidden
        }
        AddHandler GrdFind.SelectionChanged, Sub(s, e)
                                                 If GrdFind.SelectedItem IsNot Nothing Then
                                                     If GrdFind.SelectedItems.Count = 1 Then
                                                         'sPanel.Children.Clear()
                                                         'SetTextBoxes()
                                                         'Action = "Edit"
                                                         Dim selectedCategory As Artikal = CType(GrdFind.SelectedItem, Artikal)
                                                         TxtSifra.Text = selectedCategory.Sifra.ToString()
                                                         TxtNazivKineski.Text = selectedCategory.NazivKineski
                                                         TxtNazivSrpski.Text = selectedCategory.NazivSrpski
                                                         TxtCena.Text = selectedCategory.Cena.ToString("F2", CultureInfo.InvariantCulture)
                                                         TxtCena.Focus()
                                                         GrdFind.Visibility = Visibility.Collapsed
                                                     Else
                                                         sPanel.Children.Clear()
                                                     End If

                                                 End If

                                             End Sub
        mainPanel.Children.Add(GrdFind)

        GrdStavke.Visibility = Visibility.Visible
        Grid.SetRowSpan(GrdFind, 3)

        'SetTextBoxes()
        buttonPanel()
        ConfigureDataGridColumns()
        ConfigureGrdFindColumns()

        CmbProdavnica.ItemsSource = Await DajSifarnikProdavnica(True)

        CmbProdavnica.DisplayMemberPath = "Naziv"
        CmbProdavnica.SelectedValuePath = "Sifra"
        CmbProdavnica.SelectedIndex = PrijavljenaProdavnica - 1

        Brojevi = Await DajBrojeveNalepnica(PrijavljenaProdavnica, UserName)

        TekuciIndeks = 0
        If Brojevi.Count > 0 And UnosIzUlaza = False Then
            Stavke = Await DajNalepniceZaBroj(PrijavljenaProdavnica, Brojevi(TekuciIndeks), UserName)
            GrdStavke.ItemsSource = Stavke
        Else
            cmdNew_Click(Nothing, Nothing)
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

        Dim vremeColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Vreme", Kineski),
            .Binding = New Binding("Vreme") With {
                .StringFormat = "HH:mm"
            },
            .Width = New DataGridLength(70, DataGridLengthUnitType.Pixel)
        }
        GrdStavke.Columns.Add(vremeColumn)

        Dim shopColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Prodavnica", Kineski),
            .Binding = New Binding("Prodavnica"),
            .Width = New DataGridLength(80, DataGridLengthUnitType.Pixel),
            .ElementStyle = rightAlignStyle,
            .Visibility = Visibility.Collapsed
        }
        GrdStavke.Columns.Add(shopColumn)

    End Sub

    Sub SetTextBoxes()
        sPanel.Children.Clear()

        ' Broj
        grdSrednji.Children.Add(New Label With {
            .Content = Recnik.DajRec("Broj", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(3, 8, 0, 0),
            .Margin = New Thickness(50, 0, 0, 0)
        })
        TxtBroj = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(50, 30, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 60,
            .Name = "TxtBroj",
            .TabIndex = 1
        }
        AddHandler TxtBroj.KeyDown, Sub(s, e)
                                        If e.Key = Key.Enter Then
                                            TxtDatum.Focus()
                                            TxtDatum.SelectAll()
                                        End If
                                    End Sub
        'Grid.SetRow(TxtBroj, 1)
        grdSrednji.Children.Add(TxtBroj)

        ' Datum
        grdSrednji.Children.Add(New Label With {
            .Content = Recnik.DajRec("Datum", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(3, 8, 0, 0),
            .Margin = New Thickness(130, 0, 0, 0)
        })
        TxtDatum = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(130, 30, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 90,
            .Name = "TxtDatum",
            .TabIndex = 1
        }

        grdSrednji.Children.Add(TxtDatum)

        'vreme
        grdSrednji.Children.Add(New Label With {
            .Content = Recnik.DajRec("Vreme", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(3, 8, 0, 0),
            .Margin = New Thickness(250, 0, 0, 0)
        })
        TxtVreme = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(250, 30, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 60,
            .Name = "TxtVreme",
            .TabIndex = 1
        }

        grdSrednji.Children.Add(TxtVreme)

        ' Sifra
        sPanel.Children.Add(New Label With {
            .Content = Recnik.DajRec("Šifra", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(3, 8, 0, 0),
            .Margin = New Thickness(170, 0, 0, 0)
        })
        TxtSifra = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(170, 0, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 70,
            .Name = "TxtSifra",
            .TabIndex = 1
        }
        AddHandler TxtSifra.KeyDown, Async Sub(s, e)
                                         If e.Key = Key.Enter Then
                                             GrdFind.SelectedItems.Clear()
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
                                                         If MessageBox.Show(Recnik.DajRec("Artikal sa ovom šifrom ne postoji. Da li želite da ga unesete?", Kineski), "Greška", MessageBoxButton.YesNo, MessageBoxImage.Question) = MessageBoxResult.Yes Then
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
                                             If Action = "New" Then
                                                 If TxtSifra.Text = "" Then
                                                     GrdFind.Visibility = Visibility.Hidden
                                                 End If
                                             End If
                                         End Sub
        Grid.SetRow(TxtSifra, 1)
        sPanel.Children.Add(TxtSifra)

        ' Naziv srpski
        sPanel.Children.Add(New Label With {
            .Content = Recnik.DajRec("Naziv srpski", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(3, 8, 0, 0),
            .Margin = New Thickness(250, 0, 0, 0)
        })
        TxtNazivSrpski = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(250, 0, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 190,
            .Name = "TxtNazivSrpski",
            .TabIndex = 1
        }
        AddHandler TxtNazivSrpski.KeyDown, Sub(s, e)
                                               If e.Key = Key.Enter Then
                                                   GrdFind.SelectedItems.Clear()
                                                   If Action = "New" Then
                                                       Dim ta As List(Of Artikal) = Artikli.Where(Function(x) x.NazivSrpski.ToLower.Contains(TxtNazivSrpski.Text.ToLower)).ToList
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
                                                   If Action = "New" Then
                                                       If TxtNazivSrpski.Text = "" Then
                                                           GrdFind.Visibility = Visibility.Hidden
                                                       End If
                                                   End If
                                               End Sub
        Grid.SetRow(TxtNazivSrpski, 1)
        sPanel.Children.Add(TxtNazivSrpski)

        ' Naziv kineski
        sPanel.Children.Add(New Label With {
            .Content = Recnik.DajRec("Naziv kineski", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(3, 8, 0, 0),
            .Margin = New Thickness(450, 0, 0, 0)
        })
        TxtNazivKineski = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(450, 0, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 190,
            .Name = "TxtNazivKineski",
            .TabIndex = 1
        }
        AddHandler TxtNazivKineski.KeyDown, Sub(s, e)
                                                If e.Key = Key.Enter Then
                                                    If Action = "New" Then
                                                        Dim ta = Artikli.Where(Function(x) x.NazivKineski.Contains(TxtNazivKineski.Text)).ToList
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
                                                    If Action = "New" Then
                                                        If TxtNazivKineski.Text = "" Then
                                                            GrdFind.Visibility = Visibility.Hidden
                                                        End If
                                                    End If
                                                End Sub
        Grid.SetRow(TxtNazivKineski, 1)
        sPanel.Children.Add(TxtNazivKineski)

        ' Cena
        sPanel.Children.Add(New Label With {
            .Content = Recnik.DajRec("Cena", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(3, 8, 0, 0),
            .Margin = New Thickness(650, 0, 0, 0)
        })
        TxtCena = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(650, 0, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 70,
            .Name = "TxtCena",
            .TabIndex = 1
        }
        AddHandler TxtCena.KeyDown, Sub(s, e)
                                        If e.Key = Key.Enter Then
                                            TxtKolicinaZaStampu.Focus()
                                            TxtKolicinaZaStampu.SelectAll()
                                        End If
                                    End Sub
        Grid.SetRow(TxtCena, 1)
        sPanel.Children.Add(TxtCena)

        ' Kolicina za stampu
        sPanel.Children.Add(New Label With {
            .Content = Recnik.DajRec("Kol print", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(3, 8, 0, 0),
            .Margin = New Thickness(730, 0, 0, 0)
        })
        TxtKolicinaZaStampu = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(730, 0, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 60,
            .Name = "TxtKolicinaZaStampu",
            .TabIndex = 1
        }
        AddHandler TxtKolicinaZaStampu.KeyDown, Sub(s, e)
                                                    If e.Key = Key.Enter Then
                                                        If TxtKolicinaZaStampu.Text = "" Then
                                                            TxtKolicinaZaStampu.Text = "0"
                                                        End If
                                                        TxtKolicinaUlaz.Focus()
                                                        TxtKolicinaUlaz.SelectAll()
                                                    End If
                                                End Sub
        Grid.SetRow(TxtKolicinaZaStampu, 1)
        sPanel.Children.Add(TxtKolicinaZaStampu)

        ' Kolicina ulaz
        sPanel.Children.Add(New Label With {
            .Content = Recnik.DajRec("Kol ulaz", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(3, 8, 0, 0),
            .Margin = New Thickness(800, 0, 0, 0)
        })
        TxtKolicinaUlaz = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(800, 0, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 60,
            .Name = "TxtKolicinaUlaz",
            .TabIndex = 1
        }
        AddHandler TxtKolicinaUlaz.KeyDown, Sub(s, e)
                                                If e.Key = Key.Enter Then
                                                    If TxtKolicinaUlaz.Text = "" Then
                                                        TxtKolicinaUlaz.Text = "0"
                                                    End If
                                                    TxtLokacija.Focus()
                                                    TxtLokacija.SelectAll()
                                                End If
                                            End Sub
        Grid.SetRow(TxtKolicinaUlaz, 1)
        sPanel.Children.Add(TxtKolicinaUlaz)

        ' Lokacija
        sPanel.Children.Add(New Label With {
            .Content = Recnik.DajRec("Lokacija", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(3, 8, 0, 0),
            .Margin = New Thickness(870, 0, 0, 0)
        })
        TxtLokacija = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(870, 0, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 60,
            .Name = "TxtLokacija",
            .TabIndex = 1
        }
        AddHandler TxtLokacija.KeyDown, Sub(s, e)
                                            If e.Key = Key.Enter Then
                                                'Dim sifra = TxtSifra.Text
                                                'Dim ln As List(Of Nalepnica) = Await DajNalepniceZaSifruArtikla(PrijavljenaProdavnica, sifra)
                                                'If ln.Count > 0 Then
                                                '    MessageBox.Show(Recnik.DajRec("Već postoji nalepnica za ovaj artikal. Kreirajte nov artikal.", Kineski), "Greška",
                                                '                    MessageBoxButton.OK, MessageBoxImage.Error)
                                                '    ArtikliFront.cmdNew_Click(Nothing, Nothing)
                                                '    Exit Sub
                                                'End If
                                                SnimiNovuNalepnicu()
                                                BrisiPolja()
                                            End If
                                        End Sub
        Grid.SetRow(TxtLokacija, 1)
        sPanel.Children.Add(TxtLokacija)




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

        Dim cmdNew As Button = (New Taster()).DajTasterVeci("cmdNew", Recnik.DajRec("Novi", Kineski), Recnik.DajRec("Unos novog artikla", Kineski), "pack://application:,,,/icons/NEW.png", AddressOf cmdNew_Click, 200)
        modulGrid.Children.Add(cmdNew)

        Dim cmdEdit As Button = (New Taster()).DajTasterVeci("cmdEdit", Recnik.DajRec("Izmeni", Kineski), Recnik.DajRec("Izmena dokumenta", Kineski), "pack://application:,,,/icons/edit.png", AddressOf cmdEdit_Click, 255)
        modulGrid.Children.Add(cmdEdit)

        Dim cmdNapred As Button = (New Taster()).DajTasterVeci("cmdNapred", Recnik.DajRec("Napred", Kineski), Recnik.DajRec("Sledeći dokument", Kineski), "pack://application:,,,/icons/Napred.png", AddressOf cmdNapred_Click, 310)
        modulGrid.Children.Add(cmdNapred)

        Dim cmdNazad As Button = (New Taster()).DajTasterVeci("cmdNazad", Recnik.DajRec("Nazad", Kineski), Recnik.DajRec("Prethodni dokument", Kineski), "pack://application:,,,/icons/Nazad.png", AddressOf cmdNazad_Click, 365)
        modulGrid.Children.Add(cmdNazad)

        Dim cmdPrint As Button = (New Taster()).DajTasterVeci("cmdPrint", Recnik.DajRec("Štampaj", Kineski), Recnik.DajRec("Štampaj nalepnice svih stavki", Kineski), "pack://application:,,,/icons/STAMPA.png", AddressOf cmdPrint_Click, 420)
        modulGrid.Children.Add(cmdPrint)

        Dim cmdPrintQ As Button = (New Taster()).DajTasterVeci("cmdPrintQ", Recnik.DajRec("Štampaj Q", Kineski), Recnik.DajRec("Štampaj nalepnice svih stavki", Kineski), "pack://application:,,,/icons/STAMPA.png", AddressOf cmdPrintQ_Click, 475)
        modulGrid.Children.Add(cmdPrintQ)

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
                MessageBox.Show(Recnik.DajRec("Greška pri dobijanju broja nalepnice", Kineski), "Greška", MessageBoxButton.OK, MessageBoxImage.Error)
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
        Action = "Edit"
        'sPanel.Children.Clear()
        SetTextBoxes()

        TekuciDokument = "EditUlazStampa"
        DokumentacioniPut.Add(TekuciDokument)
        TxtBroj.Text = Brojevi(TekuciIndeks)

        If UnosIzUlaza = False Then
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
        If TekuciIndeks > 0 Then
            TekuciIndeks -= 1
        End If


        Stavke = Await DajNalepniceZaBroj(PrijavljenaProdavnica, Brojevi(TekuciIndeks), UserName)
        GrdStavke.ItemsSource = Stavke
        grdSrednji.Children.Clear()
        sPanel.Children.Clear()
    End Sub

    Async Sub cmdNazad_Click(sender As Object, e As RoutedEventArgs)
        If TekuciIndeks < Brojevi.Count - 1 Then
            TekuciIndeks += 1
        End If

        Stavke = Await DajNalepniceZaBroj(PrijavljenaProdavnica, Brojevi(TekuciIndeks), UserName)
        GrdStavke.ItemsSource = Stavke
        grdSrednji.Children.Clear()
        sPanel.Children.Clear()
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
                        MessageBox.Show(Recnik.DajRec("Artikal sa ovom šifrom ne postoji", Kineski), "Greška", MessageBoxButton.OK, MessageBoxImage.Error)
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
                        MessageBox.Show(Recnik.DajRec("Artikal sa ovom šifrom ne postoji", Kineski), "Greška", MessageBoxButton.OK, MessageBoxImage.Error)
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
                        MessageBox.Show(Recnik.DajRec("Artikal sa ovom šifrom ne postoji", Kineski), "Greška", MessageBoxButton.OK, MessageBoxImage.Error)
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
                        MessageBox.Show(Recnik.DajRec("Artikal sa ovom šifrom ne postoji", Kineski), "Greška", MessageBoxButton.OK, MessageBoxImage.Error)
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
                        MessageBox.Show(Recnik.DajRec("Artikal sa ovom šifrom ne postoji", Kineski), "Greška", MessageBoxButton.OK, MessageBoxImage.Error)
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
                        MessageBox.Show(Recnik.DajRec("Artikal sa ovom šifrom ne postoji", Kineski), "Greška", MessageBoxButton.OK, MessageBoxImage.Error)
                    End If
                End If
            Next
        End If
    End Sub

    Async Sub SnimiNovuNalepnicu()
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
                Stavke.Add(newNalepnica)
                Dim r As Response = Await SnimiNalepnicu(newNalepnica, True)
                If StampaNalepnicaPriUnosu Then
                    Dim art As Artikal = Await DajArtikalPoSifri(PrijavljenaProdavnica, newNalepnica.Sifra, True)
                    If art IsNot Nothing Then
                        StampajNalepnicu(art, newNalepnica, newNalepnica.KolicinaZaStampu)
                    Else
                        MessageBox.Show(Recnik.DajRec("Artikal sa ovom šifrom ne postoji", Kineski), "Greška", MessageBoxButton.OK, MessageBoxImage.Error)
                    End If
                End If
            Catch ex As Exception
                MessageBox.Show(ex.Message, "Greška", MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        End If
        GrdStavke.ItemsSource = Nothing
        GrdStavke.ItemsSource = Stavke
    End Sub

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
                        MessageBox.Show(Recnik.DajRec("Artikal sa ovom šifrom ne postoji", Kineski), "Greška", MessageBoxButton.OK, MessageBoxImage.Error)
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
                        MessageBox.Show(Recnik.DajRec("Artikal sa ovom šifrom ne postoji", Kineski), "Greška", MessageBoxButton.OK, MessageBoxImage.Error)
                    End If
                End If
            Next
        End If
    End Sub

End Class
