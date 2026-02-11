using System.Text;

namespace MyTemplaceX.Application.Abstractions.Email.Templates;

/// <summary>
/// Classe estática para construção de templates de email HTML.
/// </summary>
public static class EmailTemplateBuilder
{
    /// <summary>
    /// Constrói o template base HTML para emails.
    /// </summary>
    public static string BuildBaseTemplate(string content, string? title = null)
    {
        StringBuilder html = new();
        html.AppendLine("<!DOCTYPE html>");
        html.AppendLine("<html lang=\"pt-BR\">");
        html.AppendLine("<head>");
        html.AppendLine("    <meta charset=\"UTF-8\">");
        html.AppendLine("    <meta name=\"viewport\" content=\"width=device-width, initial-scale=1.0\">");
        html.AppendLine($"    <title>{title ?? "Email"}</title>");
        html.AppendLine(GetBaseStyles());
        html.AppendLine("</head>");
        html.AppendLine("<body>");
        html.AppendLine("    <div class=\"container\">");
        html.AppendLine(content);
        html.AppendLine("    </div>");
        html.AppendLine("</body>");
        html.AppendLine("</html>");

        return html.ToString();
    }

    /// <summary>
    /// Constrói o template de notificação de tarefa.
    /// </summary>
    public static string BuildTaskNotificationTemplate(
        string recipientName,
        string taskTitle,
        string workflowName,
        string organizationSlug,
        Guid workflowRunId,
        string dashboardUrl,
        string? taskInstructions = null)
    {
        StringBuilder content = new();

        // Header
        content.AppendLine("        <div class=\"header\">");
        content.AppendLine("            <h1>Nova Tarefa Atribuída</h1>");
        content.AppendLine("        </div>");

        // Content
        content.AppendLine("        <div class=\"content\">");
        content.AppendLine($"            <p>Olá <strong>{EscapeHtml(recipientName)}</strong>,</p>");
        content.AppendLine("            <p>Uma nova tarefa foi atribuída a você.</p>");

        // Task Info
        content.AppendLine("            <div class=\"task-info\">");
        content.AppendLine("                <div class=\"task-meta\">");
        content.AppendLine($"                    <strong>Fluxo:</strong> {EscapeHtml(workflowName)}<br>");
        content.AppendLine($"                    <strong>Tarefa:</strong> {EscapeHtml(taskTitle)}");
        content.AppendLine("                </div>");
        content.AppendLine("            </div>");

        // Instructions
        if (!string.IsNullOrWhiteSpace(taskInstructions))
        {
            content.AppendLine("            <div class=\"instructions\">");
            content.AppendLine("                <h3>Instruções:</h3>");
            content.AppendLine($"                <p>{EscapeHtml(taskInstructions)}</p>");
            content.AppendLine("            </div>");
        }

        // Button
        string executionUrl = $"{dashboardUrl}/organizations/{organizationSlug}/executions/{workflowRunId}";
        content.AppendLine($"            <a href=\"{executionUrl}\" class=\"button\">Ver Tarefa</a>");
        content.AppendLine("        </div>");

        // Footer
        content.AppendLine("        <div class=\"footer\">");
        content.AppendLine("            <p>Este é um e-mail automático do Maestro. Por favor, não responda a este e-mail.</p>");
        content.AppendLine("        </div>");

        return BuildBaseTemplate(content.ToString(), "Nova Tarefa");
    }

    public static string BuildInvitationEmailHtml(string appName, string organizationName, string invitedByName, string invitedByEmail, string inviteLink)
    {
        StringBuilder content = new StringBuilder("<!DOCTYPE html>")
            .AppendLine("<html>")
            .AppendLine("<head><meta charset=\"utf-8\"></head>")
            .AppendLine("<body style=\"font-family: Arial, sans-serif; margin: 0; padding: 20px; background-color: #f4f4f4;\">")
            .AppendLine("<div style=\"max-width: 600px; margin: 0 auto; background-color: white; padding: 40px; border-radius: 8px;\">")
            .AppendLine($"<h1 style=\"text-align: center; color: #333;\">Junte-se a <strong>{organizationName}</strong> no <strong>{appName}</strong></h1>")
            .AppendLine("<p style=\"color: #333;\">Olá,</p>")
            .AppendLine($"<p style=\"color: #333;\"><strong>{invitedByName}</strong> (<a href=\"mailto:{invitedByEmail}\" style=\"color: #0066cc;\">{invitedByEmail}</a>) convidou você para se juntar à organização <strong>{organizationName}</strong> no <strong>{appName}</strong>.</p>")
            .AppendLine("<div style=\"text-align: center; margin: 32px 0;\">")
            .AppendLine($"<a href=\"{inviteLink}\" style=\"background-color: #000000; color: white; padding: 12px 24px; text-decoration: none; border-radius: 4px; display: inline-block; font-weight: bold;\">Aceitar</a>")
            .AppendLine("</div>")
            .AppendLine($"<p style=\"color: #333;\">ou copie e cole esta URL no seu navegador: <a href=\"{inviteLink}\" style=\"color: #0066cc;\">{inviteLink}</a></p>")
            .AppendLine("<hr style=\"border: 1px solid #eaeaea; margin: 26px 0;\">")
            .AppendLine("<p style=\"color: #666; font-size: 12px;\">Se você não estava esperando este convite, pode ignorar este e-mail.</p>")
            .AppendLine("</div>")
            .AppendLine("</body>")
            .AppendLine("</html>");
        return content.ToString();
    }

    public static string BuildRevokedInvitationEmailHtml(string appName, string organizationName)
    {
        StringBuilder content = new StringBuilder("<!DOCTYPE html>")
            .AppendLine("<html>")
            .AppendLine("<head><meta charset=\"utf-8\"></head>")
            .AppendLine("<body style=\"font-family: Arial, sans-serif; margin: 0; padding: 20px; background-color: #f4f4f4;\">")
            .AppendLine("<div style=\"max-width: 600px; margin: 0 auto; background-color: white; padding: 40px; border-radius: 8px;\">")
            .AppendLine($"<h1 style=\"text-align: center; color: #333;\">Convite Revogado</h1>")
            .AppendLine("<p style=\"color: #333;\">Olá,</p>")
            .AppendLine($"<p style=\"color: #333;\">O convite para se juntar à organização <strong>{organizationName}</strong> no <strong>{appName}</strong> foi revogado.</p>")
            .AppendLine("</div>")
            .AppendLine("</body>")
            .AppendLine("</html>");
        return content.ToString();
    }

    /// <summary>
    /// Constrói o HTML do email de verificação de endereço de e-mail.
    /// </summary>
    public static string BuildVerificationEmailHtml(string name, string otp, string verificationLink)
    {
        string safeName = EscapeHtml(name);
        string safeOtp = EscapeHtml(otp);
        return new StringBuilder("<!DOCTYPE html>")
            .AppendLine("<html>")
            .AppendLine("<head>")
            .AppendLine("    <meta charset=\"utf-8\">")
            .AppendLine("    <title>Verificação de E-mail</title>")
            .AppendLine("</head>")
            .AppendLine("<body style=\"font-family: Arial, sans-serif; line-height: 1.6; color: #333;\">")
            .AppendLine("    <div style=\"max-width: 600px; margin: 0 auto; padding: 20px;\">")
            .AppendLine("        <h1 style=\"text-align: center; color: #000;\">Verificação de E-mail</h1>")
            .AppendLine($"        <p>Olá {safeName},</p>")
            .AppendLine("        <p>Para completar seu cadastro, você precisa verificar seu endereço de e-mail.</p>")
            .AppendLine("        <div style=\"text-align: center; margin: 32px 0;\">")
            .AppendLine($"            <a href=\"{verificationLink}\" style=\"background-color: #000000; color: white; padding: 12px 24px; text-decoration: none; border-radius: 4px; display: inline-block;\">Verificar e-mail</a>")
            .AppendLine("        </div>")
            .AppendLine($"        <p>ou copie e cole esta URL no seu navegador: <a href=\"{verificationLink}\">{verificationLink}</a></p>")
            .AppendLine("        <p>Alternativamente, você pode usar esta senha de uso único na página de verificação:</p>")
            .AppendLine($"        <p><strong>{safeOtp}</strong></p>")
            .AppendLine("        <hr style=\"margin: 26px 0; border: none; border-top: 1px solid #eaeaea;\">")
            .AppendLine("        <p style=\"font-size: 12px; color: #666;\">Se você não deseja verificar seu e-mail ou não solicitou isso, apenas ignore e exclua esta mensagem.</p>")
            .AppendLine("    </div>")
            .AppendLine("</body>")
            .AppendLine("</html>")
            .ToString();
    }

    /// <summary>
    /// Constrói o HTML do email de boas-vindas após verificação.
    /// </summary>
    public static string BuildWelcomeEmailHtml(string name, string getStartedLink, string appName)
    {
        string safeName = EscapeHtml(name);
        string safeAppName = EscapeHtml(appName);
        return new StringBuilder("<!DOCTYPE html>")
            .AppendLine("<html>")
            .AppendLine("<head>")
            .AppendLine("    <meta charset=\"utf-8\">")
            .AppendLine($"    <title>Bem-vindo ao {safeAppName}!</title>")
            .AppendLine("</head>")
            .AppendLine("<body style=\"font-family: Arial, sans-serif; line-height: 1.6; color: #333;\">")
            .AppendLine("    <div style=\"max-width: 600px; margin: 0 auto; padding: 20px;\">")
            .AppendLine($"        <h1 style=\"text-align: center; color: #000;\">Bem-vindo ao {safeAppName}!</h1>")
            .AppendLine($"        <p>Olá {safeName},</p>")
            .AppendLine("        <p>Obrigado por se cadastrar! Estamos animados em tê-lo conosco. Sua conta foi criada com sucesso e você está pronto para começar a explorar nossa plataforma.</p>")
            .AppendLine("        <div style=\"text-align: center; margin: 32px 0;\">")
            .AppendLine($"            <a href=\"{getStartedLink}\" style=\"background-color: #000000; color: white; padding: 12px 24px; text-decoration: none; border-radius: 4px; display: inline-block;\">Começar</a>")
            .AppendLine("        </div>")
            .AppendLine("        <p>Se você tiver alguma dúvida ou precisar de ajuda, não hesite em entrar em contato com nossa equipe de suporte.</p>")
            .AppendLine("        <hr style=\"margin: 26px 0; border: none; border-top: 1px solid #eaeaea;\">")
            .AppendLine($"        <p style=\"font-size: 12px; color: #666;\">Você recebeu este e-mail porque se cadastrou no {safeAppName}.</p>")
            .AppendLine("    </div>")
            .AppendLine("</body>")
            .AppendLine("</html>")
            .ToString();
    }

    /// <summary>
    /// Constrói o HTML do email de instruções de redefinição de senha.
    /// </summary>
    public static string BuildPasswordResetEmailHtml(string name, string resetLink)
    {
        string safeName = EscapeHtml(name);
        return new StringBuilder("<!DOCTYPE html>")
            .AppendLine("<html>")
            .AppendLine("<head>")
            .AppendLine("    <meta charset=\"utf-8\">")
            .AppendLine("    <title>Reset password instructions</title>")
            .AppendLine("</head>")
            .AppendLine("<body style=\"font-family: Arial, sans-serif; line-height: 1.6; color: #333;\">")
            .AppendLine("    <div style=\"max-width: 600px; margin: 0 auto; padding: 20px;\">")
            .AppendLine("        <h1 style=\"text-align: center; color: #000;\">Reset password instructions</h1>")
            .AppendLine($"        <p>Olá {safeName},</p>")
            .AppendLine("        <p>Você solicitou a redefinição de senha. Clique no botão abaixo para criar uma nova senha:</p>")
            .AppendLine("        <div style=\"text-align: center; margin: 32px 0;\">")
            .AppendLine($"            <a href=\"{resetLink}\" style=\"background-color: #000000; color: white; padding: 12px 24px; text-decoration: none; border-radius: 4px; display: inline-block;\">Redefinir senha</a>")
            .AppendLine("        </div>")
            .AppendLine($"        <p>ou copie e cole esta URL no seu navegador: <a href=\"{resetLink}\">{resetLink}</a></p>")
            .AppendLine("        <p>Este link expira em 6 horas.</p>")
            .AppendLine("        <hr style=\"margin: 26px 0; border: none; border-top: 1px solid #eaeaea;\">")
            .AppendLine("        <p style=\"font-size: 12px; color: #666;\">Se você não solicitou a redefinição de senha, apenas ignore e exclua esta mensagem.</p>")
            .AppendLine("    </div>")
            .AppendLine("</body>")
            .AppendLine("</html>")
            .ToString();
    }

    /// <summary>
    /// Constrói o HTML do email de confirmação de alteração de e-mail.
    /// </summary>
    public static string BuildEmailChangeConfirmationEmailHtml(string name, string newEmail, string changeLink)
    {
        string safeName = EscapeHtml(name);
        string safeNewEmail = EscapeHtml(newEmail);
        return new StringBuilder("<!DOCTYPE html>")
            .AppendLine("<html>")
            .AppendLine("<head>")
            .AppendLine("    <meta charset=\"utf-8\">")
            .AppendLine("    <title>Confirm email change</title>")
            .AppendLine("</head>")
            .AppendLine("<body style=\"font-family: Arial, sans-serif; line-height: 1.6; color: #333;\">")
            .AppendLine("    <div style=\"max-width: 600px; margin: 0 auto; padding: 20px;\">")
            .AppendLine("        <h1 style=\"text-align: center; color: #000;\">Confirm email change</h1>")
            .AppendLine($"        <p>Olá {safeName},</p>")
            .AppendLine($"        <p>Você solicitou alterar seu endereço de e-mail para {safeNewEmail}. Clique no botão abaixo para confirmar:</p>")
            .AppendLine("        <div style=\"text-align: center; margin: 32px 0;\">")
            .AppendLine($"            <a href=\"{changeLink}\" style=\"background-color: #000000; color: white; padding: 12px 24px; text-decoration: none; border-radius: 4px; display: inline-block;\">Confirmar alteração</a>")
            .AppendLine("        </div>")
            .AppendLine($"        <p>ou copie e cole esta URL no seu navegador: <a href=\"{changeLink}\">{changeLink}</a></p>")
            .AppendLine("        <p>Este link expira em 6 horas.</p>")
            .AppendLine("        <hr style=\"margin: 26px 0; border: none; border-top: 1px solid #eaeaea;\">")
            .AppendLine("        <p style=\"font-size: 12px; color: #666;\">Se você não solicitou a alteração de e-mail, apenas ignore e exclua esta mensagem.</p>")
            .AppendLine("    </div>")
            .AppendLine("</body>")
            .AppendLine("</html>")
            .ToString();
    }

    private static string GetBaseStyles()
    {
        return @"    <style>
        body {
            font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, 'Helvetica Neue', Arial, sans-serif;
            line-height: 1.6;
            color: #333;
            max-width: 600px;
            margin: 0 auto;
            padding: 20px;
            background-color: #f5f5f5;
        }
        .container {
            background-color: #ffffff;
            border-radius: 8px;
            padding: 30px;
            box-shadow: 0 2px 4px rgba(0,0,0,0.1);
        }
        .header {
            border-bottom: 2px solid #e0e0e0;
            padding-bottom: 20px;
            margin-bottom: 30px;
        }
        .header h1 {
            color: #2563eb;
            margin: 0;
            font-size: 24px;
        }
        .content {
            margin-bottom: 30px;
        }
        .task-info {
            background-color: #f8f9fa;
            border-left: 4px solid #2563eb;
            padding: 15px;
            margin: 20px 0;
            border-radius: 4px;
        }
        .task-title {
            font-size: 20px;
            font-weight: 600;
            color: #1e293b;
            margin-bottom: 10px;
        }
        .task-meta {
            color: #64748b;
            font-size: 14px;
            margin-top: 10px;
        }
        .instructions {
            background-color: #fff7ed;
            border-left: 4px solid #f59e0b;
            padding: 15px;
            margin: 20px 0;
            border-radius: 4px;
        }
        .instructions h3 {
            margin-top: 0;
            color: #92400e;
            font-size: 16px;
        }
        .button {
            display: inline-block;
            background-color: #2563eb;
            color: #ffffff !important;
            padding: 12px 24px;
            text-decoration: none;
            border-radius: 6px;
            font-weight: 600;
            margin-top: 20px;
        }
        .button:hover {
            background-color: #1d4ed8;
        }
        .footer {
            margin-top: 30px;
            padding-top: 20px;
            border-top: 1px solid #e0e0e0;
            color: #64748b;
            font-size: 12px;
            text-align: center;
        }
    </style>";
    }

    private static string EscapeHtml(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;

        return text
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;")
            .Replace("\"", "&quot;")
            .Replace("'", "&#39;");
    }
}

