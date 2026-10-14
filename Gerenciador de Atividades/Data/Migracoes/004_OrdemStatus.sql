-- =============================================================================
-- 004 - Status e ordem manual (prioridade) das atividades
-- Status: 0 = A fazer, 1 = Executando, 2 = Concluída.
-- Ordem: posição dentro do dia (menor = mais acima). Valores negativos são permitidos
--        (atividade nova entra no topo com MIN(Ordem) - 1).
-- =============================================================================

ALTER TABLE Atividade ADD COLUMN Status INTEGER NOT NULL DEFAULT 2 CHECK (Status IN (0, 1, 2));
ALTER TABLE Atividade ADD COLUMN Ordem INTEGER NOT NULL DEFAULT 0;

-- Atividades existentes: as de hoje ficam "A fazer"; as anteriores, "Concluída" (decisão do usuário).
UPDATE Atividade
   SET Status = CASE WHEN Data >= date('now', 'localtime') THEN 0 ELSE 2 END;

-- Ordem inicial = a ordem exibida até agora (mais recente primeiro dentro de cada dia).
UPDATE Atividade
   SET Ordem = (SELECT COUNT(*) FROM Atividade b WHERE b.Data = Atividade.Data AND b.Id > Atividade.Id);

CREATE INDEX IX_Atividade_Data_Ordem ON Atividade (Data, Ordem);
