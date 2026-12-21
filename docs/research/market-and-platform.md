# Research: rynek, mobilność, płatności

Przegląd materiałów producentów, 22.12.2026 (Warszawa). To nie są testy kont ani rozmowy z dostawcami; brak informacji nie oznacza braku funkcji.

| Produkt | Co jest udokumentowane | Lekcja dla Sportivo |
| --- | --- | --- |
| [sportbm](https://sportbm.com/pl/funkcje/) | Grafik, komunikacja, płatności i administracja akademią. [Rozliczenia](https://sportbm.com/pl/funkcje/platnosci/) opisują cykliczne tworzenie należności. | Rozróżnij naliczenie należności od automatycznego pobrania. Porównaj zmianę treningu i rozliczenia właściciela. |
| [ActiveNow](https://activenow.io/kluby-sportowe/) | Grafik, składki online, odrabianie zajęć i komunikacja. | W klubach dziecięcych ważny jest proces nieobecności; odrabianie dopiero po potwierdzeniu potrzeby. |
| [Fitssey](https://fitssey.com/) | Grafik, rezerwacje, powiadomienia i [płatności, także kartowe cykliczne](https://fitssey.com/features/online-payments). | Porównaj dostępność karnetu bez kontaktu z recepcją; nie buduj dziś pełnego systemu POS. |
| [TeamSnap](https://www.teamsnap.com/faqs) | Rejestracja klubowa, listy, terminarz, płatności i komunikacja. | Wzorzec oddzielenia administracji klubu od prostego widoku rodziny; Polska i BLIK nie zostały potwierdzone. |
| [Spond Club](https://help.spond.com/club/en/articles/185666-about-spond-club) | Moduły klubu, składki i wydarzenia, z [odrębnymi powierzchniami aplikacji i Club](https://help.spond.com/club/en/articles/219364-what-s-the-difference-between-spond-app-and-spond-club). | Mobilna administracja i praca rodzica są scenariuszami do porównania, nie deklarowanym unikatem. |

**Nazwa:** istnieje [Sportivo o zbliżonym profilu](https://info.sportivo.app/club-management/) i [aplikacja w Google Play](https://play.google.com/store/apps/details?id=app.sportivo.prod). Używamy nazwy jako roboczej. Przed domeną, brandingiem i identyfikatorami sklepów sprawdzić UPRP/TMview i dostępność; to nie jest analiza znaku ani decyzja o zmianie repozytoriów.

## Płatności w Polsce

| Operator | Co dokumentuje | Przed wyborem |
| --- | --- | --- |
| Przelewy24 | [Karta z tokenem i trybem recurring](https://developers.przelewy24.pl/extended/index.php?pl=), [cykliczny BLIK](https://www.przelewy24.pl/rozwiazania-platnicze/platnosci-cykliczne). | Potwierdzić mechanikę BLIK dla danego banku, onboarding klubu, rozliczenia i środowisko testowe. |
| PayU | [Cykliczna karta](https://developers.payu.com/europe/docs/payment-solutions/cards/recurring/) i [BLIK z PAYID](https://developers.payu.com/europe/pl/docs/payment-solutions/blik/recurring/). Istnieją ograniczenia konfiguracji i banku. | Sprawdzić usługę na punkcie płatności klubu i cofnięcie zgody. |
| Tpay | [Cykliczna karta](https://docs-api.tpay.com/pl/recurring/card-recurring/) i [wdrożenie powtarzalnego BLIK](https://tpay.com/support/sprzedawca/jak-wdrozyc-platnosci-powtarzalne-blik). | Potwierdzić aktywację, umowę, uprawnienia merchantów i obsługę zwrotów. |
| Stripe | [BLIK recurring](https://docs.stripe.com/payments/blik) jest obecnie opisany, w PLN, z limitem 2000 zł na obciążenie bez udziału klienta; Connect wymaga odpowiednich zdolności platformy i konta klubu. [Model SaaS Connect](https://docs.stripe.com/connect). | Sprawdzić włączone capabilities, zgodę, produkt/API, kraj, oraz scenariusz, w którym klub przyjmuje środki. Dokumentacja nie oznacza aktywacji kont. |

Pierwszy test porównawczy: PayU i Stripe z tego samego scenariusza „klub pobiera karnet od rodzica”, zamiast czterech integracji. Kryteria: klub przyjmuje środki, jednorazowa karta/BLIK, cykliczna karta, cykliczny BLIK z właściwą zgodą i przypadek banku bez obsługi, odwołanie zgody, niepowodzenie, zwrot, odtworzenie i kolejność webhooków, identyfikacja rachunku i zgodność rozliczeń. Osobny wybór operatora przed implementacją, bez aktywacji, kontaktowania operatorów lub kosztów bez zgody. Przy odmowie banku wrócić do ręcznej płatności, nie sugerować automatycznego działania.

## Sklepy i stack

- [Apple 4.2.6 i 4.3](https://developer.apple.com/app-store/review/guidelines/) ograniczają aplikacje szablonowe/duplikaty; w odpowiednim modelu szablonu zgłasza dostawca treści. [Google Play Repetitive Content](https://support.google.com/googleplay/android-developer/answer/9899034) również ryzyko dla kopii różniących się kolorami. Jeden wspólny binarny produkt na platformę, branding z klubu. White-label tylko po oddzielnej analizie unikalności, podmiotu publikującego, kont i utrzymania. Nie jest obietnicą akceptacji.
- Treningi stacjonarne i fizyczne towary są oddzielne od płatnego dostępu cyfrowego. Używać zasad [Apple 3.1.3(e)](https://developer.apple.com/app-store/review/guidelines/) i [Google Play Payments](https://support.google.com/googleplay/android-developer/answer/9858738); nie sprzedawać w MVP abonamentu SaaS w aplikacji, przed polityką zakupów zatwierdzić model B2B. [Apple: usuwanie konta w aplikacji](https://developer.apple.com/help/app-review/guideline-reference/5-1-1-account-deletion/) i [Google: ścieżka w aplikacji i poza nią](https://support.google.com/googleplay/android-developer/answer/13327111).
- Kandydat mobilny: [Expo SDK 58](https://expo.dev/changelog/sdk-58), RN 0.88 / React 19.3 wg [macierzy Expo](https://docs.expo.dev/versions/latest/); [SDK 59 beta](https://expo.dev/changelog/sdk-59-beta) nie jest podstawą do pinowania. Dokładne wersje Router, TanStack Query, Zustand, Paper i modułów Expo zweryfikować lockfile, expo-doctor i dwoma buildami w Foundation. [Push wymaga development build, nie Expo Go](https://docs.expo.dev/push-notifications/faq/). [Maestro](https://docs.maestro.dev/get-started/supported-platform/react-native) jako domyślny E2E UI, [Detox](https://github.com/wix/Detox) do rozważenia, gdy potrzebna będzie synchronizacja szarego pudełka i opłaci się koszt natywnej konfiguracji.
