# Windows- und Release-Abnahme 0.7.1

**Status: Endgültiges Paket geprüft und am 27.12.2026 veröffentlicht**

Bezug: ER-071-REL-01. Der Auftraggeber hat Abnahme und Veröffentlichung am 27.12.2026 beauftragt.

## Vorbereitungsstand

| Angabe | Wert |
|---|---|
| Produktversion | `0.7.1` |
| Fester ProductCode | `{C3F09CE6-10BA-48EA-B8D4-36457D76FD6B}` |
| Unveränderter UpgradeCode | `{7F3C1D92-4B6A-4D21-9D0E-2A5C8B1E7F40}` |

## Test vor dem Zusammenführen

Am 27.12.2026 unter Windows 11 Pro (10.0.26300) vom KI-Agenten ausgeführt, mit erfundenen
Rechnungen und ohne Installer. Die Nachweise stehen in
[`REQUIREMENTS-0.7.1.md`](REQUIREMENTS-0.7.1.md).

## Endgültiges Paket

Einmal mit `build/Build-Release.ps1` aus dem sauberen, gemergten Stand von `main` gebaut.

| Angabe | Wert |
|---|---|
| Commit auf `main` | `c3643a16ca1fe1459289ec91f16bb730e0d07213` |
| Tag `v0.7.1` | zeigt auf diesen Commit |
| Main-CI | [Run 52078539588](https://github.com/Borstwerk/E-Rechnung/actions/runs/52078539588), erfolgreich |
| CodeQL | [Run 52078538893](https://github.com/Borstwerk/E-Rechnung/actions/runs/52078538893), erfolgreich |
| InformationalVersion | `0.7.1+c3643a16ca1fe1459289ec91f16bb730e0d07213` |
| PackageCode | `{F00510A4-B4F9-46B4-9C00-A510C0851034}` |
| MSI Größe / SHA-256 | 89.405.781 Bytes / `7ce3563998f1e5fab8d17ac6a92c01c9d0fd85dc72c23fc2090813e384a62e0d` |
| ZIP Größe / SHA-256 | 108.960.492 Bytes / `6e91e9bd603948f80e5dc31c04519938d5f59f2e4f06de2b78be7a1ecaa45222` |
| `SHA256SUMS.txt` gegen MSI und ZIP geprüft | stimmt überein |
| Veröffentlichung | [BorstWerk E-Rechnung 0.7.1](https://github.com/Borstwerk/E-Rechnung/releases/tag/v0.7.1), 27.12.2026, 08:22:59 UTC |
| Öffentliche Downloads | alle drei Dateien heruntergeladen, bytegleich mit dem geprüften Satz |
| Windows-Version, Datum, Tester | Windows 11 Pro (10.0.26300), 27.12.2026, KI-Agent im Auftrag des Auftraggebers |

## Windows-Abnahme des endgültigen Pakets

Die Installerfälle liefen als stiller Aufruf, die Oberfläche über die
Windows-Automatisierungsschnittstelle und mit echten Tasten. Alle Rechnungen sind erfunden.

| Fall | Ergebnis |
|---|---|
| Update vom veröffentlichten 0.7.0 | bestanden; ein Programmeintrag, zwei Verknüpfungen, Benutzerdateien bytegleich |
| 0.7.0 über 0.7.1 | abgelehnt (Exitcode 1603), 0.7.1 bleibt |
| Reparatur | bestanden; eine entfernte Programmdatei wurde wiederhergestellt |
| Deinstallation, Neuinstallation | bestanden; alle Benutzerdateien bytegleich |
| Gemerkte Käufer nach Update und Neuinstallation | werden wiedererkannt, ihre Angaben sind ausgefüllt |
| 0 % mit genanntem Grund (innergemeinschaftliche Lieferung) | Positionen, Kategorie K und Begründung ausgefüllt, Datei erzeugt |
| 0 % ohne Grund | eine Auswahl gilt für alle offenen Positionen, Datei erzeugt |
| Lieferung nach Österreich aus einer Word-Rechnung als ZUGFeRD und XRechnung | bestanden; Positionen aus der PDF, Kategorie von Hand gewählt |
| 0 % ohne Grund mit Rabatt, portable Fassung | bestanden; der Rabatt folgt der Auswahl |
| Portable Fassung | 319 Dateien bytegleich mit der Installation |
| Tab in Schritt 2 mit echten Tasten | geht durch Positionen, Rabatt und Anzahlungen und danach zum nächsten Knopf, ebenso zurück; Strg+Tab und leere Tabelle in Ordnung |
| E-Rechnung ansehen mit Tastatur und Mausrad | bestanden, auch mit 1.000 Positionen |
| E-Rechnung ansehen: XRechnung in CII, Rechnung und Gutschrift in UBL | bestanden |
| Drei PDFs mit 19 % nacheinander an zwei Käufer | bestanden |
| Erzeugte Dateien extern geprüft | sieben ZUGFeRD-Dateien und eine XRechnung laut Mustang 2.24.0 gültig, die XRechnung auch laut KoSIT |
| `Test-InstallerMetadata.ps1`, `Test-ReleasePackaging.ps1` | bestanden, 14 Paketierungstests grün |
| Original-PDFs | bytegleich |

Nur am Testbau davor geprüft: Reverse Charge und Ausfuhr mit genanntem Grund, die gesperrte Ausgabe ohne
Auswahl und 0 % neben 19 %. Der Programmcode ist bis auf die Version gleich.

Nicht geprüft: die Sprachausgabe selbst, Windows 10, Upgrade von älteren Fassungen als 0.7.0,
Installation für alle Benutzer, die sichtbaren Installerdialoge und echte Rechnungen aus anderen
Programmen.

## Freigaben

- Integration in `main`, Abnahme und Veröffentlichung: am 27.12.2026 vom Auftraggeber beauftragt, vom KI-Agenten ausgeführt
