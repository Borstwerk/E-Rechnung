# Windows- und Release-Abnahme 0.3.4

**Status: Abgeschlossen – Version 0.3.4 am 25.12.2026 veröffentlicht**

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

## Endgültiges Paket

Einmal mit `build/Build-Release.ps1` aus dem sauberen, gemergten Stand von
`main` gebaut. Abgenommen und veröffentlicht wurde derselbe Dateisatz.

| Angabe | Wert |
|---|---|
| Commit auf `main` | `a7497c33479b330b4b34d24502dddc288b6f0862` |
| Tag `v0.3.4` | zeigt auf diesen Commit |
| Main-CI | [Run 51677776430](https://github.com/Borstwerk/E-Rechnung/actions/runs/51677776430), erfolgreich |
| CodeQL | [Run 51677775601](https://github.com/Borstwerk/E-Rechnung/actions/runs/51677775601), erfolgreich |
| InformationalVersion | `0.3.4+a7497c33479b330b4b34d24502dddc288b6f0862` |
| PackageCode | `{0C863263-F800-4B1C-A319-A82377F16659}` |
| MSI Größe / SHA-256 | 88.324.452 Bytes / `571c2b6d8d55dd5d79a73b0880b3583c7dd6343cacdef7bfe66ebafbb1f0356b` |
| ZIP Größe / SHA-256 | 107.758.081 Bytes / `eba3eb28434fc211173374662ed8219aad73433bede022f96487869a4baf3c59` |
| `SHA256SUMS.txt` gegen MSI und ZIP geprüft | stimmt überein |
| Veröffentlichung | [BorstWerk E-Rechnung 0.3.4](https://github.com/Borstwerk/E-Rechnung/releases/tag/v0.3.4), 25.12.2026, 07:17:50 UTC |
| Öffentliche Downloads | alle drei Dateien heruntergeladen, bytegleich mit dem geprüften Satz |
| Windows-Version, Datum, Tester | Windows 11 Pro (10.0.26300), 24.12.2026, KI-Agent im Auftrag des Auftraggebers |

## Windows-Abnahme des endgültigen Pakets

Alle Installerfälle liefen als stiller Aufruf im Benutzerkontext. Die Oberfläche
wurde über die Windows-Automatisierungsschnittstelle bedient.

| Fall | Ergebnis |
|---|---|
| Upgrade 0.3.3 → 0.3.4 | bestanden, ausgehend vom veröffentlichten 0.3.3; ein Programmeintrag, zwei Verknüpfungen, Benutzerdateien bytegleich |
| Downgrade auf 0.3.3 | mit der vorgesehenen Meldung verhindert, 0.3.4 bleibt |
| Reparatur | bestanden; eine gelöschte Programmdatei wurde wiederhergestellt |
| Deinstallation | bestanden; Eintrag, Verknüpfungen und Programm entfernt, Benutzerdateien bytegleich |
| Installation ohne Vorversion | bestanden |
| Portable ZIP | alle 319 Dateien bytegleich mit der Installation; selbst nicht gestartet |
| Word-Rechnung mit Rabatt, Gruppen und zwei Seiten | bestanden; 60 Positionen, 30 Rabatte, Bestellnummer und Kundenreferenz in der XML |
| „Neue Rechnung“ | bestanden; Bestellnummer und Kundenreferenz sind danach leer |
| Position ohne Mengeneinheit | hält wie vorgesehen in Schritt 2 an |
| Kleinunternehmer-Rechnung aus Word | bestanden; zwei Positionen, Kategorie E mit Begründung |
| Mustang 2.24.0 | beide erzeugten Dateien gültig, XML und PDF/A |
| Original-PDFs | bytegleich |

Von Hand ergänzt wurden Lieferantennummer, Kundenreferenz und das Land des
Käufers. Bei der zweiten Rechnung wurde die Nummer geändert, damit beide
Ausgaben verschiedene Namen haben.

Nicht geprüft: das Aussehen des endgültigen Pakets am Bildschirm (geprüft am
Entwicklungsstand), Rechnungen aus echten Programmen mit Rabatt oder mehreren
Seiten, Upgrade von älteren Fassungen als 0.3.3, E-Mail-Entwurf,
„E-Rechnung prüfen …“, Windows 10, Installation für alle Benutzer und die
sichtbaren Installerdialoge.

## Freigaben

- Integration in `main` und Veröffentlichung: am 24.12.2026 vom Auftraggeber beauftragt, am 24. und 25.12.2026 vom KI-Agenten ausgeführt
- Windows-Abnahme des endgültigen Pakets: technische Prüfungen oben, ausgeführt vom KI-Agenten
