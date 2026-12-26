#!/bin/bash
set -e

PROJECT_DIR="/home/cus/Projects/MediCare-Stable-Krzysztof-Witkowski"
cd "$PROJECT_DIR"

echo "=== MediCare System Startup ==="
echo "Working directory: $(pwd)"

# Check if PostgreSQL is running
if ! pg_isready -h localhost > /dev/null 2>&1; then
    echo "Starting PostgreSQL..."
    cd /home/cus/Projects/MediCare-Stable-Krzysztof-Witkowski && docker compose up -d db
fi

# Load environment variables if not already set
if [ -f .env ]; then
    export $(cat .env | grep -v '^#' | xargs)
else
    echo "Warning: No .env file found. Using default values."
fi

# Install MediCareApi dependencies
echo "Installing MediCareApi packages..."
cd /home/cus/Projects/MediCare-Stable-Krzysztof-Witkowski && pip install -r MediCareApi/requirements.txt --break-system-packages

# Function to stop the system
stop_system() {
    echo ""
    echo "Stopping MediCare system..."
    
    # Stop backend service
    echo "Stopping backend container..."
    cd /home/cus/Projects/MediCare-Stable-Krzysztof-Witkowski && docker stop mediCare_backend || true
    
    # Stop database service  \
    echo "Stopping database container..."
    cd /home/cus/Projects/MediCare-Stable-Krzysztof-Witkowski && docker stop szpital_postgres || true
    
    echo "MediCare system stopped."
}

# Function to start the system
start_system() {
    echo ""
    echo "Starting MediCare system..."
    
    # Start database first (depends_on)
    echo "Starting PostgreSQL database..."
    cd /home/cus/Projects/MediCare-Stable-Krzysztof-Witkowski && docker compose up -d db || true
    
    # Wait for DB to be ready
    echo "Waiting for database to be healthy..."
    timeout 30 bash -c "while ! pg_isready -h localhost > /dev/null 2>&1; do sleep 2; done" || echo "⚠ Database health check incomplete, proceeding anyway."
    
    # Start backend service
    echo "Starting MediCare backend..."
    cd /home/cus/Projects/MediCare-Stable-Krzysztof-Witkowski && docker compose up -d backend || true
    
    echo "MediCare system started."
}

# Function to restart the system
restart_system() {
    stop_system
    sleep 1
    start_system
}

# Main execution logic
case "${1:-}" in
    start)
        start_system
        ;;
    stop)
        stop_system
        ;;
    restart)
        restart_system
        ;;
    status)
        # Check if containers are running
        echo "=== MediCare System Status ==="
        
        backend_status=$(cd /home/cus/Projects/MediCare-Stable-Krzysztof-Witkowski && docker ps -a | grep mediCare_backend | wc -l)
        db_status=$(cd /home/cus/Projects/MediCare-Stable-Krzysztof-Witkowski && docker ps -a | grep szpital_postgres | wc -l)
        
        if [ "$backend_status" -gt 0 ] || [ "$db_status" -gt 0 ]; then
            echo "Containers detected:"
            cd /home/cus/Projects/MediCare-Stable-Krzysztof-Witkowski && docker ps -a | grep -E "mediCare_backend|szpital_postgres"
        else
            echo "No MediCare containers found."
            echo "Use 'bash run.sh start' to start the system."
        fi
        
        # Check PostgreSQL connection
        if pg_isready -h localhost > /dev/null 2>&1; then
            echo "✓ PostgreSQL is accessible"
        else
            echo "⚠ PostgreSQL may not be running or not responding"
        fi
        ;;
    *)
        echo "Usage: $0 {start|stop|restart|status}"
        exit 1
        ;;
esac
