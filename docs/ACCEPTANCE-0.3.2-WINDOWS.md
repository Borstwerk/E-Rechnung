# Windows- und Release-Abnahme 0.3.2

**Status: Vorbereitet – Version 0.3.2 ist nicht veröffentlicht**

Bezug: ER-032-REL-01. Dieses Protokoll trennt automatische Prüfungen,
Beobachtungen an einem Testbau und die Abnahme des endgültigen Pakets. Nur das
endgültige Paket wird veröffentlicht. Ergebnisse des Testbaus ersetzen seine
Abnahme nicht.

## Vorbereitungsstand

| Angabe | Wert |
|---|---|
| Ausgangs-main | `5b51841` |
| Vorbereitungsbranch | `release/0.3.2-vorbereiten`, aufgesetzt auf `f9cc67b` |
| Produktversion | `0.3.2` |
| Fester ProductCode | `{FB65586A-44BE-4B91-BCCD-5E96AC9AEEDB}` |
| Unveränderter UpgradeCode | `{7F3C1D92-4B6A-4D21-9D0E-2A5C8B1E7F40}` |

## Automatisierte Vorprüfungen

Offen.

## Beobachtungen am Testbau

Offen.

## Endgültiges Paket

Offen. Das Paket entsteht mit `build/Build-Release.ps1` aus dem sauberen,
gemergten Stand von `main`. Abgenommen und veröffentlicht wird derselbe
Dateisatz.

## Freigaben

- Integration in `main`: offen
- Windows-Abnahme des endgültigen Pakets: offen
- Veröffentlichung mit Tag und GitHub Release: offen
