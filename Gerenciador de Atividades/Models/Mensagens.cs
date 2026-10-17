namespace Gerenciador_de_Atividades.Models;

/// <summary>Enviada (via IMessenger) sempre que o ciclo atual muda ou é renomeado.</summary>
public sealed record CicloAtualAlteradoMensagem(Ciclo Ciclo);

/// <summary>Enviada sempre que atividades são criadas, alteradas, excluídas ou (des)marcadas como registradas.</summary>
public sealed record AtividadesAlteradasMensagem;

/// <summary>Mudou a escolha de quais filtros ficam fixados na barra (tarefa 41).</summary>
public sealed record FiltrosNaBarraAlteradosMensagem;
