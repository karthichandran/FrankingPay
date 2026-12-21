using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using MailKit.Security;

namespace FrankingPay.Core.Mail
{
    /// <summary>
    /// Reads OTP mails from a Zoho Mail inbox over IMAP - an alternative to the
    /// SMS-forwarding based OTP lookup in <see cref="Selenium.ArticlePaymentProcess.GetOTP"/>,
    /// for banks (e.g. HDFC) that send the OTP by email instead of SMS.
    /// </summary>
    public class ZohoMailOtpService
    {
        private const string DefaultImapHost = "imap.zoho.com";
        private const int DefaultImapPort = 993;

        private readonly string _email;
        private readonly string _appPassword;
        private readonly string _otpSenderEmail;
        private readonly string _imapHost;
        private readonly int _imapPort;

        /// <param name="email">Zoho mailbox to log into.</param>
        /// <param name="appPassword">Zoho app-specific password (not the account login password).</param>
        /// <param name="otpSenderEmail">Sender address to filter on, e.g. the bank's alert address. Pass null/empty to match any sender.</param>
        public ZohoMailOtpService(string email, string appPassword, string otpSenderEmail,
            string imapHost = DefaultImapHost, int imapPort = DefaultImapPort)
        {
            if (string.IsNullOrWhiteSpace(email))
                throw new ArgumentException("Zoho email address is required.", nameof(email));
            if (string.IsNullOrWhiteSpace(appPassword))
                throw new ArgumentException("Zoho app password is required.", nameof(appPassword));

            _email = email;
            _appPassword = appPassword;
            _otpSenderEmail = otpSenderEmail;
            _imapHost = string.IsNullOrWhiteSpace(imapHost) ? DefaultImapHost : imapHost;
            _imapPort = imapPort > 0 ? imapPort : DefaultImapPort;
        }

        /// <summary>
        /// Polls the inbox until the latest unread OTP mail arrives (or <paramref name="timeoutSeconds"/>
        /// elapses), extracts the 6-digit OTP from it, and marks the mail as read so it isn't
        /// picked up again on the next call. Returns "" if no OTP mail arrived in time.
        /// </summary>
        public string GetOTP(int timeoutSeconds = 120, int pollIntervalMs = 2000)
        {
            var deadline = DateTime.UtcNow.AddSeconds(timeoutSeconds);

            do
            {
                var otp = TryReadLatestOtp();
                if (!string.IsNullOrEmpty(otp))
                    return otp;

                Thread.Sleep(pollIntervalMs);
            }
            while (DateTime.UtcNow < deadline);

            return "";
        }

        private string TryReadLatestOtp()
        {
            using (var client = new ImapClient())
            {
                client.Connect(_imapHost, _imapPort, SecureSocketOptions.SslOnConnect);
                client.Authenticate(_email, _appPassword);

                var inbox = client.Inbox;
                inbox.Open(FolderAccess.ReadWrite);

                var query = SearchQuery.NotSeen;
                if (!string.IsNullOrWhiteSpace(_otpSenderEmail))
                    query = query.And(SearchQuery.FromContains(_otpSenderEmail));

                var uids = inbox.Search(query);
                if (uids.Count == 0)
                {
                    client.Disconnect(true);
                    return "";
                }

                // Latest matching mail first, in case more than one arrived since the last poll.
                var latestUid = uids.OrderByDescending(u => u.Id).First();
                var message = inbox.GetMessage(latestUid);

                var otp = ExtractOtp(!string.IsNullOrEmpty(message.TextBody) ? message.TextBody : message.HtmlBody);

                // Mark as read regardless, so the same mail isn't re-processed on the next poll.
                inbox.AddFlags(latestUid, MessageFlags.Seen, true);

                client.Disconnect(true);
                return otp;
            }
        }

        private static string ExtractOtp(string body)
        {
            if (string.IsNullOrEmpty(body))
                return "";

            // Prefer a 6-digit number explicitly tied to the word "OTP" over any stray 6-digit
            // number in the mail (amount, date, reference no., etc).
            var match = Regex.Match(body, @"OTP\D{0,15}(\d{6})", RegexOptions.IgnoreCase);
            if (match.Success)
                return match.Groups[1].Value;

            match = Regex.Match(body, @"(\d{6})\D{0,15}OTP", RegexOptions.IgnoreCase);
            if (match.Success)
                return match.Groups[1].Value;

            // Fall back to the first standalone 6-digit number in the mail.
            match = Regex.Match(body, @"\b(\d{6})\b");
            return match.Success ? match.Groups[1].Value : "";
        }
    }

    /// <summary>
    /// Zoho Mail IMAP credentials, populated once at application startup from FrankingPay.UI's
    /// App.config (appSettings: ZohoEmail / ZohoAppPassword / ZohoOtpSenderEmail) and consumed
    /// wherever an OTP needs to be read from mail.
    /// </summary>
    public static class ZohoMailSettings
    {
        public static string Email { get; set; }
        public static string AppPassword { get; set; }
        public static string OtpSenderEmail { get; set; }
        public static string ImapHost { get; set; } = "imap.zoho.com";
        public static int ImapPort { get; set; } = 993;

        public static ZohoMailOtpService CreateService()
        {
            return new ZohoMailOtpService(Email, AppPassword, OtpSenderEmail, ImapHost, ImapPort);
        }
    }
}
