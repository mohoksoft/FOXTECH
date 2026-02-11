using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Fox_API_MP.Controllers
{
	[Route("[controller]/api")]
	[ApiController]
	public class PingController : ControllerBase
	{
		public PingController() { }

		[HttpGet]
		[Route("ping")]
		public string Ping()
		{
			return "Fox API WEB server aktivan";
		}
	}
}
