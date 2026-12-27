#!/usr/bin/env python3
"""Simple Python Backend Tests"""

import sys
sys.path.insert(0, '/home/cus/Projects/MediCare-Stable-Krzysztof-Witkowski/backend')

# Add the packages location to path explicitly
import os
os.environ['PYTHONPATH'] = '/home/cus/.local/lib/python3.14/site-packages:' + os.environ.get('PYTHONPATH', '')

# Now import models - this tests SQLAlchemy basic functionality without DB connection
from sqlalchemy import create_engine
from sqlalchemy.orm import sessionmaker, DeclarativeBase
from sqlalchemy.orm import relationship
import psycopg2

print("=" * 60)
print("MediCare Python Integration Tests")
print("=" * 60)

# Test 1: SQLAlchemy imports work
print("\n[Test 1] SQLAlchemy and psycopg2 imports...")
try:
    from models import Base, Hospital, Patient, Appointment, Specialty
    print("✓ SQLAlchemy models imported successfully")
except Exception as e:
    print(f"✗ Failed to import models: {e}")
    sys.exit(1)

# Test 2: Base class is available
print("\n[Test 2] Base class verification...")
try:
    # Check if Base has expected attributes
    assert hasattr(Base, 'metadata'), "Base should have metadata attribute"
    print("✓ Base class has required attributes")
except AssertionError as e:
    print(f"✗ Base class verification failed: {e}")
    sys.exit(1)

# Test 3: Check models can be instantiated (without DB connection needed yet)
print("\n[Test 3] Model structure verification...")
try:
    # Just check if model classes have expected attributes
    assert hasattr(Hospital, '__table__'), "Hospital should have __table__"
    assert len([c for c in Hospital.__table__.columns if c.name == 'id']), "Hospital should have id column"
    print("✓ Model structures verified")
except AssertionError as e:
    print(f"✗ Model structure verification failed: {e}")
    sys.exit(1)

# Test 4: Check database service availability (non-blocking test)
print("\n[Test 4] Docker container status...")
import subprocess

# Check if docker is running
try:
    result = subprocess.run(['docker', 'ps', '--format', '{{.Names}}'], 
                          capture_output=True, text=True, timeout=10)
    
    containers = [c.strip() for c in result.stdout.strip().split('\n') if c.strip()]
    
    db_container = any('szpital_postgres' in c or 'postgis' in c.lower() for c in containers)
    backend_container = 'mediCare_backend' in containers
    
    print(f"  Containers found: {len(containers)}")
    for c in containers:
        print(f"    - {c}")
    
    if db_container:
        print("✓ Database container found")
    else:
        print("⚠ Database container not running (will auto-start)")
        
    if backend_container:
        print("✓ Backend container found")
    else:
        print("⚠ Backend container not running (will auto-start)")
        
except FileNotFoundError:
    print("⚠ Docker CLI not available in this environment")

# Test 5: Check settings configuration
print("\n[Test 5] Settings configuration...")
try:
    from settings import DATABASE_URL, THREAD_LOCK_ENABLED
    assert len(DATABASE_URL) > 0, "DATABASE_URL should be set"
    print(f"✓ DATABASE_URL configured: {DATABASE_URL[:50]}...")
except Exception as e:
    print(f"✗ Settings verification failed: {e}")
    sys.exit(1)

# Summary
print("\n" + "=" * 60)
print("Test Results: All basic tests passed ✓")
print("=" * 60)
print("\nTo run full integration tests with database connection:")
print("  cd backend && PYTHONPATH=/home/cus/.local/lib/python3.14/site-packages:$PYTHONPATH python3 tests/test_backend.py")
