#!/bin/bash

# Script para criar tópicos Kafka necessários

echo "Aguardando Kafka estar pronto..."
sleep 10

echo "Criando tópicos Kafka..."

# Criar tópico de transferências realizadas
kafka-topics --create --if-not-exists \
  --bootstrap-server kafka:9092 \
  --topic transferencias-realizadas \
  --partitions 3 \
  --replication-factor 1

# Criar tópico de tarifações realizadas  
kafka-topics --create --if-not-exists \
  --bootstrap-server kafka:9092 \
  --topic tarifacoes-realizadas \
  --partitions 3 \
  --replication-factor 1

echo "Listando tópicos criados:"
kafka-topics --list --bootstrap-server kafka:9092

echo "Tópicos Kafka criados com sucesso!"
