# FND-01: uruchamialny fundament SportivoApi

Status: scalono w [PR #2](https://github.com/szydlaczek/SportivoApi/pull/2). Źródło: brief §1, §2, §6, §9–§12 i dyspozycja „Najpierw API”. Cel: pierwszy wąski PR, który można uruchomić i zrecenzować bez konta płatnego, bez projektowania całego IAM. Jako wykonawca chcę uruchomić jeden host, bezpiecznie sprawdzić strukturę modułów i mieć powtarzalne CI przed pierwszym zapisem klubowym.

- FND-01 AC-01: na czystym checkout build .NET 10 i start Compose przechodzą zgodnie z README. Żadne domyślne poświadczenia produkcyjne.
- AC-02: host publikuje minimalny health/ready bez szczegółów wewnętrznych; przy celowo niedostępnym PostgreSQL ready zwraca 503, live pozostaje 200 dla działającego procesu.
- AC-03: test uruchamia typowaną, syntetyczną wiadomość przez scoped Wolverine, nie przez ręczne wywołanie handlera; architektura blokuje zależność do wewnętrznego modułu. Żadna publiczna trasa danych i żadne dane użytkowników.
- AC-04: CI z odtworzeniem wersji zależności, kompilacją, testami, OpenAPI/Swagger tylko zgodnie z planem i co najmniej obrazem + produkcyjnym profilem bez Swagger UI. README rozróżnia status i instrukcję od przyszłego API.
- AC-05: po sprawdzeniu diffu i CI evidence podaje dokładny SHA, wyniki, ograniczenia i co faktycznie zostało uruchomione. Brak wdrożenia.

Poza zakresem: konta, Keycloak, tabele biznesowe i migracje danych, endpointy tenantowe, Redis, RabbitMQ, mobilny projekt, płatności, automatyczny deploy. FND-02 to oddzielnie recenzowana specyfikacja Identity/Directory i przypisania grantu: 401 bez tokenu, odmowa z obcym klubem, cofnięcie przy tym samym ważnym JWT i denial z busa.
