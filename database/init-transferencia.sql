-- Script de criação do banco de dados SQLite para BankMore Transferência

-- Tabela TransferenciaSaga
CREATE TABLE IF NOT EXISTS TransferenciaSaga (
    IdTransferencia TEXT PRIMARY KEY,
    IdRequisicao TEXT,
    IdContaCorrenteOrigem TEXT NOT NULL,
    IdContaCorrenteDestino TEXT NOT NULL,
    Valor REAL NOT NULL,
    Status INTEGER NOT NULL,
    EtapaAtual TEXT,
    Tentativas INTEGER NOT NULL DEFAULT 0,
    DataHoraCriacao TEXT NOT NULL,
    DataHoraAtualizacao TEXT NOT NULL,
    Erro TEXT
);

-- Índices
CREATE INDEX IF NOT EXISTS idx_transferencia_origem ON TransferenciaSaga(IdContaCorrenteOrigem);
CREATE INDEX IF NOT EXISTS idx_transferencia_destino ON TransferenciaSaga(IdContaCorrenteDestino);
CREATE INDEX IF NOT EXISTS idx_transferencia_status ON TransferenciaSaga(Status);
CREATE INDEX IF NOT EXISTS idx_transferencia_data ON TransferenciaSaga(DataHoraCriacao);
CREATE UNIQUE INDEX IF NOT EXISTS idx_transferencia_idrequisicao ON TransferenciaSaga(IdRequisicao) WHERE IdRequisicao IS NOT NULL;

-- Tabela EventoSaga
CREATE TABLE IF NOT EXISTS EventoSaga (
    IdEvento TEXT PRIMARY KEY,
    IdTransferencia TEXT NOT NULL,
    TipoEvento INTEGER NOT NULL,
    Descricao TEXT NOT NULL,
    DataHoraEvento TEXT NOT NULL,
    FOREIGN KEY (IdTransferencia) REFERENCES TransferenciaSaga(IdTransferencia)
);

-- Índice
CREATE INDEX IF NOT EXISTS idx_eventosaga_transferencia ON EventoSaga(IdTransferencia);
CREATE INDEX IF NOT EXISTS idx_eventosaga_data ON EventoSaga(DataHoraEvento);
