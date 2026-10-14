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

        Try
            Veza.Open()

            Dim cmdArt As SqlCommand = New SqlCommand("INSERT INTO SifarnikKasira (Prodavnica, Sifra, Ime, Lozinka, Pasivan) 
                        VALUES (" & nkasir.Prodavnica & ", " & nkasir.Sifra & ", '" & nkasir.Ime & "', '" & nkasir.Lozinka & "',0)", Veza)
            cmdArt.ExecuteNonQuery()

        Catch e As SqlException
            resp.Status = "Error"
            resp.Message = e.Message
        Finally
            Veza.Close()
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
                                    .Brisanje = Convert.ToBoolean(readerStavke("Brisanje"))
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
                            .Brisanje = Convert.ToBoolean(reader("Brisanje"))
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
                Dim query As String = "Select Prodavnica, Kasa, Broj, Rbr, SifraArtikla, NazivArtikla, JedinicaMere, PDVTarifa, Cena, SUM(Kolicina) As Kolicina, 
                                        Rabat, ProdajnaCena, SUM(Iznos) As Iznos, VremeUnosa, Brisanje, Bekap
                                        FROM dbo.FiskalniRacunStavke
                                        GROUP BY Prodavnica, Kasa, Broj, Rbr, SifraArtikla, NazivArtikla, JedinicaMere, PDVTarifa, Cena, Rabat, ProdajnaCena, 
                                        VremeUnosa, Bekap, Brisanje
                                        HAVING(Prodavnica = @Prodavnica) And (Kasa = @Kasa) And (Broj = @Broj) And (Brisanje = 0) And (SUM(Kolicina) <> 0)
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
                            .Brisanje = Convert.ToBoolean(reader("Brisanje"))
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
                                Cena, Kolicina, Rabat, ProdajnaCena, Iznos, VremeUnosa, Brisanje, Bekap)
                                VALUES (@Prodavnica, @Kasa, @Broj, @RBR, @SifraArtikla, @NazivArtikla, @JedinicaMere, @PDVTarifa,
                                @Cena, @Kolicina, @Rabat, @ProdajnaCena, @Iznos, @VremeUnosa,0, 0)", Veza)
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
                                Cena, Kolicina, Rabat, ProdajnaCena, Iznos, VremeUnosa, Brisanje, Bekap)
                                VALUES (@Prodavnica, @Kasa, @Broj, @RBR, @SifraArtikla, @NazivArtikla, @JedinicaMere, @PDVTarifa,
                                @Cena, @Kolicina, @Rabat, @ProdajnaCena, @Iznos, @VremeUnosa,0, 0)", Veza)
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
                 Cena, Kolicina, Rabat, ProdajnaCena, Iznos, VremeUnosa, Brisanje, Bekap)
                VALUES
                (@Prodavnica, @Kasa, @Broj, @RBR, @SifraArtikla, @NazivArtikla, @JedinicaMere, @PDVTarifa,
                 @Cena, @Kolicina, @Rabat, @ProdajnaCena, @Iznos, @VremeUnosa, @Brisanje, @Bekap)"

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
                    Iznos = @Iznos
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
                    cmd = New SqlCommand("INSERT INTO Prevodi VALUES(@Srpski,@Prevod,@Engleski)", Veza)
                    cmd.Parameters.Add("@Srpski", SqlDbType.NVarChar).Value = srpski
                    cmd.Parameters.Add("@Prevod", SqlDbType.NVarChar).Value = kineski
                    cmd.Parameters.Add("@Engleski", SqlDbType.NVarChar).Value = ""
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

    Public Function DajKasira(prodavnica As Integer, lozinka As String) As Kasir
        Dim lp As Kasir = New Kasir

        Try
            Veza.Open()
            Using command As SqlCommand = New SqlCommand("SELECT * FROM SifarnikKasira WHERE Prodavnica = @Prodavnica AND Lozinka = @Lozinka AND Pasivan=0", Veza)
                command.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica
                command.Parameters.Add("@Lozinka", SqlDbType.VarChar).Value = lozinka

                Using reader As SqlDataReader = command.ExecuteReader()
                    While reader.Read()
                        lp.Prodavnica = reader("Prodavnica").ToString()
                        lp.Sifra = reader("Sifra").ToString()
                        lp.Ime = reader("Ime").ToString()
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
                                    .Brisanje = Convert.ToBoolean(reader2("Brisanje"))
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
                                    .Brisanje = Convert.ToBoolean(reader2("Brisanje"))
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
