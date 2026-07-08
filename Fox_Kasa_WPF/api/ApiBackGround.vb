Imports System.Collections.Concurrent
Imports System.Net.Http
Imports System.Text
Imports System.Threading
Imports System.Windows.Interop
Imports Fox_Kasa_WPF.ApiBackgroundSender
Imports Newtonsoft.Json

Public Class ApiBackgroundSender

    Public Enum MarkerType
        FRacun
        FRStavka
        VPlacanja
        PFRBroj
    End Enum

    Private _Konekcija As String
    Public Property Konekcija() As String
        Get
            Return _Konekcija
        End Get
        Set(ByVal value As String)
            _Konekcija = value
            _endpointStavka = value & "/api/snimifrstavku"
            _endpointRacun = value & "/api/snimifiskalniracun"
            _endpointFiskalizacija = value & "/api/fiskalizacijaracuna"
            _endpointVP = value & "/api/snimivrstuplacanja"
            _endpointPFRBroj = value & "/api/snimipfrbroj"
        End Set
    End Property


    Private ReadOnly _queue As New ConcurrentQueue(Of IApiMessage)
    Private ReadOnly _cts As New CancellationTokenSource()
    Private ReadOnly _client As New HttpClient()

    Private _endpointStavka As String = Konekcija & "/api/snimifrstavku"
    Private _endpointRacun As String = Konekcija & "/api/snimifiskalniracun"
    Private _endpointFiskalizacija As String = Konekcija & "/api/fiskalizacijaracuna"
    Private _endpointVP As String = Konekcija & "/api/snimivrstuplacanja"
    Private _endpointPFRBroj As String = Konekcija & "/api/snimipfrbroj"

    Public Event MarkerUpdated As EventHandler(Of MarkerUpdatedEventArgs)

    Protected Overridable Sub OnMarkerUpdated(msg As IApiMessage, status As Integer, tipMarkera As MarkerType)
        RaiseEvent MarkerUpdated(Me, New MarkerUpdatedEventArgs(msg, status, tipMarkera))
    End Sub

    Public Sub Start()
        Task.Run(AddressOf ProcessQueue)
    End Sub

    Public Sub [Stop]()
        _cts.Cancel()
    End Sub

    Public Sub Enqueue(msg As IApiMessage)
        _queue.Enqueue(msg)
    End Sub

    Private Async Function ProcessQueue() As Task
        While Not _cts.Token.IsCancellationRequested

            Dim msg As IApiMessage = Nothing

            If _queue.TryDequeue(msg) Then
                Dim success = Await TrySendAsync(msg)

                If Not success Then
                    ' vrati nazad u red
                    _queue.Enqueue(msg)
                    If TypeOf msg Is FiskalniRacun Then
                        AzurirajBekapMarkerFRacun(msg, 0)

                        AzurirajBekapMarkerFRStavka(msg, 0)
                    End If
                    If TypeOf msg Is VrstePlacanjaFR Then
                        AzurirajBekapMarkerVPlacanja(msg, 0)
                    End If
                    If TypeOf msg Is Suf Then
                        AzurirajBekapMarkerFRPFR(msg, 0)
                    End If
                    Await Task.Delay(3000)
                Else
                    If TypeOf msg Is FiskalniRacunStavka Then
                        Dim r As FiskalniRacunStavka = CType(msg, FiskalniRacunStavka)
                        AzurirajBekapMarkerFRStavka(r, 1)
                        OnMarkerUpdated(msg, 1, MarkerType.FRStavka)
                    End If
                    If TypeOf msg Is FiskalniRacun Then
                        AzurirajBekapMarkerFRacun(msg, 1)
                        OnMarkerUpdated(msg, 1, MarkerType.FRacun)
                    End If
                    If TypeOf msg Is VrstePlacanjaFR Then
                        AzurirajBekapMarkerVPlacanja(msg, 1)
                        OnMarkerUpdated(msg, 1, MarkerType.VPlacanja)
                    End If
                    If TypeOf msg Is Suf Then
                        AzurirajBekapMarkerFRPFR(msg, 1)
                        OnMarkerUpdated(msg, 1, MarkerType.PFRBroj)
                    End If
                End If
            Else
                Await Task.Delay(500)
            End If

        End While
    End Function

    Private Async Function TrySendAsync(msg As IApiMessage) As Task(Of Boolean)
        Try
            Dim json = JsonConvert.SerializeObject(msg)
            Dim content = New StringContent(json, Encoding.UTF8, "application/json")
            Dim resp As New HttpResponseMessage

            If TypeOf msg Is FiskalniRacun Then
                Dim r As FiskalniRacun = CType(msg, FiskalniRacun)
                resp = Await _client.PostAsync(_endpointRacun, content)
            End If
            If TypeOf msg Is FiskalniRacunStavka Then
                resp = Await _client.PostAsync(_endpointStavka, content)
            End If
            If TypeOf msg Is VrstePlacanjaFR Then
                Dim vp As VrstePlacanjaFR = CType(msg, VrstePlacanjaFR)
                'stari sistem
                resp = Await _client.GetAsync(_endpointVP & "/" & vp.Prodavnica & "/" & vp.Kasa & "/" & vp.Broj & "/" _
                    & vp.VrstaPlacanja & "/" & vp.Iznos & "/" & Convert.ToDateTime(vp.Datum).ToString("yyyy-MM-dd"))
                'novi sistem
                'resp = Await _client.PostAsync(_endpointVP, content)
            End If
            If TypeOf msg Is Suf Then
                Dim pfr As Suf = CType(msg, Suf)
                resp = Await _client.PostAsync(_endpointPFRBroj, content)
            End If

            Return resp.IsSuccessStatusCode
        Catch
            ' server nije dostupan
            Return False
        End Try
    End Function

End Class

Public Class MarkerUpdatedEventArgs
    Inherits EventArgs

    Public Property Message As IApiMessage
    Public Property Status As Integer
    Public Property Marker As MarkerType

    Public Sub New(msg As IApiMessage, status As Integer, tipMarkera As MarkerType)
        Message = msg
        Me.Status = status
        Marker = tipMarkera
    End Sub
End Class

Public Interface IApiMessage
End Interface


