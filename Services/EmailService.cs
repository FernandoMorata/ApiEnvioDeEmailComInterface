using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Threading.Tasks;
using ApiWebMail.Models;
using System.Net.Mail;
using Org.BouncyCastle.Utilities.Encoders;
using Org.BouncyCastle.Cms;
using System.Collections.Generic;
using System.IO;
using DnsClient;


/// <summary>
/// Serviço de envio de email
/// </summary>
public class EmailService
{
    private readonly SmtpSettings _smtpSettings;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration config, ILogger<EmailService> logger)
    {
        _smtpSettings = config.GetSection("SmtpSettings").Get<SmtpSettings>() ?? throw new ArgumentNullException(nameof(_smtpSettings));
        _logger = logger;

        var envPassword = Environment.GetEnvironmentVariable("EMAIL_PASSWORD", EnvironmentVariableTarget.Machine);

        if (string.IsNullOrWhiteSpace(envPassword))
        {
            throw new InvalidOperationException("A variável de ambiente 'EMAIL_PASSWORD' não está definida.");
        }

        _smtpSettings.Password = envPassword;
        _logger.LogInformation("Configurações de SMTP carregadas com sucesso.");

    }
    /// <summary>
    /// 08/04/2025 - Versão 1.0 - Fernando Morata
    /// Metodo para envio do email com ou sem anexo
    /// </summary>
    /// <param name="emailRequest"></param>
    /// <returns></returns>
    public async Task<string> SendEmailAsync(EmailRequestModel emailRequest)
    {
        //Verifica se recebedor está vazio
        if (string.IsNullOrWhiteSpace(emailRequest.To))
        {
            _logger.LogError("O campo 'To' do email é nulo ou vazio.");
            return $"Erro:O campo 'To' do email é nulo ou vazio.";
        }
        //biblioteca para criar o email (destinatario, corpo, assunto, anexos)
        var message = new MimeMessage();
        //Adicionando no objeto a identificação de quem está enviando o email 
        message.From.Add(new MailboxAddress(_smtpSettings.SenderName, _smtpSettings.SenderEmail));

        var recipients = emailRequest.To.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var invalidRecipients = new List<string>();
        var validRecipients = new List<MailboxAddress>();

        //Validação de formato
        foreach (var recipient in recipients)
        {
            if (!MailboxAddress.TryParse(recipient, out var mailboxAddress))
            {
                invalidRecipients.Add(recipient);
                continue;
            }

            var validation = await ValidateEmailAsync(recipient);
            if (!validation.DomainExists)
            {
                _logger.LogWarning("Domínio inválido ou inexistente para o e-mail: {Recipient} ({Message})", recipient, validation.Message);
                invalidRecipients.Add(recipient);
                continue;
            }

            validRecipients.Add(mailboxAddress);

        }

        if (invalidRecipients.Count > 0)
        {
            var invalidList = string.Join(", ", invalidRecipients);
            _logger.LogError("Um ou mais e-mails possuem formato inválido: {InvalidList}", invalidList);
        }

        if (validRecipients.Count == 0)
        {
            _logger.LogError("Nenhum destinatário válido foi encontrado para envio.");
        }

        // CRIAÇÃO DO CONTEÚDO (Corpo e Anexos)
        message.Subject = emailRequest.Subject;
        var multipart = new Multipart("Mixed");
        multipart.Add(new TextPart("plain") { Text = emailRequest.Body });

        //Adicionando os anexos, caso existam
        var streams = new List<Stream>();

        if (emailRequest.Attachments != null)
        {
            foreach (var attachment in emailRequest.Attachments)
            {
                var stream = attachment.OpenReadStream();
                streams.Add(stream);

                var attachmentPart = new MimePart()
                {
                    Content = new MimeContent(stream, ContentEncoding.Default),
                    ContentDisposition = new ContentDisposition(ContentDisposition.Attachment),
                    ContentTransferEncoding = ContentEncoding.Base64,
                    FileName = attachment.FileName
                };

                multipart.Add(attachmentPart);
            }
        }

        message.Body = multipart;

        // Remove todos os destinatários do MimeMessage.To, pois eles serão enviados individualmente
        message.To.Clear();

        //CONEXÃO E ENVIO INDIVIDUAL
        using var client = new MailKit.Net.Smtp.SmtpClient();
        var sentRecipients = new List<string>();
        var failedRecipients = new List<string>();

        try
        {
            // Define segurança com base no appsettings
            var socketOptions = _smtpSettings.UseSsl
                ? SecureSocketOptions.SslOnConnect // porta 465 - outlook
                : SecureSocketOptions.StartTls;    // porta 587 - gmail e outros

            //estabelece a conexão com o servidor SMTP
            await client.ConnectAsync(_smtpSettings.Server, _smtpSettings.Port, socketOptions);
            //se o servidor SMTP exigir autenticação, autentica
            await client.AuthenticateAsync(_smtpSettings.Username, _smtpSettings.Password);

            // Itera sobre cada destinatário válido para o envio
            foreach (var recipient in validRecipients)
            {
                // Lista de destinatários para esta transação SMTP (apenas 1 item)
                var individualRecipients = new List<MailboxAddress> { recipient };

                try
                {
                    // Usa a sobrecarga de SendAsync que especifica os destinatários SMTP, 
                    // ignorando o header To do MimeMessage para a transação.
                    await client.SendAsync(message, (MailboxAddress)message.From[0], individualRecipients);

                    sentRecipients.Add(recipient.Address);
                    _logger.LogInformation("Email enviado com sucesso para: {Recipient}", recipient.Address);
                }
                catch (MailKit.Net.Smtp.SmtpCommandException sex)
                {
                    // Captura falhas de destinatário (ex: 550 Mailbox Not Found)
                    string recipientAddress = sex.Mailbox?.Address ?? recipient.Address;
                    failedRecipients.Add(recipientAddress);

                    if (sex.StatusCode == MailKit.Net.Smtp.SmtpStatusCode.MailboxUnavailable)
                    {
                        _logger.LogWarning(sex, "Destinatário rejeitado (550). Endereço: {RecipientAddress}", recipientAddress);
                    }
                    else
                    {
                        _logger.LogWarning(sex, "Falha de SMTP para o destinatário: {RecipientAddress}. Código: {StatusCode}", recipientAddress, sex.StatusCode);
                    }
                    // O catch interno permite que o loop continue para o próximo destinatário.
                }
                catch (Exception ex)
                {
                    // Captura outras falhas menos comuns por destinatário
                    failedRecipients.Add(recipient.Address);
                    _logger.LogError(ex, "Falha desconhecida no envio para: {RecipientAddress}", recipient.Address);
                }
            }
            //desconecta do servidor SMTP
            await client.DisconnectAsync(true);
            var failList = string.Join(", ", failedRecipients);
            var successList = string.Join(", ", sentRecipients);

            if (invalidRecipients.Count == 0 && sentRecipients.Count > 0)
            {
                return "OK"; // Retorno de sucesso
            }
            else if (invalidRecipients.Count !=0 && sentRecipients.Count > 0)
            {
                // Sucesso Parcial            
                // Retorna uma string detalhada sobre o que falhou
                return $"Envio Parcial";
            }
            else
            {
                return $"Falha total";
            }
        }
        catch (Exception ex)
        {
            // Este catch captura erros na CONEXÃO ou AUTENTICAÇÃO (erros graves antes ou durante o envio)
            _logger.LogError(ex, "Falha crítica na conexão, autenticação SMTP ou erro geral.");
            return $"Erro Crítico na Conexão/Autenticação: {ex.Message}";
        }
        finally
        {
            //libera memória utilizada pelos anexos
            foreach (var stream in streams)
            {
                stream.Dispose();
            }
        }
    }
    // ===========================================================
    //  MÉTODO DE VALIDAÇÃO DE E-MAIL
    // ===========================================================
    /// <summary>
    /// Valida se o endereço de e-mail é sintaticamente correto e se o domínio possui registro MX (aceita e-mails).
    /// </summary>
    /// <param name="email">Endereço de e-mail a validar</param>
    /// <returns>Resultado contendo validade e motivo</returns>
    public async Task<EmailValidationResult> ValidateEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var result = new EmailValidationResult
        {
            Email = email,
            IsSyntaxValid = false,
            DomainExists = false
        };

        // Validação de formato
        if (!MailboxAddress.TryParse(email, out _))
        {
            result.Message = "Formato de e-mail inválido.";
            return result;
        }
        result.IsSyntaxValid = true;

        // Validação de domínio via DNS/MX
        try
        {
            var domain = email.Split('@').LastOrDefault();
            if (string.IsNullOrWhiteSpace(domain))
            {
                result.Message = "Domínio ausente no e-mail.";
                return result;
            }

            var lookup = new LookupClient();
            var dnsResult = await lookup.QueryAsync(domain, QueryType.MX, cancellationToken: cancellationToken);

            if (dnsResult.Answers.MxRecords().Any())
            {
                result.DomainExists = true;
                result.Message = "Domínio válido com registros MX.";
            }
            else
            {
                result.Message = $"Domínio '{domain}' não possui registros MX. Verifique se o endereço está correto.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Erro ao validar domínio do e-mail: {Email}", email);
            result.Message = $"Erro durante a verificação do domínio: {ex.Message}";
        }

        return result;
    }
}
