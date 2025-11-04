using System.ComponentModel;

namespace ApiWebMail.Models
{
    public class SmtpSettings
    {
        [Description("SMTP server address")]
        public string? Server { get; set; }
        [Description("SMTP server port")]
        public int Port { get; set; }
        [Description("Use SSL for secure connection")]
        public bool UseSsl { get; set; }
        [Description("Use default credentials")]
        public string? SenderName { get; set; }
        [Description("Sender email address")]
        public string? SenderEmail { get; set; }
        [Description("SMTP server username")]
        public string? Username { get; set; }
        [Description("SMTP server password")]
        public string? Password { get; set; }
    }
}