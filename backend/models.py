from sqlalchemy import Column, Integer, String, ForeignKey, DateTime, CheckConstraint
from sqlalchemy.orm import DeclarativeBase
from datetime import datetime

class StatusEnum(str):
    AVAILABLE = "available"
    BOOKED = "booked"
    CANCELLED = "cancelled"
    COMPLETED = "completed"

# SQLAlchemy Base class for models
class Base(DeclarativeBase):
    pass

# Define all model classes after importing Base

class Region(Base):
    __tablename__ = "regions"
    
    id = Column(Integer, primary_key=True)
    name = Column(String(200), unique=True, nullable=False)
    
    def __repr__(self):
        return f"<Region(id={self.id}, name='{self.name}')>"

class Status(Base):
    __tablename__ = "statuses"
    
    id = Column(Integer, primary_key=True)
    name = Column(String(50), unique=True, nullable=False)
    
    def __repr__(self):
        return f"<Status(id={self.id}, name='{self.name}')>"

class Specialty(Base):
    __tablename__ = "specialties"
    
    id = Column(Integer, primary_key=True)
    name = Column(String(100), unique=True, nullable=False)
    
    def __repr__(self):
        return f"<Specialty(id={self.id}, name='{self.name}')>"

class Hospital(Base):
    __tablename__ = "hospitals"
    
    id = Column(Integer, primary_key=True)
    name = Column(String(200), unique=True, nullable=False)
    address = Column(String(300), nullable=False)
    region_id = Column(Integer, ForeignKey("regions.id"), nullable=False)
    
    def __repr__(self):
        return f"<Hospital(id={self.id}, name='{self.name}')"

class Patient(Base):
    __tablename__ = "patients"
    
    id = Column(Integer, primary_key=True)
    name = Column(String(50), nullable=False)
    surname = Column(String(50), nullable=False)
    pesel = Column(String(11), nullable=False, unique=True)
    email = Column(String(255), nullable=False)
    phone = Column(String(20), nullable=False)
    
    __table_args__ = (
        CheckConstraint("length(TRIM(BOTH FROM name)) > 0", name="patients_name_check"),
        CheckConstraint("length(TRIM(BOTH FROM surname)) > 0", name="patients_surname_check"),
        CheckConstraint("length(TRIM(BOTH FROM phone)) > 0", name="patients_phone_check"),
    )
    
    def __repr__(self):
        return f"<Patient(id={self.id}, name='{self.name}', surname='{self.surname}')>"

class Appointment(Base):
    __tablename__ = "appointments"
    
    id = Column(Integer, primary_key=True)
    patient_id = Column(Integer, ForeignKey("users.pesel"), nullable=False)
    hospital_id = Column(Integer, ForeignKey("hospitals.id"), nullable=False)
    referral_id = Column(Integer, nullable=True)
    specialty_id = Column(Integer, ForeignKey("specialties.id"), nullable=False)
    start_date = Column(DateTime, nullable=False)
    status_id = Column(Integer, ForeignKey("statuses.id"), nullable=False)
    
    def __repr__(self):
        return f"<Appointment(id={self.id}, patient='{self.patient_name}', hospital='{self.hospital_name}')>"
