Imports System.Text.Json.Serialization

Public Class ChatMessage
    <JsonPropertyName("role")>
    Public Property Role As String ' "user" ili "assistant"

    <JsonPropertyName("content")>
    Public Property Content As String

    Public Sub New(role As String, content As String)
        Me.Role = role
        Me.Content = content
    End Sub
End Class
