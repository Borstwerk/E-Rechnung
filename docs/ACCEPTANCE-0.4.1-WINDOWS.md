# Windows- und Release-Abnahme 0.4.1

**Status: Vorbereitet, noch nicht veröffentlicht**

Bezug: ER-041-REL-01. Abgenommen und veröffentlicht wird derselbe Dateisatz aus
dem gemergten Stand von `main`.

## Vorbereitungsstand

| Angabe | Wert |
|---|---|
| Ausgangs-main | `0693f69` |
| Branch | `feature/erkennung-041` |
| Produktversion | `0.4.1` |
| Fester ProductCode | `{B8EAF354-20CA-4CA0-8EC1-ACEDFF3AF80E}` |
| Unveränderter UpgradeCode | `{7F3C1D92-4B6A-4D21-9D0E-2A5C8B1E7F40}` |

## Automatisierte Vorprüfungen

Ausgeführt am 25.12.2026 unter Windows 11.

| Prüfung | Ergebnis |
|---|---|
| Version und ProductCode vor der Änderung | beide Tests rot, danach grün |
| Core-Tests | 1.949 grün, keine übersprungen |
| Integrationstests mit `REQUIRE_EXTERNAL_VALIDATORS=1` | 143 grün, keine übersprungen |
| Golden Master mit Mustang 2.24.0 | 15 Dateien, keine Abweichung |
| Brechproben | 33; eine ohne Wirkung, siehe [`REQUIREMENTS-0.4.1.md`](REQUIREMENTS-0.4.1.md) |
| Messung | bei sieben bisherigen Beispielrechnungen kommt ein Zahlungsziel dazu, sonst unverändert |
| `dotnet format --verify-no-changes` | ohne Befund |
| `build/Test-ReleasePackaging.ps1` | 13 grün |
| `build/test-installer-build-guard.sh` | 4 grün |
| Pakete mit bekannten Schwachstellen | keine gemeldet |

Am Entwicklungsstand in der laufenden Anwendung geprüft: berechnetes
Fälligkeitsdatum, Meldetext aus Schritt 2 und „Über …“, Grund einer verworfenen
Tabelle, Kopieren und das Angebot nach einer absichtlich ausgelösten Störung.
