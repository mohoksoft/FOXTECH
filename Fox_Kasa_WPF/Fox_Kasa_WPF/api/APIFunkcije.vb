Imports System.Data
Imports System.Data.SqlClient
Imports System.Diagnostics.Eventing
Imports System.Net.Http
Imports System.Net.Http.Headers
Imports System.Security.Policy
Imports System.Text
Imports Newtonsoft.Json
Imports PdfSharp.Drawing.BarCodes

Module APIFunkcije
    Public txtmsg As TextBox

#Region "Sifarnici"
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
    Public Function DajTransakcije() As List(Of Sifarnik)
        Dim lp As List(Of Sifarnik) = New List(Of Sifarnik)()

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


        Return lp
    End Function
    Public Function DajIdentifikacije() As List(Of Sifarnik)
        Dim lp As List(Of Sifarnik) = New List(Of Sifarnik)()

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

        Return lp
    End Function
    Public Function DajVrstePlacanja() As List(Of Sifarnik)
        Dim lp As List(Of Sifarnik) = New List(Of Sifarnik)()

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

        Return lp
    End Function
    Public Function DajVrsteRacuna() As List(Of Sifarnik)
        Dim lp As List(Of Sifarnik) = New List(Of Sifarnik)()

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

        Return lp
    End Function
    Public Async Function DajSifarnikKasaAsync() As Task(Of List(Of Kasa))
        Dim lp As List(Of Kasa) = New List(Of Kasa)()

        Dim httpClient = New HttpClient()
        Dim response As HttpResponseMessage

        httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
        Try
            response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajsifarnikkasa")
            Dim content As String = Await response.Content.ReadAsStringAsync()
            JsonConvert.PopulateObject(content, lp)
        Catch ex As Exception
            Console.WriteLine(ex.Message)
        End Try

        Return lp
    End Function


#End Region



#Region "Daj/Snimi Artikal"
    Public Function DajArtikle(prodavnica As Integer) As List(Of Artikal)
        Dim lp As List(Of Artikal) = New List(Of Artikal)()

        Try
            Veza.Open()
            Using command As SqlCommand = New SqlCommand("SELECT dbo.SifarnikArtikli.*, dbo.Lager.Cena, dbo.Lager.Prodavnica FROM dbo.Lager 
                                INNER JOIN dbo.SifarnikArtikli ON dbo.Lager.SifraArtikla = dbo.SifarnikArtikli.Sifra WHERE (dbo.Lager.Prodavnica = " & prodavnica & ")
                                ORDER BY dbo.SifarnikArtikli.NazivSrpski", Veza)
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


        Return lp
    End Function
    Public Function DajArtikalPoBarCodu(prodavnica As Integer, barkod As String) As Artikal
        Dim lp As Artikal = New Artikal

        Try
            Using veza As SqlConnection = New SqlConnection(connString)
                veza.Open()
                Using command As SqlCommand = New SqlCommand("SELECT dbo.SifarnikArtikli.Grupa,dbo.SifarnikArtikli.Sifra,dbo.SifarnikArtikli.NazivSrpski,
                            dbo.SifarnikArtikli.NazivKineski,dbo.SifarnikArtikli.Opis,dbo.SifarnikArtikli.KataloskiBroj,dbo.SifarnikArtikli.BarCod,
                            dbo.SifarnikArtikli.JedinicaMere,dbo.SifarnikArtikli.TipPoreskeStope,dbo.SifarnikArtikli.Pasivan,dbo.Lager.Cena, dbo.Lager.Prodavnica 
                            FROM dbo.Lager INNER JOIN dbo.SifarnikArtikli ON dbo.Lager.SifraArtikla = dbo.SifarnikArtikli.Sifra 
                            WHERE (dbo.Lager.Prodavnica = " & prodavnica & ") AND (dbo.SifarnikArtikli.BarCod = '" & barkod & "')", veza)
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
                        'reader.Close()
                    End Using
                End Using
            End Using


        Catch ex As Exception
            Console.WriteLine($"Error fetching article: {ex.Message}")
            'Veza.Close()
            'Finally
            'Veza.Close()
        End Try


        Return lp
    End Function

    Public Function DajArtikalPoBarCoduLista(prodavnica As Integer, barkod As String) As List(Of Artikal)
        Dim lp As List(Of Artikal) = New List(Of Artikal)

        Try
            Using veza As SqlConnection = New SqlConnection(connString)
                veza.Open()
                Using command As SqlCommand = New SqlCommand("SELECT dbo.SifarnikArtikli.Grupa,dbo.SifarnikArtikli.Sifra,dbo.SifarnikArtikli.NazivSrpski,
                            dbo.SifarnikArtikli.NazivKineski,dbo.SifarnikArtikli.Opis,dbo.SifarnikArtikli.KataloskiBroj,dbo.SifarnikArtikli.BarCod,
                            dbo.SifarnikArtikli.JedinicaMere,dbo.SifarnikArtikli.TipPoreskeStope,dbo.SifarnikArtikli.Pasivan,dbo.Lager.Cena, dbo.Lager.Prodavnica 
                            FROM dbo.Lager INNER JOIN dbo.SifarnikArtikli ON dbo.Lager.SifraArtikla = dbo.SifarnikArtikli.Sifra 
                            WHERE (dbo.Lager.Prodavnica = " & prodavnica & ") AND (dbo.SifarnikArtikli.BarCod = '" & barkod & "')", veza)
                    Using reader As SqlDataReader = command.ExecuteReader()
                        While reader.Read()
                            Dim art As New Artikal With {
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
                             .Pasivan = Convert.ToBoolean(reader("Pasivan")),
                             .Cena = Convert.ToSingle(reader("Cena"))
                            }
                            'lp.Prodavnica = Convert.ToInt32(reader("Prodavnica"))
                            'lp.Grupa = Convert.ToInt32(reader("Grupa"))
                            'lp.Sifra = Convert.ToInt32(reader("Sifra"))
                            'lp.NazivSrpski = reader("NazivSrpski").ToString()
                            'lp.NazivKineski = reader("NazivKineski").ToString()
                            'lp.Opis = reader("Opis").ToString()
                            'lp.KataloskiBroj = reader("KataloskiBroj").ToString()
                            'lp.BarCod = reader("BarCod").ToString()
                            'lp.JedinicaMere = reader("JedinicaMere").ToString()
                            'lp.TipPoreskeStope = Convert.ToInt32(reader("TipPoreskeStope"))
                            'lp.Pasivan = Convert.ToBoolean(reader("Pasivan"))
                            'lp.Cena = Convert.ToSingle(reader("Cena"))
                            lp.Add(art)
                        End While
                        'reader.Close()
                    End Using
                End Using
            End Using


        Catch ex As Exception
            Console.WriteLine($"Error fetching article: {ex.Message}")
            'Veza.Close()
            'Finally
            'Veza.Close()
        End Try


        Return lp
    End Function

    Public Async Function DajArtikalPoBarCoduAsync(prodavnica As Integer, barkod As String) As Task(Of Artikal)
        Dim artikal As New Artikal()

        Const upit As String = "
        SELECT sa.Grupa, sa.Sifra, sa.NazivSrpski, sa.NazivKineski, sa.Opis, sa.KataloskiBroj, sa.BarCod,
               sa.JedinicaMere, sa.TipPoreskeStope, sa.Pasivan, l.Cena, l.Prodavnica
        FROM dbo.Lager l
        INNER JOIN dbo.SifarnikArtikli sa ON l.SifraArtikla = sa.Sifra
        WHERE l.Prodavnica = @Prodavnica AND sa.BarCod = @BarCod;
    "

        Try
            Using veza As New SqlConnection(connString)
                Await veza.OpenAsync()

                Using command As New SqlCommand(upit, veza)
                    command.Parameters.AddWithValue("@Prodavnica", prodavnica)
                    command.Parameters.AddWithValue("@BarCod", barkod)

                    Using reader As SqlDataReader = Await command.ExecuteReaderAsync()
                        If Await reader.ReadAsync() Then
                            artikal.Prodavnica = CInt(reader("Prodavnica"))
                            artikal.Grupa = CInt(reader("Grupa"))
                            artikal.Sifra = CInt(reader("Sifra"))
                            artikal.NazivSrpski = reader("NazivSrpski").ToString()
                            artikal.NazivKineski = reader("NazivKineski").ToString()
                            artikal.Opis = reader("Opis").ToString()
                            artikal.KataloskiBroj = reader("KataloskiBroj").ToString()
                            artikal.BarCod = reader("BarCod").ToString()
                            artikal.JedinicaMere = reader("JedinicaMere").ToString()
                            artikal.TipPoreskeStope = CInt(reader("TipPoreskeStope"))
                            artikal.Pasivan = CBool(reader("Pasivan"))
                            artikal.Cena = CSng(reader("Cena"))
                        End If
                    End Using
                End Using
            End Using

        Catch ex As Exception
            Console.WriteLine($"Greška prilikom čitanja artikla: {ex.Message}")
        End Try

        Return artikal
    End Function

    Public Function DajArtikalPoSifri(prodavnica As Integer, sifra As Long) As Artikal
        Dim lp As Artikal = New Artikal

        Try
            Using veza As SqlConnection = New SqlConnection(connString)
                veza.Open()
                Using command As SqlCommand = New SqlCommand("SELECT dbo.SifarnikArtikli.Grupa,dbo.SifarnikArtikli.Sifra,dbo.SifarnikArtikli.NazivSrpski,
                            dbo.SifarnikArtikli.NazivKineski,dbo.SifarnikArtikli.Opis,dbo.SifarnikArtikli.KataloskiBroj,dbo.SifarnikArtikli.BarCod,
                            dbo.SifarnikArtikli.JedinicaMere,dbo.SifarnikArtikli.TipPoreskeStope,dbo.SifarnikArtikli.Pasivan,dbo.Lager.Cena, dbo.Lager.Prodavnica   
                            FROM dbo.Lager INNER JOIN dbo.SifarnikArtikli ON dbo.Lager.SifraArtikla = dbo.SifarnikArtikli.Sifra 
                            WHERE (dbo.Lager.Prodavnica = " & prodavnica & ") AND (dbo.SifarnikArtikli.Sifra = " & sifra & ")", veza)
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
                        'reader.Close()
                    End Using
                End Using
            End Using

        Catch ex As Exception
            Console.WriteLine($"Error fetching article: {ex.Message}")
            'Veza.Close()
            'Finally
            'Veza.Close()
        End Try

        Return lp
    End Function
    Public Async Function DajArtikalPoSifriAsync(prodavnica As Integer, sifra As String) As Task(Of Artikal)
        Dim artikal As New Artikal()

        Const upit As String = "
        SELECT sa.Grupa, sa.Sifra, sa.NazivSrpski, sa.NazivKineski, sa.Opis, sa.KataloskiBroj, sa.BarCod,
               sa.JedinicaMere, sa.TipPoreskeStope, sa.Pasivan, l.Cena, l.Prodavnica
        FROM dbo.Lager l
        INNER JOIN dbo.SifarnikArtikli sa ON l.SifraArtikla = sa.Sifra
        WHERE l.Prodavnica = @Prodavnica AND sa.Sifra = @Sifra;
    "

        Try
            Using veza As New SqlConnection(connString)
                Await veza.OpenAsync()

                Using command As New SqlCommand(upit, veza)
                    command.Parameters.AddWithValue("@Prodavnica", prodavnica)
                    command.Parameters.AddWithValue("@Sifra", sifra)

                    Using reader As SqlDataReader = Await command.ExecuteReaderAsync()
                        If Await reader.ReadAsync() Then
                            artikal.Prodavnica = CInt(reader("Prodavnica"))
                            artikal.Grupa = CInt(reader("Grupa"))
                            artikal.Sifra = CInt(reader("Sifra"))
                            artikal.NazivSrpski = reader("NazivSrpski").ToString()
                            artikal.NazivKineski = reader("NazivKineski").ToString()
                            artikal.Opis = reader("Opis").ToString()
                            artikal.KataloskiBroj = reader("KataloskiBroj").ToString()
                            artikal.BarCod = reader("BarCod").ToString()
                            artikal.JedinicaMere = reader("JedinicaMere").ToString()
                            artikal.TipPoreskeStope = CInt(reader("TipPoreskeStope"))
                            artikal.Pasivan = CBool(reader("Pasivan"))
                            artikal.Cena = CSng(reader("Cena"))
                        End If
                    End Using
                End Using
            End Using

        Catch ex As Exception
            Console.WriteLine($"Greška prilikom čitanja artikla: {ex.Message}")
        End Try

        Return artikal
    End Function
    Public Function SnimiArtikal(art As Artikal) As Response
        Dim url As String = KonekcijaAPI & "/api/snimiartikal"
        Dim resp As New Response
        resp.Status = "OK"
        resp.Message = "Artikal uspešno snimljen."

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

        Catch e As SqlException
            resp.Status = "Error"
            resp.Message = e.Message
        Finally
            Veza.Close()
        End Try

        Return resp
    End Function
    Public Function AzurirajArtikal(art As Artikal) As Response
        Dim url As String = KonekcijaAPI & "/api/snimiartikal"
        Dim resp As New Response
        resp.Status = "OK"
        resp.Message = "Artikal uspešno snimljen."

        Try
            Veza.Open()

            Dim cmdArt As SqlCommand = New SqlCommand("DELETE FROM SifarnikArtikli WHERE Sifra = " & art.Sifra, Veza)
            cmdArt.ExecuteNonQuery()
            cmdArt = New SqlCommand("DELETE FROM Lager WHERE SifraArtikla = " & art.Sifra, Veza)
            cmdArt.ExecuteNonQuery()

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

        Catch e As SqlException
            resp.Status = "Error"
            resp.Message = e.Message
        Finally
            Veza.Close()
        End Try

        Return resp
    End Function
    Public Async Function DajNoveArtikle(prodavnica As Integer, kasa As Integer) As Task(Of List(Of Artikal))
        Dim lp As List(Of Artikal) = New List(Of Artikal)()

        Dim response As HttpResponseMessage


        Try
            response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajnoveartiklezakasu/" & prodavnica & "/" & kasa)
            If response.IsSuccessStatusCode Then
                Dim content As String = Await response.Content.ReadAsStringAsync()
                lp = JsonConvert.DeserializeObject(Of List(Of Artikal))(content)
            Else
                txtmsg.Text = $"Greška servera: {response.StatusCode}"
            End If
            'JsonConvert.PopulateObject(content, lp)
        Catch ex As Exception
            Console.WriteLine(ex.Message)
            txtmsg.Text = ex.Message
        End Try

        Return lp
    End Function
    Public Async Function PotvrdaNovihArtikalaZaKasu(arts As List(Of Artikal), prodavnica As Integer, kasa As Integer) As Task(Of Response)
        Dim url As String = KonekcijaAPI & "/api/potvrdanovihartikalazakasu/" & prodavnica & "/" & kasa
        Dim resp As New Response

        Dim jsonPayload As String = JsonConvert.SerializeObject(arts)
        Dim content As New StringContent(jsonPayload, Encoding.UTF8, "application/json")
        Dim response As HttpResponseMessage = Await httpClient.PostAsync(url, content)

        If response.IsSuccessStatusCode Then
            Dim responseBody As String = Await response.Content.ReadAsStringAsync()
            JsonConvert.PopulateObject(responseBody, resp)
        Else
            resp.Status = "Error"
            resp.Message = response.ReasonPhrase
        End If

        Return resp
    End Function

    Public Async Function DajArtikleZaBrisanjeAsync(kasa As Integer) As Task(Of List(Of Long))
        Dim url As String = KonekcijaAPI & "/api/dajartiklezabrisanje/" & kasa
        Dim resp As New List(Of Long)
        Dim response As HttpResponseMessage

        Try
            response = Await httpClient.GetAsync(url)
            Dim content As String = Await response.Content.ReadAsStringAsync()
            JsonConvert.PopulateObject(content, resp)
        Catch ex As Exception
            Console.WriteLine(ex.Message)
        End Try

        Return resp
    End Function

    Public Function BrisiArtikal(art As Long) As Response
        Dim resp As New Response
        resp.Status = "OK"
        resp.Message = "Artikal uspešno izbrisan."

        Try
            Veza.Open()

            Dim cmdArt As SqlCommand = New SqlCommand("DELETE FROM SifarnikArtikli WHERE Sifra = " & art, Veza)
            cmdArt.ExecuteNonQuery()

        Catch e As SqlException
            resp.Status = "Error"
            resp.Message = e.Message
        Finally
            Veza.Close()
        End Try

        Return resp
    End Function

    Public Async Function PotvrdaObrisanogArtiklaZaKasu(art As Long, kasa As Integer) As Task(Of Response)
        Dim url As String = KonekcijaAPI & "/api/potvrdaobrisanogartiklazakasu/" & art & "/" & kasa
        Dim resp As New Response

        Dim response As HttpResponseMessage

        Try
            response = Await httpClient.GetAsync(url)
            Dim content As String = Await response.Content.ReadAsStringAsync()
            JsonConvert.PopulateObject(content, resp)
        Catch ex As Exception
            Console.WriteLine(ex.Message)
        End Try

        Return resp
    End Function

#Region "Lojalnost - lokalne tabele i preuzimanje"
    ' Kasa ima iste loyalty tabele kao server prodavnice i kupca uvek trazi lokalno.
    ' Podatke preuzima kao ArtikliPopust: dajloyaltypodatkezakasu -> upis u lokalnu bazu -> potvrda.

    ' Loyalty podaci koje kasa jos nije preuzela. Baca gresku ako server nije dostupan.
    Public Async Function DajLoyaltyPodatkeZaKasu(prodavnica As Integer, kasa As Integer) As Task(Of LoyaltyPodaciZaKasu)
        Dim response As HttpResponseMessage = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajloyaltypodatkezakasu/" & prodavnica & "/" & kasa)
        If Not response.IsSuccessStatusCode Then
            Throw New Exception($"Greška servera: {response.StatusCode}")
        End If
        Dim content As String = Await response.Content.ReadAsStringAsync()
        Return If(JsonConvert.DeserializeObject(Of LoyaltyPodaciZaKasu)(content), New LoyaltyPodaciZaKasu)
    End Function

    ' Potvrda API-ju da je kasa upisala preuzete podatke u svoju bazu
    Public Async Function PotvrdaLoyaltyPodatakaZaKasu(podaci As LoyaltyPodaciZaKasu, prodavnica As Integer, kasa As Integer) As Task(Of Response)
        Dim resp As New Response
        ' salje se ono sto je potrebno za potvrdu: verzija perioda, kljuc i verzija kupca,
        ' racuni sa vrednostima (server potvrdjuje samo ako su iste kao trenutne) i kljucevi obrisanih racuna
        Dim potvrda As New LoyaltyPodaciZaKasu With {.Verzija = podaci.Verzija, .Racuni = podaci.Racuni, .Obrisani = podaci.Obrisani}
        For Each k As LoyaltyKupacKasa In podaci.Kupci
            potvrda.Kupci.Add(New LoyaltyKupacKasa With {.Id = k.Id, .Prodavnica = k.Prodavnica, .VremeIzmene = k.VremeIzmene})
        Next
        Dim content As New StringContent(JsonConvert.SerializeObject(potvrda), Encoding.UTF8, "application/json")
        Dim response As HttpResponseMessage = Await httpClient.PostAsync(KonekcijaAPI & "/api/potvrdaloyaltypodatakazakasu/" & prodavnica & "/" & kasa, content)
        If response.IsSuccessStatusCode Then
            JsonConvert.PopulateObject(Await response.Content.ReadAsStringAsync(), resp)
        Else
            resp.Status = "Error"
            resp.Message = response.ReasonPhrase
        End If
        Return resp
    End Function

    Private Function DbVrednost(v As Object) As Object
        Return If(v Is Nothing, DBNull.Value, v)
    End Function

    ' Upis preuzetih podataka u lokalnu bazu (jedna transakcija). Vraca broj upisanih redova.
    ' - periodi i nivoi: cele tabele se zamenjuju
    ' - kupci: izmena ili novi red
    ' - racuni: izmena ili novi red; racuni OVE kase se ne prepisuju ako vec postoje (kasa je izvor tih podataka)
    ' - racuni drugih kasa iz ranijih perioda se brisu (tokeni vaze samo u tekucem periodu)
    Public Function UpisiLoyaltyPodatkeLokalno(podaci As LoyaltyPodaciZaKasu, prodavnica As Integer, kasa As Integer) As Integer
        Dim n As Integer = 0
        Using veza As New SqlConnection(connString)
            veza.Open()
            Using tran As SqlTransaction = veza.BeginTransaction()
                If podaci.Verzija IsNot Nothing Then
                    Using cmd As New SqlCommand("DELETE FROM LoyaltyNivoi WHERE Prodavnica = @Prodavnica; DELETE FROM LoyaltyPeriodi WHERE Prodavnica = @Prodavnica;", veza, tran)
                        cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                        cmd.ExecuteNonQuery()
                    End Using
                    For Each p As LoyaltyPeriodKasa In podaci.Periodi
                        Using cmd As New SqlCommand("INSERT INTO LoyaltyPeriodi (ID, Prodavnica, DatumOd, DatumDo, Korisnik, VremeUnosa, VremeIzmene, Bekap)
                                VALUES (@ID, @Prodavnica, @DatumOd, @DatumDo, @Korisnik, @VremeUnosa, @VremeIzmene, 1)", veza, tran)
                            cmd.Parameters.Add("@ID", SqlDbType.Int).Value = p.Id
                            cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = p.Prodavnica
                            cmd.Parameters.Add("@DatumOd", SqlDbType.Date).Value = p.DatumOd.Date
                            cmd.Parameters.Add("@DatumDo", SqlDbType.Date).Value = p.DatumDo.Date
                            cmd.Parameters.Add("@Korisnik", SqlDbType.NVarChar, 50).Value = DbVrednost(p.Korisnik)
                            cmd.Parameters.Add("@VremeUnosa", SqlDbType.DateTime).Value = p.VremeUnosa
                            cmd.Parameters.Add("@VremeIzmene", SqlDbType.DateTime).Value = If(p.VremeIzmene.HasValue, CObj(p.VremeIzmene.Value), DBNull.Value)
                            n += cmd.ExecuteNonQuery()
                        End Using
                    Next
                    For Each nv As LoyaltyNivoKasa In podaci.Nivoi
                        Using cmd As New SqlCommand("INSERT INTO LoyaltyNivoi (ID, Prodavnica, PeriodID, Redosled, Naziv, PragTokena, Popust, VaziOd, Aktivan, Korisnik, VremeUnosa, Bekap)
                                VALUES (@ID, @Prodavnica, @PeriodID, @Redosled, @Naziv, @PragTokena, @Popust, @VaziOd, @Aktivan, @Korisnik, @VremeUnosa, 1)", veza, tran)
                            cmd.Parameters.Add("@ID", SqlDbType.Int).Value = nv.Id
                            cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = nv.Prodavnica
                            cmd.Parameters.Add("@PeriodID", SqlDbType.Int).Value = nv.PeriodId
                            cmd.Parameters.Add("@Redosled", SqlDbType.TinyInt).Value = nv.Redosled
                            cmd.Parameters.Add("@Naziv", SqlDbType.NVarChar, 20).Value = nv.Naziv
                            cmd.Parameters.Add("@PragTokena", SqlDbType.Int).Value = nv.PragTokena
                            cmd.Parameters.Add(New SqlParameter("@Popust", SqlDbType.Decimal) With {.Precision = 5, .Scale = 2, .Value = nv.Popust})
                            cmd.Parameters.Add("@VaziOd", SqlDbType.DateTime).Value = nv.VaziOd
                            cmd.Parameters.Add("@Aktivan", SqlDbType.Bit).Value = nv.Aktivan
                            cmd.Parameters.Add("@Korisnik", SqlDbType.NVarChar, 50).Value = DbVrednost(nv.Korisnik)
                            cmd.Parameters.Add("@VremeUnosa", SqlDbType.DateTime).Value = nv.VremeUnosa
                            n += cmd.ExecuteNonQuery()
                        End Using
                    Next
                End If

                For Each k As LoyaltyKupacKasa In podaci.Kupci
                    Using cmd As New SqlCommand("UPDATE LoyaltyKupci SET Prodavnica = @Prodavnica, LoyaltyKod = @LoyaltyKod, Ime = @Ime, Prezime = @Prezime,
                                Telefon = @Telefon, Email = @Email, DatumRegistracije = @DatumRegistracije, SaglasnostDatum = @SaglasnostDatum,
                                SaglasnostVerzija = @SaglasnostVerzija, Aktivan = @Aktivan, Anonimizovan = @Anonimizovan, Korisnik = @Korisnik,
                                VremeIzmene = @VremeIzmene, Bekap = 1
                            WHERE ID = @ID;
                            IF @@ROWCOUNT = 0
                                INSERT INTO LoyaltyKupci (ID, Prodavnica, LoyaltyKod, Ime, Prezime, Telefon, Email, DatumRegistracije, SaglasnostDatum,
                                    SaglasnostVerzija, Aktivan, Anonimizovan, Korisnik, VremeIzmene, Bekap)
                                VALUES (@ID, @Prodavnica, @LoyaltyKod, @Ime, @Prezime, @Telefon, @Email, @DatumRegistracije, @SaglasnostDatum,
                                    @SaglasnostVerzija, @Aktivan, @Anonimizovan, @Korisnik, @VremeIzmene, 1);", veza, tran)
                        cmd.Parameters.Add("@ID", SqlDbType.Int).Value = k.Id
                        cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = k.Prodavnica
                        cmd.Parameters.Add("@LoyaltyKod", SqlDbType.NVarChar, 20).Value = DbVrednost(k.LoyaltyKod)
                        cmd.Parameters.Add("@Ime", SqlDbType.NVarChar, 50).Value = DbVrednost(k.Ime)
                        cmd.Parameters.Add("@Prezime", SqlDbType.NVarChar, 50).Value = DbVrednost(k.Prezime)
                        cmd.Parameters.Add("@Telefon", SqlDbType.NVarChar, 30).Value = DbVrednost(k.Telefon)
                        cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = DbVrednost(k.Email)
                        cmd.Parameters.Add("@DatumRegistracije", SqlDbType.DateTime).Value = If(k.DatumRegistracije.HasValue, CObj(k.DatumRegistracije.Value), Now)
                        cmd.Parameters.Add("@SaglasnostDatum", SqlDbType.DateTime).Value = If(k.SaglasnostDatum.HasValue, CObj(k.SaglasnostDatum.Value), DBNull.Value)
                        cmd.Parameters.Add("@SaglasnostVerzija", SqlDbType.NVarChar, 20).Value = DbVrednost(k.SaglasnostVerzija)
                        cmd.Parameters.Add("@Aktivan", SqlDbType.Bit).Value = k.Aktivan
                        cmd.Parameters.Add("@Anonimizovan", SqlDbType.Bit).Value = k.Anonimizovan
                        cmd.Parameters.Add("@Korisnik", SqlDbType.NVarChar, 50).Value = DbVrednost(k.Korisnik)
                        cmd.Parameters.Add("@VremeIzmene", SqlDbType.DateTime).Value = If(k.VremeIzmene.HasValue, CObj(k.VremeIzmene.Value), DBNull.Value)
                        n += cmd.ExecuteNonQuery()
                    End Using
                Next

                For Each r As LoyaltyRacun In podaci.Racuni
                    If r.Kasa = kasa Then
                        ' racun ove kase: upisuje se samo ako ga lokalno nema (npr. kasa ponovo instalirana)
                        Using cmd As New SqlCommand("SELECT COUNT(*) FROM LoyaltyRacuni WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj", veza, tran)
                            cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = r.Prodavnica
                            cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = r.Kasa
                            cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = r.Broj
                            If Convert.ToInt32(cmd.ExecuteScalar()) > 0 Then Continue For
                        End Using
                    End If
                    UpisiLoyaltyRacun(r, veza, tran, True)
                    n += 1
                Next

                ' kupac uklonjen sa racuna druge kase - red se brise (racune ove kase brise sama kasa)
                For Each r As LoyaltyRacun In podaci.Obrisani
                    If r.Kasa = kasa Then Continue For
                    Using cmd As New SqlCommand("DELETE FROM LoyaltyRacuni WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj", veza, tran)
                        cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = r.Prodavnica
                        cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = r.Kasa
                        cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = r.Broj
                        n += cmd.ExecuteNonQuery()
                    End Using
                Next

                ' racuni drugih kasa iz ranijih perioda vise nisu potrebni
                Using cmd As New SqlCommand("DECLARE @Od date = (SELECT TOP 1 DatumOd FROM LoyaltyPeriodi
                            WHERE Prodavnica = @Prodavnica AND CAST(GETDATE() AS date) BETWEEN DatumOd AND DatumDo);
                        IF @Od IS NOT NULL
                            DELETE FROM LoyaltyRacuni WHERE Prodavnica = @Prodavnica AND Kasa <> @Kasa AND Datum < @Od;", veza, tran)
                    cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                    cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
                    cmd.ExecuteNonQuery()
                End Using

                tran.Commit()
            End Using
        End Using
        Return n
    End Function

    ' Upis (izmena ili novi red) jednog racuna u lokalnu LoyaltyRacuni.
    ' bekap = False: izmena na ovoj kasi, jos nije poslata serveru (salje se ponovo pri startu dok server ne primi);
    ' bekap = True: red je stigao sa servera.
    Private Sub UpisiLoyaltyRacun(lr As LoyaltyRacun, veza As SqlConnection, tran As SqlTransaction, Optional bekap As Boolean = False)
        Using cmd As New SqlCommand("UPDATE LoyaltyRacuni SET KupacID = @KupacID, LoyaltyKod = @LoyaltyKod, LoyaltyNivo = @LoyaltyNivo, LoyaltyPopust = @LoyaltyPopust,
                        Datum = @Datum, Transakcija = @Transakcija, Iznos = @Iznos, Tokeni = @Tokeni, Kasir = @Kasir, Bekap = @Bekap
                    WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj;
                    IF @@ROWCOUNT = 0
                        INSERT INTO LoyaltyRacuni (Prodavnica, Kasa, Broj, KupacID, LoyaltyKod, LoyaltyNivo, LoyaltyPopust, Datum, Transakcija, Iznos, Tokeni, Kasir, Bekap)
                        VALUES (@Prodavnica, @Kasa, @Broj, @KupacID, @LoyaltyKod, @LoyaltyNivo, @LoyaltyPopust, @Datum, @Transakcija, @Iznos, @Tokeni, @Kasir, @Bekap);", veza, tran)
            cmd.Parameters.Add("@Bekap", SqlDbType.Bit).Value = bekap
            ' novi kupac na racunu ove kase zamenjuje i ranije uklanjanje (server upisuje red preko starog)
            If Not bekap Then
                cmd.CommandText &= "
                    IF OBJECT_ID('dbo.LoyaltyRacuniBrisanja', 'U') IS NOT NULL
                        DELETE FROM LoyaltyRacuniBrisanja WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj;"
            End If
            cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = lr.Prodavnica
            cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = lr.Kasa
            cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = lr.Broj
            cmd.Parameters.Add("@KupacID", SqlDbType.Int).Value = lr.KupacId
            cmd.Parameters.Add("@LoyaltyKod", SqlDbType.NVarChar, 20).Value = DbVrednost(lr.LoyaltyKod)
            cmd.Parameters.Add("@LoyaltyNivo", SqlDbType.NVarChar, 20).Value = If(String.IsNullOrEmpty(lr.LoyaltyNivo), CObj(DBNull.Value), lr.LoyaltyNivo)
            cmd.Parameters.Add(New SqlParameter("@LoyaltyPopust", SqlDbType.Decimal) With {.Precision = 5, .Scale = 2, .Value = If(lr.LoyaltyPopust.HasValue, CObj(lr.LoyaltyPopust.Value), DBNull.Value)})
            cmd.Parameters.Add("@Datum", SqlDbType.Date).Value = If(lr.Datum, Today).Date
            cmd.Parameters.Add("@Transakcija", SqlDbType.Int).Value = If(lr.Transakcija = 2, 2, 1)
            cmd.Parameters.Add(New SqlParameter("@Iznos", SqlDbType.Decimal) With {.Precision = 18, .Scale = 2, .Value = lr.Iznos})
            cmd.Parameters.Add("@Tokeni", SqlDbType.Int).Value = lr.Tokeni
            ' kasir je uvek upisan: bez kasira (ili stari red sa servera bez kasira) = 0
            cmd.Parameters.Add("@Kasir", SqlDbType.Int).Value = If(lr.Kasir, 0)
            cmd.ExecuteNonQuery()
        End Using
    End Sub

    ' Kupac po loyalty kodu iz lokalne baze. Nothing = ne postoji.
    Public Function DajLoyaltyKupcaLokalno(prodavnica As Integer, kod As String) As LoyaltyKupacKasa
        Try
            Using veza As New SqlConnection(connString)
                veza.Open()
                Using cmd As New SqlCommand("SELECT * FROM LoyaltyKupci WHERE Prodavnica = @Prodavnica AND LoyaltyKod = @Kod", veza)
                    cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                    cmd.Parameters.Add("@Kod", SqlDbType.NVarChar, 20).Value = If(kod, "").Trim().ToUpperInvariant()
                    Using r As SqlDataReader = cmd.ExecuteReader()
                        If r.Read() Then
                            Return New LoyaltyKupacKasa With {
                                .Id = Convert.ToInt32(r("ID")),
                                .Prodavnica = Convert.ToInt32(r("Prodavnica")),
                                .LoyaltyKod = Convert.ToString(r("LoyaltyKod")),
                                .Ime = If(IsDBNull(r("Ime")), "", Convert.ToString(r("Ime"))),
                                .Prezime = If(IsDBNull(r("Prezime")), "", Convert.ToString(r("Prezime"))),
                                .Aktivan = Convert.ToBoolean(r("Aktivan")),
                                .Anonimizovan = Convert.ToBoolean(r("Anonimizovan"))
                            }
                        End If
                    End Using
                End Using
            End Using
        Catch ex As Exception
            Log("DajLoyaltyKupcaLokalno: " & ex.Message)
        End Try
        Return Nothing
    End Function

    ' Stanje kupca iz lokalne baze: tokeni tekuceg perioda (racuni sa svih kasa) -> nivo i popust
    ' (isto pravilo kao na serveru). Racun bezKasa/bezBroja se ne racuna (racun na koji se kupac upravo skenira).
    Public Function IzracunajStanjeKupcaLokalno(prodavnica As Integer, kupacId As Integer, aktivan As Boolean,
                                               Optional bezKasa As Integer = 0, Optional bezBroja As Integer = 0) As LoyaltyStanjeKupca
        Dim st As New LoyaltyStanjeKupca
        Dim nivoi As New List(Of LoyaltyNivoKasa)
        Using veza As New SqlConnection(connString)
            veza.Open()
            Using cmd As New SqlCommand("DECLARE @Danas date = CAST(GETDATE() AS date);
                    DECLARE @PeriodID int, @Od date, @Do date;
                    SELECT TOP 1 @PeriodID = ID, @Od = DatumOd, @Do = DatumDo FROM LoyaltyPeriodi
                    WHERE Prodavnica = @Prodavnica AND @Danas BETWEEN DatumOd AND DatumDo;
                    SELECT CASE WHEN @PeriodID IS NULL THEN 0 ELSE 1 END AS PostojiPeriod,
                           ISNULL((SELECT SUM(Tokeni) FROM LoyaltyRacuni
                                   WHERE Prodavnica = @Prodavnica AND KupacID = @KupacID
                                     AND Datum BETWEEN @Od AND @Do
                                     AND NOT (Kasa = @BezKasa AND Broj = @BezBroja)), 0) AS Tokeni;
                    SELECT Redosled, Naziv, PragTokena, Popust FROM LoyaltyNivoi
                    WHERE PeriodID = @PeriodID AND Aktivan = 1
                      AND VaziOd = (SELECT MAX(VaziOd) FROM LoyaltyNivoi WHERE PeriodID = @PeriodID)
                    ORDER BY Redosled;", veza)
                cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                cmd.Parameters.Add("@KupacID", SqlDbType.Int).Value = kupacId
                cmd.Parameters.Add("@BezKasa", SqlDbType.Int).Value = bezKasa
                cmd.Parameters.Add("@BezBroja", SqlDbType.Int).Value = bezBroja
                Using r As SqlDataReader = cmd.ExecuteReader()
                    If r.Read() Then
                        st.PostojiPeriod = Convert.ToInt32(r("PostojiPeriod")) = 1
                        st.TokeniTekuci = Convert.ToInt32(r("Tokeni"))
                    End If
                    r.NextResult()
                    While r.Read()
                        nivoi.Add(New LoyaltyNivoKasa With {
                            .Redosled = Convert.ToInt32(r("Redosled")),
                            .Naziv = Convert.ToString(r("Naziv")),
                            .PragTokena = Convert.ToInt32(r("PragTokena")),
                            .Popust = Convert.ToDecimal(r("Popust"))
                        })
                    End While
                End Using
            End Using
        End Using

        Dim nivo As LoyaltyNivoKasa = nivoi.Where(Function(x) x.PragTokena <= st.TokeniTekuci).OrderByDescending(Function(x) x.Redosled).FirstOrDefault()
        If nivo IsNot Nothing Then
            st.Nivo = nivo.Naziv
            st.Popust = If(aktivan, nivo.Popust, 0D)
        End If
        Dim sledeci As LoyaltyNivoKasa = nivoi.Where(Function(x) x.Redosled > If(nivo Is Nothing, 0, nivo.Redosled)).OrderBy(Function(x) x.Redosled).FirstOrDefault()
        If sledeci IsNot Nothing Then
            st.SledeciNivo = sledeci.Naziv
            st.DoSledecegNivoa = Math.Max(0, sledeci.PragTokena - st.TokeniTekuci)
        End If
        Return st
    End Function

    ' Iznos racuna za tokene (zbir neobrisanih stavki) i vrsta / transakcija / fiskalizovano iz zaglavlja
    ' (Nothing / False = zaglavlje jos ne postoji)
    Public Function DajIznosRacunaZaLoyalty(prodavnica As Integer, kasa As Integer, broj As Integer,
                                           ByRef vrstaRacuna As Integer?, ByRef transakcija As Integer?,
                                           ByRef fiskalizovano As Boolean) As Decimal
        vrstaRacuna = Nothing
        transakcija = Nothing
        fiskalizovano = False
        Using veza As New SqlConnection(connString)
            veza.Open()
            Using cmd As New SqlCommand("SELECT CAST(ISNULL((SELECT SUM(Iznos) FROM FiskalniRacunStavke
                            WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj AND Brisanje = 0), 0) AS decimal(18,2)) AS Iznos,
                        (SELECT TOP 1 VrstaRacuna FROM FiskalniRacun WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj) AS VrstaRacuna,
                        (SELECT TOP 1 Transakcija FROM FiskalniRacun WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj) AS Transakcija,
                        (SELECT TOP 1 Fiskalizovano FROM FiskalniRacun WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj) AS Fiskalizovano", veza)
                cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
                cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = broj
                Using r As SqlDataReader = cmd.ExecuteReader()
                    If r.Read() Then
                        If Not IsDBNull(r("VrstaRacuna")) Then vrstaRacuna = Convert.ToInt32(r("VrstaRacuna"))
                        If Not IsDBNull(r("Transakcija")) Then transakcija = Convert.ToInt32(r("Transakcija"))
                        If Not IsDBNull(r("Fiskalizovano")) Then fiskalizovano = Convert.ToBoolean(r("Fiskalizovano"))
                        Return Math.Round(Convert.ToDecimal(r("Iznos")), 2)
                    End If
                End Using
            End Using
        End Using
        Return 0D
    End Function

    ' Kupac upisan na racun (lokalna tabela LoyaltyRacuni). Nothing = racun nema kupca.
    Public Function DajLoyaltyRacunLokalno(prodavnica As Integer, kasa As Integer, broj As Integer) As LoyaltyRacun
        Try
            Using veza As New SqlConnection(connString)
                veza.Open()
                Using cmd As New SqlCommand("SELECT lr.*, LTRIM(RTRIM(ISNULL(k.Ime, '') + ' ' + ISNULL(k.Prezime, ''))) AS KupacNaziv
                        FROM LoyaltyRacuni lr
                        LEFT JOIN LoyaltyKupci k ON k.ID = lr.KupacID
                        WHERE lr.Prodavnica = @Prodavnica AND lr.Kasa = @Kasa AND lr.Broj = @Broj", veza)
                    cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                    cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
                    cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = broj
                    Using r As SqlDataReader = cmd.ExecuteReader()
                        If r.Read() Then
                            Return New LoyaltyRacun With {
                                .Prodavnica = Convert.ToInt32(r("Prodavnica")),
                                .Kasa = Convert.ToInt32(r("Kasa")),
                                .Broj = Convert.ToInt32(r("Broj")),
                                .KupacId = Convert.ToInt32(r("KupacID")),
                                .LoyaltyKod = Convert.ToString(r("LoyaltyKod")),
                                .KupacNaziv = Convert.ToString(r("KupacNaziv")),
                                .LoyaltyNivo = If(IsDBNull(r("LoyaltyNivo")), Nothing, Convert.ToString(r("LoyaltyNivo"))),
                                .LoyaltyPopust = If(IsDBNull(r("LoyaltyPopust")), CType(Nothing, Decimal?), Convert.ToDecimal(r("LoyaltyPopust"))),
                                .Datum = If(IsDBNull(r("Datum")), CType(Nothing, Date?), Convert.ToDateTime(r("Datum"))),
                                .Transakcija = Convert.ToInt32(r("Transakcija")),
                                .Iznos = Convert.ToDecimal(r("Iznos")),
                                .Tokeni = Convert.ToInt32(r("Tokeni")),
                                .Kasir = If(IsDBNull(r("Kasir")), CType(Nothing, Integer?), Convert.ToInt32(r("Kasir")))
                            }
                        End If
                    End Using
                End Using
            End Using
        Catch ex As Exception
            Log("DajLoyaltyRacunLokalno: " & ex.Message)
        End Try
        Return Nothing
    End Function

    ' Upis kupca na racun u lokalnu bazu (zamenjuje prethodnog kupca na tom racunu)
    Public Sub SnimiLoyaltyRacunLokalno(lr As LoyaltyRacun)
        Using veza As New SqlConnection(connString)
            veza.Open()
            UpisiLoyaltyRacun(lr, veza, Nothing)
        End Using
    End Sub

    ' Server je primio racun: Bekap = 1, ali samo ako se red u medjuvremenu nije menjao
    ' (novija izmena je u redu za slanje i ostaje Bekap = 0 dok i ona ne stigne)
    Public Sub OznaciLoyaltyRacunPoslat(lr As LoyaltyRacun)
        Try
            Using veza As New SqlConnection(connString)
                veza.Open()
                Using cmd As New SqlCommand("UPDATE LoyaltyRacuni SET Bekap = 1
                        WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj AND KupacID = @KupacID AND LoyaltyKod = @LoyaltyKod
                          AND Transakcija = @Transakcija AND Iznos = @Iznos AND Tokeni = @Tokeni", veza)
                    cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = lr.Prodavnica
                    cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = lr.Kasa
                    cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = lr.Broj
                    cmd.Parameters.Add("@KupacID", SqlDbType.Int).Value = lr.KupacId
                    cmd.Parameters.Add("@LoyaltyKod", SqlDbType.NVarChar, 20).Value = DbVrednost(lr.LoyaltyKod)
                    cmd.Parameters.Add("@Transakcija", SqlDbType.Int).Value = If(lr.Transakcija = 2, 2, 1)
                    cmd.Parameters.Add(New SqlParameter("@Iznos", SqlDbType.Decimal) With {.Precision = 18, .Scale = 2, .Value = lr.Iznos})
                    cmd.Parameters.Add("@Tokeni", SqlDbType.Int).Value = lr.Tokeni
                    cmd.ExecuteNonQuery()
                End Using
            End Using
        Catch ex As Exception
            Log("OznaciLoyaltyRacunPoslat: " & ex.Message)
        End Try
    End Sub

    ' Kupac uklonjen sa racuna: pamti se u LoyaltyRacuniBrisanja dok server ne primi brisanje.
    ' Vraca poruku za ApiSender (i kad pamcenje ne uspe - tada BrisanjeId = 0 i salje se samo iz memorije).
    Public Function NapraviBrisanjeLoyaltyRacuna(prodavnica As Integer, kasa As Integer, broj As Integer, kod As String) As LoyaltyRacun
        Dim b As New LoyaltyRacun With {.Prodavnica = prodavnica, .Kasa = kasa, .Broj = broj, .LoyaltyKod = kod, .Brisanje = True}
        Try
            Using veza As New SqlConnection(connString)
                veza.Open()
                Using cmd As New SqlCommand("INSERT INTO LoyaltyRacuniBrisanja (Prodavnica, Kasa, Broj, LoyaltyKod)
                        OUTPUT inserted.ID VALUES (@Prodavnica, @Kasa, @Broj, @LoyaltyKod)", veza)
                    cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                    cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
                    cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = broj
                    cmd.Parameters.Add("@LoyaltyKod", SqlDbType.NVarChar, 20).Value = DbVrednost(kod)
                    b.BrisanjeId = Convert.ToInt32(cmd.ExecuteScalar())
                End Using
            End Using
        Catch ex As Exception
            Log("NapraviBrisanjeLoyaltyRacuna: " & ex.Message)
        End Try
        Return b
    End Function

    Public Sub OznaciBrisanjeLoyaltyRacunaPoslato(id As Integer)
        If id <= 0 Then Exit Sub
        Try
            Using veza As New SqlConnection(connString)
                veza.Open()
                Using cmd As New SqlCommand("DELETE FROM LoyaltyRacuniBrisanja WHERE ID = @ID", veza)
                    cmd.Parameters.Add("@ID", SqlDbType.Int).Value = id
                    cmd.ExecuteNonQuery()
                End Using
            End Using
        Catch ex As Exception
            Log("OznaciBrisanjeLoyaltyRacunaPoslato: " & ex.Message)
        End Try
    End Sub

    ' Uklanjanja kupaca sa racuna ove kase koja server jos nije primio
    Public Function DajNeposlataBrisanjaLoyaltyRacuna(prodavnica As Integer, kasa As Integer) As List(Of LoyaltyRacun)
        Dim lista As New List(Of LoyaltyRacun)
        Try
            Using veza As New SqlConnection(connString)
                veza.Open()
                Using cmd As New SqlCommand("SELECT ID, Prodavnica, Kasa, Broj, LoyaltyKod FROM LoyaltyRacuniBrisanja
                        WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa ORDER BY ID", veza)
                    cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                    cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
                    Using r As SqlDataReader = cmd.ExecuteReader()
                        While r.Read()
                            lista.Add(New LoyaltyRacun With {
                                .BrisanjeId = Convert.ToInt32(r("ID")),
                                .Prodavnica = Convert.ToInt32(r("Prodavnica")),
                                .Kasa = Convert.ToInt32(r("Kasa")),
                                .Broj = Convert.ToInt32(r("Broj")),
                                .LoyaltyKod = If(IsDBNull(r("LoyaltyKod")), Nothing, Convert.ToString(r("LoyaltyKod"))),
                                .Brisanje = True
                            })
                        End While
                    End Using
                End Using
            End Using
        Catch ex As Exception
            Log("DajNeposlataBrisanjaLoyaltyRacuna: " & ex.Message)
        End Try
        Return lista
    End Function

    ' Racuni sa kupcem ove kase koje server jos nije primio (kasa ugasena pre slanja / server nije bio dostupan)
    ' Tokene donose samo fiskalizovani racuni: racuni ove kase sa kupcem koji nisu fiskalizovani, a imaju tokene
    ' (upisani pre ovog pravila), dobijaju 0 tokena i Bekap = 0 - salju se ponovo serveru (pa centrali i drugim kasama).
    ' Vraca broj izmenjenih racuna.
    Public Function PonistiTokeneNefiskalizovanih(prodavnica As Integer, kasa As Integer) As Integer
        Try
            Using veza As New SqlConnection(connString)
                veza.Open()
                Using cmd As New SqlCommand("UPDATE lr SET Tokeni = 0, Bekap = 0
                        FROM LoyaltyRacuni lr
                        INNER JOIN FiskalniRacun f ON f.Prodavnica = lr.Prodavnica AND f.Kasa = lr.Kasa AND f.Broj = lr.Broj
                        WHERE lr.Prodavnica = @Prodavnica AND lr.Kasa = @Kasa AND lr.Tokeni <> 0 AND ISNULL(f.Fiskalizovano, 0) = 0", veza)
                    cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                    cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
                    Return cmd.ExecuteNonQuery()
                End Using
            End Using
        Catch ex As Exception
            Log("PonistiTokeneNefiskalizovanih: " & ex.Message)
        End Try
        Return 0
    End Function

    Public Function DajNeposlateLoyaltyRacune(prodavnica As Integer, kasa As Integer) As List(Of LoyaltyRacun)
        Dim lista As New List(Of LoyaltyRacun)
        Dim brojevi As New List(Of Integer)
        Try
            Using veza As New SqlConnection(connString)
                veza.Open()
                Using cmd As New SqlCommand("SELECT Broj FROM LoyaltyRacuni WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Bekap = 0 ORDER BY Broj", veza)
                    cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                    cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
                    Using r As SqlDataReader = cmd.ExecuteReader()
                        While r.Read()
                            brojevi.Add(Convert.ToInt32(r("Broj")))
                        End While
                    End Using
                End Using
            End Using
        Catch ex As Exception
            Log("DajNeposlateLoyaltyRacune: " & ex.Message)
        End Try
        For Each b As Integer In brojevi
            Dim lr As LoyaltyRacun = DajLoyaltyRacunLokalno(prodavnica, kasa, b)
            If lr IsNot Nothing Then lista.Add(lr)
        Next
        Return lista
    End Function

    ' Da li u lokalnoj bazi postoji zaglavlje racuna (snima se tek kada racun dobije prvu stavku)
    Public Function PostojiZaglavljeRacuna(prodavnica As Integer, kasa As Integer, broj As Integer) As Boolean
        Try
            Using veza As New SqlConnection(connString)
                veza.Open()
                Using cmd As New SqlCommand("SELECT COUNT(*) FROM FiskalniRacun WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj", veza)
                    cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                    cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
                    cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = broj
                    Return Convert.ToInt32(cmd.ExecuteScalar()) > 0
                End Using
            End Using
        Catch ex As Exception
            Log("PostojiZaglavljeRacuna: " & ex.Message)
            Return True   ' u slucaju greske ne brisati kupca
        End Try
    End Function

    ' Racuni kupca u tekucem periodu, sa svih kasa (lokalna baza - radi i bez servera), najnoviji prvi.
    ' periodOd / periodDo = Nothing: danas nije ni u jednom obracunskom periodu (lista je prazna).
    Public Function DajKupovineKupcaLokalno(prodavnica As Integer, kupacId As Integer,
                                           ByRef periodOd As Date?, ByRef periodDo As Date?) As List(Of LoyaltyKupovinaKasa)
        Dim lista As New List(Of LoyaltyKupovinaKasa)
        periodOd = Nothing
        periodDo = Nothing
        Using veza As New SqlConnection(connString)
            veza.Open()
            Using cmd As New SqlCommand("DECLARE @Od date, @Do date;
                    SELECT TOP 1 @Od = DatumOd, @Do = DatumDo FROM LoyaltyPeriodi
                    WHERE Prodavnica = @Prodavnica AND CAST(GETDATE() AS date) BETWEEN DatumOd AND DatumDo;
                    SELECT @Od AS PeriodOd, @Do AS PeriodDo;
                    SELECT lr.Datum, lr.Kasa, lr.Broj, lr.Transakcija, lr.Iznos, lr.Tokeni, lr.LoyaltyNivo, lr.LoyaltyPopust, lr.Kasir,
                           (SELECT TOP 1 sk.Ime FROM SifarnikKasira sk WHERE sk.Prodavnica = lr.Prodavnica AND sk.Sifra = lr.Kasir) AS KasirIme
                    FROM LoyaltyRacuni lr
                    WHERE lr.Prodavnica = @Prodavnica AND lr.KupacID = @KupacID AND lr.Datum BETWEEN @Od AND @Do
                    ORDER BY lr.Datum DESC, lr.Kasa, lr.Broj DESC;", veza)
                cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                cmd.Parameters.Add("@KupacID", SqlDbType.Int).Value = kupacId
                Using r As SqlDataReader = cmd.ExecuteReader()
                    If r.Read() Then
                        If Not IsDBNull(r("PeriodOd")) Then periodOd = Convert.ToDateTime(r("PeriodOd"))
                        If Not IsDBNull(r("PeriodDo")) Then periodDo = Convert.ToDateTime(r("PeriodDo"))
                    End If
                    r.NextResult()
                    While r.Read()
                        Dim kasir As String = ""
                        If Not IsDBNull(r("KasirIme")) Then
                            kasir = Convert.ToString(r("KasirIme"))
                        ElseIf Not IsDBNull(r("Kasir")) AndAlso Convert.ToInt32(r("Kasir")) <> 0 Then
                            kasir = Convert.ToString(r("Kasir"))
                        End If
                        lista.Add(New LoyaltyKupovinaKasa With {
                            .Datum = If(IsDBNull(r("Datum")), CType(Nothing, Date?), Convert.ToDateTime(r("Datum"))),
                            .Kasa = Convert.ToInt32(r("Kasa")),
                            .Broj = Convert.ToInt32(r("Broj")),
                            .Transakcija = Convert.ToInt32(r("Transakcija")),
                            .Iznos = Convert.ToDecimal(r("Iznos")),
                            .Tokeni = Convert.ToInt32(r("Tokeni")),
                            .LoyaltyNivo = If(IsDBNull(r("LoyaltyNivo")), Nothing, Convert.ToString(r("LoyaltyNivo"))),
                            .LoyaltyPopust = If(IsDBNull(r("LoyaltyPopust")), CType(Nothing, Decimal?), Convert.ToDecimal(r("LoyaltyPopust"))),
                            .Kasir = kasir
                        })
                    End While
                End Using
            End Using
        End Using
        Return lista
    End Function

    ' Kupac uklonjen sa racuna: red se brise (i na serveru)
    Public Sub ObrisiLoyaltyRacunLokalno(prodavnica As Integer, kasa As Integer, broj As Integer)
        Using veza As New SqlConnection(connString)
            veza.Open()
            Using cmd As New SqlCommand("DELETE FROM LoyaltyRacuni WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj", veza)
                cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
                cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = broj
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub
#End Region

#Region "Popusti artikala (fiksni popust)"
    ' Cita kolonu IzvorRabata iz stavke; ako kolona ne postoji ili je prazna vraca "Bez popusta".
    ' Stare brojcane vrednosti (0 / 1) prevodi u tekst.
    Public Function CitajIzvorRabata(reader As IDataRecord) As String
        For i As Integer = 0 To reader.FieldCount - 1
            If String.Equals(reader.GetName(i), "IzvorRabata", StringComparison.OrdinalIgnoreCase) Then
                If reader.IsDBNull(i) Then Return FiskalniRacunStavka.IzvorRabataBezPopusta
                Dim v As String = Convert.ToString(reader.GetValue(i)).Trim()
                If v = "" OrElse v = "0" Then Return FiskalniRacunStavka.IzvorRabataBezPopusta
                If v = "1" Then Return FiskalniRacunStavka.IzvorRabataAkcija
                Return v
            End If
        Next
        Return FiskalniRacunStavka.IzvorRabataBezPopusta
    End Function

    ' Aktivan fiksni popust za artikal iz lokalne baze kase:
    ' Aktivan = 1 i Aktivacija <= sada. Ako ga nema (ili baza nije dostupna) vraca Nothing.
    Public Function DajAktivanPopust(prodavnica As Integer, sifraArtikla As Integer) As ArtikalPopust
        Try
            Using veza As New SqlConnection(connString)
                veza.Open()
                Using cmd As New SqlCommand("SELECT TOP 1 Prodavnica, SifraArtikla, Cena, Rabat, ProdajnaCena, Aktivacija, Aktivan
                        FROM ArtikliPopust
                        WHERE Prodavnica = @Prodavnica AND SifraArtikla = @SifraArtikla
                          AND Aktivan = 1 AND Aktivacija IS NOT NULL AND Aktivacija <= GETDATE()
                          AND Cena > 0 AND Rabat > 0 AND ProdajnaCena > 0", veza)
                    cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                    cmd.Parameters.Add("@SifraArtikla", SqlDbType.Int).Value = sifraArtikla
                    Using r As SqlDataReader = cmd.ExecuteReader()
                        If r.Read() Then
                            Return New ArtikalPopust With {
                                .Prodavnica = Convert.ToInt32(r("Prodavnica")),
                                .SifraArtikla = Convert.ToInt32(r("SifraArtikla")),
                                .Cena = Convert.ToDecimal(r("Cena")),
                                .Rabat = Convert.ToDecimal(r("Rabat")),
                                .ProdajnaCena = Convert.ToDecimal(r("ProdajnaCena")),
                                .Aktivacija = Convert.ToDateTime(r("Aktivacija")),
                                .Aktivan = True
                            }
                        End If
                    End Using
                End Using
            End Using
        Catch ex As Exception
            Log("DajAktivanPopust: " & ex.Message)
        End Try
        Return Nothing
    End Function

    ' Popusti koje ova kasa jos nije preuzela (novi, izmenjeni, ukljuceni ili iskljuceni)
    Public Async Function DajNovePopusteZaKasu(prodavnica As Integer, kasa As Integer) As Task(Of List(Of ArtikalPopust))
        Dim lp As New List(Of ArtikalPopust)

        Dim response As HttpResponseMessage = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajnovepopustezakasu/" & prodavnica & "/" & kasa)
        If Not response.IsSuccessStatusCode Then
            Throw New Exception($"Greška servera: {response.StatusCode}")
        End If
        Dim content As String = Await response.Content.ReadAsStringAsync()
        lp = JsonConvert.DeserializeObject(Of List(Of ArtikalPopust))(content)

        Return If(lp, New List(Of ArtikalPopust))
    End Function

    ' Potvrda API-ju da je kasa upisala popuste u svoju bazu
    Public Async Function PotvrdaPopustaZaKasu(popusti As List(Of ArtikalPopust), prodavnica As Integer, kasa As Integer) As Task(Of Response)
        Dim url As String = KonekcijaAPI & "/api/potvrdapopustazakasu/" & prodavnica & "/" & kasa
        Dim resp As New Response

        Dim jsonPayload As String = JsonConvert.SerializeObject(popusti)
        Dim content As New StringContent(jsonPayload, Encoding.UTF8, "application/json")
        Dim response As HttpResponseMessage = Await httpClient.PostAsync(url, content)

        If response.IsSuccessStatusCode Then
            Dim responseBody As String = Await response.Content.ReadAsStringAsync()
            JsonConvert.PopulateObject(responseBody, resp)
        Else
            resp.Status = "Error"
            resp.Message = response.ReasonPhrase
        End If

        Return resp
    End Function

    ' Upis popusta u lokalnu bazu kase (izmena ako postoji, inace novi zapis)
    Public Sub SnimiPopustLokalno(ap As ArtikalPopust)
        Using veza As New SqlConnection(connString)
            veza.Open()
            ' lokalna tabela na kasi: VremeSinhronizacije = vreme preuzimanja
            Using cmd As New SqlCommand("UPDATE ArtikliPopust SET Cena = @Cena, Rabat = @Rabat, ProdajnaCena = @ProdajnaCena,
                        Aktivacija = @Aktivacija, Aktivan = @Aktivan, VremeSinhronizacije = GETDATE()
                    WHERE Prodavnica = @Prodavnica AND SifraArtikla = @SifraArtikla;
                    IF @@ROWCOUNT = 0
                        INSERT INTO ArtikliPopust (Prodavnica, SifraArtikla, Cena, Rabat, ProdajnaCena, Aktivacija, Aktivan, VremeSinhronizacije)
                        VALUES (@Prodavnica, @SifraArtikla, @Cena, @Rabat, @ProdajnaCena, @Aktivacija, @Aktivan, GETDATE());", veza)
                cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = ap.Prodavnica
                cmd.Parameters.Add("@SifraArtikla", SqlDbType.Int).Value = ap.SifraArtikla
                cmd.Parameters.Add(New SqlParameter("@Cena", SqlDbType.Decimal) With {.Precision = 10, .Scale = 2, .Value = ap.Cena})
                cmd.Parameters.Add(New SqlParameter("@Rabat", SqlDbType.Decimal) With {.Precision = 10, .Scale = 2, .Value = ap.Rabat})
                cmd.Parameters.Add(New SqlParameter("@ProdajnaCena", SqlDbType.Decimal) With {.Precision = 10, .Scale = 2, .Value = ap.ProdajnaCena})
                cmd.Parameters.Add("@Aktivacija", SqlDbType.DateTime).Value = If(ap.Aktivacija.HasValue, CObj(ap.Aktivacija.Value), DBNull.Value)
                cmd.Parameters.Add("@Aktivan", SqlDbType.Bit).Value = ap.Aktivan
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub
#End Region

    Public Async Function DajNoveKasire() As Task(Of List(Of Kasir))
        Dim url As String = KonekcijaAPI & "/api/dajnovekasirezakasu/" & PrijavljenaProdavnica & "/" & PrijavljenaKasaSifra
        Dim resp As New List(Of Kasir)
        Dim response As HttpResponseMessage

        Try
            response = Await httpClient.GetAsync(url)
            Dim content As String = Await response.Content.ReadAsStringAsync()
            JsonConvert.PopulateObject(content, resp)
        Catch ex As Exception
            Console.WriteLine(ex.Message)
        End Try

        Return resp
    End Function

    ' Pri prijavi: lozinka kasira nije nadjena u lokalnoj bazi - mozda je kasir upravo unet u Prodavnici,
    ' a kasa ga jos nije preuzela (kase ga preuzimaju tek posle prijave). Preuzima nove kasire bez prikaza
    ' na ekranu; kratko cekanje, da prijava ne visi ako API nije dostupan. Vraca broj upisanih kasira.
    Public Async Function PreuzmiNoveKasireZaPrijavu() As Task(Of Integer)
        Dim upisano As Integer = 0
        Try
            Dim lista As New List(Of Kasir)
            Using klijent As New HttpClient With {.Timeout = TimeSpan.FromSeconds(4)}
                Dim url As String = KonekcijaAPI & "/api/dajnovekasirezakasu/" & PrijavljenaProdavnica & "/" & PrijavljenaKasaSifra
                Dim content As String = Await klijent.GetStringAsync(url)
                JsonConvert.PopulateObject(content, lista)
            End Using
            For Each k As Kasir In lista
                If SnimiKasira(k).Status = "OK" Then
                    upisano += 1
                    Await PotvrdaKasiraZaKasu(PrijavljenaProdavnica, PrijavljenaKasaSifra, k.Sifra)
                End If
            Next
        Catch ex As Exception
            Console.WriteLine("PreuzmiNoveKasireZaPrijavu: " & ex.Message)
        End Try
        Return upisano
    End Function

    Public Async Function PotvrdaKasiraZaKasu(nprodavnica As Long, kasa As Integer, kasir As Integer) As Task(Of Response)
        Dim url As String = KonekcijaAPI & "/api/potvrdakasirazakasu/" & nprodavnica & "/" & kasa & "/" & kasir
        Dim resp As New Response

        Dim response As HttpResponseMessage

        Try
            response = Await httpClient.GetAsync(url)
            Dim content As String = Await response.Content.ReadAsStringAsync()
            JsonConvert.PopulateObject(content, resp)
        Catch ex As Exception
            Console.WriteLine(ex.Message)
        End Try

        Return resp
    End Function

    Public Function SnimiKasira(nkasir As Kasir) As Response
        Dim resp As New Response
        resp.Status = "OK"
        resp.Message = "Kasir uspešno snimljen."

        ' Kasir se identifikuje po (Prodavnica, Sifra): postojeci red(ovi) se brisu i upisuje se aktuelno stanje
        ' sa servera, tako da promena imena/lozinke ne ostavlja stari aktivan red, a ponovljeno slanje ne pravi duplikat.
        ' Parametri umesto spajanja teksta - ime sa apostrofom (npr. D'Angelo) vise ne obara upis.
        Try
            Veza.Open()

            Using tran As SqlTransaction = Veza.BeginTransaction()
                Using cmdDel As New SqlCommand("DELETE FROM SifarnikKasira WHERE Prodavnica = @Prodavnica AND Sifra = @Sifra", Veza, tran)
                    cmdDel.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = nkasir.Prodavnica
                    cmdDel.Parameters.Add("@Sifra", SqlDbType.Int).Value = nkasir.Sifra
                    cmdDel.ExecuteNonQuery()
                End Using

                Using cmdIns As New SqlCommand("INSERT INTO SifarnikKasira (Prodavnica, Sifra, Ime, Lozinka, Pasivan)
                        VALUES (@Prodavnica, @Sifra, @Ime, @Lozinka, @Pasivan)", Veza, tran)
                    cmdIns.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = nkasir.Prodavnica
                    cmdIns.Parameters.Add("@Sifra", SqlDbType.Int).Value = nkasir.Sifra
                    cmdIns.Parameters.Add("@Ime", SqlDbType.NVarChar, 100).Value = If(nkasir.Ime, "")
                    cmdIns.Parameters.Add("@Lozinka", SqlDbType.NVarChar, 20).Value = If(nkasir.Lozinka, "")
                    cmdIns.Parameters.Add("@Pasivan", SqlDbType.Bit).Value = nkasir.Pasivan
                    cmdIns.ExecuteNonQuery()
                End Using

                tran.Commit()
            End Using

        Catch e As Exception
            resp.Status = "Error"
            resp.Message = e.Message
        Finally
            If Veza.State = ConnectionState.Open Then Veza.Close()
        End Try

        Return resp
    End Function
#End Region


#Region "DajFRacun"
    'Public Function DajFRacuneZaPeriod(prodavnica As Integer, kasa As Integer, datumod As String, datumdo As String) As List(Of FiskalniRacun)
    '    Dim lp As List(Of FiskalniRacun) = New List(Of FiskalniRacun)()

    '    Try
    '        Veza.Open()
    '        Dim reader, reader2 As SqlDataReader
    '        Dim command As New SqlCommand
    '        Dim cmds As New SqlCommand

    '        command = New SqlCommand("Select * From FiskalniRacun WHERE Prodavnica = " & prodavnica & " And Kasa = " & kasa & " 
    '                                    AND Datum BETWEEN '" & datumod & "' AND '" & datumdo & "' ORDER BY Datum", Veza)
    '        reader = command.ExecuteReader()
    '        Dim UkupanIznos As Double = 0
    '        If reader.HasRows Then
    '            While reader.Read()
    '                Dim fr As FiskalniRacun = New FiskalniRacun With {
    '                                .Prodavnica = Convert.ToInt32(reader("Prodavnica")),
    '                                .Kasa = Convert.ToInt32(reader("Kasa")),
    '                                .Broj = Convert.ToInt32(reader("Broj")),
    '                                .Datum = reader("Datum").ToString(),
    '                                .VrstaRacuna = Convert.ToInt32(reader("VrstaRacuna")),
    '                                .Transakcija = Convert.ToInt32(reader("Transakcija")),
    '                                .ReferentniDokument = reader("ReferentniDokument").ToString(),
    '                                .ReferentnoVreme = reader("ReferentnoVreme").ToString(),
    '                                .VrstaIdentifikacije = Convert.ToInt32(reader("VrstaIdentifikacije")),
    '                                .Identifikacija = reader("Identifikacija").ToString(),
    '                                .VremeFiskalizacije = reader("VremeFiskalizacije").ToString(),
    '                                .Fiskalizovano = Convert.ToBoolean(reader("Fiskalizovano"))
    '                            }
    '                cmds = New SqlCommand("SELECT * FROM FiskalniRacunStavke WHERE Prodavnica = " & fr.Prodavnica & " AND Kasa = " & fr.Kasa & " 
    '                                    AND Broj = " & fr.Broj & " AND Brisanje = 0", Veza)

    '                reader2 = cmds.ExecuteReader()
    '                UkupanIznos = 0
    '                If reader2.HasRows Then
    '                    While reader2.Read()
    '                        Dim stavka As FiskalniRacunStavka = New FiskalniRacunStavka With {
    '                                        .Prodavnica = Convert.ToInt32(reader2("Prodavnica")),
    '                                        .Kasa = Convert.ToInt32(reader2("Kasa")),
    '                                        .Broj = Convert.ToInt32(reader2("Broj")),
    '                                        .SifraArtikla = Convert.ToInt32(reader2("SifraArtikla")),
    '                                        .NazivArtikla = reader2("NazivArtikla").ToString(),
    '                                        .JedinicaMere = reader2("JedinicaMere").ToString(),
    '                                        .PDVTarifa = Convert.ToInt32(reader2("PDVTarifa")),
    '                                        .Cena = Convert.ToSingle(reader2("Cena")),
    '                                        .Kolicina = Convert.ToSingle(reader2("Kolicina")),
    '                                        .Rabat = Convert.ToSingle(reader2("Rabat")),
    '                                        .ProdajnaCena = Convert.ToSingle(reader2("ProdajnaCena")),
    '                                        .Iznos = Convert.ToSingle(reader2("Iznos")),
    '                                        .VremeUnosa = reader2("VremeUnosa").ToString(),
    '                                        .Brisanje = Convert.ToBoolean(reader2("Brisanje"))}


    '                        UkupanIznos += Convert.ToSingle(reader2("Iznos"))
    '                        fr.Stavke.Add(stavka)
    '                    End While
    '                End If

    '                reader2.Close()
    '                fr.Iznos = UkupanIznos
    '                lp.Add(fr)
    '            End While
    '        End If

    '    Catch ex As SqlException
    '        Console.WriteLine($"Error fetching articles: {ex.Message}")
    '    Catch ex As Exception
    '        Console.WriteLine($"Error fetching articles: {ex.Message}")
    '    Finally
    '        Veza.Close()
    '    End Try

    '    Return lp
    'End Function
    Public Function DajFRacuneZaPeriod(prodavnica As Integer, kasa As Integer, datumOd As Date, datumDo As Date) As List(Of FiskalniRacun)
        Dim lp As New List(Of FiskalniRacun)()

        Try
            Using cmd As New SqlCommand("
            SELECT * 
            FROM FiskalniRacun 
            WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa 
              AND Datum BETWEEN @DatumOd AND @DatumDo
            ORDER BY Datum", Veza)

                cmd.Parameters.AddWithValue("@Prodavnica", prodavnica)
                cmd.Parameters.AddWithValue("@Kasa", kasa)
                cmd.Parameters.AddWithValue("@DatumOd", datumOd)
                cmd.Parameters.AddWithValue("@DatumDo", datumDo)

                Veza.Open()
                Using reader As SqlDataReader = cmd.ExecuteReader()
                    While reader.Read()
                        Dim fr As New FiskalniRacun With {
                        .Prodavnica = Convert.ToInt32(reader("Prodavnica")),
                        .Kasa = Convert.ToInt32(reader("Kasa")),
                        .Broj = Convert.ToInt32(reader("Broj")),
                        .Datum = reader("Datum").ToString(),
                        .VrstaRacuna = Convert.ToInt32(reader("VrstaRacuna")),
                        .Transakcija = Convert.ToInt32(reader("Transakcija")),
                        .ReferentniDokument = reader("ReferentniDokument").ToString(),
                        .ReferentnoVreme = reader("ReferentnoVreme").ToString(),
                        .VrstaIdentifikacije = Convert.ToInt32(reader("VrstaIdentifikacije")),
                        .Identifikacija = reader("Identifikacija").ToString(),
                        .VremeFiskalizacije = reader("VremeFiskalizacije").ToString(),
                        .Fiskalizovano = Convert.ToBoolean(reader("Fiskalizovano")),
                        .Stavke = New List(Of FiskalniRacunStavka)(),
                        .Kasir = Convert.ToInt32(reader("Kasir"))
                    }

                        ' Dohvati stavke za ovaj racun
                        Using cmdStavke As New SqlCommand("
                        SELECT * 
                        FROM FiskalniRacunStavke 
                        WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj 
                          AND Brisanje = 0", Veza)

                            cmdStavke.Parameters.AddWithValue("@Prodavnica", fr.Prodavnica)
                            cmdStavke.Parameters.AddWithValue("@Kasa", fr.Kasa)
                            cmdStavke.Parameters.AddWithValue("@Broj", fr.Broj)

                            ' ⚠ Važno: Potrebno je omogućiti MultipleActiveResultSets (MARS) u connection string-u
                            Using readerStavke As SqlDataReader = cmdStavke.ExecuteReader()
                                Dim UkupanIznos As Double = 0
                                While readerStavke.Read()
                                    Dim stavka As New FiskalniRacunStavka With {
                                    .Prodavnica = Convert.ToInt32(readerStavke("Prodavnica")),
                                    .Kasa = Convert.ToInt32(readerStavke("Kasa")),
                                    .Broj = Convert.ToInt32(readerStavke("Broj")),
                                    .SifraArtikla = Convert.ToInt32(readerStavke("SifraArtikla")),
                                    .NazivArtikla = readerStavke("NazivArtikla").ToString(),
                                    .JedinicaMere = readerStavke("JedinicaMere").ToString(),
                                    .PDVTarifa = Convert.ToInt32(readerStavke("PDVTarifa")),
                                    .Cena = Convert.ToSingle(readerStavke("Cena")),
                                    .Kolicina = Convert.ToSingle(readerStavke("Kolicina")),
                                    .Rabat = Convert.ToSingle(readerStavke("Rabat")),
                                    .ProdajnaCena = Convert.ToSingle(readerStavke("ProdajnaCena")),
                                    .Iznos = Convert.ToSingle(readerStavke("Iznos")),
                                    .VremeUnosa = readerStavke("VremeUnosa").ToString(),
                                    .Brisanje = Convert.ToBoolean(readerStavke("Brisanje")), .IzvorRabata = CitajIzvorRabata(readerStavke)
                                }
                                    UkupanIznos += stavka.Iznos
                                    fr.Stavke.Add(stavka)
                                End While
                                fr.Iznos = UkupanIznos
                            End Using
                        End Using

                        lp.Add(fr)
                    End While
                End Using
            End Using

        Catch ex As SqlException
            Console.WriteLine($"SQL greška: {ex.Message}")
        Catch ex As Exception
            Console.WriteLine($"Greška: {ex.Message}")
        Finally
            If Veza.State = ConnectionState.Open Then Veza.Close()
        End Try

        Return lp
    End Function

    Public Function DajFRacunZaBroj(prodavnica As Integer, kasa As Integer, broj As Integer) As FiskalniRacun
        Dim lp As FiskalniRacun = New FiskalniRacun

        Try
            Veza.Open()
            Using command As SqlCommand = New SqlCommand("SELECT * From FiskalniRacun WHERE Prodavnica = " & prodavnica & " 
                                                            AND Kasa = " & kasa & " AND Broj = " & broj, Veza)
                Using reader As SqlDataReader = command.ExecuteReader()
                    Dim UkupanIznos As Double = 0
                    'If reader.HasRows = False Then
                    '    lp.Broj = -1
                    'End If
                    While reader.Read()
                        Dim fr As FiskalniRacun = New FiskalniRacun With {
                                .Prodavnica = Convert.ToInt32(reader("Prodavnica")),
                                .Kasa = Convert.ToInt32(reader("Kasa")),
                                .Broj = Convert.ToInt32(reader("Broj")),
                                .Datum = Convert.ToDateTime(reader("Datum")).ToString("yyyy-MM-dd"),
                                .VrstaRacuna = Convert.ToInt32(reader("VrstaRacuna")),
                                .Transakcija = Convert.ToInt32(reader("Transakcija")),
                                .ReferentniDokument = reader("ReferentniDokument").ToString(),
                                .ReferentnoVreme = reader("ReferentnoVreme").ToString(),
                                .VrstaIdentifikacije = Convert.ToInt32(reader("VrstaIdentifikacije")),
                                .Identifikacija = reader("Identifikacija").ToString(),
                                .VremeFiskalizacije = Convert.ToDateTime(reader("VremeFiskalizacije")).ToString("HH:mm"),
                                .Fiskalizovano = Convert.ToBoolean(reader("Fiskalizovano")),
                                .Kasir = Convert.ToInt32(reader("Kasir"))
                            }
                        Dim cmds As SqlCommand = New SqlCommand("SELECT * FROM FiskalniRacunStavke WHERE Prodavnica = " & fr.Prodavnica & " 
                                                                AND Kasa = " & fr.Kasa & " AND Broj = " & fr.Broj & " AND Brisanje = 0", Veza)
                        Dim reader2 As SqlDataReader = cmds.ExecuteReader()
                        UkupanIznos = 0
                        While reader2.Read()
                            Dim stavka As FiskalniRacunStavka = New FiskalniRacunStavka With {
                                    .Prodavnica = Convert.ToInt32(reader2("Prodavnica")),
                                    .Kasa = Convert.ToInt32(reader2("Kasa")),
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
                                    .VremeUnosa = Convert.ToDateTime(reader2("VremeUnosa")).ToString("HH:mm"),
                                    .Brisanje = Convert.ToBoolean(reader2("Brisanje")), .IzvorRabata = CitajIzvorRabata(reader2)
                                }
                            UkupanIznos += Convert.ToSingle(reader2("Iznos"))
                            fr.Stavke.Add(stavka)
                        End While
                        fr.Iznos = UkupanIznos
                        lp = fr
                    End While
                End Using
            End Using

        Catch ex As SqlException
            Console.WriteLine($"Error fetching DajFRacunZaBroj: {ex.Message}")
            Veza.Close()
        Catch ex As Exception
            Console.WriteLine($"Error fetching DajFRacunZaBroj: {ex.Message}")
            Veza.Close()
        Finally
            Veza.Close()
        End Try

        Return lp
    End Function
    'Public Function DajFRacunNoviBroj(prodavnica As Integer, kasa As Integer) As Response
    '    Dim lp As Response = New Response

    '    Try
    '        Dim reader As SqlDataReader
    '        Veza.Open()
    '        Dim cmd As SqlCommand = New SqlCommand("SELECT MAX(Broj) AS Poslednji FROM FiskalniRacun WHERE Prodavnica = " & prodavnica & " 
    '                                                AND Kasa = " & kasa, Veza)
    '        reader = cmd.ExecuteReader()
    '        Dim NoviBroj As Integer = 1

    '        If reader.HasRows Then
    '            While reader.Read()
    '                Dim test As Integer
    '                If Integer.TryParse(reader(CStr("Poslednji")).ToString(), test) Then NoviBroj = Convert.ToInt32(reader(CStr("Poslednji")).ToString()) + 1
    '            End While
    '        End If

    '        lp.Message = NoviBroj.ToString()
    '    Catch e As SqlException
    '        lp.Status = "Error"
    '        lp.Message = e.Message
    '    Catch ex As Exception
    '        Console.WriteLine(ex.Message)

    '    Finally
    '        Veza.Close()
    '    End Try

    '    Return lp
    'End Function

    Public Function DajFRacunNoviBroj(prodavnica As Integer, kasa As Integer) As Response
        Dim lp As New Response With {
        .Status = "OK",
        .Message = "1"
    }

        Try
            Using conn As New SqlConnection(connString)
                conn.Open()

                ' Koristi parametrizovani upit — brže i bezbednije
                Dim query As String = "SELECT ISNULL(MAX(Broj), 0) + 1 AS NoviBroj 
                                   FROM FiskalniRacun 
                                   WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa"

                Using cmd As New SqlCommand(query, conn)
                    cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                    cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa

                    Dim result As Object = cmd.ExecuteScalar()
                    lp.Message = Convert.ToInt32(result).ToString()
                End Using
            End Using

        Catch ex As SqlException
            lp.Status = "Error"
            lp.Message = ex.Message
        Catch ex As Exception
            lp.Status = "Error"
            lp.Message = ex.Message
        End Try

        Return lp
    End Function

    'Public Function DajFRStavkeZaBroj(prodavnica As Integer, kasa As Integer, broj As Integer) As List(Of FiskalniRacunStavka)
    '    Dim lp As List(Of FiskalniRacunStavka) = New List(Of FiskalniRacunStavka)()

    '    Try
    '        Veza.Open()
    '        Using command As SqlCommand = New SqlCommand("SELECT * FROM FiskalniRacunStavke WHERE Prodavnica = " & prodavnica & " 
    '                                                    AND Kasa = " & kasa & " AND Broj = " & broj & " AND Brisanje = 0", Veza)
    '            Using reader2 As SqlDataReader = command.ExecuteReader()
    '                Dim UkupanIznos As Double = 0

    '                While reader2.Read()
    '                    Dim stavka As FiskalniRacunStavka = New FiskalniRacunStavka With {
    '                            .Prodavnica = Convert.ToInt32(reader2("Prodavnica")),
    '                            .Kasa = Convert.ToInt32(reader2("Kasa")),
    '                            .Broj = Convert.ToInt32(reader2("Broj")),
    '                            .Rbr = Convert.ToInt32(reader2("Rbr")),
    '                            .SifraArtikla = Convert.ToInt32(reader2("SifraArtikla")),
    '                            .NazivArtikla = reader2("NazivArtikla").ToString(),
    '                            .JedinicaMere = reader2("JedinicaMere").ToString(),
    '                            .PDVTarifa = Convert.ToInt32(reader2("PDVTarifa")),
    '                            .Cena = Convert.ToSingle(reader2("Cena")),
    '                            .Kolicina = Convert.ToSingle(reader2("Kolicina")),
    '                            .Rabat = Convert.ToSingle(reader2("Rabat")),
    '                            .ProdajnaCena = Convert.ToSingle(reader2("ProdajnaCena")),
    '                            .Iznos = Convert.ToSingle(reader2("Iznos")),
    '                            .VremeUnosa = reader2("VremeUnosa").ToString(),
    '                            .Brisanje = Convert.ToBoolean(reader2("Brisanje"))
    '                        }
    '                    UkupanIznos += Convert.ToSingle(reader2("Iznos"))
    '                    lp.Add(stavka)
    '                End While
    '            End Using
    '        End Using

    '    Catch ex As Exception
    '        Console.WriteLine($"Error fetching articles: {ex.Message}")
    '    Finally
    '        Veza.Close()
    '    End Try

    '    Return lp
    'End Function
    Public Function DajFRStavkeZaBroj(prodavnica As Integer, kasa As Integer, broj As Integer) As List(Of FiskalniRacunStavka)
        Dim stavke As New List(Of FiskalniRacunStavka)

        Try
            Using conn As New SqlConnection(connString)
                conn.Open()

                Dim query As String = "SELECT * FROM FiskalniRacunStavke 
                                    WHERE Prodavnica = @Prodavnica 
                                    AND Kasa = @Kasa 
                                    AND Broj = @Broj 
                                    AND Brisanje = 0 
                                    ORDER BY Rbr"

                Using cmd As New SqlCommand(query, conn)
                    cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                    cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
                    cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = broj

                    Using reader As SqlDataReader = cmd.ExecuteReader()
                        While reader.Read()
                            stavke.Add(New FiskalniRacunStavka With {
                            .Prodavnica = reader.GetInt32(reader.GetOrdinal("Prodavnica")),
                            .Kasa = reader.GetInt32(reader.GetOrdinal("Kasa")),
                            .Broj = reader.GetInt32(reader.GetOrdinal("Broj")),
                            .Rbr = reader.GetInt32(reader.GetOrdinal("Rbr")),
                            .SifraArtikla = reader.GetInt32(reader.GetOrdinal("SifraArtikla")),
                            .NazivArtikla = reader("NazivArtikla").ToString(),
                            .JedinicaMere = reader("JedinicaMere").ToString(),
                            .PDVTarifa = reader.GetInt32(reader.GetOrdinal("PDVTarifa")),
                            .Cena = Convert.ToSingle(reader("Cena")),
                            .Kolicina = Convert.ToSingle(reader("Kolicina")),
                            .Rabat = Convert.ToSingle(reader("Rabat")),
                            .ProdajnaCena = Convert.ToSingle(reader("ProdajnaCena")),
                            .Iznos = Convert.ToSingle(reader("Iznos")),
                            .VremeUnosa = reader("VremeUnosa").ToString(),
                            .Brisanje = Convert.ToBoolean(reader("Brisanje")),
                            .IzvorRabata = CitajIzvorRabata(reader)
                        })
                        End While
                    End Using
                End Using
            End Using

        Catch ex As SqlException
            Console.WriteLine($"SQL Error: {ex.Message}")
        Catch ex As Exception
            Console.WriteLine($"Error fetching articles: {ex.Message}")
        End Try

        Return stavke
    End Function

    Public Function DajStavkeZaFR(prodavnica As Integer, kasa As Integer, broj As Integer) As List(Of FiskalniRacunStavka)
        Dim stavke As New List(Of FiskalniRacunStavka)

        Try
            Using conn As New SqlConnection(connString)
                conn.Open()

                'Dim query As String = "SELECT * FROM FiskalniRacunStavke 
                '                    WHERE Prodavnica = @Prodavnica 
                '                    AND Kasa = @Kasa 
                '                    AND Broj = @Broj 
                '                    AND Brisanje = 0 
                '                    ORDER BY Rbr"
                Dim query As String = "Select Prodavnica, Kasa, Broj, SifraArtikla, NazivArtikla, JedinicaMere, PDVTarifa, Cena, SUM(Kolicina) As Kolicina, 
                                        Rabat, ProdajnaCena, SUM(Iznos) As Iznos, Brisanje, Bekap
                                        FROM dbo.FiskalniRacunStavke
                                        GROUP BY Prodavnica, Kasa, Broj, SifraArtikla, NazivArtikla, JedinicaMere, PDVTarifa, Cena, Rabat, ProdajnaCena, 
                                        Bekap, Brisanje
                                        HAVING(Prodavnica = @Prodavnica) And (Kasa = @Kasa) And (Broj = @Broj) And (Brisanje = 0) And (SUM(Kolicina) <> 0)
                                      "

                Using cmd As New SqlCommand(query, conn)
                    cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                    cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
                    cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = broj

                    Using reader As SqlDataReader = cmd.ExecuteReader()
                        While reader.Read()
                            stavke.Add(New FiskalniRacunStavka With {
                            .Prodavnica = reader.GetInt32(reader.GetOrdinal("Prodavnica")),
                            .Kasa = reader.GetInt32(reader.GetOrdinal("Kasa")),
                            .Broj = reader.GetInt32(reader.GetOrdinal("Broj")),
                            .SifraArtikla = reader.GetInt32(reader.GetOrdinal("SifraArtikla")),
                            .NazivArtikla = reader("NazivArtikla").ToString(),
                            .JedinicaMere = reader("JedinicaMere").ToString(),
                            .PDVTarifa = reader.GetInt32(reader.GetOrdinal("PDVTarifa")),
                            .Cena = Convert.ToSingle(reader("Cena")),
                            .Kolicina = Convert.ToSingle(reader("Kolicina")),
                            .Rabat = Convert.ToSingle(reader("Rabat")),
                            .ProdajnaCena = Convert.ToSingle(reader("ProdajnaCena")),
                            .Iznos = Convert.ToSingle(reader("Iznos")),
                            .Brisanje = Convert.ToBoolean(reader("Brisanje")),
                            .IzvorRabata = CitajIzvorRabata(reader)
                        })
                        End While
                    End Using
                End Using
            End Using

        Catch ex As SqlException
            Console.WriteLine($"SQL Error: {ex.Message}")
        Catch ex As Exception
            Console.WriteLine($"Error fetching articles: {ex.Message}")
        End Try

        Return stavke
    End Function

    Public Function SnimiStavkeRefundacija(prodavnica As Integer, kasa As Integer, broj As Integer, novibroj As Integer) As Response
        Dim lp As Response = New Response
        lp.Status = "OK"
        Dim stavke As List(Of FiskalniRacunStavka) = DajFRStavkeZaBroj(prodavnica, kasa, broj)
        Try
            Veza.Open()
            For Each stavka As FiskalniRacunStavka In stavke
                Dim cmd As SqlCommand = New SqlCommand("INSERT INTO FiskalniRacunStavke (Prodavnica, Kasa, Broj, RBR, SifraArtikla, NazivArtikla, JedinicaMere, PDVTarifa,
                                Cena, Kolicina, Rabat, ProdajnaCena, Iznos, VremeUnosa, Brisanje, Bekap, IzvorRabata)
                                VALUES (@Prodavnica, @Kasa, @Broj, @RBR, @SifraArtikla, @NazivArtikla, @JedinicaMere, @PDVTarifa,
                                @Cena, @Kolicina, @Rabat, @ProdajnaCena, @Iznos, @VremeUnosa,0, 0, @IzvorRabata)", Veza)
                cmd.Parameters.Add("@IzvorRabata", SqlDbType.NVarChar, 20).Value = stavka.IzvorRabata
                cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
                cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = novibroj
                cmd.Parameters.Add("@RBR", SqlDbType.Int).Value = stavka.Rbr
                cmd.Parameters.Add("@SifraArtikla", SqlDbType.Int).Value = stavka.SifraArtikla
                cmd.Parameters.Add("@NazivArtikla", SqlDbType.NVarChar).Value = stavka.NazivArtikla
                cmd.Parameters.Add("@JedinicaMere", SqlDbType.NVarChar).Value = stavka.JedinicaMere
                cmd.Parameters.Add("@PDVTarifa", SqlDbType.Int).Value = stavka.PDVTarifa
                cmd.Parameters.Add("@Cena", SqlDbType.Decimal).Value = stavka.Cena
                cmd.Parameters.Add("@Kolicina", SqlDbType.Decimal).Value = stavka.Kolicina * -1
                cmd.Parameters.Add("@Rabat", SqlDbType.Decimal).Value = stavka.Rabat
                cmd.Parameters.Add("@ProdajnaCena", SqlDbType.Decimal).Value = stavka.ProdajnaCena
                cmd.Parameters.Add("@Iznos", SqlDbType.Decimal).Value = stavka.Iznos * -1
                cmd.Parameters.Add("@VremeUnosa", SqlDbType.DateTime).Value = Convert.ToDateTime(Now.ToString("HH:mm"))
                cmd.ExecuteNonQuery()
            Next

        Catch e As SqlException
            lp.Status = "Error"
            lp.Message = e.Message
        Finally
            Veza.Close()
        End Try
        Return lp
    End Function
    Public Function SnimiStavkePredracun(prodavnica As Integer, kasa As Integer, broj As Integer, novibroj As Integer) As Response
        Dim lp As Response = New Response
        lp.Status = "OK"
        Dim stavke As List(Of FiskalniRacunStavka) = DajFRStavkeZaBroj(prodavnica, kasa, broj)
        Try
            Veza.Open()
            For Each stavka As FiskalniRacunStavka In stavke
                Dim cmd As SqlCommand = New SqlCommand("INSERT INTO FiskalniRacunStavke (Prodavnica, Kasa, Broj, RBR, SifraArtikla, NazivArtikla, JedinicaMere, PDVTarifa,
                                Cena, Kolicina, Rabat, ProdajnaCena, Iznos, VremeUnosa, Brisanje, Bekap, IzvorRabata)
                                VALUES (@Prodavnica, @Kasa, @Broj, @RBR, @SifraArtikla, @NazivArtikla, @JedinicaMere, @PDVTarifa,
                                @Cena, @Kolicina, @Rabat, @ProdajnaCena, @Iznos, @VremeUnosa,0, 0, @IzvorRabata)", Veza)
                cmd.Parameters.Add("@IzvorRabata", SqlDbType.NVarChar, 20).Value = stavka.IzvorRabata
                cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
                cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = novibroj
                cmd.Parameters.Add("@RBR", SqlDbType.Int).Value = stavka.Rbr
                cmd.Parameters.Add("@SifraArtikla", SqlDbType.Int).Value = stavka.SifraArtikla
                cmd.Parameters.Add("@NazivArtikla", SqlDbType.NVarChar).Value = stavka.NazivArtikla
                cmd.Parameters.Add("@JedinicaMere", SqlDbType.NVarChar).Value = stavka.JedinicaMere
                cmd.Parameters.Add("@PDVTarifa", SqlDbType.Int).Value = stavka.PDVTarifa
                cmd.Parameters.Add("@Cena", SqlDbType.Decimal).Value = stavka.Cena
                cmd.Parameters.Add("@Kolicina", SqlDbType.Decimal).Value = stavka.Kolicina
                cmd.Parameters.Add("@Rabat", SqlDbType.Decimal).Value = stavka.Rabat
                cmd.Parameters.Add("@ProdajnaCena", SqlDbType.Decimal).Value = stavka.ProdajnaCena
                cmd.Parameters.Add("@Iznos", SqlDbType.Decimal).Value = stavka.Iznos
                cmd.Parameters.Add("@VremeUnosa", SqlDbType.DateTime).Value = Convert.ToDateTime(Now.ToString("HH:mm"))
                cmd.ExecuteNonQuery()
            Next

        Catch e As SqlException
            lp.Status = "Error"
            lp.Message = e.Message
        Finally
            Veza.Close()
        End Try
        Return lp
    End Function

    'Public Function SkidanjeSaStanja(prodavnica As Integer, sifra As Integer, kolicina As Double) As Response
    '    Dim lp As Response = New Response
    '    lp.Status = "OK"

    '    Try
    '        Veza.Open()
    '        Dim cmd As SqlCommand = New SqlCommand("UPDATE Lager SET Zaliha = Zaliha - @Kolicina WHERE Prodavnica = @Prodavnica AND SifraArtikla = @Sifra", Veza)
    '        cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
    '        cmd.Parameters.Add("@Sifra", SqlDbType.Int).Value = sifra
    '        cmd.Parameters.Add("@Kolicina", SqlDbType.Float).Value = kolicina
    '        cmd.ExecuteNonQuery()
    '    Catch e As SqlException
    '        lp.Status = "Error"
    '        lp.Message = e.Message
    '    Finally
    '        Veza.Close()
    '    End Try

    '    Return lp
    'End Function
    Public Function SkidanjeSaStanja(prodavnica As Integer, sifra As Integer, kolicina As Double) As Response
        Dim rezultat As New Response With {
        .Status = "OK",
        .Message = "Stanje uspešno ažurirano."
    }

        Try
            Using conn As New SqlConnection(connString)
                conn.Open()

                Dim query As String = "
                UPDATE Lager 
                SET Zaliha = Zaliha - @Kolicina 
                WHERE Prodavnica = @Prodavnica 
                AND SifraArtikla = @Sifra"

                Using cmd As New SqlCommand(query, conn)
                    cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                    cmd.Parameters.Add("@Sifra", SqlDbType.Int).Value = sifra
                    cmd.Parameters.Add("@Kolicina", SqlDbType.Float).Value = kolicina

                    Dim rowsAffected As Integer = cmd.ExecuteNonQuery()
                    If rowsAffected = 0 Then
                        rezultat.Status = "Error"
                        rezultat.Message = "Artikal nije pronađen u lageru."
                    End If
                End Using
            End Using

        Catch ex As SqlException
            rezultat.Status = "Error"
            rezultat.Message = $"SQL greška: {ex.Message}"

        Catch ex As Exception
            rezultat.Status = "Error"
            rezultat.Message = $"Greška: {ex.Message}"
        End Try

        Return rezultat
    End Function

    'Public Function DajDnevniPromet(prodavnica As Integer, kasa As Integer, datum As String) As List(Of DnevniPromet)
    '    Dim lp As List(Of DnevniPromet) = New List(Of DnevniPromet)

    '    Try
    '        Dim reader As SqlDataReader

    '        Veza.Open()

    '        Dim cmd As SqlCommand = New SqlCommand("SELECT dbo.SifarnikVrstaPlacanja.Naziv, SUM(dbo.FiskalniRacunVrstePlacanja.Iznos) AS Iznos 
    '                FROM dbo.FiskalniRacunVrstePlacanja INNER JOIN dbo.SifarnikVrstaPlacanja ON dbo.FiskalniRacunVrstePlacanja.VrstaPlacanja = dbo.SifarnikVrstaPlacanja.Sifra 
    '                WHERE (dbo.FiskalniRacunVrstePlacanja.Prodavnica = " & prodavnica & ") AND (dbo.FiskalniRacunVrstePlacanja.Kasa = " & kasa & ") 
    '                AND (dbo.FiskalniRacunVrstePlacanja.Datum = CONVERT(DATETIME, '" & datum & "', 102)) GROUP BY dbo.SifarnikVrstaPlacanja.Naziv", Veza)
    '        reader = cmd.ExecuteReader()

    '        While reader.Read()
    '            Dim dp As DnevniPromet = New DnevniPromet()
    '            dp.Naziv = reader("Naziv").ToString()
    '            dp.Iznos = Convert.ToDouble(reader(CStr("Iznos")).ToString())
    '            lp.Add(dp)
    '        End While

    '    Catch e As SqlException
    '        Console.WriteLine(e.Message)
    '    Finally
    '        Veza.Close()
    '    End Try



    '    Return lp
    'End Function
    Public Function DajDnevniPromet(prodavnica As Integer, kasa As Integer, datum As Date) As List(Of DnevniPromet)
        Dim lp As New List(Of DnevniPromet)

        Try
            Veza.Open()
            Using cmd As New SqlCommand("SELECT dbo.SifarnikVrstaPlacanja.Naziv, SUM(dbo.FiskalniRacunVrstePlacanja.Iznos) As Iznos, 
                dbo.FiskalniRacun.VrstaRacuna As VrstaRacunaSifra, dbo.SifarnikVrstaRacuna.Naziv As VrstaRacunaNaziv
                FROM dbo.FiskalniRacun INNER JOIN dbo.FiskalniRacunVrstePlacanja ON dbo.FiskalniRacun.Prodavnica = dbo.FiskalniRacunVrstePlacanja.Prodavnica 
                AND dbo.FiskalniRacun.Kasa = dbo.FiskalniRacunVrstePlacanja.Kasa 
                AND dbo.FiskalniRacun.Broj = dbo.FiskalniRacunVrstePlacanja.Broj 
                INNER JOIN dbo.SifarnikVrstaRacuna ON dbo.FiskalniRacun.VrstaRacuna = dbo.SifarnikVrstaRacuna.Sifra 
                INNER JOIN dbo.SifarnikVrstaPlacanja ON dbo.FiskalniRacunVrstePlacanja.VrstaPlacanja = dbo.SifarnikVrstaPlacanja.Sifra
                WHERE dbo.FiskalniRacun.Prodavnica = @Prodavnica AND dbo.FiskalniRacun.Kasa = @Kasa AND (dbo.FiskalniRacunVrstePlacanja.Datum = @Datum)
                GROUP BY dbo.SifarnikVrstaPlacanja.Naziv, dbo.FiskalniRacun.VrstaRacuna, dbo.SifarnikVrstaRacuna.Naziv", Veza)
                '("
                'SELECT 
                '    sp.Naziv, 
                '    SUM(fv.Iznos) AS Iznos
                'FROM 
                '    dbo.FiskalniRacunVrstePlacanja fv
                '    INNER JOIN dbo.SifarnikVrstaPlacanja sp ON fv.VrstaPlacanja = sp.Sifra
                'WHERE 
                '    fv.Prodavnica = @Prodavnica AND 
                '    fv.Kasa = @Kasa AND 
                '    fv.Datum = @Datum
                'GROUP BY 
                '    sp.Naziv", Veza)


                ' ✅ Parametri umesto konkatenacije stringova
                cmd.Parameters.AddWithValue("@Prodavnica", prodavnica)
                cmd.Parameters.AddWithValue("@Kasa", kasa)
                cmd.Parameters.AddWithValue("@Datum", datum)


                Using reader As SqlDataReader = cmd.ExecuteReader()
                    While reader.Read()
                        Dim dp As New DnevniPromet() With {
                        .Naziv = reader("Naziv").ToString(),
                        .Iznos = If(IsDBNull(reader("Iznos")), 0, Convert.ToDouble(reader("Iznos"))),
                        .VrstaRacunaSifra = If(IsDBNull(reader("VrstaRacunaSifra")), 0, Convert.ToInt32(reader("VrstaRacunaSifra"))),
                        .VrstaRacunaNaziv = reader("VrstaRacunaNaziv").ToString()
                    }
                        lp.Add(dp)
                    End While
                End Using
            End Using

        Catch ex As SqlException
            Console.WriteLine("SQL greška: " & ex.Message)
        Catch ex As Exception
            Console.WriteLine("Greška: " & ex.Message)
        Finally
            If Veza.State = ConnectionState.Open Then Veza.Close()
        End Try

        Return lp
    End Function


    Public Function DajVrstePlacanjaZaFR(prodavnica As Integer, kasa As Integer, broj As Integer) As List(Of VrstePlacanjaFR)
        Dim lp As List(Of VrstePlacanjaFR) = New List(Of VrstePlacanjaFR)

        Try
            Veza.Open()
            Using command As SqlCommand = New SqlCommand("SELECT * FROM dbo.FiskalniRacunVrstePlacanja WHERE Prodavnica = " & prodavnica & " 
                                                        AND Kasa = " & kasa & " AND Broj = " & broj, Veza)
                Using reader As SqlDataReader = command.ExecuteReader()
                    While reader.Read()
                        Dim vrsteplacanja As VrstePlacanjaFR = New VrstePlacanjaFR With {
                                .Prodavnica = Convert.ToInt32(reader("Prodavnica")),
                                .Kasa = Convert.ToInt32(reader("Kasa")),
                                .Broj = Convert.ToInt32(reader("Broj")),
                                .VrstaPlacanja = Convert.ToInt32(reader("VrstaPlacanja")),
                                .Iznos = Convert.ToSingle(reader("Iznos")),
                                .Datum = reader("Datum").ToString()
                            }
                        lp.Add(vrsteplacanja)
                    End While
                    reader.Close()
                End Using
            End Using

        Catch ex As Exception
            Console.WriteLine($"Error fetching article: {ex.Message}")
        Finally
            Veza.Close()
        End Try

        Return lp
    End Function
#End Region



#Region "Snimi_Brisi FR"
    'Public Function SnimiFRZaglavlje(zaglavlje As FiskalniRacun) As Response
    '    Dim url As String = KonekcijaAPI & "/api/snimifrzaglavlje"
    '    Dim resp As New Response
    '    resp.Status = "OK"
    '    resp.Message = "FR je snimljen!"

    '    Try
    '        Dim reader As SqlDataReader

    '        Veza.Open()

    '        Dim cmd As SqlCommand = New SqlCommand("SELECT * FROM FiskalniRacun WHERE Prodavnica = " & zaglavlje.Prodavnica & " 
    '                                                    AND Kasa = " & zaglavlje.Kasa & " AND Broj = " & zaglavlje.Broj, Veza)
    '        reader = cmd.ExecuteReader()

    '        If reader.HasRows = False Then
    '            reader.Close()
    '            cmd = New SqlCommand("SELECT * FROM FiskalniRacunStavke WHERE Prodavnica = " & zaglavlje.Prodavnica & " 
    '                                                    AND Kasa = " & zaglavlje.Kasa & " AND Broj = " & zaglavlje.Broj, Veza)
    '            reader = cmd.ExecuteReader()

    '            If reader.HasRows Then
    '                reader.Close()

    '                cmd = New SqlCommand("INSERT INTO FiskalniRacun VALUES(@Prodavnica,@Kasa,@Broj,@Datum,@VrstaRacuna,@Transakcija,
    '                                        @ReferentniDokument,@ReferentnoVreme,@VrstaIdentifikacije,@Identifikacija,@VremeFiskalizacije,@Fiskalizovano,@BackUp)", Veza)
    '                cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = zaglavlje.Prodavnica
    '                cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = zaglavlje.Kasa
    '                cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = zaglavlje.Broj
    '                cmd.Parameters.Add("@Datum", SqlDbType.[Date]).Value = zaglavlje.Datum
    '                cmd.Parameters.Add("@VrstaRacuna", SqlDbType.Int).Value = zaglavlje.VrstaRacuna
    '                cmd.Parameters.Add("@Transakcija", SqlDbType.Int).Value = zaglavlje.Transakcija
    '                cmd.Parameters.Add("@ReferentniDokument", SqlDbType.NVarChar).Value = zaglavlje.ReferentniDokument
    '                cmd.Parameters.Add("@ReferentnoVreme", SqlDbType.NVarChar).Value = zaglavlje.ReferentnoVreme
    '                cmd.Parameters.Add("@VrstaIdentifikacije", SqlDbType.Int).Value = zaglavlje.VrstaIdentifikacije
    '                cmd.Parameters.Add("@Identifikacija", SqlDbType.NVarChar).Value = zaglavlje.Identifikacija
    '                cmd.Parameters.Add("@VremeFiskalizacije", SqlDbType.DateTime).Value = zaglavlje.VremeFiskalizacije
    '                cmd.Parameters.Add("@Fiskalizovano", SqlDbType.Bit).Value = zaglavlje.Fiskalizovano
    '                cmd.Parameters.Add("@BackUp", SqlDbType.Bit).Value = False
    '                cmd.ExecuteNonQuery()
    '            End If
    '        Else
    '            resp.Message = "Fiskalni racun sa tim brojem vec postoji"
    '        End If

    '    Catch e As SqlException
    '        resp.Status = "Error"
    '        resp.Message = e.Message
    '    Finally
    '        Veza.Close()
    '    End Try

    '    Return resp
    'End Function
    Public Function SnimiFRZaglavlje(zaglavlje As FiskalniRacun) As Response
        Dim url As String = KonekcijaAPI & "/api/snimifrzaglavlje"
        Dim resp As New Response With {
        .Status = "OK",
        .Message = "FR je snimljen!"
    }

        Try
            Using veza As New SqlConnection(connString)
                veza.Open()

                ' 🔹 1. Provera da li već postoji FiskalniRacun
                Using cmdProvera As New SqlCommand("
                SELECT 1 
                FROM FiskalniRacun 
                WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj", veza)

                    cmdProvera.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = zaglavlje.Prodavnica
                    cmdProvera.Parameters.Add("@Kasa", SqlDbType.Int).Value = zaglavlje.Kasa
                    cmdProvera.Parameters.Add("@Broj", SqlDbType.Int).Value = zaglavlje.Broj

                    Dim postoji As Object = cmdProvera.ExecuteScalar()
                    If postoji IsNot Nothing Then
                        resp.Message = "Fiskalni račun sa tim brojem već postoji."
                        Return resp
                    End If
                End Using

                ' 🔹 2. Provera da li postoje stavke za taj račun
                Dim postojeStavke As Boolean = False
                Using cmdStavke As New SqlCommand("
                SELECT TOP 1 1 
                FROM FiskalniRacunStavke 
                WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj", veza)

                    cmdStavke.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = zaglavlje.Prodavnica
                    cmdStavke.Parameters.Add("@Kasa", SqlDbType.Int).Value = zaglavlje.Kasa
                    cmdStavke.Parameters.Add("@Broj", SqlDbType.Int).Value = zaglavlje.Broj

                    Dim rezultat As Object = cmdStavke.ExecuteScalar()
                    postojeStavke = (rezultat IsNot Nothing)
                End Using

                ' 🔹 3. Ako postoje stavke, snimi zaglavlje
                If postojeStavke Then
                    Using cmdInsert As New SqlCommand("
                    INSERT INTO FiskalniRacun 
                    (Prodavnica, Kasa, Broj, Datum, VrstaRacuna, Transakcija, 
                     ReferentniDokument, ReferentnoVreme, VrstaIdentifikacije, Identifikacija, 
                     VremeFiskalizacije, Fiskalizovano, Bekap, Kasir)
                    VALUES 
                    (@Prodavnica, @Kasa, @Broj, @Datum, @VrstaRacuna, @Transakcija, 
                     @ReferentniDokument, @ReferentnoVreme, @VrstaIdentifikacije, @Identifikacija, 
                     @VremeFiskalizacije, @Fiskalizovano, @Bekap, @Kasir)", veza)

                        cmdInsert.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = zaglavlje.Prodavnica
                        cmdInsert.Parameters.Add("@Kasa", SqlDbType.Int).Value = zaglavlje.Kasa
                        cmdInsert.Parameters.Add("@Broj", SqlDbType.Int).Value = zaglavlje.Broj
                        cmdInsert.Parameters.Add("@Datum", SqlDbType.[Date]).Value = zaglavlje.Datum
                        cmdInsert.Parameters.Add("@VrstaRacuna", SqlDbType.Int).Value = zaglavlje.VrstaRacuna
                        cmdInsert.Parameters.Add("@Transakcija", SqlDbType.Int).Value = zaglavlje.Transakcija
                        cmdInsert.Parameters.Add("@ReferentniDokument", SqlDbType.NVarChar).Value = zaglavlje.ReferentniDokument
                        cmdInsert.Parameters.Add("@ReferentnoVreme", SqlDbType.NVarChar).Value = zaglavlje.ReferentnoVreme
                        cmdInsert.Parameters.Add("@VrstaIdentifikacije", SqlDbType.Int).Value = zaglavlje.VrstaIdentifikacije
                        cmdInsert.Parameters.Add("@Identifikacija", SqlDbType.NVarChar).Value = zaglavlje.Identifikacija
                        cmdInsert.Parameters.Add("@VremeFiskalizacije", SqlDbType.DateTime).Value = zaglavlje.VremeFiskalizacije
                        cmdInsert.Parameters.Add("@Fiskalizovano", SqlDbType.Bit).Value = zaglavlje.Fiskalizovano
                        cmdInsert.Parameters.Add("@Bekap", SqlDbType.Bit).Value = False
                        cmdInsert.Parameters.Add("@Kasir", SqlDbType.Int).Value = zaglavlje.Kasir

                        cmdInsert.ExecuteNonQuery()
                    End Using
                Else
                    resp.Status = "Error"
                    resp.Message = "Nema stavki za ovaj fiskalni račun — zaglavlje nije snimljeno."
                End If
            End Using

        Catch ex As SqlException
            resp.Status = "Error"
            resp.Message = ex.Message
        End Try

        Return resp
    End Function


    Public Function SnimiFRStavku(stavka As FiskalniRacunStavka) As Response
        Dim resp As New Response With {
            .Status = "OK",
            .Message = "Stavka je snimljena!"
        }

        Try
            Using conn As New SqlConnection(connString) ' ← koristi lokalnu konekciju (ako je u WPF-u)
                conn.Open()

                ' 1️⃣ Uzimanje poslednjeg RBR
                Dim NoviRBR As Integer = 1
                Dim sqlRbr As String = "SELECT ISNULL(MAX(RBR), 0) FROM FiskalniRacunStavke WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj"

                Using cmdRbr As New SqlCommand(sqlRbr, conn)
                    cmdRbr.Parameters.AddWithValue("@Prodavnica", stavka.Prodavnica)
                    cmdRbr.Parameters.AddWithValue("@Kasa", stavka.Kasa)
                    cmdRbr.Parameters.AddWithValue("@Broj", stavka.Broj)
                    NoviRBR = Convert.ToInt32(cmdRbr.ExecuteScalar()) + 1
                End Using

                ' 2️⃣ Insert nove stavke
                Dim sqlInsert As String = "
                INSERT INTO FiskalniRacunStavke
                (Prodavnica, Kasa, Broj, RBR, SifraArtikla, NazivArtikla, JedinicaMere, PDVTarifa,
                 Cena, Kolicina, Rabat, ProdajnaCena, Iznos, VremeUnosa, Brisanje, Bekap, IzvorRabata)
                VALUES
                (@Prodavnica, @Kasa, @Broj, @RBR, @SifraArtikla, @NazivArtikla, @JedinicaMere, @PDVTarifa,
                 @Cena, @Kolicina, @Rabat, @ProdajnaCena, @Iznos, @VremeUnosa, @Brisanje, @Bekap, @IzvorRabata)"

                Using cmd As New SqlCommand(sqlInsert, conn)
                    cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = stavka.Prodavnica
                    cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = stavka.Kasa
                    cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = stavka.Broj
                    cmd.Parameters.Add("@RBR", SqlDbType.Int).Value = NoviRBR
                    cmd.Parameters.Add("@SifraArtikla", SqlDbType.Int).Value = stavka.SifraArtikla
                    cmd.Parameters.Add("@NazivArtikla", SqlDbType.NVarChar).Value = stavka.NazivArtikla
                    cmd.Parameters.Add("@JedinicaMere", SqlDbType.NVarChar).Value = stavka.JedinicaMere
                    cmd.Parameters.Add("@PDVTarifa", SqlDbType.Int).Value = stavka.PDVTarifa
                    cmd.Parameters.Add("@Cena", SqlDbType.Decimal).Value = stavka.Cena
                    cmd.Parameters.Add("@Kolicina", SqlDbType.Decimal).Value = stavka.Kolicina
                    cmd.Parameters.Add("@Rabat", SqlDbType.Decimal).Value = stavka.Rabat
                    cmd.Parameters.Add("@ProdajnaCena", SqlDbType.Decimal).Value = stavka.ProdajnaCena
                    cmd.Parameters.Add("@Iznos", SqlDbType.Decimal).Value = stavka.Iznos
                    cmd.Parameters.Add("@VremeUnosa", SqlDbType.DateTime).Value = stavka.VremeUnosa
                    cmd.Parameters.Add("@Brisanje", SqlDbType.Bit).Value = stavka.Brisanje
                    cmd.Parameters.Add("@Bekap", SqlDbType.Bit).Value = False
                    cmd.Parameters.Add("@IzvorRabata", SqlDbType.NVarChar, 20).Value = stavka.IzvorRabata
                    cmd.ExecuteNonQuery()
                End Using
                resp.Message = NoviRBR
            End Using

        Catch ex As Exception
            resp.Status = "Error"
            resp.Message = "Greška pri snimanju stavke: " & ex.Message
        End Try

        Return resp
    End Function

    'Public Function UpdateFRStavke(stavka As FiskalniRacunStavka) As Response
    '    Dim url As String = KonekcijaAPI & "/api/updatefrstavke"
    '    Dim resp As New Response
    '    resp.Status = "OK"
    '    resp.Message = "Artikal je ažuriran!"

    '    Try
    '        Veza.Open()

    '        Dim cmd As SqlCommand = New SqlCommand("UPDATE FiskalniRacunStavke SET Kolicina = @Kolicina, Rabat=@Rabat, ProdajnaCena = @ProdajnaCena, Iznos = @Iznos  
    '                                                    WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa  
    '                                                    AND Broj = @Broj AND SifraArtikla = @SifraArtikla AND RBR = @RBR", Veza)

    '        cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = stavka.Prodavnica
    '        cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = stavka.Kasa
    '        cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = stavka.Broj
    '        cmd.Parameters.Add("@RBR", SqlDbType.Int).Value = stavka.Rbr
    '        cmd.Parameters.Add("@SifraArtikla", SqlDbType.Int).Value = stavka.SifraArtikla
    '        cmd.Parameters.Add("@Kolicina", SqlDbType.[Decimal]).Value = stavka.Kolicina
    '        cmd.Parameters.Add("@Rabat", SqlDbType.[Decimal]).Value = stavka.Rabat
    '        cmd.Parameters.Add("@ProdajnaCena", SqlDbType.[Decimal]).Value = stavka.ProdajnaCena
    '        cmd.Parameters.Add("@Iznos", SqlDbType.[Decimal]).Value = stavka.Iznos
    '        cmd.ExecuteNonQuery()
    '    Catch e As SqlException
    '        resp.Status = "Error"
    '        resp.Message = e.Message
    '    Finally
    '        Veza.Close()
    '    End Try

    '    Dim apiTask As Task = Task.Run(Async Function()
    '                                       Try
    '                                           Using httpClient As New HttpClient()
    '                                               'httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
    '                                               httpClient.Timeout = TimeSpan.FromSeconds(3) ' shorter timeout

    '                                               Dim json As String = JsonConvert.SerializeObject(stavka)
    '                                               Dim content As New StringContent(json, Encoding.UTF8, "application/json")

    '                                               Dim response As HttpResponseMessage = Await httpClient.PostAsync(url, content)

    '                                               If response.IsSuccessStatusCode = False Then
    '                                                   resp.Status = "Error"
    '                                                   resp.Message = "API error update fr stavke: " & response.StatusCode
    '                                               End If
    '                                           End Using
    '                                       Catch ex As Exception
    '                                           resp.Status = "Error"
    '                                           resp.Message = "API error: update fr stavke " & ex.Message
    '                                       End Try
    '                                   End Function)



    '    Return resp
    'End Function
    Public Function UpdateFRStavke(stavka As FiskalniRacunStavka) As Response
        Dim resp As New Response With {
        .Status = "OK",
        .Message = "Artikal je ažuriran!"
    }

        Try
            ' 🔸 Baza
            Using conn As New SqlConnection(connString)
                conn.Open()

                Dim sql As String = "
                UPDATE FiskalniRacunStavke 
                SET Kolicina = @Kolicina, 
                    Rabat = @Rabat, 
                    Cena=@Cena,
                    ProdajnaCena = @ProdajnaCena,
                    Iznos = @Iznos,
                    IzvorRabata = @IzvorRabata
                WHERE Prodavnica = @Prodavnica
                  AND Kasa = @Kasa  
                  AND Broj = @Broj 
                  AND SifraArtikla = @SifraArtikla 
                  AND RBR = @RBR
            "

                Using cmd As New SqlCommand(sql, conn)
                    cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = stavka.Prodavnica
                    cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = stavka.Kasa
                    cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = stavka.Broj
                    cmd.Parameters.Add("@RBR", SqlDbType.Int).Value = stavka.Rbr
                    cmd.Parameters.Add("@SifraArtikla", SqlDbType.Int).Value = stavka.SifraArtikla
                    cmd.Parameters.Add("@Kolicina", SqlDbType.Decimal).Value = stavka.Kolicina
                    cmd.Parameters.Add("@Rabat", SqlDbType.Decimal).Value = stavka.Rabat
                    cmd.Parameters.Add("@Cena", SqlDbType.Decimal).Value = stavka.Cena
                    cmd.Parameters.Add("@ProdajnaCena", SqlDbType.Decimal).Value = stavka.ProdajnaCena
                    cmd.Parameters.Add("@Iznos", SqlDbType.Decimal).Value = stavka.Iznos
                    cmd.Parameters.Add("@IzvorRabata", SqlDbType.NVarChar, 20).Value = stavka.IzvorRabata
                    cmd.ExecuteNonQuery()
                End Using
            End Using

        Catch ex As Exception
            resp.Status = "Error"
            resp.Message = "Greška u bazi: " & ex.Message
            Return resp
        End Try

        ' 🔸 Slanje ka API servisu u pozadini
        Dim url As String = KonekcijaAPI & "/api/updatefrstavke"
        Dim apiTask As Task = Task.Run(Async Function()
                                           Try
                                               Using httpClient As New HttpClient()
                                                   httpClient.Timeout = TimeSpan.FromSeconds(3)

                                                   Dim json As String = JsonConvert.SerializeObject(stavka)
                                                   Dim content As New StringContent(json, Encoding.UTF8, "application/json")

                                                   Dim response As HttpResponseMessage = Await httpClient.PostAsync(url, content)

                                                   If Not response.IsSuccessStatusCode Then
                                                       resp.Status = "Error"
                                                       resp.Message = "API greška (update fr stavke): " & response.StatusCode
                                                   End If
                                               End Using
                                           Catch ex As Exception
                                               resp.Status = "Error"
                                               resp.Message = "API greška (update fr stavke): " & ex.Message
                                           End Try
                                       End Function)

        Return resp
    End Function

    'Public Function UpdateFRZaglavlje(zaglavlje As FiskalniRacun) As Response
    '    Dim url As String = KonekcijaAPI & "/api/updatefrzaglavlje"
    '    Dim resp As New Response
    '    resp.Status = "OK"
    '    resp.Message = "Update racuna je uspesan!"

    '    Try
    '        Veza.Open()
    '        Dim cmd As SqlCommand = New SqlCommand("UPDATE FiskalniRacun SET VrstaRacuna=@VrstaRacuna, Transakcija=@Transakcija, ReferentniDokument=@ReferentniDokument,
    '                                ReferentnoVreme=@ReferentnoVreme, VrstaIdentifikacije=@VrstaIdentifikacije, Identifikacija=@Identifikacija 
    '                                WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj", Veza)
    '        cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = zaglavlje.Prodavnica
    '        cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = zaglavlje.Kasa
    '        cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = zaglavlje.Broj
    '        cmd.Parameters.Add("@VrstaRacuna", SqlDbType.Int).Value = zaglavlje.VrstaRacuna
    '        cmd.Parameters.Add("@Transakcija", SqlDbType.Int).Value = zaglavlje.Transakcija
    '        cmd.Parameters.Add("@ReferentniDokument", SqlDbType.NVarChar).Value = zaglavlje.ReferentniDokument
    '        cmd.Parameters.Add("@ReferentnoVreme", SqlDbType.NVarChar).Value = zaglavlje.ReferentnoVreme
    '        cmd.Parameters.Add("@VrstaIdentifikacije", SqlDbType.Int).Value = zaglavlje.VrstaIdentifikacije
    '        cmd.Parameters.Add("@Identifikacija", SqlDbType.NVarChar).Value = zaglavlje.Identifikacija
    '        cmd.ExecuteNonQuery()
    '    Catch e As SqlException
    '        resp.Status = "Error"
    '        resp.Message = e.Message
    '    Catch ex As Exception
    '        Console.WriteLine(ex.Message)
    '    Finally
    '        Veza.Close()
    '    End Try

    '    Dim apiTask As Task = Task.Run(Async Function()
    '                                       Try
    '                                           Using httpClient As New HttpClient()
    '                                               'httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
    '                                               httpClient.Timeout = TimeSpan.FromSeconds(3) ' shorter timeout

    '                                               Dim json As String = JsonConvert.SerializeObject(zaglavlje)
    '                                               Dim content As New StringContent(json, Encoding.UTF8, "application/json")

    '                                               Dim response As HttpResponseMessage = Await httpClient.PostAsync(url, content)

    '                                               If response.IsSuccessStatusCode = False Then
    '                                                   resp.Status = "Error"
    '                                                   resp.Message = "API error update zaglavlje: " & response.StatusCode
    '                                               End If
    '                                           End Using
    '                                       Catch ex As Exception
    '                                           resp.Status = "Error"
    '                                           resp.Message = "API error error update zaglavlje: " & ex.Message
    '                                       End Try
    '                                   End Function)



    '    Return resp
    'End Function
    Public Function UpdateFRZaglavlje(zaglavlje As FiskalniRacun) As Response
        Dim resp As New Response With {
        .Status = "OK",
        .Message = "Update računa je uspešan!"
    }

        Try
            ' 🔸 Lokalna baza
            Using conn As New SqlConnection(connString)
                conn.Open()

                Dim sql As String = "
                UPDATE FiskalniRacun 
                SET VrstaRacuna = @VrstaRacuna, 
                    Transakcija = @Transakcija, 
                    ReferentniDokument = @ReferentniDokument,
                    ReferentnoVreme = @ReferentnoVreme, 
                    VrstaIdentifikacije = @VrstaIdentifikacije, 
                    Identifikacija = @Identifikacija
                WHERE Prodavnica = @Prodavnica 
                  AND Kasa = @Kasa 
                  AND Broj = @Broj
            "

                Using cmd As New SqlCommand(sql, conn)
                    cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = zaglavlje.Prodavnica
                    cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = zaglavlje.Kasa
                    cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = zaglavlje.Broj
                    cmd.Parameters.Add("@VrstaRacuna", SqlDbType.Int).Value = zaglavlje.VrstaRacuna
                    cmd.Parameters.Add("@Transakcija", SqlDbType.Int).Value = zaglavlje.Transakcija
                    cmd.Parameters.Add("@ReferentniDokument", SqlDbType.NVarChar).Value = zaglavlje.ReferentniDokument
                    cmd.Parameters.Add("@ReferentnoVreme", SqlDbType.NVarChar).Value = zaglavlje.ReferentnoVreme
                    cmd.Parameters.Add("@VrstaIdentifikacije", SqlDbType.Int).Value = zaglavlje.VrstaIdentifikacije
                    cmd.Parameters.Add("@Identifikacija", SqlDbType.NVarChar).Value = zaglavlje.Identifikacija

                    cmd.ExecuteNonQuery()
                End Using
            End Using

        Catch ex As SqlException
            resp.Status = "Error"
            resp.Message = "Greška u bazi: " & ex.Message
            Return resp
        Catch ex As Exception
            resp.Status = "Error"
            resp.Message = "Neočekivana greška: " & ex.Message
            Return resp
        End Try

        ' 🔸 Asinhroni API poziv (pozadinski)
        Dim url As String = KonekcijaAPI & "/api/updatefrzaglavlje"

        Dim apiTask As Task = Task.Run(Async Function()
                                           Try
                                               Using httpClient As New HttpClient()
                                                   httpClient.Timeout = TimeSpan.FromSeconds(3)

                                                   Dim json As String = JsonConvert.SerializeObject(zaglavlje)
                                                   Dim content As New StringContent(json, Encoding.UTF8, "application/json")

                                                   Dim response As HttpResponseMessage = Await httpClient.PostAsync(url, content)
                                                   If Not response.IsSuccessStatusCode Then
                                                       resp.Status = "Error"
                                                       resp.Message = "API greška (update zaglavlje): " & response.StatusCode
                                                   End If
                                               End Using
                                           Catch ex As Exception
                                               resp.Status = "Error"
                                               resp.Message = "API greška (update zaglavlje): " & ex.Message
                                           End Try
                                       End Function)

        Return resp
    End Function

    'Public Function SnimiVrstuPlacanja(prodavnica As Integer, kasa As Integer, broj As Integer, vrstaplacanja As Integer, iznos As Double) As Response
    '    Dim lp As Response = New Response
    '    lp.Status = "OK"
    '    lp.Message = "Vrsta placanja je snimljena!"

    '    Try
    '        Dim reader As SqlDataReader

    '        Veza.Open()

    '        Dim cmd As SqlCommand = New SqlCommand("SELECT * FROM FiskalniRacunVrstePlacanja WHERE Prodavnica = " & prodavnica & " 
    '                                                    AND Kasa = " & kasa & " AND Broj = " & broj & " AND VrstaPlacanja = " & vrstaplacanja, Veza)
    '        reader = cmd.ExecuteReader()

    '        If reader.HasRows Then
    '            cmd = New SqlCommand("DELETE FROM FiskalniRacunVrstePlacanja WHERE Prodavnica = " & prodavnica & " 
    '                                    AND Kasa = " & kasa & " AND Broj = " & broj & " AND VrstaPlacanja = " & vrstaplacanja, Veza)
    '            cmd.ExecuteNonQuery()
    '        End If

    '        cmd = New SqlCommand("INSERT INTO FiskalniRacunVrstePlacanja VALUES(@Prodavnica,@Kasa,@Broj,@VrstaPlacanja,@Iznos,@Datum,@BackUp)", Veza)
    '        cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
    '        cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
    '        cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = broj
    '        cmd.Parameters.Add("@VrstaPlacanja", SqlDbType.Int).Value = vrstaplacanja
    '        cmd.Parameters.Add("@Iznos", SqlDbType.[Decimal]).Value = iznos
    '        cmd.Parameters.Add("@Datum", SqlDbType.DateTime).Value = Date.Now
    '        cmd.Parameters.Add("@BackUp", SqlDbType.Bit).Value = False
    '        cmd.ExecuteNonQuery()
    '    Catch e As SqlException
    '        lp.Status = "Error"
    '        lp.Message = e.Message
    '    Catch e As exception

    '    Finally
    '        Veza.Close()
    '    End Try


    '    BekapVrstaPlacanja(prodavnica, kasa, broj, vrstaplacanja, iznos)


    '    Return lp
    'End Function
    Public Function SnimiVrstuPlacanja(prodavnica As Integer, kasa As Integer, broj As Integer, vrstaplacanja As Integer, iznos As Double) As Response
        Dim resp As New Response With {
        .Status = "OK",
        .Message = "Vrsta plaćanja je snimljena!"
    }

        Try
            Using conn As New SqlConnection(connString)
                conn.Open()

                ' 🔸 Proveri da li već postoji
                Dim sqlProvera As String = "
                SELECT COUNT(*) 
                FROM FiskalniRacunVrstePlacanja 
                WHERE Prodavnica = @Prodavnica 
                  AND Kasa = @Kasa 
                  AND Broj = @Broj 
                  AND VrstaPlacanja = @VrstaPlacanja
            "

                Dim postoji As Boolean = False
                Using cmdProvera As New SqlCommand(sqlProvera, conn)
                    cmdProvera.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                    cmdProvera.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
                    cmdProvera.Parameters.Add("@Broj", SqlDbType.Int).Value = broj
                    cmdProvera.Parameters.Add("@VrstaPlacanja", SqlDbType.Int).Value = vrstaplacanja

                    Dim count As Integer = Convert.ToInt32(cmdProvera.ExecuteScalar())
                    postoji = (count > 0)
                End Using

                ' 🔸 Ako postoji, obriši
                If postoji Then
                    Dim sqlDelete As String = "
                    DELETE FROM FiskalniRacunVrstePlacanja 
                    WHERE Prodavnica = @Prodavnica 
                      AND Kasa = @Kasa 
                      AND Broj = @Broj 
                      AND VrstaPlacanja = @VrstaPlacanja
                "
                    Using cmdDelete As New SqlCommand(sqlDelete, conn)
                        cmdDelete.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                        cmdDelete.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
                        cmdDelete.Parameters.Add("@Broj", SqlDbType.Int).Value = broj
                        cmdDelete.Parameters.Add("@VrstaPlacanja", SqlDbType.Int).Value = vrstaplacanja
                        cmdDelete.ExecuteNonQuery()
                    End Using
                End If

                ' 🔸 Ubaci novi zapis
                Dim sqlInsert As String = "
                INSERT INTO FiskalniRacunVrstePlacanja
                    (Prodavnica, Kasa, Broj, VrstaPlacanja, Iznos, Datum, Bekap)
                VALUES
                    (@Prodavnica, @Kasa, @Broj, @VrstaPlacanja, @Iznos, @Datum, @BackUp)
            "

                Using cmdInsert As New SqlCommand(sqlInsert, conn)
                    cmdInsert.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                    cmdInsert.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
                    cmdInsert.Parameters.Add("@Broj", SqlDbType.Int).Value = broj
                    cmdInsert.Parameters.Add("@VrstaPlacanja", SqlDbType.Int).Value = vrstaplacanja
                    cmdInsert.Parameters.Add("@Iznos", SqlDbType.Decimal).Value = iznos
                    cmdInsert.Parameters.Add("@Datum", SqlDbType.DateTime).Value = Date.Now
                    cmdInsert.Parameters.Add("@BackUp", SqlDbType.Bit).Value = False

                    cmdInsert.ExecuteNonQuery()
                End Using
            End Using

        Catch ex As SqlException
            resp.Status = "Error"
            resp.Message = "SQL greška: " & ex.Message
            Return resp
        Catch ex As Exception
            resp.Status = "Error"
            resp.Message = "Neočekivana greška: " & ex.Message
            Return resp
        End Try

        ' 🔸 Pozovi funkciju za bekap (spolja definisana)
        Try
            'BekapVrstaPlacanja(prodavnica, kasa, broj, vrstaplacanja, iznos, Date.Now)
            Dim vp As New VrstePlacanjaFR With {
                .Prodavnica = prodavnica,
                .Kasa = kasa,
                .Broj = broj,
                .VrstaPlacanja = vrstaplacanja,
                .Iznos = iznos,
                .Datum = Date.Now
            }
            Application.ApiSender.Enqueue(vp)
        Catch ex As Exception
            ' Nije kritično, ne ruši program
            Console.WriteLine("Greška u bekapu vrste plaćanja: " & ex.Message)
        End Try

        Return resp
    End Function

    Function BekapVrstaPlacanja(prodavnica As Integer, kasa As Integer, broj As Integer, vrstaplacanja As Integer, iznos As Double, datum As String) As Response
        Dim resp As New Response

        Dim apiTask As Task = Task.Run(Async Function()
                                           Try
                                               Using httpClient As New HttpClient()
                                                   'httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
                                                   httpClient.Timeout = TimeSpan.FromSeconds(3)
                                                   Dim response As HttpResponseMessage = Await httpClient.GetAsync(KonekcijaAPI & "/api/snimivrstuplacanja/" & prodavnica & "/" & kasa & "/" & broj & "/" & vrstaplacanja & "/" & iznos & "/" & datum)
                                                   Dim content As String = Await response.Content.ReadAsStringAsync()
                                                   JsonConvert.PopulateObject(content, resp)

                                                   If response.IsSuccessStatusCode Then
                                                       ApiTaskManager.Instance.ReportResult("Snimi VPlacanja", True, "API success", broj)
                                                   Else
                                                       ApiTaskManager.Instance.ReportResult("Snimi VPlacanja", False, "API failed: " & response.StatusCode.ToString(), broj)
                                                   End If
                                               End Using
                                           Catch ex As Exception
                                               resp.Status = "Error"
                                               resp.Message = "API error: VP " & ex.Message
                                           End Try
                                       End Function)
        Return resp
    End Function

    Function BekapFiskalniRacun(fr As FiskalniRacun) As Response
        Dim resp As New Response
        Dim url As String = KonekcijaAPI & "/api/snimifiskalniracun"


        Dim apiTask2 As Task = Task.Run(Async Function()
                                            Try
                                                Using httpClient As New HttpClient()
                                                    httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
                                                    httpClient.Timeout = TimeSpan.FromSeconds(3) ' shorter timeout

                                                    Dim json As String = JsonConvert.SerializeObject(fr)
                                                    Dim content As New StringContent(json, Encoding.UTF8, "application/json")

                                                    Dim response As HttpResponseMessage = Await httpClient.PostAsync(url, content)

                                                    If response.IsSuccessStatusCode Then
                                                        ApiTaskManager.Instance.ReportResult("Snimi FRacun", True, "API success" & response.ReasonPhrase, fr.Broj)
                                                        resp.Status = "OK"
                                                    Else
                                                        ApiTaskManager.Instance.ReportResult("Snimi FRacun", False, "API failed: " & response.StatusCode.ToString(), fr.Broj)
                                                        resp.Status = "Error"
                                                    End If
                                                End Using
                                            Catch ex As Exception
                                                resp.Status = "Error"
                                                resp.Message = "API error: bekap fr" & ex.Message
                                            End Try
                                        End Function)
        Return resp

    End Function


    Public Function UpdateBrisanjeFRStavke(prodavnica As Integer, kasa As Integer, broj As Integer, rbr As Integer) As Response
        Dim lp As Response = New Response
        lp.Status = "OK"
        lp.Message = "Stavka je obrisana!"

        Try
            Veza.Open()
            Dim cmd As SqlCommand = New SqlCommand("UPDATE FiskalniRacunStavke SET Brisanje = 1 WHERE Prodavnica = @Prodavnica 
                                                    AND Kasa = @Kasa AND Broj = @Broj AND Rbr = @RBR", Veza)
            cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
            cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
            cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = broj
            cmd.Parameters.Add("@RBR", SqlDbType.Int).Value = rbr
            cmd.ExecuteNonQuery()
        Catch e As SqlException
            lp.Status = "Error"
            lp.Message = e.Message
        Finally
            Veza.Close()
        End Try

        Dim apiTask As Task = Task.Run(Async Function()
                                           Try
                                               Using httpClient As New HttpClient()
                                                   'httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
                                                   httpClient.Timeout = TimeSpan.FromSeconds(3) ' shorter timeout
                                                   Dim response As HttpResponseMessage = Await httpClient.GetAsync(KonekcijaAPI & "/api/updatebrisanjefrstavke/" & prodavnica & "/" & kasa & "/" & broj & "/" & rbr)
                                                   Dim content As String = Await response.Content.ReadAsStringAsync()
                                                   JsonConvert.PopulateObject(content, lp)
                                                   If response.IsSuccessStatusCode Then
                                                       ApiTaskManager.Instance.ReportResult("Brisanje stavke", True, "API success", broj)
                                                   Else
                                                       ApiTaskManager.Instance.ReportResult("Brisanje stavke", False, "API failed: " & response.StatusCode.ToString(), broj)
                                                   End If
                                               End Using
                                           Catch ex As Exception
                                               Console.WriteLine("API error brisanje stavke: " & ex.Message)
                                           End Try
                                       End Function)



        Return lp
    End Function
    Public Function UpdateBrisanjeSveFRStavke(prodavnica As Integer, kasa As Integer, broj As Integer) As Response
        Dim lp As Response = New Response
        lp.Status = "OK"
        lp.Message = "Sve stavke su obrisane!"

        Try
            Veza.Open()
            Dim cmd As SqlCommand = New SqlCommand("UPDATE FiskalniRacunStavke SET Brisanje = 1 WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj", Veza)
            cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
            cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
            cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = broj
            cmd.ExecuteNonQuery()
        Catch e As SqlException
            lp.Status = "Error"
            lp.Message = e.Message
        Finally
            Veza.Close()
        End Try

        Dim apiTask As Task = Task.Run(Async Function()
                                           Try
                                               Using httpClient As New HttpClient()
                                                   'httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
                                                   httpClient.Timeout = TimeSpan.FromSeconds(3) ' shorter timeout
                                                   Dim response As HttpResponseMessage = Await httpClient.GetAsync(KonekcijaAPI & "/api/updatebrisanjesvefrstavke/" & prodavnica & "/" & kasa & "/" & broj)
                                                   Dim content As String = Await response.Content.ReadAsStringAsync()
                                                   JsonConvert.PopulateObject(content, lp)
                                                   If response.IsSuccessStatusCode Then
                                                       ApiTaskManager.Instance.ReportResult("Brisanje svih stavki", True, "API success", broj)
                                                   Else
                                                       ApiTaskManager.Instance.ReportResult("brisanje svih stavki", False, "API failed: " & response.StatusCode.ToString(), broj)
                                                   End If
                                               End Using
                                           Catch ex As Exception
                                               Console.WriteLine("API error brisanje sve stavke: " & ex.Message)
                                           End Try
                                       End Function)



        Return lp
    End Function
    Public Function FiskalizacijaRacuna(prodavnica As Integer, kasa As Integer, broj As Integer) As Response
        Dim lp As Response = New Response
        lp.Status = "OK"
        lp.Message = "Fiskalizacija racuna je uspesna!"

        Try
            Veza.Open()
            Dim cmd As SqlCommand = New SqlCommand("UPDATE FiskalniRacun SET Fiskalizovano = 1, VremeFiskalizacije = '" & Date.Now.ToString("yyyy-MM-dd HH:mm:ss") & "' 
                                                    WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj", Veza)
            cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
            cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
            cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = broj
            cmd.ExecuteNonQuery()
        Catch e As SqlException
            lp.Status = "Error"
            lp.Message = e.Message
        Catch e As Exception
            Console.WriteLine(e.Message)
        Finally
            Veza.Close()
        End Try

        'Dim apiTask As Task = Task.Run(Async Function()
        '                                   Try
        '                                       Using httpClient As New HttpClient()
        '                                           'httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
        '                                           httpClient.Timeout = TimeSpan.FromSeconds(3) ' shorter timeout
        '                                           Dim response As HttpResponseMessage = Await httpClient.GetAsync(KonekcijaAPI & "/api/fiskalizacijaracuna/" & prodavnica & "/" & kasa & "/" & broj)
        '                                           Dim content As String = Await response.Content.ReadAsStringAsync()
        '                                           JsonConvert.PopulateObject(content, lp)
        '                                           If response.IsSuccessStatusCode Then
        '                                               ApiTaskManager.Instance.ReportResult("Fiskalizacija", True, "API success", broj)
        '                                           Else
        '                                               ApiTaskManager.Instance.ReportResult("Fiskalizacija", False, "API failed: " & response.StatusCode.ToString(), broj)
        '                                           End If
        '                                       End Using
        '                                   Catch ex As Exception
        '                                       Console.WriteLine("API error fiskalizacija: " & ex.Message)
        '                                   End Try
        '                               End Function)



        Return lp
    End Function

    Public Async Function BrisiSveFRStavke(prodavnica As Integer, kasa As Integer, broj As Integer, Optional api As Boolean = False) As Task(Of Response)
        Dim lp As Response = New Response
        lp.Status = "OK"
        lp.Message = "Sve stavke su obrisane!"

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/brisisvefrstavke/" & prodavnica & "/" & kasa & "/" & broj)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        Else
            Try
                Veza.Open()
                Dim cmd As SqlCommand = New SqlCommand("DELETE FROM FiskalniRacunStavke WHERE AND Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj", Veza)
                cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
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
    Public Async Function BrisiFRStavku(prodavnica As Integer, kasa As Integer, broj As Integer, rbr As Integer, Optional api As Boolean = False) As Task(Of Response)
        Dim lp As Response = New Response
        lp.Status = "OK"
        lp.Message = "Stavka je obrisana!"

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            'httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/brisifrstavku/" & prodavnica & "/" & kasa & "/" & broj & "/" & rbr)
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, lp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        Else
            Try
                Veza.Open()
                Dim cmd As SqlCommand = New SqlCommand("DELETE FROM FiskalniRacunStavke WHERE Prodavnica = @Prodavnica 
                                                        AND Kasa = @Kasa AND Broj = @Broj AND Rbr = @RBR", Veza)
                cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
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


    Public Async Function HealthCheck() As Task(Of Response)
        Dim lp As Response = New Response()

        Dim httpClient = New HttpClient()
        Dim response As HttpResponseMessage

        httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
        Try
            response = Await httpClient.GetAsync(KonekcijaAPI & "/api/healthcheck")
            Dim content As String = Await response.Content.ReadAsStringAsync()
            JsonConvert.PopulateObject(content, lp)
        Catch ex As Exception
            Console.WriteLine(ex.Message)
        End Try

        Return lp
    End Function

#End Region


#Region "Kupci"
    Public Function DajKupca(prodavnica As Integer, pib As Long) As Kupci
        Dim lp As Kupci = New Kupci

        Try
            Using veza As SqlConnection = New SqlConnection(connString)
                veza.Open()
                Using command As SqlCommand = New SqlCommand("SELECT * FROM SifarnikKomitenti WHERE Prodavnica = @Prodavnica AND PIB = @PIB", veza)
                    command.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                    command.Parameters.Add("@PIB", SqlDbType.BigInt).Value = pib
                    command.Parameters.Add("@StatusKupac", SqlDbType.Bit).Value = True
                    command.Parameters.Add("@Pasivan", SqlDbType.Bit).Value = False
                    Using reader As SqlDataReader = command.ExecuteReader()
                        If reader.Read() Then
                            lp.Prodavnica = Convert.ToInt32(reader("Prodavnica"))
                            lp.Sifra = Convert.ToInt32(reader("Sifra"))
                            lp.Naziv = reader("Naziv").ToString()
                            lp.Adresa = reader("Adresa").ToString()
                            lp.Mesto = reader("Mesto").ToString()
                            lp.PIB = reader("PIB").ToString()
                            lp.StatusKupac = Convert.ToBoolean(reader("StatusKupac"))
                            lp.StatusDobavljac = Convert.ToBoolean(reader("StatusDobavljac"))
                            lp.Pasivan = Convert.ToBoolean(reader("Pasivan"))
                            lp.Bekap = Convert.ToBoolean(reader("Bekap"))
                        End If
                    End Using
                End Using
            End Using

        Catch ex As Exception
            Console.WriteLine($"Error fetching article {ex.Message}")
        End Try

        Return lp
    End Function

    Public Function SnimiKupca(kupac As Kupci) As Response
        Dim resp As New Response With {
        .Status = "OK",
        .Message = "Kupac je snimljen!"
    }

        Try
            Using Veza As New SqlConnection(connString)
                Veza.Open()

                ' 🔸 Proveri da li već postoji
                Using cmdProvera As New SqlCommand("Select 1 FROM SifarnikKomitenti WHERE Prodavnica = @Prodavnica And PIB = @PIB", Veza)

                    cmdProvera.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = kupac.Prodavnica
                    cmdProvera.Parameters.Add("@PIB", SqlDbType.BigInt).Value = kupac.PIB

                    Dim postoji As Object = cmdProvera.ExecuteScalar()
                    If postoji IsNot Nothing Then
                        resp.Status = "pib"
                        resp.Message = "Kupac sa tim PIB-om već postoji."
                        Return resp
                    End If
                End Using

                ' 🔸 Ubaci novi zapis
                Dim NovaSifra As Integer = 1
                Dim cmd As New SqlCommand("SELECT MAX(Sifra) AS Poslednji FROM SifarnikKomitenti", Veza)
                Dim reader As SqlDataReader = cmd.ExecuteReader()
                While reader.Read()
                    Dim test As Integer
                    If Integer.TryParse(reader("Poslednji").ToString(), test) Then
                        NovaSifra = Convert.ToInt32(reader("Poslednji").ToString()) + 1
                    End If
                End While


                Dim sqlInsert As String = "INSERT INTO SifarnikKomitenti (Prodavnica, Sifra, Naziv, Adresa, Mesto, PIB, StatusKupac, StatusDobavljac, Pasivan, Bekap)
                        VALUES (@Prodavnica, @Sifra, @Naziv, @Adresa, @Mesto, @PIB, @StatusKupac, @StatusDobavljac, @Pasivan, @Bekap)"

                Using cmdInsert As New SqlCommand(sqlInsert, Veza)
                    cmdInsert.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = kupac.Prodavnica
                    cmdInsert.Parameters.Add("@Sifra", SqlDbType.Int).Value = NovaSifra
                    cmdInsert.Parameters.Add("@Naziv", SqlDbType.NVarChar).Value = kupac.Naziv
                    cmdInsert.Parameters.Add("@Adresa", SqlDbType.NVarChar).Value = kupac.Adresa
                    cmdInsert.Parameters.Add("@Mesto", SqlDbType.NVarChar).Value = kupac.Mesto
                    cmdInsert.Parameters.Add("@PIB", SqlDbType.BigInt).Value = kupac.PIB
                    cmdInsert.Parameters.Add("@StatusKupac", SqlDbType.Bit).Value = kupac.StatusKupac
                    cmdInsert.Parameters.Add("@StatusDobavljac", SqlDbType.Bit).Value = kupac.StatusDobavljac
                    cmdInsert.Parameters.Add("@Pasivan", SqlDbType.Bit).Value = kupac.Pasivan
                    cmdInsert.Parameters.Add("@Bekap", SqlDbType.Bit).Value = kupac.Bekap

                    cmdInsert.ExecuteNonQuery()
                End Using
            End Using

        Catch ex As SqlException
            resp.Status = "Error"
            resp.Message = "SQL greška: " & ex.Message
            Return resp
        Catch ex As Exception
            resp.Status = "Error"
            resp.Message = "Neočekivana greška: " & ex.Message
            Return resp
        End Try

        Return resp
    End Function

#End Region


#Region "Ostalo"

    Public Function DajRecnik() As List(Of Translated)
        Dim lp As New List(Of Translated)

        Veza.Open()
        Dim cmd As New SqlCommand("SELECT * FROM Prevodi ORDER BY Srpski", Veza)
        Dim dr As SqlDataReader = cmd.ExecuteReader()
        While dr.Read()
            lp.Add(New Translated With {.Srpski = dr("Srpski"), .Kineski = dr("Prevod"), .Engleski = ""})
        End While
        dr.Close()
        Veza.Close()

        Return lp
    End Function
    Public Async Function DajNovePrevode(prodavnica As Integer, kasa As Integer) As Task(Of List(Of Translated))
        Dim lp As List(Of Translated) = New List(Of Translated)()

        Dim response As HttpResponseMessage

        'httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
        Try
            response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajnoveprevodezakasu/" & prodavnica & "/" & kasa)
            Dim content As String = Await response.Content.ReadAsStringAsync()
            JsonConvert.PopulateObject(content, lp)
        Catch ex As Exception
            Console.WriteLine(ex.Message)
        End Try

        Return lp
    End Function
    Public Async Function PotvrdaNovihPrevodaZaKasu(arts As List(Of Translated), prodavnica As Integer, kasa As Integer) As Task(Of Response)
        Dim url As String = KonekcijaAPI & "/api/potvrdanovihprevodazakasu/" & prodavnica & "/" & kasa
        Dim resp As New Response

        Dim jsonPayload As String = JsonConvert.SerializeObject(arts)
        Dim content As New StringContent(jsonPayload, Encoding.UTF8, "application/json")
        Dim response As HttpResponseMessage = Await httpClient.PostAsync(url, content)

        If response.IsSuccessStatusCode Then
            Dim responseBody As String = Await response.Content.ReadAsStringAsync()
            JsonConvert.PopulateObject(responseBody, resp)
        Else
            resp.Status = "Error"
            resp.Message = response.ReasonPhrase
        End If

        Return resp
    End Function
    Public Function DajOsnovnePodatke(prodavnica As Integer) As OsnovniPodaci
        Dim lp As OsnovniPodaci = New OsnovniPodaci

        Try
            Veza.Open()
            Using command As SqlCommand = New SqlCommand("SELECT * FROM SifarnikOsnovnihPodataka WHERE Sifra = " & prodavnica & "", Veza)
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
            Console.WriteLine($"Error fetching  {ex.Message}")
        Finally
            Veza.Close()
        End Try

        Return lp
    End Function
    Public Async Function DajSetovanja(Optional api As Boolean = False) As Task(Of Setovanja)
        Dim resp As Setovanja = New Setovanja

        If api Then
            Dim httpClient = New HttpClient()
            Dim response As HttpResponseMessage

            httpClient.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            httpClient.Timeout = TimeSpan.FromSeconds(3)
            Try
                response = Await httpClient.GetAsync(KonekcijaAPI & "/api/dajsetovanjazaprodavnicu")
                Dim content As String = Await response.Content.ReadAsStringAsync()
                JsonConvert.PopulateObject(content, resp)
            Catch ex As Exception
                Console.WriteLine(ex.Message)
            End Try
        Else
            Veza.Open()
            Dim cmd As New SqlCommand("SELECT * FROM SetovanjaZaProdavnicu ", Veza)
            Dim reader As SqlDataReader = cmd.ExecuteReader()
            While reader.Read()
                resp.Prodavnica = Convert.ToInt32(reader("Prodavnica"))
                resp.NazivProdavnice = reader("NazivProdavnice").ToString()
                resp.Vlasnik = Convert.ToInt32(reader("Vlasnik"))
                resp.NazivVlasnika = reader("NazivVlasnika").ToString()
                resp.IPAdresaWEBServera = reader("IPAdresaWEBServera").ToString()
                resp.PIB = reader("PIB").ToString()
                resp.Mesto = reader("Mesto").ToString()
                resp.Adresa = reader("Adresa").ToString()
                resp.MaticniBroj = reader("MaticniBroj").ToString()
            End While
            reader.Close()
            Veza.Close()
        End If

        Return resp
    End Function

    Public Function SnimiSetovanja(prodavnica As Setovanja) As Response
        Dim resp As New Response
        resp.Status = "OK"
        resp.Message = "Setovanja snimljena."

        Try
            Dim reader As SqlDataReader
            Veza.Open()

            Dim cmd As SqlCommand = New SqlCommand("DELETE FROM SetovanjaZaProdavnicu", Veza)
            reader = cmd.ExecuteReader()

            cmd = New SqlCommand("INSERT INTO SetovanjaZaProdavnicu VALUES(@Prodavnica,@NazivProdavnice,@Vlasnik,@NazivVlasnika," _
                    & "@IPAdresaWEBServera,@Mesto,@Adresa,@PIB,@MaticniBroj)", Veza)

            cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica.Prodavnica
            cmd.Parameters.Add("@NazivProdavnice", SqlDbType.NVarChar).Value = prodavnica.NazivProdavnice
            cmd.Parameters.Add("@Vlasnik", SqlDbType.Int).Value = prodavnica.Vlasnik
            cmd.Parameters.Add("@NazivVlasnika", SqlDbType.NVarChar).Value = prodavnica.NazivVlasnika
            cmd.Parameters.Add("@IPAdresaWEBServera", SqlDbType.NVarChar).Value = prodavnica.IPAdresaWEBServera
            cmd.Parameters.Add("@Mesto", SqlDbType.NVarChar).Value = prodavnica.Mesto
            cmd.Parameters.Add("@Adresa", SqlDbType.NVarChar).Value = prodavnica.Adresa
            cmd.Parameters.Add("@PIB", SqlDbType.NVarChar).Value = prodavnica.PIB
            cmd.Parameters.Add("@MaticniBroj", SqlDbType.NVarChar).Value = prodavnica.MaticniBroj
            cmd.ExecuteNonQuery()

        Catch e As SqlException
            resp.Status = "Error"
            resp.Message = e.Message
        Finally
            Veza.Close()
        End Try

        Return resp
    End Function
    Public Async Function SnimiKasu(k As Kasa, Optional api As Boolean = False) As Task(Of Response)
        Dim url As String = KonekcijaAPI & "/api/snimikasu"
        Dim resp As New Response
        resp.Status = "OK"
        resp.Message = "Kasa je snimljena."

        If api = False Then
            Try
                Dim reader As SqlDataReader
                Veza.Open()

                Dim cmd As SqlCommand = New SqlCommand("DELETE FROM SifarnikKasa", Veza)
                reader = cmd.ExecuteReader()

                If reader.HasRows = False Then
                    cmd = New SqlCommand("INSERT INTO SifarnikKasa VALUES(@Prodavnica,@Sifra,@Naziv,@Lozinka,@Pasivan)", Veza)
                    cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = k.Prodavnica
                    cmd.Parameters.Add("@Sifra", SqlDbType.Int).Value = k.Sifra
                    cmd.Parameters.Add("@Naziv", SqlDbType.NVarChar).Value = k.Naziv
                    cmd.Parameters.Add("@Lozinka", SqlDbType.NVarChar).Value = k.Lozinka
                    cmd.Parameters.Add("@Pasivan", SqlDbType.Bit).Value = k.Pasivan
                    cmd.ExecuteNonQuery()
                End If

            Catch e As SqlException
                resp.Status = "Error"
                resp.Message = e.Message
            Finally
                Veza.Close()
            End Try
        Else
            Try
                Using client As New HttpClient()
                    Dim jsonPayload As String = JsonConvert.SerializeObject(k)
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
        End If

        Return resp

    End Function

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
                Using command As SqlCommand = New SqlCommand("SELECT * FROM SifarnikKasa WHERE Prodavnica =@sifraprodavnice 
                                                    And Kasa =@sifrakase And Lozinka =@lozinka", Veza)
                    command.Parameters.AddWithValue("@sifraprodavnice", prodavnica)
                    command.Parameters.AddWithValue("@sifrakase", kasa)
                    command.Parameters.AddWithValue("@lozinka", lozinka)

                    Using reader As SqlDataReader = command.ExecuteReader()
                        If reader.Read() Then
                            lp.Status = "OK"
                            lp.Message = "Login successful"
                            'lp.NivoPristupa = Convert.ToInt32(reader("NivoPristupa"))
                            reader.Close()

                            'Dim cmd As SqlCommand = New SqlCommand("SELECT * FROM SifarnikKasa WHERE RobnaKuca = @robnakuca And Prodavnica =@sifraprodavnice 
                            '                            AND Kasa =@sifrakase", Veza)
                            'cmd.Parameters.AddWithValue("@sifraprodavnice", prodavnica)
                            'cmd.Parameters.AddWithValue("@sifrakase", kasa)
                            'Dim reader2 As SqlDataReader = cmd.ExecuteReader()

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
            ' Ispravka 19.11.2026: ranije je UPDATE isao dok je SqlDataReader jos otvoren na istoj vezi
            ' ("There is already an open DataReader...") - pucalo je cim prevod vec postoji na kasi.
            ' Tekst se poredi TACNO (velika/mala slova, razmaci), kao u programu: tabela je CI.
            Try
                Veza.Open()
                Dim cmd As New SqlCommand(
                    "UPDATE Prevodi SET Prevod = @Prevod " &
                    "WHERE Srpski COLLATE Latin1_General_CS_AS = @Srpski COLLATE Latin1_General_CS_AS AND DATALENGTH(Srpski) = DATALENGTH(@Srpski); " &
                    "IF @@ROWCOUNT = 0 INSERT INTO Prevodi (Srpski, Prevod, Engleski) VALUES (@Srpski, @Prevod, N'');", Veza)
                cmd.Parameters.Add("@Srpski", SqlDbType.NVarChar, -1).Value = If(srpski, "")
                cmd.Parameters.Add("@Prevod", SqlDbType.NVarChar, -1).Value = If(kineski, "")
                cmd.ExecuteNonQuery()
                lp.Status = "OK"
            Catch e As Exception
                lp.Status = "Error"
                lp.Message = e.Message
                Log("Snimanje prevoda '" & srpski & "': " & e.Message)
            Finally
                Veza.Close()
            End Try
        End If

        Return lp
    End Function
    Public Function DajLozinkuKase(prodavnica As Integer, kasa As Integer) As Kasa
        Dim lp As Kasa = New Kasa

        Try
            Veza.Open()
            Using command As SqlCommand = New SqlCommand("SELECT * FROM SifarnikKasa WHERE Prodavnica = " & prodavnica & " AND Kasa = " & kasa, Veza)
                Using reader As SqlDataReader = command.ExecuteReader()
                    While reader.Read()
                        lp.Prodavnica = reader("Prodavnica").ToString()
                        lp.Sifra = reader("Kasa").ToString()
                        lp.Lozinka = reader("Lozinka").ToString()
                    End While
                End Using
            End Using

        Catch ex As Exception
            Console.WriteLine($"Error fetching : {ex.Message}")
        Finally
            Veza.Close()
        End Try

        Return lp
    End Function

    Public Function SnimiPFRFiskalnog(sufPFR As Suf) As Response
        Dim lp As New Response
        Dim reader As SqlDataReader
        lp.Status = "OK"
        lp.Message = "PFR broj snimljen!"

        Try

            Veza.Open()

            Dim cmdPFR As SqlCommand = New SqlCommand("SELECT * FROM FiskalniRacunPFR WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj", Veza)
            cmdPFR.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = sufPFR.Prodavnica
            cmdPFR.Parameters.Add("@Kasa", SqlDbType.Int).Value = sufPFR.Kasa
            cmdPFR.Parameters.Add("@Broj", SqlDbType.Int).Value = sufPFR.Broj
            reader = cmdPFR.ExecuteReader

            If reader.HasRows = False Then
                reader.Close()
                Dim cmd = New SqlCommand("INSERT INTO FiskalniRacunPFR VALUES(@Prodavnica,@Kasa,@Broj,@Field,@Ferror,@InvoiceNumber,@sdcDateTime,
                                    @invoiceCounter,@verificationUrl,@Status,@Iznos,@Refundacija,@BackUp)", Veza)
                cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = sufPFR.Prodavnica
                cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = sufPFR.Kasa
                cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = sufPFR.Broj
                cmd.Parameters.Add("@Field", SqlDbType.NVarChar).Value = sufPFR.field
                cmd.Parameters.Add("@Ferror", SqlDbType.NVarChar).Value = sufPFR.ferror
                cmd.Parameters.Add("@InvoiceNumber", SqlDbType.NVarChar).Value = sufPFR.InvoiceNumber
                cmd.Parameters.Add("@sdcDateTime", SqlDbType.NVarChar).Value = sufPFR.sdcDateTime
                cmd.Parameters.Add("@invoiceCounter", SqlDbType.NVarChar).Value = sufPFR.invoiceCounter
                cmd.Parameters.Add("@verificationUrl", SqlDbType.NVarChar).Value = sufPFR.verificationUrl
                cmd.Parameters.Add("@Status", SqlDbType.NVarChar).Value = sufPFR.Status
                cmd.Parameters.Add("@Iznos", SqlDbType.Decimal).Value = sufPFR.Iznos
                cmd.Parameters.Add("@Refundacija", SqlDbType.Bit).Value = False
                cmd.Parameters.Add("@BackUp", SqlDbType.Bit).Value = False

                cmd.ExecuteNonQuery()

            End If
            reader.Close()

        Catch ex As Exception
            lp.Status = "Error"
            lp.Message = ex.Message
        Finally
            Veza.Close()
        End Try


        Return lp
    End Function

    Public Function UpdatePFR(prodavnica As Integer, kasa As Integer, broj As Integer) As Response
        Dim lp As Response = New Response
        lp.Status = "OK"
        lp.Message = "Sve stavke su obrisane!"

        Try
            Veza.Open()
            Dim cmd As SqlCommand = New SqlCommand("UPDATE FiskalniRacunPFR SET Refundacija = 1 WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj", Veza)
            cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
            cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
            cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = broj
            cmd.ExecuteNonQuery()

            Dim vp As New Suf With {
                .Prodavnica = prodavnica,
                .Kasa = kasa,
                .Broj = broj,
                .Refundacija = True
            }
            Application.ApiSender.Enqueue(vp)

        Catch e As SqlException
            lp.Status = "Error"
            lp.Message = e.Message
        Finally
            Veza.Close()
        End Try

        Return lp
    End Function

    Public Function DajPFRListu(prodavnica As Integer, kasa As Integer) As List(Of Suf)
        Dim lp As List(Of Suf) = New List(Of Suf)()

        Try
            Veza.Open()
            Using command As SqlCommand = New SqlCommand("SELECT * FROM FiskalniRacunPFR ORDER BY Broj DESC", Veza)
                Using reader As SqlDataReader = command.ExecuteReader()
                    While reader.Read()
                        Dim sufLista As Suf = New Suf With {
                                .Prodavnica = Convert.ToInt32(reader("Prodavnica")),
                                .Kasa = Convert.ToInt32(reader("Kasa")),
                                .Broj = Convert.ToInt32(reader("Broj")),
                                .field = reader("field").ToString(),
                                .ferror = reader("error").ToString(),
                                .InvoiceNumber = reader("InvoiceNumber").ToString(),
                                .sdcDateTime = reader("sdcDateTime").ToString(),
                                .invoiceCounter = reader("invoiceCounter").ToString(),
                                .verificationUrl = reader("verificationUrl").ToString(),
                                .Status = reader("Status").ToString(),
                                .Iznos = Convert.ToSingle(reader("Iznos")),
                                .Refundacija = Convert.ToBoolean(reader("Refundacija"))
            }
                        lp.Add(sufLista)
                    End While
                    reader.Close()
                End Using
            End Using

        Catch ex As Exception
            Console.WriteLine($"Error fetching articles: {ex.Message}")
        Finally
            Veza.Close()
        End Try


        Return lp
    End Function

    Public Function DajPredracune(prodavnica As Integer, kasa As Integer) As List(Of Predracuni)
        Dim lp As List(Of Predracuni) = New List(Of Predracuni)()

        Try
            Veza.Open()
            Using command As SqlCommand = New SqlCommand("SELECT dbo.FiskalniRacun.Prodavnica, dbo.FiskalniRacun.Kasa, dbo.FiskalniRacun.Broj, 
                                                dbo.FiskalniRacun.Datum, dbo.FiskalniRacunPFR.InvoiceNumber, dbo.FiskalniRacunPFR.sdcDateTime, 
                                                dbo.FiskalniRacunPFR.Iznos, dbo.FiskalniRacun.VrstaRacuna, dbo.FiskalniRacunPFR.Refundacija AS Predracun 
                                                FROM dbo.FiskalniRacun INNER JOIN dbo.FiskalniRacunPFR 
                                                ON dbo.FiskalniRacun.Prodavnica = dbo.FiskalniRacunPFR.Prodavnica 
                                                AND dbo.FiskalniRacun.Kasa = dbo.FiskalniRacunPFR.Kasa 
                                                AND dbo.FiskalniRacun.Broj = dbo.FiskalniRacunPFR.Broj
                                                WHERE dbo.FiskalniRacun.Prodavnica = @Prodavnica AND dbo.FiskalniRacun.Kasa = @Kasa AND dbo.FiskalniRacun.VrstaRacuna = 4
                                                ORDER BY dbo.FiskalniRacun.Broj DESC", Veza)
                command.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                command.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa

                Using reader As SqlDataReader = command.ExecuteReader()
                    While reader.Read()
                        Dim listaPredracuna As Predracuni = New Predracuni With {
                                .Prodavnica = Convert.ToInt32(reader("Prodavnica")),
                                .Kasa = Convert.ToInt32(reader("Kasa")),
                                .Broj = Convert.ToInt32(reader("Broj")),
                                .Datum = reader("Datum").ToString,
                                .InvoiceNumber = reader("InvoiceNumber").ToString(),
                                .sdcDateTime = reader("sdcDateTime").ToString(),
                                .Iznos = Convert.ToSingle(reader("Iznos")),
                                .VrstaRacuna = Convert.ToInt32(reader("VrstaRacuna")),
                                .Predracun = Convert.ToBoolean(reader("Predracun"))
            }
                        lp.Add(listaPredracuna)
                    End While
                    reader.Close()
                End Using
            End Using

        Catch ex As Exception
            Console.WriteLine($"Error fetching articles: {ex.Message}")
        Finally
            Veza.Close()
        End Try


        Return lp
    End Function

    ' Kasir se prijavljuje samo lozinkom. Ako istu lozinku ima vise razlicitih kasira (razlicita Sifra),
    ' ne zna se ko je to - vraca se prazan Kasir i visestruka = True, umesto da se uzme bilo koji od njih.
    Public Function DajKasira(prodavnica As Integer, lozinka As String, Optional ByRef visestruka As Boolean = False) As Kasir
        Dim lp As Kasir = New Kasir
        visestruka = False

        Try
            Veza.Open()
            Using command As SqlCommand = New SqlCommand("SELECT * FROM SifarnikKasira WHERE Prodavnica = @Prodavnica AND Lozinka = @Lozinka AND ISNULL(Pasivan, 0) = 0", Veza)
                command.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                command.Parameters.Add("@Lozinka", SqlDbType.NVarChar, 20).Value = If(lozinka, "")

                Dim nadjen As Boolean = False
                Using reader As SqlDataReader = command.ExecuteReader()
                    While reader.Read()
                        Dim sifra As Integer = Convert.ToInt32(reader("Sifra"))
                        If nadjen AndAlso sifra <> lp.Sifra Then
                            visestruka = True
                            Exit While
                        End If
                        nadjen = True
                        lp.Prodavnica = Convert.ToInt32(reader("Prodavnica"))
                        lp.Sifra = sifra
                        lp.Ime = reader("Ime").ToString()
                        lp.Lozinka = reader("Lozinka").ToString()
                    End While
                End Using
            End Using

        Catch ex As Exception
            Console.WriteLine($"Error fetching : {ex.Message}")
        Finally
            If Veza.State = ConnectionState.Open Then Veza.Close()
        End Try

        If visestruka Then lp = New Kasir
        Return lp
    End Function


#End Region

#Region "BEKAP"
    Function AzurirajBekapMarkerFRacun(prodavnica As Integer, kasa As Integer, broj As Integer, bekapmarker As Integer) As Response
        Dim resp As New Response
        resp.Status = "OK"
        resp.Message = "Bekap marker azuriran"

        Try
            'Veza.Open()
            'Dim cmd As SqlCommand = New SqlCommand("UPDATE FiskalniRacun SET Bekap = 1 WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj", Veza)
            'cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
            'cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
            'cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = broj
            'cmd.ExecuteNonQuery()
            Using veza As SqlConnection = New SqlConnection(connString)
                veza.Open()
                Using cmd As SqlCommand = New SqlCommand("UPDATE FiskalniRacun SET Bekap = " & bekapmarker & " WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj", veza)
                    cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                    cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
                    cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = broj
                    cmd.ExecuteNonQuery()
                End Using
            End Using
        Catch e As SqlException
            resp.Status = "Error"
            resp.Message = e.Message
        Catch ex As Exception
            Console.WriteLine($"Error fetching articles: {ex.Message}")
            'Finally
            '    Veza.Close()
        End Try

        Return resp
    End Function

    Function AzurirajBekapMarkerFRacun(racun As FiskalniRacun, bekapmarker As Integer) As Response
        Dim resp As New Response
        resp.Status = "OK"
        resp.Message = "Bekap marker azuriran"

        Try
            'Veza.Open()
            'Dim cmd As SqlCommand = New SqlCommand("UPDATE FiskalniRacun SET Bekap = 1 WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj", Veza)
            'cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
            'cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
            'cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = broj
            'cmd.ExecuteNonQuery()
            Using veza As SqlConnection = New SqlConnection(connString)
                veza.Open()
                Using cmd As SqlCommand = New SqlCommand("UPDATE FiskalniRacun SET Bekap = " & bekapmarker & " WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj", veza)
                    cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = racun.Prodavnica
                    cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = racun.Kasa
                    cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = racun.Broj
                    cmd.ExecuteNonQuery()
                End Using
            End Using
        Catch e As SqlException
            resp.Status = "Error"
            resp.Message = e.Message
        Catch ex As Exception
            Console.WriteLine($"Error fetching articles: {ex.Message}")
            'Finally
            '    Veza.Close()
        End Try

        Return resp
    End Function

    Function AzurirajBekapMarkerVPlacanja(prodavnica As Integer, kasa As Integer, broj As Integer) As Response
        Dim resp As New Response
        resp.Status = "OK"
        resp.Message = "Bekap marker azuriran"

        Try
            'Veza.Open()
            'Dim cmd As SqlCommand = New SqlCommand("UPDATE FiskalniRacunVrstePlacanja SET Bekap = 'true' WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj", Veza)
            'cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
            'cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
            'cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = broj
            'cmd.ExecuteNonQuery()
            Using veza As SqlConnection = New SqlConnection(connString)
                veza.Open()
                Using cmd As SqlCommand = New SqlCommand("UPDATE FiskalniRacunVrstePlacanja SET Bekap = 'true' WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj", veza)
                    cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                    cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa
                    cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = broj
                    cmd.ExecuteNonQuery()
                End Using
            End Using
        Catch e As SqlException
            resp.Status = "Error"
            resp.Message = e.Message
        Finally
            Veza.Close()
        End Try

        Return resp
    End Function

    Function AzurirajBekapMarkerVPlacanja(vp As VrstePlacanjaFR, bekapmarker As Boolean) As Response
        Dim resp As New Response
        resp.Status = "OK"
        resp.Message = "Bekap marker azuriran"

        Try
            Using veza As SqlConnection = New SqlConnection(connString)
                veza.Open()
                Using cmd As SqlCommand = New SqlCommand("UPDATE FiskalniRacunVrstePlacanja SET Bekap = @BekapMarker WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj", veza)
                    cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = vp.Prodavnica
                    cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = vp.Kasa
                    cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = vp.Broj
                    cmd.Parameters.Add("@BekapMarker", SqlDbType.Bit).Value = bekapmarker
                    cmd.ExecuteNonQuery()
                End Using
            End Using
        Catch e As SqlException
            resp.Status = "Error"
            resp.Message = e.Message
        Finally
            Veza.Close()
        End Try

        Return resp
    End Function

    Function AzurirajBekapMarkerFRStavka(stavka As FiskalniRacunStavka, bekapmarker As Boolean) As Response
        Dim resp As New Response
        resp.Status = "OK"
        resp.Message = "Bekap marker azuriran"

        Try
            Using veza As SqlConnection = New SqlConnection(connString)
                veza.Open()
                Using cmd As SqlCommand = New SqlCommand("UPDATE FiskalniRacunStavke SET Bekap = @BekapMarker WHERE Prodavnica = @Prodavnica AND 
                                                            Kasa = @Kasa AND Broj = @Broj AND Rbr = @RBR", veza)
                    cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = stavka.Prodavnica
                    cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = stavka.Kasa
                    cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = stavka.Broj
                    cmd.Parameters.Add("@RBR", SqlDbType.Int).Value = stavka.Rbr
                    cmd.Parameters.Add("@BekapMarker", SqlDbType.Int).Value = bekapmarker
                    cmd.ExecuteNonQuery()
                End Using
            End Using
        Catch e As SqlException
            resp.Status = "Error"
            resp.Message = e.Message
        Catch ex As Exception
            Console.WriteLine($"Error fetching articles: {ex.Message}")
            'Finally
            '    Veza.Close()
        End Try

        Return resp
    End Function

    Function AzurirajBekapMarkerFRPFR(pfr As Suf, bekapmarker As Boolean) As Response
        Dim resp As New Response
        resp.Status = "OK"
        resp.Message = "Bekap marker azuriran"

        Try
            Using veza As SqlConnection = New SqlConnection(connString)
                veza.Open()
                Using cmd As SqlCommand = New SqlCommand("UPDATE FiskalniRacunPFR SET Bekap = @BekapMarker WHERE Prodavnica = @Prodavnica AND 
                                                            Kasa = @Kasa AND Broj = @Broj", veza)
                    cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = pfr.Prodavnica
                    cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = pfr.Kasa
                    cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = pfr.Broj
                    cmd.Parameters.Add("@BekapMarker", SqlDbType.Int).Value = bekapmarker
                    cmd.ExecuteNonQuery()
                End Using
            End Using
        Catch e As SqlException
            resp.Status = "Error"
            resp.Message = e.Message
        Catch ex As Exception
            Console.WriteLine($"Error fetching articles: {ex.Message}")
            'Finally
            '    Veza.Close()
        End Try

        Return resp
    End Function

    Function DajZaostaleRacuneZaBekap() As List(Of FiskalniRacun)
        Dim resp As New List(Of FiskalniRacun)

        Try
            Veza.Open()
            Using command As SqlCommand = New SqlCommand("SELECT * From FiskalniRacun WHERE Bekap = 'false'", Veza)
                Using reader As SqlDataReader = command.ExecuteReader()
                    While reader.Read()
                        Dim fr As FiskalniRacun = New FiskalniRacun With {
                                .Prodavnica = Convert.ToInt32(reader("Prodavnica")),
                                .Kasa = Convert.ToInt32(reader("Kasa")),
                                .Broj = Convert.ToInt32(reader("Broj")),
                                .Datum = Convert.ToDateTime(reader("Datum")).ToString("yyyy-MM-dd"),
                                .VrstaRacuna = Convert.ToInt32(reader("VrstaRacuna")),
                                .Transakcija = Convert.ToInt32(reader("Transakcija")),
                                .ReferentniDokument = reader("ReferentniDokument").ToString(),
                                .ReferentnoVreme = reader("ReferentnoVreme").ToString(),
                                .VrstaIdentifikacije = Convert.ToInt32(reader("VrstaIdentifikacije")),
                                .Identifikacija = reader("Identifikacija").ToString(),
                                .VremeFiskalizacije = Convert.ToDateTime(reader("VremeFiskalizacije")).ToString("HH:mm"),
                                .Fiskalizovano = Convert.ToBoolean(reader("Fiskalizovano"))
                            }
                        Dim cmds As SqlCommand = New SqlCommand("SELECT * FROM FiskalniRacunStavke WHERE Prodavnica = " & fr.Prodavnica & " 
                                                                AND Kasa = " & fr.Kasa & " AND Broj = " & fr.Broj, Veza)
                        Dim reader2 As SqlDataReader = cmds.ExecuteReader()

                        While reader2.Read()
                            Dim stavka As FiskalniRacunStavka = New FiskalniRacunStavka With {
                                    .Prodavnica = Convert.ToInt32(reader2("Prodavnica")),
                                    .Kasa = Convert.ToInt32(reader2("Kasa")),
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
                                    .VremeUnosa = Convert.ToDateTime(reader2("VremeUnosa")).ToString("HH:mm"),
                                    .Brisanje = Convert.ToBoolean(reader2("Brisanje")), .IzvorRabata = CitajIzvorRabata(reader2)
                                }
                            fr.Stavke.Add(stavka)
                        End While
                        resp.Add(fr)
                    End While
                End Using
            End Using

        Catch ex As Exception
            Console.WriteLine($"Error fetching articles: {ex.Message}")
        Finally
            Veza.Close()
        End Try

        Return resp
    End Function

    Function DajZaostaleStavkeZaBekap() As List(Of FiskalniRacunStavka)
        Dim resp As New List(Of FiskalniRacunStavka)

        Try
            Veza.Open()
            Using command As SqlCommand = New SqlCommand("SELECT * From FiskalniRacunStavke WHERE Bekap = 'false'", Veza)
                Using reader2 As SqlDataReader = command.ExecuteReader()
                    While reader2.Read()
                        Dim stavka As FiskalniRacunStavka = New FiskalniRacunStavka With {
                                    .Prodavnica = Convert.ToInt32(reader2("Prodavnica")),
                                    .Kasa = Convert.ToInt32(reader2("Kasa")),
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
                                    .VremeUnosa = Convert.ToDateTime(reader2("VremeUnosa")).ToString("HH:mm"),
                                    .Brisanje = Convert.ToBoolean(reader2("Brisanje")), .IzvorRabata = CitajIzvorRabata(reader2)
                                }
                        resp.Add(stavka)
                    End While
                End Using
            End Using

        Catch ex As Exception
            Console.WriteLine($"Error fetching articles: {ex.Message}")
        Finally
            Veza.Close()
        End Try

        Return resp
    End Function

    Function DajZaostaleVPZaBekap() As List(Of VrstePlacanjaFR)
        Dim resp As New List(Of VrstePlacanjaFR)

        Try
            Veza.Open()
            Using command As SqlCommand = New SqlCommand("SELECT * From FiskalniRacunVrstePlacanja WHERE Bekap = 0", Veza)
                Using reader As SqlDataReader = command.ExecuteReader()
                    While reader.Read()
                        Dim fr As VrstePlacanjaFR = New VrstePlacanjaFR With {
                                .Prodavnica = Convert.ToInt32(reader("Prodavnica")),
                                .Kasa = Convert.ToInt32(reader("Kasa")),
                                .Broj = Convert.ToInt32(reader("Broj")),
                                .Datum = reader("Datum").ToString(),
                                .VrstaPlacanja = Convert.ToInt32(reader("VrstaPlacanja")),
                                .Iznos = Convert.ToSingle(reader("Iznos"))
                            }

                        resp.Add(fr)
                    End While
                End Using
            End Using

        Catch ex As Exception
            Console.WriteLine($"Error fetching articles: {ex.Message}")
        Finally
            Veza.Close()
        End Try

        Return resp
    End Function

    Function DajZaostalePFRBrojeveZaBekap() As List(Of Suf)
        Dim resp As New List(Of Suf)

        Try
            Veza.Open()
            Using command As SqlCommand = New SqlCommand("SELECT * From FiskalniRacunPFR WHERE Bekap = 0", Veza)
                Using reader As SqlDataReader = command.ExecuteReader()
                    While reader.Read()
                        Dim fr As Suf = New Suf With {
                                .Prodavnica = Convert.ToInt32(reader("Prodavnica")),
                                .Kasa = Convert.ToInt32(reader("Kasa")),
                                .Broj = Convert.ToInt32(reader("Broj")),
                                .sdcDateTime = reader("sdcDateTime").ToString(),
                                .InvoiceNumber = reader("InvoiceNumber").ToString(),
                                .invoiceCounter = reader("invoiceCounter").ToString(),
                                .verificationUrl = reader("verificationUrl").ToString(),
                                .Status = reader("Status").ToString(),
                                .ferror = reader("error").ToString(),
                                .field = reader("field").ToString(),
                                .Iznos = Convert.ToSingle(reader("Iznos")),
                                .Bekap = Convert.ToBoolean(reader("Bekap"))
                            }

                        resp.Add(fr)
                    End While
                End Using
            End Using

        Catch ex As Exception
            Console.WriteLine($"Error fetching articles: {ex.Message}")
        Finally
            Veza.Close()
        End Try

        Return resp
    End Function

    Public Async Function BekapujFRStavkuAsync(stavka As FiskalniRacunStavka) As Task(Of Response)
        Dim url As String = KonekcijaAPI & "/api/snimifrstavku"
        Dim resp As New Response
        resp.Status = "OK"
        resp.Message = "Stavka je snimljena!"

        Try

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
        Catch e As SqlException
            resp.Status = "Error"
            resp.Message = e.Message
        Finally
            Veza.Close()
        End Try

        Return resp
    End Function

    Function SetujBekapMarkerFRStavka(stavka As FiskalniRacunStavka) As Response
        Dim resp As New Response
        resp.Status = "OK"
        resp.Message = "Bekap marker azuriran"

        Try
            Using veza As SqlConnection = New SqlConnection(connString)
                veza.Open()
                Using cmd As SqlCommand = New SqlCommand("UPDATE FiskalniRacunStavke SET Bekap = 1 WHERE Prodavnica = @Prodavnica AND 
                                                            Kasa = @Kasa AND Broj = @Broj AND Rbr = @RBR", veza)
                    cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = stavka.Prodavnica
                    cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = stavka.Kasa
                    cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = stavka.Broj
                    cmd.Parameters.Add("@RBR", SqlDbType.Int).Value = stavka.Rbr
                    cmd.ExecuteNonQuery()
                End Using
            End Using
        Catch e As SqlException
            resp.Status = "Error"
            resp.Message = e.Message
        Catch ex As Exception
            Console.WriteLine($"Error fetching articles: {ex.Message}")
            'Finally
            '    Veza.Close()
        End Try

        Return resp
    End Function

    Function ReSetujBekapMarkerFRStavka(stavka As FiskalniRacunStavka) As Response
        Dim resp As New Response
        resp.Status = "OK"
        resp.Message = "Bekap marker azuriran"

        Try
            Using veza As SqlConnection = New SqlConnection(connString)
                veza.Open()
                Using cmd As SqlCommand = New SqlCommand("UPDATE FiskalniRacunStavke SET Bekap = 0 WHERE Prodavnica = @Prodavnica AND 
                                                            Kasa = @Kasa AND Broj = @Broj AND Rbr = @RBR", veza)
                    cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = stavka.Prodavnica
                    cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = stavka.Kasa
                    cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = stavka.Broj
                    cmd.Parameters.Add("@RBR", SqlDbType.Int).Value = stavka.Rbr
                    cmd.ExecuteNonQuery()
                End Using
            End Using
        Catch e As SqlException
            resp.Status = "Error"
            resp.Message = e.Message
        Catch ex As Exception
            Console.WriteLine($"Error fetching articles: {ex.Message}")
            'Finally
            '    Veza.Close()
        End Try

        Return resp
    End Function


#End Region



    Public Class LogInResponse
        Public Property Status As String
        Public Property Message As String
        Public Property NivoPristupa As Integer = 0
    End Class

    Public Class Sifarnik
        Public Property Sifra As Integer = 0
        Public Property NazivSrpski As String
        Public Property NazivKineski As String
        Public Property Pasivan As Boolean = False
        Public Property Stopa As Integer = 0

    End Class

    Public Class OsnovniPodaci
        Public Property NazivProdavnice As String
        Public Property Adresa As String
        Public Property Mesto As String
        Public Property PIB As String
        Public Property MaticniBroj As String
    End Class

    Public Class Kasa
        Public Property Prodavnica As Integer
        Public Property Sifra As Integer
        Public Property Naziv As String
        Public Property Lozinka As String
        Public Property Pasivan As Boolean

    End Class


    Public Class Kasir
        Public Property Prodavnica As Integer
        Public Property Sifra As Integer
        Public Property Ime As String
        Public Property Lozinka As String
        Public Property Pasivan As Boolean
    End Class
End Module
