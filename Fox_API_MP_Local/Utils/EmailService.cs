using Fox_API_MP_Local.Models;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using MimeKit.Utils;
using System.Globalization;
using System.Net;
using System.Text;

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

		public async Task SendPromet(string to, string subject, byte[] excelBytes, string datum, List<VrstePlacanja> vp)
		{
			var message = new MimeMessage();

			message.From.Add(MailboxAddress.Parse(_config["Email:From"]!));
			message.To.Add(MailboxAddress.Parse(to));
			message.Subject = subject;
			message.MessageId = MimeUtils.GenerateMessageId();
			message.Date = DateTimeOffset.Now;
			message.ReplyTo.Add(MailboxAddress.Parse("foxtech032@gmail.com"));

			var sr = new CultureInfo("sr-Latn-RS");
			vp ??= new List<VrstePlacanja>();

			// --- HTML tabela ---
			var html = new StringBuilder();
			html.Append("<table style=\"border-collapse:collapse; font-family:Arial, sans-serif; font-size:14px;\">");
			html.Append("<thead><tr>");
			html.Append("<th style=\"border:1px solid #999; padding:6px 12px; background:#f0f0f0; text-align:left;\">Vrsta plaćanja</th>");
			html.Append("<th style=\"border:1px solid #999; padding:6px 12px; background:#f0f0f0; text-align:right;\">Iznos</th>");
			html.Append("</tr></thead><tbody>");

			foreach (var item in vp)
			{
				html.Append("<tr>");
				html.Append($"<td style=\"border:1px solid #999; padding:6px 12px;\">{WebUtility.HtmlEncode(item.VrstaPlacanja ?? "")}</td>");
				html.Append($"<td style=\"border:1px solid #999; padding:6px 12px; text-align:right;\">{(item.Iznos ?? 0m).ToString("N2", sr)}</td>");
				html.Append("</tr>");
			}

			// Red sa ukupnim iznosom (opciono)
			var ukupno = vp.Sum(x => x.Iznos ?? 0m);
			html.Append("<tr>");
			html.Append("<td style=\"border:1px solid #999; padding:6px 12px; font-weight:bold;\">Ukupno</td>");
			html.Append($"<td style=\"border:1px solid #999; padding:6px 12px; text-align:right; font-weight:bold;\">{ukupno.ToString("N2", sr)}</td>");
			html.Append("</tr>");

			html.Append("</tbody></table>");

			// --- Tekstualna verzija ---
			var text = new StringBuilder();
			foreach (var item in vp)
				text.Append($"{(item.VrstaPlacanja ?? ""),-25}{(item.Iznos ?? 0m).ToString("N2", sr),15}\r\n");
			text.Append($"{"Ukupno",-25}{ukupno.ToString("N2", sr),15}\r\n");

			var builder = new BodyBuilder
			{
				TextBody =
					"Poštovani,\r\n\r\n" +
					$"u prilogu se nalazi promet za datum {datum}.\r\n\r\n" +
					"Rekapitulacija:\r\n\r\n" +
					text +
					"\r\nSrdačan pozdrav.",

				HtmlBody =
					"<html><body>" +
					"<p>Poštovani,</p>" +
					$"<p>U prilogu se nalazi promet za datum {datum}.</p>" +
					"<p>Rekapitulacija:</p>" +
					html +
					"<p>Srdačan pozdrav.</p>" +
					"</body></html>"
			};

			//builder.Attachments.Add("Promet.xlsx", excelBytes, ContentType.Parse("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"));
			builder.Attachments.Add($"Promet_{datum:yyyyMMdd}.xlsx", new MemoryStream(excelBytes), ContentType.Parse("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"));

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
		byte[] excelBytes,string datum, List<VrstePlacanja> vp);
	}
}
