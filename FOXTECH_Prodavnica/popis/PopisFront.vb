Public Class PopisFront
    Public Property Popisi As List(Of Popis)
    Public stavkePopisa As New List(Of ArtikalPopis)

    Public Property IzabraniPopis As Integer
    Public Property modulGrid As Grid
    Public Property mainPanel As Grid
    Public Property sPanel As Grid
    Public Property grdUlaz As Grid

    Private Action As String = ""

    Private txtName As New TextBox()
    Private lblPopis As New Label
    Private lblVrednost As New Label
    Private dGrid1 As DataGrid
    Private TxtVrednost As New TextBox()

    Public Sub New()
        Popisi = New List(Of Popis)()
    End Sub

    Public Sub SetInterface()
        mainPanel.Children.Clear()
        grdUlaz.Children.Clear()
        sPanel.Background = Taster.BojaTrake()

        dGrid1 = New DataGrid With {
            .Name = "dGrid1",
            .AutoGenerateColumns = False,
            .CanUserAddRows = False,
            .CanUserDeleteRows = False,
            .SelectionMode = DataGridSelectionMode.Single,
            .SelectionUnit = DataGridSelectionUnit.FullRow,
            .Margin = New Thickness(1, 1, 1, 1)
        }

        AddHandler dGrid1.SelectionChanged, Async Sub(s, e)
                                                    e.Handled = True
                                                If dGrid1.SelectedItem IsNot Nothing Then
                                                    '    sPanel.Children.Clear()

                                                    If TekuciDokument = "Popis" Then
                                                        SetTextBoxes()

                                                        Dim selectedPopis As Popis = CType(dGrid1.SelectedItem, Popis)
                                                        IzabraniPopis = selectedPopis.Broj
                                                        Await DajStavke(selectedPopis.Broj)
                                                        IspisPopisa(selectedPopis.Broj, selectedPopis.Datum)
                                                    End If



                                                    TekuciDokument = "PopisStavke"
                                                    DokumentacioniPut.Add(TekuciDokument)
                                                End If
                                            End Sub

        mainPanel.Children.Add(dGrid1)

        dGrid1.Visibility = Visibility.Visible
        Grid.SetRowSpan(dGrid1, 3)

        dGrid1.ItemsSource = Nothing
        dGrid1.Columns.Clear()
        dGrid1.AutoGenerateColumns = False
        ConfigureDataGridColumns()
        dGrid1.ItemsSource = Popisi

        ButtonPanel()
        ' traka se vidi odmah (popis jos nije izabran)
        SetTextBoxes()
    End Sub

    Private Sub ConfigureDataGridColumns()
        Dim idColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Broj", Kineski),
            .Binding = New Binding("Broj"),
            .Width = New DataGridLength(50, DataGridLengthUnitType.Pixel)
        }
        dGrid1.Columns.Add(idColumn)

        Dim srpskiColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Datum", Kineski),
            .Binding = New Binding("Datum"),
            .Width = New DataGridLength(300, DataGridLengthUnitType.Pixel)
        }
        dGrid1.Columns.Add(srpskiColumn)

        Dim nameColumn As New DataGridCheckBoxColumn With {
            .Header = Recnik.DajRec("Knjiženje", Kineski),
            .Binding = New Binding("Knjizeno"),
            .Width = New DataGridLength(100, DataGridLengthUnitType.Pixel)
        }
        dGrid1.Columns.Add(nameColumn)

    End Sub

    ' Traka (izgled kao kod Artikala): levo izabrani popis, pa vrednost popisa,
    ' desno | Knjizenje (onemoguceno) | oznaka "U izradi"
    Public Sub SetTextBoxes()
        sPanel.Children.Clear()
        sPanel.Background = Taster.BojaTrake()

        ' naziv izabranog popisa (popunjava IspisPopisa), preko oba reda
        lblPopis = New Label With {
            .Name = "lblPopis",
            .Content = Recnik.DajRec("Izaberite popis u tabeli", Kineski),
            .FontSize = 18,
            .FontWeight = FontWeights.SemiBold,
            .Foreground = New SolidColorBrush(ColorConverter.ConvertFromString("#FF4F6D7A")),
            .Margin = New Thickness(5, 0, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Center,
            .Visibility = Visibility.Visible
        }
        Grid.SetRowSpan(lblPopis, 2)
        sPanel.Children.Add(lblPopis)

        lblVrednost = New Label With {
            .Name = "lblVrednost",
            .Content = Recnik.DajRec("Vrednost popisa", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Margin = New Thickness(420, 5, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Visibility = Visibility.Visible
        }
        sPanel.Children.Add(lblVrednost)

        TxtVrednost = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(425, 0, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 120,
            .Name = "TxtVrednost",
            .TabIndex = 1,
            .IsReadOnly = True,
            .HorizontalContentAlignment = HorizontalAlignment.Right
        }
        Grid.SetRow(TxtVrednost, 1)
        sPanel.Children.Add(TxtVrednost)

        ' Knjizenje (ranije u podmeniju) - vidi se, ali je onemoguceno dok je modul u izradi
        sPanel.Children.Add(Taster.DajLiniju(565))
        Dim cmdKnjizi As Button = (New Taster()).DajTasterManji("cmdKnjizi", "", Recnik.DajRec("Knjiženje popisa", Kineski), "pack://application:,,,/icons/ok.png", AddressOf cmdKnjizi_Click, 22, 577)
        Grid.SetRowSpan(cmdKnjizi, 2)
        Taster.Onemoguci(cmdKnjizi)
        sPanel.Children.Add(cmdKnjizi)

        sPanel.Children.Add(Taster.DajLiniju(621))
        sPanel.Children.Add(Taster.DajOznakuUIzradi(635))
    End Sub

    Public Sub IspisPopisa(broj As Integer, datum As Date)
        lblPopis.Content = Recnik.DajRec("Popis broj ", Kineski) & broj.ToString() & " " & Recnik.DajRec("od", Kineski) & " " & datum.ToString("dd.MM.yyyy.")
    End Sub

    Public Sub ButtonPanel()
        modulGrid.Children.Clear()


        Dim lblImports As New Label With {
            .Content = Recnik.DajRec("Popis", Kineski),
            .FontSize = 20,
            .Foreground = Brushes.White,
            .Margin = New Thickness(15, 140, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top
        }
        modulGrid.Children.Add(lblImports)
        ' Knjizenje je u traci (SetTextBoxes), onemoguceno dok je modul u izradi
    End Sub

    Public Async Sub cmdKnjizi_Click(sender As Object, e As RoutedEventArgs)
        Action = "Knjizi"

        Dim r As Response = Await KnjiziPopis(IzabraniPopis)
        MsgBox(Recnik.DajRec(r.Message, Kineski))
    End Sub

    Public Async Function DajStavke(brojPopisa As Integer) As Task

        stavkePopisa = Await DajStavkePopisa(brojPopisa)

        ' Refresh the main grid after closing the popis stavke window
        dGrid1.ItemsSource = Nothing
        dGrid1.ItemsSource = stavkePopisa

        TxtVrednost.Text = stavkePopisa.Sum(Function(x) x.Cena * x.KolicinaPopis).ToString("###,###,##0.00")

        SrediGridZaStavke()
    End Function

    Private Sub SrediGridZaStavke()
        dGrid1.Columns.Clear()
        Dim idColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Šifra", Kineski),
            .Binding = New Binding("SifraArtikla"),
            .Width = New DataGridLength(50, DataGridLengthUnitType.Pixel)
        }
        dGrid1.Columns.Add(idColumn)

        Dim srpskiColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Naziv", Kineski),
            .Binding = New Binding("Naziv"),
            .Width = New DataGridLength(300, DataGridLengthUnitType.Pixel)
        }
        dGrid1.Columns.Add(srpskiColumn)

        Dim nameColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Naziv kineski", Kineski),
            .Binding = New Binding("NazivKineski"),
            .Width = New DataGridLength(300, DataGridLengthUnitType.Pixel)
        }
        dGrid1.Columns.Add(nameColumn)

        Dim rightAlignStyle As New Style(GetType(TextBlock))
        rightAlignStyle.Setters.Add(New Setter(TextBlock.TextAlignmentProperty, TextAlignment.Right))

        Dim kolColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Količina", Kineski),
            .Binding = New Binding("KolicinaPopis"),
            .Width = New DataGridLength(100, DataGridLengthUnitType.Pixel),
            .ElementStyle = rightAlignStyle
        }
        dGrid1.Columns.Add(kolColumn)

        Dim datColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Datum", Kineski),
            .Binding = New Binding("Datum") With {
                .StringFormat = "dd.MM.yyyy"
            },
            .Width = New DataGridLength(100, DataGridLengthUnitType.Pixel)
        }
        dGrid1.Columns.Add(datColumn)

        Dim vreColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Vreme", Kineski),
            .Binding = New Binding("Vreme") With {
                .StringFormat = "HH:mm:ss"
            },
            .Width = New DataGridLength(100, DataGridLengthUnitType.Pixel)
        }
        dGrid1.Columns.Add(vreColumn)


        Dim iduColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("ID uredjaja", Kineski),
            .Binding = New Binding("IDUredjaja"),
            .Width = New DataGridLength(100, DataGridLengthUnitType.Pixel),
            .ElementStyle = rightAlignStyle
        }
        dGrid1.Columns.Add(iduColumn)

        Dim knjColumn As New DataGridCheckBoxColumn With {
            .Header = Recnik.DajRec("Knjiženje", Kineski),
            .Binding = New Binding("Knjizeno"),
            .Width = New DataGridLength(100, DataGridLengthUnitType.Pixel)
        }
        dGrid1.Columns.Add(knjColumn)

        Dim cenaColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Cena", Kineski),
            .Binding = New Binding("Cena") With {
                .StringFormat = "###,###,##0.00"
            },
            .Width = New DataGridLength(100, DataGridLengthUnitType.Pixel),
            .ElementStyle = rightAlignStyle
        }
        dGrid1.Columns.Add(cenaColumn)

    End Sub

    Public Sub DodajNovuStavkuPopisa(stavka As ArtikalPopis)
        Dim ap As New ArtikalPopis With {
                        .SifraArtikla = stavka.SifraArtikla,
                        .Naziv = stavka.Naziv,
                        .KolicinaPopis = stavka.KolicinaPopis,
                        .Knjizeno = stavka.Knjizeno,
                        .NazivKineski = stavka.NazivKineski,
                        .Datum = Convert.ToDateTime(stavka.Datum.ToString("yyyy-MM-dd")),
                        .Vreme = Convert.ToDateTime(stavka.Vreme.ToString("HH:mm:ss")),
                        .Cena = Convert.ToDouble(stavka.Cena)
                    }

        stavkePopisa.Add(ap)
        stavkePopisa = stavkePopisa.OrderByDescending(Function(s) s.Vreme).ToList()

        dGrid1.ItemsSource = Nothing
        dGrid1.ItemsSource = stavkePopisa
        dGrid1.UpdateLayout()

        Dim row As DataGridRow = CType(dGrid1.ItemContainerGenerator.ContainerFromItem(ap), DataGridRow)

        If row IsNot Nothing Then
            row.Background = Brushes.LightGreen
        End If

        TxtVrednost.Text = stavkePopisa.Sum(Function(x) x.Cena * x.KolicinaPopis).ToString("###,###,##0.00")
    End Sub

    Public Sub AzurirajStavkuPopisa(stavka As ArtikalPopis)
        Dim existingStavka = stavkePopisa.FirstOrDefault(Function(s) s.SifraArtikla = stavka.SifraArtikla)

        If existingStavka IsNot Nothing Then
            existingStavka.KolicinaPopis = stavka.KolicinaPopis
            existingStavka.Naziv = stavka.Naziv
            existingStavka.NazivKineski = stavka.NazivKineski
            existingStavka.Knjizeno = stavka.Knjizeno
            existingStavka.Datum = Convert.ToDateTime(stavka.Datum.ToString("yyyy-MM-dd"))
            existingStavka.Vreme = Convert.ToDateTime(stavka.Vreme.ToString("HH:mm:ss"))
        End If

        stavkePopisa = stavkePopisa.OrderByDescending(Function(s) s.Vreme).ToList()

        dGrid1.ItemsSource = Nothing
        dGrid1.ItemsSource = stavkePopisa
        dGrid1.UpdateLayout()

        Dim row As DataGridRow = CType(dGrid1.ItemContainerGenerator.ContainerFromItem(existingStavka), DataGridRow)

        If row IsNot Nothing Then
            row.Background = Brushes.LightBlue
        End If

        TxtVrednost.Text = stavkePopisa.Sum(Function(x) x.Cena * x.KolicinaPopis).ToString("###,###,##0.00")
    End Sub

    Public Sub OsveziPopisnuListu()
        dGrid1.ItemsSource = Nothing
        dGrid1.ItemsSource = Popisi
    End Sub

End Class
