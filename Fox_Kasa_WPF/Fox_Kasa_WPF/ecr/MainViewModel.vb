Imports System.Collections.ObjectModel
Imports System.ComponentModel
Imports System.Runtime.CompilerServices
Imports System.Runtime.Remoting.Messaging
Imports System.Windows.Input
Imports Newtonsoft.Json
Imports Newtonsoft.Json.Linq

Public Class MainViewModel
    Implements INotifyPropertyChanged

    Private WithEvents _ecrClient As ECRTcpClient
    Private _logs As ObservableCollection(Of String)
    Private _podaci As ObservableCollection(Of String)
    Private _isConnected As Boolean
    Private _statusText As String
    Private _statusLabel As String
    Private _eventCount As Integer

    Private _commandToSend As String
    Private _jsonToSend As String

    Public Property CommandToSend As String
        Get
            Return _commandToSend
        End Get
        Set(value As String)
            _commandToSend = value
            OnPropertyChanged()
        End Set
    End Property

    Public Property JsonToSend As String
        Get
            Return _jsonToSend
        End Get
        Set(value As String)
            _jsonToSend = value
            OnPropertyChanged()
        End Set
    End Property

    ' Dodajte nove komande
    Public ReadOnly Property SendCommand As ICommand
        Get
            Return New RelayCommand(AddressOf SendECRCommandAsync)
        End Get
    End Property

    Public ReadOnly Property SendJson As ICommand
        Get
            Return New RelayCommand(AddressOf SendJsonDataAsync)
        End Get
    End Property

    Public ReadOnly Property SendTestCommand As ICommand
        Get
            Return New RelayCommand(AddressOf SendTestCommandAsync)
        End Get
    End Property

    Public Property Logs As ObservableCollection(Of String)
        Get
            Return _logs
        End Get
        Set(value As ObservableCollection(Of String))
            _logs = value
            OnPropertyChanged()
        End Set
    End Property

    Public Property Podaci As ObservableCollection(Of String)
        Get
            Return _podaci
        End Get
        Set(value As ObservableCollection(Of String))
            _podaci = value
            OnPropertyChanged()
        End Set
    End Property

    Public Property IsConnected As Boolean
        Get
            Return _isConnected
        End Get
        Set(value As Boolean)
            _isConnected = value
            OnPropertyChanged()
        End Set
    End Property

    Public Property StatusText As String
        Get
            Return _statusText
        End Get
        Set(value As String)
            _statusText = value
            OnPropertyChanged()
        End Set
    End Property

    Public Property StatusLabel As String
        Get
            Return _statusLabel
        End Get
        Set(value As String)
            _statusLabel = value
            OnPropertyChanged()
        End Set
    End Property

    Public Property EventCount As Integer
        Get
            Return _eventCount
        End Get
        Set(value As Integer)
            _eventCount = value
            OnPropertyChanged()
        End Set
    End Property

    Public ReadOnly Property ConnectCommand As ICommand
        Get
            Return New RelayCommand(AddressOf ConnectAsync)
        End Get
    End Property

    Public ReadOnly Property DisconnectCommand As ICommand
        Get
            Return New RelayCommand(AddressOf DisconnectAsync)
        End Get
    End Property

    Public ReadOnly Property SaleCommand As ICommand
        Get
            Return New RelayCommand(AddressOf SaleAsync)
        End Get
    End Property

    Public Sub New()
        _ecrClient = New ECRTcpClient()
        _logs = New ObservableCollection(Of String)()
        _podaci = New ObservableCollection(Of String)()
        StatusText = "Nije povezano"
        EventCount = 0

        ' Handler za potvrdu slanja
        AddHandler _ecrClient.DataSent, AddressOf ECRClient_DataSent
        'AddHandler _ecrClient.DataReceived, AddressOf ECRClient_DataReceived
        'AddHandler _ecrClient.ConnectionStateChanged, AddressOf ECRClient_ConnectionStateChanged
        'AddHandler _ecrClient.ErrorOccurred, AddressOf ECRClient_ErrorOccurred
    End Sub

    ''' <summary>
    ''' Šalje JSON iz textbox-a
    ''' </summary>
    Private Async Sub SendJsonDataAsync()
        If Not _ecrClient.IsConnected Then
            AddLog("GREŠKA: Nije povezano na ECR!")
            Return
        End If

        If String.IsNullOrWhiteSpace(JsonToSend) Then
            AddLog("GREŠKA: JSON polje je prazno!")
            Return
        End If

        Try
            ' Validacija JSON-a pre slanja
            JObject.Parse(JsonToSend)

            AddLog($"Šaljem JSON: {JsonToSend}")
            Dim result As Boolean = Await _ecrClient.SendJsonAsync(JsonToSend)

            If Not result Then
                AddLog("GREŠKA: Slanje nije uspelo!")
            End If

        Catch ex As JsonReaderException
            AddLog($"GREŠKA: Nevalidan JSON format: {ex.Message}")
        Catch ex As Exception
            AddLog($"GREŠKA pri slanju: {ex.Message}")
        End Try
    End Sub

    ''' <summary>
    ''' Šalje komandu iz ComboBox-a ili TextBox-a
    ''' </summary>
    Private Async Sub SendECRCommandAsync()
        If Not _ecrClient.IsConnected Then
            AddLog("GREŠKA: Nije povezano na ECR!")
            Return
        End If

        If String.IsNullOrWhiteSpace(CommandToSend) Then
            AddLog("GREŠKA: Nije izabrana komanda!")
            Return
        End If

        Try
            Dim parameters As New List(Of KeyValuePair(Of String, Object))

            Select Case CommandToSend.ToUpper()
                Case "START_TRANSACTION"
                    parameters.Add(New KeyValuePair(Of String, Object)("amount", "100.00"))
                    parameters.Add(New KeyValuePair(Of String, Object)("currency", "RSD"))

                Case "CANCEL"
                    parameters.Add(New KeyValuePair(Of String, Object)("reason", "User cancelled"))

                Case "GET_STATUS"
                    ' Bez dodatnih parametara

                Case "PRINT_RECEIPT"
                    parameters.Add(New KeyValuePair(Of String, Object)("copyType", "merchant"))

                Case "SETTLEMENT"
                    parameters.Add(New KeyValuePair(Of String, Object)("batchNumber", "1"))

                Case Else
                    parameters.Add(New KeyValuePair(Of String, Object)("raw", CommandToSend))
            End Select

            AddLog($"Šaljem komandu: {CommandToSend}")
            Await _ecrClient.SendCommandAsync(CommandToSend, parameters.ToArray())

        Catch ex As Exception
            AddLog($"GREŠKA pri slanju komande: {ex.Message}")
        End Try
    End Sub

    ''' <summary>
    ''' Test komande za debagovanje
    ''' </summary>
    Private Async Sub SendTestCommandAsync()
        If Not _ecrClient.IsConnected Then
            AddLog("GREŠKA: Nije povezano na ECR!")
            Return
        End If

        Try
            ' Primer slanja objekta
            Dim testData As New With {
                .command = "ping",
                .timestamp = DateTime.Now.ToString("o"),
                .data = New With {
                    .terminalId = "TERM001",
                    .merchantId = "MERCH123",
                    .softwareVersion = "1.0.0"
                }
            }

            AddLog("Šaljem test podatke...")
            Await _ecrClient.SendJsonAsync(testData)

        Catch ex As Exception
            AddLog($"GREŠKA pri slanju test komande: {ex.Message}")
        End Try
    End Sub

    ''' <summary>
    ''' Handler za potvrdu uspešnog slanja
    ''' </summary>
    Private Sub ECRClient_DataSent(sender As Object, e As String)
        Application.Current.Dispatcher.Invoke(Sub()
                                                  AddLog($"POSLATO: {e}")
                                              End Sub)
    End Sub

    Private Async Sub ConnectAsync()
        Try
            AddLog("Povezivanje na ECR...")
            Dim result As Boolean = Await _ecrClient.ConnectAsync("192.168.1.78", 3000)

            If result Then
                IsConnected = True
                StatusText = "Povezano - Aktivno"
                'AddLog("Uspešno povezano na ECR!")
            Else
                StatusText = "Greška pri povezivanju"
            End If
        Catch ex As Exception
            AddLog($"Greška: {ex.Message}")
            StatusText = "Greška"
        End Try
    End Sub

    Private Async Sub DisconnectAsync()
        Await _ecrClient.DisconnectAsync()
        IsConnected = False
        StatusText = "Diskonektovano"
        AddLog("Diskonektovano sa ECR-a")
    End Sub

    Private Async Sub SaleAsync()
        If Not IsConnected Then
            AddLog("Nije moguće izvršiti prodaju - nije povezano")
            Return
        End If
        Try
            AddLog("Iniciranje prodaje od 10.00...")
            Dim sJson As EcrRequestRoot = New EcrRequestRoot

            sJson.header = New Header With {.length = 0, .hash = "", .Version = "02"}
            sJson.request = New Request With {
                    .Financial = New Financial With {
                        .transaction = "sale",
                        .useIntermediateMessages = True,
                        .id = New Id With {.ecr = "000003"},
                        .amounts = New Amounts With {.base = "1.23", .currencyCode = "RSD"},
                        .options = New Options With {.language = "sr", .Print = False}
                    }
                }

            Await _ecrClient.SendJsonAsync(sJson)
        Catch ex As Exception
            AddLog($"Greška pri slanju komande: {ex.Message}")
        End Try
    End Sub

    Private Sub ECRClient_DataReceived(sender As Object, e As ECRData) Handles _ecrClient.DataReceived
        Application.Current.Dispatcher.Invoke(Sub()
                                                  EventCount += 1
                                                  'Dim logMessage As String = $"[{e.Timestamp:HH:mm:ss.fff}] {e.EventType}: {e.RawData}"
                                                  'AddLog(logMessage)

                                                  ' Formirajte string sa timestampom
                                                  Dim logEntry As String = $"[{e.Timestamp:HH:mm:ss.fff}] "

                                                  ' Dodajte tip događaja
                                                  If e.EventType <> ECREventType.Unknown Then
                                                      logEntry &= $"{e.EventType}: "
                                                  End If

                                                  ' Dodajte formatirani JSON
                                                  If e.IsJson AndAlso e.JsonData IsNot Nothing Then
                                                      logEntry &= Environment.NewLine & e.JsonData.ToString(Formatting.Indented)
                                                  Else
                                                      logEntry &= e.RawData
                                                  End If

                                                  ' Dodajte separator
                                                  logEntry &= Environment.NewLine & New String("-"c, 50)

                                                  _logs.Add(logEntry)

                                                  Dim obradjen = ObradaPristiglihPodataka(e.RawData)
                                                  _podaci.Add(obradjen)

                                                  Dim resp As New EcrResponseRoot
                                                  resp = JsonConvert.DeserializeObject(Of EcrResponseRoot)(e.RawData)

                                                  Dim respConn As New EcrConnectionResponseRoot
                                                  respConn = JsonConvert.DeserializeObject(Of EcrConnectionResponseRoot)(e.RawData)

                                                  If IsNothing(resp.response.financial) = False Then
                                                      If IsNothing(resp.response.intermediateStatus) = False Then
                                                          StatusLabel = resp.response.intermediateStatus
                                                      Else
                                                          StatusLabel = resp.response.financial.result.message
                                                      End If
                                                  Else
                                                      StatusLabel = respConn.response.commands.general.result
                                                  End If

                                                  ' Očistite stare logove
                                                  If _logs.Count > 1000 Then
                                                      _logs.RemoveAt(0)
                                                  End If

                                                  ' Vizuelna indikacija statusa
                                                  'Select Case e.EventType
                                                  '    Case ECREventType.WaitingForCard
                                                  '        StatusText = "Čekanje kartice..."
                                                  '    Case ECREventType.EnteringPIN
                                                  '        StatusText = "Unos PIN-a..."
                                                  '    Case ECREventType.Processing
                                                  '        StatusText = "Procesiranje..."
                                                  '    Case ECREventType.Approved
                                                  '        StatusText = "Transakcija odobrena!"
                                                  '    Case ECREventType.Declined
                                                  '        StatusText = "Transakcija odbijena"
                                                  'End Select
                                              End Sub)
    End Sub

    Private Sub ECRClient_ConnectionStateChanged(sender As Object, e As Boolean) Handles _ecrClient.ConnectionStateChanged
        Application.Current.Dispatcher.Invoke(Sub()
                                                  IsConnected = e
                                                  If Not e Then
                                                      StatusText = "Veza prekinuta"
                                                  End If
                                              End Sub)
    End Sub

    Private Sub ECRClient_ErrorOccurred(sender As Object, e As String) Handles _ecrClient.ErrorOccurred
        Application.Current.Dispatcher.Invoke(Sub()
                                                  AddLog($"GREŠKA: {e}")
                                              End Sub)
    End Sub

    Private Sub AddLog(message As String)
        If Logs.Count > 1000 Then
            Logs.RemoveAt(0)
        End If
        Logs.Add(message)
    End Sub

    Public Event PropertyChanged As PropertyChangedEventHandler Implements INotifyPropertyChanged.PropertyChanged

    Protected Sub OnPropertyChanged(<CallerMemberName> Optional name As String = "")
        RaiseEvent PropertyChanged(Me, New PropertyChangedEventArgs(name))
    End Sub

    Function ObradaPristiglihPodataka(data As String) As String
        Try
            Dim jsonData = JToken.Parse(data)
            Return jsonData.ToString(Formatting.Indented)
        Catch ex As JsonReaderException
            ' Ako nije validan JSON, vrati originalni string
            Return data
        End Try
    End Function
End Class

' Pomocna klasa za komande
Public Class RelayCommand
    Implements ICommand

    Private ReadOnly _execute As Action

    Public Sub New(execute As Action)
        _execute = execute
    End Sub

    Public Event CanExecuteChanged As EventHandler Implements ICommand.CanExecuteChanged

    Public Function CanExecute(parameter As Object) As Boolean Implements ICommand.CanExecute
        Return True
    End Function

    Public Sub Execute(parameter As Object) Implements ICommand.Execute
        _execute()
    End Sub


End Class
