Imports System.Net.Http
Imports System.Text
Imports System.Text.Json
Imports Newtonsoft.Json

Public Class OllamaChatService
    Private ReadOnly _httpClient As HttpClient
    ' Obavezno unesite IP adresu vašeg Windows Servera 2022
    Private Const OllamaChatUrl As String = "http://185.190.153.249:11434/api/chat"
    Private Const ModelName As String = "foxtech-sql" ' Naziv modela iz Modelfile-a

    ' Ovde se čuva istorija razgovora tokom trenutne sesije
    Private ReadOnly _istorijaRazgovora As List(Of ChatMessage) = New List(Of ChatMessage)()

    Public Sub New()
        _httpClient = New HttpClient()
        ' Možete postaviti duži timeout jer serverski odziv može potrajati u zavisnosti od hardvera
        _httpClient.Timeout = TimeSpan.FromMinutes(2)
    End Sub

    ''' <summary>
    ''' Šalje pitanje klijenta, pamti istoriju i vraća odgovor asistenta.
    ''' </summary>
    Public Async Function PosaljiPorukuAsync(korisnickiUnos As String) As Task(Of String)
        ' 1. Dodajemo novo pitanje korisnika u istoriju
        _istorijaRazgovora.Clear()
        _istorijaRazgovora.Add(New ChatMessage("user", korisnickiUnos))

        ' 2. Kreiramo JSON telo za /api/chat endpoint
        Dim requestBody = New With {
            .model = ModelName,
            .messages = _istorijaRazgovora,
            .stream = False ' Isključeno radi jednostavnosti primaoca cele poruke odjednom
        }

        Dim json = Text.Json.JsonSerializer.Serialize(requestBody)
        Dim content = New StringContent(json, Encoding.UTF8, "application/json")

        ' Ollama vraća objekat u kojem se nalazi "message": {"role": "assistant", "content": "tekst..."}
        Dim messageElement = Nothing, contentElement = Nothing

        Try
            Dim response = Await _httpClient.PostAsync(OllamaChatUrl, content)
            response.EnsureSuccessStatusCode()

            Dim responseString = Await response.Content.ReadAsStringAsync()

            ' 3. Parsiramo specifičnu strukturu koju vraća /api/chat
            Dim doc = JsonDocument.Parse(responseString)
            Dim root = doc.RootElement

            If root.TryGetProperty("message", messageElement) AndAlso messageElement.TryGetProperty("content", contentElement) Then
                Dim odgovorAsistenta As String = contentElement.GetString()

                ' 4. VAŽNO: Dodajemo odgovor asistenta u istoriju kako bi ga model pamtio u sledećem koraku
                _istorijaRazgovora.Add(New ChatMessage("assistant", odgovorAsistenta))

                Return odgovorAsistenta
            End If

            Return "Greška: Format odgovora nije prepoznat."
        Catch ex As Exception
            ' U realnoj aplikaciji ovde možete logovati grešku
            Return $"Greška u komunikaciji sa AI serverom: {ex.Message}"
        End Try
    End Function

    ''' <summary>
    ''' Briše istoriju i resetuje razgovor (npr. kada korisnik otvori novi prozor za pomoć)
    ''' </summary>
    Public Sub ResetujRazgovor()
        _istorijaRazgovora.Clear()
    End Sub

    Public Function IzdvojiSqlIzOdgovora(siroviOdgovor As String) As String
        If String.IsNullOrWhiteSpace(siroviOdgovor) Then Return ""

        Dim ociscenTekst As String = siroviOdgovor.Trim()

        ' 1. Uklanjamo početni ```json ili samo ``` ako postoje
        If ociscenTekst.StartsWith("```json") Then
            ociscenTekst = ociscenTekst.Substring(7).Trim()
ElseEdge:
            If ociscenTekst.StartsWith("```") Then
                ociscenTekst = ociscenTekst.Substring(3).Trim()
            End If

            ' 2. Uklanjamo završni ``` ako postoji
            If ociscenTekst.EndsWith("```") Then
                ociscenTekst = ociscenTekst.Substring(0, ociscenTekst.Length - 3).Trim()
            End If

            Try
                ' 3. Deserijalizujemo očišćeni čisti JSON string
                Dim pozivAlata As New AiAlatPoziv
                JsonConvert.PopulateObject(ociscenTekst, pozivAlata)

                If pozivAlata IsNot Nothing AndAlso pozivAlata.alat = "izvrsi_sql" Then
                    ' Vraćamo čist SQL izraz iz "argument" polja
                    Return pozivAlata.argument.Trim()
                End If
            Catch ex As Json.JsonException
                ' Ako deserijalizacija ne uspe, proveravamo da li je AI vratio direktno sirovi SQL (fallback)
                If ociscenTekst.ToUpper().StartsWith("SELECT ") Then
                    Return ociscenTekst
                End If
            End Try
        End If
        Return ""
    End Function

    Public Async Function OslobodiVramServeraAsync() As Task
        Using klijent As New HttpClient()
            ' Šaljemo zahtev na /api/generate sa keep_alive = 0
            Dim jsonTelo As String = "{""model"": ""foxtech-sql"", ""keep_alive"": 0}"
            Dim sadrzaj As New StringContent(jsonTelo, Encoding.UTF8, "application/json")

            Try
                Await klijent.PostAsync("http://185.190.153.249:11434/api/generate", sadrzaj)
            Catch ex As Exception
                ' Ignorišemo greške ako je server nedostupan
            End Try
        End Using
    End Function
End Class

