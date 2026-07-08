Public Class Response
    Private _Status As String
    Public Property Status() As String
        Get
            Return _Status
        End Get
        Set(ByVal value As String)
            _Status = value
        End Set
    End Property


    Private _Message As String
    Public Property Message() As String
        Get
            Return _Message
        End Get
        Set(ByVal value As String)
            _Message = value
        End Set
    End Property
End Class

Public Class Setovanja
    Public Property Prodavnica As Integer
    Public Property NazivProdavnice As String
    Public Property Vlasnik As Integer
    Public Property NazivVlasnika As String
    Public Property IPAdresaWEBServera As String
    Public Property Mesto As String
    Public Property Adresa As String
    Public Property PIB As String
    Public Property MaticniBroj As String
End Class
