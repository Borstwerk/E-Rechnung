# BorstWerk E-Rechnung 0.4.1 – Release Notes

Version 0.4.1 übernimmt mehr Angaben aus der PDF und macht das Melden von Problemen
einfacher.

## Neu gegenüber 0.4.0

- **Genaue Einzelpreise aus der PDF**
  - Preise mit drei oder vier Nachkommastellen, etwa 0,335 €, werden gelesen
  - bisher wurde die ganze Tabelle verworfen

- **Tabellenköpfe über zwei Zeilen**
  - „Einzel-“ über „preis“ oder „Einzelpreis“ über „netto“ wird verstanden
  - das gilt auch für Tabellen über mehrere Seiten

- **Zahlungsziel in Tagen**
  - aus „Zahlbar innerhalb von 14 Tagen“ oder „14Tg/3%/30“ entsteht ein
    Fälligkeitsdatum
  - gezählt wird bis zur Zahlung ohne Abzug, nie bis zum Ende der Skontofrist
  - der Text kommt in die Zahlungsbedingungen, das Datum ist mit „bitte prüfen“
    gekennzeichnet

- **„Problem melden“**
  - zu finden in Schritt 2, unter „Über …“ und nach einer Störung
  - zeigt einen fertigen Text mit Programmversion und dem, was erkannt wurde, aber
    ohne Werte aus der Rechnung
  - bei einer verworfenen Tabelle steht der Grund dabei
  - die Anwendung sendet nichts; Sie kopieren den Text und fügen ihn selbst auf
    GitHub ein

## Grenzen

- Tabellenköpfe über drei Zeilen werden weiterhin nicht gelesen.
- Unklare Zahlungsziele wie „nach Erhalt“ oder „sofort“ und zwei verschiedene
  Fristen ergeben kein Datum.
- Zum Melden brauchen Sie ein GitHub-Konto. Meldungen sind öffentlich; bitte keine
  echten Rechnungen anhängen.

Alle übrigen Grenzen aus 0.4.0 gelten weiter: kein OCR und kein automatischer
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
