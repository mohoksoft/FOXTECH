Imports System.IO
Imports System.Windows.Media.Imaging

' Zapis iz tabele LoyaltyPromo - reklamna strana (strana "Novosti" u aplikaciji za telefon).
' Slika je JPEG smanjen na najvise 800 px sirine (smanjuje je Prodavnica pre slanja na API).
Public Class LoyaltyPromo
    Public Property Id As Integer              ' 0 = nova reklama
    Public Property Prodavnica As Integer
    Public Property Naslov As String
    Public Property Opis As String
    Public Property Slika As Byte()            ' pri izmeni Nothing = slika se ne menja
    Public Property SlikaTip As String = "image/jpeg"
    Public Property Sirina As Integer?
    Public Property Visina As Integer?
    Public Property Redosled As Integer
    Public Property VaziOd As DateTime?        ' Nothing = odmah
    Public Property VaziDo As DateTime?        ' Nothing = bez kraja
    Public Property Aktivan As Boolean = True
    Public Property Korisnik As String
    Public Property VremeUnosa As DateTime?
    Public Property VremeIzmene As DateTime?
    Public Property Status As String           ' PRIKAZUJE_SE / SAKRIVENA / CEKA / ISTEKLA (racuna API)

    Private _slikaPrikaz As BitmapImage

    ' Slika za prikaz u listi i u pregledu
    <Newtonsoft.Json.JsonIgnore>
    Public ReadOnly Property SlikaPrikaz As BitmapImage
        Get
            If _slikaPrikaz Is Nothing AndAlso Slika IsNot Nothing AndAlso Slika.Length > 0 Then
                _slikaPrikaz = SlikaIzBajtova(Slika)
            End If
            Return _slikaPrikaz
        End Get
    End Property

    <Newtonsoft.Json.JsonIgnore>
    Public ReadOnly Property StatusPrikaz As String
        Get
            Select Case Status
                Case "PRIKAZUJE_SE" : Return Recnik.DajRec("Prikazuje se", Kineski)
                Case "SAKRIVENA" : Return Recnik.DajRec("Sakrivena", Kineski)
                Case "CEKA" : Return Recnik.DajRec("Čeka početak", Kineski)
                Case "ISTEKLA" : Return Recnik.DajRec("Istekla", Kineski)
                Case Else : Return Status
            End Select
        End Get
    End Property

    <Newtonsoft.Json.JsonIgnore>
    Public ReadOnly Property PeriodPrikaz As String
        Get
            If Not VaziOd.HasValue AndAlso Not VaziDo.HasValue Then Return Recnik.DajRec("bez ograničenja", Kineski)
            Return If(VaziOd.HasValue, VaziOd.Value.ToString("dd.MM.yyyy"), "...") & " - " & If(VaziDo.HasValue, VaziDo.Value.ToString("dd.MM.yyyy"), "...")
        End Get
    End Property

    Public Shared Function SlikaIzBajtova(bajtovi As Byte()) As BitmapImage
        Try
            Dim bi As New BitmapImage()
            Using ms As New MemoryStream(bajtovi)
                bi.BeginInit()
                bi.CacheOption = BitmapCacheOption.OnLoad
                bi.StreamSource = ms
                bi.EndInit()
            End Using
            bi.Freeze()
            Return bi
        Catch
            Return Nothing
        End Try
    End Function
End Class

' Zapis iz tabele LoyaltyUputstva - odeljak strane "Uputstva" u aplikaciji
Public Class LoyaltyUputstvo
    Public Property Id As Integer              ' 0 = novi odeljak
    Public Property Prodavnica As Integer
    Public Property Naslov As String
    Public Property Tekst As String
    Public Property Redosled As Integer
    Public Property Aktivan As Boolean = True
    Public Property Korisnik As String
    Public Property VremeUnosa As DateTime?
    Public Property VremeIzmene As DateTime?

    <Newtonsoft.Json.JsonIgnore>
    Public ReadOnly Property StatusPrikaz As String
        Get
            Return If(Aktivan, Recnik.DajRec("Prikazuje se", Kineski), Recnik.DajRec("Sakriven", Kineski))
        End Get
    End Property
End Class

' Zapis iz tabele LoyaltySaglasnosti - verzija teksta saglasnosti za obradu podataka o licnosti
Public Class LoyaltySaglasnost
    Public Property Id As Integer              ' 0 = nova verzija
    Public Property Prodavnica As Integer
    Public Property Verzija As String
    Public Property Naslov As String
    Public Property Tekst As String
    Public Property VaziOd As DateTime
    Public Property Korisnik As String
    Public Property VremeUnosa As DateTime?
    Public Property VremeIzmene As DateTime?
    Public Property BrojKupaca As Integer      ' koliko kupaca je pristalo na verziju (racuna API)
    Public Property Status As String           ' VAZECA / BUDUCA / RANIJA (racuna API)

    <Newtonsoft.Json.JsonIgnore>
    Public ReadOnly Property StatusPrikaz As String
        Get
            Select Case Status
                Case "VAZECA" : Return Recnik.DajRec("Važeća", Kineski)
                Case "BUDUCA" : Return Recnik.DajRec("Buduća", Kineski)
                Case "RANIJA" : Return Recnik.DajRec("Ranija", Kineski)
                Case Else : Return Status
            End Select
        End Get
    End Property

    ' Tekst verzije ne sme da se menja kada je bar jedan kupac pristao na nju
    <Newtonsoft.Json.JsonIgnore>
    Public ReadOnly Property Zakljucana As Boolean
        Get
            Return BrojKupaca > 0
        End Get
    End Property
End Class
