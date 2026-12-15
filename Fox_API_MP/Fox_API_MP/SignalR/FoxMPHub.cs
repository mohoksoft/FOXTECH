using Microsoft.AspNetCore.SignalR;


namespace Fox_API_MP.SignalR
{
	public class FoxMPHub:Hub
	{
		public async Task JoinDatabase(string nazivBaze)
		{
			await Groups.AddToGroupAsync(Context.ConnectionId, nazivBaze);
		}
	}
}
