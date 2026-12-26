#!/usr/bin/env python3
"""MediCare Backend Integration Tests"""

import sys
import os

# Add backend directory to path
sys.path.insert(0, '/home/cus/Projects/MediCare-Stable-Krzysztof-Witkowski/backend')

from db import get_session, init_db, ThreadLock
from models import Patient, Appointment, Hospital, Specialty

def test_database_connection():
    """Test basic database connection"""
    print("\n=== Test 1: Database Connection ===")
    try:
        session = get_session()
        print("✓ Database connection successful")
        
        # Check if regions table exists
        result = session.query(Hospital).count()
        print(f"✓ Found {result} hospitals in database")
        
        return True
    except Exception as e:
        print(f"✗ Database connection failed: {e}")
        return False

def test_hospitals():
    """Test hospital data access"""
    print("\n=== Test 2: Hospital Data ===")
    session = get_session()
    
    hospitals = session.query(Hospital).all()
    print(f"✓ Retrieved {len(hospitals)} hospitals:")
    
    for h in hospitals[:3]:
        print(f"  - {h.name} ({h.address})")
    
    return len(hospitals) > 0

def test_regions_and_specialties():
    """Test region and specialty data"""
    print("\n=== Test 3: Regions & Specialties ===")
    session = get_session()
    
    # Count regions (need to check against existing seed.sql)
    from models import Region
    regions = session.query(Region).all()
    print(f"✓ Found {len(regions)} regions")
    
    # Count specialties
    from models import Specialty
    specialties = session.query(Specialty).all()
    print(f"✓ Found {len(specialties)} specialties")
    
    return True

def test_thread_locks():
    """Test thread lock functionality"""
    print("\n=== Test 4: Thread Locks ===")
    import threading
    
    lock_count = 0
    max_concurrent = 0
    
    def worker(lock_holder):
        nonlocal lock_count, max_concurrent
        with lock_holder.lock:
            lock_count += 1
            if lock_count > max_concurrent:
                max_concurrent = lock_count
        
        print(f"  Worker acquired lock (count: {lock_count})")
        threading.Event().set()  # Signal completion
    
    threads = []
    for i in range(5):
        t = threading.Thread(target=worker, args=(db,))
        threads.append(t)
        t.start()
    
    for t in threads:
        t.join(timeout=5)
    
    print(f"✓ Test completed with max concurrent locks: {max_concurrent}")
    return True

def test_patient_operations():
    """Test patient-related operations"""
    print("\n=== Test 5: Patient Operations ===")
    session = get_session()
    
    # Check if patients table exists (it might not in schema.sql)
    try:
        result = session.query(Patient).count()
        print(f"✓ Found {result} patients in database")
        
        if result > 0:
            patients = session.query(Patient).all()
            for p in patients[:3]:
                print(f"  - {p.name} {p.surname} ({p.phone})")
        
        return True
    except Exception as e:
        print(f"✗ Patient operations failed: {e}")
        print("  (Note: Patients table might not exist yet)")
        return False

def main():
    """Run all tests"""
    from datetime import datetime
    
    # Initialize database tables
    init_db()
    
    print("=" * 50)
    print("MediCare Backend Integration Tests")
    print("=" * 50)
    
    results = []
    
    # Run tests
    results.append(("Database Connection", test_database_connection()))
    results.append(("Hospital Data", test_hospitals()))
    results.append(("Regions & Specialties", test_regions_and_specialties()))
    results.append(("Thread Locks", test_thread_locks()))
    results.append(("Patient Operations", test_patient_operations()))
    
    # Summary
    print("\n" + "=" * 50)
    passed = sum(1 for r in results if r[1])
    total = len(results)
    print(f"Test Results: {passed}/{total} passed")
    print("=" * 50)
    
    for name, result in results:
        status = "✓ PASSED" if result else "✗ FAILED"
        print(f"{status}: {name}")
    
    return passed == total

if __name__ == "__main__":
    # Check DATABASE_URL is properly set in environment or settings
    db_url = os.environ.get('DATABASE_URL') or __import__('settings').DATABASE_URL
    
    if 'password' in db_url:
        print(f"Using DATABASE_URL: {db_url}")
    
    success = main()
    sys.exit(0 if success else 1)
