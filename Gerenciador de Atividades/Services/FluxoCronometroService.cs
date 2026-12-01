using CommunityToolkit.Mvvm.Messaging;
using Gerenciador_de_Atividades.Helpers;
using Gerenciador_de_Atividades.Models;
using Wpf.Ui.Controls;

namespace Gerenciador_de_Atividades.Services;

public interface IFluxoCronometroService
{
    /// <summary>Inicia o cronômetro na atividade (ou pausa, se já for ela). Atividade de outro dia: oferece repetir hoje.</summary>
    Task AlternarAsync(Atividade atividade);

    /// <summary>Pausa e soma o tempo; se o tempo parecer esquecido, pergunta antes de somar.</summary>
    Task PausarAsync();
}

/// <summary>Interações com o usuário em torno do cronômetro (usadas pela grade, pelo painel e pela barra superior).</summary>
public class FluxoCronometroService(
    ICronometroService cronometro,
    IAtividadeService atividades,
    IDialogoService dialogos,
    INotificacaoService notificacao,
    IMessenger mensageiro,
    TimeProvider relogio) : IFluxoCronometroService
{
    public async Task AlternarAsync(Atividade atividade)
    {
        if (cronometro.AtividadeId == atividade.Id)
        {
            await PausarAsync();
            return;
        }

        var alvo = atividade.Id;
        var hoje = DateOnly.FromDateTime(relogio.GetLocalNow().DateTime);

        if (atividade.Data is null)
        {
            // Sem data (issue #10): começou a fazer agora, então o dia é hoje.
            atividades.DefinirData(atividade.Id, hoje);
            atividade.Data = hoje;
            notificacao.Info("A atividade estava sem data e foi colocada em hoje.");
            mensageiro.Send(new AtividadesAlteradasMensagem());
        }
        else if (atividade.Data != hoje)
        {
            var escolha = await dialogos.EscolherAsync(
                "Atividade de outro dia",
                $"Esta atividade é de {FormatoData.DiaEData(atividade.Data.Value)}. Quer criar uma cópia para hoje e cronometrar nela?",
                "Repetir hoje e iniciar",
                "Iniciar nesta mesmo");

            if (escolha == ContentDialogResult.None)
            {
                return;
            }

            if (escolha == ContentDialogResult.Primary)
            {
                if (await dialogos.PerguntarCopiarSubtarefasAsync([atividade]) is not bool comSubtarefas)
                {
                    return;
                }

                var copia = atividades.CriarCopiaParaHoje(atividade, out var aviso, comSubtarefas);
                if (aviso is not null)
                {
                    notificacao.Aviso($"{aviso} Edite a atividade antes de cronometrar.");
                    return;
                }

                alvo = atividades.Salvar(copia).Id;
                mensageiro.Send(new AtividadesAlteradasMensagem());
            }
        }

        if (cronometro.Ativo)
        {
            await PausarAsync();
            if (cronometro.Ativo)
            {
                return; // o usuário cancelou a pausa do cronômetro anterior
            }
        }

        cronometro.Iniciar(alvo);
    }

    public async Task PausarAsync()
    {
        if (!cronometro.Ativo)
        {
            return;
        }

        var somar = true;
        if (cronometro.DuracaoSuspeita(out var motivo))
        {
            var escolha = await dialogos.EscolherAsync(
                "Cronômetro ligado por muito tempo",
                $"{motivo} Somar esse tempo à atividade?",
                "Somar",
                "Descartar");

            if (escolha == ContentDialogResult.None)
            {
                return;
            }

            somar = escolha == ContentDialogResult.Primary;
        }

        var descricao = cronometro.Descricao;
        var segundos = cronometro.Pausar(somar);

        if (somar)
        {
            notificacao.Sucesso($"{Tempo.FormatarHHMMSS(segundos)} somados a \"{descricao}\".", "Cronômetro pausado");
        }
        else
        {
            notificacao.Info("Tempo do cronômetro descartado.", "Cronômetro parado");
        }
    }
}
