using Fox_API_MP_Local.Models;
using Fox_API_MP_Local.Responses;
using Fox_API_MP_Local.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace Fox_API_MP_Local.Controllers
{
	[Route("[controller]/api")]
	[ApiController]
	public class SyncController : ControllerBase
	{
		//private readonly SyncService _sync;

		//public SyncController(SyncService sync)
		//{
		//	_sync = sync;
		//}

		//[HttpGet("novi-artikli/{iduredjaja}")]
		//public async Task<List<Artikal>> DajNoveArtikle(int iduredjaja, [FromQuery] string connectionId)
		//{
		//	return await _sync.DajNoveArtikleSaProgresom(0, iduredjaja, connectionId);
		//}
		private readonly IHubContext<SyncHub> _hub;

		public SyncController(IHubContext<SyncHub> hub)
		{
			_hub = hub;
		}

		[HttpGet("novi-artikli/{iduredjaja}")]
		public async Task<List<Artikal>> DajNoveArtikle(int iduredjaja)
		{
			var result = new List<Artikal>();
			int current = 0;
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			int total = await dbtool.DajBrojNovihArtikalaZaKasu(iduredjaja);
			
			await foreach (var artikal in dbtool.DajNoveArtikleStream(0, iduredjaja))
			{
				result.Add(artikal);
				current++;

				// šaljemo progres NA SVAKIH N komada
				if (current % 10 == 0)
				{
					double percent = total == 0 ? 1 : (double)current / total;
					await _hub.Clients.All.SendAsync("SyncProgress", percent, percent.ToString("##0.00000"));
				}
			}

			await _hub.Clients.All.SendAsync("SyncCompleted", current, "Gotovo");

			return result;
		}
	}
}
