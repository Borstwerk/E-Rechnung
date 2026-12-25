# Windows- und Release-Abnahme 0.3.5

**Status: Endgültiges Paket geprüft und am 25.12.2026 veröffentlicht**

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

Einmal mit `build/Build-Release.ps1` aus dem sauberen, gemergten Stand von
`main` gebaut. Abgenommen und veröffentlicht wurde derselbe Dateisatz.

| Angabe | Wert |
|---|---|
| Commit auf `main` | `b7b207889c984068cb020417942046118c7ee59f` |
| Tag `v0.3.5` | zeigt auf diesen Commit |
| Main-CI | [Run 51790015587](https://github.com/Borstwerk/E-Rechnung/actions/runs/51790015587), erfolgreich |
| CodeQL | [Run 51790015411](https://github.com/Borstwerk/E-Rechnung/actions/runs/51790015411), erfolgreich |
| InformationalVersion | `0.3.5+b7b207889c984068cb020417942046118c7ee59f` |
| PackageCode | `{C7FF20DD-771C-45F5-9BB1-4E4D5582D57A}` |
| MSI Größe / SHA-256 | 88.435.044 Bytes / `0eb1f1fb45da639f626f1bc00af2d6b18a5cb0b57e907572487206d528a8c413` |
| ZIP Größe / SHA-256 | 107.839.634 Bytes / `76de4b46cede199380bc4a22094ed860c8e1136261292a3af7344d85030ddb05` |
| `SHA256SUMS.txt` gegen MSI und ZIP geprüft | stimmt überein |
| Veröffentlichung | [BorstWerk E-Rechnung 0.3.5](https://github.com/Borstwerk/E-Rechnung/releases/tag/v0.3.5), 25.12.2026, 13:24:13 UTC |
| Öffentliche Downloads | alle drei Dateien heruntergeladen, bytegleich mit dem geprüften Satz |
| Windows-Version, Datum, Tester | Windows 11 Pro (10.0.26300), 25.12.2026, KI-Agent im Auftrag des Auftraggebers |

## Windows-Abnahme des endgültigen Pakets

Alle Installerfälle liefen als stiller Aufruf im Benutzerkontext. Die Oberfläche
wurde über die Windows-Automatisierungsschnittstelle bedient.

| Fall | Ergebnis |
|---|---|
| Upgrade 0.3.4 → 0.3.5 | bestanden, ausgehend vom veröffentlichten 0.3.4; ein Programmeintrag, zwei Verknüpfungen, Benutzerdateien bytegleich |
| Downgrade auf 0.3.4 | mit der vorgesehenen Meldung verhindert, 0.3.5 bleibt |
| Reparatur | bestanden; eine gelöschte Programmdatei wurde wiederhergestellt |
| Deinstallation | bestanden; Eintrag, Verknüpfungen und Programm entfernt, Benutzerdateien bytegleich |
| Installation ohne Vorversion | bestanden |
| Portable ZIP | alle 319 Dateien bytegleich mit der Installation; selbst nicht gestartet |
| „Nach neuer Version sehen“ | bestanden; die Downloadseite öffnet sich im Browser |
| Word-Rechnung mit Rabatt und Versand | bestanden; Rabatt 10,00 und Versand 5,90 mit Grund in der XML, 195,90 netto, 233,12 brutto |
| Zeile hinzufügen und entfernen, kleinste Fensterbreite | bestanden |
| „Neue Rechnung“ | bestanden; Rabatt und Versand sind danach leer |
| Kleinunternehmer-Rechnung aus Word | bestanden |
| Mustang 2.24.0 | beide erzeugten Dateien gültig, XML und PDF/A |
| Original-PDFs | bytegleich |

Von Hand ergänzt wurden Lieferantennummer und das Land des Käufers. Bei der
zweiten Rechnung wurde die Nummer geändert, damit beide Ausgaben verschiedene
Namen haben.

Nicht geprüft: Rechnungen aus echten Programmen mit Rabatt oder Versand, Upgrade
von älteren Fassungen als 0.3.4, E-Mail-Entwurf, „E-Rechnung prüfen …“, Windows
10, Installation für alle Benutzer und die sichtbaren Installerdialoge.

## Freigaben

- Integration in `main` und Veröffentlichung: am 25.12.2026 vom Auftraggeber beauftragt und vom KI-Agenten ausgeführt
- Windows-Abnahme des endgültigen Pakets: technische Prüfungen oben, ausgeführt vom KI-Agenten
