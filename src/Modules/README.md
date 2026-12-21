# Moduły

Każdy przyszły moduł ma własny katalog i projekt, implementuje
`Sportivo.Platform.IModule` i rejestruje się w Host. Projekt
`<Nazwa>.Contracts.csproj` udostępnia typy wiadomości innym modułom.
Platform nie zależy od modułów. Reguły referencji sprawdza BoundaryTests.
FND-01 zawiera tylko syntetyczny moduł w tests/Integration.
