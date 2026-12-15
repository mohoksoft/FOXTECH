' Zapis iz tabele LoyaltyKupci - kupac u loyalty programu prodavnice.
' LoyaltyKod (FXK + prodavnica 3 cifre + ID 7 cifara) dodeljuje API pri unosu novog kupca.
Public Class LoyaltyKupac
    Public Property Id As Integer          ' 0 = novi kupac
    Public Property Prodavnica As Integer
    Public Property LoyaltyKod As String
    Public Property Ime As String
    Public Property Prezime As String
    Public Property Telefon As String
    Public Property Email As String
    Public Property DatumRegistracije As DateTime?
    Public Property SaglasnostDatum As DateTime?
    Public Property SaglasnostVerzija As String
    Public Property Aktivan As Boolean = True
    Public Property Anonimizovan As Boolean
    Public Property Korisnik As String
    Public Property VremeIzmene As DateTime?

    ' ---- Stanje (racuna API iz racuna i obracunskih perioda) ----
    Public Property TokeniTekuci As Integer
    Public Property TokeniProsli As Integer
    Public Property Nivo As String               ' Nothing = bez nivoa
    Public Property Popust As Decimal            ' po tekucim pravilima; 0 ako je kupac neaktivan
    Public Property NivoIzPerioda As String      ' TEKUCI ili PROSLI
    Public Property NivoVaziDo As DateTime?
    Public Property SledeciNivo As String
    Public Property DoSledecegNivoa As Integer
    Public Property TekuciPeriodOd As DateTime?
    Public Property TekuciPeriodDo As DateTime?
    Public Property ProsliPeriodOd As DateTime?
    Public Property ProsliPeriodDo As DateTime?

    <Newtonsoft.Json.JsonIgnore>
    Public ReadOnly Property NivoPrikaz As String
        Get
            Return If(String.IsNullOrEmpty(Nivo), "-", Nivo)
        End Get
    End Property

    <Newtonsoft.Json.JsonIgnore>
    Public ReadOnly Property StatusPrikaz As String
        Get
            Return If(Aktivan, Recnik.DajRec("Aktivan", Kineski), Recnik.DajRec("Neaktivan", Kineski))
        End Get
    End Property
End Class

' Zapis iz tabele LoyaltyKupciIstorija
Public Class LoyaltyKupacIstorija
    Public Property Id As Integer
    Public Property KupacId As Integer
    Public Property Prodavnica As Integer
    Public Property VremeIzmene As DateTime
    Public Property VrstaIzmene As String
    Public Property Opis As String
    Public Property Korisnik As String

    <Newtonsoft.Json.JsonIgnore>
    Public ReadOnly Property VrstaPrikaz As String
        Get
            Select Case VrstaIzmene
                Case "KREIRANJE" : Return Recnik.DajRec("Kreiranje", Kineski)
                Case "AKTIVIRAN" : Return Recnik.DajRec("Aktiviran", Kineski)
                Case "DEAKTIVIRAN" : Return Recnik.DajRec("Deaktiviran", Kineski)
                Case Else : Return Recnik.DajRec("Izmena", Kineski)
            End Select
        End Get
    End Property
End Class

' Racun kupca (prodaja +tokeni, refundacija -tokeni) iz pogleda vLoyaltyTokeni
Public Class LoyaltyKupovina
    Public Property KupacId As Integer
    Public Property Prodavnica As Integer
    Public Property Kasa As Integer
    Public Property Broj As Integer
    Public Property Datum As DateTime
    Public Property DatumObracuna As DateTime
    Public Property Transakcija As Integer       ' 1 = prodaja, 2 = refundacija
    Public Property Fiskalizovano As Boolean
    Public Property Iznos As Decimal
    Public Property Tokeni As Integer
    Public Property LoyaltyNivo As String
    Public Property LoyaltyPopust As Decimal?
    Public Property OriginalKasa As Integer?
    Public Property OriginalBroj As Integer?
    Public Property PeriodOd As DateTime?
    Public Property PeriodDo As DateTime?

    <Newtonsoft.Json.JsonIgnore>
    Public ReadOnly Property VrstaPrikaz As String
        Get
            Dim v As String = If(Transakcija = 2, Recnik.DajRec("Refundacija", Kineski), Recnik.DajRec("Prodaja", Kineski))
            If Not Fiskalizovano Then v &= " *"
            Return v
        End Get
    End Property

    <Newtonsoft.Json.JsonIgnore>
    Public ReadOnly Property PeriodPrikaz As String
        Get
            If Not PeriodOd.HasValue Then Return Recnik.DajRec("van perioda", Kineski)
            Return PeriodOd.Value.ToString("dd.MM.yy") & " - " & PeriodDo.Value.ToString("dd.MM.yy")
        End Get
    End Property

    <Newtonsoft.Json.JsonIgnore>
    Public ReadOnly Property NivoNaRacunu As String
        Get
            If String.IsNullOrEmpty(LoyaltyNivo) Then Return "-"
            Return LoyaltyNivo & If(LoyaltyPopust.HasValue, " " & LoyaltyPopust.Value.ToString("0.##") & "%", "")
        End Get
    End Property

    <Newtonsoft.Json.JsonIgnore>
    Public ReadOnly Property Napomena As String
        Get
            If Transakcija = 2 AndAlso OriginalBroj.HasValue Then Return Recnik.DajRec("original", Kineski) & " " & OriginalKasa & "/" & OriginalBroj & " " & DatumObracuna.ToString("dd.MM.yyyy")
            Return ""
        End Get
    End Property
End Class

' Odgovor API-ja na snimanje kupca: status + ID i kod kupca
Public Class LoyaltyKupacResponse
    Public Property Status As String
    Public Property Message As String
    Public Property KupacId As Integer
    Public Property LoyaltyKod As String
End Class
