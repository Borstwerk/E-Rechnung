# Windows- und Release-Abnahme 0.6.0

**Status: Probebau abgenommen, zwei Mängel behoben, endgültiges Paket offen, nicht veröffentlicht**

Bezug: ER-060-REL-01. Der Auftraggeber hat die Veröffentlichung am 26.12.2026 beauftragt.

## Auftrag für die Sitzung am Windows-Rechner

```text
Lies AGENTS.md, docs/RELEASE-CHECKLIST.md und docs/ACCEPTANCE-0.6.0-WINDOWS.md. Setz ER-060-REL-01 um: Baue 0.6.0 mit build/Build-Release.ps1 aus dem sauberen main, geh alle offenen Fälle im Abnahmeprotokoll durch und trag die Ergebnisse ein. Findest du einen Fehler, veröffentliche nicht, sondern melde ihn. Ist alles bestanden, veröffentliche genau diesen Dateisatz als v0.6.0 mit den Release Notes aus docs/RELEASE-NOTES-0.6.0.md. Danach stell README und PROJECT.md mit dem Branch feature/er-060-readme um.
```

Ist der Tag der Veröffentlichung nicht der 26.12.2026, vorher `ReleaseDate` in
`Directory.Build.props` anpassen.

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

Offen. Entsteht am Windows-Rechner aus dem gemergten Stand von `main`. Einzutragen sind wie bei
[0.5.0](ACCEPTANCE-0.5.0-WINDOWS.md) Commit, Tag, CI-Läufe, InformationalVersion, PackageCode,
Größen und Prüfsummen, dazu Windows-Version, Datum und Tester.

## Windows-Abnahme des endgültigen Pakets

| Fall | Ergebnis |
|---|---|
| Update von 0.5.0: ein Programmeintrag, `firmenvorlage.json` und Einstellungen bleiben | offen |
| 0.5.0 über 0.6.0 wird abgelehnt | offen |
| Reparatur, Deinstallation, Neuinstallation: `firmenvorlage.json` und `tabellenaufbau.json` bleiben | offen |
| Portable Fassung startet, „Über“ zeigt 0.6.0 | offen |
| Spalten zuordnen: zuordnen, prüfen, übernehmen, merken; die nächste Rechnung ist in Schritt 1 gelesen | offen |
| Spalten zuordnen nur mit der Tastatur, nach „Trennen“ und „Verbinden“ bleibt der Fokus in der Zeile | offen |
| Spalten zuordnen bei 150 % Skalierung und mit der Sprachausgabe | offen |
| Vorhandene Positionen: Rückfrage, „Nein“ ändert nichts | offen |
| Gemerkten Aufbau in den Einstellungen löschen | offen |
| Tabellenkopf mit mittig stehenden Überschriften aus Word wird gelesen | offen |
| Rechnung auf eigenem Briefpapier: Empfänger und Positionen werden gelesen | offen |
| Fünf PDFs auf einmal, eine ungeeignet, eine übersprungen und wieder aufgerufen | offen |
| „Neue Rechnung“ bei offenen PDFs: Rückfrage | offen |
| Schritt 3 bestätigt, andere PDF hereingezogen: Sie kommt in die Liste, die E-Rechnung enthält die erste | offen |
| Hinweis auf neue Versionen mit vorgestellter Uhr: „Nachsehen“, „Später“, Abschalten | offen |
| Je eine ZUGFeRD-Datei und eine XRechnung aus dem installierten Programm extern geprüft | offen |
| Original-PDFs bytegleich | offen |

## Freigaben

- Vorbereitung und Veröffentlichung: am 26.12.2026 vom Auftraggeber beauftragt
- Integration in `main`: offen
- Windows-Abnahme des endgültigen Pakets: offen
