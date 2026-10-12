# 04 – Modelos e repositórios

**Fase:** 0 – Base · **Status:** ✅ Concluída · **Depende de:** 03 · **Referência:** CLAUDE.md §3, §6.6

## Objetivo
Criar as entidades do domínio e o acesso a dados com Dapper.

## Escopo
- [x] Modelos em `Models/`: `Atividade`, `TipoAtividade`, `Projeto`, `Ciclo`, `Configuracao` (usar `DateOnly` para `Data`, `DateTime` para auditoria).
- [x] Type handlers do Dapper para `DateOnly` e `bool` ↔ `INTEGER`, registrados no startup.
- [x] Repositórios com interface (`IAtividadeRepositorio`, `ITipoRepositorio`, `IProjetoRepositorio`, `ICicloRepositorio`, `IConfiguracaoRepositorio`): CRUD + consultas necessárias (ex.: atividades por filtro, ciclo atual, descrições distintas para autocompletar).
- [x] `AtividadeRepositorio.Listar(FiltroAtividades)` com SQL montado dinamicamente e parametrizado (ciclo, período, projetos incluindo "Geral" = `ProjetoId IS NULL`, tipos, registrado, texto).
- [x] Preencher `CriadoEm`/`AlteradoEm` automaticamente.
- [x] Testes de integração dos repositórios usando banco SQLite temporário.

## Arquivos previstos
- `Models/*.cs`
- `Models/FiltroAtividades.cs`
- `Data/Repositorios/*.cs`
- `Data/DapperTypeHandlers.cs`

## Critérios de aceite
- [x] Todos os repositórios registrados no DI.
- [x] Testes cobrem inserir, atualizar, excluir e listar com cada filtro.
- [x] Nenhuma concatenação de valores do usuário em SQL (somente parâmetros).

## Notas de implementação
- Modelos: `TipoAtividade`, `Projeto` (com `Rotulo`), `Ciclo`, `Atividade` e `AtividadeDetalhe` (com nomes/cores de tipo, projeto e ciclo, e `ProjetoRotulo` = sigla, nome ou "Geral").
- `Configuracao` não virou classe: o repositório trabalha com chave/valor e as chaves estão em `Models/ChavesConfiguracao.cs`.
- Extras já úteis para as próximas tarefas: `AtividadeRepositorio.Restaurar` (desfazer exclusão, tarefa 13), `DefinirRegistrado` em lote (tarefa 15), `ListarDescricoesRecentes` (autocompletar, tarefa 11), `TipoRepositorio.AtualizarOrdem` (tarefa 06).
- Repositórios recebem `TimeProvider` para preencher `CriadoEm`/`AlteradoEm` (testes usam relógio fixo).
- Testes de integração com banco temporário: `Testes/Data/*` e `Testes/Infra/BancoTemporario.cs`.
- Build e testes confirmados pelo usuário no Visual Studio em 12/10/2026.
