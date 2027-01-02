
### Definicje

##### Auth-KEY
Długość: N=32<br>
Typ:     string(liczba w b16)

##### Status Code enum(int)
Długość: N=32bit<br>
Typ:     uint32

Wartości:
| wartość | status code |
|---------|-------------|
|       0 |          OK |
|       1 |             |


##### LokalizacjaEnum(int)
Długość: N=32bit<br>
Typ:     uint32

Wartości:
| id | lokalizacja |
|----|-------------|
|  0 | Warszawa    |
|  1 | Radom       |
|  2 | Sosnowiec   |

>potem doda się więcej, ale niech coś takiego na razie będzie

##### RezerwacjaTerminuStruct
Typ: dict/json/hashtable

Elementy:
| nazwa | typ | 
|-------|-----|
W.I.P. 

##### DaneLekarzaStruct
Typ: dict/json/hashtable

Elementy:
| nazwa | typ | 
|-------|-----|
W.I.P. 

##### DanePlacowkiStruct
Typ: dict/json/hashtable

Elementy:
| nazwa | typ | 
|-------|-----|
W.I.P. 

### Operacje
##### Logowanie użytkownika
In:
| param_name | type   | notes |
|------------|--------|-------|
| login      | string |       |
| hasło      | string |       |

Out:
| param_name | type   | notes                                            |
|------------|--------|--------------------------------------------------|
| auth-key   | string | null if invalid login data, look up auth-key def |


##### Rejestracja użytkownika
In:
| param_name | type   | notes                |
|------------|--------|----------------------|
| Imie       | string |                      |
| Nazwisko   | string |                      |
| e-mail     | string |                      |
| pesel      | string |                      |
| data_ur    | string | format to be defined |
| tel        | string |                      |
| hasło      | string |                      |
| login      | string |                      |

Out:
| param_name  | type           | notes                              |
|-------------|----------------|------------------------------------|
| status_code | StatusCodeEnum | look up definition earlier in file |


##### Edycja danych użytkownika
In:
| param_name | type   | notes                |
|------------|--------|----------------------|
| Imie       | string |                      |
| Nazwisko   | string |                      |
| e-mail     | string |                      |
| pesel      | string |                      |
| data_ur    | string | format to be defined |
| tel        | string |                      |
| hasło      | string |                      |
| login      | string |                      |
| auth-key   | string | lookup, auth-key def |

Out:
| param_name  | type           | notes                              |
|-------------|----------------|------------------------------------|
| status_code | StatusCodeEnum | look up definition earlier in file |

##### Wyloguj
In:
| param_name | type   | notes                |
|------------|--------|----------------------|
| auth-key   | string | look up auth-key def |

Out:
| param_name  | type           | notes                              |
|-------------|----------------|------------------------------------|
| status_code | StatusCodeEnum | look up definition earlier in file |

##### Pobierz dane użytkownika
In:
| param_name | type   | notes                |
|------------|--------|----------------------|
| auth-key   | string | look up auth-key def |

Out:
| param_name | type   | notes                |
|------------|--------|----------------------|
| Imie       | string |                      |
| Nazwisko   | string |                      |
| e-mail     | string |                      |
| pesel      | string |                      |
| data_ur    | string | format to be defined |
| tel        | string |                      |
| hasło      | string |                      |
| login      | string |                      |
| auth-key   | string | lookup, auth-key def |


##### Pobierz id skierowań użytkownika
In:
| param_name | type   | notes                               |
|------------|--------|-------------------------------------|
| auth-key   | string | look up auth-key def                |
| page       | int    | define from when start looking up   |
| count      | int    | number of elements to be downloaded |

Out:
| param_name  | type           | notes                              |
|-------------|----------------|------------------------------------|
| status_code | StatusCodeEnum | look up definition earlier in file |
| id_s        | [int]          | gives the list of id`s             |

##### Pobierz dane o skierowaniu
In:
| param_name | type   | notes                |
|------------|--------|----------------------|
| auth-key   | string | look up auth-key def |
| id         | int    | self explanatory     |

Out:
| param_name  | type           | notes                              |
|-------------|----------------|------------------------------------|
| status_code | StatusCodeEnum | look up definition earlier in file |

##### Rejestracja Skierowania

In:
| param_name | type   | notes                |
|------------|--------|----------------------|
| nr_skier   | string | format to be defined |
| auth-key   | string | look up auth-key def |

Out:
| param_name       | type                    | notes                              |
|------------------|-------------------------|------------------------------------|
| reservation_data | RezerwacjaTerminuStruct | look up definition earlier in file |
| status_code      | StatusCodeEnum          | look up definition earlier in file |

##### Wyszukiwanie terminów
In:
| param_name | type   | notes                |
|------------|--------|----------------------|
W.I.P. 

Out:
| param_name  | type           | notes                              |
|-------------|----------------|------------------------------------|
W.I.P. 

##### Zarezerwuj termin
In:
| param_name | type   | notes                |
|------------|--------|----------------------|
W.I.P. 

Out:
| param_name  | type           | notes                              |
|-------------|----------------|------------------------------------|
| status_code | StatusCodeEnum | look up definition earlier in file |

##### Pobierz dane placówki
In:
| param_name  | type   | notes                |
|-------------|--------|----------------------|
| auth-key    | string | look up auth-key def |
| id-placowki | string |                      | 

Out:
| param_name  | type               | notes                              |
|-------------|--------------------|------------------------------------|
| status_code | StatusCodeEnum     | look up definition earlier in file |
| data        | DanePlacowkiStruct | look up definition earlier in file |

##### Pobierz dane lekarza
In:
| param_name | type   | notes                |
|------------|--------|----------------------|
| auth-key   | string | look up auth-key def |
| id-lekarza | string |                      |

Out:
| param_name  | type              | notes                              |
|-------------|-------------------|------------------------------------|
| status_code | StatusCodeEnum    | look up definition earlier in file |
| data        | DaneLekarzaStruct | look up definition earlier in file |
