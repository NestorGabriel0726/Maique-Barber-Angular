using System.Security.Cryptography;
using System.Text;
using MaiqueBarber.Api.Data;
using MaiqueBarber.Api.Data.Repositories;
using MaiqueBarber.Api.DTOs;
using Microsoft.AspNetCore.Identity;

namespace MaiqueBarber.Api.Services;

public sealed class EquipeService(UsuarioRepository usuarios, AgendaRepository agenda, TimeProvider clock)
{
    private static readonly PasswordHasher<Usuario> Hasher = new();
    private const int MaximoAdicionais = 2;

    public async Task<bool> EhTitular(Guid id) => (await usuarios.BuscarTitular())?.Id == id;

    public async Task<Guid?> AgendaDoBarbeiro(Guid id)
    {
        var u = await usuarios.Buscar(id);
        if (u?.Papel != PapelUsuario.Barbeiro || u.SenhaHash.Length == 0)
            throw new ApiException(403, "Acesso de barbeiro necessário.");
        if (u.MembroEquipe) return id;
        await GarantirTitular(id);
        return null;
    }

    public async Task<(Guid? Id, string? Nome)> ResolverAgendaPublica(Guid? id)
    {
        if (id is null)
            return (null, (await usuarios.BuscarTitular())?.Nome);

        var u = await usuarios.Buscar(id.Value);
        if (u?.Papel == PapelUsuario.Barbeiro && u.SenhaHash.Length != 0)
        {
            if (u.MembroEquipe && u.AceitaReservas) return (u.Id, u.Nome);
            if (!u.MembroEquipe && await EhTitular(u.Id)) return (null, u.Nome);
        }
        throw new ApiException(404, "Barbeiro indisponível para novos agendamentos.");
    }

    public async Task<IReadOnlyList<ProfissionalResponse>> ListarPublico()
    {
        var resultado = new List<ProfissionalResponse>();
        var titular = await usuarios.BuscarTitular();
        if (titular is not null) resultado.Add(new(titular.Id, titular.Nome));
        resultado.AddRange((await usuarios.ListarEquipe())
            .Where(u => u.AceitaReservas && u.SenhaHash.Length != 0)
            .Select(u => new ProfissionalResponse(u.Id, u.Nome)));
        return resultado;
    }

    public async Task<EquipeResponse> ListarPainel(Guid autor)
    {
        if (!await EhTitular(autor)) return new(false, []);
        return new(true, (await usuarios.ListarEquipe()).Select(u =>
            new MembroEquipeResponse(u.Id, u.Nome, u.Email, u.AceitaReservas, u.SenhaHash.Length == 0)).ToList());
    }

    public async Task<ConviteEquipeResponse> Criar(Guid autor, CriarMembroRequest req)
    {
        ConviteEquipeResponse? convite = null;
        await Gravar(async () =>
        {
            await GarantirTitular(autor);
            var email = req.Email.Trim().ToLowerInvariant();
            if (req.Nome.Trim().Length == 0)
                throw new ApiException(400, "Informe o nome do barbeiro.");
            if (await usuarios.EmailExiste(email))
                throw new ApiException(409, "Este e-mail já tem cadastro ou convite.");
            var u = new Usuario
            {
                Id = Guid.NewGuid(), Nome = req.Nome.Trim(), Email = email, Papel = PapelUsuario.Barbeiro,
                MembroEquipe = true, CriadoEm = clock.GetUtcNow()
            };
            convite = GerarConvite(u);
            await usuarios.Inserir(u);
        });
        return convite!;
    }

    public async Task<ConviteEquipeResponse> Renovar(Guid autor, Guid id)
    {
        ConviteEquipeResponse? convite = null;
        await Gravar(async () =>
        {
            await GarantirTitular(autor);
            var u = await CarregarMembro(id);
            if (u.SenhaHash.Length != 0) throw new ApiException(409, "O barbeiro já ativou o perfil.");
            convite = GerarConvite(u);
            await usuarios.Salvar();
        });
        return convite!;
    }

    public Task Aceitar(AtivarConviteRequest req) => Gravar(async () =>
    {
        var u = await usuarios.CarregarPorConvite(Hash(req.Codigo));
        if (u is null || u.SenhaHash.Length != 0 || u.ConviteExpiraEm is null || u.ConviteExpiraEm <= clock.GetUtcNow())
            throw new ApiException(400, "Convite inválido ou expirado. Peça um novo link ao Maique.");
        u.SenhaHash = Hasher.HashPassword(u, req.Senha);
        u.ConviteHash = null;
        u.ConviteExpiraEm = null;
        await usuarios.Salvar();
    });

    public Task AtualizarDisponivel(Guid autor, Guid id, bool ativo) => Gravar(async () =>
    {
        await GarantirTitular(autor);
        var u = await CarregarMembro(id);
        if (ativo && u.SenhaHash.Length == 0)
            throw new ApiException(409, "O barbeiro ainda não aceitou o convite.");
        if (ativo && !u.AceitaReservas && await usuarios.ContarEquipeDisponivel() >= MaximoAdicionais)
            throw new ApiException(409, "Até dois barbeiros adicionais podem receber agendamentos.");
        u.AceitaReservas = ativo;
        await usuarios.Salvar();
    });

    private ConviteEquipeResponse GerarConvite(Usuario u)
    {
        var codigo = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var expira = clock.GetUtcNow().AddHours(24);
        u.ConviteHash = Hash(codigo);
        u.ConviteExpiraEm = expira;
        return new(u.Id, codigo, expira);
    }

    private static string Hash(string codigo) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(codigo)));

    private async Task GarantirTitular(Guid id)
    {
        if (!await EhTitular(id)) throw new ApiException(403, "Somente o titular pode administrar a barbearia.");
    }

    private async Task<Usuario> CarregarMembro(Guid id)
    {
        var u = await usuarios.CarregarParaEditar(id);
        if (u?.Papel != PapelUsuario.Barbeiro || !u.MembroEquipe)
            throw new ApiException(404, "Barbeiro da equipe não encontrado.");
        return u;
    }

    private async Task Gravar(Func<Task> acao)
    {
        try { await agenda.ExecutarEmTransacao(acao); }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException ex)
            when (ex.InnerException is Npgsql.PostgresException pg && pg.SqlState == Npgsql.PostgresErrorCodes.UniqueViolation)
        { throw new ApiException(409, "Já existe um cadastro para esse e-mail."); }
        catch (ConflitoPersistenciaException)
        { throw new ApiException(409, "Os dados da equipe mudaram. Atualize a página e tente novamente."); }
    }
}
