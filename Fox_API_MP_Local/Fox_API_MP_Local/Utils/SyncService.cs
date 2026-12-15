using Fox_API_MP_Local.Models;
using Microsoft.AspNetCore.SignalR;

namespace Fox_API_MP_Local.Utils
{
	public class SyncService
	{
		private readonly IHubContext<SyncHub> _hub;
		private readonly DBTool _db;

		public SyncService(IHubContext<SyncHub> hub)
		{
			_hub = hub;
			_db = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
		}

		public async Task<List<Artikal>> DajNoveArtikleSaProgresom(int prodavnica, int kasa, string connectionId)
		{
			var result = new List<Artikal>();
			int count = 0;

			await foreach (var artikal in _db.DajNoveArtikleStream(prodavnica, kasa))
			{
				result.Add(artikal);
				count++;

				// šaljemo progres NA SVAKIH N komada
				if (count % 10 == 0)
				{
					await _hub.Clients.Client(connectionId)
						.SendAsync("SyncProgress", count);
				}
			}

			await _hub.Clients.Client(connectionId)
				.SendAsync("SyncCompleted", count);

			return result;
		}
	}

}
