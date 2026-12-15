
Public Module ApiTaskMngr
    'Public Event ApiTaskFinished(result As ApiTaskResult)

    'Public Sub ReportResult(funcName As String, success As Boolean, message As String)
    '    Dim result As New ApiTaskResult With {
    '        .FunctionName = funcName,
    '        .Success = success,
    '        .Message = message,
    '        .FinishedAt = DateTime.Now
    '    }
    '    RaiseEvent ApiTaskFinished(result)
    'End Sub

    Public Class ApiTaskResult
        Public Property FunctionName As String
        Public Property Success As Boolean
        Public Property Message As String
        Public Property FinishedAt As DateTime
        Public Property Broj As Integer
    End Class

    ' This class manages all API background task reporting
    Public NotInheritable Class ApiTaskManager

        ' ==== Singleton instance ====
        Private Shared ReadOnly _instance As New ApiTaskManager()
        Public Shared ReadOnly Property Instance As ApiTaskManager
            Get
                Return _instance
            End Get
        End Property

        ' ==== Event for task completion ====
        Public Event ApiTaskFinished(result As ApiTaskResult)

        ' ==== Prevent outside instantiation ====
        Private Sub New()
        End Sub

        ' ==== Method to report a finished task ====
        Public Sub ReportResult(funcName As String, success As Boolean, message As String, Broj As Integer)
            Dim result As New ApiTaskResult With {
            .FunctionName = funcName,
            .Success = success,
            .Message = message,
            .FinishedAt = DateTime.Now,
            .Broj = Broj
        }
            RaiseEvent ApiTaskFinished(result)
        End Sub

    End Class

End Module

