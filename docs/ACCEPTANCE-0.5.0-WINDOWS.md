# Windows- und Release-Abnahme 0.5.0

**Status: vorbereitet und als Probebau geprüft, noch nicht freigegeben und nicht
veröffentlicht**

Bezug: ER-050-REL-01. Veröffentlicht wird nicht der Probebau, sondern ein neuer Bau aus
dem gemergten Stand von `main`. Er wird vorher erneut geprüft.

## Vorbereitungsstand

| Angabe | Wert |
|---|---|
| Ausgangs-main | `e51ed1a` |
| Branch | `feature/rechnungsarten-050` |
| Produktversion | `0.5.0` |
| Fester ProductCode | `{E3DC1FA5-5949-4E4B-A5ED-4C35768E44F3}` |
| Unveränderter UpgradeCode | `{7F3C1D92-4B6A-4D21-9D0E-2A5C8B1E7F40}` |

## Automatisierte Vorprüfungen

Ausgeführt am 25.12.2026 unter Windows 11 mit dem Stand `74ef41d`.

| Prüfung | Ergebnis |
|---|---|
| Version und ProductCode vor der Änderung | beide Tests rot, danach grün |
| Core-Tests | 2.211 grün, keine übersprungen |
| Integrationstests mit `REQUIRE_EXTERNAL_VALIDATORS=1` | 157 grün, keine übersprungen |
| Golden Master mit Mustang 2.24.0 | 20 Dateien, keine Abweichung |
| Brechproben und Messung | siehe [`REQUIREMENTS-0.5.0.md`](REQUIREMENTS-0.5.0.md) |
| `dotnet format --verify-no-changes` | ohne Befund |
| `build/Test-ReleasePackaging.ps1` | 13 grün |
| `build/test-installer-build-guard.sh` | 4 grün |
| Pakete mit bekannten Schwachstellen | keine gemeldet |

## Probebau

Mit `build/Build-Release.ps1` aus einer sauberen Kopie von `74ef41d` gebaut. Die
Installerfälle liefen als stiller Aufruf im Benutzerkontext, die Oberfläche wurde über
die Windows-Automatisierungsschnittstelle bedient.

| Fall | Ergebnis |
|---|---|
| Upgrade 0.4.1 → 0.5.0 | bestanden, ausgehend vom veröffentlichten 0.4.1; ein Programmeintrag, zwei Verknüpfungen, Benutzerdateien bytegleich |
| Downgrade auf 0.4.1 | verhindert (Exitcode 1603), 0.5.0 bleibt |
| Reparatur | bestanden; eine entfernte Programmdatei wurde wiederhergestellt |
| Deinstallation | bestanden; Eintrag, Verknüpfungen und Programm entfernt, Benutzerdateien bytegleich |
| Installation ohne Vorversion | bestanden |
| Portable ZIP | alle 319 Dateien bytegleich mit der Installation; selbst nicht gestartet |
| Storno aus der PDF | bestanden; Code 384, −238,00 EUR, „Der Kunde bekommt 238,00 EUR zurück.“ |
| Schlussrechnung mit Anzahlung | bestanden; 1.190,00 EUR brutto, 476,00 EUR gezahlt, 714,00 EUR offen |
| Gutschrift aus der PDF | bestanden; Code 381, 238,00 EUR; der Satz zur Erstattung wurde von Hand eingetragen |
| Die drei erzeugten Dateien | laut Mustang 2.24.0 gültig, XML und PDF/A |
| Storno mit Plusbeträgen | bestanden; Schritt 2 lässt sich ohne Auswahl der Art nicht verlassen |
| Knopf „Deutschland“ | bestanden; trägt das Land ein und verschwindet |
| Original-PDFs | bytegleich |

Danach wurde auf dem Prüfrechner wieder das veröffentlichte 0.4.1 installiert.

Nicht geprüft: eine XRechnung aus dem installierten Programm (nur in den
Integrationstests), Upgrade von älteren Fassungen als 0.4.1, Windows 10, Installation für
alle Benutzer, die sichtbaren Installerdialoge, ein Vorleseprogramm und echte Belege aus
anderen Programmen.

## Endgültiges Paket

Offen. Entsteht nach der Freigabe aus `main`.

## Freigaben

- Vorbereitung: am 25.12.2026 vom Auftraggeber beauftragt
- Integration in `main` und Veröffentlichung: offen
