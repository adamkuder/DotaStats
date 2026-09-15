# DotaStats

DotaStats to aplikacja internetowa do przeglądania danych graczy i bohaterów Dota 2. Łączy lokalną bazę danych z OpenDota API, umożliwiając wyszukiwanie graczy po SteamID64 i pobieranie ich statystyk.

## Funkcjonalności

- Wyszukiwanie graczy po SteamID64.
- Automatyczne pobieranie i zapis profilu, gdy gracza nie ma w bazie.
- Wyświetlanie nazwy gracza, awatara, rangi i stanu synchronizacji.
- Pobieranie liczby meczów, zwycięstw i porażek.
- Ręczne odświeżanie statystyk.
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
5. Statystyki meczów i bohaterów są pobierane z API. Katalog bohaterów jest przechowywany w pamięci podręcznej przez godzinę.

## Integracja z OpenDota

Aplikacja korzysta z następujących endpointów:

| Endpoint | Zastosowanie |
|---|---|
| `GET /players/{account_id}` | Pobieranie profilu gracza |
| `GET /players/{account_id}/wl` | Liczba zwycięstw i porażek |
| `GET /heroStats` | Katalog bohaterów i ich parametry |
| `GET /players/{account_id}/heroes` | Statystyki gry poszczególnymi bohaterami |

Dokumentacja: [OpenDota API](https://docs.opendota.com/).

## Status projektu

Projekt jest rozwijany. Automatyczny import obejmuje profil gracza; pełna historia poszczególnych meczów nie jest jeszcze synchronizowana.

Liczba meczów dostępnych w OpenDota jest wyświetlana oddzielnie od liczby meczów zapisanych lokalnie. Dostępność statystyk zależy od danych udostępnianych przez OpenDota i filtrów stosowanych przez API.
