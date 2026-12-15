Imports Newtonsoft.Json
Imports Newtonsoft.Json.Linq

Public Class ECRData
    Public Property RawData As String
    Public Property Timestamp As DateTime
    Public Property EventType As ECREventType
    Public Property ParsedFields As Dictionary(Of String, String)
    Public Property IsJson As Boolean
    Public Property JsonData As JToken
    Public ReadOnly Property FormattedJson As String

    Public Sub New(rawData As String)
        Me.RawData = rawData
        Me.Timestamp = DateTime.Now
        Me.IsJson = False

        ' Formatiraj JSON
        Try
            If String.IsNullOrWhiteSpace(rawData) Then
                Me.FormattedJson = "[Prazan odgovor]"
                Me.IsJson = False
                Me.EventType = ECREventType.Unknown
                Return
            End If

            ' Pokušaj parsirati JSON
            Dim jsonObj = JToken.Parse(rawData.Trim())
            Me.IsJson = True
            Me.JsonData = jsonObj
            Me.FormattedJson = jsonObj.ToString(Formatting.Indented)
        Catch ex As JsonReaderException
            ' Nije validan JSON - prikaži kako jeste
            Me.IsJson = False
            Me.FormattedJson = rawData.Trim()
        Catch ex As Exception
            Me.IsJson = False
            Me.FormattedJson = rawData.Trim()
        End Try

        ParseEventType()
    End Sub

    Private Sub ParseEventType()
        If RawData.Contains("WAIT_CARD") Or RawData.Contains("cardAwaiting") Then
            EventType = ECREventType.WaitingForCard
        ElseIf RawData.Contains("ENTER_PIN") Or RawData.Contains("pinEntry") Then
            EventType = ECREventType.EnteringPIN
        ElseIf RawData.Contains("PROCESSING") Or RawData.Contains("processing") Then
            EventType = ECREventType.Processing
        ElseIf RawData.Contains("Odobreno") Or RawData.Contains("Approved") Then
            EventType = ECREventType.Approved
        ElseIf RawData.Contains("Kartica odbila") Or RawData.Contains("Failed") Then
            EventType = ECREventType.Declined
        ElseIf RawData.Contains("Greska") Or RawData.Contains("Error") Then
            EventType = ECREventType.Greska
        ElseIf RawData.Contains("transactionStarted") Then
            EventType = ECREventType.TransactionStarted
        ElseIf RawData.Contains("cardProcessing") Then
            EventType = ECREventType.CardProcessing
        ElseIf RawData.Contains("hostCommunication") Then
            EventType = ECREventType.HostCommunication
        ElseIf RawData.Contains("cardRemove") Then
            EventType = ECREventType.CardRemove
        Else
            EventType = ECREventType.Unknown
        End If
    End Sub
End Class

Public Enum ECREventType
    Unknown
    WaitingForCard
    EnteringPIN
    Processing
    CardProcessing
    HostCommunication
    CardRemove
    Approved
    Declined
    Greska
    TransactionStarted
End Enum