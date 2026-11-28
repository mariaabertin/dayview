using System.Security.Cryptography;
using System.Text;
using DayView.Application.Comum;
using DayView.Application.Dtos;
using DayView.Application.Interfaces;
using DayView.Domain.Entities;
using DayView.Domain.Exceptions;

namespace DayView.Application.Servicos;

/// <summary>UC1 – cadastro, login e redefinição de senha.</summary>
public class AuthService
{
    private readonly IUsuarioRepositorio _usuarios;
    private readonly IHashSenha _hash;
    private readonly ITokenService _tokens;
    private readonly IEnviadorEmail _email;

    public AuthService(IUsuarioRepositorio usuarios, IHashSenha hash, ITokenService tokens, IEnviadorEmail email)
    {
        _usuarios = usuarios;
        _hash = hash;
        _tokens = tokens;
        _email = email;
    }

    /// <summary>UC1.1 – Incluir perfil. Também cria o quadro padrão (RN17).</summary>
    public async Task<UsuarioResponse> CadastrarAsync(CadastroRequest req)
    {
        var nome = Validacoes.ValidarNome(req.Nome);
        var email = Validacoes.ValidarEmail(req.Email);
        Validacoes.ValidarSenha(req.Senha);

        if (req.Senha != req.ConfirmacaoSenha)
            throw new ErroNegocioException("A senha e a confirmação não coincidem.");

        if (await _usuarios.ObterPorEmailAsync(email) != null)
            throw new ConflitoException("E-mail já cadastrado.");

        var usuario = new Usuario
        {
            Nome = nome,
            Email = email,
            SenhaHash = _hash.Gerar(req.Senha!)
        };
        usuario.Quadros.Add(new Quadro { Nome = "Meu Quadro", UsuarioId = usuario.Id });

        await _usuarios.AdicionarAsync(usuario);
        return Mapeador.ParaResposta(usuario);
    }

    /// <summary>UC1.2 – Efetuar login, com bloqueio temporário (RN04 e RN22).</summary>
    public async Task<LoginResponse> LoginAsync(LoginRequest req)
    {
        var email = (req.Email ?? "").Trim().ToLowerInvariant();
        if (email.Length == 0 || string.IsNullOrEmpty(req.Senha))
            throw new ErroNegocioException("Informe o e-mail e a senha.");

        var usuario = await _usuarios.ObterPorEmailAsync(email);
        if (usuario == null)
            throw new NaoAutenticadoException("E-mail ou senha incorretos.");

        // Está bloqueado?
        if (usuario.BloqueadoAte != null && usuario.BloqueadoAte > DateTime.UtcNow)
        {
            var minutos = (int)Math.Ceiling((usuario.BloqueadoAte.Value - DateTime.UtcNow).TotalMinutes);
            throw new AcessoBloqueadoException(
                $"Muitas tentativas erradas. Tente de novo em {minutos} minuto(s) ou use a opção \"Esqueci minha senha\".");
        }

        // Senha errada: conta a falha. A cada 5 falhas, bloqueia por 5 minutos x número da série (RN22).
        if (!_hash.Verificar(req.Senha, usuario.SenhaHash))
        {
            usuario.FalhasLogin++;
            if (usuario.FalhasLogin % 5 == 0)
            {
                var minutosDeBloqueio = 5 * (usuario.FalhasLogin / 5);
                usuario.BloqueadoAte = DateTime.UtcNow.AddMinutes(minutosDeBloqueio);
            }
            await _usuarios.AtualizarAsync(usuario);
            throw new NaoAutenticadoException("E-mail ou senha incorretos.");
        }

        // Login correto: zera o contador.
        usuario.FalhasLogin = 0;
        usuario.BloqueadoAte = null;
        await _usuarios.AtualizarAsync(usuario);

        var (token, expiraEm) = _tokens.Gerar(usuario);
        return new LoginResponse(token, expiraEm, Mapeador.ParaResposta(usuario));
    }

    /// <summary>UC1.3 (passos 1 a 5) – pede o link de redefinição por e-mail.</summary>
    public async Task EsqueciSenhaAsync(EsqueciSenhaRequest req)
    {
        var email = Validacoes.ValidarEmail(req.Email);
        var usuario = await _usuarios.ObterPorEmailAsync(email);

        // Se o e-mail não existe, não fazemos nada e não avisamos (para não revelar quem tem conta).
        if (usuario == null)
            return;

        // Só pode pedir um novo link depois de 5 minutos (RN23).
        if (usuario.UltimoEnvioRedefinicao != null)
        {
            var espera = TimeSpan.FromMinutes(5) - (DateTime.UtcNow - usuario.UltimoEnvioRedefinicao.Value);
            if (espera > TimeSpan.Zero)
            {
                var minutos = (int)Math.Ceiling(espera.TotalMinutes);
                throw new ErroNegocioException($"Aguarde {minutos} minuto(s) para pedir um novo link.");
            }
        }

        // UC1.3.1 – gera o link: um código aleatório, válido por 30 minutos (RN23).
        var token = GerarToken();
        usuario.TokenRedefinicaoHash = CalcularSha256(token);
        usuario.TokenRedefinicaoExpiraEm = DateTime.UtcNow.AddMinutes(30);
        usuario.UltimoEnvioRedefinicao = DateTime.UtcNow;
        await _usuarios.AtualizarAsync(usuario);

        try
        {
            await _email.EnviarRedefinicaoSenhaAsync(usuario.Nome, usuario.Email, token);
        }
        catch (Exception ex)
        {
            // Falhou o envio: invalida o link e avisa o usuário.
            usuario.TokenRedefinicaoHash = null;
            usuario.TokenRedefinicaoExpiraEm = null;
            usuario.UltimoEnvioRedefinicao = null;
            await _usuarios.AtualizarAsync(usuario);
            throw new ServicoIndisponivelException("Não foi possível enviar o e-mail de redefinição. Tente novamente.", ex);
        }
    }

    /// <summary>UC1.3 (passos 6 a 9) – define a nova senha usando o link recebido.</summary>
    public async Task RedefinirSenhaAsync(RedefinirSenhaRequest req)
    {
        var email = Validacoes.ValidarEmail(req.Email);
        var usuario = await _usuarios.ObterPorEmailAsync(email);

        var linkValido = usuario != null
                         && usuario.TokenRedefinicaoHash != null
                         && usuario.TokenRedefinicaoExpiraEm > DateTime.UtcNow
                         && usuario.TokenRedefinicaoHash == CalcularSha256(req.Token ?? "");

        if (!linkValido || usuario == null)
            throw new ErroNegocioException("Link inválido ou expirado. Peça um novo link.");

        Validacoes.ValidarSenha(req.NovaSenha);
        if (req.NovaSenha != req.ConfirmacaoSenha)
            throw new ErroNegocioException("A senha e a confirmação não coincidem.");

        // RN24: a nova senha precisa ser diferente da atual.
        if (_hash.Verificar(req.NovaSenha!, usuario.SenhaHash))
            throw new ErroNegocioException("A nova senha deve ser diferente da atual.");

        usuario.SenhaHash = _hash.Gerar(req.NovaSenha!);
        usuario.TokenRedefinicaoHash = null;       // o link só vale uma vez
        usuario.TokenRedefinicaoExpiraEm = null;
        usuario.FalhasLogin = 0;
        usuario.BloqueadoAte = null;
        await _usuarios.AtualizarAsync(usuario);
    }

    private static string GerarToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes).Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }

    private static string CalcularSha256(string texto)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(texto)));
    }
}
