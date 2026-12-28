# Windows- und Release-Abnahme 0.7.2

**Status: Endgültiges Paket geprüft und am 28.12.2026 veröffentlicht**

Bezug: ER-072-REL-01. Der Auftraggeber hat Abnahme und Veröffentlichung am 28.12.2026 beauftragt.

## Vorbereitungsstand

| Angabe | Wert |
|---|---|
| Produktversion | `0.7.2` |
| Fester ProductCode | `{3F5AF087-441B-43C5-AE05-4DB0DF729448}` |
| Unveränderter UpgradeCode | `{7F3C1D92-4B6A-4D21-9D0E-2A5C8B1E7F40}` |

## Test vor dem Zusammenführen

Am 27. und 28.12.2026 unter Windows 11 Pro (10.0.26300) vom KI-Agenten ausgeführt, mit erfundenen
Rechnungen und ohne Installer. Die Nachweise stehen in
[`REQUIREMENTS-0.7.2.md`](REQUIREMENTS-0.7.2.md).

## Endgültiges Paket

Einmal mit `build/Build-Release.ps1` aus dem sauberen, gemergten Stand von `main` gebaut.

| Angabe | Wert |
|---|---|
| Commit auf `main` | `b96beed89b739c9af80dab76e48aca8bbba766b6` |
| Tag `v0.7.2` | zeigt auf diesen Commit |
| Main-CI | [Run 52356259955](https://github.com/Borstwerk/E-Rechnung/actions/runs/52356259955), erfolgreich |
| CodeQL | [Run 52356258208](https://github.com/Borstwerk/E-Rechnung/actions/runs/52356258208), erfolgreich |
| InformationalVersion | `0.7.2+b96beed89b739c9af80dab76e48aca8bbba766b6` |
| PackageCode | `{C7E617C3-7D4C-4155-8779-5E3C9B65188E}` |
| MSI Größe / SHA-256 | 67.770.919 Bytes / `88026df2b8eba879ac23ea3172d77052c93d700f874d420116fab348b7278617` |
| ZIP Größe / SHA-256 | 81.508.779 Bytes / `4eedd4fbfef9fe2628ffa826a910a9c6f27f3deb4b2c9ab9e5d26a05565e3572` |
| `SHA256SUMS.txt` gegen MSI und ZIP geprüft | stimmt überein |
| Veröffentlichung | [BorstWerk E-Rechnung 0.7.2](https://github.com/Borstwerk/E-Rechnung/releases/tag/v0.7.2), 28.12.2026, 18:39:00 UTC |
| Öffentliche Downloads | alle drei Dateien heruntergeladen, bytegleich mit dem geprüften Satz |
| Windows-Version, Datum, Tester | Windows 11 Pro (10.0.26300), 28.12.2026, KI-Agent im Auftrag des Auftraggebers |

## Windows-Abnahme des endgültigen Pakets

Die Installerfälle liefen als stiller Aufruf, die Oberfläche über die
Windows-Automatisierungsschnittstelle. Alle Rechnungen sind erfunden.

| Fall | Ergebnis |
|---|---|
| Update vom veröffentlichten 0.7.1 | bestanden; ein Programmeintrag, zwei Verknüpfungen, Benutzerdateien bytegleich |
| 0.7.1 über 0.7.2 | abgelehnt (Exitcode 1603), 0.7.2 bleibt |
| Reparatur | bestanden; eine entfernte Programmdatei wurde wiederhergestellt |
| Deinstallation, Neuinstallation | bestanden; alle Benutzerdateien bytegleich |
| Portable Fassung | 321 Dateien bytegleich mit der Installation |
| Fehlersuchdatei von SkiaSharp | in Installation und ZIP nicht mehr vorhanden, das Programm startet und arbeitet ohne sie |
| Vorschau und sichtbare Kopie mit den neuen Paketen | bestanden |
| Namen der Listen in Schritt 1 und 2 und in „E-Rechnung ansehen“ | lesbar, keine technischen Namen mehr |
| E-Mail-Entwurf mit `kunde@` und `kunde@beispiel .example` | Meldung sichtbar über den Knöpfen, kein Mailprogramm geöffnet |
| ZUGFeRD mit 0 % und genanntem Grund, XRechnung nach Österreich | bestanden, danach in „E-Rechnung ansehen“ geöffnet |
| Reverse Charge mit Rabatt, portable Fassung | bestanden |
| Erzeugte Dateien extern geprüft | drei ZUGFeRD-Dateien und eine XRechnung laut Mustang 2.24.0 gültig, die XRechnung auch laut KoSIT |
| `Test-InstallerMetadata.ps1`, `Test-ReleasePackaging.ps1` | bestanden, 14 Paketierungstests grün |
| Original-PDFs | bytegleich |

Nicht geprüft: das Öffnen eines Entwurfs in einem echten Mailprogramm, die Fortschrittsanzeige über die
Automatisierungsschnittstelle, die Sprachausgabe selbst, Windows 10, Upgrade von älteren Fassungen als
0.7.1, Installation für alle Benutzer, die sichtbaren Installerdialoge und echte Rechnungen aus anderen
Programmen.

## Freigaben

- Integration in `main`, Abnahme und Veröffentlichung: am 28.12.2026 vom Auftraggeber beauftragt, vom KI-Agenten ausgeführt
