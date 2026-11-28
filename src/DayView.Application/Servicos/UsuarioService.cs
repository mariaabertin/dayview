using DayView.Application.Comum;
using DayView.Application.Dtos;
using DayView.Application.Interfaces;
using DayView.Domain.Exceptions;

namespace DayView.Application.Servicos;

/// <summary>UC2 – manutenção do perfil do usuário logado.</summary>
public class UsuarioService
{
    private readonly IUsuarioRepositorio _usuarios;
    private readonly IHashSenha _hash;

    public UsuarioService(IUsuarioRepositorio usuarios, IHashSenha hash)
    {
        _usuarios = usuarios;
        _hash = hash;
    }

    /// <summary>UC2.1 – Consultar perfil.</summary>
    public async Task<UsuarioResponse> ObterAsync(Guid usuarioId)
    {
        var usuario = await _usuarios.ObterPorIdAsync(usuarioId)
                      ?? throw new NaoEncontradoException("Usuário não encontrado.");
        return Mapeador.ParaResposta(usuario);
    }

    /// <summary>UC2.2 – Alterar perfil (só o nome; o e-mail não muda – RN26).</summary>
    public async Task<UsuarioResponse> AlterarNomeAsync(Guid usuarioId, AlterarPerfilRequest req)
    {
        var usuario = await _usuarios.ObterPorIdAsync(usuarioId)
                      ?? throw new NaoEncontradoException("Usuário não encontrado.");

        usuario.Nome = Validacoes.ValidarNome(req.Nome);
        await _usuarios.AtualizarAsync(usuario);
        return Mapeador.ParaResposta(usuario);
    }

    /// <summary>UC2.3 – Excluir perfil. Exige a senha e apaga tudo do usuário (RN27).</summary>
    public async Task ExcluirAsync(Guid usuarioId, ExcluirPerfilRequest req)
    {
        var usuario = await _usuarios.ObterPorIdAsync(usuarioId)
                      ?? throw new NaoEncontradoException("Usuário não encontrado.");

        if (string.IsNullOrEmpty(req.Senha) || !_hash.Verificar(req.Senha, usuario.SenhaHash))
            throw new ErroNegocioException("Senha incorreta.");

        await _usuarios.RemoverAsync(usuario);
    }
}
