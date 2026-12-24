# Windows- und Release-Abnahme 0.3.1

**Status: Vorbereitet – endgültiges Paket, Windows-Abnahme und Veröffentlichungsfreigabe offen**

Bezug: ER-031-REL-01. Dieses Protokoll trennt drei Dinge: automatische
Prüfungen, Beobachtungen an Testbauten und die Abnahme des endgültigen Pakets.
Nur das endgültige Paket wird veröffentlicht. Ergebnisse der Testbauten
ersetzen seine Abnahme nicht.

## Vorbereitungsstand

| Angabe | Wert |
|---|---|
| Ausgangs-main | `507d77ae7c72b81fd2c8f494bf9b089ab8d60473` |
| Vorbereitungsbranch | `release/0.3.1-vorbereiten`, aufgesetzt auf `5cc61904e25cf5a6f301f1622010c3723c1896f6` |
| Produktversion | `0.3.1` |
| Fester ProductCode | `{F838E5E4-4298-4D17-8F0D-E6692AE4C7ED}` |
| Unveränderter UpgradeCode | `{7F3C1D92-4B6A-4D21-9D0E-2A5C8B1E7F40}` |
| Publish-Runtimepatch | `10.0.16` |

## Automatisierte Vorprüfungen

Ausgeführt am 24.12.2026 unter Windows 11 Pro (10.0.26300) auf dem
Vorbereitungsstand mit dem noch nicht eingecheckten Versionswechsel.

| Prüfung | Ergebnis |
|---|---|
| Vollständige Tests, externe Validatoren verpflichtend | 1.254 Core- und 102 Integrationstests grün, keine Skips |
| Golden Master gegen Mustang 2.24.0 / CEN-Schematron / veraPDF | 15 Dateien, 0 Abweichungen; eingecheckte Sollfassungen unverändert |
| Build / Format / Diff | 0 Warnungen, 0 Fehler; Format und `git diff --check` sauber |
| Brechprobe: Rückfall auf 0.3.0 | `DieFreigegebeneProduktversionIst031` rot; zurückgenommen |
| Brechprobe: ProductCode von 0.3.0 wiederverwendet | `DieProductCodesDerVeröffentlichtenFassungenBleibenStabil` rot; zurückgenommen |
| Unbekannte Version 9.9.9 | `ValidateProductIdentity` bricht verständlich ab |
| Paketierungstests / Installer-Buildwächter | 13 und 4 Prüfungen bestanden |
| Zweiter Releasebau über vorhandenem Bestand | grün; absichtliche `ALTDATEI-PROBE.txt` entfernt, genau drei Dateien, ProductCode gleich |
| App-/MSI-/Lizenzprüfung im Releasebau | Version 0.3.1 überall, 15 Runtimepakete, beide Runtimepacks 10.0.16, 30 Lizenzdateien im MSI |
| Bekannte Schwachstellen in Paketen (`dotnet list package --vulnerable`) | keine Funde |

## Beobachtungen an Testbauten

Zwei Testbauten wurden am 24.12.2026 auf demselben Rechner per Installer im
Benutzerkontext eingespielt. Beide werden **nicht** veröffentlicht. Bedient hat
die Oberfläche ein KI-Agent im Auftrag des Auftraggebers.

| | Testbau 1 | Testbau 2 |
|---|---|---|
| Stand (jeweils mit Versionswechsel) | `cd12ce1` | `5cc6190` |
| MSI SHA-256 | `1af840d92ab0f738f022f347fd08a3d5406238b073c06038f8754894f743b88b` | `d4ca6f3cb1b856a3e81952ec43f04bc3de1745870955a9b23079ff7eb9048884` |
| Installationsweg | Upgrade von 0.3.0 | nach Deinstallation von Testbau 1 |

Testbau 1:

- Das Upgrade ersetzte 0.3.0 vollständig. Es gab danach einen Programmeintrag,
  Startmenü- und Desktopverknüpfung zeigten auf die neue Fassung, und die 22
  Benutzerdateien waren unverändert.
- Der Ablauf von Schritt 1 bis 5 mit der Testdatei aus Issue 21 lief durch,
  ebenso „E-Rechnung prüfen …“. „Über“ zeigte 0.3.1.
- Die erzeugte Datei bestand das CEN-Schematron, aber nicht veraPDF. Daraus
  entstand ER-031-PDF-01. Drei Anzeigefehler führten zu ER-031-UI-01.

Testbau 2:

- Die Deinstallation entfernte den Programmordner und ließ alle Benutzerdateien
  unverändert. Auch nach der Neuinstallation waren sie bytegleich.
- Die Testdatei wurde erkannt; Schritt 2 zeigt die Summen deutsch.
- Eine E-Rechnung wurde mit diesem Bau **nicht** erzeugt. Die Korrektur aus
  ER-031-PDF-01 ist durch automatische Tests und eine örtliche Gegenprüfung der
  Testdatei außerhalb der installierten Anwendung belegt.

## Endgültiges Paket

Das Paket entsteht einmal mit `build/Build-Release.ps1` aus dem sauberen,
gemergten Stand von `main`. Damit nennt die InformationalVersion genau den
Commit, auf den der Tag zeigt. Abgenommen und veröffentlicht wird derselbe
Dateisatz; nach einer Änderung beginnt die Abnahme neu.

| Angabe | Wert |
|---|---|
| Commit auf `main` / Tag `v0.3.1` | offen |
| Main-CI und CodeQL | offen |
| Bauort (lokal oder CI-Lauf) | offen |
| MSI Größe / SHA-256 | offen |
| ZIP Größe / SHA-256 | offen |
| `SHA256SUMS.txt` gegen MSI und ZIP geprüft | offen |
| Windows-Version, Datum, Tester | offen |

## Windows-Abnahme des endgültigen Pakets

Vorher die Testfassung 0.3.1 deinstallieren. Sie hat denselben ProductCode, das
endgültige MSI lässt sich deshalb nicht darüber installieren. Für das Upgrade
danach zuerst 0.3.0 installieren und die Benutzerdaten sichern.

| Fall | Sollresultat | Ergebnis |
|---|---|---|
| Upgrade 0.3.0 → 0.3.1 im Benutzerkontext | ein Programmeintrag, keine doppelten Verknüpfungen, Firmendaten und Einstellungen erhalten | offen |
| Start und „Über“ | Version 0.3.1 | offen |
| Portable ZIP | startet ohne Installation, „Über“ zeigt 0.3.1 | offen |
| Testdatei aus Issue 21 | Rechnungsnummer 4007, Datum 26.11.2026, Käufer mit Anschrift, zwei Positionen, Brutto 624,75 | offen |
| E-Rechnung daraus erzeugen | Mustang meldet PDF und XML gültig; Original unverändert | offen |
| Eigene, früher gut erkannte Rechnung | Ergebnis wie gewohnt | offen |
| „E-Rechnung prüfen …“ | Kerndaten und Befunde erscheinen, Zahlen deutsch, Datei unverändert | offen |
| E-Mail-Entwurf | öffnet sich mit Anhang und richtigem Betreff; nichts wird verschickt | offen |
| Anzeige bei kleinster Fenstergröße | Hinweise brechen um, nichts abgeschnitten | offen |
| Einstellungen | Firmendaten wie vor dem Upgrade | offen |

Installerregeln, Reparatur, Downgrade und Installation für alle Benutzer sind
gegenüber 0.3.0 unverändert. Ob sie erneut praktisch geprüft werden, entscheidet
der Auftraggeber; ohne Prüfung bleibt das hier als nicht geprüft vermerkt. Die
[Release-Checkliste](RELEASE-CHECKLIST.md) gilt weiter.

## Freigaben

- Diff-Review und Integration in `main`: offen
- Windows-Abnahme des endgültigen Pakets: offen
- Veröffentlichung mit Tag und GitHub Release: offen

Nach der Veröffentlichung: README, `PROJECT.md` und `DECISIONS.md` auf 0.3.1
stellen, dieses Protokoll abschließen und in Issue 21 Bescheid geben.
