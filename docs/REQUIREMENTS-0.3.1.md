# BorstWerk E-Rechnung – Anforderungen Version 0.3.1

## Status

**In Entwicklung – nicht veröffentlicht**

Diese Datei sammelt die Anforderungen für die nächste Fassung nach 0.3.0. Die
Versionsnummer ist vorläufig; Versionswechsel, Windows-Abnahme und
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
