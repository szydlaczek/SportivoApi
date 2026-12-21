# Model domenowy i granice

| Moduł | Własne dane | Granica |
| --- | --- | --- |
| Directory & Access | UserAccount, IdentityLink, Club, ClubMembership, PermissionGrant, Invitation | Weryfikuje powiązanie osoby z klubem i aktualny grant; Profile dziecka nie jest kontem. |
| Members | MemberProfile, ChildProfile lub podtyp uczestnika, GuardianLink | Opiekun widzi tylko powiązane dzieci w bieżącym klubie; link potwierdzony przez klub, możliwe odwołanie. |
| Training | Group, Enrollment, Location, ScheduleSeries, TrainingSession | Uczestnika identyfikuje publicznym ID z Members; powtarzalność w strefie klubu, wyjątek dla pojedynczej sesji; limit grupy egzekwowany przy współbieżności. |
| Attendance | AttendanceRecord | Jedna obecność na (ClubId, SessionId, MemberId); trener tylko przydzielonych grup; korekty audytowane. |
| Memberships & Payments | PassPlan, Pass, Dues, PaymentAttempt, ProviderEvent, MandateRef, Refund | Należność i jej wpłata różnią się od ważności karnetu. Kwota integer w groszach z walutą; payable club merchant i platforma rozliczane oddzielnie. |
| Communication | ClubMessage, Recipient, DeviceRegistration, DeliveryAttempt | Dostęp do wiadomości autoryzowany niezależnie od push; dostarczenie nie jest odczytem; brak odpowiedzi w MVP. |
| Shop | Product, Variant, InventoryReservation, Order | Miara zapasu na wariant; zwolnienie rezerwacji i zwrot to osobne zdarzenia, odbiór w klubie. |
| Gamification | PointEntry, Rule, Season, Badge, LeaderboardProjection | Punkty z księgi; projekcja respektuje zgodę/ukrycie; dziecko domyślnie poza publicznym rankingiem. |
| Club Dashboard | Raporty wskazane przez klub, publiczne kontrakty odczytu | Brak pisania do innych modułów; nie sumować sprzedaży brutto i przepływów jako jednej metryki. |
| SaaS Administration | PlatformPlan, ClubSubscription, Entitlement, AdminAudit | Odrębne od karnetów. Globalny admin nie zastępuje dostępu obiektowego klubu. |

Konto może mieć wiele członkostw i wiele ról w jednym klubie, a opiekun więcej niż jedno dziecko. Dorosły klubowicz widzi własny rekord; trener powiązane grupy; Owner/Admin tylko w granicach grantów i własnego klubu. Powiązanie dziecka nie przeskakuje między klubami. Utrata członkostwa, powiązania opiekuna lub przydziału trenera odcina nowe odczyty bez oczekiwania na rotację JWT. Polityka współopiekuna, pełnoletności, wejściówek oraz uzgadniania zwrotów wymaga potwierdzenia przed odpowiednią fazą.
