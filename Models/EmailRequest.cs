using Microsoft.AspNetCore.Http;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace ApiWebMail.Models
{
    public class EmailRequestModel
    {
        [Description("Email de destino")]
        [Required]
        public string? To { get; set; }
        [Description("Assunto do email")]
        [Required]
        public string? Subject { get; set; }
        [Description("Corpo do email")]
        [Required]
        public string? Body { get; set; }
        [Description("Anexo")]
        public List<IFormFile>? Attachments { get; set; }
    }
}