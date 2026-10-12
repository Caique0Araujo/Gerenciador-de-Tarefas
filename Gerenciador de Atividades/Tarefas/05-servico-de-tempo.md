# 05 – Serviço de tempo (parser, formatação e minutos)

**Fase:** 0 – Base · **Status:** ✅ Concluída · **Depende de:** 01 · **Referência:** CLAUDE.md §3.1, §7 regra 1

## Objetivo
Centralizar toda a lógica de tempo: interpretar o que o usuário digita, exibir em HH:MM:SS e calcular os minutos.

## Escopo
- [x] `Helpers/Tempo.cs` com: `TryParse(string, out int segundos)`, `FormatarHHMMSS(int segundos)` (horas podem passar de 24), `MinutosArredondados(int segundos)` (mais próximo: 30 s sobe).
- [x] Formatos aceitos: `1:30`, `01:30:00`, `90`, `90m`, `1h`, `1h30`, `1h 30m`, `4h 32m`, `1,5h`, `1.5h`, `2h05m10s`.
- [x] Número puro (ex.: `130`) é sempre interpretado como **minutos**, nos dois campos (explicar no tooltip).
- [x] Converters WPF: `SegundosParaHHMMSSConverter` e `SegundosParaMinutosConverter`.
- [x] Testes unitários cobrindo todos os formatos, entradas inválidas e o caso `4h 32m` → 272 min.

## Arquivos previstos
- `Helpers/Tempo.cs`
- `Helpers/Converters/*.cs`
- Testes: `TempoTests.cs`

## Critérios de aceite
- [x] `4h 32m`, `4:32`, `272` e `272m` resultam em 16.320 s (272 min).
- [x] `04:32:29` → 272 min; `04:32:30` → 273 min.
- [x] `26:15:00` é aceito e exibido corretamente.
- [x] Entradas inválidas (`abc`, `1:75`) retornam falso sem exceção.

## Notas de implementação
- `Helpers/Tempo.cs`: `TryParse`, `FormatarHHMMSS`, `FormatarHHMM`, `MinutosArredondados`, `SegundosDeMinutos`.
- Campo vazio é aceito como zero (para "Repetir hoje" e atividades ainda sem tempo).
- Limite de segurança: 9.999 horas.
- Conversores: `Helpers/Conversores/SegundosParaHHMMSSConverter.cs` e `SegundosParaMinutosConverter.cs`.
- Testes: `Testes/Helpers/TempoTests.cs` (todos os formatos, inválidos e arredondamento).
- Build e testes confirmados pelo usuário no Visual Studio em 12/10/2026.
