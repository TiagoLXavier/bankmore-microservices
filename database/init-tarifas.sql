-- Tabela de Tarifas
CREATE TABLE IF NOT EXISTS Tarifas (
    IdTarifa TEXT PRIMARY KEY,
    IdContaCorrente TEXT NOT NULL,
    IdTransferencia TEXT,
    Tipo INTEGER NOT NULL,
    Valor REAL NOT NULL,
    DataHoraCriacao TEXT NOT NULL,
    Cobrada INTEGER NOT NULL DEFAULT 0,
    DataHoraCobranca TEXT
);

-- Tabela de Idempotência
CREATE TABLE IF NOT EXISTS Idempotencia (
    ChaveIdempotencia TEXT PRIMARY KEY,
    Requisicao TEXT NOT NULL,
    Resultado TEXT,
    Status TEXT NOT NULL,
    DataProcessamento TEXT NOT NULL
);

-- Índices
CREATE INDEX IF NOT EXISTS idx_tarifas_conta ON Tarifas(IdContaCorrente);
CREATE INDEX IF NOT EXISTS idx_tarifas_transferencia ON Tarifas(IdTransferencia);
CREATE INDEX IF NOT EXISTS idx_tarifas_cobrada ON Tarifas(Cobrada);

-- Índice único para garantir apenas uma tarifa por transferência (idempotência)
CREATE UNIQUE INDEX IF NOT EXISTS idx_tarifas_transferencia_unica 
ON Tarifas(IdTransferencia) 
WHERE IdTransferencia IS NOT NULL;
