Imports System.Data
Imports System.Data.SqlClient
Imports System.Globalization
Imports System.IO

Module Globalne
    Public Veza As SqlConnection

    Public ArtikliStavke As List(Of Artikal)
    Public FRStavke As New List(Of FiskalniRacunStavka)()

    Public KonekcijaAPI As String = "http://192.168.1.11:7036/MPLocal"
    Public KonekcijaWeb As String = "http://185.190.153.249/:7270/Maloprodaja"
    Public LocalHost As Boolean = False

    Public PrijavljenaProdavnica As Integer
    Public PrijavljenaKasa As Integer
    Public PFRBrojKase As String
    Public PrijavljeniBCPrinter As String

    Public Kineski As Boolean

    Public NivoPristupa As Integer
    Public UserName As String = "admin"
    Public Password As String = "admin"

    Public OsnovnaVrstaRacuna As Integer = 1
    Public OsnovnaIdentifikacija As Integer = 10
    Public OsnovnaVrstaPlacanja As Integer = 1
    Public OsnovnaTransakcija As Integer = 1
    Public OsnovnaPoreskaStopa As Integer = 2
    Public OsnovnaPoreskaStopaPIN As Integer

    Public LokacijaFiskalnogTXT As String = My.Computer.FileSystem.SpecialDirectories.MyDocuments & "\"
    Public LokacijaProdajaDBF As String = My.Computer.FileSystem.SpecialDirectories.MyDocuments & "\"


    Public Recnik As New TranslatedWords
    Public UpdateResult As New UpdateInfo

    Public DisplayPort As String = "COM1"
    Public TekuciDokument As String
    Public StampaNalepnicaPriUnosu As Boolean = True
    Public NalepnicaDatum As Boolean = False
    Public DokumentacioniPut As New List(Of String)
    Public KojaNalepnica As String
    Public ValutaZaNalepnicu As String

    Public VrstaImporta As String

    Public LozinkaPromet As String

    Public WSClientID As Integer = 0

    Public sufMain As StampaUlazFront = New StampaUlazFront()
    Public NovaSifraIzUlaza As Long = 0
    Public LokacijaIzUlaza As String = ""

    Public EMailZaPromet As String
    Public TerminZaPromet As String
    Public EMailZaKnjigovodju As String

    Public SekvencaZaTrazenje As String = ""

    Public HelpSQL As Boolean = False

    Structure paramet
        Dim Broj As Long
        Dim BrojString As String
        Dim ID As Long
        Dim BrojDokumenta As Long
        Dim Sifra As Long
        Dim Rbr As Integer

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

    Public Function IsWebSocketSupported() As Boolean
        Dim v = Environment.OSVersion.Version
        ' Win10 = major 10
        Return v.Major >= 10
    End Function

    ' Pretraga naziva: bilo koji deo teksta, bez obzira na velika/mala slova
    ' ("sport" nalazi i "Sportska oprema" i "Oprema za sport")
    Public Function SadrziDeo(naziv As String, trazi As String) As Boolean
        If String.IsNullOrEmpty(naziv) OrElse trazi Is Nothing Then Return False
        Return naziv.IndexOf(trazi.Trim(), StringComparison.CurrentCultureIgnoreCase) >= 0
    End Function

    Public Function TraziArtikle(lProizvodi As List(Of Artikal), stasetrazi As String)
        Dim resp As New List(Of Artikal)

        resp = lProizvodi.Where(Function(x) x.Sifra.ToString Like stasetrazi & "*").ToList()
        If resp.Count = 0 Then
            '    Dim af As New ArtikliFront
            '    af.Prodavnica = PrijavljenaProdavnica
            '    af.modulGrid = modulGrid
            '    af.sPanel = tbPanel
            '    af.mainPanel = mainPanel
            '    af.Artikli = tmpArts
            '    af.SetInterface()
            'Else
            resp = lProizvodi.Where(Function(x) SadrziDeo(x.NazivSrpski, stasetrazi)).ToList()
            If resp.Count = 0 Then
                '    Dim af As New ArtikliFront
                '    af.Prodavnica = PrijavljenaProdavnica
                '    af.modulGrid = modulGrid
                '    af.sPanel = tbPanel
                '    af.mainPanel = mainPanel
                '    af.Artikli = tmpArts
                '    af.SetInterface()
                'Else
                resp = lProizvodi.Where(Function(x) SadrziDeo(x.NazivKineski, stasetrazi)).ToList()
                If resp.Count = 0 Then
                    '    Dim af As New ArtikliFront
                    '    af.Prodavnica = PrijavljenaProdavnica
                    '    af.modulGrid = modulGrid
                    '    af.sPanel = tbPanel
                    '    af.mainPanel = mainPanel
                    '    af.Artikli = tmpArts
                    '    af.SetInterface()
                    'Else
                    MessageBox.Show(Recnik.DajRec("Nema rezultata pretrage", Kineski), Recnik.DajRec("Pretraga", Kineski), MessageBoxButton.OK, MessageBoxImage.Information)
                End If
            End If
        End If

        Return resp
    End Function

End Module
