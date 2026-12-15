Public Class Promet
    Public Property Prodavnica As Integer
    Public Property Kasa As Integer
    Public Property ZbirFiskalizovano As Decimal
    Public Property ZbirNeFiskalizovano As Decimal
    Public Property UkupnoZaKasu As Decimal
End Class

Public Class PrometPeriod
    Public Property Prodavnica As Integer
    Public Property Kasa As Integer
    Public Property Sifra As Integer
    Public Property NazivSrpski As String
    Public Property NazivKineski As String
    Public Property UlazPrePerioda As Decimal
    Public Property LokacijaPrePerioda As String
    Public Property ProdajaPrePerioda As Decimal
    Public Property UlazUPeriodu As Decimal
    Public Property LokacijaUPeriodu As String
    Public Property ProdajaUPeriodu As Decimal
    Public Property IznosUPeriodu As Decimal
    Public Property Stanje As Decimal
End Class

Public Class PrometDBF
    Public Property Prodavnica As Integer
    Public Property Kasa As Integer
    Public Property Broj As Integer
    Public Property Datum As Date
    Public Property SifraArtikla As Integer
    Public Property NazivArtikla As String
    Public Property Kolicina As Decimal
    Public Property Cena As Decimal
    Public Property Rabat As Decimal
    Public Property ProdajnaCena As Decimal
    Public Property Iznos As Decimal
    Public Property Fiskalizovano As Boolean
End Class

