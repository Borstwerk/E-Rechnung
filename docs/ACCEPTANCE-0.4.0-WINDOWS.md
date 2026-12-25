# Windows- und Release-Abnahme 0.4.0

**Status: Endgültiges Paket geprüft und am 25.12.2026 veröffentlicht**

Bezug: ER-040-REL-01. Abgenommen und veröffentlicht wird derselbe Dateisatz aus
dem gemergten Stand von `main`.

## Vorbereitungsstand

| Angabe | Wert |
|---|---|
| Ausgangs-main | `f580b17` |
| Branch | `feature/xrechnung-040` |
| Produktversion | `0.4.0` |
| Fester ProductCode | `{838ADBB1-927C-4E0E-A31D-A140DCAE5F3E}` |
| Unveränderter UpgradeCode | `{7F3C1D92-4B6A-4D21-9D0E-2A5C8B1E7F40}` |

## Automatisierte Vorprüfungen

Ausgeführt am 25.12.2026 unter Windows 11.

| Prüfung | Ergebnis |
|---|---|
| Version und ProductCode vor der Änderung | beide Tests rot, danach grün |
| Core-Tests | 1.794 grün, keine übersprungen |
| Integrationstests mit `REQUIRE_EXTERNAL_VALIDATORS=1` | 141 grün, keine übersprungen; ausgeführt unmittelbar vor der Versionsänderung |
| KoSIT-Validator 1.6.3, Regeln vom 31.08.2026 | nimmt alle Szenarien an, lehnt zwölf unvollständige Dateien wie erwartet ab |
| Golden Master mit Mustang 2.24.0 | 15 Dateien, keine Abweichung |
| Brechproben | 15, jede macht Tests rot |
| Messung | bisherige Beispielrechnungen unverändert |
| `dotnet format --verify-no-changes` | ohne Befund |
| `build/Test-ReleasePackaging.ps1` | 13 grün |
| `build/test-installer-build-guard.sh` | 4 grün |
| Pakete mit bekannten Schwachstellen | keine gemeldet |

Am Entwicklungsstand in der laufenden Anwendung geprüft: Leitweg-ID aus einer
Word-Rechnung, Wechsel auf XRechnung, Meldungen mit „Zum Feld“, fertige Datei (von
KoSIT angenommen), Prüffenster und signierte PDF als XRechnung.

Der erste CI-Lauf des Pull Requests schlug unter Windows fehl, weil dem Agenten
`unzip` für die Prüfregeln fehlte. `build/fetch-validators.sh` nutzt dort jetzt das
mit Windows gelieferte `tar`. Die Anwendung war nicht betroffen.

## Endgültiges Paket

Einmal mit `build/Build-Release.ps1` aus dem sauberen, gemergten Stand von
`main` gebaut. Abgenommen und veröffentlicht wurde derselbe Dateisatz.

| Angabe | Wert |
|---|---|
| Commit auf `main` | `572ba4f010d991219b90c8ee217ec0a9261514f5` |
| Tag `v0.4.0` | zeigt auf diesen Commit |
| Main-CI | [Run 51800816340](https://github.com/Borstwerk/E-Rechnung/actions/runs/51800816340), erfolgreich |
| CodeQL | [Run 51800817984](https://github.com/Borstwerk/E-Rechnung/actions/runs/51800817984), erfolgreich |
| InformationalVersion | `0.4.0+572ba4f010d991219b90c8ee217ec0a9261514f5` |
| PackageCode | `{F5FDE03F-BF72-4186-A0E6-366C0FBC35A2}` |
| MSI Größe / SHA-256 | 88.451.428 Bytes / `5ade4fcabfc66c3991852505df971fb4c02366ff865d09ef933c6b3fd8177ced` |
| ZIP Größe / SHA-256 | 107.882.961 Bytes / `54fa95ebf59a93838ffc438a119a3d41b1c069f3bd2c22c286531f52b22c7482` |
| `SHA256SUMS.txt` gegen MSI und ZIP geprüft | stimmt überein |
| Veröffentlichung | [BorstWerk E-Rechnung 0.4.0](https://github.com/Borstwerk/E-Rechnung/releases/tag/v0.4.0), 25.12.2026, 17:13:17 UTC |
| Öffentliche Downloads | alle drei Dateien heruntergeladen, bytegleich mit dem geprüften Satz |
| Windows-Version, Datum, Tester | Windows 11 Pro (10.0.26300), 25.12.2026, KI-Agent im Auftrag des Auftraggebers |

## Windows-Abnahme des endgültigen Pakets

Alle Installerfälle liefen als stiller Aufruf im Benutzerkontext. Die Oberfläche
wurde über die Windows-Automatisierungsschnittstelle bedient.

| Fall | Ergebnis |
|---|---|
| Upgrade 0.3.5 → 0.4.0 | bestanden, ausgehend vom veröffentlichten 0.3.5; ein Programmeintrag, zwei Verknüpfungen, Benutzerdateien bytegleich |
| Downgrade auf 0.3.5 | verhindert (Exitcode 1603), 0.4.0 bleibt |
| Reparatur | bestanden; eine gelöschte Programmdatei wurde wiederhergestellt |
| Deinstallation | bestanden; Eintrag, Verknüpfungen und Programm entfernt, Benutzerdateien bytegleich |
| Installation ohne Vorversion | bestanden |
| Portable ZIP | alle 319 Dateien bytegleich mit der Installation; selbst nicht gestartet |
| Leitweg-ID aus der PDF | bestanden; erkannt und Hinweis gezeigt, ZUGFeRD bleibt gewählt |
| Wechsel auf XRechnung | bestanden; erfasste Angaben bleiben erhalten |
| Fehlende Pflichtangaben | bestanden; Ansprechpartner und Telefon gemeldet, „Zum Feld“ setzt den Fokus |
| XRechnung erzeugen | bestanden; 200,00 netto, 238,00 brutto; KoSIT-Validator nimmt die Datei an |
| XRechnung im Prüffenster | bestanden; Profil XRECHNUNG 3.0 und Summen gelesen |
| Signierte PDF | bestanden; nur als XRechnung angeboten, ZUGFeRD nicht wählbar |
| „Neue Rechnung“ danach | bestanden; ZUGFeRD ist wieder vorausgewählt |
| Dieselbe Rechnung als ZUGFeRD-PDF | bestanden; laut Mustang 2.24.0 gültig, XML und PDF/A |
| Original-PDFs | bytegleich |

Von Hand ergänzt wurden Lieferantennummer, Land des Käufers, Ansprechpartner und
Telefon. Für die ZUGFeRD-Datei wurde die Rechnungsnummer geändert, damit beide
Ausgaben verschiedene Namen haben.

Nicht geprüft: Annahme durch eine echte Behörde, der E-Mail-Entwurf im
Mailprogramm, Einzelpreise mit mehr als zwei Nachkommastellen in der Oberfläche des
fertigen Pakets, Upgrade von älteren Fassungen als 0.3.5, Windows 10, Installation
für alle Benutzer und die sichtbaren Installerdialoge.

## Freigaben

- Integration in `main` und Veröffentlichung: am 25.12.2026 vom Auftraggeber beauftragt und vom KI-Agenten ausgeführt
- Windows-Abnahme des endgültigen Pakets: technische Prüfungen oben, ausgeführt vom KI-Agenten
