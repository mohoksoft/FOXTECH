

Imports System.Globalization

Friend Class CategoriesFront


    Public Property Categories As List(Of Sifarnik)
    Public Property modulGrid As Grid
    Public Property mainPanel As Grid
    Public Property sPanel As Grid
    Public Property grdUlaz As Grid

    Private Action As String = ""

    Private txtName As New TextBox()
    Private txtSrpski As New TextBox()
    Private cbActive As New CheckBox()
    Private dGrid1 As DataGrid
    Dim selektovaniIndex As Integer

    Public Sub New()
        Categories = New List(Of Sifarnik)()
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
        AddHandler dGrid1.SelectionChanged, Sub(s, e)
                                                If dGrid1.SelectedItem IsNot Nothing Then
                                                    sPanel.Children.Clear()
                                                    SetTextBoxes()
                                                    Action = "Edit"
                                                    Dim selectedCategory As Sifarnik = CType(dGrid1.SelectedItem, Sifarnik)
                                                    txtName.Text = selectedCategory.NazivKineski
                                                    txtSrpski.Text = selectedCategory.NazivSrpski
                                                    cbActive.IsChecked = selectedCategory.Pasivan
                                                    selektovaniIndex = dGrid1.SelectedIndex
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
        dGrid1.ItemsSource = Categories

        ButtonPanel()
    End Sub

    Public Sub ButtonPanel()
        modulGrid.Children.Clear()

        Dim lblImports As New Label With {
            .Content = Recnik.DajRec("Kategorije", Kineski),
            .FontSize = 20,
            .Foreground = Brushes.White,
            .Margin = New Thickness(15, 140, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top
        }
        modulGrid.Children.Add(lblImports)

        Dim cmdNew As Button = (New Taster()).DajTasterVeci("cmdNew", Recnik.DajRec("Novi", Kineski), Recnik.DajRec("Snimi robnu grupu", Kineski), "pack://application:,,,/icons/NEW.png", AddressOf cmdNew_Click, 200)
        modulGrid.Children.Add(cmdNew)

        'Dim cmdEdit As Button = (New Taster()).DajTasterVeci("cmdUpdate", "Korekcija", "Edit selected category", "pack://application:,,,/icons/edit32.png", AddressOf cmdEdit_Click, 130)
        'modulGrid.Children.Add(cmdEdit)
    End Sub

    Public Sub cmdNew_Click(sender As Object, e As RoutedEventArgs)
        SetTextBoxes()
        Action = "New"

        txtName.Focus()
    End Sub

    Public Sub cmdEdit_Click(sender As Object, e As RoutedEventArgs)
        sPanel.Children.Clear()
        SetTextBoxes()
        Action = "Edit"

        If dGrid1.SelectedItem IsNot Nothing Then
            Dim selectedCategory As Sifarnik = CType(dGrid1.SelectedItem, Sifarnik)
            txtName.Text = selectedCategory.NazivKineski
            txtSrpski.Text = selectedCategory.NazivSrpski
            cbActive.IsChecked = selectedCategory.Pasivan
            txtName.Focus()
        Else
            MessageBox.Show("Select a category to edit.")
        End If
    End Sub

    Private Sub ConfigureDataGridColumns()
        Dim idColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Šifra", Kineski),
            .Binding = New Binding("Sifra"),
            .Width = New DataGridLength(50, DataGridLengthUnitType.Pixel)
        }
        dGrid1.Columns.Add(idColumn)

        Dim srpskiColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Naziv Srpski", Kineski),
            .Binding = New Binding("NazivSrpski"),
            .Width = New DataGridLength(300, DataGridLengthUnitType.Pixel)
        }
        dGrid1.Columns.Add(srpskiColumn)

        Dim nameColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Naziv Kineski", Kineski),
            .Binding = New Binding("NazivKineski"),
            .Width = New DataGridLength(300, DataGridLengthUnitType.Pixel)
        }
        dGrid1.Columns.Add(nameColumn)

        Dim activeColumn As New DataGridCheckBoxColumn With {
            .Header = Recnik.DajRec("Pasivna", Kineski),
            .Binding = New Binding("Pasivan"),
            .Width = New DataGridLength(70, DataGridLengthUnitType.Pixel)
        }
        dGrid1.Columns.Add(activeColumn)


    End Sub

    Public Sub SetTextBoxes()
        sPanel.Children.Clear()

        ' Srpski
        sPanel.Children.Add(New Label With {
            .Content = Recnik.DajRec("Naziv srpski", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Margin = New Thickness(50, 0, 0, 0)
        })
        txtSrpski = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(50, 0, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 270,
            .Name = "txtSrpski",
            .TabIndex = 1
        }
        AddHandler txtSrpski.KeyDown, Sub(s, e)
                                          If e.Key = Key.Enter Then
                                              txtName.SelectAll()
                                              txtName.Focus()
                                          End If
                                      End Sub
        Grid.SetRow(txtSrpski, 1)
        sPanel.Children.Add(txtSrpski)

        ' Label and TextBox for Name
        sPanel.Children.Add(New Label With {
            .Content = Recnik.DajRec("Naziv kineski", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Margin = New Thickness(350, 0, 0, 0)
        })

        txtName = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(350, 0, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 270,
            .Name = "txtName",
            .TabIndex = 2
        }
        AddHandler txtName.KeyDown, Sub(s, e)
                                        If e.Key = Key.Enter Then cbActive.Focus()
                                    End Sub
        Grid.SetRow(txtName, 1)
        sPanel.Children.Add(txtName)

        ' Active
        sPanel.Children.Add(New Label With {
            .Content = Recnik.DajRec("Pasivna", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Margin = New Thickness(650, 0, 0, 0)
        })
        cbActive = New CheckBox With {
            .Margin = New Thickness(670, 0, 0, 0),
            .IsChecked = True,
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 30,
            .Name = "cbActive"
        }
        Grid.SetRow(cbActive, 1)
        sPanel.Children.Add(cbActive)

        ' OK and Cancel Buttons
        Dim cmdOK As Button = (New Taster()).DajTasterManji("cmdOK", "", Recnik.DajRec("Snimi robnu grupu / kategoriju", Kineski), "pack://application:,,,/icons/ok.png", AddressOf cmdOK_Click, 25, 730)
        Dim cmdCancel As Button = (New Taster()).DajTasterManji("cmdCancel", "", Recnik.DajRec("Odustani", Kineski), "pack://application:,,,/icons/cancel.png", AddressOf cmdCancel_Click, 25, 780)
        Grid.SetRow(cmdOK, 0)
        Grid.SetRow(cmdCancel, 0)
        Grid.SetRowSpan(cmdOK, 2)
        Grid.SetRowSpan(cmdCancel, 2)
        sPanel.Children.Add(cmdOK)
        sPanel.Children.Add(cmdCancel)
    End Sub

    Public Async Sub cmdOK_Click(sender As Object, e As RoutedEventArgs)

        If txtSrpski.Text = "" Then
            MessageBox.Show(Recnik.DajRec("Srpski naziv je obavezan.", Kineski))
            Return
        End If

        Dim category As New Sifarnik With {
            .NazivKineski = txtName.Text,
            .NazivSrpski = txtSrpski.Text,
            .Pasivan = cbActive.IsChecked = True
        }

        Dim r As Response = Nothing
        If Action = "New" Then
            r = Await SnimiRobnuGrupu(category, True)
        ElseIf Action = "Edit" Then
            category.Sifra = CType(dGrid1.SelectedItem, Sifarnik).Sifra
            r = Await SnimiRobnuGrupu(category, True)
        End If

        MessageBox.Show(r.Message)

        sPanel.Children.Clear()
        Categories = Await DajSifarnikRobnihGrupa(True)

        dGrid1.ItemsSource = Nothing
        dGrid1.Columns.Clear()
        dGrid1.AutoGenerateColumns = False
        ConfigureDataGridColumns()
        dGrid1.ItemsSource = Categories
        If Action = "Edit" Then
            dGrid1.SelectedIndex = selektovaniIndex
        Else
            dGrid1.SelectedIndex = dGrid1.Items.Count - 1
        End If

        dGrid1.ScrollIntoView(category)
        cmdCancel_Click(Nothing, Nothing)
    End Sub

    Public Sub cmdCancel_Click(sender As Object, e As RoutedEventArgs)
        sPanel.Children.Clear()
        Action = ""
    End Sub

End Class


