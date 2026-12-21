# Wymagania i kryteria akceptacji

Źródło STV-01–12: brief Sportivo, sekcje 3–10. Etapy i progi liczbowe są propozycją. To zakres docelowy, nie zgoda na implementację wszystkich modułów.

| ID i epik | Jako użytkownik chcę… | Mierzalny warunek akceptacji |
| --- | --- | --- |
| STV-01 Identity | Zalogować się, odzyskać dostęp, zakończyć swoje sesje. | Niezweryfikowane konto nie przyjmuje zaproszenia; odwołana sesja nie odświeży tokenu; ścieżka usunięcia konta jest w app i przez WWW przed wydaniem. |
| STV-02 Tenants | Skonfigurować klub i uprawnienia. | Jedno konto zmienia aktywny klub i widzi odrębne grupy. Identyfikator obcego klubu nie daje dostępu. Zmiana grantu działa z tym samym ważnym JWT na następnym żądaniu. |
| STV-03 Members | Rodzic: obsłużyć dwoje dzieci z jednego konta; admin: znaleźć i przypisać klubowicza. | Opiekun widzi A i B, nie C; po odwołaniu relacji z B nie widzi B. Import CSV pokazuje błędy i duplikaty przed zapisem, eksport tylko uprawniony i w klubie. |
| STV-04 Groups | Trener: zobaczyć przypisane grupy; admin: przenieść członka. | Dwie równoległe próby na ostatnie miejsce kończą się jednym sukcesem; przeniesienie nie tworzy dwóch aktywnych wpisów w tym samym celu. |
| STV-05 Schedule | Zobaczyć grafik swoich grup. | Zmiana jednej daty nie zmienia innych wystąpień; cykl zachowuje lokalną godzinę przy zmianie czasu; odwołana sesja jest oznaczona. |
| STV-06 Payments | Zobaczyć datę ważności, opłacić i zatrzymać odnowienie; admin: odnotować przelew. | Dwie kopie tego samego potwierdzenia to jedno księgowanie; odrzucona płatność nie wydłuża karnetu; przyszłe odnowienie anulowanego mandatu nie powstaje; starszy webhook nie cofa finalnego statusu. Testy osobno dla handlu klubu i SaaS. |
| STV-07 Attendance | Trener: odznaczyć obecność; rodzic: zobaczyć ją dla własnego dziecka. | Nieprzydzielony trener ma odmowę; korekta zostawia audyt; powtórzenie nie tworzy drugiego rekordu. |
| STV-08 Communication | Klub: wysłać ogłoszenie bez odpowiedzi; rodzic: odebrać je w aplikacji. | Wiadomość tylko do wskazanej grupy, bez trasy odpowiedzi. Push nie zawiera danych dziecka, a otwarcie sprawdza aktualny dostęp. Brak zgody na push nie blokuje skrzynki. |
| STV-09 Shop | Zamówić wariant i odebrać go w klubie. | Dwie próby kupna ostatniego wariantu nie oversellują; po wygaśnięciu rezerwacja zwalnia stan, oznaczenie wydania nie jest płatnością. Bez kurierów. |
| STV-10 Gamification | Klub: opcjonalnie przyznać punkty; rodzic: ukryć profil. | Jeden zarejestrowany trening daje punkty tylko raz; ukryte dziecko nie pojawia się w rankingu po zmianie ustawienia. |
| STV-11 Dashboard | Zobaczyć zaległości, frekwencję i zamówienia do wydania. | Suma i liczba pokrywają się z kontrolną próbką, strefą klubu i zakresem dat; dane innych klubów nie zmieniają wyniku. |
| STV-12 SaaS Admin | Platforma: zarządzać planem i limitem klubów; klub: wyeksportować dane. | Zmiana planu nie modyfikuje aktywnych karnetów; operacja administracyjna zostawia audyt; eksport wymaga odrębnego grantu. |

Proponowane NFR: 01 test negatywny dla każdego tenantowego dostępu i świeżych grantów; 02 przed pilotem p95 ≤ 500 ms dla grafiku na synthetic staging przy 20 równoległych klientach i 10 klubach po 200 członków, bez checkoutu; 03 lockfile, kontrakt CI i domyślna zgodność wsteczna; 04 PL/EN i test TalkBack/VoiceOver; 05 przed użyciem prawdziwych danych zmierzone odtworzenie z proponowanymi RPO 24 h i RTO 4 h; 06 zero sekretów, danych dzieci i numerów kart w repo, logach i push; 07 start na czystym Docker Compose z seedem syntetycznym. To progi do zatwierdzenia, nie wyniki.
