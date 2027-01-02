
'use strict';

async function zaladujDaneUzytkownika() {
    const komunikat = document.getElementById('panel-komunikat');

    if (window.location.protocol === 'file:') {
        komunikat.textContent = 'Uruchom aplikację przez serwer.';
        return;
    }

    if (!czyZalogowany()) {
        window.location.replace('logowanie.html');
        return;
    }

    komunikat.textContent = 'Ładowanie danych...';

    try {
        const dane = await apiPobierzDaneUzytkownika();

        if (dane && dane.status_code === 2) {
            wylogujLokalnie();
            window.location.replace('logowanie.html');
            return;
        }

        if (!dane || (dane.status_code !== undefined &&
                      dane.status_code !== 0)) {
            komunikat.textContent =
                dane?.message || 'Nie udało się pobrać danych.';
            return;
        }

        document.getElementById('panel-login').textContent = dane.login ?? '—';
        document.getElementById('panel-email').textContent = dane.email ?? '—';
        document.getElementById('panel-imie').textContent = dane.imie ?? '—';
        document.getElementById('panel-nazwisko').textContent = dane.nazwisko ?? '—';
        document.getElementById('panel-pesel').textContent = dane.pesel ?? '—';
        document.getElementById('panel-data-ur').textContent = dane.data_ur ?? '—';
        document.getElementById('panel-tel').textContent = dane.tel ?? '—';

        komunikat.textContent = '';
        await zaladujSkierowania();

    } catch (blad) {
        komunikat.textContent = 'Błąd podczas pobierania danych.';
    }
}


async function zaladujSkierowania() {
    const kontener = document.getElementById('panel-skierowania');
    kontener.textContent = 'Ładowanie skierowań...';

    try {
        const lista = await apiSkierowania(0, 20);

        if (lista.status_code === 2) {
            wylogujLokalnie();
            window.location.replace('logowanie.html');
            return;
        }

        if (lista.status_code !== 0) {
            kontener.textContent = 'Nie udało się pobrać skierowań.';
            return;
        }

        kontener.textContent = '';

        if (lista.id_s.length === 0) {
            kontener.textContent = 'Brak skierowań.';
            return;
        }

        const liczba = document.createElement('p');
        liczba.textContent = 'Liczba skierowań: ' + lista.total;
        kontener.appendChild(liczba);

       const odpowiedzi = await Promise.all(
    lista.id_s.map(id => apiSkierowanie(id)));

        for (const odpowiedz of odpowiedzi) {
            if (odpowiedz.status_code === 2) {
                wylogujLokalnie();
                window.location.replace('logowanie.html');
                return;
            }

            if (odpowiedz.status_code !== 0) {
                const blad = document.createElement('p');
                blad.textContent = 'Nie udało się pobrać skierowania.';
                kontener.appendChild(blad);
                continue;
            }

            const dane = odpowiedz.data;

            const karta = document.createElement('div');
            karta.className = 'panel-skierowanie';

            const nazwa = document.createElement('strong');
            nazwa.textContent = dane.specjalizacja;

            const numer = document.createElement('p');
            numer.textContent = 'Numer: ' + dane.number;

            const data = document.createElement('p');
            data.textContent = 'Data: ' + dane.data_wystawienia;

            const status = document.createElement('p');
            status.textContent = 'Status: ' +
                (dane.wykorzystane ? 'Wykorzystane' : 'Niewykorzystane');

            karta.append(nazwa, numer, data, status);
            kontener.appendChild(karta);
        }
    } catch (blad) {
        kontener.textContent = 'Błąd podczas pobierania skierowań.';
    }
}
    async function wylogujUzytkownika(event) {
    event.preventDefault();

    try {
        await apiWyloguj();
    } catch (blad) {
        console.error('Błąd podczas wylogowania:', blad);
    } finally {
        window.location.replace('logowanie.html');
    }
}
document.addEventListener('DOMContentLoaded', () => {
    document.getElementById('panel-wyloguj')
        .addEventListener('click', wylogujUzytkownika);

    zaladujDaneUzytkownika();
});

window.addEventListener('pageshow', () => {
    if (window.location.protocol !== 'file:' && !czyZalogowany()) {
        window.location.replace('logowanie.html');
    }
});