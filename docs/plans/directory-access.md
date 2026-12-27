# Plan FND-02

## FND-02a · zakończona próba jednorazowa

1. Porównać wzorce Directory i Wolverine oraz sprawdzić wymagania OIDC i wersje pakietów.
2. W odrębnym procesie użyć syntetycznego realmu, testowego klienta i tymczasowych danych PostgreSQL. Przejść przez logowanie, HTTP i odrębne zakresy busa.
3. Opisać [wyniki i braki](../research/directory-access.md) przy [kryteriach](../specifications/directory-access.md). W PR #3 CI sprawdzało regresję FND-01. Próba nie dodaje wymagań lokalnemu startowi API.

## AC-01–03 · powtarzalny test w tests/Integration/Oidc

[Instrukcja uruchomienia](../../README.md#izolowany-test-oidc). Testy uruchamiają `Program.Build` z rejestracją i middleware aplikacji na ASP.NET TestServer. Wyłącznie w testach dodajemy chroniony odczyt ICurrentActor oraz kontrolę pustego aktora przy braku uwierzytelnienia.

| Przypadek | Dowód |
| --- | --- |
| KeycloakTests | Testcontainers uruchamia przypięty digest Keycloak 26.8.4 na losowym porcie loopback. Playwright otwiera w Chromium logowanie publicznego klienta z wymaganym PKCE S256 i wyłączonym Direct Access Grants. Przechwytuje redirect, sprawdza adres, state i iss. Po wymianie kodu z verifier host pobiera metadane i klucze IdP. Prawdziwy access token daje 200 z dokładnym sub, zmieniony podpis i rzeczywisty ID token dają 401. Celowo oba tokeny mają audience API. |
| BearerValidationTests | Osobny klucz RSA tylko w pamięci. Poprawnie podpisana próba kontrolna daje 200. Brak tokenu, zmiana issuer lub audience o ukośnik, wygasły lub brakujący exp, przyszły nbf, brakujący lub biały sub oraz typ ID dają 401. Daty ustawiono po obu stronach bieżącego czasu bez oczekiwania na wygaśnięcie. |
| KeycloakConfigurationTests | Brak jednego z ustawień, pusty audience, query w issuer oraz niedozwolone HTTP zatrzymują rejestrację. |

### KeycloakTests · jeden login i bieżące członkostwa

[Uruchomienie testu OIDC](../../README.md#izolowany-test-oidc). Ten sam host
obsługuje dwie chronione trasy testowe. Obie odrzucają ID token i zmieniony
podpis (401). Test stosuje migrację Directory na czystym PostgreSQL
przypiętym jak w DirectoryTests i sprawdza wpis historii. Trasa członkostw
korzysta z właściwego MembershipReader w zakresie żądania.

- AC-02. Przed powiązaniem wynik nie zawiera konta ani klubów. Tabele kont,
  powiązań i członkostw są puste. Test jawnie przypisuje do P dokładny issuer
  działającego realmu i sub użytkownika z importu, sprawdzone wcześniej przez host.
- AC-03. Jeden access token daje identyfikatory P i A/B. Osobna transakcja
  dezaktywuje członkostwo A. Przed zatwierdzeniem nadal widać A/B, potem tylko B.
  Wyłączenie klubu B opróżnia listę, ponowna aktywacja przywraca B.
  Wyłączenie P usuwa z wyniku konto i kluby. Test odczytuje końcowy stan
  konta, powiązania i obu członkostw z bazy.

To test wewnętrznego odczytu. Nie ustala publicznego kontraktu odpowiedzi
dla braku powiązania lub wyłączonego konta. Nie sprawdza polityki Wolverine
ani cofnięcia grantu.

BearerValidationTests sprawdza również brak konfiguracji (401), błędny format, obcy podpis, niedozwolony algorytm, liczbowy i wielowartościowy sub, typ tokenu, ten sam sub przy dwóch issuerach i izolację równoległych żądań. Tylko testy syntetyczne podstawiają statyczne klucze zamiast discovery.

Wymaganie pola payload `typ=Bearer` odpowiada wybranemu profilowi Keycloak. Nie zakładamy identycznej konwencji innego IdP. Wyjątek HTTP dla discovery ograniczono do loopback. Konto i hasło istnieją tylko w teście i tymczasowym kontenerze. Nie włączać nagrywania przeglądarki ani diagnostyki zawierającej dane logowania. Host przypina Microsoft.Bcl.Cryptography 10.0.16 z powodu [wcześniejszego NU1903](../research/directory-access.md).

Host korzysta z [odświeżania metadanych po nieznanym kluczu](https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.authentication.jwtbearer.jwtbeareroptions.refreshonissuerkeynotfound?view=aspnetcore-10.0). Test nie wymusza rotacji kluczy i nie sprawdza produkcyjnego TLS, telefonu, polityk Wolverine ani uprawnień klubowych. Nie odtwarza 14 scenariuszy FND-02a. Poniższe decyzje pozostają otwarte.

## Directory · trwały odczyt AC-02/03

Etap drugi, FND-02 częściowo zrealizowany. [Instrukcja](../../README.md#directory-i-migracja).
Moduł rejestruje scoped `DirectoryDbContext` i wewnętrzny `MembershipReader`.
EF Core 10.0.16 i dostawca Npgsql 10.0.4 korzystają z istniejącego źródła
połączeń hosta. Schemat `directory` ma odrębną tabelę `__EFMigrationsHistory`.
Migracja `20261225091343_InitialDirectory` rozdziela konto od zewnętrznego
powiązania. Klucz złożony (Issuer, Subject) z kolacją C porównuje dokładne
wartości. Klucz członkostwa to (AccountId, ClubId). Klucze obce wymagają
istniejącego konta i klubu. Odczyt nie zapisuje danych, nie buforuje listy
i nie zastępuje sprawdzenia grantu do konkretnej operacji.

| Test w DirectoryTests | Co sprawdza |
| --- | --- |
| Idempotent_sql_preserves_data_and_enforces_exact_external_links | SQL wygenerowany z migracji na czystym PostgreSQL, zgodność modelu z migawką, ponowna aplikacja po zasianiu danych, odrębny schemat historii i jeden wpis. Tożsamości o różnym issuer lub wielkości liter wskazują inne konto. Dokładny duplikat na innym koncie odrzuca PostgreSQL (23505). Kontrola kolumn tekstowych wyklucza dodatkowe pole na token. |
| Verified_actor_sees_only_active_memberships_after_commit_with_the_same_jwt | Drugi czysty kontener, rzeczywista rejestracja Program.Build, dwukrotne MigrateAsync i testowa projekcja przez JWT Bearer. P widzi A/B, Q nie ma członkostw. Nieznana tożsamość nie tworzy danych. W bazie pozostają wyłącznie oczekiwane pary. Niezależna transakcja dezaktywuje członkostwo A. Ten sam JWT daje A/B przed commit i tylko B po nim. Odczyt po ClubId sprawdza też nieznany klub, nieaktywne konto i klub. |

Testy Directory używają obrazu PostgreSQL przypiętego digestem z Compose. To czysta
instalacja i powtórzenie tej samej wersji. Nie sprawdzono aktualizacji ze
starszego schematu, wycofania na danych użytkowych ani migracji na środowisku
wdrożonym. W DirectoryTests token podpisano lokalnym RSA. Opisany wyżej
KeycloakTests powtarza odczyt z rzeczywistym tokenem po PKCE. Projekcja testowa nie ustala odpowiedzi HTTP
dla kont niepowiązanych lub wyłączonych. Nie dodano publicznego zapytania,
polityki grantów ani zmian do Wolverine. Ryzykiem przed udostępnieniem
pierwszej trasy jest uruchomienie bez migracji, którego nie wykrywa sonda
łączności. Sposób wywołania kontroli przy wdrożeniu pozostaje do ustalenia.

### Kontrola historii migracji Directory

Wewnętrzna metoda `DirectoryDbContext.HasCurrentMigrationHistoryAsync`
porównuje identyfikatory migracji z assembly z wpisami w
`directory."__EFMigrationsHistory"` w bieżącym zakresie DI. Wymaga niepustego
zestawu oczekiwanych migracji i dokładnej zgodności identyfikatorów, łącznie
z wielkością liter. Przekazuje anulowanie i błędy połączenia do wywołującego.
Host nie wywołuje jej przy starcie ani z sond. Readiness nadal wykonuje `SELECT 1`.

[Uruchomienie DirectoryTests](../../README.md#directory-i-migracja).
Test `Migration_history_must_match_directory_exactly_without_writes` używa
sesji PostgreSQL tylko do odczytu i osobnej sesji do zmian. Sprawdza brak
schematu, historię w public, rzeczywistą migrację, dodatkowy wpis, pustą
historię, zmianę wielkości liter, przywrócenie zgodności, anulowanie
i zatrzymanie bazy. Porównuje stan schematu, wpisy historii i konto
kontrolne przed odczytem i po nim. Zgodność identyfikatorów nie potwierdza
integralności tabel, możliwości wycofania migracji ani gotowości produkcyjnej.

## AC-02–07 · izolacja klubów w tests/Integration/Clubs

Po locked restore i buildzie Release z [README](../../README.md) uruchom z katalogu głównego

```bash
dotnet test tests/Integration -c Release --no-build --filter FullyQualifiedName~Sportivo.Integration.Clubs
```

Pełny zestaw testów CI zawiera ten test. Używa lokalnego Dockera, PostgreSQL z digestem z Compose i walidatora Bearer z AC-01. JWT podpisuje test własnym kluczem RSA. Nie uruchamia kolejnego logowania w Chromium. Tabele istnieją tylko w jednorazowym kontenerze.

- **AC-02/03**. Zmiana wielkości litery w sub albo drugi zaufany issuer z tym samym sub daje pustą listę i 403 bez dodania tożsamości. Drugi TestServer weryfikuje osobny podpis. Lista P zawiera A i B, lista Q jest pusta.
- **AC-04/05**. P odczytuje A, ale nie B mimo claimu permission. Wpis probe.read dla Q w B nie przechodzi na P ani nie zastępuje członkostwa Q. Brak selektora, nieznany klub i nieaktywne konto, klub lub członkostwo blokują odczyt.
- **AC-06**. Osobna sesja usuwa grant A. Ten sam token P daje 200 przed commit i 403 po nim. Członkostwa pozostają widoczne. Po przywróceniu dostępu zatrzymanie bazy zmienia 200 na testowe 503.
- **AC-07**. Każdy przypadek przechodzi przez HTTP i bezpośrednie InvokeAsync w nowym zakresie DI. Handler pobiera zweryfikowaną tożsamość z uwierzytelnienia żądania. Brak kontekstu aktora daje 401. Licznik po każdym wywołaniu potwierdza brak efektu przy odmowie.

To test jednego handlera z testowym kontekstem HTTP. Nie obejmuje procesów w tle, wspólnej polityki wszystkich wiadomości, równoległych zapisów biznesowych ani wdrożonej aplikacji. Dane i odpowiedzi testowe nie przesądzają o modelu trwałym ani docelowym kontrakcie.

## Decyzje przed kolejnymi etapami

- Ustalić dla Keycloak granice środowisk, zaufany issuer, audience API, rodzaj access tokenu, rejestrację klientów i dokładne adresy powrotu. Określić proces wiązania, dezaktywacji i odzyskiwania konta.
- Zatwierdzić pierwszą rzeczywistą operację oraz minimalną macierz grantów, zasady nadawania, cofania i audytu. Potwierdzić kontrakt odmowy, zachowanie dla niepowiązanej tożsamości i zakres listy.
- Uzgodnić niezbędne dane oraz czas przechowywania. Realny test na telefonie i produkcyjny IdP wymagają osobnej zgody i planu.

## Etapy wdrażania w kodzie

1. Host i Platform. Pierwszy etap runtime obejmuje AC-01 i przekazanie dokładnego issuer oraz subject z AC-02. [Konfiguracja](../../README.md#konfiguracja-jwt-bearer) pochodzi z ustawień hosta. Token nie jest zapisywany. Dalsze etapy wymagają osobnych PR.
2. Directory. Oddzielny DbContext i historia migracji, unikalne powiązanie zewnętrzne i klucze z ClubId. Zapytanie listy i odczyt bieżącego dostępu po aktorze i klubie. AC-02/03 testować na czystym PostgreSQL z A/B, P/Q, nieaktywnym kontem i zduplikowaną parą. Nie utrwalać modelu z próby.
3. Kontrola w Wolverine. Wymagać polityki dla każdej chronionej wiadomości i sprawdzić kompletność testem architektury. Połączyć trasę z scoped bus. AC-04–07 testować przez obie ścieżki, również przy braku kontekstu, podmianie selektora, błędzie bazy i po commit cofnięcia w osobnym połączeniu. Licznik efektów po odmowie musi pozostać zerowy. Sprawdzić izolację równoległych żądań.
4. W CI dodać generowanie i kompilację handlerów, start obrazu Production oraz rzeczywiste wywołanie chronionej wiadomości. Sama sonda liveness nie dowodzi działania handlera. Osobno powtórzyć OIDC z docelowym klientem i TLS. Zachować kontrole FND-01, przy każdym PR powiązać testy z dokładnym SHA i niezależnym przeglądem.
