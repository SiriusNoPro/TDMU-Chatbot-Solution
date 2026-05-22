using System.Net;
using System.Net.Mail;
using System.Text;
using support_service.Models;

namespace support_service.Services;

public sealed class SupportEmailService
{
    private readonly SupportEmailOptions _options;
    private readonly ILogger<SupportEmailService> _logger;

    public SupportEmailService(SupportEmailOptions options, ILogger<SupportEmailService> logger)
    {
        _options = options;
        _logger = logger;
    }

    public bool IsConfigured => _options.IsConfigured;

    public async Task SendTicketConfirmationAsync(
        SupportTicketDto ticket,
        IReadOnlyCollection<SupportAttachmentDto> attachments,
        CancellationToken cancellationToken)
    {
        if (!IsConfigured)
        {
            _logger.LogInformation("Support email is not configured. Skip confirmation email for ticket {TicketCode}.", ticket.Code);
            return;
        }

        if (string.IsNullOrWhiteSpace(ticket.RequesterEmail))
        {
            _logger.LogInformation("Ticket {TicketCode} has no requester email. Skip confirmation email.", ticket.Code);
            return;
        }

        using var message = new MailMessage
        {
            From = new MailAddress(_options.FromEmail!, _options.FromDisplayName),
            Subject = $"{_options.SubjectPrefix} Xac nhan tiep nhan yeu cau {ticket.Code}",
            SubjectEncoding = Encoding.UTF8,
            BodyEncoding = Encoding.UTF8,
            IsBodyHtml = false,
            Body = BuildTicketConfirmationBody(ticket, attachments)
        };

        message.To.Add(ticket.RequesterEmail);
        message.Headers.Add("X-TDMU-Ticket-Code", ticket.Code);

        if (!string.IsNullOrWhiteSpace(_options.ReplyToEmail))
        {
            message.ReplyToList.Add(new MailAddress(_options.ReplyToEmail));
        }

        using var client = new SmtpClient(_options.Host!, _options.Port)
        {
            EnableSsl = _options.EnableSsl
        };

        if (!string.IsNullOrWhiteSpace(_options.Username))
        {
            client.UseDefaultCredentials = false;
            client.Credentials = new NetworkCredential(_options.Username, _options.Password);
        }
        else
        {
            client.UseDefaultCredentials = true;
        }

        await client.SendMailAsync(message, cancellationToken);
        _logger.LogInformation("Sent support ticket confirmation email for ticket {TicketCode} to {RequesterEmail}.", ticket.Code, ticket.RequesterEmail);
    }

    private static string BuildTicketConfirmationBody(
        SupportTicketDto ticket,
        IReadOnlyCollection<SupportAttachmentDto> attachments)
    {
        var builder = new StringBuilder();
        builder.AppendLine("TDMU da tiep nhan yeu cau ho tro cua ban.");
        builder.AppendLine();
        builder.AppendLine($"Ma yeu cau: {ticket.Code}");
        builder.AppendLine($"Nguoi gui: {ticket.RequesterName ?? "Khong xac dinh"}");
        builder.AppendLine($"Email: {ticket.RequesterEmail ?? "Khong xac dinh"}");
        builder.AppendLine($"Danh muc: {ticket.CategoryName}");
        builder.AppendLine($"Chu de: {ticket.Subject}");
        builder.AppendLine($"Muc uu tien: {ticket.Priority}");
        builder.AppendLine($"Trang thai ban dau: {ticket.Status}");

        if (!string.IsNullOrWhiteSpace(ticket.RelatedLocation))
        {
            builder.AppendLine($"Dia diem lien quan: {ticket.RelatedLocation}");
        }

        if (!string.IsNullOrWhiteSpace(ticket.SourcePage))
        {
            builder.AppendLine($"Nguon gui: {ticket.SourcePage}");
        }

        builder.AppendLine();
        builder.AppendLine("Noi dung yeu cau:");
        builder.AppendLine(ticket.Description);
        builder.AppendLine();
        builder.AppendLine($"So tep dinh kem: {attachments.Count}");
        builder.AppendLine($"Thoi gian tiep nhan (UTC): {ticket.CreatedAt:O}");
        builder.AppendLine();
        builder.AppendLine("Vui long giu lai ma yeu cau de tra cuu khi can.");
        return builder.ToString();
    }
}
