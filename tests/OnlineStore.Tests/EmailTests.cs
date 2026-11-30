using System.Net;
using System.Net.Mail;
using System.Net.Sockets;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OnlineStore.Web.Data;
using OnlineStore.Web.Services;

namespace OnlineStore.Tests;

public sealed class EmailTests
{
    private static EmailOptions Settings() => new()
    {
        Host = "smtp.gmail.com", Port = 587, EnableSsl = true,
        From = "sender@example.com", UserName = "sender@example.com", Password = "test-only-password",
        PublicBaseUrl = "https://localhost:7143"
    };

    [Fact] public void Local_email_storage_is_development_only()
    {
        Assert.True(new EmailOptions().IsValid(true));
        Assert.False(new EmailOptions().IsValid(false));
    }

    [Fact] public void Each_laptop_can_use_its_own_local_https_origin()
    {
        Assert.True(Settings().IsValid(true));
        Assert.False(Settings().IsValid(false));
        var settings = Settings(); settings.PublicBaseUrl = "https://store.example.com";
        Assert.True(settings.IsValid(false));
    }

    [Theory]
    [InlineData("http://example.com")]
    [InlineData("https://name:password@example.com")]
    [InlineData("https://example.com?next=elsewhere")]
    [InlineData("https://example.com/#fragment")]
    [InlineData("not a url")]
    public void Invalid_reset_origins_are_rejected(string origin)
    {
        var settings = Settings(); settings.PublicBaseUrl = origin;
        Assert.False(settings.IsValid(true));
    }

    [Fact] public void External_smtp_requires_tls_and_credentials()
    {
        var settings = Settings(); settings.EnableSsl = false;
        Assert.False(settings.IsValid(true));
        settings.EnableSsl = true; settings.Password = "";
        Assert.False(settings.IsValid(true));
    }

    [Fact] public void Reset_link_preserves_email_and_token_without_injecting_query_parameters()
    {
        var settings = Settings();
        var uri = new Uri(settings.ResetLink("person+tag@example.com", "token&email=attacker@example.com"));
        var query = QueryHelpers.ParseQuery(uri.Query);
        Assert.Equal("localhost", uri.Host); Assert.Equal(7143, uri.Port);
        Assert.Equal("/Account/ResetPassword", uri.AbsolutePath);
        Assert.Equal("person+tag@example.com", query["email"]);
        Assert.Equal("token&email=attacker@example.com", query["token"]);
        Assert.Equal(2, query.Count);
    }

    [Fact] public async Task Configured_sender_delivers_reset_message_over_smtp_without_using_database()
    {
        using var server = new SmtpFixture();
        var capture = server.ReceiveAsync();
        var settings = Settings(); settings.Host = "127.0.0.1"; settings.Port = server.Port;
        settings.EnableSsl = false; settings.UserName = ""; settings.Password = "";
        Assert.True(settings.IsValid(true));
        // Any accidental database access fails: this test has no database provider.
        await using var db = new StoreDbContext(new DbContextOptions<StoreDbContext>());
        var sender = new StoreEmailSender(db, new EnvironmentStub(), Options.Create(settings), NullLogger<StoreEmailSender>.Instance);
        var body = "Reset your password:\n" + settings.ResetLink("customer@gmail.com", "test-token");
        await sender.SendAsync("customer@gmail.com", "Reset your NOVA password", body, TestContext.Current.CancellationToken);
        var mail = await capture;
        Assert.Contains("MAIL FROM:<sender@example.com>", mail.Commands, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RCPT TO:<customer@gmail.com>", mail.Commands, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Subject: Reset your NOVA password", mail.Data);
        var encodedBody = mail.Data[(mail.Data.IndexOf("\r\n\r\n", StringComparison.Ordinal) + 4)..].Trim();
        var decoded = mail.Data.Contains("Content-Transfer-Encoding: base64", StringComparison.OrdinalIgnoreCase)
            ? Encoding.UTF8.GetString(Convert.FromBase64String(encodedBody)) : encodedBody;
        var resetUrl = new Uri(decoded.Split('\n').Last().Trim());
        Assert.Equal("/Account/ResetPassword", resetUrl.AbsolutePath);
        Assert.Equal("customer@gmail.com", QueryHelpers.ParseQuery(resetUrl.Query)["email"]);
        Assert.Equal("test-token", QueryHelpers.ParseQuery(resetUrl.Query)["token"]);
    }

    [Fact] public async Task Provider_rejection_is_not_reported_as_success_or_saved_as_local_email()
    {
        using var server = new SmtpFixture(rejectRecipient: true);
        var capture = server.ReceiveAsync();
        var settings = Settings(); settings.Host = "127.0.0.1"; settings.Port = server.Port;
        settings.EnableSsl = false; settings.UserName = "";
        await using var db = new StoreDbContext(new DbContextOptions<StoreDbContext>());
        var sender = new StoreEmailSender(db, new EnvironmentStub(), Options.Create(settings), NullLogger<StoreEmailSender>.Instance);
        await Assert.ThrowsAnyAsync<SmtpException>(() => sender.SendAsync("customer@gmail.com", "Reset", "test-token", TestContext.Current.CancellationToken));
        var mail = await capture;
        Assert.Empty(mail.Data);
    }

    private sealed class EnvironmentStub : IWebHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Development";
        public string ApplicationName { get; set; } = "OnlineStore.Tests";
        public string ContentRootPath { get; set; } = "";
        public string WebRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    }

    // A loopback-only SMTP peer verifies the actual protocol without sending real email.
    private sealed class SmtpFixture(bool rejectRecipient = false) : IDisposable
    {
        private readonly TcpListener listener = StartListener();
        public int Port => ((IPEndPoint)listener.LocalEndpoint).Port;
        private static TcpListener StartListener()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start(); return listener;
        }
        public async Task<(string Commands, string Data)> ReceiveAsync()
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            using var client = await listener.AcceptTcpClientAsync(timeout.Token);
            await using var stream = client.GetStream();
            using var reader = new StreamReader(stream, Encoding.ASCII);
            await using var writer = new StreamWriter(stream, Encoding.ASCII) { AutoFlush = true, NewLine = "\r\n" };
            var commands = new StringBuilder(); var data = new StringBuilder();
            await writer.WriteLineAsync("220 localhost SMTP test");
            while (await reader.ReadLineAsync(timeout.Token) is { } line)
            {
                commands.AppendLine(line);
                if (line.StartsWith("EHLO", StringComparison.OrdinalIgnoreCase)) await writer.WriteLineAsync("250 localhost");
                else if (line.StartsWith("RCPT", StringComparison.OrdinalIgnoreCase) && rejectRecipient)
                    await writer.WriteLineAsync("550 Recipient rejected for test");
                else if (line == "DATA")
                {
                    await writer.WriteLineAsync("354 End with a dot");
                    while (await reader.ReadLineAsync(timeout.Token) is { } part && part != ".") data.Append(part).Append("\r\n");
                    await writer.WriteLineAsync("250 Message accepted");
                }
                else if (line == "QUIT") { await writer.WriteLineAsync("221 Bye"); break; }
                else await writer.WriteLineAsync("250 OK");
            }
            return (commands.ToString(), data.ToString());
        }
        public void Dispose() => listener.Stop();
    }
}
