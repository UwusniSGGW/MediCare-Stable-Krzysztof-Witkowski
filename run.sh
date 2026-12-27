#!/bin/bash
set -e

PROJECT_DIR="$(cd "$(dirname "$0")" && pwd)"
cd "$PROJECT_DIR"

echo "=== MediCare System Startup ==="
echo "Working directory: $PROJECT_DIR"

if ! pg_isready -h localhost > /dev/null 2>&1; then
    echo "Starting PostgreSQL..."
    docker compose up -d db
fi

if [ -f .env ]; then
    export $(cat .env | grep -v '^#' | xargs)
else
    echo "Warning: No .env file found. Using default values."
fi

echo "Installing MediCareApi packages..."
pip install -r MediCareApi/requirements.txt --break-system-packages

