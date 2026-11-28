using System.Net;
using System.Net.Mail;
using DayView.Application.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DayView.Infrastructure.Email;

/// <summary>Configurações lidas da seção "Email" do appsettings.json.</summary>
public class OpcoesEmail
{
    public string? Servidor { get; set; }
    public int Porta { get; set; } = 587;
    public string? Usuario { get; set; }
    public string? Senha { get; set; }
    public bool UsarSsl { get; set; } = true;
    public string Remetente { get; set; } = "no-reply@dayview.local";
    public string UrlSite { get; set; } = "http://localhost:5000";
}

internal static class LinkRedefinicao
{
    public static string Montar(string urlSite, string email, string token)
    {
        return $"{urlSite.TrimEnd('/')}/?token={Uri.EscapeDataString(token)}&email={Uri.EscapeDataString(email)}";
    }
}

/// <summary>
/// Versão para estudar/desenvolver: não envia e-mail de verdade,
/// apenas mostra o link no terminal onde a API está rodando.
/// </summary>
public class EnviadorEmailConsole : IEnviadorEmail
{
    private readonly OpcoesEmail _opcoes;
    private readonly ILogger<EnviadorEmailConsole> _logger;

    public EnviadorEmailConsole(IOptions<OpcoesEmail> opcoes, ILogger<EnviadorEmailConsole> logger)
    {
        _opcoes = opcoes.Value;
        _logger = logger;
    }

    public Task EnviarRedefinicaoSenhaAsync(string nome, string email, string token)
    {
        var link = LinkRedefinicao.Montar(_opcoes.UrlSite, email, token);
        _logger.LogWarning("E-MAIL (simulado) para {Email} - link para redefinir a senha: {Link}", email, link);
        return Task.CompletedTask;
    }
}

/// <summary>Envia o e-mail de verdade por SMTP (use quando preencher a seção "Email" do appsettings).</summary>
public class EnviadorEmailSmtp : IEnviadorEmail
{
    private readonly OpcoesEmail _opcoes;

    public EnviadorEmailSmtp(IOptions<OpcoesEmail> opcoes)
    {
        _opcoes = opcoes.Value;
    }

    public async Task EnviarRedefinicaoSenhaAsync(string nome, string email, string token)
    {
        var link = LinkRedefinicao.Montar(_opcoes.UrlSite, email, token);
        var nomeSeguro = WebUtility.HtmlEncode(nome);

        var corpo = $"<p>Olá, {nomeSeguro}!</p>" +
                    $"<p>Para criar uma nova senha no Day View, clique no link abaixo (vale por 30 minutos):</p>" +
                    $"<p><a href=\"{link}\">Criar nova senha</a></p>" +
                    "<p>Se não foi você que pediu, pode ignorar este e-mail.</p>";

        using var cliente = new SmtpClient(_opcoes.Servidor, _opcoes.Porta) { EnableSsl = _opcoes.UsarSsl };
        if (!string.IsNullOrEmpty(_opcoes.Usuario))
            cliente.Credentials = new NetworkCredential(_opcoes.Usuario, _opcoes.Senha);

        using var mensagem = new MailMessage(_opcoes.Remetente, email, "Day View - nova senha", corpo)
        {
            IsBodyHtml = true
        };
        await cliente.SendMailAsync(mensagem);
    }
}
