# BorstWerk E-Rechnung – Anforderungen Version 0.3.1

## Status

**In Entwicklung – nicht veröffentlicht**

Diese Datei sammelt die Anforderungen für die nächste Fassung nach 0.3.0. Die
Versionsnummer steht mit ER-031-REL-01 fest; Windows-Abnahme und
Veröffentlichung sind eigene Schritte mit eigener Freigabe. Produktgrenzen und
allgemeine Qualitätsanforderungen gelten unverändert aus
[`REQUIREMENTS-0.3.0.md`](REQUIREMENTS-0.3.0.md).

## ER-031-DET-01 – Rechnungen im Aufbau älterer Lexware-Vorlagen erkennen

**Status:** Umgesetzt, Review und Windows-Abnahme offen

### Problem / Grund

Eine Rückmeldung zu 0.3.0
([Issue 21](https://github.com/Borstwerk/E-Rechnung/issues/21)) zeigt eine
gewöhnliche Lexware-Rechnung, bei der Positionen, Käufer und Rechnungsdatum
leer blieben. Alle Angaben stehen als Text in der Datei. Die Ursachen sind
einzeln nachgewiesen:

- Die Beschreibungsspalte heißt „Text“, die Menge steht vor ihr, und unter den
  Betragsspalten steht eine zweite Kopfzeile „EUR“. Jede dieser drei
  Abweichungen verwirft die Tabelle.
- Das Anschriftfeld enthält „Firma“, den Firmennamen und „Frau …“ in drei
  Zeilen. Drei mögliche Namen gelten als mehrdeutig.
- Das Rechnungsdatum ist nur mit „Datum:“ beschriftet.

### Anforderung

Diese Formen werden zusätzlich verstanden. Sämtliche bestehenden Prüfungen –
Spaltenzuordnung, Einheiten, Zeilenprobe, Steuersatz und Dokumentsummen –
bleiben unverändert.

### Akzeptanzkriterien

- „Text“ gilt als Beschreibungsspalte; ähnliche Wörter wie „Artikeltext“
  bleiben unbekannt.
- Die Menge darf vor der Beschreibung stehen. Eine Einheitsspalte liegt dann
  zwischen beiden, Position und Artikelnummer stehen davor.
- Eine einzige Währungszeile unmittelbar unter dem Kopf ist zulässig, wenn sie
  ausschließlich „EUR“ oder „€“ in Betragsspalten enthält. Alles andere
  verwirft die Tabelle.
- Eine Zeile, die nur aus einer Anrede besteht („Firma“, „Frau“, „Herrn“), ist
  nie der Käufername.
- Im unbeschrifteten Anschriftfeld dürfen auf **einen** Firmennamen
  Ansprechpersonen folgen. Steht die Person zuerst, wird keine weitere Zeile
  zur Firma.
- Ein alleinstehendes „Datum:“ füllt das Rechnungsdatum mit mittlerer
  Sicherheit, sofern kein ausdrückliches Rechnungsdatum vorliegt. Zwei
  verschiedene Daten oder ein „Datum“ direkt unter Bestellung, Auftrag,
  Lieferschein, Vertrag oder Angebot lassen das Feld leer.

### Nicht Bestandteil

- Der Verkäufer, wenn er nicht als Text in der PDF steht. Er kommt aus der
  gespeicherten Firmenvorlage.
- Zahlungsbedingungen in Kurzform wie „14Tg/3%/30“. Daraus wird kein
  Fälligkeitsdatum abgeleitet.
- Weitere Lexware-Vorlagen mit anderen Spalten, etwa Rabatt.

### Nachweis

- `OfficeInvoiceDetectionTests` prüfen Positiv- und Gegenfälle über
  `PdfTextExtractor` und `InvoiceDataDetector` an einer synthetischen Seite.
- Brechproben: Jede der neuen Schutzbedingungen wurde einzeln entfernt; jedes
  Mal wurde mindestens ein Test rot.
- Die eingereichte Datei wurde örtlich gegengeprüft und liegt nicht im
  Repository.

## ER-031-PDF-01 – Fehlerhafte Zeichenlisten von Schriften nicht übernehmen

**Status:** Umgesetzt, Review und Windows-Abnahme offen

### Problem / Grund

Beim Windows-Test von 0.3.1 bestand eine erzeugte E-Rechnung die Prüfung mit
veraPDF nicht (ISO 19005-3, Abschnitt 6.2.11.4.2). Die Ausgangsdatei stammt aus
Ghostscript und enthält zu zwei Schriften eine unvollständige Zeichenliste
`/CIDSet`. Die Anwendung übernahm sie, meldete „Fertig“ und kennzeichnete die
Datei als PDF/A-3b. Die Rechnungsdaten waren gültig. Der betroffene Code ist
seit 0.3.0 unverändert.

Die automatischen Prüfungen fanden das nicht, weil keine Testdatei eine
eingebettete Schrift enthielt.

### Anforderung

Auf dem direkten Weg entfällt `/CIDSet` aus allen Schriftbeschreibungen. Die
Angabe ist in PDF/A-3 freiwillig.

### Akzeptanzkriterien

- Eine Ausgangsdatei mit unvollständiger Zeichenliste ergibt eine Datei, die
  veraPDF und das CEN-Schematron bestehen.
- Das gilt auch, wenn die Schriftbeschreibung kein eigenes Objekt ist.
- Schriftprogramm, Text und Darstellung bleiben erhalten.
- Die Ausgangsdatei bleibt byteweise unverändert.

### Nicht Bestandteil

- Eine vollständige PDF/A-Prüfung in der Anwendung. Andere Normverstöße einer
  Ausgangsdatei bleiben möglich, siehe
  [`KNOWN-LIMITATIONS.md`](KNOWN-LIMITATIONS.md).

### Nachweis

- `PdfAPipelineTests` und `EndToEndConformanceTests` mit der synthetischen
  Schrift aus `EmbeddedFontPdf`. Vor der Änderung waren die neuen Tests rot.
- Brechprobe: Ohne die Suche in verschachtelten Objekten wird der Test mit
  eingebetteter Schriftbeschreibung rot.
- Die auslösende Datei wurde örtlich gegengeprüft: Ergebnis gültig, bei 200 dpi
  pixelgleich mit dem Original.

## ER-031-UI-01 – Texte und Zahlen vollständig und deutsch anzeigen

**Status:** Umgesetzt, Review und Windows-Abnahme offen

### Problem / Grund

Beim Windows-Test von 0.3.1 fielen drei Anzeigefehler auf:

- Summen in Schritt 2 und Dateigrößen im Prüffenster standen in englischer
  Schreibweise da („525.00“, „60,697 Bytes“). Bindungen mit Zahlenformat
  richten sich nach der Sprache des Fensters, und die war nicht gesetzt.
- Lange Hinweise liefen rechts aus dem Fenster. Sie standen in waagerechten
  Anordnungen, in denen Text nie umbricht. Das betraf acht Stellen, darunter
  die Fehlermeldung des Hauptfensters.
- „Verwendete Prüfwerkzeuge“ in Schritt 5 stand ohne Inhalt da.

### Akzeptanzkriterien

- Jedes Fenster zeigt Zahlen in deutscher Schreibweise.
- Hinweise, Meldungen und Befunde brechen am Fensterrand um, auch bei der
  kleinsten Fensterbreite.
- Ist kein Prüfwerkzeug eingerichtet, steht das in Schritt 5 ausdrücklich da,
  mit demselben Wortlaut wie im Prüfbericht.

### Nachweis

- `DisplayTextTests` prüfen Sprache und Umbruch in allen XAML-Dateien.
- `ValidatorDisplayFormatterTests` prüfen die Angaben zu den Prüfwerkzeugen.
- Die Fenster wurden mit einer Rechnung gerendert und angesehen, auch bei
  kleinster Breite.

## ER-031-REL-01 – Version 0.3.1 festlegen und Veröffentlichung vorbereiten

**Status:** Vorbereitet, Review, Windows-Abnahme und Freigabe offen

### Problem / Grund

Die Korrekturen und das Sicherheitsupdate erreichen Anwender nur mit einer neuen
Fassung. Sie braucht eine eigene Versionsnummer und einen eigenen festen
ProductCode, damit das Upgrade von 0.3.0 funktioniert.

### Akzeptanzkriterien

- `VersionPrefix` ist `0.3.1` und bleibt die einzige Versionsquelle.
- 0.3.1 hat genau einen festen, neuen ProductCode. Die Codes von 0.1.0 bis 0.3.0
  und der UpgradeCode bleiben unverändert.
- Eine Version ohne ProductCode bricht den Installerbau ab.
- Das veröffentlichte Paket entsteht aus dem gemergten, sauberen Stand von
  `main`. Abgenommen und veröffentlicht wird derselbe Dateisatz.
- Tag, GitHub Release und die Umstellung der README auf 0.3.1 brauchen eine
  eigene Freigabe. Vorher zeigen die Downloadlinks weiter auf 0.3.0.

### Nicht Bestandteil

- Änderungen an Installerregeln, Buildskripten oder CI sowie Code Signing.

### Nachweis

- `VersioningTests` und `InstallerScopeTests`, Brechproben gegen
  Versionsrückfall und wiederverwendeten ProductCode.
- [`ACCEPTANCE-0.3.1-WINDOWS.md`](ACCEPTANCE-0.3.1-WINDOWS.md) mit Vorprüfungen
  und offener Windows-Abnahme, [`RELEASE-NOTES-0.3.1.md`](RELEASE-NOTES-0.3.1.md)
  als Entwurf.
