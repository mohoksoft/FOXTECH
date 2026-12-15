using Fox_API_MP_Local.Models;
using Fox_API_MP_Local.Responses;
using Newtonsoft.Json;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;

namespace Fox_API_MP_Local
{
	public class SocketManagerN2
	{
		private readonly ConcurrentDictionary<string, WebSocket> _sockets = new ConcurrentDictionary<string, WebSocket>();

		public void AddSocket(string userId, WebSocket socket)
		{
			_sockets.TryAdd(userId, socket);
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

					await socket.SendAsync(segment, WebSocketMessageType.Text, true, CancellationToken.None);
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

		public async Task HandleSocketAsync(WebSocket socket, string userId)
		{
			var buffer = new byte[1024 * 4];
			_sockets.TryAdd(userId, socket);
			MessageWS paket = new MessageWS();

			try
			{
				while (socket.State == WebSocketState.Open)
				{
					var result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);

					if (result.MessageType == WebSocketMessageType.Text)
					{
						var message = Encoding.UTF8.GetString(buffer, 0, result.Count);
						JsonConvert.PopulateObject(message, paket);
						Console.WriteLine($"Received message from {userId}: {message}");

						// Echo the message back to the client (or handle it differently)
						await SendMessageAsync(paket);
					}
					else if (result.MessageType == WebSocketMessageType.Close)
					{
						await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closing", CancellationToken.None);
						RemoveSocket(userId);
						Console.WriteLine($"User {userId}: disconnected.");
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"WebSocket error: {ex.Message}");
			}
			finally
			{
				_sockets.TryRemove(userId, out _);
				socket.Dispose();
			}
		}

		public async Task BroadcastAsync(MessageWS paket)
		{
			string msg = JsonConvert.SerializeObject(paket);
			var buffer = Encoding.UTF8.GetBytes(msg);
			var segment = new ArraySegment<byte>(buffer);

			List<string> closedSockets = new List<string>();

			foreach (var kvp in _sockets)
			{
				var socket = kvp.Value;

				if (socket.State == WebSocketState.Open)
				{
					try
					{
						await socket.SendAsync(segment, WebSocketMessageType.Text, true, CancellationToken.None);
						Console.WriteLine($"Broadcast to {kvp.Key}: {msg}");
					}
					catch (Exception ex)
					{
						Console.WriteLine($"Broadcast error to {kvp.Key}: {ex.Message}");
						closedSockets.Add(kvp.Key); // označi za kasnije uklanjanje
					}
				}
				else
				{
					closedSockets.Add(kvp.Key); // socket nije otvoren, ukloniti ga
				}
			}

			// očisti zatvorene sockete
			foreach (var userId in closedSockets)
			{
				_sockets.TryRemove(userId, out _);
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
