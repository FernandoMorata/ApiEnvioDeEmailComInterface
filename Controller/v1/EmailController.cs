using ApiWebMail.Models;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace ApiWebMail.Controllers
{
    [Route("api/v{version:apiVersion}/[controller]")]
    [ApiVersion("1.0")]
    [ApiController]
    
    public class EmailController : ControllerBase
    {
        /// <summary>
        /// 08/04/2025 - Versão 1.0 - Fernando Morata
        /// Interface de serviço de envio de email
        /// </summary>
        private readonly EmailService _emailService;
        /// <summary>
        /// 08/04/2025 - Versão 1.0 - Fernando Morata
        /// construtor da classe EmailController
        /// </summary>
        /// <param name="emailService"></param>
        public EmailController(EmailService emailService)
        {
            _emailService = emailService;
        }

        /// <summary>        
        /// Endpoint para envio de email
        /// </summary>
        /// <param name="emailRequest"></param>
        /// <returns></returns>
        [HttpPost("send")]
        [SwaggerOperation(Summary = "Envio de emails", Description = "Envia emails com ou sem anexo.")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> SendEmail(EmailRequestModel emailRequest)
        {
            var result = await _emailService.SendEmailAsync(emailRequest);

            if (result.Equals("OK", StringComparison.OrdinalIgnoreCase))
            {
                // Retorno 200 OK em caso de sucesso total
                return Ok(new { message = "Email(s) enviado(s) com sucesso!" });
            }
            else if (result.StartsWith("Envio Parcial", StringComparison.OrdinalIgnoreCase))
            {
                // Se o resultado começar com "Envio Parcial", significa sucesso para alguns, mas falha para outros.
                // Retorna a própria string 'result' que contém os detalhes da falha.
                return StatusCode(202, new
                {
                    message = "Envio com sucesso parcial. Verifique os Logs.",
                    details = result
                });
            }
            else
            {
                // Retorno 500 Internal Server Error (ou 400 Bad Request, dependendo do erro)
                // Usa a própria string 'result' para detalhar o erro (formato inválido, falha de conexão, etc.).
                return StatusCode(500, new
                {
                    message = "Falha ao enviar e-mail(s).",
                    details = result
                });
            }
        }
    }
}
