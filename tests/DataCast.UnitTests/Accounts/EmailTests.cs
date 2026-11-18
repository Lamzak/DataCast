using DataCast.Application.Common.Interfaces;
using DataCast.Infrastructure.Email;
using DataCast.Web.Emails;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DataCast.UnitTests.Accounts;

public sealed class EmailTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "datacast-tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task Without_an_smtp_host_emails_are_saved_as_files()
    {
        var sender = new SmtpEmailSender(
            Options.Create(new EmailOptions { PickupFolder = "mail" }), new TestHostEnvironment(_root), NullLogger<SmtpEmailSender>.Instance);

        var sent = await sender.SendAsync(
            new EmailMessage("colleague@example.test", "Ftesë", "<p>Përshëndetje</p>", "Përshëndetje"), TestContext.Current.CancellationToken);

        Assert.True(sent);
        Assert.False(sender.Status.UsesSmtp);
        Assert.Single(Directory.GetFiles(Path.Combine(_root, "mail"), "*.eml"));
    }

    [Fact]
    public void The_layout_encodes_text_and_writes_the_link_out()
    {
        var message = EmailLayout.Render(
            "a@example.test", "Subject", "Acme <Sh.p.k.>", ["Body & more"], "Open", "https://example.test/account/join/abc",
            "Copy this link:", "Works 7 days.", "Footer");

        Assert.Contains("Acme &lt;Sh.p.k.&gt;", message.Html);
        Assert.Contains("Body &amp; more", message.Html);
        Assert.Contains("href=\"https://example.test/account/join/abc\"", message.Html);
        Assert.Contains("https://example.test/account/join/abc", message.Text);
        Assert.Contains("Acme <Sh.p.k.>", message.Text);
        Assert.DoesNotContain("<p", message.Text);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
            Directory.Delete(_root, recursive: true);
    }
}
