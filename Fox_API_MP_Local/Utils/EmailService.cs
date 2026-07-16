using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using MimeKit.Utils;

namespace Fox_API_MP_Local.Utils
{
	public class EmailService : IEmailService
	{
		private readonly IConfiguration _config;

		public EmailService(IConfiguration config)
		{
			_config = config;
		}

		public async Task SendAsync(string to, string subject, string body)
		{
			var message = new MimeMessage();
			message.From.Add(MailboxAddress.Parse(_config["Email:From"]!));
			message.To.Add(MailboxAddress.Parse(to));
			message.Subject = subject;
			
			message.Body = new TextPart("html")
			{
				Text = body
			};

			using var client = new SmtpClient();
			await client.ConnectAsync(
				_config["Email:Host"]!,
				int.Parse(_config["Email:Port"]!),
				SecureSocketOptions.StartTls
			);

			await client.AuthenticateAsync(
				_config["Email:User"]!,
				_config["Email:Password"]!
			);

			string r = await client.SendAsync(message);
			await client.DisconnectAsync(true);
		}

		public async Task SendAsync(string to, string subject, string body, string? attachmentPath = null)
		{
			var message = new MimeMessage();

			message.From.Add(MailboxAddress.Parse(_config["Email:From"]!));
			message.To.Add(MailboxAddress.Parse(to));
			message.Subject = subject;

			var builder = new BodyBuilder
			{
				HtmlBody = body
			};

			if (!string.IsNullOrEmpty(attachmentPath) && File.Exists(attachmentPath))
			{
				builder.Attachments.Add(attachmentPath);
			}

			message.Body = builder.ToMessageBody();

			using var client = new SmtpClient();

			await client.ConnectAsync(
				_config["Email:Host"]!,
				int.Parse(_config["Email:Port"]!),
				SecureSocketOptions.StartTls);

			await client.AuthenticateAsync(
				_config["Email:User"]!,
				_config["Email:Password"]!);

			string r = await client.SendAsync(message);
			await client.DisconnectAsync(true);
		}

		public async Task SendPromet(string to, string subject, byte[] excelBytes)
		{
			var message = new MimeMessage();

			message.From.Add(MailboxAddress.Parse(_config["Email:From"]!));
			message.To.Add(MailboxAddress.Parse(to));
			message.Subject = subject;
			message.MessageId = MimeUtils.GenerateMessageId();
			message.Date = DateTimeOffset.Now;
			message.ReplyTo.Add(MailboxAddress.Parse("foxtech032@gmail.com"));

			var datum = DateTime.Now.ToString("dd.MM.yyyy");

			var builder = new BodyBuilder
			{
				TextBody =
					$"Poštovani,\r\n\r\n" +
					$"u prilogu se nalazi promet za datum {datum}.\r\n\r\n" +
					"Srdačan pozdrav.",

				HtmlBody =
					$"""
        <html>
        <body>
            <p>Poštovani,</p>
            <p>U prilogu se nalazi promet za datum {datum}.</p>
            <p>Srdačan pozdrav.</p>
        </body>
        </html>
        """
			};

			//builder.Attachments.Add("Promet.xlsx", excelBytes, ContentType.Parse("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"));
			builder.Attachments.Add($"Promet_{DateTime.Now:yyyyMMdd}.xlsx", new MemoryStream(excelBytes), ContentType.Parse("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"));

			message.Body = builder.ToMessageBody();

			using var client = new SmtpClient();

			await client.ConnectAsync(
				_config["Email:Host"]!,
				int.Parse(_config["Email:Port"]!),
				SecureSocketOptions.StartTls);

			await client.AuthenticateAsync(
				_config["Email:User"]!,
				_config["Email:Password"]!);

			string r = await client.SendAsync(message);
			await client.DisconnectAsync(true);
		}
	}

	public interface IEmailService
	{
		Task SendAsync(string to, string subject, string body);
		Task SendAsync(
		string to,
		string subject,
		string body,
		string? attachmentPath = null);

		Task SendPromet(
		string to,
		string subject,
		byte[] excelBytes);
	}
}
