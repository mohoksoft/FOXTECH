using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace Fox_API_MP.Utils
{
	// Slanje mejla (kod za potvrdu u aplikaciji za telefon) preko naloga iz appsettings.json, sekcija Email
	// (isti nalog kao u API-ju prodavnice: Host, Port, User, Password, From)
	public class LoyaltyMejl : ILoyaltyMejl
	{
		private readonly IConfiguration config;

		public LoyaltyMejl(IConfiguration config)
		{
			this.config = config;
		}

		public async Task PosaljiAsync(string zaKoga, string naslov, string html)
		{
			var poruka = new MimeMessage();
			poruka.From.Add(new MailboxAddress("FOX Lojalnost", config["Email:From"]!));
			poruka.To.Add(MailboxAddress.Parse(zaKoga));
			poruka.Subject = naslov;
			poruka.Body = new TextPart("html") { Text = html };

			using var klijent = new SmtpClient();
			klijent.Timeout = 20000;
			await klijent.ConnectAsync(config["Email:Host"]!, int.Parse(config["Email:Port"] ?? "587"), SecureSocketOptions.StartTls);
			await klijent.AuthenticateAsync(config["Email:User"]!, config["Email:Password"]!);
			await klijent.SendAsync(poruka);
			await klijent.DisconnectAsync(true);
		}
	}
}
