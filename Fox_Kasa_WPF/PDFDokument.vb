Imports System.Collections.ObjectModel
Imports System.Data
Imports PdfSharp.Drawing
Imports PdfSharp.Pdf

Public Class PDFDokument
    Dim Document As PdfDocument = New PdfDocument()
    Dim Strane As New Collection(Of Strana)
    Dim TekucaStrana As Integer = 0
    Public Tekstovi As New List(Of TekstObjekt)
    Public Slike As New List(Of SlikaObjekt)
    Public Linije As New List(Of LinijaObjekt)
    Dim YOffset As Double = 10
    Public VisinaStrane As Double = 580
    Public SirinaStrane As Double = 800
    Public Property FormatStrane As PdfSharp.PageSize = PdfSharp.PageSize.A4
    Public Property NazivPDFFajla As String = "Prilog.pdf"
    Public Property LokacijaExporta As String = "My.Computer.FileSystem.SpecialDirectories.MyDocuments\"
    Public Property ReportHeader As ReportHeder
    Public Property PageHeader As PageHeder
    Public Property Detalji As DocDetails
    Public Property PageFutter As PageFutter
    Public Property ReportFutter As ReportFutter
    Public Property PageOrientation As Orijentacija = Orijentacija.Portret
    Public Property GornjaMargina As Double = 10 ' Default top margin for the document

    Enum Orijentacija
        Portret
        Landscape
    End Enum

    Enum Poravnanje
        Levo
        Centrirano
        Desno
    End Enum

    Dim Crtanje As New DrawHelper

    Sub New(Optional orientac As Orijentacija = Orijentacija.Portret)
        Dim prvaStrana As New Strana

        ReportHeader = New ReportHeder()
        PageHeader = New PageHeder()
        Detalji = New DocDetails()
        PageFutter = New PageFutter()
        ReportFutter = New ReportFutter()

        prvaStrana.Page = Document.AddPage()
        prvaStrana.Page.Size = FormatStrane
        prvaStrana.Page.Orientation = orientac
        PageOrientation = orientac

        If orientac = Orijentacija.Portret Then
            SirinaStrane = 580
            VisinaStrane = 840
        Else
            SirinaStrane = 820
            VisinaStrane = 650
        End If

        prvaStrana.gfx = XGraphics.FromPdfPage(prvaStrana.Page)
        Strane.Add(prvaStrana)
    End Sub

    Public Sub Tekst(Tekst As String, XPoz As Double, YPoz As Double, Optional phFont As XFont = Nothing, Optional phFontSize As Integer = 12)
        Tekstovi.Add(New TekstObjekt(Tekst, XPoz, YPoz, phFont, phFontSize))
    End Sub

    Public Sub Slika(Putanja As String, XPoz As Double, YPoz As Double, Optional phWidth As Integer = 1, Optional phHeight As Integer = 1)
        Slike.Add(New SlikaObjekt(Putanja, XPoz, YPoz, phWidth, phHeight))
    End Sub

    Public Sub Linija(X1 As Double, Y1 As Double, X2 As Double, Y2 As Double, Debljina As Integer)
        Linije.Add(New LinijaObjekt(X1, Y1, X2, Y2, Debljina))
    End Sub

    Public Sub SnimiPDF(gde As String)

        Try
            ReBuildAll()
            Document.Save(gde & "\" & NazivPDFFajla)
        Catch ex As Exception
            MsgBox(ex.Message, MsgBoxStyle.Exclamation)
        End Try

        Exit Sub
greska:
        MsgBox("Pokušajte ponovo!", MsgBoxStyle.Exclamation)
    End Sub

    Public Sub ReBuildAll()
        'YOffset = Detalji.GornjaMargina + Detalji.GapIzmedjuRedova
        YOffset = 0

        For Each rS In Slike
            Crtanje.DrawPng(Strane(TekucaStrana).gfx, rS.Putanja, rS.XPoz, rS.YPoz, rS.phWidth, rS.phHeight)
        Next

        For Each rT In Tekstovi
            Crtanje.Tekst(Strane(TekucaStrana).gfx, rT.Tekst, rT.XPoz, rT.YPoz, rT.phFont)
        Next

        For Each rL In Linije
            Dim xpen As XPen = New XPen(XColors.Black, rL.Debljina)
            Crtanje.Linija(Strane(TekucaStrana).gfx, New XPoint(rL.X1, rL.Y1), rL.X2 - rL.X1, XColors.Black, rL.Debljina)
        Next

        RebuildReportHeader()

        RebuildPageHeader()

        RebuildDetails()

        RebuildPageFuter()

        RebuildReportFuter()

    End Sub

    Sub RebuildReportHeader()

        For Each rhS In ReportHeader.Slike
            Crtanje.DrawPng(Strane(TekucaStrana).gfx, rhS.Putanja, rhS.XPoz, ReportHeader.GornjaMargina + rhS.YPoz, rhS.phWidth, rhS.phHeight)
        Next

        For Each rhT In ReportHeader.Tekstovi
            Crtanje.Tekst(Strane(TekucaStrana).gfx, rhT.Tekst, rhT.XPoz, ReportHeader.GornjaMargina + rhT.YPoz, rhT.phFont)
        Next

        For Each rhL In ReportHeader.Linije
            Dim xpen As XPen = New XPen(XColors.Black, rhL.Debljina)
            Crtanje.Linija(Strane(TekucaStrana).gfx, New XPoint(rhL.X1, ReportHeader.GornjaMargina + rhL.Y1), rhL.X2 - rhL.X1, XColors.Black, rhL.Debljina)
        Next
    End Sub

    Function RebuildPageHeader() As Double
        Dim resp As Double = 10
        For Each phS In PageHeader.Slike
            Crtanje.DrawPng(Strane(TekucaStrana).gfx, phS.Putanja, phS.XPoz, PageHeader.GornjaMargina + phS.YPoz, phS.phWidth, phS.phHeight)
            If PageHeader.GornjaMargina + phS.YPoz > resp Then resp = PageHeader.GornjaMargina + phS.YPoz
        Next

        For Each phT In PageHeader.Tekstovi
            Crtanje.Tekst(Strane(TekucaStrana).gfx, phT.Tekst, phT.XPoz, PageHeader.GornjaMargina + phT.YPoz, phT.phFont)
            If PageHeader.GornjaMargina + phT.YPoz > resp Then resp = PageHeader.GornjaMargina + phT.YPoz
        Next

        For Each phL In PageHeader.Linije
            Dim xpen As XPen = New XPen(XColors.Black, phL.Debljina)
            Crtanje.Linija(Strane(TekucaStrana).gfx, New XPoint(phL.X1, PageHeader.GornjaMargina + phL.Y1), phL.X2 - phL.X1, XColors.Black, phL.Debljina)
            If PageHeader.GornjaMargina + phL.Y1 > resp Then resp = PageHeader.GornjaMargina + phL.Y1
        Next

        Return PageHeader.Visina
    End Function

    Sub RebuildDetails()
        YOffset = PageHeader.Visina
        If Detalji.PrikaziNazivePolja Then
            For Each p In Detalji.Polja
                Crtanje.Tekst(Strane(TekucaStrana).gfx, p.Naziv, p.Xpoz, Detalji.GornjaMargina, Detalji.FontNaziviPolja)
            Next

            If Detalji.PrikaziLinijuIspodNazivaPolja Then
                Crtanje.Linija(Strane(TekucaStrana).gfx, Detalji.LinijaIspodNaziva.X1, Detalji.GornjaMargina + Detalji.LinijaIspodNaziva.Y1,
                               Detalji.LinijaIspodNaziva.X2, Detalji.GornjaMargina + Detalji.LinijaIspodNaziva.Y1, XColors.Black)
            End If
        End If

        Dim TekucaVrsta As String = ""
        Dim IndeksPoljaZaGrupiranje As Integer = -1
        Dim UkupnoZaVrstu As Double = 0
        Dim UkupnoZaReport As Double = 0

        'Prvo grupiranje
        If Detalji.GroupingField <> "" Then
            For n = 0 To Detalji.Polja.Count - 1
                If Detalji.Polja(n).RSNaziv = Detalji.GroupingField Then
                    IndeksPoljaZaGrupiranje = n
                End If
            Next

            For Each l In Detalji.GrupingLinije
                Crtanje.Linija(Strane(TekucaStrana).gfx, l.X1, YOffset + l.Y1, l.X2, YOffset + l.Y2, XColors.Black, l.Debljina)
            Next

            TekucaVrsta = Detalji.DataSource(0).Item(Detalji.Polja(IndeksPoljaZaGrupiranje).RSNaziv).ToString
            Dim gp As String = Detalji.DataSource(0).Item(Detalji.Polja(IndeksPoljaZaGrupiranje).RSNaziv).ToString
            Crtanje.Tekst(Strane(TekucaStrana).gfx, gp, Detalji.GroupingFieldPozition.X, YOffset + Detalji.GroupingFieldPozition.Y,
                          Detalji.GroupingFieldFont, Detalji.Polja(IndeksPoljaZaGrupiranje).Poravnanje)
            YOffset += Detalji.GroupingVisina
        End If

        For n = 0 To Detalji.DataSource.Rows.Count - 1
            Dim RezOffset As Double = YOffset
            Dim NajveciWrap As Double = 0

            'Grupiranje u detaljima
            If IndeksPoljaZaGrupiranje > -1 Then

                If TekucaVrsta <> Detalji.DataSource(n).Item(Detalji.Polja(IndeksPoljaZaGrupiranje).RSNaziv).ToString Then
                    'Gruping futer
                    For Each l In Detalji.GrupingFuterLinije
                        Crtanje.Linija(Strane(TekucaStrana).gfx, l.X1, YOffset + l.Y1, l.X2, YOffset + l.Y2, XColors.Black, l.Debljina)
                    Next
                    For Each t In Detalji.GroupingFuterTekstovi
                        Crtanje.Tekst(Strane(TekucaStrana).gfx, t.Tekst, t.XPoz, YOffset + t.YPoz, Detalji.GroupingFieldFont)
                    Next
                    Crtanje.Tekst(Strane(TekucaStrana).gfx, $"{UkupnoZaVrstu:N2}", Detalji.GroupingFuterSumaPozition.X,
                                  Detalji.GroupingFuterSumaPozition.Y + YOffset, Detalji.GroupingFieldFont, DrawHelper.Poravnanje.Desno, Detalji.GroupingFuterSumaFormat)

                    YOffset += Detalji.GroupingFuterVisina

                    'Gruping polje
                    For Each l In Detalji.GrupingLinije
                        Crtanje.Linija(Strane(TekucaStrana).gfx, l.X1, YOffset + l.Y1, l.X2, YOffset + l.Y2, XColors.Black, l.Debljina)
                    Next

                    Dim gp As String = Detalji.DataSource(n).Item(Detalji.Polja(IndeksPoljaZaGrupiranje).RSNaziv).ToString
                    Crtanje.Tekst(Strane(TekucaStrana).gfx, gp, Detalji.GroupingFieldPozition.X, YOffset + Detalji.GroupingFieldPozition.Y,
                                  Detalji.GroupingFieldFont, Detalji.Polja(IndeksPoljaZaGrupiranje).Poravnanje)
                    TekucaVrsta = Detalji.DataSource(n).Item(Detalji.Polja(IndeksPoljaZaGrupiranje).RSNaziv).ToString
                    UkupnoZaVrstu = 0
                    YOffset += Detalji.GroupingVisina
                    RezOffset = YOffset
                End If
            End If

            For p = 0 To Detalji.Polja.Count - 1
                If p <> IndeksPoljaZaGrupiranje Then
                    Dim k As String = Detalji.DataSource(n).Item(Detalji.Polja(p).RSNaziv).ToString

                    Select Case Detalji.Polja(p).TipPodatka
                        Case DbType.Date
                            k = CDate(k).ToString(Detalji.Polja(p).Format)
                        Case DbType.Double
                            Dim po As Double = Detalji.DataSource(n).Item(Detalji.Polja(p).RSNaziv)
                            k = Format(po, Detalji.Polja(p).Format)

                            If Detalji.Polja(p).SumaKolone Then
                                UkupnoZaVrstu += po
                            End If

                            If ReportFutter.SumaField = Detalji.Polja(p).RSNaziv Then
                                UkupnoZaReport += po
                            End If
                    End Select

                    If k.Length > Detalji.WrapSirinaUKarakterima Then
                        Dim y = Crtanje.TekstWrap(Strane(TekucaStrana).gfx, New XPoint(Detalji.Polja(p).Xpoz, RezOffset),
                                                     Detalji.DataSource(n).Item(Detalji.Polja(p).RSNaziv.Trim), Detalji.Font,
                                                     XBrushes.Black, Detalji.WrapSirinaUKarakterima)
                        If y > NajveciWrap Then
                            NajveciWrap = y
                            YOffset += NajveciWrap
                        End If
                    Else
                        Crtanje.Tekst(Strane(TekucaStrana).gfx, k, Detalji.Polja(p).Xpoz, RezOffset, Detalji.Font, Detalji.Polja(p).Poravnanje, Detalji.Polja(p).Format)
                    End If
                End If

            Next

            For Each dl In Detalji.Linije
                Crtanje.Linija(Strane(TekucaStrana).gfx, dl.X1, YOffset + dl.Y1, dl.X2, YOffset + dl.Y1, XColors.Black)
            Next

            YOffset += Detalji.GapIzmedjuRedova

            If YOffset > (VisinaStrane - (PageFutter.Visina + ReportFutter.Visina)) Then
                RebuildPageFuter()
                YOffset = DajNovuStranu()
            End If

        Next

        'Poslednji gruping van detalja
        If Detalji.GroupingField <> "" Then
            TekucaVrsta = Detalji.DataSource(0).Item(Detalji.Polja(IndeksPoljaZaGrupiranje).RSNaziv).ToString
            For Each l In Detalji.GrupingFuterLinije
                Crtanje.Linija(Strane(TekucaStrana).gfx, l.X1, YOffset + l.Y1, l.X2, YOffset + l.Y2, XColors.Black, l.Debljina)
            Next
            For Each t In Detalji.GroupingFuterTekstovi
                Crtanje.Tekst(Strane(TekucaStrana).gfx, t.Tekst, t.XPoz, YOffset + t.YPoz, Detalji.GroupingFieldFont)
            Next
            Crtanje.Tekst(Strane(TekucaStrana).gfx, $"{UkupnoZaVrstu:N2}", Detalji.GroupingFuterSumaPozition.X,
                          Detalji.GroupingFuterSumaPozition.Y + YOffset, Detalji.GroupingFieldFont, DrawHelper.Poravnanje.Desno, Detalji.GroupingFuterSumaFormat)

            YOffset += Detalji.GroupingFuterVisina
        End If

        ReportFutter.SumaIznos = UkupnoZaReport

        If Detalji.PrikaziSume Then
            For p = 0 To Detalji.Polja.Count - 1
                If Detalji.Polja(p).SumaKolone Then
                    Dim suma As Double = 0
                    For Each row In Detalji.DataSource.Rows
                        If Not IsDBNull(row.Item(Detalji.Polja(p).RSNaziv)) Then
                            suma += Convert.ToDouble(row.Item(Detalji.Polja(p).RSNaziv))
                        End If
                    Next
                    'Crtanje.Tekst(Strane(TekucaStrana).gfx, suma.ToString(Detalji.Polja(p).Format), Detalji.Polja(p).Xpoz, YOffset + Detalji.GapZaSume, Detalji.FontSuma, DrawHelper.Poravnanje.Desno)
                End If
            Next

            YOffset += Detalji.GapZaSume
        End If

    End Sub

    Sub RebuildPageFuter()
        Dim PFOffset As Double = VisinaStrane - (PageFutter.Visina + ReportFutter.Visina)

        For Each pfT In PageFutter.Tekstovi
            Crtanje.Tekst(Strane(TekucaStrana).gfx, pfT.Tekst, pfT.XPoz, PFOffset + pfT.YPoz, pfT.phFont)
        Next

        If PageFutter.Numeracija Then
            Dim pageNumberText As String = PageFutter.TekstUzNumeraciju & TekucaStrana + 1
            Crtanje.Tekst(Strane(TekucaStrana).gfx, pageNumberText, PageFutter.XPozicijaNumeracije, PFOffset + PageFutter.YPozicijaNumeracije, PageFutter.Font)
        End If
    End Sub

    Sub RebuildReportFuter()
        Dim gM As Double = ReportFutter.GornjaMargina
        Dim Prekoracenje As Boolean = False

        If YOffset > VisinaStrane Then
            YOffset = DajNovuStranu()
        End If

        If ReportFutter.GornjaMargina = 0 Then
            If PageHeader.GornjaMargina > 0 Then
                If YOffset > PageFutter.GornjaMargina Then
                    gM = PageFutter.GornjaMargina
                Else
                    gM = YOffset
                End If
            Else
                gM = YOffset
            End If
        Else
            gM = ReportFutter.GornjaMargina
        End If

        For Each rfT In ReportFutter.Tekstovi
            If gM + rfT.YPoz + ReportFutter.GapDoDetalja > PageFutter.GornjaMargina Then
                Prekoracenje = True
                Exit For
            End If
        Next

        If Prekoracenje Then
            YOffset = DajNovuStranu()

            Dim offset As Double = YOffset

            If PageHeader.PonavljanjePageHeadera = False Then
                offset = RebuildPageHeader()
            End If

            If ReportFutter.GornjaMargina = 0 Then
                If PageHeader.GornjaMargina > 0 Then
                    If YOffset > PageFutter.GornjaMargina Then
                        gM = PageFutter.GornjaMargina
                    Else
                        gM = offset
                    End If
                Else
                    gM = offset
                End If
            Else
                gM = ReportFutter.GornjaMargina
            End If
        Else
            RebuildPageHeader()
        End If

        For Each rfT In ReportFutter.Tekstovi
            Crtanje.Tekst(Strane(TekucaStrana).gfx, rfT.Tekst, rfT.XPoz, gM + rfT.YPoz + ReportFutter.GapDoDetalja, rfT.phFont)
        Next

        If ReportFutter.SumaField <> "" Then
            Crtanje.Tekst(Strane(TekucaStrana).gfx, ReportFutter.SumaIznos.ToString(ReportFutter.SumaFormat), ReportFutter.SumaPozition.X, gM + ReportFutter.SumaPozition.Y + ReportFutter.GapDoDetalja, ReportFutter.SumaFont, DrawHelper.Poravnanje.Desno)
        End If


        For Each rfL In ReportFutter.Linije
            Crtanje.Linija(Strane(TekucaStrana).gfx, rfL.X1, gM + rfL.Y1 + ReportFutter.GapDoDetalja, rfL.X2, gM + rfL.Y1 + ReportFutter.GapDoDetalja, XColors.Black)
        Next

    End Sub

    Function DajNovuStranu() As Double
        TekucaStrana += 1
        Dim novaStrana As New Strana
        novaStrana.Page = Document.AddPage()
        novaStrana.Page.Size = FormatStrane
        novaStrana.Page.Orientation = Strane(TekucaStrana - 1).Page.Orientation
        novaStrana.gfx = XGraphics.FromPdfPage(novaStrana.Page)
        Strane.Add(novaStrana)

        'RebuildPageFuter()

        Dim resp As Double = 0

        If PageHeader.PonavljanjePageHeadera Then
            resp = RebuildPageHeader()
        End If

        If PageHeader.GornjaMargina = 0 Then
            resp += GornjaMargina
        Else
            PageHeader.GornjaMargina = GornjaMargina
            resp += PageHeader.GornjaMargina
        End If
        Return resp
    End Function
End Class

Public Class ReportHeder
    Public Tekstovi As New List(Of TekstObjekt)
    Public Slike As New List(Of SlikaObjekt)
    Public Linije As New List(Of LinijaObjekt)

    Public Property GornjaMargina As Double = 10 ' Default top margin for header

    Public Sub Tekst(Tekst As String, XPoz As Double, YPoz As Double, Optional phFont As XFont = Nothing, Optional phFontSize As Integer = 12)
        Tekstovi.Add(New TekstObjekt(Tekst, XPoz, YPoz, phFont, phFontSize))
    End Sub

    Public Sub Slika(Putanja As String, XPoz As Double, YPoz As Double, Optional phWidth As Integer = 1, Optional phHeight As Integer = 1)
        Slike.Add(New SlikaObjekt(Putanja, XPoz, YPoz, phWidth, phHeight))
    End Sub

    Public Sub Linija(X1 As Double, Y1 As Double, X2 As Double, Y2 As Double, Debljina As Integer)
        Linije.Add(New LinijaObjekt(X1, Y1, X2, Y2, Debljina))
    End Sub
End Class

Public Class PageHeder
    Public Tekstovi As New List(Of TekstObjekt)
    Public Slike As New List(Of SlikaObjekt)
    Public Linije As New List(Of LinijaObjekt)

    Public Property PonavljanjePageHeadera As Boolean = True
    Public Property GornjaMargina As Double = 10 ' Default top margin for page header
    Public Property Visina As Integer

    Public Sub Tekst(Tekst As String, XPoz As Double, YPoz As Double, Optional phFont As XFont = Nothing, Optional phFontSize As Integer = 12)
        Tekstovi.Add(New TekstObjekt(Tekst, XPoz, YPoz, phFont, phFontSize))
    End Sub

    Public Sub Slika(Putanja As String, XPoz As Double, YPoz As Double, Optional phWidth As Integer = 100, Optional phHeight As Integer = 100)
        Slike.Add(New SlikaObjekt(Putanja, XPoz, YPoz, phWidth, phHeight))
    End Sub

    Public Sub Linija(X1 As Double, Y1 As Double, X2 As Double, Y2 As Double, Debljina As Integer)
        Linije.Add(New LinijaObjekt(X1, Y1, X2, Y2, Debljina))
    End Sub
End Class

Public Class DocDetails
    Public Polja As New Collection(Of Polje)
    Public Linije As New List(Of LinijaObjekt)
    Public GrupingLinije As New List(Of LinijaObjekt)
    Public GrupingFuterLinije As New List(Of LinijaObjekt)
    Public LinijaIspodNaziva As New LinijaObjekt
    Public GroupingFuterTekstovi As New List(Of TekstObjekt)

    Sub New()
        DataSource = New DataTable
    End Sub

    Public Property Font As XFont = New XFont("Arial", 8)
    Public Property FontNaziviPolja As XFont = New XFont("Arial", 8, XFontStyleEx.Bold)
    Public Property FontSuma As XFont = New XFont("Arial", 8, XFontStyleEx.Bold)
    Public Property GornjaMargina As Double = 120
    Public Property DataSource As DataTable
    Public Property GapIzmedjuRedova As Integer = 20
    Public Property GapZaSume As Integer = 10 ' Gap for sum rows
    Public Property WrapSirinaUKarakterima As Integer = 24 ' Default width for text wrapping
    Public Property PrikaziSume As Boolean = True ' Flag to display sum rows
    Public Property PrikaziNazivePolja As Boolean = True ' Flag to display field names
    Public Property PrikaziLinijuIspodNazivaPolja As Boolean = True ' Flag to display line below field names
    Public Property GroupingField As String = ""
    Public Property GroupingFieldPozition As XPoint
    Public Property GroupingFieldFont As XFont = New XFont("Arial", 8, XFontStyleEx.Bold)
    Public Property GroupingVisina As Integer
    Public Property GroupingFuterVisina As Integer
    Public Property GroupingFuterSumaPozition As XPoint
    Public Property GroupingFuterSumaFormat As String = "###,###,###,##0.00"

    Public Sub DefinisiPolje(Naziv As String, RecordSetNaziv As String, XPoz As Double, Optional format As String = Nothing, Optional TipPodatka As DbType = Nothing, Optional Suma As Boolean = False, Optional Poravnanje As DrawHelper.Poravnanje = DrawHelper.Poravnanje.Levo)
        Dim p As New Polje
        p.Naziv = Naziv
        p.RSNaziv = RecordSetNaziv
        p.Xpoz = XPoz
        p.Format = format
        p.TipPodatka = TipPodatka
        p.SumaKolone = Suma
        p.Poravnanje = Poravnanje
        Polja.Add(p)
    End Sub

    Public Sub Linija(X1 As Double, Y1 As Double, X2 As Double, Y2 As Double, Debljina As Integer)
        Linije.Add(New LinijaObjekt(X1, Y1, X2, Y2, Debljina))
    End Sub

    Public Sub GrupingLinija(X1 As Double, Y1 As Double, X2 As Double, Y2 As Double, Debljina As Double)
        GrupingLinije.Add(New LinijaObjekt(X1, Y1, X2, Y2, Debljina))
    End Sub

    Public Sub GrupingFuterLinija(X1 As Double, Y1 As Double, X2 As Double, Y2 As Double, Debljina As Double)
        GrupingFuterLinije.Add(New LinijaObjekt(X1, Y1, X2, Y2, Debljina))
    End Sub

    Public Sub LinijaIspodNazivaPolja(X1 As Double, Y1 As Double, X2 As Double, Y2 As Double, Debljina As Double)
        LinijaIspodNaziva = New LinijaObjekt()
        LinijaIspodNaziva.X1 = X1
        LinijaIspodNaziva.Y1 = Y1
        LinijaIspodNaziva.X2 = X2
        LinijaIspodNaziva.Y2 = Y2
        LinijaIspodNaziva.Debljina = Debljina
    End Sub

    Public Sub GroupingFuterTekst(Tekst As String, XPoz As Double, YPoz As Double, Optional phFont As XFont = Nothing, Optional phFontSize As Integer = 12)
        GroupingFuterTekstovi.Add(New TekstObjekt(Tekst, XPoz, YPoz, phFont, phFontSize))
    End Sub
End Class

Public Class PageFutter
    Public Tekstovi As New List(Of TekstObjekt)
    Public Slike As New List(Of SlikaObjekt)
    Public Linije As New List(Of LinijaObjekt)

    Public Property GornjaMargina As Double = 800
    Public Property Visina As Double = 50
    Public Property DonjaMargina As Double = 10
    Public Property Numeracija As Boolean = False
    Public Property BrojStrane As Integer = 1
    Public Property TekstUzNumeraciju As String = "Strana "
    Public Property XPozicijaNumeracije As Double = 400
    Public Property YPozicijaNumeracije As Double = 10
    Public Property Font As XFont = New XFont("Arial", 8)

    Public Sub Tekst(Tekst As String, XPoz As Double, YPoz As Double, Optional phFont As XFont = Nothing, Optional phFontSize As Integer = 12)
        Tekstovi.Add(New TekstObjekt(Tekst, XPoz, YPoz, phFont, phFontSize))
    End Sub

    Public Sub Slika(Putanja As String, XPoz As Double, YPoz As Double, Optional phWidth As Integer = 100, Optional phHeight As Integer = 100)
        Slike.Add(New SlikaObjekt(Putanja, XPoz, YPoz, phWidth, phHeight))
    End Sub

    Public Sub Linija(X1 As Double, Y1 As Double, X2 As Double, Y2 As Double, Debljina As Integer)
        Linije.Add(New LinijaObjekt(X1, Y1, X2, Y2, Debljina))
    End Sub
End Class

Public Class ReportFutter
    Public Tekstovi As New List(Of TekstObjekt)
    Public Slike As New List(Of SlikaObjekt)
    Public Linije As New List(Of LinijaObjekt)

    Public Property GornjaMargina As Double = 400 ' Default bottom margin for footer
    Public Property Visina As Double = 0
    Public Property GapDoDetalja As Double = 10 ' Default bottom margin for footer
    Public Property SumaField As String
    Public Property SumaPozition As XPoint
    Public Property SumaFont As XFont
    Public Property SumaIznos As Double
    Public Property SumaFormat As String = "###,###,###,##0.00"

    Public Sub Tekst(Tekst As String, XPoz As Double, YPoz As Double, Optional phFont As XFont = Nothing, Optional phFontSize As Integer = 12)
        Tekstovi.Add(New TekstObjekt(Tekst, XPoz, YPoz, phFont, phFontSize))
    End Sub

    Public Sub Slika(Putanja As String, XPoz As Double, YPoz As Double, Optional phWidth As Integer = 100, Optional phHeight As Integer = 100)
        Slike.Add(New SlikaObjekt(Putanja, XPoz, YPoz, phWidth, phHeight))
    End Sub

    Public Sub Linija(X1 As Double, Y1 As Double, X2 As Double, Y2 As Double, Debljina As Integer)
        Linije.Add(New LinijaObjekt(X1, Y1, X2, Y2, Debljina))
    End Sub
End Class

#Region "Objekti za PDFDokument"
Public Class TekstObjekt
    Public Property Tekst As String
    Public Property XPoz As Double
    Public Property YPoz As Double
    Public Property phFont As XFont
    Public Property phFontSize As Integer
    Public Sub New(Tekst As String, XPoz As Double, YPoz As Double, Optional phFont As XFont = Nothing, Optional phFontSize As Integer = 12)
        Me.Tekst = Tekst
        Me.XPoz = XPoz
        Me.YPoz = YPoz
        Me.phFont = phFont
        Me.phFontSize = phFontSize
    End Sub
End Class

Public Class SlikaObjekt
    Public Property Putanja As String
    Public Property XPoz As Double
    Public Property YPoz As Double
    Public Property phWidth As Integer
    Public Property phHeight As Integer
    Public Sub New(Putanja As String, XPoz As Double, YPoz As Double, Optional phWidth As Integer = 2, Optional phHeight As Integer = 2)
        Me.Putanja = Putanja
        Me.XPoz = XPoz
        Me.YPoz = YPoz
        Me.phWidth = phWidth
        Me.phHeight = phHeight
    End Sub
End Class

Public Class LinijaObjekt
    Public Property X1 As Double
    Public Property Y1 As Double
    Public Property X2 As Double
    Public Property Y2 As Double
    Public Debljina As Double = 1 ' Default line thickness
    Public Sub New(X1 As Double, Y1 As Double, X2 As Double, Y2 As Double, Debljina As Double)
        Me.X1 = X1
        Me.Y1 = Y1
        Me.X2 = X2
        Me.Y2 = Y2
        Me.Debljina = Debljina
    End Sub

    Public Sub New()

    End Sub
End Class
#End Region

#Region "Wraper za PDFSharp"
Public Class DrawHelper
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

    Enum Poravnanje
        Levo
        Centrirano
        Desno
    End Enum

    Public Sub Linija(gfx As XGraphics, StartnaPozicija As XPoint, Duzina As Integer, Boja As XColor, Optional Debljina As Double = 0.1)
        Dim xpen As XPen = New XPen(Boja)
        xpen.Width = Debljina
        gfx.DrawLine(xpen, StartnaPozicija, New XPoint(Duzina, StartnaPozicija.Y))
    End Sub

    Public Sub Linija(gfx As XGraphics, xPoz1 As Double, yPoz1 As Double, xPoz2 As Double, yPoz2 As Double, Boja As XColor, Optional Debljina As Double = 0.1)
        Dim xpen As XPen = New XPen(Boja)
        xpen.Width = Debljina
        gfx.DrawLine(xpen, xPoz1, yPoz1, xPoz2, yPoz2)
    End Sub

    Public Sub Tekst(gfx As XGraphics, sTekst As String, XPoz As Double, YPoz As Double, Optional cFont As XFont = Nothing, Optional Align As Poravnanje = Poravnanje.Levo, Optional pFormat As String = "")


        If cFont Is Nothing Then

            Dim FontTekst As XFont = New XFont("Arial", 8)

            Dim velicina As XSize = gfx.MeasureString(sTekst, FontTekst)
            If pFormat <> "" Then velicina = gfx.MeasureString(pFormat, FontTekst)
            Dim Rect As XRect = New XRect(XPoz, YPoz, velicina.Width, velicina.Height)

            If Align = Poravnanje.Levo Then
                gfx.DrawString(sTekst, FontTekst, XBrushes.Black, Rect, XStringFormats.CenterLeft)
            End If
            If Align = Poravnanje.Desno Then
                gfx.DrawString(sTekst, FontTekst, XBrushes.Black, Rect, XStringFormats.CenterRight)
            End If
        Else
            Dim velicina As XSize = gfx.MeasureString(sTekst, cFont)
            If pFormat <> "" Then velicina = gfx.MeasureString(pFormat, cFont)

            Dim Rect As XRect = New XRect(XPoz, YPoz, velicina.Width, velicina.Height)
            If Align = Poravnanje.Levo Then
                gfx.DrawString(sTekst, cFont, XBrushes.Black, Rect, XStringFormats.CenterLeft)
            End If
            If Align = Poravnanje.Desno Then
                gfx.DrawString(sTekst, cFont, XBrushes.Black, Rect, XStringFormats.CenterRight)
            End If
        End If
    End Sub

    Public Sub DrawPng(gfx As XGraphics, pngPath As String, x As Double, y As Double, Optional relwith As Double = 1, Optional relheight As Double = 1)

        Dim image As XImage = XImage.FromFile(pngPath)

        Dim width As Double = image.PixelWidth * 72 / image.HorizontalResolution
        Dim height As Double = image.PixelHeight * 72 / image.HorizontalResolution

        gfx.DrawImage(image, x, y, width / relwith, height / relheight)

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
End Class
#End Region
