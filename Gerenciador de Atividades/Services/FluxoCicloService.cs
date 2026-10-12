using Gerenciador_de_Atividades.Models;

namespace Gerenciador_de_Atividades.Services;

public interface IFluxoCicloService
{
    /// <summary>Na primeira execução (sem ciclos), pede o nome do primeiro ciclo até que seja informado.</summary>
    Task GarantirCicloAtualAsync();

    /// <summary>Pergunta o nome (com sugestão) e inicia um novo ciclo como atual. Retorna o ciclo, ou nulo se cancelado.</summary>
    Task<Ciclo?> IniciarNovoCicloAsync();
}

/// <summary>Interações com o usuário que envolvem ciclos (usadas pela barra superior e pela página Ciclos).</summary>
public class FluxoCicloService(ICicloService ciclos, IDialogoService dialogos, INotificacaoService notificacao) : IFluxoCicloService
{
    public async Task GarantirCicloAtualAsync()
    {
        while (ciclos.ObterAtual() is null)
        {
            var nome = await dialogos.PedirNomeCicloAsync(
                "Bem-vindo! Qual é o ciclo atual?",
                "Ciclo é o período em que você agrupa as atividades (por exemplo, a sprint). Novas atividades entram no ciclo atual, e você pode iniciar o próximo quando quiser.",
                ciclos.SugerirProximoNome(),
                "Começar",
                nome => ciclos.ValidarNome(nome),
                permiteCancelar: false);

            if (nome is not null)
            {
                ciclos.IniciarNovo(nome);
                notificacao.Sucesso($"Ciclo \"{nome}\" criado. Bom trabalho!");
            }
        }
    }

    public async Task<Ciclo?> IniciarNovoCicloAsync()
    {
        var nome = await dialogos.PedirNomeCicloAsync(
            "Iniciar novo ciclo",
            "O novo ciclo passa a ser o atual: as próximas atividades serão vinculadas a ele. Os ciclos anteriores continuam disponíveis nos filtros e relatórios.",
            ciclos.SugerirProximoNome(),
            "Iniciar ciclo",
            nome => ciclos.ValidarNome(nome));

        if (nome is null)
        {
            return null;
        }

        var ciclo = ciclos.IniciarNovo(nome);
        notificacao.Sucesso($"Ciclo \"{ciclo.Nome}\" iniciado e definido como atual.");
        return ciclo;
    }
}
