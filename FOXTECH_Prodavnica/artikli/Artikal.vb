Public Class Artikal
    Public Property Prodavnica As Integer = 1
    Public Property Grupa As Integer = 0
    Public Property Sifra As Integer
    Public Property NazivSrpski As String
    Public Property NazivKineski As String
    Public Property Opis As String
    Public Property KataloskiBroj As String
    Public Property BarCod As String
    Public Property JedinicaMere As String
    Public Property TipPoreskeStope As Integer
    Public Property Pasivan As Boolean
    Public Property Cena As Single = 0.0F
    Public Property Zaliha As Single = 0.0F
    Public Property Popust As Single = 0.0F
    Public Property PopustAktivan As Boolean
End Class

Public Class ArtikalPopis
    Public Property BrojPopisa As Integer = 0
    Public Property SifraArtikla As Integer = 0
    Public Property KolicinaPopis As Decimal = 0
    Public Property Naziv As String
    Public Property NazivKineski As String
    Public Property Knjizeno As Boolean = False
    Public Property Datum As Date
    Public Property Vreme As DateTime
    Public Property IDUredjaja As Integer
    Public Property Cena As Decimal


End Class

Public Class Popis
    Public Property Broj As Integer = 0
    Public Property Datum As Date = Date.Now
    Public Property Knjizeno As Boolean = False
End Class

