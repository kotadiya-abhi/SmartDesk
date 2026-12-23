using System.Net;

namespace SmartDesk.Infrastructure.Services;

public static class EmailTemplates
{
    // EmailService replaces this with the website address from settings
    public const string AppUrlToken = "__APP_URL__";

    // Names, titles and messages are typed by users, so never trust them as HTML
    private static string Encode(string text) => WebUtility.HtmlEncode(text);

    private static string Wrap(string title, string body) => $"""
        <!DOCTYPE html>
        <html>
        <body style="font-family:Arial,sans-serif;background:#f4f6f8;padding:30px;margin:0">
          <div style="max-width:560px;margin:0 auto;background:#fff;border-radius:12px;overflow:hidden;box-shadow:0 2px 8px rgba(0,0,0,.08)">
            <div style="background:#4f46e5;padding:24px 32px">
              <h1 style="color:#fff;margin:0;font-size:20px">SmartDesk</h1>
            </div>
            <div style="padding:32px">
              <h2 style="color:#111827;margin:0 0 12px;font-size:18px">{title}</h2>
              {body}
              <hr style="border:none;border-top:1px solid #e5e7eb;margin:28px 0"/>
              <p style="color:#9ca3af;font-size:12px;margin:0">
                You received this email because you use SmartDesk. Do not reply to this email.
              </p>
            </div>
          </div>
        </body>
        </html>
        """;

    public static string TicketAssigned(string agentName, string ticketTitle, Guid ticketId) =>
        Wrap("Ticket assigned to you", $"""
            <p style="color:#374151">Hi {Encode(agentName)},</p>
            <p style="color:#374151">A ticket has been assigned to you:</p>
            <div style="background:#f9fafb;border:1px solid #e5e7eb;border-radius:8px;padding:16px;margin:16px 0">
              <strong style="color:#111827">{Encode(ticketTitle)}</strong>
            </div>
            <a href="{AppUrlToken}/tickets/{ticketId}"
               style="display:inline-block;background:#4f46e5;color:#fff;text-decoration:none;padding:10px 20px;border-radius:8px;font-weight:600;font-size:14px">
              View Ticket
            </a>
            """);

    public static string StatusChanged(string userName, string ticketTitle, string newStatus, Guid ticketId) =>
        Wrap("Your ticket status was updated", $"""
            <p style="color:#374151">Hi {Encode(userName)},</p>
            <p style="color:#374151">The status of your ticket has been updated:</p>
            <div style="background:#f9fafb;border:1px solid #e5e7eb;border-radius:8px;padding:16px;margin:16px 0">
              <strong style="color:#111827">{Encode(ticketTitle)}</strong><br/>
              <span style="color:#6b7280;font-size:14px">New status: <strong>{newStatus}</strong></span>
            </div>
            <a href="{AppUrlToken}/tickets/{ticketId}"
               style="display:inline-block;background:#4f46e5;color:#fff;text-decoration:none;padding:10px 20px;border-radius:8px;font-weight:600;font-size:14px">
              View Ticket
            </a>
            """);

    public static string NewComment(string recipientName, string commenterName,
        string ticketTitle, string message, Guid ticketId) =>
        Wrap("New reply on your ticket", $"""
            <p style="color:#374151">Hi {Encode(recipientName)},</p>
            <p style="color:#374151"><strong>{Encode(commenterName)}</strong> replied on:</p>
            <div style="background:#f9fafb;border:1px solid #e5e7eb;border-radius:8px;padding:16px;margin:16px 0">
              <strong style="color:#111827">{Encode(ticketTitle)}</strong><br/>
              <p style="color:#374151;margin:8px 0 0;font-size:14px">{Encode(message)}</p>
            </div>
            <a href="{AppUrlToken}/tickets/{ticketId}"
               style="display:inline-block;background:#4f46e5;color:#fff;text-decoration:none;padding:10px 20px;border-radius:8px;font-weight:600;font-size:14px">
              View Ticket
            </a>
            """);
}
