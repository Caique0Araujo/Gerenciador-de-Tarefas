# 16 – Chave de agrupamento

**Fase:** 1 – MVP · **Status:** ✅ Concluída · **Depende de:** 04 · **Referência:** CLAUDE.md §7 regra 7

## Objetivo
Serviço que calcula a chave usada para somar atividades nos relatórios e na daily.

## Escopo
- [x] `Services/AgrupamentoService.cs`: `ObterChave(Atividade)` → se a descrição começa com código de card (regex da configuração), a chave é o código normalizado (`FSL-123`); senão, descrição normalizada + projeto (quando houver).
- [x] Normalização: trim, espaços múltiplos → um, sem acentos, maiúsculas para comparação; manter um "rótulo de exibição" legível (a descrição mais recente do grupo).
- [x] Ler o padrão do código das Configurações (padrão `^([A-Za-z]+)-(\d+)`).
- [x] Testes cobrindo códigos, descrições sem código, acentos/maiúsculas e mesma descrição em projetos diferentes.

## Arquivos previstos
- `Services/AgrupamentoService.cs`
- Testes: `AgrupamentoServiceTests.cs`

## Critérios de aceite
- [x] `FSL-123 – Ajuste` e `fsl-123 - Testes` geram a mesma chave.
- [x] `Planejar treinamento` e `planejar  treinamento ` geram a mesma chave.
- [x] A mesma descrição sem código em projetos diferentes gera chaves diferentes.

## Notas de implementação
- `Services/AgrupamentoService.cs`: `ObterChave`, `ExtrairCodigo`, `Agrupar` (retorna `GrupoAtividades` com total, pendente, primeiro/último dia e a atividade mais recente).
- Chave: `CARD:FSL-123` quando há código; senão `TXT:<descrição normalizada>|P:<projeto>`.
- O padrão do código é sempre ancorado no início da descrição; padrão inválido na configuração cai no padrão `^([A-Za-z]+)-(\d+)` (com aviso no log).
- `ValidarPadrao` já pronto para a tela de Configurações (tarefa 20).
- Verificado pelo usuário em 12/10/2026.
