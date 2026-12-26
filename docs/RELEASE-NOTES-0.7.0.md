# BorstWerk E-Rechnung 0.7.0 – Release Notes

Sie bekommen selbst E-Rechnungen? Ab dieser Version zeigt die Anwendung sie so an, wie man
Rechnungen kennt. Beim Ausstellen tippen Sie weniger, weil sie sich auf Wunsch Angaben zu Ihren
Käufern merkt.

## Neu gegenüber 0.6.0

- **E-Rechnung ansehen** (bisher „E-Rechnung prüfen“)
  - Beteiligte, Positionen, Rabatte, Steuer, Summen und Zahlung auf einer lesbaren Seite
  - für ZUGFeRD-/Factur-X-PDFs und einzelne XML-Dateien, jetzt auch in der XML-Sprache UBL
  - Angaben ohne eigenen Platz werden unten mit ihrer Stelle in der Datei genannt
  - die Datei lässt sich auch in das Fenster ziehen
  - lässt sich eine Datei nicht lesen, steht der Grund sofort da

- **Käufer merken**
  - auf Wunsch merkt sich die Anwendung Land, USt-IdNr., E-Mail-Adresse, Ihre Lieferantennummer
    und die Leitweg-ID eines Käufers und füllt sie bei der nächsten Rechnung aus
  - das geschieht nur, wenn Sie es ankreuzen; gespeichert wird geschützt und nur auf Ihrem Rechner
  - steht in der PDF etwas anderes, gilt die PDF, und die Anwendung weist darauf hin
  - gemerkte Käufer lassen sich in den Einstellungen einzeln oder alle löschen

- **Lieferungen in andere EU-Staaten**
  - steuerfreie innergemeinschaftliche Lieferungen als ZUGFeRD-PDF oder XRechnung ausgeben
  - das Lieferland tragen Sie in einem eigenen Feld ein; fehlende Pflichtangaben werden genannt

- **Erkennung aus der PDF**
  - Kontaktdaten in einer Spalte neben der Tabelle stören meist nicht mehr

- **Warnungen vor dem Erzeugen**
  - Schritt 3 zeigt alle Warnungen, bevor die Datei entsteht. Bisher standen sie erst neben der
    fertigen Datei, und Schritt 3 meldete, alles sei stimmig

## Grenzen

- „E-Rechnung ansehen“ zeigt, was in der Datei steht. Ob die Rechnung stimmt oder gültig ist, wird
  dabei nicht geprüft. Drucken und Anlagen öffnen geht nicht.
- Bei einer PDF kann die sichtbare Seite von den eingebetteten Rechnungsdaten abweichen.
- Ein Käufer wird nur mit genau gleichem Namen und gleicher Postleitzahl wiedererkannt.
- Ob eine Lieferung in einen anderen EU-Staat steuerfrei ist, prüft die Anwendung nicht. Die
  Positionen solcher Rechnungen tragen Sie von Hand ein: Tabellen mit 0 % Steuer werden nicht
  gelesen.
- Geprüft wurde mit nachgebauten Rechnungen. Wird Ihre nicht richtig gelesen, hilft eine
  Meldung über „Problem melden“.

Alle übrigen Grenzen aus 0.6.0 gelten weiter: kein OCR und kein automatischer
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
