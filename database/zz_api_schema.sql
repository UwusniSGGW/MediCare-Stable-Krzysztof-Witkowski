-- Rozszerzenia schematu pod realne API MediCare (dociąga IO.md do schematu Decaffika).
-- Uruchamiane automatycznie przez docker-entrypoint-initdb.d (alfabetycznie po seed.sql).

-- IO.md wymaga login i data_ur — schemat ich nie miał
ALTER TABLE users ADD COLUMN IF NOT EXISTS login varchar(50);
CREATE UNIQUE INDEX IF NOT EXISTS users_login_uq ON users(lower(login));
ALTER TABLE users ADD COLUMN IF NOT EXISTS data_ur date;

-- IO.md: skierowanie rejestrowane po numerze (3 litery specjalizacji + reszta)
ALTER TABLE referrals ADD COLUMN IF NOT EXISTS number varchar(20);
CREATE UNIQUE INDEX IF NOT EXISTS referrals_number_uq ON referrals(lower(number));

-- Sesje: auth-key = 32 znaki hex, ważność 7 dni
CREATE TABLE IF NOT EXISTS auth_keys (
    key        char(32) primary key,
    user_id    integer  not null references users(id) on delete cascade,
    created_at timestamptz not null default now(),
    expires_at timestamptz not null
);

-- Lekarze (IO.md ma operację "Pobierz dane lekarza", schemat nie miał tabeli)
CREATE TABLE IF NOT EXISTS doctors (
    id           serial primary key,
    name         varchar(50) not null,
    surname      varchar(50) not null,
    specialty_id integer     not null references specialties(id),
    hospital_id  integer     not null references hospitals(id)
);

ALTER TABLE appointments ADD COLUMN IF NOT EXISTS doctor_id integer references doctors(id);

-- Specjalizacja z przykładu kursowego ("oku" = okulista)
INSERT INTO specialties (name) VALUES ('Okulista') ON CONFLICT DO NOTHING;
