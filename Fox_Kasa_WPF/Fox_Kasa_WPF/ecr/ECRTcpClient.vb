Imports System.IO
Imports System.Net.Sockets
Imports System.Text
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Xml
Imports Newtonsoft.Json
Imports Newtonsoft.Json.Linq

Public Class ECRTcpClient
    Implements IDisposable

    Private _client As TcpClient
    Private _stream As NetworkStream
    Private _tokenSource As CancellationTokenSource
    Private _isConnected As Boolean
    Private _buffer As Byte()
    Private _lockObject As New Object() ' Za thread-safe slanje

    Public Event DataReceived As EventHandler(Of ECRData)
    Public Event ConnectionStateChanged As EventHandler(Of Boolean)
    Public Event ErrorOccurred As EventHandler(Of String)
    Public Event DataSent As EventHandler(Of String) ' Novi event za potvrdu slanja
    Public Event DebugInfo As EventHandler(Of String) ' Novi debug event

    Public ReadOnly Property IsConnected As Boolean
        Get
            Return _isConnected
        End Get
    End Property

    Public Sub New()
        _buffer = New Byte(4095) {}
        _tokenSource = New CancellationTokenSource()
    End Sub

    Public Async Function ConnectAsync(ipAddress As String, port As Integer) As Task(Of Boolean)
        Try
            RaiseEvent DebugInfo(Me, $"Pokušaj konekcije na {ipAddress}:{port}")

            _client = New TcpClient()
            _client.ReceiveTimeout = 0 ' Bez timeouta - čekaj beskonačno
            _client.SendTimeout = 5000
            _client.NoDelay = True ' Isključi Nagle algoritam za brži odgovor

            Await _client.ConnectAsync(ipAddress, port)
            _stream = _client.GetStream()
            _isConnected = True

            RaiseEvent DebugInfo(Me, "Konekcija uspostavljena!")
            RaiseEvent ConnectionStateChanged(Me, True)

            ' Provjeri odmah da li ima podataka u baferu
            If _stream.DataAvailable Then
                RaiseEvent DebugInfo(Me, $"Podaci već dostupni u stream-u: {_stream.DataAvailable}")
            End If

            ' Pokreni kontinuirano čitanje
            StartContinuousReading()

            ' Pošalji inicijalnu komandu za sinhronizaciju (ako ECR to očekuje)
            Await SendInitializationCommand()

            Return True
        Catch ex As Exception
            RaiseEvent DebugInfo(Me, $"Greška pri konekciji: {ex.Message}")
            RaiseEvent ErrorOccurred(Me, $"Greška pri konekciji: {ex.Message}")
            Return False
        End Try
    End Function


    Private Async Function ReadDataContinuouslyAsync(token As CancellationToken) As Task
        Dim messageBuffer As New StringBuilder()

        While Not token.IsCancellationRequested AndAlso _isConnected
            Try
                If _stream Is Nothing OrElse Not _client.Connected Then
                    Exit While
                End If

                ' Čitanje podataka - blokira dok ne dođu podaci
                Dim bytesRead As Integer = Await _stream.ReadAsync(_buffer, 0, _buffer.Length, token)

                If bytesRead > 0 Then
                    ' Dodaj pročitane bajtove u messageBuffer
                    Dim chunk As String = Encoding.UTF8.GetString(_buffer, 0, bytesRead)
                    messageBuffer.Append(chunk)

                    ' Provera da li je poruka kompletna (prilagodite delimiter)
                    Dim fullMessage As String = messageBuffer.ToString()

                    ' Ako ECR koristi novi red kao delimiter
                    If fullMessage.Contains(vbCrLf) Then
                        Dim messages As String() = fullMessage.Split({vbCrLf}, StringSplitOptions.RemoveEmptyEntries)

                        For Each msg In messages
                            If Not String.IsNullOrWhiteSpace(msg) Then
                                Dim ecrData As New ECRData(msg.Trim())
                                RaiseEvent DataReceived(Me, ecrData)
                            End If
                        Next

                        messageBuffer.Clear()
                    End If
                End If

                ' Kratka pauza da se ne opterećuje CPU
                Await Task.Delay(10, token)

            Catch ex As OperationCanceledException
                Exit While
            Catch ex As ObjectDisposedException
                Exit While
            Catch ex As IOException
                If _isConnected Then
                    RaiseEvent ErrorOccurred(Me, $"Greška u komunikaciji: {ex.Message}")
                End If
                Exit While
            Catch ex As Exception
                If _isConnected Then
                    RaiseEvent ErrorOccurred(Me, $"Neočekivana greška: {ex.Message}")
                End If
            End Try
        End While
    End Function

    Public Function DisconnectAsync() As Task
        Try
            _isConnected = False
            _tokenSource.Cancel()

            If _stream IsNot Nothing Then
                _stream.Close()
            End If

            If _client IsNot Nothing Then
                _client.Close()
                _client.Dispose()
            End If

            RaiseEvent ConnectionStateChanged(Me, False)
        Catch ex As Exception
            RaiseEvent ErrorOccurred(Me, $"Greška pri diskonekciji: {ex.Message}")
        End Try
        Return Task.CompletedTask
    End Function

    ''' <summary>
    ''' Šalje JSON string ECR uređaju
    ''' </summary>
    Public Function SendJsonAsync(jsonString As String) As Task(Of Boolean)
        If Not _isConnected OrElse _stream Is Nothing Then
            RaiseEvent ErrorOccurred(Me, "Nije moguće slati - nema aktivne konekcije")
            Return Task.FromResult(False)
        End If

        Try
            ' Osiguraj thread-safe pristup stream-u
            SyncLock _lockObject
                If _stream.CanWrite Then
                    ' Konvertuj JSON string u bajte
                    Dim dataToSend As Byte() = Encoding.UTF8.GetBytes(jsonString)

                    ' Pošalji podatke
                    _stream.Write(dataToSend, 0, dataToSend.Length)
                    _stream.Flush()

                    RaiseEvent DataSent(Me, jsonString)
                    Task.FromResult(True)
                Else
                    RaiseEvent ErrorOccurred(Me, "Stream nije dostupan za pisanje")
                    Task.FromResult(False)
                End If
            End SyncLock

        Catch ex As ObjectDisposedException
            RaiseEvent ErrorOccurred(Me, "Konekcija je zatvorena")
            Task.FromResult(False)
        Catch ex As IOException
            RaiseEvent ErrorOccurred(Me, $"IO greška pri slanju: {ex.Message}")
            Task.FromResult(False)
        Catch ex As Exception
            RaiseEvent ErrorOccurred(Me, $"Greška pri slanju JSON-a: {ex.Message}")
            Task.FromResult(False)
        End Try
        Return Task.FromResult(False)
    End Function

    Private Async Function SendInitializationCommand() As Task
        Try
            ' Neki ECR uređaji očekuju inicijalnu komandu
            ' Prilagodite prema dokumentaciji vašeg ECR-a
            'Dim initCommand As String = "{""command"":""init"",""protocol"":""json""}" & vbCrLf
            Dim initCommand As String = "{""header"":{
		        ""hash"":""829bd4cea76aed1ac239396227a03c43206f99e4a1d2e5508c80d60cb7962fe5c4e7323ba5aef98e70e79187754d4ffad7e9d0febf69810a68dccda77dd198a9"",
		        ""length"":190,
		        ""version"":""01""
	            },
	            ""request"":{
		        ""command"": {
			        ""general"": {
				        ""action"": ""init-request""
			            }
		            }
	            }
            }"
            Await SendRawDataAsync(initCommand)
            RaiseEvent DebugInfo(Me, "Poslata inicijalizaciona komanda")
        Catch ex As Exception
            RaiseEvent DebugInfo(Me, $"Greška pri inicijalizaciji: {ex.Message}")
        End Try
    End Function

    Private Sub StartContinuousReading()
        ' Koristimo dedicated thread za čitanje umjesto Task-a
        Dim readThread As New Thread(AddressOf ReadDataLoop)
        readThread.IsBackground = True
        readThread.Name = "ECR_ReadThread"
        readThread.Start()

        RaiseEvent DebugInfo(Me, "Pokrenut thread za kontinuirano čitanje")
    End Sub

    Private Sub ReadDataLoop()
        RaiseEvent DebugInfo(Me, "ReadDataLoop pokrenut - čekam podatke...")

        Dim messageBuffer As New StringBuilder()
        Dim singleByte(0) As Byte

        While _isConnected AndAlso _client IsNot Nothing AndAlso _client.Connected
            Try
                If _stream Is Nothing Then
                    RaiseEvent DebugInfo(Me, "Stream je null, izlazim iz petlje")
                    Exit While
                End If

                ' PROVJERA 1: Da li ima podataka prije čitanja
                If _stream.DataAvailable Then
                    RaiseEvent DebugInfo(Me, $"DataAvailable: {_stream.DataAvailable}")

                    ' Opcija A: Čitanje bajt po bajt (sigurnije za neke ECR uređaje)
                    'Dim bytesRead As Integer = _stream.Read(_buffer, 0, _buffer.Length)

                    ' Opcija B: Čitanje svega dostupnog
                    Dim availableData As New List(Of Byte)()

                    While _stream.DataAvailable
                        Dim bytesRead As Integer = _stream.Read(singleByte, 0, 1)
                        If bytesRead > 0 Then
                            availableData.Add(singleByte(0))

                            ' Provjeri da li smo dobili kompletnu poruku
                            ' ECR često koristi LF, CR, CR+LF ili specijalne karaktere
                            If singleByte(0) = &HA Then ' LF
                                Dim message As String = Encoding.UTF8.GetString(availableData.ToArray())
                                RaiseEvent DebugInfo(Me, $"Primljena kompletna poruka (LF): {message.Replace(vbCrLf, "\\n").Replace(vbLf, "\\n").Replace(vbCr, "\\r")}")

                                ProcessReceivedData(message)
                                availableData.Clear()
                            ElseIf singleByte(0) = &HD Then ' CR
                                ' Ako je samo CR bez LF
                                If Not _stream.DataAvailable Then
                                    Dim message As String = Encoding.UTF8.GetString(availableData.ToArray())
                                    RaiseEvent DebugInfo(Me, $"Primljena kompletna poruka (CR): {message}")
                                    ProcessReceivedData(message)
                                    availableData.Clear()
                                End If
                            End If
                        End If
                    End While

                    ' Ako je ostalo nešto u baferu (poruka bez terminatora)
                    If availableData.Count > 0 Then
                        Dim message As String = Encoding.UTF8.GetString(availableData.ToArray())
                        RaiseEvent DebugInfo(Me, $"Djelimična poruka: {message}")
                        messageBuffer.Append(message)

                        ' Provjeri da li imamo kompletan JSON
                        If IsCompleteJson(messageBuffer.ToString()) Then
                            Dim completeMessage As String = messageBuffer.ToString()
                            RaiseEvent DebugInfo(Me, $"Kompletan JSON detektovan: {completeMessage}")
                            ProcessReceivedData(completeMessage)
                            messageBuffer.Clear()
                        End If
                    End If

                Else
                    ' Nema podataka - kratko čekaj pa provjeri ponovo
                    ' Ovo sprečava 100% CPU opterećenje
                    Thread.Sleep(10)

                    ' Povremeno provjeri status konekcije
                    If _client IsNot Nothing AndAlso _client.Client IsNot Nothing Then
                        Dim isSocketConnected As Boolean = Not (_client.Client.Poll(1, SelectMode.SelectRead) AndAlso _client.Client.Available = 0)
                        If Not isSocketConnected Then
                            RaiseEvent DebugInfo(Me, "Socket je zatvoren sa druge strane!")
                            Exit While
                        End If
                    End If
                End If

            Catch ex As ObjectDisposedException
                RaiseEvent DebugInfo(Me, $"ObjectDisposedException: {ex.Message}")
                Exit While
            Catch ex As IOException
                RaiseEvent DebugInfo(Me, $"IOException u read loop-u: {ex.Message}")
                If _isConnected Then
                    RaiseEvent ErrorOccurred(Me, $"Greška u komunikaciji: {ex.Message}")
                    Task.Run(Async Function()
                                 Await DisconnectAsync()
                             End Function)
                End If
                Exit While
            Catch ex As OperationCanceledException
                RaiseEvent DebugInfo(Me, "Operacija otkazana")
                Exit While
            Catch ex As Exception
                RaiseEvent DebugInfo(Me, $"Nepoznata greška: {ex.GetType().Name}: {ex.Message}")
                Exit While
            End Try
        End While

        RaiseEvent DebugInfo(Me, "ReadDataLoop završen")
    End Sub

    Private Function IsCompleteJson(data As String) As Boolean
        Try
            ' Pokušaj parsirati JSON
            JToken.Parse(data.Trim())
            Return True
        Catch
            Return False
        End Try
    End Function

    Private Sub ProcessReceivedDataS(data As String)
        Try
            If String.IsNullOrWhiteSpace(data) Then Return

            ' Trim i normalizacija
            Dim cleanedData As String = data.Trim().Trim(ChrW(0)).Trim()

            ' Ukloni kontrolne karaktere
            cleanedData = cleanedData.Replace(vbCr, "").Replace(vbLf, "").Replace(ChrW(0), "")

            If cleanedData.Length > 0 Then
                ' Kreiraj ECRData objekat
                Dim ecrData As New ECRData(cleanedData)

                ' Pokušaj parsirati JSON ako je JSON format
                Try
                    Dim jsonObj = JToken.Parse(cleanedData)
                    ecrData.IsJson = True
                    ecrData.JsonData = jsonObj
                    RaiseEvent DebugInfo(Me, $"Parsiran JSON: {jsonObj.ToString(Newtonsoft.Json.Formatting.None)}")
                Catch
                    ecrData.IsJson = False
                End Try

                RaiseEvent DataReceived(Me, ecrData)
            End If
        Catch ex As Exception
            RaiseEvent DebugInfo(Me, $"Greška u ProcessReceivedData: {ex.Message}")
            RaiseEvent ErrorOccurred(Me, $"Greška pri obradi primljenih podataka: {ex.Message}")
        End Try
    End Sub

    Private Sub ProcessReceivedData(data As String)
        Try
            If String.IsNullOrWhiteSpace(data) Then
                RaiseEvent DebugInfo(Me, "ProcessReceivedData: Prazan string!")
                Return
            End If

            RaiseEvent DebugInfo(Me, $"ProcessReceivedData: '{data}'")

            ' Trim i normalizacija
            Dim cleanedData As String = data.Trim().Trim(ChrW(0)).Trim()

            ' Ukloni kontrolne karaktere ali sačuvaj JSON strukturu
            cleanedData = cleanedData.Replace(vbCrLf, "").Replace(vbCr, "").Replace(vbLf, "").Replace(ChrW(0), "")

            RaiseEvent DebugInfo(Me, $"Cleaned data: '{cleanedData}'")

            If cleanedData.Length > 0 Then
                ' Kreiraj ECRData objekat
                Dim ecrData As New ECRData(cleanedData)
                RaiseEvent DataReceived(Me, ecrData)
            Else
                RaiseEvent DebugInfo(Me, "ProcessReceivedData: Nakon čišćenja string je prazan!")
            End If
        Catch ex As Exception
            RaiseEvent DebugInfo(Me, $"Greška u ProcessReceivedData: {ex.Message}")
            RaiseEvent ErrorOccurred(Me, $"Greška pri obradi: {ex.Message}")
        End Try
    End Sub


    ''' <summary>
    ''' Šalje JSON objekt ECR uređaju
    ''' </summary>
    Public Async Function SendJsonAsync(jsonObject As JObject) As Task(Of Boolean)
        Dim jsonString As String = jsonObject.ToString(Newtonsoft.Json.Formatting.None)
        Return Await SendJsonAsync(jsonString)
    End Function

    ''' <summary>
    ''' Šalje proizvoljni objekat kao JSON ECR uređaju
    ''' </summary>
    Public Async Function SendJsonAsync(Of T)(data As T) As Task(Of Boolean)
        Dim jsonString As String = JsonConvert.SerializeObject(data, Newtonsoft.Json.Formatting.None)
        Return Await SendJsonAsync(jsonString)
    End Function

    ''' <summary>
    ''' Šalje komandu ECR uređaju sa parametrima
    ''' </summary>
    Public Async Function SendCommandAsync(command As String, ParamArray parameters As KeyValuePair(Of String, Object)()) As Task(Of Boolean)
        Dim jsonObject As New JObject()
        jsonObject.Add("command", command)
        jsonObject.Add("timestamp", DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss.fff"))

        If parameters IsNot Nothing AndAlso parameters.Length > 0 Then
            Dim paramsObj As New JObject()
            For Each param In parameters
                paramsObj.Add(param.Key, If(param.Value IsNot Nothing, JToken.FromObject(param.Value), JValue.CreateNull()))
            Next
            jsonObject.Add("parameters", paramsObj)
        End If

        Return Await SendJsonAsync(jsonObject)
    End Function

    ''' <summary>
    ''' Šalje jednostavnu tekstualnu komandu (ako ECR ne očekuje JSON)
    ''' </summary>
    Public Function SendRawDataAsync(data As String) As Task(Of Boolean)
        If Not _isConnected OrElse _stream Is Nothing Then
            RaiseEvent ErrorOccurred(Me, "Nije moguće slati - nema aktivne konekcije")
            Task.FromResult(False)
        End If

        Try
            SyncLock _lockObject
                If _stream.CanWrite Then
                    Dim dataToSend As Byte() = Encoding.UTF8.GetBytes(data)
                    _stream.Write(dataToSend, 0, dataToSend.Length)
                    _stream.Flush()

                    RaiseEvent DataSent(Me, data)
                    Task.FromResult(True)
                End If
            End SyncLock

            Task.FromResult(False)
        Catch ex As Exception
            RaiseEvent ErrorOccurred(Me, $"Greška pri slanju podataka: {ex.Message}")
            Task.FromResult(False)
        End Try

        Return Task.FromResult(False)
    End Function

#Region "IDisposable Support"
    Private disposedValue As Boolean

    Protected Overridable Sub Dispose(disposing As Boolean)
        If Not disposedValue Then
            If disposing Then
                Task.Run(Async Function()
                             Await DisconnectAsync()
                         End Function).Wait()
                _tokenSource?.Dispose()
            End If
            disposedValue = True
        End If
    End Sub

    Public Sub Dispose() Implements IDisposable.Dispose
        Dispose(True)
    End Sub
#End Region
End Class

Public Class EcrRequestRoot
    Public Property header As Header
    Public Property request As Request
End Class

Public Class EcrResponseRoot
    Public Property header As Header
    Public Property response As ResponseS
End Class

Public Class EcrConnectionResponseRoot
    Public Property header As Header
    Public Property response As ConnectionResponse
End Class

Public Class ConnectionResponse
    Public Property commands As Commands
End Class

Public Class Commands
    Public Property general As General
End Class

Public Class General
    Public Property result As String
End Class

Public Class Header
    Public Property length As Integer
    Public Property hash As String
    Public Property version As String
End Class

Public Class ResponseS
    Public Property financial As Financial
    Public Property intermediateMessage As String
    Public Property intermediateMessageEnglish As String
    Public Property intermediateStatus As String

End Class

Public Class Financial
    Public Property transaction As String
    Public Property dateTime As String
    Public Property result As Result
    Public Property amounts As Amounts
    Public Property flags As Flags
    Public Property id As Id
    Public Property options As Options
    Public Property useIntermediateMessages As Boolean
End Class

Public Class Result
    Public Property code As String
    Public Property message As String
    Public Property terminalResponse As String
End Class

Public Class Amounts
    Public Property base As String
    Public Property currencyCode As String
    Public Property total As String
End Class

Public Class Flags
    Public Property cvm As Cvm
End Class

Public Class Id
    Public Property card As Card
    Public Property ecr As String
End Class

Public Class Cvm
    Public Property pinOnline As String
End Class
Public Class Card
    Public Property bin As String
    Public Property cardInterface As String
    Public Property name As String
    Public Property pan As String
End Class

Public Class Request
    Public Property financial As Financial
End Class

Public Class Options
    Public language As String
    Public print As Boolean
End Class
