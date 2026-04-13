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
        sPanel.Background = Brushes.White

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

        sPanel.Children.Clear()
        dGrid1.ItemsSource = Nothing
        dGrid1.Columns.Clear()
        dGrid1.AutoGenerateColumns = False
        ConfigureDataGridColumns()
        dGrid1.ItemsSource = Popisi



        ButtonPanel()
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

    Public Sub SetTextBoxes()
        sPanel.Children.Clear()

        lblPopis = New Label With {
            .Name = "lblPopis",
            .FontSize = 20,
            .FontWeight = FontWeights.Bold,
            .Foreground = Brushes.DarkGray,
            .Margin = New Thickness(50, 0, 0, 0),
            .Visibility = Visibility.Visible
        }
        sPanel.Children.Add(lblPopis)

        TxtVrednost = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(450, 10, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Right,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 80,
            .Name = "TxtVrednost",
            .TabIndex = 1,
            .HorizontalContentAlignment = HorizontalAlignment.Right
        }

        sPanel.Children.Add(TxtVrednost)

        lblVrednost = New Label With {
            .Name = "lblVrednost",
            .Content = "Vrednost popisa:",
            .FontSize = 16,
            .FontWeight = FontWeights.Bold,
            .Foreground = Brushes.DarkGray,
            .Margin = New Thickness(1250, 5, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Visibility = Visibility.Visible
        }
        sPanel.Children.Add(lblVrednost)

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

        Dim cmdKnjizi As Button = (New Taster()).DajTasterVeci("cmdKnjizi", Recnik.DajRec("Knjiženje", Kineski), Recnik.DajRec("Knjiženje popisa", Kineski), "pack://application:,,,/icons/ok.png", AddressOf cmdKnjizi_Click, 200)
        modulGrid.Children.Add(cmdKnjizi)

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
