' Zapis iz tabele LoyaltyNivoi - jedan nivo (SILVER / GOLD / PLATINUM) za jedan obracunski period,
' u jednoj verziji pravila. Verzija = svi nivoi perioda sa istim VaziOd.
' Redovi se ne menjaju; nova pravila se snimaju kao nova verzija.
Public Class LoyaltyNivo
    Public Property Id As Integer
    Public Property Prodavnica As Integer
    Public Property PeriodId As Integer
    Public Property Redosled As Integer
    Public Property Naziv As String
    Public Property PragTokena As Integer
    Public Property Popust As Decimal
    Public Property VaziOd As DateTime?
    Public Property Aktivan As Boolean = True
    Public Property Korisnik As String
    Public Property VremeUnosa As DateTime?

    ' Samo za prikaz u istoriji: red pripada verziji koja trenutno vazi za period
    <Newtonsoft.Json.JsonIgnore>
    Public Property Vazeci As Boolean
End Class

' Zapis iz tabele LoyaltyPeriodi - obracunski period prodavnice sa vazecim nivoima.
' Pravila: zavrsen period je zakljucan; tekucem periodu moze da se promeni samo datum kraja;
' buduci period moze da se menja i brise; periodi se ne preklapaju.
Public Class LoyaltyPeriod
    Public Property Id As Integer          ' 0 = novi period
    Public Property Prodavnica As Integer
    Public Property DatumOd As DateTime
    Public Property DatumDo As DateTime
    Public Property Korisnik As String
    Public Property VremeUnosa As DateTime?
    Public Property VremeIzmene As DateTime?
    Public Property Nivoi As New List(Of LoyaltyNivo)
    Public Property Status As String       ' ZAVRSEN / TEKUCI / BUDUCI (racuna API)

    ' Samo za prikaz u gridu
    <Newtonsoft.Json.JsonIgnore>
    Public ReadOnly Property StatusPrikaz As String
        Get
            Select Case Status
                Case "ZAVRSEN" : Return Recnik.DajRec("Završen", Kineski)
                Case "TEKUCI" : Return Recnik.DajRec("Tekući", Kineski)
                Case "BUDUCI" : Return Recnik.DajRec("Budući", Kineski)
                Case Else : Return Status
            End Select
        End Get
    End Property

    <Newtonsoft.Json.JsonIgnore>
    Public ReadOnly Property Silver As String
        Get
            Return NivoPrikaz(1)
        End Get
    End Property

    <Newtonsoft.Json.JsonIgnore>
    Public ReadOnly Property Gold As String
        Get
            Return NivoPrikaz(2)
        End Get
    End Property

    <Newtonsoft.Json.JsonIgnore>
    Public ReadOnly Property Platinum As String
        Get
            Return NivoPrikaz(3)
        End Get
    End Property

    Private Function NivoPrikaz(redosled As Integer) As String
        Dim n = Nivoi.FirstOrDefault(Function(x) x.Redosled = redosled)
        If n Is Nothing Then Return "-"
        Return n.PragTokena.ToString("N0") & "  /  " & n.Popust.ToString("0.##") & "%"
    End Function
End Class
