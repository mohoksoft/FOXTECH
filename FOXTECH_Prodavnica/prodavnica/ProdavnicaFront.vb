Public Class ProdavnicaFront
    Public Property modulGrid As Grid
    Public Property sPanel As Grid
    Public Property mainPanel As Grid
    Public Property RobneKuce As List(Of Prodavnica)
    Public Property Prodavnica As List(Of Prodavnica)
    Public Property Kase As List(Of Kasa)

    Public Event CmbProdavnice_KeyDown As KeyEventHandler
    Public Event CmbKase_KeyDown As KeyEventHandler

    Public CmbProdavnice As New ComboBox()
    Private CmbKase As New ComboBox
    Public LstKase As New ListBox

    Public Sub SetInterface()
        mainPanel.Children.Clear()
        modulGrid.Children.Clear()

        SetTextBoxes()
        ButtonPanel()

        CmbKase.ItemsSource = Kase
        CmbProdavnice.ItemsSource = Prodavnica
        CmbProdavnice.DisplayMemberPath = "Naziv"
        CmbKase.DisplayMemberPath = "PFRBroj"
        CmbProdavnice.SelectedValuePath = "Sifra"
        CmbKase.SelectedValuePath = "Sifra"

        LstKase.ItemsSource = Kase
        LstKase.DisplayMemberPath = "PFRBroj"
        LstKase.SelectedValuePath = "Sifra"
    End Sub

    Public Sub ButtonPanel()
        modulGrid.Children.Clear()

        Dim lblImports As New Label With {
            .Content = Recnik.DajRec("Prodavnica", Kineski),
            .FontSize = 20,
            .Foreground = Brushes.White,
            .Margin = New Thickness(40, 10, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top
        }
        modulGrid.Children.Add(lblImports)

        Dim cmdOK As Button = (New Taster()).DajTasterVeci("cmdOK", Recnik.DajRec("OK", Kineski), Recnik.DajRec("Snimi podatke u bazu", Kineski), "pack://application:,,,/icons/check32.png", AddressOf cmdOK_Click, 70)
        modulGrid.Children.Add(cmdOK)

    End Sub

    Public Sub cmdOK_Click(sender As Object, e As RoutedEventArgs)

    End Sub

    Public Sub SetTextBoxes()

        mainPanel.Children.Add(New Label With {
            .Content = Recnik.DajRec("Robna kuća:", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.White,
            .Margin = New Thickness(20, 50, 0, 0)
        })

        mainPanel.Children.Add(New Label With {
            .Content = Recnik.DajRec("Prodavnica:", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.White,
            .Margin = New Thickness(20, 100, 0, 0)
        })
        CmbProdavnice = New ComboBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Margin = New Thickness(120, 100, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .IsEditable = True,
            .Width = 200,
            .Height = 30
        }
        AddHandler CmbProdavnice.KeyDown, Sub(s, e)
                                              RaiseEvent CmbProdavnice_KeyDown(s, e)
                                          End Sub

        mainPanel.Children.Add(CmbProdavnice)

        mainPanel.Children.Add(New Label With {
            .Content = Recnik.DajRec("Kase:", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.White,
            .Margin = New Thickness(20, 150, 0, 0)
        })
        CmbKase = New ComboBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Margin = New Thickness(120, 150, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .IsEditable = True,
            .Width = 200,
            .Height = 30
        }
        AddHandler CmbKase.KeyDown, Sub(s, e)
                                        RaiseEvent CmbKase_KeyDown(s, e)
                                    End Sub

        mainPanel.Children.Add(CmbKase)

        LstKase = New ListBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Margin = New Thickness(120, 200, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Width = 200,
            .Height = 100
        }
        LstKase.SelectionMode = SelectionMode.Single
        AddHandler mainPanel.Loaded, Sub(s, e)
                                         If LstKase.SelectedItem IsNot Nothing Then
                                             Dim selectedKasa As Kasa = CType(LstKase.SelectedItem, Kasa)
                                             CmbKase.SelectedValue = selectedKasa.Sifra
                                         End If
                                     End Sub
        mainPanel.Children.Add(LstKase)
    End Sub

End Class
