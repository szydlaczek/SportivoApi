# Architektura

## Decyzja potwierdzona: .NET 10, Wolverine i modularny monolit

Jeden proces API i jedna baza PostgreSQL na środowisko; granice modułów na poziomie projektów, schematów i DbContext każdego modułu, z osobną historią migracji. EF Core, FluentValidation, CQRS przez Wolverine, vertical slices; komendy i zapytania typowane, wejście do modułu przez publiczne kontrakty. DDD dla inwariantów, nie obowiązkowe agregaty dla prostych odczytów. ASP.NET Minimal API wywołuje scoped Wolverine. Ścieżka kontroli: tożsamość → aktywne członkostwo → uprawnienie do zasobu → walidacja w slice → efekt. Testujemy także wywołanie handlera z magistrali, nie tylko HTTP. Zapisy wielomodułowe: jawna orkiestracja i zdarzenia, bez obcego DbContext; brak mikroserwisów.

[Zweryfikowany wzorzec CRM](https://github.com/szydlaczek/OpenNexusApi/blob/b0afcf25db2b776d2915849d3dfd77be7cf8bb1b/README.md): moduły IModule, oddzielne schematy, zewnętrzne JWT, bieżące granty z Directory, wspólne middleware, wersjonowanie zapisów, osobne specyfikacje. Nie przenosimy encji CRM, generatorów, wielowarstwowego modelu integracji ani gotowego systemu pól niestandardowych. Wzorzec z repo OpenNexusApi; osobne repo pod nazwą CRMapi nie było dostępne.

## Decyzja z 24 grudnia 2026 · Keycloak i Directory

Keycloak odpowiada za logowanie. Directory w SportivoApi będzie odpowiadać za powiązania kont, członkostwa i aktualne uprawnienia klubowe. Host sprawdza access token i udostępnia Platform parę issuer i subject w zakresie żądania. Claimy ról i uprawnień nie nadają dostępu. [Plan etapów](plans/directory-access.md) oddziela weryfikację tożsamości od późniejszej kontroli dostępu.

## Decyzje proponowane

- Osobny realm na środowisko, bez wspólnych kont CRM. Native authorization code + PKCE, systemowa przeglądarka, bez sekretu klienta.
- Ścieżki klubowe z jawnym ClubId, sprawdzanym względem kontekstu i bieżącego grantu. Indeksy oraz unikalność z ClubId, złożone powiązania w ramach modułu, dane klubowe nie mają ścieżki „bez filtra”. RLS rozważyć jako dodatkową warstwę po zbadaniu pooling/migracji, nie zamiast sprawdzania ACL. Globalna administracja osobno, bez zwykłego dostępu do danych rodziny.
- Transakcja dla zmian w jednym module. [Wolverine EF Core inbox/outbox](https://wolverinefx.io/guide/durability/efcore/outbox-and-inbox) od pierwszego trwałego efektu asynchronicznego; zapis domenowy i zdarzenie atomowe, handler ponawialny, oddzielne przypadki dostarczenia. PostgreSQL przed brokerem; RabbitMQ tylko po wykazaniu potrzeby transportu. Redis tylko po profilu powtórnych odczytów, bez cache grantów w pierwszym etapie.
- Serilog z redakcją i korelacją, OpenTelemetry dla metryk, śladów i zdrowia, OpenAPI wersjonowane, Swagger UI development-only. Docker Compose od Foundation, k3s nie jest potrzebny do MVP. Żadna publiczna aplikacja ani produkcja nie powstaje w discovery.
- Mobile: Expo Router i role jako nawigacja, ale serwer wymusza uprawnienia. TanStack Query dla danych serwera, klucze z kontem i ClubId, abort/czyszczenie stanu po przełączeniu klubu i wylogowaniu; Zustand dla krótkotrwałego stanu UI. React Native Paper, tokeny kolorów/typografii, jasny/ciemny, PL/EN i czytniki ekranu. Access token w pamięci, materiał potrzebny do odświeżenia w SecureStore, bez cache profili dzieci na dysku. W MVP operacje zapisu online; przy utracie sieci jasny stan, bez niejawnego ponawiania. EAS Build dla kanałów dev/preview/production; EAS Submit dopiero po zgodzie na publikację.
