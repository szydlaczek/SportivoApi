# FND-02 · Tożsamość i dostęp do klubu

Status FND-02a obejmuje [research i eksperyment](../research/directory-access.md) oraz [plan](../plans/directory-access.md). Zatwierdzono Keycloak do logowania i Directory w API do kontroli uprawnień. Pierwszy etap Host i Platform obejmuje AC-01 i przekazanie dokładnej pary z AC-02. Drugi etap obejmuje trwałe powiązanie i wewnętrzny odczyt aktywnych członkostw z AC-02/03. [Test po jednym logowaniu PKCE](../plans/directory-access.md) łączy AC-01 z odczytem wewnętrznym AC-02/03 na PostgreSQL po migracji. Kontrakt HTTP listy i zasady wiązania kont pozostają propozycją. Źródła wymagań to STV-01/02 z [roadmapy](../ROADMAP.md), [model Directory & Access](../DOMAIN_MODEL.md) i [architektura](../ARCHITECTURE.md).

Jako osoba aktywna w kilku klubach chcę zobaczyć swoje kluby i wykonać operację tylko tam, gdzie nadal mam do niej dostęp. Jako administrator klubu chcę, by cofnięcie dostępu obowiązywało przy kolejnej decyzji, również w otwartej sesji.

## Kryteria akceptacji

| ID | Obserwowalny kontrakt |
| --- | --- |
| AC-01 | HTTP przyjmuje wyłącznie access token przeznaczony dla API. Obowiązkowe są zaufany podpis i dozwolony algorytm, dokładny issuer, właściwy audience, ważność czasowa z wymaganym exp i kontrolą nbf oraz niepusty sub. Brak tokenu, nieprawidłowa sygnatura, błędny iss lub aud, token przed czasem albo po terminie dają 401 przed operacją. |
| AC-02 | Directory wiąże konto przez unikalną parę (iss, sub) porównywaną dokładnie. Bez zmiany wielkości liter, obcinania ukośników, łączenia przez e-mail czy dopasowania po samym sub. Zweryfikowana tożsamość bez powiązania nie tworzy konta ani praw. |
| AC-03 | Lista zwraca 200 i wyłącznie kluby aktywne z aktywnym członkostwem aktywnego konta. Dla osoby bez członkostwa wynik jest pusty. Lista nie wymaga grantu operacji. |
| AC-04 | Operacja klubowa wymaga jawnego ClubId. Wartość wskazuje klub, nie przyznaje praw. Brak selektora nie wybiera domyślnego klubu. Brak członkostwa, nieaktywny klub, nieznany klub i brak grantu dają tę samą odmowę 403 bez szczegółów i efektów. Identyfikatory dodatkowe należy sprawdzać w obrębie tego samego klubu. |
| AC-05 | Osoba P ma aktywne członkostwa A i B oraz wyłącznie w A syntetyczny grant probe.read. Lista zawiera A i B. Próba w A daje 200, w B daje 403. Osoba Q bez członkostwa nie ma dostępu nawet w A. Claim roli, permission, globalny administrator ani dane wejściowe nie zastępują aktualnego grantu. |
| AC-06 | Po zatwierdzonym cofnięciu probe.read w A kolejne wywołanie z identycznym, nadal ważnym JWT daje 403. Lista nadal zawiera A i B. Dezaktywacja członkostwa A usuwa A z listy nawet przy istniejącym grancie. Odcięcie klubu B usuwa B. Brak możliwości odczytu praw nigdy nie daje zgody. |
| AC-07 | HTTP wywołuje typowaną wiadomość przez scoped IMessageBus. Bezpośrednie wywołanie przez bus w nowym zakresie DI wymaga zweryfikowanego kontekstu. Brak tożsamości oznacza odmowę uwierzytelnienia, brak praw odmowę dostępu. Kontrola musi poprzedzać walidację biznesową i efekt także poza trasą HTTP. |

Rozróżniamy listę własnych klubów, która nie przyjmuje selektora, oraz operację klubową. Aktor pochodzi z zaufanego kontekstu serwera. Nazwa grantu jest stałą operacji. Nie serializujemy principal ani JWT w wiadomości. Cofnięcie grantu zmienia autoryzację, sam JWT pozostaje ważny. Dla rozpoczętych wcześniej zapisów potrzebna będzie oddzielna decyzja o transakcji i współbieżności.

Poza FND-02a pozostają publiczne trasy, schemat i migracje, provisioning, zaproszenia, macierz ról, dostawca produkcyjny, administracja platformą, aplikacja mobilna i wdrożenia. probe.read służy tylko próbie.
