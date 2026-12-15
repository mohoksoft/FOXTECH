Imports System.Globalization
Imports System.Windows
Imports System.Windows.Media
Imports System.Windows.Media.Imaging

Public Class PrinterDrawingHelper

    Private Shared ReadOnly _dpi As Double = VisualTreeHelper.GetDpi(New DrawingVisual()).PixelsPerDip

    ' --- Konverzije ---
    Public Shared Function MmToUnits(mm As Double) As Double
        Return mm * 96.0 / 25.4
    End Function

    Public Shared Function UnitsToMm(units As Double) As Double
        Return units * 25.4 / 96.0
    End Function

    ' --- Crtanje linije u mm ---
    Public Sub DrawLineMM(dc As DrawingContext, x1mm As Double, y1mm As Double, x2mm As Double, y2mm As Double, pen As Pen)
        dc.DrawLine(pen,
                    New Point(MmToUnits(x1mm), MmToUnits(y1mm)),
                    New Point(MmToUnits(x2mm), MmToUnits(y2mm)))
    End Sub

    ' --- Crtanje teksta u mm ---
    'Public Shared Sub DrawTextMM(dc As DrawingContext, text As String, xmm As Double, ymm As Double,
    '                             fontName As String, fontSizePt As Double, brush As Brush, Optional bold As Boolean = False)
    '    Dim typeface As Typeface
    '    If bold Then
    '        typeface = New Typeface(New FontFamily(fontName), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal)
    '    Else
    '        typeface = New Typeface(New FontFamily(fontName), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal)
    '    End If

    '    Dim formatted As New FormattedText(
    '        text,
    '        CultureInfo.CurrentCulture,
    '        FlowDirection.LeftToRight,
    '        typeface,
    '        fontSizePt,
    '        brush,
    '        _dpi)

    '    dc.DrawText(formatted, New Point(MmToUnits(xmm), MmToUnits(ymm)))
    'End Sub
    'Public Sub DrawTextMM(dc As DrawingContext, tekst As String, fontFamily As String, fontSizePt As Double,
    '                  x_mm As Double, y_mm As Double, sirina_teksta_mm As Double,
    '                  pixelsPerDip As Double)
    '    ' Konverzija milimetara u "device independent units" (1/96 inča)
    '    Const mmToInch As Double = 1.0 / 25.4
    '    Const dpi As Double = 96.0
    '    Dim mmToUnits As Double = dpi * mmToInch

    '    Dim x_units As Double = x_mm * mmToUnits
    '    Dim y_units As Double = y_mm * mmToUnits
    '    Dim sirina_units As Double = sirina_teksta_mm * mmToUnits

    '    Dim typeface As New Typeface(New FontFamily(fontFamily), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal)
    '    Dim formattedText As New FormattedText(
    '    tekst,
    '    CultureInfo.CurrentCulture,
    '    FlowDirection.LeftToRight,
    '    typeface,
    '    fontSizePt,
    '    Brushes.Black,
    '    pixelsPerDip
    ')

    '    ' Omogućavamo wrapovanje
    '    formattedText.MaxTextWidth = sirina_units
    '    formattedText.TextAlignment = TextAlignment.Left

    '    dc.DrawText(formattedText, New Point(x_units, y_units))
    'End Sub


    Public Sub DrawTextMM(dc As DrawingContext,
                      tekst As String,
                      fontFamily As String,
                      fontSizePt As Double,
                      x_mm As Double,
                      y_mm As Double,
                      sirina_teksta_mm As Double,
                      align As String,
                      pixelsPerDip As Double)

        ' Konstante za konverziju
        Const mmToInch As Double = 1.0 / 25.4
        Const dpi As Double = 96.0
        Dim mmToUnits As Double = dpi * mmToInch

        ' Konverzija u "device independent units"
        Dim x_units As Double = x_mm * mmToUnits
        Dim y_units As Double = y_mm * mmToUnits
        Dim sirina_units As Double = sirina_teksta_mm * mmToUnits

        ' Font i formatiranje
        Dim typeface As New Typeface(New FontFamily(fontFamily), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal)
        Dim formattedText As New FormattedText(
        tekst,
        CultureInfo.CurrentCulture,
        FlowDirection.LeftToRight,
        typeface,
        fontSizePt,
        Brushes.Black,
        pixelsPerDip
    )

        formattedText.MaxTextWidth = sirina_units

        ' Podešavanje poravnanja i tačke iscrtavanja
        Select Case align.ToLower()
            Case "left"
                formattedText.TextAlignment = TextAlignment.Left
                dc.DrawText(formattedText, New Point(x_units, y_units))

            Case "right"
                formattedText.TextAlignment = TextAlignment.Right
                dc.DrawText(formattedText, New Point(x_units, y_units))

            Case "center"
                formattedText.TextAlignment = TextAlignment.Center
                ' Za centriranje, x_mm je sredina teksta
                dc.DrawText(formattedText, New Point(x_units, y_units))

            Case Else
                ' Podrazumevano levo
                formattedText.TextAlignment = TextAlignment.Left
                dc.DrawText(formattedText, New Point(x_units, y_units))
        End Select
    End Sub


    ' --- Crtanje pravougaonika u mm ---
    Public Shared Sub DrawRectangleMM(dc As DrawingContext, xmm As Double, ymm As Double, widthMm As Double, heightMm As Double, pen As Pen)
        dc.DrawRectangle(Nothing, pen,
                         New Rect(MmToUnits(xmm), MmToUnits(ymm),
                                  MmToUnits(widthMm), MmToUnits(heightMm)))
    End Sub

    ' --- Popunjeni pravougaonik (npr. siva pozadina) ---
    Public Shared Sub FillRectangleMM(dc As DrawingContext, xmm As Double, ymm As Double, widthMm As Double, heightMm As Double, brush As Brush)
        dc.DrawRectangle(brush, Nothing,
                         New Rect(MmToUnits(xmm), MmToUnits(ymm),
                                  MmToUnits(widthMm), MmToUnits(heightMm)))
    End Sub

    ' --- Crtanje slike u mm ---
    Public Shared Sub DrawImageMM(dc As DrawingContext, imagePath As String, xmm As Double, ymm As Double, widthMm As Double, heightMm As Double)
        If Not IO.File.Exists(imagePath) Then Exit Sub

        Dim bitmap As New BitmapImage()
        bitmap.BeginInit()
        bitmap.UriSource = New Uri(imagePath, UriKind.Absolute)
        bitmap.CacheOption = BitmapCacheOption.OnLoad
        bitmap.EndInit()
        bitmap.Freeze()

        Dim rect As New Rect(MmToUnits(xmm), MmToUnits(ymm),
                             MmToUnits(widthMm), MmToUnits(heightMm))

        dc.DrawImage(bitmap, rect)
    End Sub

End Class
