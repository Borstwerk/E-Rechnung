# BorstWerk E-Rechnung – Anforderungen Version 0.7.2

**Freigegeben am 27.12.2026: MAIL-01 und DEP-01. Freigegeben am 28.12.2026: PKG-01, SR-01, CI-01 und die
Veröffentlichung. Alle Punkte sind auf `main`.**

**Ziel:** Einen Fehler beim E-Mail-Entwurf beheben, die verwendeten Pakete auf den neuesten Stand
bringen, den Download verkleinern und ältere Listen für Vorleseprogramme lesbar machen.

| Anforderung | Nutzen | Aufwand |
|---|---|---|
| ER-072-MAIL-01 – Empfängeradresse prüfen statt abbrechen | mittel | klein |
| ER-072-DEP-01 – Neue Hauptversionen von PDFtoImage, MimeKit und xunit | Wartung | mittel |
| ER-072-PKG-01 – Fremde Fehlersuchdatei nicht ausliefern | mittel | klein |
| ER-072-SR-01 – Ältere Listen für Vorleseprogramme | mittel | klein |
| ER-072-CI-01 – Prüfprogramme in der CI zwischenspeichern | Wartung | klein |
| ER-072-REL-01 – Version 0.7.2 veröffentlichen | Abschluss | klein |

Alle Punkte sind unabhängig voneinander. Ihr Stand steht jeweils im eigenen Abschnitt. Für Branches
und Nachweise gelten die Regeln aus
[`REQUIREMENTS-0.6.0.md`](REQUIREMENTS-0.6.0.md#so-wird-damit-gearbeitet), mit `er-072` im
Branchnamen.

## ER-072-MAIL-01 – Empfängeradresse prüfen statt abbrechen

**Stand:** umgesetzt und getestet, noch nicht veröffentlicht

**Problem:** Bei manchen Eingaben im Feld „Empfänger“ bricht der E-Mail-Entwurf mit „Es ist eine
unerwartete Störung aufgetreten“ ab, zum Beispiel bei `kunde@köln.example`,
`Kunde <kunde@beispiel.example>` oder `kunde@`. Ein bloßes `kunde` wird ungeprüft übernommen. Die
fertige Rechnung ist davon nicht betroffen.

**Ursache:** `EmlDraftService.BuildMailtoUri` baut aus der Eingabe einen `mailto:`-Verweis und läuft vor
der Fehlerbehandlung. Lehnt `Uri` den Rechnernamen ab, fängt niemand die Ausnahme.

### Regeln

1. Angenommen wird genau eine Adresse, auch mit Namen davor wie `Kunde <kunde@beispiel.example>` und
   mit Leerzeichen am Rand.
2. Umlaute im Rechnernamen sind erlaubt. Im Entwurf und im `mailto:`-Verweis steht dann die
   Schreibweise, die Mailprogramme verstehen, etwa `xn--kln-sna.example`.
3. Ist die Adresse unvollständig, ungültig oder steht mehr als eine da, entsteht kein Entwurf. Eine
   Meldung nennt die Eingabe und sagt, was zu tun ist. Es öffnet sich dann auch kein Mailprogramm,
   damit der Anwender die Adresse gleich berichtigen kann.
4. Ohne Empfänger und bei einem Schreibfehler auf der Festplatte bleibt alles wie bisher, samt
   Rückfallweg über `mailto:`.
5. Für Adressen, die bisher funktionierten, bleibt der Entwurf gleich.

**Nicht Bestandteil:** mehrere Empfänger, eine Prüfung, ob es die Adresse gibt, und die E-Mail-Adresse
des Käufers in der Rechnung selbst.

### Nachweis

| Regel | Beleg |
|---|---|
| 1 und 2 gültige Adressen | `EmlDraftServiceTests.GültigeAdressenErgebenEinenEntwurf`, acht Schreibweisen |
| 3 ungültige Adressen | `UngültigeAdressenWerdenBenanntStattAbzubrechen`, neun Eingaben. Im Fenster am 27.12.2026 mit `kunde@` und `kunde@beispiel .example`: 0.7.1 bricht laut Protokoll mit `UriFormatException` ab, die neue Fassung zeigt die Meldung und öffnet nichts |
| 3 Meldung ist zu sehen | sie steht jetzt über den Knöpfen. Vorher lag sie darunter und bei der Startgröße des Fensters außer Sicht |
| 4 und 5 | die bisherigen Tests der Klasse sind unverändert grün |

Nicht geprüft: das Öffnen eines Entwurfs mit Umlaut im Rechnernamen in einem echten Mailprogramm.

## ER-072-DEP-01 – Neue Hauptversionen von PDFtoImage, MimeKit und xunit

**Stand:** umgesetzt und getestet, noch nicht veröffentlicht

| Paket | jetzt | neu |
|---|---|---|
| PDFtoImage | 5.4.0 | 6.1.0 |
| MimeKit | 4.18.2 | `MimeKit.Core` 5.2.0 |
| xunit.v3 | 3.2.2 | 4.0.4 |
| xunit.runner.visualstudio | 3.1.5 | 4.0.2 |

**Anlass:** [Pull Request 51](https://github.com/Borstwerk/E-Rechnung/pull/51) von Dependabot hebt nur
die Nummern an. Lizenztexte und Testaufbau fehlen, deshalb ist er rot. Dieser Punkt ersetzt ihn.

### Regeln

1. Vorschau und sichtbare Kopie sehen aus wie bisher. Belegt wird das mit einem Bildvergleich zwischen
   alter und neuer Fassung.
2. E-Mail-Entwürfe bleiben gleich. Verwendet wird nur `MimeKit.Core`; `BouncyCastle.Cryptography`
   gehört dann nicht mehr zur Auslieferung.
3. Keine Fassung mit bekannter Sicherheitslücke. Ohne das große MimeKit-Paket zieht PDFsharp
   `System.Security.Cryptography.Pkcs` 8.0.1 herein; dafür kommt eine eigene Vorgabe hinzu.
4. Lizenztexte und Hinweise passen zu den ausgelieferten Fassungen. Die Texte zu PDFium stammen aus
   dem Release, dessen `pdfium.dll` bytegleich mit der im NuGet-Paket ist.
5. Es laufen dieselben Tests wie vorher, örtlich, in der CI und über `build/Test.ps1`. Fehlende externe
   Prüfwerkzeuge lassen die CI weiterhin scheitern. Anleitungen nennen die neuen Befehle.

**Nachweis:** alle Tests, Golden Master ohne Änderung, externe Prüfwerkzeuge, Bildvergleich,
Paketierungs- und Metadatentests am gebauten Paket.

### Ergebnis

| Regel | Beleg |
|---|---|
| 1 Bilder | 200 PDFs mit PDFtoImage 5.4.0 und 6.1.0 gerendert: 220 Seiten bei 110 dpi und 27 bei 300 dpi sind Punkt für Punkt gleich. Geladen war dabei nachweislich PDFium 160.0.8193, und eine Gegenprobe mit einem geänderten Punkt fiel auf |
| 2 E-Mail-Entwürfe | vier Entwürfe mit alter und neuer Fassung verglichen: gleich bis auf einen Betreff, der selbst wie eine Kodierung aussieht (`=?x?=`) und jetzt eindeutig geschrieben wird. BouncyCastle fehlt im Paket |
| 3 Sicherheitslücken | der Bau bricht bei bekannten Lücken ab und ist grün |
| 4 Lizenzen | 18 Texte zu PDFium aus Release `chromium/8193`, dessen `pdfium.dll` bytegleich mit der aus NuGet ist; neu sind Dragonbox, HarfBuzz und Highway, libtiff entfällt. `ThirdPartyNoticeTests` und `Test-InstallerMetadata.ps1` grün, sie lehnen BouncyCastle in den Hinweisen jetzt ab |
| 5 Tests | 2.655 Kern- und 167 Integrationstests mit verpflichtenden Prüfwerkzeugen grün, Golden Master unverändert. Filter und TRX-Bericht der Anleitungen einzeln ausprobiert |
| Paket | gebaut am 27.12.2026, 14 Paketierungstests grün. Die ZIP ist gut 2 MB kleiner. Drei Rechnungen mit der portablen Fassung im Fenster erzeugt, laut Mustang gültig |

Nicht geprüft: Installation dieses Pakets und das Öffnen eines Entwurfs in Outlook. Beides gehört zur
Abnahme von 0.7.2.

## ER-072-PKG-01 – Fremde Fehlersuchdatei nicht ausliefern

**Stand:** umgesetzt und getestet, noch nicht veröffentlicht

**Problem:** `libSkiaSharp.pdb` aus dem Paket SkiaSharp liegt im Programmordner. Sie ist rund 100 MB
groß und macht gut 20 MB des Downloads aus. Sie hilft nur beim Suchen von Fehlern in SkiaSharp selbst;
die Anwendung braucht sie nicht.

1. Im Paket liegen keine Fehlersuchdateien fremder Pakete, weder im MSI noch in der ZIP.
2. Auch `EInvoiceSender.deps.json` nennt sie nicht. Dort aufgeführte Dateien erwartet .NET beim Start.
3. Die eigenen Dateien `EInvoiceSender.pdb` und `EInvoiceSender.Core.pdb` bleiben.
4. Kommt mit einem Paket wieder eine solche Datei herein, bricht das Veröffentlichen mit einer Meldung
   ab.
5. Sonst ändert sich am Paketinhalt nichts. Vorschau und Erzeugung laufen mit dem gebauten Paket.

### Nachweis

| Regel | Beleg |
|---|---|
| 1 und 5 Paketinhalt | Paket am 28.12.2026 gebaut und mit dem vorigen verglichen: Es fehlt nur `libSkiaSharp.pdb`. MSI 67,8 statt 86,9 MB, ZIP 81,5 statt 106,7 MB |
| 2 Startliste | die gebaute `EInvoiceSender.deps.json` nennt keine `.pdb` mehr |
| 3 eigene Dateien | beide liegen im Paket |
| 4 Abbruch | `Publish.ps1` brach vor der Änderung am Projekt mit dem Namen der Datei ab |
| 5 Programm läuft | im Fenster eine Rechnung mit visueller Kopie erzeugt, laut Mustang gültig |

Nicht geprüft: Installation dieses MSI. Sie gehört zur Abnahme von 0.7.2.

## ER-072-SR-01 – Ältere Listen für Vorleseprogramme

**Stand:** umgesetzt und getestet, noch nicht veröffentlicht

**Problem:** Mehrere Listen nennen Vorleseprogrammen technische Namen statt des sichtbaren Textes, zum
Beispiel `DetectionNote { … }` in Schritt 1 oder den Klassennamen bei den Positionen in Schritt 2.
Ursache und Lösung wie bei ER-060-FIX-02 und ER-070-FIX-02.

1. Lesbar heißen die Zeilen der Erkennungsübersicht, der Positionen, der Rabatte und Zuschläge, der
   Anzahlungen, der Begründungen und des Fortschritts bei der Erzeugung.
2. Eine Position heißt wie in „Spalten zuordnen“, etwa „1. Papier“. Ändert der Anwender die
   Bezeichnung, ändert sich der Name mit.
3. Für alle anderen sieht das Fenster aus wie bisher.

**Nicht Bestandteil:** ein Test mit laufender Sprachausgabe.

### Nachweis

| Regel | Beleg |
|---|---|
| 1 lesbare Namen | `ScreenReaderListTests`, vorher rot. Im Fenster am 28.12.2026 über die Schnittstelle gelesen, die auch Vorleseprogramme nutzen: In Schritt 1 und 2 nannte 0.7.1 in jeder dieser Listen technische Namen, auch in den Zellen; danach keine mehr |
| 1 dieselbe PDF noch einmal | die Erkennungsübersicht bleibt vollständig lesbar |
| 2 Name folgt der Eingabe | `PositionGibtSichMitNummerUndBezeichnungAus` |
| 3 Aussehen | es ändern sich nur Namen, keine Ansicht |

Nicht geprüft: der Fortschritt bei der Erzeugung im Fenster. Er war zu schnell vorbei und ist nur durch
den Test belegt. Eine laufende Sprachausgabe wurde nicht benutzt.

## ER-072-CI-01 – Prüfprogramme in der CI zwischenspeichern

**Stand:** umgesetzt und getestet, auf `main`

**Problem:** Jeder CI-Lauf lädt Mustang und den KoSIT-Validator neu. Am 27.12.2026 lehnte der Server
den Download mit „429 – zu viele Anfragen“ ab. Die CI auf `main` war rot, ohne dass ein Test lief.

1. Die CI behält die geladenen Dateien, bis sich `build/fetch-validators.sh` ändert, dort stehen
   Fassungen und Prüfsummen. Windows und Linux teilen sich den Speicher.
2. Die Prüfsummen werden bei jedem Lauf geprüft, auch bei Dateien aus dem Zwischenspeicher.
3. Lehnt ein Server vorübergehend ab, versucht es das Skript mehrmals mit wachsender Pause.
4. Fehlt ein Prüfprogramm am Ende trotzdem, bleibt die CI rot.

### Nachweis

| Regel | Beleg |
|---|---|
| 1 Zwischenspeicher | CI vom 28.12.2026: Linux lädt und speichert 60 MB, der Windows-Job desselben Laufs nimmt die Dateien von dort und lädt nichts |
| 2 Prüfsummen | im selben Lauf auch für die gespeicherten Dateien bestätigt. Örtlich ein Zeichen an Mustang angehängt: Das Skript lehnt die Datei ab |
| 3 Wiederholung | örtlich gegen einen nachgestellten Server: erst 429, dann gekappte Verbindung, der dritte Versuch klappt |
| 4 CI bleibt rot | unverändert: Das Skript endet dann mit einem Fehler, und `REQUIRE_EXTERNAL_VALIDATORS` ist weiter gesetzt |

## ER-072-REL-01 – Version 0.7.2 veröffentlichen

**Stand:** vorbereitet, Abnahme des Pakets offen

Ablauf wie bei 0.7.1: Paket einmal aus dem gemergten Stand von `main` bauen, am Windows-Rechner
abnehmen, veröffentlichen, dann die README umstellen. Zur Abnahme gehören auch die Installation, die
bei PKG-01 und DEP-01 offen blieb, und die Vorschau mit den neuen Paketen.
