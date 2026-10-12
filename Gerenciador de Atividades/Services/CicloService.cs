using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.Messaging;
using Gerenciador_de_Atividades.Data.Repositorios;
using Gerenciador_de_Atividades.Models;

namespace Gerenciador_de_Atividades.Services;

public interface ICicloService
{
    Ciclo? ObterAtual();

    List<Ciclo> Listar();

    List<CicloResumo> ListarResumo();

    /// <summary>Nome sugerido para o próximo ciclo ("Sprint 42" → "Sprint 43").</summary>
    string SugerirProximoNome();

    string? ValidarNome(string? nome, int? idIgnorar = null);

    /// <summary>Cria o ciclo e o torna o atual.</summary>
    Ciclo IniciarNovo(string nome);

    void DefinirAtual(int id);

    void Renomear(int id, string nome);

    /// <summary>Motivo pelo qual o ciclo não pode ser excluído, ou nulo se puder.</summary>
    string? MotivoParaNaoExcluir(int id);

    void Excluir(int id);
}

/// <summary>
/// Regras dos ciclos: sempre existe exatamente um ciclo atual (depois do primeiro cadastro),
/// nomes únicos, e ciclos com atividades (ou o atual) não podem ser excluídos.
/// </summary>
public partial class CicloService(ICicloRepositorio repositorio, IMessenger mensageiro) : ICicloService
{
    private const string NomePrimeiroCiclo = "Sprint 1";

    [GeneratedRegex(@"^(.*?)(\d+)(\D*)$")]
    private static partial Regex PadraoNumeroNoNome();

    public Ciclo? ObterAtual() => repositorio.ObterAtual();

    public List<Ciclo> Listar() => repositorio.Listar();

    public List<CicloResumo> ListarResumo() => repositorio.ListarResumo();

    public string SugerirProximoNome()
    {
        var ciclos = repositorio.Listar();
        return SugerirNomeSeguinte(ciclos.FirstOrDefault()?.Nome, ciclos.Select(c => c.Nome).ToList());
    }

    public string? ValidarNome(string? nome, int? idIgnorar = null) =>
        ValidacaoCadastros.ValidarNomeCiclo(nome, repositorio.Listar(), idIgnorar);

    public Ciclo IniciarNovo(string nome)
    {
        LancarSeInvalido(ValidarNome(nome));

        var ciclo = new Ciclo { Nome = nome.Trim(), Atual = true };
        repositorio.Inserir(ciclo);
        Notificar(ciclo.Id);
        return ciclo;
    }

    public void DefinirAtual(int id)
    {
        repositorio.DefinirAtual(id);
        Notificar(id);
    }

    public void Renomear(int id, string nome)
    {
        LancarSeInvalido(ValidarNome(nome, id));

        repositorio.Renomear(id, nome.Trim());
        if (repositorio.ObterAtual()?.Id == id)
        {
            Notificar(id);
        }
    }

    public string? MotivoParaNaoExcluir(int id)
    {
        var ciclo = repositorio.Obter(id);
        if (ciclo is null)
        {
            return "Ciclo não encontrado.";
        }

        if (ciclo.Atual)
        {
            return "O ciclo atual não pode ser excluído. Defina outro ciclo como atual antes.";
        }

        return repositorio.EmUso(id)
            ? "Este ciclo tem atividades vinculadas e não pode ser excluído."
            : null;
    }

    public void Excluir(int id)
    {
        LancarSeInvalido(MotivoParaNaoExcluir(id));
        repositorio.Excluir(id);
    }

    /// <summary>Incrementa o último número do nome, mantendo zeros à esquerda; sem número, acrescenta " 2".</summary>
    public static string SugerirNomeSeguinte(string? ultimoNome, ICollection<string> nomesExistentes)
    {
        string candidato;

        if (string.IsNullOrWhiteSpace(ultimoNome))
        {
            candidato = NomePrimeiroCiclo;
        }
        else
        {
            var nome = ultimoNome.Trim();
            var correspondencia = PadraoNumeroNoNome().Match(nome);

            if (correspondencia.Success && long.TryParse(correspondencia.Groups[2].Value, out var numero))
            {
                var digitos = correspondencia.Groups[2].Value.Length;
                candidato = correspondencia.Groups[1].Value
                    + (numero + 1).ToString(CultureInfo.InvariantCulture).PadLeft(digitos, '0')
                    + correspondencia.Groups[3].Value;
            }
            else
            {
                candidato = $"{nome} 2";
            }
        }

        // Garante que a sugestão não repita um nome já usado.
        return nomesExistentes.Any(n => string.Equals(n.Trim(), candidato, StringComparison.CurrentCultureIgnoreCase))
            ? SugerirNomeSeguinte(candidato, nomesExistentes)
            : candidato;
    }

    private void Notificar(int id)
    {
        var ciclo = repositorio.Obter(id);
        if (ciclo is not null)
        {
            mensageiro.Send(new CicloAtualAlteradoMensagem(ciclo));
        }
    }

    private static void LancarSeInvalido(string? erro)
    {
        if (erro is not null)
        {
            throw new InvalidOperationException(erro);
        }
    }
}
