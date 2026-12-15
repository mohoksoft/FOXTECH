' Statisticki izvestaji (Promet) - podaci koje vraca API (api/izvestaj/...) i zahtev za Excel (api/izvestajexcel).
' Tipovi kolona: "tekst", "broj" (ceo broj), "iznos", "procenat", "datum".
Public Class IzvestajPodaci
    Public Property Vrsta As String
    Public Property Kolone As New List(Of String)
    Public Property Tipovi As New List(Of String)
    Public Property Redovi As New List(Of Object())
    Public Property Poruka As String
End Class

Public Class IzvestajExcelZahtev
    Public Property Naslov As String
    Public Property Podnaslov As String
    Public Property Kolone As New List(Of String)
    Public Property Tipovi As New List(Of String)
    Public Property Redovi As New List(Of Object())
End Class

' Opis jednog izvestaja u meniju Prometa
Public Class IzvestajDefinicija
    Public Property Kod As String              ' kod za API (ili za_dan / za_period / dbf - postojeci izvestaji)
    Public Property Grupa As String            ' PROMET, ARTIKLI, POPUSTI, LOJALNOST, KONTROLNI
    Public Property Naziv As String            ' tekst na tasteru (srpski, prevodi se)
    Public Property Opis As String             ' tooltip / opis iznad tabele
    Public Property Zbir As String()           ' kolone (srpski nazivi) koje se sabiraju u podnozju
    Public Property GrafOznaka As String       ' kolona sa oznakom za grafikon (Nothing = bez grafikona)
    Public Property GrafVrednost As String     ' kolona sa vrednoscu za grafikon
    Public Property GrafNajvise As Integer = 40 ' najvise stubica (prvih N redova)
    Public Property PrevodVrednosti As String() ' kolone cije se vrednosti prevode (Dan, Vrsta popusta...)
    Public Property SamoJedanDatum As Boolean   ' koristi samo datum Od
End Class
