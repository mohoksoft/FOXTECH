using Fox_API_MP_Local.Models;
using Fox_API_MP_Local.Responses;
using Fox_API_MP_Local.Utils;
using Newtonsoft.Json;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;

namespace Fox_API_MP_Local
{
	public class SocketManagerN2
	{
		private readonly ConcurrentDictionary<string, WebSocket> _sockets = new ConcurrentDictionary<string, WebSocket>();

		// WebSocket dozvoljava samo jedno slanje u isto vreme. Odgovor na PING, poruke kasi i broadcast
		// mogu da se poklope, pa svaki socket ima svoju bravu za slanje.
		private readonly ConcurrentDictionary<WebSocket, SemaphoreSlim> _sendLocks = new ConcurrentDictionary<WebSocket, SemaphoreSlim>();

		// Kasa salje PING svakih 5 s. Ako je na vezi vec stizao PING, pa ga nema ovoliko dugo, kasa je nestala i veza se
		// zatvara. Bez toga stare veze ostaju zauvek, a IIS na Windows 10/11 obradjuje najvise 10 zahteva istovremeno.
		// Klijenti koji nikad ne salju PING (program Prodavnica) se ne diraju.
		public static TimeSpan NajduzeBezPinga { get; set; } = TimeSpan.FromSeconds(60);

		// Kad se kasa ponovo poveze, nova veza uvek zamenjuje staru (ranije TryAdd nije upisivao novu vezu
		// dok stara jos postoji, pa server kasi nije slao poruke iako je bila povezana).
		public void AddSocket(string userId, WebSocket socket)
		{
			_sockets[userId] = socket;
		}

		// Brise upis samo ako je to i dalje ista veza - gasenje stare veze ne sme da obrise novu.
		private void RemoveSocketIfSame(string userId, WebSocket socket)
		{
			((ICollection<KeyValuePair<string, WebSocket>>)_sockets).Remove(new KeyValuePair<string, WebSocket>(userId, socket));

			// brava se ne Dispose-uje: neko slanje mozda bas ceka na nju (GC je cisti)
			_sendLocks.TryRemove(socket, out _);
		}

		private async Task SendToSocketAsync(WebSocket socket, ArraySegment<byte> segment)
		{
			var sl = _sendLocks.GetOrAdd(socket, _ => new SemaphoreSlim(1, 1));
			var sat = System.Diagnostics.Stopwatch.StartNew();
			// slanje nema vremensko ogranicenje: ako kasa nestane sa mreze, moze dugo da stoji
			using var alarm = new Timer(_ => Dijagnostika.UpisiProredjeno("wsslanje", "ALARM", "WebSocket slanje kasi stoji duze od 10 s (kasa verovatno vise nije na mrezi)"),
				null, 10000, Timeout.Infinite);
			await sl.WaitAsync();
			try
			{
				await socket.SendAsync(segment, WebSocketMessageType.Text, true, CancellationToken.None);
			}
			finally
			{
				sl.Release();
				if (sat.ElapsedMilliseconds > 3000)
					Dijagnostika.UpisiProredjeno("wssporo", "SPORO", $"WebSocket slanje trajalo {sat.ElapsedMilliseconds} ms");
			}
		}

		public WebSocket GetSocket(string userId)
		{
			return _sockets.Where(x => x.Key == userId).FirstOrDefault().Value;
		}

		public int GetNextSocketID()
		{
			if(_sockets.IsEmpty)
				return 1;	
			return _sockets.Count + 1;
		}	

		public void RemoveSocket(string userId)
		{
			_sockets.TryRemove(userId, out _);
		}

		public async Task<Response> SendMessageAsync(MessageWS paket)
		{
			Response resp = new Response();
			resp.Status = "OK";

			if (_sockets.TryGetValue(paket.Kasa.ToString()!, out WebSocket? socket))
			{
				if (socket!.State == WebSocketState.Open)
				{
					string msg = JsonConvert.SerializeObject(paket);
					var buffer = Encoding.UTF8.GetBytes(msg);
					var segment = new ArraySegment<byte>(buffer);

					await SendToSocketAsync(socket, segment);
					Console.WriteLine("Send: " + msg + " -> " + paket.Kasa.ToString()!.ToString());
				}
				else
				{
					resp.Status = "Error";
					resp.Message = "Websocket closed";
				}
			}
			else
			{
				resp.Status = "Socket out";
			}

			return resp;
		}

		public async Task HandleSocketAsync(WebSocket socket, string userId, Action? prekiniVezu = null)
		{
			var buffer = new byte[1024 * 4];
			AddSocket(userId, socket);
			var sat = System.Diagnostics.Stopwatch.StartNew();
			string razlog = "veza zatvorena";
			using var istek = new CancellationTokenSource();
			bool saljePing = false;
			Dijagnostika.UpisiProredjeno("wsveza|" + userId, "WEBSOCKET", $"Kasa {userId} povezana, ukupno veza {_sockets.Count}");

			try
			{
				while (socket.State == WebSocketState.Open)
				{
					var result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), istek.Token).WaitAsync(istek.Token);
					if (saljePing) istek.CancelAfter(NajduzeBezPinga);

					if (result.MessageType == WebSocketMessageType.Text)
					{
						var message = Encoding.UTF8.GetString(buffer, 0, result.Count);

						// nova poruka svaki put (ranije su ostajala polja iz prethodne poruke)
						MessageWS? paket = null;
						try
						{
							paket = JsonConvert.DeserializeObject<MessageWS>(message);
						}
						catch (Exception ex)
						{
							Console.WriteLine($"WebSocket: neispravna poruka od {userId}: {ex.Message}");
						}
						if (paket == null) continue;

						if (paket.MsgCode == "PING")
						{
							saljePing = true;
							istek.CancelAfter(NajduzeBezPinga);

							// provera veze sa kase: PONG se vraca direktno na istu vezu (ne zavisi od polja Kasa)
							var pong = new MessageWS { MsgCode = "PONG", Prodavnica = paket.Prodavnica, Kasa = paket.Kasa };
							var pongBytes = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(pong));
							await SendToSocketAsync(socket, new ArraySegment<byte>(pongBytes));
							continue;
						}

						Console.WriteLine($"Received message from {userId}: {message}");

						// Echo the message back to the client (or handle it differently)
						await SendMessageAsync(paket);
					}
					else if (result.MessageType == WebSocketMessageType.Close)
					{
						await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closing", CancellationToken.None);
						Console.WriteLine($"User {userId}: disconnected.");
						razlog = "kasa je uredno zatvorila vezu";
					}
				}
			}
			catch (Exception) when (istek.IsCancellationRequested)
			{
				razlog = $"nema PING-a {NajduzeBezPinga.TotalSeconds:F0} s, server je zatvorio mrtvu vezu";
				prekiniVezu?.Invoke();
			}
			catch (Exception ex)
			{
				Console.WriteLine($"WebSocket error ({userId}): {ex.Message}");
				razlog = "greska: " + ex.Message;
			}
			finally
			{
				RemoveSocketIfSame(userId, socket);
				socket.Dispose();
				Dijagnostika.UpisiProredjeno("wsprekid|" + userId, "WEBSOCKET", $"Kasa {userId} odvezana posle {sat.Elapsed.TotalMinutes:F1} min ({razlog}), ukupno veza {_sockets.Count}");
			}
		}

		public async Task BroadcastAsync(MessageWS paket)
		{
			string msg = JsonConvert.SerializeObject(paket);
			var buffer = Encoding.UTF8.GetBytes(msg);
			var segment = new ArraySegment<byte>(buffer);

			List<KeyValuePair<string, WebSocket>> closedSockets = new List<KeyValuePair<string, WebSocket>>();

			foreach (var kvp in _sockets)
			{
				var socket = kvp.Value;

				if (socket.State == WebSocketState.Open)
				{
					try
					{
						await SendToSocketAsync(socket, segment);
						Console.WriteLine($"Broadcast to {kvp.Key}: {msg}");
					}
					catch (Exception ex)
					{
						Console.WriteLine($"Broadcast error to {kvp.Key}: {ex.Message}");
						Dijagnostika.UpisiProredjeno("wsbroadcast|" + kvp.Key, "GRESKA", $"WebSocket poruka kasi {kvp.Key} nije poslata: {ex.Message}");
						closedSockets.Add(kvp); // označi za kasnije uklanjanje
					}
				}
				else
				{
					closedSockets.Add(kvp); // socket nije otvoren, ukloniti ga
				}
			}

			// očisti zatvorene sockete (samo ako u međuvremenu nije stigla nova veza za istu kasu)
			foreach (var kvp in closedSockets)
			{
				RemoveSocketIfSame(kvp.Key, kvp.Value);
			}
		}

	}

	public class MessageWS
	{
		public MessageWS()
		{
			Art = new Artikal();
			ArtPopis = new ArtikalPopis();
		}
		public short Prodavnica { get; set; }
		public short Kasa { get; set; }
		public string? Message { get; set; }
		public string? MsgCode { get; set; }
		public Artikal Art { get; set; }
		public ArtikalPopis? ArtPopis { get; set; }
	}
}
