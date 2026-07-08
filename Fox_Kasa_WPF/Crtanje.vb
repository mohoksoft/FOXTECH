Imports System.Collections.ObjectModel
Imports System.ComponentModel.DataAnnotations
Imports System.Data
Imports System.Windows.Forms.AxHost
Imports System.Windows.Forms.VisualStyles
Imports PdfSharp.Drawing
Imports PdfSharp.Pdf
Imports PdfSharp.Pdf.Content.Objects

Public Class Crtanje
    Public Property jpegSamplePath As String
    Public Property gifSamplePath As String
    Public Property pngSamplePath As String
    Public Property tiffSamplePath As String
    Public Property pdfSamplePath As String
    Public Property backColor As XColor
    Public Property shadowColor As XColor
    Public Property borderPen As XPen
    Public Property borderWidth As Double
    Public Property state As XGraphicsState

    Private Shared s_document As PdfDocument = New PdfDocument()





    Private Sub DrawLine(gfx As XGraphics, number As Integer)
        Me.BeginBox(gfx, number, "DrawLine")

        gfx.DrawLine(XPens.DarkGreen, 0, 0, 250, 0)

        gfx.DrawLine(XPens.Gold, 15, 7, 230, 15)

        Dim pen As XPen = New XPen(XColors.Navy, 1)
        gfx.DrawLine(pen, 0, 20, 250, 20)

        pen = New XPen(XColors.Firebrick, 6)
        pen.DashStyle = XDashStyle.Dash
        gfx.DrawLine(pen, 0, 40, 250, 40)
        pen.Width = 7.3
        pen.DashStyle = XDashStyle.DashDotDot
        gfx.DrawLine(pen, 0, 60, 250, 60)

        pen = New XPen(XColors.Goldenrod, 10)
        pen.LineCap = XLineCap.Flat
        gfx.DrawLine(pen, 10, 90, 240, 90)
        gfx.DrawLine(XPens.Black, 10, 90, 240, 90)

        pen = New XPen(XColors.Goldenrod, 10)
        pen.LineCap = XLineCap.Square
        gfx.DrawLine(pen, 10, 110, 240, 110)
        gfx.DrawLine(XPens.Black, 10, 110, 240, 110)

        pen = New XPen(XColors.Goldenrod, 10)
        pen.LineCap = XLineCap.Round
        gfx.DrawLine(pen, 10, 130, 240, 130)
        gfx.DrawLine(XPens.Black, 10, 130, 240, 130)

        Me.EndBox(gfx)
    End Sub

    Public Sub Linija(gfx As XGraphics, StartnaPozicija As XPoint, Duzina As Integer, Boja As XColor, Optional Debljina As Double = 0.1)
        Dim xpen As XPen = New XPen(Boja)
        xpen.Width = Debljina
        gfx.DrawLine(xpen, StartnaPozicija, New XPoint(Duzina, StartnaPozicija.Y))
    End Sub

    Public Function TekstWrap(gfx As XGraphics, StartnaPozicija As XPoint, Tekst As String, Font As XFont, Boja As XBrush, WrapDuzina As Integer) As Integer
        Dim PoslednjaPozicija As Integer = StartnaPozicija.Y
        Dim YOffset As Double = 0

        If Tekst.Length > WrapDuzina Then
            Dim nPetlja As Integer = Math.Ceiling(Tekst.Length / WrapDuzina)
            For n = 0 To nPetlja - 1
                Dim deo = Mid(Tekst, n * WrapDuzina + 1, WrapDuzina)
                gfx.DrawString(deo, Font, Boja, StartnaPozicija)
                If n < nPetlja - 1 Then
                    StartnaPozicija.Y += (Font.Height * (n + 1)) + (Font.Height / 10)
                    YOffset += (Font.Height * (n + 1)) + (Font.Height / 10)
                End If

            Next
            PoslednjaPozicija = StartnaPozicija.Y
        Else
            gfx.DrawString(Tekst, Font, Boja, StartnaPozicija)
        End If

        Return YOffset
    End Function

    'Public Sub DrawPage(page As PdfPage)
    '    Dim gfx As XGraphics = XGraphics.FromPdfPage(page)

    '    Me.DrawTitle(page, gfx, "Lines & Curves")

    '    Me.DrawLine(gfx, 1)
    '    Me.DrawLines(gfx, 2)
    '    Me.DrawBezier(gfx, 3)
    '    Me.DrawBeziers(gfx, 4)
    '    Me.DrawCurve(gfx, 5)
    '    Me.DrawArc(gfx, 6)
    'End Sub

    Private Sub DrawLines(gfx As XGraphics, number As Integer)
        Me.BeginBox(gfx, number, "DrawLines")

        Dim pen As XPen = New XPen(XColors.DarkSeaGreen, 6)
        pen.LineCap = XLineCap.Round
        pen.LineJoin = XLineJoin.Bevel
        Dim points As XPoint() = New XPoint() {New XPoint(20, 30), New XPoint(60, 120), New XPoint(90, 20), New XPoint(170, 90), New XPoint(230, 40)}
        gfx.DrawLines(pen, points)

        Me.EndBox(gfx)
    End Sub

    Private Sub DrawBezier(gfx As XGraphics, number As Integer)
        Me.BeginBox(gfx, number, "DrawBezier")

        gfx.DrawBezier(New XPen(XColors.DarkRed, 5), 20, 110, 40, 10, 170, 90, 230, 20)

        Me.EndBox(gfx)
    End Sub

    Private Sub DrawBeziers(gfx As XGraphics, number As Integer)
        Me.BeginBox(gfx, number, "DrawBeziers")

        Dim points As XPoint() = New XPoint() {New XPoint(20, 30), New XPoint(40, 120), New XPoint(80, 20), New XPoint(110, 90), New XPoint(180, 40), New XPoint(210, 40), New XPoint(220, 80)}
        Dim pen As XPen = New XPen(XColors.Firebrick, 4)
        gfx.DrawBeziers(pen, points)

        Me.EndBox(gfx)
    End Sub

    Private Sub DrawCurve(gfx As XGraphics, number As Integer)
        Me.BeginBox(gfx, number, "DrawCurve")

        Dim points As XPoint() = New XPoint() {New XPoint(20, 30), New XPoint(60, 120), New XPoint(90, 20), New XPoint(170, 90), New XPoint(230, 40)}
        Dim pen As XPen = New XPen(XColors.RoyalBlue, 3.5)
        gfx.DrawCurve(pen, points, 1)

        Me.EndBox(gfx)
    End Sub

    Private Sub DrawArc(gfx As XGraphics, number As Integer)
        Me.BeginBox(gfx, number, "DrawArc")

        Dim pen As XPen = New XPen(XColors.Plum, 4.7)
        gfx.DrawArc(pen, 0, 0, 250, 140, 190, 200)

        Me.EndBox(gfx)
    End Sub

    'Public Sub DrawPageGeo(page As PdfPage)
    '    Dim gfx As XGraphics = XGraphics.FromPdfPage(page)

    '    Me.DrawTitle(page, gfx, "Shapes")

    '    Me.DrawRectangle(gfx, 1)
    '    Me.DrawRoundedRectangle(gfx, 2)
    '    Me.DrawEllipse(gfx, 3)
    '    Me.DrawPolygon(gfx, 4)
    '    Me.DrawPie(gfx, 5)
    '    Me.DrawClosedCurve(gfx, 6)
    'End Sub

    Private Sub DrawRectangle(gfx As XGraphics, number As Integer)
        Me.BeginBox(gfx, number, "DrawRectangle")

        Dim pen As XPen = New XPen(XColors.Navy, Math.PI)

        gfx.DrawRectangle(pen, 10, 0, 100, 60)
        gfx.DrawRectangle(XBrushes.DarkOrange, 130, 0, 100, 60)
        gfx.DrawRectangle(pen, XBrushes.DarkOrange, 10, 80, 100, 60)
        gfx.DrawRectangle(pen, XBrushes.DarkOrange, 150, 80, 60, 60)

        Me.EndBox(gfx)
    End Sub

    Private Sub DrawRoundedRectangle(gfx As XGraphics, number As Integer)
        Me.BeginBox(gfx, number, "DrawRoundedRectangle")

        Dim pen As XPen = New XPen(XColors.RoyalBlue, Math.PI)

        gfx.DrawRoundedRectangle(pen, 10, 0, 100, 60, 30, 20)
        gfx.DrawRoundedRectangle(XBrushes.Orange, 130, 0, 100, 60, 30, 20)
        gfx.DrawRoundedRectangle(pen, XBrushes.Orange, 10, 80, 100, 60, 30, 20)
        gfx.DrawRoundedRectangle(pen, XBrushes.Orange, 150, 80, 60, 60, 20, 20)

        Me.EndBox(gfx)
    End Sub

    Private Sub DrawEllipse(gfx As XGraphics, number As Integer)
        Me.BeginBox(gfx, number, "DrawEllipse")

        Dim pen As XPen = New XPen(XColors.DarkBlue, 2.5)

        gfx.DrawEllipse(pen, 10, 0, 100, 60)
        gfx.DrawEllipse(XBrushes.Goldenrod, 130, 0, 100, 60)
        gfx.DrawEllipse(pen, XBrushes.Goldenrod, 10, 80, 100, 60)
        gfx.DrawEllipse(pen, XBrushes.Goldenrod, 150, 80, 60, 60)

        Me.EndBox(gfx)
    End Sub

    Private Sub DrawPolygon(gfx As XGraphics, number As Integer)
        Me.BeginBox(gfx, number, "DrawPolygon")

        Dim pen As XPen = New XPen(XColors.DarkBlue, 2.5)

        'gfx.DrawPolygon(pen, XBrushes.LightCoral, GetPentagram(50, new XPoint(60, 70)), XFillMode.Winding);
        'gfx.DrawPolygon(pen, XBrushes.LightCoral, GetPentagram(50, new XPoint(180, 70)), XFillMode.Alternate);

        Me.EndBox(gfx)
    End Sub

    Private Sub DrawPie(gfx As XGraphics, number As Integer)
        Me.BeginBox(gfx, number, "DrawPie")

        Dim pen As XPen = New XPen(XColors.DarkBlue, 2.5)

        gfx.DrawPie(pen, 10, 0, 100, 90, -120, 75)
        gfx.DrawPie(XBrushes.Gold, 130, 0, 100, 90, -160, 150)
        gfx.DrawPie(pen, XBrushes.Gold, 10, 50, 100, 90, 80, 70)
        gfx.DrawPie(pen, XBrushes.Gold, 150, 80, 60, 60, 35, 290)

        Me.EndBox(gfx)
    End Sub

    Private Sub DrawClosedCurve(gfx As XGraphics, number As Integer)
        Me.BeginBox(gfx, number, "DrawClosedCurve")

        Dim pen As XPen = New XPen(XColors.DarkBlue, 2.5)
        gfx.DrawClosedCurve(pen, XBrushes.SkyBlue, New XPoint() {New XPoint(10, 120), New XPoint(80, 30), New XPoint(220, 20), New XPoint(170, 110), New XPoint(100, 90)}, XFillMode.Winding, 0.7)

        Me.EndBox(gfx)
    End Sub

    'Public Sub DrawPagePath(page As PdfPage)
    '    Dim gfx As XGraphics = XGraphics.FromPdfPage(page)

    '    Me.DrawTitle(page, gfx, "Paths")

    '    Me.DrawPathOpen(gfx, 1)
    '    Me.DrawPathClosed(gfx, 2)
    '    Me.DrawPathAlternateAndWinding(gfx, 3)
    '    Me.DrawGlyphs(gfx, 5)
    '    Me.DrawClipPath(gfx, 6)
    'End Sub

    Private Sub DrawPathOpen(gfx As XGraphics, number As Integer)
        Me.BeginBox(gfx, number, "DrawPath (open)")

        Dim pen As XPen = New XPen(XColors.Navy, Math.PI)
        pen.DashStyle = XDashStyle.Dash

        Dim path As XGraphicsPath = New XGraphicsPath()
        path.AddLine(10, 120, 50, 60)
        path.AddArc(50, 20, 110, 80, 180, 180)
        path.AddLine(160, 60, 220, 100)
        gfx.DrawPath(pen, path)

        Me.EndBox(gfx)
    End Sub

    Private Sub DrawPathClosed(gfx As XGraphics, number As Integer)
        Me.BeginBox(gfx, number, "DrawPath (closed)")

        Dim pen As XPen = New XPen(XColors.Navy, Math.PI)
        pen.DashStyle = XDashStyle.Dash

        Dim path As XGraphicsPath = New XGraphicsPath()
        path.AddLine(10, 120, 50, 60)
        path.AddArc(50, 20, 110, 80, 180, 180)
        path.AddLine(160, 60, 220, 100)
        path.CloseFigure()
        gfx.DrawPath(pen, path)

        Me.EndBox(gfx)
    End Sub

    Private Sub DrawPathAlternateAndWinding(gfx As XGraphics, number As Integer)
        Me.BeginBox(gfx, number, "DrawPath (alternate / winding)")

        Dim pen As XPen = New XPen(XColors.Navy, 2.5)

        ' Alternate fill mode
        Dim path As XGraphicsPath = New XGraphicsPath()
        path.FillMode = XFillMode.Alternate
        path.AddLine(10, 130, 10, 40)
        path.AddBeziers(New XPoint() {New XPoint(10, 40), New XPoint(30, 0), New XPoint(40, 20), New XPoint(60, 40), New XPoint(80, 60), New XPoint(100, 60), New XPoint(120, 40)})
        path.AddLine(120, 40, 120, 130)
        path.CloseFigure()
        path.AddEllipse(40, 80, 50, 40)
        gfx.DrawPath(pen, XBrushes.DarkOrange, path)

        ' Winding fill mode
        path = New XGraphicsPath()
        path.FillMode = XFillMode.Winding
        path.AddLine(130, 130, 130, 40)
        path.AddBeziers(New XPoint() {New XPoint(130, 40), New XPoint(150, 0), New XPoint(160, 20), New XPoint(180, 40), New XPoint(200, 60), New XPoint(220, 60), New XPoint(240, 40)})
        path.AddLine(240, 40, 240, 130)
        path.CloseFigure()
        path.AddEllipse(160, 80, 50, 40)
        gfx.DrawPath(pen, XBrushes.DarkOrange, path)

        Me.EndBox(gfx)
    End Sub

    Private Sub DrawGlyphs(gfx As XGraphics, number As Integer)
        Me.BeginBox(gfx, number, "Draw Glyphs")

        Dim path As XGraphicsPath = New XGraphicsPath()
        path.AddString("Hello!", New XFontFamily("Times New Roman"), XFontStyleEx.Bold, 100, New XRect(0, 0, 250, 140), XStringFormats.Center)

        gfx.DrawPath(New XPen(XColors.Purple, 2.3), XBrushes.DarkOrchid, path)

        Me.EndBox(gfx)
    End Sub

    Private Sub DrawClipPath(gfx As XGraphics, number As Integer)
        Me.BeginBox(gfx, number, "Clip through Path")

        Dim path As XGraphicsPath = New XGraphicsPath()
        path.AddString("Clip!", New XFontFamily("Verdana"), XFontStyleEx.Bold, 90, New XRect(0, 0, 250, 140), XStringFormats.Center)

        gfx.IntersectClip(path)

        ' Draw a beam of dotted lines
        Dim pen As XPen = XPens.DarkRed.Clone()
        pen.DashStyle = XDashStyle.Dot
        Dim r As Double = 0

        While r <= 90
            gfx.DrawLine(pen, 0, 0, 250 * Math.Cos(r / 90 * Math.PI), 250 * Math.Sin(r / 90 * Math.PI))
            r += 0.5
        End While

        Me.EndBox(gfx)
    End Sub

    Public Sub DrawPageText(page As PdfPage)
        Dim gfx As XGraphics = XGraphics.FromPdfPage(page)

        Me.DrawTitle(page, gfx, "Text")

        Me.DrawText(gfx, 1)
        Me.DrawTextAlignment(gfx, 2)
        Me.MeasureText(gfx, 3)
    End Sub

    Private Sub DrawText(gfx As XGraphics, number As Integer)
        Me.BeginBox(gfx, number, "Text Styles")

        Const facename = "Times New Roman"

        'XPdfFontOptions options = new XPdfFontOptions(PdfFontEncoding.Unicode, PdfFontEmbedding.Always);
        Dim options As XPdfFontOptions = New XPdfFontOptions(PdfFontEncoding.WinAnsi)

        Dim fontRegular As XFont = New XFont(facename, 20, XFontStyleEx.Regular, options)
        Dim fontBold As XFont = New XFont(facename, 20, XFontStyleEx.Bold, options)
        Dim fontItalic As XFont = New XFont(facename, 20, XFontStyleEx.Italic, options)
        Dim fontBoldItalic As XFont = New XFont(facename, 20, XFontStyleEx.BoldItalic, options)

        ' The default alignment is baseline left (that differs from GDI+)
        gfx.DrawString("Times (regular)", fontRegular, XBrushes.DarkSlateGray, 0, 30)
        gfx.DrawString("Times (bold)", fontBold, XBrushes.DarkSlateGray, 0, 65)
        gfx.DrawString("Times (italic)", fontItalic, XBrushes.DarkSlateGray, 0, 100)
        gfx.DrawString("Times (bold italic)", fontBoldItalic, XBrushes.DarkSlateGray, 0, 135)

        Me.EndBox(gfx)
    End Sub

    Private Sub DrawTextAlignment(gfx As XGraphics, number As Integer)
        Me.BeginBox(gfx, number, "Text Alignment")
        Dim rect As XRect = New XRect(0, 0, 250, 140)

        Dim font As XFont = New XFont("Verdana", 10)
        Dim brush As XBrush = XBrushes.Purple
        Dim format As XStringFormat = New XStringFormat()

        gfx.DrawRectangle(XPens.YellowGreen, rect)
        gfx.DrawLine(XPens.YellowGreen, rect.Width / 2, 0, rect.Width / 2, rect.Height)
        gfx.DrawLine(XPens.YellowGreen, 0, rect.Height / 2, rect.Width, rect.Height / 2)

        gfx.DrawString("TopLeft", font, brush, rect, format)

        format.Alignment = XStringAlignment.Center
        gfx.DrawString("TopCenter", font, brush, rect, format)

        format.Alignment = XStringAlignment.Far
        gfx.DrawString("TopRight", font, brush, rect, format)

        format.LineAlignment = XLineAlignment.Center
        format.Alignment = XStringAlignment.Near
        gfx.DrawString("CenterLeft", font, brush, rect, format)

        format.Alignment = XStringAlignment.Center
        gfx.DrawString("Center", font, brush, rect, format)

        format.Alignment = XStringAlignment.Far
        gfx.DrawString("CenterRight", font, brush, rect, format)

        format.LineAlignment = XLineAlignment.Far
        format.Alignment = XStringAlignment.Near
        gfx.DrawString("BottomLeft", font, brush, rect, format)

        format.Alignment = XStringAlignment.Center
        gfx.DrawString("BottomCenter", font, brush, rect, format)

        format.Alignment = XStringAlignment.Far
        gfx.DrawString("BottomRight", font, brush, rect, format)

        Me.EndBox(gfx)
    End Sub

    Private Sub MeasureText(gfx As XGraphics, number As Integer)
        Me.BeginBox(gfx, number, "Measure Text")

        Const style As XFontStyleEx = XFontStyleEx.Regular
        Dim font As XFont = New XFont("Times New Roman", 95, style)

        Const text = "Hallo"
        Const x As Double = 20, y As Double = 100
        Dim size As XSize = gfx.MeasureString(text, font)

        Dim lineSpace As Double = font.GetHeight()
        Dim cellSpace As Integer = font.FontFamily.GetLineSpacing(style)
        Dim cellAscent As Integer = font.FontFamily.GetCellAscent(style)
        Dim cellDescent As Integer = font.FontFamily.GetCellDescent(style)
        Dim cellLeading = cellSpace - cellAscent - cellDescent

        ' Get effective ascent
        Dim ascent = lineSpace * cellAscent / cellSpace
        gfx.DrawRectangle(XBrushes.Bisque, x, y - ascent, size.Width, ascent)

        ' Get effective descent
        Dim descent = lineSpace * cellDescent / cellSpace
        gfx.DrawRectangle(XBrushes.LightGreen, x, y, size.Width, descent)

        ' Get effective leading
        Dim leading = lineSpace * cellLeading / cellSpace
        gfx.DrawRectangle(XBrushes.Yellow, x, y + descent, size.Width, leading)

        ' Draw text half transparent
        Dim color As XColor = XColors.DarkSlateBlue
        color.A = 0.6
        gfx.DrawString(text, font, New XSolidBrush(color), x, y)

        Me.EndBox(gfx)
    End Sub

    Public Sub DrawPageImage(page As PdfPage)
        Dim gfx As XGraphics = XGraphics.FromPdfPage(page)

        'DrawTitle(page, gfx, "Images");

        Me.DrawImage(gfx, 1)
        Me.DrawImageScaled(gfx, 2)
        Me.DrawImageRotated(gfx, 3)
        Me.DrawImageSheared(gfx, 4)
        'DrawGif(gfx, 5);
        Me.DrawPng(gfx, 6)
        'DrawTiff(gfx, 7);
        'DrawFormXObject(gfx, 8);
    End Sub

    Public Sub DrawImage(gfx As XGraphics, number As Integer)
        Me.BeginBox(gfx, number, "DrawImage (original)")

        Dim image As XImage = XImage.FromFile(jpegSamplePath)

        ' Left position in point
        Dim x As Double = (250 - image.PixelWidth * 72 / image.HorizontalResolution) / 2
        gfx.DrawImage(image, x, 0)

        Me.EndBox(gfx)
    End Sub

    Private Sub DrawImageScaled(gfx As XGraphics, number As Integer)
        Me.BeginBox(gfx, number, "DrawImage (scaled)")

        Dim image As XImage = XImage.FromFile(jpegSamplePath)
        gfx.DrawImage(image, 0, 0, 250, 140)

        Me.EndBox(gfx)
    End Sub

    Private Sub DrawImageRotated(gfx As XGraphics, number As Integer)
        Me.BeginBox(gfx, number, "DrawImage (rotated)")

        Dim image As XImage = XImage.FromFile(jpegSamplePath)

        Const dx As Double = 250, dy As Double = 140

        gfx.TranslateTransform(dx / 2, dy / 2)
        gfx.ScaleTransform(0.7)
        gfx.RotateTransform(-25)
        gfx.TranslateTransform(-dx / 2, -dy / 2)

        'XMatrix matrix = new XMatrix();  //XMatrix.Identity;

        Dim width As Double = image.PixelWidth * 72 / image.HorizontalResolution
        Dim height As Double = image.PixelHeight * 72 / image.HorizontalResolution

        gfx.DrawImage(image, (dx - width) / 2, 0, width, height)

        Me.EndBox(gfx)
    End Sub

    Private Sub DrawImageSheared(gfx As XGraphics, number As Integer)
        Me.BeginBox(gfx, number, "DrawImage (sheared)")

        Dim image As XImage = XImage.FromFile(jpegSamplePath)

        Const dx As Double = 250, dy As Double = 140

        gfx.TranslateTransform(dx / 2, dy / 2)
        gfx.ScaleTransform(-0.7, 0.7)
        gfx.ShearTransform(-0.4, -0.3)
        gfx.TranslateTransform(-dx / 2, -dy / 2)

        Dim width As Double = image.PixelWidth * 72 / image.HorizontalResolution
        Dim height As Double = image.PixelHeight * 72 / image.HorizontalResolution

        gfx.DrawImage(image, (dx - width) / 2, 0, width, height)

        Me.EndBox(gfx)
    End Sub

    Private Sub DrawGif(gfx As XGraphics, number As Integer)
        backColor = XColors.LightGoldenrodYellow
        borderPen = New XPen(XColor.FromArgb(202, 121, 74), borderWidth)
        Me.BeginBox(gfx, number, "DrawImage (GIF)")

        Dim image As XImage = XImage.FromFile(gifSamplePath)

        Const dx As Double = 250, dy As Double = 140

        Dim width As Double = image.PixelWidth * 72 / image.HorizontalResolution
        Dim height As Double = image.PixelHeight * 72 / image.HorizontalResolution

        gfx.DrawImage(image, (dx - width) / 2, (dy - height) / 2, width, height)

        Me.EndBox(gfx)
    End Sub

    Public Sub DrawPng(gfx As XGraphics, number As Integer)
        Me.BeginBox(gfx, number, "DrawImage (PNG)")

        Dim image As XImage = XImage.FromFile(pngSamplePath)

        Const dx As Double = 250, dy As Double = 140

        Dim width As Double = image.PixelWidth * 72 / image.HorizontalResolution
        Dim height As Double = image.PixelHeight * 72 / image.HorizontalResolution

        gfx.DrawImage(image, (dx - width) / 2, (dy - height) / 2, width, height)

        Me.EndBox(gfx)
    End Sub

    Public Sub DrawPng(pngPath As String, gfx As XGraphics, x As Double, y As Double, Optional relwith As Double = 1, Optional relheight As Double = 1)

        Dim image As XImage = XImage.FromFile(pngPath)

        Dim width As Double = image.PixelWidth * 72 / image.HorizontalResolution
        Dim height As Double = image.PixelHeight * 72 / image.HorizontalResolution

        gfx.DrawImage(image, x, y, width / relwith, height / relheight)

    End Sub

    Private Sub DrawTiff(gfx As XGraphics, number As Integer)
        Dim oldBackColor As XColor = backColor
        backColor = XColors.LightGoldenrodYellow
        Me.BeginBox(gfx, number, "DrawImage (TIFF)")

        Dim image As XImage = XImage.FromFile(tiffSamplePath)

        Const dx As Double = 250, dy As Double = 140

        Dim width As Double = image.PixelWidth * 72 / image.HorizontalResolution
        Dim height As Double = image.PixelHeight * 72 / image.HorizontalResolution

        gfx.DrawImage(image, (dx - width) / 2, (dy - height) / 2, width, height)

        Me.EndBox(gfx)
        backColor = oldBackColor
    End Sub

    Private Sub DrawFormXObject(gfx As XGraphics, number As Integer)
        'this.backColor = XColors.LightSalmon;
        Me.BeginBox(gfx, number, "DrawImage (Form XObject)")

        Dim image As XImage = XImage.FromFile(pdfSamplePath)

        Const dx As Double = 250, dy As Double = 140

        gfx.TranslateTransform(dx / 2, dy / 2)
        gfx.ScaleTransform(0.35)
        gfx.TranslateTransform(-dx / 2, -dy / 2)

        Dim width As Double = image.PixelWidth * 72 / image.HorizontalResolution
        Dim height As Double = image.PixelHeight * 72 / image.HorizontalResolution

        gfx.DrawImage(image, (dx - width) / 2, (dy - height) / 2, width, height)

        Me.EndBox(gfx)
    End Sub

    Public Sub DrawTitle(page As PdfPage, gfx As XGraphics, title As String)
        Dim rect As XRect = New XRect(New XPoint(), gfx.PageSize)
        rect.Inflate(-10, -15)
        Dim font As XFont = New XFont("Verdana", 14, XFontStyleEx.Bold)
        gfx.DrawString(title, font, XBrushes.MidnightBlue, rect, XStringFormats.TopCenter)

        rect.Offset(0, 5)
        font = New XFont("Verdana", 8, XFontStyleEx.Italic)
        Dim format As XStringFormat = New XStringFormat()
        format.Alignment = XStringAlignment.Near
        format.LineAlignment = XLineAlignment.Far
        gfx.DrawString("Created with " & PdfSharp.PdfSharpProductVersionInformation.VersionMinor, font, XBrushes.DarkOrchid, rect, format)

        font = New XFont("Verdana", 8)
        format.Alignment = XStringAlignment.Center
        gfx.DrawString(s_document.PageCount.ToString(), font, XBrushes.DarkOrchid, rect, format)

        s_document.Outlines.Add(title, page, True)
    End Sub

    Public Sub BeginBox(gfx As XGraphics, number As Integer, title As String)
        Const dEllipse = 15
        Dim rect As XRect = New XRect(0, 20, 300, 200)
        If number Mod 2 = 0 Then rect.X = 300 - 5
        rect.Y = 40 + (number - 1) / 2 * (200 - 5)
        rect.Inflate(-10, -10)
        Dim rect2 As XRect = rect
        rect2.Offset(borderWidth, borderWidth)
        gfx.DrawRoundedRectangle(New XSolidBrush(shadowColor), rect2, New XSize(dEllipse + 8, dEllipse + 8))
        'XLinearGradientBrush brush = new XLinearGradientBrush(rect, backColor, backColor2, XLinearGradientMode.Vertical);
        Dim brush As XLinearGradientBrush = New XLinearGradientBrush(New XPoint(rect.X, rect.Y), New XPoint(rect2.X, rect2.Y), backColor, backColor)
        gfx.DrawRoundedRectangle(borderPen, brush, rect, New XSize(dEllipse, dEllipse))
        rect.Inflate(-5, -5)

        Dim font As XFont = New XFont("Verdana", 12, XFontStyleEx.Regular)
        gfx.DrawString(title, font, XBrushes.Navy, rect, XStringFormats.TopCenter)

        rect.Inflate(-10, -5)
        rect.Y += 20
        rect.Height -= 20

        state = gfx.Save()
        gfx.TranslateTransform(rect.X, rect.Y)
    End Sub

    Public Sub EndBox(gfx As XGraphics)
        gfx.Restore(state)
    End Sub

End Class

Public Class PDFStampa
    Dim Crtaj As Crtanje = New Crtanje()
    Dim Document As PdfDocument = New PdfDocument()
    'Dim page As PdfPage = Document.AddPage()
    'Dim gfx As XGraphics = XGraphics.FromPdfPage(page)
    Dim xpen As XPen = New XPen(XColors.Black)
    'Dim BrojStrana As Integer = 1
    Dim Strane As New Collection(Of Strana)
    Dim Polja As New Collection(Of Polje)
    Dim DuzinaLinije As Integer, DuzinaStrane As Double
    Dim Brojac As Integer = 0
    Dim _Orijentacija As Orijentacija = Orijentacija.Portret

    Enum Orijentacija
        Portret
        Landscape
    End Enum

    Enum Poravnanje
        Levo
        Centrirano
        Desno
    End Enum

    Public Property FontNaslov As XFont = New XFont("Arial", 12)
    Public Property FontZaglavlje As XFont = New XFont("Arial", 8, XFontStyleEx.Bold)
    Public Property FontDetalji As XFont = New XFont("Arial", 8)
    Public Property FontPodNaslov As XFont = New XFont("Arial", 8)
    Public Property WrapSirinaUKarakterima As Integer = 70
    Public Property NazivPDFFajla As String
    Public Property LokacijaExporta As String
    Public Property PocetnaPozicijaStraneY As Double = 100
    Public Property PocetnaPozicijaStraneX As Double = 20
    Public Property PonavljanjeHedera As Boolean = False
    Public Property BrojStrane As Boolean = True
    Public Property LinijaIspodHedera As Boolean = False
    Public Property LinijaIspodSvakogReda As Boolean = True
    Public Property LinijaIspodNazivaPolja As Boolean = True
    Public Property DebljinaLinije As Double = 0.1
    Public Property Heder As New Zaglavlje
    Public Property GornjaMarginaKadNemaHedera As Integer = 0
    Public Property PozicijaYZaglavlja As Double = 50
    Public Property PocetnaPozicijaStavkiY As Integer = 0

    Public Property Orientation() As Orijentacija
        Get
            Return _Orijentacija
        End Get
        Set(ByVal value As Orijentacija)
            _Orijentacija = value
        End Set
    End Property

    Sub New(Optional orientac As Orijentacija = Orijentacija.Portret)
        Dim x As New Strana
        x.Page = Document.AddPage()
        x.Page.Size = PdfSharp.PageSize.A4

        Heder.Crtaj = Crtaj

        If orientac = Orijentacija.Portret Then
            x.Page.Orientation = orientac
            DuzinaLinije = 580
            DuzinaStrane = 800
        Else
            x.Page.Orientation = orientac
            DuzinaLinije = 820
            DuzinaStrane = 650
        End If

        x.gfx = XGraphics.FromPdfPage(x.Page)
        Heder.gfx = x.gfx
        Strane.Add(x)
    End Sub

    Public Sub DefinisiPolje(Naziv As String, RecordSetNaziv As String, XPoz As Double, Optional format As String = Nothing, Optional TipPodatka As DbType = Nothing)
        Dim p As New Polje
        p.Naziv = Naziv
        p.RSNaziv = RecordSetNaziv
        p.Xpoz = XPoz
        p.Format = format
        p.TipPodatka = TipPodatka
        Polja.Add(p)
    End Sub

    Public Sub NovaStrana()
        'Dim s As New Strana
        's.Page = Document.AddPage()
        's.Page.Size = PdfSharp.PageSize.A4
        'If Orientation = Orijentacija.Portret Then
        '    s.Page.Orientation = PdfSharp.PageOrientation.Portrait
        'Else
        '    s.Page.Orientation = PdfSharp.PageOrientation.Landscape
        'End If

        's.gfx = XGraphics.FromPdfPage(s.Page)
        'Strane.Add(s)
        DajNovuStranu()
    End Sub

    Public Sub DajRS(rs As DataTable)
        Crtaj.backColor = XColors.White
        Crtaj.shadowColor = XColors.White

        'BrojStrana = Math.Ceiling(rs.Rows.Count / BrojRedovaPoStrani)

        PocetnaPozicijaStraneY += PocetnaPozicijaStavkiY

        For s = 0 To Polja.Count - 1
            Strane(Brojac).gfx.DrawString(Polja(s).Naziv, FontZaglavlje, XBrushes.Black, New XPoint(Polja(s).Xpoz, PocetnaPozicijaStraneY))
        Next
        If LinijaIspodNazivaPolja Then
            Crtaj.Linija(Strane(Brojac).gfx, New XPoint(20, PocetnaPozicijaStraneY + 5), DuzinaLinije, XColors.Black, 0.4)
        End If

        PocetnaPozicijaStraneY += 20
        Dim YOffset As Double = 0
        Dim PoslednjaPozicija As Double = 0

        For n = 0 To rs.Rows.Count - 1

            For p = 0 To Polja.Count - 1
                Dim k As String = rs(n).Item(Polja(p).RSNaziv).ToString

                Select Case Polja(p).TipPodatka
                    Case DbType.Date
                        k = CDate(k).ToString(Polja(p).Format)
                    Case DbType.Double
                        k = rs(n).Item(Polja(p).RSNaziv).ToString(Polja(p).Format)
                End Select
                If k.Length > WrapSirinaUKarakterima Then
                    YOffset = Crtaj.TekstWrap(Strane(Brojac).gfx, New XPoint(Polja(p).Xpoz, PocetnaPozicijaStraneY), rs(n).Item(Polja(p).RSNaziv), FontDetalji, XBrushes.Black, WrapSirinaUKarakterima)
                Else
                    Strane(Brojac).gfx.DrawString(k, FontDetalji, XBrushes.Black, New XPoint(Polja(p).Xpoz, PocetnaPozicijaStraneY))
                End If
            Next

            If LinijaIspodSvakogReda Then
                Crtaj.Linija(Strane(Brojac).gfx, New XPoint(20, PocetnaPozicijaStraneY + 5 + YOffset), DuzinaLinije, XColors.Black, 0.2)
            End If

            PocetnaPozicijaStraneY += 20 + YOffset
            YOffset = 0

            'If PocetnaPozicijaStraneY > DuzinaStrane Then

            '    DajNovuStranu()

            '    For p = 0 To Polja.Count - 1
            '        Strane(Brojac).gfx.DrawString(Polja(p).Naziv, FontZaglavlje, XBrushes.Black, New XPoint(Polja(p).Xpoz, PocetnaPozicijaStraneY))
            '    Next

            '    If LinijaIspodNazivaPolja Then
            '        Crtaj.Linija(Strane(Brojac).gfx, New XPoint(20, PocetnaPozicijaStraneY + 5), DuzinaLinije, XColors.Black, 0.4)
            '    End If

            '    PocetnaPozicijaStraneY += 20
            'End If
        Next


    End Sub

    Sub DajNovuStranu()

        If BrojStrane Then
            Strane(Brojac).gfx.DrawString("Strana: " & Brojac + 1, FontDetalji, XBrushes.Black, 530, PocetnaPozicijaStraneY + 50)
        End If

        Brojac += 1

        Dim s As New Strana
        Dim DuzinaLinije2str As Integer
        s.Page = Document.AddPage()
        s.Page.Size = PdfSharp.PageSize.A4
        If Orientation = Orijentacija.Portret Then
            s.Page.Orientation = PdfSharp.PageOrientation.Portrait
            DuzinaLinije2str = 580
        Else
            s.Page.Orientation = PdfSharp.PageOrientation.Landscape
            DuzinaLinije2str = 800
        End If

        s.gfx = XGraphics.FromPdfPage(s.Page)



        Strane.Add(s)



        If PonavljanjeHedera Then
            Heder.CrtajHeder(Strane(Brojac).gfx)

            If LinijaIspodHedera Then
                Crtaj.Linija(Strane(Brojac).gfx, New XPoint(20, PozicijaYZaglavlja + 5), DuzinaLinije2str, XColors.Black, 0.2)
            End If

            PocetnaPozicijaStraneY = PozicijaYZaglavlja + 50
        Else
            PocetnaPozicijaStraneY = (PozicijaYZaglavlja - 20) + GornjaMarginaKadNemaHedera
        End If
    End Sub

    Public Sub CrtajSliku(LogoPath As String, XPoz As Double, YPoz As Double, Optional XFaktorSkaliranja As Double = 2, Optional YFaktorSkaliranja As Double = 2)
        Crtaj.DrawPng(LogoPath, Strane(Strane.Count - 1).gfx, XPoz, YPoz, XFaktorSkaliranja, YFaktorSkaliranja)
    End Sub

    Public Sub CrtajLiniju(XPoz As Double, YPoz As Double, Duzina As Integer, Optional SirinaLinije As Double = 0.2)
        Crtaj.Linija(Strane(Strane.Count - 1).gfx, New XPoint(XPoz, YPoz), Duzina, XColors.Black, SirinaLinije)
    End Sub

    Public Sub CrtajNaslov(Naslov As String, XPoz As Double, YPoz As Double, Optional cFont As XFont = Nothing)
        If cFont Is Nothing Then
            Strane(Strane.Count - 1).gfx.DrawString(Naslov, FontNaslov, XBrushes.Black, New XPoint(XPoz, YPoz))
            PocetnaPozicijaStraneY = YPoz + FontNaslov.Size
        Else
            Strane(Strane.Count - 1).gfx.DrawString(Naslov, cFont, XBrushes.Black, New XPoint(XPoz, YPoz))
            PocetnaPozicijaStraneY = YPoz + cFont.Size
        End If
    End Sub

    Public Sub CrtajPodNaslov(Naslov As String, XPoz As Double, YPoz As Double, Optional cFont As XFont = Nothing, Optional Align As Poravnanje = Poravnanje.Levo)
        Dim por As XStringFormat
        Select Case Align
            Case Poravnanje.Centrirano
                por = XStringFormats.Center
            Case Poravnanje.Desno
                por = XStringFormats.CenterRight
            Case Else
                por = XStringFormats.CenterLeft
        End Select
        If cFont Is Nothing Then
            Strane(Strane.Count - 1).gfx.DrawString(Naslov, FontPodNaslov, XBrushes.Black, New XPoint(XPoz, YPoz), por)
            PocetnaPozicijaStraneY = YPoz + FontNaslov.Size
        Else
            Strane(Strane.Count - 1).gfx.DrawString(Naslov, cFont, XBrushes.Black, New XPoint(XPoz, YPoz), por)
            PocetnaPozicijaStraneY = YPoz + cFont.Size
        End If

    End Sub

    Public Sub SnimiPDF()

        On Error GoTo greska
        Document.Save(LokacijaExporta & NazivPDFFajla)

        Exit Sub
greska:
        MsgBox("Pokušajte ponovo!", MsgBoxStyle.Exclamation)
    End Sub
End Class

Public Class Strana
    Public Property Page As PdfPage
    Public Property gfx As XGraphics
End Class

Public Class Polje
    Public Property Naziv As String
    Public Property RSNaziv As String
    Public Property Xpoz As Double
    Public Property Format As String
    Public Property TipPodatka As DbType
    Public Property SumaKolone As Boolean = False
    Public Property Poravnanje As DrawHelper.Poravnanje
End Class

Public Class Zaglavlje
    Dim Tekstovi As New List(Of HederTekst)
    Dim hLogo As New HederLogo

    Public Property Crtaj As Crtanje = New Crtanje()
    Public Property gfx As XGraphics


    Public Sub Logo(LogoPath As String, XPoz As Double, YPoz As Double, Optional XFaktorSkaliranja As Double = 2, Optional YFaktorSkaliranja As Double = 2)
        Crtaj.DrawPng(LogoPath, gfx, XPoz, YPoz, XFaktorSkaliranja, YFaktorSkaliranja)
        hLogo.LogoPath = LogoPath
        hLogo.XPoz = XPoz
        hLogo.YPoz = YPoz
        hLogo.XFaktorSkaliranja = XFaktorSkaliranja
        hLogo.YFaktorSkaliranja = YFaktorSkaliranja
    End Sub

    Public Sub Tekst(sTekst As String, XPoz As Double, YPoz As Double, Optional cFont As XFont = Nothing)
        If cFont Is Nothing Then
            Dim FontTekst As XFont = New XFont("Arial", 12)
            gfx.DrawString(sTekst, FontTekst, XBrushes.Black, New XPoint(XPoz, YPoz))
            Tekstovi.Add(New HederTekst With {.Tekst = sTekst, .PozicijaX = XPoz, .PozicijaY = YPoz, .Font = FontTekst})
        Else
            gfx.DrawString(sTekst, cFont, XBrushes.Black, New XPoint(XPoz, YPoz))
            Tekstovi.Add(New HederTekst With {.Tekst = sTekst, .PozicijaX = XPoz, .PozicijaY = YPoz, .Font = cFont})
        End If
    End Sub

    Public Sub CrtajHeder(hgfx As XGraphics)
        If hLogo.LogoPath <> "" Then Crtaj.DrawPng(hLogo.LogoPath, hgfx, hLogo.XPoz, hLogo.YPoz, hLogo.XFaktorSkaliranja, hLogo.YFaktorSkaliranja)
        For Each t In Tekstovi
            hgfx.DrawString(t.Tekst, t.Font, XBrushes.Black, New XPoint(t.PozicijaX, t.PozicijaY))
        Next
    End Sub
End Class

Public Class HederTekst
    Public Property Tekst As String
    Public Property PozicijaX As Double
    Public Property PozicijaY As Double
    Public Property Font As XFont

End Class

Public Class HederLogo
    Public Property LogoPath As String
    Public Property XPoz As Double
    Public Property YPoz As Double
    Public Property XFaktorSkaliranja As Double
    Public Property YFaktorSkaliranja As Double
End Class

