# Status projektu

FND-01 scalony w [PR #2](https://github.com/szydlaczek/SportivoApi/pull/2). [Dowody FND-01](plans/foundation.md) dotyczą hosta, sond i testów technicznych. Brak wdrożenia.

FND-02 częściowo zaimplementowany. Host weryfikuje JWT Keycloak. Directory ma własną pierwszą migrację i odczytuje aktywne członkostwa dla zweryfikowanego aktora. Test z rzeczywistym tokenem po PKCE potwierdza zmianę listy A/B na B po zatwierdzeniu dezaktywacji członkostwa A. [Plan i dowody](plans/directory-access.md) oddzielają testy migracji od wcześniejszej próby grantów. Directory udostępnia wewnętrzną kontrolę historii migracji. Host nie uruchamia jej przy starcie ani w sondach i nie migruje bazy automatycznie. Chronione trasy pozostają wyłącznie w testach. Brak provisioningu, publicznej listy klubów i autoryzacji operacji klubowych. Do ustalenia pozostają zasady wiązania kont i rzeczywiste granty. [Roadmapa](ROADMAP.md).
