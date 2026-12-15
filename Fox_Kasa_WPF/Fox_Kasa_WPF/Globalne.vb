Imports System.Data
Imports System.Data.SqlClient
Imports System.Globalization
Imports System.IO
Imports System.Net.Http

Module Globalne
    Public Veza As SqlConnection

    Public ArtikliStavke As List(Of Artikal)
    Public FRStavke As New List(Of FiskalniRacunStavka)()

    Public KonekcijaAPI As String = "http://192.168.1.11:7036/MPLocal"
    Public KonekcijaWeb As String = "http://185.190.153.249/:7270/Maloprodaja"
    Public LocalHost As Boolean = False
    Public connString As String

    Public httpClient = New HttpClient()

    Public PrijavljenaProdavnica As Integer
    Public PrijavljenaKasaSifra As Integer
    Public PrijavljenaKasa As String
    Public PrijavljenaKasaLozinka As String
    Public LozinkaSumaNefiskalizovani As String

    Public LogovanjeKasira As Boolean
    Public PrijavljeniKasirSifra As Integer = 0
    Public PrijavljeniKasirIme As String = "RADNIK"
    Public PrijavljeniKasirLozinka As String = ""

    Public Kineski As Boolean

    Public NivoPristupa As Integer

    Public OsnovnaVrstaRacuna As Integer = 1
    Public OsnovnaIdentifikacija As Integer = 10
    Public OsnovnaVrstaPlacanja As Integer = 1
    Public OsnovnaTransakcija As Integer = 1
    Public OsnovnaPoreskaStopa As Integer = 2

    Public LokacijaFiskalnogTXT As String = "C:\Fis4InMid\Transfer\out\"
    Public LokacijaFiskalnogTXT2 As String = "C:\Fis4InMid\Transfer\"
    Public NazivFajla As String = "suf.in"

    Public AnyDeskPath As String
    Public LokacijaSufOutFajla As String
    Public LokacijaSufInFajla As String

    Public Valuta As String

    Public Cena1Din As Boolean
    Public Vaucer As Boolean
    Public PIB As String

    Public SufTimOut As Integer

    Public Recnik As New TranslatedWords
    Public UpdateResult As New UpdateInfo

    Public DisplayPort As String = "COM1"
    Public Displej As New POSDisplay
    Public PortOK As Boolean = False
    Public PrvaPrijava As Boolean = False
    Public SetProdavnice As New Setovanja

    Public StampaPrilogaDirektnoNaStampac As Boolean = False

    Public IPAdresaPOS As String = ""
    Public PortPOS As Integer = 0
    Public KarticaIznos As Double = 0.0
    Public KarticaStatus As String = ""
    Public POSStampaSlip As Boolean = False
    Public POSUredjajPrikljucen As Boolean = True

    Structure paramet
        Dim Broj As Long
        Dim BrojFiskalnogRacuna As Integer
        Dim IznosFiskalnogRacuna As Double
        Dim DatumFiskalnogRacuna As Date
        Dim RefundacijaBrojFiskalnogRacuna As Integer
        Dim RefundacijaReferentniDokument As String
        Dim RefundacijaReferentnoVreme As String
        Dim PredracunBrojFiskalnogRacuna As Integer
        Dim PredracunReferentniDokument As String
        Dim PredracunReferentnoVreme As String
        Dim PredracunNoviBroj As Integer
        Dim Refundacija As Boolean
        Dim Predracun As Boolean
        Dim BrojString As String
        Dim ID As Long
        Dim BrojDokumenta As Long
        Dim Sifra As Long
        Dim Rbr As Integer
        Dim OdustaniOdFiskalizacije As Boolean
    End Structure
    Public Parametri As paramet




#Region "GetData/InsertData"
    Function GetData(sqlCommand As String) As DataTable
        Dim table As New DataTable
        Dim cmd As SqlCommand
        Dim da As New SqlDataAdapter

        cmd = New SqlCommand(sqlCommand, Veza)
        da.SelectCommand = cmd
        table.Locale = CultureInfo.InvariantCulture

        da.Fill(table)
        da.Dispose()
        cmd.Dispose()

        Return table
        table.Dispose()
    End Function
    Sub InsertData(sqlCommand As String, Optional Parametar As SqlParameter = Nothing)
        Dim cmd As SqlCommand

        If IsNothing(Parametar) = False Then
            cmd = New SqlCommand(sqlCommand, Veza)
            cmd.Parameters.Add(Parametar)
        Else
            cmd = New SqlCommand(sqlCommand, Veza)
        End If


        cmd.ExecuteNonQuery()
        cmd.Dispose()
    End Sub

#End Region
    Private ReadOnly lockObj As New Object()
    ' Logovi: folder LOG pored EXE fajla, jedan fajl po danu: LOG\log_yyyyMMdd.txt (npr. log_20261208.txt).
    ' Ako u folder programa ne moze da se pise (npr. Program Files bez prava), log ide u
    ' %LOCALAPPDATA%\FOX Kasa\LOG, sa istim nazivima fajlova.
    Public ReadOnly LogFolder As String = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "LOG")
    Private ReadOnly LogFolderRezervni As String =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FOX Kasa", "LOG")

    Public Sub Log(message As String)
        SyncLock lockObj
            Dim sada As DateTime = DateTime.Now
            Dim red As String = $"{sada:yyyy-MM-dd HH:mm:ss} - {message}"
            Dim nazivFajla As String = $"log_{sada:yyyyMMdd}.txt"
            For Each folder As String In {LogFolder, LogFolderRezervni}
                Try
                    Directory.CreateDirectory(folder)
                    Using writer As New StreamWriter(Path.Combine(folder, nazivFajla), True)
                        writer.WriteLine(red)
                    End Using
                    Exit For
                Catch ex As Exception
                    Debug.WriteLine($"Upis u log nije uspeo ({folder}): {ex.Message}")
                End Try
            Next
        End SyncLock
    End Sub

    ' Brise logove starije od zadatog broja dana (u oba foldera LOG). Datum se cita iz naziva fajla
    ' (log_yyyyMMdd.txt); brisu se samo fajlovi tog oblika, nista drugo iz foldera.
    ' Poziva se pri pokretanju kase; greska se samo upisuje u log.
    Public Sub ObrisiStareLogove(Optional dana As Integer = 90)
        Dim granica As Date = Date.Today.AddDays(-dana)
        Dim obrisano As Integer = 0
        For Each folder As String In {LogFolder, LogFolderRezervni}
            Try
                If Not Directory.Exists(folder) Then Continue For
                For Each fajl As String In Directory.GetFiles(folder, "log_????????.txt")
                    Dim datum As Date
                    If Not Date.TryParseExact(Path.GetFileNameWithoutExtension(fajl).Substring(4), "yyyyMMdd",
                                              CultureInfo.InvariantCulture, DateTimeStyles.None, datum) Then Continue For
                    If datum >= granica Then Continue For
                    Try
                        File.Delete(fajl)
                        obrisano += 1
                    Catch ex As Exception
                        Log($"Brisanje starog loga {Path.GetFileName(fajl)}: {ex.Message}")
                    End Try
                Next
            Catch ex As Exception
                Log($"Brisanje starih logova ({folder}): {ex.Message}")
            End Try
        Next
        If obrisano > 0 Then Log($"Obrisano starih logova (starijih od {dana} dana): {obrisano}")
    End Sub

    Public Function AreColumnsNumericLive(grid As DataGrid, ParamArray columnNames() As String) As Boolean
        For Each item In grid.Items
            ' Preskoči prazne redove (npr. novi red)
            If item Is Nothing Then Continue For

            For Each colName As String In columnNames
                ' Pronađi kolonu po imenu
                Dim col = grid.Columns.FirstOrDefault(Function(c)
                                                          Dim binding = TryCast(c, DataGridBoundColumn)
                                                          If binding IsNot Nothing Then
                                                              Dim path = TryCast(binding.Binding, Binding)
                                                              Return path IsNot Nothing AndAlso path.Path.Path.Equals(colName, StringComparison.OrdinalIgnoreCase)
                                                          End If
                                                          Return False
                                                      End Function)
                If col Is Nothing Then Return False

                ' Uzimamo vrednost iz itema (iz bound property-ja)
                Dim prop = item.GetType().GetProperty(colName)
                If prop Is Nothing Then Return False

                Dim cellValue As Object = prop.GetValue(item)
                Dim cellText As String = If(cellValue IsNot Nothing, cellValue.ToString(), "")

                ' Ako je trenutno editovana ćelija, probaj uzeti vrednost iz TextBox-a
                If grid.CurrentCell <> Nothing AndAlso
           grid.CurrentCell.Column Is col AndAlso
           grid.IsKeyboardFocusWithin Then

                    Dim editingElement = TryCast(grid.CurrentColumn.GetCellContent(item), TextBox)
                    If editingElement IsNot Nothing Then
                        cellText = editingElement.Text
                    End If
                End If

                ' Dozvoli prazno polje
                If String.IsNullOrWhiteSpace(cellText) Then Continue For

                ' Proveri da li je broj
                Dim dummy As Double
                If Not Double.TryParse(cellText, dummy) Then
                    Return False
                End If
            Next
        Next

        Return True
    End Function
End Module
