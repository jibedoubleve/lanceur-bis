# Handleiding

## Wat is het en hoe werkt het?

Een alias is een sleutelwoord dat aan een applicatie gekoppeld is. Wanneer gebruikers het typen, start de applicatie zoals ingesteld.

![Alias starten](../../../assets/images/usermanual/start_alias.png)

Maak een lijst met snelkoppelingen, stel ze in en win tijd door gewoon de snelkoppeling te typen en op `ENTER` te drukken.

Om het venster te tonen, is de standaardsneltoets `Ctrl + Alt + Space`.

> **Opmerking:** `Ctrl + Alt` werkt op dezelfde manier als [AltGr](https://nl.wikipedia.org/wiki/AltGr).

Wanneer je de sneltoets gebruikt, verschijnt er een venster:

1. Typ in het zoekvak het sleutelwoord dat je wilt uitvoeren.
2. Terwijl je typt, zie je de resultaten die overeenkomen met je invoer (punt 2).
3. Druk op `ENTER` om het eerste item in de lijst uit te voeren.
4. Je kunt ook klikken op het item dat je wilt uitvoeren.

## Wat is een opdrachtregel?

Een opdrachtregel is zo opgebouwd:

> `commando` [spatie] `parameters`

- De tekst vóór de eerste spatie is het **commando**: de actie die uitgevoerd wordt.
- Alles na de eerste spatie zijn de **parameters**, die het gedrag van het commando aanpassen.

Als het commando begint met een van de volgende tekens:
`$ & | @ # ) § ! { } - _ \ + * / = < > ; : %`
dan wordt het eerste teken als het **commando** beschouwd en de rest als de **parameters**.

Als je bijvoorbeeld een zoekcommando voor Google zo hebt ingesteld:

| Sleutelwoord | Bestandsnaam                                |
| ------------ | ------------------------------------------- |
| search       | https://www.google.com/search?hl=nl&q=\$W\$ |

dan typ je dit om "_vliegtuig_" op te zoeken in Google:

`search vliegtuig`.

> Het gebruik van `$W$` wordt [HIER](nl/pages/usermanual/2.keywords-macros-wildcards.md) uitgelegd.
