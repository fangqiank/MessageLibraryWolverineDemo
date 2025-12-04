#!/bin/bash
set -e

# 检查环境变量
if [ -z "$POSTGRES_DB" ]; then
    echo "POSTGRES_DB not set, using default: wolverine_orders"
    export POSTGRES_DB=${POSTGRES_DB:-wolverine_orders}
else
    echo "Using database: $POSTGRES_DB"
fi

if [ -z "$POSTGRES_USER" ]; then
    echo "POSTGRES_USER not set, using default: postgres"
    export POSTGRES_USER=${POSTGRES_USER:-postgres}
else
    echo "Using user: $POSTGRES_USER"
fi

if [ -z "$POSTGRES_PASSWORD" ]; then
    echo "POSTGRES_PASSWORD not set, using default: postgres"
    export POSTGRES_PASSWORD=${POSTGRES_PASSWORD:-postgres}
else
    echo "Using password: $POSTGRES_PASSWORD"
fi

if [ -z "$POSTGRES_HOST" ]; then
    echo "POSTGRES_HOST not set, using default: localhost"
    export POSTGRES_HOST=${POSTGRES_HOST:-localhost}
else
    echo "Using host: $POSTGRES_HOST"
fi

if [ -z "$POSTGRES_PORT" ]; then
    echo "POSTGRES_PORT not set, using default: 5432"
    export POSTGRES_PORT=${POSTGRES_PORT:-5432}
else
    echo "Using port: $POSTGRES_PORT"
fi

if [ -z "$POSTGRES_SSL_MODE" ]; then
    echo "POSTGRES_SSL_MODE not set, using default: prefer"
    export POSTGRES_SSL_MODE=${POSTGRES_SSL_MODE:-prefer}
else
    echo "Using SSL mode: $POSTGRES_SSL_MODE"
fi

if [ -z "$POSTGRES_DB_ENCODING" ]; then
    echo "POSTGRES_DB_ENCODING not set, using default: UTF8"
    export POSTGRES_DB_ENCODING=${POSTGRES_DB_ENCODING:-UTF8}
else
    echo "Using database encoding: $POSTGRES_DB_ENCODING"
fi

# 创建数据库（如果不存在）
psql -v "$POSTGRES_HOST" -p "$POSTGRES_PORT" -U "$POSTGRES_USER" -d "$POSTGRES_DB" -c "$POSTGRES_PASSWORD" -h localhost -c "CREATE DATABASE IF NOT EXISTS $POSTGRES_DB;"

# 输出连接信息
echo "PostgreSQL connection string:"
echo "Host=$POSTGRES_HOST;Port=$POSTGRES_PORT;Database=$POSTGRES_DB;Username=$POSTGRES_USER;Password=$POSTGRES_PASSWORD;SSL Mode=$POSTGRES_SSL_MODE;TrustServerCertificate=true;Include Error Detail=true;Maximum Pool Size=50;Connection Pruning Timeout=30"

# 数据库初始化完成
echo "Database initialization completed successfully"