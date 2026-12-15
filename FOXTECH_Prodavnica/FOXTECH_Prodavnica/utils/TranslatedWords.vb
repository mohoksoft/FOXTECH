Public Class TranslatedWords
    Public Prevodi As New List(Of Translated)

    Public Async Function DajRecnikAsync() As Task(Of List(Of Translated))
        Prevodi.Clear()
        Prevodi = Await DajRecnik()
        Return Prevodi
    End Function

    Public Function DajPrevod(Rec As String) As String
        Dim resp As String = ""
        resp = Prevodi.Where(Function(x) x.Srpski = Rec).FirstOrDefault.Kineski

        Return resp
    End Function

    Public Function DajRec(Rec As String, Prevod As Boolean) As String
        Dim resp As String = Rec

        If Prevod Then
            Dim k As New Translated
            k = Prevodi.Where(Function(x) x.Srpski = Rec).FirstOrDefault
            If k Is Nothing Then
                resp = Rec
            Else
                resp = k.Kineski
            End If

        End If

        Return resp
    End Function
End Class

Public Class Translated
    Public Property Srpski As String
    Public Property Kineski As String
    Public Property Engleski As String
End Class
