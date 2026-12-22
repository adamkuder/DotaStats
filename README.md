# DotaStats

DotaStats to aplikacja internetowa do przeglądania danych graczy i bohaterów Dota 2. Łączy lokalną bazę danych z OpenDota API, umożliwiając wyszukiwanie graczy po SteamID64 i pobieranie ich statystyk.

## Funkcjonalności

- Wyszukiwanie graczy po SteamID64.
- Automatyczne pobieranie i zapis profilu, gdy gracza nie ma w bazie.
- Wyświetlanie nazwy gracza, awatara, rangi i stanu synchronizacji.
- Pobieranie liczby meczów, zwycięstw i porażek.
- Ręczne odświeżanie statystyk.
- Ostatnie 20 meczów, szczegóły meczu oraz dostępne dane o ekwipunku i rozwoju bohatera.
- Katalog bohaterów z wyszukiwaniem oraz widokiem atrybutów, ról i podstawowych parametrów.
- Statystyki bohaterów gracza: rozegrane mecze, zwycięstwa, porażki, procent wygranych i ostatnia gra.

## Technologie

- C# i .NET 10
- ASP.NET Core MVC
- Entity Framework Core i SQL Server
- Mapperly
- Razor i Bootstrap
- OpenDota API

## Struktura projektu

| Moduł | Odpowiedzialność |
|---|---|
| `DotaStats.Domain` | Encje i interfejsy repozytoriów |
| `DotaStats.Application` | Serwisy aplikacyjne, DTO i mapowania |
| `DotaStats.Infrastructure` | Dostęp do bazy, repozytoria i klienci OpenDota |
| `DotaStats.MVC` | Kontrolery, widoki i interfejs użytkownika |

## Przepływ danych

1. Użytkownik podaje SteamID64 gracza.
2. Aplikacja sprawdza, czy profil znajduje się w lokalnej bazie danych.
3. Jeśli profil nie istnieje, aplikacja przelicza identyfikator na Steam32, pobiera dane z OpenDota i zapisuje gracza.
4. Dane gracza są mapowane na DTO i wyświetlane w widoku szczegółów.
5. Aplikacja odczytuje zapisane statystyki, mecze i katalog bohaterów z bazy. Brakujące dane pobiera z API. Przycisk odświeżania pobiera je ponownie.

## Bezpieczeństwo i konfiguracja

- Wyszukiwanie i import publicznych danych działają bez logowania. Ręczne dodawanie graczy jest dostępne tylko w środowisku `Development`. Przy uruchomieniu w tym środowisku aplikacja dodaje przykłady, jeśli tabele graczy, bohaterów i meczów są puste.
- Wymuszenie odświeżenia wymaga formularza POST z tokenem anty-CSRF. Parametr `?refresh=true` nie pomija już lokalnych danych. Pierwsze otwarcie profilu lub meczu nadal może uruchomić import.
- Kontrolery graczy, bohaterów i meczów współdzielą limity na adres IP w obrębie jednej instancji aplikacji. Domyślne wartości w `appsettings.json` to 60 odczytów i 10 żądań POST na minutę. Można je zmienić przez `RateLimits__ReadsPerMinute` i `RateLimits__PostsPerMinute`. Po wyczerpaniu limitu serwer zwraca HTTP 429 i nagłówek `Retry-After`.
- Przy wdrożeniu ustaw środowisko `Production`, skonfiguruj HTTPS i ustaw `AllowedHosts` na obsługiwane nazwy hostów. Za odwrotnym proxy skonfiguruj przekazywanie adresu klienta i schematu HTTPS wyłącznie z zaufanego proxy. W przeciwnym razie użytkownicy mogą współdzielić limit adresu proxy.
- Klienci OpenDota mają limit 20 sekund na pojedyncze żądanie i limit odpowiedzi 8 MiB. Aplikacja pobiera skrypty oraz style z własnego serwera. Lista dopuszczonych źródeł awatarów jest w `SteamAvatar.cs`.

## Integracja z OpenDota

Aplikacja korzysta z następujących endpointów:

| Endpoint | Zastosowanie |
|---|---|
| `GET /players/{account_id}` | Pobieranie profilu gracza |
| `GET /players/{account_id}/wl` | Liczba zwycięstw i porażek |
| `GET /heroStats` | Katalog bohaterów i ich parametry |
| `GET /players/{account_id}/heroes` | Statystyki gry poszczególnymi bohaterami |
| `GET /players/{account_id}/recentMatches` | Ostatnie mecze gracza |
| `GET /matches/{match_id}` | Szczegóły meczu |
| `GET /constants/{name}` | Opisy i ikony przedmiotów oraz umiejętności |

Dokumentacja: [OpenDota API](https://docs.opendota.com/).

## Status projektu

Projekt jest rozwijany. Automatyczny import obejmuje profil gracza; pełna historia poszczególnych meczów nie jest jeszcze synchronizowana.

Liczba meczów dostępnych w OpenDota jest wyświetlana oddzielnie od liczby meczów zapisanych lokalnie. Dostępność statystyk zależy od danych udostępnianych przez OpenDota i filtrów stosowanych przez API.
