Imports ZXing
Imports System.Drawing
Imports System.Drawing.Printing
Imports System.Net.Mime.MediaTypeNames

Public Class QRCodePrinter
    Dim qrCodeWriter As New BarcodeWriter()
    Dim qrCodeImage As Bitmap
    Dim NazivPrintera As String
    Dim printDocument As New PrintDocument()
    Public Sub New(printerName As String)
        qrCodeWriter.Format = BarcodeFormat.CODE_128
        NazivPrintera = printerName
        printDocument = New PrintDocument()
        printDocument.PrinterSettings.PrinterName = NazivPrintera
    End Sub

    Public Sub PrintQRCodeAndText(text As String, barCode As String, fontName As String, fontSize As Integer, qrCodeX As Integer, qrCodeY As Integer,
                                  textX As Integer, textY As Integer, maxWidthText As Integer,
                                  Optional qrWidth As Integer = 100, Optional qrHeight As Integer = 50, Optional printNow As Boolean = True, Optional wrapText As Boolean = True)
        'Dim printDocument As New PrintDocument()

        'printDocument.PrinterSettings.PrinterName = NazivPrintera

        AddHandler printDocument.PrintPage, Sub(sender As Object, e As PrintPageEventArgs)
                                                ' Draw the QR code image at the specified position
                                                qrCodeWriter.Options.PureBarcode = True ' Optional: Set to true if you want a pure barcode without any text
                                                If barCode <> "" Then
                                                    qrCodeImage = qrCodeWriter.Write(barCode)
                                                    e.Graphics.DrawImage(qrCodeImage, qrCodeX, qrCodeY, qrWidth, qrHeight) ' Customize the size if needed
                                                End If


                                                ' Wrap and draw the text at the specified position
                                                Dim font As New Font(fontName, fontSize, FontStyle.Bold)
                                                Dim brush As New SolidBrush(Color.Black)

                                                ' Define a StringFormat object to control text wrapping
                                                Dim stringFormat As New StringFormat()
                                                If wrapText Then
                                                    stringFormat.Trimming = StringTrimming.Word ' Break at words
                                                Else
                                                    stringFormat.FormatFlags = StringFormatFlags.NoWrap
                                                    'stringFormat.Trimming = StringTrimming.EllipsisCharacter ' Or StringTrimming.None to just cut
                                                End If

                                                ' Create a rectangle with the specified maxWidth
                                                Dim textRect As New RectangleF(textX, textY, maxWidthText, e.PageBounds.Height - textY)

                                                e.Graphics.DrawString(text, font, brush, textRect, stringFormat)
                                            End Sub

        If printNow Then printDocument.Print()

    End Sub

    Public Sub PrintQRCodeAndText2(text As String, barCode As String, fontName As String, fontSize As Integer,
                              qrCodeX As Integer, qrCodeY As Integer,
                              textX As Integer, textY As Integer, maxWidthText As Integer,
                              Optional qrWidth As Integer = 100, Optional qrHeight As Integer = 100,
                              Optional printNow As Boolean = True)

        ' Create the print document
        Dim printDocument As New Printing.PrintDocument()

        ' Example: If you have a printer name in a variable:
        ' printDocument.PrinterSettings.PrinterName = NazivPrintera

        AddHandler printDocument.PrintPage,
        Sub(sender As Object, e As Printing.PrintPageEventArgs)

            ' === 1. Draw QR Code ===
            Dim qrCodeImage = qrCodeWriter.Write(barCode)

            ' Destination rectangle (where on paper it will go)
            Dim destRect As New Rectangle(qrCodeX, qrCodeY, qrWidth, qrHeight)

            ' Source rectangle (full QR code image)
            Dim srcRect As New Rectangle(0, 0, qrCodeImage.Width, qrCodeImage.Height)

            ' Draw full QR code image scaled into destination rectangle
            e.Graphics.DrawImage(qrCodeImage, destRect, srcRect, GraphicsUnit.Millimeter)

            ' === 2. Draw Text ===
            Using font As New Font(fontName, fontSize, FontStyle.Bold),
                  brush As New SolidBrush(Color.Black)

                Dim stringFormat As New StringFormat()
                stringFormat.Trimming = StringTrimming.Word ' Wrap at word boundaries

                ' Rectangle for text placement
                Dim textRect As New RectangleF(textX, textY, maxWidthText, e.PageBounds.Height - textY)

                ' Draw the wrapped text
                e.Graphics.DrawString(text, font, brush, textRect, stringFormat)
            End Using
        End Sub

        ' === 3. Send to printer ===
        If printNow Then
            printDocument.Print()
        End If
    End Sub

    Public Sub PrintQRCodeAndText3(text As String, barCode As String, fontName As String, fontSize As Integer, qrCodeX As Integer, qrCodeY As Integer, textX As Integer, textY As Integer, maxWidth As Integer)
        Dim printDocument As New PrintDocument()

        printDocument.PrinterSettings.PrinterName = NazivPrintera

        AddHandler printDocument.PrintPage, Sub(sender As Object, e As PrintPageEventArgs)
                                                ' Draw the QR code image at the specified position
                                                qrCodeImage = qrCodeWriter.Write(barCode)
                                                e.Graphics.DrawImage(qrCodeImage, qrCodeX, qrCodeY, 100, 100) ' Customize the size if needed

                                                ' Wrap and draw the text at the specified position
                                                Dim font As New Font(fontName, fontSize, FontStyle.Bold)
                                                Dim brush As New SolidBrush(Color.Black)

                                                ' Define a StringFormat object to control text wrapping
                                                Dim stringFormat As New StringFormat()
                                                stringFormat.Trimming = StringTrimming.Word ' Ensure the text breaks at word boundaries

                                                ' Create a rectangle with the specified maxWidth
                                                Dim textRect As New RectangleF(textX, textY, maxWidth, e.PageBounds.Height - textY)

                                                ' Draw the wrapped text
                                                e.Graphics.DrawString(text, font, brush, textRect, stringFormat)
                                            End Sub

        printDocument.Print()

    End Sub


    Public Function PrintText(text As String, fontName As String, fontSize As Integer, textX As Integer, textY As Integer, maxWidth As Integer,
                         Optional printNow As Boolean = True, Optional wrapText As Boolean = True) As SizeF


        'PrintDocument.PrinterSettings.PrinterName = NazivPrintera
        Dim sirina As SizeF = New SizeF(0, 0)
        AddHandler printDocument.PrintPage, Sub(sender As Object, e As PrintPageEventArgs)

                                                ' Wrap and draw the text at the specified position
                                                Dim font As New Font(fontName, fontSize, FontStyle.Bold)
                                                Dim brush As New SolidBrush(Color.Black)

                                                ' Define a StringFormat object to control text wrapping
                                                Dim stringFormat As New StringFormat()
                                                If wrapText Then
                                                    stringFormat.Trimming = StringTrimming.Word ' Break at words
                                                Else
                                                    stringFormat.FormatFlags = StringFormatFlags.NoWrap
                                                    'stringFormat.Trimming = StringTrimming.EllipsisCharacter ' Or StringTrimming.None to just cut
                                                End If

                                                ' Create a rectangle with the specified maxWidth
                                                Dim textRect As New RectangleF(textX, textY, maxWidth, e.PageBounds.Height - textY)

                                                ' Draw the wrapped text
                                                e.Graphics.DrawString(text, font, brush, textRect, stringFormat)
                                                sirina = e.Graphics.MeasureString(text, font, textRect.Size, stringFormat)
                                            End Sub

        If printNow Then printDocument.Print()
        Return sirina
    End Function

    Public Function PrintText(text As String, fontName As String, fontSize As Integer,
                     textX As Integer, textY As Integer, maxWidth As Integer,
                     Optional hAlign As StringAlignment = StringAlignment.Near,
                     Optional printNow As Boolean = True, Optional wrapText As Boolean = True) As Integer
        Dim sirina As Integer
        Dim visina As Integer = 200
        Dim textRect As RectangleF
        ' Example: If you want to set printer
        ' printDocument.PrinterSettings.PrinterName = NazivPrintera
        Dim font As New Font(fontName, fontSize, FontStyle.Bold)
        Dim brush As New SolidBrush(Color.Black)

        ' Define format for wrapping and alignment
        Dim stringFormat As New StringFormat()
        If wrapText Then
            stringFormat.Trimming = StringTrimming.Word ' Break at words
        Else
            stringFormat.FormatFlags = StringFormatFlags.NoWrap
            'stringFormat.Trimming = StringTrimming.EllipsisCharacter ' Or StringTrimming.None to just cut
        End If
        stringFormat.Alignment = hAlign              ' Horizontal: Near, Center, Far
        textRect = New RectangleF(textX, textY, maxWidth, visina - textY)
        'textRect = New RectangleF(50, 50, 80, 200)
        AddHandler printDocument.PrintPage, Sub(sender As Object, e As PrintPageEventArgs)


                                                ' Draw aligned text
                                                e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias
                                                sirina = e.Graphics.MeasureString(text, font).Width
                                                e.Graphics.DrawString(text, font, brush, textRect, stringFormat)

                                            End Sub
        Using bmp As New Bitmap(1, 1) ' dummy surface
            Using g As Graphics = Graphics.FromImage(bmp)
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias
                sirina = g.MeasureString(text, font).Width
            End Using
        End Using

        If printNow Then printDocument.Print()
        Return sirina
    End Function


    Public Sub PrintQRCodde(text As String, qrCodeX As Integer, qrCodeY As Integer, Optional qrWidth As Integer = 100, Optional qrHeight As Integer = 60, Optional printNow As Boolean = True)
        'Dim printDocument As New PrintDocument()

        'printDocument.PrinterSettings.PrinterName = NazivPrintera
        Dim units As GraphicsUnit = GraphicsUnit.Millimeter
        AddHandler printDocument.PrintPage, Sub(sender As Object, e As PrintPageEventArgs)
                                                qrCodeImage = qrCodeWriter.Write(text)

                                                Dim qrCodeRect As New Rectangle(qrCodeX, qrCodeY, qrWidth, qrHeight)
                                                e.Graphics.DrawImage(qrCodeImage, qrCodeX, qrCodeY, qrCodeRect, units)
                                            End Sub

        If printNow Then printDocument.Print()
    End Sub

    Public Sub PrintNow()
        'Dim ps As New PaperSize
        'ps.PaperName = "A"
        'ps.Width = 400
        'ps.Height = 300
        'printDocument.DefaultPageSettings.PaperSize = ps
        'printDocument.DefaultPageSettings.Margins = New Margins(0, 0, 0, 0)
        printDocument.Print()
        qrCodeWriter.Format = BarcodeFormat.CODE_128
        printDocument = New PrintDocument()
        printDocument.PrinterSettings.PrinterName = NazivPrintera
    End Sub
End Class
