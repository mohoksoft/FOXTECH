Imports System.Globalization

Public Class VauceriFront
    Public Property modulGrid As Grid
    Public Property sPanel As Grid
    Public Property grdSrednji As Grid
    Public Property mainPanel As Grid
    Public Property borderPreview As Border
    Public Property contentPreview As ContentControl
    Public Property Stavke As List(Of Promet)
    Public Property KarticePopust As New List(Of KarticaPopust)
    Public Property pProdavnica As Integer
    Public Property pKasa As Integer

    Public GrdStavke As New DataGrid()

    Public txtPrekoIznosa As New TextBox
    Public txtPoenNaIznos As New TextBox
    Public lblPrekoIznosa As New Label
    Public lblPoenNaIznos As New Label
    Public lblSerija As New Label
    Public txtSerija As New TextBox

    Private selectedCard As New KarticaPopust

    Public Sub SetInterface()
        mainPanel.Children.Clear()
        grdSrednji.Children.Clear()
        sPanel.Background = Brushes.White
        modulGrid.Children.Clear()

        Dim lblImports As New Label With {
            .Content = Recnik.DajRec("Vaučeri", Kineski),
            .FontSize = 20,
            .Foreground = Brushes.White,
            .Margin = New Thickness(15, 140, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top
        }
        modulGrid.Children.Add(lblImports)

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
                                                   If GrdStavke.SelectedItem IsNot Nothing Then
                                                       If GrdStavke.SelectedItems.Count = 1 Then
                                                           selectedCard = CType(GrdStavke.SelectedItem, KarticaPopust)
                                                       End If
                                                   Else
                                                       selectedCard = Nothing
                                                   End If
                                               End Sub
        mainPanel.Children.Add(GrdStavke)

        Dim cmdOK As Button = (New Taster()).DajTasterVeci("cmdOK", Recnik.DajRec("Serija", Kineski), Recnik.DajRec("Generisanje serije popust-kartica", Kineski), "pack://application:,,,/icons/OK.png", AddressOf cmdOK_Click, 200)
        modulGrid.Children.Add(cmdOK)

        Dim cmdDeAktiviraj As Button = (New Taster()).DajTasterVeci("cmdDeAktiviraj", Recnik.DajRec("Deaktiviraj", Kineski), Recnik.DajRec("Deaktiviranje selektovane kartice", Kineski), "pack://application:,,,/icons/OK.png", AddressOf cmdDeAktiviraj_Click, 255)
        modulGrid.Children.Add(cmdDeAktiviraj)

        Dim cmdAktiviraj As Button = (New Taster()).DajTasterVeci("cmdAktiviraj", Recnik.DajRec("Aktiviraj", Kineski), Recnik.DajRec("Aktiviranje selektovane kartice", Kineski), "pack://application:,,,/icons/OK.png", AddressOf cmdAktiviraj_Click, 310)
        modulGrid.Children.Add(cmdAktiviraj)


        lblPrekoIznosa = New Label With {
            .Content = Recnik.DajRec("Popust preko iznosa", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Margin = New Thickness(1000, 0, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top
        }
        sPanel.Children.Add(lblPrekoIznosa)

        txtPrekoIznosa = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 0, 0, 0),
            .Margin = New Thickness(1000, 0, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 80,
            .Name = "txtPrekoIznosa",
            .TabIndex = 2
        }
        Grid.SetRow(txtPrekoIznosa, 1)
        sPanel.Children.Add(txtPrekoIznosa)

        lblPoenNaIznos = New Label With {
            .Content = Recnik.DajRec("Popust na iznos", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Margin = New Thickness(1150, 0, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top
        }
        sPanel.Children.Add(lblPoenNaIznos)

        txtPoenNaIznos = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 0, 0, 0),
            .Margin = New Thickness(1150, 0, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 80,
            .Name = "txtPoenNaIznos",
            .TabIndex = 2
        }
        Grid.SetRow(txtPoenNaIznos, 1)
        sPanel.Children.Add(txtPoenNaIznos)

        lblSerija = New Label With {
            .Content = Recnik.DajRec("Serija kartica", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Margin = New Thickness(900, 0, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top
        }
        sPanel.Children.Add(lblSerija)

        txtSerija = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 0, 0, 0),
            .Margin = New Thickness(900, 0, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 80,
            .Name = "txtPoenNaIznos",
            .TabIndex = 2
        }
        Grid.SetRow(txtSerija, 1)
        sPanel.Children.Add(txtSerija)

        GrdStavke.ItemsSource = KarticePopust
        KonfigurisiGridKolone()
    End Sub

    Private Async Sub cmdOK_Click(sender As Object, e As RoutedEventArgs)
        Dim r As Response = Await GenerisiSerijuKarticaPopust(txtSerija.Text)

        KarticePopust = Await DajKarticePopust()
        GrdStavke.ItemsSource = KarticePopust
        'KonfigurisiGridKolone()

        MsgBox(Recnik.DajRec(r.Message, Kineski))

    End Sub

    Private Async Sub cmdDeAktiviraj_Click(sender As Object, e As RoutedEventArgs)
        Dim r As Response = Await SetujStatusKarticuPopust(selectedCard.Id, False)
        KarticePopust.FirstOrDefault(Function(x) x.Id = selectedCard.Id).Aktivna = False
        GrdStavke.ItemsSource = Nothing
        GrdStavke.ItemsSource = KarticePopust
    End Sub

    Private Async Sub cmdAktiviraj_Click(sender As Object, e As RoutedEventArgs)
        Dim r As Response = Await SetujStatusKarticuPopust(selectedCard.Id, True)
        KarticePopust.FirstOrDefault(Function(x) x.Id = selectedCard.Id).Aktivna = True
        GrdStavke.ItemsSource = Nothing
        GrdStavke.ItemsSource = KarticePopust
    End Sub

    Private Sub KonfigurisiGridKolone()

        Dim idColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("ID kartice", Kineski),
            .Binding = New Binding("Id"),
            .Width = New DataGridLength(70, DataGridLengthUnitType.Pixel)
        }
        GrdStavke.Columns.Add(idColumn)

        Dim srpskiColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("BAR CODE", Kineski),
            .Binding = New Binding("BarCode"),
            .Width = New DataGridLength(200, DataGridLengthUnitType.Pixel)
        }
        GrdStavke.Columns.Add(srpskiColumn)

        Dim rightAlignStyle As New Style(GetType(TextBlock))
        rightAlignStyle.Setters.Add(New Setter(TextBlock.TextAlignmentProperty, TextAlignment.Right))

        Dim cenaBinding As New Binding("Iznos") With {
            .StringFormat = "N2" ' Or "N2" for comma-separated thousands (e.g., 1,234.00)
        }

        Dim cenaColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Iznos na kartici", Kineski),
            .Binding = cenaBinding,
            .Width = New DataGridLength(170, DataGridLengthUnitType.Pixel),
            .ElementStyle = rightAlignStyle
        }

        GrdStavke.Columns.Add(cenaColumn)

        Dim ppiBinding As New Binding("PoeniPrekoIznosa") With {
            .StringFormat = "N2" ' Or "N2" for comma-separated thousands (e.g., 1,234.00)
        }

        Dim ppiColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Popust preko iznosa", Kineski),
            .Binding = cenaBinding,
            .Width = New DataGridLength(170, DataGridLengthUnitType.Pixel),
            .ElementStyle = rightAlignStyle
        }

        GrdStavke.Columns.Add(ppiColumn)

        Dim pniBinding As New Binding("PoeniNaSvakiIznos") With {
            .StringFormat = "N2" ' Or "N2" for comma-separated thousands (e.g., 1,234.00)
        }

        Dim pniColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Popust na iznos", Kineski),
            .Binding = cenaBinding,
            .Width = New DataGridLength(170, DataGridLengthUnitType.Pixel),
            .ElementStyle = rightAlignStyle
        }

        GrdStavke.Columns.Add(pniColumn)


        Dim activeColumn As New DataGridCheckBoxColumn With {
            .Header = Recnik.DajRec("Aktivna", Kineski),
            .Binding = New Binding("Aktivna"),
            .Width = New DataGridLength(70, DataGridLengthUnitType.Pixel)
        }
        GrdStavke.Columns.Add(activeColumn)

    End Sub
End Class
