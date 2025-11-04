namespace ApiWebMail.Models
{
    public class EmailValidationResult
    {
        public string Email { get; set; }
        public bool IsSyntaxValid { get; set; }
        public bool DomainExists { get; set; }
        public string Message { get; set; }
    }
}
