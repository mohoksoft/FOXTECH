Public Class Taster
    Public Function DajTasterManji(cmdNaziv As String, Naziv As String, toolTip As String, Slicica As String, clickEvent As RoutedEventHandler, vertLoc As Double, Optional horLoc As Double = 10) As Button
        ' Create the button
        Dim Taster As Button = New Button With {
    .Width = 32,
    .Height = 32,
    .Margin = New Thickness(horLoc, vertLoc, 0, 0),
    .Background = Brushes.Transparent,
    .Foreground = Brushes.Transparent,
    .HorizontalAlignment = HorizontalAlignment.Left,
    .VerticalAlignment = VerticalAlignment.Top,
    .Cursor = Cursors.Hand,
    .ToolTip = toolTip,
    .Name = cmdNaziv,
    .BorderThickness = New Thickness(0)
}

        SetHoverColor(Taster)
        ' Assign the style from resources
        'Application.Current.MainWindow = New MainWindow()
        'Taster.Style = CType(Application.Current.MainWindow.FindResource("RoundedButtonStyle"), Style)
        'Application.Current.MainWindow.Close()

        ' Create the image
        Dim img As Windows.Controls.Image = New Windows.Controls.Image With {
    .Source = New BitmapImage(New Uri(Slicica)),
    .Width = 30,
    .Height = 30,
    .Margin = New Thickness(1, 0, 0, 0),
    .HorizontalAlignment = HorizontalAlignment.Center,
    .VerticalAlignment = VerticalAlignment.Center
}

        '        ' Create the text
        '        Dim txt As TextBlock = New TextBlock()
        '        If Naziv.Length > 0 Then
        '            txt = New TextBlock With {
        '    .Text = Naziv,
        '    .Foreground = Brushes.White,
        '    .Margin = New Thickness(10, 0, 0, 0),
        '    .FontSize = 16,
        '    .VerticalAlignment = VerticalAlignment.Center,
        '    .HorizontalAlignment = HorizontalAlignment.Center,
        '    .Width = 20
        '}
        '        End If

        ' Combine in a StackPanel
        Dim stack As StackPanel = New StackPanel With {
    .Orientation = Orientation.Horizontal,
    .HorizontalAlignment = HorizontalAlignment.Center,
    .Width = 32
}

        stack.Children.Add(img)
        'If Naziv.Length > 0 Then stack.Children.Add(txt)

        ' Add to button content
        Taster.Content = stack

        ' Wire up the click event
        AddHandler Taster.Click, clickEvent

        Dim btnStyle As New Style(GetType(Button))

        ' Osnovni setteri
        btnStyle.Setters.Add(New Setter(Button.BackgroundProperty, Brushes.Transparent))
        btnStyle.Setters.Add(New Setter(Button.BorderThicknessProperty, New Thickness(0)))
        btnStyle.Setters.Add(New Setter(Button.ForegroundProperty, New SolidColorBrush(ColorConverter.ConvertFromString("#EE2D2D"))))

        ' ===== ControlTemplate =====
        Dim template As New ControlTemplate(GetType(Button))

        '' Border
        'Dim borderFactory As New FrameworkElementFactory(GetType(Border))
        'borderFactory.Name = "border"
        'borderFactory.SetBinding(Border.BackgroundProperty, New TemplateBindingExtension(Button.BackgroundProperty))
        'borderFactory.SetBinding(Border.BorderThicknessProperty, New TemplateBindingExtension(Button.BorderThicknessProperty))

        '' Image
        'Dim imageFactory As New FrameworkElementFactory(GetType(Image))
        'imageFactory.Name = "img"
        'imageFactory.SetValue(Image.SourceProperty, CType(Me.FindResource("DefaultImage"), ImageSource))
        'imageFactory.SetValue(Image.StretchProperty, Stretch.Uniform)

        'borderFactory.AppendChild(imageFactory)
        'template.VisualTree = borderFactory

        ' ===== Trigger: IsMouseOver =====
        Dim mouseOverTrigger As New Trigger()
        mouseOverTrigger.Property = Button.IsMouseOverProperty
        mouseOverTrigger.Value = True

        '        mouseOverTrigger.Setters.Add(
        '    New Setter(Image.SourceProperty,
        '               CType(Me.FindResource("ClickedImage"), ImageSource),
        '               "img")
        ')

        Taster.Style = btnStyle
        mouseOverTrigger.Setters.Add(
    New Setter(Border.BorderBrushProperty,
               New SolidColorBrush(ColorConverter.ConvertFromString("#EE2D2D")),
               "border")
)

        template.Triggers.Add(mouseOverTrigger)

        'btnStyle.Setters.Add(New Setter(Button.TemplateProperty, template))

        ' Sopstveni izgled tastera: samo ikonica, bez Windows okvira. Bez ovoga Windows crta svoj taster
        ' i na prelaz misem dodaje svetloplavu podlogu. Prelaz misem: ikonica malo posvetli; pritisak: malo potamni.
        Taster.Template = SablonIkonice


        ' Add to a container, like a Grid
        Return Taster ' Replace MyGrid with your actual layout element

    End Function

    Private Shared _sablonIkonice As ControlTemplate
    Private Shared ReadOnly Property SablonIkonice As ControlTemplate
        Get
            If _sablonIkonice Is Nothing Then
                _sablonIkonice = CType(Markup.XamlReader.Parse(
                    "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " &
                    "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>" &
                    "<Border x:Name='b' Background='Transparent'>" &
                    "<ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>" &
                    "<ControlTemplate.Triggers>" &
                    "<Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Opacity' Value='0.8'/></Trigger>" &
                    "<Trigger Property='IsPressed' Value='True'><Setter TargetName='b' Property='Opacity' Value='0.6'/></Trigger>" &
                    "</ControlTemplate.Triggers></ControlTemplate>"), ControlTemplate)
            End If
            Return _sablonIkonice
        End Get
    End Property

    Private Sub SetHoverColor(btn As Button)

        Dim style As New Style(GetType(Button), btn.Style)

        ' Normal background
        style.Setters.Add(New Setter(Button.BackgroundProperty, Brushes.Transparent))

        ' Hover trigger
        Dim hoverTrigger As New Trigger()
        hoverTrigger.Property = Button.IsMouseOverProperty
        hoverTrigger.Value = True
        hoverTrigger.Setters.Add(New Setter(Button.BackgroundProperty, Brushes.Transparent))

        style.Triggers.Add(hoverTrigger)

        btn.Style = style

    End Sub
    ' Taster modula = stavka podmenija u levom meniju, kao grana stabla (stil PodmeniTasterStil u Application.xaml):
    ' samo naziv, bez ikonice (ikonice su samo u glavnom meniju). Slicica se zato ne koristi,
    ' a vertLoc ni za polozaj (PodmeniPanel slaze stavke redom) - ostaju zbog postojecih poziva.
    ' Otvorena stavka i dalje dobija BorderBrush = White kao do sada (stil od toga pravi crticu levo).
    Public Function DajTasterVeci(cmdNaziv As String, Naziv As String, toolTip As String, Slicica As String,
                              clickEvent As RoutedEventHandler, vertLoc As Double) As Button
        Dim Taster As New Button With {
            .Style = CType(Application.Current.FindResource("PodmeniTasterStil"), Style),
            .MinHeight = 32,
            .Margin = New Thickness(10, vertLoc, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Stretch,
            .VerticalAlignment = VerticalAlignment.Top,
            .Cursor = Cursors.Hand,
            .ToolTip = toolTip,
            .Name = cmdNaziv
        }

        ' boja teksta se nasledjuje od tastera (prelaz misem ga posvetli)
        Dim txt As New TextBlock With {
            .Text = Naziv,
            .VerticalAlignment = VerticalAlignment.Center,
            .TextWrapping = TextWrapping.Wrap
        }

        ' StackPanel ostaje (moduli u njemu traze TextBlock), uspravan da bi tekst prelazio u novi red
        Dim stack As New StackPanel With {.Orientation = Orientation.Vertical}
        stack.Children.Add(txt)
        Taster.Content = stack

        AddHandler Taster.Click, clickEvent
        Return Taster
    End Function

    ' ===== Zajednicko za trake za unos (sPanel) =====

    ' Podloga trake (ista u svim modulima)
    Public Shared Function BojaTrake() As Brush
        Return New SolidColorBrush(ColorConverter.ConvertFromString("#D6E5EA"))
    End Function

    ' Tanka uspravna linija izmedju grupa tastera; x = levi polozaj u traci
    Public Shared Function DajLiniju(x As Double) As Border
        Dim linija As New Border With {
            .Width = 1,
            .Background = New SolidColorBrush(ColorConverter.ConvertFromString("#FF9FB6C0")),
            .Margin = New Thickness(x, 8, 0, 8),
            .HorizontalAlignment = HorizontalAlignment.Left
        }
        Grid.SetRowSpan(linija, 2)
        Return linija
    End Function

    ' Oznaka "U izradi" za module koji jos nisu zavrseni (narandzasta plocica preko oba reda trake)
    Public Shared Function DajOznakuUIzradi(x As Double) As Border
        Dim sadrzaj As New StackPanel With {.Orientation = Orientation.Vertical}
        sadrzaj.Children.Add(New TextBlock With {
            .Text = Recnik.DajRec("U izradi", Kineski),
            .FontSize = 15,
            .FontWeight = FontWeights.Bold,
            .Foreground = New SolidColorBrush(ColorConverter.ConvertFromString("#FF8A5300"))
        })
        sadrzaj.Children.Add(New TextBlock With {
            .Text = Recnik.DajRec("Modul još nije završen", Kineski),
            .FontSize = 12,
            .Foreground = New SolidColorBrush(ColorConverter.ConvertFromString("#FF8A5300"))
        })
        Dim oznaka As New Border With {
            .Background = New SolidColorBrush(ColorConverter.ConvertFromString("#FFFFE7B8")),
            .BorderBrush = New SolidColorBrush(ColorConverter.ConvertFromString("#FFE0A23A")),
            .BorderThickness = New Thickness(1),
            .CornerRadius = New CornerRadius(8),
            .Padding = New Thickness(12, 5, 12, 5),
            .Margin = New Thickness(x, 0, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Center,
            .Child = sadrzaj
        }
        Grid.SetRowSpan(oznaka, 2)
        Return oznaka
    End Function

    ' Taster koji se vidi, ali jos ne radi (modul u izradi): bled, opis se vidi i preko onemogucenog tastera
    Public Shared Sub Onemoguci(t As Button)
        t.IsEnabled = False
        t.Opacity = 0.4
        ToolTipService.SetShowOnDisabled(t, True)
        t.ToolTip = CStr(t.ToolTip) & " – " & Recnik.DajRec("u izradi", Kineski)
    End Sub

    ' Stavka podmenija koja ima svoj podmeni (npr. grupa izvestaja u Prometu): strelica desno,
    ' › kad je zatvorena, ˅ kad je otvorena - kao u glavnom meniju.
    Public Shared Sub DodajStrelicu(t As Button, otvoren As Boolean)
        Dim sadrzaj = TryCast(t.Content, UIElement)
        If sadrzaj Is Nothing Then Return
        t.Content = Nothing
        Dim d As New DockPanel With {.LastChildFill = True}
        Dim strelica As New TextBlock With {
            .Text = If(otvoren, ChrW(&HE70D), ChrW(&HE76C)),
            .FontFamily = New FontFamily("Segoe MDL2 Assets"),
            .FontSize = 9,
            .Opacity = 0.85,
            .VerticalAlignment = VerticalAlignment.Center,
            .Margin = New Thickness(6, 0, 0, 0)
        }
        DockPanel.SetDock(strelica, Dock.Right)
        d.Children.Add(strelica)
        d.Children.Add(sadrzaj)
        t.Content = d

        ' Ponovni klik na otvorenu stavku sklapa / otvara njenu granu (panel odmah ispod nje),
        ' bez ponovnog ucitavanja - klik se tada ne prosledjuje tasteru.
        If otvoren Then
            AddHandler t.PreviewMouseLeftButtonDown,
                Sub(s, e)
                    Dim roditelj = TryCast(VisualTreeHelper.GetParent(t), Panel)
                    If roditelj Is Nothing Then Return
                    Dim i As Integer = roditelj.Children.IndexOf(t)
                    If i < 0 OrElse i + 1 >= roditelj.Children.Count Then Return
                    Dim grana = TryCast(roditelj.Children(i + 1), Border)
                    If grana Is Nothing OrElse grana.Height = 1 Then Return
                    Dim sklopi As Boolean = (grana.Visibility = Visibility.Visible)
                    grana.Visibility = If(sklopi, Visibility.Collapsed, Visibility.Visible)
                    strelica.Text = If(sklopi, ChrW(&HE76C), ChrW(&HE70D))
                    e.Handled = True
                End Sub
        End If
    End Sub

End Class

