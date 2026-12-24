# Status projektu

FND-01 scalony w [PR #2](https://github.com/szydlaczek/SportivoApi/pull/2). [Dowody FND-01](plans/foundation.md) dotyczą hosta, sond i testów technicznych. Brak wdrożenia.

FND-02a obejmuje [izolowany eksperyment](research/directory-access.md), [proponowany kontrakt](specifications/directory-access.md) i [plan](plans/directory-access.md). Osobny test integracyjny AC-01 sprawdza logowanie OIDC i JWT Bearer z testowym Keycloak. [Test dwóch klubów](plans/directory-access.md) używa syntetycznych JWT i jednorazowego PostgreSQL. Logowanie i autoryzacja klubowa nie są dostępne w SportivoApi. Przed implementacją potrzebne są decyzje o IdP, wiązaniu kont i rzeczywistych uprawnieniach. [Roadmapa](ROADMAP.md).
