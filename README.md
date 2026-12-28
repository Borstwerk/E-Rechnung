# BorstWerk E-Rechnung

> **Ein kleines Werkzeug für eine konkrete Aufgabe.**

**BorstWerk E-Rechnung** ist ein kostenloses Open-Source-Windows-Werkzeug für kleine Unternehmen,
Selbstständige und Vereine. Es erzeugt aus einer **bereits vorhandenen PDF-Rechnung** eine
**ZUGFeRD-/Factur-X-E-Rechnung** im Profil **EN 16931**. Das Ergebnis ist eine PDF/A-3-Datei mit
eingebetteten strukturierten Rechnungsdaten. Für Behörden entsteht auf Wunsch stattdessen eine
**XRechnung** als reine XML-Datei. Die Verarbeitung läuft vollständig lokal auf dem eigenen Rechner.

BorstWerk E-Rechnung ist ein Werkzeug der [BorstWerk-Werkzeugfamilie](https://github.com/Borstwerk).
BorstWerk entstand aus konkreten Aufgaben im eigenen Alltag und im Umfeld von Familie und Freunden:
Wenn für eine reale Aufgabe kein passendes kleines Werkzeug vorhanden war, entstand daraus manchmal
ein eigenes. E-Rechnung folgt derselben Grundidee – die Aufgabe lösen, ohne daraus unnötig eine
Plattform zu machen.

Sie ist ausdrücklich **kein Rechnungsprogramm**. Sie schreibt keine Rechnung, vergibt keine
Rechnungsnummer, führt keine Buchhaltung, verwaltet keine Kunden, erstellt keine Mahnungen und
versendet keine E-Mail von sich aus.

Gedacht ist sie für den Fall, dass die Rechnung schon fertig ist – geschrieben mit Word, Excel,
LibreOffice, einer Branchenlösung oder sonst einem Programm – und daraus jetzt eine E-Rechnung
werden soll.

> **Status:** Version 0.7.2 ist veröffentlicht.

## Download

**Aktuelle Version: 0.7.2**

Für Windows 10 und Windows 11 (64 Bit):

- **[MSI-Installer herunterladen](https://github.com/Borstwerk/E-Rechnung/releases/download/v0.7.2/BorstWerk-E-Rechnung-Setup.msi)** – empfohlen für die normale Installation und Updates
- **[Portable ZIP herunterladen](https://github.com/Borstwerk/E-Rechnung/releases/download/v0.7.2/BorstWerk-E-Rechnung-portable-win-x64.zip)** – ohne Installation verwendbar
- **[SHA-256-Prüfsummen](https://github.com/Borstwerk/E-Rechnung/releases/download/v0.7.2/SHA256SUMS.txt)**

[**Release Notes zu Version 0.7.2**](https://github.com/Borstwerk/E-Rechnung/releases/tag/v0.7.2)

## Neu in 0.7.2

- der Download ist deutlich kleiner: das Setup hat rund 68 statt 89 MB
- E-Mail-Entwürfe funktionieren auch bei Adressen mit Umlaut im Rechnernamen oder mit Namen davor; bei einer unvollständigen Adresse sagt eine Meldung, was zu tun ist
- Vorleseprogramme nennen Positionen, Rabatte und erkannte Angaben jetzt lesbar

Alle Einzelheiten stehen in den [Release Notes zu Version 0.7.2](https://github.com/Borstwerk/E-Rechnung/releases/tag/v0.7.2).
Positionen mit 0 % Steuer werden seit [Version 0.7.1](https://github.com/Borstwerk/E-Rechnung/releases/tag/v0.7.1) gelesen.
„E-Rechnung ansehen“, gemerkte Käufer und steuerfreie Lieferungen in andere EU-Staaten gibt es seit [Version 0.7.0](https://github.com/Borstwerk/E-Rechnung/releases/tag/v0.7.0).
Das Zuordnen unbekannter Spalten und mehrere PDFs nacheinander gibt es seit [Version 0.6.0](https://github.com/Borstwerk/E-Rechnung/releases/tag/v0.6.0).
Stornos, Gutschriften und Anzahlungen gibt es seit [Version 0.5.0](https://github.com/Borstwerk/E-Rechnung/releases/tag/v0.5.0).
XRechnungen für Behörden gibt es seit [Version 0.4.0](https://github.com/Borstwerk/E-Rechnung/releases/tag/v0.4.0).
Der Prüfmodus für vorhandene E-Rechnungen kam mit [Version 0.3.0](https://github.com/Borstwerk/E-Rechnung/releases/tag/v0.3.0) hinzu.

## Erhaltene E-Rechnung ansehen

Über **E-Rechnung ansehen …** öffnen Sie eine fertige ZUGFeRD-/Factur-X-PDF oder eine einzelne
XML-Rechnung, etwa eine XRechnung in den XML-Sprachen CII oder UBL. Zuerst sehen Sie die Rechnung, wie man
sie kennt: Beteiligte, Positionen, Rabatte, Steuer, Summen und Zahlung. Auf der zweiten Seite
stehen Angaben zur Datei, zu Anhängen und die Befunde. Enthält die Datei Angaben, für die es
keinen Platz gibt, werden sie mit ihrer Stelle genannt. Ein begonnener Erzeugungsvorgang bleibt
erhalten.

Sie sehen, was in der Datei steht. Ob die Rechnung stimmt, prüft die Anwendung dabei nicht, und
es ist **keine vollständige EN-16931- oder PDF/A-Konformitätsprüfung**. Die Datei wird nur gelesen.
XRechnung- und Order-X-Anhänge in einer PDF werden erkannt, aber nicht ausgewertet.

## Was die Anwendung kann

- eine vorhandene PDF-Rechnung auswählen und örtlich prüfen
- eine erhaltene E-Rechnung lesbar anzeigen, ohne sie zu verändern
- vorhandenen PDF-Text auslesen und das Formular damit vorbelegen
- die erkannten Angaben kontrollieren, korrigieren und ergänzen
- die Spalten einer unbekannten Tabelle einmal zuordnen und den Aufbau merken
- mehrere PDFs nacheinander bearbeiten, jede einzeln geprüft und bestätigt
- wiederkehrende eigene Firmendaten einmalig hinterlegen
- auf Wunsch wenige Angaben zu einem Käufer für die nächste Rechnung merken
- eine ZUGFeRD-/Factur-X-Rechnung im Profil EN 16931 erzeugen
- die strukturierten Rechnungsdaten als XML in eine PDF/A-3-Datei einbetten
- wahlweise eine XRechnung 3.0 als reine XML-Datei für Behörden erzeugen
- Rechnungen, Stornos, Korrekturen, Gutschriften und Schlussrechnungen mit Anzahlung ausgeben
- das Ergebnis erneut öffnen und gegenprüfen
- einen Prüfbericht mit SHA-256-Prüfsumme schreiben
- einen E-Mail-Entwurf als `.eml`-Datei für das vorhandene Mailprogramm vorbereiten

Die Original-PDF wird dabei ausschließlich gelesen und niemals verändert.

## Was die Anwendung bewusst nicht kann

- kein Rechnungsprogramm: Sie schreibt keine Rechnungen und vergibt keine Rechnungsnummern
- keine Buchhaltung, keine Kundenverwaltung, kein Mahnwesen
- kein automatischer E-Mail-Versand – der Entwurf wird vorbereitet, abgeschickt wird er von Hand
- keine Texterkennung (OCR) für eingescannte Rechnungen
- keine Übernahme von Rechnungspositionen aus beliebigen Tabellen – nur aus klar aufgebauten,
  und dann geschlossen oder gar nicht
- keine Steuer- oder Rechtsberatung: Ob eine Rechnung inhaltlich und steuerlich richtig ist,
  kann die Anwendung nicht beurteilen
- keine Zusicherung, dass sich jede beliebige PDF verarbeiten lässt
- keine Verarbeitung kennwortgeschützter oder rechtebeschränkter PDFs
- keine Veränderung digital signierter PDFs; als Vorlage für eine XRechnung genügen sie
- keine Anmeldung und kein Hochladen bei Behördenportalen

## Vor der ersten Rechnung

Bitte öffnen Sie nach dem ersten Start zunächst **Einstellungen** und hinterlegen Sie dort Ihre
eigenen Firmendaten. Dazu gehören insbesondere Firmenname und Anschrift sowie – soweit vorhanden –
USt-IdNr. oder Steuernummer, Registerkennung, E-Mail-Adresse und Bankverbindung.

**Wenn Sie keine USt-IdNr. haben:** Eine E-Rechnung muss den Rechnungssteller eindeutig
ausweisen. Dafür genügt eine dieser drei Angaben – USt-IdNr., Registerkennung (etwa die
Handelsregisternummer) oder die Lieferanten- beziehungsweise Kreditorennummer, die Ihr Kunde
Ihnen mitgeteilt hat. Eine Steuernummer allein reicht dafür nicht aus; sie ist eine zulässige
zusätzliche Angabe, aber keine Ersatzkennung. Die Lieferantennummer tragen Sie im
Formular ein, weil sie bei jedem Kunden eine andere ist. Auf Wunsch merkt sich die Anwendung sie
für diesen Kunden, zusammen mit Land, USt-IdNr., E-Mail-Adresse und Leitweg-ID.

Diese Angaben dienen nicht nur als Vorlage für wiederkehrende Felder. Sie helfen der Anwendung
auch dabei, in einer PDF zuverlässig zu unterscheiden, **wer Rechnungsteller und wer
Rechnungsempfänger ist**. Ohne gespeicherte Firmendaten kann der Rechnungsteller bei der ersten
PDF deshalb bewusst leer bleiben und muss dann von Hand eingetragen werden.

Die Firmendaten werden lokal gespeichert und können jederzeit geändert werden.

## So läuft es ab

1. **PDF auswählen und prüfen.** Die vorhandene Rechnung wird geprüft und als Vorschau angezeigt.
2. **Rechnungsdaten prüfen und ergänzen.** Erkannte Angaben stehen im Formular; fehlende oder
   unsichere werden ergänzt.
3. **Sichtbare Rechnung und strukturierte Daten vergleichen.** Vor der Erzeugung ist ausdrücklich
   zu bestätigen, dass beides übereinstimmt.
4. **E-Rechnung erzeugen und prüfen.** Die strukturierte XML wird erstellt, gegengeprüft und in
   die PDF/A-3-Datei eingebettet. Bei einer XRechnung bleibt es bei der XML-Datei.
5. **Speichern und E-Mail vorbereiten.** Die fertige Datei und der Prüfbericht werden abgelegt,
   auf Wunsch dazu ein `.eml`-Entwurf.

## Screenshots

**PDF auswählen und analysieren**

![Schritt 1 – PDF-Rechnung auswählen und analysieren](docs/images/01-pdf-auswahl.png)

**Rechnungsdaten prüfen und ergänzen**

![Schritt 2 – Rechnungsdaten erfassen und prüfen](docs/images/02-n-rechnungsdaten.png)

**E-Rechnung speichern und E-Mail-Entwurf vorbereiten**

![Schritt 5 – E-Rechnung speichern und E-Mail-Entwurf vorbereiten](docs/images/03-speichern-und-versenden.png)

## Welche Daten aus der PDF gelesen werden

Bei digital erzeugten PDFs liest die Anwendung den bereits vorhandenen Text örtlich aus und füllt
das Formular damit vor. Erkannt werden unter anderem Rechnungsnummer, Rechnungs-, Leistungs- und
Fälligkeitsdatum, Währung, die Käuferangaben aus dem Adressblock, die eigenen Angaben aus der
gespeicherten Firmenvorlage, IBAN und BIC sowie Netto-, Steuer-, Brutto- und Zahlbetrag samt
Steuersätzen.

Jeder erkannte Wert bleibt sichtbar und änderbar. Unsichere Werte werden gekennzeichnet oder gar
nicht erst übernommen.

**Rechnungspositionen** werden aus klar aufgebauten Tabellen übernommen: genau ein
eindeutiger Tabellenkopf, die vollständige Tabelle einschließlich
Summen, die Steuersätze 7 % oder 19 %, und die Summe der Positionen
muss die Summe im Dokument treffen. Weitere PDF-Seiten dürfen Deckblätter oder Begleittext,
aber keine zweite Positionstabelle enthalten.
Passt eine dieser Bedingungen nicht, wird **keine einzige** Position
übernommen und die Tabelle ist von Hand zu erfassen – eine halb ausgefüllte Tabelle sähe fertig
aus und wäre falsch. Haben Sie bereits selbst Positionen eingetragen, bleiben diese unangetastet.

Ab Version 0.3.3 werden mehr Beschriftungen verstanden, etwa „Artikelbezeichnung“, „Stundensatz“,
„Einzelpreis (EUR)“ oder „Summe“. Beruft sich die Rechnung ausdrücklich auf § 19 UStG und nennt sie
keine Umsatzsteuer, werden ihre Positionen als steuerbefreit übernommen und die Begründung ist
vorbelegt. Bitte prüfen Sie, ob die Befreiung zutrifft.

Ab Version 0.3.4 werden auch Rabatte je Position, Gruppen mit Zwischensummen und Tabellen über
mehrere Seiten gelesen. Zwischensumme und Übertrag müssen dabei zu den gelesenen Positionen passen,
und jede Seite muss den Tabellenkopf wiederholen. Eine eindeutig beschriftete Bestellnummer wird
ebenfalls übernommen.

Ab Version 0.3.5 werden eindeutig benannte Rabatte und Versandkosten auf die ganze Rechnung
übernommen, wenn die Rechnung damit auf den Cent aufgeht. Bei mehreren Steuersätzen tragen Sie sie je
Satz von Hand ein.

Ab Version 0.4.1 werden auch Einzelpreise mit drei oder vier Nachkommastellen und Tabellenköpfe über
zwei Zeilen gelesen. Aus einem Zahlungsziel wie „14 Tage 3 % Skonto, 30 Tage netto“ entsteht das
Fälligkeitsdatum ohne Skonto. Bitte prüfen Sie es.

Ab Version 0.5.0 werden Storno, Gutschrift und Anzahlungen erkannt. Passen Überschrift und Beträge nicht
zusammen, wählen Sie die Art der Rechnung selbst. Schritt 3 sagt in Worten, ob der Kunde zahlt oder Geld
zurückbekommt.

Ab Version 0.6.0 hilft bei unbekannten Überschriften „Spalten zuordnen“ in Schritt 2: Sie sagen einmal,
was unter welcher Überschrift steht. Übernommen wird die Tabelle nur, wenn sie rechnerisch aufgeht. Auf
Wunsch merkt sich die Anwendung den Aufbau; gespeichert werden nur Überschriften, Zuordnung und Datum auf
Ihrem Rechner. Vergleichen Sie Menge und Einzelpreis mit Ihrer PDF: Sind beide vertauscht, fällt das beim
Rechnen nicht auf.

Ab Version 0.7.0 stört eine Spalte mit Kontaktdaten am Rand des Briefpapiers meist nicht mehr.

Ab Version 0.7.1 werden auch Positionen mit ausdrücklich 0 % Steuer gelesen. Nennt die Rechnung genau
einen Grund, zum Beispiel „Steuerschuldnerschaft des Leistungsempfängers“, wird die passende
Steuerkategorie übernommen. Bitte prüfen Sie, ob sie zutrifft. Sonst wählen Sie die Steuerkategorie
selbst. Einmal wählen genügt für alle erkannten Positionen mit 0 %, die noch offen sind.

Bei der **Mengeneinheit** kommt es darauf an, was in der Rechnung steht:

- Steht dort eine unterstützte Einheit – Stück, Stunde, Kilogramm oder Meter, in einer eigenen
  Spalte oder direkt hinter der Menge –, wird sie übernommen. Ab Version 0.3.2 kommen Minute, Tag,
  Woche, Monat, Kilometer, Quadrat- und Kubikmeter, Liter, Tonne und Pauschale dazu.
- Nennt die Rechnung **gar keine** Einheit, werden die Positionen trotzdem übernommen und das
  Feld bleibt leer. Beide Schritte sagen Ihnen, bei wie vielen Positionen das so ist. Bitte
  ergänzen Sie die Einheit; ohne sie entsteht keine Rechnung. Ein stillschweigend eingesetztes
  „Stück“ wäre bei einer Stundenrechnung nicht aufgefallen.
- Steht dort eine Einheit, die diese Anwendung nicht kennt, wird die ganze Tabelle nicht
  übernommen.

## XRechnung für Behörden

Ab Version 0.4.0 wählen Sie in Schritt 2 zwischen „ZUGFeRD-PDF“ und „XRechnung (XML für
Behörden)“. Eine XRechnung ist eine reine XML-Datei ohne sichtbare Rechnung. Dafür sind zusätzlich
Ansprechpartner, Telefon, E-Mail-Adresse und meist die Leitweg-ID nötig, die Ihnen die Behörde
nennt. Findet die Anwendung eine Leitweg-ID in der PDF, weist sie auf XRechnung hin; das Format
wählen Sie selbst. Welches Format und welchen Weg die Behörde verlangt, klären Sie bitte mit ihr.
Die Dateien sind mit dem amtlichen KoSIT-Validator geprüft, aber noch nicht bei einer echten Behörde
eingereicht worden.

## Rechnungen ohne Umsatzsteuer

Für Kleinunternehmer, steuerbefreite Leistungen, Reverse Charge und Ausfuhren wählen Sie in
Schritt 2 je Position die Steuerkategorie. Darunter erscheint ein Feld für die Begründung, die in
die E-Rechnung geht. Bei Reverse Charge und Ausfuhr ist ein Text vorbelegt, für Kleinunternehmer
steht ein Vorschlag nach § 19 UStG zur Auswahl. Alle Texte lassen sich ändern. Ob die Befreiung
zutrifft, prüft die Anwendung nicht. Nicht steuerbare Umsätze werden nicht unterstützt.

Ab Version 0.7.0 gibt es auch die steuerfreie innergemeinschaftliche Lieferung. Dafür erscheint ein
Bereich „Lieferung nach“ für das Land, in das die Ware geht. Nötig sind außerdem Ihre USt-IdNr. und die
des Käufers.

## Welche PDFs sich verwenden lassen

**Der direkte Weg.** Geeignete PDFs werden unverändert übernommen und um die fehlenden
PDF/A-3-Bestandteile ergänzt. Der Text der Rechnung bleibt dabei Text. Dieser Weg hat immer
Vorrang.

**Die sichtbare Kopie.** Fehlt einer Datei nur die Einbettung der verwendeten Schriftarten und
lassen sich ihre Seiten zuverlässig darstellen, kann die Anwendung stattdessen eine sichtbare
Kopie erzeugen: Sie stellt jede Seite örtlich dar und baut daraus ein neues Dokument. Das
geschieht **nie automatisch** – Sie müssen ausdrücklich zustimmen, und vorher steht dort, was es
kostet:

- Das Original bleibt unverändert.
- Der sichtbare Seiteninhalt bleibt erhalten.
- Der Text der neuen Datei ist danach nicht mehr markierbar und in der Anzeige nicht mehr
  durchsuchbar.
- Verknüpfungen und Formularfunktionen gehen verloren.
- Die Datei kann größer werden.
- Die Rechnungsdaten selbst bleiben über die eingebettete XML vollständig maschinenlesbar – für
  den Empfänger einer E-Rechnung ist das der Teil, der zählt.

**Was abgelehnt wird.** Die sichtbare Kopie ist kein Rettungsanker für jede problematische Datei.
Abgelehnt werden weiterhin beschädigte PDFs, solche mit Öffnungs- oder Besitzerkennwort, digital
signierte, solche mit aktiven Inhalten wie JavaScript – und solche, an denen weitere Anhänge
hängen, die in einer sichtbaren Kopie verloren gingen. In jedem Fall nennt die Anwendung den
Grund und, wo möglich, was sich im Ausgangsprogramm umstellen lässt.

**Eingescannte Rechnungen.** Eine reine Bild-PDF lässt sich verarbeiten, sofern sie sonst geeignet
ist. Ihre Rechnungsdaten werden dabei aber **nicht** aus dem Bild gelesen – eine Texterkennung
gibt es nicht. Die Anwendung sagt das geradeheraus und erfindet nichts; die Angaben sind von Hand
zu erfassen.

## Was mit Ihren Daten geschieht

Die gesamte Verarbeitung läuft auf Ihrem Rechner.

- Rechnungsdaten bleiben örtlich.
- Keine Cloud-Verarbeitung, kein Webdienst, keine Cloud-KI.
- Kein Benutzerkonto, keine Anmeldung.
- Keine Telemetrie, keine Werbung.
- Rechnungen, Anschriften und Bankverbindungen werden nicht übertragen.
- Die Original-PDF wird nur gelesen.
- Eine E-Mail wird nie ohne Ihr Zutun versendet.

## Eigene Firmendaten

Wiederkehrende Angaben lassen sich einmalig hinterlegen: Firmenname und Anschrift, USt-IdNr. oder
Steuernummer, Registerkennung, E-Mail-Adresse, Kontoinhaber mit IBAN und BIC, Standardwährung,
Zahlungsbedingungen, ein Standardtext für die E-Mail und das Ausgabeverzeichnis. Sensible Angaben
wie die IBAN werden unter Windows geschützt abgelegt.

## Der Prüfbericht

Zu jeder erzeugten E-Rechnung entsteht ein Prüfbericht. Er hält fest:

- die erzeugte Datei mit Größe und SHA-256-Prüfsumme
- Rechnungsnummer, Beteiligte und Standardangaben
- die festgestellten Fehler und Warnungen
- welche Prüfungen tatsächlich gelaufen sind
- auf welchem Weg die PDF verarbeitet wurde – direkt übernommen oder als sichtbare Kopie

Die installierte Anwendung führt ihre eingebauten Prüfungen aus. Unabhängige Referenzwerkzeuge
gehören zur Entwicklung und zur Freigabe und werden **nicht** mitinstalliert. Hat keine externe
Prüfung stattgefunden, schreibt der Bericht genau das – eine nicht durchgeführte Prüfung wird nie
als bestandene dargestellt.

## Installation

- Windows 10 oder Windows 11, 64 Bit
- eine vorhandene PDF-Rechnung

Mehr wird nicht gebraucht. Die Anwendung bringt alles Nötige mit; weder .NET noch Java müssen
nachinstalliert werden.

Für die normale Nutzung ist das MSI-Installationspaket vorgesehen. Es installiert
standardmäßig **nur für den aktuellen Benutzer** und kommt ohne Administratorrechte aus. Es legt
einen Eintrag im Startmenü an, auf Wunsch zusätzlich eine Desktopverknüpfung, und lässt
persönliche Einstellungen bei der Deinstallation unangetastet. Alternativ gibt es eine portable
ZIP-Fassung, die sich ohne Installation starten lässt.

## Bekannte Grenzen

Die wichtigsten stehen oben unter „Was die Anwendung bewusst nicht kann“ und „Welche PDFs sich
verwenden lassen“. Ausführlich: [`docs/KNOWN-LIMITATIONS.md`](docs/KNOWN-LIMITATIONS.md).

## Fehler und Verbesserungsvorschläge

Einen Fehler gefunden oder eine Idee für BorstWerk E-Rechnung?

- [Fehler melden](https://github.com/Borstwerk/E-Rechnung/issues/new?template=bug_report.yml)
- [Verbesserung vorschlagen](https://github.com/Borstwerk/E-Rechnung/issues/new?template=feature_request.yml)

Bitte **keine echten Rechnungen oder andere Dateien mit vertraulichen, personenbezogenen oder
Bankdaten hochladen**. Verwenden Sie nach Möglichkeit anonymisierte oder künstliche Beispieldaten.

## Entwicklung und Transparenz

**KI-gestützte Entwicklung:** Bei der Entwicklung von BorstWerk E-Rechnung
werden generative KI-Werkzeuge unterstützend eingesetzt. Anforderungen,
Architekturentscheidungen, Code, Tests, Validierung und Releases werden durch
den Projektverantwortlichen geprüft. Die Verantwortung für die veröffentlichten
Versionen liegt beim Projektverantwortlichen.

## BorstWerk

BorstWerk ist ein privates, nicht-kommerzielles Projekt für kleine Werkzeuge und Arbeitsmodelle,
die aus konkreten Problemen im eigenen Alltag und im Umfeld von Familie und Freunden entstanden
sind oder daraus weiterentwickelt wurden.

Die gemeinsame Idee lautet:

> **Nicht jede Aufgabe braucht eine Plattform. Manchmal braucht sie einfach ein Werkzeug.**

Wo es zur Aufgabe passt, arbeiten BorstWerk-Projekte lokal, ohne Benutzerkonto, Werbung oder
Telemetrie. Grenzen werden bewusst dokumentiert. Jedes Projekt bleibt eigenständig und soll nicht
künstlich zu einer Plattform wachsen.

Derzeit gehören unter anderem dazu:

- **BorstWerk E-Rechnung** – dieses Werkzeug
- **BorstWerk GoBD-Doku** – in Entwicklung

Übersicht: [github.com/Borstwerk](https://github.com/Borstwerk)

---

Entwicklerinnen, Entwickler und Mitwirkende finden Hinweise zu Aufbau, Bauen und Tests in
[`DEVELOPMENT.md`](DEVELOPMENT.md).
