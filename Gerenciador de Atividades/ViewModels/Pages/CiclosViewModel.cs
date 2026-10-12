using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Messaging;
using Gerenciador_de_Atividades.Helpers;
using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.Services;

namespace Gerenciador_de_Atividades.ViewModels.Pages;

/// <summary>Gerenciamento de ciclos: iniciar novo, definir atual, renomear e excluir.</summary>
public partial class CiclosViewModel : ViewModelBase
{
    private readonly ICicloService _ciclos;
    private readonly IFluxoCicloService _fluxo;
    private readonly IDialogoService _dialogos;
    private readonly INotificacaoService _notificacao;

    public CiclosViewModel(
        ICicloService ciclos,
        IFluxoCicloService fluxo,
        IDialogoService dialogos,
        INotificacaoService notificacao,
        IMessenger mensageiro)
    {
        _ciclos = ciclos;
        _fluxo = fluxo;
        _dialogos = dialogos;
        _notificacao = notificacao;

        // Se o ciclo atual mudar por outro lugar (ex.: barra superior), atualiza a lista.
        mensageiro.Register<CiclosViewModel, CicloAtualAlteradoMensagem>(this, static (vm, _) => vm.Carregar());
    }

    public ObservableCollection<CicloResumo> Ciclos { get; } = [];

    protected override void AoEntrar() => Carregar();

    private void Carregar()
    {
        Ciclos.Clear();
        foreach (var ciclo in _ciclos.ListarResumo())
        {
            Ciclos.Add(ciclo);
        }
    }

    [RelayCommand]
    private async Task IniciarNovo()
    {
        try
        {
            await _fluxo.IniciarNovoCicloAsync();
        }
        catch (Exception ex)
        {
            Falhou(ex);
        }

        Carregar();
    }

    [RelayCommand]
    private void DefinirAtual(CicloResumo? ciclo)
    {
        if (ciclo is null || ciclo.Atual)
        {
            return;
        }

        try
        {
            _ciclos.DefinirAtual(ciclo.Id);
            _notificacao.Sucesso($"\"{ciclo.Nome}\" agora é o ciclo atual.");
        }
        catch (Exception ex)
        {
            Falhou(ex);
        }

        Carregar();
    }

    [RelayCommand]
    private async Task Renomear(CicloResumo? ciclo)
    {
        if (ciclo is null)
        {
            return;
        }

        var nome = await _dialogos.PedirNomeCicloAsync(
            "Renomear ciclo",
            string.Empty,
            ciclo.Nome,
            "Salvar",
            n => _ciclos.ValidarNome(n, ciclo.Id));

        if (nome is null || nome == ciclo.Nome)
        {
            return;
        }

        try
        {
            _ciclos.Renomear(ciclo.Id, nome);
            _notificacao.Sucesso($"Ciclo renomeado para \"{nome}\".");
        }
        catch (Exception ex)
        {
            Falhou(ex);
        }

        Carregar();
    }

    [RelayCommand]
    private async Task Excluir(CicloResumo? ciclo)
    {
        if (ciclo is null)
        {
            return;
        }

        var motivo = _ciclos.MotivoParaNaoExcluir(ciclo.Id);
        if (motivo is not null)
        {
            await _dialogos.AlertarAsync("Não é possível excluir", motivo);
            return;
        }

        var confirmar = await _dialogos.ConfirmarAsync(
            "Excluir ciclo",
            $"Excluir o ciclo \"{ciclo.Nome}\"? Esta ação não pode ser desfeita.",
            "Excluir",
            perigoso: true);

        if (!confirmar)
        {
            return;
        }

        try
        {
            _ciclos.Excluir(ciclo.Id);
            _notificacao.Sucesso($"Ciclo \"{ciclo.Nome}\" excluído.");
        }
        catch (Exception ex)
        {
            Falhou(ex);
        }

        Carregar();
    }

    private void Falhou(Exception ex)
    {
        Log.Erro("Erro no gerenciamento de ciclos.", ex);
        _notificacao.Erro(ex.Message);
    }
}
