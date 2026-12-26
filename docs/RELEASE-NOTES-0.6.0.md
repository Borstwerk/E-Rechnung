# BorstWerk E-Rechnung 0.6.0 – Release Notes

Erkennt die Anwendung die Tabelle Ihrer Rechnung nicht, zeigen Sie ihr einmal, welche
Spalte was ist. Bei der nächsten Rechnung mit denselben Überschriften klappt es dann von
allein.

## Neu gegenüber 0.5.0

- **Spalten zuordnen**
  - kennt die Anwendung die Überschriften nicht, führt in Schritt 2 „Spalten zuordnen“ weiter
  - Sie wählen die Zeile mit den Überschriften und sagen, was darunter steht; die Anwendung
    rechnet nach und zeigt die gelesenen Positionen
  - auf Wunsch merkt sie sich den Aufbau; gespeichert werden nur Überschriften, Zuordnung und
    Datum, und zwar nur auf Ihrem Rechner
  - gemerkte Aufbauten lassen sich in den Einstellungen löschen

- **Mehrere PDFs nacheinander**
  - mehrere PDFs auf einmal auswählen oder hereinziehen; eine Liste zeigt, was fertig,
    übersprungen oder noch offen ist
  - jede Rechnung prüfen und bestätigen Sie weiterhin einzeln

- **Erkennung aus der PDF**
  - Tabellenköpfe über drei Zeilen und Überschriften, die mittig neben zweizeiligen stehen
  - Rechnungen auf Briefpapier: senkrechter Text am Rand, doppelt gedruckte Buchstaben und ein
    Absender in zwei Zeilen über der Anschrift stören nicht mehr
  - der Empfänger auch dann, wenn die Überschrift nur „Rechnung“ heißt und über der Anschrift
    eine Absenderzeile steht

- **Hinweis auf neue Versionen**
  - ist Ihre Version älter als 90 Tage, erinnert eine Zeile unter der Kopfzeile daran,
    nachzusehen; das lässt sich abschalten
  - die Anwendung geht dafür nicht ins Internet

- **Kleine Bildschirme**
  - auf Laptops mit vergrößerter Anzeige ragen die Fenster nicht mehr über den Bildschirm hinaus

- **Unter der Haube**
  - mehrere Programmbibliotheken sind aktualisiert
  - die Prüfsummen lassen sich auch unter Linux mit `sha256sum -c` prüfen

**Behobener Fehler:** Wer nach dem Bestätigen in Schritt 3 eine andere PDF in das Fenster zog,
konnte aus der neuen PDF eine E-Rechnung mit den Angaben der alten erzeugen. Betroffen ist auch
0.5.0. Haben Sie das so gemacht, vergleichen Sie bitte PDF und Rechnungsdaten.

## Grenzen

- „Spalten zuordnen“ hilft nur bei Tabellen mit Überschriften, deren Rechnungssumme sicher
  erkannt wurde. Bezeichnung und Menge müssen links vom Einzelpreis stehen.
- Vertauschen Sie beim Zuordnen Menge und Einzelpreis, fällt das beim Rechnen nicht auf.
  Vergleichen Sie die Vorschau mit Ihrer PDF.
- Ändert sich eine Überschrift, ordnen Sie einmal neu zu. Höchstens 20 Aufbauten lassen sich
  merken.
- Die Liste mehrerer PDFs wird nicht gespeichert. Nach dem Schließen ist sie weg.
- Geprüft wurde mit nachgebauten Rechnungen. Wird Ihre nicht richtig gelesen, hilft eine
  Meldung über „Problem melden“.

Alle übrigen Grenzen aus 0.5.0 gelten weiter: kein OCR und kein automatischer
E-Mail-Versand. Die Original-PDF wird nur gelesen und nie verändert. Einzelheiten
stehen in
[`KNOWN-LIMITATIONS.md`](https://github.com/Borstwerk/E-Rechnung/blob/main/docs/KNOWN-LIMITATIONS.md).

## Installation

- **`BorstWerk-E-Rechnung-Setup.msi`** – empfohlen. Aktualisiert eine
  vorhandene Version; Firmendaten und Einstellungen bleiben erhalten.
- **`BorstWerk-E-Rechnung-portable-win-x64.zip`** – ohne Installation verwendbar.
- **`SHA256SUMS.txt`** – Prüfsummen der beiden Dateien.

Für Windows 10 und Windows 11 (64 Bit). .NET oder Java müssen nicht installiert
sein. Die Anwendung ist nicht mit einem Code-Signing-Zertifikat signiert.
Windows kann deshalb beim Download oder ersten Start auf einen unbekannten
Herausgeber hinweisen.
