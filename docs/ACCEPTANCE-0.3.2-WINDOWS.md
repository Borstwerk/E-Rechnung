# Windows- und Release-Abnahme 0.3.2

**Status: Vorbereitet – Version 0.3.2 ist nicht veröffentlicht**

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

Offen. Das Paket entsteht mit `build/Build-Release.ps1` aus dem sauberen,
gemergten Stand von `main`. Abgenommen und veröffentlicht wird derselbe
Dateisatz.

## Freigaben

- Integration in `main`: offen
- Windows-Abnahme des endgültigen Pakets: offen
- Veröffentlichung mit Tag und GitHub Release: offen
