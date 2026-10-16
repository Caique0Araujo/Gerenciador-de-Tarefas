using Gerenciador_de_Atividades.Models;

namespace Gerenciador_de_Atividades.ViewModels;

/// <summary>Status escolhido no seletor de status (Views/Controles/SeletorStatus) para um item (linha ou cartão).</summary>
public sealed record EscolhaStatus(object? Item, StatusAtividade Status);
