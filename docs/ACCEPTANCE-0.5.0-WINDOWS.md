# Windows- und Release-Abnahme 0.5.0

**Status: Endgültiges Paket geprüft und am 26.12.2026 veröffentlicht**

Bezug: ER-050-REL-01. Abgenommen und veröffentlicht wurde derselbe Dateisatz aus dem
gemergten Stand von `main`. Der Probebau davor diente nur der Vorbereitung.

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

## Endgültiges Paket

Einmal mit `build/Build-Release.ps1` aus dem sauberen, gemergten Stand von `main` gebaut.

| Angabe | Wert |
|---|---|
| Commit auf `main` | `efa64515dac670a71ced3183aab3e9c4f94a753f` |
| Tag `v0.5.0` | zeigt auf diesen Commit |
| Main-CI | [Run 51915505177](https://github.com/Borstwerk/E-Rechnung/actions/runs/51915505177), erfolgreich |
| CodeQL | [Run 51915504105](https://github.com/Borstwerk/E-Rechnung/actions/runs/51915504105), erfolgreich |
| InformationalVersion | `0.5.0+efa64515dac670a71ced3183aab3e9c4f94a753f` |
| PackageCode | `{ACF0B247-0D85-4F4D-9A5E-1D906F9F3024}` |
| MSI Größe / SHA-256 | 88.828.260 Bytes / `98e1cd7b3aefda5d80bdcc2d28be81cb8de5f687f6be09c7fe3751a6f5b74a88` |
| ZIP Größe / SHA-256 | 108.311.190 Bytes / `23d2c0ea2ecafde111fd624d2229a96cdd55dfb66f42aefea427a64363f5d8f4` |
| `SHA256SUMS.txt` gegen MSI und ZIP geprüft | stimmt überein |
| Veröffentlichung | [BorstWerk E-Rechnung 0.5.0](https://github.com/Borstwerk/E-Rechnung/releases/tag/v0.5.0), 26.12.2026, 07:47:02 UTC |
| Öffentliche Downloads | alle drei Dateien heruntergeladen, bytegleich mit dem geprüften Satz |
| Windows-Version, Datum, Tester | Windows 11 Pro (10.0.26300), 26.12.2026, KI-Agent im Auftrag des Auftraggebers |

## Windows-Abnahme des endgültigen Pakets

Die Installerfälle liefen als stiller Aufruf im Benutzerkontext, die Oberfläche wurde
über die Windows-Automatisierungsschnittstelle bedient. Der Probebau aus `74ef41d` hatte
am 25.12.2026 dieselben Fälle bestanden.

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

Von Hand ergänzt wurden die Lieferantennummer und das Land des Käufers.

Nicht geprüft: eine XRechnung aus dem installierten Programm (nur in den
Integrationstests), Upgrade von älteren Fassungen als 0.4.1, Windows 10, Installation für
alle Benutzer, die sichtbaren Installerdialoge, ein Vorleseprogramm und echte Belege aus
anderen Programmen.

## Freigaben

- Integration in `main` und Veröffentlichung: am 25.12.2026 vom Auftraggeber freigegeben, am 26.12.2026 vom KI-Agenten ausgeführt
- Windows-Abnahme des endgültigen Pakets: technische Prüfungen oben, ausgeführt vom KI-Agenten
