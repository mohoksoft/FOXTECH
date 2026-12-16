Imports System.Data
Imports System.Data.Odbc
Imports System.Data.OleDb
Imports System.Globalization
Imports Microsoft.WindowsAPICodePack.Dialogs

Public Class winImport
    Dim CancelUpis As Boolean = False
    Dim NeUpisani As List(Of NeUpisaniArtikli) = New List(Of NeUpisaniArtikli)

    Private Sub Window_Loaded(sender As Object, e As RoutedEventArgs)
        Select Case VrstaImporta
            Case "DB"
                Title = Recnik.DajRec("Uvoz artikala iz DBF baze", Kineski)
                lblLokacija.Content = Recnik.DajRec("Lokacija DBF baze:", Kineski)
            Case "Excel"
                Title = Recnik.DajRec("Uvoz artikala iz Excel fajla", Kineski)
                lblLokacija.Content = Recnik.DajRec("Lokacija Excel fajla:", Kineski)
        End Select
        tbNeUpisani.Text = Recnik.DajRec("Neupisani", Kineski)
        tbCancel.Text = Recnik.DajRec("Odustani", Kineski)
    End Sub

    Private Async Sub cmdFile_Click(sender As Object, e As RoutedEventArgs)
        Dim dialog As New CommonOpenFileDialog()
        dialog.IsFolderPicker = True

        Select Case VrstaImporta
            Case "DB"
                dialog.Title = Recnik.DajRec("Odaberite folder sa DBF datotekama", Kineski)

                If dialog.ShowDialog() = CommonFileDialogResult.Ok Then
                    Cursor = Cursors.Wait

                    Dim filePath As String = dialog.FileName
                    txtFile.Text = filePath

                    If Not String.IsNullOrEmpty(filePath) Then
                        lblStatus.Content = Recnik.DajRec("Učitavanje artikala iz DBF baze...", Kineski)
                        Dim connString As String = $"Driver={{Microsoft Visual FoxPro Driver}};SourceType=DBF;SourceDB={filePath};Exclusive=No;"
                        Dim arts As New List(Of Artikal)
                        arts = DajDBFArtikle(connString, pgbImport)
                        pgbImport.Visibility = Visibility.Hidden
                        lblStatus.Content = Recnik.DajRec("Učitavanje artikala iz DBF baze završeno. ", Kineski) & arts.Count.ToString

                        lblStatusSQL.Content = Recnik.DajRec("Upis artikala u SQL bazu ", Kineski)
                        brdSQL.BorderBrush = Brushes.Green
                        cmdCancel.Visibility = Visibility.Visible

                        Dim r As Response = Await UpisArtikalaUSQL(arts, pgbImportSQL)
                        lblStatusSQLEnd.Content = Recnik.DajRec("Upis artikala u SQL bazu završen. ", Kineski) & r.Message
                        cmdCancel.Visibility = Visibility.Hidden
                    End If

                    Cursor = Cursors.Arrow
                End If
            Case "Excel"
                dialog.Title = Recnik.DajRec("Odaberite Excel fajl", Kineski)
                dialog.IsFolderPicker = False
                dialog.Filters.Add(New CommonFileDialogFilter(Recnik.DajRec("Excel fajlovi", Kineski), "*.xlsx;*.xls"))

                If dialog.ShowDialog() = CommonFileDialogResult.Ok Then
                    Cursor = Cursors.Wait

                    Dim filePath As String = dialog.FileName
                    txtFile.Text = filePath

                    If Not String.IsNullOrEmpty(filePath) Then
                        lblStatus.Content = Recnik.DajRec("Učitavanje artikala iz Excel tabele...", Kineski)
                        Dim arts As New List(Of Artikal)
                        arts = ImportArtikalaIzExcela(filePath, pgbImport)

                        arts.RemoveAll(Function(a) a.Sifra = 0)
                        arts.RemoveAll(Function(a) a.Sifra = Nothing)
                        arts.RemoveAll(Function(a) a.NazivSrpski = "")
                        arts.RemoveAll(Function(a) a.NazivSrpski = Nothing)

                        pgbImport.Visibility = Visibility.Hidden
                        lblStatus.Content = Recnik.DajRec("Učitavanje artikala iz Excel tabele baze završeno. ", Kineski) & arts.Count.ToString

                        lblStatusSQL.Content = Recnik.DajRec("Upis artikala u SQL bazu ", Kineski)
                        brdSQL.BorderBrush = Brushes.Green
                        cmdCancel.Visibility = Visibility.Visible

                        arts = arts.OrderBy(Function(x) x.Sifra).ToList()

                        Dim r As Response = Await UpisArtikalaUSQL(arts, pgbImportSQL)
                        lblStatusSQLEnd.Content = Recnik.DajRec("Upis artikala u SQL bazu završen. ", Kineski) & r.Message
                        cmdCancel.Visibility = Visibility.Hidden
                    End If

                    Cursor = Cursors.Arrow
                End If
        End Select

    End Sub

    Public Function DajDBFArtikle(conString As String, pgb As ProgressBar) As List(Of Artikal)
        Dim resp As List(Of Artikal) = New List(Of Artikal)
        Dim negativ As Integer = -1
        Try
            Dim command As OdbcCommand = New OdbcCommand("SELECT * FROM Lager ")

            Using connection As OdbcConnection = New OdbcConnection(conString)
                command.Connection = connection
                connection.Open()
                Using reader As OdbcDataReader = command.ExecuteReader()

                    Dim cmdCount As New OdbcCommand("SELECT COUNT(*) FROM Lager", connection)
                    Dim totalRows As Integer = Convert.ToInt32(cmdCount.ExecuteScalar())

                    If reader.HasRows Then
                        pgb.Maximum = 100
                        pgb.Value = 0
                        pgb.Visibility = Visibility.Visible

                        Dim x As Double = 100.0 / totalRows

                        While reader.Read()
                            Dim art As New Artikal
                            art.Prodavnica = PrijavljenaProdavnica
                            If IsNumeric(reader("sifra_art").ToString.Trim) Then
                                Dim sifra = reader("sifra_art").ToString.Trim
                                sifra = sifra.Replace(".", " ")
                                art.Sifra = Convert.ToInt32(sifra.ToString.Trim)
                            Else
                                art.Sifra = negativ
                                negativ -= 1
                            End If

                            art.BarCod = reader("barkod").ToString().Trim
                            art.Cena = Convert.ToDouble(reader("cena"))
                            art.KataloskiBroj = reader("kataloski").ToString().Trim
                            art.NazivKineski = reader("naziv1").ToString().Trim
                            art.NazivSrpski = reader("naziv_art").ToString().Trim
                            art.JedinicaMere = reader("jm").ToString().Trim
                            art.Zaliha = Convert.ToDouble(reader("stanje"))
                            art.Opis = ""
                            ' DBF tarifa -> poreska stopa (import namerno bez PIN provere)
                            Select Case reader("tarifa").ToString.Trim.ToUpper
                                Case "0", "A"
                                    art.TipPoreskeStope = 0
                                Case "D"
                                    art.TipPoreskeStope = OsnovnaPoreskaStopa
                                Case "E"
                                    art.TipPoreskeStope = 3
                            End Select
                            resp.Add(art)
                            pgb.Value += x
                        End While
                    Else
                        MsgBox(Recnik.DajRec("Nema artikala u bazi", Kineski), MsgBoxStyle.Information, Recnik.DajRec("Upozorenje", Kineski))
                    End If
                    reader.Close()
                End Using
            End Using
        Catch ex As Exception
            MsgBox(Recnik.DajRec("Greška prilikom čitanja DBF baze: ", Kineski) & ex.Message, MsgBoxStyle.Critical, Recnik.DajRec("Greška", Kineski))
        End Try

        Return resp
    End Function

    Public Async Function UpisArtikalaUSQL(arts As List(Of Artikal), pgb As ProgressBar) As Task(Of Response)

        pgb.Maximum = 100
        pgb.Value = 0
        pgb.Visibility = Visibility.Visible
        Dim totalRows As Integer = arts.Count
        Dim x As Double = 100.0 / totalRows
        Dim UpisanoArtikala As Integer = 0
        Dim resp As New Response With {
            .Status = "OK",
            .Message = ""
        }
        Dim n As Integer = 0
        Await Task.Run(Async Function()
                           For n = 0 To arts.Count - 1
                               If arts(n).Sifra > 0 Then
                                   resp = Await SnimiArtikal(arts(n), True)
                                   If CancelUpis Then
                                       resp.Status = "Canceled"
                                       Exit For
                                   End If
                                   If resp.Status = "OK" Then
                                       UpisanoArtikala += 1
                                       Dispatcher.Invoke(Sub()
                                                             pgb.Value += x
                                                             txtUpis.Text = arts(n).Sifra & " " & arts(n).NazivSrpski & vbCrLf
                                                             lblStatusSQL.Content = Recnik.DajRec("Upis artikala u SQL bazu ", Kineski) & pgb.Value.ToString("##0") & "%"
                                                         End Sub)
                                   Else
                                       Dispatcher.Invoke(Sub()
                                                             txtUpis.Text = arts(n).Sifra & " " & arts(n).NazivSrpski & " " & Recnik.DajRec("Artikal već postoji. Preskačem...", Kineski)
                                                             lblStatusSQL.Content = Recnik.DajRec("Upis artikala u SQL bazu ", Kineski) & pgb.Value.ToString("##0") & "%"
                                                             Dim nua As New NeUpisaniArtikli With {
                                                                 .Art = arts(n),
                                                                 .Razlog = resp.Message
                                                             }
                                                             NeUpisani.Add(nua)
                                                             'cmdNeUpisani.Visibility = Visibility.Visible
                                                         End Sub)
                                   End If
                               End If
                           Next
                       End Function)
        resp.Message = Recnik.DajRec("Upisano artikala: ", Kineski) & UpisanoArtikala

        Return resp
    End Function

    Private Sub cmdCancel_Click(sender As Object, e As RoutedEventArgs)
        CancelUpis = True
    End Sub

    Private Sub cmdOK_Click(sender As Object, e As RoutedEventArgs)
        Close()
    End Sub

    Public Function ImportArtikalaIzExcela(putanja As String, pgbE As ProgressBar) As List(Of Artikal)
        Dim lista As New List(Of Artikal)

        Dim ext = IO.Path.GetExtension(putanja).ToLower()
        Dim connStr As String

        ' IMEX=1 → sve kolone se čitaju kao tekst (sprečava gubljenje podataka)
        If ext = ".xls" Then
            connStr = $"Provider=Microsoft.Jet.OLEDB.4.0;Data Source={putanja};Extended Properties='Excel 8.0;HDR=YES;IMEX=1;'"
        Else
            connStr = $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={putanja};Extended Properties='Excel 12.0 Xml;HDR=YES;IMEX=1;'"
        End If

        Using conn As New OleDbConnection(connStr)
            conn.Open()

            ' Prvi sheet
            Dim dt As DataTable = conn.GetOleDbSchemaTable(OleDbSchemaGuid.Tables, Nothing)
            Dim sheet As String = dt.Rows(0)("TABLE_NAME").ToString()

            Dim cmd As New OleDbCommand($"SELECT SIFRA_ART, BARKOD, NAZIV_ART, CENA, 中文名称 FROM [{sheet}]", conn)

            Dim reader As OleDbDataReader = cmd.ExecuteReader()

            pgbE.Maximum = 100
            pgbE.Value = 0
            pgbE.Visibility = Visibility.Visible
            Dim totalRows As Integer = dt.Rows.Count
            Dim x As Double = 100.0 / totalRows

            While reader.Read()
                Dim a As New ExcelArtikal()

                ' ---- SIFRA_ART (Integer) ----
                Dim sifraTxt As String = reader("SIFRA_ART").ToString().Trim()
                Dim sifraVal As Integer = 0
                Integer.TryParse(sifraTxt, sifraVal)
                a.SIFRA_ART = sifraVal

                ' ---- BARKOD ----
                a.BARKOD = reader("BARKOD").ToString().Trim()

                ' ---- NAZIV_ART ----
                a.NAZIV_ART = reader("NAZIV_ART").ToString().Trim()

                ' ---- CENA (Double) ----
                Dim cenaTxt As String = reader("CENA").ToString().Trim().Replace(",", ".")
                Dim cenaVal As Double = 0
                Double.TryParse(cenaTxt, NumberStyles.Any, CultureInfo.InvariantCulture, cenaVal)
                a.CENA = cenaVal

                ' ---- NAZIV_KINESKI ----
                a.NAZIV_KINESKI = reader("中文名称").ToString().Trim()

                Dim art As New Artikal
                art.Prodavnica = PrijavljenaProdavnica
                art.Grupa = 0
                art.Opis = ""
                art.KataloskiBroj = ""
                art.JedinicaMere = "kom"
                art.Pasivan = False
                art.Zaliha = 0
                art.Sifra = Convert.ToInt32(a.SIFRA_ART)
                art.BarCod = a.BARKOD
                art.NazivSrpski = a.NAZIV_ART
                art.Cena = Convert.ToDouble(a.CENA)
                art.NazivKineski = a.NAZIV_KINESKI
                art.TipPoreskeStope = 2 ' Default D

                lista.Add(art)

                pgbE.Value += x
            End While

            reader.Close()
        End Using

        Return lista
    End Function

    Private Sub cmdNeUpisani_Click(sender As Object, e As RoutedEventArgs)
        Dim lstNua As New TextBlock
        For Each nua As NeUpisaniArtikli In NeUpisani
            lstNua.Text &= nua.Art.Sifra & " " & nua.Art.NazivSrpski & " - " & nua.Razlog & vbCrLf
        Next

        Me.AddChild(lstNua.Text)

    End Sub
End Class

Public Class ExcelArtikal
    Public Property SIFRA_ART As Integer
    Public Property BARKOD As String
    Public Property NAZIV_ART As String
    Public Property CENA As Double
    Public Property NAZIV_KINESKI As String
End Class

Public Class NeUpisaniArtikli

    Public Property Art As New Artikal
    Public Property Razlog As String
End Class

