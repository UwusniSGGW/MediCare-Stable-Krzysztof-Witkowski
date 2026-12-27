/**
 * api.js — warstwa komunikacji z backendem MediCare.
 * Backend: ASP.NET + PostgreSQL, odpala się razem z frontendem przez nginx
 * (docker compose) — ścieżki są względne, /api proxuje nginx. Zero CORS.
 *
 * Umowa API = implementacja w MediCareApi/Controllers (branch frontend),
 * bazująca na IO.md Krzyśka + uzupełnieniach. Patrz komentarze przy funkcjach.
 *
 * Użycie: <script src="../js/api.js"></script> PRZED skryptem strony.
 */

'use strict';

const API_BASE = '';            // ta sama domena — nic nie trzeba zmieniać
const AUTH_KEY_STORAGE = 'auth-key';

/* ------------------------------------------------------------------ */
/* Sesja                                                               */
/* ------------------------------------------------------------------ */

function zapiszAuthKey(key) {
  if (key) localStorage.setItem(AUTH_KEY_STORAGE, key);
}

function pobierzAuthKey() {
  return localStorage.getItem(AUTH_KEY_STORAGE);
}

function wylogujLokalnie() {
  localStorage.removeItem(AUTH_KEY_STORAGE);
}

function czyZalogowany() {
  return pobierzAuthKey() !== null;
}

/* ------------------------------------------------------------------ */
/* Rdzeń                                                               */
/* ------------------------------------------------------------------ */

/**
 * POST/PUT z JSON body; auth-key doklejany automatycznie do pola "auth-key".
 * Zwraca sparsowane body (null dla pustego). Rzuca Error przy błędzie sieci/5xx.
 * Każda odpowiedź ma pole status_code: 0 = OK, >0 = błąd (opis w "message").
 */
async function apiPost(path, { method = 'POST', body = {}, auth = true } = {}) {
  if (auth) {
    const key = pobierzAuthKey();
    if (key) body['auth-key'] = key;
  }
  let res;
  try {
    res = await fetch(API_BASE + path, {
      method,
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body)
    });
  } catch (err) {
    throw new Error('Brak połączenia z serwerem');
  }
  if (res.status >= 500) throw new Error('Błąd serwera (HTTP ' + res.status + ')');
  const text = await res.text();
  return text ? JSON.parse(text) : null;
}

/**
 * GET z parametrami w query stringu (GET nie niesie body).
 * auth-key doklejany do query.
 */
async function apiGet(path, params = {}, { auth = true } = {}) {
  if (auth && pobierzAuthKey()) params['auth-key'] = pobierzAuthKey();
  const qs = new URLSearchParams(
    Object.entries(params).filter(([, v]) => v !== undefined && v !== null && v !== '')
  );
  let res;
  try {
    res = await fetch(API_BASE + path + (qs.toString() ? '?' + qs : ''), { method: 'GET' });
  } catch (err) {
    throw new Error('Brak połączenia z serwerem');
  }
  if (res.status >= 500) throw new Error('Błąd serwera (HTTP ' + res.status + ')');
  const text = await res.text();
  return text ? JSON.parse(text) : null;
}

/* ------------------------------------------------------------------ */
/* Autoryzacja                                                         */
/* ------------------------------------------------------------------ */

/**
 * Logowanie loginem LUB e-mailem. Zwraca auth-key lub null (złe dane).
 * Klucz zapisuje się w localStorage automatycznie.
 */
async function apiLogin(login, haslo) {
  const res = await apiPost('/api/auth/login', { auth: false, body: { login, haslo } });
  const key = res && res['auth-key'] ? res['auth-key'] : null;
  if (key) zapiszAuthKey(key);
  return key;
}

/**
 * Rejestracja. dane = { imie, nazwisko, email, pesel, data_ur, tel, haslo, login }.
 * Zwraca { status_code, message? }. 0 = utworzono.
 */
function apiRejestracja(dane) {
  return apiPost('/api/auth/register', { auth: false, body: dane });
}

/**
 * Edycja danych własnego konta. haslo opcjonalne (nie wysyłaj = bez zmiany).
 */
function apiEdycjaDanych(dane) {
  return apiPost('/api/auth/edit', { method: 'PUT', body: dane });
}

/**
 * Wylogowanie (kasuje klucz na serwerze) + wyczyszczenie lokalnej sesji.
 */
async function apiWyloguj() {
  try { await apiPost('/api/auth/logout', { body: {} }); }
  finally { wylogujLokalnie(); }
}

/**
 * Dane zalogowanego użytkownika:
 * { login, imie, nazwisko, email, pesel, data_ur, tel } (bez hasła — nigdy go nie wysyłamy).
 */
function apiPobierzDaneUzytkownika() {
  return apiGet('/api/auth/me');
}

/* ------------------------------------------------------------------ */
/* Skierowania                                                         */
/* ------------------------------------------------------------------ */

/**
 * Lista id skierowań użytkownika. page od 0, count 1-100.
 * Zwraca { status_code, total, id_s: [id,...] } — total daje koniec stronicowania.
 */
function apiSkierowania(page = 0, count = 20) {
  return apiGet('/api/referrals', { page, count });
}

/**
 * Jedno skierowanie: { status_code, data: { id, number, specjalizacja,
 * data_wystawienia, wykorzystane } }.
 */
function apiSkierowanie(id) {
  return apiGet('/api/referrals/' + encodeURIComponent(id));
}

/**
 * Rejestracja skierowania po numerze: 3 litery specjalizacji + min. 6 znaków.
 * Prefiksy: kar(кардио) ort neu der oku — patrz IO.md + implementacja.
 * Zwraca { status_code, data } — jak apiSkierowanie.
 */
function apiRejestracjaSkierowania(nr_skier) {
  return apiPost('/api/referrals', { body: { nr_skier } });
}

/* ------------------------------------------------------------------ */
/* Terminy                                                             */
/* ------------------------------------------------------------------ */

/**
 * Wolne terminy, posortowane od najbliższych.
 * { lokalizacja } = nazwa dzielnicy/miasta (opcjonalne, dopasowanie cząstkowe),
 * data_od/data_do = 'RRRR-MM-DD' (opcjonalne, domyślnie najbliższe 30 dni),
 * nr_skier = filtr po specjalizacji skierowania (opcjonalny).
 * Zwraca { status_code, terminy: [{ id, placowka, adres, lokalizacja,
 * specjalizacja, lekarz, termin }] }.
 */
function apiSzukajTerminow({ lokalizacja, data_od, data_do, nr_skier } = {}) {
  return apiGet('/api/appointments/search', { lokalizacja, data_od, data_do, nr_skier });
}

/**
 * Rezerwacja terminu. Wymaga zarejestrowanego, niewykorzystanego skierowania
 * o numerze nr_skier (specjalizacja musi się zgadzać). Serwer blokuje
 * podwójną rezerwację (status available -> booked, transakcja).
 * Zwraca { status_code, message? }. 0 = zarezerwowano.
 */
function apiRezerwujTermin(slotId, nr_skier) {
  return apiPost('/api/appointments/reserve', { body: { slot_id: slotId, nr_skier } });
}

/* ------------------------------------------------------------------ */
/* Placówki i lekarze                                                  */
/* ------------------------------------------------------------------ */

/**
 * Dane placówki: { status_code, data: { id, nazwa, adres, lokalizacja } }.
 */
function apiPlacowka(id) {
  return apiGet('/api/facilities/' + encodeURIComponent(id));
}

/**
 * Dane lekarza: { status_code, data: { id, imie, nazwisko, specjalizacja, placowka } }.
 */
function apiLekarz(id) {
  return apiGet('/api/doctors/' + encodeURIComponent(id));
}
