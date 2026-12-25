# BorstWerk E-Rechnung 0.4.0 – Release Notes

Version 0.4.0 erzeugt neben ZUGFeRD auch XRechnungen für Behörden.

## Neu gegenüber 0.3.5

- **XRechnung als zweites Ausgabeformat**
  - in Schritt 2 wählen Sie „ZUGFeRD-PDF“ oder „XRechnung (XML für Behörden)“
  - eine XRechnung ist eine reine XML-Datei ohne sichtbare Rechnung
  - ZUGFeRD bleibt vorausgewählt

- **Pflichtangaben für Behörden**
  - neue Felder für Ansprechpartner und Telefon, auch in der Firmenvorlage
  - die Prüfziffer der Leitweg-ID wird geprüft
  - „Zum Feld“ führt von einer Meldung direkt zur fehlenden Angabe

- **Leitweg-ID aus der PDF**
  - gelesen wird sie nur hinter ihrer Beschriftung und mit richtiger Prüfziffer
  - die Anwendung weist dann auf XRechnung hin, schaltet aber nicht selbst um

- **PDFs, die sich nicht einbetten lassen**
  - fehlen nur die Schriften oder ist die PDF signiert, genügt sie trotzdem als
    Vorlage für eine XRechnung

- **XRechnung prüfen und weitergeben**
  - „E-Rechnung prüfen …“ öffnet auch einzelne XML-Rechnungen
  - der E-Mail-Entwurf enthält nur die XML-Datei

## Geändert

- **Einzelpreise stehen genau in der Datei.** Bisher wurden sie in ZUGFeRD auf zwei
  Stellen gerundet, aus 0,335 € wurde 0,34 €. Beträge und Summen waren davon nicht
  betroffen.

## Grenzen

- Die Dateien sind mit dem amtlichen KoSIT-Validator geprüft, aber noch nicht bei
  einer echten Behörde eingereicht worden.
- Welches Format und welchen Weg der Empfänger verlangt, klären Sie mit ihm.
  Anmeldung, Hochladen und Versand übernimmt die Anwendung nicht.
- Unterstützt wird XRechnung 3.0 in der XML-Sprache CII. Rechnungen in UBL werden
  erkannt, aber nicht ausgewertet.
- Weitere Anlagen lassen sich nicht in die XML aufnehmen.

Alle übrigen Grenzen aus 0.3.5 gelten weiter: kein OCR und kein automatischer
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
