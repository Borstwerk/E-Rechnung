# Windows- und Release-Abnahme 0.3.4

**Status: Vorprüfungen abgeschlossen, Windows-Abnahme offen**

Bezug: ER-034-REL-01. Abgenommen und veröffentlicht wird derselbe Dateisatz aus
dem gemergten Stand von `main`.

## Vorbereitungsstand

| Angabe | Wert |
|---|---|
| Ausgangs-main | `75f1790` |
| Branch | `feature/rabatt-gruppen-seiten` |
| Produktversion | `0.3.4` |
| Fester ProductCode | `{D805124C-7BC4-4E2A-87FE-0F029B61C53A}` |
| Unveränderter UpgradeCode | `{7F3C1D92-4B6A-4D21-9D0E-2A5C8B1E7F40}` |

## Automatisierte Vorprüfungen

Ausgeführt am 24.12.2026 unter Windows 11 auf dem Stand der Releasevorbereitung.

| Prüfung | Ergebnis |
|---|---|
| Version und ProductCode vor der Änderung | beide Tests rot, danach grün |
| Core-Tests | 1.581 grün, keine übersprungen |
| Integrationstests mit `REQUIRE_EXTERNAL_VALIDATORS=1` | 115 grün, keine übersprungen |
| Brechproben zur Erkennung | 10, jede macht Tests rot |
| Messung | 26 vorhandene und 14 neue Word-Rechnungen, öffentliche Muster; keine schlechter als mit 0.3.3 |
| `dotnet format --verify-no-changes` | ohne Befund |
| `build/Test-ReleasePackaging.ps1` | 13 grün |
| `build/test-installer-build-guard.sh` | 4 grün |
| Pakete mit bekannten Schwachstellen | keine gemeldet |

Am Entwicklungsstand in der laufenden Anwendung geprüft: Rechnung mit 60
Positionen, Rabatt, Gruppen, zwei Seiten und Bestellnummer bis zur gültigen
Datei. Die neuen Felder hat der Auftraggeber am 24.12.2026 selbst angesehen und
freigegeben.

## Windows-Abnahme des endgültigen Pakets

Offen.
