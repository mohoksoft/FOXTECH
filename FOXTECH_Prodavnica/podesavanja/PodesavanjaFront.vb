Imports System.Windows.Controls.Primitives

Public Class PodesavanjaFront
    Public Property modulGrid As Grid
    Public Property sPanel As Grid
    Public Property mainPanel As Grid
    Public Property grdUlaz As Grid
    Public Property PrevedeneReci As List(Of Translated)
    Public Property ListaKasira As List(Of Kasir)
    Public Property Postavke As Setovanja
    Public Property TekucaNalepnica As String

    Private Action As String = ""

    Public TxtIPWebServer As New TextBox()
    Public TxtIPLanServer As New TextBox()
    Private TxtSrpski As New TextBox()
    Private TxtKineski As New TextBox()
    Private GrdReci As New DataGrid()
    Private Kineskipng As New Image
    Private Srpskipng As New Image
    Private grpPrevod As New GroupBox With {
        .Header = Recnik.DajRec(" Prevod ", Kineski),
        .Margin = New Thickness(20, 20, 20, 20),
        .Padding = New Thickness(10)
    }
    Public TxtUserName As New TextBox()
    Public TxtPassword As New PasswordBox()
    Public TxtStampac As New TextBox()
    Public ChkStampa As New CheckBox With {
        .Content = Recnik.DajRec("Štampa nalepnica pri unosu", Kineski),
        .Margin = New Thickness(17, 520, 0, 0),
        .Width = 300,
        .Height = 25,
        .FontSize = 14,
        .IsChecked = True,
        .Foreground = Brushes.White,
        .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top
    }
    Public OptStikerA As New RadioButton With {
        .Content = Recnik.DajRec("Nalepnica A", Kineski),
        .Margin = New Thickness(17, 580, 0, 0),
        .Width = 300,
        .Height = 25,
        .FontSize = 14,
        .IsChecked = True,
        .Foreground = Brushes.White,
        .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top
    }
    Public OptStikerB As New RadioButton With {
        .Content = Recnik.DajRec("Nalepnica B", Kineski),
        .Margin = New Thickness(270, 580, 0, 0),
        .Width = 300,
        .Height = 25,
        .FontSize = 14,
        .IsChecked = True,
        .Foreground = Brushes.White,
        .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top
    }
    'Private LblProdavnica As New Label
    'Private LblVlasnik As New Label

    Private grpKasiri As New GroupBox With {
        .Header = Recnik.DajRec(" Kasiri ", Kineski),
        .Margin = New Thickness(20, 20, 20, 20),
        .Padding = New Thickness(10)
    }
    Private TxtKasirIme As New TextBox()
    Private TxtKasirLozinka As New TextBox()
    Private GrdKasiri As New DataGrid()

    Public lblEmailZaPromet As New Label With {
        .Content = Recnik.DajRec("E-mail za promet:", Kineski),
        .FontSize = 14,
        .Foreground = Brushes.White,
        .Margin = New Thickness(15, 640, 0, 0),
        .HorizontalAlignment = HorizontalAlignment.Left,
        .VerticalAlignment = VerticalAlignment.Top
    }

    Public txtEMailZaPromet As New TextBox With {
        .FontSize = 14,
        .Foreground = Brushes.Black,
        .Padding = New Thickness(0, 3, 0, 0),
        .Margin = New Thickness(15, 670, 0, 0),
        .HorizontalAlignment = HorizontalAlignment.Left,
        .VerticalAlignment = VerticalAlignment.Top,
        .Height = 25,
        .Width = 250,
        .Name = "txtEMailZaPromet",
        .TabIndex = 2
    }

    Public lblTermin As New Label With {
        .Content = Recnik.DajRec("Termin za slanje:", Kineski),
        .FontSize = 14,
        .Foreground = Brushes.White,
        .Margin = New Thickness(15, 520, 0, 0),
        .HorizontalAlignment = HorizontalAlignment.Left,
        .VerticalAlignment = VerticalAlignment.Top
    }

    Public txtTermin As New TextBox With {
        .FontSize = 14,
        .Foreground = Brushes.Black,
        .Padding = New Thickness(0, 3, 0, 0),
        .Margin = New Thickness(150, 520, 0, 0),
        .HorizontalAlignment = HorizontalAlignment.Left,
        .VerticalAlignment = VerticalAlignment.Top,
        .Height = 25,
        .Width = 250,
        .Name = "txtTermin",
        .TabIndex = 2
    }

    Public lblEmailZaKnjigovodju As New Label
    Public txtEMailZaKnjigovodju As New TextBox




    Public Sub SetInterface()
        mainPanel.Children.Clear()
        modulGrid.Children.Clear()
        grdUlaz.Children.Clear()
        sPanel.Children.Clear()
        sPanel.Background = Brushes.White

        SetTextBoxes()
        ButtonPanel()
        ConfigureDataGridColumns()
        ConfigureDataGridKasiriColumns()
        ChkStampa.IsChecked = StampaNalepnicaPriUnosu

        Select Case TekucaNalepnica
            Case "A"
                OptStikerA.IsChecked = True
                OptStikerB.IsChecked = False
            Case "B"
                OptStikerA.IsChecked = False
                OptStikerB.IsChecked = True
        End Select
    End Sub

    Private Sub ConfigureDataGridColumns()

        GrdReci.Columns.Clear()
        GrdReci.AutoGenerateColumns = False
        GrdReci.RowHeight = 20

        GrdReci.ItemsSource = PrevedeneReci

        Dim idColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Srpski", Kineski),
            .Binding = New Binding("Srpski"),
            .Width = New DataGridLength(250, DataGridLengthUnitType.Pixel)
        }
        GrdReci.Columns.Add(idColumn)

        Dim srpskiColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Kineski", Kineski),
            .Binding = New Binding("Kineski"),
            .Width = New DataGridLength(250, DataGridLengthUnitType.Pixel)
        }
        GrdReci.Columns.Add(srpskiColumn)


    End Sub

    Private Sub ConfigureDataGridKasiriColumns()

        GrdKasiri.Columns.Clear()
        GrdKasiri.AutoGenerateColumns = False
        GrdKasiri.RowHeight = 20

        GrdKasiri.ItemsSource = ListaKasira

        Dim idColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Ime", Kineski),
            .Binding = New Binding("Ime"),
            .Width = New DataGridLength(130, DataGridLengthUnitType.Pixel)
        }
        GrdKasiri.Columns.Add(idColumn)

        Dim srpskiColumn As New DataGridTextColumn With {
            .Header = Recnik.DajRec("Lozinka", Kineski),
            .Binding = New Binding("Lozinka"),
            .Width = New DataGridLength(130, DataGridLengthUnitType.Pixel)
        }
        GrdKasiri.Columns.Add(srpskiColumn)


    End Sub

    Public Sub ButtonPanel()
        modulGrid.Children.Clear()

        Dim lblImports As New Label With {
            .Content = Recnik.DajRec("Podešavanja", Kineski),
            .FontSize = 20,
            .Foreground = Brushes.White,
            .Margin = New Thickness(15, 140, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top
        }
        modulGrid.Children.Add(lblImports)

        Dim cmdOK As Button = (New Taster()).DajTasterVeci("cmdOK", Recnik.DajRec("OK", Kineski), Recnik.DajRec("Snimi podatke u bazu", Kineski), "pack://application:,,,/icons/OK.png", AddressOf cmdOK_Click, 200)
        modulGrid.Children.Add(cmdOK)

        Dim cmdNovosti As Button = (New Taster()).DajTasterVeci("cmdNovosti", Recnik.DajRec("Novosti", Kineski), Recnik.DajRec("Novo u poslednjoj verziji", Kineski), "pack://application:,,,/icons/Novosti.png", AddressOf cmdNovosti_Click, 255)
        modulGrid.Children.Add(cmdNovosti)

        Dim cmdPrint As Button = (New Taster()).DajTasterManji("cmdPrint", "", Recnik.DajRec("Selektujte štampač BarCod nalepnica", Kineski), "pack://application:,,,/icons/STAMPA.png", AddressOf cmdPrinter_Click, 310, 410)
        mainPanel.Children.Add(cmdPrint)

        mainPanel.Children.Add(ChkStampa)
        mainPanel.Children.Add(OptStikerA)
        mainPanel.Children.Add(OptStikerB)
    End Sub

    Public Async Sub cmdOK_Click(sender As Object, e As RoutedEventArgs)
        SaveSetting(My.Application.Info.Title, "Settings", "KonekcijaWeb", TxtIPWebServer.Text)
        SaveSetting(My.Application.Info.Title, "Settings", "KonekcijaAPI", TxtIPLanServer.Text)
        SaveSetting(My.Application.Info.Title, "Settings", "UserName", TxtUserName.Text)
        SaveSetting(My.Application.Info.Title, "Settings", "Password", TxtPassword.Password)
        SaveSetting(My.Application.Info.Title, "Settings", "StampaNalepnicaPriUnosu", ChkStampa.IsChecked)
        SaveSetting(My.Application.Info.Title, "Settings", "PrijavljenaProdavnica", PrijavljenaProdavnica)
        SaveSetting(My.Application.Info.Title, "Settings", "EMailZaPromet", txtEMailZaPromet.Text)
        SaveSetting(My.Application.Info.Title, "Settings", "TerminZaPromet", txtTermin.Text)
        SaveSetting(My.Application.Info.Title, "Settings", "EMailZaKnjigovodju", txtEMailZaKnjigovodju.Text)
        EMailZaPromet = txtEMailZaPromet.Text
        EMailZaKnjigovodju = txtEMailZaKnjigovodju.Text
        TerminZaPromet = txtTermin.Text

        If OptStikerA.IsChecked = True Then
            TekucaNalepnica = "A"
        Else
            TekucaNalepnica = "B"
        End If
        SaveSetting(My.Application.Info.Title, "Nalepnica", "KojaNalepnica", TekucaNalepnica)
        StampaNalepnicaPriUnosu = ChkStampa.IsChecked
        SaveSetting(My.Application.Info.Title, "Settings", "PrijavljeniBCPrinter", TxtStampac.Text)
        PrijavljeniBCPrinter = TxtStampac.Text

        Dim r As Response = Await SaljiTerminIMail(TerminZaPromet, EMailZaPromet, EMailZaKnjigovodju)
        MsgBox(Recnik.DajRec("Podešavanja su snimljena", Kineski), MsgBoxStyle.Information, Recnik.DajRec("Informacija", Kineski))

    End Sub

    Public Sub cmdNovosti_Click(sender As Object, e As RoutedEventArgs)
        Dim us As New UpdateService(KonekcijaAPI, My.Application.Info.Title)
        us.DownloadReleaseNotes("ftp_user", "Dimitrije32!", My.Application.Info.Title)
        Dim winNews As New winNovosti
        winNews.ShowDialog()
    End Sub

    Public Sub cmdPrinter_Click(sender As Object, e As RoutedEventArgs)
        Dim printDialog As New PrintDialog()
        If printDialog.ShowDialog() = True Then
            TxtStampac.Text = printDialog.PrintQueue.FullName
        End If
    End Sub

    Public Sub SetTextBoxes()

        mainPanel.Children.Add(New TextBlock With {
            .Text = Recnik.DajRec("Prodavnica: ", Kineski) & Postavke.NazivProdavnice,
            .FontSize = 20,
            .Foreground = Brushes.White,
            .Margin = New Thickness(20, 20, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top
        })

        mainPanel.Children.Add(New TextBlock With {
            .Text = Recnik.DajRec("Vlasnik: ", Kineski) & Postavke.NazivVlasnika,
            .FontSize = 20,
            .Foreground = Brushes.White,
            .Margin = New Thickness(20, 70, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top
        })


        ' lokalni server
        mainPanel.Children.Add(New TextBlock With {
            .Text = Recnik.DajRec("Server na nivou prodavnice, koji se nalazi u lokalnoj mrezi. Novi artikal se vrsi preko API poziva sa ovog servera i snima se u bazu koja se nalazi na ovom serveru, ali svaka kasa preuzima artikle u svoju bazu.", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.White,
            .Margin = New Thickness(20, 140, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Width = 400,
            .Height = 250,
            .TextWrapping = TextWrapping.Wrap
        })
        mainPanel.Children.Add(New Label With {
            .Content = Recnik.DajRec("LAN server:", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.White,
            .Margin = New Thickness(20, 230, 0, 0)
        })

        TxtIPLanServer = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(100, 230, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 300,
            .Name = "TxtIPLanServer",
            .Text = "http://192.168.1.11:7036/MOLocal",
            .TabIndex = 2
        }

        mainPanel.Children.Add(TxtIPLanServer)

        'Administratorski kredencijali
        mainPanel.Children.Add(New TextBlock With {
            .Text = Recnik.DajRec("Kredencijali za pristup administraciji programa. Ove kredencijale treba da ima samo administrator.", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.White,
            .Padding = New Thickness(0, 0, 0, 0),
            .Margin = New Thickness(20, 300, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Width = 400,
            .Height = 50,
            .TextWrapping = TextWrapping.Wrap
        })
        mainPanel.Children.Add(New Label With {
            .Content = Recnik.DajRec("Korisničko ime:", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.White,
            .Padding = New Thickness(0, 0, 0, 0),
            .Margin = New Thickness(20, 350, 0, 0)
        })

        TxtUserName = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(130, 350, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 270,
            .Name = "TxtUserName",
            .Text = "admin",
            .TabIndex = 2
        }

        mainPanel.Children.Add(TxtUserName)

        mainPanel.Children.Add(New Label With {
            .Content = Recnik.DajRec("Lozinka:", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.White,
            .Padding = New Thickness(0, 0, 0, 0),
            .Margin = New Thickness(20, 400, 0, 0)
        })

        TxtPassword = New PasswordBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(130, 400, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 270,
            .Name = "TxtPassword",
            .Password = "admin",
            .TabIndex = 2
        }

        mainPanel.Children.Add(TxtPassword)

        'Prevod programa
        Dim gf As Integer
        If GetWindowsScaling() = 125 Then
            gf = 60
        Else
            gf = 440
        End If

        grpPrevod = New GroupBox With {
            .Header = Recnik.DajRec(" Prevod ", Kineski),
            .Margin = New Thickness(480, 20, gf, 20),
            .Padding = New Thickness(10),
            .Foreground = Brushes.White
        }
        mainPanel.Children.Add(grpPrevod)

        Srpskipng = New Image With {
            .Source = New BitmapImage(New Uri("pack://application:,,,/icons/SERBIA.png")),
            .Width = 32,
            .Height = 32,
            .Margin = New Thickness(500, 50, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top
        }
        mainPanel.Children.Add(Srpskipng)

        TxtSrpski = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(500, 90, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 250,
            .Name = "TxtSrspki",
            .TabIndex = 2
        }
        AddHandler TxtSrpski.KeyDown, Sub(s, e)
                                          If e.Key = Key.Enter Then
                                              TxtKineski.Focus()
                                          End If
                                      End Sub

        mainPanel.Children.Add(TxtSrpski)

        Kineskipng = New Image With {
            .Source = New BitmapImage(New Uri("pack://application:,,,/icons/CHINA.png")),
            .Width = 32,
            .Height = 32,
            .Margin = New Thickness(800, 50, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top
        }
        mainPanel.Children.Add(Kineskipng)

        TxtKineski = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(800, 90, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 250,
            .Name = "TxtKineski",
            .TabIndex = 2
        }
        AddHandler TxtKineski.KeyDown, Async Sub(s, e)
                                           If e.Key = Key.Enter Then
                                               If TxtSrpski.Text <> "" AndAlso TxtKineski.Text <> "" Then
                                                   Dim r = Await SnimiPrevod(TxtSrpski.Text, TxtKineski.Text, True)
                                                   If r.Status = "OK" Then
                                                       PrevedeneReci = Await DajRecnik(True)
                                                       GrdReci.ItemsSource = Nothing
                                                       GrdReci.Items.Clear()
                                                       ConfigureDataGridColumns()
                                                       TxtSrpski.Text = ""
                                                       TxtKineski.Text = ""
                                                       MsgBox(Recnik.DajRec("Snimljeno", True))
                                                   Else
                                                       MsgBox(r.Message)
                                                   End If
                                               End If
                                           End If
                                       End Sub

        mainPanel.Children.Add(TxtKineski)

        GrdReci = New DataGrid With {
            .Margin = New Thickness(500, 130, 0, 50),
            .Width = 550,
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .AutoGenerateColumns = False,
            .CanUserAddRows = False,
            .CanUserDeleteRows = False,
            .SelectionMode = DataGridSelectionMode.Single,
            .SelectionUnit = DataGridSelectionUnit.FullRow
        }
        AddHandler GrdReci.SelectionChanged, Sub(s, e)
                                                 If GrdReci.SelectedItem IsNot Nothing Then
                                                     Dim selectedRow As Translated = CType(GrdReci.SelectedItem, Translated)
                                                     TxtSrpski.Text = selectedRow.Srpski
                                                     TxtKineski.Text = selectedRow.Kineski
                                                 End If
                                             End Sub
        AddHandler GrdReci.PreviewKeyDown, Async Sub(s, e)
                                               If e.Key = Key.Delete Then
                                                   Dim selectedRow As Translated = CType(GrdReci.SelectedItem, Translated)
                                                   Dim r As Response = Await BrisiPrevod(selectedRow.Srpski)
                                                   If r.Status = "OK" Then
                                                       PrevedeneReci.Remove(selectedRow)
                                                       GrdReci.ItemsSource = Nothing
                                                       GrdReci.ItemsSource = PrevedeneReci
                                                   End If
                                                   MsgBox(r.Message)
                                               End If
                                           End Sub
        mainPanel.Children.Add(GrdReci)
        'Stampac

        mainPanel.Children.Add(New Label With {
            .Content = Recnik.DajRec("BarCod štampač:", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.White,
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Width = 200,
            .Height = 30,
            .Padding = New Thickness(0, 0, 0, 0),
            .Margin = New Thickness(20, 470, 0, 0),
            .Name = "LblStampac"
        })

        TxtStampac = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(150, 470, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 250,
            .Name = "TxtStampac",
            .TabIndex = 2
        }

        mainPanel.Children.Add(TxtStampac)

        lblEmailZaPromet = New Label With {
            .Content = Recnik.DajRec("E-mail za promet:", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.White,
            .Margin = New Thickness(17, 650, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top
        }
        mainPanel.Children.Add(lblEmailZaPromet)

        txtEMailZaPromet = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 0, 0, 0),
            .Margin = New Thickness(150, 650, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 250,
            .Name = "txtEMailZaPromet",
            .TabIndex = 2
        }
        mainPanel.Children.Add(txtEMailZaPromet)

        lblTermin = New Label With {
            .Content = Recnik.DajRec("Termin za slanje:", Kineski),
            .FontSize = 14,
            .Foreground = Brushes.White,
            .Margin = New Thickness(17, 680, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top
        }
        mainPanel.Children.Add(lblTermin)

        txtTermin = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 0, 0, 0),
            .Margin = New Thickness(150, 680, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 80,
            .Name = "txtTermin",
            .TabIndex = 2
        }
        mainPanel.Children.Add(txtTermin)

        lblEmailZaKnjigovodju = New Label With {
           .Content = Recnik.DajRec("E-mail za knjigovodju:", Kineski),
           .FontSize = 14,
           .Foreground = Brushes.White,
           .Margin = New Thickness(0, 710, 0, 0),
           .HorizontalAlignment = HorizontalAlignment.Left,
           .VerticalAlignment = VerticalAlignment.Top
       }
        mainPanel.Children.Add(lblEmailZaKnjigovodju)

        txtEMailZaKnjigovodju = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 0, 0, 0),
            .Margin = New Thickness(150, 710, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 250,
            .Name = "txtEMailZaKnjigovodju",
            .TabIndex = 2
        }
        mainPanel.Children.Add(txtEMailZaKnjigovodju)

        'Kasiri
        Dim gk As Integer
        If GetWindowsScaling() = 125 Then
            gk = 10
        Else
            gk = 110
        End If

        grpKasiri = New GroupBox With {
            .Header = Recnik.DajRec(" Kasiri ", Kineski),
            .Margin = New Thickness(1080, 20, gk, 20),
            .Padding = New Thickness(10),
            .Foreground = Brushes.White
        }
        mainPanel.Children.Add(grpKasiri)

        TxtKasirIme = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(1100, 90, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 120,
            .Name = "TxtKasirIme",
            .TabIndex = 2
        }
        AddHandler TxtKasirIme.KeyDown, Sub(s, e)
                                            If e.Key = Key.Enter Then
                                                TxtKasirLozinka.Focus()
                                            End If
                                        End Sub
        mainPanel.Children.Add(TxtKasirIme)


        TxtKasirLozinka = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(1240, 90, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 120,
            .Name = "TxtKasirLozinka",
            .TabIndex = 2
        }
        AddHandler TxtKasirLozinka.KeyDown, Async Sub(s, e)
                                                If e.Key = Key.Enter Then
                                                    If TxtKasirIme.Text <> "" AndAlso TxtKasirLozinka.Text <> "" Then
                                                        Dim r = Await SnimiKasira(PrijavljenaProdavnica, TxtKasirIme.Text, TxtKasirLozinka.Text)
                                                        If r.Status = "OK" Then
                                                            ListaKasira = Await DajKasire()
                                                            GrdKasiri.ItemsSource = Nothing
                                                            GrdKasiri.Items.Clear()
                                                            ConfigureDataGridKasiriColumns()
                                                            TxtKasirIme.Text = ""
                                                            TxtKasirLozinka.Text = ""
                                                            MsgBox(Recnik.DajRec("Snimljeno", True))
                                                        Else
                                                            MsgBox(r.Message)
                                                        End If
                                                    End If
                                                End If
                                            End Sub

        mainPanel.Children.Add(TxtKasirLozinka)

        GrdKasiri = New DataGrid With {
            .Margin = New Thickness(1100, 130, 0, 50),
            .Width = 286,
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .AutoGenerateColumns = False,
            .CanUserAddRows = False,
            .CanUserDeleteRows = False,
            .SelectionMode = DataGridSelectionMode.Single,
            .SelectionUnit = DataGridSelectionUnit.FullRow
        }
        AddHandler GrdKasiri.SelectionChanged, Sub(s, e)
                                                   If GrdKasiri.SelectedItem IsNot Nothing Then
                                                       Dim selectedRow As Kasir = CType(GrdKasiri.SelectedItem, Kasir)
                                                       TxtKasirIme.Text = selectedRow.Ime
                                                       TxtKasirLozinka.Text = selectedRow.Lozinka
                                                   End If
                                               End Sub

        mainPanel.Children.Add(GrdKasiri)
    End Sub

    Public Function GetWindowsScaling() As Integer
        Return 100 * Forms.Screen.PrimaryScreen.Bounds.Width / SystemParameters.PrimaryScreenWidth
    End Function
End Class
