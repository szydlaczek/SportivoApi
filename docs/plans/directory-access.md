# Plan FND-02

## FND-02a · zakres tego PR

1. Porównać wzorce Directory i Wolverine oraz sprawdzić wymagania OIDC i wersje pakietów.
2. W odrębnym procesie użyć syntetycznego realmu, testowego klienta i tymczasowych danych PostgreSQL. Przejść przez logowanie, HTTP i odrębne zakresy busa.
3. Opisać [wyniki i braki](../research/directory-access.md) przy [kryteriach](../specifications/directory-access.md). Zwykłe CI pozostaje regresją FND-01. Próba nie dodaje wymagań lokalnemu startowi API.

## Decyzje właściciela przed runtime

- Wybrać IdP i granice środowisk, zaufany issuer, audience API, rodzaj access tokenu, rejestrację klientów i dokładne adresy powrotu. Określić proces wiązania, dezaktywacji i odzyskiwania konta.
- Zatwierdzić pierwszą rzeczywistą operację oraz minimalną macierz grantów, zasady nadawania, cofania i audytu. Potwierdzić kontrakt odmowy, zachowanie dla niepowiązanej tożsamości i zakres listy.
- Uzgodnić niezbędne dane oraz czas przechowywania. Realny test na telefonie i produkcyjny IdP wymagają osobnej zgody i planu.

## Proponowane kolejne PR po akceptacji

1. Host i Platform. Skonfigurować JWT Bearer z zaufanej konfiguracji, HTTPS i rotacją kluczy. Wystawić wewnętrzny kontekst aktora powiązany z zakresem DI. AC-01/02 sprawdzać na poprawnych i błędnych tokenach, również ID tokenie, pustym sub, nbf, innym issuer z tym samym sub i zmienionym sub. Nie logować tokenów.
2. Directory. Oddzielny DbContext i historia migracji, unikalne powiązanie zewnętrzne i klucze z ClubId. Zapytanie listy i odczyt bieżącego dostępu po aktorze i klubie. AC-02/03 testować na czystym PostgreSQL z A/B, P/Q, nieaktywnym kontem i zduplikowaną parą. Nie utrwalać modelu z próby.
3. Kontrola w Wolverine. Wymagać polityki dla każdej chronionej wiadomości i sprawdzić kompletność testem architektury. Połączyć trasę z scoped bus. AC-04–07 testować przez obie ścieżki, również przy braku kontekstu, podmianie selektora, błędzie bazy i po commit cofnięcia w osobnym połączeniu. Licznik efektów po odmowie musi pozostać zerowy. Sprawdzić izolację równoległych żądań.
4. W CI dodać generowanie i kompilację handlerów, start obrazu Production oraz rzeczywiste wywołanie chronionej wiadomości. Sama sonda liveness nie dowodzi działania handlera. Osobno powtórzyć OIDC z docelowym klientem i TLS. Zachować kontrole FND-01, przy każdym PR powiązać testy z dokładnym SHA i niezależnym przeglądem.
