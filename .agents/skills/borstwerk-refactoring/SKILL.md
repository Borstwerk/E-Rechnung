---
name: borstwerk-refactoring
description: Bestehenden Code für BorstWerk bewerten und bei unverändertem Verhalten überarbeiten. Verwenden, wenn Code aufgeräumt, zerlegt, vereinfacht oder nach Clean-Code-Prinzipien geprüft werden soll. Nicht für neue Funktionen, Fehlersuche oder Diff-Reviews.
---

# BorstWerk Refactoring

Ziel ist Code, der leichter zu verstehen und zu ändern ist, **ohne dass sich sein Verhalten ändert**. „So lassen“ ist ein vollwertiges Ergebnis.

## Einordnung in die Gates

- **Bewerten** gehört zu Gate 1/2 und ändert keinen Code. Ergebnis ist ein Vorschlag.
- **Umbauen** gehört zu Gate 3 und braucht eine Requirement-ID und einen freigegebenen Plan.
- Der fertige Diff geht mit `borstwerk-code-review` durch Gate 4.

## 1. Nutzen belegen

Mindestens ein Grund muss konkret zutreffen:

- eine anstehende Änderung wird dadurch einfacher;
- die Stelle ist kompliziert **und** wird oft geändert (`git log -L` auswerten, nicht schätzen);
- dieselbe Fachregel steht an mehreren Stellen;
- eine wichtige Eigenschaft ist wegen der Struktur nicht prüfbar;
- es gab Fehler wegen der Struktur;
- der Code ist nachweislich unbenutzt.

Zeilenzahl, Geschmack oder „Prinzip verletzt“ allein genügen nicht.

## 2. Fragen an den Code

| Prinzip | Frage | Lieber lassen, wenn |
|---|---|---|
| Einfach halten (KISS) | Ist ohne Vorwissen klar, was hier passiert? | die Fachregel selbst so verzweigt ist |
| Keine Wiederholung (DRY) | Müsste eine Regeländerung an mehreren Stellen erfolgen? | sich Stellen aus verschiedenen Gründen ändern |
| Ablauf und Arbeit trennen (IOSP) | Mischt eine Methode eigene Logik mit Aufrufen eigener Methoden? | sie kurz und auf einen Blick klar ist |
| Eine Abstraktionsebene (SLA) | Stehen Fachschritte neben Index- oder Textarbeit? | der neue Name nur den Code nachspräche |
| Eine Verantwortung (SRP) | Gibt es zwei unabhängige Änderungsgründe? | es nur viele Zeilen für einen Grund sind |
| Interna verbergen | Ist mehr sichtbar oder veränderbar als nötig? | die Schnittstelle zugesagt ist |
| Keine Überraschungen | Tut eine Abfrage nebenbei etwas? Wird ein Fehler verschluckt? | die Korrektur Verhalten ändert; dann eigene Anforderung |
| Nur Nötiges (YAGNI) | Gibt es für die Abstraktion schon einen zweiten Fall? | – |

Bei Widerspruch gilt: gleiches Verhalten, dann Projektentscheidungen, dann Verständlichkeit, dann eine Verantwortung, dann keine Wiederholung, zuletzt Erweiterbarkeit.

## 3. Verhalten absichern

1. Ausgangsstand festhalten, Build und Tests grün.
2. Benennen, was gleich bleiben muss: Ergebnisse, Dateiformate, Schnittstellen, Meldungstexte und Fehlernummern, Reihenfolge, Rundung, Nebenwirkungen.
3. Brechprobe je betroffener Regel. Rot werden muss ein **Test**; ein Übersetzungsfehler zählt nicht.
4. Lücken vorher mit Tests für das heutige Verhalten schließen, als eigener Commit.

## 4. Umbauen

- Eine Art von Änderung je Commit: umbenennen, verschieben, herauslösen, zusammenführen oder entfernen.
- Erst vollständig verschieben, dann verändern.
- Werkzeuge der Entwicklungsumgebung nutzen. Kein blindes Suchen und Ersetzen: Es trifft auch Zeichenketten, Feldpfade und XAML-Bindungen.
- Jeder Commit baut, ist grün und einzeln rücknehmbar.
- Kommentare mit einer Begründung wandern mit.
- Gefundene Fehler melden, nicht still mitbeheben.
- Anderes Auffälliges in das Backlog, nicht in denselben Diff.

**Anhalten**, wenn sich Verhalten, Schnittstelle oder gespeichertes Format ändern müsste, eine gültige Decision im Weg steht, eine neue Abhängigkeit nötig wäre oder der Umfang wächst.

## 5. Nachweis

- Alle Tests, Build und Formatprüfung grün.
- Kein erwartetes Ergebnis in bestehenden Tests geändert.
- Dieselben Brechproben schlagen danach wieder an.
- Feste Ausgaben wie Golden Master sind unverändert.
- Der Grund aus Schritt 1 ist tatsächlich eingetreten.

## Ausgabe

Beim Bewerten je Befund: Fundstelle, Schaden heute, kleinster Schritt und genau eine Empfehlung – **jetzt**, **bei der nächsten Änderung dort** oder **so lassen**.

Beim Umbauen: Grund, was gleich blieb, Commits, Nachweise, gefundene Fehler und was nicht geprüft wurde.

Allgemeine Fassung mit weiteren Prinzipien: `Programmieren/Skills/refactoring` in [Borstwerk/KI-Regeln](https://github.com/Borstwerk/KI-Regeln).
