# 03 – Banco de dados SQLite, migrações e dados iniciais

**Fase:** 0 – Base · **Status:** ✅ Concluída · **Depende de:** 01 · **Referência:** CLAUDE.md §3, §6.3

## Objetivo
Criar o banco local com o esquema completo, um mecanismo simples de migração e os dados padrão.

## Escopo
- [x] `Data/Banco.cs`: resolve o caminho `%LOCALAPPDATA%\GerenciadorAtividades\atividades.db`, cria a pasta e fornece `SqliteConnection` (com `PRAGMA foreign_keys = ON`).
- [x] Migrador: tabela `VersaoSchema`; scripts SQL embutidos (`Data/Migracoes/001_Inicial.sql`, `002_...`) executados em ordem e em transação na inicialização.
- [x] Script `001_Inicial.sql` com as tabelas `TipoAtividade`, `Projeto`, `Ciclo`, `Atividade`, `Configuracao`, chaves estrangeiras e índices (`Atividade(CicloId)`, `Atividade(Data)`, `Projeto(Sigla)` único parcial quando não nulo, `Ciclo(Nome)` único).
- [x] Convenção de tipos: datas `TEXT` ISO (`yyyy-MM-dd`), data-hora `TEXT` ISO 8601, booleanos `INTEGER` 0/1, `DuracaoSegundos INTEGER`.
- [x] Dados iniciais (só na criação do banco): tipos **Melhorias, Impedimentos, Implementação (ExigeProjeto = 1), Reuniões, Outros** com cores distintas; projetos **Eagle Gestão (EG), FalconSL (FSL), Eagle Gestão WEB (EGW), Supper Gestor IA (SGI)**.
- [x] Configurações padrão: dias úteis = seg–sex; padrão do código do card = `^([A-Za-z]+)-(\d+)`; tema = sistema.
- [x] Executar o migrador no `OnStartup` antes de abrir a janela, com mensagem clara em caso de falha.

## Arquivos previstos
- `Data/Banco.cs`
- `Data/Migrador.cs`
- `Data/Migracoes/001_Inicial.sql`

## Critérios de aceite
- [x] Na primeira execução o arquivo `.db` é criado com todas as tabelas e os dados padrão.
- [x] Rodar o app de novo não duplica dados nem reexecuta scripts.
- [x] Adicionar um script `002` de teste é aplicado automaticamente (depois remover).
- [x] Tentar inserir dois projetos com a mesma sigla falha; dois projetos sem sigla funcionam.

## Notas de implementação
- `Data/Banco.cs` (`IBanco`), `Data/Migrador.cs` e `Data/Migracoes/001_Inicial.sql` (recurso embutido com nome lógico `Migracoes.NNN_Nome.sql`).
- Convenções de gravação centralizadas em `Data/FormatoBanco.cs`; leitura de `DateOnly`/`DateTime`/`bool` via handlers em `Data/DapperConfig.cs`.
- Unicidade garantida no banco: nome de tipo/projeto/ciclo (sem diferenciar maiúsculas), sigla quando preenchida, e no máximo um ciclo atual (índice único parcial).
- Exclusão de tipo/projeto/ciclo em uso é bloqueada pela chave estrangeira.
- `Migrador.Executar(scripts)` aceita uma lista de scripts, o que permitiu testar "script novo é aplicado" e "script com erro desfaz tudo" automaticamente (`MigradorTests`).
- Nenhum ciclo é criado na migração: o primeiro ciclo é pedido ao usuário na tarefa 08.
- Build e testes confirmados pelo usuário no Visual Studio em 12/10/2026.
