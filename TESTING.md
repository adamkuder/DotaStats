# Testy DotaStats

- `DotaStats.Application.Tests` - testy jednostkowe logiki Application z atrapami repozytorium i źródeł danych. Bez sieci i bazy.
- `DotaStats.Infrastructure.Tests` - testy integracyjne zapisu i odczytu w SQLite w pamięci, z symulowanymi odpowiedziami HTTP.
- `MvcSecurityTests` w tym samym projekcie uruchamia aplikację przez `WebApplicationFactory`. Testuje formularze Razor, tokeny anty-CSRF, nagłówki, limity, walidację gracza oraz różnice między środowiskami `Development` i `Production`.

Uruchomienie z katalogu rozwiązania:

```powershell
dotnet test DotaStats.slnx
```

Uruchomienie pojedynczej warstwy:

```powershell
dotnet test DotaStats.Application.Tests/DotaStats.Application.Tests.csproj
dotnet test DotaStats.Infrastructure.Tests/DotaStats.Infrastructure.Tests.csproj
```

Testy nie łączą się z bazą aplikacji ani z OpenDota i nie wymagają wykonania migracji. SQLite nie odtwarza wszystkich zachowań SQL Server. Test generowania schematu SQL Server nie wymaga połączenia z serwerem.

Znane problemy bezpieczeństwa pakietów NuGet, w tym zależności pośrednich, można sprawdzić poleceniem

```powershell
dotnet package list --project DotaStats.slnx --vulnerable --include-transitive
```
