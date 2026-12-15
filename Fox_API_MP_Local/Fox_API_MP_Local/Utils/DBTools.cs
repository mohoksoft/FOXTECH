
using DocumentFormat.OpenXml.Drawing.Charts;
using DocumentFormat.OpenXml.Spreadsheet;
using Fox_API_MP_Local.Models;
using Fox_API_MP_Local.Responses;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Newtonsoft.Json;
using System;
using System.Data;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;

namespace Fox_API_MP_Local.Utils
{
	public class DBTool
	{
		SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder();
		SqlConnection connection;

		public DBTool(string conn)
		{
			builder.ConnectionString = conn;
			connection = new SqlConnection(builder.ConnectionString);
		}

		public LogInResponse LoginKasa(int sifraprodavnice, int sifrakase, string lozinka)
		{
			LogInResponse response = new LogInResponse();
			try
			{
				connection.Open();
				using (SqlCommand command = new SqlCommand("SELECT * FROM SifarnikOperatera WHERE Prodavnica =@sifraprodavnice AND "
					+ "Kasa =@sifrakase AND Lozinka =@lozinka", connection))
				{
					command.Parameters.AddWithValue("@sifraprodavnice", sifraprodavnice);
					command.Parameters.AddWithValue("@sifrakase", sifrakase);
					command.Parameters.AddWithValue("@lozinka", lozinka);

					using (SqlDataReader reader = command.ExecuteReader())
					{
						if (reader.Read())
						{
							response.Status = "OK";
							response.Message = "Login successful";
							response.NivoPristupa = Convert.ToInt32(reader["NivoPristupa"]);
							reader.Close();

							SqlCommand cmd = new SqlCommand("SELECT * FROM SifarnikKasa WHERE AND Prodavnica =@sifraprodavnice AND Kasa =@sifrakase", connection);
							cmd.Parameters.AddWithValue("@sifraprodavnice", sifraprodavnice);
							cmd.Parameters.AddWithValue("@sifrakase", sifrakase);
							SqlDataReader reader2 = cmd.ExecuteReader();

							if (reader2.Read())
							{
								response.PFRBroj = reader2["PFRBroj"].ToString() ?? string.Empty;
							}
							else
							{
								response.PFRBroj = string.Empty; // Default value if not found
							}
						}
						else
						{
							response.Status = "Error";
							response.Message = "Invalid credentials";
						}
					}
				}
			}
			catch (Exception ex)
			{
				response.Status = "Error";
				response.Message = ex.Message;
			}
			finally
			{
				connection.Close();
			}
			return response;
		}

		public List<Prodavnica> DajSifarnikProdavnica()
		{
			List<Prodavnica> response = new List<Prodavnica>();
			try
			{
				connection.Open();
				using (SqlCommand command = new SqlCommand("SELECT * FROM SifarnikProdavnica ", connection))
				{

					using (SqlDataReader reader = command.ExecuteReader())
					{
						while (reader.Read())
						{
							Prodavnica prodavnica = new Prodavnica();
							prodavnica.Sifra = Convert.ToInt32(reader["Sifra"]);
							prodavnica.Naziv = reader["Naziv"].ToString();
							prodavnica.Pasivan = Convert.ToBoolean(reader["Pasivan"]);

							response.Add(prodavnica);
						}
					}
				}
			}
			catch (SqlException ex)
			{
				Console.WriteLine($"Error fetching store list: {ex.Message}");
				response[0].Naziv = ex.Message;
			}
			finally
			{
				connection.Close();
			}
			return response;
		}

		public Response SnimiSetovanjaZaProdavnicu(SetovanjaZaProdavnicu sets)
		{
			Response resp = new Response();

			resp.Status = "OK";
			resp.Message = "Setovanja snimljena";

			try
			{
				connection.Open();

				SqlCommand cmd = new SqlCommand("DELETE FROM SetovanjaZaProdavnicu WHERE Prodavnica =@Prodavnica", connection);
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = sets.Prodavnica;
				cmd.ExecuteNonQuery();

				cmd = new SqlCommand("INSERT INTO SetovanjaZaProdavnicu VALUES(@Prodavnica,@NazivProdavnice,@Vlasnik,@NazivVlasnika,"
					+ "@IPAdresaWEBServera,@Mesto,@Adresa,@PIB,@MaticniBroj,@NazivBaze,@EMailZaPromet,@TerminZaPromet,@EMailZaKnjigovodju)", connection);

				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = sets.Prodavnica;
				cmd.Parameters.Add("@NazivProdavnice", SqlDbType.NVarChar).Value = sets.NazivProdavnice;
				cmd.Parameters.Add("@Vlasnik", SqlDbType.Int).Value = sets.Vlasnik;
				cmd.Parameters.Add("@NazivVlasnika", SqlDbType.NVarChar).Value = sets.NazivVlasnika;
				cmd.Parameters.Add("@IPAdresaWEBServera", SqlDbType.NVarChar).Value = sets.IpAdresaWEBServera;
				cmd.Parameters.Add("@Mesto", SqlDbType.NVarChar).Value = sets.Mesto;
				cmd.Parameters.Add("@Adresa", SqlDbType.NVarChar).Value = sets.Adresa;
				cmd.Parameters.Add("@PIB", SqlDbType.NVarChar).Value = sets.Pib;
				cmd.Parameters.Add("@MaticniBroj", SqlDbType.NVarChar).Value = sets.MaticniBroj;
				cmd.Parameters.Add("@NazivBaze", SqlDbType.NVarChar).Value = sets.NazivBaze;
				cmd.Parameters.Add("@EMailZaPromet", SqlDbType.NVarChar).Value = sets.EMailZaPromet;
				cmd.Parameters.Add("@TerminZaPromet", SqlDbType.NVarChar).Value = sets.TerminZaPromet;
				cmd.Parameters.Add("@EMailZaKnjigovodju", SqlDbType.NVarChar).Value = sets.EMailZaKnjigovodju;

				cmd.ExecuteNonQuery();
			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public SetovanjaZaProdavnicu DajSetovanjaZaProdavnicuAsync()
		{
			Exception lastEx = null!;

			for (int i = 0; i < 10; i++)
			{
				try
				{
					return UcitajSetovanja();
				}
				catch (Exception ex)
				{
					lastEx = ex;

					LoggerFile.Log($"Pokusaj {i + 1}/10 neuspesan: {ex.Message}");

					Thread.Sleep(5000);
				}
			}

			throw new Exception("Nije moguce ucitati setovanja iz baze.", lastEx);
		}

		private SetovanjaZaProdavnicu UcitajSetovanja()
		{
			SetovanjaZaProdavnicu resp = new SetovanjaZaProdavnicu();

			try
			{
				
				connection.Open();

				using (SqlCommand command = new SqlCommand("SELECT * From SetovanjaZaProdavnicu", connection))
				{
					using (SqlDataReader reader = command.ExecuteReader())
					{
						while (reader.Read())
						{
							resp.Prodavnica = Convert.ToInt32(reader["Prodavnica"]);
							resp.NazivProdavnice = reader["NazivProdavnice"].ToString();
							resp.Vlasnik = Convert.ToInt32(reader["Vlasnik"]);
							resp.NazivVlasnika = reader["NazivVlasnika"].ToString();
							resp.IpAdresaWEBServera = reader["IPAdresaWEBServera"].ToString();
							resp.Pib = reader["PIB"].ToString();
							resp.Mesto = reader["Mesto"].ToString();
							resp.Adresa = reader["Adresa"].ToString();
							resp.MaticniBroj = reader["MaticniBroj"].ToString();
							resp.NazivBaze = reader["NazivBaze"].ToString();
							resp.EMailZaPromet = reader["EmailZaPromet"].ToString();
							resp.TerminZaPromet = reader["TerminZaPromet"].ToString();
							resp.EMailZaKnjigovodju = reader["EmailZaKnjigovodju"].ToString();
						}
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error setovanja za prodavnicu: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public List<Kasa> DajSifarnikKasa()
		{
			List<Kasa> response = new List<Kasa>();
			try
			{
				connection.Open();
				using (SqlCommand command = new SqlCommand("SELECT * FROM SifarnikKasa", connection))
				{

					using (SqlDataReader reader = command.ExecuteReader())
					{
						while (reader.Read())
						{
							Kasa prodavnica = new Kasa();
							prodavnica.Prodavnica = Convert.ToInt32(reader["Prodavnica"]);
							prodavnica.Lozinka = reader["Lozinka"].ToString();
							prodavnica.Sifra = Convert.ToInt32(reader["Sifra"]);
							prodavnica.Naziv = reader["Naziv"].ToString();
							prodavnica.Pasivan = Convert.ToBoolean(reader["Pasivan"]);

							response.Add(prodavnica);
						}
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error fetching store list: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return response;
		}

		public Response SnimiKasu(Kasa kasa)
		{
			Response resp = new Response();

			resp.Status = "OK";
			resp.Message = "Kasa snimljena";

			try
			{
				SqlDataReader reader;
				connection.Open();

				SqlCommand cmd = new SqlCommand("SELECT * FROM SifarnikKasa WHERE Naziv = @Naziv", connection);
				cmd.Parameters.Add("@Naziv", SqlDbType.NVarChar).Value = kasa.Naziv;
				reader = cmd.ExecuteReader();

				if (reader.HasRows)
				{
					resp.Status = "Error";
					resp.Message = "Kasa sa tim nazivom vec postoji";
				}
				else
				{
					int NoviRBR = 1;
					cmd = new SqlCommand("SELECT MAX(Sifra) AS Poslednji FROM SifarnikKasa", connection);
					reader = cmd.ExecuteReader();
					while (reader.Read())
					{
						int test;
						if (int.TryParse(reader["Poslednji"].ToString(), out test))
							NoviRBR = Convert.ToInt32(reader["Poslednji"].ToString()) + 1;
					}

					cmd = new SqlCommand("INSERT INTO SifarnikKasa VALUES(@Prodavnica,@Sifra,@Naziv,@Lozinka,@Pasivan)", connection);
					cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = kasa.Prodavnica;
					cmd.Parameters.Add("@Sifra", SqlDbType.Int).Value = NoviRBR;
					cmd.Parameters.Add("@Naziv", SqlDbType.NVarChar).Value = kasa.Naziv;
					cmd.Parameters.Add("@Lozinka", SqlDbType.NVarChar).Value = kasa.Lozinka;
					cmd.Parameters.Add("@Pasivan", SqlDbType.Bit).Value = kasa.Pasivan;
					cmd.ExecuteNonQuery();
					resp.Message = NoviRBR.ToString();
				}
			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public List<Prodavnica> DajSifarnikRobnihKuca()
		{
			List<Prodavnica> response = new List<Prodavnica>();
			try
			{
				connection.Open();
				using (SqlCommand command = new SqlCommand("SELECT * FROM SifarnikRobnihKuca ", connection))
				{

					using (SqlDataReader reader = command.ExecuteReader())
					{
						while (reader.Read())
						{
							Prodavnica prodavnica = new Prodavnica();
							prodavnica.Sifra = Convert.ToInt32(reader["Sifra"]);
							prodavnica.Naziv = reader["Naziv"].ToString();
							prodavnica.Pasivan = Convert.ToBoolean(reader["Pasivan"]);

							response.Add(prodavnica);
						}
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error fetching store list: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return response;
		}

		public List<Translated> DajRecnik()
		{
			List<Translated> resp = new List<Translated>();

			try
			{
				SqlDataReader reader;
				connection.Open();

				SqlCommand cmd = new SqlCommand("SELECT * FROM Prevodi ORDER BY Srpski", connection);
				reader = cmd.ExecuteReader();

				while (reader.Read())
				{
					Translated prod = new Translated();
					prod.Srpski = reader["Srpski"].ToString();
					prod.Kineski = reader["Prevod"].ToString();
					resp.Add(prod);
				}
			}
			catch (SqlException e)
			{
				Console.WriteLine(e.Message);
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public Response SnimiRecnik(List<Translated> recnik)
		{
			Response resp = new Response();

			resp.Status = "OK";
			resp.Message = "Recnik snimljen";

			try
			{
				SqlDataReader reader;
				connection.Open();

				foreach (var r in recnik)
				{
					SqlCommand cmd = new SqlCommand("SELECT * FROM Prevodi WHERE Srpski =@Srpski", connection);
					cmd.Parameters.Add("@Srpski", SqlDbType.NVarChar).Value = r.Srpski;
					reader = cmd.ExecuteReader();

					if (reader.HasRows)
					{
						while (reader.Read())
						{
							cmd = new SqlCommand("UPDATE Prevodi SET Prevod =@Prevod WHERE Srpski =@Srpski", connection);
							cmd.Parameters.Add("@Srpski", SqlDbType.NVarChar).Value = r.Srpski;
							cmd.Parameters.Add("@Prevod", SqlDbType.NVarChar).Value = r.Kineski;
							cmd.ExecuteNonQuery();
						}
					}
					else
					{
						cmd = new SqlCommand("INSERT INTO Prevodi VALUES(@Srpski,@Prevod)", connection);
						cmd.Parameters.Add("@Srpski", SqlDbType.NVarChar).Value = r.Srpski;
						cmd.Parameters.Add("@Prevod", SqlDbType.NVarChar).Value = r.Kineski;
						cmd.ExecuteNonQuery();
					}
				}
			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public List<Translated> DajNovePrevodeZaKasu(int prodavnica, int kasa)
		{
			List<Translated> resp = new List<Translated>();

			try
			{
				SqlDataReader reader;
				connection.Open();

				SqlCommand cmd = new SqlCommand("SELECT Srpski, Prevod FROM dbo.Prevodi WHERE " +
					"(Srpski NOT IN (SELECT Srpski FROM dbo.PreuzetiNoviPrevodi AS PreuzetiNoviPrevodi WHERE Kasa = " + kasa + "))", connection);
				reader = cmd.ExecuteReader();

				while (reader.Read())
				{
					Translated prod = new Translated();
					prod.Srpski = reader["Srpski"].ToString();
					prod.Kineski = reader["Prevod"].ToString();
					resp.Add(prod);
				}
			}
			catch (SqlException e)
			{
				Console.WriteLine(e.Message);
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public Response PotvrdaNovihPrevodaZaKasu(List<Translated> recnik, int prodavnica, int kasa)
		{
			Response resp = new Response();

			resp.Status = "OK";
			resp.Message = "Recnik snimljen";

			try
			{
				connection.Open();

				foreach (var r in recnik)
				{
					SqlCommand cmd = new SqlCommand("INSERT INTO PreuzetiNoviPrevodi VALUES(@Srpski,@Prodavnica,@Kasa)", connection);
					cmd.Parameters.Add("@Srpski", SqlDbType.NVarChar).Value = r.Srpski;
					cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
					cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa;
					cmd.ExecuteNonQuery();
				}
			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public Response SnimiRec(string Srpski, string Kineski)
		{
			Response resp = new Response();

			resp.Status = "OK";
			resp.Message = "Recnik snimljen";

			try
			{
				SqlDataReader reader;
				connection.Open();

				SqlCommand cmd = new SqlCommand("SELECT * FROM Prevodi WHERE Srpski =@Srpski", connection);
				cmd.Parameters.Add("@Srpski", SqlDbType.NVarChar).Value = Srpski;
				reader = cmd.ExecuteReader();

				if (reader.HasRows)
				{
					while (reader.Read())
					{
						cmd = new SqlCommand("UPDATE Prevodi SET Prevod =@Prevod WHERE Srpski =@Srpski", connection);
						cmd.Parameters.Add("@Srpski", SqlDbType.NVarChar).Value = Srpski;
						cmd.Parameters.Add("@Prevod", SqlDbType.NVarChar).Value = Kineski;
						cmd.ExecuteNonQuery();
					}
				}
				else
				{
					cmd = new SqlCommand("INSERT INTO Prevodi VALUES(@Srpski,@Prevod,'')", connection);
					cmd.Parameters.Add("@Srpski", SqlDbType.NVarChar).Value = Srpski;
					cmd.Parameters.Add("@Prevod", SqlDbType.NVarChar).Value = Kineski;
					cmd.ExecuteNonQuery();
				}
			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public List<FiskalniRacun> DajFRPeriod(int prodavnica, int kasa, string pfr, string datumod, string datumdo)
		{
			List<FiskalniRacun> resp = new List<FiskalniRacun>();

			try
			{
				connection.Open();
				using (SqlCommand command = new SqlCommand("SELECT * From FiskalniRacun WHERE Prodavnica = " + prodavnica + " AND Kasa = " + kasa + " AND Datum BETWEEN '"
					+ datumod + "' AND '" + datumdo + "' AND PFR = '" + pfr + "' ORDER BY Datum", connection))
				{
					using (SqlDataReader reader = command.ExecuteReader())
					{
						double UkupanIznos = 0;
						while (reader.Read())
						{
							FiskalniRacun fr = new FiskalniRacun
							{
								Prodavnica = Convert.ToInt32(reader["Prodavnica"]),
								Kasa = Convert.ToInt32(reader["Kasa"]),
								Broj = Convert.ToInt32(reader["Broj"]),
								Datum = reader["Datum"].ToString(),
								VrstaRacuna = Convert.ToInt32(reader["VrstaRacuna"]),
								Transakcija = Convert.ToInt32(reader["Transakcija"]),
								VremeFiskalizacije = reader["VremeFiskalizacije"].ToString(),
								Fiskalizovano = Convert.ToBoolean(reader["Fiskalizovano"]),
							};
							SqlCommand cmds = new SqlCommand("SELECT * FROM FiskalniRacunStavke WHERE Prodavnica = " + fr.Prodavnica + " AND Kasa = " + fr.Kasa
								+ " AND Broj = " + fr.Broj + " AND Brisanje = 0", connection);
							SqlDataReader reader2 = cmds.ExecuteReader();
							UkupanIznos = 0;
							while (reader2.Read())
							{
								FiskalniRacunStavka stavka = new FiskalniRacunStavka
								{
									Prodavnica = Convert.ToInt32(reader2["Prodavnica"]),
									Kasa = Convert.ToInt32(reader2["Kasa"]),
									Broj = Convert.ToInt32(reader2["Broj"]),
									SifraArtikla = Convert.ToInt32(reader2["SifraArtikla"]),
									NazivArtikla = reader2["NazivArtikla"].ToString(),
									JedinicaMere = reader2["JedinicaMere"].ToString(),
									PDVTarifa = Convert.ToInt32(reader2["PDVTarifa"]),
									Kolicina = Convert.ToSingle(reader2["Kolicina"]),
									Rabat = Convert.ToSingle(reader2["Rabat"]),
									Cena = Convert.ToSingle(reader2["Cena"]),
									ProdajnaCena = Convert.ToSingle(reader2["ProdajnaCena"]),
									Iznos = Convert.ToSingle(reader2["Iznos"]),
									VremeUnosa = reader2["VremeUnosa"].ToString(),
									Brisanje = Convert.ToBoolean(reader2["Brisanje"])

								};
								UkupanIznos += Convert.ToSingle(reader2["Iznos"]);
								fr.Stavke.Add(stavka);
							}
							fr.Iznos = UkupanIznos;
							resp.Add(fr);
						}
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error fr period: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public List<PrometPeriod> DajPrometZaPeriod(int prodavnica, string datumod, string datumdo)
		{
			List<PrometPeriod> resp = new List<PrometPeriod>();
			SqlCommand command;
			try
			{
				connection.Open();
				using (command = new SqlCommand("SELECT * FROM dbo.PregledPrometaUPeriodu(@od,@do)", connection))
					command.Parameters.AddWithValue("@od", datumod);
					command.Parameters.AddWithValue("@do", datumdo);

				{
					using (SqlDataReader reader = command.ExecuteReader())
					{
						while (reader.Read())
						{
							PrometPeriod fr = new PrometPeriod
							{
								Prodavnica = prodavnica,
								Kasa = 0,
								Sifra = Convert.ToInt32(reader["Sifra"]),
								NazivSrpski = Convert.ToString(reader["NazivSrpski"]),
								NazivKineski = Convert.ToString(reader["NazivKineski"]),
                                UlazPrePerioda = Convert.ToDecimal(reader["UlazPrePerioda"]),
                                LokacijaPrePerioda = Convert.ToString(reader["LokacijaPrePerioda"]),
                                ProdajaPrePerioda = Convert.ToDecimal(reader["ProdajaPrePerioda"]),
                                UlazUPeriodu = Convert.ToDecimal(reader["UlazUPeriodu"]),
                                LokacijaUPeriodu = Convert.ToString(reader["LokacijaUPeriodu"]),
                                ProdajaUPeriodu = Convert.ToDecimal(reader["ProdajaUPeriodu"]),
                                IznosUPeriodu = Convert.ToDecimal(reader["IznosUPeriodu"]),
                                Stanje = Convert.ToDecimal(reader["Stanje"])
							};
							resp.Add(fr);
						}
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error promet za period: {ex.Message}");
				LoggerFile.Log($"Error promet za period: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public List<PrometDBF> DajPrometZaDBF(int prodavnica, string datumod, string datumdo)
		{
			List<PrometDBF> resp = new List<PrometDBF>();
			SqlCommand command;
			try
			{
				connection.Open();
				using (command = new SqlCommand("SELECT dbo.FiskalniRacun.Prodavnica, dbo.FiskalniRacun.Kasa, dbo.FiskalniRacun.Broj, dbo.FiskalniRacun.Datum, " +
					"dbo.FiskalniRacunStavke.SifraArtikla, dbo.FiskalniRacunStavke.NazivArtikla, SUM(dbo.FiskalniRacunStavke.Kolicina) AS Kolicina, " +
					"dbo.FiskalniRacunStavke.Cena, dbo.FiskalniRacunStavke.Rabat, dbo.FiskalniRacunStavke.ProdajnaCena, SUM(dbo.FiskalniRacunStavke.Iznos) AS Iznos, " +
					"dbo.FiskalniRacun.Fiskalizovano " +
					"FROM dbo.FiskalniRacun INNER JOIN dbo.FiskalniRacunStavke ON dbo.FiskalniRacun.Prodavnica = dbo.FiskalniRacunStavke.Prodavnica AND " +
					"dbo.FiskalniRacun.Kasa = dbo.FiskalniRacunStavke.Kasa AND dbo.FiskalniRacun.Broj = dbo.FiskalniRacunStavke.Broj " +
					"WHERE (dbo.FiskalniRacunStavke.Brisanje = 0) " +
					"GROUP BY dbo.FiskalniRacun.Prodavnica, dbo.FiskalniRacun.Kasa, dbo.FiskalniRacun.Broj, dbo.FiskalniRacun.Datum, dbo.FiskalniRacunStavke.SifraArtikla, " +
					"dbo.FiskalniRacunStavke.NazivArtikla, dbo.FiskalniRacunStavke.Cena, dbo.FiskalniRacunStavke.Rabat, dbo.FiskalniRacunStavke.ProdajnaCena, " +
					"dbo.FiskalniRacun.Fiskalizovano " +
					"HAVING (dbo.FiskalniRacun.Datum BETWEEN CONVERT(DATETIME, @od, 102) AND CONVERT(DATETIME, @do, 102)) AND dbo.FiskalniRacun.Prodavnica = @Prodavnica", connection))
					command.Parameters.AddWithValue("@od", datumod);
				command.Parameters.AddWithValue("@do", datumdo);
				command.Parameters.AddWithValue("@Prodavnica", prodavnica);

				{
					using (SqlDataReader reader = command.ExecuteReader())
					{
						while (reader.Read())
						{
							PrometDBF fr = new PrometDBF
							{
								Prodavnica = Convert.ToInt32(reader["Prodavnica"]),
								Kasa = Convert.ToInt32(reader["Kasa"]),
								Broj = Convert.ToInt32(reader["Broj"]),
								Datum = Convert.ToDateTime(reader["Datum"]),
								SifraArtikla = Convert.ToInt32(reader["SifraArtikla"]),
								NazivArtikla = Convert.ToString(reader["NazivArtikla"]),
								Cena = Convert.ToDecimal(reader["Cena"]),
								Rabat = Convert.ToDecimal(reader["Rabat"]),
								Kolicina = Convert.ToDecimal(reader["Kolicina"]),
								ProdajnaCena = Convert.ToDecimal(reader["ProdajnaCena"]),
								Iznos = Convert.ToDecimal(reader["Iznos"]),
								Fiskalizovano = Convert.ToBoolean(reader["Fiskalizovano"])
							};
							resp.Add(fr);
						}
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error promet za period: {ex.Message}");
				LoggerFile.Log($"Error promet za period: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public List<Promet> DajPrometZaDan(int prodavnica, string datum)
		{
			List<Promet> resp = new List<Promet>();

			try
			{
				connection.Open();
				using (SqlCommand command = new SqlCommand("SELECT fr.Prodavnica, fr.Kasa, SUM(CASE WHEN fr.Fiskalizovano = 1 THEN frs.Iznos ELSE 0 END) AS ZbirFiskalizovano," +
					"SUM(CASE WHEN fr.Fiskalizovano = 0 THEN frs.Iznos ELSE 0 END) AS ZbirNefiskalizovano," +
					"SUM(frs.Iznos) AS UkupnoNaKasi FROM [FOXTECH_MP].[dbo].[FiskalniRacun] fr " +
					"JOIN [FOXTECH_MP].[dbo].[FiskalniRacunStavke] frs ON fr.Prodavnica = frs.Prodavnica AND fr.Kasa = frs.Kasa AND fr.Broj = frs.Broj " +
					"WHERE fr.Datum = '" + datum + "' AND frs.Brisanje = 0 GROUP BY  " +
					"fr.Prodavnica, fr.Kasa ORDER BY  fr.Prodavnica, fr.Kasa;", connection))
				{
					using (SqlDataReader reader = command.ExecuteReader())
					{
						while (reader.Read())
						{
							Promet fr = new Promet
							{
								Prodavnica = Convert.ToInt32(reader["Prodavnica"]),
								Kasa = Convert.ToInt32(reader["Kasa"]),
								ZbirFiskalizovano = Convert.ToDecimal(reader["ZbirFiskalizovano"]),
								ZbirNeFiskalizovano = Convert.ToDecimal(reader["ZbirNefiskalizovano"]),
								UkupnoZaKasu = Convert.ToDecimal(reader["UkupnoNaKasi"])
							};
							resp.Add(fr);
						}
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error promet za period: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public FiskalniRacun DajFRZaBroj(int prodavnica, int kasa, string pfr, int broj)
		{
			FiskalniRacun resp = new FiskalniRacun();

			try
			{
				connection.Open();
				using (SqlCommand command = new SqlCommand("SELECT * From FiskalniRacun WHERE Prodavnica = " + prodavnica + " AND Kasa = " + kasa
					+ " AND Broj = " + broj, connection))
				{
					using (SqlDataReader reader = command.ExecuteReader())
					{
						double UkupanIznos = 0;
						while (reader.Read())
						{
							FiskalniRacun fr = new FiskalniRacun
							{
								Prodavnica = Convert.ToInt32(reader["Prodavnica"]),
								Kasa = Convert.ToInt32(reader["Kasa"]),
								Broj = Convert.ToInt32(reader["Broj"]),
								Datum = reader["Datum"].ToString(),
								VrstaRacuna = Convert.ToInt32(reader["VrstaRacuna"]),
								Transakcija = Convert.ToInt32(reader["Transakcija"]),
								VremeFiskalizacije = reader["VremeFiskalizacije"].ToString(),
								Fiskalizovano = Convert.ToBoolean(reader["Fiskalizovano"]),
							};
							SqlCommand cmds = new SqlCommand("SELECT * FROM FiskalniRacunStavke Prodavnica = " + fr.Prodavnica + " AND Kasa = " + fr.Kasa
								+ " AND Broj = " + fr.Broj + " AND Brisanje = 0", connection);
							SqlDataReader reader2 = cmds.ExecuteReader();
							UkupanIznos = 0;
							while (reader2.Read())
							{
								FiskalniRacunStavka stavka = new FiskalniRacunStavka
								{
									Prodavnica = Convert.ToInt32(reader2["Prodavnica"]),
									Kasa = Convert.ToInt32(reader2["Kasa"]),
									Broj = Convert.ToInt32(reader2["Broj"]),
									RBR = Convert.ToInt32(reader2["Rbr"]),
									SifraArtikla = Convert.ToInt32(reader2["SifraArtikla"]),
									NazivArtikla = reader2["NazivArtikla"].ToString(),
									JedinicaMere = reader2["JedinicaMere"].ToString(),
									PDVTarifa = Convert.ToInt32(reader2["PDVTarifa"]),
									Kolicina = Convert.ToSingle(reader2["Kolicina"]),
									Rabat = Convert.ToSingle(reader2["Rabat"]),
									Cena = Convert.ToSingle(reader2["Cena"]),
									Iznos = Convert.ToSingle(reader2["Iznos"]),
									VremeUnosa = reader2["VremeUnosa"].ToString(),
									Brisanje = Convert.ToBoolean(reader2["Brisanje"])

								};
								UkupanIznos += Convert.ToSingle(reader2["Iznos"]);
								fr.Stavke.Add(stavka);
							}
							fr.Iznos = UkupanIznos;
							resp = fr;
						}
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error fr za broj: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public List<FiskalniRacunStavka> DajFRStavkeZaBroj(int robnakuca, int prodavnica, int kasa, string pfr, int broj)
		{
			List<FiskalniRacunStavka> resp = new List<FiskalniRacunStavka>();

			try
			{
				connection.Open();
				using (SqlCommand command = new SqlCommand("SELECT * FROM FiskalniRacunStavke WHERE Prodavnica = " + prodavnica + " AND Kasa = " + kasa
								+ " AND Broj = " + broj + " AND Brisanje = 0", connection))
				{
					using (SqlDataReader reader2 = command.ExecuteReader())
					{
						double UkupanIznos = 0;

						while (reader2.Read())
						{
							FiskalniRacunStavka stavka = new FiskalniRacunStavka
							{
								Prodavnica = Convert.ToInt32(reader2["Prodavnica"]),
								Kasa = Convert.ToInt32(reader2["Kasa"]),
								Broj = Convert.ToInt32(reader2["Broj"]),
								RBR = Convert.ToInt32(reader2["Rbr"]),
								SifraArtikla = Convert.ToInt32(reader2["SifraArtikla"]),
								NazivArtikla = reader2["NazivArtikla"].ToString(),
								JedinicaMere = reader2["JedinicaMere"].ToString(),
								PDVTarifa = Convert.ToInt32(reader2["PDVTarifa"]),
								Kolicina = Convert.ToSingle(reader2["Kolicina"]),
								Rabat = Convert.ToSingle(reader2["Rabat"]),
								Cena = Convert.ToSingle(reader2["Cena"]),
								ProdajnaCena = Convert.ToSingle(reader2["ProdajnaCena"]),
								Iznos = Convert.ToSingle(reader2["Iznos"]),
								VremeUnosa = reader2["VremeUnosa"].ToString(),
								Brisanje = Convert.ToBoolean(reader2["Brisanje"])

							};
							UkupanIznos += Convert.ToSingle(reader2["Iznos"]);
							resp.Add(stavka);
						}
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error fr stavke za broj: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public Response SnimiFRZaglavlje(FiskalniRacun zaglavlje)
		{
			Response resp = new Response();

			resp.Status = "OK";
			resp.Message = "Fiskalni racun zaglavlje snimljen";

			try
			{
				SqlDataReader reader;

				connection.Open();

				SqlCommand cmd = new SqlCommand("SELECT * FROM FiskalniRacun WHERE Prodavnica = " + zaglavlje.Prodavnica
					+ " AND Kasa = " + zaglavlje.Kasa + " AND Broj = " + zaglavlje.Broj, connection);
				reader = cmd.ExecuteReader();

				if (reader.HasRows == false)
				{
					//cmd = new SqlCommand("SELECT * FROM FiskalniRacunStavke WHERE Prodavnica = " + zaglavlje.Prodavnica
					//+ " AND Kasa = " + zaglavlje.Kasa + " AND Broj = " + zaglavlje.Broj, connection);
					//reader = cmd.ExecuteReader();

					//if (reader.HasRows)
					//{
					cmd = new SqlCommand("INSERT INTO FiskalniRacun VALUES(@Prodavnica,@Kasa,@Broj,@Datum,@VrstaRacuna,@Transakcija,"
						+ "@ReferentniDokument,@ReferentnoVreme,@VrstaIdentifikacije,@Identifikacija,@VremeFiskalizacije,@Fiskalizovano,@BackUp)", connection);
					cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = zaglavlje.Prodavnica;

					cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = zaglavlje.Kasa;

					cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = zaglavlje.Broj;

					cmd.Parameters.Add("@Datum", SqlDbType.Date).Value = zaglavlje.Datum;

					cmd.Parameters.Add("@VrstaRacuna", SqlDbType.Int).Value = zaglavlje.VrstaRacuna;

					cmd.Parameters.Add("@Transakcija", SqlDbType.Int).Value = zaglavlje.Transakcija;

					cmd.Parameters.Add("@ReferentniDokument", SqlDbType.NVarChar).Value = zaglavlje.ReferentniDokument;

					cmd.Parameters.Add("@ReferentnoVreme", SqlDbType.NVarChar).Value = zaglavlje.ReferentnoVreme;

					cmd.Parameters.Add("@VrstaIdentifikacije", SqlDbType.Int).Value = zaglavlje.VrstaIdentifikacije;

					cmd.Parameters.Add("@Identifikacija", SqlDbType.NVarChar).Value = zaglavlje.Identifikacija;

					cmd.Parameters.Add("@VremeFiskalizacije", SqlDbType.DateTime).Value = zaglavlje.VremeFiskalizacije;

					cmd.Parameters.Add("@Fiskalizovano", SqlDbType.Bit).Value = zaglavlje.Fiskalizovano;

					cmd.Parameters.Add("@BackUp", SqlDbType.Bit).Value = false;
					cmd.ExecuteNonQuery();
					//}
				}
				else
				{
					resp.Message = "Fiskalni racun sa tim brojem vec postoji";
				}
			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public Response FiskalizacijaRacuna(int prodavnica, int kasa, int broj)
		{
			Response resp = new Response();
			resp.Status = "OK";
			resp.Message = "Fiskalni racun fiskalizovan";
			try
			{
				connection.Open();
				SqlCommand cmd = new SqlCommand("UPDATE FiskalniRacun SET Fiskalizovano = 1, VremeFiskalizacije = '" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
					+ "' WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa "
					+ "AND Broj = @Broj", connection);
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa;
				cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = broj;
				cmd.ExecuteNonQuery();
			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public Response DajFRNoviBroj(int prodavnica, int kasa, string pfr)
		{
			Response resp = new Response();
			resp.Status = "OK";
			resp.Message = "Novi broj racuna";
			try
			{
				SqlDataReader reader;
				connection.Open();
				SqlCommand cmd = new SqlCommand("SELECT MAX(Broj) AS Poslednji FROM FiskalniRacun WHERE Prodavnica = " + prodavnica
					+ " AND Kasa = " + kasa + " AND PFR = '" + pfr + "'", connection);
				reader = cmd.ExecuteReader();
				int NoviBroj = 1;
				while (reader.Read())
				{
					int test;
					if (int.TryParse(reader["Poslednji"].ToString(), out test))
						NoviBroj = Convert.ToInt32(reader["Poslednji"].ToString()) + 1;
				}
				resp.Message = NoviBroj.ToString();
			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public Response SnimiFRStavku(FiskalniRacunStavka stavka)
		{
			Response resp = new Response();

			resp.Status = "OK";
			resp.Message = "Fiskalni racun stavka snimljen";

			try
			{
				SqlDataReader reader;
				connection.Open();

				SqlCommand cmd = new SqlCommand("SELECT * FROM FiskalniRacunStavke WHERE Prodavnica = "
					+ stavka.Prodavnica + " AND Kasa = " + stavka.Kasa + " AND Broj = " + stavka.Broj + " AND SifraArtikla = "
					+ stavka.SifraArtikla + " AND Brisanje = 0 AND RBR = " + stavka.RBR, connection);
				reader = cmd.ExecuteReader();

				if (reader.HasRows)
				{
					cmd = new SqlCommand("UPDATE FiskalniRacunStavke SET Kolicina = @Kolicina, Iznos = @Iznos, Rabat = @Rabat, Cena = @Cena, ProdajnaCena = @ProdajnaCena, "
						+ "Brisanje = @Brisanje WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj AND SifraArtikla = @SifraArtikla AND RBR = @RBR", connection);
					cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = stavka.Prodavnica;
					cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = stavka.Kasa;
					cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = stavka.Broj;
					cmd.Parameters.Add("@SifraArtikla", SqlDbType.Int).Value = stavka.SifraArtikla;
					cmd.Parameters.Add("@Kolicina", SqlDbType.Decimal).Value = stavka.Kolicina;
					cmd.Parameters.Add("@Iznos", SqlDbType.Decimal).Value = stavka.Iznos;
					cmd.Parameters.Add("@Rabat", SqlDbType.Decimal).Value = stavka.Rabat;
					cmd.Parameters.Add("@Cena", SqlDbType.Decimal).Value = stavka.Cena;
					cmd.Parameters.Add("@ProdajnaCena", SqlDbType.Decimal).Value = stavka.ProdajnaCena;
					cmd.Parameters.Add("@Rbr", SqlDbType.Int).Value = stavka.RBR;
					cmd.Parameters.Add("@Brisanje", SqlDbType.Bit).Value = stavka.Brisanje;
					cmd.ExecuteNonQuery();
				}
				else
				{
					//int NoviRBR = 1;
					//cmd = new SqlCommand("SELECT MAX(RBR) AS Poslednji FROM FiskalniRacunStavke WHERE Prodavnica = " + stavka.Prodavnica
					//+ " AND Kasa = " + stavka.Kasa + " AND Broj = " + stavka.Broj, connection);
					//reader = cmd.ExecuteReader();
					//while (reader.Read())
					//{
					//	int test;
					//	if (int.TryParse(reader["Poslednji"].ToString(), out test))
					//		NoviRBR = Convert.ToInt32(reader["Poslednji"].ToString()) + 1;
					//}

					cmd = new SqlCommand("INSERT INTO FiskalniRacunStavke VALUES(@Prodavnica,@Kasa,@Broj,@Rbr,@SifraArtikla,@NazivArtikla,@JedinicaMere,"
						+ "@PDVTarifa,@Cena,@Kolicina,@Rabat,@ProdajnaCena,@Iznos,@VremeUnosa,@Brisanje,@Bekap)", connection);
					cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = stavka.Prodavnica;
					cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = stavka.Kasa;
					cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = stavka.Broj;
					cmd.Parameters.Add("@Rbr", SqlDbType.Int).Value = stavka.RBR;
					cmd.Parameters.Add("@SifraArtikla", SqlDbType.Int).Value = stavka.SifraArtikla;
					cmd.Parameters.Add("@NazivArtikla", SqlDbType.NVarChar).Value = stavka.NazivArtikla;
					cmd.Parameters.Add("@JedinicaMere", SqlDbType.NVarChar).Value = stavka.JedinicaMere;
					cmd.Parameters.Add("@PDVTarifa", SqlDbType.Int).Value = stavka.PDVTarifa;
					cmd.Parameters.Add("@Kolicina", SqlDbType.Decimal).Value = stavka.Kolicina;
					cmd.Parameters.Add("@Rabat", SqlDbType.Decimal).Value = stavka.Rabat;
					cmd.Parameters.Add("@Cena", SqlDbType.Decimal).Value = stavka.Cena;
					cmd.Parameters.Add("@ProdajnaCena", SqlDbType.Decimal).Value = stavka.ProdajnaCena;
					cmd.Parameters.Add("@Iznos", SqlDbType.Decimal).Value = stavka.Iznos;
					cmd.Parameters.Add("@VremeUnosa", SqlDbType.DateTime).Value = stavka.VremeUnosa;
					cmd.Parameters.Add("@Brisanje", SqlDbType.Bit).Value = stavka.Brisanje;
					cmd.Parameters.Add("@Bekap", SqlDbType.Bit).Value = stavka.Bekap;
					cmd.ExecuteNonQuery();
				}
			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public Response SnimiFRStavkuBekap(FiskalniRacunStavka stavka)
		{
			Response resp = new Response();

			resp.Status = "OK";
			resp.Message = "Fiskalni racun stavka snimljen";

			try
			{
				SqlDataReader reader;
				connection.Open();

				SqlCommand cmd = new SqlCommand("SELECT * FROM FiskalniRacunStavke WHERE Prodavnica = "
					+ stavka.Prodavnica + " AND Kasa = " + stavka.Kasa + " AND Broj = " + stavka.Broj + " AND SifraArtikla = "
					+ stavka.SifraArtikla + " AND Rbr = " + stavka.RBR, connection);
				reader = cmd.ExecuteReader();

				if (!reader.HasRows)
				{

					cmd = new SqlCommand("INSERT INTO FiskalniRacunStavke VALUES(@Prodavnica,@Kasa,@Broj,@Rbr,@SifraArtikla,@NazivArtikla,@JedinicaMere,"
						+ "@PDVTarifa,@Kolicina,@Rabat,@Cena,@ProdajnaCena,@Iznos,@VremeUnosa,@Brisanje,0)", connection);
					cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = stavka.Prodavnica;
					cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = stavka.Kasa;
					cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = stavka.Broj;
					cmd.Parameters.Add("@Rbr", SqlDbType.Int).Value = stavka.RBR;
					cmd.Parameters.Add("@SifraArtikla", SqlDbType.Int).Value = stavka.SifraArtikla;
					cmd.Parameters.Add("@NazivArtikla", SqlDbType.NVarChar).Value = stavka.NazivArtikla;
					cmd.Parameters.Add("@JedinicaMere", SqlDbType.NVarChar).Value = stavka.JedinicaMere;
					cmd.Parameters.Add("@PDVTarifa", SqlDbType.Int).Value = stavka.PDVTarifa;
					cmd.Parameters.Add("@Kolicina", SqlDbType.Decimal).Value = stavka.Kolicina;
					cmd.Parameters.Add("@Rabat", SqlDbType.Decimal).Value = stavka.Rabat;
					cmd.Parameters.Add("@Cena", SqlDbType.Decimal).Value = stavka.Cena;
					cmd.Parameters.Add("@ProdajnaCena", SqlDbType.Decimal).Value = stavka.ProdajnaCena;
					cmd.Parameters.Add("@Iznos", SqlDbType.Decimal).Value = stavka.Iznos;
					cmd.Parameters.Add("@VremeUnosa", SqlDbType.DateTime).Value = stavka.VremeUnosa;
					cmd.Parameters.Add("@Brisanje", SqlDbType.Bit).Value = stavka.Brisanje;
					cmd.ExecuteNonQuery();
				}
			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public Response UpdateFRStavke(FiskalniRacunStavka stavka)
		{
			Response resp = new Response();

			resp.Status = "OK";
			resp.Message = "Fiskalni racun stavka azurirana";

			try
			{
				connection.Open();

				SqlCommand cmd = new SqlCommand("UPDATE FiskalniRacunStavke SET Kolicina = @Kolicina, Iznos = @Iznos, Cena = @Cena "
						+ "WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj "
						+ "AND SifraArtikla = @SifraArtikla AND RBR = @RBR", connection);

				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = stavka.Prodavnica;
				cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = stavka.Kasa;
				cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = stavka.Broj;
				cmd.Parameters.Add("@RBR", SqlDbType.Int).Value = stavka.RBR;
				cmd.Parameters.Add("@SifraArtikla", SqlDbType.Int).Value = stavka.SifraArtikla;
				cmd.Parameters.Add("@Kolicina", SqlDbType.Decimal).Value = stavka.Kolicina;
				cmd.Parameters.Add("@Iznos", SqlDbType.Decimal).Value = stavka.Iznos;
				cmd.Parameters.Add("@Cena", SqlDbType.Decimal).Value = stavka.Cena;
				cmd.ExecuteNonQuery();

			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public async Task<Response> SnimiFRStavkuAsync(FiskalniRacunStavka stavka)
		{
			Response resp = new Response
			{
				Status = "OK",
				Message = "Fiskalni racun stavka snimljen"
			};

			try
			{
				await connection.OpenAsync();

				// PROVERA DA LI POSTOJI
				using (SqlCommand cmdCheck = new SqlCommand(
					@"SELECT 1 FROM FiskalniRacunStavke 
						WHERE Prodavnica = @Prodavnica 
						AND Kasa = @Kasa 
						AND Broj = @Broj 
						AND SifraArtikla = @SifraArtikla 
						AND RBR = @RBR", connection))
				{
					cmdCheck.Parameters.AddWithValue("@Prodavnica", stavka.Prodavnica);
					cmdCheck.Parameters.AddWithValue("@Kasa", stavka.Kasa);
					cmdCheck.Parameters.AddWithValue("@Broj", stavka.Broj);
					cmdCheck.Parameters.AddWithValue("@SifraArtikla", stavka.SifraArtikla);
					cmdCheck.Parameters.AddWithValue("@RBR", stavka.RBR);

					var exists = await cmdCheck.ExecuteScalarAsync();

					if (exists != null)
					{
						// UPDATE
						using (SqlCommand cmdUpdate = new SqlCommand(
							@"UPDATE FiskalniRacunStavke 
							SET Kolicina = @Kolicina, 
							Iznos = @Iznos, 
							Rabat = @Rabat, 
							Cena = @Cena, 
							ProdajnaCena = @ProdajnaCena,
							Brisanje = @Brisanje 
								WHERE Prodavnica = @Prodavnica 
								AND Kasa = @Kasa 
								AND Broj = @Broj 
								AND SifraArtikla = @SifraArtikla 
								AND RBR = @RBR", connection))
						{
							cmdUpdate.Parameters.AddWithValue("@Prodavnica", stavka.Prodavnica);
							cmdUpdate.Parameters.AddWithValue("@Kasa", stavka.Kasa);
							cmdUpdate.Parameters.AddWithValue("@Broj", stavka.Broj);
							cmdUpdate.Parameters.AddWithValue("@SifraArtikla", stavka.SifraArtikla);
							cmdUpdate.Parameters.AddWithValue("@RBR", stavka.RBR);
							cmdUpdate.Parameters.AddWithValue("@Kolicina", stavka.Kolicina);
							cmdUpdate.Parameters.AddWithValue("@Iznos", stavka.Iznos);
							cmdUpdate.Parameters.AddWithValue("@Rabat", stavka.Rabat);
							cmdUpdate.Parameters.AddWithValue("@Cena", stavka.Cena);
							cmdUpdate.Parameters.AddWithValue("@ProdajnaCena", stavka.ProdajnaCena);
							cmdUpdate.Parameters.AddWithValue("@Brisanje", stavka.Brisanje);

							await cmdUpdate.ExecuteNonQueryAsync();
						}
					}
					else
					{
						// INSERT
						using (SqlCommand cmdInsert = new SqlCommand(
							@"INSERT INTO FiskalniRacunStavke
								VALUES(@Prodavnica,@Kasa,@Broj,@Rbr,@SifraArtikla,@NazivArtikla,@JedinicaMere,
									@PDVTarifa,@Cena,@Kolicina,@Rabat,@ProdajnaCena,@Iznos, @VremeUnosa,@Brisanje,0)", connection))
						{
							cmdInsert.Parameters.AddWithValue("@Prodavnica", stavka.Prodavnica);
							cmdInsert.Parameters.AddWithValue("@Kasa", stavka.Kasa);
							cmdInsert.Parameters.AddWithValue("@Broj", stavka.Broj);
							cmdInsert.Parameters.AddWithValue("@Rbr", stavka.RBR);
							cmdInsert.Parameters.AddWithValue("@SifraArtikla", stavka.SifraArtikla);
							cmdInsert.Parameters.AddWithValue("@NazivArtikla", stavka.NazivArtikla);
							cmdInsert.Parameters.AddWithValue("@JedinicaMere", stavka.JedinicaMere);
							cmdInsert.Parameters.AddWithValue("@PDVTarifa", stavka.PDVTarifa);
							cmdInsert.Parameters.AddWithValue("@Cena", stavka.Cena);
							cmdInsert.Parameters.AddWithValue("@Kolicina", stavka.Kolicina);
							cmdInsert.Parameters.AddWithValue("@Rabat", stavka.Rabat);
							cmdInsert.Parameters.AddWithValue("@ProdajnaCena", stavka.ProdajnaCena);
							cmdInsert.Parameters.AddWithValue("@Iznos", stavka.Iznos);
							bool isValidTime = TimeSpan.TryParse(stavka.VremeUnosa, out TimeSpan time);
							if (isValidTime)
							{
								cmdInsert.Parameters.Add("@VremeUnosa", SqlDbType.DateTime).Value = stavka.VremeUnosa;
							}
							else
							{
								cmdInsert.Parameters.Add("@VremeUnosa", SqlDbType.DateTime).Value = DateTime.Now;
							}
							cmdInsert.Parameters.AddWithValue("@Brisanje", stavka.Brisanje);

							await cmdInsert.ExecuteNonQueryAsync();
						}
					}
				}
			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				await connection.CloseAsync();
			}

			return resp;
		}

		public async Task<Response> SnimiPFRFiskalnogAsync(Suf sufPFR)
		{
			var resp = new Response
			{
				Status = "OK",
				Message = "Vrsta placanja snimljena"
			};

			await connection.OpenAsync();

			await using var transaction = await connection.BeginTransactionAsync();

			try
			{
				var mergeSql = @"
MERGE FiskalniRacunPFR AS target
USING (VALUES (
    @Prodavnica, @Kasa, @Broj, @Field,@Ferror, @InvoiceNumber, @sdcDateTime, @invoiceCounter, @verificationUrl, @Status,
    @Iznos,@Bekap, @Refundacija
)) AS source (
    Prodavnica, Kasa, Broj, Field,error, InvoiceNumber, sdcDateTime, invoiceCounter, verificationUrl, Status,
    Iznos,Bekap, Refundacija
)
ON target.Prodavnica = source.Prodavnica
AND target.Kasa = source.Kasa
AND target.Broj = source.Broj

WHEN MATCHED THEN
    UPDATE SET
        Refundacija = source.Refundacija

WHEN NOT MATCHED THEN
    INSERT (
        Prodavnica, Kasa, Broj, Field, error, InvoiceNumber, sdcDateTime, invoiceCounter, verificationUrl, Status,
        Iznos, Bekap,Refundacija
    )
    VALUES (
        source.Prodavnica, source.Kasa, source.Broj, source.field, source.error, source.InvoiceNumber, source.sdcDateTime, source.invoiceCounter, source.verificationUrl, source.Status,
        source.Iznos, 0,0
    );";

				await using (var cmd = new SqlCommand(mergeSql, connection, (SqlTransaction)transaction))
				{
					cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = sufPFR.Prodavnica;
					cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = sufPFR.Kasa;
					cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = sufPFR.Broj;
					cmd.Parameters.Add("@Field", SqlDbType.NVarChar).Value = sufPFR.@field ?? (object)DBNull.Value;
					cmd.Parameters.Add("@Ferror", SqlDbType.NVarChar).Value = sufPFR.ferror ?? (object)DBNull.Value;
					cmd.Parameters.Add("@InvoiceNumber", SqlDbType.NVarChar).Value = sufPFR.InvoiceNumber ?? (object)DBNull.Value;
					cmd.Parameters.Add("@sdcDateTime", SqlDbType.NVarChar).Value = sufPFR.sdcDateTime ?? (object)DBNull.Value;
					cmd.Parameters.Add("@invoiceCounter", SqlDbType.NVarChar).Value = sufPFR.invoiceCounter ?? (object)DBNull.Value;
					cmd.Parameters.Add("@verificationUrl", SqlDbType.NVarChar).Value = sufPFR.verificationUrl ?? (object)DBNull.Value;
					cmd.Parameters.Add("@Status", SqlDbType.NVarChar).Value = sufPFR.Status ?? (object)DBNull.Value;
					cmd.Parameters.Add("@Iznos", SqlDbType.Decimal).Value = sufPFR.Iznos;
					cmd.Parameters.Add("@Bekap", SqlDbType.Bit).Value = false;
					cmd.Parameters.Add("@Refundacija", SqlDbType.Bit).Value = sufPFR.Refundacija;

					await cmd.ExecuteNonQueryAsync();
				}

				await transaction.CommitAsync();
			}
			catch (Exception ex)
			{
				await transaction.RollbackAsync();
				resp.Status = "Error";
				resp.Message = ex.Message;
			}
			finally
			{
				await connection.CloseAsync();
			}

			return resp;
		}

		//public async Task<Response> SnimiPFRFiskalnogAsync(Suf sufPFR)
		//{
		//	var lp = new Response();
		//	lp.Status = "OK";
		//	lp.Message = "PFR broj snimljen!";

		//	try
		//	{
		//		await connection.OpenAsync();
		//		var cmd = new SqlCommand(@"INSERT INTO FiskalniRacunPFR VALUES(@Prodavnica,@Kasa,@Broj,@Field,@Ferror,@InvoiceNumber,@sdcDateTime,
		//                              @invoiceCounter,@verificationUrl,@Status,@Iznos,@BackUp)", connection);
		//		cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = sufPFR.Prodavnica;
		//		cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = sufPFR.Kasa;
		//		cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = sufPFR.Broj;
		//		cmd.Parameters.Add("@Field", SqlDbType.NVarChar).Value = sufPFR.@field;
		//		cmd.Parameters.Add("@Ferror", SqlDbType.NVarChar).Value = sufPFR.ferror;
		//		cmd.Parameters.Add("@InvoiceNumber", SqlDbType.NVarChar).Value = sufPFR.InvoiceNumber;
		//		cmd.Parameters.Add("@sdcDateTime", SqlDbType.NVarChar).Value = sufPFR.sdcDateTime;
		//		cmd.Parameters.Add("@invoiceCounter", SqlDbType.NVarChar).Value = sufPFR.invoiceCounter;
		//		cmd.Parameters.Add("@verificationUrl", SqlDbType.NVarChar).Value = sufPFR.verificationUrl;
		//		cmd.Parameters.Add("@Status", SqlDbType.NVarChar).Value = sufPFR.Status;
		//		cmd.Parameters.Add("@Iznos", SqlDbType.Decimal).Value = sufPFR.Iznos;
		//		cmd.Parameters.Add("@BackUp", SqlDbType.Bit).Value = false;

		//		cmd.ExecuteNonQuery();

		//	}
		//	catch (Exception ex)
		//	{
		//		lp.Status = "Error";
		//		lp.Message = ex.Message;
		//	}
		//	finally
		//	{
		//		await connection.CloseAsync();
		//	}

		//	return lp;
		//}

		public async Task<Response> AzurirajPFRFiskalnogAsync(Suf sufPFR)
		{
			var lp = new Response();
			lp.Status = "OK";
			lp.Message = "PFR broj ažuriran!";
			try
			{
				await connection.OpenAsync();
				var cmd = new SqlCommand(@"UPDATE FiskalniRacunPFR SET Refundacija = 1 WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj)", connection);
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = sufPFR.Prodavnica;
				cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = sufPFR.Kasa;
				cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = sufPFR.Broj;

				cmd.ExecuteNonQuery();

			}
			catch (Exception ex)
			{
				lp.Status = "Error";
				lp.Message = ex.Message;
			}
			finally
			{
				await connection.CloseAsync();
			}

			return lp;
		}

		public Response SnimiFiskalniRacun(FiskalniRacun zaglavlje)
		{
			Response resp = new Response();

			resp.Status = "OK";
			resp.Message = "Fiskalni racun snimljen";

			try
			{
				SqlDataReader reader;

				connection.Open();

				SqlCommand cmd = new SqlCommand("SELECT * FROM FiskalniRacun WHERE Prodavnica = " + zaglavlje.Prodavnica
					+ " AND Kasa = " + zaglavlje.Kasa + " AND Broj = " + zaglavlje.Broj, connection);
				reader = cmd.ExecuteReader();

				if (reader.HasRows == false)
				{
					cmd = new SqlCommand("INSERT INTO FiskalniRacun VALUES(@Prodavnica,@Kasa,@Broj,@Datum,@VrstaRacuna,@Transakcija,"
							+ "@ReferentniDokument,@ReferentnoVreme,@VrstaIdentifikacije,@Identifikacija,@VremeFiskalizacije,@Fiskalizovano,@BackUp)", connection);
					cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = zaglavlje.Prodavnica;
					cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = zaglavlje.Kasa;
					cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = zaglavlje.Broj;
					cmd.Parameters.Add("@Datum", SqlDbType.Date).Value = zaglavlje.Datum;
					cmd.Parameters.Add("@VrstaRacuna", SqlDbType.Int).Value = zaglavlje.VrstaRacuna;
					cmd.Parameters.Add("@Transakcija", SqlDbType.Int).Value = zaglavlje.Transakcija;
					cmd.Parameters.Add("@ReferentniDokument", SqlDbType.NVarChar).Value = zaglavlje.ReferentniDokument;
					cmd.Parameters.Add("@ReferentnoVreme", SqlDbType.NVarChar).Value = zaglavlje.ReferentnoVreme;
					cmd.Parameters.Add("@VrstaIdentifikacije", SqlDbType.Int).Value = zaglavlje.VrstaIdentifikacije;
					cmd.Parameters.Add("@Identifikacija", SqlDbType.NVarChar).Value = zaglavlje.Identifikacija;
					cmd.Parameters.Add("@VremeFiskalizacije", SqlDbType.DateTime).Value = zaglavlje.VremeFiskalizacije;
					cmd.Parameters.Add("@Fiskalizovano", SqlDbType.Bit).Value = zaglavlje.Fiskalizovano;
					cmd.Parameters.Add("@BackUp", SqlDbType.Bit).Value = false;
					cmd.ExecuteNonQuery();

					connection.Close();
					foreach (var s in zaglavlje.Stavke)
					{
						SnimiFRStavkuBekap(s);
					}

				}
				else
				{
					cmd = new SqlCommand("UPDATE FiskalniRacun SET Fiskalizovano = @Fiskalizovano, VremeFiskalizacije = @VremeFiskalizacije " +
						"WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj", connection);
					cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = zaglavlje.Prodavnica;
					cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = zaglavlje.Kasa;
					cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = zaglavlje.Broj;
					cmd.Parameters.Add("@Fiskalizovano", SqlDbType.Bit).Value = zaglavlje.Fiskalizovano;
					cmd.Parameters.Add("@VremeFiskalizacije", SqlDbType.DateTime).Value = zaglavlje.VremeFiskalizacije;
					cmd.ExecuteNonQuery();
				}
			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public async Task<Response> SnimiFiskalniRacunAsync(FiskalniRacun zaglavlje)
		{
			var resp = new Response
			{
				Status = "OK",
				Message = "Fiskalni racun snimljen"
			};

			await connection.OpenAsync();

			await using var transaction = await connection.BeginTransactionAsync();

			try
			{
				var mergeSql = @"
        MERGE FiskalniRacun AS target
        USING (VALUES (
            @Prodavnica, @Kasa, @Broj, @Datum, @VrstaRacuna,
            @Transakcija, @ReferentniDokument, @ReferentnoVreme,
            @VrstaIdentifikacije, @Identifikacija,
            @VremeFiskalizacije, @Fiskalizovano, @Bekap, @Kasir
        )) AS source (
            Prodavnica, Kasa, Broj, Datum, VrstaRacuna,
            Transakcija, ReferentniDokument, ReferentnoVreme,
            VrstaIdentifikacije, Identifikacija,
            VremeFiskalizacije, Fiskalizovano, Bekap, Kasir
        )
        ON target.Prodavnica = source.Prodavnica
        AND target.Kasa = source.Kasa
        AND target.Broj = source.Broj

        WHEN MATCHED THEN
            UPDATE SET
                Fiskalizovano = source.Fiskalizovano,
                VremeFiskalizacije = source.VremeFiskalizacije

        WHEN NOT MATCHED THEN
            INSERT (
                Prodavnica, Kasa, Broj, Datum, VrstaRacuna,
                Transakcija, ReferentniDokument, ReferentnoVreme,
                VrstaIdentifikacije, Identifikacija,
                VremeFiskalizacije, Fiskalizovano, Bekap, Kasir
            )
            VALUES (
                source.Prodavnica, source.Kasa, source.Broj, source.Datum, source.VrstaRacuna,
                source.Transakcija, source.ReferentniDokument, source.ReferentnoVreme,
                source.VrstaIdentifikacije, source.Identifikacija,
                source.VremeFiskalizacije, source.Fiskalizovano, 0, source.Kasir
            );";

				await using (var cmd = new SqlCommand(mergeSql, connection, (SqlTransaction)transaction))
				{
					cmd.Parameters.AddWithValue("@Prodavnica", zaglavlje.Prodavnica);
					cmd.Parameters.AddWithValue("@Kasa", zaglavlje.Kasa);
					cmd.Parameters.AddWithValue("@Broj", zaglavlje.Broj);
					cmd.Parameters.AddWithValue("@Datum", Globals.ParseDatumString(zaglavlje.Datum!));
					cmd.Parameters.AddWithValue("@VrstaRacuna", zaglavlje.VrstaRacuna);
					cmd.Parameters.AddWithValue("@Transakcija", zaglavlje.Transakcija);
					cmd.Parameters.AddWithValue("@ReferentniDokument", zaglavlje.ReferentniDokument ?? (object)DBNull.Value);
					cmd.Parameters.AddWithValue("@ReferentnoVreme", zaglavlje.ReferentnoVreme ?? (object)DBNull.Value);
					cmd.Parameters.AddWithValue("@VrstaIdentifikacije", zaglavlje.VrstaIdentifikacije);
					cmd.Parameters.AddWithValue("@Identifikacija", zaglavlje.Identifikacija ?? (object)DBNull.Value);
					cmd.Parameters.AddWithValue("@VremeFiskalizacije", zaglavlje.VremeFiskalizacije);
					cmd.Parameters.AddWithValue("@Fiskalizovano", zaglavlje.Fiskalizovano);
					cmd.Parameters.AddWithValue("@Bekap", false);
					cmd.Parameters.AddWithValue("@Kasir", zaglavlje.Kasir);

					await cmd.ExecuteNonQueryAsync();
				}

				await transaction.CommitAsync();
			}
			catch (Exception ex)
			{
				await transaction.RollbackAsync();
				resp.Status = "Error";
				resp.Message = ex.Message;
			}
			finally
			{
				await connection.CloseAsync();
			}


			return resp;
		}

		public Response SnimiVrstuPlacanja(FRVrstaPlacanja vp)
		{
			Response resp = new Response();

			resp.Status = "OK";
			resp.Message = "Vrsta placanja snimljena";

			try
			{
				SqlDataReader reader;

				connection.Open();

				SqlCommand cmd = new SqlCommand("SELECT * FROM FiskalniRacunVrstePlacanja WHERE Prodavnica = " + vp.Prodavnica
					+ " AND Kasa = " + vp.Kasa + " AND Broj = " + vp.Broj + " AND VrstaPlacanja = " + vp.VrstaPlacanja, connection);
				reader = cmd.ExecuteReader();

				if (reader.HasRows)
				{
					cmd = new SqlCommand("UPDATE FidkalniRacunVrstePlacanja SET Iznos = @Iznos WHERE Prodavnica = " + vp.Prodavnica +
						" AND Kasa = " + vp.Kasa + " AND Broj = " + vp.Broj + " AND VrstaPlacanja = " + vp.VrstaPlacanja, connection);
					cmd.Parameters.Add("@Iznos", SqlDbType.Decimal).Value = vp.Iznos;
					cmd.ExecuteNonQuery();
				}
				else
				{
					cmd = new SqlCommand("INSERT INTO FiskalniRacunVrstePlacanja VALUES(@Prodavnica,@Kasa,@Broj,@VrstaPlacanja,@Iznos,@Datum,@Bekap)", connection);
					cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = vp.Prodavnica;
					cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = vp.Kasa;
					cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = vp.Broj;
					cmd.Parameters.Add("@VrstaPlacanja", SqlDbType.Int).Value = vp.VrstaPlacanja;
					cmd.Parameters.Add("@Iznos", SqlDbType.Decimal).Value = vp.Iznos;
					cmd.Parameters.Add("@Datum", SqlDbType.Date).Value = vp.Datum;
					cmd.Parameters.Add("@Bekap", SqlDbType.Bit).Value = false;
					cmd.ExecuteNonQuery();
				}
			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
				LoggerFile.Log("Snimanje vrste placanja greska: " + e.Message);
			}
			catch (Exception e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
				LoggerFile.Log("Snimanje vrste placanja greska: " + e.Message);
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public async Task<Response> SnimiFRVrstuPlacanjaAsync(FRVrstaPlacanja vrstaPlacanja)
		{
			var resp = new Response
			{
				Status = "OK",
				Message = "Vrsta placanja snimljena"
			};

			await connection.OpenAsync();

			await using var transaction = await connection.BeginTransactionAsync();

			try
			{
				var mergeSql = @"
MERGE FiskalniRacunVrstePlacanja AS target
USING (VALUES (
    @Prodavnica, @Kasa, @Broj, @VrstaPlacanja,
    @Iznos, @Datum
)) AS source (
    Prodavnica, Kasa, Broj, VrstaPlacanja,
    Iznos, Datum
)
ON target.Prodavnica = source.Prodavnica
AND target.Kasa = source.Kasa
AND target.Broj = source.Broj
AND target.VrstaPlacanja = source.VrstaPlacanja

WHEN MATCHED THEN
    UPDATE SET
        Iznos = source.Iznos,
        Datum = source.Datum

WHEN NOT MATCHED THEN
    INSERT (
        Prodavnica, Kasa, Broj, VrstaPlacanja,
        Iznos, Datum, Bekap
    )
    VALUES (
        source.Prodavnica, source.Kasa, source.Broj, source.VrstaPlacanja,
        source.Iznos, source.Datum, 0
    );";

				await using (var cmd = new SqlCommand(mergeSql, connection, (SqlTransaction)transaction))
				{
					cmd.Parameters.AddWithValue("@Prodavnica", vrstaPlacanja.Prodavnica);
					cmd.Parameters.AddWithValue("@Kasa", vrstaPlacanja.Kasa);
					cmd.Parameters.AddWithValue("@Broj", vrstaPlacanja.Broj);
					cmd.Parameters.AddWithValue("@VrstaPlacanja", vrstaPlacanja.VrstaPlacanja);
					cmd.Parameters.AddWithValue("@Iznos", vrstaPlacanja.Iznos);
					cmd.Parameters.AddWithValue("@Datum", Globals.ParseDatumString(vrstaPlacanja.Datum!));

					await cmd.ExecuteNonQueryAsync();
				}

				await transaction.CommitAsync();
			}
			catch (Exception ex)
			{
				await transaction.RollbackAsync();
				resp.Status = "Error";
				resp.Message = ex.Message;
			}
			finally
			{
				await connection.CloseAsync();
			}

			return resp;
		}


		public Response SnimiVrstuPlacanja(int prodavnica, int kasa, int broj, int vrstaplacanja, float iznos, string datum)
		{
			Response resp = new Response();

			resp.Status = "OK";
			resp.Message = "Vrsta placanja snimljena";

			try
			{
				SqlDataReader reader;

				connection.Open();

				SqlCommand cmd = new SqlCommand("SELECT * FROM FiskalniRacunVrstePlacanja WHERE Prodavnica = " + prodavnica
					+ " AND Kasa = " + kasa + " AND Broj = " + broj + " AND VrstaPlacanja = " + vrstaplacanja, connection);
				reader = cmd.ExecuteReader();

				if (reader.HasRows)
				{
					cmd = new SqlCommand("UPDATE FidkalniRacunVrstePlacanja SET Iznos = @Iznos WHERE Prodavnica = " + prodavnica + 
						" AND Kasa = " + kasa + " AND Broj = " + broj + " AND VrstaPlacanja = " + vrstaplacanja);
					cmd.Parameters.Add("@Iznos", SqlDbType.Decimal).Value = iznos;
					cmd.ExecuteNonQuery();
				}
				else
				{
					cmd = new SqlCommand("INSERT INTO FiskalniRacunVrstePlacanja VALUES(@Prodavnica,@Kasa,@Broj,@VrstaPlacanja,@Iznos,@Datum,@Bekap)", connection);
					cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
					cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa;
					cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = broj;
					cmd.Parameters.Add("@VrstaPlacanja", SqlDbType.Int).Value = vrstaplacanja;
					cmd.Parameters.Add("@Iznos", SqlDbType.Decimal).Value = iznos;
					cmd.Parameters.Add("@Datum", SqlDbType.Date).Value = Globals.ParseDatumString(datum);
					cmd.Parameters.Add("@Bekap", SqlDbType.Bit).Value = false;
					cmd.ExecuteNonQuery();
				}
			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
				LoggerFile.Log("Snimanje vrste placanja greska: " + e.Message);
			}
			catch (Exception e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
				LoggerFile.Log("Snimanje vrste placanja greska: " + e.Message);
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public List<Promet> DnevniPromet(int prodavnica, string datum)
		{
			List<Promet> resp = new List<Promet>();

			try
			{
				connection.Open();
				using (SqlCommand command = new SqlCommand("SELECT fr.Prodavnica, fr.Kasa, SUM(CASE WHEN fr.Fiskalizovano = 1 THEN frs.Iznos ELSE 0 END) AS ZbirFiskalizovano," +
					"SUM(CASE WHEN fr.Fiskalizovano = 0 THEN frs.Iznos ELSE 0 END) AS ZbirNefiskalizovano," +
					"SUM(frs.Iznos) AS UkupnoNaKasi FROM [FOXTECH_MP].[dbo].[FiskalniRacun] fr " +
					"JOIN [FOXTECH_MP].[dbo].[FiskalniRacunStavke] frs ON fr.Prodavnica = frs.Prodavnica AND fr.Kasa = frs.Kasa AND fr.Broj = frs.Broj " +
					"WHERE fr.Datum = '" + Globals.ParseDatumString(datum) + "' AND frs.Brisanje = 0 GROUP BY  " +
					"fr.Prodavnica, fr.Kasa ORDER BY  fr.Prodavnica, fr.Kasa;", connection))
				{
					using (SqlDataReader reader = command.ExecuteReader())
					{
						while (reader.Read())
						{
							Promet fr = new Promet
							{
								Prodavnica = Convert.ToInt32(reader["Prodavnica"]),
								Kasa = Convert.ToInt32(reader["Kasa"]),
								ZbirFiskalizovano = Convert.ToDecimal(reader["ZbirFiskalizovano"]),
								ZbirNeFiskalizovano = Convert.ToDecimal(reader["ZbirNefiskalizovano"]),
								UkupnoZaKasu = Convert.ToDecimal(reader["UkupnoNaKasi"])
							};
							resp.Add(fr);
						}
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error dnevni promet: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public List<PrometZaKnjigovodju> DnevniPrometZaKnjigovodju(string datum)
		{
			List<PrometZaKnjigovodju> resp = new List<PrometZaKnjigovodju>();

			try
			{
				connection.Open();
				//using (SqlCommand command = new SqlCommand("SELECT dbo.FiskalniRacun.Datum, dbo.FiskalniRacun.Kasa, dbo.FiskalniRacunStavke.SifraArtikla, " +
				//	"dbo.Lager.BarCod, dbo.FiskalniRacunStavke.NazivArtikla, dbo.FiskalniRacunStavke.Kolicina, " +
				//	"dbo.FiskalniRacunStavke.ProdajnaCena FROM dbo.FiskalniRacun INNER JOIN dbo.FiskalniRacunStavke ON dbo.FiskalniRacun.Prodavnica = " +
				//	"dbo.FiskalniRacunStavke.Prodavnica AND dbo.FiskalniRacun.Kasa = dbo.FiskalniRacunStavke.Kasa AND dbo.FiskalniRacun.Broj = " +
				//	"dbo.FiskalniRacunStavke.Broj INNER JOIN dbo.Lager ON dbo.FiskalniRacunStavke.Prodavnica = dbo.Lager.Prodavnica AND " +
				//	"dbo.FiskalniRacunStavke.SifraArtikla = dbo.Lager.SifraArtikla WHERE(dbo.FiskalniRacun.Datum = '" + Globals.ParseDatumString(datum) + "') AND(dbo.FiskalniRacunStavke.Brisanje = 0) " +
				//	"ORDER BY dbo.FiskalniRacun.Kasa, dbo.FiskalniRacunStavke.NazivArtikla; ", connection))
				using (SqlCommand command = new SqlCommand("SELECT dbo.FiskalniRacun.Datum, dbo.FiskalniRacun.Kasa, dbo.FiskalniRacunStavke.SifraArtikla, " +
					"dbo.Lager.BarCod, dbo.FiskalniRacunStavke.NazivArtikla, SUM(dbo.FiskalniRacunStavke.Kolicina) AS Kolicina, " +
					"dbo.FiskalniRacunStavke.ProdajnaCena FROM dbo.FiskalniRacun INNER JOIN dbo.FiskalniRacunStavke ON dbo.FiskalniRacun.Prodavnica = " +
					"dbo.FiskalniRacunStavke.Prodavnica AND dbo.FiskalniRacun.Kasa = dbo.FiskalniRacunStavke.Kasa AND dbo.FiskalniRacun.Broj = dbo.FiskalniRacunStavke.Broj " +
					"INNER JOIN dbo.Lager ON dbo.FiskalniRacunStavke.Prodavnica = dbo.Lager.Prodavnica AND dbo.FiskalniRacunStavke.SifraArtikla = dbo.Lager.SifraArtikla " +
					"WHERE(dbo.FiskalniRacunStavke.Brisanje = 0) AND(dbo.FiskalniRacun.Datum = '" + Globals.ParseDatumString(datum) + "')  " +
					"AND (dbo.FiskalniRacun.Fiskalizovano = 1) AND (dbo.FiskalniRacun.VrstaRacuna = 1 OR dbo.FiskalniRacun.VrstaRacuna = 1) " +
					"GROUP BY dbo.FiskalniRacun.Datum, dbo.FiskalniRacun.Kasa, dbo.FiskalniRacunStavke.SifraArtikla, dbo.Lager.BarCod, dbo.FiskalniRacunStavke.NazivArtikla, " +
					"dbo.FiskalniRacunStavke.ProdajnaCena,dbo.FiskalniRacun.VrstaRacuna ORDER BY dbo.FiskalniRacun.Kasa, dbo.FiskalniRacunStavke.NazivArtikla", connection))
				{
					using (SqlDataReader reader = command.ExecuteReader())
					{
						while (reader.Read())
						{
							PrometZaKnjigovodju fr = new PrometZaKnjigovodju
							{
								Datum = Convert.ToDateTime(reader["Datum"]),
								Kasa = Convert.ToInt32(reader["Kasa"]),
								Sifra = Convert.ToInt32(reader["SifraArtikla"]),
								BarCod = Convert.ToString(reader["BarCod"]),
								Naziv = Convert.ToString(reader["NazivArtikla"]),
								Kolicina = Convert.ToDecimal(reader["Kolicina"]),
								ProdajnaCena = Convert.ToDecimal(reader["ProdajnaCena"])
							};
							resp.Add(fr);
						}
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error promet za knjigovodju: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public List<VrstePlacanja> DajVrstePlacanjaZaDatum(string datum)
		{
			List<VrstePlacanja> resp = new List<VrstePlacanja>();
			SqlDataReader reader;

			try
			{
				connection.Open();
				SqlCommand cmd = new SqlCommand("SELECT SUM(dbo.FiskalniRacunVrstePlacanja.Iznos) AS Iznos, dbo.SifarnikVrstaPlacanja.Naziv " +
					"FROM dbo.FiskalniRacun INNER JOIN dbo.FiskalniRacunStavke ON dbo.FiskalniRacun.Prodavnica = dbo.FiskalniRacunStavke.Prodavnica AND " +
					"dbo.FiskalniRacun.Kasa = dbo.FiskalniRacunStavke.Kasa AND dbo.FiskalniRacun.Broj = dbo.FiskalniRacunStavke.Broj INNER JOIN " +
					"dbo.FiskalniRacunVrstePlacanja ON dbo.FiskalniRacun.Prodavnica = dbo.FiskalniRacunVrstePlacanja.Prodavnica AND " +
					"dbo.FiskalniRacun.Kasa = dbo.FiskalniRacunVrstePlacanja.Kasa AND dbo.FiskalniRacun.Broj = dbo.FiskalniRacunVrstePlacanja.Broj INNER JOIN " +
					"dbo.SifarnikVrstaPlacanja ON dbo.FiskalniRacunVrstePlacanja.VrstaPlacanja = dbo.SifarnikVrstaPlacanja.Sifra " +
					"WHERE (dbo.FiskalniRacunVrstePlacanja.Datum = CONVERT(DATETIME, '" + datum + "', 102)) AND " +
					"(dbo.FiskalniRacun.VrstaRacuna = 1) AND (dbo.FiskalniRacunStavke.Brisanje = 0) OR (dbo.FiskalniRacun.VrstaRacuna = 4) " +
					"GROUP BY dbo.FiskalniRacunVrstePlacanja.VrstaPlacanja, dbo.SifarnikVrstaPlacanja.Naziv", connection);
				reader = cmd.ExecuteReader();

				while (reader.Read())
				{
					VrstePlacanja vrstePlacanja = new VrstePlacanja();
					vrstePlacanja.VrstaPlacanja = reader["Naziv"].ToString();
					vrstePlacanja.Iznos = Convert.ToDecimal(reader["Iznos"]);

					resp.Add(vrstePlacanja);
				}
			}
			catch(Exception ex)
			{
				LoggerFile.Log("DajVrstePlacanjaZaDatum :" + ex.Message);
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public Response BrisiFRStavku(int prodavnica, int kasa, string pfr, int broj, int rbr)
		{
			Response resp = new Response();
			resp.Status = "OK";
			resp.Message = "Fiskalni racun stavka obrisana";
			try
			{
				connection.Open();
				SqlCommand cmd = new SqlCommand("DELETE FROM FiskalniRacunStavke WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa "
					+ "AND PFR = @PFR AND Broj = @Broj AND Rbr = @RBR", connection);
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa;
				cmd.Parameters.Add("@PFR", SqlDbType.NVarChar).Value = pfr;
				cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = broj;
				cmd.Parameters.Add("@RBR", SqlDbType.Int).Value = rbr;
				cmd.ExecuteNonQuery();
			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public Response BrisiSveFRStavke(int prodavnica, int kasa, string pfr, int broj)
		{
			Response resp = new Response();
			resp.Status = "OK";
			resp.Message = "Fiskalni racun stavka obrisana";
			try
			{
				connection.Open();
				SqlCommand cmd = new SqlCommand("DELETE FROM FiskalniRacunStavke WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa "
					+ "AND PFR = @PFR AND Broj = @Broj", connection);
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa;
				cmd.Parameters.Add("@PFR", SqlDbType.NVarChar).Value = pfr;
				cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = broj;
				cmd.ExecuteNonQuery();
			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public Response UpdateBrisiSveFRStavke(int prodavnica, int kasa, string pfr, int broj)
		{
			Response resp = new Response();
			resp.Status = "OK";
			resp.Message = "Fiskalni racun stavka obrisana";
			try
			{
				connection.Open();
				SqlCommand cmd = new SqlCommand("UPDATE FiskalniRacunStavke SET Brisanje = 1 WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa "
					+ "AND PFR = @PFR AND Broj = @Broj", connection);
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa;
				cmd.Parameters.Add("@PFR", SqlDbType.NVarChar).Value = pfr;
				cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = broj;
				cmd.ExecuteNonQuery();
			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public Response UpdateBrisanjeFRStavke(int prodavnica, int kasa, string pfr, int broj, int rbr)
		{
			Response resp = new Response();
			resp.Status = "OK";
			resp.Message = "Fiskalni racun stavka obrisana";
			try
			{
				connection.Open();
				SqlCommand cmd = new SqlCommand("UPDATE FiskalniRacunStavke SET Brisanje = 1 WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa "
					+ "AND PFR = @PFR AND Broj = @Broj AND Rbr = @RBR", connection);
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa;
				cmd.Parameters.Add("@PFR", SqlDbType.NVarChar).Value = pfr;
				cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = broj;
				cmd.Parameters.Add("@RBR", SqlDbType.Int).Value = rbr;
				cmd.ExecuteNonQuery();
			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public Response SkidanjeSaStanja(int prodavnica, int sifra, float kolicina)
		{
			Response resp = new Response();
			resp.Status = "OK";
			resp.Message = "Kolicina azurirana";
			try
			{
				connection.Open();
				SqlCommand cmd = new SqlCommand("UPDATE Lager SET Zaliha = Zaliha - @Kolicina WHERE "
					+ "Prodavnica = @Prodavnica AND SifraArtikla = @Sifra", connection);
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				cmd.Parameters.Add("@Sifra", SqlDbType.Int).Value = sifra;
				cmd.Parameters.Add("@Kolicina", SqlDbType.Float).Value = kolicina;
				cmd.ExecuteNonQuery();
			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public Response SnimiArtikal(Artikal art)
		{
			Response resp = new Response();

			resp.Status = "OK";
			resp.Message = "Artikal uspesno snimljen";

			try
			{
				connection.Open();

				SqlCommand cmd = new SqlCommand("SELECT * FROM SifarnikArtikli WHERE Sifra = @Sifra", connection);
				cmd.Parameters.Add("@Sifra", SqlDbType.Int).Value = art.Sifra;
				SqlDataReader reader = cmd.ExecuteReader();
				if (reader.HasRows)
				{
					resp.Status = "Error";
					resp.Message = "Artikal sa tom sifrom vec postoji";
					return resp;
				}

				cmd = new SqlCommand("INSERT INTO SifarnikArtikli VALUES(@Grupa,@Sifra,@NazivSrpski,@NazivKineski,@Opis,@KataloskiBroj,@BarCod,"
					+ "@JM,@TipPoreskeStope,@Pasivan,@Bekap)", connection);
				cmd.Parameters.Add("@Grupa", SqlDbType.Int).Value = art.Grupa;
				cmd.Parameters.Add("@Sifra", SqlDbType.Int).Value = art.Sifra;
				cmd.Parameters.Add("@NazivSrpski", SqlDbType.NVarChar).Value = art.NazivSrpski;
				cmd.Parameters.Add("@NazivKineski", SqlDbType.NVarChar).Value = art.NazivKineski;
				cmd.Parameters.Add("@Opis", SqlDbType.NVarChar).Value = art.Opis;
				cmd.Parameters.Add("@KataloskiBroj", SqlDbType.NVarChar).Value = art.KataloskiBroj;
				cmd.Parameters.Add("@BarCod", SqlDbType.NVarChar).Value = art.BarCod;
				cmd.Parameters.Add("@JM", SqlDbType.NVarChar).Value = art.JedinicaMere;
				cmd.Parameters.Add("@TipPoreskeStope", SqlDbType.Int).Value = art.TipPoreskeStope;
				cmd.Parameters.Add("@Pasivan", SqlDbType.Bit).Value = art.Pasivan;
				cmd.Parameters.Add("@Bekap", SqlDbType.Bit).Value = false;
				cmd.ExecuteNonQuery();

				SqlCommand lagerCmd = new SqlCommand("INSERT INTO Lager (Prodavnica, SifraArtikla, BarCod, Cena, Zaliha) "
																+ "VALUES (@Prodavnica, @SifraArtikla, @BarCod, @Cena, @Zaliha)", connection);

				lagerCmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = art.Prodavnica;

				lagerCmd.Parameters.Add("@SifraArtikla", SqlDbType.Int).Value = art.Sifra;

				lagerCmd.Parameters.Add("@BarCod", SqlDbType.NVarChar).Value = art.BarCod;

				lagerCmd.Parameters.Add("@Cena", SqlDbType.Float).Value = art.Cena;

				lagerCmd.Parameters.Add("@Zaliha", SqlDbType.Float).Value = art.Zaliha;

				lagerCmd.ExecuteNonQuery();

			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public Response UpdateArtikal(Artikal art)
		{
			Response resp = new Response();

			resp.Status = "OK";
			resp.Message = "Artikal uspesno azuriran";

			try
			{
				connection.Open();

				SqlCommand cmd = new SqlCommand("UPDATE SifarnikArtikli SET Grupa = @Grupa,NazivSrpski = @NazivSrpski,NazivKineski = @NazivKineski,Opis = @Opis,"
					+ "KataloskiBroj = @KataloskiBroj,BarCod = @BarCod,"
					+ "JedinicaMere = @JM,TipPoreskeStope = @TipPoreskeStope,Pasivan = @Pasivan WHERE Sifra = " + art.Sifra, connection);
				cmd.Parameters.Add("@Grupa", SqlDbType.Int).Value = art.Grupa;
				cmd.Parameters.Add("@Sifra", SqlDbType.Int).Value = art.Sifra;
				cmd.Parameters.Add("@NazivSrpski", SqlDbType.NVarChar).Value = art.NazivSrpski;
				cmd.Parameters.Add("@NazivKineski", SqlDbType.NVarChar).Value = art.NazivKineski;
				cmd.Parameters.Add("@Opis", SqlDbType.NVarChar).Value = art.Opis;
				cmd.Parameters.Add("@KataloskiBroj", SqlDbType.NVarChar).Value = art.KataloskiBroj;
				cmd.Parameters.Add("@BarCod", SqlDbType.NVarChar).Value = art.BarCod;
				cmd.Parameters.Add("@JM", SqlDbType.NVarChar).Value = art.JedinicaMere;
				cmd.Parameters.Add("@TipPoreskeStope", SqlDbType.Int).Value = art.TipPoreskeStope;
				cmd.Parameters.Add("@Pasivan", SqlDbType.Bit).Value = art.Pasivan;
				cmd.ExecuteNonQuery();

				SqlCommand lagerCmd = new SqlCommand("UPDATE Lager SET Cena = @Cena, Zaliha = @Zaliha,@BarCod = @BarCod " +
					"WHERE SifraArtikla = @Sifra AND Prodavnica = @Prodavnica", connection);

				lagerCmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = art.Prodavnica;

				lagerCmd.Parameters.Add("@Sifra", SqlDbType.Int).Value = art.Sifra;

				lagerCmd.Parameters.Add("@BarCod", SqlDbType.NVarChar).Value = art.BarCod;

				lagerCmd.Parameters.Add("@Cena", SqlDbType.Float).Value = art.Cena;

				lagerCmd.Parameters.Add("@Zaliha", SqlDbType.Float).Value = art.Zaliha;

				//lagerCmd.Parameters.Add("@Popust", SqlDbType.Decimal).Value = art.Popust;

				//lagerCmd.Parameters.Add("@PAktivan", SqlDbType.Bit).Value = art.PopustAktivan;

				lagerCmd.ExecuteNonQuery();

			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
				LoggerFile.Log(e.Message);
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public Response BrisiArtikal(int sifra)
		{
			Response resp = new Response();

			resp.Status = "OK";
			resp.Message = "Artikal uspesno obrisan";

			try
			{
				connection.Open();

				SqlCommand cmd = new SqlCommand("DELETE FROM SifarnikArtikli WHERE Sifra = @Sifra", connection);
				cmd.Parameters.Add("@Sifra", SqlDbType.Int).Value = sifra;
				cmd.ExecuteNonQuery();

				cmd = new SqlCommand("INSERT INTO SifreZaBrisanje VALUES(@Sifra)", connection);
				cmd.Parameters.Add("@Sifra", SqlDbType.Int).Value = sifra;
				cmd.ExecuteNonQuery();

			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public Response PotvrdaObrisanogArtiklaZaKasu(int sifra, int kasa)
		{
			Response resp = new Response();

			resp.Status = "OK";
			resp.Message = "Artikal uspesno potvrdjen";

			try
			{
				connection.Open();

				SqlCommand cmd = new SqlCommand("INSERT INTO SifreObrisanePoKasama VALUES(@Sifra,@Kasa)", connection);
				cmd.Parameters.Add("@Sifra", SqlDbType.Int).Value = sifra;
				cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa;
				cmd.ExecuteNonQuery();

			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public List<Artikal> DajArtikle(int prodavnica)
		{
			List<Artikal> resp = new List<Artikal>();

			try
			{
				connection.Open();
				using (SqlCommand command = new SqlCommand("SELECT dbo.SifarnikArtikli.Grupa, dbo.SifarnikArtikli.Sifra, dbo.SifarnikArtikli.NazivSrpski, " +
						"dbo.SifarnikArtikli.NazivKineski, dbo.SifarnikArtikli.Opis, dbo.SifarnikArtikli.KataloskiBroj, dbo.SifarnikArtikli.BarCod, " +
						"dbo.SifarnikArtikli.JedinicaMere, dbo.SifarnikArtikli.TipPoreskeStope, dbo.SifarnikArtikli.Pasivan, dbo.SifarnikArtikli.Bekap, " +
						"dbo.Lager.Cena, dbo.Lager.Zaliha, dbo.Lager.Prodavnica " +
						"FROM dbo.Lager INNER JOIN " +
						"dbo.SifarnikArtikli ON dbo.Lager.SifraArtikla = dbo.SifarnikArtikli.Sifra " +
						"WHERE(dbo.Lager.Prodavnica = " + prodavnica + ") AND(ISNUMERIC(dbo.Lager.Cena) = 1) " +
						"ORDER BY dbo.SifarnikArtikli.Sifra DESC", connection))
				{
					command.CommandTimeout = 300;
					using (SqlDataReader reader = command.ExecuteReader())
					{
						while (reader.Read())
						{
							Artikal artikal = new Artikal
							{
								Prodavnica = Convert.ToInt32(reader["Prodavnica"]),
								Grupa = Convert.ToInt32(reader["Grupa"]),
								Sifra = Convert.ToInt32(reader["Sifra"]),
								NazivSrpski = reader["NazivSrpski"].ToString(),
								NazivKineski = reader["NazivKineski"].ToString(),
								Opis = reader["Opis"].ToString(),
								KataloskiBroj = reader["KataloskiBroj"].ToString(),
								BarCod = reader["BarCod"].ToString(),
								JedinicaMere = reader["JedinicaMere"].ToString(),
								TipPoreskeStope = Convert.ToInt32(reader["TipPoreskeStope"]),
								Cena = Convert.ToDecimal(reader["Cena"]),
								Pasivan = Convert.ToBoolean(reader["Pasivan"]),
								Zaliha = Convert.ToDecimal(reader["Zaliha"])
								//Popust = Convert.ToDecimal(reader["Popust"]),
								//PopustAktivan = Convert.ToBoolean(reader["PopustAktivan"])
							};
							resp.Add(artikal);
						}
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error fetching articles: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public List<Artikal> DajArtikle(int prodavnica, int page, int pageSize)
		{
			List<Artikal> resp = new List<Artikal>();
			int offset = page;

			string sql = @"SELECT dbo.SifarnikArtikli.*, dbo.Lager.Cena, dbo.Lager.Prodavnica
							FROM dbo.Lager INNER JOIN dbo.SifarnikArtikli ON dbo.Lager.SifraArtikla = dbo.SifarnikArtikli.Sifra
							WHERE dbo.Lager.Prodavnica = @Prodavnica
							ORDER BY dbo.SifarnikArtikli.Sifra
							OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";
			int count = 0;

			try
			{
				connection.Open();
				using (SqlCommand command = new SqlCommand(sql, connection))
				{
					command.CommandTimeout = 300;
					command.Parameters.AddWithValue("@Prodavnica", prodavnica);
					command.Parameters.AddWithValue("@Offset", offset);
					command.Parameters.AddWithValue("@PageSize", pageSize);

					using (SqlDataReader reader = command.ExecuteReader())
					{
						while (reader.Read())
						{
							Artikal artikal = new Artikal
							{
								Prodavnica = Convert.ToInt32(reader["Prodavnica"]),
								Grupa = Convert.ToInt32(reader["Grupa"]),
								Sifra = Convert.ToInt32(reader["Sifra"]),
								NazivSrpski = reader["NazivSrpski"].ToString(),
								NazivKineski = reader["NazivKineski"].ToString(),
								Opis = reader["Opis"].ToString(),
								KataloskiBroj = reader["KataloskiBroj"].ToString(),
								BarCod = reader["BarCod"].ToString(),
								JedinicaMere = reader["JedinicaMere"].ToString(),
								TipPoreskeStope = Convert.ToInt32(reader["TipPoreskeStope"]),
								Cena = Convert.ToDecimal(reader["Cena"]),
								Pasivan = Convert.ToBoolean(reader["Pasivan"])
							};
							resp.Add(artikal);
							count++;
						}
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error fetching articles: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public List<long> DajArtikleZaBrisanje(int kasa)
		{
			List<long> resp = new List<long>();

			string sql = @"SELECT DISTINCT Sifra
							FROM dbo.SifreZaBrisanje AS z
							WHERE (NOT EXISTS (SELECT 1 AS Expr1 FROM dbo.SifreObrisanePoKasama AS o WHERE (Sifra = z.Sifra) AND (Kasa = @Kasa)))";
			int count = 0;

			try
			{
				connection.Open();
				using (SqlCommand command = new SqlCommand(sql, connection))
				{
					command.Parameters.AddWithValue("@Kasa", kasa);

					using (SqlDataReader reader = command.ExecuteReader())
					{
						while (reader.Read())
						{
							long artikal = Convert.ToInt32(reader["Sifra"]);
							resp.Add(artikal);
							count++;
						}
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error fetching articles: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public Artikal DajArtikal(int prodavnica, string barcod)
		{
			Artikal resp = new Artikal();
			try
			{
				connection.Open();
				if (prodavnica == 0)
				{
					using (SqlCommand command = new SqlCommand("SELECT dbo.SifarnikArtikli.*, dbo.Lager.Cena, dbo.Lager.Prodavnica FROM "
					+ "dbo.Lager INNER JOIN dbo.SifarnikArtikli ON dbo.Lager.BarCod = dbo.SifarnikArtikli.BarCod WHERE "
					+ "(dbo.Lager.BarCod = N'" + barcod
					+ "' )", connection))
					{
						using (SqlDataReader reader = command.ExecuteReader())
						{
							if (reader.Read())
							{
								resp.Prodavnica = Convert.ToInt32(reader["Prodavnica"]);
								resp.Grupa = Convert.ToInt32(reader["Grupa"]);
								resp.Sifra = Convert.ToInt32(reader["Sifra"]);
								resp.NazivSrpski = reader["NazivSrpski"].ToString();
								resp.NazivKineski = reader["NazivKineski"].ToString();
								resp.Opis = reader["Opis"].ToString();
								resp.KataloskiBroj = reader["KataloskiBroj"].ToString();
								resp.BarCod = reader["BarCod"].ToString();
								resp.JedinicaMere = reader["JedinicaMere"].ToString();
								resp.TipPoreskeStope = Convert.ToInt32(reader["TipPoreskeStope"]);
								resp.Pasivan = Convert.ToBoolean(reader["Pasivan"]);
								resp.Cena = Convert.ToDecimal(reader["Cena"]);
							}
						}
					}
				}
				else
				{
					using (SqlCommand command = new SqlCommand("SELECT dbo.SifarnikArtikli.*, dbo.Lager.Cena, dbo.Lager.Prodavnica FROM "
						+ "dbo.Lager INNER JOIN dbo.SifarnikArtikli ON dbo.Lager.BarCod = dbo.SifarnikArtikli.BarCod WHERE "
						+ "(dbo.Lager.Prodavnica = " + prodavnica + ") AND (dbo.Lager.BarCod = N'" + barcod
						+ "' )", connection))
					{
						using (SqlDataReader reader = command.ExecuteReader())
						{
							if (reader.Read())
							{
								resp.Prodavnica = Convert.ToInt32(reader["Prodavnica"]);
								resp.Grupa = Convert.ToInt32(reader["Grupa"]);
								resp.Sifra = Convert.ToInt32(reader["Sifra"]);
								resp.NazivSrpski = reader["NazivSrpski"].ToString();
								resp.NazivKineski = reader["NazivKineski"].ToString();
								resp.Opis = reader["Opis"].ToString();
								resp.KataloskiBroj = reader["KataloskiBroj"].ToString();
								resp.BarCod = reader["BarCod"].ToString();
								resp.JedinicaMere = reader["JedinicaMere"].ToString();
								resp.TipPoreskeStope = Convert.ToInt32(reader["TipPoreskeStope"]);
								resp.Pasivan = Convert.ToBoolean(reader["Pasivan"]);
								resp.Cena = Convert.ToDecimal(reader["Cena"]);
							}
						}
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error fetching article: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public Artikal DajArtikal(int prodavnica, int sifra)
		{
			Artikal resp = new Artikal();
			try
			{
				connection.Open();
				using (SqlCommand command = new SqlCommand("SELECT dbo.SifarnikArtikli.*, dbo.Lager.Cena, dbo.Lager.Prodavnica FROM "
					+ "dbo.Lager INNER JOIN dbo.SifarnikArtikli ON dbo.Lager.SifraArtikla = dbo.SifarnikArtikli.Sifra WHERE "
					+ "(dbo.Lager.Prodavnica = " + prodavnica + ") AND (dbo.Lager.SifraArtikla = " + sifra
					+ " )", connection))
				{
					using (SqlDataReader reader = command.ExecuteReader())
					{
						if (reader.Read())
						{
							resp.Prodavnica = Convert.ToInt32(reader["Prodavnica"]);
							resp.Grupa = Convert.ToInt32(reader["Grupa"]);
							resp.Sifra = Convert.ToInt32(reader["Sifra"]);
							resp.NazivSrpski = reader["NazivSrpski"].ToString();
							resp.NazivKineski = reader["NazivKineski"].ToString();
							resp.Opis = reader["Opis"].ToString();
							resp.KataloskiBroj = reader["KataloskiBroj"].ToString();
							resp.BarCod = reader["BarCod"].ToString();
							resp.JedinicaMere = reader["JedinicaMere"].ToString();
							resp.TipPoreskeStope = Convert.ToInt32(reader["TipPoreskeStope"]);
							resp.Pasivan = Convert.ToBoolean(reader["Pasivan"]);
							resp.Cena = Convert.ToDecimal(reader["Cena"]);
						}
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error fetching article: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public Response DajNovuSifruArtikla()
		{
			Response resp = new Response();
			resp.Status = "Error";
			resp.Message = "Neuspesno dobijena nova sifra artikla";

			try
			{
				connection.Open();
				SqlDataReader reader;

				int NovaSifra = 1;
				SqlCommand cmd = new SqlCommand("SELECT MAX(Sifra) AS Poslednji FROM SifarnikArtikli ", connection);
				reader = cmd.ExecuteReader();
				while (reader.Read())
				{
					int test;
					if (int.TryParse(reader["Poslednji"].ToString(), out test))
						NovaSifra = Convert.ToInt32(reader["Poslednji"].ToString()) + 1;
					resp.Status = "OK";
					resp.Message = NovaSifra.ToString();
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error fetching article: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public List<Artikal> DajNoveArtikleZaKasu(int prodavnica, int kasa)
		{
			List<Artikal> resp = new List<Artikal>();

			try
			{
				string sqlUpit = "SELECT sa.Grupa, sa.Sifra, sa.NazivSrpski, sa.NazivKineski, sa.Opis, sa.KataloskiBroj, sa.BarCod, sa.JedinicaMere, " +
					"sa.TipPoreskeStope, sa.Pasivan, l.Zaliha, l.Cena FROM dbo.SifarnikArtikli AS sa INNER JOIN dbo.Lager AS l ON sa.Sifra = l.SifraArtikla " +
					"WHERE(l.Prodavnica = " + prodavnica + ") AND(NOT EXISTS (SELECT Sifra, Prodavnica, Kasa FROM dbo.PreuzetiNoviArtikli AS p WHERE(Sifra = sa.Sifra) " +
					"AND(Prodavnica = " + prodavnica + ") AND(Kasa = " + kasa + ")))";
				if (prodavnica == 0)
				{
					sqlUpit = "SELECT sa.Grupa, sa.Sifra, sa.NazivSrpski, sa.NazivKineski, sa.Opis, sa.KataloskiBroj, sa.BarCod, sa.JedinicaMere, " +
						"sa.TipPoreskeStope, sa.Pasivan, l.Zaliha, l.Cena FROM dbo.SifarnikArtikli AS sa INNER JOIN dbo.Lager AS l ON sa.Sifra = l.SifraArtikla " +
						"WHERE(NOT EXISTS (SELECT Sifra, Prodavnica, Kasa FROM dbo.PreuzetiNoviArtikli AS p WHERE(Sifra = sa.Sifra) AND(Prodavnica = l.Prodavnica) " +
						"AND(Kasa = " + kasa + ")))";
				}
				connection.Open();
				using (SqlCommand command = new SqlCommand(sqlUpit, connection))
				{
					using (SqlDataReader reader = command.ExecuteReader())
					{

						while (reader.Read())
						{
							Artikal artikal = new Artikal
							{
								Prodavnica = prodavnica,
								Grupa = reader["Grupa"] != DBNull.Value ? Convert.ToInt32(reader["Grupa"]) : 0,
								Sifra = reader["Sifra"] != DBNull.Value ? Convert.ToInt32(reader["Sifra"]) : 0,
								NazivSrpski = reader["NazivSrpski"] != DBNull.Value ? reader["NazivSrpski"].ToString() : "",
								NazivKineski = reader["NazivKineski"] != DBNull.Value ? reader["NazivKineski"].ToString() : "",
								Opis = reader["Opis"] != DBNull.Value ? reader["Opis"].ToString() : "",
								KataloskiBroj = reader["KataloskiBroj"] != DBNull.Value ? reader["KataloskiBroj"].ToString() : "",
								BarCod = reader["BarCod"] != DBNull.Value ? reader["BarCod"].ToString() : "",
								JedinicaMere = reader["JedinicaMere"] != DBNull.Value ? reader["JedinicaMere"].ToString() : "",
								TipPoreskeStope = reader["TipPoreskeStope"] != DBNull.Value ? Convert.ToInt32(reader["TipPoreskeStope"]) : 0,
								Cena = reader["Cena"] != DBNull.Value ? Convert.ToDecimal(reader["Cena"]) : 0,
								Zaliha = reader["Zaliha"] != DBNull.Value ? Convert.ToDecimal(reader["Zaliha"]) : 0,
								Pasivan = reader["Pasivan"] != DBNull.Value ? Convert.ToBoolean(reader["Pasivan"]) : false
							};
							resp.Add(artikal);
						}
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error fetching articles: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public async Task<int> DajBrojNovihArtikalaZaKasu(int kasa)
		{
			string sql = @"SELECT COUNT(*) 
                   FROM dbo.SifarnikArtikli sa
                   INNER JOIN dbo.Lager l ON sa.Sifra = l.SifraArtikla
                   WHERE NOT EXISTS (
                       SELECT 1 FROM dbo.PreuzetiNoviArtikli p
                       WHERE p.Sifra = sa.Sifra
                       AND p.Kasa = @kasa
                   )";

			using var cmd = new SqlCommand(sql, connection);
			cmd.Parameters.AddWithValue("@kasa", kasa);

			await connection.OpenAsync();
			object? result = await cmd.ExecuteScalarAsync();
			int total = result is not null ? Convert.ToInt32(result) : 0;
			await connection.CloseAsync();

			return total;
		}

		public async IAsyncEnumerable<Artikal> DajNoveArtikleStream(int prodavnica, int kasa)
		{
			string sqlUpit = "SELECT sa.Grupa, sa.Sifra, sa.NazivSrpski, sa.NazivKineski, sa.Opis, sa.KataloskiBroj, sa.BarCod, sa.JedinicaMere, " +
					"sa.TipPoreskeStope, sa.Pasivan, l.Zaliha, l.Cena FROM dbo.SifarnikArtikli AS sa INNER JOIN dbo.Lager AS l ON sa.Sifra = l.SifraArtikla " +
					"WHERE(l.Prodavnica = " + prodavnica + ") AND(NOT EXISTS (SELECT Sifra, Prodavnica, Kasa FROM dbo.PreuzetiNoviArtikli AS p WHERE(Sifra = sa.Sifra) " +
					"AND(Prodavnica = " + prodavnica + ") AND(Kasa = " + kasa + ")))";
			if (prodavnica == 0)
			{
				sqlUpit = "SELECT sa.Grupa, sa.Sifra, sa.NazivSrpski, sa.NazivKineski, sa.Opis, sa.KataloskiBroj, sa.BarCod, sa.JedinicaMere, " +
					"sa.TipPoreskeStope, sa.Pasivan, l.Zaliha, l.Cena FROM dbo.SifarnikArtikli AS sa INNER JOIN dbo.Lager AS l ON sa.Sifra = l.SifraArtikla " +
					"WHERE(NOT EXISTS (SELECT Sifra, Prodavnica, Kasa FROM dbo.PreuzetiNoviArtikli AS p WHERE(Sifra = sa.Sifra) AND(Prodavnica = l.Prodavnica) " +
					"AND(Kasa = " + kasa + ")))";
			}

			await connection.OpenAsync();

			using var command = new SqlCommand(sqlUpit, connection);
			using var reader = await command.ExecuteReaderAsync();

			while (await reader.ReadAsync())
			{
				yield return new Artikal
				{
					Prodavnica = prodavnica,
					Grupa = reader["Grupa"] != DBNull.Value ? Convert.ToInt32(reader["Grupa"]) : 0,
					Sifra = reader["Sifra"] != DBNull.Value ? Convert.ToInt32(reader["Sifra"]) : 0,
					NazivSrpski = reader["NazivSrpski"]?.ToString() ?? "",
					NazivKineski = reader["NazivKineski"]?.ToString() ?? "",
					BarCod = reader["BarCod"]?.ToString() ?? "",
					Cena = reader["Cena"] != DBNull.Value ? Convert.ToDecimal(reader["Cena"]) : 0,
					Zaliha = reader["Zaliha"] != DBNull.Value ? Convert.ToDecimal(reader["Zaliha"]) : 0,
				};
			}

			await connection.CloseAsync();
		}

		public Response PotvrdaNovihArtikalaZaKasu(List<Artikal> artikli, int prodavnica, int kasa)
		{
			Response resp = new Response();

			resp.Status = "OK";
			resp.Message = "Artikli potvrdjeni";

			try
			{
				connection.Open();

				foreach (var r in artikli)
				{
					SqlCommand cmd = new SqlCommand("INSERT INTO PreuzetiNoviArtikli VALUES(@Sifra,@Prodavnica,@Kasa)", connection);
					cmd.Parameters.Add("@Sifra", SqlDbType.Int).Value = r.Sifra;
					cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
					cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa;
					cmd.ExecuteNonQuery();
				}
			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public List<Sifarnik> DajRobneGrupe(int prodavnica)
		{
			List<Sifarnik> resp = new List<Sifarnik>();

			try
			{
				connection.Open();
				using (SqlCommand command = new SqlCommand("SELECT * FROM SifarnikRobneGrupe WHERE Prodavnica = " + prodavnica, connection))
				{
					using (SqlDataReader reader = command.ExecuteReader())
					{
						while (reader.Read())
						{
							Sifarnik artikal = new Sifarnik
							{
								Sifra = Convert.ToInt32(reader["Sifra"]),
								NazivSrpski = reader["NazivSrpski"].ToString(),
								NazivKineski = reader["NazivKineski"].ToString(),
								Pasivan = Convert.ToBoolean(reader["Pasivan"])
							};
							resp.Add(artikal);
						}
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error robne grupe: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public List<Sifarnik> DajPoreskeStope()
		{
			List<Sifarnik> resp = new List<Sifarnik>();

			try
			{
				connection.Open();
				using (SqlCommand command = new SqlCommand("SELECT * FROM SifarnikPoreskeStope", connection))
				{
					using (SqlDataReader reader = command.ExecuteReader())
					{
						while (reader.Read())
						{
							Sifarnik artikal = new Sifarnik
							{
								Sifra = Convert.ToInt32(reader["Sifra"]),
								NazivSrpski = reader["TipStope"].ToString(),
								Stopa = Convert.ToInt32(reader["Stopa"])
							};
							resp.Add(artikal);
						}
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error poreske stope: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public List<Sifarnik> DajTransakcije()
		{
			List<Sifarnik> resp = new List<Sifarnik>();

			try
			{
				connection.Open();
				using (SqlCommand command = new SqlCommand("SELECT * FROM SifarnikTransakcija", connection))
				{
					using (SqlDataReader reader = command.ExecuteReader())
					{
						while (reader.Read())
						{
							Sifarnik artikal = new Sifarnik
							{
								Sifra = Convert.ToInt32(reader["Sifra"]),
								NazivSrpski = reader["Naziv"].ToString(),
								Pasivan = Convert.ToBoolean(reader["Pasivan"])
							};
							resp.Add(artikal);
						}
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error transakcije: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public List<Sifarnik> DajVrsteIdentifikacije()
		{
			List<Sifarnik> resp = new List<Sifarnik>();

			try
			{
				connection.Open();
				using (SqlCommand command = new SqlCommand("SELECT * FROM SifarnikVrstaIdentifikacije", connection))
				{
					using (SqlDataReader reader = command.ExecuteReader())
					{
						while (reader.Read())
						{
							Sifarnik artikal = new Sifarnik
							{
								Sifra = Convert.ToInt32(reader["Sifra"]),
								NazivSrpski = reader["Naziv"].ToString(),
								Pasivan = Convert.ToBoolean(reader["Pasivan"])
							};
							resp.Add(artikal);
						}
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error identifikacije: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public List<Sifarnik> DajVrstePlacanja()
		{
			List<Sifarnik> resp = new List<Sifarnik>();

			try
			{
				connection.Open();
				using (SqlCommand command = new SqlCommand("SELECT * FROM SifarnikVrstaPlacanja", connection))
				{
					using (SqlDataReader reader = command.ExecuteReader())
					{
						while (reader.Read())
						{
							Sifarnik artikal = new Sifarnik
							{
								Sifra = Convert.ToInt32(reader["Sifra"]),
								NazivSrpski = reader["Naziv"].ToString(),
								Pasivan = Convert.ToBoolean(reader["Pasivan"])
							};
							resp.Add(artikal);
						}
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error vp: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public List<Sifarnik> DajVrsteRacuna()
		{
			List<Sifarnik> resp = new List<Sifarnik>();

			try
			{
				connection.Open();
				using (SqlCommand command = new SqlCommand("SELECT * FROM SifarnikVrstaRacuna", connection))
				{
					using (SqlDataReader reader = command.ExecuteReader())
					{
						while (reader.Read())
						{
							Sifarnik artikal = new Sifarnik
							{
								Sifra = Convert.ToInt32(reader["Sifra"]),
								NazivSrpski = reader["Naziv"].ToString(),
								Pasivan = Convert.ToBoolean(reader["Pasivan"])
							};
							resp.Add(artikal);
						}
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error vrste racuna: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public OsnovniPodaci DajOsnovnePodatke(int prodavnica)
		{
			OsnovniPodaci resp = new OsnovniPodaci();

			try
			{
				connection.Open();
				using (SqlCommand command = new SqlCommand("SELECT * FROM SifarnikOsnovnihPodataka WHERE Prodavnica = " + prodavnica, connection))
				{
					using (SqlDataReader reader = command.ExecuteReader())
					{
						while (reader.Read())
						{
							resp.NazivProdavnice = reader["NazivProdavnice"].ToString();
							resp.Adresa = reader["Adresa"].ToString();
							resp.PIB = reader["PIB"].ToString();
							resp.Mesto = reader["Mesto"].ToString();
							resp.MaticniBroj = reader["MaticniBroj"].ToString();

						}
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error fetching : {ex.Message}");
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public List<Nalepnica> DajNalepnice(int prodavnica, string username)
		{
			List<Nalepnica> resp = new List<Nalepnica>();

			try
			{
				connection.Open();
				using (SqlCommand command = new SqlCommand("SELECT * FROM Nalepnica WHERE Prodavnica = " + prodavnica + " AND UserName = '" + username + "'", connection))
				{
					using (SqlDataReader reader = command.ExecuteReader())
					{
						while (reader.Read())
						{
							Nalepnica stiker = new Nalepnica
							{
								Prodavnica = prodavnica,
								UserName = username,
								Broj = Convert.ToInt32(reader["Broj"]),
								Datum = reader["Datum"].ToString(),
								Sifra = Convert.ToInt32(reader["SifraArtikla"]),
								NazivSrpski = reader["NazivArtikla"].ToString(),
								NazivKineski = reader["NazivKineski"].ToString(),
								Cena = Convert.ToDecimal(reader["Cena"]),
								KolicinaZaStampu = Convert.ToInt32(reader["KolicinaZaStampu"]),
								KolicinaUlaz = Convert.ToDecimal(reader["KolicinaUlaz"]),
								Lokacija = reader["Lokacija"].ToString(),
								Vreme = Convert.ToDateTime(reader["Vreme"].ToString()).ToString("HH:mm")
							};
							resp.Add(stiker);
						}
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error fetching nalepnice: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public List<Nalepnica> DajNalepniceZaBroj(int prodavnica, int broj, string username)
		{
			List<Nalepnica> resp = new List<Nalepnica>();

			try
			{
				connection.Open();
				using (SqlCommand command = new SqlCommand("SELECT * FROM Nalepnica WHERE Prodavnica = " + prodavnica + " AND UserName = '"
					+ username + "' AND Broj = " + broj, connection))
				{
					using (SqlDataReader reader = command.ExecuteReader())
					{
						while (reader.Read())
						{
							Nalepnica stiker = new Nalepnica
							{
								Prodavnica = prodavnica,
								UserName = username,
								Broj = Convert.ToInt32(reader["Broj"]),
								Datum = Convert.ToDateTime(reader["Datum"].ToString()).ToString("dd.MM.yyyy."),
								Sifra = Convert.ToInt32(reader["SifraArtikla"]),
								NazivSrpski = reader["NazivArtikla"].ToString(),
								NazivKineski = reader["NazivKineski"].ToString(),
								Cena = Convert.ToDecimal(reader["Cena"]),
								KolicinaZaStampu = Convert.ToInt32(reader["KolicinaZaStampu"]),
								KolicinaUlaz = Convert.ToDecimal(reader["KolicinaUlaz"]),
								Lokacija = reader["Lokacija"].ToString(),
								Vreme = Convert.ToDateTime(reader["Vreme"].ToString()).ToString("HH:mm")
							};
							resp.Add(stiker);
						}
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error fetching nalepnice za broj: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public List<Nalepnica> DajNalepniceZaSifruArtikla(int prodavnica, int sifraartikla)
		{
			List<Nalepnica> resp = new List<Nalepnica>();

			try
			{
				connection.Open();
				using (SqlCommand command = new SqlCommand("SELECT * FROM Nalepnica WHERE Prodavnica = " + prodavnica + " AND SifraArtikla = "
					+ sifraartikla, connection))
				{
					using (SqlDataReader reader = command.ExecuteReader())
					{
						while (reader.Read())
						{
							Nalepnica stiker = new Nalepnica
							{
								Prodavnica = prodavnica,
								UserName = reader["UserName"].ToString(),
								Broj = Convert.ToInt32(reader["Broj"]),
								Datum = Convert.ToDateTime(reader["Datum"].ToString()).ToString("dd.MM.yyyy."),
								Sifra = Convert.ToInt32(reader["SifraArtikla"]),
								NazivSrpski = reader["NazivArtikla"].ToString(),
								NazivKineski = reader["NazivKineski"].ToString(),
								Cena = Convert.ToDecimal(reader["Cena"]),
								KolicinaZaStampu = Convert.ToInt32(reader["KolicinaZaStampu"]),
								KolicinaUlaz = Convert.ToDecimal(reader["KolicinaUlaz"]),
								Lokacija = reader["Lokacija"].ToString(),
								Vreme = Convert.ToDateTime(reader["Vreme"].ToString()).ToString("HH:mm")
							};
							resp.Add(stiker);
						}
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error fetching nalepnice za artikal: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public Response SnimiNalepnicu(Nalepnica stiker)
		{
			Response resp = new Response();

			resp.Status = "OK";
			resp.Message = "Nalepnica uspesno snimljena";

			try
			{
				connection.Open();

				SqlCommand cmd = new SqlCommand("INSERT INTO Nalepnica (Broj,Datum,SifraArtikla,NazivArtikla,NazivKineski,Cena,KolicinaZaStampu," +
					"KolicinaUlaz,Lokacija,Vreme,Prodavnica,UserName) VALUES(@Broj,@Datum,@SifraArtikla,@NazivArtikla,@NazivKineski,@Cena," +
					"@KolicinaZaStampu,@KolicinaUlaz,@Lokacija,@Vreme,@Prodavnica,@UserName)", connection);
				cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = stiker.Broj;
				cmd.Parameters.Add("@Datum", SqlDbType.Date).Value = Convert.ToDateTime(stiker.Datum);
				cmd.Parameters.Add("@SifraArtikla", SqlDbType.Int).Value = stiker.Sifra;
				cmd.Parameters.Add("@NazivArtikla", SqlDbType.NVarChar).Value = stiker.NazivSrpski;
				cmd.Parameters.Add("@NazivKineski", SqlDbType.NVarChar).Value = stiker.NazivKineski;
				cmd.Parameters.Add("@Cena", SqlDbType.Decimal).Value = stiker.Cena;
				cmd.Parameters.Add("@KolicinaZaStampu", SqlDbType.Int).Value = stiker.KolicinaZaStampu;
				cmd.Parameters.Add("@KolicinaUlaz", SqlDbType.Decimal).Value = stiker.KolicinaUlaz;
				cmd.Parameters.Add("@Lokacija", SqlDbType.NVarChar).Value = stiker.Lokacija;
				cmd.Parameters.Add("@Vreme", SqlDbType.DateTime).Value = Convert.ToDateTime(stiker.Vreme);
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = stiker.Prodavnica;
				cmd.Parameters.Add("@UserName", SqlDbType.NVarChar).Value = stiker.UserName;

				cmd.ExecuteNonQuery();


			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public Response UpdateNalepnica(Nalepnica art)
		{
			Response resp = new Response();

			resp.Status = "OK";
			resp.Message = "Artikal uspesno snimljen";

			try
			{
				connection.Open();

				SqlCommand cmd = new SqlCommand("UPDATE Nalepnica SET Cena = @Cena,KolicinaUlaz = @KolicinaUlaz,KolicinaZaStampu = @KolicinaZaStampu WHERE SifraArtikla = "
					+ "@Sifra AND Prodavnica = @Prodavnica AND UserName = @UserName AND Broj = @Broj", connection);
				cmd.Parameters.Add("@Cena", SqlDbType.Decimal).Value = art.Cena;
				cmd.Parameters.Add("@Sifra", SqlDbType.Int).Value = art.Sifra;
				cmd.Parameters.Add("@KolicinaUlaz", SqlDbType.Int).Value = art.KolicinaUlaz;
				cmd.Parameters.Add("@KolicinaZaStampu", SqlDbType.Int).Value = art.KolicinaZaStampu;
				cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = art.Broj;
				cmd.Parameters.Add("@UserName", SqlDbType.NVarChar).Value = art.UserName;
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = art.Prodavnica;
				cmd.ExecuteNonQuery();

			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public Response DajNoviBrojNalepnice(int prodavnica, string username)
		{
			Response resp = new Response();
			resp.Status = "Error";
			resp.Message = "Neuspesno dobijena novi broj nalepnice";

			try
			{
				connection.Open();
				SqlDataReader reader;

				int NovaSifra = 1;
				SqlCommand cmd = new SqlCommand("SELECT MAX(Broj) AS Poslednji FROM Nalepnica WHERE Prodavnica = " + prodavnica + " AND UserName = '" + username + "'", connection);
				reader = cmd.ExecuteReader();
				while (reader.Read())
				{
					int test;
					if (int.TryParse(reader["Poslednji"].ToString(), out test))
						NovaSifra = Convert.ToInt32(reader["Poslednji"].ToString()) + 1;
					resp.Status = "OK";
					resp.Message = NovaSifra.ToString();
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error fetching sticker: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public List<int> DajBrojeveNalepnica(int prodavnica, string username)
		{
			List<int> resp = new List<int>();

			try
			{
				connection.Open();
				SqlDataReader reader;

				SqlCommand cmd = new SqlCommand("SELECT Broj FROM dbo.Nalepnica WHERE(Prodavnica = " + prodavnica
					+ ") AND(UserName = '" + username + "') GROUP BY Broj, Prodavnica, UserName ORDER BY Broj DESC", connection);

				reader = cmd.ExecuteReader();

				while (reader.Read())
				{
					resp.Add(Convert.ToInt32(reader["Broj"]));
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error fetching sticker: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public Response BrisiArtikalNalepnice(Nalepnica stiker)
		{
			Response resp = new Response();

			resp.Status = "OK";
			resp.Message = "Artikal iz nalepnice uspesno izbrisan";

			try
			{
				connection.Open();

				SqlCommand cmd = new SqlCommand("DELETE FROM Nalepnica WHERE Prodavnica = @Prodavnica AND UserName = @UserName AND Broj = @Broj "
					+ "AND SifraArtikla = @SifraArtikla AND KolicinaZaStampu = @KolicinaZaStampu", connection);
				cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = stiker.Broj;
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = stiker.Prodavnica;
				cmd.Parameters.Add("@UserName", SqlDbType.NVarChar).Value = stiker.UserName;
				cmd.Parameters.Add("@SifraArtikla", SqlDbType.Int).Value = stiker.Sifra;
				cmd.Parameters.Add("@KolicinaZaStampu", SqlDbType.Int).Value = stiker.KolicinaZaStampu;
				cmd.ExecuteNonQuery();
			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public List<FiskalniRacun> DajBekapFRacune(int prodavnica)
		{
			List<FiskalniRacun> resp = new List<FiskalniRacun>();

			try
			{
				connection.Open();
				using (SqlCommand command = new SqlCommand("SELECT * From FiskalniRacun WHERE Prodavnica = " + prodavnica + " AND Bekap = 'false'", connection))
				{
					using (SqlDataReader reader = command.ExecuteReader())
					{
						double UkupanIznos = 0;
						while (reader.Read())
						{
							FiskalniRacun fr = new FiskalniRacun
							{
								Prodavnica = Convert.ToInt32(reader["Prodavnica"]),
								Kasa = Convert.ToInt32(reader["Kasa"]),
								Broj = Convert.ToInt32(reader["Broj"]),
								Datum = Convert.ToDateTime(reader["Datum"]).ToString("yyyy-MM-dd"),
								VrstaRacuna = Convert.ToInt32(reader["VrstaRacuna"]),
								Transakcija = Convert.ToInt32(reader["Transakcija"]),
								VremeFiskalizacije = Convert.ToDateTime(reader["VremeFiskalizacije"]).ToString("HH:mm"),
								Fiskalizovano = Convert.ToBoolean(reader["Fiskalizovano"]),
							};
							//SqlCommand cmds = new SqlCommand("SELECT * FROM FiskalniRacunStavke WHERE Prodavnica = " + fr.Prodavnica + " AND Kasa = " + fr.Kasa
							//	+ " AND Broj = " + fr.Broj + " AND Brisanje = 0", connection);
							//SqlDataReader reader2 = cmds.ExecuteReader();
							//UkupanIznos = 0;
							//while (reader2.Read())
							//{
							//	FiskalniRacunStavka stavka = new FiskalniRacunStavka
							//	{
							//		Prodavnica = Convert.ToInt32(reader2["Prodavnica"]),
							//		Kasa = Convert.ToInt32(reader2["Kasa"]),
							//		Broj = Convert.ToInt32(reader2["Broj"]),
							//		SifraArtikla = Convert.ToInt32(reader2["SifraArtikla"]),
							//		NazivArtikla = reader2["NazivArtikla"].ToString(),
							//		JedinicaMere = reader2["JedinicaMere"].ToString(),
							//		PDVTarifa = Convert.ToInt32(reader2["PDVTarifa"]),
							//		Kolicina = Convert.ToSingle(reader2["Kolicina"]),
							//		Rabat = Convert.ToSingle(reader2["Rabat"]),
							//		Cena = Convert.ToSingle(reader2["Cena"]),
							//		ProdajnaCena = Convert.ToSingle(reader2["ProdajnaCena"]),
							//		Iznos = Convert.ToSingle(reader2["Iznos"]),
							//		VremeUnosa = Convert.ToDateTime(reader2["VremeUnosa"]).ToString("HH:mm"),
							//		Brisanje = Convert.ToBoolean(reader2["Brisanje"])

							//	};
							//	UkupanIznos += Convert.ToSingle(reader2["Iznos"]);
							//	fr.Stavke.Add(stavka);
							//}
							fr.Iznos = UkupanIznos;
							resp.Add(fr);
						}
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error fetching bekap racune: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public List<FiskalniRacunStavka> DajBekapFRStavke(int prodavnica)
		{
			List<FiskalniRacunStavka> resp = new List<FiskalniRacunStavka>();

			try
			{
				connection.Open();
				using (SqlCommand command = new SqlCommand("SELECT * From FiskalniRacunStavke WHERE Prodavnica = " + prodavnica + " AND Bekap = 'false'", connection))
				{
					using (SqlDataReader reader = command.ExecuteReader())
					{
						while (reader.Read())
						{
							FiskalniRacunStavka stavka = new FiskalniRacunStavka
							{
								Prodavnica = Convert.ToInt32(reader["Prodavnica"]),
								Kasa = Convert.ToInt32(reader["Kasa"]),
								Broj = Convert.ToInt32(reader["Broj"]),
								RBR = Convert.ToInt32(reader["Rbr"]),
								SifraArtikla = Convert.ToInt32(reader["SifraArtikla"]),
								NazivArtikla = reader["NazivArtikla"].ToString(),
								JedinicaMere = reader["JedinicaMere"].ToString(),
								PDVTarifa = Convert.ToInt32(reader["PDVTarifa"]),
								Kolicina = Convert.ToSingle(reader["Kolicina"]),
								Rabat = Convert.ToSingle(reader["Rabat"]),
								Cena = Convert.ToSingle(reader["Cena"]),
								ProdajnaCena = Convert.ToSingle(reader["ProdajnaCena"]),
								Iznos = Convert.ToSingle(reader["Iznos"]),
								VremeUnosa = Convert.ToDateTime(reader["VremeUnosa"]).ToString("HH:mm"),
								Brisanje = Convert.ToBoolean(reader["Brisanje"])

							};
							resp.Add(stavka);
						}
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error fetching bekap stavke: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public PagedResult<FiskalniRacunStavka> DajBekapFRStavkePaged(int prodavnica, int pageNumber, int pageSize)
		{
			List<FiskalniRacunStavka> resp = new List<FiskalniRacunStavka>();
			int totalCount = 0;
			try
			{
				connection.Open();
				string countQuery = @"SELECT COUNT(*) 
                              FROM FiskalniRacunStavke
                              WHERE Prodavnica = @Prodavnica AND Bekap = 'false'";

				SqlCommand countCmd = new SqlCommand(countQuery, connection);
				countCmd.Parameters.AddWithValue("@Prodavnica", prodavnica);

				totalCount = (int)countCmd.ExecuteScalar();
				using (SqlCommand command = new SqlCommand("SELECT * From FiskalniRacunStavke WHERE Prodavnica = " + prodavnica + " AND Bekap = 'false'", connection))
				{
					command.Parameters.AddWithValue("@Offset", (pageNumber - 1) * pageSize);
					command.Parameters.AddWithValue("@PageSize", pageSize);
					using (SqlDataReader reader = command.ExecuteReader())
					{
						while (reader.Read())
						{
							FiskalniRacunStavka stavka = new FiskalniRacunStavka
							{
								Prodavnica = Convert.ToInt32(reader["Prodavnica"]),
								Kasa = Convert.ToInt32(reader["Kasa"]),
								Broj = Convert.ToInt32(reader["Broj"]),
								SifraArtikla = Convert.ToInt32(reader["SifraArtikla"]),
								NazivArtikla = reader["NazivArtikla"].ToString(),
								JedinicaMere = reader["JedinicaMere"].ToString(),
								PDVTarifa = Convert.ToInt32(reader["PDVTarifa"]),
								Kolicina = Convert.ToSingle(reader["Kolicina"]),
								Rabat = Convert.ToSingle(reader["Rabat"]),
								Cena = Convert.ToSingle(reader["Cena"]),
								ProdajnaCena = Convert.ToSingle(reader["ProdajnaCena"]),
								Iznos = Convert.ToSingle(reader["Iznos"]),
								VremeUnosa = Convert.ToDateTime(reader["VremeUnosa"]).ToString("HH:mm"),
								Brisanje = Convert.ToBoolean(reader["Brisanje"])

							};
							resp.Add(stavka);
						}
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error fetching bekap stavke pregled: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}

			//return resp;
			return new PagedResult<FiskalniRacunStavka>(
			resp,
			totalCount,
			pageNumber,
			pageSize);
		}

		public Response SetujBekapFracun(int broj, int kasa)
		{
			Response resp = new Response();
			resp.Status = "OK";
			resp.Message = "Fiskalni racun bekapovan";

			try
			{
				connection.Open();

				SqlCommand cmd = new SqlCommand("UPDATE FiskalniRacun SET Bekap = 'true' WHERE Broj = " + broj + " AND Kasa = " + kasa, connection);
				cmd.ExecuteNonQuery();
			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public Response SetujBekapFRStavku(int broj, int kasa)
		{
			Response resp = new Response();
			resp.Status = "OK";
			resp.Message = "Fiskalna stavka bekapovana";

			try
			{
				connection.Open();

				SqlCommand cmd = new SqlCommand("UPDATE FiskalniRacunStavke SET Bekap = 'true' WHERE Broj = " + broj + " AND Kasa = " + kasa, connection);
				cmd.ExecuteNonQuery();
			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public Response SetujBekapFStavka(int broj, int rbr, int kasa)
		{
			Response resp = new Response();
			resp.Status = "OK";
			resp.Message = "Fiskalni racun bekapovan";

			try
			{
				connection.Open();

				SqlCommand cmd = new SqlCommand("UPDATE FiskalniRacunStavke SET Bekap = 'true' WHERE Broj = " + broj + " AND Rbr = " + rbr + "AND Kasa = " + kasa, connection);
				cmd.ExecuteNonQuery();
			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public Response SetujBekapPFR(int prdavnica, int kasa, int broj)
		{
			Response resp = new Response();
			resp.Status = "OK";
			resp.Message = "PFR bekapovan";

			try
			{
				connection.Open();

				SqlCommand cmd = new SqlCommand("UPDATE FiskalniRacunPFR SET Bekap = 'true' WHERE Prodavnica = " + prdavnica + " AND Kasa = " + kasa + " AND Broj = " + broj, connection);
				cmd.ExecuteNonQuery();
			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public List<Artikal> DajBekapArtikle(int prodavnica)
		{
			List<Artikal> resp = new List<Artikal>();

			try
			{
				connection.Open();
				using (SqlCommand command = new SqlCommand("SELECT dbo.SifarnikArtikli.*, dbo.Lager.Cena,dbo.Lager.Zaliha, dbo.Lager.Prodavnica " +
					"FROM dbo.Lager INNER JOIN "
					+ "dbo.SifarnikArtikli ON dbo.Lager.SifraArtikla = dbo.SifarnikArtikli.Sifra WHERE (dbo.Lager.Prodavnica = " + prodavnica
					+ " AND Bekap = 'false')", connection))
				{
					using (SqlDataReader reader = command.ExecuteReader())
					{
						while (reader.Read())
						{
							Artikal artikal = new Artikal
							{
								Prodavnica = reader.GetIntSafe("Prodavnica"),
								Grupa = reader.GetIntSafe("Grupa"),
								Sifra = reader.GetIntSafe("Sifra"),
								NazivSrpski = reader["NazivSrpski"].ToString(),
								NazivKineski = reader["NazivKineski"].ToString(),
								Opis = reader["Opis"].ToString(),
								KataloskiBroj = reader["KataloskiBroj"].ToString(),
								BarCod = reader["BarCod"].ToString(),
								JedinicaMere = reader["JedinicaMere"].ToString(),
								TipPoreskeStope = reader.GetIntSafe("TipPoreskeStope"),
								Cena = reader.GetDecimalSafe("Cena"),
								Zaliha = reader.GetDecimalSafe("Zaliha"),
								Pasivan = reader.GetBoolSafe("Pasivan")
								//Popust = reader.GetDecimalSafe("Popust"),
								//PopustAktivan = reader.GetBoolSafe("PopustAktivan")
							};
							resp.Add(artikal);
						}
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error fetching bekap articles: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public Response SetujBekapArtikal(int sifra)
		{
			Response resp = new Response();

			resp.Status = "OK";
			resp.Message = "Artikal bekapovan";

			try
			{
				connection.Open();

				SqlCommand cmd = new SqlCommand("UPDATE SifarnikArtikli SET Bekap = 'true' WHERE Sifra = " + sifra, connection);
				cmd.ExecuteNonQuery();
			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}


			return resp;
		}

		public List<FRVrstaPlacanja> DajBekapVrstePlacanja(int prodavnica)
		{
			List<FRVrstaPlacanja> resp = new List<FRVrstaPlacanja>();

			try
			{
				SqlDataReader reader;

				connection.Open();

				SqlCommand cmd = new SqlCommand("SELECT * FROM FiskalniRacunVrstePlacanja WHERE Prodavnica = " + prodavnica + " AND Bekap = 'false'", connection);
				reader = cmd.ExecuteReader();

				while (reader.Read())
				{
					FRVrstaPlacanja fvp = new FRVrstaPlacanja();

					fvp.Prodavnica = prodavnica;
					fvp.Kasa = Convert.ToInt32(reader["Kasa"]);
					fvp.Broj = Convert.ToInt32(reader["Broj"]);
					fvp.VrstaPlacanja = Convert.ToInt32(reader["VrstaPlacanja"]);
					fvp.Iznos = Convert.ToDouble(reader["Iznos"]);
					fvp.Datum = reader["Datum"].ToString();

					resp.Add(fvp);
				}
			}
			catch (SqlException e)
			{
				Console.WriteLine(e.Message);
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public Response SetujBekapVrstaPlacanja(int prodavnica, int broj, int kasa,int vrstaplacanja)
		{
			Response resp = new Response();
			resp.Status = "OK";
			resp.Message = "Fiskalni racun bekapovan";

			try
			{
				connection.Open();

				SqlCommand cmd = new SqlCommand("UPDATE FiskalniRacunVrstePlacanja SET Bekap = 'true' WHERE Broj = " + broj + 
					" AND Prodavnica = " + prodavnica + " AND Kasa = " + kasa + " AND VrstaPlacanja = " + vrstaplacanja, connection);
				cmd.ExecuteNonQuery();
			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public List<NalepnicaBekap> DajBekapNalepnice(int prodavnica)
		{
			List<NalepnicaBekap> resp = new List<NalepnicaBekap>();

			try
			{
				SqlDataReader reader;

				connection.Open();

				SqlCommand cmd = new SqlCommand("SELECT * FROM Nalepnica WHERE Prodavnica = " + prodavnica + " AND Bekap = 'false'", connection);
				reader = cmd.ExecuteReader();

				while (reader.Read())
				{
					NalepnicaBekap fvp = new NalepnicaBekap();

					fvp.Prodavnica = prodavnica;
					fvp.Broj = Convert.ToInt32(reader["Broj"]);
					fvp.Sifra = Convert.ToInt32(reader["SifraArtikla"]);
					fvp.NazivSrpski = reader["NazivArtikla"].ToString();
					fvp.Datum = Convert.ToDateTime(reader["Datum"]).ToString("yyyy-MM-dd");
					fvp.NazivKineski = reader["NazivKineski"].ToString();
					fvp.KolicinaZaStampu = Convert.ToInt32(reader["KolicinaZaStampu"]);
					fvp.KolicinaUlaz = Convert.ToDecimal(reader["KolicinaUlaz"]);
					fvp.Lokacija = reader["Lokacija"].ToString();
					fvp.Vreme = Convert.ToDateTime(reader["Vreme"]).ToString("HH:mm");

					resp.Add(fvp);
				}
			}
			catch (SqlException e)
			{
				Console.WriteLine(e.Message);
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public Response SetujBekapNalepnica(int broj)
		{
			Response resp = new Response();
			resp.Status = "OK";
			resp.Message = "Nalepnica bekapovana";

			try
			{
				connection.Open();

				SqlCommand cmd = new SqlCommand("UPDATE Nalepnica SET Bekap = 'true' WHERE Broj = " + broj, connection);
				cmd.ExecuteNonQuery();
			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public Response SnimiStavkuPopisa(ArtikalPopis art)
		{
			Response resp = new Response();
			SqlDataReader reader;
			SqlCommand cmd;

			resp.Status = "OK";
			resp.Message = "Stavka popisa uspesno snimljena";

			try
			{
				connection.Open();

				if (Globals.TekuciBrojPopisa == 0)
				{
					cmd = new SqlCommand("SELECT Broj, Datum, Knjizeno FROM dbo.Popis WHERE (Knjizeno = 0) ORDER BY Broj DESC", connection);
					reader = cmd.ExecuteReader();

					if (reader.HasRows)
					{
						while (reader.Read())
						{
							Globals.TekuciBrojPopisa = Convert.ToInt32(reader["Broj"]);
						}
					}
					else
					{
						reader.Close();
						cmd = new SqlCommand("SELECT MAX(Broj) AS Poslednji FROM Popis", connection);
						reader = cmd.ExecuteReader();
						while (reader.Read())
						{
							int test;
							if (int.TryParse(reader["Poslednji"].ToString(), out test))
								Globals.TekuciBrojPopisa = Convert.ToInt32(reader["Poslednji"].ToString()) + 1;
						}
						reader.Close();

						if (Globals.TekuciBrojPopisa == 0)
						{
							Globals.TekuciBrojPopisa = 1;
						}

						cmd = new SqlCommand("INSERT INTO Popis VALUES(" + Globals.TekuciBrojPopisa + ",'" + DateTime.Now.ToString("yyyy-MM-dd") + "',0)", connection);
						reader = cmd.ExecuteReader();
						resp.Message = "PopisNoviPopis";
					}
				}

				cmd = new SqlCommand("SELECT * FROM PopisStavke WHERE SifraArtikla = @Sifra AND ID = @ID", connection);
				cmd.Parameters.Add("@Sifra", SqlDbType.Int).Value = art.SifraArtikla;
				cmd.Parameters.Add("@ID", SqlDbType.Int).Value = art.IDStavke;
				reader = cmd.ExecuteReader();

				if (reader.HasRows)
				{
					cmd = new SqlCommand("UPDATE PopisStavke SET KolicinaPopis = @KolicinaPopis,Datum = @Datum, Vreme = @Vreme " +
						"WHERE SifraArtikla = @SifraArtikla AND ID = @ID", connection);
					cmd.Parameters.Add("@Datum", SqlDbType.Date).Value = Convert.ToDateTime(DateTime.Now.ToString("yyyy-MM-dd"));
					cmd.Parameters.Add("@Vreme", SqlDbType.DateTime).Value = Convert.ToDateTime(DateTime.Now.ToString("HH:mm:ss"));
					cmd.Parameters.Add("@SifraArtikla", SqlDbType.Int).Value = art.SifraArtikla;
					cmd.Parameters.Add("@KolicinaPopis", SqlDbType.Int).Value = art.KolicinaPopis;
					cmd.Parameters.Add("@ID", SqlDbType.Int).Value = art.IDStavke;
					cmd.ExecuteNonQuery();
					resp.Message = "PopisStavkaAzurirana";
				}
				else
				{
					cmd = new SqlCommand("INSERT INTO PopisStavke (Broj, Datum, Vreme, SifraArtikla, Naziv, NazivKineski, KolicinaUSistemu,KolicinaPopis, Knjizeno)  " +
						"VALUES(@Broj,@Datum,@Vreme, @SifraArtikla,@Naziv,@NazivKineski,@KolicinaUSistemu,@KolicinaPopis,@Knjizeno,@IDUredjaja)", connection);
					cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = Globals.TekuciBrojPopisa;
					cmd.Parameters.Add("@Datum", SqlDbType.Date).Value = Convert.ToDateTime(DateTime.Now.ToString("yyyy-MM-dd"));
					cmd.Parameters.Add("@Vreme", SqlDbType.DateTime).Value = Convert.ToDateTime(DateTime.Now.ToString("HH:mm:ss"));
					cmd.Parameters.Add("@SifraArtikla", SqlDbType.Int).Value = art.SifraArtikla;
					cmd.Parameters.Add("@Naziv", SqlDbType.NVarChar).Value = art.Naziv;
					cmd.Parameters.Add("@NazivKineski", SqlDbType.NVarChar).Value = art.NazivKineski;
					cmd.Parameters.Add("@KolicinaUSistemu", SqlDbType.Int).Value = 0;
					cmd.Parameters.Add("@KolicinaPopis", SqlDbType.Int).Value = art.KolicinaPopis;
					cmd.Parameters.Add("@Knjizeno", SqlDbType.Bit).Value = false;
					cmd.Parameters.Add("@IDUredjaja", SqlDbType.Int).Value = art.IDUredjaja;
					cmd.Parameters.Add("@Cena", SqlDbType.Float).Value = art.Cena;

					cmd.ExecuteNonQuery();
					resp.Message = "PopisNovaStavka";
				}
			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public Response DodajStavkuPopisa(ArtikalPopis art, bool serverskovreme)
		{
			Response resp = new Response();
			SqlDataReader reader;
			SqlCommand cmd;

			resp.Status = "OK";
			resp.Message = "Stavka popisa uspesno dodata";

			try
			{
				connection.Open();

				if (Globals.TekuciBrojPopisa == 0)
				{
					cmd = new SqlCommand("SELECT Broj, Datum, Knjizeno FROM dbo.Popis WHERE (Knjizeno = 0) ORDER BY Broj DESC", connection);
					reader = cmd.ExecuteReader();

					if (reader.HasRows)
					{
						while (reader.Read())
						{
							Globals.TekuciBrojPopisa = Convert.ToInt32(reader["Broj"]);
						}
					}
					else
					{
						reader.Close();
						cmd = new SqlCommand("SELECT MAX(Broj) AS Poslednji FROM Popis", connection);
						reader = cmd.ExecuteReader();
						while (reader.Read())
						{
							int test;
							if (int.TryParse(reader["Poslednji"].ToString(), out test))
								Globals.TekuciBrojPopisa = Convert.ToInt32(reader["Poslednji"].ToString()) + 1;
						}
						reader.Close();

						if (Globals.TekuciBrojPopisa == 0)
						{
							Globals.TekuciBrojPopisa = 1;
						}

						cmd = new SqlCommand("INSERT INTO Popis VALUES(" + Globals.TekuciBrojPopisa + ",'" + DateTime.Now.ToString("yyyy-MM-dd") + "',0)", connection);
						reader = cmd.ExecuteReader();
						resp.Message = "PopisNoviPopis";
					}
				}

				//cmd = new SqlCommand("SELECT * FROM PopisStavke WHERE SifraArtikla = @Sifra AND Knjizeno = 'false' AND Broj = @Broj ", connection);
				//cmd.Parameters.Add("@Sifra", SqlDbType.Int).Value = art.SifraArtikla;
				//cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = Globals.TekuciBrojPopisa;
				//reader = cmd.ExecuteReader();

				//if (reader.HasRows)
				//{
				//	cmd = new SqlCommand("UPDATE PopisStavke SET KolicinaPopis += @KolicinaPopis,Datum = @Datum, Vreme = @Vreme " +
				//		"WHERE SifraArtikla = @SifraArtikla AND Broj = @Broj AND Knjizeno = 'false'", connection);
				//	cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = Globals.TekuciBrojPopisa;
				//	cmd.Parameters.Add("@Datum", SqlDbType.Date).Value = Convert.ToDateTime(DateTime.Now.ToString("yyyy-MM-dd"));
				//	cmd.Parameters.Add("@Vreme", SqlDbType.DateTime).Value = Convert.ToDateTime(DateTime.Now.ToString("HH:mm:ss"));
				//	cmd.Parameters.Add("@SifraArtikla", SqlDbType.Int).Value = art.SifraArtikla;
				//	cmd.Parameters.Add("@KolicinaPopis", SqlDbType.Int).Value = art.KolicinaPopis;
				//	cmd.ExecuteNonQuery();
				//	resp.Message = "PopisStavkaAzurirana";
				//}
				//else
				//{
				cmd = new SqlCommand("INSERT INTO PopisStavke (Broj, Datum, Vreme, SifraArtikla, Naziv, NazivKineski, KolicinaUSistemu,KolicinaPopis, Knjizeno,IDUredjaja)  " +
					"VALUES(@Broj,@Datum,@Vreme, @SifraArtikla,@Naziv,@NazivKineski,@KolicinaUSistemu,@KolicinaPopis,@Knjizeno,@IDUredjaja)", connection);
				cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = Globals.TekuciBrojPopisa;
				if (serverskovreme)
				{
					cmd.Parameters.Add("@Datum", SqlDbType.Date).Value = Convert.ToDateTime(DateTime.Now.ToString("yyyy-MM-dd"));
					cmd.Parameters.Add("@Vreme", SqlDbType.DateTime).Value = Convert.ToDateTime(DateTime.Now.ToString("HH:mm:ss"));
				}
				else
				{
					cmd.Parameters.Add("@Datum", SqlDbType.Date).Value = Convert.ToDateTime(art.Datum.ToString("yyyy-MM-dd"));
					cmd.Parameters.Add("@Vreme", SqlDbType.DateTime).Value = Convert.ToDateTime(art.Vreme.ToString("HH:mm:ss"));
				}
				cmd.Parameters.Add("@SifraArtikla", SqlDbType.Int).Value = art.SifraArtikla;
				cmd.Parameters.Add("@Naziv", SqlDbType.NVarChar).Value = art.Naziv;
				cmd.Parameters.Add("@NazivKineski", SqlDbType.NVarChar).Value = art.NazivKineski;
				cmd.Parameters.Add("@KolicinaUSistemu", SqlDbType.Int).Value = 0;
				cmd.Parameters.Add("@KolicinaPopis", SqlDbType.Int).Value = art.KolicinaPopis;
				cmd.Parameters.Add("@Knjizeno", SqlDbType.Bit).Value = false;
				cmd.Parameters.Add("@IDUredjaja", SqlDbType.Int).Value = art.IDUredjaja;
				cmd.ExecuteNonQuery();
				resp.Message = "PopisNovaStavka";

				cmd = new SqlCommand("SELECT * FROM PopisStavke WHERE SifraArtikla = @Sifra AND Knjizeno = 'false' AND Broj = @Broj ORDER BY ID DESC", connection);
				cmd.Parameters.Add("@Sifra", SqlDbType.Int).Value = art.SifraArtikla;
				cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = Globals.TekuciBrojPopisa;
				reader = cmd.ExecuteReader();

				while (reader.Read())
				{
					resp.Message = reader["ID"].ToString()!;
					break;
				}
				//}
			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public Response BrisiStavkuPopisa(ArtikalPopis art)
		{
			Response resp = new Response();
			//SqlDataReader reader;
			SqlCommand cmd;

			resp.Status = "OK";
			resp.Message = "Stavka popisa uspesno snimljena";

			try
			{
				connection.Open();

				//if (Globals.TekuciBrojPopisa == 0)
				//{
				//	cmd = new SqlCommand("SELECT Broj, Datum, Knjizeno FROM dbo.Popis WHERE (Knjizeno = 0) ORDER BY Broj DESC", connection);
				//	reader = cmd.ExecuteReader();

				//	if (reader.HasRows)
				//	{
				//		while (reader.Read())
				//		{
				//			Globals.TekuciBrojPopisa = Convert.ToInt32(reader["Broj"]);
				//		}
				//	}
				//	else
				//	{
				//		reader.Close();
				//		cmd = new SqlCommand("SELECT MAX(Broj) AS Poslednji FROM Popis", connection);
				//		reader = cmd.ExecuteReader();
				//		while (reader.Read())
				//		{
				//			int test;
				//			if (int.TryParse(reader["Poslednji"].ToString(), out test))
				//				Globals.TekuciBrojPopisa = Convert.ToInt32(reader["Poslednji"].ToString()) + 1;
				//		}
				//		reader.Close();

				//		if (Globals.TekuciBrojPopisa == 0)
				//		{
				//			Globals.TekuciBrojPopisa = 1;
				//		}

				//		cmd = new SqlCommand("INSERT INTO Popis VALUES(" + Globals.TekuciBrojPopisa + ",'" + DateTime.Now.ToString("yyyy-MM-dd") + "',0)", connection);
				//		reader = cmd.ExecuteReader();
				//		resp.Message = "PopisNoviPopis";
				//	}
				//}

				//cmd = new SqlCommand("SELECT * FROM PopisStavke WHERE SifraArtikla = @Sifra AND Knjizeno = 'false' AND Broj = @Broj ", connection);
				//cmd.Parameters.Add("@Sifra", SqlDbType.Int).Value = art.SifraArtikla;
				//cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = Globals.TekuciBrojPopisa;
				//reader = cmd.ExecuteReader();

				//if (reader.HasRows)
				//{
				//	cmd = new SqlCommand("UPDATE PopisStavke SET KolicinaPopis = @KolicinaPopis,Datum = @Datum, Vreme = @Vreme " +
				//		"WHERE SifraArtikla = @SifraArtikla AND Broj = @Broj AND Knjizeno = 'false'", connection);
				//	cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = Globals.TekuciBrojPopisa;
				//	cmd.Parameters.Add("@Datum", SqlDbType.Date).Value = Convert.ToDateTime(DateTime.Now.ToString("yyyy-MM-dd"));
				//	cmd.Parameters.Add("@Vreme", SqlDbType.DateTime).Value = Convert.ToDateTime(DateTime.Now.ToString("HH:mm:ss"));
				//	cmd.Parameters.Add("@SifraArtikla", SqlDbType.Int).Value = art.SifraArtikla;
				//	cmd.Parameters.Add("@KolicinaPopis", SqlDbType.Int).Value = art.KolicinaPopis;
				//	cmd.ExecuteNonQuery();
				//	resp.Message = "PopisStavkaAzurirana";
				//}
				//else
				//{
				//	cmd = new SqlCommand("INSERT INTO PopisStavke (Broj, Datum, Vreme, SifraArtikla, Naziv, NazivKineski, KolicinaUSistemu,KolicinaPopis, Knjizeno)  " +
				//		"VALUES(@Broj,@Datum,@Vreme, @SifraArtikla,@Naziv,@NazivKineski,@KolicinaUSistemu,@KolicinaPopis,@Knjizeno)", connection);
				//	cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = Globals.TekuciBrojPopisa;
				//	cmd.Parameters.Add("@Datum", SqlDbType.Date).Value = Convert.ToDateTime(DateTime.Now.ToString("yyyy-MM-dd"));
				//	cmd.Parameters.Add("@Vreme", SqlDbType.DateTime).Value = Convert.ToDateTime(DateTime.Now.ToString("HH:mm:ss"));
				//	cmd.Parameters.Add("@SifraArtikla", SqlDbType.Int).Value = art.SifraArtikla;
				//	cmd.Parameters.Add("@Naziv", SqlDbType.NVarChar).Value = art.Naziv;
				//	cmd.Parameters.Add("@NazivKineski", SqlDbType.NVarChar).Value = art.NazivKineski;
				//	cmd.Parameters.Add("@KolicinaUSistemu", SqlDbType.Int).Value = 0;
				//	cmd.Parameters.Add("@KolicinaPopis", SqlDbType.Int).Value = art.KolicinaPopis;
				//	cmd.Parameters.Add("@Knjizeno", SqlDbType.Bit).Value = false;

				//	cmd.ExecuteNonQuery();
				//	resp.Message = "PopisNovaStavka";
				//}
				cmd = new SqlCommand("DELETE FROM PopisStavke WHERE SifraArtikla = @SifraArtikla AND Broj = @Broj AND Knjizeno = 'false'", connection);
				cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = Globals.TekuciBrojPopisa;
				cmd.Parameters.Add("@SifraArtikla", SqlDbType.Int).Value = art.SifraArtikla;
				cmd.ExecuteNonQuery();
			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public Response KnjiziPopis(int brojpopisa)
		{
			Response resp = new Response();
			SqlCommand cmd;

			resp.Status = "OK";
			resp.Message = "Popis uspesno proknjizen.";

			try
			{
				connection.Open();

				cmd = new SqlCommand("UPDATE Popis SET Knjizeno = 'true' WHERE Broj = " + brojpopisa, connection);
				cmd.ExecuteNonQuery();
				cmd = new SqlCommand("UPDATE PopisStavke SET Knjizeno = 'true' WHERE Broj = " + brojpopisa, connection);
				cmd.ExecuteNonQuery();
				Globals.TekuciBrojPopisa = 0;
			}
			catch (Exception e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}


			return resp;
		}

		public List<Popis> DajPopise()
		{
			List<Popis> resp = new List<Popis>();
			SqlCommand cmd;
			SqlDataReader reader;

			try
			{
				connection.Open();

				cmd = new SqlCommand("SELECT * FROM Popis ORDER BY Broj DESC", connection);
				reader = cmd.ExecuteReader();

				while (reader.Read())
				{
					Popis p = new Popis();
					p.Broj = Convert.ToInt32(reader["Broj"]);
					p.Datum = Convert.ToDateTime(reader["Datum"]);
					p.Knjizeno = Convert.ToBoolean(reader["Knjizeno"]);
					resp.Add(p);
				}
			}
			catch (Exception e)
			{
				Console.WriteLine(e.Message);
			}

			return resp;
		}

		public List<PopisStavke> DajStavkePopisa(int brojpopisa)
		{
			List<PopisStavke> resp = new List<PopisStavke>();
			SqlCommand cmd;
			SqlDataReader reader;
			try
			{
				connection.Open();
				cmd = new SqlCommand("SELECT * FROM PopisStavke WHERE Broj = " + brojpopisa + " ORDER BY Vreme DESC", connection);
				reader = cmd.ExecuteReader();
				while (reader.Read())
				{
					PopisStavke ps = new PopisStavke();
					ps.Broj = Convert.ToInt32(reader["Broj"]);
					ps.Datum = Convert.ToDateTime(reader["Datum"]);
					ps.Vreme = reader["Vreme"].ToString();
					ps.SifraArtikla = Convert.ToInt32(reader["SifraArtikla"]);
					ps.Naziv = reader["Naziv"].ToString();
					ps.NazivKineski = reader["NazivKineski"].ToString();
					ps.KolicinaUSistemu = Convert.ToDecimal(reader["KolicinaUSistemu"]);
					ps.KolicinaPopis = Convert.ToDecimal(reader["KolicinaPopis"]);
					ps.Knjizeno = Convert.ToBoolean(reader["Knjizeno"]);
					ps.IDUredjaja = Convert.ToInt32(reader["IDUredjaja"]);
					ps.Cena = Convert.ToDecimal(reader["Cena"]);
					resp.Add(ps);
				}
			}
			catch (Exception e)
			{
				Console.WriteLine(e.Message);
			}
			return resp;
		}

		public Response DajVrednostPopisa(int brojpopisa)
		{
			Response resp = new Response();
			SqlCommand cmd;
			SqlDataReader reader;

			try
			{
				connection.Open();
				cmd = new SqlCommand("SELECT dbo.PopisStavke.Broj, SUM(dbo.Lager.Cena * dbo.PopisStavke.KolicinaPopis) AS Vrednost " +
									"FROM dbo.Lager RIGHT OUTER JOIN dbo.PopisStavke ON dbo.Lager.SifraArtikla = dbo.PopisStavke.SifraArtikla " +
									"GROUP BY dbo.PopisStavke.Broj HAVING(dbo.PopisStavke.Broj = 3)", connection);
				reader = cmd.ExecuteReader();

			}
			catch (Exception e)
			{
				Console.WriteLine(e.Message);
			}

			return resp;
		}

		public void DaLiKolonaPostoji(string schemaName, string tableName, string columnName, string columnDefinition) // npr "NVARCHAR(100) NULL"
		{

			connection.Open();

			string sql = @"IF NOT EXISTS (SELECT 1 FROM sys.columns c INNER JOIN sys.tables t ON c.object_id = t.object_id
								INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
								WHERE t.name = @TableName
								AND s.name = @SchemaName
								AND c.name = @ColumnName
					)
					BEGIN
						DECLARE @sql NVARCHAR(MAX)
						SET @sql = 'ALTER TABLE [' + @SchemaName + '].[' + @TableName + '] 
                        ADD [' + @ColumnName + '] " + columnDefinition + @"'
						EXEC(@sql)
						END";

			using (SqlCommand cmd = new SqlCommand(sql, connection))
			{
				cmd.Parameters.AddWithValue("@TableName", tableName);
				cmd.Parameters.AddWithValue("@SchemaName", schemaName);
				cmd.Parameters.AddWithValue("@ColumnName", columnName);

				cmd.ExecuteNonQuery();
			}
		}

		public void KreirajTabeluSifarnikKasira() 
		{

			connection.Open();

			try
			{
				string sql = @"IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = @TableName AND schema_id = SCHEMA_ID('dbo'))
				BEGIN
                CREATE TABLE [dbo].[SifarnikKasira](
	                        [Prodavnica] [int] NULL,
	                        [Sifra] [int] IDENTITY(1,1) NOT NULL,
	                        [Ime] [nvarchar](100) NULL,
	                        [Lozinka] [nvarchar](20) NULL,
	                        [Bekap] [bit] NULL)
				END";

				using (SqlCommand cmd = new SqlCommand(sql, connection))
				{
					cmd.Parameters.AddWithValue("@TableName", "SifarnikKasira");

					cmd.ExecuteNonQuery();
				}
			}
			catch(Exception ex)
			{
				Console.WriteLine(ex.Message);
			}
			finally
			{
				connection.Close();
			}
		}

		public void KreirajTabeluPreuzetiNoviKasiri()
		{

			connection.Open();

			try
			{
				string sql = @"IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = @TableName AND schema_id = SCHEMA_ID('dbo'))
				BEGIN
                CREATE TABLE [dbo].[PreuzetiNoviKasiri](
	                        [Prodavnica] [int] NULL,
	                        [SifraKasira] [int] NULL,
	                        [Kasa] [int] NULL)
				END";

				using (SqlCommand cmd = new SqlCommand(sql, connection))
				{
					cmd.Parameters.AddWithValue("@TableName", "PreuzetiNoviKasiri");

					cmd.ExecuteNonQuery();
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine(ex.Message);
			}
			finally
			{
				Console.WriteLine("Tabela PreuzetiNoviKasiri kreirana");
				LoggerFile.Log("Tabela PreuzetiNoviKasiri kreirana");
				connection.Close();
			}
		}

		//public void DaLiKolonePostoje(string schemaName, string tableName, List<ColumnDefinition> columns)
		//{

		//	connection.Open();
		//	try
		//	{
		//		var sb = new StringBuilder();

		//		foreach (var col in columns)
		//		{
		//			// Minimalna validacija (dovoljna za interni kod)
		//			if (!Regex.IsMatch(col.Name!, @"^[a-zA-Z0-9_]+$"))
		//				throw new Exception("Invalid column name");

		//			string nullablePart = col.IsNullable ? "NULL" : "NOT NULL";
		//			string defaultPart = "";

		//			if (!string.IsNullOrWhiteSpace(col.DefaultValue))
		//			{
		//				defaultPart = $" DEFAULT {col.DefaultValue}";
		//			}

		//			sb.Append($@"IF NOT EXISTS ( SELECT 1 FROM sys.columns c INNER JOIN sys.tables t ON c.object_id = t.object_id
		//						INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
		//						WHERE t.name = '{tableName}'
		//						AND s.name = '{schemaName}'
		//						AND c.name = '{col.Name}'
		//					)
		//					BEGIN
		//						ALTER TABLE [{schemaName}].[{tableName}]
		//						ADD [{col.Name}] {col.DataType} {nullablePart}{defaultPart}
		//						END
		//			");
		//		}

		//		using (SqlCommand cmd = new SqlCommand(sb.ToString(), connection))
		//		{
		//			cmd.ExecuteNonQuery();
		//		}
		//	}
		//	catch (Exception ex)
		//	{
		//		Console.WriteLine($"Error checking/adding columns: {ex.Message}");
		//		// Log the error as needed
		//		throw; // Re-throw or handle as appropriate
		//	}
		//	finally
		//	{
		//		connection.Close();

		//	}
		//}
		public void DaLiKolonePostoje(string schemaName, string tableName, List<ColumnDefinition> columns)
		{
			connection.Open();
			try
			{
				var sb = new StringBuilder();

				foreach (var col in columns)
				{
					// Minimalna validacija (dovoljna za interni kod)
					if (!Regex.IsMatch(col.Name!, @"^[a-zA-Z0-9_]+$"))
						throw new Exception("Invalid column name");

					string nullablePart = col.IsNullable ? "NULL" : "NOT NULL";
					string defaultPart = "";
					string withValuesPart = "";

					if (!string.IsNullOrWhiteSpace(col.DefaultValue))
					{
						// Dobra praksa: Imenujemo constraint kako SQL Server ne bi pravio nasumična imena
						string constraintName = $"DF_{tableName}_{col.Name}";
						defaultPart = $" CONSTRAINT [{constraintName}] DEFAULT {col.DefaultValue}";

						// Ključni dodatak: Ako tabela ima podatke, popuni ih ovom default vrednošću
						withValuesPart = " WITH VALUES";
					}

					sb.Append($@"
                IF NOT EXISTS ( 
                    SELECT 1 FROM sys.columns c 
                    INNER JOIN sys.tables t ON c.object_id = t.object_id
                    INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
                    WHERE t.name = '{tableName}'
                    AND s.name = '{schemaName}'
                    AND c.name = '{col.Name}'
                )
                BEGIN
                    ALTER TABLE [{schemaName}].[{tableName}]
                    ADD [{col.Name}] {col.DataType} {nullablePart}{defaultPart}{withValuesPart}
                END
            ");
				}

				using (SqlCommand cmd = new SqlCommand(sb.ToString(), connection))
				{
					cmd.ExecuteNonQuery();
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error checking/adding columns: {ex.Message}");
				throw;
			}
			finally
			{
				connection.Close();
			}
		}


		public Response SetujTerminZaPromet(string termin,string mail,string emailzaknjigovodju)
		{
			Response resp = new Response();
			resp.Status = "OK";
			resp.Message = "Termin za promet postavljen";
			try
			{
				connection.Open();
				SqlCommand cmd;
				if (termin == "--")
				{
					
					cmd = new SqlCommand("UPDATE SetovanjaZaProdavnicu SET TerminZaPromet = NULL", connection);
				}
				else
				{
					cmd = new SqlCommand("UPDATE SetovanjaZaProdavnicu SET TerminZaPromet = @Termin, EmailZaPromet = @Mail, EMailZaKnjigovodju = @EKnjigo", connection);
					bool isValidTime = TimeSpan.TryParse(termin, out TimeSpan time);
					if (isValidTime)
					{
						cmd.Parameters.Add("@Termin", SqlDbType.DateTime).Value = termin;
					}
					else
					{
						cmd.Parameters.Add("@Termin", SqlDbType.DateTime).Value = DateTime.Now;
					}
					cmd.Parameters.Add("@Mail", SqlDbType.NVarChar).Value = mail;
					cmd.Parameters.Add("@EKnjigo", SqlDbType.NVarChar).Value = emailzaknjigovodju;
				}

				cmd.ExecuteNonQuery();
				Globals.setZaProdavnicu.EMailZaPromet = mail;
				if (termin != "--")
				{
					Globals.setZaProdavnicu.TerminZaPromet = DateTime.Parse(termin).ToString("HH:mm");
				}
				else
				{
					Globals.setZaProdavnicu.TerminZaPromet = null;
				}
				Globals._lastExecutionDate = DateTime.MinValue;
			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public Response GenerisiSerijuKarticaPoeni(int koliko)
		{
			Response resp = new Response();
			resp.Status = "OK";
			resp.Message = "Serija uspesno generisana";

			try
			{
				connection.Open();
				SqlDataReader reader;

				int NoviID = 1;
				SqlCommand cmd = new SqlCommand("SELECT MAX(ID) AS Poslednji FROM KarticePopust", connection);
				reader = cmd.ExecuteReader();
				while (reader.Read())
				{
					int test;
					if (int.TryParse(reader["Poslednji"].ToString(), out test))
						NoviID = Convert.ToInt32(reader["Poslednji"].ToString()) + 1;
				}

				for(int n = 0; n < koliko;n++)
				{
					string bc = Globals.setZaProdavnicu.Prodavnica.ToString() + " " + Globals.setZaProdavnicu.NazivProdavnice + " " + (NoviID + n).ToString();
					cmd = new SqlCommand("INSERT INTO KarticePopust VALUES(@ID,@BarCod,@Iznos,@PoeniPrekoIznosa,@PoenNaSvakiIznos,'','true')", connection);
					cmd.Parameters.Add("@Iznos", SqlDbType.Decimal).Value = 0;
					cmd.Parameters.Add("@PoeniPrekoIznosa", SqlDbType.Decimal).Value = 0;
					cmd.Parameters.Add("@PoenNaSvakiIznos", SqlDbType.Decimal).Value = 0;
					cmd.Parameters.Add("@ID", SqlDbType.Int).Value = NoviID + n;
					cmd.Parameters.Add("@BarCod", SqlDbType.NVarChar).Value = bc;
					cmd.ExecuteNonQuery();
				}
			}
			catch (Exception ex)
			{
				resp.Status = "Error";
				resp.Message = ex.Message;
				Console.WriteLine($"Error dicount card: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public List<KarticaPopust> DajKarticePopust()
		{
			List<KarticaPopust> resp = new List<KarticaPopust>();

			try
			{
				connection.Open();
				SqlDataReader reader;

				SqlCommand cmd = new SqlCommand("SELECT * FROM KarticePopust", connection);
				reader = cmd.ExecuteReader();
				while (reader.Read())
				{
					KarticaPopust kp = new KarticaPopust();
					kp.Id = Convert.ToInt32(reader["ID"]);
					kp.BarCode = reader["BarCode"].ToString();
					kp.Iznos = Convert.ToDecimal(reader["Iznos"]);
					kp.PoeniPrekoIznosa = Convert.ToDecimal(reader["PoeniPrekoIznosa"]);
					kp.PoenNaSvakiIznos = Convert.ToDecimal(reader["PoenNaSvakiIznos"]);
					kp.Aktivna = Convert.ToBoolean(reader["Aktivna"]);

					resp.Add(kp);
				}


			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error dicount card: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public Response SetujStatusKarticuPopust(int kartica,bool status)
		{
			Response resp = new Response();
			resp.Status = "OK";
			resp.Message = "Status kartice uspesno postavljen";

			try
			{
				connection.Open();

				SqlCommand cmd = new SqlCommand("UPDATE KarticePopust SET Aktivna = '" + status + "' WHERE ID = " + kartica, connection);
				cmd.ExecuteNonQuery();

			}
			catch (Exception ex)
			{
				resp.Status = "Error";
				resp.Message = ex.Message;
				Console.WriteLine($"Error dicount card: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public async Task<string> PokreniMigraciju()
		{
			string resp;
			APIFun apiFun = new APIFun();
			ScriptResponse script = await apiFun.GetScript(Globals.KonekcijaAPI + "/tablescript/tekuci");

			if (string.IsNullOrWhiteSpace(script.Script) || script.Name!.Contains("Error"))
			{
				resp = "Nema skripta.";
				return resp;
			}

			await connection.OpenAsync();
			IzvrsiSkriptSaGO(script.Script, connection);
			await connection.CloseAsync();

			resp = "Skript izvršen.";
			return resp;
		}

		public void IzvrsiSkriptSaGO(string script, SqlConnection connection)
		{
			var commands = Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);

			try
			{
				foreach (var cmdText in commands)
				{
					if (string.IsNullOrWhiteSpace(cmdText))
						continue;

					using (SqlCommand cmd = new SqlCommand(cmdText, connection))
					{
						cmd.CommandTimeout = 0;
						cmd.ExecuteNonQuery();
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error executing script: {ex.Message}");
				LoggerFile.Log(ex.Message);
			}
		}

		public async Task<string> IzvrsiAiUpitAsync(string sqlUpit)
		{
			string ociscenUpit = sqlUpit.Trim();

			if (ProveriNedozvoljeneKomande(ociscenUpit))
			{
				throw new InvalidOperationException("Upit sadrži nedozvoljene komande za izmenu podataka (DML/DDL).");
			}

			System.Data.DataTable dataTable = new System.Data.DataTable();

			using (SqlCommand komanda = new SqlCommand(ociscenUpit, connection))
			{
				try
				{
					await connection.OpenAsync();
					using (SqlDataReader reader = await komanda.ExecuteReaderAsync())
					{
						dataTable.Load(reader);
					}
				}
				catch (SqlException sqlEx)
				{
					throw new Exception($"Greška u SQL sintaksi: {sqlEx.Message}");
				}
			}

			string json = JsonConvert.SerializeObject(dataTable, Newtonsoft.Json.Formatting.Indented);

			return json;
		}

		public List<Kasir> DajKasire()
		{
			List<Kasir> resp = new List<Kasir>();
			SqlCommand cmd;
			SqlDataReader reader;

			try
			{
				connection.Open();

				cmd = new SqlCommand("SELECT * FROM SifarnikKasira ORDER BY Ime", connection);
				reader = cmd.ExecuteReader();

				while (reader.Read())
				{
					Kasir p = new Kasir();
					p.Prodavnica = Convert.ToInt32(reader["Prodavnica"]);
					p.Sifra = Convert.ToInt32(reader["Sifra"]);
					p.Ime = Convert.ToString(reader["Ime"]);
					p.Lozinka = Convert.ToString(reader["Lozinka"]);
					resp.Add(p);
				}
			}
			catch (Exception e)
			{
				Console.WriteLine(e.Message);
			}

			return resp;
		}

		public Response SnimiKasira(int prodavnica,string ime, string lozinka)
		{
			Response resp = new Response();
			SqlCommand cmd;
			SqlDataReader reader;

			resp.Status = "OK";
			resp.Message = "Kasir uspesno snimljen";

			try
			{
				connection.Open();

				cmd = new SqlCommand("SELECT * FROM SifarnikKasira WHERE Ime = @Ime AND Prodavnica = @Prodavnica", connection);
				cmd.Parameters.Add("@Ime", SqlDbType.NVarChar).Value = ime;
				cmd.Parameters.Add("@Lozinka", SqlDbType.NVarChar).Value = lozinka;
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				reader = cmd.ExecuteReader();

				if(reader.HasRows == false)
				{
					cmd = new SqlCommand("INSERT INTO SifarnikKasira (Prodavnica, Ime, Lozinka,Bekap) VALUES(@Prodavnica, @Ime, @Lozinka,0)", connection);
					cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
					cmd.Parameters.Add("@Ime", SqlDbType.NVarChar).Value = ime;
					cmd.Parameters.Add("@Lozinka", SqlDbType.NVarChar).Value = lozinka;
					cmd.ExecuteNonQueryAsync();

					

					cmd = new SqlCommand("SELECT * FROM SifarnikKasira WHERE Ime = @Ime AND Prodavnica = @Prodavnica", connection);
					cmd.Parameters.Add("@Ime", SqlDbType.NVarChar).Value = ime;
					cmd.Parameters.Add("@Lozinka", SqlDbType.NVarChar).Value = lozinka;
					cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
					reader = cmd.ExecuteReader();
					if(reader.HasRows)
					{
						reader.Read();
						resp.Message = reader["Sifra"].ToString()!;
					}
				}
				else
				{
					resp.Status = "Error";
					resp.Message = "Kasir sa ovim imenom vec postoji.";
				}
			}
			catch (Exception e)
			{
				Console.WriteLine(e.Message);
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public Response SetujBekapKasir(int prdavnica, string ime, string lozinka)
		{
			Response resp = new Response();
			resp.Status = "OK";
			resp.Message = "Kasir bekapovan";

			try
			{
				connection.Open();

				SqlCommand cmd = new SqlCommand("UPDATE SifarnikKasira SET Bekap = 'true' WHERE Prodavnica = " + prdavnica + " AND Ime = @Ime AND Lozinka = @Lozinka" , connection);
				cmd.Parameters.Add("@Ime", SqlDbType.NVarChar).Value = ime;
				cmd.Parameters.Add("@Lozinka", SqlDbType.NVarChar).Value = lozinka;
				cmd.ExecuteNonQuery();
			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public List<Kasir> DajNoveKasireZaKasu(int prodavnica, int kasa)
		{
			List<Kasir> resp = new List<Kasir>();

			try
			{
				SqlDataReader reader;
				connection.Open();

				SqlCommand cmd = new SqlCommand("SELECT Prodavnica, Sifra, Ime, Lozinka FROM dbo.SifarnikKasira WHERE " +
					"(Sifra NOT IN (SELECT SifraKasira FROM dbo.PreuzetiNoviKasiri AS PreuzetiNoviKasiri WHERE Kasa = " + kasa + "))", connection);
				reader = cmd.ExecuteReader();

				while (reader.Read())
				{
					Kasir prod = new Kasir();
					prod.Prodavnica = Convert.ToInt32(reader["Prodavnica"]);
					prod.Sifra = Convert.ToInt32(reader["Sifra"]);
					prod.Ime = reader["Ime"].ToString();
					prod.Lozinka = reader["Lozinka"].ToString();
					resp.Add(prod);
				}
			}
			catch (SqlException e)
			{
				Console.WriteLine(e.Message);
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public Response PotvrdaKasiraZaKasu(int prodavnica, int kasa, int kasir)
		{
			Response resp = new Response();

			resp.Status = "OK";
			resp.Message = "Kasir potvrdjen";

			try
			{
				connection.Open();

				SqlCommand cmd = new SqlCommand("INSERT INTO PreuzetiNoviKasiri VALUES(@Prodavnica,@Sifra,@Kasa)", connection);
				cmd.Parameters.Add("@Sifra", SqlDbType.Int).Value = kasir;
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa;
				cmd.ExecuteNonQuery();
			}
			catch (SqlException e)
			{
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		private bool ProveriNedozvoljeneKomande(string upit)
		{
			string gornjiUpit = upit.ToUpper();
			return gornjiUpit.Contains("DROP ") ||
				   gornjiUpit.Contains("DELETE ") ||
				   gornjiUpit.Contains("UPDATE ") ||
				   gornjiUpit.Contains("INSERT ") ||
				   gornjiUpit.Contains("ALTER ") ||
				   gornjiUpit.Contains("TRUNCATE ");
		}
	}
}
