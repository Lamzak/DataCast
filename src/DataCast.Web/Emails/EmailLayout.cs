using System.Net;
using System.Text;
using DataCast.Application.Common.Interfaces;

namespace DataCast.Web.Emails;

// One simple layout for every email: a heading, paragraphs, an optional button with the link written out below it,
// and a footer. Inline styles only, since email clients drop style sheets; the plain-text part says the same.
public static class EmailLayout
{
    public static EmailMessage Render(
        string to, string subject, string heading, IReadOnlyList<string> paragraphs,
        string? buttonText, string? link, string? linkFallback, string? note, string footer)
    {
        var html = new StringBuilder();
        html.Append("<!doctype html><html><body style=\"margin:0;padding:24px;background:#F4F5FB;font-family:Segoe UI,Helvetica,Arial,sans-serif;color:#1F2137\">");
        html.Append("<table role=\"presentation\" width=\"100%\" style=\"max-width:520px;margin:0 auto;background:#FFFFFF;border:1px solid #DADCE8;border-radius:12px\"><tr><td style=\"padding:28px\">");
        html.Append("<div style=\"font-weight:700;color:#4F46E5;margin-bottom:18px\">DataCast</div>");
        html.Append($"<h1 style=\"font-size:20px;margin:0 0 14px\">{Encode(heading)}</h1>");
        foreach (var paragraph in paragraphs)
            html.Append($"<p style=\"margin:0 0 14px;line-height:1.5\">{Encode(paragraph)}</p>");

        if (buttonText is not null && link is not null)
        {
            html.Append($"<p style=\"margin:22px 0\"><a href=\"{Encode(link)}\" style=\"background:#4F46E5;color:#FFFFFF;text-decoration:none;font-weight:600;padding:11px 18px;border-radius:8px;display:inline-block\">{Encode(buttonText)}</a></p>");
            html.Append($"<p style=\"margin:0 0 14px;font-size:13px;color:#6B6E85\">{Encode(linkFallback ?? string.Empty)}<br><span style=\"word-break:break-all\">{Encode(link)}</span></p>");
        }

        if (note is not null)
            html.Append($"<p style=\"margin:0 0 14px;font-size:13px;color:#6B6E85\">{Encode(note)}</p>");
        html.Append($"</td></tr></table><p style=\"text-align:center;font-size:12px;color:#6B6E85\">{Encode(footer)}</p></body></html>");

        var text = new StringBuilder();
        text.AppendLine(heading).AppendLine();
        foreach (var paragraph in paragraphs)
            text.AppendLine(paragraph).AppendLine();
        if (link is not null)
            text.AppendLine(link).AppendLine();
        if (note is not null)
            text.AppendLine(note).AppendLine();
        text.AppendLine("--").AppendLine(footer);

        return new EmailMessage(to, subject, html.ToString(), text.ToString());
    }

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}
