# Bekannte Grenzen

Diese Punkte sind bewusst so und nicht etwa übersehen.

## Nicht jede PDF lässt sich verwenden

Es gibt **keine frei verwendbare .NET-Bibliothek**, die ein beliebiges PDF
nach PDF/A-3 wandelt. Die Anwendung wertet deshalb geeignete Dateien auf und
lehnt ungeeignete ab – mit einer Begründung und einem Hinweis, was zu tun
ist. Was sie prüft und was nicht, steht unter
„Die eigene Regelprüfung ist kein Konformitätsnachweis“.

Es gibt genau zwei Wege, und der direkte hat immer Vorrang.

### Der direkte Weg

Die Seiten des Originals werden unverändert übernommen und um die fehlenden
PDF/A-3-Bestandteile ergänzt. Der Text der Rechnung bleibt dabei Text.

Eine Angabe wird dabei entfernt: die freiwillige Zeichenliste `/CIDSet` in den
Schriftbeschreibungen. Manche PDF-Drucker schreiben sie unvollständig, und damit
wäre das Ergebnis keine gültige PDF/A-Datei. Schrift, Text und Darstellung
ändern sich dadurch nicht.

### Die sichtbare Kopie

Fehlt der Datei **nur** die Schrifteinbettung, gibt es einen zweiten Weg: Die
Anwendung stellt jede Seite örtlich dar und baut aus den Seitenbildern ein
neues Dokument. Die nicht eingebettete Schrift verschwindet dabei nicht durch
einen Kniff, sondern weil es sie im Ergebnis nicht mehr gibt – es steht kein
Text mehr im sichtbaren Teil, nur noch ein Bild davon.

Das kostet etwas, und die Anwendung sagt es vor der Entscheidung:

- Der Text ist danach nicht mehr markierbar und in der Anzeige nicht mehr
  durchsuchbar.
- Verknüpfungen und Formularfunktionen gehen verloren.
- Die Datei kann größer werden.
- Die **Rechnungsdaten** bleiben vollständig maschinenlesbar. Sie stecken in
  der eingebetteten XML und sind von der Darstellung unabhängig – für den
  Empfänger einer E-Rechnung ist das der Teil, der zählt.

**Nicht angeboten wird er, wenn an der Datei weitere Anhänge hängen** – ein
Lieferschein, ein Stundenzettel, ein Foto. Die sichtbare Kopie ist ein neues
Dokument; was nicht ausdrücklich hineingelegt wird, ist darin nicht mehr da.
Die Eingangsprüfung verspricht zu jedem solchen Anhang „Er bleibt erhalten“ –
auf dem direkten Weg gilt das, auf dem Rasterweg nicht. Lieber kein Angebot als
ein Verlust, den niemand bemerkt.

Dieser Weg wird **nie automatisch und nie stillschweigend** gewählt. Er wird
angeboten, und erst die ausdrückliche Zustimmung öffnet ihn. Die Zustimmung
gilt für den einen Vorgang und wird nirgends gespeichert. Das Original bleibt
unverändert; gelesen wird es, mehr nicht.

Auch die sichtbare Kopie durchläuft die vollständige Ergebnisprüfung –
erneutes Öffnen, byteweiser Vergleich der eingebetteten XML, PDF/A-Kennung,
Prüfsumme und, wo eingerichtet, die externen Referenzvalidatoren. Der
Prüfbericht hält den gegangenen Weg fest; man sieht ihn der fertigen Datei
sonst nicht an.

### Was weiterhin abgelehnt wird

- **Beschädigte PDFs.** Was auf dem Seitenbild landete, wäre ungewiss. Eine
  Rechnung, deren Inhalt man raten muss, wird nicht erzeugt.
- **Digital signierte PDFs.** Eine Signatur bezieht sich auf den unveränderten
  Inhalt. Das Einbetten der Rechnungsdaten würde sie ungültig machen. Solche
  Dateien werden deutlich abgelehnt, nicht stillschweigend verändert.
- **PDFs mit Öffnungskennwort.** Ohne Kennwort gibt es nichts zu lesen. Die
  Anwendung fragt bewusst **nicht** nach dem Kennwort und verwaltet keines.
- **PDFs mit Besitzerkennwort.** Sie lassen sich anzeigen, aber nicht ändern –
  der Rechteinhaber hat festgelegt, was mit ihnen geschehen darf. Über diese
  Festlegung setzt sich die Anwendung nicht hinweg. Solche Dateien sind
  **nicht beschädigt**, und die Meldung sagt das auch: Sie nennt die
  Berechtigungseinschränkung und rät zu einer ungeschützten Fassung.
- **PDFs mit aktiven Inhalten** (JavaScript, startende Aktionen). Dass sie
  beim Rastern verschwänden, ist kein Grund, sie zu übergehen.

### Eingescannte Rechnungen

Geprüft wird, ob eine nicht eingebettete Schrift **tatsächlich Text zeichnet**,
nicht ob sie irgendwo als Ressource eingetragen ist. Sehr viele Scanner und
Ausgabetreiber schreiben eine Schriftressource in jede Seite, auch wenn darauf
nur ein Bild liegt; eine eingescannte Rechnung wurde deshalb früher wegen einer
Schrift abgelehnt, die im Dokument nirgends erscheint. Enthält eine Datei
dagegen Bildseiten **und** echten Text mit fehlender Einbettung, bleibt es beim
Hindernis – die Lockerung gilt der Verwendung, nicht dem Dateityp.

Eine PDF, aus der sich kein Text lesen lässt, ist verarbeitbar – die
Datenerkennung findet dann aber nichts, sagt das geradeheraus, und die
Rechnungsdaten werden von Hand erfasst. **Eine Texterkennung gibt es nicht.**
Ein Werkzeug, das aus einem Bild Beträge errät und ins Formular schreibt, wäre
schlimmer als eines, das schweigt: Am Ende bestätigen Sie, dass die erfassten
Daten mit der sichtbaren Rechnung übereinstimmen.

## XRechnung

Ab Version 0.4.0 entsteht wahlweise eine XRechnung 3.0 für Behörden.

- **Es entsteht nur eine XML-Datei.** Die PDF wird gelesen, aber nicht
  eingebettet. Eine PDF im ZUGFeRD-Profil XRECHNUNG erzeugt die Anwendung nicht.
- **Welches Format der Empfänger verlangt, entscheiden Sie.** Eine Leitweg-ID in
  der Rechnung führt zu einem Hinweis, nicht zum Umschalten.
- **Die Leitweg-ID wird nur hinter ihrer Beschriftung gelesen**, mit richtiger
  Prüfziffer und wenn keine zweite, abweichende dasteht. Ob es sie wirklich gibt,
  prüft die Anwendung nicht.
- **Anmeldung und Versand sind Ihre Sache.** Regeln einzelner Länder und Kommunen
  kennt die Anwendung nicht.
- **PDFs mit Signatur, Besitzerkennwort oder fehlenden Schriften genügen** für eine
  XRechnung, weil nichts eingebettet wird. Beschädigte PDFs und solche mit
  Öffnungskennwort oder aktiven Inhalten werden weiterhin abgelehnt.
- **UBL wird gelesen, aber nicht erzeugt.** Skonto steht nur als Text in der Datei.
- **Die Annahme durch eine echte Behörde ist nicht getestet.** In Entwicklung und
  CI prüft der amtliche KoSIT-Validator.

## Erhaltene E-Rechnungen ansehen

- **Gezeigt wird, was in der Datei steht.** Die Anwendung rechnet nicht nach und prüft nicht, ob
  die Rechnung stimmt oder gültig ist.
- **Bei einer PDF kann die sichtbare Seite abweichen.** Die Ansicht liest nur die eingebetteten Daten.
- **Angaben außerhalb der Norm EN 16931**, etwa aus dem Profil EXTENDED, stehen unter „Weitere
  Angaben“ mit ihrer Stelle in der Datei, höchstens 200 davon.
- **Unterpositionen der XRechnung-Erweiterung** stehen ebenfalls dort und nicht in der Tabelle der
  Positionen.
- **UBL wird nur aus einzelnen XML-Dateien gelesen**, nicht aus dem Anhang einer PDF.
- **Nicht jeder Code hat einen Klartext.** Kennzeichen von Bemerkungen, Gründe für Rabatte und
  Listen von Kennungen erscheinen als Code.
- **Anlagen werden nur mit Name und Größe genannt**, nicht geöffnet. Drucken, Speichern und
  Übergabe an andere Programme gibt es nicht.

## Einzelpreise in ZUGFeRD-Dateien

**Bis Version 0.3.5** schrieb die Anwendung Einzelpreise auf zwei Stellen gerundet
in die Datei, aus 0,335 wurde 0,34. Zeilenbetrag und Summen stimmten trotzdem. Ab
Version 0.4.0 steht der Preis mit bis zu vier Nachkommastellen in der Datei, so wie
er erfasst und gerechnet wurde. Aus der PDF gelesen werden solche Preise ab
Version 0.4.1; bis dahin tragen Sie sie von Hand ein.

## Bereits vorhandene Rechnungsdaten

Enthält die gewählte PDF schon strukturierte Rechnungsdaten, werden diese
**nie stillschweigend ersetzt**. Die Anwendung fragt ausdrücklich nach.

## Die eigene Regelprüfung ist kein Konformitätsnachweis

`En16931RuleValidator` meldet Fehler früh und in verständlichem Deutsch.
Was er durchlässt, gilt damit **nicht** als normgerecht bestätigt. Die
Freigabe erteilen ausschließlich die externen Referenzvalidatoren
(CEN-Schematron und veraPDF über die Mustangproject-CLI).

**Diese Werkzeuge laufen in Entwicklung und Release, nicht auf Ihrem
Rechner.** Sie brauchen eine Java-Laufzeit, und die soll niemand
nachinstallieren müssen, um eine Rechnung zu schreiben. Geprüft wird damit die
Anwendung – nicht jede einzelne Rechnung, die Sie damit erzeugen.

Die installierte Anwendung prüft PDF/A deshalb nur strukturell. Bringt eine
Ausgangsdatei andere Normverstöße mit, etwa in Schriften oder Bildern, kann die
Anwendung sie übersehen und ins Ergebnis übernehmen. Der Bericht zu
jeder erzeugten Datei sagt das: Er nennt die ausgeführten Prüfungen und
schreibt, wenn kein Referenzvalidator eingerichtet war. Eine nicht
stattgefundene Prüfung wird nie als bestandene dargestellt.

## E-Mail

Es wird **nichts versendet**. Die Anwendung legt einen Entwurf an und öffnet
ihn; abschicken bleibt eine bewusste Handlung.

Für das **"neue Outlook"** ist ein Verlust von Anhängen bei HTML-Nachrichten
berichtet. Deshalb wird bewusst reiner Text verwendet. Ob `X-Unsent: 1` im
jeweils aktuellen Build als Entwurf öffnet, ist von außen nicht zuverlässig
vorhersagbar. Es gibt darum einen Rückfallweg: `mailto:` ohne Anhang
plus Hinweis auf den Ausgabeordner.

Der Entwurf geht an **genau eine Adresse**. Weitere Empfänger ergänzen Sie im
Mailprogramm. Geprüft wird nur die Schreibweise, nicht, ob es die Adresse gibt.

## DPAPI und die IBAN

Die IBAN wird unter Windows mit dem Datenschutz des Betriebssystems (DPAPI)
verschlüsselt abgelegt und ist nur unter dem eigenen Benutzerkonto lesbar.
Steht DPAPI nicht zur Verfügung, wird sie **gar nicht** gespeichert, statt im
Klartext auf der Platte zu landen.

## Grenzen der Datenerkennung

Nach der Auswahl einer PDF versucht die Anwendung, das Formular aus dem bereits
vorhandenen PDF-Text vorauszufüllen. Das ist eine **Schreibhilfe**, keine
Quelle der Wahrheit.

- **Kein OCR.** Ausgewertet wird nur Text, der schon in der Datei steht. Eine
  eingescannte Rechnung besteht aus Bildern und liefert nichts. Die Anwendung
  sagt das ausdrücklich und Sie erfassen die Daten von Hand.
- **Kein Wert geht ungeprüft weiter.** Der Weg lautet immer: PDF →
  Erkennungsergebnis → Formular → Ihre Bestätigung → E-Rechnung. Das ist
  durch die Bauart sichergestellt, nicht durch eine Zusage.
- **Unsichere Werte füllen nichts aus.** Jeder gelesene Wert trägt eine
  Vertrauensstufe. Was nicht mindestens mittlere Sicherheit hat, wird
  angezeigt, aber nicht eingetragen.
- **Unbekannte Überschriften ordnen Sie ab Version 0.6.0 selbst zu.** Das hilft nur, wenn die
  Tabelle Überschriften hat und die Anwendung keine davon als Tabellenkopf erkannt hat. Bezeichnung
  und Menge müssen links vom Einzelpreis stehen, Summen und Steuer rechts davon. Rechnungen ohne
  Text, mit mehreren verschiedenen Tabellen oder ohne sicher erkannte Rechnungssumme bleiben
  Handarbeit. Alle Rechenprüfungen unten gelten auch hier.
- **Vertauschte Menge und Einzelpreis merkt die Anwendung nicht**, wenn Sie die beiden Spalten
  falsch zuordnen: Das Ergebnis ist dasselbe. Vergleichen Sie die Vorschau mit Ihrer PDF.
- **Ein gemerkter Aufbau gilt nur für genau dieselben Überschriften.** Ändert Ihr Programm eine
  davon, ordnen Sie einmal neu zu. Höchstens 20 Aufbauten lassen sich merken.
- **Rechnungspositionen werden nur aus klar aufgebauten Tabellen erkannt.**
  Angenommen wird eine Tabelle nur, wenn sie einen
  eindeutigen Kopf mit Beschreibung, Menge und Einzelpreis hat, nur die
  Steuersätze 7 %, 19 % oder (ab Version 0.7.1) 0 % verwendet und ihre Summe die im Dokument gefundene
  Summe trifft. Fehlt eine dieser Bedingungen, entsteht **keine einzige**
  Position, und die Tabelle ist wie bisher von Hand zu erfassen. Eine teilweise
  übernommene Tabelle gibt es nicht: Sie sähe vollständig aus und würde den
  Rechnungsbetrag verändern.
- **Ab Version 0.3.3 gibt es eine Ausnahme vom Steuersatz: § 19 UStG.** Nennt
  eine Zeile § 19 zusammen mit „UStG“ oder „Umsatzsteuergesetz“ und weist die
  Rechnung keine Umsatzsteuer aus, gelten alle Positionen als steuerbefreit. Ob die
  Regelung zutrifft, prüft die Anwendung nicht.
- **Ab Version 0.7.1 werden auch andere Positionen mit 0 % Steuer gelesen.** Die 0 muss
  ausdrücklich dastehen. Ohne Steuerspalte und ohne Steuersatz genügt auch ein genannter Grund.
  Als Grund erkennt die Anwendung die innergemeinschaftliche Lieferung (§ 4 Nr. 1b, § 6a UStG),
  die Steuerschuldnerschaft des Leistungsempfängers (Reverse Charge, § 13b UStG) und die
  Ausfuhrlieferung (§ 4 Nr. 1a, § 6 UStG). Fremdsprachige Hinweise außer „Reverse Charge“, der
  Nullsatz und andere Befreiungen zählen nicht.
- **Steht kein Grund oder stehen mehrere da, wählen Sie die Steuerkategorie selbst.** Vorher
  entsteht keine E-Rechnung. Ihre erste Auswahl gilt für alle erkannten Positionen mit 0 %, die
  noch offen sind. Haben die Positionen verschiedene Gründe, ändern Sie die übrigen danach
  einzeln.
- **Ein Tabellenkopf darf ab Version 0.4.1 zwei Zeilen haben**, etwa „Einzel-“ über
  „preis“, ab Version 0.6.0 auch drei. Überschriften dürfen dann senkrecht mittig neben
  zweizeiligen stehen. Vier Zeilen verwerfen die Tabelle weiterhin. Gruppen werden ab
  Version 0.3.4 gelesen, wenn jede Überschrift mit einer passenden Zwischensumme
  endet. Eine Überschrift ohne Zwischensumme verwirft die Tabelle weiterhin.
- **Eine Zeile mit „Skonto“ liefert keinen Rechnungsbetrag** (ab Version 0.3.3).
  Steht der verminderte Betrag erst in der Zeile darunter, kann er weiterhin als
  Zahlbetrag gelesen werden. Die Tabelle wird dann verworfen, und Schritt 3 weist
  auf die Abweichung hin.
- **Eine genannte Mengeneinheit muss unterstützt sein.** Unterstützt sind
  Stück, Stunde, Kilogramm und Meter, ab Version 0.3.2 auch Minute, Tag, Woche,
  Monat, Kilometer, Quadrat- und Kubikmeter, Liter, Tonne und Pauschale – in
  einer eigenen Spalte oder direkt hinter der Menge (`4,00 Std.`). Nennt die
  Rechnung eine andere Einheit, etwa `Fass`, wird die **gesamte** Tabelle verworfen. Eine im Dokument stehende
  Angabe stillschweigend zu übergehen wäre schlimmer, als gar nichts zu
  erkennen.
- **Bis Version 0.3.1 wurden „m²“ und „m³“ in einer eigenen Einheitenspalte als
  Meter gelesen.** Wer diese Fassung nutzt, stellt die Einheit in Schritt 2 um.
- **Nennt die Rechnung gar keine Mengeneinheit, bleibt das Feld leer.** Die
  Positionen werden dann trotzdem übernommen; im Formular fehlt nur die
  Einheit. Schritt 1 und Schritt 2 sagen ausdrücklich, bei wie vielen
  Positionen das der Fall ist. Vor der Ausgabe muss die Einheit ergänzt
  werden – ohne sie entsteht keine Rechnung. Ein stilles „Stück“ wäre bei einer
  Stundenrechnung nicht aufgefallen und hätte eine falsche E-Rechnung ergeben.
- **Waagerechter Text neben der Tabelle kann sie verwerfen.** Ab Version 0.7.0 stört eine Spalte
  mit Kontaktdaten am Rand meist nicht mehr. Steht neben jeder Position Text aus dieser Spalte, was
  bei ein oder zwei Positionen leicht vorkommt, wird weiter verworfen. Senkrechter Text stört ab
  Version 0.6.0 nicht mehr.
- **Kontaktdaten links neben der Tabelle können in eine Beschreibung geraten**, wenn sie erst unter
  dem Tabellenkopf beginnen. Schritt 2 zeigt die Beschreibung vor der Ausgabe.
- **Jede Spalte der Tabelle muss benannt und verstanden sein.** Eine
  unbekannte Zusatzspalte verwirft die Tabelle. Die einzige Ausnahme ist eine
  Lieferdatumsspalte; sie wird erkannt, damit die Spaltengrenzen stimmen, und
  erzeugt kein Rechnungsfeld. Spalten für Zuschlag oder
  Preisbasismenge werden nicht unterstützt und verwerfen die Tabelle.
- **Rabatt wird je Position gelesen, ab Version 0.3.4.** Prozent oder Betrag muss
  aus der Spalte hervorgehen, und Menge × Einzelpreis − Rabatt muss den
  Zeilenbetrag ergeben.
- **Rabatt und Versandkosten auf die ganze Rechnung** werden ab Version 0.3.5
  gelesen, wenn sie zwischen Positionen und Nettosumme eindeutig benannt sind und
  die Rechnung auf den Cent aufgeht. Bei mehreren Steuersätzen wird nichts
  übernommen; dann sind sie je Steuersatz von Hand einzutragen. Skonto,
  Anzahlungen und Abzüge nach der Steuer gelten nie als Rabatt.
- **Storno, Korrektur und Gutschrift** werden ab Version 0.5.0 nur an einer
  Überschrift oder Nummernbeschriftung über der Tabelle erkannt. Passen Überschrift
  und Vorzeichen der Beträge nicht zusammen, müssen Sie die Art selbst wählen.
  Fehlt eine solche Überschrift, werden Minusbeträge nicht gelesen.
- **Minus zählt nur an der Menge.** Ein negativer Einzelpreis mit positiver Menge
  verwirft die Tabelle. Dasselbe gilt für Rabatt auf die ganze Rechnung, Überträge
  und Zwischensummen auf einem Storno mit Minusbeträgen.
- **Eine Zeile wie „Storno Rechnung RE-1“ ist mehrdeutig:** RE-1 kann die eigene oder
  die alte Nummer sein. Die Nummer bleibt dann leer.
- **Anzahlungen** werden ab Version 0.5.0 übernommen, wenn Bruttobetrag minus
  Anzahlungen genau den gedruckten Zahlbetrag ergibt. Fehlt der Zahlbetrag, steht ein
  ungeklärter Betrag dazwischen oder wurde vor der Steuer abgezogen, tragen Sie sie
  von Hand ein. Bei mehreren Steuersätzen fehlen Netto und Steuer, solange sie nicht
  gedruckt sind.
- **Die Anwendung sucht nicht nach neuen Versionen.** Ab Version 0.3.5 öffnet ein
  Knopf unter „Über …“ die Downloadseite im Browser; ob sie neuer ist, vergleichen
  Sie selbst.
- **Eine Tabelle über mehrere Seiten braucht auf jeder Seite ihren Kopf**, und
  zwar an derselben Stelle (ab Version 0.3.4). Ein Übertrag muss zur bisherigen
  Summe passen, die Nummern müssen weiterzählen. Sonst wird die ganze Tabelle
  verworfen, auch wenn die erste Seite für sich lesbar wäre.
- **Die Bestellnummer wird nur aus eindeutigen Beschriftungen gelesen**, etwa
  „Ihre Bestellnummer“ (ab Version 0.3.4). Stehen zwei verschiedene da, bleibt
  das Feld leer. Die Kundenreferenz tragen Sie immer selbst ein.
- **Eine lange Beschreibungszeile oder Einheit kann die ganze Tabelle
  verwerfen.** Eine Bezeichnung darf ab Version 0.3.3 bis zur Beschriftung der
  nächsten Spalte reichen. Reicht ein Text weiter, ist die Zeile nicht mehr eindeutig einer Spalte zuzuordnen. Die Erkennung lehnt
  dann die gesamte Tabelle ab, statt zu raten.
- **Bereits erfasste Positionen werden nie ungefragt überschrieben.** Steht schon eine
  Zeile im Formular, bleibt die erkannte Tabelle draußen – vollständig. Die
  Meldung in Schritt 2 sagt dann ausdrücklich, wie viele erkannte Positionen
  aus diesem Grund nicht übernommen wurden.
- **Verkäufer und Käufer** werden nur zugeordnet, wenn es ein belastbares
  Signal gibt: die gespeicherte eigene Firmenvorlage oder ein Schlüsselwort
  wie "Rechnung an". Ohne beides bleiben die Felder leer. Vertauschte Parteien
  wären schlimmer als leere Felder.
- **Im Anschriftfeld ohne Beschriftung zählt genau ein Name.** Eine Anrede wie
  „Firma“ und eine Ansprechperson **nach** dem Firmennamen stören nicht. Zwei
  Firmenzeilen oder eine Person vor einer weiteren Zeile bleiben mehrdeutig;
  dann ist der Käufer von Hand einzutragen.
- **Ein bloßes „Datum:“ ist ein schwacher Hinweis.** Es füllt das
  Rechnungsdatum nur, wenn kein ausdrückliches Rechnungsdatum dasteht und alle
  solchen Angaben übereinstimmen. Bitte prüfen Sie den Wert.
- **„Das Rechnungsdatum entspricht dem Leistungsdatum“ ist oft ein fester
  Vordruck.** Ab Version 0.3.3 füllt der Satz das Leistungsdatum mit dem Zusatz
  „bitte prüfen“. Mit einer Einschränkung wie „sofern nicht anders angegeben“
  bleibt das Feld leer.
- **Ein Zahlungsziel in Tagen ergibt ab Version 0.4.1 ein Fälligkeitsdatum**, etwa
  „Zahlbar innerhalb von 14 Tagen“ oder „14Tg/3%/30“. Gezählt wird ab
  Rechnungsdatum bis zur Zahlung ohne Abzug, nie bis zum Ende der Skontofrist.
  Bitte prüfen Sie den Wert. „Nach Erhalt“, „sofort“, Werktage und zwei
  verschiedene Fristen bleiben leer.
- **„Problem melden“ sendet nichts** (ab Version 0.4.1). Der Text enthält keine
  Werte aus der Rechnung. Sie fügen ihn selbst in das öffentliche Formular auf
  GitHub ein und brauchen dafür ein Konto.
- **Das Land des Käufers wird nur aus einem eindeutigen Käuferkontext
  gelesen.** Steht es im Adressblock des Rechnungsempfängers, wird es
  vorgeschlagen; lässt es sich nicht belastbar zuordnen, bleibt das Feld leer,
  bis Sie es auswählen. Das Land des Verkäufers wird dabei nicht ersatzweise
  übernommen, und ein stilles "DE" gibt es nicht – es würde bei einem
  ausländischen Kunden eine formal gültige, inhaltlich falsche Rechnung
  ergeben.
- **Der aus der PDF gelesene Gesamtbetrag** dient dem Abgleich mit den
  erfassten Positionen. Er ist ein zweites, unabhängiges Signal – keine
  rechtliche Wahrheit. Eine Abweichung blockiert nichts, sie weist hin.
- **Alles bleibt örtlich.** Der Text wird im Arbeitsspeicher ausgewertet und
  danach verworfen. Er wird nicht gespeichert, nicht protokolliert und nicht
  übertragen. Es gibt keine Cloud-Auswertung und keinen externen Dienst.

## Ohne eindeutige Verkäuferkennung entsteht keine Rechnung

EN 16931 verlangt, dass der Empfänger den Rechnungssteller maschinell
identifizieren kann (BR-CO-26). Dafür genügt **eine** dieser drei Angaben:

- **USt-IdNr. (BT-31)**,
- **Registerkennung (BT-30)** – etwa die Handelsregisternummer,
- **Lieferanten- oder Kreditorennummer (BT-29)**, die Ihr Kunde Ihnen
  zugeteilt hat.

**Die Steuernummer (BT-32) genügt dafür nicht.** Sie ist eine zulässige
zusätzliche Angabe, aber keine Ersatzkennung – die Norm zählt sie an dieser
Stelle nicht mit. Fehlen alle drei, wird die Rechnung vor der Ausgabe
angehalten, statt eine Datei zu erzeugen, die erst der Empfänger beanstandet.

Die beiden zusätzlichen Kennungen werden unterschiedlich behandelt, und zwar
mit Absicht:

- Die **Registerkennung** gehört zum Firmenstamm. Sie steht in den
  Einstellungen und wird aus der gespeicherten Firmenvorlage vorbelegt.
- Die **Lieferanten- oder Kreditorennummer** gehört nicht dazu. Sie ist die
  Nummer, unter der ein bestimmter Kunde Sie führt; beim nächsten Kunden ist
  es eine andere. Sie steht deshalb nicht in den Einstellungen. Ab Version 0.7.0
  merkt die Anwendung sie auf Wunsch zusammen mit diesem einen Käufer.

**Gemerkte Käufer werden nur genau wiedererkannt**, über Name und Postleitzahl.
„Muster GmbH“ und „Muster GmbH & Co. KG“ sind zwei Käufer. Nach dem Wechsel auf
einen anderen Rechner oder ein anderes Windows-Konto ist die Liste leer.

**Keine der beiden wird aus der PDF erkannt.** Sie stehen auf Rechnungen an
wechselnden Stellen, oft ohne Beschriftung, und sind von Kunden-, Auftrags-
oder Bestellnummern nicht sicher zu unterscheiden. Eine geratene Kennung wäre
schlimmer als keine: Sie ginge unbemerkt in eine Rechnung, die formal gültig
aussieht und den falschen Absender ausweist.

## Rechnungen ohne Umsatzsteuer

Ab Version 0.3.2 fragt Schritt 2 die Begründung der Steuerbefreiung ab.

- **Auswählbar sind S, Z, E, AE, K und G**, innergemeinschaftliche Lieferungen (K)
  ab Version 0.7.0. Nicht steuerbare Umsätze (O) lassen sich nicht erzeugen,
  weil dafür Steuersatz und USt-IdNr. aus der XML entfallen müssten.
- **Ob eine innergemeinschaftliche Lieferung steuerfrei ist, prüft die Anwendung
  nicht.** Sie weist nur darauf hin, wenn Lieferland oder USt-IdNr. des Käufers
  nicht zu einem anderen EU-Staat gehören. Ob die USt-IdNr. gilt, erfahren Sie
  beim Bundeszentralamt für Steuern. Dreiecksgeschäfte und Fahrzeuglieferungen
  an Privatpersonen sind nicht vorgesehen.
- **Je Kategorie gibt es eine Begründung.** Zwei verschiedene Befreiungsgründe
  für steuerbefreite Positionen (E) gehören zusammen in ein Feld.
- **Aus der PDF wird nur der Hinweis auf § 19 UStG gelesen** (ab Version 0.3.3).
  Bei allen anderen Befreiungen sind Positionen und Begründung von Hand zu
  erfassen.

## Storno, Gutschrift und Schlussrechnung

Ab Version 0.5.0 lassen sie sich ausgeben. Grenzen dabei:

- Ein Storno nennt **eine** ursprüngliche Rechnung, nicht mehrere.
- „Gutschrift“ meint eine Erstattung an den Kunden. Das Gutschriftverfahren, bei dem
  der Kunde die Abrechnung schreibt, wird nicht unterstützt.
- Abschlags- und Schlussrechnungen bleiben gewöhnliche Rechnungen (Code 380).
  Sicherheitseinbehalt und Aufmaß werden nicht abgebildet.
- Die Anwendung prüft nicht, ob eine Anzahlung wirklich eingegangen ist und mit Steuer
  abgerechnet wurde. Fehlt sie in der Schlussrechnung, kann die Steuer doppelt
  geschuldet sein.
- Echte Belege aus anderen Programmen lagen nicht vor. Geprüft wurde mit
  nachgebauten.

## Keine Steuerberatung

Geprüft wird das **Format**, nicht die inhaltliche oder steuerliche
Richtigkeit. Ob ein Steuersatz stimmt, eine Befreiung zutrifft oder ein
Reverse-Charge-Fall vorliegt, entscheidet nicht die Anwendung.

Ebenso wenig prüft sie, ob die erfassten Daten der sichtbaren PDF
entsprechen. Das kann nur ein Mensch – deshalb die Pflichtbestätigung in
Schritt 3.

## Bewusst nicht enthalten

Rechnungserstellung, Nummernvergabe, Kundenverwaltung, Artikelstamm,
Buchhaltung, DATEV-Export, Mahnwesen, Zahlungsabgleich, Peppol, Portale,
Mandantenfähigkeit, Cloud, Mehrbenutzerbetrieb und OCR als maßgebliche
Quelle.
