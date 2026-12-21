# Roadmapa

Kolejność API przed Mobile. Po fundamentach API uruchamiamy aplikację mobilną na uzgodnionym kontrakcie, nie budujemy pół roku backendu bez walidacji UX. Każdy etap ma wyjście, a nie tylko listę ekranów. Szacunki to osobodni pracy łącznie z przeglądem/testami, nie terminy kalendarzowe ani wycena. Jeden doświadczony wykonawca, reuse znanych wzorców, jedna aplikacja na dwa systemy, jeden operator płatności, brak formalnego audytu zewnętrznego w estymacji.

| Etap i epiki | Dowód ukończenia | Złożoność i orientacyjne osobodni |
| --- | --- | --- |
| 0 Discovery | Zatwierdzony zakres, architektura, ryzyka, plan pierwszego PR. | M, 3–6 |
| 1 Foundation STV-01/02 | API startuje od zera, build i CI; dwa kluby i aktualne uprawnienia; następnie mobilny login i wybór kontekstu na Android/iOS. | L, 12–20 |
| 2 Core STV-03/04/05/07 | Cztery grupy, rodzic z dwojgiem dzieci, grafik ze zmianą i odnotowanie obecności, CSV w oddzielnym slice. | XL, 18–30 |
| 3 Memberships & Payments STV-06 | Ręczne rozliczenie → jednorazowa karta/BLIK → uzgodnione odnowienia, test webhooków/refund i rozliczenia klubu. | XL, 18–35 |
| 4 Communication STV-08 + minimalne STV-11 | Widok właściciela, komunikat do jednej grupy na dwóch telefonach i odmowa dla pozostałych. Pilot i test backupu. | L, 8–15 |
| 5 Shop STV-09 | Płatność, stan ostatniego wariantu, odbiór i zwrot. | XL, 12–22 |
| 6 Gamification STV-10 | Księga punktów, opcjonalne rankingi z ukryciem dziecka. | L, 7–14 |
| 7 SaaS/Analytics STV-11/12 | Plany, rozliczenia platformy, raporty i eksport, decyzja white-label. Branded build wyceniany osobno. | XL, 15–30 |
| 8 Production | Polityki sklepów, RODO, audyt, SLO, backup/restore, bezpieczna publikacja za zgodą. | L/XL, 10–20 |

Etapy 0–4: **59–106 osobodni**. Etapy 0–8: **103–192 osobodni**, plus ewentualne oczekiwanie na operatora, bank, sklepy i decyzje klubu. Fazy można zawęzić po praktycznym pilotażu. Nie mylić uruchomienia grywalizacji i sklepiku z warunkiem sprawdzenia podstawowej wartości.

Otwarte decyzje według kolejności: akceptacja Foundation 01; IdP i pierwsza macierz praw przed Foundation 02; reguły opieki, importu CSV i grafiku przed Core; operator, merchant i zgody przed płatnościami; nazwa/RODO/polityki publikacji przed wydaniem. Ryzyko największe: płatności z kontami klubów (nie funkcja przycisku), izolacja rodzin, odwołane treningi i strefy, onboarding na telefonie, dostęp do testów iOS, marka z kolizją.
