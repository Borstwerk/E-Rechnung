# Windows- und Release-Abnahme 0.7.0

**Status: Endgültiges Paket geprüft und am 26.12.2026 veröffentlicht**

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

Einmal mit `build/Build-Release.ps1` aus dem sauberen, gemergten Stand von `main` gebaut.

| Angabe | Wert |
|---|---|
| Commit auf `main` | `59be97e6772fdbe1456df1a6810796aad77eb542` |
| Tag `v0.7.0` | zeigt auf diesen Commit |
| Main-CI | [Run 52001900200](https://github.com/Borstwerk/E-Rechnung/actions/runs/52001900200), erfolgreich |
| CodeQL | [Run 52001899546](https://github.com/Borstwerk/E-Rechnung/actions/runs/52001899546), erfolgreich |
| InformationalVersion | `0.7.0+59be97e6772fdbe1456df1a6810796aad77eb542` |
| PackageCode | `{40C0F3D1-8D6C-4F67-B916-118F2B81E60C}` |
| MSI Größe / SHA-256 | 89.360.725 Bytes / `4749da6a0f534ca94cf5729ff26fb9fe3f0d68c8c4702744ac627adda7d5b4d4` |
| ZIP Größe / SHA-256 | 108.911.329 Bytes / `090cebd12071df63d31ac54e437e92430d969701136ce6bfe6c464e5b7682748` |
| `SHA256SUMS.txt` gegen MSI und ZIP geprüft | stimmt überein |
| Veröffentlichung | [BorstWerk E-Rechnung 0.7.0](https://github.com/Borstwerk/E-Rechnung/releases/tag/v0.7.0), 26.12.2026, 20:29:27 UTC |
| Öffentliche Downloads | alle drei Dateien heruntergeladen, bytegleich mit dem geprüften Satz |
| Windows-Version, Datum, Tester | Windows 11 Pro (10.0.26300), 26.12.2026, KI-Agent im Auftrag des Auftraggebers |

## Windows-Abnahme des endgültigen Pakets

Die Installerfälle liefen als stiller Aufruf, die Oberfläche über die
Windows-Automatisierungsschnittstelle. Alle Rechnungen sind erfunden.

| Fall | Ergebnis |
|---|---|
| Update vom veröffentlichten 0.6.0 | bestanden; ein Programmeintrag, zwei Verknüpfungen, Benutzerdateien bytegleich |
| 0.6.0 über 0.7.0 | abgelehnt (Exitcode 1603), 0.7.0 bleibt |
| Reparatur | bestanden; eine entfernte Programmdatei wurde wiederhergestellt |
| Deinstallation, Neuinstallation | bestanden; `firmenvorlage.json`, `tabellenaufbau.json` und `kaeufer.json` bytegleich |
| Gemerkte Käufer nach Update und Neuinstallation | werden wiedererkannt, ihre Angaben sind ausgefüllt |
| Portable Fassung | startet und erzeugt Rechnungen; 319 Dateien bytegleich mit der Installation |
| Drei PDFs nacheinander an zwei Käufer | bestanden; in jeder Datei stehen nur die Angaben des richtigen Käufers |
| Alle Käufer löschen | bestanden; `kaeufer.json` ist danach weg |
| Innergemeinschaftliche Lieferung als ZUGFeRD und XRechnung | bestanden; fehlende Pflichtangaben werden genannt |
| Warnungen in Schritt 3 | sichtbar vor dem Erzeugen, nach der Korrektur weg |
| E-Rechnung ansehen: ZUGFeRD-PDF, XRechnung in CII, Rechnung und Gutschrift in UBL | bestanden; dieselbe Datei zeigt beim zweiten Öffnen dasselbe |
| Gewöhnliche PDF, fremde und kaputte Datei ansehen | der Grund steht da, ohne technische Namen für Vorleseprogramme |
| Kontaktspalte rechts und links | alle vier Positionen richtig gelesen |
| Erzeugte Dateien extern geprüft | vier ZUGFeRD-Dateien und eine XRechnung laut Mustang 2.24.0 gültig, die XRechnung auch laut KoSIT |
| `Test-InstallerMetadata.ps1`, `Test-ReleasePackaging.ps1` | bestanden, 14 Paketierungstests grün |
| Original-PDFs | bytegleich |

Der Test mit echten Tasten und Mausrad (ER-070-FIX-03) lief nur am Teststand davor, nicht noch einmal am
endgültigen Paket: Am Rechner wurde gerade gearbeitet. Der Programmcode ist bis auf die Version gleich.

Nicht geprüft: die Sprachausgabe selbst, Windows 10, Upgrade von älteren Fassungen als 0.6.0,
Installation für alle Benutzer, die sichtbaren Installerdialoge und echte Rechnungen aus anderen
Programmen.

## Freigaben

- Integration in `main`, Abnahme und Veröffentlichung: am 26.12.2026 vom Auftraggeber beauftragt, vom KI-Agenten ausgeführt
