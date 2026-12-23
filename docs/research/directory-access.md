# FND-02a · dowód koncepcji Directory

**Wniosek.** Dla jednej osoby można zwrócić dwa aktywne kluby i dopuścić operację tylko w jednym. Po cofnięciu grantu PostgreSQL pozwolił odmówić następnego odczytu na tym samym, nadal poprawnym access tokenie. Wystarczył odczyt przy każdej decyzji. Wybór IdP produkcyjnego i polityki ról pozostaje otwarty.

Próba w Codex Cloud poza repozytorium, przy bazie SportivoApi `79d9dd0c7b9c708ead22239cd9562dc231167ebe`. Poniższe ścieżki należały wyłącznie do tymczasowego ASP.NET TestServer. Nie dodano klienta, realmu, tabel, pakietów ani endpointów do aplikacji. To zapis eksperymentu jednorazowego. CI nie odtwarza pełnej próby. Późniejszy [test AC-01](../plans/directory-access.md) automatyzuje część dotyczącą uwierzytelnienia.

## Porównanie z OpenNexusApi

Odczyt kodu w rewizji `b0afcf25db2b776d2915849d3dfd77be7cf8bb1b` bez zmian w CRM.

- [DirectoryAccessService](https://github.com/szydlaczek/OpenNexusApi/blob/b0afcf25db2b776d2915849d3dfd77be7cf8bb1b/api/src/Modules/Directory/Services/DirectoryAccessService.cs) sprawdza aktywność tenanta i członkostwo po issuer i subject. Wynik pamięta w obrębie żądania. [MembershipAccessReader](https://github.com/szydlaczek/OpenNexusApi/blob/b0afcf25db2b776d2915849d3dfd77be7cf8bb1b/api/src/Modules/Directory/Services/MembershipAccessReader.cs) jawnie ogranicza odczyt poza HTTP. W Sportivo proponujemy jawny ClubId, oddzielne rozpoznanie konta i świeży odczyt bez współdzielonego cache. Pomijamy klucze maszynowe i mechanizm właściciela otrzymującego pełny katalog.
- [ApplicationRequestMiddleware](https://github.com/szydlaczek/OpenNexusApi/blob/b0afcf25db2b776d2915849d3dfd77be7cf8bb1b/api/src/Platform/OpenNexus.Platform.Application/ApplicationRequestMiddleware.cs) kontroluje tożsamość i wymagany dostęp przed walidatorami. To wzorzec dla docelowej polityki Wolverine. Sama ochrona endpointu nie obejmie wywołania przez bus. W eksperymencie sprawdzenie znajdowało się na początku pojedynczego handlera.

## Odtworzenie warunków

1. Uruchomić jednorazowy [Keycloak 26.8.4](https://github.com/keycloak/keycloak/releases/tag/26.8.4) w trybie start-dev z osobnym realmem probe, lokalną bazą H2 IdP i portem dostępnym wyłącznie na loopback. [Pełny hostname](https://www.keycloak.org/server/hostname) ustawiono na `http://127.0.0.1:18188`. Weryfikator działał na hoście. Issuer discovery, konfiguracji i JWT był identyczny, z końcówką `/realms/probe`. Adres sieciowy kontenera nie jest aliasem issuer. Dla środowisk docelowych zaplanować stabilny HTTPS dostępny z klienta i API.
2. Klient publiczny fixture, wyłącznie standardowy code flow, wymagane [PKCE S256](https://www.rfc-editor.org/rfc/rfc7636#section-4), implicit i Direct Access Grants wyłączone. Jedyny callback `http://127.0.0.1:18189/callback`. Mapper audience dodawał probe-api, dwa inne dodawały role=global-admin i permission=probe.read do obu access tokenów. Keycloak ostrzegł o domyślnym Full Scope Allowed. Przed rzeczywistym użyciem ograniczyć scope klienta.
3. Dwa osobne konteksty Chromium w Playwright, syntetyczne konta P i Q, formularz logowania Keycloak. Klient odczytał [discovery i adresy OIDC](https://www.keycloak.org/securing-apps/oidc-layers), użył scope openid, losowego state i verifier. Przechwycono powrót w przeglądarce, sprawdzono state i iss odpowiedzi, kod wymieniono z verifier bez sekretu klienta. Użyto rzeczywistych access tokenów Keycloak. Bez ROPC, samodzielnego podpisywania JWT i testu mobilnego callbacku. Nie badano sesji ID token ani odświeżania.
4. SDK 10.0.405, [JwtBearer](https://www.nuget.org/packages/Microsoft.AspNetCore.Authentication.JwtBearer/10.0.16) i TestHost 10.0.16, IdentityModel 8.19.2, WolverineFx.RuntimeCompilation 7.3.0, Npgsql 10.0.4. NuGet zgłosił [NU1903 dla Microsoft.Bcl.Cryptography 10.0.2](https://github.com/advisories/GHSA-jhxf-6qff-p2jg). Po przypięciu 10.0.16 w scratch przeszły restore -warnaserror i analiza zależności przechodnich bez znanych podatności. Build Release przeszedł. W profilu Production pierwszy start z handlerem wymagał statycznego kodu Wolverine. Uruchomiono `dotnet run -- codegen write` z obsługą poleceń JasperFx i ponownie skompilowano projekt.
5. [Walidacja JWT Bearer](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/configure-jwt-bearer-authentication?view=aspnetcore-10.0) korzystała z discovery i kluczy IdP. Włączone sprawdzanie podpisu RS256, issuer, audience, exp i czasu życia, zerowa tolerancja czasu, bez mapowania claimów. Dodatkowo wymagano dokładnego iss i niepustego sub. Tylko lokalny transport metadanych HTTP wymagał RequireHttpsMetadata=false. Nie przenosić do wdrożenia.
6. W oddzielnym PostgreSQL 17.12 utworzyć tymczasową tabelę na jednym połączeniu, z polami iss, sub, club, club_active, member_active i can_read. Dla P dodać A i B z aktywnym klubem i członkostwem, can_read tylko w A. Dodać dwa kontrolne wpisy z prawem w B, jeden z dodatkowym ukośnikiem w issuer, drugi ze zmienionym sub. Dla Q brak wpisów. Parametryzowany odczyt filtrował parę i obie flagi aktywności. Handler porównywał selektor z klubem w wyniku i sprawdzał can_read.
7. Dla każdego wiersza poniżej wykonać GET przez TestServer oraz osobny InvokeAsync z nowego zakresu DI. Do bezpośredniego wywołania użyto principal zweryfikowanego przez AuthenticateAsync w syntetycznym HttpContext albo braku kontekstu przy braku uwierzytelnienia. Bus zwracał typowaną decyzję. Kody HTTP należą do warstwy transportowej.

## Wyniki według [AC](../specifications/directory-access.md)

14 przypadków przeszło obiema ścieżkami. Powtórzono sekwencję z czasem życia 600 s i 35 s. W każdej sekwencji ten sam token P pozostawał w pamięci od pierwszej zgody do ostatniej odmowy.

| AC | Stan i próba | Wynik HTTP i zgodna decyzja busa |
| --- | --- | --- |
| 01, 07 | Brak tokenu oraz zmieniony podpis, /probe/A | 401 w obu przypadkach |
| 02–05, 07 | P, /list i /probe/A, B, X (nieznany) | 200 [A,B], 200, 403, 403 |
| 03–05, 07 | Q, /list i /probe/A | 200 [], 403 |
| 06, 07 | P po ustawieniu can_read=false w A, /probe/A i /list | 403, 200 [A,B] |
| 06, 07 | P po wyłączeniu członkostwa A i odtworzeniu grantu, /list i /probe/A | 200 [B], 403 |
| 06, 07 | P po wyłączeniu klubu B z istniejącym grantem, /list i /probe/B | 200 [], 403 |

Dodatkowe trzy próby HTTP dały 401. Przy ważnym JWT w osobnych uruchomieniach zmieniono oczekiwane audience oraz dokładny issuer w dodatkowej kontroli o końcowy ukośnik. W trzeciej próbie odczekano 36 s po sekwencji z JWT ważnym 35 s i wysłano ten sam token.

**Granice dowodu.** Sprawdzono aktualność po autocommit w jednej sesji PostgreSQL. Nie testowano osobnych transakcji współbieżnych, awarii bazy, rotacji kluczy, nbf w przyszłości, braku sub, statusu konta, modelu trwałego ani rzeczywistego middleware wszystkich wiadomości. Brak tokenu i zły podpis prowadziły na busie do braku aktora. Nie badano niezależnych procesów w tle. [Plan](../plans/directory-access.md) rozdziela te zadania od doświadczenia lokalnego.
