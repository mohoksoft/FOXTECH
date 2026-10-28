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
    Private ReadOnly logFilePath As String = AppDomain.CurrentDomain.BaseDirectory & "\log.txt"

    Public Sub Log(message As String)
        SyncLock lockObj
            Try
                ' Ensure the directory exists
                Dim logDirectory As String = Path.GetDirectoryName(logFilePath)
                If Not String.IsNullOrEmpty(logDirectory) AndAlso Not Directory.Exists(logDirectory) Then
                    Directory.CreateDirectory(logDirectory)
                End If

                ' Append text to the log file
                Using writer As New StreamWriter(logFilePath, True)
                    writer.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - {message}")
                End Using
            Catch ex As Exception
                ' If logging fails, you might want to handle this (e.g., write to event log)
                Debug.WriteLine($"Failed to write to log: {ex.Message}")
            End Try
        End SyncLock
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
