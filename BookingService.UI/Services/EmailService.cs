using System;
using System.IO;
using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace BookingService.Services
{
    public class EmailService
    {
        private readonly string _host;
        private readonly int _port;
        private readonly string _fromEmail;
        private readonly string _password;
        private readonly bool _usePickupDirectory;
        private readonly string _pickupDirectory;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration config, ILogger<EmailService> logger)
        {
            _logger = logger;

            var section = config.GetSection("Smtp");
            _host = section.GetValue<string>("Host") ?? "smtp.gmail.com";
            _port = section.GetValue<int?>("Port") ?? 587;
            _fromEmail = section.GetValue<string>("Email") ?? string.Empty;
            _password = section.GetValue<string>("Password") ?? string.Empty;
            _usePickupDirectory = section.GetValue<bool?>("UsePickupDirectory") ?? false;
            _pickupDirectory = section.GetValue<string>("PickupDirectory") ?? "Emails";
        }

        public bool SendOtp(string toEmail, string otp)
        {
            try
            {
                // sanitize recipient address early to avoid SMTP RCPT failures caused by
                // invisible characters, trailing spaces or Unicode domain issues.
                toEmail = (toEmail ?? string.Empty).Trim();
                // remove control characters (including zero-width) which often cause 550 5.1.1
                toEmail = new string(toEmail.Where(c => !char.IsControl(c)).ToArray());

                // normalize unicode and convert internationalized domain names to ASCII (punycode)
                try
                {
                    toEmail = toEmail.Normalize(System.Text.NormalizationForm.FormC);

                    var at = toEmail.LastIndexOf('@');
                    if (at > 0 && at < toEmail.Length - 1)
                    {
                        var local = toEmail.Substring(0, at);
                        var domain = toEmail.Substring(at + 1);
                        var idn = new System.Globalization.IdnMapping();
                        try
                        {
                            var asciiDomain = idn.GetAscii(domain);
                            toEmail = local + "@" + asciiDomain;
                        }
                        catch (ArgumentException)
                        {
                            // domain could not be converted; keep original and let MailAddress validate
                        }
                    }
                }
                catch
                {
                    // ignore normalization errors, validation below will catch bad addresses
                }

                // basic validation: ensure a parsable mail address
                try
                {
                    var _ = new MailAddress(toEmail);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Invalid recipient email address provided for OTP: '{EmailRaw}' -> '{Sanitized}'", toEmail, toEmail);
                    return false;
                }
                if (_usePickupDirectory)
                {
                    try
                    {
                        var dir = Path.GetFullPath(_pickupDirectory);
                        Directory.CreateDirectory(dir);
                        var file = Path.Combine(dir, $"otp_{Guid.NewGuid():N}.txt");
                        var content = $"To: {toEmail}{Environment.NewLine}Subject: Your OTP Code{Environment.NewLine}{Environment.NewLine}Your OTP is: {otp}. It will expire in 2 minutes.";
                        File.WriteAllText(file, content);
                        _logger.LogInformation("Wrote OTP to pickup directory {File}", file);
                        return true;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to write OTP to pickup directory");
                        return false;
                    }
                }

                using var client = new SmtpClient(_host)
                {
                    Port = _port,
                    Credentials = new NetworkCredential(_fromEmail, _password),
                    EnableSsl = true,
                    UseDefaultCredentials = false,
                    DeliveryMethod = SmtpDeliveryMethod.Network
                };

                var mail = new MailMessage
                {
                    From = new MailAddress(_fromEmail),
                    Subject = "Your OTP Code",
                    Body = $"Your OTP is: {otp}. It will expire in 2 minutes.",
                    IsBodyHtml = false
                };

                mail.To.Add(toEmail);
                client.Send(mail);
                _logger.LogInformation("OTP email sent to {Email}", toEmail);
            }
            catch (SmtpException ex)
            {
                // Log and fallback to debug output so development/testing can continue
                _logger.LogWarning(ex, "Failed to send OTP email to {Email}. Falling back to debug output.", toEmail);
                System.Diagnostics.Debug.WriteLine($"[OTP FALLBACK] To:{toEmail} OTP:{otp}");
                try
                {
                    // Always attempt to write a pickup file as a fallback so developers can find the OTP
                    var dir = Path.GetFullPath(_pickupDirectory);
                    Directory.CreateDirectory(dir);
                    var file = Path.Combine(dir, $"otp_fallback_{Guid.NewGuid():N}.txt");
                    var content = $"To: {toEmail}{Environment.NewLine}Subject: Your OTP Code (FALLBACK){Environment.NewLine}{Environment.NewLine}Your OTP is: {otp}. It will expire in 2 minutes.";
                    File.WriteAllText(file, content);
                    _logger.LogInformation("Wrote OTP fallback to pickup directory {File}", file);
                }
                catch (Exception fileEx)
                {
                    _logger.LogError(fileEx, "Failed to write OTP fallback file for {Email}", toEmail);
                }

                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while sending OTP to {Email}", toEmail);
                return false;
            }

            return true;
        }
    }
}
