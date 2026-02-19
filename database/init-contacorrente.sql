-- Script de criação do banco de dados SQLite para BankMore ContaCorrente

-- Tabela ContaCorrente
CREATE TABLE IF NOT EXISTS ContaCorrente (
    IdContaCorrente TEXT PRIMARY KEY,
    Numero INTEGER NOT NULL UNIQUE,
    Cpf TEXT NOT NULL UNIQUE,
    Nome TEXT NOT NULL,
    Ativo INTEGER NOT NULL DEFAULT 1,
    Saldo REAL NOT NULL DEFAULT 0,
    SenhaHash TEXT NOT NULL,
    Salt TEXT NOT NULL,
    DataCriacao TEXT NOT NULL,
    DataAtualizacao TEXT NOT NULL
);

-- Índices
CREATE INDEX IF NOT EXISTS idx_contacorrente_numero ON ContaCorrente(Numero);
CREATE INDEX IF NOT EXISTS idx_contacorrente_cpf ON ContaCorrente(Cpf);

-- Tabela Movimento
CREATE TABLE IF NOT EXISTS Movimento (
    IdMovimento TEXT PRIMARY KEY,
    IdContaCorrente TEXT NOT NULL,
    TipoMovimento TEXT NOT NULL CHECK(TipoMovimento IN ('C', 'D')),
    Valor REAL NOT NULL,
    DataMovimento TEXT NOT NULL,
    FOREIGN KEY (IdContaCorrente) REFERENCES ContaCorrente(IdContaCorrente)
);

-- Índices
CREATE INDEX IF NOT EXISTS idx_movimento_conta ON Movimento(IdContaCorrente);
CREATE INDEX IF NOT EXISTS idx_movimento_data ON Movimento(DataMovimento);

-- Tabela Idempotencia
CREATE TABLE IF NOT EXISTS Idempotencia (
    ChaveIdempotencia TEXT PRIMARY KEY,
    Requisicao TEXT NOT NULL,
    Resultado TEXT NOT NULL,
    Status TEXT NOT NULL DEFAULT 'success',
    DataProcessamento TEXT NOT NULL
);

-- Índice
CREATE INDEX IF NOT EXISTS idx_idempotencia_data ON Idempotencia(DataProcessamento);
