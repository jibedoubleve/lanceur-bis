# Tips & trucs

## Hoe stel je een geplande taak in?


Als je problemen hebt bij het instellen van een geplande taak om de applicatie bij het aanmelden te starten, kan dat aan de standaardinstellingen van de taak liggen.

### Oplossing

Je kunt dit probleem oplossen door de instellingen van de geplande taak aan te passen:

1. Open het Startmenu, typ **"Taakplanner"** en kies de bijbehorende optie.

   ![Startmenu](../../assets/images/usermanual/scheduled_task_start_menu.png)

2. Zoek de taak met de naam **"Lanceur - Autorun at startup"**.
3. Klik er met de rechtermuisknop op en kies **Eigenschappen**.

    ![Geplande taak](../../assets/images/usermanual/scheduled_task.png)

1. Ga naar het tabblad **Voorwaarden**.
2. Vink **"De taak alleen starten als de computer op netstroom werkt"** uit.
3. Klik op **OK** om de wijzigingen op te slaan.

Zo zou de geplande taak correct moeten starten bij het aanmelden.

## AI-tools van een IDE die vanuit Lanceur is gestart, starten niet ("cannot start the supervisor")

### Symptoom

Een applicatie die vanuit Lanceur is gestart (bijvoorbeeld Rider met zijn contextuele AI-assistent) mislukt met:

`air-session: cannot start the supervisor: the job of this process does not let the supervisor break away, and a supervisor in that job would end with it (process)`

Dezelfde applicatie, normaal gestart (Startmenu, Verkenner), werkt wel.

### Oorzaak

Lanceur wordt bij het aanmelden gestart door een geplande taak. Processen die door de Taakplanner worden gestart, draaien in een Windows-*job object*. Alles wat Lanceur start erft dat over, en deze job laat onderliggende processen er niet uit ontsnappen (`CREATE_BREAKAWAY_FROM_JOB`).

Sommige tools, zoals `air-session` (de AI-backend van Rider), moeten een proces starten dat langer leeft dan zijn ouder. Ze weigeren daarom te starten in deze job. Het probleem verscheen na een update van die tool, terwijl de manier waarop Lanceur start niet was veranderd.

### Oplossing

Start Lanceur bij het aanmelden via het register (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`) in plaats van via een geplande taak: installeer Lanceur opnieuw en kies **De applicatie starten via het register** (zie [Installatie](nl/pages/install/1.install.md)). Lanceur draait dan niet meer in de job van de Taakplanner, en de applicaties die het start ook niet.

### Hoe controleer je het?

- Procesketen: `svchost (Schedule) → Lanceur.Ui.WPF.exe → applicatie`. Staat `svchost` (Schedule) bovenaan de keten, dan is Lanceur gestart door een geplande taak.
- `IsProcessInJob` geeft `true` terug voor Lanceur en voor de applicaties die het heeft gestart.
- Als je de applicatie buiten Lanceur start, verdwijnt de fout.
