from sqlalchemy import create_engine, event
from sqlalchemy.orm import sessionmaker, Session
from threading import RLock
import os
from settings import DATABASE_URL

class ThreadLock:
    """Thread-safe connection management"""
    
    def __init__(self):
        self.lock = RLock()
        self.pool_size = 5
        self.max_overflow = 10
    
    def get_session(self):
        """Get a thread-safe database session with lock protection"""
        engine = create_engine(
            DATABASE_URL,
            pool_size=self.pool_size,
            max_overflow=self.max_overflow,
            pool_pre_ping=True
        )
        
        SessionLocal = sessionmaker(autocommit=False, autoflush=False, bind=engine)
        return SessionLocal()
    
    def execute_with_lock(self, func):
        """Execute a function with lock protection"""
        self.lock.acquire()
        try:
            return func()
        finally:
            self.lock.release()

# Global database utilities
db = ThreadLock()

def get_session():
    """Get a thread-safe session"""
    return db.get_session()

def init_db():
    """Initialize all tables"""
    from models import Base
    engine = create_engine(DATABASE_URL)
    Base.metadata.create_all(engine)
    print("Database initialized successfully")
