using System.Collections.ObjectModel;
using Gerenciador_de_Atividades.Data.Repositorios;
using Gerenciador_de_Atividades.Helpers;
using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.Services;

namespace Gerenciador_de_Atividades.ViewModels.Pages;

/// <summary>Cadastro de projetos (sigla do Jira opcional).</summary>
public partial class ProjetosViewModel(
    IProjetoRepositorio repositorio,
    IDialogoService dialogos,
    INotificacaoService notificacao) : ViewModelBase
{
    public ObservableCollection<Projeto> Projetos { get; } = [];

    protected override void AoEntrar() => Carregar();

    private void Carregar()
    {
        Projetos.Clear();
        foreach (var projeto in repositorio.Listar())
        {
            Projetos.Add(projeto);
        }
    }

    [RelayCommand]
    private async Task Novo()
    {
        var projeto = await dialogos.EditarProjetoAsync(null, Projetos.ToList(), emUso: false);
        if (projeto is not null)
        {
            Executar(() => repositorio.Inserir(projeto), $"Projeto \"{projeto.Nome}\" criado.");
        }
    }

    [RelayCommand]
    private async Task Editar(Projeto? projeto)
    {
        if (projeto is null)
        {
            return;
        }

        var editado = await dialogos.EditarProjetoAsync(projeto, Projetos.ToList(), repositorio.EmUso(projeto.Id));
        if (editado is not null)
        {
            Executar(() => repositorio.Atualizar(editado), $"Projeto \"{editado.Nome}\" atualizado.");
        }
    }

    [RelayCommand]
    private void AlternarAtivo(Projeto? projeto)
    {
        if (projeto is null)
        {
            return;
        }

        projeto.Ativo = !projeto.Ativo;
        Executar(
            () => repositorio.Atualizar(projeto),
            projeto.Ativo ? $"Projeto \"{projeto.Nome}\" reativado." : $"Projeto \"{projeto.Nome}\" desativado.");
    }

    [RelayCommand]
    private async Task Excluir(Projeto? projeto)
    {
        if (projeto is null)
        {
            return;
        }

        if (repositorio.EmUso(projeto.Id))
        {
            if (!projeto.Ativo)
            {
                await dialogos.AlertarAsync("Projeto em uso", $"\"{projeto.Nome}\" tem atividades lançadas e não pode ser excluído. Ele já está desativado.");
                return;
            }

            var desativar = await dialogos.ConfirmarAsync(
                "Projeto em uso",
                $"\"{projeto.Nome}\" tem atividades lançadas e não pode ser excluído. Deseja desativá-lo? Ele deixa de aparecer nas novas atividades, mas continua no histórico.",
                "Desativar");

            if (desativar)
            {
                AlternarAtivo(projeto);
            }

            return;
        }

        var confirmar = await dialogos.ConfirmarAsync(
            "Excluir projeto",
            $"Excluir o projeto \"{projeto.Nome}\"? Esta ação não pode ser desfeita.",
            "Excluir",
            perigoso: true);

        if (confirmar)
        {
            Executar(() => repositorio.Excluir(projeto.Id), $"Projeto \"{projeto.Nome}\" excluído.");
        }
    }

    private void Executar(Action acao, string mensagemSucesso)
    {
        try
        {
            acao();
            notificacao.Sucesso(mensagemSucesso);
        }
        catch (Exception ex)
        {
            Log.Erro("Erro no cadastro de projetos.", ex);
            notificacao.Erro($"Não foi possível salvar: {ex.Message}");
        }
        finally
        {
            Carregar();
        }
    }
}
