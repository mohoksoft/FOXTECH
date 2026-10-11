Public Class FiskalniRacun
    Implements IApiMessage
    Public Property Prodavnica As Integer
    Public Property Kasa As Integer
    Public Property Broj As Integer
    Public Property Datum As String
    Public Property VrstaRacuna As Integer
    Public Property Transakcija As Integer
    Public Property ReferentniDokument As String
    Public Property ReferentnoVreme As String
    Public Property VrstaIdentifikacije As Integer
    Public Property Identifikacija As String
    Public Property VremeFiskalizacije As String
    Public Property Fiskalizovano As Boolean
    Public Property Stavke As List(Of FiskalniRacunStavka) = New List(Of FiskalniRacunStavka)
    Public Property Iznos As Double = 0.0F
    Public Property Bekap As Boolean
    Public Property Kasir As Integer
End Class
Public Class FiskalniRacunStavka
    Implements IApiMessage
    Public Property Prodavnica As Integer
    Public Property Kasa As Integer
    Public Property Broj As Integer
    Public Property Rbr As Integer
    Public Property SifraArtikla As Integer
    Public Property NazivArtikla As String
    Public Property JedinicaMere As String
    Public Property PDVTarifa As Integer
    Public Property Kolicina As Single
    Public Property Rabat As Single
    Public Property Cena As Single
    Public Property ProdajnaCena As Single
    Public Property Iznos As Single
    Public Property VremeUnosa As String
    Public Property Brisanje As Boolean = False
    Public Property Bekap As Boolean = False
End Class
