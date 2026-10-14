-- =============================================================================
-- 003 - Tempo previsto (opcional, só referência)
-- =============================================================================

ALTER TABLE Atividade ADD COLUMN TempoPrevistoSegundos INTEGER NULL
    CHECK (TempoPrevistoSegundos IS NULL OR TempoPrevistoSegundos >= 0);
