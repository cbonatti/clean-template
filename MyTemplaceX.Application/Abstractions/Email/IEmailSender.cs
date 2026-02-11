namespace MyTemplaceX.Application.Abstractions.Email;

/// <summary>
/// Serviço genérico para envio de emails.
/// Pode ser registrado como singleton pois não mantém estado específico por requisição.
/// </summary>
public interface IEmailSender
{
    /// <summary>
    /// Envia um email genérico.
    /// </summary>
    /// <param name="to">Email do destinatário</param>
    /// <param name="subject">Assunto do email</param>
    /// <param name="htmlBody">Corpo do email em HTML</param>
    /// <param name="from">Email remetente (opcional, usa o padrão se não fornecido)</param>
    /// <param name="cancellationToken">Token de cancelamento</param>
    /// <returns>True se o email foi enviado com sucesso, false caso contrário</returns>
    Task<bool> SendEmailAsync(
        string to,
        string subject,
        string htmlBody,
        string? from = null,
        CancellationToken cancellationToken = default);
}
