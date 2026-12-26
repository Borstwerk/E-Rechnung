# Windows- und Release-Abnahme 0.6.0

**Status: Endgültiges Paket geprüft und am 26.12.2026 veröffentlicht**

Bezug: ER-060-REL-01. Der Auftraggeber hat die Veröffentlichung am 26.12.2026 beauftragt.

## Vorbereitungsstand

| Angabe | Wert |
|---|---|
| Ausgangs-main | `adf98b4` |
| Branch | `feature/er-060-rel-01` |
| Produktversion | `0.6.0` |
| Fester ProductCode | `{7CB07BD9-1D78-4B88-B632-5692C59EC39E}` |
| Unveränderter UpgradeCode | `{7F3C1D92-4B6A-4D21-9D0E-2A5C8B1E7F40}` |

## Automatisierte Vorprüfungen

Ausgeführt am 26.12.2026 unter Linux in einer Cloud-Sitzung, auf dem Stand dieses Branches.

| Prüfung | Ergebnis |
|---|---|
| Core-Tests | 2.391 grün, keine übersprungen |
| Integrationstests mit `REQUIRE_EXTERNAL_VALIDATORS=1` | 157 grün, keine übersprungen |
| Golden Master mit Mustang 2.24.0 | 20 Dateien, keine Abweichung |
| Bau der Anwendung für Windows x64 | ohne Warnung |
| `dotnet format --verify-no-changes` | ohne Befund |
| `build/Test-ReleasePackaging.ps1` | 13 grün, mit PowerShell 7.6 unter Linux |
| `build/test-installer-build-guard.sh` | 4 grün |
| Pakete mit bekannten Schwachstellen | keine gemeldet |
| Brechproben | siehe Nachweise in [`REQUIREMENTS-0.6.0.md`](REQUIREMENTS-0.6.0.md) |

Nach ER-060-DET-02 liefen Core- und Integrationstests, Formatprüfung und Bau erneut. Die übrigen
Zeilen stammen vom Stand davor; DET-02 ändert nur die Erkennung.

Nicht geprüft: alles, was ein laufendes Fenster oder den Installer braucht.

## Probebau am Windows-Rechner

Gebaut am 26.12.2026 mit `build/Build-Release.ps1` aus `eaafa6a`, geprüft unter Windows 11 Pro
(10.0.26300) vom KI-Agenten im Auftrag des Auftraggebers. Die Installerfälle liefen als stiller
Aufruf, die Oberfläche über die Windows-Automatisierungsschnittstelle, Hereinziehen und Tastatur
mit echten Eingaben. Alle Rechnungen sind erfunden. Dieses Paket wird **nicht** veröffentlicht.

| Fall | Ergebnis |
|---|---|
| Automatische Tests unter Windows | 2.391 Kerntests, 157 Integrationstests mit externen Prüfwerkzeugen, 20 Golden Master, 14 Paketierungstests, 4 Buildwächter: alle grün |
| Update von 0.5.0, 0.5.0 über 0.6.0 | bestanden; ein Eintrag, Benutzerdateien bytegleich, ältere Version abgelehnt (1603) |
| Reparatur, Deinstallation, Neuinstallation | bestanden; `firmenvorlage.json` und `tabellenaufbau.json` bytegleich |
| Portable Fassung | startet, „Über“ zeigt 0.6.0; 319 Dateien bytegleich mit der Installation |
| Spalten zuordnen mit der Maus, merken, nächste Rechnung | bestanden; falsche Zuordnung abgelehnt |
| Vorhandene Positionen, „Nein“; Aufbau löschen | bestanden |
| Mittige Überschriften aus Word; Briefpapier | bestanden |
| Fünf PDFs, davon eine kaputt und eine übersprungen | bestanden; das Wiederaufrufen im zweiten Lauf mit drei PDFs |
| „Neue Rechnung“ bei offenen PDFs, „Nein“ und „Ja“ | bestanden |
| Nach Schritt 3 andere PDF hereingezogen | bestanden; Datei enthält Seite und Daten der ersten |
| Hinweis auf neue Versionen | bestanden; statt der vorgestellten Uhr eine Testfassung mit Datum 01.09.2026 |
| ZUGFeRD und XRechnung extern geprüft | gültig: vier ZUGFeRD-Dateien und eine XRechnung mit Mustang 2.24.0, die XRechnung auch mit KoSIT |
| Original-PDFs | bytegleich |
| Tastatur und Vorleseprogramm | **Mangel**, behoben mit ER-060-FIX-02 |
| Skalierung | 150 % in Ordnung; bei wenig Bildschirmhöhe **Mangel**, behoben mit ER-060-FIX-03 |

Mit den Korrekturen erneut geprüft: „Spalten zuordnen“ vollständig ohne Maus samt „Trennen“ und
„Verbinden“, die Rechnungsliste über die Schnittstelle für Vorleseprogramme und die Fenstergrößen
bei 150 % und 200 %. Die Sprachausgabe selbst lief nicht.

## Endgültiges Paket

Einmal mit `build/Build-Release.ps1` aus dem sauberen, gemergten Stand von `main` gebaut.

| Angabe | Wert |
|---|---|
| Commit auf `main` | `5e437ff40634350987227bb277753d49ecb6a38c` |
| Tag `v0.6.0` | zeigt auf diesen Commit |
| Main-CI | [Run 51986876753](https://github.com/Borstwerk/E-Rechnung/actions/runs/51986876753), erfolgreich |
| CodeQL | [Run 51986875940](https://github.com/Borstwerk/E-Rechnung/actions/runs/51986875940), erfolgreich |
| InformationalVersion | `0.6.0+5e437ff40634350987227bb277753d49ecb6a38c` |
| PackageCode | `{180CDDAB-2A47-4A53-A154-794A63CF2097}` |
| MSI Größe / SHA-256 | 89.213.269 Bytes / `41c633d9cb3787c09a6a3b448b01075db26d94e113bc9a9974ceea9e8e77446d` |
| ZIP Größe / SHA-256 | 108.761.328 Bytes / `1989e514d2a9d0853d5c48421d8cbfcea52ece71d96d06895e82f5baff1e3032` |
| `SHA256SUMS.txt` gegen MSI und ZIP geprüft | stimmt überein |
| Veröffentlichung | [BorstWerk E-Rechnung 0.6.0](https://github.com/Borstwerk/E-Rechnung/releases/tag/v0.6.0), 26.12.2026, 18:26:21 UTC |
| Öffentliche Downloads | alle drei Dateien heruntergeladen, bytegleich mit dem geprüften Satz |
| Windows-Version, Datum, Tester | Windows 11 Pro (10.0.26300), 26.12.2026, KI-Agent im Auftrag des Auftraggebers |

## Windows-Abnahme des endgültigen Pakets

Geprüft auf demselben Weg wie der Probebau.

| Fall | Ergebnis |
|---|---|
| Update vom veröffentlichten 0.5.0 | bestanden; ein Programmeintrag, zwei Verknüpfungen, Benutzerdateien bytegleich |
| 0.5.0 über 0.6.0 | abgelehnt (Exitcode 1603), 0.6.0 bleibt |
| Reparatur | bestanden; eine entfernte Programmdatei wurde wiederhergestellt |
| Deinstallation, Neuinstallation | bestanden; `firmenvorlage.json` und `tabellenaufbau.json` bytegleich |
| Portable Fassung | startet, „Über“ zeigt 0.6.0; 319 Dateien bytegleich mit der Installation |
| Spalten zuordnen, prüfen, übernehmen, merken | bestanden; falsche Zuordnung abgelehnt, die nächste Rechnung in Schritt 1 gelesen |
| Spalten zuordnen nur mit der Tastatur | bestanden; nach „Trennen“ und „Verbinden“ bleibt der Fokus in der Zeile |
| Fenstergrößen bei 150 % und 200 % | Hauptfenster, „Spalten zuordnen“ und Einstellungen liegen vollständig auf dem Bildschirm |
| Texte für Vorleseprogramme | über die Schnittstelle gelesen: Auswahlfelder und Rechnungsliste nennen den sichtbaren Text, alle „Aufrufen“-Knöpfe sind erreichbar |
| Vorhandene Positionen: Rückfrage | bestanden; „Nein“ ändert nichts |
| Gemerkten Aufbau in den Einstellungen löschen | bestanden |
| Mittige Überschriften aus Word; eigenes Briefpapier | bestanden |
| Fünf PDFs, eine ungeeignet, eine übersprungen und wieder aufgerufen | bestanden |
| „Neue Rechnung“ bei offenen PDFs, „Nein“ und „Ja“ | bestanden |
| Schritt 3 bestätigt, andere PDF hereingezogen | bestanden; sie kommt in die Liste, die E-Rechnung gehört zur ersten |
| Hinweis auf neue Versionen | erscheint heute zu Recht nicht; Anzeige und Knöpfe nur am Probebau mit altem Datum geprüft |
| Erzeugte Dateien extern geprüft | sieben ZUGFeRD-Dateien und eine XRechnung laut Mustang 2.24.0 gültig, die XRechnung auch laut KoSIT |
| Original-PDFs | bytegleich |

Nicht geprüft: die Sprachausgabe selbst, Windows 10, Upgrade von älteren Fassungen als 0.5.0,
Installation für alle Benutzer, die sichtbaren Installerdialoge und echte Rechnungen aus anderen
Programmen.

## Freigaben

- Vorbereitung und Veröffentlichung: am 26.12.2026 vom Auftraggeber beauftragt
- Integration in `main` und Veröffentlichung nach der Abnahme: am 26.12.2026 vom Auftraggeber freigegeben, vom KI-Agenten ausgeführt
- Windows-Abnahme des endgültigen Pakets: technische Prüfungen oben, ausgeführt vom KI-Agenten
