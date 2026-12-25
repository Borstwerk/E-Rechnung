# Windows- und Release-Abnahme 0.3.5

**Status: Vorprüfungen abgeschlossen, Windows-Abnahme des endgültigen Pakets offen**

Bezug: ER-035-REL-01. Abgenommen und veröffentlicht wird derselbe Dateisatz aus
dem gemergten Stand von `main`.

## Vorbereitungsstand

| Angabe | Wert |
|---|---|
| Ausgangs-main | `6f8508a` |
| Branch | `feature/gesamtrabatt-update-hinweis` |
| Produktversion | `0.3.5` |
| Fester ProductCode | `{F597E01C-0E37-457B-B679-08EF9169AF76}` |
| Unveränderter UpgradeCode | `{7F3C1D92-4B6A-4D21-9D0E-2A5C8B1E7F40}` |

## Automatisierte Vorprüfungen

Ausgeführt am 25.12.2026 unter Windows 11.

| Prüfung | Ergebnis |
|---|---|
| Version und ProductCode vor der Änderung | beide Tests rot, danach grün |
| Core-Tests | 1.693 grün, keine übersprungen |
| Integrationstests mit `REQUIRE_EXTERNAL_VALIDATORS=1` | 120 grün, keine übersprungen; ausgeführt unmittelbar vor der Versionsänderung |
| Brechproben | 15, jede macht Tests rot |
| Messung | 46 vorhandene Rechnungen unverändert, 13 neue Word-Rechnungen wie erwartet |
| `dotnet format whitespace --verify-no-changes` | ohne Befund |
| `build/Test-ReleasePackaging.ps1` | 13 grün |
| `build/test-installer-build-guard.sh` | 4 grün |
| Pakete mit bekannten Schwachstellen | keine gemeldet |

Am Entwicklungsstand in der laufenden Anwendung geprüft: Word-Rechnung mit Rabatt
und Versand bis zur gültigen Datei, Zeilen hinzufügen und entfernen, kleinste
Fensterbreite und das Über-Fenster.

## Endgültiges Paket

Noch nicht gebaut.

## Freigaben

- Integration in `main` und Veröffentlichung: am 25.12.2026 vom Auftraggeber beauftragt
