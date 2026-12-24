# Windows- und Release-Abnahme 0.3.2

**Status: Abgeschlossen – Version 0.3.2 am 24.12.2026 veröffentlicht**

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

Ausgeführt am 24.12.2026 unter Windows 11 auf dem Stand `7f0f0e8`.

| Prüfung | Ergebnis |
|---|---|
| Version und ProductCode vor der Änderung | beide Tests rot, danach grün |
| Core-Tests | 1.357 grün, keine übersprungen |
| Integrationstests mit `REQUIRE_EXTERNAL_VALIDATORS=1` | 111 grün, keine übersprungen |
| Golden Master gegen Mustang 2.24.0 | 15 geprüft, keine Abweichung |
| `dotnet format --verify-no-changes` | ohne Befund |
| `build/Test-ReleasePackaging.ps1` | 13 grün |
| `build/test-installer-build-guard.sh` | 4 grün |
| Pakete mit bekannten Schwachstellen | keine gemeldet |

## Beobachtungen am Testbau

Der Testbau entstand am 24.12.2026 mit `build/Build-Release.ps1` in einem
sauberen Klon von `7f0f0e8`. Er wird **nicht** veröffentlicht. Bedient hat die
Oberfläche ein KI-Agent im Auftrag des Auftraggebers.

| Datei | SHA-256 |
|---|---|
| `BorstWerk-E-Rechnung-Setup.msi` | `58397d76c537b96a960960f7f01f0754217b95d845ac151b35b1196e15c4535e` |
| `BorstWerk-E-Rechnung-portable-win-x64.zip` | `70f2a145d3da67956921945abdb9e464f4b17f010e7c821faaafab1e4f49b9ac` |

Installation:

- Das stille Upgrade ersetzte 0.3.1. Danach gab es einen Programmeintrag mit
  0.3.2, Startmenü- und Desktopverknüpfung waren vorhanden, und die 22
  Benutzerdateien waren unverändert.
- Der Versuch, darüber 0.3.0 zu installieren, brach mit der Meldung ab, dass
  bereits eine neuere Fassung installiert ist.
- Die Reparatur stellte eine absichtlich gelöschte Programmdatei wieder her.
- Die portable Fassung startete und ließ sich beenden.

Installierte Anwendung mit drei in Word erstellten Testrechnungen:

- „Über“ zeigt 0.3.2.
- **Einheiten:** `m²`, `m³`, `km` und `psch.` wurden richtig übernommen, die
  Summen entsprachen der PDF. Steht die „2“ in Word hochgestellt, wurde keine
  Position übernommen, also auch nicht fälschlich „Meter“.
- **Reverse Charge neben 19 %:** Der Text war vorbelegt. Der alte Satz von 19 %
  und eine leere Begründung hielten die Rechnung jeweils mit einem passenden
  Befund an. Ein eigener Text erschien in Schritt 3 und in der E-Rechnung.
- **Kleinunternehmer ohne USt-IdNr., mit Lieferantennummer:** Der leere Satz
  wurde zu 0, der Vorschlag nach § 19 UStG ließ sich übernehmen.
- Mustang 2.24.0 bestätigte beide erzeugten Dateien als gültig, XML und PDF/A.
  Die drei Original-PDFs blieben bytegleich.
- K und O stehen nicht zur Auswahl. Das Begründungsfeld erscheint und
  verschwindet mit der Kategorie, auch beim Wechsel während der Bearbeitung. Es
  ist mit Tab erreichbar, in der kleinsten Fenstergröße vollständig lesbar und
  nach „Neue Rechnung“ leer.

Auffällig, aber kein Hindernis: Bei der nächsten Rechnung öffnet Schritt 2 an
der zuletzt benutzten Scrollstelle. Der Hinweis oben ist dann nicht zu sehen.
Der Punkt steht in [`BACKLOG.md`](BACKLOG.md).

Mit diesem Testbau **nicht** geprüft: Deinstallation, Installation ohne
Vorversion, Ausfuhrlieferung (G), die übrigen neuen Einheiten, der
E-Mail-Entwurf, Windows 10 und die sichtbare Installationsoberfläche.

## Endgültiges Paket

Das Paket entstand einmal mit `build/Build-Release.ps1` aus dem sauberen,
gemergten Stand von `main`. Abgenommen und veröffentlicht wurde derselbe
Dateisatz. Quellen, Tests und Installer sind seit dem Testbau unverändert.

| Angabe | Wert |
|---|---|
| Commit auf `main` | `91be43f5b46094ba6d8b3fcffcade42948cac50b` |
| Tag `v0.3.2` | zeigt auf diesen Commit |
| Main-CI | [Run 51659903163](https://github.com/Borstwerk/E-Rechnung/actions/runs/51659903163), Linux und Windows einschließlich Paketbau erfolgreich |
| CodeQL | [Run 51659902299](https://github.com/Borstwerk/E-Rechnung/actions/runs/51659902299), erfolgreich |
| Bauort | lokal unter Windows 11 Pro (10.0.26300), sauberer Klon vor und nach dem Bau |
| InformationalVersion | `0.3.2+91be43f5b46094ba6d8b3fcffcade42948cac50b` |
| PackageCode | `{7A755C26-24D8-4104-8BC9-6F3FC3C4E05B}` |
| MSI Größe / SHA-256 | 88.201.572 Bytes / `024b6ce9504394bda08fffc1bca9f64fa0180df562aff6a26ce4e5b580bb207c` |
| ZIP Größe / SHA-256 | 107.611.394 Bytes / `4662c9ffbfb8b350237b6b2ca7d9ee3513f6e4ca50cfaeb7c18380c4fd5784d1` |
| `SHA256SUMS.txt` gegen MSI und ZIP geprüft | stimmt überein |
| Veröffentlichung | [BorstWerk E-Rechnung 0.3.2](https://github.com/Borstwerk/E-Rechnung/releases/tag/v0.3.2), 24.12.2026, 20:30:09 UTC |
| Öffentliche Downloads | alle drei Dateien heruntergeladen, bytegleich mit dem geprüften Satz |
| Windows-Version, Datum, Tester | Windows 11 Pro (10.0.26300), 24.12.2026, KI-Agent im Auftrag des Auftraggebers |

## Windows-Abnahme des endgültigen Pakets

Der Testbau hat denselben ProductCode und wurde vorher deinstalliert. Alle
Installerfälle liefen als stiller Aufruf im Benutzerkontext.

| Fall | Ergebnis |
|---|---|
| Deinstallation des Testbaus | bestanden; Programmeintrag, Verknüpfungen und Programm entfernt, Benutzerdateien bytegleich |
| Installation ohne Vorversion | bestanden; ein Programmeintrag, zwei Verknüpfungen |
| Upgrade 0.3.0 → 0.3.2 | bestanden, ausgehend vom veröffentlichten 0.3.0-MSI; ein Programmeintrag, Benutzerdateien bytegleich |
| Downgrade auf 0.3.0 | verhindert, 0.3.2 bleibt |
| Reparatur | bestanden; keine doppelten Einträge oder Verknüpfungen, Benutzerdateien bytegleich |
| Portable ZIP | alle 319 Dateien bytegleich mit der Installation; selbst nicht gestartet |
| Word-Rechnung mit `m²`, `m³`, `km` und `psch.` | bestanden; vier Positionen mit richtiger Einheit, Summen wie in der PDF |
| E-Rechnung daraus erzeugen | bestanden; Mustang 2.24.0 meldet PDF und XML gültig, Original bytegleich; USt-IdNr. des Verkäufers von Hand ergänzt |

Beim Käuferland „DE“ steht „aus gespeicherter Vorlage“, auch wenn es aus der PDF
stammt, sobald der Verkäufer dasselbe Land hat. Der Wert ist richtig. Das war in
0.3.1 genauso.

Nur am quellgleichen Testbau geprüft: Upgrade von 0.3.1, Rechnungen ohne
Umsatzsteuer, „Über“ und der Start der portablen Fassung.

Nicht geprüft: Ausfuhrlieferung (G) und die übrigen neuen Einheiten in der
installierten Anwendung, E-Mail-Entwurf, „E-Rechnung prüfen …“, Windows 10,
Installation für alle Benutzer und die sichtbaren Installerdialoge.

## Freigaben

- Integration in `main`: PR 28 und 29 am 24.12.2026 vom Auftraggeber freigegeben, vom KI-Agenten gemergt
- Windows-Abnahme des endgültigen Pakets: technische Prüfungen oben, ausgeführt vom KI-Agenten
- Veröffentlichung mit Tag und GitHub Release: vom Auftraggeber am 24.12.2026 für den Fall bestandener Prüfungen freigegeben, vom KI-Agenten ausgeführt
