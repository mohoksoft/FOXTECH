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
        sPanel.Background = Taster.BojaTrake()
        NapraviTraku()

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

        ' kolone dele sirinu liste; predugacak tekst se skracuje sa "…", a ceo se vidi kad se misem predje preko njega
        For Each k As DataGridTextColumn In GrdReci.Columns
            k.Width = New DataGridLength(1, DataGridLengthUnitType.Star)
            k.ElementStyle = StilSkracenogTeksta()
        Next


    End Sub

    ' Raspored okvira Prevod / Kasiri (desna strana ekrana)
    Private Const KasiriDesno As Double = 20      ' razmak okvira Kasiri od desne ivice
    Private Const KasiriSirina As Double = 326
    Private Const PrevodDesno As Double = KasiriDesno + KasiriSirina + 10   ' Prevod se zavrsava 10 px pre Kasira

    ' desna margina elementa u okviru Kasiri: odmak = rastojanje leve ivice elementa od leve ivice okvira
    Private Shared Function UKasirima(odmak As Double, sirina As Double) As Double
        Return KasiriDesno + KasiriSirina - odmak - sirina
    End Function

    ' Tekst u celiji: skracen sa "…" ako ne staje; tooltip sa celim tekstom samo kad je tekst skracen
    Private Shared Function StilSkracenogTeksta() As Style
        Dim st As New Style(GetType(TextBlock))
        st.Setters.Add(New Setter(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis))
        st.Setters.Add(New Setter(FrameworkElement.ToolTipProperty, New Binding("Text") With {.RelativeSource = RelativeSource.Self}))
        st.Setters.Add(New EventSetter(FrameworkElement.ToolTipOpeningEvent, New ToolTipEventHandler(AddressOf TooltipSamoAkoJeSkraceno)))
        Return st
    End Function

    Private Shared Sub TooltipSamoAkoJeSkraceno(sender As Object, e As ToolTipEventArgs)
        Dim tb = TryCast(sender, TextBlock)
        If tb Is Nothing OrElse String.IsNullOrEmpty(tb.Text) Then
            e.Handled = True
            Return
        End If
        Dim ft As New FormattedText(tb.Text, Globalization.CultureInfo.CurrentCulture, tb.FlowDirection,
                                    New Typeface(tb.FontFamily, tb.FontStyle, tb.FontWeight, tb.FontStretch),
                                    tb.FontSize, Brushes.Black, VisualTreeHelper.GetDpi(tb).PixelsPerDip)
        If ft.Width + tb.Padding.Left + tb.Padding.Right <= tb.ActualWidth + 0.5 Then e.Handled = True   ' ceo tekst se vidi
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

        ' OK je u gornjoj traci (NapraviTraku); u podmeniju ostaju Novosti
        Dim cmdNovosti As Button = (New Taster()).DajTasterVeci("cmdNovosti", Recnik.DajRec("Novosti", Kineski), Recnik.DajRec("Novo u poslednjoj verziji", Kineski), "pack://application:,,,/icons/Novosti.png", AddressOf cmdNovosti_Click, 255)
        modulGrid.Children.Add(cmdNovosti)

        ' izbor BarCod stampaca: desno od polja TxtStampac (150 + 250 + 10), u njegovoj visini (470 - 4)
        Dim cmdPrint As Button = (New Taster()).DajTasterManji("cmdPrint", "", Recnik.DajRec("Selektujte štampač BarCod nalepnica", Kineski), "pack://application:,,,/icons/STAMPA.png", AddressOf cmdPrinter_Click, 466, 410)
        mainPanel.Children.Add(cmdPrint)

        mainPanel.Children.Add(ChkStampa)
        mainPanel.Children.Add(OptStikerA)
        mainPanel.Children.Add(OptStikerB)
    End Sub

    ' Gornja traka (kao u ostalim modulima): naziv ekrana, linija, OK (snimanje podesavanja; ranije u podmeniju)
    Private Sub NapraviTraku()
        Dim naslov As New Label With {
            .Content = Recnik.DajRec("Podešavanja", Kineski),
            .FontSize = 18,
            .FontWeight = FontWeights.SemiBold,
            .Foreground = New SolidColorBrush(ColorConverter.ConvertFromString("#FF4F6D7A")),
            .Margin = New Thickness(5, 0, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Center
        }
        Grid.SetRowSpan(naslov, 2)
        sPanel.Children.Add(naslov)

        sPanel.Children.Add(Taster.DajLiniju(480))
        Dim cmdOK As Button = (New Taster()).DajTasterManji("cmdOK", "", Recnik.DajRec("Snimi podešavanja", Kineski), "pack://application:,,,/icons/ok.png", AddressOf cmdOK_Click, 22, 492)
        Grid.SetRowSpan(cmdOK, 2)
        sPanel.Children.Add(cmdOK)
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
        ' izbor nalepnice vazi odmah (stampa i ponovno otvaranje podesavanja), ne tek posle restarta
        KojaNalepnica = TekucaNalepnica
        StampaNalepnicaPriUnosu = ChkStampa.IsChecked
        SaveSetting(My.Application.Info.Title, "Settings", "PrijavljeniBCPrinter", TxtStampac.Text)
        PrijavljeniBCPrinter = TxtStampac.Text

        Dim r As Response = Await SaljiTerminIMail(TerminZaPromet, EMailZaPromet, EMailZaKnjigovodju)
        MsgBox(Recnik.DajRec("Podešavanja su snimljena", Kineski), MsgBoxStyle.Information, Recnik.DajRec("Informacija", Kineski))

    End Sub

    ' Novosti se preuzimaju u pozadini (program ne zastaje); ako server ne odgovori,
    ' pokazuje se poslednji preuzet fajl, ako postoji.
    Public Async Sub cmdNovosti_Click(sender As Object, e As RoutedEventArgs)
        Dim taster = TryCast(sender, Button)
        If taster IsNot Nothing Then taster.IsEnabled = False
        Mouse.OverrideCursor = Cursors.Wait
        Dim greska As String
        Try
            Dim us As New UpdateService(KonekcijaAPI, My.Application.Info.Title)
            greska = Await us.DownloadReleaseNotesAsync("ftp_user", "Dimitrije32!", My.Application.Info.Title)
        Finally
            Mouse.OverrideCursor = Nothing
            If taster IsNot Nothing Then taster.IsEnabled = True
        End Try

        Dim fajl = IO.Path.Combine(My.Application.Info.DirectoryPath, "ReleaseNotes.txt")
        If greska IsNot Nothing Then
            Dim poruka = Recnik.DajRec("Novosti nisu preuzete sa servera.", Kineski) & vbCrLf & greska
            If Not IO.File.Exists(fajl) Then
                MessageBox.Show(poruka, Recnik.DajRec("Novosti", Kineski), MessageBoxButton.OK, MessageBoxImage.Warning)
                Return
            End If
            MessageBox.Show(poruka & vbCrLf & Recnik.DajRec("Prikazuju se poslednje preuzete novosti.", Kineski),
                            Recnik.DajRec("Novosti", Kineski), MessageBoxButton.OK, MessageBoxImage.Information)
        End If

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
        ' Okvir je stalne sirine oko svog sadrzaja (polja i lista 500..1050). Ranije je desna ivica zavisila
        ' od sirine prozora, pa je posle uklanjanja desne trake okvir prelazio preko okvira Kasiri.
        ' Prevod se siri do okvira Kasiri (koji je vezan za desnu ivicu), pa koristi sav slobodan prostor
        ' i nikad ne prelazi preko Kasira
        grpPrevod = New GroupBox With {
            .Header = Recnik.DajRec(" Prevod ", Kineski),
            .Margin = New Thickness(480, 20, PrevodDesno, 20),
            .HorizontalAlignment = HorizontalAlignment.Stretch,
            .Padding = New Thickness(10),
            .Foreground = Brushes.White
        }
        mainPanel.Children.Add(grpPrevod)

        ' zastave i polja za unos: dve jednake kolone preko cele sirine okvira
        Dim redPrevod As New Grid With {
            .Margin = New Thickness(500, 50, PrevodDesno + 20, 0),
            .VerticalAlignment = VerticalAlignment.Top
        }
        redPrevod.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
        redPrevod.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
        mainPanel.Children.Add(redPrevod)

        Srpskipng = New Image With {
            .Source = New BitmapImage(New Uri("pack://application:,,,/icons/SERBIA.png")),
            .Width = 32,
            .Height = 32,
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top
        }
        redPrevod.Children.Add(Srpskipng)

        TxtSrpski = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(0, 40, 25, 0),
            .HorizontalAlignment = HorizontalAlignment.Stretch,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Name = "TxtSrspki",
            .TabIndex = 2
        }
        AddHandler TxtSrpski.KeyDown, Sub(s, e)
                                          If e.Key = Key.Enter Then
                                              TxtKineski.Focus()
                                          End If
                                      End Sub

        redPrevod.Children.Add(TxtSrpski)

        Kineskipng = New Image With {
            .Source = New BitmapImage(New Uri("pack://application:,,,/icons/CHINA.png")),
            .Width = 32,
            .Height = 32,
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top
        }
        Grid.SetColumn(Kineskipng, 1)
        redPrevod.Children.Add(Kineskipng)

        TxtKineski = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(0, 40, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Stretch,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Name = "TxtKineski",
            .TabIndex = 2
        }
        Grid.SetColumn(TxtKineski, 1)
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

        redPrevod.Children.Add(TxtKineski)

        GrdReci = New DataGrid With {
            .Margin = New Thickness(500, 130, PrevodDesno + 20, 50),
            .HorizontalAlignment = HorizontalAlignment.Stretch,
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
                                                   Dim selectedRow As Translated = TryCast(GrdReci.SelectedItem, Translated)
                                                   If selectedRow Is Nothing Then Return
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

        'Kasiri - okvir stalne sirine, vezan za desnu ivicu (Prevod se siri do njega)
        grpKasiri = New GroupBox With {
            .Header = Recnik.DajRec(" Kasiri ", Kineski),
            .Margin = New Thickness(0, 20, KasiriDesno, 20),
            .Width = KasiriSirina,
            .HorizontalAlignment = HorizontalAlignment.Right,
            .Padding = New Thickness(10),
            .Foreground = Brushes.White
        }
        mainPanel.Children.Add(grpKasiri)

        ' nazivi iznad polja za kasira
        For Each n In {Tuple.Create("Ime", 20.0), Tuple.Create("Lozinka", 160.0)}
            mainPanel.Children.Add(New Label With {
                .Content = Recnik.DajRec(n.Item1, Kineski),
                .FontSize = 14,
                .Foreground = Brushes.White,
                .Padding = New Thickness(0),
                .Width = 120,
                .Margin = New Thickness(0, 66, UKasirima(n.Item2, 120), 0),
                .HorizontalAlignment = HorizontalAlignment.Right,
                .VerticalAlignment = VerticalAlignment.Top
            })
        Next

        TxtKasirIme = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(0, 90, UKasirima(20, 120), 0),
            .HorizontalAlignment = HorizontalAlignment.Right,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 120,
            .Name = "TxtKasirIme",
            .TabIndex = 2
        }
        AddHandler TxtKasirIme.KeyDown, Sub(s, e)
                                            If e.Key = Key.Enter Then
                                                TxtKasirLozinka.Focus()
                                            ElseIf e.Key = Key.Escape Then
                                                KasirNoviUnos()
                                            End If
                                        End Sub
        mainPanel.Children.Add(TxtKasirIme)

        ' rezim unosa: "Novi kasir" ili "Izmena lozinke: <ime>" (izbor kasira u tabeli)
        LblKasirRezim = New Label With {
            .FontSize = 12,
            .FontWeight = FontWeights.Bold,
            .Foreground = Brushes.White,
            .Padding = New Thickness(0),
            .Width = 260,
            .Margin = New Thickness(0, 44, UKasirima(20, 260), 0),
            .HorizontalAlignment = HorizontalAlignment.Right,
            .VerticalAlignment = VerticalAlignment.Top
        }
        mainPanel.Children.Add(LblKasirRezim)


        TxtKasirLozinka = New TextBox With {
            .FontSize = 14,
            .Foreground = Brushes.Black,
            .Padding = New Thickness(0, 3, 0, 0),
            .Margin = New Thickness(0, 90, UKasirima(160, 120), 0),
            .HorizontalAlignment = HorizontalAlignment.Right,
            .VerticalAlignment = VerticalAlignment.Top,
            .Height = 25,
            .Width = 120,
            .Name = "TxtKasirLozinka",
            .TabIndex = 2
        }
        AddHandler TxtKasirLozinka.KeyDown, Async Sub(s, e)
                                                If e.Key = Key.Escape Then
                                                    KasirNoviUnos()
                                                ElseIf e.Key = Key.Enter AndAlso Not snimanjeKasira Then
                                                    If TxtKasirIme.Text.Trim() <> "" AndAlso TxtKasirLozinka.Text.Trim() <> "" Then
                                                        snimanjeKasira = True
                                                        Try
                                                            Dim r As Response
                                                            Dim izmena As Boolean = izabraniKasir IsNot Nothing
                                                            If izmena Then
                                                                r = Await IzmeniLozinkuKasira(PrijavljenaProdavnica, izabraniKasir.Sifra, TxtKasirLozinka.Text)
                                                            Else
                                                                r = Await SnimiKasira(PrijavljenaProdavnica, TxtKasirIme.Text, TxtKasirLozinka.Text)
                                                            End If
                                                            If r.Status = "OK" Then
                                                                Await OsveziKasire()
                                                                KasirNoviUnos()
                                                                MsgBox(Recnik.DajRec(If(izmena, "Lozinka kasira je izmenjena.", "Kasir je snimljen."), Kineski))
                                                            Else
                                                                MsgBox(Recnik.DajRec(r.Message, Kineski), MsgBoxStyle.Critical)
                                                            End If
                                                        Finally
                                                            snimanjeKasira = False
                                                        End Try
                                                    End If
                                                End If
                                            End Sub

        mainPanel.Children.Add(TxtKasirLozinka)

        GrdKasiri = New DataGrid With {
            .Margin = New Thickness(0, 130, UKasirima(20, 286), 50),
            .Width = 286,
            .HorizontalAlignment = HorizontalAlignment.Right,
            .VerticalAlignment = VerticalAlignment.Top,
            .AutoGenerateColumns = False,
            .CanUserAddRows = False,
            .CanUserDeleteRows = False,
            .SelectionMode = DataGridSelectionMode.Single,
            .SelectionUnit = DataGridSelectionUnit.FullRow
        }
        AddHandler GrdKasiri.SelectionChanged, Sub(s, e)
                                                   Dim selectedRow As Kasir = TryCast(GrdKasiri.SelectedItem, Kasir)
                                                   If selectedRow IsNot Nothing Then KasirIzmenaLozinke(selectedRow)
                                               End Sub

        mainPanel.Children.Add(GrdKasiri)
        KasirNoviUnos()
    End Sub

    ' ---- Kasiri: unos novog kasira ili izmena lozinke izabranog (brisanja nema) ----
    Private LblKasirRezim As New Label()
    Private izabraniKasir As Kasir = Nothing
    Private snimanjeKasira As Boolean = False

    ' Esc, posle snimanja i na otvaranju: prazna polja, unos novog kasira
    Private Sub KasirNoviUnos()
        izabraniKasir = Nothing
        If GrdKasiri IsNot Nothing Then GrdKasiri.UnselectAll()
        TxtKasirIme.IsReadOnly = False
        TxtKasirIme.IsTabStop = True
        TxtKasirIme.ClearValue(Control.BackgroundProperty)
        TxtKasirIme.Text = ""
        TxtKasirLozinka.Text = ""
        LblKasirRezim.Content = Recnik.DajRec("Novi kasir", Kineski)
        LblKasirRezim.ToolTip = Nothing
    End Sub

    ' Izbor kasira u tabeli: ime se ne menja, unosi se nova lozinka (Enter snima, Esc odustaje)
    Private Sub KasirIzmenaLozinke(k As Kasir)
        izabraniKasir = k
        TxtKasirIme.Text = k.Ime
        TxtKasirIme.IsReadOnly = True
        TxtKasirIme.IsTabStop = False
        TxtKasirIme.Background = Brushes.WhiteSmoke
        TxtKasirLozinka.Text = k.Lozinka
        LblKasirRezim.Content = Recnik.DajRec("Izmena lozinke", Kineski) & ": " & k.Ime
        LblKasirRezim.ToolTip = Recnik.DajRec("Enter - snimi novu lozinku, Esc - odustani", Kineski)
        TxtKasirLozinka.Focus()
        TxtKasirLozinka.SelectAll()
    End Sub

    Private Async Function OsveziKasire() As Task
        ListaKasira = Await DajKasire()
        GrdKasiri.ItemsSource = Nothing
        GrdKasiri.Items.Clear()
        ConfigureDataGridKasiriColumns()
    End Function

    Public Function GetWindowsScaling() As Integer
        Return 100 * Forms.Screen.PrimaryScreen.Bounds.Width / SystemParameters.PrimaryScreenWidth
    End Function
End Class
