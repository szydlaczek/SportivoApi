# Zmiany

## Niewydane

- Pakiet discovery: wizja, wymagania, research, architektura, granice domen, ryzyko, roadmapa i plan pierwszego przyrostu API.
- FND-01 scalony. Host .NET 10, sondy PostgreSQL, granice modułów, testy Wolverine, Swagger lokalny, Docker i CI. Bez migracji i wdrożeń.
- FND-02a. Specyfikacja i plan Directory oraz wynik izolowanej próby OIDC i bieżących grantów. Bez zmian hosta, zależności i CI.
- FND-02 AC-01. Automatyczny test Code + PKCE S256 z Keycloak i podpisane przypadki kontrolne JWT w CI. Zmiany zależności dotyczą wyłącznie testów.
- FND-02 AC-02–07. Izolowany test dwóch klubów, cofnięcia grantu po commit i awarii PostgreSQL przez HTTP i scoped Wolverine. Bez zmian aplikacji.
- FND-02 Host i Platform. Walidacja JWT Keycloak, aktor w zakresie żądania i testy rzeczywistego potoku. Bez nowych tras publicznych i bazy Directory.
- FND-02 AC-02/03. Pierwsza migracja Directory, odczyt aktywnych członkostw i testy powtórnej aplikacji na PostgreSQL. Bez tras publicznych i automatycznej migracji.
- FND-02 AC-01–03. Jeden test łączy logowanie Keycloak przez PKCE z odczytem członkostw na PostgreSQL po migracji Directory. Bez zmian aplikacji.
- FND-02. Wewnętrzne porównanie historii migracji Directory z identyfikatorami w assembly. Bez zmian sond HTTP i automatycznych migracji.
