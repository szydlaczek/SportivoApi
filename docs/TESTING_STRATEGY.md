# Testy i dowody

Unit: inwarianty członkostwa, powtarzalność treningu i terminy; integracja: prawdziwy PostgreSQL (Testcontainers), migracje na czystej bazie, ograniczenia i transakcje, scoped Wolverine, cofnięcie grantu. Functional: API z dwoma klubami, 401/403/404 według kontraktu, brak różnicy wyniku zależnej od istnienia obcego rekordu. Architecture: graf referencji, brak obcych DbContext, brak routingu bez jawnej polityki. Contract: generowany OpenAPI, klient mobilny i porównanie zmian łamiących. Testy bezpieczeństwa na systemie własnym: nieuprawnione zasoby, odmowa po cofnięciu, brak sekretów/logów, poprawna obsługa provider events. Zielony build nie zastępuje testu zachowania.

Mobile po API: test komponentów, flow w Maestro (logowanie, dziecko, grafik, odczyt uprawnień), oba systemy na buildach dev; push i checkout też na urządzeniach testowych. Nie blokować każdego PR kosztownym EAS buildem; przed pilotem oba realne buildy obowiązkowe. Testowe dane i checkout, nigdy karty prawdziwego uczestnika.

Dla każdego slice'a plan testów ze śladem AC → nazwa testu → środowisko. W dowodach lub PR: dokładny SHA, polecenia/suite, liczby pass/fail/skip, niezależna recenzja, ograniczenia i nieuruchomione kontrole. Discovery nie zawiera uruchamialnych testów produktu.
