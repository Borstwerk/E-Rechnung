# BorstWerk E-Rechnung 0.7.2 – Release Notes

Eine kleine Pflegeversion: Der Download ist deutlich kleiner, und der E-Mail-Entwurf bricht bei
ungewöhnlichen Adressen nicht mehr ab.

## Neu gegenüber 0.7.1

- **Kleinerer Download**
  - das Setup hat rund 68 statt 89 MB, die portable Fassung rund 82 statt 109 MB
  - im Programmordner fallen rund 100 MB weg. Entfernt wurde nur, was die Anwendung nicht braucht

- **E-Mail-Entwurf**
  - Adressen mit Umlaut im Rechnernamen wie `kunde@köln.example` und mit Namen davor wie
    `Kunde <kunde@beispiel.example>` funktionieren jetzt
  - ist die Adresse unvollständig oder stehen mehrere da, sagt eine Meldung, was zu tun ist. Bisher
    erschien dann teils „unerwartete Störung“

- **Vorleseprogramme**
  - die Übersicht der erkannten Angaben, die Positionen, Rabatte, Anzahlungen und Begründungen heißen
    jetzt lesbar, zum Beispiel „1. Beratung“. Bisher wurden technische Namen genannt

- **Aktualisierte Bibliotheken** für die PDF-Vorschau und die E-Mail-Entwürfe

## Grenzen

- Ein E-Mail-Entwurf geht an genau einen Empfänger. Ob es die Adresse gibt, prüft die Anwendung nicht.
- Mit laufender Sprachausgabe wurde nicht getestet, nur über die Schnittstelle, die
  Vorleseprogramme nutzen.

Alle übrigen Grenzen aus 0.7.1 gelten weiter: kein OCR und kein automatischer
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
