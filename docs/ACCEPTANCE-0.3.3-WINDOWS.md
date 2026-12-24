# Windows- und Release-Abnahme 0.3.3

**Status: Abgeschlossen – Version 0.3.3 am 24.12.2026 veröffentlicht**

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

Einmal mit `build/Build-Release.ps1` aus dem sauberen, gemergten Stand von
`main` gebaut. Abgenommen und veröffentlicht wurde derselbe Dateisatz.

| Angabe | Wert |
|---|---|
| Commit auf `main` | `49fded8043d3e255ca02ccbf873e3341caf2a12b` |
| Tag `v0.3.3` | zeigt auf diesen Commit |
| Main-CI | [Run 51669155009](https://github.com/Borstwerk/E-Rechnung/actions/runs/51669155009), erfolgreich |
| CodeQL | [Run 51669154950](https://github.com/Borstwerk/E-Rechnung/actions/runs/51669154950), erfolgreich |
| InformationalVersion | `0.3.3+49fded8043d3e255ca02ccbf873e3341caf2a12b` |
| PackageCode | `{4D617FAE-33EA-49B6-95EC-106301369E29}` |
| MSI Größe / SHA-256 | 88.316.260 Bytes / `68f6d6959e99a3b3b5a8dad1461095803b8cf3699125ad2418f9da5418f51108` |
| ZIP Größe / SHA-256 | 107.708.020 Bytes / `cc935ef3f91029789dd3a4f8b33d78eb7e7cb2a007dedd8ca3935252396c96e5` |
| `SHA256SUMS.txt` gegen MSI und ZIP geprüft | stimmt überein |
| Veröffentlichung | [BorstWerk E-Rechnung 0.3.3](https://github.com/Borstwerk/E-Rechnung/releases/tag/v0.3.3), 24.12.2026, 21:34:27 UTC |
| Öffentliche Downloads | alle drei Dateien heruntergeladen, bytegleich mit dem geprüften Satz |
| Windows-Version, Datum, Tester | Windows 11 Pro (10.0.26300), 24.12.2026, KI-Agent im Auftrag des Auftraggebers |

## Windows-Abnahme des endgültigen Pakets

Alle Installerfälle liefen als stiller Aufruf im Benutzerkontext. Die Oberfläche
wurde über die Windows-Automatisierungsschnittstelle bedient.

| Fall | Ergebnis |
|---|---|
| Upgrade 0.3.2 → 0.3.3 | bestanden, ausgehend vom veröffentlichten 0.3.2; ein Programmeintrag, zwei Verknüpfungen, Benutzerdateien bytegleich |
| Downgrade auf 0.3.2 | mit der vorgesehenen Meldung verhindert, 0.3.3 bleibt |
| Reparatur | bestanden; eine gelöschte Programmdatei wurde wiederhergestellt |
| Deinstallation | bestanden; Eintrag, Verknüpfungen und Programm entfernt, Benutzerdateien bytegleich |
| Installation ohne Vorversion | bestanden |
| Portable ZIP | alle 319 Dateien bytegleich mit der Installation; selbst nicht gestartet |
| Andere PDF nach Bestätigung in Schritt 3 | bestanden; Formular neu gefüllt, Handeingabe weg, Hinweis sichtbar, Bestätigung nicht mehr gesetzt |
| E-Rechnung aus der zweiten PDF | bestanden; Nummer und Summen der zweiten PDF |
| Kleinunternehmer-Rechnung aus Word | bestanden; zwei Positionen, Kategorie E, Begründung in Schritt 3 und in der XML |
| Mustang 2.24.0 | beide erzeugten Dateien gültig, XML und PDF/A |
| Original-PDFs | bytegleich |

Von Hand ergänzt wurden die Lieferantennummer und bei der zweiten PDF das Land
des Käufers, weil beides nicht in den Testrechnungen steht.

Nur am Entwicklungsstand geprüft: dieselbe PDF erneut oder unter anderem Namen
wählen, Scrollstelle nach einem Befund.

Nicht geprüft: Upgrade von älteren Fassungen als 0.3.2, E-Mail-Entwurf,
„E-Rechnung prüfen …“, Windows 10, Installation für alle Benutzer und die
sichtbaren Installerdialoge.

## Freigaben

- Integration in `main` und Veröffentlichung: am 24.12.2026 vom Auftraggeber beauftragt, vom KI-Agenten ausgeführt
- Windows-Abnahme des endgültigen Pakets: technische Prüfungen oben, ausgeführt vom KI-Agenten
