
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
						+ "Brisanje = @Brisanje, IzvorRabata = @IzvorRabata WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj AND SifraArtikla = @SifraArtikla AND RBR = @RBR", connection);
					cmd.Parameters.Add("@IzvorRabata", SqlDbType.NVarChar, 20).Value = string.IsNullOrWhiteSpace(stavka.IzvorRabata) ? "Bez popusta" : stavka.IzvorRabata;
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

					cmd = new SqlCommand("INSERT INTO FiskalniRacunStavke (Prodavnica, Kasa, Broj, Rbr, SifraArtikla, NazivArtikla, JedinicaMere, "
						+ "PDVTarifa, Cena, Kolicina, Rabat, ProdajnaCena, Iznos, VremeUnosa, Brisanje, Bekap, IzvorRabata) "
						+ "VALUES(@Prodavnica,@Kasa,@Broj,@Rbr,@SifraArtikla,@NazivArtikla,@JedinicaMere,"
						+ "@PDVTarifa,@Cena,@Kolicina,@Rabat,@ProdajnaCena,@Iznos,@VremeUnosa,@Brisanje,@Bekap,@IzvorRabata)", connection);
					cmd.Parameters.Add("@IzvorRabata", SqlDbType.NVarChar, 20).Value = string.IsNullOrWhiteSpace(stavka.IzvorRabata) ? "Bez popusta" : stavka.IzvorRabata;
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

					// eksplicitne kolone - ranije je INSERT bio bez spiska kolona sa redosledom @Kolicina,@Rabat,@Cena,
					// pa su se Cena, Kolicina i Rabat upisivali u pogresne kolone
					cmd = new SqlCommand("INSERT INTO FiskalniRacunStavke (Prodavnica, Kasa, Broj, Rbr, SifraArtikla, NazivArtikla, JedinicaMere, "
						+ "PDVTarifa, Cena, Kolicina, Rabat, ProdajnaCena, Iznos, VremeUnosa, Brisanje, Bekap, IzvorRabata) "
						+ "VALUES(@Prodavnica,@Kasa,@Broj,@Rbr,@SifraArtikla,@NazivArtikla,@JedinicaMere,"
						+ "@PDVTarifa,@Cena,@Kolicina,@Rabat,@ProdajnaCena,@Iznos,@VremeUnosa,@Brisanje,0,@IzvorRabata)", connection);
					cmd.Parameters.Add("@IzvorRabata", SqlDbType.NVarChar, 20).Value = string.IsNullOrWhiteSpace(stavka.IzvorRabata) ? "Bez popusta" : stavka.IzvorRabata;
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
							Brisanje = @Brisanje,
							IzvorRabata = @IzvorRabata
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
							cmdUpdate.Parameters.Add("@IzvorRabata", SqlDbType.NVarChar, 20).Value = string.IsNullOrWhiteSpace(stavka.IzvorRabata) ? "Bez popusta" : stavka.IzvorRabata;

							await cmdUpdate.ExecuteNonQueryAsync();
						}
					}
					else
					{
						// INSERT
						using (SqlCommand cmdInsert = new SqlCommand(
							@"INSERT INTO FiskalniRacunStavke (Prodavnica, Kasa, Broj, Rbr, SifraArtikla, NazivArtikla, JedinicaMere,
									PDVTarifa, Cena, Kolicina, Rabat, ProdajnaCena, Iznos, VremeUnosa, Brisanje, Bekap, IzvorRabata)
								VALUES(@Prodavnica,@Kasa,@Broj,@Rbr,@SifraArtikla,@NazivArtikla,@JedinicaMere,
									@PDVTarifa,@Cena,@Kolicina,@Rabat,@ProdajnaCena,@Iznos, @VremeUnosa,@Brisanje,0,@IzvorRabata)", connection))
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
							cmdInsert.Parameters.Add("@IzvorRabata", SqlDbType.NVarChar, 20).Value = string.IsNullOrWhiteSpace(stavka.IzvorRabata) ? "Bez popusta" : stavka.IzvorRabata;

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

			try
			{
				await connection.OpenAsync();
				object? result = await cmd.ExecuteScalarAsync();
				return result is not null ? Convert.ToInt32(result) : 0;
			}
			finally
			{
				await connection.CloseAsync();
			}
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

			try
			{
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
			}
			finally
			{
				await connection.CloseAsync();
			}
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
			finally
			{
				connection.Close();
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
			finally
			{
				connection.Close();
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
			finally
			{
				connection.Close();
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
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public void DaLiKolonaPostoji(string schemaName, string tableName, string columnName, string columnDefinition) // npr "NVARCHAR(100) NULL"
		{

			try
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
			finally
			{
				connection.Close();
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

		// Log bekapa stavki fiskalnih računa (paralelno sa LoggerFile "DTS Stavka bekapovana")
		public void KreirajTabeluFRStavkeBekapLog()
		{
			try
			{
				connection.Open();

				string sql = @"IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = @TableName AND schema_id = SCHEMA_ID('dbo'))
				BEGIN
                CREATE TABLE [dbo].[FRStavkeBekapLog](
	                        [Id] [bigint] IDENTITY(1,1) NOT NULL PRIMARY KEY,
	                        [Vreme] [datetime] NOT NULL DEFAULT (GETDATE()),
	                        [Status] [nvarchar](20) NULL,
	                        [Poruka] [nvarchar](max) NULL,
	                        [Url] [nvarchar](500) NULL,
	                        [Prodavnica] [int] NULL,
	                        [Kasa] [int] NULL,
	                        [Broj] [int] NULL,
	                        [Rbr] [int] NULL,
	                        [SifraArtikla] [int] NULL,
	                        [NazivArtikla] [nvarchar](200) NULL,
	                        [Cena] [decimal](18, 4) NULL,
	                        [ProdajnaCena] [decimal](18, 4) NULL,
	                        [Kolicina] [decimal](18, 4) NULL,
	                        [Rabat] [decimal](18, 4) NULL,
	                        [Iznos] [decimal](18, 4) NULL,
	                        [Brisanje] [bit] NULL)
				END
				ELSE IF COL_LENGTH('dbo.FRStavkeBekapLog', 'Brisanje') IS NULL
					ALTER TABLE [dbo].[FRStavkeBekapLog] ADD [Brisanje] [bit] NULL; -- NULL = upisano pre uvodjenja kolone";

				using (SqlCommand cmd = new SqlCommand(sql, connection))
				{
					cmd.Parameters.AddWithValue("@TableName", "FRStavkeBekapLog");
					cmd.ExecuteNonQuery();
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine(ex.Message);
				LoggerFile.Log("Greska pri kreiranju tabele FRStavkeBekapLog: " + ex.Message);
			}
			finally
			{
				connection.Close();
			}
		}

		public void UpisiFRStavkuBekapLog(FiskalniRacunStavka item, string? status, string? poruka, string? url)
		{
			try
			{
				connection.Open();

				string sql = @"INSERT INTO [dbo].[FRStavkeBekapLog]
					(Status, Poruka, Url, Prodavnica, Kasa, Broj, Rbr, SifraArtikla, NazivArtikla, Cena, ProdajnaCena, Kolicina, Rabat, Iznos, Brisanje)
					VALUES
					(@Status, @Poruka, @Url, @Prodavnica, @Kasa, @Broj, @Rbr, @SifraArtikla, @NazivArtikla, @Cena, @ProdajnaCena, @Kolicina, @Rabat, @Iznos, @Brisanje)";

				using (SqlCommand cmd = new SqlCommand(sql, connection))
				{
					cmd.Parameters.AddWithValue("@Status", (object?)status ?? DBNull.Value);
					cmd.Parameters.AddWithValue("@Poruka", (object?)poruka ?? DBNull.Value);
					cmd.Parameters.AddWithValue("@Url", (object?)url ?? DBNull.Value);
					cmd.Parameters.AddWithValue("@Prodavnica", item.Prodavnica);
					cmd.Parameters.AddWithValue("@Kasa", item.Kasa);
					cmd.Parameters.AddWithValue("@Broj", item.Broj);
					cmd.Parameters.AddWithValue("@Rbr", item.RBR);
					cmd.Parameters.AddWithValue("@SifraArtikla", item.SifraArtikla);
					cmd.Parameters.AddWithValue("@NazivArtikla", (object?)item.NazivArtikla ?? DBNull.Value);
					cmd.Parameters.AddWithValue("@Cena", (decimal)item.Cena);
					cmd.Parameters.AddWithValue("@ProdajnaCena", (decimal)item.ProdajnaCena);
					cmd.Parameters.AddWithValue("@Kolicina", (decimal)item.Kolicina);
					cmd.Parameters.AddWithValue("@Rabat", (decimal)item.Rabat);
					cmd.Parameters.AddWithValue("@Iznos", (decimal)item.Iznos);
					cmd.Parameters.AddWithValue("@Brisanje", item.Brisanje);
					cmd.ExecuteNonQuery();
				}
			}
			catch (Exception ex)
			{
				// log u bazu nikad ne sme da prekine bekap
				LoggerFile.Log("Greska pri upisu u FRStavkeBekapLog: " + ex.Message);
			}
			finally
			{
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

		#region Artikli popust (fiksni popust)
		public List<ArtikalPopust> DajArtiklePopust(int prodavnica)
		{
			List<ArtikalPopust> resp = new List<ArtikalPopust>();

			try
			{
				connection.Open();

				SqlCommand cmd = new SqlCommand(@"SELECT ap.Prodavnica, ap.SifraArtikla, ap.Cena, ap.Rabat, ap.ProdajnaCena,
						ap.Aktivacija, ap.Aktivan, ap.VremeSinhronizacije, sa.NazivSrpski, sa.NazivKineski
					FROM ArtikliPopust ap
					LEFT JOIN SifarnikArtikli sa ON sa.Sifra = ap.SifraArtikla
					WHERE ap.Prodavnica = @Prodavnica
					ORDER BY ap.Aktivacija DESC, ap.SifraArtikla", connection);
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;

				using (SqlDataReader reader = cmd.ExecuteReader())
				{
					while (reader.Read())
					{
						ArtikalPopust ap = new ArtikalPopust
						{
							Prodavnica = Convert.ToInt32(reader["Prodavnica"]),
							SifraArtikla = Convert.ToInt32(reader["SifraArtikla"]),
							NazivSrpski = reader["NazivSrpski"] == DBNull.Value ? "" : reader["NazivSrpski"].ToString(),
							NazivKineski = reader["NazivKineski"] == DBNull.Value ? "" : reader["NazivKineski"].ToString(),
							Cena = reader["Cena"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["Cena"]),
							Rabat = reader["Rabat"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["Rabat"]),
							ProdajnaCena = reader["ProdajnaCena"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["ProdajnaCena"]),
							Aktivacija = reader["Aktivacija"] == DBNull.Value ? null : Convert.ToDateTime(reader["Aktivacija"]),
							Aktivan = Convert.ToBoolean(reader["Aktivan"]),
							VremeSinhronizacije = reader["VremeSinhronizacije"] == DBNull.Value ? null : Convert.ToDateTime(reader["VremeSinhronizacije"])
						};
						resp.Add(ap);
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error ArtikliPopust: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		// Upis ili izmena popusta za artikal. Zapis se nikad ne brise.
		// Kod stvarne izmene brisu se potvrde iz PreuzetiArtikliPopust, pa sve kase ponovo preuzimaju popust.
		// (VremeSinhronizacije se vise ne koristi za sinhronizaciju - jedna kolona ne moze da prati vise kasa.)
		public Response SnimiArtikalPopust(ArtikalPopust model)
		{
			Response resp = new Response();
			resp.Status = "OK";
			resp.Message = "Popust je snimljen.";

			if (model.SifraArtikla <= 0)
			{
				resp.Status = "Error";
				resp.Message = "Nije izabran artikal.";
				return resp;
			}
			if (model.Rabat <= 0 || model.Rabat >= 100)
			{
				resp.Status = "Error";
				resp.Message = "Rabat mora biti veći od 0 i manji od 100%.";
				return resp;
			}
			if (model.Aktivacija == null)
			{
				resp.Status = "Error";
				resp.Message = "Datum aktivacije je obavezan.";
				return resp;
			}

			try
			{
				connection.Open();

				// Izmena popusta i upis u istoriju u jednoj transakciji.
				// Istorija se upisuje samo ako se nesto stvarno promenilo.
				SqlCommand cmd = new SqlCommand(@"SET XACT_ABORT ON;
					BEGIN TRAN;

					DECLARE @Postoji bit = 0, @sCena decimal(10,2), @sRabat decimal(10,2), @sProdajnaCena decimal(10,2),
						@sAktivacija datetime, @sAktivan bit;

					SELECT @Postoji = 1, @sCena = Cena, @sRabat = Rabat, @sProdajnaCena = ProdajnaCena,
						@sAktivacija = Aktivacija, @sAktivan = Aktivan
					FROM ArtikliPopust WITH (UPDLOCK, HOLDLOCK)
					WHERE Prodavnica = @Prodavnica AND SifraArtikla = @SifraArtikla;

					DECLARE @VrednostiPromenjene bit = CASE WHEN @Postoji = 0
						OR ISNULL(@sCena, -1) <> @Cena OR ISNULL(@sRabat, -1) <> @Rabat
						OR ISNULL(@sProdajnaCena, -1) <> @ProdajnaCena
						OR ISNULL(@sAktivacija, '19000101') <> @Aktivacija THEN 1 ELSE 0 END;
					DECLARE @StatusPromenjen bit = CASE WHEN @Postoji = 1 AND @sAktivan <> @Aktivan THEN 1 ELSE 0 END;

					IF @Postoji = 1
						UPDATE ArtikliPopust
						SET Cena = @Cena, Rabat = @Rabat, ProdajnaCena = @ProdajnaCena, Aktivacija = @Aktivacija,
							Aktivan = @Aktivan, VremeSinhronizacije = NULL
						WHERE Prodavnica = @Prodavnica AND SifraArtikla = @SifraArtikla;
					ELSE
						INSERT INTO ArtikliPopust (Prodavnica, SifraArtikla, Cena, Rabat, ProdajnaCena, Aktivacija, Aktivan, VremeSinhronizacije)
						VALUES (@Prodavnica, @SifraArtikla, @Cena, @Rabat, @ProdajnaCena, @Aktivacija, @Aktivan, NULL);

					IF @VrednostiPromenjene = 1 OR @StatusPromenjen = 1
					BEGIN
						INSERT INTO ArtikliPopustIstorija (Prodavnica, SifraArtikla, VremeIzmene, VrstaIzmene, Korisnik,
							Cena, Rabat, ProdajnaCena, Aktivacija, Aktivan,
							StaraCena, StariRabat, StaraProdajnaCena, StaraAktivacija, StariAktivan)
						VALUES (@Prodavnica, @SifraArtikla, GETDATE(),
							CASE WHEN @Postoji = 0 THEN 'KREIRANJE'
								 WHEN @VrednostiPromenjene = 1 THEN 'IZMENA'
								 WHEN @Aktivan = 1 THEN 'UKLJUCEN' ELSE 'ISKLJUCEN' END,
							@Korisnik,
							@Cena, @Rabat, @ProdajnaCena, @Aktivacija, @Aktivan,
							@sCena, @sRabat, @sProdajnaCena, @sAktivacija, @sAktivan);

						-- sve kase moraju ponovo da preuzmu ovaj popust
						DELETE FROM PreuzetiArtikliPopust WHERE Prodavnica = @Prodavnica AND SifraArtikla = @SifraArtikla;
					END

					COMMIT;", connection);

				cmd.Parameters.Add("@Korisnik", SqlDbType.NVarChar, 50).Value = (object?)model.Korisnik ?? DBNull.Value;
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = model.Prodavnica;
				cmd.Parameters.Add("@SifraArtikla", SqlDbType.Int).Value = model.SifraArtikla;
				cmd.Parameters.Add(new SqlParameter("@Cena", SqlDbType.Decimal) { Precision = 10, Scale = 2, Value = model.Cena });
				cmd.Parameters.Add(new SqlParameter("@Rabat", SqlDbType.Decimal) { Precision = 10, Scale = 2, Value = model.Rabat });
				cmd.Parameters.Add(new SqlParameter("@ProdajnaCena", SqlDbType.Decimal) { Precision = 10, Scale = 2, Value = model.ProdajnaCena });
				cmd.Parameters.Add("@Aktivacija", SqlDbType.DateTime).Value = model.Aktivacija.Value;
				cmd.Parameters.Add("@Aktivan", SqlDbType.Bit).Value = model.Aktivan;

				cmd.ExecuteNonQuery();
			}
			catch (Exception ex)
			{
				resp.Status = "Error";
				resp.Message = ex.Message;
				Console.WriteLine($"Error ArtikliPopust: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public Response SetujStatusArtiklaPopust(int prodavnica, int sifraartikla, bool status, string? korisnik = null)
		{
			Response resp = new Response();
			resp.Status = "OK";
			resp.Message = status ? "Popust je uključen." : "Popust je isključen.";

			try
			{
				connection.Open();

				// Vraca: 0 = zapis ne postoji, 1 = status promenjen, 2 = status je vec bio takav
				SqlCommand cmd = new SqlCommand(@"SET XACT_ABORT ON;
					BEGIN TRAN;

					DECLARE @Postoji bit = 0, @sAktivan bit, @Cena decimal(10,2), @Rabat decimal(10,2),
						@ProdajnaCena decimal(10,2), @Aktivacija datetime, @Rezultat int = 0;

					SELECT @Postoji = 1, @sAktivan = Aktivan, @Cena = Cena, @Rabat = Rabat,
						@ProdajnaCena = ProdajnaCena, @Aktivacija = Aktivacija
					FROM ArtikliPopust WITH (UPDLOCK, HOLDLOCK)
					WHERE Prodavnica = @Prodavnica AND SifraArtikla = @SifraArtikla;

					IF @Postoji = 1 AND @sAktivan = @Aktivan SET @Rezultat = 2;

					IF @Postoji = 1 AND @sAktivan <> @Aktivan
					BEGIN
						UPDATE ArtikliPopust SET Aktivan = @Aktivan, VremeSinhronizacije = NULL
						WHERE Prodavnica = @Prodavnica AND SifraArtikla = @SifraArtikla;

						INSERT INTO ArtikliPopustIstorija (Prodavnica, SifraArtikla, VremeIzmene, VrstaIzmene, Korisnik,
							Cena, Rabat, ProdajnaCena, Aktivacija, Aktivan,
							StaraCena, StariRabat, StaraProdajnaCena, StaraAktivacija, StariAktivan)
						VALUES (@Prodavnica, @SifraArtikla, GETDATE(),
							CASE WHEN @Aktivan = 1 THEN 'UKLJUCEN' ELSE 'ISKLJUCEN' END, @Korisnik,
							@Cena, @Rabat, @ProdajnaCena, @Aktivacija, @Aktivan,
							@Cena, @Rabat, @ProdajnaCena, @Aktivacija, @sAktivan);

						-- sve kase moraju ponovo da preuzmu ovaj popust
						DELETE FROM PreuzetiArtikliPopust WHERE Prodavnica = @Prodavnica AND SifraArtikla = @SifraArtikla;

						SET @Rezultat = 1;
					END

					COMMIT;
					SELECT @Rezultat;", connection);
				cmd.Parameters.Add("@Aktivan", SqlDbType.Bit).Value = status;
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				cmd.Parameters.Add("@SifraArtikla", SqlDbType.Int).Value = sifraartikla;
				cmd.Parameters.Add("@Korisnik", SqlDbType.NVarChar, 50).Value = (object?)korisnik ?? DBNull.Value;

				int rezultat = Convert.ToInt32(cmd.ExecuteScalar());
				if (rezultat == 0)
				{
					resp.Status = "Error";
					resp.Message = "Popust za artikal ne postoji.";
				}
			}
			catch (Exception ex)
			{
				resp.Status = "Error";
				resp.Message = ex.Message;
				Console.WriteLine($"Error ArtikliPopust: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		// Istorija izmena popusta; sifraartikla = 0 -> poslednje izmene za sve artikle prodavnice
		public List<ArtikalPopustIstorija> DajIstorijuArtikliPopust(int prodavnica, int sifraartikla = 0, int koliko = 500)
		{
			List<ArtikalPopustIstorija> resp = new List<ArtikalPopustIstorija>();

			try
			{
				connection.Open();

				SqlCommand cmd = new SqlCommand(@"SELECT TOP (@Koliko) i.*, sa.NazivSrpski
					FROM ArtikliPopustIstorija i
					LEFT JOIN SifarnikArtikli sa ON sa.Sifra = i.SifraArtikla
					WHERE i.Prodavnica = @Prodavnica AND (@SifraArtikla = 0 OR i.SifraArtikla = @SifraArtikla)
					ORDER BY i.VremeIzmene DESC, i.ID DESC", connection);
				cmd.Parameters.Add("@Koliko", SqlDbType.Int).Value = koliko;
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				cmd.Parameters.Add("@SifraArtikla", SqlDbType.Int).Value = sifraartikla;

				decimal? Dec(object o) => o == DBNull.Value ? null : Convert.ToDecimal(o);
				DateTime? Dat(object o) => o == DBNull.Value ? null : Convert.ToDateTime(o);

				using (SqlDataReader reader = cmd.ExecuteReader())
				{
					while (reader.Read())
					{
						resp.Add(new ArtikalPopustIstorija
						{
							Id = Convert.ToInt32(reader["ID"]),
							Prodavnica = Convert.ToInt32(reader["Prodavnica"]),
							SifraArtikla = Convert.ToInt32(reader["SifraArtikla"]),
							NazivSrpski = reader["NazivSrpski"] == DBNull.Value ? "" : reader["NazivSrpski"].ToString(),
							VremeIzmene = Convert.ToDateTime(reader["VremeIzmene"]),
							VrstaIzmene = reader["VrstaIzmene"].ToString(),
							Korisnik = reader["Korisnik"] == DBNull.Value ? "" : reader["Korisnik"].ToString(),
							Cena = Dec(reader["Cena"]),
							Rabat = Dec(reader["Rabat"]),
							ProdajnaCena = Dec(reader["ProdajnaCena"]),
							Aktivacija = Dat(reader["Aktivacija"]),
							Aktivan = Convert.ToBoolean(reader["Aktivan"]),
							StaraCena = Dec(reader["StaraCena"]),
							StariRabat = Dec(reader["StariRabat"]),
							StaraProdajnaCena = Dec(reader["StaraProdajnaCena"]),
							StaraAktivacija = Dat(reader["StaraAktivacija"]),
							StariAktivan = reader["StariAktivan"] == DBNull.Value ? null : Convert.ToBoolean(reader["StariAktivan"])
						});
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error ArtikliPopustIstorija: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		// ---------- Lojalnost: obracunski periodi i nivoi (tabele LoyaltyPeriodi, LoyaltyNivoi) ----------
		// Pravila izmene perioda: zavrsen period je zakljucan; tekucem periodu moze da se promeni samo
		// DatumDo (ne pre danasnjeg dana); buduci period moze da se menja i brise; periodi se ne preklapaju.

		// Ako za tekucu godinu ne postoji nijedan period, pravi dva (01.01-30.06 i 01.07-31.12)
		// sa nivoima iz poslednjeg perioda (ili predlozenim 10.000/5%, 15.000/10%, 30.000/15%).
		public void ObezbediLoyaltyPeriode(int prodavnica)
		{
			try
			{
				connection.Open();
				SqlCommand cmd = new SqlCommand(@"SET XACT_ABORT ON;
					BEGIN TRAN;
					DECLARE @Pocetak date = DATEFROMPARTS(@Godina, 1, 1), @Kraj date = DATEFROMPARTS(@Godina, 12, 31);
					IF NOT EXISTS (SELECT 1 FROM LoyaltyPeriodi WITH (UPDLOCK, HOLDLOCK)
					               WHERE Prodavnica = @Prodavnica AND DatumOd <= @Kraj AND DatumDo >= @Pocetak)
					BEGIN
						DECLARE @Sada datetime = GETDATE();
						DECLARE @Nivoi TABLE (Redosled tinyint, Naziv nvarchar(20), PragTokena int, Popust decimal(5,2));
						DECLARE @PoslednjiPeriod int = (SELECT TOP 1 ID FROM LoyaltyPeriodi
						                                WHERE Prodavnica = @Prodavnica ORDER BY DatumDo DESC);
						INSERT INTO @Nivoi
						SELECT Redosled, Naziv, PragTokena, Popust FROM LoyaltyNivoi
						WHERE PeriodID = @PoslednjiPeriod AND Aktivan = 1
						  AND VaziOd = (SELECT MAX(VaziOd) FROM LoyaltyNivoi WHERE PeriodID = @PoslednjiPeriod);
						IF NOT EXISTS (SELECT 1 FROM @Nivoi)
							INSERT INTO @Nivoi VALUES (1, N'SILVER', 10000, 5), (2, N'GOLD', 15000, 10), (3, N'PLATINUM', 30000, 15);

						DECLARE @Periodi TABLE (ID int);
						INSERT INTO LoyaltyPeriodi (Prodavnica, DatumOd, DatumDo, Korisnik, VremeUnosa)
						OUTPUT inserted.ID INTO @Periodi
						VALUES (@Prodavnica, @Pocetak, DATEFROMPARTS(@Godina, 6, 30), N'SISTEM', @Sada),
						       (@Prodavnica, DATEFROMPARTS(@Godina, 7, 1), @Kraj, N'SISTEM', @Sada);

						INSERT INTO LoyaltyNivoi (Prodavnica, PeriodID, Redosled, Naziv, PragTokena, Popust, VaziOd, Aktivan, Korisnik, VremeUnosa, Bekap)
						SELECT @Prodavnica, p.ID, n.Redosled, n.Naziv, n.PragTokena, n.Popust, @Sada, 1, N'SISTEM', @Sada, 0
						FROM @Periodi p CROSS JOIN @Nivoi n;
					END
					COMMIT;", connection);
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				cmd.Parameters.Add("@Godina", SqlDbType.Int).Value = DateTime.Today.Year;
				cmd.ExecuteNonQuery();
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error LoyaltyPeriodi: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
		}

		// Svi periodi prodavnice (po datumu) sa vazecim nivoima (poslednja verzija za svaki period)
		public List<LoyaltyPeriod> DajLoyaltyPeriode(int prodavnica)
		{
			ObezbediLoyaltyPeriode(prodavnica);

			List<LoyaltyPeriod> resp = new List<LoyaltyPeriod>();
			try
			{
				connection.Open();
				SqlCommand cmd = new SqlCommand(@"SELECT * FROM LoyaltyPeriodi WHERE Prodavnica = @Prodavnica ORDER BY DatumOd;
					SELECT n.* FROM LoyaltyNivoi n
					INNER JOIN LoyaltyPeriodi p ON p.ID = n.PeriodID
					WHERE p.Prodavnica = @Prodavnica AND n.Aktivan = 1
					  AND n.VaziOd = (SELECT MAX(VaziOd) FROM LoyaltyNivoi WHERE PeriodID = n.PeriodID)
					ORDER BY n.PeriodID, n.Redosled;", connection);
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				using (SqlDataReader reader = cmd.ExecuteReader())
				{
					while (reader.Read()) resp.Add(CitajLoyaltyPeriod(reader));
					reader.NextResult();
					while (reader.Read())
					{
						LoyaltyNivo n = CitajLoyaltyNivo(reader);
						resp.FirstOrDefault(p => p.Id == n.PeriodId)?.Nivoi.Add(n);
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error LoyaltyPeriodi: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		// Vazeci nivoi na dan (podrazumevano danas): nivoi perioda u koji pada taj dan.
		// Prazna lista = taj dan nije ni u jednom periodu.
		public List<LoyaltyNivo> DajLoyaltyNivoe(int prodavnica, DateTime? naDan = null)
		{
			ObezbediLoyaltyPeriode(prodavnica);

			List<LoyaltyNivo> resp = new List<LoyaltyNivo>();
			try
			{
				connection.Open();
				SqlCommand cmd = new SqlCommand(@"DECLARE @PeriodID int = (SELECT TOP 1 ID FROM LoyaltyPeriodi
						WHERE Prodavnica = @Prodavnica AND @Dan BETWEEN DatumOd AND DatumDo);
					SELECT * FROM LoyaltyNivoi
					WHERE PeriodID = @PeriodID AND Aktivan = 1
					  AND VaziOd = (SELECT MAX(VaziOd) FROM LoyaltyNivoi WHERE PeriodID = @PeriodID)
					ORDER BY Redosled", connection);
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				cmd.Parameters.Add("@Dan", SqlDbType.Date).Value = (naDan ?? DateTime.Today).Date;
				using (SqlDataReader reader = cmd.ExecuteReader())
				{
					while (reader.Read()) resp.Add(CitajLoyaltyNivo(reader));
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error LoyaltyNivoi: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		// Sve verzije nivoa za period, najnovija prva
		public List<LoyaltyNivo> DajIstorijuLoyaltyNivoa(int prodavnica, int periodId)
		{
			List<LoyaltyNivo> resp = new List<LoyaltyNivo>();
			try
			{
				connection.Open();
				SqlCommand cmd = new SqlCommand(@"SELECT * FROM LoyaltyNivoi
					WHERE Prodavnica = @Prodavnica AND PeriodID = @PeriodID
					ORDER BY VaziOd DESC, Redosled", connection);
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				cmd.Parameters.Add("@PeriodID", SqlDbType.Int).Value = periodId;
				using (SqlDataReader reader = cmd.ExecuteReader())
				{
					while (reader.Read()) resp.Add(CitajLoyaltyNivo(reader));
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error LoyaltyNivoi: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		private static LoyaltyPeriod CitajLoyaltyPeriod(SqlDataReader reader)
		{
			return new LoyaltyPeriod
			{
				Id = Convert.ToInt32(reader["ID"]),
				Prodavnica = Convert.ToInt32(reader["Prodavnica"]),
				DatumOd = Convert.ToDateTime(reader["DatumOd"]),
				DatumDo = Convert.ToDateTime(reader["DatumDo"]),
				Korisnik = reader["Korisnik"] == DBNull.Value ? "" : reader["Korisnik"].ToString(),
				VremeUnosa = Convert.ToDateTime(reader["VremeUnosa"]),
				VremeIzmene = reader["VremeIzmene"] == DBNull.Value ? null : Convert.ToDateTime(reader["VremeIzmene"])
			};
		}

		private static LoyaltyNivo CitajLoyaltyNivo(SqlDataReader reader)
		{
			return new LoyaltyNivo
			{
				Id = Convert.ToInt32(reader["ID"]),
				Prodavnica = Convert.ToInt32(reader["Prodavnica"]),
				PeriodId = reader["PeriodID"] == DBNull.Value ? 0 : Convert.ToInt32(reader["PeriodID"]),
				Redosled = Convert.ToInt32(reader["Redosled"]),
				Naziv = reader["Naziv"].ToString(),
				PragTokena = Convert.ToInt32(reader["PragTokena"]),
				Popust = Convert.ToDecimal(reader["Popust"]),
				VaziOd = Convert.ToDateTime(reader["VaziOd"]),
				Aktivan = Convert.ToBoolean(reader["Aktivan"]),
				Korisnik = reader["Korisnik"] == DBNull.Value ? "" : reader["Korisnik"].ToString(),
				VremeUnosa = Convert.ToDateTime(reader["VremeUnosa"])
			};
		}

		// Provera nivoa: nazivi, prag > 0, popust izmedju 0 i 100, svaki sledeci nivo veci prag i bar isti popust.
		// Vraca poruku o gresci ili null.
		private static string? ProveriLoyaltyNivoe(List<LoyaltyNivo> lista)
		{
			if (lista.Count == 0) return "Nisu poslati nivoi.";
			if (lista.Select(x => x.Redosled).Distinct().Count() != lista.Count) return "Neispravni podaci o nivoima.";
			for (int i = 0; i < lista.Count; i++)
			{
				var n = lista[i];
				if (string.IsNullOrWhiteSpace(n.Naziv)) return "Nivo mora imati naziv.";
				if (n.PragTokena <= 0) return $"Prag tokena za {n.Naziv} mora biti veći od 0.";
				if (n.Popust <= 0 || n.Popust >= 100) return $"Popust za {n.Naziv} mora biti veći od 0 i manji od 100%.";
				if (i > 0 && (n.PragTokena <= lista[i - 1].PragTokena || n.Popust < lista[i - 1].Popust))
					return "Svaki sledeći nivo mora imati veći prag i bar isti popust kao prethodni.";
			}
			return null;
		}

		// Snimanje perioda (novi ili izmena) zajedno sa nivoima.
		// Nivoi se upisuju kao nova verzija samo ako su drugaciji od vazecih za taj period.
		public Response SnimiLoyaltyPeriod(LoyaltyPeriod model)
		{
			Response resp = new Response { Status = "Error", Message = "" };
			if (model == null)
			{
				resp.Message = "Nisu poslati podaci o periodu.";
				return resp;
			}

			DateTime danas = DateTime.Today;
			DateTime od = model.DatumOd.Date, @do = model.DatumDo.Date;
			var nivoi = (model.Nivoi ?? new List<LoyaltyNivo>()).OrderBy(x => x.Redosled).ToList();

			if (od > @do)
			{
				resp.Message = "Datum početka perioda mora biti pre datuma kraja.";
				return resp;
			}
			string? greska = ProveriLoyaltyNivoe(nivoi);
			if (greska != null)
			{
				resp.Message = greska;
				return resp;
			}

			SqlTransaction? tran = null;
			try
			{
				connection.Open();
				tran = connection.BeginTransaction(IsolationLevel.Serializable);

				int periodId = model.Id;
				bool periodPromenjen = false;

				if (periodId > 0)
				{
					SqlCommand cmdStari = new SqlCommand("SELECT DatumOd, DatumDo FROM LoyaltyPeriodi WITH (UPDLOCK) WHERE ID = @ID AND Prodavnica = @Prodavnica", connection, tran);
					cmdStari.Parameters.Add("@ID", SqlDbType.Int).Value = periodId;
					cmdStari.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = model.Prodavnica;
					DateTime? staroOd = null, staroDo = null;
					using (SqlDataReader r = cmdStari.ExecuteReader())
					{
						if (r.Read())
						{
							staroOd = Convert.ToDateTime(r["DatumOd"]).Date;
							staroDo = Convert.ToDateTime(r["DatumDo"]).Date;
						}
					}
					if (staroOd == null)
					{
						tran.Rollback();
						resp.Message = "Period ne postoji.";
						return resp;
					}
					if (staroDo < danas)
					{
						tran.Rollback();
						resp.Message = "Period je završen i ne može da se menja.";
						return resp;
					}
					if (staroOd <= danas)
					{
						// tekuci period: samo kraj perioda, ne pre danas
						if (od != staroOd)
						{
							tran.Rollback();
							resp.Message = "Tekućem periodu ne može da se menja datum početka.";
							return resp;
						}
						if (@do < danas)
						{
							tran.Rollback();
							resp.Message = "Kraj tekućeg perioda ne može biti pre današnjeg dana.";
							return resp;
						}
					}
					else if (od < danas)
					{
						tran.Rollback();
						resp.Message = "Početak budućeg perioda ne može biti u prošlosti.";
						return resp;
					}
					periodPromenjen = od != staroOd || @do != staroDo;
				}
				else if (od < danas)
				{
					tran.Rollback();
					resp.Message = "Novi period ne može da počne u prošlosti.";
					return resp;
				}

				// preklapanje sa drugim periodima
				SqlCommand cmdPreklop = new SqlCommand(@"SELECT TOP 1 DatumOd, DatumDo FROM LoyaltyPeriodi
					WHERE Prodavnica = @Prodavnica AND ID <> @ID AND DatumOd <= @Do AND DatumDo >= @Od
					ORDER BY DatumOd", connection, tran);
				cmdPreklop.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = model.Prodavnica;
				cmdPreklop.Parameters.Add("@ID", SqlDbType.Int).Value = periodId;
				cmdPreklop.Parameters.Add("@Od", SqlDbType.Date).Value = od;
				cmdPreklop.Parameters.Add("@Do", SqlDbType.Date).Value = @do;
				using (SqlDataReader r = cmdPreklop.ExecuteReader())
				{
					if (r.Read())
					{
						string drugi = Convert.ToDateTime(r["DatumOd"]).ToString("dd.MM.yyyy") + " - " + Convert.ToDateTime(r["DatumDo"]).ToString("dd.MM.yyyy");
						r.Close();
						tran.Rollback();
						resp.Message = "Period se preklapa sa periodom " + drugi + ".";
						return resp;
					}
				}

				DateTime sada = Convert.ToDateTime(new SqlCommand("SELECT GETDATE()", connection, tran).ExecuteScalar());

				if (periodId == 0)
				{
					SqlCommand cmdNovi = new SqlCommand(@"INSERT INTO LoyaltyPeriodi (Prodavnica, DatumOd, DatumDo, Korisnik, VremeUnosa)
						OUTPUT inserted.ID VALUES (@Prodavnica, @Od, @Do, @Korisnik, @Sada)", connection, tran);
					cmdNovi.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = model.Prodavnica;
					cmdNovi.Parameters.Add("@Od", SqlDbType.Date).Value = od;
					cmdNovi.Parameters.Add("@Do", SqlDbType.Date).Value = @do;
					cmdNovi.Parameters.Add("@Korisnik", SqlDbType.NVarChar, 50).Value = (object?)model.Korisnik ?? DBNull.Value;
					cmdNovi.Parameters.Add("@Sada", SqlDbType.DateTime).Value = sada;
					periodId = Convert.ToInt32(cmdNovi.ExecuteScalar());
				}
				else if (periodPromenjen)
				{
					SqlCommand cmdIzmena = new SqlCommand(@"UPDATE LoyaltyPeriodi SET DatumOd = @Od, DatumDo = @Do, VremeIzmene = @Sada, Korisnik = @Korisnik, Bekap = 0
						WHERE ID = @ID", connection, tran);
					cmdIzmena.Parameters.Add("@ID", SqlDbType.Int).Value = periodId;
					cmdIzmena.Parameters.Add("@Od", SqlDbType.Date).Value = od;
					cmdIzmena.Parameters.Add("@Do", SqlDbType.Date).Value = @do;
					cmdIzmena.Parameters.Add("@Korisnik", SqlDbType.NVarChar, 50).Value = (object?)model.Korisnik ?? DBNull.Value;
					cmdIzmena.Parameters.Add("@Sada", SqlDbType.DateTime).Value = sada;
					cmdIzmena.ExecuteNonQuery();
				}

				// vazeci nivoi perioda - nova verzija samo ako je nesto promenjeno
				var vazeci = new List<LoyaltyNivo>();
				SqlCommand cmdNivoi = new SqlCommand(@"SELECT * FROM LoyaltyNivoi
					WHERE PeriodID = @PeriodID AND Aktivan = 1
					  AND VaziOd = (SELECT MAX(VaziOd) FROM LoyaltyNivoi WHERE PeriodID = @PeriodID)
					ORDER BY Redosled", connection, tran);
				cmdNivoi.Parameters.Add("@PeriodID", SqlDbType.Int).Value = periodId;
				using (SqlDataReader r = cmdNivoi.ExecuteReader())
				{
					while (r.Read()) vazeci.Add(CitajLoyaltyNivo(r));
				}
				bool nivoiIsti = vazeci.Count == nivoi.Count && vazeci.Zip(nivoi, (a, b) =>
					a.Redosled == b.Redosled && a.Naziv == b.Naziv!.Trim() && a.PragTokena == b.PragTokena && a.Popust == b.Popust).All(x => x);

				if (!nivoiIsti)
				{
					foreach (var n in nivoi)
					{
						SqlCommand cmd = new SqlCommand(@"INSERT INTO LoyaltyNivoi
							(Prodavnica, PeriodID, Redosled, Naziv, PragTokena, Popust, VaziOd, Aktivan, Korisnik, VremeUnosa, Bekap)
							VALUES (@Prodavnica, @PeriodID, @Redosled, @Naziv, @PragTokena, @Popust, @Sada, 1, @Korisnik, @Sada, 0)", connection, tran);
						cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = model.Prodavnica;
						cmd.Parameters.Add("@PeriodID", SqlDbType.Int).Value = periodId;
						cmd.Parameters.Add("@Redosled", SqlDbType.TinyInt).Value = n.Redosled;
						cmd.Parameters.Add("@Naziv", SqlDbType.NVarChar, 20).Value = n.Naziv!.Trim();
						cmd.Parameters.Add("@PragTokena", SqlDbType.Int).Value = n.PragTokena;
						cmd.Parameters.Add(new SqlParameter("@Popust", SqlDbType.Decimal) { Precision = 5, Scale = 2, Value = n.Popust });
						cmd.Parameters.Add("@Sada", SqlDbType.DateTime).Value = sada;
						cmd.Parameters.Add("@Korisnik", SqlDbType.NVarChar, 50).Value = (object?)model.Korisnik ?? DBNull.Value;
						cmd.ExecuteNonQuery();
					}
				}

				tran.Commit();
				resp.Status = "OK";
				resp.Message = (model.Id == 0 || periodPromenjen || !nivoiIsti) ? "Period i nivoi su snimljeni." : "Nema izmena.";
			}
			catch (Exception ex)
			{
				try { tran?.Rollback(); } catch { }
				resp.Status = "Error";
				resp.Message = ex.Message;
				Console.WriteLine($"Error LoyaltyPeriodi: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		// Brisanje perioda - samo buduci period (jos nije poceo), zajedno sa njegovim nivoima
		public Response ObrisiLoyaltyPeriod(int prodavnica, int periodId)
		{
			Response resp = new Response { Status = "Error", Message = "" };
			try
			{
				connection.Open();
				SqlCommand cmd = new SqlCommand(@"SET XACT_ABORT ON;
					BEGIN TRAN;
					DECLARE @Rezultat int = 0;   -- 0 = ne postoji, 1 = obrisan, 2 = tekuci, 3 = zavrsen
					DECLARE @Od date, @Do date;
					SELECT @Od = DatumOd, @Do = DatumDo FROM LoyaltyPeriodi WITH (UPDLOCK) WHERE ID = @ID AND Prodavnica = @Prodavnica;
					IF @Od IS NOT NULL AND @Od <= CAST(GETDATE() AS date) SET @Rezultat = CASE WHEN @Do < CAST(GETDATE() AS date) THEN 3 ELSE 2 END;
					IF @Od IS NOT NULL AND @Od > CAST(GETDATE() AS date)
					BEGIN
						DELETE FROM LoyaltyNivoi WHERE PeriodID = @ID;
						DELETE FROM LoyaltyPeriodi WHERE ID = @ID;
						SET @Rezultat = 1;
					END
					COMMIT;
					SELECT @Rezultat;", connection);
				cmd.Parameters.Add("@ID", SqlDbType.Int).Value = periodId;
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				int rezultat = Convert.ToInt32(cmd.ExecuteScalar());
				if (rezultat == 1)
				{
					resp.Status = "OK";
					resp.Message = "Period je obrisan.";
				}
				else if (rezultat == 2)
					resp.Message = "Period je već počeo i ne može da se obriše. Tekućem periodu možete da promenite datum kraja.";
				else if (rezultat == 3)
					resp.Message = "Period je završen i ne može da se obriše.";
				else
					resp.Message = "Period ne postoji.";
			}
			catch (Exception ex)
			{
				resp.Message = ex.Message;
				Console.WriteLine($"Error LoyaltyPeriodi: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		// ---------- Lojalnost: kupci (tabele LoyaltyKupci, LoyaltyKupciIstorija) ----------

		// Telefon se cuva samo kao cifre (sa + na pocetku ako je unet), da bi provera duplikata radila
		// bez obzira na razmake, crtice i kose crte. null = nije unet; "" = neispravan.
		private static string? NormalizujTelefon(string? telefon)
		{
			if (string.IsNullOrWhiteSpace(telefon)) return null;
			string t = telefon.Trim();
			string cifre = new string(t.Where(char.IsDigit).ToArray());
			if (cifre.Length < 6 || cifre.Length > 15) return "";
			return (t.StartsWith("+") ? "+" : "") + cifre;
		}

		// E-mail malim slovima. null = nije unet; "" = neispravan.
		private static string? NormalizujEmail(string? email)
		{
			if (string.IsNullOrWhiteSpace(email)) return null;
			string e = email.Trim().ToLowerInvariant();
			return Regex.IsMatch(e, @"^[^@\s]+@[^@\s]+\.[^@\s]+$") ? e : "";
		}

		private static string LoyaltyKodZa(int prodavnica, int id) => "FXK" + prodavnica.ToString("D3") + id.ToString("D7");

		private static LoyaltyKupac CitajLoyaltyKupca(SqlDataReader reader)
		{
			string? Tekst(string kolona) => reader[kolona] == DBNull.Value ? null : reader[kolona].ToString();
			DateTime? Dat(string kolona) => reader[kolona] == DBNull.Value ? null : Convert.ToDateTime(reader[kolona]);
			return new LoyaltyKupac
			{
				Id = Convert.ToInt32(reader["ID"]),
				Prodavnica = Convert.ToInt32(reader["Prodavnica"]),
				LoyaltyKod = Tekst("LoyaltyKod"),
				Ime = Tekst("Ime"),
				Prezime = Tekst("Prezime"),
				Telefon = Tekst("Telefon"),
				Email = Tekst("Email"),
				DatumRegistracije = Dat("DatumRegistracije"),
				SaglasnostDatum = Dat("SaglasnostDatum"),
				SaglasnostVerzija = Tekst("SaglasnostVerzija"),
				Aktivan = Convert.ToBoolean(reader["Aktivan"]),
				Anonimizovan = Convert.ToBoolean(reader["Anonimizovan"]),
				Korisnik = Tekst("Korisnik"),
				VremeIzmene = Dat("VremeIzmene")
			};
		}

		// Kupci prodavnice; trazi = deo koda, imena, prezimena, telefona ili e-maila (prazno = svi)
		public List<LoyaltyKupac> DajLoyaltyKupce(int prodavnica, string? trazi = null, int koliko = 1000)
		{
			List<LoyaltyKupac> resp = new List<LoyaltyKupac>();
			try
			{
				connection.Open();
				SqlCommand cmd = new SqlCommand(@"SELECT TOP (@Koliko) * FROM LoyaltyKupci
					WHERE Prodavnica = @Prodavnica
					  AND (@Trazi IS NULL
					       OR LoyaltyKod LIKE @Uzorak OR Ime LIKE @Uzorak OR Prezime LIKE @Uzorak
					       OR (Ime + ' ' + Prezime) LIKE @Uzorak OR (Prezime + ' ' + Ime) LIKE @Uzorak
					       OR Email LIKE @Uzorak
					       OR (@Cifre IS NOT NULL AND Telefon LIKE @UzorakCifre))
					ORDER BY Prezime, Ime, ID", connection);
				string? t = string.IsNullOrWhiteSpace(trazi) ? null : trazi.Trim();
				string Escape(string s) => s.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]");
				string cifre = t == null ? "" : new string(t.Where(char.IsDigit).ToArray());
				cmd.Parameters.Add("@Koliko", SqlDbType.Int).Value = koliko;
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				cmd.Parameters.Add("@Trazi", SqlDbType.NVarChar, 100).Value = (object?)t ?? DBNull.Value;
				cmd.Parameters.Add("@Uzorak", SqlDbType.NVarChar, 110).Value = t == null ? DBNull.Value : "%" + Escape(t) + "%";
				cmd.Parameters.Add("@Cifre", SqlDbType.NVarChar, 30).Value = cifre.Length >= 3 ? cifre : DBNull.Value;
				cmd.Parameters.Add("@UzorakCifre", SqlDbType.NVarChar, 40).Value = "%" + cifre + "%";
				using (SqlDataReader reader = cmd.ExecuteReader())
				{
					while (reader.Read()) resp.Add(CitajLoyaltyKupca(reader));
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error LoyaltyKupci: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		// Novi kupac (Id = 0) ili izmena podataka postojeceg. Status (aktivan) se menja posebnom metodom.
		// Istorija se upisuje u istoj transakciji, samo ako se nesto promenilo.
		public LoyaltyKupacResponse SnimiLoyaltyKupca(LoyaltyKupac model)
		{
			LoyaltyKupacResponse resp = new LoyaltyKupacResponse { Status = "Error", Message = "" };
			if (model == null)
			{
				resp.Message = "Nisu poslati podaci o kupcu.";
				return resp;
			}

			string ime = (model.Ime ?? "").Trim();
			string prezime = (model.Prezime ?? "").Trim();
			string? telefon = NormalizujTelefon(model.Telefon);
			string? email = NormalizujEmail(model.Email);

			if (model.Prodavnica <= 0 || model.Prodavnica > 999)
			{
				resp.Message = "Neispravna šifra prodavnice.";
				return resp;
			}
			if (ime == "" || prezime == "")
			{
				resp.Message = "Ime i prezime su obavezni.";
				return resp;
			}
			if (ime.Length > 50 || prezime.Length > 50)
			{
				resp.Message = "Ime i prezime mogu imati najviše 50 znakova.";
				return resp;
			}
			if (telefon == "")
			{
				resp.Message = "Telefon nije ispravan (treba da ima od 6 do 15 cifara).";
				return resp;
			}
			if (email == "")
			{
				resp.Message = "E-mail nije ispravan.";
				return resp;
			}
			if (email != null && email.Length > 100)
			{
				resp.Message = "E-mail može imati najviše 100 znakova.";
				return resp;
			}
			if (telefon == null && email == null)
			{
				resp.Message = "Unesite telefon ili e-mail kupca.";
				return resp;
			}
			if (model.Id == 0 && string.IsNullOrWhiteSpace(model.SaglasnostVerzija))
			{
				resp.Message = "Kupac mora dati saglasnost za obradu podataka o ličnosti.";
				return resp;
			}

			SqlTransaction? tran = null;
			try
			{
				connection.Open();
				tran = connection.BeginTransaction(IsolationLevel.Serializable);

				// telefon i e-mail ne smeju da postoje kod drugog kupca iste prodavnice
				SqlCommand cmdDup = new SqlCommand(@"SELECT TOP 1 LoyaltyKod, Ime, Prezime,
						CASE WHEN @Telefon IS NOT NULL AND Telefon = @Telefon THEN 1 ELSE 0 END AS IstiTelefon
					FROM LoyaltyKupci
					WHERE Prodavnica = @Prodavnica AND ID <> @ID
					  AND ((@Telefon IS NOT NULL AND Telefon = @Telefon) OR (@Email IS NOT NULL AND Email = @Email))", connection, tran);
				cmdDup.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = model.Prodavnica;
				cmdDup.Parameters.Add("@ID", SqlDbType.Int).Value = model.Id;
				cmdDup.Parameters.Add("@Telefon", SqlDbType.NVarChar, 30).Value = (object?)telefon ?? DBNull.Value;
				cmdDup.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = (object?)email ?? DBNull.Value;
				using (SqlDataReader r = cmdDup.ExecuteReader())
				{
					if (r.Read())
					{
						string koji = Convert.ToInt32(r["IstiTelefon"]) == 1 ? "telefonom" : "e-mailom";
						string ko = $"{r["Ime"]} {r["Prezime"]} ({r["LoyaltyKod"]})";
						r.Close();
						tran.Rollback();
						resp.Message = $"Kupac sa ovim {koji} već postoji: {ko}.";
						return resp;
					}
				}

				DateTime sada = Convert.ToDateTime(new SqlCommand("SELECT GETDATE()", connection, tran).ExecuteScalar());

				if (model.Id == 0)
				{
					// verzija saglasnosti mora da postoji i da vazi (Lojalnost -> Promo -> Saglasnost)
					SqlCommand cmdSag = new SqlCommand("SELECT COUNT(*) FROM LoyaltySaglasnosti WHERE Prodavnica = @Prodavnica AND Verzija = @Verzija AND VaziOd <= GETDATE()", connection, tran);
					cmdSag.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = model.Prodavnica;
					cmdSag.Parameters.Add("@Verzija", SqlDbType.NVarChar, 20).Value = model.SaglasnostVerzija!.Trim();
					if (Convert.ToInt32(cmdSag.ExecuteScalar()) == 0)
					{
						tran.Rollback();
						resp.Message = "Verzija saglasnosti " + model.SaglasnostVerzija.Trim() + " ne postoji ili još ne važi (Lojalnost -> Aplikacija -> Saglasnost).";
						return resp;
					}

					// privremeni kod, pa pravi kod iz dodeljenog ID-a
					SqlCommand cmdNovi = new SqlCommand(@"INSERT INTO LoyaltyKupci
						(Prodavnica, LoyaltyKod, Ime, Prezime, Telefon, Email, DatumRegistracije, SaglasnostDatum, SaglasnostVerzija, Aktivan, Anonimizovan, Korisnik, Bekap)
						OUTPUT inserted.ID
						VALUES (@Prodavnica, @TmpKod, @Ime, @Prezime, @Telefon, @Email, @Sada, @Sada, @SaglasnostVerzija, 1, 0, @Korisnik, 0)", connection, tran);
					cmdNovi.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = model.Prodavnica;
					cmdNovi.Parameters.Add("@TmpKod", SqlDbType.NVarChar, 20).Value = "TMP" + Guid.NewGuid().ToString("N").Substring(0, 17);
					cmdNovi.Parameters.Add("@Ime", SqlDbType.NVarChar, 50).Value = ime;
					cmdNovi.Parameters.Add("@Prezime", SqlDbType.NVarChar, 50).Value = prezime;
					cmdNovi.Parameters.Add("@Telefon", SqlDbType.NVarChar, 30).Value = (object?)telefon ?? DBNull.Value;
					cmdNovi.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = (object?)email ?? DBNull.Value;
					cmdNovi.Parameters.Add("@Sada", SqlDbType.DateTime).Value = sada;
					cmdNovi.Parameters.Add("@SaglasnostVerzija", SqlDbType.NVarChar, 20).Value = model.SaglasnostVerzija!.Trim();
					cmdNovi.Parameters.Add("@Korisnik", SqlDbType.NVarChar, 50).Value = (object?)model.Korisnik ?? DBNull.Value;
					int id = Convert.ToInt32(cmdNovi.ExecuteScalar());
					string kod = LoyaltyKodZa(model.Prodavnica, id);

					SqlCommand cmdKod = new SqlCommand(@"UPDATE LoyaltyKupci SET LoyaltyKod = @Kod, VremeIzmene = @Sada WHERE ID = @ID;
						INSERT INTO LoyaltyKupciIstorija (KupacID, Prodavnica, VremeIzmene, VrstaIzmene, Opis, Korisnik)
						VALUES (@ID, @Prodavnica, @Sada, 'KREIRANJE', @Opis, @Korisnik);", connection, tran);
					cmdKod.Parameters.Add("@Kod", SqlDbType.NVarChar, 20).Value = kod;
					cmdKod.Parameters.Add("@ID", SqlDbType.Int).Value = id;
					cmdKod.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = model.Prodavnica;
					cmdKod.Parameters.Add("@Sada", SqlDbType.DateTime).Value = sada;
					cmdKod.Parameters.Add("@Opis", SqlDbType.NVarChar, 1000).Value =
						$"Novi kupac {kod}: {ime} {prezime}, telefon {telefon ?? "-"}, e-mail {email ?? "-"}, saglasnost {model.SaglasnostVerzija!.Trim()}";
					cmdKod.Parameters.Add("@Korisnik", SqlDbType.NVarChar, 50).Value = (object?)model.Korisnik ?? DBNull.Value;
					cmdKod.ExecuteNonQuery();

					resp.KupacId = id;
					resp.LoyaltyKod = kod;
					resp.Message = "Kupac je snimljen.";
				}
				else
				{
					SqlCommand cmdStari = new SqlCommand("SELECT * FROM LoyaltyKupci WITH (UPDLOCK) WHERE ID = @ID AND Prodavnica = @Prodavnica", connection, tran);
					cmdStari.Parameters.Add("@ID", SqlDbType.Int).Value = model.Id;
					cmdStari.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = model.Prodavnica;
					LoyaltyKupac? stari = null;
					using (SqlDataReader r = cmdStari.ExecuteReader())
					{
						if (r.Read()) stari = CitajLoyaltyKupca(r);
					}
					if (stari == null)
					{
						tran.Rollback();
						resp.Message = "Kupac ne postoji.";
						return resp;
					}
					if (stari.Anonimizovan)
					{
						tran.Rollback();
						resp.Message = "Podaci kupca su obrisani (anonimizovan) i ne mogu da se menjaju.";
						return resp;
					}

					var izmene = new List<string>();
					void Uporedi(string naziv, string? staro, string? novo)
					{
						if ((staro ?? "") != (novo ?? "")) izmene.Add($"{naziv}: {(string.IsNullOrEmpty(staro) ? "-" : staro)} → {(string.IsNullOrEmpty(novo) ? "-" : novo)}");
					}
					Uporedi("ime", stari.Ime, ime);
					Uporedi("prezime", stari.Prezime, prezime);
					Uporedi("telefon", stari.Telefon, telefon);
					Uporedi("e-mail", stari.Email, email);

					resp.KupacId = stari.Id;
					resp.LoyaltyKod = stari.LoyaltyKod;

					if (izmene.Count == 0)
					{
						tran.Rollback();
						resp.Status = "OK";
						resp.Message = "Nema izmena.";
						return resp;
					}

					SqlCommand cmdIzmena = new SqlCommand(@"UPDATE LoyaltyKupci
						SET Ime = @Ime, Prezime = @Prezime, Telefon = @Telefon, Email = @Email, Korisnik = @Korisnik, VremeIzmene = @Sada, Bekap = 0
						WHERE ID = @ID;
						INSERT INTO LoyaltyKupciIstorija (KupacID, Prodavnica, VremeIzmene, VrstaIzmene, Opis, Korisnik)
						VALUES (@ID, @Prodavnica, @Sada, 'IZMENA', @Opis, @Korisnik);", connection, tran);
					cmdIzmena.Parameters.Add("@ID", SqlDbType.Int).Value = stari.Id;
					cmdIzmena.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = model.Prodavnica;
					cmdIzmena.Parameters.Add("@Ime", SqlDbType.NVarChar, 50).Value = ime;
					cmdIzmena.Parameters.Add("@Prezime", SqlDbType.NVarChar, 50).Value = prezime;
					cmdIzmena.Parameters.Add("@Telefon", SqlDbType.NVarChar, 30).Value = (object?)telefon ?? DBNull.Value;
					cmdIzmena.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = (object?)email ?? DBNull.Value;
					cmdIzmena.Parameters.Add("@Sada", SqlDbType.DateTime).Value = sada;
					cmdIzmena.Parameters.Add("@Opis", SqlDbType.NVarChar, 1000).Value = string.Join(", ", izmene);
					cmdIzmena.Parameters.Add("@Korisnik", SqlDbType.NVarChar, 50).Value = (object?)model.Korisnik ?? DBNull.Value;
					cmdIzmena.ExecuteNonQuery();
					resp.Message = "Podaci kupca su snimljeni.";
				}

				tran.Commit();
				resp.Status = "OK";
			}
			catch (Exception ex)
			{
				try { tran?.Rollback(); } catch { }
				resp.Status = "Error";
				resp.Message = ex.Message;
				Console.WriteLine($"Error LoyaltyKupci: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		// Aktivacija / deaktivacija kupca (deaktiviran kupac ne dobija popust, racuni ostaju vezani)
		public Response SetujStatusLoyaltyKupca(int prodavnica, int kupacId, bool status, string? korisnik = null)
		{
			Response resp = new Response { Status = "OK", Message = status ? "Kupac je aktiviran." : "Kupac je deaktiviran." };
			try
			{
				connection.Open();
				// 0 = ne postoji, 1 = promenjen, 2 = vec je bio takav
				SqlCommand cmd = new SqlCommand(@"SET XACT_ABORT ON;
					BEGIN TRAN;
					DECLARE @Rezultat int = 0, @sAktivan bit;
					SELECT @sAktivan = Aktivan FROM LoyaltyKupci WITH (UPDLOCK) WHERE ID = @ID AND Prodavnica = @Prodavnica;
					IF @sAktivan IS NOT NULL SET @Rezultat = CASE WHEN @sAktivan = @Aktivan THEN 2 ELSE 1 END;
					IF @Rezultat = 1
					BEGIN
						UPDATE LoyaltyKupci SET Aktivan = @Aktivan, Korisnik = @Korisnik, VremeIzmene = GETDATE(), Bekap = 0 WHERE ID = @ID;
						INSERT INTO LoyaltyKupciIstorija (KupacID, Prodavnica, VremeIzmene, VrstaIzmene, Opis, Korisnik)
						VALUES (@ID, @Prodavnica, GETDATE(), CASE WHEN @Aktivan = 1 THEN 'AKTIVIRAN' ELSE 'DEAKTIVIRAN' END,
						        CASE WHEN @Aktivan = 1 THEN N'Kupac aktiviran' ELSE N'Kupac deaktiviran' END, @Korisnik);
					END
					COMMIT;
					SELECT @Rezultat;", connection);
				cmd.Parameters.Add("@ID", SqlDbType.Int).Value = kupacId;
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				cmd.Parameters.Add("@Aktivan", SqlDbType.Bit).Value = status;
				cmd.Parameters.Add("@Korisnik", SqlDbType.NVarChar, 50).Value = (object?)korisnik ?? DBNull.Value;
				int rezultat = Convert.ToInt32(cmd.ExecuteScalar());
				if (rezultat == 0)
				{
					resp.Status = "Error";
					resp.Message = "Kupac ne postoji.";
				}
			}
			catch (Exception ex)
			{
				resp.Status = "Error";
				resp.Message = ex.Message;
				Console.WriteLine($"Error LoyaltyKupci: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		// Istorija izmena kupca, najnovija prva
		public List<LoyaltyKupacIstorija> DajIstorijuLoyaltyKupca(int prodavnica, int kupacId)
		{
			List<LoyaltyKupacIstorija> resp = new List<LoyaltyKupacIstorija>();
			try
			{
				connection.Open();
				SqlCommand cmd = new SqlCommand(@"SELECT * FROM LoyaltyKupciIstorija
					WHERE Prodavnica = @Prodavnica AND KupacID = @KupacID
					ORDER BY VremeIzmene DESC, ID DESC", connection);
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				cmd.Parameters.Add("@KupacID", SqlDbType.Int).Value = kupacId;
				using (SqlDataReader reader = cmd.ExecuteReader())
				{
					while (reader.Read())
					{
						resp.Add(new LoyaltyKupacIstorija
						{
							Id = Convert.ToInt32(reader["ID"]),
							KupacId = Convert.ToInt32(reader["KupacID"]),
							Prodavnica = Convert.ToInt32(reader["Prodavnica"]),
							VremeIzmene = Convert.ToDateTime(reader["VremeIzmene"]),
							VrstaIzmene = reader["VrstaIzmene"].ToString(),
							Opis = reader["Opis"] == DBNull.Value ? "" : reader["Opis"].ToString(),
							Korisnik = reader["Korisnik"] == DBNull.Value ? "" : reader["Korisnik"].ToString()
						});
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error LoyaltyKupciIstorija: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		// ---------- Lojalnost: tokeni i nivo kupca (tabela LoyaltyRacuni, pogled vLoyaltyTokeni) ----------
		// Pravila (potvrdila korisnica 13.11.2026, izmena 14.11.2026):
		// - tokeni po periodu = zbir tokena racuna Promet Prodaja minus Promet Refundacija (i nefiskalizovani);
		//   tokene racuna upisuje kasa u LoyaltyRacuni.Tokeni
		// - tokeni vaze samo u tekucem periodu: nivo i popust zavise samo od tokena tekuceg perioda
		//   (nivo vazi odmah po prelasku praga, do kraja tekuceg perioda)
		// - deaktiviran kupac nema popust

		// Zbir tokena po kupcu i periodu (kupacId = 0 -> svi kupci prodavnice)
		private Dictionary<(int Kupac, int Period), int> DajTokenePoPeriodima(int prodavnica, int kupacId = 0)
		{
			var resp = new Dictionary<(int, int), int>();
			try
			{
				connection.Open();
				SqlCommand cmd = new SqlCommand(@"SELECT t.KupacID, p.ID AS PeriodID, SUM(t.Tokeni) AS Tokeni
					FROM vLoyaltyTokeni t
					INNER JOIN LoyaltyPeriodi p ON p.Prodavnica = t.Prodavnica AND t.DatumObracuna BETWEEN p.DatumOd AND p.DatumDo
					WHERE t.Prodavnica = @Prodavnica AND (@KupacID = 0 OR t.KupacID = @KupacID)
					GROUP BY t.KupacID, p.ID", connection);
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				cmd.Parameters.Add("@KupacID", SqlDbType.Int).Value = kupacId;
				using (SqlDataReader reader = cmd.ExecuteReader())
				{
					while (reader.Read())
						resp[(Convert.ToInt32(reader["KupacID"]), Convert.ToInt32(reader["PeriodID"]))] = Convert.ToInt32(reader["Tokeni"]);
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error vLoyaltyTokeni: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		// Popunjava tokene, nivo i popust kupca na danas
		private static void IzracunajStanjeKupca(LoyaltyKupac k, List<LoyaltyPeriod> periodi, Dictionary<(int Kupac, int Period), int> tokeni)
		{
			DateTime danas = DateTime.Today;
			LoyaltyPeriod? tekuci = periodi.FirstOrDefault(p => p.DatumOd.Date <= danas && danas <= p.DatumDo.Date);
			DateTime granica = tekuci != null ? tekuci.DatumOd.Date : danas;
			LoyaltyPeriod? prosli = periodi.Where(p => p.DatumDo.Date < granica).OrderBy(p => p.DatumDo).LastOrDefault();

			int Tok(LoyaltyPeriod? p) => p != null && tokeni.TryGetValue((k.Id, p.Id), out int t) ? t : 0;
			LoyaltyNivo? Dostignut(LoyaltyPeriod? p, int t) =>
				p?.Nivoi.Where(n => n.PragTokena <= t).OrderByDescending(n => n.Redosled).FirstOrDefault();

			k.TokeniTekuci = Tok(tekuci);
			k.TokeniProsli = Tok(prosli);
			k.TekuciPeriodOd = tekuci?.DatumOd; k.TekuciPeriodDo = tekuci?.DatumDo;
			k.ProsliPeriodOd = prosli?.DatumOd; k.ProsliPeriodDo = prosli?.DatumDo;

			// nivo zavisi samo od tokena tekuceg perioda (tokeni se na kraju perioda vracaju na nulu);
			// isto pravilo racuna i kasa iz svoje lokalne baze
			LoyaltyNivo? nivo = Dostignut(tekuci, k.TokeniTekuci);
			k.NivoIzPerioda = nivo != null ? "TEKUCI" : null;

			if (nivo != null)
			{
				k.Nivo = nivo.Naziv;
				k.Popust = k.Aktivan ? nivo.Popust : 0;
				k.NivoVaziDo = tekuci?.DatumDo;
			}

			// sledeci nivo po tekucim pravilima: koliko tokena u tekucem periodu fali
			if (tekuci != null)
			{
				int trenutniRedosled = nivo?.Redosled ?? 0;
				LoyaltyNivo? sledeciNivo = tekuci.Nivoi.Where(n => n.Redosled > trenutniRedosled).OrderBy(n => n.Redosled).FirstOrDefault();
				if (sledeciNivo != null)
				{
					k.SledeciNivo = sledeciNivo.Naziv;
					k.DoSledecegNivoa = Math.Max(0, sledeciNivo.PragTokena - k.TokeniTekuci);
				}
			}
		}

		// Kupci sa stanjem (tokeni, nivo, popust)
		public List<LoyaltyKupac> DajLoyaltyKupceSaStanjem(int prodavnica, string? trazi = null)
		{
			List<LoyaltyKupac> kupci = DajLoyaltyKupce(prodavnica, trazi);
			if (kupci.Count == 0) return kupci;
			List<LoyaltyPeriod> periodi = DajLoyaltyPeriode(prodavnica);
			var tokeni = DajTokenePoPeriodima(prodavnica);
			foreach (var k in kupci) IzracunajStanjeKupca(k, periodi, tokeni);
			return kupci;
		}

		// Kupac po loyalty kodu (sadrzaj QR koda), sa stanjem - za kasu. null = ne postoji.
		public LoyaltyKupac? DajLoyaltyKupcaPoKodu(int prodavnica, string kod)
		{
			LoyaltyKupac? kupac = null;
			try
			{
				connection.Open();
				SqlCommand cmd = new SqlCommand("SELECT * FROM LoyaltyKupci WHERE Prodavnica = @Prodavnica AND LoyaltyKod = @Kod", connection);
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				cmd.Parameters.Add("@Kod", SqlDbType.NVarChar, 20).Value = (kod ?? "").Trim().ToUpperInvariant();
				using (SqlDataReader reader = cmd.ExecuteReader())
				{
					if (reader.Read()) kupac = CitajLoyaltyKupca(reader);
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error LoyaltyKupci: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			if (kupac == null) return null;

			List<LoyaltyPeriod> periodi = DajLoyaltyPeriode(prodavnica);
			IzracunajStanjeKupca(kupac, periodi, DajTokenePoPeriodima(prodavnica, kupac.Id));
			return kupac;
		}

		// Racuni kupca (prodaje i refundacije) sa tokenima, najnoviji prvi
		public List<LoyaltyKupovina> DajKupovineLoyaltyKupca(int prodavnica, int kupacId)
		{
			List<LoyaltyKupovina> resp = new List<LoyaltyKupovina>();
			try
			{
				connection.Open();
				SqlCommand cmd = new SqlCommand(@"SELECT t.*, p.DatumOd AS PeriodOd, p.DatumDo AS PeriodDo
					FROM vLoyaltyTokeni t
					LEFT JOIN LoyaltyPeriodi p ON p.Prodavnica = t.Prodavnica AND t.DatumObracuna BETWEEN p.DatumOd AND p.DatumDo
					WHERE t.Prodavnica = @Prodavnica AND t.KupacID = @KupacID
					ORDER BY t.Datum DESC, t.Kasa, t.Broj DESC", connection);
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				cmd.Parameters.Add("@KupacID", SqlDbType.Int).Value = kupacId;
				int? Int(object o) => o == DBNull.Value ? null : Convert.ToInt32(o);
				DateTime? Dat(object o) => o == DBNull.Value ? null : Convert.ToDateTime(o);
				using (SqlDataReader reader = cmd.ExecuteReader())
				{
					while (reader.Read())
					{
						resp.Add(new LoyaltyKupovina
						{
							KupacId = Convert.ToInt32(reader["KupacID"]),
							Prodavnica = Convert.ToInt32(reader["Prodavnica"]),
							Kasa = Convert.ToInt32(reader["Kasa"]),
							Broj = Convert.ToInt32(reader["Broj"]),
							Datum = Convert.ToDateTime(reader["Datum"]),
							DatumObracuna = Convert.ToDateTime(reader["DatumObracuna"]),
							Transakcija = Convert.ToInt32(reader["Transakcija"]),
							Fiskalizovano = reader["Fiskalizovano"] != DBNull.Value && Convert.ToBoolean(reader["Fiskalizovano"]),
							Iznos = Convert.ToDecimal(reader["Iznos"]),
							Tokeni = Convert.ToInt32(reader["Tokeni"]),
							LoyaltyNivo = reader["LoyaltyNivo"] == DBNull.Value ? null : reader["LoyaltyNivo"].ToString(),
							LoyaltyPopust = reader["LoyaltyPopust"] == DBNull.Value ? null : Convert.ToDecimal(reader["LoyaltyPopust"]),
							OriginalKasa = Int(reader["OriginalKasa"]),
							OriginalBroj = Int(reader["OriginalBroj"]),
							PeriodOd = Dat(reader["PeriodOd"]),
							PeriodDo = Dat(reader["PeriodDo"])
						});
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error vLoyaltyTokeni: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		// Upis / izmena / brisanje veze kupca i racuna (LoyaltyRacuni) - poziva kasa (skeniranje kupca,
		// promena iznosa racuna, refundacija, uklanjanje kupca). Iznos i tokene racuna racuna kasa.
		// Kupac se uvek pronalazi po kodu. Nepoznat kod vraca Status "Error" (HTTP 200), da kasa ne bi ponavljala slanje.
		// Kao kod ArtikliPopust: pri izmeni se brisu potvrde tog racuna (druge kase ga preuzimaju ponovo);
		// kasa koja je poslala red ga vec ima, pa se za nju potvrda upisuje odmah.
		// Brisanje: red se brise, a potvrde drugih kasa ostaju - po njima kase saznaju da treba da ga obrisu.
		public Response SnimiLoyaltyRacun(LoyaltyRacun model)
		{
			Response resp = new Response { Status = "Error", Message = "" };
			if (model == null || model.Broj <= 0)
			{
				resp.Message = "Nisu poslati podaci o računu.";
				return resp;
			}
			try
			{
				connection.Open();
				SqlCommand cmd = new SqlCommand(@"SET XACT_ABORT ON;
					DECLARE @KupacID int = (SELECT ID FROM LoyaltyKupci WHERE Prodavnica = @Prodavnica AND LoyaltyKod = @Kod);
					IF @Brisanje = 1
					BEGIN
						BEGIN TRAN;
						DELETE FROM LoyaltyRacuni WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj;
						DELETE FROM PreuzetiLoyaltyRacuni WHERE Prodavnica = @Prodavnica AND RacunKasa = @Kasa AND Broj = @Broj AND Kasa = @Kasa;
						COMMIT;
						SELECT -1;
					END
					ELSE IF @KupacID IS NULL
						SELECT 0;
					ELSE
					BEGIN
						BEGIN TRAN;
						IF EXISTS (SELECT 1 FROM LoyaltyRacuni WITH (UPDLOCK, HOLDLOCK) WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj)
							UPDATE LoyaltyRacuni SET KupacID = @KupacID, LoyaltyKod = @Kod, LoyaltyNivo = @Nivo, LoyaltyPopust = @Popust,
								Datum = @Datum, Transakcija = @Transakcija, Iznos = @Iznos, Tokeni = @Tokeni, Kasir = @Kasir, Bekap = 0
							WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj;
						ELSE
							INSERT INTO LoyaltyRacuni (Prodavnica, Kasa, Broj, KupacID, LoyaltyKod, LoyaltyNivo, LoyaltyPopust, Datum, Transakcija, Iznos, Tokeni, Kasir, Bekap)
							VALUES (@Prodavnica, @Kasa, @Broj, @KupacID, @Kod, @Nivo, @Popust, @Datum, @Transakcija, @Iznos, @Tokeni, @Kasir, 0);
						DELETE FROM PreuzetiLoyaltyRacuni WHERE Prodavnica = @Prodavnica AND RacunKasa = @Kasa AND Broj = @Broj;
						INSERT INTO PreuzetiLoyaltyRacuni (Prodavnica, RacunKasa, Broj, Kasa, VremePreuzimanja)
						VALUES (@Prodavnica, @Kasa, @Broj, @Kasa, GETDATE());
						COMMIT;
						SELECT @KupacID;
					END", connection);
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = model.Prodavnica;
				cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = model.Kasa;
				cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = model.Broj;
				cmd.Parameters.Add("@Brisanje", SqlDbType.Bit).Value = model.Brisanje;
				cmd.Parameters.Add("@Kod", SqlDbType.NVarChar, 20).Value = (model.LoyaltyKod ?? "").Trim().ToUpperInvariant();
				cmd.Parameters.Add("@Nivo", SqlDbType.NVarChar, 20).Value = string.IsNullOrWhiteSpace(model.LoyaltyNivo) ? DBNull.Value : model.LoyaltyNivo.Trim();
				cmd.Parameters.Add(new SqlParameter("@Popust", SqlDbType.Decimal) { Precision = 5, Scale = 2, Value = (object?)model.LoyaltyPopust ?? DBNull.Value });
				cmd.Parameters.Add("@Datum", SqlDbType.Date).Value = (model.Datum ?? DateTime.Today).Date;
				cmd.Parameters.Add("@Transakcija", SqlDbType.Int).Value = model.Transakcija == 2 ? 2 : 1;
				cmd.Parameters.Add(new SqlParameter("@Iznos", SqlDbType.Decimal) { Precision = 18, Scale = 2, Value = model.Iznos });
				cmd.Parameters.Add("@Tokeni", SqlDbType.Int).Value = model.Tokeni;
				cmd.Parameters.Add("@Kasir", SqlDbType.Int).Value = (object?)model.Kasir ?? DBNull.Value;
				int kupacId = Convert.ToInt32(cmd.ExecuteScalar());
				if (kupacId == -1)
				{
					resp.Status = "OK";
					resp.Message = "Kupac je uklonjen sa računa.";
				}
				else if (kupacId == 0)
				{
					resp.Message = "Nepoznat kod kupca: " + model.LoyaltyKod;
					Console.WriteLine($"LoyaltyRacuni: {resp.Message} (kasa {model.Kasa}, račun {model.Broj})");
				}
				else
				{
					resp.Status = "OK";
					resp.Message = "Kupac je upisan na račun.";
				}
			}
			catch (Exception ex)
			{
				resp.Status = "Error";
				resp.Message = ex.Message;
				Console.WriteLine($"Error LoyaltyRacuni: {ex.Message}");
				throw;   // greska baze -> HTTP 500, kasa ponavlja slanje
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		// ---------- Lojalnost: preuzimanje na kase (kao ArtikliPopust) ----------
		// Kasa cuva iste tabele i sama racuna stanje kupca, pa radi i kada server nije dostupan.
		// Salje se samo ono sto kasa jos nema (ili je u medjuvremenu izmenjeno):
		//   - periodi i nivoi: cele tabele, kada se Verzija razlikuje od potvrdjene za tu kasu
		//   - kupci: redovi cija verzija (VremeIzmene) nije potvrdjena
		//   - racuni: redovi tekuceg perioda (sa svih kasa) bez potvrde za tu kasu
		//   - obrisani: racuni koje je kasa potvrdila, a vise ne postoje (kupac uklonjen sa racuna)

		private const string VerzijaLoyaltyPeriodaSql = @"SELECT CONCAT(
				(SELECT COUNT(*) FROM LoyaltyPeriodi WHERE Prodavnica = @Prodavnica), '|',
				(SELECT ISNULL(SUM(CAST(ID AS bigint)), 0) FROM LoyaltyPeriodi WHERE Prodavnica = @Prodavnica), '|',
				(SELECT CONVERT(varchar(23), MAX(COALESCE(VremeIzmene, VremeUnosa)), 121) FROM LoyaltyPeriodi WHERE Prodavnica = @Prodavnica), '|',
				(SELECT COUNT(*) FROM LoyaltyNivoi WHERE Prodavnica = @Prodavnica), '|',
				(SELECT CONVERT(varchar(23), MAX(VremeUnosa), 121) FROM LoyaltyNivoi WHERE Prodavnica = @Prodavnica))";

		public LoyaltyPodaciZaKasu DajLoyaltyPodatkeZaKasu(int prodavnica, int kasa)
		{
			ObezbediLoyaltyPeriode(prodavnica);

			LoyaltyPodaciZaKasu resp = new LoyaltyPodaciZaKasu();
			try
			{
				connection.Open();
				SqlCommand cmdV = new SqlCommand(VerzijaLoyaltyPeriodaSql, connection);
				cmdV.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				string verzija = Convert.ToString(cmdV.ExecuteScalar()) ?? "";

				SqlCommand cmdP = new SqlCommand("SELECT Verzija FROM PreuzetiLoyaltyPeriodi WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa", connection);
				cmdP.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				cmdP.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa;
				string? potvrdjena = cmdP.ExecuteScalar() as string;

				if (potvrdjena != verzija)
				{
					resp.Verzija = verzija;
					SqlCommand cmd = new SqlCommand(@"SELECT * FROM LoyaltyPeriodi WHERE Prodavnica = @Prodavnica ORDER BY DatumOd;
						SELECT * FROM LoyaltyNivoi WHERE Prodavnica = @Prodavnica ORDER BY PeriodID, VaziOd, Redosled;", connection);
					cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
					using (SqlDataReader reader = cmd.ExecuteReader())
					{
						while (reader.Read()) resp.Periodi.Add(CitajLoyaltyPeriod(reader));
						reader.NextResult();
						while (reader.Read()) resp.Nivoi.Add(CitajLoyaltyNivo(reader));
					}
				}

				SqlCommand cmdK = new SqlCommand(@"SELECT k.* FROM LoyaltyKupci k
					WHERE k.Prodavnica = @Prodavnica
					  AND NOT EXISTS (SELECT 1 FROM PreuzetiLoyaltyKupci p
						WHERE p.Prodavnica = k.Prodavnica AND p.KupacID = k.ID AND p.Kasa = @Kasa AND p.VremeIzmene = k.VremeIzmene)
					ORDER BY k.ID", connection);
				cmdK.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				cmdK.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa;
				using (SqlDataReader reader = cmdK.ExecuteReader())
				{
					while (reader.Read()) resp.Kupci.Add(CitajLoyaltyKupca(reader));
				}

				SqlCommand cmdR = new SqlCommand(@"DECLARE @Danas date = CAST(GETDATE() AS date);
					DECLARE @Od date, @Do date;
					SELECT TOP 1 @Od = DatumOd, @Do = DatumDo FROM LoyaltyPeriodi
					WHERE Prodavnica = @Prodavnica AND @Danas BETWEEN DatumOd AND DatumDo;
					SELECT lr.* FROM LoyaltyRacuni lr
					WHERE lr.Prodavnica = @Prodavnica AND lr.Datum BETWEEN @Od AND @Do
					  AND NOT EXISTS (SELECT 1 FROM PreuzetiLoyaltyRacuni p
						WHERE p.Prodavnica = lr.Prodavnica AND p.RacunKasa = lr.Kasa AND p.Broj = lr.Broj AND p.Kasa = @Kasa)
					ORDER BY lr.Kasa, lr.Broj;
					SELECT p.Prodavnica, p.RacunKasa, p.Broj FROM PreuzetiLoyaltyRacuni p
					WHERE p.Prodavnica = @Prodavnica AND p.Kasa = @Kasa
					  AND NOT EXISTS (SELECT 1 FROM LoyaltyRacuni lr
						WHERE lr.Prodavnica = p.Prodavnica AND lr.Kasa = p.RacunKasa AND lr.Broj = p.Broj);", connection);
				cmdR.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				cmdR.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa;
				using (SqlDataReader reader = cmdR.ExecuteReader())
				{
					while (reader.Read()) resp.Racuni.Add(CitajLoyaltyRacun(reader));
					reader.NextResult();
					while (reader.Read())
						resp.Obrisani.Add(new LoyaltyRacun
						{
							Prodavnica = Convert.ToInt32(reader["Prodavnica"]),
							Kasa = Convert.ToInt32(reader["RacunKasa"]),
							Broj = Convert.ToInt32(reader["Broj"])
						});
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error DajLoyaltyPodatkeZaKasu: {ex.Message}");
				throw;   // kasa ne sme da zakljuci da nema novih podataka
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		private static LoyaltyRacun CitajLoyaltyRacun(SqlDataReader reader)
		{
			return new LoyaltyRacun
			{
				Prodavnica = Convert.ToInt32(reader["Prodavnica"]),
				Kasa = Convert.ToInt32(reader["Kasa"]),
				Broj = Convert.ToInt32(reader["Broj"]),
				KupacId = Convert.ToInt32(reader["KupacID"]),
				LoyaltyKod = reader["LoyaltyKod"] == DBNull.Value ? null : reader["LoyaltyKod"].ToString(),
				LoyaltyNivo = reader["LoyaltyNivo"] == DBNull.Value ? null : reader["LoyaltyNivo"].ToString(),
				LoyaltyPopust = reader["LoyaltyPopust"] == DBNull.Value ? null : Convert.ToDecimal(reader["LoyaltyPopust"]),
				Datum = reader["Datum"] == DBNull.Value ? null : Convert.ToDateTime(reader["Datum"]),
				Transakcija = Convert.ToInt32(reader["Transakcija"]),
				Iznos = Convert.ToDecimal(reader["Iznos"]),
				Tokeni = Convert.ToInt32(reader["Tokeni"]),
				Kasir = reader["Kasir"] == DBNull.Value ? null : Convert.ToInt32(reader["Kasir"])
			};
		}

		// Kasa potvrdjuje sta je upisala u svoju bazu. Kao kod ArtikliPopust, potvrda se upisuje samo ako
		// su vrednosti iste kao trenutne - ako je red u medjuvremenu izmenjen, kasa ga preuzima ponovo.
		public Response PotvrdaLoyaltyPodatakaZaKasu(LoyaltyPodaciZaKasu model, int prodavnica, int kasa)
		{
			Response resp = new Response { Status = "OK", Message = "" };
			if (model == null) return resp;
			int potvrdjeno = 0;
			try
			{
				connection.Open();

				if (!string.IsNullOrEmpty(model.Verzija))
				{
					SqlCommand cmd = new SqlCommand($@"DECLARE @Trenutna nvarchar(100) = ({VerzijaLoyaltyPeriodaSql});
						IF @Trenutna = @Verzija
						BEGIN
							UPDATE PreuzetiLoyaltyPeriodi SET Verzija = @Verzija, VremePreuzimanja = GETDATE() WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa;
							IF @@ROWCOUNT = 0
								INSERT INTO PreuzetiLoyaltyPeriodi (Prodavnica, Kasa, Verzija, VremePreuzimanja) VALUES (@Prodavnica, @Kasa, @Verzija, GETDATE());
							SELECT 1;
						END
						ELSE SELECT 0;", connection);
					cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
					cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa;
					cmd.Parameters.Add("@Verzija", SqlDbType.NVarChar, 100).Value = model.Verzija;
					potvrdjeno += Convert.ToInt32(cmd.ExecuteScalar());
				}

				foreach (var k in model.Kupci ?? new List<LoyaltyKupac>())
				{
					if (k.VremeIzmene == null) continue;
					SqlCommand cmd = new SqlCommand(@"IF EXISTS (SELECT 1 FROM LoyaltyKupci WHERE ID = @KupacID AND Prodavnica = @Prodavnica AND VremeIzmene = @VremeIzmene)
						BEGIN
							UPDATE PreuzetiLoyaltyKupci SET VremeIzmene = @VremeIzmene, VremePreuzimanja = GETDATE()
							WHERE Prodavnica = @Prodavnica AND KupacID = @KupacID AND Kasa = @Kasa;
							IF @@ROWCOUNT = 0
								INSERT INTO PreuzetiLoyaltyKupci (Prodavnica, KupacID, Kasa, VremeIzmene, VremePreuzimanja)
								VALUES (@Prodavnica, @KupacID, @Kasa, @VremeIzmene, GETDATE());
							SELECT 1;
						END
						ELSE SELECT 0;", connection);
					cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
					cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa;
					cmd.Parameters.Add("@KupacID", SqlDbType.Int).Value = k.Id;
					cmd.Parameters.Add("@VremeIzmene", SqlDbType.DateTime).Value = k.VremeIzmene.Value;
					potvrdjeno += Convert.ToInt32(cmd.ExecuteScalar());
				}

				foreach (var r in model.Racuni ?? new List<LoyaltyRacun>())
				{
					SqlCommand cmd = new SqlCommand(@"SET XACT_ABORT ON;
						BEGIN TRAN;
						INSERT INTO PreuzetiLoyaltyRacuni (Prodavnica, RacunKasa, Broj, Kasa, VremePreuzimanja)
						SELECT lr.Prodavnica, lr.Kasa, lr.Broj, @Kasa, GETDATE()
						FROM LoyaltyRacuni lr WITH (UPDLOCK, HOLDLOCK)
						WHERE lr.Prodavnica = @Prodavnica AND lr.Kasa = @RacunKasa AND lr.Broj = @Broj
						  AND lr.KupacID = @KupacID AND lr.Iznos = @Iznos AND lr.Tokeni = @Tokeni AND lr.Transakcija = @Transakcija
						  AND ISNULL(lr.Datum, '19000101') = ISNULL(@Datum, '19000101')
						  AND ISNULL(lr.LoyaltyNivo, '') = ISNULL(@Nivo, '') AND ISNULL(lr.LoyaltyPopust, -1) = ISNULL(@Popust, -1)
						  AND NOT EXISTS (SELECT 1 FROM PreuzetiLoyaltyRacuni p
							WHERE p.Prodavnica = lr.Prodavnica AND p.RacunKasa = lr.Kasa AND p.Broj = lr.Broj AND p.Kasa = @Kasa);
						SELECT @@ROWCOUNT;
						COMMIT;", connection);
					cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
					cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa;
					cmd.Parameters.Add("@RacunKasa", SqlDbType.Int).Value = r.Kasa;
					cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = r.Broj;
					cmd.Parameters.Add("@KupacID", SqlDbType.Int).Value = r.KupacId;
					cmd.Parameters.Add(new SqlParameter("@Iznos", SqlDbType.Decimal) { Precision = 18, Scale = 2, Value = r.Iznos });
					cmd.Parameters.Add("@Tokeni", SqlDbType.Int).Value = r.Tokeni;
					cmd.Parameters.Add("@Transakcija", SqlDbType.Int).Value = r.Transakcija;
					cmd.Parameters.Add("@Datum", SqlDbType.Date).Value = (object?)r.Datum?.Date ?? DBNull.Value;
					cmd.Parameters.Add("@Nivo", SqlDbType.NVarChar, 20).Value = (object?)r.LoyaltyNivo ?? DBNull.Value;
					cmd.Parameters.Add(new SqlParameter("@Popust", SqlDbType.Decimal) { Precision = 5, Scale = 2, Value = (object?)r.LoyaltyPopust ?? DBNull.Value });
					potvrdjeno += Convert.ToInt32(cmd.ExecuteScalar());
				}

				// kasa je obrisala racune - njene potvrde za njih vise nisu potrebne (samo ako red i dalje ne postoji)
				foreach (var r in model.Obrisani ?? new List<LoyaltyRacun>())
				{
					SqlCommand cmd = new SqlCommand(@"DELETE p FROM PreuzetiLoyaltyRacuni p
						WHERE p.Prodavnica = @Prodavnica AND p.RacunKasa = @RacunKasa AND p.Broj = @Broj AND p.Kasa = @Kasa
						  AND NOT EXISTS (SELECT 1 FROM LoyaltyRacuni lr WHERE lr.Prodavnica = p.Prodavnica AND lr.Kasa = p.RacunKasa AND lr.Broj = p.Broj);
						SELECT @@ROWCOUNT;", connection);
					cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
					cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa;
					cmd.Parameters.Add("@RacunKasa", SqlDbType.Int).Value = r.Kasa;
					cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = r.Broj;
					potvrdjeno += Convert.ToInt32(cmd.ExecuteScalar());
				}
				resp.Message = "Potvrđeno: " + potvrdjeno;
			}
			catch (Exception ex)
			{
				resp.Status = "Error";
				resp.Message = ex.Message;
				Console.WriteLine($"Error PotvrdaLoyaltyPodatakaZaKasu: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		// ---------- Lojalnost: Promo - reklame, uputstva, saglasnost (tabele LoyaltyPromo, LoyaltyUputstva, LoyaltySaglasnosti) ----------
		// Sadrzaj za aplikaciju na telefonu. Za sada se cuva u bazi prodavnice (kasnije prenos na centralni server).

		private const int MaxVelicinaSlike = 3 * 1024 * 1024;   // Prodavnica salje sliku smanjenu na 800 px (oko 100 KB)

		private static LoyaltyPromo CitajLoyaltyPromo(SqlDataReader r, bool saSlikom)
		{
			return new LoyaltyPromo
			{
				Id = Convert.ToInt32(r["ID"]),
				Prodavnica = Convert.ToInt32(r["Prodavnica"]),
				Naslov = r["Naslov"].ToString(),
				Opis = r["Opis"] == DBNull.Value ? "" : r["Opis"].ToString(),
				Slika = saSlikom && r["Slika"] != DBNull.Value ? (byte[])r["Slika"] : null,
				SlikaTip = r["SlikaTip"].ToString(),
				Sirina = r["Sirina"] == DBNull.Value ? null : Convert.ToInt32(r["Sirina"]),
				Visina = r["Visina"] == DBNull.Value ? null : Convert.ToInt32(r["Visina"]),
				Redosled = Convert.ToInt32(r["Redosled"]),
				VaziOd = r["VaziOd"] == DBNull.Value ? null : Convert.ToDateTime(r["VaziOd"]),
				VaziDo = r["VaziDo"] == DBNull.Value ? null : Convert.ToDateTime(r["VaziDo"]),
				Aktivan = Convert.ToBoolean(r["Aktivan"]),
				Korisnik = r["Korisnik"] == DBNull.Value ? "" : r["Korisnik"].ToString(),
				VremeUnosa = Convert.ToDateTime(r["VremeUnosa"]),
				VremeIzmene = r["VremeIzmene"] == DBNull.Value ? null : Convert.ToDateTime(r["VremeIzmene"])
			};
		}

		// Sve reklame prodavnice po redosledu (i sakrivene i istekle - Prodavnica ih prikazuje sa statusom)
		public List<LoyaltyPromo> DajLoyaltyPromo(int prodavnica)
		{
			var resp = new List<LoyaltyPromo>();
			try
			{
				connection.Open();
				SqlCommand cmd = new SqlCommand("SELECT * FROM LoyaltyPromo WHERE Prodavnica = @Prodavnica ORDER BY Redosled, ID", connection);
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				using (SqlDataReader r = cmd.ExecuteReader())
				{
					while (r.Read()) resp.Add(CitajLoyaltyPromo(r, true));
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error LoyaltyPromo: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		// Nova reklama (Id = 0, ide na prvo mesto) ili izmena. Pri izmeni Slika = null -> slika ostaje ista.
		public Response SnimiLoyaltyPromo(LoyaltyPromo model)
		{
			Response resp = new Response { Status = "Error", Message = "" };
			if (model == null) { resp.Message = "Nisu poslati podaci o reklami."; return resp; }
			string naslov = (model.Naslov ?? "").Trim();
			string opis = (model.Opis ?? "").Trim();
			if (naslov == "") { resp.Message = "Unesite naslov reklame."; return resp; }
			if (naslov.Length > 100) { resp.Message = "Naslov može imati najviše 100 znakova."; return resp; }
			if (opis.Length > 500) { resp.Message = "Opis može imati najviše 500 znakova."; return resp; }
			if (model.Id == 0 && (model.Slika == null || model.Slika.Length == 0)) { resp.Message = "Izaberite sliku reklame."; return resp; }
			if (model.Slika != null && model.Slika.Length > MaxVelicinaSlike) { resp.Message = "Slika je prevelika."; return resp; }
			if (model.VaziOd.HasValue && model.VaziDo.HasValue && model.VaziOd.Value.Date > model.VaziDo.Value.Date)
			{
				resp.Message = "Datum početka prikazivanja mora biti pre datuma kraja.";
				return resp;
			}

			try
			{
				connection.Open();
				SqlCommand cmd;
				if (model.Id == 0)
				{
					cmd = new SqlCommand(@"SET XACT_ABORT ON;
						BEGIN TRAN;
						DECLARE @Redosled int = ISNULL((SELECT MIN(Redosled) FROM LoyaltyPromo WITH (UPDLOCK, HOLDLOCK) WHERE Prodavnica = @Prodavnica), 1) - 1;
						INSERT INTO LoyaltyPromo (Prodavnica, Naslov, Opis, Slika, SlikaTip, Sirina, Visina, Redosled, VaziOd, VaziDo, Aktivan, Korisnik, VremeUnosa, Bekap)
						VALUES (@Prodavnica, @Naslov, @Opis, @Slika, @SlikaTip, @Sirina, @Visina, @Redosled, @VaziOd, @VaziDo, @Aktivan, @Korisnik, GETDATE(), 0);
						COMMIT;
						SELECT 1;", connection);
				}
				else
				{
					cmd = new SqlCommand(@"UPDATE LoyaltyPromo SET Naslov = @Naslov, Opis = @Opis,
							Slika = ISNULL(@Slika, Slika), SlikaTip = CASE WHEN @Slika IS NULL THEN SlikaTip ELSE @SlikaTip END,
							Sirina = CASE WHEN @Slika IS NULL THEN Sirina ELSE @Sirina END, Visina = CASE WHEN @Slika IS NULL THEN Visina ELSE @Visina END,
							VaziOd = @VaziOd, VaziDo = @VaziDo, Aktivan = @Aktivan, Korisnik = @Korisnik, VremeIzmene = GETDATE(), Bekap = 0
						WHERE ID = @ID AND Prodavnica = @Prodavnica;
						SELECT @@ROWCOUNT;", connection);
					cmd.Parameters.Add("@ID", SqlDbType.Int).Value = model.Id;
				}
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = model.Prodavnica;
				cmd.Parameters.Add("@Naslov", SqlDbType.NVarChar, 100).Value = naslov;
				cmd.Parameters.Add("@Opis", SqlDbType.NVarChar, 500).Value = opis == "" ? DBNull.Value : opis;
				cmd.Parameters.Add("@Slika", SqlDbType.VarBinary, -1).Value = (object?)model.Slika ?? DBNull.Value;
				cmd.Parameters.Add("@SlikaTip", SqlDbType.NVarChar, 30).Value = string.IsNullOrWhiteSpace(model.SlikaTip) ? "image/jpeg" : model.SlikaTip;
				cmd.Parameters.Add("@Sirina", SqlDbType.Int).Value = (object?)model.Sirina ?? DBNull.Value;
				cmd.Parameters.Add("@Visina", SqlDbType.Int).Value = (object?)model.Visina ?? DBNull.Value;
				cmd.Parameters.Add("@VaziOd", SqlDbType.Date).Value = (object?)model.VaziOd?.Date ?? DBNull.Value;
				cmd.Parameters.Add("@VaziDo", SqlDbType.Date).Value = (object?)model.VaziDo?.Date ?? DBNull.Value;
				cmd.Parameters.Add("@Aktivan", SqlDbType.Bit).Value = model.Aktivan;
				cmd.Parameters.Add("@Korisnik", SqlDbType.NVarChar, 50).Value = (object?)model.Korisnik ?? DBNull.Value;
				if (Convert.ToInt32(cmd.ExecuteScalar()) == 0)
				{
					resp.Message = "Reklama ne postoji.";
					return resp;
				}
				resp.Status = "OK";
				resp.Message = "Reklama je snimljena.";
			}
			catch (Exception ex)
			{
				resp.Message = ex.Message;
				Console.WriteLine($"Error LoyaltyPromo: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public Response ObrisiLoyaltyPromo(int prodavnica, int id) => ObrisiLoyaltyRed("LoyaltyPromo", prodavnica, id, "Reklama je obrisana.", "Reklama ne postoji.");
		public Response ObrisiLoyaltyUputstvo(int prodavnica, int id) => ObrisiLoyaltyRed("LoyaltyUputstva", prodavnica, id, "Odeljak je obrisan.", "Odeljak ne postoji.");

		private Response ObrisiLoyaltyRed(string tabela, int prodavnica, int id, string ok, string nema)
		{
			Response resp = new Response { Status = "Error", Message = "" };
			if (tabela != "LoyaltyPromo" && tabela != "LoyaltyUputstva") { resp.Message = "Neispravna tabela."; return resp; }
			try
			{
				connection.Open();
				SqlCommand cmd = new SqlCommand($"DELETE FROM {tabela} WHERE ID = @ID AND Prodavnica = @Prodavnica", connection);
				cmd.Parameters.Add("@ID", SqlDbType.Int).Value = id;
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				bool obrisan = cmd.ExecuteNonQuery() > 0;
				resp.Status = obrisan ? "OK" : "Error";
				resp.Message = obrisan ? ok : nema;
			}
			catch (Exception ex)
			{
				resp.Message = ex.Message;
				Console.WriteLine($"Error {tabela}: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		// Pomeranje reklame / odeljka za jedno mesto gore (smer = -1) ili dole (smer = 1).
		// Redosled se prvo numerise 1..n (po trenutnom redu), pa se zameni sa susedom.
		public Response PomeriLoyaltyPromo(int prodavnica, int id, int smer) => PomeriLoyaltyRed("LoyaltyPromo", prodavnica, id, smer);
		public Response PomeriLoyaltyUputstvo(int prodavnica, int id, int smer) => PomeriLoyaltyRed("LoyaltyUputstva", prodavnica, id, smer);

		private Response PomeriLoyaltyRed(string tabela, int prodavnica, int id, int smer)
		{
			Response resp = new Response { Status = "Error", Message = "" };
			if (tabela != "LoyaltyPromo" && tabela != "LoyaltyUputstva") { resp.Message = "Neispravna tabela."; return resp; }
			try
			{
				connection.Open();
				SqlCommand cmd = new SqlCommand($@"SET XACT_ABORT ON;
					BEGIN TRAN;
					WITH r AS (SELECT Redosled, ROW_NUMBER() OVER (ORDER BY Redosled, ID) AS Novi
					           FROM {tabela} WITH (UPDLOCK, HOLDLOCK) WHERE Prodavnica = @Prodavnica)
					UPDATE r SET Redosled = Novi;
					DECLARE @Moj int = (SELECT Redosled FROM {tabela} WHERE ID = @ID AND Prodavnica = @Prodavnica);
					DECLARE @Sused int = (SELECT ID FROM {tabela} WHERE Prodavnica = @Prodavnica AND Redosled = @Moj + @Smer);
					IF @Moj IS NOT NULL AND @Sused IS NOT NULL
					BEGIN
						UPDATE {tabela} SET Redosled = @Moj WHERE ID = @Sused;
						UPDATE {tabela} SET Redosled = @Moj + @Smer, VremeIzmene = GETDATE(), Bekap = 0 WHERE ID = @ID;
					END
					COMMIT;
					SELECT CASE WHEN @Moj IS NULL THEN 0 WHEN @Sused IS NULL THEN 2 ELSE 1 END;", connection);
				cmd.Parameters.Add("@ID", SqlDbType.Int).Value = id;
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				cmd.Parameters.Add("@Smer", SqlDbType.Int).Value = smer < 0 ? -1 : 1;
				int rez = Convert.ToInt32(cmd.ExecuteScalar());
				resp.Status = rez == 0 ? "Error" : "OK";
				resp.Message = rez == 0 ? "Red ne postoji." : rez == 2 ? (smer < 0 ? "Red je već prvi u listi." : "Red je već poslednji u listi.") : "Redosled je promenjen.";
			}
			catch (Exception ex)
			{
				resp.Message = ex.Message;
				Console.WriteLine($"Error {tabela}: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		public List<LoyaltyUputstvo> DajLoyaltyUputstva(int prodavnica)
		{
			var resp = new List<LoyaltyUputstvo>();
			try
			{
				connection.Open();
				SqlCommand cmd = new SqlCommand("SELECT * FROM LoyaltyUputstva WHERE Prodavnica = @Prodavnica ORDER BY Redosled, ID", connection);
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				using (SqlDataReader r = cmd.ExecuteReader())
				{
					while (r.Read())
						resp.Add(new LoyaltyUputstvo
						{
							Id = Convert.ToInt32(r["ID"]),
							Prodavnica = Convert.ToInt32(r["Prodavnica"]),
							Naslov = r["Naslov"].ToString(),
							Tekst = r["Tekst"].ToString(),
							Redosled = Convert.ToInt32(r["Redosled"]),
							Aktivan = Convert.ToBoolean(r["Aktivan"]),
							Korisnik = r["Korisnik"] == DBNull.Value ? "" : r["Korisnik"].ToString(),
							VremeUnosa = Convert.ToDateTime(r["VremeUnosa"]),
							VremeIzmene = r["VremeIzmene"] == DBNull.Value ? null : Convert.ToDateTime(r["VremeIzmene"])
						});
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error LoyaltyUputstva: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		// Novi odeljak (Id = 0, ide na kraj) ili izmena
		public Response SnimiLoyaltyUputstvo(LoyaltyUputstvo model)
		{
			Response resp = new Response { Status = "Error", Message = "" };
			if (model == null) { resp.Message = "Nisu poslati podaci o odeljku."; return resp; }
			string naslov = (model.Naslov ?? "").Trim();
			string tekst = (model.Tekst ?? "").Trim();
			if (naslov == "") { resp.Message = "Unesite naslov odeljka."; return resp; }
			if (naslov.Length > 100) { resp.Message = "Naslov može imati najviše 100 znakova."; return resp; }
			if (tekst == "") { resp.Message = "Unesite tekst odeljka."; return resp; }
			try
			{
				connection.Open();
				SqlCommand cmd;
				if (model.Id == 0)
					cmd = new SqlCommand(@"SET XACT_ABORT ON;
						BEGIN TRAN;
						DECLARE @Redosled int = ISNULL((SELECT MAX(Redosled) FROM LoyaltyUputstva WITH (UPDLOCK, HOLDLOCK) WHERE Prodavnica = @Prodavnica), 0) + 1;
						INSERT INTO LoyaltyUputstva (Prodavnica, Naslov, Tekst, Redosled, Aktivan, Korisnik, VremeUnosa, Bekap)
						VALUES (@Prodavnica, @Naslov, @Tekst, @Redosled, @Aktivan, @Korisnik, GETDATE(), 0);
						COMMIT;
						SELECT 1;", connection);
				else
				{
					cmd = new SqlCommand(@"UPDATE LoyaltyUputstva SET Naslov = @Naslov, Tekst = @Tekst, Aktivan = @Aktivan,
							Korisnik = @Korisnik, VremeIzmene = GETDATE(), Bekap = 0
						WHERE ID = @ID AND Prodavnica = @Prodavnica;
						SELECT @@ROWCOUNT;", connection);
					cmd.Parameters.Add("@ID", SqlDbType.Int).Value = model.Id;
				}
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = model.Prodavnica;
				cmd.Parameters.Add("@Naslov", SqlDbType.NVarChar, 100).Value = naslov;
				cmd.Parameters.Add("@Tekst", SqlDbType.NVarChar, -1).Value = tekst;
				cmd.Parameters.Add("@Aktivan", SqlDbType.Bit).Value = model.Aktivan;
				cmd.Parameters.Add("@Korisnik", SqlDbType.NVarChar, 50).Value = (object?)model.Korisnik ?? DBNull.Value;
				if (Convert.ToInt32(cmd.ExecuteScalar()) == 0)
				{
					resp.Message = "Odeljak ne postoji.";
					return resp;
				}
				resp.Status = "OK";
				resp.Message = "Odeljak je snimljen.";
			}
			catch (Exception ex)
			{
				resp.Message = ex.Message;
				Console.WriteLine($"Error LoyaltyUputstva: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		// Sve verzije saglasnosti (najnovija prva) sa brojem kupaca koji su pristali i statusom
		public List<LoyaltySaglasnost> DajLoyaltySaglasnosti(int prodavnica)
		{
			var resp = new List<LoyaltySaglasnost>();
			try
			{
				connection.Open();
				SqlCommand cmd = new SqlCommand(@"DECLARE @Vazeca int = (SELECT TOP 1 ID FROM LoyaltySaglasnosti
						WHERE Prodavnica = @Prodavnica AND VaziOd <= GETDATE() ORDER BY VaziOd DESC, ID DESC);
					SELECT s.*,
						(SELECT COUNT(*) FROM LoyaltyKupci k WHERE k.Prodavnica = s.Prodavnica AND k.SaglasnostVerzija = s.Verzija) AS BrojKupaca,
						CASE WHEN s.ID = @Vazeca THEN 'VAZECA' WHEN s.VaziOd > GETDATE() THEN 'BUDUCA' ELSE 'RANIJA' END AS Status
					FROM LoyaltySaglasnosti s
					WHERE s.Prodavnica = @Prodavnica
					ORDER BY s.VaziOd DESC, s.ID DESC", connection);
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				using (SqlDataReader r = cmd.ExecuteReader())
				{
					while (r.Read())
						resp.Add(new LoyaltySaglasnost
						{
							Id = Convert.ToInt32(r["ID"]),
							Prodavnica = Convert.ToInt32(r["Prodavnica"]),
							Verzija = r["Verzija"].ToString(),
							Naslov = r["Naslov"].ToString(),
							Tekst = r["Tekst"].ToString(),
							VaziOd = Convert.ToDateTime(r["VaziOd"]),
							Korisnik = r["Korisnik"] == DBNull.Value ? "" : r["Korisnik"].ToString(),
							VremeUnosa = Convert.ToDateTime(r["VremeUnosa"]),
							VremeIzmene = r["VremeIzmene"] == DBNull.Value ? null : Convert.ToDateTime(r["VremeIzmene"]),
							BrojKupaca = Convert.ToInt32(r["BrojKupaca"]),
							Status = r["Status"].ToString()
						});
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error LoyaltySaglasnosti: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		// Verzija koja vazi sada (na nju pristaje novi kupac). null = nijedna verzija jos ne vazi.
		public LoyaltySaglasnost? DajVazecuLoyaltySaglasnost(int prodavnica) =>
			DajLoyaltySaglasnosti(prodavnica).FirstOrDefault(s => s.Status == "VAZECA");

		// Nova verzija (Id = 0) ili izmena verzije na koju jos nijedan kupac nije pristao.
		// VaziOd: danas (ili prazno) = od sada; kasniji datum = od pocetka tog dana; ranije ne moze.
		public Response SnimiLoyaltySaglasnost(LoyaltySaglasnost model)
		{
			Response resp = new Response { Status = "Error", Message = "" };
			if (model == null) { resp.Message = "Nisu poslati podaci o saglasnosti."; return resp; }
			string verzija = (model.Verzija ?? "").Trim();
			string naslov = (model.Naslov ?? "").Trim();
			string tekst = (model.Tekst ?? "").Trim();
			if (verzija == "") { resp.Message = "Unesite oznaku verzije (npr. 1.1)."; return resp; }
			if (verzija.Length > 20) { resp.Message = "Oznaka verzije može imati najviše 20 znakova."; return resp; }
			if (naslov == "") { resp.Message = "Unesite naslov saglasnosti."; return resp; }
			if (naslov.Length > 200) { resp.Message = "Naslov može imati najviše 200 znakova."; return resp; }
			if (tekst == "") { resp.Message = "Unesite tekst saglasnosti."; return resp; }
			DateTime danas = DateTime.Today;
			bool odSada = false;
			DateTime vaziOd = model.VaziOd;

			SqlTransaction? tran = null;
			try
			{
				connection.Open();
				tran = connection.BeginTransaction(IsolationLevel.Serializable);

				DateTime? staroVaziOd = null;
				if (model.Id > 0)
				{
					SqlCommand cmdStara = new SqlCommand(@"SELECT s.Verzija, s.VaziOd,
							(SELECT COUNT(*) FROM LoyaltyKupci k WHERE k.Prodavnica = s.Prodavnica AND k.SaglasnostVerzija = s.Verzija) AS BrojKupaca
						FROM LoyaltySaglasnosti s WITH (UPDLOCK) WHERE s.ID = @ID AND s.Prodavnica = @Prodavnica", connection, tran);
					cmdStara.Parameters.Add("@ID", SqlDbType.Int).Value = model.Id;
					cmdStara.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = model.Prodavnica;
					int? brojKupaca = null;
					using (SqlDataReader r = cmdStara.ExecuteReader())
					{
						if (r.Read())
						{
							brojKupaca = Convert.ToInt32(r["BrojKupaca"]);
							staroVaziOd = Convert.ToDateTime(r["VaziOd"]);
						}
					}
					if (brojKupaca == null)
					{
						tran.Rollback();
						resp.Message = "Verzija saglasnosti ne postoji.";
						return resp;
					}
					if (brojKupaca > 0)
					{
						tran.Rollback();
						resp.Message = $"Na ovu verziju je pristalo kupaca: {brojKupaca}. Tekst ne može da se menja - napravite novu verziju.";
						return resp;
					}
				}

				// datum vazenja: isti kao do sada -> ostaje (i kada je vec poceo); danas ili prazno -> od sada;
				// kasniji datum -> od pocetka tog dana; raniji datum ne moze
				if (staroVaziOd.HasValue && model.VaziOd != default && model.VaziOd.Date == staroVaziOd.Value.Date)
					vaziOd = staroVaziOd.Value;
				else if (model.VaziOd == default || model.VaziOd.Date == danas)
					odSada = true;
				else if (model.VaziOd.Date < danas)
				{
					tran.Rollback();
					resp.Message = "Verzija ne može da važi od datuma u prošlosti.";
					return resp;
				}
				else
					vaziOd = model.VaziOd.Date;

				SqlCommand cmdDup = new SqlCommand("SELECT COUNT(*) FROM LoyaltySaglasnosti WHERE Prodavnica = @Prodavnica AND Verzija = @Verzija AND ID <> @ID", connection, tran);
				cmdDup.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = model.Prodavnica;
				cmdDup.Parameters.Add("@Verzija", SqlDbType.NVarChar, 20).Value = verzija;
				cmdDup.Parameters.Add("@ID", SqlDbType.Int).Value = model.Id;
				if (Convert.ToInt32(cmdDup.ExecuteScalar()) > 0)
				{
					tran.Rollback();
					resp.Message = $"Verzija {verzija} već postoji.";
					return resp;
				}

				SqlCommand cmd = model.Id == 0
					? new SqlCommand(@"INSERT INTO LoyaltySaglasnosti (Prodavnica, Verzija, Naslov, Tekst, VaziOd, Korisnik, VremeUnosa, Bekap)
						VALUES (@Prodavnica, @Verzija, @Naslov, @Tekst, CASE WHEN @OdSada = 1 THEN GETDATE() ELSE @VaziOd END, @Korisnik, GETDATE(), 0)", connection, tran)
					: new SqlCommand(@"UPDATE LoyaltySaglasnosti SET Verzija = @Verzija, Naslov = @Naslov, Tekst = @Tekst,
							VaziOd = CASE WHEN @OdSada = 1 THEN GETDATE() ELSE @VaziOd END, Korisnik = @Korisnik, VremeIzmene = GETDATE(), Bekap = 0
						WHERE ID = @ID", connection, tran);
				cmd.Parameters.Add("@ID", SqlDbType.Int).Value = model.Id;
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = model.Prodavnica;
				cmd.Parameters.Add("@Verzija", SqlDbType.NVarChar, 20).Value = verzija;
				cmd.Parameters.Add("@Naslov", SqlDbType.NVarChar, 200).Value = naslov;
				cmd.Parameters.Add("@Tekst", SqlDbType.NVarChar, -1).Value = tekst;
				cmd.Parameters.Add("@OdSada", SqlDbType.Bit).Value = odSada;
				cmd.Parameters.Add("@VaziOd", SqlDbType.DateTime).Value = odSada ? DateTime.Now : vaziOd;
				cmd.Parameters.Add("@Korisnik", SqlDbType.NVarChar, 50).Value = (object?)model.Korisnik ?? DBNull.Value;
				cmd.ExecuteNonQuery();

				tran.Commit();
				resp.Status = "OK";
				resp.Message = "Saglasnost je snimljena.";
			}
			catch (Exception ex)
			{
				try { tran?.Rollback(); } catch { }
				resp.Message = ex.Message;
				Console.WriteLine($"Error LoyaltySaglasnosti: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		// Brisanje verzije na koju nijedan kupac nije pristao
		public Response ObrisiLoyaltySaglasnost(int prodavnica, int id)
		{
			Response resp = new Response { Status = "Error", Message = "" };
			try
			{
				connection.Open();
				SqlCommand cmd = new SqlCommand(@"SET XACT_ABORT ON;
					BEGIN TRAN;
					DECLARE @Verzija nvarchar(20) = (SELECT Verzija FROM LoyaltySaglasnosti WITH (UPDLOCK) WHERE ID = @ID AND Prodavnica = @Prodavnica);
					DECLARE @Broj int = (SELECT COUNT(*) FROM LoyaltyKupci WHERE Prodavnica = @Prodavnica AND SaglasnostVerzija = @Verzija);
					IF @Verzija IS NOT NULL AND @Broj = 0 DELETE FROM LoyaltySaglasnosti WHERE ID = @ID;
					COMMIT;
					SELECT CASE WHEN @Verzija IS NULL THEN -1 ELSE @Broj END;", connection);
				cmd.Parameters.Add("@ID", SqlDbType.Int).Value = id;
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				int broj = Convert.ToInt32(cmd.ExecuteScalar());
				if (broj == -1) resp.Message = "Verzija saglasnosti ne postoji.";
				else if (broj > 0) resp.Message = $"Na ovu verziju je pristalo kupaca: {broj}. Ne može da se obriše.";
				else { resp.Status = "OK"; resp.Message = "Verzija saglasnosti je obrisana."; }
			}
			catch (Exception ex)
			{
				resp.Message = ex.Message;
				Console.WriteLine($"Error LoyaltySaglasnosti: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		// Popusti koje kasa jos nije preuzela (novi ili izmenjeni posle poslednjeg preuzimanja).
		// Salju se i iskljuceni popusti - kasa mora da zna da popust vise ne vazi.
		public List<ArtikalPopust> DajNovePopusteZaKasu(int prodavnica, int kasa)
		{
			List<ArtikalPopust> resp = new List<ArtikalPopust>();

			try
			{
				connection.Open();

				SqlCommand cmd = new SqlCommand(@"SELECT ap.Prodavnica, ap.SifraArtikla, ap.Cena, ap.Rabat, ap.ProdajnaCena,
						ap.Aktivacija, ap.Aktivan
					FROM ArtikliPopust ap
					WHERE ap.Prodavnica = @Prodavnica
					  AND NOT EXISTS (SELECT 1 FROM PreuzetiArtikliPopust p
						WHERE p.Prodavnica = ap.Prodavnica AND p.SifraArtikla = ap.SifraArtikla AND p.Kasa = @Kasa)
					ORDER BY ap.SifraArtikla", connection);
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa;

				using (SqlDataReader reader = cmd.ExecuteReader())
				{
					while (reader.Read())
					{
						resp.Add(new ArtikalPopust
						{
							Prodavnica = Convert.ToInt32(reader["Prodavnica"]),
							SifraArtikla = Convert.ToInt32(reader["SifraArtikla"]),
							Cena = reader["Cena"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["Cena"]),
							Rabat = reader["Rabat"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["Rabat"]),
							ProdajnaCena = reader["ProdajnaCena"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["ProdajnaCena"]),
							Aktivacija = reader["Aktivacija"] == DBNull.Value ? null : Convert.ToDateTime(reader["Aktivacija"]),
							Aktivan = Convert.ToBoolean(reader["Aktivan"])
						});
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error DajNovePopusteZaKasu: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		// Kasa potvrdjuje popuste koje je upisala u svoju bazu.
		// Potvrda se upisuje samo ako su poslate vrednosti iste kao trenutne u ArtikliPopust -
		// ako je popust u medjuvremenu izmenjen, potvrda se ne upisuje i kasa ga preuzima ponovo.
		public Response PotvrdaPopustaZaKasu(List<ArtikalPopust> popusti, int prodavnica, int kasa)
		{
			Response resp = new Response();
			resp.Status = "OK";
			resp.Message = "Popusti potvrdjeni";

			int potvrdjeno = 0;
			try
			{
				connection.Open();

				foreach (var ap in popusti)
				{
					SqlCommand cmd = new SqlCommand(@"SET XACT_ABORT ON;
						BEGIN TRAN;

						INSERT INTO PreuzetiArtikliPopust (Prodavnica, SifraArtikla, Kasa, VremePreuzimanja)
						SELECT ap.Prodavnica, ap.SifraArtikla, @Kasa, GETDATE()
						FROM ArtikliPopust ap WITH (UPDLOCK, HOLDLOCK)
						WHERE ap.Prodavnica = @Prodavnica AND ap.SifraArtikla = @SifraArtikla
						  AND ap.Cena = @Cena AND ap.Rabat = @Rabat AND ap.ProdajnaCena = @ProdajnaCena
						  AND ap.Aktivacija = @Aktivacija AND ap.Aktivan = @Aktivan
						  AND NOT EXISTS (SELECT 1 FROM PreuzetiArtikliPopust p
							WHERE p.Prodavnica = ap.Prodavnica AND p.SifraArtikla = ap.SifraArtikla AND p.Kasa = @Kasa);

						SELECT @@ROWCOUNT;
						COMMIT;", connection);
					cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
					cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa;
					cmd.Parameters.Add("@SifraArtikla", SqlDbType.Int).Value = ap.SifraArtikla;
					cmd.Parameters.Add(new SqlParameter("@Cena", SqlDbType.Decimal) { Precision = 10, Scale = 2, Value = ap.Cena });
					cmd.Parameters.Add(new SqlParameter("@Rabat", SqlDbType.Decimal) { Precision = 10, Scale = 2, Value = ap.Rabat });
					cmd.Parameters.Add(new SqlParameter("@ProdajnaCena", SqlDbType.Decimal) { Precision = 10, Scale = 2, Value = ap.ProdajnaCena });
					cmd.Parameters.Add("@Aktivacija", SqlDbType.DateTime).Value = (object?)ap.Aktivacija ?? DBNull.Value;
					cmd.Parameters.Add("@Aktivan", SqlDbType.Bit).Value = ap.Aktivan;

					potvrdjeno += Convert.ToInt32(cmd.ExecuteScalar());
				}
				resp.Message = "Potvrdjeno popusta: " + potvrdjeno;
			}
			catch (Exception ex)
			{
				resp.Status = "Error";
				resp.Message = ex.Message;
				Console.WriteLine($"Error PotvrdaPopustaZaKasu: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}
		#endregion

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
			// skript sa centrale nema vremensko ogranicenje i moze da zakljuca tabele
			Dijagnostika.Upisi("POSAO", "Skript sa centrale poceo: " + script.Name);
			var sat = System.Diagnostics.Stopwatch.StartNew();
			IzvrsiSkriptSaGO(script.Script, connection);
			await connection.CloseAsync();
			Dijagnostika.Upisi("POSAO", $"Skript sa centrale zavrsen za {sat.ElapsedMilliseconds} ms");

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
				finally
				{
					await connection.CloseAsync();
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
				reader.Close();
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

		// Novi kasir. Uspeh: Status OK, Message = sifra novog kasira (koristi je kontroler za bekap na server).
		// - upis se zavrsava pre citanja sifre (ranije ExecuteNonQueryAsync bez await-a: sifra se nekad
		//   nije nalazila, a zatvaranje veze je moglo da prekine sam upis)
		// - greska vraca Status Error (ranije je i posle greske vracan OK)
		// - lozinka mora biti jedinstvena u prodavnici: na kasi se kasir prijavljuje samo lozinkom
		public Response SnimiKasira(int prodavnica,string ime, string lozinka)
		{
			Response resp = new Response { Status = "OK", Message = "" };

			ime = (ime ?? "").Trim();
			lozinka = (lozinka ?? "").Trim();
			if (ime == "" || lozinka == "")
				return new Response { Status = "Error", Message = "Ime i lozinka kasira su obavezni." };
			if (ime.Length > 100)
				return new Response { Status = "Error", Message = "Ime kasira može imati najviše 100 znakova." };
			if (lozinka.Length > 20)
				return new Response { Status = "Error", Message = "Lozinka kasira može imati najviše 20 znakova." };

			try
			{
				connection.Open();

				using (var cmd = new SqlCommand("SELECT COUNT(*) FROM SifarnikKasira WHERE Ime = @Ime AND Prodavnica = @Prodavnica", connection))
				{
					cmd.Parameters.Add("@Ime", SqlDbType.NVarChar, 100).Value = ime;
					cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
					if (Convert.ToInt32(cmd.ExecuteScalar()) > 0)
						return new Response { Status = "Error", Message = "Kasir sa ovim imenom vec postoji." };
				}

				using (var cmd = new SqlCommand("SELECT COUNT(*) FROM SifarnikKasira WHERE Lozinka = @Lozinka AND Prodavnica = @Prodavnica", connection))
				{
					cmd.Parameters.Add("@Lozinka", SqlDbType.NVarChar, 20).Value = lozinka;
					cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
					if (Convert.ToInt32(cmd.ExecuteScalar()) > 0)
						return new Response { Status = "Error", Message = "Kasir sa ovom lozinkom vec postoji. Lozinka mora biti razlicita za svakog kasira." };
				}

				using (var cmd = new SqlCommand("INSERT INTO SifarnikKasira (Prodavnica, Ime, Lozinka, Bekap) VALUES(@Prodavnica, @Ime, @Lozinka, 0); " +
					"SELECT CAST(SCOPE_IDENTITY() AS int);", connection))
				{
					cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
					cmd.Parameters.Add("@Ime", SqlDbType.NVarChar, 100).Value = ime;
					cmd.Parameters.Add("@Lozinka", SqlDbType.NVarChar, 20).Value = lozinka;
					resp.Message = Convert.ToInt32(cmd.ExecuteScalar()).ToString();
				}
			}
			catch (Exception e)
			{
				Console.WriteLine(e.Message);
				LoggerFile.Log("Snimanje kasira greska: " + e.Message);
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		// Izmena lozinke postojeceg kasira (ime se ne menja). Uspeh: Status OK, Message = ime kasira (za bekap).
		// - lozinka mora ostati jedinstvena u prodavnici (osim samog kasira)
		// - Bekap = 0: nova lozinka ide i na server
		// - kasir se brise iz PreuzetiNoviKasiri, pa ga sve kase ponovo preuzimaju (kasa ga upisuje preko starog)
		public Response IzmeniLozinkuKasira(int prodavnica, int sifra, string lozinka)
		{
			lozinka = (lozinka ?? "").Trim();
			if (lozinka == "")
				return new Response { Status = "Error", Message = "Ime i lozinka kasira su obavezni." };
			if (lozinka.Length > 20)
				return new Response { Status = "Error", Message = "Lozinka kasira može imati najviše 20 znakova." };

			Response resp = new Response { Status = "OK", Message = "" };
			try
			{
				connection.Open();
				using var tran = connection.BeginTransaction();

				using (var cmd = new SqlCommand("SELECT Ime FROM SifarnikKasira WHERE Prodavnica = @Prodavnica AND Sifra = @Sifra", connection, tran))
				{
					cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
					cmd.Parameters.Add("@Sifra", SqlDbType.Int).Value = sifra;
					object? ime = cmd.ExecuteScalar();
					if (ime == null || ime == DBNull.Value)
						return new Response { Status = "Error", Message = "Kasir nije pronađen." };
					resp.Message = ime.ToString()!;
				}

				using (var cmd = new SqlCommand("SELECT COUNT(*) FROM SifarnikKasira WHERE Prodavnica = @Prodavnica AND Lozinka = @Lozinka AND Sifra <> @Sifra", connection, tran))
				{
					cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
					cmd.Parameters.Add("@Lozinka", SqlDbType.NVarChar, 20).Value = lozinka;
					cmd.Parameters.Add("@Sifra", SqlDbType.Int).Value = sifra;
					if (Convert.ToInt32(cmd.ExecuteScalar()) > 0)
						return new Response { Status = "Error", Message = "Kasir sa ovom lozinkom vec postoji. Lozinka mora biti razlicita za svakog kasira." };
				}

				using (var cmd = new SqlCommand("UPDATE SifarnikKasira SET Lozinka = @Lozinka, Bekap = 0 WHERE Prodavnica = @Prodavnica AND Sifra = @Sifra; " +
					"DELETE FROM PreuzetiNoviKasiri WHERE SifraKasira = @Sifra;", connection, tran))
				{
					cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
					cmd.Parameters.Add("@Lozinka", SqlDbType.NVarChar, 20).Value = lozinka;
					cmd.Parameters.Add("@Sifra", SqlDbType.Int).Value = sifra;
					cmd.ExecuteNonQuery();
				}

				tran.Commit();
			}
			catch (Exception e)
			{
				LoggerFile.Log("Izmena lozinke kasira greska: " + e.Message);
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}
			return resp;
		}

		// Kasiri koji jos nisu bekapovani na server (Bekap = 0), za ponovni pokusaj u DailyTaskService
		public List<Kasir> DajBekapKasire(int prodavnica)
		{
			List<Kasir> resp = new List<Kasir>();
			try
			{
				connection.Open();
				using var cmd = new SqlCommand("SELECT Prodavnica, Sifra, Ime, Lozinka FROM SifarnikKasira WHERE Prodavnica = @Prodavnica AND ISNULL(Bekap, 0) = 0", connection);
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				using var reader = cmd.ExecuteReader();
				while (reader.Read())
				{
					resp.Add(new Kasir
					{
						Prodavnica = Convert.ToInt32(reader["Prodavnica"]),
						Sifra = Convert.ToInt32(reader["Sifra"]),
						Ime = reader["Ime"].ToString(),
						Lozinka = reader["Lozinka"].ToString()
					});
				}
			}
			catch (Exception e)
			{
				LoggerFile.Log("DajBekapKasire greska: " + e.Message);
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
