' Fiksni popust na artikal (tabela ArtikliPopust).
' Kasa ga preuzima sa API-ja (dajnovepopustezakasu) i cuva u svojoj lokalnoj bazi.
Public Class ArtikalPopust
    Public Property Prodavnica As Integer
    Public Property SifraArtikla As Integer
    Public Property Cena As Decimal
    Public Property Rabat As Decimal
    Public Property ProdajnaCena As Decimal
    Public Property Aktivacija As DateTime?
    Public Property Aktivan As Boolean
End Class
