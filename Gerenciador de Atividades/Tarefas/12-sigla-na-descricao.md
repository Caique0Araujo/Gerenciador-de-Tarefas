# 12 – Detecção de projeto pela sigla e atalho de digitação

**Fase:** 1 – MVP · **Status:** ✅ Concluída · **Depende de:** 11 · **Referência:** CLAUDE.md §3.3 (Uso da sigla)

## Objetivo
Usar as siglas do Jira para preencher o projeto e completar o código do card automaticamente.

## Escopo
- [x] Ao digitar/alterar a descrição: se começar com `SIGLA-NÚMERO` de um projeto cadastrado e ativo, selecionar esse projeto; se o tipo atual não exigir projeto, mudar o tipo para Implementação.
- [x] Não sobrescrever um projeto escolhido manualmente pelo usuário depois da detecção (só detectar enquanto o projeto não foi alterado à mão).
- [x] Atalho: com projeto com sigla selecionado, descrição iniciando com número (`123 Ajuste login`) vira `FSL-123 – Ajuste login` ao sair do campo.
- [x] Comparação de sigla sem diferenciar maiúsculas (`fsl-123` → `FSL-123`, normalizando o texto).
- [x] Testes unitários da detecção e do completamento.

## Arquivos previstos
- `Services/SiglaService.cs`
- Testes: `SiglaServiceTests.cs`

## Critérios de aceite
- [x] `FSL-123 – Ajuste` seleciona FalconSL e tipo Implementação.
- [x] `123 Ajuste` com EGW selecionado vira `EGW-123 – Ajuste`.
- [x] Projeto sem sigla não interfere; descrição sem código não altera nada.

## Notas de implementação
- `Services/SiglaService.cs` (funções puras, testadas em `SiglaServiceTests`).
- Detecção acontece enquanto digita; o completamento/padronização acontece ao sair do campo e também ao salvar (para funcionar com Ctrl+S direto da descrição).
- Separador padrão: " – " (travessão). "fsl-123 - texto", "FSL-123: texto" e "FSL-123 texto" viram "FSL-123 – texto".
- O código só é reconhecido no **início** da descrição; siglas de projetos inativos são ignoradas.
- Se o usuário escolher o projeto manualmente, a detecção para de trocar o projeto até ele limpar o campo (ou trocar para um tipo sem projeto).
- Verificado pelo usuário em 12/10/2026.
