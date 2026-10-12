using System.Collections.ObjectModel;
using Gerenciador_de_Atividades.Data.Repositorios;
using Gerenciador_de_Atividades.Helpers;
using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.Services;

namespace Gerenciador_de_Atividades.ViewModels.Pages;

/// <summary>Cadastro de tipos de atividade: criar, editar, reordenar, ativar/desativar e excluir.</summary>
public partial class TiposViewModel(
    ITipoRepositorio repositorio,
    IDialogoService dialogos,
    INotificacaoService notificacao) : ViewModelBase
{
    public ObservableCollection<TipoAtividade> Tipos { get; } = [];

    protected override void AoEntrar() => Carregar();

    private void Carregar()
    {
        Tipos.Clear();
        foreach (var tipo in repositorio.Listar())
        {
            Tipos.Add(tipo);
        }
    }

    [RelayCommand]
    private async Task Novo()
    {
        var tipo = await dialogos.EditarTipoAsync(null, Tipos.ToList(), emUso: false);
        if (tipo is null)
        {
            return;
        }

        tipo.Ordem = Tipos.Count == 0 ? 1 : Tipos.Max(t => t.Ordem) + 1;
        Executar(() => repositorio.Inserir(tipo), $"Tipo \"{tipo.Nome}\" criado.");
    }

    [RelayCommand]
    private async Task Editar(TipoAtividade? tipo)
    {
        if (tipo is null)
        {
            return;
        }

        var editado = await dialogos.EditarTipoAsync(tipo, Tipos.ToList(), repositorio.EmUso(tipo.Id));
        if (editado is not null)
        {
            Executar(() => repositorio.Atualizar(editado), $"Tipo \"{editado.Nome}\" atualizado.");
        }
    }

    [RelayCommand]
    private void Subir(TipoAtividade? tipo) => Mover(tipo, -1);

    [RelayCommand]
    private void Descer(TipoAtividade? tipo) => Mover(tipo, +1);

    [RelayCommand]
    private void AlternarAtivo(TipoAtividade? tipo)
    {
        if (tipo is null)
        {
            return;
        }

        tipo.Ativo = !tipo.Ativo;
        Executar(
            () => repositorio.Atualizar(tipo),
            tipo.Ativo ? $"Tipo \"{tipo.Nome}\" reativado." : $"Tipo \"{tipo.Nome}\" desativado.");
    }

    [RelayCommand]
    private async Task Excluir(TipoAtividade? tipo)
    {
        if (tipo is null)
        {
            return;
        }

        if (repositorio.EmUso(tipo.Id))
        {
            if (!tipo.Ativo)
            {
                await dialogos.AlertarAsync("Tipo em uso", $"\"{tipo.Nome}\" tem atividades lançadas e não pode ser excluído. Ele já está desativado.");
                return;
            }

            var desativar = await dialogos.ConfirmarAsync(
                "Tipo em uso",
                $"\"{tipo.Nome}\" tem atividades lançadas e não pode ser excluído. Deseja desativá-lo? Ele deixa de aparecer nas novas atividades, mas continua no histórico.",
                "Desativar");

            if (desativar)
            {
                AlternarAtivo(tipo);
            }

            return;
        }

        var confirmar = await dialogos.ConfirmarAsync(
            "Excluir tipo",
            $"Excluir o tipo \"{tipo.Nome}\"? Esta ação não pode ser desfeita.",
            "Excluir",
            perigoso: true);

        if (confirmar)
        {
            Executar(() => repositorio.Excluir(tipo.Id), $"Tipo \"{tipo.Nome}\" excluído.");
        }
    }

    private void Mover(TipoAtividade? tipo, int deslocamento)
    {
        if (tipo is null)
        {
            return;
        }

        var lista = Tipos.ToList();
        var indice = lista.IndexOf(tipo);
        var destino = indice + deslocamento;
        if (indice < 0 || destino < 0 || destino >= lista.Count)
        {
            return;
        }

        (lista[indice], lista[destino]) = (lista[destino], lista[indice]);

        var novaOrdem = lista.Select((t, i) => (t.Id, Ordem: i + 1)).ToDictionary(x => x.Id, x => x.Ordem);
        Executar(() => repositorio.AtualizarOrdem(novaOrdem), mensagemSucesso: null);
    }

    private void Executar(Action acao, string? mensagemSucesso)
    {
        try
        {
            acao();
            if (mensagemSucesso is not null)
            {
                notificacao.Sucesso(mensagemSucesso);
            }
        }
        catch (Exception ex)
        {
            Log.Erro("Erro no cadastro de tipos.", ex);
            notificacao.Erro($"Não foi possível salvar: {ex.Message}");
        }
        finally
        {
            Carregar();
        }
    }
}
