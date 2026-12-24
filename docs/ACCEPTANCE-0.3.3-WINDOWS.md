# Windows- und Release-Abnahme 0.3.3

**Status: Vorbereitet – Version 0.3.3 ist nicht veröffentlicht**

Bezug: ER-033-REL-01. Abgenommen und veröffentlicht wird derselbe Dateisatz aus
dem gemergten Stand von `main`.

## Vorbereitungsstand

| Angabe | Wert |
|---|---|
| Ausgangs-main | `1ee1a82` |
| Branch | `feature/erkennung-weiterer-programme` |
| Produktversion | `0.3.3` |
| Fester ProductCode | `{A4AADCA5-E160-4B56-BEEE-C7F8E3E78646}` |
| Unveränderter UpgradeCode | `{7F3C1D92-4B6A-4D21-9D0E-2A5C8B1E7F40}` |

## Automatisierte Vorprüfungen

Ausgeführt am 24.12.2026 unter Windows 11 auf dem Stand der
Releasevorbereitung (Programmcode aus `12ab6f3`).

| Prüfung | Ergebnis |
|---|---|
| Version und ProductCode vor der Änderung | beide Tests rot, danach grün |
| Core-Tests | 1.492 grün, keine übersprungen |
| Integrationstests mit `REQUIRE_EXTERNAL_VALIDATORS=1` | 113 grün, keine übersprungen |
| Brechproben zur Erkennung | 8, jede macht Tests rot |
| Messung mit 26 Word-Rechnungen | 25 mit Positionen (0.3.2: 9); die Rabattspalte wird verworfen |
| `dotnet format --verify-no-changes` | ohne Befund |
| `build/Test-ReleasePackaging.ps1` | 13 grün |
| `build/test-installer-build-guard.sh` | 4 grün |
| Pakete mit bekannten Schwachstellen | keine gemeldet |

Am Entwicklungsstand in der laufenden Anwendung geprüft: Scrollstelle in
Schritt 2, Wechsel der PDF, dieselbe PDF erneut, Kleinunternehmer-Rechnung aus
Word bis Schritt 3.

## Endgültiges Paket

Offen.

## Freigaben

- Integration in `main` und Veröffentlichung: am 24.12.2026 vom Auftraggeber beauftragt
- Windows-Abnahme des endgültigen Pakets: offen
