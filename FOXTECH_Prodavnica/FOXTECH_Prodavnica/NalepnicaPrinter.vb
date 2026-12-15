Imports System.Globalization
Imports System.Printing
Imports System.Windows.Markup
Imports ZXing

Public Class NalepnicaPrinter
    Private _labelWidth As Double
    Private _labelHeight As Double
    Private _gap As Double
    Private _labelsPerRow As Integer

    Public Sub New(Optional labelWidthMm As Double = 33,
                   Optional labelHeightMm As Double = 19,
                   Optional gapMm As Double = 2,
                   Optional labelsPerRow As Integer = 3, Optional dGap As Double = 0)
        _labelWidth = MmToDip(labelWidthMm)
        _labelHeight = MmToDip(labelHeightMm)
        _gap = MmToDip(2 + dGap)
        _labelsPerRow = labelsPerRow
    End Sub

    Public Sub PrintLabels(sticker As NalepnicaPrint, count As Integer, Optional prvaNalepnica As Integer = 0)
        Dim doc As New FixedDocument()

        ' veličina stranice: ukupna širina (label + gap) * broj po redu
        Dim pageWidthDip = (_labelWidth * _labelsPerRow) + (_gap * (_labelsPerRow - 1))
        Dim pageHeightDip = _labelHeight

        Dim totalRows As Integer = Math.Ceiling(count / _labelsPerRow)

        For rowIndex As Integer = 0 To totalRows - 1
            Dim pageContent As New PageContent()
            Dim fixedPage As New FixedPage() With {.Width = pageWidthDip, .Height = pageHeightDip}

            For i As Integer = prvaNalepnica To _labelsPerRow - 1
                Dim currentIndex = rowIndex * _labelsPerRow + i
                If currentIndex >= count Then Exit For

                Dim leftOffset = i * (_labelWidth + _gap)
                'Dim labelCanvas As Canvas = CreateLabelCanvas(sticker, vrsta, leftOffset)
                'fixedPage.Children.Add(labelCanvas)
            Next

            CType(pageContent, IAddChild).AddChild(fixedPage)
            doc.Pages.Add(pageContent)
        Next

        Dim pd As New PrintDialog()
        pd.PrintQueue = LocalPrintServer.GetDefaultPrintQueue()
        pd.PrintDocument(doc.DocumentPaginator, "Nalepnice")
    End Sub

    Public Sub PrintLabels(stickeri As List(Of NalepnicaPrint), count As Integer, vrsta As String, Optional prvaNalepnica As Integer = 0)
        Dim doc As New FixedDocument()

        ' veličina stranice: ukupna širina (label + gap) * broj po redu
        Dim pageWidthDip = (_labelWidth * _labelsPerRow) + (_gap * (_labelsPerRow - 1))
        Dim pageHeightDip = _labelHeight

        Dim totalRows As Integer = Math.Ceiling(count / _labelsPerRow) * stickeri.Count
        Dim pageContent As New PageContent()
        Dim fixedPage As New FixedPage() With {.Width = pageWidthDip, .Height = pageHeightDip}

        For s = 0 To stickeri.Count - 1
            For rowIndex As Integer = 0 To totalRows - 1

                For i As Integer = 0 To _labelsPerRow - 1
                    Dim currentIndex = rowIndex * _labelsPerRow + i
                    If currentIndex >= count Then Exit For

                    Dim leftOffset = prvaNalepnica * (_labelWidth + _gap)
                    Dim labelCanvas As Canvas = CreateLabelCanvas(stickeri(s), vrsta, leftOffset)
                    fixedPage.Children.Add(labelCanvas)

                    prvaNalepnica += 1
                    If prvaNalepnica = 3 Then
                        CType(pageContent, IAddChild).AddChild(fixedPage)
                        doc.Pages.Add(pageContent)
                        prvaNalepnica = 0
                        fixedPage = New FixedPage() With {.Width = pageWidthDip, .Height = pageHeightDip}
                        pageContent = New PageContent()
                    End If
                Next

            Next

        Next

        If prvaNalepnica < 3 Then
            CType(pageContent, IAddChild).AddChild(fixedPage)
            doc.Pages.Add(pageContent)
        End If

        Dim pd As New PrintDialog()
        pd.PrintQueue = LocalPrintServer.GetDefaultPrintQueue()
        pd.PrintDocument(doc.DocumentPaginator, "Nalepnice")
    End Sub

    Public Sub PrintLabels(stickeri As Dictionary(Of NalepnicaPrint, Integer), Vrsta As String, Optional prvaNalepnica As Integer = 0, Optional NazivPrintera As String = "")
        Dim doc As New FixedDocument()

        ' veličina stranice: ukupna širina (label + gap) * broj po redu
        Dim pageWidthDip = (_labelWidth * _labelsPerRow) + (_gap * (_labelsPerRow - 1))
        Dim pageHeightDip = _labelHeight
        Dim totalRows As Integer

        For Each s In stickeri
            totalRows += Math.Ceiling(s.Value / _labelsPerRow)
        Next

        Dim pageContent As New PageContent()
        Dim fixedPage As New FixedPage() With {.Width = pageWidthDip, .Height = pageHeightDip}

        For s = 0 To stickeri.Count - 1
            For rowIndex As Integer = 0 To totalRows - 1

                For i As Integer = 0 To _labelsPerRow - 1
                    Dim currentIndex = rowIndex * _labelsPerRow + i
                    If currentIndex >= stickeri.Values(s) Then Exit For

                    Dim leftOffset = prvaNalepnica * (_labelWidth + _gap)
                    Dim labelCanvas As Canvas = CreateLabelCanvas(stickeri.Keys(s), Vrsta, leftOffset)
                    fixedPage.Children.Add(labelCanvas)

                    prvaNalepnica += 1
                    If prvaNalepnica = _labelsPerRow Then
                        CType(pageContent, IAddChild).AddChild(fixedPage)
                        doc.Pages.Add(pageContent)
                        prvaNalepnica = 0
                        fixedPage = New FixedPage() With {.Width = pageWidthDip, .Height = pageHeightDip}
                        pageContent = New PageContent()
                    End If
                Next

            Next

        Next

        If prvaNalepnica < 3 And prvaNalepnica > 0 Then
            CType(pageContent, IAddChild).AddChild(fixedPage)
            doc.Pages.Add(pageContent)
        End If

        If String.IsNullOrEmpty(NazivPrintera) Then
            Dim pd As New PrintDialog()
            pd.PrintQueue = LocalPrintServer.GetDefaultPrintQueue()
            pd.PrintDocument(doc.DocumentPaginator, "Nalepnice")
        Else
            Dim pd As New PrintDialog()

            ' Pronalaženje i dodeljivanje specifičnog štampača dijalogu
            Dim printServer As New LocalPrintServer()
            Dim printQueue As PrintQueue = printServer.GetPrintQueue(NazivPrintera)

            pd.PrintQueue = printQueue
            pd.PrintDocument(doc.DocumentPaginator, "Nalepnice")
        End If

    End Sub

    Private Function AddTextField(canvas As Canvas, polje As Polje, offsetX As Double, offsetY As Double, nalepnicaSirina As Double, align As HorizontalAlignment, Optional MaxSirina As Double = 0) As Double

        If polje Is Nothing OrElse String.IsNullOrWhiteSpace(polje.Tekst) Then Return 0
        Dim sirina As Double

        Dim tb As New TextBlock With {
            .Text = polje.Tekst,
            .FontSize = polje.FontSize,
            .FontWeight = FontWeights.Bold
        }

        tb.Measure(New Size(Double.PositiveInfinity, Double.PositiveInfinity))
        tb.Arrange(New Rect(tb.DesiredSize))
        Dim textWidthDip As Double

        If MaxSirina > 0 Then
            textWidthDip = MaxSirina
        Else
            textWidthDip = tb.DesiredSize.Width
        End If

        sirina = textWidthDip

        Dim xDip As Double

        If align = HorizontalAlignment.Right Then
            Dim rightEdgeDip = polje.X + offsetX
            xDip = rightEdgeDip - textWidthDip
        Else
            xDip = polje.X + offsetX
        End If

        Dim yDip = polje.Y + offsetY

        Canvas.SetLeft(tb, xDip)
        Canvas.SetTop(tb, yDip)
        canvas.Children.Add(tb)

        Return sirina
    End Function

    ' Poboljšana konverzija iz Bitmap u BitmapImage
    Private Function BitmapToBitmapImage(bitmap As System.Drawing.Bitmap) As BitmapImage
        Using memory As New System.IO.MemoryStream()
            bitmap.Save(memory, System.Drawing.Imaging.ImageFormat.Png)
            memory.Position = 0

            Dim bitmapImage As New BitmapImage()
            bitmapImage.BeginInit()
            bitmapImage.StreamSource = memory
            bitmapImage.CacheOption = BitmapCacheOption.OnLoad
            bitmapImage.EndInit()
            bitmapImage.Freeze()

            Return bitmapImage
        End Using
    End Function

    Private Sub AddBarcode3(canvas As Canvas, polje As Polje, offsetXmm As Double, offsetYmm As Double, vrsta As String, Optional sirinaBC As Integer = 270, Optional visinaBC As Integer = 80)
        If polje Is Nothing OrElse String.IsNullOrWhiteSpace(polje.Tekst) Then Return

        Dim writer As New BarcodeWriter()
        writer.Format = BarcodeFormat.CODE_128
        'sirinaBC = polje.Tekst.Length * 14
        Dim sirinaBCB As Integer = polje.Tekst.Length * 14
        ' Povećaj rezoluciju za fiksne dimenzije
        Dim targetWidth As Integer = sirinaBCB
        Dim targetHeight As Integer = visinaBC

        writer.Options = New ZXing.Common.EncodingOptions With {
            .Width = targetWidth,
            .Height = targetHeight,
            .NoPadding = True,
            .Margin = 0,
            .PureBarcode = True
        }

        Try
            Dim bitmap = writer.Write(polje.Tekst)

            ' Kreiraj Border za fiksne dimenzije
            Dim border As New Border()
            If vrsta = "A" Or vrsta = "C" Then
                'border.Width = MmToDip(27)
                'border.Height = MmToDip(8)
                border.Width = sirinaBC
                border.Height = visinaBC
            Else
                border.Width = sirinaBCB / 1.875
                border.Height = visinaBC / 1.5
            End If

            border.Background = Brushes.White
            border.Padding = New Thickness(0)
            'border.BorderThickness = New Thickness(1)
            border.Child = New Image() With {
            .Source = BitmapToBitmapImage(bitmap),
            .Stretch = Stretch.Fill
        }

            Canvas.SetLeft(border, polje.X + offsetXmm)
            Canvas.SetTop(border, polje.Y + offsetYmm)
            canvas.Children.Add(border)

        Catch ex As Exception
            ' Fallback - prikaži tekst umesto barcode-a
            Dim txtBlock As New TextBlock() With {
            .Text = polje.Tekst,
            .FontSize = 8
        }
            Canvas.SetLeft(txtBlock, polje.X + offsetXmm)
            Canvas.SetTop(txtBlock, polje.Y + offsetYmm)
            canvas.Children.Add(txtBlock)
        End Try
    End Sub

    ' QR kod (kvadrat) na sredini nalepnice, sa 1 mm praznog prostora do ivice
    Private Sub AddQRCode(canvas As Canvas, polje As Polje, offsetX As Double, offsetY As Double)
        If polje Is Nothing OrElse String.IsNullOrWhiteSpace(polje.Tekst) Then Return

        Dim strana As Double = Math.Min(_labelWidth, _labelHeight) - MmToDip(2)
        If strana <= 0 Then Return

        Dim writer As New BarcodeWriter With {
            .Format = BarcodeFormat.QR_CODE,
            .Options = New ZXing.QrCode.QrCodeEncodingOptions With {
                .Width = 300,
                .Height = 300,
                .Margin = 0,
                .ErrorCorrection = ZXing.QrCode.Internal.ErrorCorrectionLevel.M
            }
        }

        Dim img As New Image With {
            .Source = BitmapToBitmapImage(writer.Write(polje.Tekst)),
            .Width = strana,
            .Height = strana,
            .Stretch = Stretch.Uniform
        }
        ' ostre ivice modula pri skaliranju
        RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.NearestNeighbor)

        Canvas.SetLeft(img, offsetX + (_labelWidth - strana) / 2)
        Canvas.SetTop(img, offsetY + (_labelHeight - strana) / 2)
        canvas.Children.Add(img)
    End Sub

    Public Function GeneratePreview(sticker As NalepnicaPrint, count As Integer) As ScrollViewer
        ' veličina stranice: ukupna širina (label + gap) * broj po redu
        Dim totalWidthMm = (_labelWidth * _labelsPerRow) + (_gap * (_labelsPerRow - 1))
        Dim totalHeightMm = _labelHeight * Math.Ceiling(count / _labelsPerRow)

        Dim totalWidthDip = totalWidthMm
        Dim totalHeightDip = totalHeightMm

        ' parent canvas
        Dim parentCanvas As New Canvas With {
        .Width = totalWidthDip,
        .Height = totalHeightDip,
        .Background = Brushes.White
    }

        Dim totalRows As Integer = Math.Ceiling(count / _labelsPerRow)

        For rowIndex As Integer = 0 To totalRows - 1
            For i As Integer = 0 To _labelsPerRow - 1
                Dim currentIndex = rowIndex * _labelsPerRow + i
                If currentIndex >= count Then Exit For

                Dim leftOffset = i * (_labelWidth + _gap)
                Dim topOffset = rowIndex * _labelHeight

                Dim labelCanvas As Canvas = CreateLabelCanvas(sticker, leftOffset, topOffset)
                parentCanvas.Children.Add(labelCanvas)
            Next
        Next

        Dim scroll As New ScrollViewer With {
        .HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
        .VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        .Content = parentCanvas
    }

        Return scroll
    End Function

    ' Overload CreateLabelCanvas – sada sa topOffset
    Private Function CreateLabelCanvas(sticker As NalepnicaPrint, vrsta As String, offsetX As Double, Optional offsetY As Double = 0) As Canvas
        Dim canvas As New Canvas With {
            .Width = _labelWidth,
            .Height = _labelHeight
        }
        Canvas.SetLeft(canvas, offsetX)
        Canvas.SetTop(canvas, offsetY)

        Select Case vrsta
            Case "QR"
                ' samo QR kod sa sifrom artikla, na sredini nalepnice
                AddQRCode(canvas, sticker.Sifra, offsetX, offsetY)
            Case "A"
                Dim sirina = AddTextField2(canvas, sticker.Lokacija, offsetX, offsetY, _labelWidth, sticker.Lokacija.Poravnanje)

                AddTextField2(canvas, sticker.Naziv, offsetX, offsetY, _labelWidth, sticker.Naziv.Poravnanje, MmToDip(SirinaNalepnice_mm) - (sirina + GapNazivSrpskiLokacija))

                AddTextField2(canvas, sticker.BCTekst, offsetX, offsetY, _labelWidth, sticker.BCTekst.Poravnanje)
                AddTextField2(canvas, sticker.Valuta, offsetX, offsetY, _labelWidth, sticker.Valuta.Poravnanje)
                sirina = AddTextField2(canvas, sticker.Cena, offsetX, offsetY, _labelWidth, sticker.Cena.Poravnanje)
                AddTextField2(canvas, sticker.NazivKineski, offsetX, offsetY, _labelWidth, sticker.NazivKineski.Poravnanje, MmToDip(SirinaNalepnice_mm) - (sirina + GapNazivKineskiCena))
                ' dodaj barcode
                AddBarcode3(canvas, sticker.BarCode, offsetX, offsetY, vrsta, sticker.BarCode.Sirina, sticker.BarCode.Visina)
                If NalepnicaDatum Then AddTextField2(canvas, sticker.Datum, offsetX, offsetY, _labelWidth, sticker.Datum.Poravnanje)
            Case "B"
                Dim sirina = AddTextField2(canvas, sticker.Lokacija, offsetX, offsetY, _labelWidth, sticker.Lokacija.Poravnanje)

                AddTextField2(canvas, sticker.Naziv, offsetX, offsetY, _labelWidth, sticker.Naziv.Poravnanje)

                AddTextField2(canvas, sticker.BCTekst, offsetX, offsetY, _labelWidth, sticker.BCTekst.Poravnanje)
                AddTextField2(canvas, sticker.Valuta, offsetX, offsetY, _labelWidth, sticker.Valuta.Poravnanje)
                sirina = AddTextField2(canvas, sticker.Cena, offsetX, offsetY, _labelWidth, sticker.Cena.Poravnanje)
                AddTextField2(canvas, sticker.NazivKineski, offsetX, offsetY, _labelWidth, sticker.NazivKineski.Poravnanje)
                AddTextField2(canvas, sticker.Datum, offsetX, offsetY, _labelWidth, sticker.Datum.Poravnanje)
                AddTextField2(canvas, sticker.Sifra, offsetX, offsetY, _labelWidth, sticker.Sifra.Poravnanje)
                ' dodaj barcode
                AddBarcode3(canvas, sticker.BarCode, offsetX, offsetY, vrsta, sticker.BarCode.Sirina, sticker.BarCode.Visina)
            Case "C"
                Dim sirina = AddTextField2(canvas, sticker.Lokacija, offsetX, offsetY, _labelWidth, sticker.Lokacija.Poravnanje)

                AddTextField2(canvas, sticker.Naziv, offsetX, offsetY, _labelWidth, sticker.Naziv.Poravnanje, MmToDip(SirinaNalepnice_mm_C))

                AddTextField2(canvas, sticker.BCTekst, offsetX, offsetY, _labelWidth, sticker.BCTekst.Poravnanje)
                AddTextField2(canvas, sticker.Valuta, offsetX, offsetY, _labelWidth, sticker.Valuta.Poravnanje)
                sirina = AddTextField2(canvas, sticker.Cena, offsetX, offsetY, _labelWidth, sticker.Cena.Poravnanje)
                AddTextField2(canvas, sticker.NazivKineski, offsetX, offsetY, _labelWidth, sticker.NazivKineski.Poravnanje, MmToDip(SirinaNalepnice_mm_C) - (sirina + GapNazivKineskiCena))
                AddTextField2(canvas, sticker.Sifra, offsetX, offsetY, _labelWidth, sticker.Sifra.Poravnanje)
                ' dodaj barcode
                AddBarcode3(canvas, sticker.BarCode, offsetX, offsetY, vrsta, sticker.BarCode.Sirina, sticker.BarCode.Visina)
                If NalepnicaDatum Then AddTextField2(canvas, sticker.Datum, offsetX, offsetY, _labelWidth, sticker.Datum.Poravnanje)
        End Select



        Return canvas
    End Function

    Private Function AddTextField2(canvas As Canvas,
                              polje As Polje,
                              offsetX As Double,
                              offsetY As Double,
                              nalepnicaSirina As Double,
                              align As HorizontalAlignment,
                              Optional MaxSirina As Double = 0,
                              Optional sirinaNalepnice_mm_C As Integer = Nothing) As Double

        If polje Is Nothing OrElse String.IsNullOrWhiteSpace(polje.Tekst) Then Return 0

        Dim tb As New TextBlock With {
            .Text = polje.Tekst,
            .FontSize = polje.FontSize,
            .FontWeight = FontWeights.Bold,
            .TextTrimming = TextTrimming.CharacterEllipsis,
            .TextWrapping = TextWrapping.NoWrap
        }

        Dim textWidthDip As Double = IzmeriDuzinuTeksta(tb).Width

        Dim maxWidthDip As Double = If(MaxSirina > 0, MaxSirina, Double.MaxValue)
        If textWidthDip > maxWidthDip Then textWidthDip = maxWidthDip
        tb.Width = maxWidthDip

        Dim xDip As Double
        Dim yDip As Double = polje.Y + offsetY

        If align = HorizontalAlignment.Right Then
            Dim rightEdgeDip = polje.X + offsetX
            xDip = rightEdgeDip - textWidthDip
        Else
            xDip = polje.X + offsetX
        End If

        Canvas.SetLeft(tb, xDip)
        Canvas.SetTop(tb, yDip)
        canvas.Children.Add(tb)

        Return textWidthDip ' stvarna širina u DIP
    End Function

    Private Function IzmeriDuzinuTeksta(textBlock As TextBlock) As Size
        If String.IsNullOrEmpty(textBlock.Text) Then
            Return New Size(0, 0)
        End If

        Dim formattedText As New FormattedText(
            textBlock.Text,
            System.Globalization.CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            New Typeface(textBlock.FontFamily, textBlock.FontStyle, textBlock.FontWeight, textBlock.FontStretch),
            textBlock.FontSize,
            textBlock.Foreground,
            New NumberSubstitution(),
            VisualTreeHelper.GetDpi(textBlock).PixelsPerDip)

        Return New Size(formattedText.Width, formattedText.Height)
    End Function
End Class
