# BorstWerk E-Rechnung 0.3.1 – Release Notes

**Entwurf – nicht veröffentlicht.** Endgültiger Paketbau, Windows-Abnahme und
Veröffentlichungsfreigabe stehen noch aus.

Version 0.3.1 erkennt Rechnungen aus älteren Lexware-Vorlagen besser, behebt
einen Fehler in erzeugten PDF/A-Dateien und bringt ein Sicherheitsupdate mit.
Neue Funktionen kommen nicht hinzu.

## Neu gegenüber 0.3.0

- **Rechnungen im Lexware-Aufbau werden erkannt**
  - Positionen auch dann, wenn die Beschreibungsspalte „Text“ heißt, die Menge
    davor steht und unter den Preisen eine Zeile „EUR“ folgt
  - der Käufer, wenn „Firma“, Firmenname und Ansprechperson untereinander stehen
  - das Rechnungsdatum, wenn es nur mit „Datum:“ beschriftet ist
  - Danke für die Rückmeldung mit Testdatei in
    [Issue 21](https://github.com/Borstwerk/E-Rechnung/issues/21)

- **Gültiges PDF/A auch bei fehlerhaften Zeichenlisten**
  - manche PDF-Drucker schreiben zu eingebetteten Schriften eine unvollständige
    Zeichenliste; bisher wurde sie übernommen, und das Ergebnis war kein
    gültiges PDF/A-3
  - die freiwillige Liste entfällt jetzt; Schrift, Text und Aussehen bleiben gleich

- **Anzeige verbessert**
  - Summen und Dateigrößen stehen durchgehend in deutscher Schreibweise da
  - lange Hinweise brechen um und laufen nicht mehr aus dem Fenster
  - Schritt 5 sagt ausdrücklich, wenn kein externes Prüfwerkzeug eingerichtet ist

- **Sicherheitsupdate**
  - die mitgelieferte .NET-Laufzeit steigt von 10.0.11 auf 10.0.16 und schließt
    bekannte Lücken in einer Kryptografie-Komponente
    ([GHSA-846f-f764-76mx](https://github.com/advisories/GHSA-846f-f764-76mx),
    [GHSA-2fmv-rv2c-59x7](https://github.com/advisories/GHSA-2fmv-rv2c-59x7))
  - im Code der Anwendung wurde keine Stelle gefunden, die davon betroffen wäre

## Gut zu wissen

Der Fehler mit den Zeichenlisten betraf nur die PDF-Hülle, nicht die
eingebetteten Rechnungsdaten. Ob eine früher erzeugte Datei betroffen ist, hängt
vom Programm ab, das die ursprüngliche PDF geschrieben hat. Verlangt ein
Empfänger strikt gültiges PDF/A, erzeugen Sie die Datei mit 0.3.1 aus der
ursprünglichen PDF neu.

## Grenzen

- Der Verkäufer wird nur erkannt, wenn er als Text in der PDF steht. Sonst kommt
  er aus den gespeicherten Firmendaten.
- Aus Kurzformen wie „14Tg/3%/30“ entsteht kein Fälligkeitsdatum.
- Weitere Lexware-Vorlagen, etwa mit Rabattspalte, sind nicht abgedeckt.
- Die Anwendung prüft PDF/A nur strukturell. Andere Normverstöße einer
  Ausgangsdatei kann sie übersehen.

Alle übrigen Grenzen aus 0.3.0 gelten weiter: kein OCR, keine über Seiten
fortgesetzten Positionstabellen, keine Erzeugung von XRechnung, kein
automatischer E-Mail-Versand. Die Original-PDF wird nur gelesen und nie
verändert. Einzelheiten stehen in
[`KNOWN-LIMITATIONS.md`](https://github.com/Borstwerk/E-Rechnung/blob/main/docs/KNOWN-LIMITATIONS.md).

## Installation

- **`BorstWerk-E-Rechnung-Setup.msi`** – empfohlen. Aktualisiert eine
  vorhandene Version 0.3.0; Firmendaten und Einstellungen bleiben erhalten.
- **`BorstWerk-E-Rechnung-portable-win-x64.zip`** – ohne Installation verwendbar.
- **`SHA256SUMS.txt`** – Prüfsummen der beiden Dateien.

Für Windows 10 und Windows 11 (64 Bit). .NET oder Java müssen nicht installiert
sein. Die Anwendung ist nicht mit einem Code-Signing-Zertifikat signiert.
Windows kann deshalb beim Download oder ersten Start auf einen unbekannten
Herausgeber hinweisen.
