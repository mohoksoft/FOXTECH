
using DotNetDBF;
using Fox_API_MP.Models;
using Microsoft.Data.SqlClient;
using Newtonsoft.Json;
using System.Data;
using System.Globalization;
using System.Text;

namespace Fox_API_MP.Utils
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



		public List<SetovanjaZaProdavnicu> DajSifarnikProdavnica()
		{
			List<SetovanjaZaProdavnicu> response = new List<SetovanjaZaProdavnicu>();
			try
			{
				connection.Open();
				using (SqlCommand command = new SqlCommand("SELECT * FROM SifarnikProdavnica ", connection))
				{

					using (SqlDataReader reader = command.ExecuteReader())
					{
						while (reader.Read())
						{
							SetovanjaZaProdavnicu prodavnica = new SetovanjaZaProdavnicu();
							prodavnica.Prodavnica = Convert.ToInt32(reader["Sifra"]);
							prodavnica.NazivProdavnice = reader["Naziv"].ToString();
							prodavnica.SifraVlasnika = Convert.ToInt32(reader["SifraVlasnika"]);
							prodavnica.NazivVlasnika = reader["NazivVlasnika"].ToString();
							prodavnica.IpAdresaWEBServera = reader["IPAdresaWEBServera"].ToString();
							prodavnica.Mesto = reader["Mesto"].ToString();
							prodavnica.Adresa = reader["Adresa"].ToString();
							prodavnica.Pib = reader["PIB"].ToString();
							prodavnica.MaticniBroj = reader["MaticniBroj"].ToString();
							prodavnica.NazivBaze = reader["NazivBaze"].ToString();

							response.Add(prodavnica);
						}
					}
				}
			}
			catch (SqlException ex)
			{
				Console.WriteLine($"Error fetching store list: {ex.Message}");
				//response[0].Naziv = ex.Message;
			}
			finally
			{
				connection.Close();
			}
			return response;
		}

		public List<Vlasnik> DajSifarnikVlasnika()
		{
			List<Vlasnik> response = new List<Vlasnik>();
			try
			{
				connection.Open();
				using (SqlCommand command = new SqlCommand("SELECT * FROM SifarnikVlasnika", connection))
				{

					using (SqlDataReader reader = command.ExecuteReader())
					{
						while (reader.Read())
						{
							Vlasnik vlasnik = new Vlasnik();
							vlasnik.Sifra = Convert.ToInt32(reader["Sifra"]);
							vlasnik.Naziv = reader["Naziv"].ToString();
							vlasnik.Adresa = reader["Adresa"].ToString();
							vlasnik.Mesto = reader["Mesto"].ToString();

							response.Add(vlasnik);
						}
					}
				}
			}
			catch (SqlException ex)
			{
				Console.WriteLine($"Error fetching store list: {ex.Message}");
				//response[0].Naziv = ex.Message;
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
					+ "@IPAdresaWEBServera,@Mesto,@Adresa,@PIB,@MaticniBroj)", connection);

				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = sets.Prodavnica;
				cmd.Parameters.Add("@NazivProdavnice", SqlDbType.NVarChar).Value = sets.NazivProdavnice;
				cmd.Parameters.Add("@Vlasnik", SqlDbType.Int).Value = sets.SifraVlasnika;
				cmd.Parameters.Add("@NazivVlasnika", SqlDbType.NVarChar).Value = sets.NazivVlasnika;
				cmd.Parameters.Add("@IPAdresaWEBServera", SqlDbType.NVarChar).Value = sets.IpAdresaWEBServera;
				cmd.Parameters.Add("@Mesto", SqlDbType.NVarChar).Value = sets.Mesto;
				cmd.Parameters.Add("@Adresa", SqlDbType.NVarChar).Value = sets.Adresa;
				cmd.Parameters.Add("@PIB", SqlDbType.NVarChar).Value = sets.Pib;
				cmd.Parameters.Add("@MaticniBroj", SqlDbType.NVarChar).Value = sets.MaticniBroj;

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

		public SetovanjaZaProdavnicu DajSetovanjaZaProdavnicu(int prodavnica)
		{
			SetovanjaZaProdavnicu resp = new SetovanjaZaProdavnicu();

			try
			{
				connection.Open();
				using (SqlCommand command = new SqlCommand("SELECT * From SifarnikProdavnica WHERE Sifra = " + prodavnica, connection))
				{
					using (SqlDataReader reader = command.ExecuteReader())
					{
						while (reader.Read())
						{
							resp.Prodavnica = Convert.ToInt32(reader["Sifra"]);
							resp.NazivProdavnice = reader["Naziv"].ToString();
							resp.SifraVlasnika = Convert.ToInt32(reader["SifraVlasnika"]);
							resp.NazivVlasnika = reader["NazivVlasnika"].ToString();
							resp.IpAdresaWEBServera = reader["IPAdresaWEBServera"].ToString();
							resp.Pib = reader["PIB"].ToString();
							resp.Mesto = reader["Mesto"].ToString();
							resp.Adresa = reader["Adresa"].ToString();
							resp.MaticniBroj = reader["MaticniBroj"].ToString();
							resp.NazivBaze = reader["NazivBaze"].ToString();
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
				Console.WriteLine($"Error fetching articles: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public List<Promet> DajPrometZaPeriod(int prodavnica, string datumod, string datumdo)
		{
			List<Promet> resp = new List<Promet>();

			try
			{
				connection.Open();
				using (SqlCommand command = new SqlCommand("SELECT fr.Prodavnica, fr.Kasa, SUM(CASE WHEN fr.Fiskalizovano = 1 THEN frs.Iznos ELSE 0 END) AS ZbirFiskalizovano," +
					"SUM(CASE WHEN fr.Fiskalizovano = 0 THEN frs.Iznos ELSE 0 END) AS ZbirNefiskalizovano," +
					"SUM(frs.Iznos) AS UkupnoNaKasi FROM [FOXTECH_MP].[dbo].[FiskalniRacun] fr " +
					"JOIN [FOXTECH_MP].[dbo].[FiskalniRacunStavke] frs ON fr.Prodavnica = frs.Prodavnica AND fr.Kasa = frs.Kasa AND fr.Broj = frs.Broj " +
					"WHERE fr.Datum BETWEEN '" + datumod + "' AND '" + datumdo + "' AND frs.Brisanje = 0 GROUP BY  " +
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
				Console.WriteLine($"Error fetching articles: {ex.Message}");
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
				Console.WriteLine($"Error fetching articles: {ex.Message}");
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
				Console.WriteLine($"Error fetching articles: {ex.Message}");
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
						+ "@ReferentniDokument,@ReferentnoVreme,@VrstaIdentifikacije,@Identifikacija,@VremeFiskalizacije,@Fiskalizovano)", connection);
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

		// Baze (Initial Catalog) u kojima je kolona IzvorRabata vec proverena/dodata.
		static readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> izvorRabataProveren = new();

		// Tabela stavki u centrali dobija kolonu IzvorRabata (kao lokalno), ako je nema.
		// Vraca da li kolona postoji (ako dodavanje ne uspe, npr. zbog prava, stavke se i dalje upisuju bez nje).
		// Ocekuje otvorenu konekciju.
		bool ObezbediKolonuIzvorRabata()
		{
			string baza = connection.Database;
			if (izvorRabataProveren.TryGetValue(baza, out bool postoji))
				return postoji;

			try
			{
				using (SqlCommand cmd = new SqlCommand(
					"IF COL_LENGTH('dbo.FiskalniRacunStavke', 'IzvorRabata') IS NULL "
					+ "ALTER TABLE dbo.FiskalniRacunStavke ADD IzvorRabata NVARCHAR(20) NOT NULL "
					+ "CONSTRAINT DF_FiskalniRacunStavke_IzvorRabata DEFAULT N'Bez popusta'", connection))
				{
					cmd.ExecuteNonQuery();
				}
			}
			catch (SqlException)
			{
			}
			postoji = KolonaPostoji("IzvorRabata");
			if (postoji)
				izvorRabataProveren[baza] = true;
			return postoji;
		}

		// Ocekuje otvorenu konekciju.
		bool KolonaPostoji(string kolona)
		{
			using (SqlCommand cmd = new SqlCommand("SELECT COL_LENGTH('dbo.FiskalniRacunStavke', @Kolona)", connection))
			{
				cmd.Parameters.Add("@Kolona", SqlDbType.NVarChar, 128).Value = kolona;
				return cmd.ExecuteScalar() is not (null or DBNull);
			}
		}

		static string IzvorRabataZaUpis(string? izvor)
		{
			if (string.IsNullOrWhiteSpace(izvor))
				return "Bez popusta";
			izvor = izvor.Trim();
			return izvor.Length > 20 ? izvor.Substring(0, 20) : izvor;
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
				// IzvorRabata se upisuje samo ako ga je posiljalac poslao (nova kasa) i kolona postoji u bazi.
				// Starija kasa ga ne salje: upisuje se sve ostalo, a IzvorRabata ostaje kakav je
				// (novi red dobija podrazumevano 'Bez popusta', postojeci zadrzava svoj).
				bool imaIzvorRabata = ObezbediKolonuIzvorRabata() && !string.IsNullOrWhiteSpace(stavka.IzvorRabata);

				SqlCommand cmd = new SqlCommand("SELECT * FROM FiskalniRacunStavke WHERE Prodavnica = "
					+ stavka.Prodavnica + " AND Kasa = " + stavka.Kasa + " AND Broj = " + stavka.Broj + " AND SifraArtikla = "
					+ stavka.SifraArtikla + " AND RBR = " + stavka.RBR, connection);
				reader = cmd.ExecuteReader();

				if (reader.HasRows)
				{
					reader.Close();
					cmd = new SqlCommand("UPDATE FiskalniRacunStavke SET Kolicina = @Kolicina, Iznos = @Iznos, Rabat = @Rabat, Cena = @Cena, ProdajnaCena = @ProdajnaCena, "
						+ "Brisanje = @Brisanje" + (imaIzvorRabata ? ", IzvorRabata = @IzvorRabata" : "") + " WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa AND Broj = @Broj AND SifraArtikla = @SifraArtikla AND RBR = @RBR", connection);
					cmd.Parameters.Add("@IzvorRabata", SqlDbType.NVarChar, 20).Value = IzvorRabataZaUpis(stavka.IzvorRabata);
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
					//cmd = new SqlCommand("INSERT INTO FiskalniRacunStavkeTmp VALUES(@Prodavnica,@Kasa,@Broj,@Rbr,@SifraArtikla,@NazivArtikla,@JedinicaMere,"
					//	+ "@PDVTarifa,@Kolicina,@Rabat,@Cena,@ProdajnaCena,@Iznos,@VremeUnosa,@Brisanje)", connection);
					//cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = stavka.Prodavnica;
					//cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = stavka.Kasa;
					//cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = stavka.Broj;
					//cmd.Parameters.Add("@Rbr", SqlDbType.Int).Value = stavka.RBR;
					//cmd.Parameters.Add("@SifraArtikla", SqlDbType.Int).Value = stavka.SifraArtikla;
					//cmd.Parameters.Add("@NazivArtikla", SqlDbType.NVarChar).Value = stavka.NazivArtikla;
					//cmd.Parameters.Add("@JedinicaMere", SqlDbType.NVarChar).Value = stavka.JedinicaMere;
					//cmd.Parameters.Add("@PDVTarifa", SqlDbType.Int).Value = stavka.PDVTarifa;
					//cmd.Parameters.Add("@Kolicina", SqlDbType.Decimal).Value = stavka.Kolicina;
					//cmd.Parameters.Add("@Rabat", SqlDbType.Decimal).Value = stavka.Rabat;
					//cmd.Parameters.Add("@Cena", SqlDbType.Decimal).Value = stavka.Cena;
					//cmd.Parameters.Add("@ProdajnaCena", SqlDbType.Decimal).Value = stavka.ProdajnaCena;
					//cmd.Parameters.Add("@Iznos", SqlDbType.Decimal).Value = stavka.Iznos;
					//cmd.Parameters.Add("@VremeUnosa", SqlDbType.DateTime).Value = stavka.VremeUnosa;
					//cmd.Parameters.Add("@Brisanje", SqlDbType.Bit).Value = stavka.Brisanje;
					//cmd.ExecuteNonQuery();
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

					reader.Close();
					bool imaBekap = KolonaPostoji("Bekap");

					cmd = new SqlCommand("INSERT INTO FiskalniRacunStavke (Prodavnica, Kasa, Broj, RBR, SifraArtikla, NazivArtikla, JedinicaMere, "
						+ "PDVTarifa, Cena, Kolicina, Rabat, ProdajnaCena, Iznos, VremeUnosa, Brisanje"
						+ (imaIzvorRabata ? ", IzvorRabata" : "") + (imaBekap ? ", Bekap" : "") + ") "
						+ "VALUES(@Prodavnica,@Kasa,@Broj,@Rbr,@SifraArtikla,@NazivArtikla,@JedinicaMere,"
						+ "@PDVTarifa,@Cena,@Kolicina,@Rabat,@ProdajnaCena,@Iznos,@VremeUnosa,@Brisanje"
						+ (imaIzvorRabata ? ",@IzvorRabata" : "") + (imaBekap ? ",0" : "") + ")", connection);
					cmd.Parameters.Add("@IzvorRabata", SqlDbType.NVarChar, 20).Value = IzvorRabataZaUpis(stavka.IzvorRabata);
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
						+ "@PDVTarifa,@Kolicina,@Rabat,@Cena,@ProdajnaCena,@Iznos,@VremeUnosa,@Brisanje)", connection);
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
							+ "@ReferentniDokument,@ReferentnoVreme,@VrstaIdentifikacije,@Identifikacija,@VremeFiskalizacije,@Fiskalizovano,@Kasir)", connection);
					cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = zaglavlje.Prodavnica;
					cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = zaglavlje.Kasa;
					cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = zaglavlje.Broj;
					cmd.Parameters.Add("@Datum", SqlDbType.Date).Value = ParseDatum(zaglavlje.Datum!);
					cmd.Parameters.Add("@VrstaRacuna", SqlDbType.Int).Value = zaglavlje.VrstaRacuna;
					cmd.Parameters.Add("@Transakcija", SqlDbType.Int).Value = zaglavlje.Transakcija;
					cmd.Parameters.Add("@ReferentniDokument", SqlDbType.NVarChar).Value = zaglavlje.ReferentniDokument;
					cmd.Parameters.Add("@ReferentnoVreme", SqlDbType.NVarChar).Value = zaglavlje.ReferentnoVreme;
					cmd.Parameters.Add("@VrstaIdentifikacije", SqlDbType.Int).Value = zaglavlje.VrstaIdentifikacije;
					cmd.Parameters.Add("@Identifikacija", SqlDbType.NVarChar).Value = zaglavlje.Identifikacija;
					cmd.Parameters.Add("@VremeFiskalizacije", SqlDbType.DateTime).Value = zaglavlje.VremeFiskalizacije;
					cmd.Parameters.Add("@Fiskalizovano", SqlDbType.Bit).Value = zaglavlje.Fiskalizovano;
					cmd.Parameters.Add("@Kasir", SqlDbType.Int).Value = zaglavlje.Kasir;
					cmd.ExecuteNonQuery();

					connection.Close();
					//foreach (var s in zaglavlje.Stavke)
					//{
					//	SnimiFRStavkuBekap(s);
					//}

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

		private DateTime ParseDatum(string input)
		{
			string[] formats =
			{
		"dd.MM.yyyy",
		"MM.dd.yyyy",
		"yyyy-MM-dd",
		"dd-MM-yyyy",
		"dd/MM/yyyy"
	};

			if (DateTime.TryParseExact(
				input,
				formats,
				CultureInfo.InvariantCulture,
				DateTimeStyles.None,
				out DateTime result))
			{
				return result.Date;
			}

			throw new Exception($"Neispravan format datuma: {input}");
		}

		public Response SnimiVrstuPlacanja(int prodavnica, int kasa, int broj, int vrstaplacanja, float iznos,string datum)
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
					cmd = new SqlCommand("DELETE FROM FiskalniRacunVrstePlacanja WHERE Prodavnica = " + prodavnica
					+ " AND Kasa = " + kasa + " AND Broj = " + broj + " AND VrstaPlacanja = " + vrstaplacanja, connection);
					cmd.ExecuteNonQuery();
				}

				cmd = new SqlCommand("INSERT INTO FiskalniRacunVrstePlacanja VALUES(@Prodavnica,@Kasa,@Broj,@VrstaPlacanja,@Iznos,@Datum)", connection);
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				cmd.Parameters.Add("@Kasa", SqlDbType.Int).Value = kasa;
				cmd.Parameters.Add("@Broj", SqlDbType.Int).Value = broj;
				cmd.Parameters.Add("@VrstaPlacanja", SqlDbType.Int).Value = vrstaplacanja;
				cmd.Parameters.Add("@Iznos", SqlDbType.Decimal).Value = iznos;
				cmd.Parameters.Add("@Datum", SqlDbType.DateTime).Value = Convert.ToDateTime(datum);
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
        Iznos, Datum
    )
    VALUES (
        source.Prodavnica, source.Kasa, source.Broj, source.VrstaPlacanja,
        source.Iznos, source.Datum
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
				Console.WriteLine($"Error fetching articles: {ex.Message}");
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
					+ "@JM,@TipPoreskeStope,@Pasivan)", connection);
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

				SqlCommand lagerCmd = new SqlCommand("INSERT INTO Lager (Prodavnica, SifraArtikla, BarCod, Cena, Zaliha, Popust, PopustAktivan) "
																+ "VALUES (@Prodavnica, @SifraArtikla, @BarCod, @Cena, @Zaliha, @Popust, @PAktivan)", connection);

				lagerCmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = art.Prodavnica;

				lagerCmd.Parameters.Add("@SifraArtikla", SqlDbType.Int).Value = art.Sifra;

				lagerCmd.Parameters.Add("@BarCod", SqlDbType.NVarChar).Value = art.BarCod;

				lagerCmd.Parameters.Add("@Cena", SqlDbType.Float).Value = art.Cena;

				lagerCmd.Parameters.Add("@Zaliha", SqlDbType.Float).Value = art.Zaliha;

				lagerCmd.Parameters.Add("@Popust", SqlDbType.Decimal).Value = art.Popust;

				lagerCmd.Parameters.Add("@PAktivan", SqlDbType.Bit).Value = art.PopustAktivan;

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

				SqlCommand lagerCmd = new SqlCommand("UPDATE Lager SET Cena = @Cena, Zaliha = @Zaliha,@BarCod = @BarCod WHERE SifraArtikla = @Sifra"
					+ " AND Prodavnica = @Prodavnica", connection);

				lagerCmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = art.Prodavnica;

				lagerCmd.Parameters.Add("@Sifra", SqlDbType.Int).Value = art.Sifra;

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

		public List<Artikal> DajArtikle(int prodavnica)
		{
			List<Artikal> resp = new List<Artikal>();

			try
			{
				connection.Open();
				using (SqlCommand command = new SqlCommand("SELECT dbo.SifarnikArtikli.*, dbo.Lager.Cena,dbo.Lager.Zaliha, dbo.Lager.Prodavnica FROM dbo.Lager INNER JOIN "
					+ "dbo.SifarnikArtikli ON dbo.Lager.SifraArtikla = dbo.SifarnikArtikli.Sifra WHERE (dbo.Lager.Prodavnica = "
					+ prodavnica + ") AND (ISNUMERIC(dbo.Lager.Cena) = 1) order by sifra desc", connection))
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
				if(prodavnica == 0)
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
				Console.WriteLine($"Error fetching articles: {ex.Message}");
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
				Console.WriteLine($"Error fetching articles: {ex.Message}");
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
				Console.WriteLine($"Error fetching articles: {ex.Message}");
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
				Console.WriteLine($"Error fetching articles: {ex.Message}");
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
				Console.WriteLine($"Error fetching articles: {ex.Message}");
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
				Console.WriteLine($"Error fetching articles: {ex.Message}");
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
				Console.WriteLine($"Error fetching articles: {ex.Message}");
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
				Console.WriteLine($"Error fetching articles: {ex.Message}");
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
				Console.WriteLine($"Error fetching articles: {ex.Message}");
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
					"KolicinaUlaz,Lokacija,Vreme,Prodavnica) VALUES(@Broj,@Datum,@SifraArtikla,@NazivArtikla,@NazivKineski,@Cena," +
					"@KolicinaZaStampu,@KolicinaUlaz,@Lokacija,@Vreme,@Prodavnica)", connection);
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
				Console.WriteLine($"Error fetching article: {ex.Message}");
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
									VremeUnosa = Convert.ToDateTime(reader2["VremeUnosa"]).ToString("HH:mm"),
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
				Console.WriteLine($"Error fetching articles: {ex.Message}");
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}

		public Response SetujBekapFracun(int broj)
		{
			Response resp = new Response();
			resp.Status = "OK";
			resp.Message = "Fiskalni racun bekapovan";

			try
			{
				connection.Open();

				SqlCommand cmd = new SqlCommand("UPDATE FiskalniRacun SET Bekap = 'true' WHERE Broj = " + broj, connection);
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
				using (SqlCommand command = new SqlCommand("SELECT dbo.SifarnikArtikli.*, dbo.Lager.Cena,dbo.Lager.Zaliha, dbo.Lager.Prodavnica FROM dbo.Lager INNER JOIN "
					+ "dbo.SifarnikArtikli ON dbo.Lager.SifraArtikla = dbo.SifarnikArtikli.Sifra WHERE (dbo.Lager.Prodavnica = " + prodavnica
					+ " AND Bekap = 'false')", connection))
				{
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
								Zaliha = Convert.ToDecimal(reader["Zaliha"]),
								Pasivan = Convert.ToBoolean(reader["Pasivan"])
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

		public Response SetujBekapVrstaPlacanja(int prodavnica, int broj)
		{
			Response resp = new Response();
			resp.Status = "OK";
			resp.Message = "Fiskalni racun bekapovan";

			try
			{
				connection.Open();

				SqlCommand cmd = new SqlCommand("UPDATE FiskalniRacunVrstePlacanja SET Bekap = 'true' WHERE Broj = " + broj + " AND Prodavnica = " + prodavnica, connection);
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
					cmd.Parameters.Add("@Cena",SqlDbType.Float).Value = art.Cena;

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

		public Response DodajStavkuPopisa(ArtikalPopis art,bool serverskovreme)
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

		public List<PrometZaKnjigovodju> DnevniPrometZaKnjigovodju(string datum)
		{
			List<PrometZaKnjigovodju> resp = new List<PrometZaKnjigovodju>();

			try
			{
				connection.Open();
				using (SqlCommand command = new SqlCommand("SELECT dbo.FiskalniRacun.Datum, dbo.FiskalniRacun.Kasa, dbo.FiskalniRacunStavke.SifraArtikla, " +
					"dbo.Lager.BarCod, dbo.FiskalniRacunStavke.NazivArtikla, dbo.FiskalniRacunStavke.Kolicina, " +
					"dbo.FiskalniRacunStavke.ProdajnaCena FROM dbo.FiskalniRacun INNER JOIN dbo.FiskalniRacunStavke ON dbo.FiskalniRacun.Prodavnica = " +
					"dbo.FiskalniRacunStavke.Prodavnica AND dbo.FiskalniRacun.Kasa = dbo.FiskalniRacunStavke.Kasa AND dbo.FiskalniRacun.Broj = " +
					"dbo.FiskalniRacunStavke.Broj INNER JOIN dbo.Lager ON dbo.FiskalniRacunStavke.Prodavnica = dbo.Lager.Prodavnica AND " +
					"dbo.FiskalniRacunStavke.SifraArtikla = dbo.Lager.SifraArtikla WHERE(dbo.FiskalniRacun.Datum = '" + Globals.ParseDatumString(datum) + "') AND(dbo.FiskalniRacunStavke.Brisanje = 0) " +
					"ORDER BY dbo.FiskalniRacun.Kasa, dbo.FiskalniRacunStavke.NazivArtikla; ", connection))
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

		public async Task ExportToDbf(string fileName)
		{
			await connection.OpenAsync();

			string sql = @"SELECT * FROM Lager ORDER BY SifraArt";

			var cmd = new SqlCommand(sql, connection);

			using var reader = await cmd.ExecuteReaderAsync();

			using var fs = File.Create(fileName);

			var writer = new DBFWriter(fs);

			writer.Fields = new DBFField[]
			{
				new DBFField("PRODAVNICA", NativeDbType.Numeric, 10, 0),
				new DBFField("SIFRAART", NativeDbType.Numeric, 10, 0),
				new DBFField("BARCOD", NativeDbType.Char, 50, 0),
				new DBFField("ZALIHA", NativeDbType.Numeric, 10, 2),
				new DBFField("CENA", NativeDbType.Numeric, 10, 2)
			};

			while (await reader.ReadAsync())
			{
				writer.WriteRecord(new object[]
				{
			reader["Prodavnica"] == DBNull.Value
				? 0
				: Convert.ToInt32(reader["Prodavnica"]),

			reader["SifraArtikla"] == DBNull.Value
				? 0
				: Convert.ToInt32(reader["SifraArtikla"]),

			reader["BarCod"] == DBNull.Value
				? ""
				: reader["BarCod"].ToString()!,

			reader["Zaliha"] == DBNull.Value
				? 0m
				: Convert.ToDecimal(reader["Zaliha"]),

			reader["Cena"] == DBNull.Value
				? 0m
				: Convert.ToDecimal(reader["Cena"])
				});
			}

			writer.Write(fs);

			await connection.CloseAsync();
		}

		public async Task<string> ExportLagerToTxt(string filePath)
		{
			await connection.OpenAsync();

			string sql = @"SELECT dbo.SifarnikArtikli.Sifra, dbo.SifarnikArtikli.NazivSrpski, dbo.SifarnikArtikli.JedinicaMere, dbo.SifarnikArtikli.TipPoreskeStope, 
							dbo.Lager.Zaliha, dbo.Lager.Cena FROM dbo.Lager INNER JOIN dbo.SifarnikArtikli ON dbo.Lager.SifraArtikla = dbo.SifarnikArtikli.Sifra";

			using var cmd = new SqlCommand(sql, connection);
			using var reader = await cmd.ExecuteReaderAsync();

			using var writer = new StreamWriter(
				filePath,
				false,
				Encoding.ASCII);

			while (await reader.ReadAsync())
			{
				string line = string.Join(";",
					reader["Sifra"]?.ToString() ?? "",
					reader["NazivSrpski"]?.ToString() ?? "",
					reader["JedinicaMere"]?.ToString() ?? "",
					Convert.ToInt32(reader["TipPoreskeStope"]).ToString("0", CultureInfo.InvariantCulture),
					Convert.ToDecimal(reader["Zaliha"]).ToString("0.00", CultureInfo.InvariantCulture),
					Convert.ToDecimal(reader["Cena"]).ToString("0.00", CultureInfo.InvariantCulture)
				);

				await writer.WriteLineAsync(line);
			}

			return filePath;
		}

		public async Task<string> IzvrsiAiUpitAsync(string sqlUpit)
		{
			string ociscenUpit = sqlUpit.Trim();

			if (ProveriNedozvoljeneKomande(ociscenUpit))
			{
				throw new InvalidOperationException("Upit sadrži nedozvoljene komande za izmenu podataka (DML/DDL).");
			}

			DataTable dataTable = new DataTable();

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

			string json = JsonConvert.SerializeObject(dataTable, Formatting.Indented);

			return json;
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

		public Response SnimiKasira(int prodavnica,int sifra, string ime, string lozinka)
		{
			// Kasir se identifikuje po (Prodavnica, Sifra) iz lokalne baze prodavnice: postojeci se azurira, novi upisuje.
			// Tako ponovljeno slanje (bekap koji ranije nije uspeo) ne vraca gresku.
			// Upis se zavrsava pre odgovora (ranije ExecuteNonQueryAsync bez await-a) i veza se zatvara.
			Response resp = new Response();
			resp.Status = "OK";
			resp.Message = "Kasir uspesno snimljen";

			try
			{
				connection.Open();

				using var cmd = new SqlCommand(@"
IF EXISTS (SELECT 1 FROM SifarnikKasira WHERE Prodavnica = @Prodavnica AND Sifra = @Sifra)
    UPDATE SifarnikKasira SET Ime = @Ime, Lozinka = @Lozinka WHERE Prodavnica = @Prodavnica AND Sifra = @Sifra
ELSE
    INSERT INTO SifarnikKasira (Prodavnica, Sifra, Ime, Lozinka) VALUES (@Prodavnica, @Sifra, @Ime, @Lozinka)", connection);
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				cmd.Parameters.Add("@Sifra", SqlDbType.Int).Value = sifra;
				cmd.Parameters.Add("@Ime", SqlDbType.NVarChar, 100).Value = ime ?? "";
				cmd.Parameters.Add("@Lozinka", SqlDbType.NVarChar, 20).Value = lozinka ?? "";
				cmd.ExecuteNonQuery();
			}
			catch (Exception e)
			{
				Console.WriteLine(e.Message);
				resp.Status = "Error";
				resp.Message = e.Message;
			}
			finally
			{
				connection.Close();
			}

			return resp;
		}
	}
}
