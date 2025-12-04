#!/bin/bash

# 设置颜色
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
NC='\033[0m'
BLUE='\033[0;34m'
RESET='\033[0m'

# 检查Docker是否安装
if ! command -v docker &> /dev/null; then
    echo -e "${RED}Docker is not installed or not in PATH. Please install Docker first.${NC}"
    exit 1
fi

# 创建网络（如果不存在）
docker network create wolverine-network 2>/dev/null || echo -e "${YELLOW}Network 'wolverine-network' created or already exists${NC}"

echo -e "${BLUE}Starting Wolverine system with PostgreSQL...${NC}"

# 启动PostgreSQL
docker-compose up -d postgres

# 等待PostgreSQL准备就绪
echo -e "${YELLOW}Waiting for PostgreSQL to be ready...${NC}"

# 循环检查PostgreSQL状态
for i in {1..10}; do
    if docker exec postgres pg_isready -U postgres -h localhost -p 5432 &>/dev/null; then
        echo -e "${GREEN}PostgreSQL is ready!${NC}"
        break
    else
        echo -e "${YELLOW}Checking PostgreSQL readiness... ($i/10)${NC}"
        sleep 2
    fi
done

# 启动Wolverine应用
echo -e "${BLUE}Starting Wolverine application...${NC}"
docker-compose up -d wolverine-app

echo -e "${GREEN}Wolverine system is running!${NC}"
echo -e "${BLUE}PostgreSQL is running as backend for message persistence${NC}"
echo -e "${YELLOW}Application will be available at: http://localhost:5029${NC}"
echo -e "${BLUE}API documentation: http://localhost:5029/swagger${NC}"
echo -e "${GREEN}Press Ctrl+C to stop the system${NC}"