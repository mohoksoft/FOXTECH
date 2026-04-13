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


        ' Add to a container, like a Grid
        Return Taster ' Replace MyGrid with your actual layout element

    End Function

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
    Public Function DajTasterVeci(cmdNaziv As String, Naziv As String, toolTip As String, Slicica As String,
                              clickEvent As RoutedEventHandler, vertLoc As Double) As Button
        ' Create the button
        Dim Taster As New Button With {
            .Width = 161,
            .Height = 48,
            .Margin = New Thickness(10, vertLoc, 0, 0),
            .Background = CType((New BrushConverter()).ConvertFrom("#FF4F6D7A"), Brush),
            .Foreground = Brushes.White,
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Cursor = Cursors.Hand,
            .ToolTip = toolTip,
            .Name = cmdNaziv
        }

        ' Assign the style from resources
        Application.Current.MainWindow = New MainWindow()
        Taster.Style = CType(Application.Current.MainWindow.FindResource("RoundedButtonStyle"), Style)
        Application.Current.MainWindow.Close()

        ' Create the image
        Dim img As New System.Windows.Controls.Image With {
            .Source = New BitmapImage(New Uri(Slicica)),
            .Width = 32,
            .Height = 32,
            .HorizontalAlignment = HorizontalAlignment.Left
        }

        ' Create the text
        Dim txt As New TextBlock With {
            .Text = Naziv,
            .Foreground = Brushes.White,
            .Margin = New Thickness(10, 0, 0, 0),
            .FontSize = 16,
            .VerticalAlignment = VerticalAlignment.Center,
            .HorizontalAlignment = HorizontalAlignment.Center,
            .Width = 110
        }

        ' Combine in a StackPanel
        Dim stack As New StackPanel With {
            .Orientation = Orientation.Horizontal,
            .HorizontalAlignment = HorizontalAlignment.Center,
            .Width = 132
        }

        stack.Children.Add(img)
        stack.Children.Add(txt)

        ' Add to button content
        Taster.Content = stack

        ' Wire up the click event
        AddHandler Taster.Click, clickEvent

        Return Taster
    End Function

End Class

