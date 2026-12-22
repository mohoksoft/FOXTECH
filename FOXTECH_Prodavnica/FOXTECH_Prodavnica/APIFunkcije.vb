Imports System.Data
Imports System.Data.SqlClient
Imports System.Diagnostics.Eventing
Imports System.Net.Http
Imports System.Net.Http.Headers
Imports System.Security.Policy
Imports System.Text
Imports Newtonsoft.Json
Imports System.Text.Json
Imports ZXing
Imports JsonSerializer = System.Text.Json.JsonSerializer
Imports System.Security

Module APIFunkcije

    Public httpClient As New HttpClient()

#Region "Sifarnici"
    Public Async Function DajSifarnikRobnihKuca(Optional api As Boolean = False) As Task(Of List(Of Prodavnica))
        Dim lp As List(Of Prodavnica) = New List(Of Prodavnica)()
        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/sifarnikrobnihkuca")
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        Else
            Veza.Open()
            Dim cmd As New SqlCommand("SELECT * FROM SifarnikRobnihKuca WHERE Pasivan = 0", Veza)
            Dim dr As SqlDataReader = cmd.ExecuteReader()
            While dr.Read()
                Dim p As New Prodavnica With {
                    .Sifra = dr("Sifra"),
                    .Naziv = dr("Naziv")
                }
                lp.Add(p)
            End While
            dr.Close()
            Veza.Close()
        End If

        Return lp
    End Function
    Public Async Function DajSifarnikProdavnica(Optional api As Boolean = False) As Task(Of List(Of Prodavnica))
        Dim lp As List(Of Prodavnica) = New List(Of Prodavnica)()
        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/sifarnikprodavnica")
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        Else
            Veza.Open()
            Dim cmd As New SqlCommand("SELECT * FROM SifarnikProdavnica WHERE Pasivan = 0", Veza)
            Dim dr As SqlDataReader = cmd.ExecuteReader()
            While dr.Read()
                Dim p As New Prodavnica With {
                    .Sifra = dr("Sifra"),
                    .Naziv = dr("Naziv")
                }
                lp.Add(p)
            End While
            dr.Close()
            Veza.Close()
        End If

        Return lp
    End Function
    Public Async Function DajSifarnikKasa(Optional api As Boolean = False) As Task(Of List(Of Kasa))
        Dim lp As List(Of Kasa) = New List(Of Kasa)()
        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/sifarnikkasa")
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        Else
            Veza.Open()
            Dim cmd As New SqlCommand("SELECT * FROM SifarnikKasa WHERE Pasivan = 0", Veza)
            Dim dr As SqlDataReader = cmd.ExecuteReader()
            While dr.Read()
                Dim p As New Kasa With {
                    .Prodavnica = dr("Prodavnica"),
                    .Sifra = dr("Kasa"),
                    .PFRBroj = dr("PFRBroj"),
                    .Pasivan = dr("Pasivan")
                }
                lp.Add(p)
            End While
            dr.Close()
            Veza.Close()
        End If

        Return lp
    End Function
    Public Async Function DajSetovanjaZaProdavnicu(Optional api As Boolean = False) As Task(Of Setovanja)
        Dim lp As Setovanja = New Setovanja
        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajsetovanjazaprodavnicu")
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        Else
            Veza.Open()
            Dim cmd As New SqlCommand("SELECT * FROM SetovanjaZaProdavnicu WHERE", Veza)
            Dim dr As SqlDataReader = cmd.ExecuteReader()
            While dr.Read()
                Dim p As New Setovanja With {
                    .Prodavnica = dr("Prodavnica"),
                    .Kasa = dr("Kasa"),
                    .Vlasnik = dr("Vlasnik"),
                    .IPAdresaWEBServera = dr("IPAdresaWEBServera")
                }
            End While
            dr.Close()
            Veza.Close()
        End If

        Return lp
    End Function
    Public Async Function SnimiSetovanjaZaProdavnicu(prodavnica As Integer, kasa As Integer, Optional api As Boolean = False) As Task(Of Response)
        Dim lp As Response = New Response
        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/snimisetovanjazaprodavnicu/" & prodavnica & "/" & kasa)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        Else
            Try
                Dim reader As SqlDataReader
                Veza.Open()

                Dim cmd As SqlCommand = New SqlCommand("SELECT * FROM SetovanjaZaProdavnicu WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa", Veza)
                cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa

                reader = cmd.ExecuteReader()

                If reader.HasRows = False Then
                    cmd = New SqlCommand("INSERT INTO SetovanjaZaProdavnicu VALUES(@Prodavnica,@Kasa)", Veza)
                    cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                    cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
                    cmd.ExecuteNonQuery()
                End If

            Catch e As SqlException
                lp.Status = "Error"
                lp.Message = e.Message
            Finally
                Veza.Close()
            End Try

        End If

        Return lp
    End Function
    Public Async Function DajSifarnikRobnihGrupa(Optional api As Boolean = False) As Task(Of List(Of Sifarnik))
        Dim lp As List(Of Sifarnik) = New List(Of Sifarnik)()
        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajrobnegrupe")
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        Else
            Veza.Open()
            Dim cmd As New SqlCommand("SELECT * FROM SifarnikArtikliRobneGrupe WHERE Pasivan = 0", Veza)
            Dim dr As SqlDataReader = cmd.ExecuteReader()
            While dr.Read()
                Dim p As New Sifarnik With {
                    .Sifra = dr("Sifra"),
                    .NazivSrpski = dr("NazivSrpski"),
                    .NazivKineski = dr("NazivKineski"),
                    .Pasivan = dr("Pasivan")
                }
                lp.Add(p)
            End While
            dr.Close()
            Veza.Close()
        End If

        Return lp
    End Function
    Public Async Function DajPoreskeStope(Optional api As Boolean = False) As Task(Of List(Of Sifarnik))
        Dim lp As List(Of Sifarnik) = New List(Of Sifarnik)()

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajporeskestope")
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        Else
            Veza.Open()
            Dim cmd As New SqlCommand("SELECT * FROM SifarnikPoreskeStope", Veza)
            Dim dr As SqlDataReader = cmd.ExecuteReader()
            While dr.Read()
                Dim p As New Sifarnik With {
                    .Sifra = dr("Sifra"),
                    .NazivSrpski = dr("TipStope"),
                    .Stopa = dr("Stopa")
                }
                lp.Add(p)
            End While
            dr.Close()
            Veza.Close()
        End If

        Return lp
    End Function
    Public Async Function DajTransakcije(Optional api As Boolean = False) As Task(Of List(Of Sifarnik))
        Dim lp As List(Of Sifarnik) = New List(Of Sifarnik)()

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajtransakcije")
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        Else
            Veza.Open()
            Dim cmd As New SqlCommand("SELECT * FROM SifarnikTransakcija", Veza)
            Dim dr As SqlDataReader = cmd.ExecuteReader()
            While dr.Read()
                Dim p As New Sifarnik With {
                    .Sifra = dr("Sifra"),
                    .NazivSrpski = dr("Naziv"),
                    .Pasivan = dr("Pasivan")
                }
                lp.Add(p)
            End While
            dr.Close()
            Veza.Close()
        End If

        Return lp
    End Function
    Public Async Function DajIdentifikacije(Optional api As Boolean = False) As Task(Of List(Of Sifarnik))
        Dim lp As List(Of Sifarnik) = New List(Of Sifarnik)()

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajvrsteidentifikacije")
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        Else
            Veza.Open()
            Dim cmd As New SqlCommand("SELECT * FROM SifarnikVrstaIdentifikacije", Veza)
            Dim dr As SqlDataReader = cmd.ExecuteReader()
            While dr.Read()
                Dim p As New Sifarnik With {
                     .Sifra = dr("Sifra"),
                    .NazivSrpski = dr("Naziv"),
                    .Pasivan = dr("Pasivan")
                }
                lp.Add(p)
            End While
            dr.Close()
            Veza.Close()
        End If

        Return lp
    End Function
    Public Async Function DajVrstePlacanja(Optional api As Boolean = False) As Task(Of List(Of Sifarnik))
        Dim lp As List(Of Sifarnik) = New List(Of Sifarnik)()

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajvrsteplacanja")
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        Else
            Veza.Open()
            Dim cmd As New SqlCommand("SELECT * FROM SifarnikVrstaPlacanja", Veza)
            Dim dr As SqlDataReader = cmd.ExecuteReader()
            While dr.Read()
                Dim p As New Sifarnik With {
                     .Sifra = dr("Sifra"),
                    .NazivSrpski = dr("Naziv"),
                    .Pasivan = dr("Pasivan")
                }
                lp.Add(p)
            End While
            dr.Close()
            Veza.Close()
        End If

        Return lp
    End Function
    Public Async Function DajVrsteRacuna(Optional api As Boolean = False) As Task(Of List(Of Sifarnik))
        Dim lp As List(Of Sifarnik) = New List(Of Sifarnik)()

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajvrsteracuna")
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        Else
            Veza.Open()
            Dim cmd As New SqlCommand("SELECT * FROM SifarnikVrstaRacuna", Veza)
            Dim dr As SqlDataReader = cmd.ExecuteReader()
            While dr.Read()
                Dim p As New Sifarnik With {
                    .Sifra = dr("Sifra"),
                    .NazivSrpski = dr("Naziv"),
                    .Pasivan = dr("Pasivan")
                }
                lp.Add(p)
            End While
            dr.Close()
            Veza.Close()
        End If

        Return lp
    End Function
    Public Async Function SnimiRobnuGrupu(rgp As Sifarnik, Optional api As Boolean = False) As Task(Of Response)
        Dim lp As Response = New Response
        Dim url As String = KonekcijaAPI & "/api/snimirobnugrupu"
        If api Then
            Using client As New HttpClient()
                Dim jsonPayload As String = JsonConvert.SerializeObject(rgp)
                Dim content As New StringContent(jsonPayload, Encoding.UTF8, "application/json")
                Dim response As HttpResponseMessage = Await client.PostAsync(url, content)

                If response.IsSuccessStatusCode Then
                    Dim responseBody As String = Await response.Content.ReadAsStringAsync()
                    JsonConvert.PopulateObject(responseBody, lp)
                Else
                    lp.Message = response.ReasonPhrase
                End If
            End Using
        Else
            Try
                Dim reader As SqlDataReader
                Veza.Open()

                Dim cmdArt As SqlCommand = New SqlCommand("SELECT * FROM SifarnikArtikliRobneGrupe WHERE Sifra = " & rgp.Sifra.ToString(), Veza)
                reader = cmdArt.ExecuteReader()

                If reader.HasRows = False Then
                    Dim cmd As SqlCommand = New SqlCommand("INSERT INTO SifarnikArtikliRobneGrupe VALUES(@Sifra,@NazivSrpski,@NazivKineski,@Pasivan)", Veza)
                    cmd.Parameters.Add("@Sifra", SqlDbType.Int).Value = rgp.Sifra
                    cmd.Parameters.Add("@NazivSrpski", SqlDbType.NVarChar).Value = rgp.NazivSrpski
                    cmd.Parameters.Add("@NazivKineski", SqlDbType.NVarChar).Value = rgp.NazivKineski
                    cmd.Parameters.Add("@Pasivan", SqlDbType.Bit).Value = rgp.Pasivan
                    cmd.ExecuteNonQuery()
                Else
                    Dim cmd As SqlCommand = New SqlCommand("UPDATE SifarnikArtikliRobneGrupe SET NazivSrpski = @NazivSrpski,NazivKineski = @NazivKineski,Pasivan = @Pasivan " _
                                                           & " WHERE Sifra = @Sifra", Veza)
                    cmd.Parameters.Add("@Sifra", SqlDbType.Int).Value = rgp.Sifra
                    cmd.Parameters.Add("@NazivSrpski", SqlDbType.NVarChar).Value = rgp.NazivSrpski
                    cmd.Parameters.Add("@NazivKineski", SqlDbType.NVarChar).Value = rgp.NazivKineski
                    cmd.Parameters.Add("@Pasivan", SqlDbType.Bit).Value = rgp.Pasivan
                    cmd.ExecuteNonQuery()
                End If

            Catch e As SqlException
                lp.Status = "Error"
                lp.Message = e.Message
            Finally
                Veza.Close()
            End Try

        End If

        Return lp
    End Function
#End Region



#Region "Daj/Snimi Artikal"
    Public Async Function DajArtikle(prodavnica As Integer, Optional api As Boolean = False) As Task(Of List(Of Artikal))
        Dim lp As List(Of Artikal) = New List(Of Artikal)()

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajartikle/" & prodavnica)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        Else
            Try
                Veza.Open()
                Using command As SqlCommand = New SqlCommand("SELECT dbo.SifarnikArtikli.*, dbo.Lager.Cena, dbo.Lager.Prodavnica 
                        FROM dbo.Lager INNER JOIN dbo.SifarnikArtikli ON dbo.Lager.SifraArtikla = dbo.SifarnikArtikli.Sifra 
                        WHERE (dbo.Lager.Prodavnica = " & prodavnica & ")", Veza)
                    Using reader As SqlDataReader = command.ExecuteReader()
                        While reader.Read()
                            Dim artikal As Artikal = New Artikal With {
                                .Prodavnica = Convert.ToInt32(reader("Prodavnica")),
                                .Grupa = Convert.ToInt32(reader("Grupa")),
                                .Sifra = Convert.ToInt32(reader("Sifra")),
                                .NazivSrpski = reader("NazivSrpski").ToString(),
                                .NazivKineski = reader("NazivKineski").ToString(),
                                .Opis = reader("Opis").ToString(),
                                .KataloskiBroj = reader("KataloskiBroj").ToString(),
                                .BarCod = reader("BarCod").ToString(),
                                .JedinicaMere = reader("JedinicaMere").ToString(),
                                .TipPoreskeStope = Convert.ToInt32(reader("TipPoreskeStope")),
                                .Cena = Convert.ToSingle(reader("Cena")),
                                .Pasivan = Convert.ToBoolean(reader("Pasivan"))
            }
                            lp.Add(artikal)
                        End While
                        reader.Close()
                    End Using
                End Using

            Catch ex As Exception
                Console.WriteLine($"Error fetching articles: {ex.Message}")
            Finally
                Veza.Close()
            End Try
        End If

        Return lp
    End Function
    Public Async Function DajNovuSifruArtikla(Optional api As Boolean = False) As Task(Of Response)
        Dim lp As Response = New Response

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajnovusifruartikla")
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try

        End If

        Return lp
    End Function
    Public Async Function DajSveArtikleAsync(sifraProdavnice As Integer,
                                                   Optional pageSize As Integer = 5000) As Task(Of List(Of Artikal))

        Dim sviArtikli As New List(Of Artikal)()
        Dim page As Integer = 1
        Dim urlBase As String = $"https://localhost:7036/MPLocal/api/dajartikle/{sifraProdavnice}"

        ' JSON options
        Dim jsonOptions As New JsonSerializerOptions With {
            .PropertyNameCaseInsensitive = True
        }

        While True
            Dim url As String = $"{urlBase}?page={page}&pageSize={pageSize}"

            Dim response As HttpResponseMessage = Await httpClient.GetAsync(url)

            If Not response.IsSuccessStatusCode Then
                ' Ako server vrati grešku, prekidamo petlju
                Exit While
            End If

            ' pročitaj string pa deserializuj
            Dim jsonString As String = Await response.Content.ReadAsStringAsync()
            Dim artikliPage As List(Of Artikal) = JsonSerializer.Deserialize(Of List(Of Artikal))(jsonString, jsonOptions)

            ' Ako nema više podataka (null ili 0 redova), prekidamo petlju
            If artikliPage Is Nothing OrElse artikliPage.Count = 0 Then
                Exit While
            End If

            ' Dodaj ovu stranicu
            sviArtikli.AddRange(artikliPage)

            ' Ako vraćena stranica ima manje od pageSize → znamo da je poslednja stranica
            If artikliPage.Count < pageSize Then
                Exit While
            End If

            ' sledeća stranica
            page += 1
        End While

        Return sviArtikli
    End Function
    Public Async Function DajArtikalPoBarCodu(prodavnica As Integer, barkod As String, Optional api As Boolean = False) As Task(Of Artikal)
        Dim lp As Artikal = New Artikal

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajartikalpobc/" & prodavnica & "/" & barkod)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        Else
            Try
                Veza.Open()
                Using command As SqlCommand = New SqlCommand("SELECT dbo.SifarnikArtikli.*, dbo.Lager.Cena, dbo.Lager.Prodavnica 
                            FROM dbo.Lager INNER JOIN dbo.SifarnikArtikli ON dbo.Lager.BarCod = dbo.SifarnikArtikli.BarCod 
                            WHERE (dbo.Lager.Prodavnica = " & prodavnica & ") AND (dbo.Lager.BarCod = '" & barkod & "')", Veza)
                    Using reader As SqlDataReader = command.ExecuteReader()
                        If reader.Read() Then
                            lp.Prodavnica = Convert.ToInt32(reader("Prodavnica"))
                            lp.Grupa = Convert.ToInt32(reader("Grupa"))
                            lp.Sifra = Convert.ToInt32(reader("Sifra"))
                            lp.NazivSrpski = reader("NazivSrpski").ToString()
                            lp.NazivKineski = reader("NazivKineski").ToString()
                            lp.Opis = reader("Opis").ToString()
                            lp.KataloskiBroj = reader("KataloskiBroj").ToString()
                            lp.BarCod = reader("BarCod").ToString()
                            lp.JedinicaMere = reader("JedinicaMere").ToString()
                            lp.TipPoreskeStope = Convert.ToInt32(reader("TipPoreskeStope"))
                            lp.Pasivan = Convert.ToBoolean(reader("Pasivan"))
                            lp.Cena = Convert.ToSingle(reader("Cena"))
                        End If
                        reader.Close()
                    End Using
                End Using

            Catch ex As Exception
                Console.WriteLine($"Error fetching article: {ex.Message}")
            Finally
                Veza.Close()
            End Try
        End If

        Return lp
    End Function
    Public Async Function DajArtikalPoSifri(prodavnica As Integer, sifra As Integer, Optional api As Boolean = False) As Task(Of Artikal)
        Dim lp As Artikal = New Artikal

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajartikalposifri/" & prodavnica & "/" & sifra)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        Else
            Try
                Veza.Open()
                Using command As SqlCommand = New SqlCommand("SELECT dbo.SifarnikArtikli.*, dbo.Lager.Cena, dbo.Lager.Prodavnica 
                            FROM dbo.Lager INNER JOIN dbo.SifarnikArtikli ON dbo.Lager.BarCod = dbo.SifarnikArtikli.BarCod 
                            WHERE (dbo.Lager.Prodavnica = " & prodavnica & ") AND (dbo.Lager.SifraArtikla = " & sifra & ")", Veza)
                    Using reader As SqlDataReader = command.ExecuteReader()
                        If reader.Read() Then
                            lp.Prodavnica = Convert.ToInt32(reader("Prodavnica"))
                            lp.Grupa = Convert.ToInt32(reader("Grupa"))
                            lp.Sifra = Convert.ToInt32(reader("Sifra"))
                            lp.NazivSrpski = reader("NazivSrpski").ToString()
                            lp.NazivKineski = reader("NazivKineski").ToString()
                            lp.Opis = reader("Opis").ToString()
                            lp.KataloskiBroj = reader("KataloskiBroj").ToString()
                            lp.BarCod = reader("BarCod").ToString()
                            lp.JedinicaMere = reader("JedinicaMere").ToString()
                            lp.TipPoreskeStope = Convert.ToInt32(reader("TipPoreskeStope"))
                            lp.Pasivan = Convert.ToBoolean(reader("Pasivan"))
                            lp.Cena = Convert.ToSingle(reader("Cena"))
                        End If
                        reader.Close()
                    End Using
                End Using

            Catch ex As Exception
                Console.WriteLine($"Error fetching article: {ex.Message}")
            Finally
                Veza.Close()
            End Try
        End If

        Return lp
    End Function
    Public Async Function DajArtikalPoSifri(sifra As Integer, Optional api As Boolean = False) As Task(Of Artikal)
        Dim lp As Artikal = New Artikal

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajartikalsifarnik/" & sifra)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        Else
            Try
                Veza.Open()
                Using command As SqlCommand = New SqlCommand("SELECT dbo.SifarnikArtikli.* WHERE SifraA = " & sifra, Veza)
                    Using reader As SqlDataReader = command.ExecuteReader()
                        If reader.Read() Then
                            lp.Prodavnica = Convert.ToInt32(reader("Prodavnica"))
                            lp.Grupa = Convert.ToInt32(reader("Grupa"))
                            lp.Sifra = Convert.ToInt32(reader("Sifra"))
                            lp.NazivSrpski = reader("NazivSrpski").ToString()
                            lp.NazivKineski = reader("NazivKineski").ToString()
                            lp.Opis = reader("Opis").ToString()
                            lp.KataloskiBroj = reader("KataloskiBroj").ToString()
                            lp.BarCod = reader("BarCod").ToString()
                            lp.JedinicaMere = reader("JedinicaMere").ToString()
                            lp.TipPoreskeStope = Convert.ToInt32(reader("TipPoreskeStope"))
                            lp.Pasivan = Convert.ToBoolean(reader("Pasivan"))
                            lp.Cena = Convert.ToSingle(reader("Cena"))
                        End If
                        reader.Close()
                    End Using
                End Using

            Catch ex As Exception
                Console.WriteLine($"Error fetching article: {ex.Message}")
            Finally
                Veza.Close()
            End Try
        End If

        Return lp
    End Function
    Public Async Function SnimiArtikal(art As Artikal, Optional api As Boolean = False) As Task(Of Response)
        Dim url As String = KonekcijaAPI & "/api/snimiartikal"
        Dim resp As New Response
        resp.Status = "OK"
        resp.Message = "Artikal uspešno snimljen."

        If api Then
            Try
                Using client As New HttpClient()
                    Dim jsonPayload As String = JsonConvert.SerializeObject(art)
                    Dim content As New StringContent(jsonPayload, Encoding.UTF8, "application/json")
                    Dim response As HttpResponseMessage = Await client.PostAsync(url, content)

                    If response.IsSuccessStatusCode Then
                        Dim responseBody As String = Await response.Content.ReadAsStringAsync()
                        JsonConvert.PopulateObject(responseBody, resp)
                    Else
                        resp.Message = response.ReasonPhrase
                    End If
                End Using
            Catch e As Exception
                resp.Status = "Error"
                resp.Message = e.Message
            End Try
        Else
            Try
                Dim reader As SqlDataReader
                Veza.Open()

                Dim cmdArt As SqlCommand = New SqlCommand("SELECT * FROM SifarnikArtikli WHERE Sifra = " & art.Sifra, Veza)
                reader = cmdArt.ExecuteReader

                If reader.HasRows = False Then
                    reader.Close()
                    Dim cmd As SqlCommand = New SqlCommand("INSERT INTO SifarnikArtikli VALUES(@Grupa,@Sifra,@NazivSrpski,@NazivKineski,@Opis,@KataloskiBroj,@BarCod," _
                                                           & "@JM,@TipPoreskeStope,@Pasivan)", Veza)
                    cmd.Parameters.Add("@Grupa", SqlDbType.Int).Value = art.Grupa
                    cmd.Parameters.Add("@Sifra", SqlDbType.Int).Value = art.Sifra
                    cmd.Parameters.Add("@NazivSrpski", SqlDbType.NVarChar).Value = art.NazivSrpski
                    cmd.Parameters.Add("@NazivKineski", SqlDbType.NVarChar).Value = art.NazivKineski
                    cmd.Parameters.Add("@Opis", SqlDbType.NVarChar).Value = art.Opis
                    cmd.Parameters.Add("@KataloskiBroj", SqlDbType.NVarChar).Value = art.KataloskiBroj
                    cmd.Parameters.Add("@BarCod", SqlDbType.NVarChar).Value = art.BarCod
                    cmd.Parameters.Add("@JM", SqlDbType.NVarChar).Value = art.JedinicaMere
                    cmd.Parameters.Add("@TipPoreskeStope", SqlDbType.Int).Value = art.TipPoreskeStope
                    cmd.Parameters.Add("@Pasivan", SqlDbType.Bit).Value = art.Pasivan
                    cmd.ExecuteNonQuery()

                    '//' Insert into Lager table
                    Dim lagerCmd As SqlCommand = New SqlCommand("INSERT INTO Lager (Prodavnica, SifraArtikla, BarCod, Cena, Zaliha) " _
                    & "VALUES (@Prodavnica, @SifraArtikla, @BarCod, @Cena, @Zaliha)", Veza)
                    lagerCmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = art.Prodavnica
                    lagerCmd.Parameters.Add("@SifraArtikla", SqlDbType.Int).Value = art.Sifra
                    lagerCmd.Parameters.Add("@BarCod", SqlDbType.NVarChar).Value = art.BarCod
                    lagerCmd.Parameters.Add("@Cena", SqlDbType.Float).Value = art.Cena
                    lagerCmd.Parameters.Add("@Zaliha", SqlDbType.Float).Value = art.Zaliha
                    lagerCmd.ExecuteNonQuery()
                End If
                reader.Close()

            Catch e As Exception
                resp.Status = "Error"
                resp.Message = e.Message
            Finally
                Veza.Close()
            End Try
        End If

        Return resp
    End Function

    Public Async Function BrisiArtikal(art As Artikal) As Task(Of Response)
        Dim resp As New Response
        resp.Status = "OK"
        resp.Message = "Artikal uspešno obrisan."
        Dim httpClient = New HttpClient()
        Dim response As HttpResponseMessage

        httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
        Try
            response = Await httpClient.GetAsync(KonekcijaAPI & "/api/brisiartikal/" & art.Sifra)
            Dim content As String = Await response.Content.ReadAsStringAsync()
            JsonConvert.PopulateObject(content, resp)
        Catch ex As Exception
            Console.WriteLine(ex.Message)
        End Try

        Return resp
    End Function
    Public Async Function UpdateArtikal(art As Artikal, Optional api As Boolean = False) As Task(Of Response)
        Dim url As String = KonekcijaAPI & "/api/updateartikal"
        Dim resp As New Response
        resp.Status = "OK"
        resp.Message = "Artikal uspešno snimljen."

        If api Then
            Using client As New HttpClient()
                Dim jsonPayload As String = JsonConvert.SerializeObject(art)
                Dim content As New StringContent(jsonPayload, Encoding.UTF8, "application/json")
                Dim response As HttpResponseMessage = Await client.PostAsync(url, content)

                If response.IsSuccessStatusCode Then
                    Dim responseBody As String = Await response.Content.ReadAsStringAsync()
                    JsonConvert.PopulateObject(responseBody, resp)
                Else
                    resp.Message = response.ReasonPhrase
                End If
            End Using
        Else
            Try
                Dim reader As SqlDataReader
                Veza.Open()

                Dim cmdArt As SqlCommand = New SqlCommand("SELECT Sifra,SifraArtikla FROM SifarnikArtikli,Lager WHERE Sifra = " & art.Sifra _
                    & " AND Sifra = SifraArtikla AND Prodavnica = @Prodavnica", Veza)
                cmdArt.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = art.Prodavnica
                cmdArt.Parameters.Add("@SifraArtikla", SqlDbType.Int).Value = art.Sifra
                reader = cmdArt.ExecuteReader

                If reader.HasRows = False Then
                    reader.Close()
                    Dim cmd As SqlCommand = New SqlCommand("UPDATE SifarnikArtikli SET Grupa = @Grupa,NazivSrpski = @NazivSrpski,NazivKineski = @NazivKineski," _
                        & "Opis = @Opis,KataloskiBroj = @KataloskiBroj,BarCod = @BarCod,JedinicaMere = @JM,TipPoreskeStope = @TipPoreskeStope,Pasivan = @Pasivan " _
                        & " FROM SifarnikArtikli JOIN Lager ON Sifra = SifraArtikla WHERE Prodavnica = @Prodavnica AND " _
                        & "Sifra = @Sifra", Veza)
                    cmd.Parameters.Add("@Grupa", SqlDbType.Int).Value = art.Grupa
                    cmd.Parameters.Add("@Sifra", SqlDbType.Int).Value = art.Sifra
                    cmd.Parameters.Add("@NazivSrpski", SqlDbType.NVarChar).Value = art.NazivSrpski
                    cmd.Parameters.Add("@NazivKineski", SqlDbType.NVarChar).Value = art.NazivKineski
                    cmd.Parameters.Add("@Opis", SqlDbType.NVarChar).Value = art.Opis
                    cmd.Parameters.Add("@KataloskiBroj", SqlDbType.NVarChar).Value = art.KataloskiBroj
                    cmd.Parameters.Add("@BarCod", SqlDbType.NVarChar).Value = art.BarCod
                    cmd.Parameters.Add("@JM", SqlDbType.NVarChar).Value = art.JedinicaMere
                    cmd.Parameters.Add("@TipPoreskeStope", SqlDbType.Int).Value = art.TipPoreskeStope
                    cmd.Parameters.Add("@Pasivan", SqlDbType.Bit).Value = art.Pasivan
                    cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = art.Prodavnica
                    cmd.ExecuteNonQuery()

                    '//' update Lager table
                    Dim lagerCmd As SqlCommand = New SqlCommand("UPDATE Lager SET Cena = @Cena, Zaliha = @Zaliha " _
                        & "WHERE Prodavnica = @Prodavnica AND SifraArtikla = @SifraArtikla", Veza)
                    lagerCmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = art.Prodavnica
                    lagerCmd.Parameters.Add("@SifraArtikla", SqlDbType.Int).Value = art.Sifra
                    lagerCmd.Parameters.Add("@BarCod", SqlDbType.NVarChar).Value = art.BarCod
                    lagerCmd.Parameters.Add("@Cena", SqlDbType.Float).Value = art.Cena
                    lagerCmd.Parameters.Add("@Zaliha", SqlDbType.Float).Value = art.Zaliha
                    lagerCmd.ExecuteNonQuery()
                End If
                reader.Close()

            Catch e As SqlException
                resp.Status = "Error"
                resp.Message = e.Message
            Finally
                Veza.Close()
            End Try
        End If

        Return resp
    End Function
    Public Async Function DajNoveArtikle(prodavnica As Integer, kasa As Integer) As Task(Of List(Of Artikal))
        Dim lp As List(Of Artikal) = New List(Of Artikal)()

        Dim httpClient = New HttpClient()
        Dim response As HttpResponseMessage

        httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
        Try
            response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajnoveartiklezakasu/" & prodavnica & "/" & kasa)
            Dim content As String = Await response.Content.ReadAsStringAsync()
            JsonConvert.PopulateObject(content, lp)
        Catch ex As Exception
            Console.WriteLine(ex.Message)
        End Try

        Return lp
    End Function
    Public Async Function PotvrdaNovihArtikalaZaKasu(arts As List(Of Artikal), prodavnica As Integer, kasa As Integer) As Task(Of Response)
        Dim url As String = KonekcijaAPI & "/api/potvrdanovihartikalazakasu/" & prodavnica & "/" & kasa
        Dim resp As New Response

        Using client As New HttpClient()
            Dim jsonPayload As String = JsonConvert.SerializeObject(arts)
            Dim content As New StringContent(jsonPayload, Encoding.UTF8, "application/json")
            Dim response As HttpResponseMessage = Await client.PostAsync(url, content)

            If response.IsSuccessStatusCode Then
                Dim responseBody As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(responseBody, resp)
            Else
                resp.Message = response.ReasonPhrase
            End If
        End Using

        Return resp
    End Function

#End Region


#Region "DajFRacun"
    Public Async Function DajFRacuneZaPeriod(prodavnica As Integer, kasa As Integer, pfr As String, datumod As String, datumdo As String, Optional api As Boolean = False) As Task(Of List(Of FiskalniRacun))
        Dim lp As List(Of FiskalniRacun) = New List(Of FiskalniRacun)()

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajfrperiod/" & prodavnica & "/" & kasa & "/" & pfr & "/" & datumod & "/" & datumdo)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        Else
            Try
                Veza.Open()
                Dim reader, reader2 As SqlDataReader
                Dim command As New SqlCommand
                Dim cmds As New SqlCommand

                command = New SqlCommand("SELECT * From FiskalniRacun WHERE Prodavnica = " & prodavnica & " 
                        AND Kasa = " & kasa & " AND Datum BETWEEN '" & datumod & "' AND '" & datumdo & "' AND PFR = '" & pfr & "' ORDER BY Datum", Veza)
                reader = command.ExecuteReader()
                Dim UkupanIznos As Double = 0
                While reader.Read()
                    Dim fr As FiskalniRacun = New FiskalniRacun With {
                                .Prodavnica = Convert.ToInt32(reader("Prodavnica")),
                                .Kasa = Convert.ToInt32(reader("Kasa")),
                                .PFR = reader("PFR").ToString(),
                                .Broj = Convert.ToInt32(reader("Broj")),
                                .Datum = reader("Datum").ToString(),
                                .VrstaRacuna = Convert.ToInt32(reader("VrstaRacuna")),
                                .Transakcija = Convert.ToInt32(reader("Transakcija")),
                                .VremeFiskalizacije = reader("VremeFiskalizacije").ToString(),
                                .Fiskalizovano = Convert.ToBoolean(reader("Fiskalizovano"))
                            }
                    cmds = New SqlCommand("SELECT * FROM FiskalniRacunStavke WHERE Prodavnica = " & fr.Prodavnica & " AND Kasa = " & fr.Kasa & " AND PFR = '" & fr.PFR & "' 
                                    AND Broj = " & fr.Broj & " AND Brisanje = 0", Veza)

                    reader2 = cmds.ExecuteReader()
                    UkupanIznos = 0
                    While reader2.Read()
                        Dim stavka As FiskalniRacunStavka = New FiskalniRacunStavka With {
                                    .Prodavnica = Convert.ToInt32(reader2("Prodavnica")),
                                    .Kasa = Convert.ToInt32(reader2("Kasa")),
                                    .PFR = reader2("PFR").ToString(),
                                    .Broj = Convert.ToInt32(reader2("Broj")),
                                    .SifraArtikla = Convert.ToInt32(reader2("SifraArtikla")),
                                    .NazivArtikla = reader2("NazivArtikla").ToString(),
                                    .JedinicaMere = reader2("JedinicaMere").ToString(),
                                    .PDVTarifa = Convert.ToInt32(reader2("PDVTarifa")),
                                    .Kolicina = Convert.ToSingle(reader2("Kolicina")),
                                    .Rabat = Convert.ToSingle(reader2("Rabat")),
                                    .Cena = Convert.ToSingle(reader2("Cena")),
                                    .Iznos = Convert.ToSingle(reader2("Iznos")),
                                    .VremeUnosa = reader2("VremeUnosa").ToString(),
                                    .Brisanje = Convert.ToBoolean(reader2("Brisanje"))}


                        UkupanIznos += Convert.ToSingle(reader2("Iznos"))
                        fr.Stavke.Add(stavka)
                    End While
                    reader2.Close()
                    fr.Iznos = UkupanIznos
                    lp.Add(fr)
                End While

            Catch ex As SqlException
                Console.WriteLine($"Error fetching articles: {ex.Message}")
            Finally
                Veza.Close()
            End Try
        End If

        Return lp
    End Function
    Public Async Function DajFRacunZaBroj(prodavnica As Integer, kasa As Integer, pfr As String, broj As Integer, Optional api As Boolean = False) As Task(Of FiskalniRacun)
        Dim lp As FiskalniRacun = New FiskalniRacun

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajfrzabroj/" & prodavnica & "/" & kasa & "/" & pfr & "/" & broj)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        Else
            Try
                Veza.Open()
                Using command As SqlCommand = New SqlCommand("SELECT * From FiskalniRacun WHERE Prodavnica = " & prodavnica & " 
                        AND Kasa = " & kasa & " AND Broj = " & broj & " AND PFR = '" & pfr & "'", Veza)
                    Using reader As SqlDataReader = command.ExecuteReader()
                        Dim UkupanIznos As Double = 0
                        While reader.Read()
                            Dim fr As FiskalniRacun = New FiskalniRacun With {
                                .Prodavnica = Convert.ToInt32(reader("Prodavnica")),
                                .Kasa = Convert.ToInt32(reader("Kasa")),
                                .PFR = reader("PFR").ToString(),
                                .Broj = Convert.ToInt32(reader("Broj")),
                                .Datum = reader("Datum").ToString(),
                                .VrstaRacuna = Convert.ToInt32(reader("VrstaRacuna")),
                                .Transakcija = Convert.ToInt32(reader("Transakcija")),
                                .VremeFiskalizacije = reader("VremeFiskalizacije").ToString(),
                                .Fiskalizovano = Convert.ToBoolean(reader("Fiskalizovano"))
                            }
                            Dim cmds As SqlCommand = New SqlCommand("SELECT * FROM FiskalniRacunStavke WHERE Prodavnica = " & fr.Prodavnica & " AND Kasa = " & fr.Kasa & " AND PFR = '" & fr.PFR & "' 
                                AND Broj = " & fr.Broj & " AND Brisanje = 0", Veza)
                            Dim reader2 As SqlDataReader = cmds.ExecuteReader()
                            UkupanIznos = 0
                            While reader2.Read()
                                Dim stavka As FiskalniRacunStavka = New FiskalniRacunStavka With {
                                    .Prodavnica = Convert.ToInt32(reader2("Prodavnica")),
                                    .Kasa = Convert.ToInt32(reader2("Kasa")),
                                    .PFR = reader2("PFR").ToString(),
                                    .Broj = Convert.ToInt32(reader2("Broj")),
                                    .Rbr = Convert.ToInt32(reader2("Rbr")),
                                    .SifraArtikla = Convert.ToInt32(reader2("SifraArtikla")),
                                    .NazivArtikla = reader2("NazivArtikla").ToString(),
                                    .JedinicaMere = reader2("JedinicaMere").ToString(),
                                    .PDVTarifa = Convert.ToInt32(reader2("PDVTarifa")),
                                    .Kolicina = Convert.ToSingle(reader2("Kolicina")),
                                    .Rabat = Convert.ToSingle(reader2("Rabat")),
                                    .Cena = Convert.ToSingle(reader2("Cena")),
                                    .Iznos = Convert.ToSingle(reader2("Iznos")),
                                    .VremeUnosa = reader2("VremeUnosa").ToString(),
                                    .Brisanje = Convert.ToBoolean(reader2("Brisanje"))
                                }
                                UkupanIznos += Convert.ToSingle(reader2("Iznos"))
                                fr.Stavke.Add(stavka)
                            End While
                            fr.Iznos = UkupanIznos
                            lp = fr
                        End While
                    End Using
                End Using

            Catch ex As Exception
                Console.WriteLine($"Error fetching articles: {ex.Message}")
            Finally
                Veza.Close()
            End Try
        End If

        Return lp
    End Function
    Public Async Function DajFRacunNoviBroj(prodavnica As Integer, kasa As Integer, pfr As String, Optional api As Boolean = False) As Task(Of Response)
        Dim lp As Response = New Response

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajfrnovibroj/" & prodavnica & "/" & kasa & "/" & pfr)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        Else
            Try
                Dim reader As SqlDataReader
                Veza.Open()
                Dim cmd As SqlCommand = New SqlCommand("SELECT MAX(Broj) AS Poslednji FROM FiskalniRacun WHERE Prodavnica = " & prodavnica & " AND Kasa = " & kasa & " AND PFR = '" & pfr & "'", Veza)
                reader = cmd.ExecuteReader()
                Dim NoviBroj = 1
                While reader.Read()
                    Dim test As Integer
                    If Integer.TryParse(reader(CStr("Poslednji")).ToString(), test) Then NoviBroj = Convert.ToInt32(reader(CStr("Poslednji")).ToString()) + 1
                End While
                lp.Message = NoviBroj.ToString()
            Catch e As SqlException
                lp.Status = "Error"
                lp.Message = e.Message
            Finally
                Veza.Close()
            End Try
        End If

        Return lp
    End Function
    Public Async Function DajFRStavkeZaBroj(prodavnica As Integer, kasa As Integer, pfr As String, broj As Integer, Optional api As Boolean = False) As Task(Of List(Of FiskalniRacunStavka))
        Dim lp As List(Of FiskalniRacunStavka) = New List(Of FiskalniRacunStavka)()

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajfrstavkezabroj/" & prodavnica & "/" & kasa & "/" & pfr & "/" & broj)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        Else
            Try
                Veza.Open()
                Using command As SqlCommand = New SqlCommand("SELECT * FROM FiskalniRacunStavke WHERE Prodavnica = " & prodavnica & " AND Kasa = " & kasa & " AND PFR = '" & pfr & "' AND Broj = " & broj & " AND Brisanje = 0", Veza)
                    Using reader2 As SqlDataReader = command.ExecuteReader()
                        Dim UkupanIznos As Double = 0

                        While reader2.Read()
                            Dim stavka As FiskalniRacunStavka = New FiskalniRacunStavka With {
                                .Prodavnica = Convert.ToInt32(reader2("Prodavnica")),
                                .Kasa = Convert.ToInt32(reader2("Kasa")),
                                .PFR = reader2("PFR").ToString(),
                                .Broj = Convert.ToInt32(reader2("Broj")),
                                .Rbr = Convert.ToInt32(reader2("Rbr")),
                                .SifraArtikla = Convert.ToInt32(reader2("SifraArtikla")),
                                .NazivArtikla = reader2("NazivArtikla").ToString(),
                                .JedinicaMere = reader2("JedinicaMere").ToString(),
                                .PDVTarifa = Convert.ToInt32(reader2("PDVTarifa")),
                                .Cena = Convert.ToSingle(reader2("Cena")),
                                .Kolicina = Convert.ToSingle(reader2("Kolicina")),
                                .Rabat = Convert.ToSingle(reader2("Rabat")),
                                .ProdajnaCena = Convert.ToSingle(reader2("ProdajnaCena")),
                                .Iznos = Convert.ToSingle(reader2("Iznos")),
                                .VremeUnosa = reader2("VremeUnosa").ToString(),
                                .Brisanje = Convert.ToBoolean(reader2("Brisanje"))
                            }
                            UkupanIznos += Convert.ToSingle(reader2("Iznos"))
                            lp.Add(stavka)
                        End While
                    End Using
                End Using

            Catch ex As Exception
                Console.WriteLine($"Error fetching articles: {ex.Message}")
            Finally
                Veza.Close()
            End Try
        End If

        Return lp
    End Function

    Public Async Function SkidanjeSaStanja(prodavnica As Integer, sifra As Integer, kolicina As Double, Optional api As Boolean = False) As Task(Of Response)
        Dim lp As Response = New Response

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/skidanjesastanja/" & prodavnica & "/" & sifra & "/" & kolicina)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        Else
            Try
                Veza.Open()
                Dim cmd As SqlCommand = New SqlCommand("UPDATE Lager SET Zaliha = Zaliha - @Kolicina WHERE Prodavnica = @Prodavnica AND SifraArtikla = @Sifra", Veza)
                cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                cmd.Parameters.Add("@Sifra", SqlDbType.Int).Value = sifra
                cmd.Parameters.Add("@Kolicina", SqlDbType.Float).Value = kolicina
                cmd.ExecuteNonQuery()
            Catch e As SqlException
                lp.Status = "Error"
                lp.Message = e.Message
            Finally
                Veza.Close()
            End Try
        End If

        Return lp
    End Function

    Public Async Function DajDnevniPromet(prodavnica As Integer, datum As String) As Task(Of List(Of Promet))
        Dim lp As List(Of Promet) = New List(Of Promet)

        Dim httpClient = New HttpClient()
        Dim response As HttpResponseMessage

        httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
        Try
            response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dnevnipromet/" & prodavnica & "/" & datum)
            Dim content As String = Await response.Content.ReadAsStringAsync()
            JsonConvert.PopulateObject(content, lp)
        Catch ex As Exception
            Console.WriteLine(ex.Message)
        End Try


        Return lp
    End Function

    Public Async Function DajPeriodicniPromet(prodavnica As Integer, datumOd As String, datumDo As String) As Task(Of List(Of PrometPeriod))
        Dim lp As List(Of PrometPeriod) = New List(Of PrometPeriod)

        Dim httpClient = New HttpClient()
        Dim response As HttpResponseMessage

        httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
        Try
            response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajprometperiod/" & prodavnica & "/" & datumOd & "/" & datumDo)
            Dim content As String = Await response.Content.ReadAsStringAsync()
            JsonConvert.PopulateObject(content, lp)
        Catch ex As Exception
            Console.WriteLine(ex.Message)
        End Try


        Return lp
    End Function
    Public Async Function DajProdajuDBF(prodavnica As Integer, datumOd As String, datumDo As String) As Task(Of List(Of PrometDBF))
        Dim lp As List(Of PrometDBF) = New List(Of PrometDBF)

        Dim httpClient = New HttpClient()
        Dim response As HttpResponseMessage

        httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
        Try
            response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajprometzadbf/" & prodavnica & "/" & datumOd & "/" & datumDo)
            Dim content As String = Await response.Content.ReadAsStringAsync()
            JsonConvert.PopulateObject(content, lp)
        Catch ex As Exception
            Console.WriteLine(ex.Message)
        End Try


        Return lp
    End Function
    Public Async Function SaljiPrometMail(prodavnica As Integer, datum As String, email As String) As Task(Of Response)
        Dim lp As Response = New Response

        Dim httpClient = New HttpClient()
        Dim response As HttpResponseMessage

        httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
        Try
            response = Await httpClient.GetAsync(KonekcijaAPI & "/api/saljimailpromet/" & prodavnica & "/" & datum & "/" & email)
            Dim content As String = Await response.Content.ReadAsStringAsync()
            JsonConvert.PopulateObject(content, lp)
        Catch ex As Exception
            Console.WriteLine(ex.Message)
        End Try


        Return lp
    End Function

    Public Async Function SaljiPrometZaKnjigovodjuMail(prodavnica As Integer, datum As String, email As String) As Task(Of Response)
        Dim lp As Response = New Response

        Dim httpClient = New HttpClient()
        Dim response As HttpResponseMessage

        httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
        Try
            response = Await httpClient.GetAsync(KonekcijaAPI & "/api/saljiprometknjigovodstvo/" & prodavnica & "/" & datum & "/" & email)
            Dim content As String = Await response.Content.ReadAsStringAsync()
            JsonConvert.PopulateObject(content, lp)
        Catch ex As Exception
            Console.WriteLine(ex.Message)
        End Try


        Return lp
    End Function

    Public Async Function SaljiTerminIMail(termin As String, email As String, emailzaknjigovodju As String) As Task(Of Response)
        Dim lp As Response = New Response

        Dim httpClient = New HttpClient()
        Dim response As HttpResponseMessage
        If termin = "" Then termin = "--"

        httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
        Try
            response = Await httpClient.GetAsync(KonekcijaAPI & "/api/setterminzaslanje/" & termin & "/" & email & "/" & emailzaknjigovodju)
            Dim content As String = Await response.Content.ReadAsStringAsync()
            JsonConvert.PopulateObject(content, lp)
        Catch ex As Exception
            Console.WriteLine(ex.Message)
        End Try


        Return lp
    End Function

    Public Async Function DajPrometZaPeriod(prodavnica As Integer, datumod As String, datumdo As String) As Task(Of List(Of Promet))
        Dim lp As List(Of Promet) = New List(Of Promet)

        Dim httpClient = New HttpClient()
        Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajprometperiod/" & prodavnica & "/" & datumod & "/" & datumdo)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try


        Return lp
    End Function


#End Region



#Region "Snimi_Brisi FR"
    Public Async Function SnimiFRZaglavlje(zaglavlje As FiskalniRacun, Optional api As Boolean = False) As Task(Of Response)
        Dim url As String = KonekcijaAPI & "/api/snimifrzaglavlje"
        Dim resp As New Response
        resp.Status = "OK"
        resp.Message = "FR je snimljen!"

        If api Then
            Using client As New HttpClient()
                Dim jsonPayload As String = JsonConvert.SerializeObject(zaglavlje)
                Dim content As New StringContent(jsonPayload, Encoding.UTF8, "application/json")
                Dim response As HttpResponseMessage = Await client.PostAsync(url, content)

                If response.IsSuccessStatusCode Then
                    Dim responseBody As String = Await response.Content.ReadAsStringAsync()
                    JsonConvert.PopulateObject(responseBody, resp)
                Else
                    resp.Message = response.ReasonPhrase
                End If
            End Using
        Else
            Try
                Dim reader As SqlDataReader

                Veza.Open()

                Dim cmd As SqlCommand = New SqlCommand("SELECT * FROM FiskalniRacun WHERE Prodavnica = " & zaglavlje.Prodavnica & " AND Kasa = " & zaglavlje.Kasa & " 
                                                        And PFR = '" & zaglavlje.PFR & "' AND Broj = " & zaglavlje.Broj, Veza)
                reader = cmd.ExecuteReader()

                If reader.HasRows = False Then
                    reader.Close()
                    cmd = New SqlCommand("SELECT * FROM FiskalniRacunStavke WHERE Prodavnica = " & zaglavlje.Prodavnica & " AND Kasa = " & zaglavlje.Kasa & " 
                                            AND PFR = '" & zaglavlje.PFR & "' AND Broj = " & zaglavlje.Broj, Veza)
                    reader = cmd.ExecuteReader()

                    If reader.HasRows Then
                        reader.Close()

                        cmd = New SqlCommand("INSERT INTO FiskalniRacun VALUES(@Prodavnica,@Kasa,@PFR,@Broj,@Datum,@VrstaRacuna,@Transakcija,@VremeFiskalizacije,@Fiskalizovano)", Veza)
                        cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = zaglavlje.Prodavnica
                        cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = zaglavlje.Kasa
                        cmd.Parameters.Add("@PFR", SqlDbType.NVarChar).Value = zaglavlje.PFR
                        cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = zaglavlje.Broj
                        cmd.Parameters.Add("@Datum", SqlDbType.[Date]).Value = zaglavlje.Datum
                        cmd.Parameters.Add("@VrstaRacuna", SqlDbType.Int).Value = zaglavlje.VrstaRacuna
                        cmd.Parameters.Add("@Transakcija", SqlDbType.Int).Value = zaglavlje.Transakcija
                        cmd.Parameters.Add("@VremeFiskalizacije", SqlDbType.DateTime).Value = zaglavlje.VremeFiskalizacije
                        cmd.Parameters.Add("@Fiskalizovano", SqlDbType.Bit).Value = zaglavlje.Fiskalizovano
                        cmd.ExecuteNonQuery()
                    End If
                Else
                    resp.Message = "Fiskalni racun sa tim brojem vec postoji"
                End If

            Catch e As SqlException
                resp.Status = "Error"
                resp.Message = e.Message
            Finally
                Veza.Close()
            End Try
        End If

        Return resp
    End Function
    Public Async Function SnimiFRStavku(stavka As FiskalniRacunStavka, Optional api As Boolean = False) As Task(Of Response)
        Dim url As String = KonekcijaAPI & "/api/snimifrstavku"
        Dim resp As New Response
        resp.Status = "OK"
        resp.Message = "Artikal je snimljen!"

        If api Then
            Using client As New HttpClient()
                Dim jsonPayload As String = JsonConvert.SerializeObject(stavka)
                Dim content As New StringContent(jsonPayload, Encoding.UTF8, "application/json")
                Dim response As HttpResponseMessage = Await client.PostAsync(url, content)

                If response.IsSuccessStatusCode Then
                    Dim responseBody As String = Await response.Content.ReadAsStringAsync()
                    JsonConvert.PopulateObject(responseBody, resp)
                Else
                    resp.Message = response.ReasonPhrase
                End If
            End Using
        Else
            Try
                Dim reader As SqlDataReader
                Veza.Open()


                Dim NoviRBR = 1
                Dim cmd As SqlCommand = New SqlCommand("SELECT MAX(RBR) AS Poslednji FROM FiskalniRacunStavke WHERE Prodavnica = " & stavka.Prodavnica & " AND Kasa = " & stavka.Kasa & " AND PFR = '" & stavka.PFR & "' 
                                        AND Broj = " & stavka.Broj, Veza)
                reader = cmd.ExecuteReader()
                While reader.Read()
                    Dim test As Integer
                    If Integer.TryParse(reader(CStr("Poslednji")).ToString(), test) Then NoviRBR = Convert.ToInt32(reader(CStr("Poslednji")).ToString()) + 1
                End While

                reader.Close()

                cmd = New SqlCommand("INSERT INTO FiskalniRacunStavke VALUES(@Prodavnica,@Kasa,@PFR,@Broj,@Rbr,@SifraArtikla,
                                        @NazivArtikla,@JedinicaMere,@PDVTarifa,@Cena,@Kolicina,@Rabat,@ProdajnaCena,@Iznos,@VremeUnosa,@Brisanje)", Veza)
                cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = stavka.Prodavnica
                cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = stavka.Kasa
                cmd.Parameters.Add("@PFR", SqlDbType.NVarChar).Value = stavka.PFR
                cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = stavka.Broj
                cmd.Parameters.Add("@Rbr", SqlDbType.Int).Value = NoviRBR
                cmd.Parameters.Add("@SifraArtikla", SqlDbType.Int).Value = stavka.SifraArtikla
                cmd.Parameters.Add("@NazivArtikla", SqlDbType.NVarChar).Value = stavka.NazivArtikla
                cmd.Parameters.Add("@JedinicaMere", SqlDbType.NVarChar).Value = stavka.JedinicaMere
                cmd.Parameters.Add("@PDVTarifa", SqlDbType.Int).Value = stavka.PDVTarifa
                cmd.Parameters.Add("@Cena", SqlDbType.[Decimal]).Value = stavka.Cena
                cmd.Parameters.Add("@Kolicina", SqlDbType.[Decimal]).Value = stavka.Kolicina
                cmd.Parameters.Add("@Rabat", SqlDbType.[Decimal]).Value = stavka.Rabat
                cmd.Parameters.Add("@ProdajnaCena", SqlDbType.[Decimal]).Value = stavka.ProdajnaCena
                cmd.Parameters.Add("@Iznos", SqlDbType.[Decimal]).Value = stavka.Iznos
                cmd.Parameters.Add("@VremeUnosa", SqlDbType.DateTime).Value = stavka.VremeUnosa
                cmd.Parameters.Add("@Brisanje", SqlDbType.Bit).Value = stavka.Brisanje
                cmd.ExecuteNonQuery()
                'End If

            Catch e As SqlException
                resp.Status = "Error"
                resp.Message = e.Message
            Finally
                Veza.Close()
            End Try
        End If

        Return resp
    End Function
    Public Async Function UpdateFRStavke(stavka As FiskalniRacunStavka, Optional api As Boolean = False) As Task(Of Response)
        Dim url As String = KonekcijaAPI & "/api/updatefrstavke"
        Dim resp As New Response
        resp.Status = "OK"
        resp.Message = "Artikal je ažuriran!"

        If api Then
            Using client As New HttpClient()
                Dim jsonPayload As String = JsonConvert.SerializeObject(stavka)
                Dim content As New StringContent(jsonPayload, Encoding.UTF8, "application/json")
                Dim response As HttpResponseMessage = Await client.PostAsync(url, content)

                If response.IsSuccessStatusCode Then
                    Dim responseBody As String = Await response.Content.ReadAsStringAsync()
                    JsonConvert.PopulateObject(responseBody, resp)
                Else
                    resp.Message = response.ReasonPhrase
                End If
            End Using
        Else
            Try
                Veza.Open()

                Dim cmd As SqlCommand = New SqlCommand("UPDATE FiskalniRacunStavke SET Kolicina = @Kolicina, Rabat=@Rabat, ProdajnaCena = @ProdajnaCena, Iznos = @Iznos  
                                                        WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND PFR = @PFR 
                                                        AND Broj = @Broj AND SifraArtikla = @SifraArtikla AND RBR = @RBR", Veza)

                cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = stavka.Prodavnica
                cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = stavka.Kasa
                cmd.Parameters.Add("@PFR", SqlDbType.NVarChar).Value = stavka.PFR
                cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = stavka.Broj
                cmd.Parameters.Add("@RBR", SqlDbType.Int).Value = stavka.Rbr
                cmd.Parameters.Add("@SifraArtikla", SqlDbType.Int).Value = stavka.SifraArtikla
                cmd.Parameters.Add("@Kolicina", SqlDbType.[Decimal]).Value = stavka.Kolicina
                cmd.Parameters.Add("@Rabat", SqlDbType.[Decimal]).Value = stavka.Rabat
                cmd.Parameters.Add("@ProdajnaCena", SqlDbType.[Decimal]).Value = stavka.ProdajnaCena
                cmd.Parameters.Add("@Iznos", SqlDbType.[Decimal]).Value = stavka.Iznos
                cmd.ExecuteNonQuery()
            Catch e As SqlException
                resp.Status = "Error"
                resp.Message = e.Message
            Finally
                Veza.Close()
            End Try
        End If

        Return resp
    End Function
    Public Async Function SnimiVrstuPlacanja(prodavnica As Integer, kasa As Integer, pfr As String, broj As Integer, vrstaplacanja As Integer, iznos As Double, Optional api As Boolean = False) As Task(Of Response)
        Dim lp As Response = New Response
        lp.Status = "OK"
        lp.Message = "Vrsta placanja je snimljena!"

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/snimivrstuplacanja/" & prodavnica & "/" & kasa & "/" & pfr & "/" & broj & "/" & vrstaplacanja & "/" & iznos)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        Else
            Try
                Dim reader As SqlDataReader

                Veza.Open()

                Dim cmd As SqlCommand = New SqlCommand("SELECT * FROM FiskalniRacunVrstePlacanja WHERE Prodavnica = " & prodavnica & " AND Kasa = " & kasa & " AND PFR = '" & pfr & "' 
                                                        AND Broj = " & broj & " AND VrstaPlacanja = " & vrstaplacanja, Veza)
                reader = cmd.ExecuteReader()

                If reader.HasRows Then
                    cmd = New SqlCommand("DELETE FROM FiskalniRacunVrstePlacanja WHERE Prodavnica = " & prodavnica & " 
                                        AND Kasa = " & kasa & " AND PFR = '" & pfr & "' AND Broj = " & broj & " AND VrstaPlacanja = " & vrstaplacanja, Veza)
                    cmd.ExecuteNonQuery()
                End If

                cmd = New SqlCommand("INSERT INTO FiskalniRacunVrstePlacanja VALUES(@Prodavnica,@Kasa,@PFR,@Broj,@VrstaPlacanja,@Iznos,@Datum)", Veza)
                cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
                cmd.Parameters.Add("@PFR", SqlDbType.NVarChar).Value = pfr
                cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = broj
                cmd.Parameters.Add("@VrstaPlacanja", SqlDbType.Int).Value = vrstaplacanja
                cmd.Parameters.Add("@Iznos", SqlDbType.[Decimal]).Value = iznos
                cmd.Parameters.Add("@Datum", SqlDbType.DateTime).Value = Date.Now
                cmd.ExecuteNonQuery()
            Catch e As SqlException
                lp.Status = "Error"
                lp.Message = e.Message
            Finally
                Veza.Close()
            End Try
        End If

        Return lp
    End Function

    Public Async Function UpdateBrisanjeFRStavke(prodavnica As Integer, kasa As Integer, pfr As String, broj As Integer, rbr As Integer, Optional api As Boolean = False) As Task(Of Response)
        Dim lp As Response = New Response
        lp.Status = "OK"
        lp.Message = "Stavka je obrisana!"

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/updatebrisanjefrstavke/" & prodavnica & "/" & kasa & "/" & pfr & "/" & broj & "/" & rbr)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        Else
            Try
                Veza.Open()
                Dim cmd As SqlCommand = New SqlCommand("UPDATE FiskalniRacunStavke SET Brisanje = 1 WHERE Prodavnica = @Prodavnica 
                                    AND Kasa = @Kasa AND PFR = @PFR AND Broj = @Broj AND Rbr = @RBR", Veza)
                cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
                cmd.Parameters.Add("@PFR", SqlDbType.NVarChar).Value = pfr
                cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = broj
                cmd.Parameters.Add("@RBR", SqlDbType.Int).Value = rbr
                cmd.ExecuteNonQuery()
            Catch e As SqlException
                lp.Status = "Error"
                lp.Message = e.Message
            Finally
                Veza.Close()
            End Try
        End If

        Return lp
    End Function
    Public Async Function UpdateBrisanjeSveFRStavke(prodavnica As Integer, kasa As Integer, pfr As String, broj As Integer, Optional api As Boolean = False) As Task(Of Response)
        Dim lp As Response = New Response
        lp.Status = "OK"
        lp.Message = "Sve stavke su obrisane!"

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/updatebrisanjesvefrstavke/" & prodavnica & "/" & kasa & "/" & pfr & "/" & broj)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        Else
            Try
                Veza.Open()
                Dim cmd As SqlCommand = New SqlCommand("UPDATE FiskalniRacunStavke SET Brisanje = 1 WHERE Prodavnica = @Prodavnica 
                                    AND Kasa = @Kasa AND PFR = @PFR AND Broj = @Broj", Veza)
                cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
                cmd.Parameters.Add("@PFR", SqlDbType.NVarChar).Value = pfr
                cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = broj
                cmd.ExecuteNonQuery()
            Catch e As SqlException
                lp.Status = "Error"
                lp.Message = e.Message
            Finally
                Veza.Close()
            End Try
        End If

        Return lp
    End Function


    Public Async Function BrisiSveFRStavke(prodavnica As Integer, kasa As Integer, pfr As String, broj As Integer, Optional api As Boolean = False) As Task(Of Response)
        Dim lp As Response = New Response
        lp.Status = "OK"
        lp.Message = "Sve stavke su obrisane!"

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/brisisvefrstavke/" & prodavnica & "/" & kasa & "/" & pfr & "/" & broj)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        Else
            Try
                Veza.Open()
                Dim cmd As SqlCommand = New SqlCommand("DELETE FROM FiskalniRacunStavke WHERE Prodavnica = @Prodavnica 
                                    AND Kasa = @Kasa AND PFR = @PFR AND Broj = @Broj", Veza)
                cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
                cmd.Parameters.Add("@PFR", SqlDbType.NVarChar).Value = pfr
                cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = broj
                cmd.ExecuteNonQuery()
            Catch e As SqlException
                lp.Status = "Error"
                lp.Message = e.Message
            Finally
                Veza.Close()
            End Try
        End If

        Return lp
    End Function
    Public Async Function BrisiFRStavku(prodavnica As Integer, kasa As Integer, pfr As String, broj As Integer, rbr As Integer, Optional api As Boolean = False) As Task(Of Response)
        Dim lp As Response = New Response
        lp.Status = "OK"
        lp.Message = "Stavka je obrisana!"

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/brisifrstavku/" & prodavnica & "/" & kasa & "/" & pfr & "/" & broj & "/" & rbr)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        Else
            Try
                Veza.Open()
                Dim cmd As SqlCommand = New SqlCommand("DELETE FROM FiskalniRacunStavke WHERE Prodavnica = @Prodavnica 
                                    AND Kasa = @Kasa AND PFR = @PFR AND Broj = @Broj AND Rbr = @RBR", Veza)
                cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
                cmd.Parameters.Add("@PFR", SqlDbType.NVarChar).Value = pfr
                cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = broj
                cmd.Parameters.Add("@RBR", SqlDbType.Int).Value = rbr
                cmd.ExecuteNonQuery()
            Catch e As SqlException
                lp.Status = "Error"
                lp.Message = e.Message
            Finally
                Veza.Close()
            End Try
        End If

        Return lp
    End Function

    Public Async Function FiskalizacijaRacuna(prodavnica As Integer, kasa As Integer, pfr As String, broj As Integer, Optional api As Boolean = False) As Task(Of Response)
        Dim lp As Response = New Response
        lp.Status = "OK"
        lp.Message = "Fiskalizacija racuna je uspesna!"

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/fiskalizacijaracuna/" & prodavnica & "/" & kasa & "/" & pfr & "/" & broj)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        Else
            Try
                Veza.Open()
                Dim cmd As SqlCommand = New SqlCommand("UPDATE FiskalniRacun SET Fiskalizovano = 1, VremeFiskalizacije = '" & Date.Now.ToString("yyyy-MM-dd HH:mm:ss") & "' 
                                    WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND PFR = @PFR AND Broj = @Broj", Veza)
                cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
                cmd.Parameters.Add("@PFR", SqlDbType.NVarChar).Value = pfr
                cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = broj
                cmd.ExecuteNonQuery()
            Catch e As SqlException
                lp.Status = "Error"
                lp.Message = e.Message
            Finally
                Veza.Close()
            End Try
        End If

        Return lp
    End Function


#End Region



#Region "Ostalo"
    Public Async Function LoginKasa(prodavnica As Integer, kasa As Integer, lozinka As String, Optional api As Boolean = False) As Task(Of LogInResponse)
        Dim lp As LogInResponse = New LogInResponse()

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/loginkasa/" & prodavnica & "/" & kasa & "/" & lozinka)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                lp.Status = "Greska"
                lp.Message = ex.Message
            End Try
        Else
            Try
                Veza.Open()
                Using command As SqlCommand = New SqlCommand("SELECT * FROM SifarnikOperatera WHERE Prodavnica =@sifraprodavnice 
                                                    AND Kasa =@sifrakase AND Lozinka =@lozinka", Veza)
                    command.Parameters.AddWithValue("@sifraprodavnice", prodavnica)
                    command.Parameters.AddWithValue("@sifrakase", kasa)
                    command.Parameters.AddWithValue("@lozinka", lozinka)

                    Using reader As SqlDataReader = command.ExecuteReader()
                        If reader.Read() Then
                            lp.Status = "OK"
                            lp.Message = "Login successful"
                            lp.NivoPristupa = Convert.ToInt32(reader("NivoPristupa"))
                            reader.Close()

                            Dim cmd As SqlCommand = New SqlCommand("SELECT * FROM SifarnikKasa WHERE Prodavnica =@sifraprodavnice 
                                                        AND Kasa =@sifrakase", Veza)
                            cmd.Parameters.AddWithValue("@sifraprodavnice", prodavnica)
                            cmd.Parameters.AddWithValue("@sifrakase", kasa)
                            Dim reader2 As SqlDataReader = cmd.ExecuteReader()

                            If reader2.Read() Then
                                lp.PFRBroj = If(reader2("PFRBroj").ToString(), String.Empty)
                            Else
                                lp.PFRBroj = String.Empty ' Default value if not found
                            End If
                        Else
                            lp.Status = "Error"
                            lp.Message = "Invalid credentials"
                        End If
                    End Using
                End Using

            Catch ex As Exception
                lp.Status = "Error"
                lp.Message = ex.Message
            Finally
                Veza.Close()
            End Try
        End If

        Return lp
    End Function
    Public Async Function DajRecnik(Optional api As Boolean = True) As Task(Of List(Of Translated))
        Dim lp As New List(Of Translated)

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                httpClient.Timeout = TimeSpan.FromSeconds(5)
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajprevode")
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                MessageBox.Show(ex.Message & " " & Recnik.DajRec("Veza sa serverom nije uspostavljena. Proverite podešavanja.", Kineski), Recnik.DajRec("Greška", Kineski), MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        Else
            Veza.Open()
            Dim cmd As New SqlCommand("SELECT * FROM Prevodi ORDER BY Srpski", Veza)
            Dim dr As SqlDataReader = cmd.ExecuteReader()
            While dr.Read()
                lp.Add(New Translated With {.Srpski = dr("Srpski"), .Kineski = dr("Prevod"), .Engleski = dr("Engleski")})
            End While
            dr.Close()
            Veza.Close()
        End If

        Return lp
    End Function

    Public Async Function DajKasire() As Task(Of List(Of Kasir))
        Dim lp As New List(Of Kasir)
        Dim httpClient = New HttpClient()
        Dim response As HttpResponseMessage
        httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
        Try
            httpClient.Timeout = TimeSpan.FromSeconds(5)
            response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajkasire")
            Dim content As String = Await response.Content.ReadAsStringAsync()
            JsonConvert.PopulateObject(content, lp)
        Catch ex As Exception
            MessageBox.Show(ex.Message, Recnik.DajRec("Greška", Kineski), MessageBoxButton.OK, MessageBoxImage.Error)
        End Try

        Return lp
    End Function
    Public Async Function BrisiPrevod(srpski As String) As Task(Of Response)
        Dim lp As New Response

        Dim httpClient = New HttpClient()
        Dim response As HttpResponseMessage

        httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
        Try
            httpClient.Timeout = TimeSpan.FromSeconds(5)
            response = Await httpClient.GetAsync(KonekcijaAPI & "/api/brisiprevod/" & srpski)
            Dim content As String = Await response.Content.ReadAsStringAsync()
            JsonConvert.PopulateObject(content, lp)
        Catch ex As Exception
            MessageBox.Show(ex.Message & " " & Recnik.DajRec("Veza sa serverom nije uspostavljena. Proverite podešavanja.", Kineski), Recnik.DajRec("Greška", Kineski), MessageBoxButton.OK, MessageBoxImage.Error)
        End Try


        Return lp
    End Function
    Public Async Function SnimiPrevod(srpski As String, kineski As String, Optional api As Boolean = False) As Task(Of Response)
        Dim lp As New Response

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/snimiprevod/" & srpski & "/" & kineski)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        Else
            Try
                Dim reader As SqlDataReader
                Veza.Open()

                Dim cmd As SqlCommand = New SqlCommand("SELECT * FROM Prevodi WHERE Srpski =@Srpski", Veza)
                cmd.Parameters.Add("@Srpski", SqlDbType.NVarChar).Value = srpski
                reader = cmd.ExecuteReader()

                If reader.HasRows Then
                    While reader.Read()
                        cmd = New SqlCommand("UPDATE Prevodi SET Prevod =@Prevod WHERE Srpski =@Srpski", Veza)
                        cmd.Parameters.Add("@Srpski", SqlDbType.NVarChar).Value = srpski
                        cmd.Parameters.Add("@Prevod", SqlDbType.NVarChar).Value = kineski
                        cmd.ExecuteNonQuery()
                    End While
                Else
                    cmd = New SqlCommand("INSERT INTO Prevodi VALUES(@Srpski,@Prevod)", Veza)
                    cmd.Parameters.Add("@Srpski", SqlDbType.NVarChar).Value = srpski
                    cmd.Parameters.Add("@Prevod", SqlDbType.NVarChar).Value = kineski
                    cmd.ExecuteNonQuery()
                End If

            Catch e As SqlException
                lp.Status = "Error"
                lp.Message = e.Message
            Finally
                Veza.Close()
            End Try
        End If

        Return lp
    End Function

    Public Async Function SnimiKasira(nProdavnica As Integer, ime As String, lozinka As String) As Task(Of Response)
        Dim httpClient = New HttpClient()
        Dim response As HttpResponseMessage
        Dim lp As New Response

        httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
        httpClient.Timeout = TimeSpan.FromSeconds(15)
        Try
            ' ime i lozinka kodirani za URL (razmak, ?, #, / i sl. inace kvare adresu)
            response = Await httpClient.GetAsync(KonekcijaAPI & "/api/snimikasira/" & nProdavnica & "/" &
                                                 Uri.EscapeDataString(ime.Trim()) & "/" & Uri.EscapeDataString(lozinka.Trim()))
            Dim content As String = Await response.Content.ReadAsStringAsync()
            JsonConvert.PopulateObject(content, lp)
            If String.IsNullOrEmpty(lp.Status) Then
                lp.Status = "Error"
                lp.Message = Recnik.DajRec("Server nije potvrdio snimanje kasira.", Kineski) & " (" & CInt(response.StatusCode) & ")"
            End If
        Catch ex As Exception
            lp.Status = "Error"
            lp.Message = ex.Message & " " & Recnik.DajRec("Veza sa serverom nije uspostavljena. Proverite podešavanja.", Kineski)
        End Try

        Return lp
    End Function
    ' Izmena lozinke postojeceg kasira (ime ostaje isto); kase preuzimaju novu lozinku odmah
    Public Async Function IzmeniLozinkuKasira(nProdavnica As Integer, sifra As Integer, lozinka As String) As Task(Of Response)
        Dim lp As New Response
        Using httpClient As New HttpClient With {.Timeout = TimeSpan.FromSeconds(15)}
            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                Dim response As HttpResponseMessage = Await httpClient.GetAsync(KonekcijaAPI & "/api/izmenilozinkukasira/" & nProdavnica & "/" & sifra & "/" &
                                                                                Uri.EscapeDataString(lozinka.Trim()))
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
                If String.IsNullOrEmpty(lp.Status) Then
                    lp.Status = "Error"
                    lp.Message = Recnik.DajRec("Server nije potvrdio snimanje kasira.", Kineski) & " (" & CInt(response.StatusCode) & ")"
                End If
            Catch ex As Exception
                lp.Status = "Error"
                lp.Message = ex.Message & " " & Recnik.DajRec("Veza sa serverom nije uspostavljena. Proverite podešavanja.", Kineski)
            End Try
        End Using
        Return lp
    End Function

    Public Async Function DajOsnovnePodatke(prodavnica As Integer, Optional api As Boolean = False) As Task(Of OsnovniPodaci)
        Dim lp As OsnovniPodaci = New OsnovniPodaci

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajosnovnepodatke/" & prodavnica)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        Else
            Try
                Veza.Open()
                Using command As SqlCommand = New SqlCommand("SELECT * FROM SifarnikOsnovnihPodataka WHERE Prodavnica = " & prodavnica, Veza)
                    Using reader As SqlDataReader = command.ExecuteReader()
                        While reader.Read()
                            lp.NazivProdavnice = reader("NazivProdavnice").ToString()
                            lp.Adresa = reader("Adresa").ToString()
                            lp.PIB = reader("PIB").ToString()
                            lp.Mesto = reader("Mesto").ToString()
                            lp.MaticniBroj = reader("MaticniBroj").ToString()

                        End While
                    End Using
                End Using

            Catch ex As Exception
                Console.WriteLine($"Error fetching : {ex.Message}")
            Finally
                Veza.Close()
            End Try
        End If

        Return lp
    End Function
    Public Async Function SnimiNalepnicu(stiker As Nalepnica, Optional api As Boolean = False) As Task(Of Response)
        Dim url As String = KonekcijaAPI & "/api/sniminalepnicu"
        Dim resp As New Response
        resp.Status = "OK"
        resp.Message = "Nalepnica snimljena."

        If api Then
            Using client As New HttpClient()
                Dim jsonPayload As String = JsonConvert.SerializeObject(stiker)
                Dim content As New StringContent(jsonPayload, Encoding.UTF8, "application/json")
                Dim response As HttpResponseMessage = Await client.PostAsync(url, content)

                If response.IsSuccessStatusCode Then
                    Dim responseBody As String = Await response.Content.ReadAsStringAsync()
                    JsonConvert.PopulateObject(responseBody, resp)
                Else
                    resp.Status = "Error"
                    resp.Message = response.ReasonPhrase
                End If
            End Using
        Else

        End If

        Return resp
    End Function

    Public Async Function DajNalepnice(prodavnica As Integer, korIme As String, Optional api As Boolean = True) As Task(Of List(Of Nalepnica))
        Dim lp As New List(Of Nalepnica)

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajnalepnice/" & prodavnica & "/" & korIme)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                MessageBox.Show(ex.Message, Recnik.DajRec("Greška", Kineski), MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        Else

        End If

        Return lp
    End Function

    Public Async Function DajNalepniceZaBroj(prodavnica As Integer, broj As Integer, korIme As String, Optional api As Boolean = True) As Task(Of List(Of Nalepnica))
        Dim lp As New List(Of Nalepnica)

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajnalepnicezabroj/" & prodavnica & "/" & broj & "/" & korIme)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                MessageBox.Show(ex.Message, Recnik.DajRec("Greška", Kineski), MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        Else

        End If

        Return lp
    End Function

    Public Async Function DajNalepniceZaSifruArtikla(prodavnica As Integer, sifraartikla As Integer, Optional api As Boolean = True) As Task(Of List(Of Nalepnica))
        Dim lp As New List(Of Nalepnica)

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajnalepnicezasifru/" & prodavnica & "/" & sifraartikla)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                If content <> "" Then
                    JsonConvert.PopulateObject(content, lp)
                End If

            Catch ex As Exception
                MessageBox.Show(ex.Message, Recnik.DajRec("Greška", Kineski), MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        Else

        End If

        Return lp
    End Function

    Public Async Function DajNoviBrojNalepnice(prodavnica As Integer, korisnik As String, Optional api As Boolean = True) As Task(Of Response)
        Dim lp As New Response

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajnovibrojnalepnice/" & prodavnica & "/" & korisnik)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                MessageBox.Show(ex.Message, Recnik.DajRec("Greška", Kineski), MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        Else

        End If

        Return lp
    End Function

    Public Async Function DajBrojeveNalepnica(prodavnica As Integer, korisnik As String, Optional api As Boolean = True) As Task(Of List(Of Integer))
        Dim lp As New List(Of Integer)

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajbrojevenalepnica/" & prodavnica & "/" & korisnik)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                MessageBox.Show(ex.Message, Recnik.DajRec("Greška", Kineski), MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        Else

        End If

        Return lp
    End Function

    Public Async Function BrisiArtikalNalepnice(stiker As Nalepnica, Optional api As Boolean = False) As Task(Of Response)
        Dim url As String = KonekcijaAPI & "/api/brisiartikalnalepnice"
        Dim resp As New Response
        resp.Status = "OK"
        resp.Message = "Artikal iz nalepnice uspesno izbrisan"

        If api Then
            Using client As New HttpClient()
                Dim jsonPayload As String = JsonConvert.SerializeObject(stiker)
                Dim content As New StringContent(jsonPayload, Encoding.UTF8, "application/json")
                Dim response As HttpResponseMessage = Await client.PostAsync(url, content)

                If response.IsSuccessStatusCode Then
                    Dim responseBody As String = Await response.Content.ReadAsStringAsync()
                    JsonConvert.PopulateObject(responseBody, resp)
                Else
                    resp.Status = "Error"
                    resp.Message = response.ReasonPhrase
                End If
            End Using
        Else

        End If

        Return resp
    End Function

    Public Async Function UpdateNalepnica(art As Nalepnica, Optional api As Boolean = False) As Task(Of Response)
        Dim url As String = KonekcijaAPI & "/api/updatenalepnica"
        Dim resp As New Response
        resp.Status = "OK"
        resp.Message = "Artikal uspešno snimljen."

        If api Then
            Using client As New HttpClient()
                Dim jsonPayload As String = JsonConvert.SerializeObject(art)
                Dim content As New StringContent(jsonPayload, Encoding.UTF8, "application/json")
                Dim response As HttpResponseMessage = Await client.PostAsync(url, content)

                If response.IsSuccessStatusCode Then
                    Dim responseBody As String = Await response.Content.ReadAsStringAsync()
                    JsonConvert.PopulateObject(responseBody, resp)
                Else
                    resp.Message = response.ReasonPhrase
                End If
            End Using
        End If

        Return resp
    End Function
#End Region

#Region "Popis"
    Public Async Function DajPopise(Optional api As Boolean = True) As Task(Of List(Of Popis))
        Dim lp As New List(Of Popis)

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajpopise")
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                MessageBox.Show(ex.Message, Recnik.DajRec("Greška", Kineski), MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        Else

        End If

        Return lp
    End Function

    Public Async Function DajStavkePopisa(Broj As Integer, Optional api As Boolean = True) As Task(Of List(Of ArtikalPopis))
        Dim lp As New List(Of ArtikalPopis)

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajstavkepopisa/" & Broj)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                MessageBox.Show(ex.Message, Recnik.DajRec("Greška", Kineski), MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        Else

        End If

        Return lp
    End Function

    Public Async Function KnjiziPopis(broj As Integer, Optional api As Boolean = True) As Task(Of Response)
        Dim lp As New Response

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/knjizipopis/" & broj)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                MessageBox.Show(ex.Message, Recnik.DajRec("Greška", Kineski), MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        Else

        End If

        Return lp
    End Function
#End Region

#Region "Web Socket"
    Public Async Function DajNoviTCPID(Optional api As Boolean = True) As Task(Of Response)
        Dim lp As New Response

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajslobodantcpid")
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                MessageBox.Show(ex.Message, Recnik.DajRec("Greška", Kineski), MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        Else

        End If

        Return lp
    End Function
#End Region

#Region "Kartice popust"
    Public Async Function GenerisiSerijuKarticaPopust(koliko As Integer) As Task(Of Response)
        Dim lp As Response = New Response

        Dim httpClient = New HttpClient()
        Dim response As HttpResponseMessage

        httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
        Try
            response = Await httpClient.GetAsync(KonekcijaAPI & "/api/generisiserijukarticapopust/" & koliko)
            Dim content As String = Await response.Content.ReadAsStringAsync()
            JsonConvert.PopulateObject(content, lp)
        Catch ex As Exception
            Console.WriteLine(ex.Message)
        End Try


        Return lp
    End Function

    Public Async Function DajKarticePopust() As Task(Of List(Of KarticaPopust))
        Dim lp As List(Of KarticaPopust) = New List(Of KarticaPopust)

        Dim httpClient = New HttpClient()
        Dim response As HttpResponseMessage

        httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
        Try
            response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajkarticepopust/")
            Dim content As String = Await response.Content.ReadAsStringAsync()
            JsonConvert.PopulateObject(content, lp)
        Catch ex As Exception
            Console.WriteLine(ex.Message)
        End Try


        Return lp
    End Function

    Public Async Function SetujStatusKarticuPopust(kartica As Integer, status As Boolean) As Task(Of Response)
        Dim lp As Response = New Response

        Dim httpClient = New HttpClient()
        Dim response As HttpResponseMessage

        httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
        Try
            response = Await httpClient.GetAsync(KonekcijaAPI & "/api/setujstatuskarticepopust/" & kartica & "/" & status)
            Dim content As String = Await response.Content.ReadAsStringAsync()
            JsonConvert.PopulateObject(content, lp)
        Catch ex As Exception
            Console.WriteLine(ex.Message)
        End Try


        Return lp
    End Function
#End Region

#Region "Akcije artikala - fiksni popust"
    Public Async Function DajArtiklePopust(prodavnica As Integer) As Task(Of List(Of ArtikalPopust))
        Dim lp As New List(Of ArtikalPopust)

        Using client As New HttpClient()
            client.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                Dim response As HttpResponseMessage = Await client.GetAsync(KonekcijaAPI & "/api/dajartiklepopust/" & prodavnica)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                If response.IsSuccessStatusCode Then JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        End Using

        Return lp
    End Function

    Public Async Function SnimiArtikalPopust(ap As ArtikalPopust) As Task(Of Response)
        Dim resp As New Response With {.Status = "Error", .Message = ""}

        Using client As New HttpClient()
            Try
                Dim jsonPayload As String = JsonConvert.SerializeObject(ap)
                Dim content As New StringContent(jsonPayload, Encoding.UTF8, "application/json")
                Dim response As HttpResponseMessage = Await client.PostAsync(KonekcijaAPI & "/api/snimiartikalpopust", content)

                If response.IsSuccessStatusCode Then
                    Dim responseBody As String = Await response.Content.ReadAsStringAsync()
                    JsonConvert.PopulateObject(responseBody, resp)
                Else
                    resp.Message = response.ReasonPhrase
                End If
            Catch e As Exception
                resp.Message = e.Message
            End Try
        End Using

        Return resp
    End Function

    Public Async Function SetujStatusArtiklaPopust(prodavnica As Integer, sifraArtikla As Integer, status As Boolean) As Task(Of Response)
        Dim resp As New Response With {.Status = "Error", .Message = ""}

        Using client As New HttpClient()
            client.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                Dim response As HttpResponseMessage = Await client.GetAsync(KonekcijaAPI & "/api/setujstatusartiklapopust/" & prodavnica & "/" & sifraArtikla & "/" & status &
                                                                            "?korisnik=" & Uri.EscapeDataString(If(UserName, "")))
                Dim content As String = Await response.Content.ReadAsStringAsync()
                If response.IsSuccessStatusCode Then
                    JsonConvert.PopulateObject(content, resp)
                Else
                    resp.Message = response.ReasonPhrase
                End If
            Catch ex As Exception
                resp.Message = ex.Message
            End Try
        End Using

        Return resp
    End Function

    ' sifraArtikla = 0 -> poslednje izmene za sve artikle prodavnice
    Public Async Function DajIstorijuArtikliPopust(prodavnica As Integer, Optional sifraArtikla As Integer = 0) As Task(Of List(Of ArtikalPopustIstorija))
        Dim lp As New List(Of ArtikalPopustIstorija)

        Using client As New HttpClient()
            client.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                Dim response As HttpResponseMessage = Await client.GetAsync(KonekcijaAPI & "/api/dajistorijuartiklipopust/" & prodavnica & "/" & sifraArtikla)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                If response.IsSuccessStatusCode Then JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        End Using

        Return lp
    End Function
#End Region

#Region "Lojalnost - Promo (reklame, uputstva, saglasnost)"
    ' Lista sa API-ja (GET). Prazna lista ako API nije dostupan.
    Private Async Function LoyaltyLista(Of T)(putanja As String) As Task(Of List(Of T))
        Dim lista As New List(Of T)
        Using client As New HttpClient()
            client.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                Dim response As HttpResponseMessage = Await client.GetAsync(KonekcijaAPI & "/api/" & putanja)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                If response.IsSuccessStatusCode Then JsonConvert.PopulateObject(content, lista)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        End Using
        Return lista
    End Function

    ' Akcija na API-ju koja vraca Response: GET (telo = Nothing) ili POST (telo = objekat)
    Private Async Function LoyaltyAkcija(putanja As String, Optional telo As Object = Nothing) As Task(Of Response)
        Dim resp As New Response With {.Status = "Error", .Message = ""}
        Using client As New HttpClient() With {.Timeout = TimeSpan.FromSeconds(60)}
            Try
                Dim response As HttpResponseMessage
                If telo Is Nothing Then
                    response = Await client.GetAsync(KonekcijaAPI & "/api/" & putanja)
                Else
                    Dim content As New StringContent(JsonConvert.SerializeObject(telo), Encoding.UTF8, "application/json")
                    response = Await client.PostAsync(KonekcijaAPI & "/api/" & putanja, content)
                End If
                If response.IsSuccessStatusCode Then
                    JsonConvert.PopulateObject(Await response.Content.ReadAsStringAsync(), resp)
                Else
                    resp.Message = response.ReasonPhrase
                End If
            Catch e As Exception
                resp.Message = e.Message
            End Try
        End Using
        Return resp
    End Function

    ' Reklame prodavnice po redosledu, sa slikama
    Public Function DajLoyaltyPromo(prodavnica As Integer) As Task(Of List(Of LoyaltyPromo))
        Return LoyaltyLista(Of LoyaltyPromo)("dajloyaltypromo/" & prodavnica)
    End Function

    ' Nova reklama (Id = 0, ide na prvo mesto) ili izmena; pri izmeni Slika = Nothing -> ista slika
    Public Function SnimiLoyaltyPromo(promo As LoyaltyPromo) As Task(Of Response)
        Return LoyaltyAkcija("snimiloyaltypromo", promo)
    End Function

    Public Function ObrisiLoyaltyPromo(prodavnica As Integer, id As Integer) As Task(Of Response)
        Return LoyaltyAkcija("obrisiloyaltypromo/" & prodavnica & "/" & id)
    End Function

    ' smer: -1 = gore, 1 = dole
    Public Function PomeriLoyaltyPromo(prodavnica As Integer, id As Integer, smer As Integer) As Task(Of Response)
        Return LoyaltyAkcija("pomeriloyaltypromo/" & prodavnica & "/" & id & "/" & smer)
    End Function

    Public Function DajLoyaltyUputstva(prodavnica As Integer) As Task(Of List(Of LoyaltyUputstvo))
        Return LoyaltyLista(Of LoyaltyUputstvo)("dajloyaltyuputstva/" & prodavnica)
    End Function

    Public Function SnimiLoyaltyUputstvo(u As LoyaltyUputstvo) As Task(Of Response)
        Return LoyaltyAkcija("snimiloyaltyuputstvo", u)
    End Function

    Public Function ObrisiLoyaltyUputstvo(prodavnica As Integer, id As Integer) As Task(Of Response)
        Return LoyaltyAkcija("obrisiloyaltyuputstvo/" & prodavnica & "/" & id)
    End Function

    Public Function PomeriLoyaltyUputstvo(prodavnica As Integer, id As Integer, smer As Integer) As Task(Of Response)
        Return LoyaltyAkcija("pomeriloyaltyuputstvo/" & prodavnica & "/" & id & "/" & smer)
    End Function

    ' Sve verzije saglasnosti, najnovija prva
    Public Function DajLoyaltySaglasnosti(prodavnica As Integer) As Task(Of List(Of LoyaltySaglasnost))
        Return LoyaltyLista(Of LoyaltySaglasnost)("dajloyaltysaglasnosti/" & prodavnica)
    End Function

    ' Verzija koja vazi sada; Nothing ako nijedna ne vazi ili API nije dostupan
    Public Async Function DajVazecuLoyaltySaglasnost(prodavnica As Integer) As Task(Of LoyaltySaglasnost)
        Dim lista As List(Of LoyaltySaglasnost) = Await DajLoyaltySaglasnosti(prodavnica)
        Return lista.FirstOrDefault(Function(s) s.Status = "VAZECA")
    End Function

    Public Function SnimiLoyaltySaglasnost(s As LoyaltySaglasnost) As Task(Of Response)
        Return LoyaltyAkcija("snimiloyaltysaglasnost", s)
    End Function

    Public Function ObrisiLoyaltySaglasnost(prodavnica As Integer, id As Integer) As Task(Of Response)
        Return LoyaltyAkcija("obrisiloyaltysaglasnost/" & prodavnica & "/" & id)
    End Function
#End Region

#Region "Lojalnost - periodi i nivoi"
    ' Svi obracunski periodi prodavnice sa vazecim nivoima.
    ' API sam pravi dva perioda tekuce godine ako za nju nema nijednog.
    Public Async Function DajLoyaltyPeriode(prodavnica As Integer) As Task(Of List(Of LoyaltyPeriod))
        Dim lista As New List(Of LoyaltyPeriod)
        Using client As New HttpClient()
            client.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                Dim response As HttpResponseMessage = Await client.GetAsync(KonekcijaAPI & "/api/dajloyaltyperiode/" & prodavnica)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                If response.IsSuccessStatusCode Then JsonConvert.PopulateObject(content, lista)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        End Using
        Return lista
    End Function

    ' Novi period (Id = 0) ili izmena postojeceg, zajedno sa nivoima
    Public Async Function SnimiLoyaltyPeriod(period As LoyaltyPeriod) As Task(Of Response)
        Dim resp As New Response With {.Status = "Error", .Message = ""}
        Using client As New HttpClient()
            Try
                Dim jsonPayload As String = JsonConvert.SerializeObject(period)
                Dim content As New StringContent(jsonPayload, Encoding.UTF8, "application/json")
                Dim response As HttpResponseMessage = Await client.PostAsync(KonekcijaAPI & "/api/snimiloyaltyperiod", content)
                If response.IsSuccessStatusCode Then
                    Dim responseBody As String = Await response.Content.ReadAsStringAsync()
                    JsonConvert.PopulateObject(responseBody, resp)
                Else
                    resp.Message = response.ReasonPhrase
                End If
            Catch e As Exception
                resp.Message = e.Message
            End Try
        End Using
        Return resp
    End Function

    ' Brisanje - samo buduci period
    Public Async Function ObrisiLoyaltyPeriod(prodavnica As Integer, periodId As Integer) As Task(Of Response)
        Dim resp As New Response With {.Status = "Error", .Message = ""}
        Using client As New HttpClient()
            Try
                Dim response As HttpResponseMessage = Await client.GetAsync(KonekcijaAPI & "/api/obrisiloyaltyperiod/" & prodavnica & "/" & periodId)
                If response.IsSuccessStatusCode Then
                    Dim responseBody As String = Await response.Content.ReadAsStringAsync()
                    JsonConvert.PopulateObject(responseBody, resp)
                Else
                    resp.Message = response.ReasonPhrase
                End If
            Catch e As Exception
                resp.Message = e.Message
            End Try
        End Using
        Return resp
    End Function

    ' Kupci prodavnice; trazi = deo koda, imena, prezimena, telefona ili e-maila (prazno = svi)
    Public Async Function DajLoyaltyKupce(prodavnica As Integer, Optional trazi As String = "") As Task(Of List(Of LoyaltyKupac))
        Dim lista As New List(Of LoyaltyKupac)
        Using client As New HttpClient()
            client.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                Dim url As String = KonekcijaAPI & "/api/dajloyaltykupce/" & prodavnica
                If Not String.IsNullOrWhiteSpace(trazi) Then url &= "?trazi=" & Uri.EscapeDataString(trazi.Trim())
                Dim response As HttpResponseMessage = Await client.GetAsync(url)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                If response.IsSuccessStatusCode Then JsonConvert.PopulateObject(content, lista)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        End Using
        Return lista
    End Function

    ' Novi kupac (Id = 0) ili izmena podataka; odgovor sadrzi i ID i loyalty kod kupca
    Public Async Function SnimiLoyaltyKupca(kupac As LoyaltyKupac) As Task(Of LoyaltyKupacResponse)
        Dim resp As New LoyaltyKupacResponse With {.Status = "Error", .Message = ""}
        Using client As New HttpClient()
            Try
                Dim jsonPayload As String = JsonConvert.SerializeObject(kupac)
                Dim content As New StringContent(jsonPayload, Encoding.UTF8, "application/json")
                Dim response As HttpResponseMessage = Await client.PostAsync(KonekcijaAPI & "/api/snimiloyaltykupca", content)
                If response.IsSuccessStatusCode Then
                    Dim responseBody As String = Await response.Content.ReadAsStringAsync()
                    JsonConvert.PopulateObject(responseBody, resp)
                Else
                    resp.Message = response.ReasonPhrase
                End If
            Catch e As Exception
                resp.Message = e.Message
            End Try
        End Using
        Return resp
    End Function

    Public Async Function SetujStatusLoyaltyKupca(prodavnica As Integer, kupacId As Integer, status As Boolean) As Task(Of Response)
        Dim resp As New Response With {.Status = "Error", .Message = ""}
        Using client As New HttpClient()
            Try
                Dim url As String = KonekcijaAPI & "/api/setujstatusloyaltykupca/" & prodavnica & "/" & kupacId & "/" & status.ToString().ToLower() &
                                    "?korisnik=" & Uri.EscapeDataString(If(UserName, ""))
                Dim response As HttpResponseMessage = Await client.GetAsync(url)
                If response.IsSuccessStatusCode Then
                    Dim responseBody As String = Await response.Content.ReadAsStringAsync()
                    JsonConvert.PopulateObject(responseBody, resp)
                Else
                    resp.Message = response.ReasonPhrase
                End If
            Catch e As Exception
                resp.Message = e.Message
            End Try
        End Using
        Return resp
    End Function

    ' Racuni kupca (prodaje i refundacije) sa tokenima, najnoviji prvi
    Public Async Function DajKupovineLoyaltyKupca(prodavnica As Integer, kupacId As Integer) As Task(Of List(Of LoyaltyKupovina))
        Dim lista As New List(Of LoyaltyKupovina)
        Using client As New HttpClient()
            client.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                Dim response As HttpResponseMessage = Await client.GetAsync(KonekcijaAPI & "/api/dajkupovineloyaltykupca/" & prodavnica & "/" & kupacId)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                If response.IsSuccessStatusCode Then JsonConvert.PopulateObject(content, lista)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        End Using
        Return lista
    End Function

    Public Async Function DajIstorijuLoyaltyKupca(prodavnica As Integer, kupacId As Integer) As Task(Of List(Of LoyaltyKupacIstorija))
        Dim lista As New List(Of LoyaltyKupacIstorija)
        Using client As New HttpClient()
            client.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                Dim response As HttpResponseMessage = Await client.GetAsync(KonekcijaAPI & "/api/dajistorijuloyaltykupca/" & prodavnica & "/" & kupacId)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                If response.IsSuccessStatusCode Then JsonConvert.PopulateObject(content, lista)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        End Using
        Return lista
    End Function

    ' Sve verzije nivoa za period, najnovija prva
    Public Async Function DajIstorijuLoyaltyNivoa(prodavnica As Integer, periodId As Integer) As Task(Of List(Of LoyaltyNivo))
        Dim lista As New List(Of LoyaltyNivo)
        Using client As New HttpClient()
            client.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                Dim response As HttpResponseMessage = Await client.GetAsync(KonekcijaAPI & "/api/dajistorijuloyaltynivoa/" & prodavnica & "/" & periodId)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                If response.IsSuccessStatusCode Then JsonConvert.PopulateObject(content, lista)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        End Using
        Return lista
    End Function
#End Region

    Public Async Function ExecSqlQueryAsync(query As ExecSqlRequest) As Task(Of String)
        Dim url As String = KonekcijaAPI & "/api/execsql"
        Dim resp As String

        Try
            Using client As New HttpClient()
                Dim jsonPayload As String = JsonConvert.SerializeObject(query)
                Dim content As New StringContent(jsonPayload, Encoding.UTF8, "application/json")
                Dim response As HttpResponseMessage = Await client.PostAsync(url, content)

                If response.IsSuccessStatusCode Then
                    Dim responseBody As String = Await response.Content.ReadAsStringAsync()
                    resp = responseBody
                Else
                    resp = response.ReasonPhrase
                End If
            End Using
        Catch e As Exception
            resp = e.Message
        End Try

        Return resp
    End Function

    Public Class LogInResponse
        Public Property Status As String
        Public Property Message As String
        Public Property NivoPristupa As Integer
        Public Property PFRBroj As String
    End Class


    Public Class FiskalniRacun
        Public Property Prodavnica As Integer
        Public Property Kasa As Integer
        Public Property PFR As String
        Public Property Broj As Integer
        Public Property Datum As String
        Public Property VrstaRacuna As Integer
        Public Property Transakcija As Integer
        Public Property VremeFiskalizacije As String
        Public Property Fiskalizovano As Boolean
        Public Property Stavke As List(Of FiskalniRacunStavka) = New List(Of FiskalniRacunStavka)
        Public Property Iznos As Double = 0.0F
    End Class

    Public Class FiskalniRacunStavka
        Public Property Prodavnica As Integer
        Public Property Kasa As Integer
        Public Property PFR As String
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
    End Class

    Public Class Sifarnik
        Public Property Sifra As Integer = 0
        Public Property NazivSrpski As String
        Public Property NazivKineski As String
        Public Property Pasivan As Boolean = False
        Public Property Stopa As Integer = 0

    End Class

    Public Class OsnovniPodaci
        Public Property NazivRobneKuce As String
        Public Property NazivProdavnice As String
        Public Property Adresa As String
        Public Property Mesto As String
        Public Property PIB As String
        Public Property MaticniBroj As String
    End Class

    ' ---------- Statisticki izvestaji (Promet) ----------
    ' vrsta = kod izvestaja (po_danima, top_artikli, ...); datumi ukljucivo; samoFiskalizovani -> ?fisk=1
    Public Async Function DajIzvestaj(prodavnica As Integer, vrsta As String, datumOd As Date, datumDo As Date, samoFiskalizovani As Boolean) As Task(Of IzvestajPodaci)
        Dim rez As New IzvestajPodaci
        Using client As New HttpClient()
            client.Timeout = TimeSpan.FromMinutes(3)
            client.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                Dim url As String = KonekcijaAPI & "/api/izvestaj/" & prodavnica & "/" & vrsta & "/" &
                    datumOd.ToString("yyyy-MM-dd") & "/" & datumDo.ToString("yyyy-MM-dd") & "?fisk=" & If(samoFiskalizovani, "1", "0")
                Dim response As HttpResponseMessage = Await client.GetAsync(url)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                If response.IsSuccessStatusCode Then
                    Dim podesavanja As New JsonSerializerSettings With {.FloatParseHandling = FloatParseHandling.Decimal}
                    rez = JsonConvert.DeserializeObject(Of IzvestajPodaci)(content, podesavanja)
                Else
                    rez.Poruka = response.ReasonPhrase
                End If
            Catch ex As Exception
                rez.Poruka = ex.Message
            End Try
        End Using
        If rez Is Nothing Then rez = New IzvestajPodaci With {.Poruka = "Prazan odgovor servera."}
        Return rez
    End Function

    ' Tabela sa ekrana -> .xlsx (pravi ga API); Nothing ako nije uspelo
    Public Async Function DajIzvestajExcel(zahtev As IzvestajExcelZahtev) As Task(Of Byte())
        Using client As New HttpClient()
            client.Timeout = TimeSpan.FromMinutes(3)
            Try
                Dim content As New StringContent(JsonConvert.SerializeObject(zahtev), Encoding.UTF8, "application/json")
                Dim response As HttpResponseMessage = Await client.PostAsync(KonekcijaAPI & "/api/izvestajexcel", content)
                If response.IsSuccessStatusCode Then Return Await response.Content.ReadAsByteArrayAsync()
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        End Using
        Return Nothing
    End Function

End Module
