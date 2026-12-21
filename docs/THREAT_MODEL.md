# Model zagrożeń: pierwszy zakres

Granice zaufania: aplikacja ↔ API ↔ IdP, API ↔ moduły/PostgreSQL, API ↔ operator płatności, API ↔ APNs/FCM przez Expo. Identyfikator z klienta nie nadaje uprawnień. Główne aktywa: dane dzieci, relacje opiekunów, tokeny, uprawnienia, saldo i ważność karnetu.

| Ryzyko | Ochrona i dowód przed wydaniem |
| --- | --- |
| Wyciek między klubami lub po zmianie klubu | Autoryzacja obiektowa serwera, klucze tenantowe; test 2 klubów także dla list/detali/eksportu i zadań; test późnej odpowiedzi mobilnej. |
| Opiekun uzyskuje cudzy profil lub utrzymuje cofnięty dostęp | Zaproszenie jednokrotne z terminem, relacja zatwierdzana przez klub; test obcego dziecka, odwołania przy tym samym JWT i audytu. |
| Stary lub podwójny webhook nadaje karnet | Wspierana weryfikacja operatora, deduplikacja, kontrola stanu, idempotency key operacji; test merchant/kwota/waluta i powtórek na własnym sandboxie. |
| Push na ekranie blokady lub do złego konta | Neutralny komunikat, aktualizacja rejestracji po wylogowaniu i serwerowa autoryzacja treści; smoke na obu systemach. |
| Przejęcie sesji, eskalacja admina, dane w logach | OIDC/PKCE, odwołanie sesji, osobne uprawnienia platformowe, audyt i polityka logowania bez PII; test cofnięcia/dwóch kont i skan sekretów. |
| Masowe pozyskiwanie danych lub utrata bazy | Limity i minimalne odpowiedzi API; eksport z grantem i audytem; restore drill z danymi testowymi. |

Model wstępny. Osobny model przed płatnościami, importem/eksportem, plikami, sklepikiem i rankingiem.
