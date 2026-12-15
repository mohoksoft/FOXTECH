Imports System.ComponentModel

Public Class winProgress
    Private _progressValue As Double
    Private _progressText As String

    Public Property ProgressValue As Double
        Get
            Return _progressValue
        End Get
        Set(value As Double)
            _progressValue = value
            OnPropertyChanged(NameOf(ProgressValue))
            ProgressText = Recnik.DajRec("Preuzimanje...", Kineski) & $" {value:0}%"
        End Set
    End Property

    Public Property ProgressText As String
        Get
            Return _progressText
        End Get
        Set(value As String)
            _progressText = value
            OnPropertyChanged(NameOf(ProgressText))
        End Set
    End Property

    Public Event PropertyChanged As PropertyChangedEventHandler

    Protected Overridable Sub OnPropertyChanged(propertyName As String)
        'RaiseEvent PropertyChangedEvent(Me, New PropertyChangedEventArgs(propertyName))
    End Sub
End Class
