# Status projektu

FND-01 scalony w [PR #2](https://github.com/szydlaczek/SportivoApi/pull/2). [Dowody FND-01](plans/foundation.md) dotyczą hosta, sond i testów technicznych. Brak wdrożenia.

FND-02, etap Host i Platform. Po [decyzji o Keycloak i Directory](ARCHITECTURE.md) host waliduje JWT Bearer i udostępnia zweryfikowanego aktora w zakresie DI. [Plan i dowody](plans/directory-access.md) rozróżniają testy hosta od [wcześniejszego eksperymentu](research/directory-access.md). Trasy chronione oraz dane dwóch klubów istnieją tylko w testach. Kolejne decyzje obejmują wiązanie kont i rzeczywiste granty. Bez instalacji IdP i migracji. [Roadmapa](ROADMAP.md).
