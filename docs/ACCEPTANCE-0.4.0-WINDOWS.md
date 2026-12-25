# Windows- und Release-Abnahme 0.4.0

**Status: Vorbereitet, noch nicht veröffentlicht**

Bezug: ER-040-REL-01. Abgenommen und veröffentlicht wird derselbe Dateisatz aus
dem gemergten Stand von `main`.

## Vorbereitungsstand

| Angabe | Wert |
|---|---|
| Ausgangs-main | `f580b17` |
| Branch | `feature/xrechnung-040` |
| Produktversion | `0.4.0` |
| Fester ProductCode | `{838ADBB1-927C-4E0E-A31D-A140DCAE5F3E}` |
| Unveränderter UpgradeCode | `{7F3C1D92-4B6A-4D21-9D0E-2A5C8B1E7F40}` |

## Automatisierte Vorprüfungen

Ausgeführt am 25.12.2026 unter Windows 11.

| Prüfung | Ergebnis |
|---|---|
| Version und ProductCode vor der Änderung | beide Tests rot, danach grün |
| Core-Tests | 1.794 grün, keine übersprungen |
| Integrationstests mit `REQUIRE_EXTERNAL_VALIDATORS=1` | 141 grün, keine übersprungen; ausgeführt unmittelbar vor der Versionsänderung |
| KoSIT-Validator 1.6.3, Regeln vom 31.08.2026 | nimmt alle Szenarien an, lehnt zwölf unvollständige Dateien wie erwartet ab |
| Golden Master mit Mustang 2.24.0 | 15 Dateien, keine Abweichung |
| Brechproben | 15, jede macht Tests rot |
| Messung | bisherige Beispielrechnungen unverändert |
| `dotnet format --verify-no-changes` | ohne Befund |
| `build/Test-ReleasePackaging.ps1` | 13 grün |
| `build/test-installer-build-guard.sh` | 4 grün |
| Pakete mit bekannten Schwachstellen | keine gemeldet |

Am Entwicklungsstand in der laufenden Anwendung geprüft: Leitweg-ID aus einer
Word-Rechnung, Wechsel auf XRechnung, Meldungen mit „Zum Feld“, fertige Datei (von
KoSIT angenommen), Prüffenster und signierte PDF als XRechnung.
