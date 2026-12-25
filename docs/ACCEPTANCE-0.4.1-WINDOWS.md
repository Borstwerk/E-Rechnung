# Windows- und Release-Abnahme 0.4.1

**Status: Endgültiges Paket geprüft und am 25.12.2026 veröffentlicht**

Bezug: ER-041-REL-01. Abgenommen und veröffentlicht wird derselbe Dateisatz aus
dem gemergten Stand von `main`.

## Vorbereitungsstand

| Angabe | Wert |
|---|---|
| Ausgangs-main | `0693f69` |
| Branch | `feature/erkennung-041` |
| Produktversion | `0.4.1` |
| Fester ProductCode | `{B8EAF354-20CA-4CA0-8EC1-ACEDFF3AF80E}` |
| Unveränderter UpgradeCode | `{7F3C1D92-4B6A-4D21-9D0E-2A5C8B1E7F40}` |

## Automatisierte Vorprüfungen

Ausgeführt am 25.12.2026 unter Windows 11.

| Prüfung | Ergebnis |
|---|---|
| Version und ProductCode vor der Änderung | beide Tests rot, danach grün |
| Core-Tests | 1.949 grün, keine übersprungen |
| Integrationstests mit `REQUIRE_EXTERNAL_VALIDATORS=1` | 143 grün, keine übersprungen |
| Golden Master mit Mustang 2.24.0 | 15 Dateien, keine Abweichung |
| Brechproben | 33; eine ohne Wirkung, siehe [`REQUIREMENTS-0.4.1.md`](REQUIREMENTS-0.4.1.md) |
| Messung | bei sieben bisherigen Beispielrechnungen kommt ein Zahlungsziel dazu, sonst unverändert |
| `dotnet format --verify-no-changes` | ohne Befund |
| `build/Test-ReleasePackaging.ps1` | 13 grün |
| `build/test-installer-build-guard.sh` | 4 grün |
| Pakete mit bekannten Schwachstellen | keine gemeldet |

Am Entwicklungsstand in der laufenden Anwendung geprüft: berechnetes
Fälligkeitsdatum, Meldetext aus Schritt 2 und „Über …“, Grund einer verworfenen
Tabelle, Kopieren und das Angebot nach einer absichtlich ausgelösten Störung.

Die letzte Durchsicht fand einen Fehler: Brach ein Skontosatz hinter der Frist um,
wurde die Skontofrist zur Fälligkeit. Er wurde vor dem Merge behoben. Alle Tests
liefen danach erneut; die Golden Master wurden davor geprüft und sind von der
Erkennung nicht betroffen.

## Endgültiges Paket

Einmal mit `build/Build-Release.ps1` aus dem sauberen, gemergten Stand von
`main` gebaut. Abgenommen und veröffentlicht wurde derselbe Dateisatz.

| Angabe | Wert |
|---|---|
| Commit auf `main` | `7ac877648b625ff91e3d4a4c534d3becb4f5325b` |
| Tag `v0.4.1` | zeigt auf diesen Commit |
| Main-CI | [Run 51827162473](https://github.com/Borstwerk/E-Rechnung/actions/runs/51827162473), erfolgreich |
| CodeQL | [Run 51827162178](https://github.com/Borstwerk/E-Rechnung/actions/runs/51827162178), erfolgreich |
| InformationalVersion | `0.4.1+7ac877648b625ff91e3d4a4c534d3becb4f5325b` |
| PackageCode | `{FBBDCA3C-A8C0-4A96-9192-0D4BC7084E9D}` |
| MSI Größe / SHA-256 | 88.582.500 Bytes / `1574fb99a9b48c5d0fd62d8b047282c726d76bcabf8b86a321e44ea03f67b278` |
| ZIP Größe / SHA-256 | 108.018.854 Bytes / `b87eca2322b6654e6838b75486882c25e80faf705b7678115630382bcde303b8` |
| `SHA256SUMS.txt` gegen MSI und ZIP geprüft | stimmt überein |
| Veröffentlichung | [BorstWerk E-Rechnung 0.4.1](https://github.com/Borstwerk/E-Rechnung/releases/tag/v0.4.1), 25.12.2026, 18:24:23 UTC |
| Öffentliche Downloads | alle drei Dateien heruntergeladen, bytegleich mit dem geprüften Satz |
| Windows-Version, Datum, Tester | Windows 11 Pro (10.0.26300), 25.12.2026, KI-Agent im Auftrag des Auftraggebers |

## Windows-Abnahme des endgültigen Pakets

Alle Installerfälle liefen als stiller Aufruf im Benutzerkontext. Die Oberfläche
wurde über die Windows-Automatisierungsschnittstelle bedient.

| Fall | Ergebnis |
|---|---|
| Upgrade 0.4.0 → 0.4.1 | bestanden, ausgehend vom veröffentlichten 0.4.0; ein Programmeintrag, zwei Verknüpfungen, Benutzerdateien bytegleich |
| Downgrade auf 0.4.0 | verhindert (Exitcode 1603), 0.4.1 bleibt |
| Reparatur | bestanden; eine gelöschte Programmdatei wurde wiederhergestellt |
| Deinstallation | bestanden; Eintrag, Verknüpfungen und Programm entfernt, Benutzerdateien bytegleich |
| Installation ohne Vorversion | bestanden |
| Portable ZIP | alle 319 Dateien bytegleich mit der Installation; selbst nicht gestartet |
| Tabellenkopf über zwei Zeilen | bestanden; beide Positionen übernommen |
| Einzelpreise 0,1234 und 45,678 | bestanden; stehen ungerundet im Formular und in der Datei |
| „14 Tage 3 % Skonto, 30 Tage netto“ | bestanden; fällig am 14.01.2027 mit Hinweis und Textstelle |
| Umbrochener Skontosatz | bestanden; die Skontofrist wird nicht übernommen, es gilt die Vorgabe der Firmenvorlage |
| ZUGFeRD-PDF erzeugen | bestanden; 214,76 netto, 255,56 brutto; laut Mustang 2.24.0 gültig, XML und PDF/A |
| „Problem melden“ in Schritt 2 und unter „Über …“ | bestanden; Text ohne Rechnungswerte |
| Verworfene Tabelle | bestanden; der Text nennt Grund T10 |
| Original-PDFs | bytegleich |

Von Hand ergänzt wurden Lieferantennummer und Land des Käufers.

Nicht geprüft: Kopieren des Meldetexts und das Angebot nach einer Störung am
fertigen Paket (beides nur am Entwicklungsstand), eine abgeschickte Meldung auf
GitHub, eine XRechnung aus dem fertigen Paket, Upgrade von älteren Fassungen als
0.4.0, Windows 10, Installation für alle Benutzer und die sichtbaren
Installerdialoge.

## Freigaben

- Integration in `main` und Veröffentlichung: am 25.12.2026 vom Auftraggeber beauftragt und vom KI-Agenten ausgeführt
- Windows-Abnahme des endgültigen Pakets: technische Prüfungen oben, ausgeführt vom KI-Agenten
