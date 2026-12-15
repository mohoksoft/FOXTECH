' Zapis iz tabele ArtikliPopust (fiksni popust na artikal).
' Kljuc je (Prodavnica, SifraArtikla) - jedan zapis po artiklu.
' Zapisi se ne brisu, samo se menjaju i ukljucuju / iskljucuju.
Public Class ArtikalPopust
    Public Property Prodavnica As Integer
    Public Property SifraArtikla As Integer
    Public Property NazivSrpski As String
    Public Property NazivKineski As String
    Public Property Cena As Decimal
    Public Property Rabat As Decimal
    Public Property ProdajnaCena As Decimal = 0
    Public Property Aktivacija As DateTime?
    Public Property Aktivan As Boolean
    Public Property VremeSinhronizacije As DateTime?
    ' Ko pravi izmenu - API ga upisuje samo u ArtikliPopustIstorija
    Public Property Korisnik As String

    ' Samo za prikaz u gridu (ne salje se API-ju kao podatak koji se upisuje)
    Public ReadOnly Property Status As String
        Get
            If Not Aktivan Then Return "ISKLJUČEN"
            If Aktivacija.HasValue AndAlso Aktivacija.Value > DateTime.Now Then Return "ZAKAZAN"
            Return "AKTIVAN"
        End Get
    End Property

    ' Status preveden za prikaz u gridu (Status ostaje za boje redova)
    <Newtonsoft.Json.JsonIgnore>
    Public ReadOnly Property StatusPrikaz As String
        Get
            Return Recnik.DajRec(Status, Kineski)
        End Get
    End Property
End Class

' Zapis iz tabele ArtikliPopustIstorija - jedna izmena popusta (vrednosti posle i pre izmene)
Public Class ArtikalPopustIstorija
    Public Property Id As Integer
    Public Property Prodavnica As Integer
    Public Property SifraArtikla As Integer
    Public Property NazivSrpski As String
    Public Property VremeIzmene As DateTime
    Public Property VrstaIzmene As String
    Public Property Korisnik As String
    Public Property Cena As Decimal?
    Public Property Rabat As Decimal?
    Public Property ProdajnaCena As Decimal?
    Public Property Aktivacija As DateTime?
    Public Property Aktivan As Boolean
    Public Property StaraCena As Decimal?
    Public Property StariRabat As Decimal?
    Public Property StaraProdajnaCena As Decimal?
    Public Property StaraAktivacija As DateTime?
    Public Property StariAktivan As Boolean?

    ' Tekstualni opis izmene za prikaz u gridu
    Public ReadOnly Property Opis As String
        Get
            Select Case VrstaIzmene
                Case "KREIRANJE"
                    Return Recnik.DajRec("Kreirano", Kineski) & ": " & Recnik.DajRec("rabat", Kineski) & " " & Br(Rabat) & "%, " &
                           Recnik.DajRec("prodajna cena", Kineski) & " " & Br(ProdajnaCena) & " (" & Recnik.DajRec("cena", Kineski) & " " & Br(Cena) &
                           "), " & Recnik.DajRec("aktivno od", Kineski) & " " & Dt(Aktivacija) &
                           If(Aktivan, "", ", " & Recnik.DajRec("isključen", Kineski))
                Case "UKLJUCEN"
                    Return Recnik.DajRec("Popust uključen", Kineski)
                Case "ISKLJUCEN"
                    Return Recnik.DajRec("Popust isključen", Kineski)
                Case Else
                    Dim delovi As New List(Of String)
                    If Nullable.Equals(StaraCena, Cena) = False Then delovi.Add(Recnik.DajRec("cena", Kineski) & " " & Br(StaraCena) & " → " & Br(Cena))
                    If Nullable.Equals(StariRabat, Rabat) = False Then delovi.Add(Recnik.DajRec("rabat", Kineski) & " " & Br(StariRabat) & "% → " & Br(Rabat) & "%")
                    If Nullable.Equals(StaraProdajnaCena, ProdajnaCena) = False Then delovi.Add(Recnik.DajRec("prodajna cena", Kineski) & " " & Br(StaraProdajnaCena) & " → " & Br(ProdajnaCena))
                    If Nullable.Equals(StaraAktivacija, Aktivacija) = False Then delovi.Add(Recnik.DajRec("aktivno od", Kineski) & " " & Dt(StaraAktivacija) & " → " & Dt(Aktivacija))
                    If StariAktivan.HasValue AndAlso StariAktivan.Value <> Aktivan Then delovi.Add(If(Aktivan, Recnik.DajRec("uključen", Kineski), Recnik.DajRec("isključen", Kineski)))
                    Return Recnik.DajRec("Izmena", Kineski) & ": " & String.Join(", ", delovi)
            End Select
        End Get
    End Property

    Public ReadOnly Property VrstaPrikaz As String
        Get
            Select Case VrstaIzmene
                Case "KREIRANJE" : Return Recnik.DajRec("Kreiranje", Kineski)
                Case "UKLJUCEN" : Return Recnik.DajRec("Uključen", Kineski)
                Case "ISKLJUCEN" : Return Recnik.DajRec("Isključen", Kineski)
                Case Else : Return Recnik.DajRec("Izmena", Kineski)
            End Select
        End Get
    End Property

    ' Izmena kojom je rabat povecan (npr. 10% -> 20%) - red se boji u istoriji
    Public ReadOnly Property RabatPovecan As Boolean
        Get
            If VrstaIzmene = "KREIRANJE" OrElse VrstaIzmene = "UKLJUCEN" OrElse VrstaIzmene = "ISKLJUCEN" Then Return False
            Return Rabat.HasValue AndAlso StariRabat.HasValue AndAlso Rabat.Value > StariRabat.Value
        End Get
    End Property

    Private Shared Function Br(v As Decimal?) As String
        If Not v.HasValue Then Return "-"
        Return v.Value.ToString("N2")
    End Function

    Private Shared Function Dt(v As DateTime?) As String
        If Not v.HasValue Then Return "-"
        Return v.Value.ToString("dd.MM.yyyy HH:mm")
    End Function
End Class
