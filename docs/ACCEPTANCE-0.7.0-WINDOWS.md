# Windows- und Release-Abnahme 0.7.0

**Status: vorbereitet, Abnahme des endgültigen Pakets offen**

Bezug: ER-070-REL-01. Der Auftraggeber hat Abnahme und Veröffentlichung am 26.12.2026 beauftragt.

## Vorbereitungsstand

| Angabe | Wert |
|---|---|
| Produktversion | `0.7.0` |
| Fester ProductCode | `{B293E2A0-D997-4F81-A9C9-3D58218387AF}` |
| Unveränderter UpgradeCode | `{7F3C1D92-4B6A-4D21-9D0E-2A5C8B1E7F40}` |

## Test der Entwürfe am Windows-Rechner

Am 26.12.2026 unter Windows 11 Pro (10.0.26300) vom KI-Agenten ausgeführt, mit erfundenen
Rechnungen und ohne Installer. Gefundene Mängel sind mit ER-070-FIX-01 bis FIX-04 behoben. Die
Nachweise stehen in [`REQUIREMENTS-0.7.0.md`](REQUIREMENTS-0.7.0.md).

## Endgültiges Paket

Offen. Gebaut wird einmal mit `build/Build-Release.ps1` aus dem gemergten Stand von `main`.
