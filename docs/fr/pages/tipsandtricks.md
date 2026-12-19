# Astuces

## Comment configurer une tâche planifiée ?

Si vous rencontrez des problèmes lors de la configuration d'une tâche planifiée pour démarrer l'application à l'ouverture de session, cela peut être dû aux paramètres par défaut de la tâche.

### Solution

Vous pouvez résoudre ce problème en modifiant les paramètres de la tâche planifiée :

1. Ouvrez le menu Démarrer et tapez **"Planificateur de tâches"**, puis sélectionnez l'option correspondante.

   ![Menu Démarrer](../../assets/images/usermanual/scheduled_task_start_menu.png)

2. Localisez la tâche nommée **"Lanceur - Autorun at startup"**.
3. Faites un clic droit dessus et sélectionnez **Propriétés**.

    ![Tâche planifiée](../../assets/images/usermanual/scheduled_task.png)

4. Allez dans l'onglet **Conditions**.
5. Décochez **"Démarrer la tâche uniquement si l'ordinateur est alimenté par le secteur"**.
6. Cliquez sur **OK** pour enregistrer les modifications.

Cela devrait garantir que la tâche planifiée s'exécute correctement à l'ouverture de session.

## Les outils IA d'un IDE lancé depuis Lanceur ne démarrent pas (« cannot start the supervisor »)

### Symptôme

Une application lancée depuis Lanceur (par exemple Rider et son aide IA contextuelle) échoue avec :

`air-session: cannot start the supervisor: the job of this process does not let the supervisor break away, and a supervisor in that job would end with it (process)`

La même application lancée normalement (menu Démarrer, Explorateur) fonctionne.

### Cause

Lanceur est démarré à l'ouverture de session par une tâche planifiée. Les processus lancés par le Planificateur de tâches tournent dans un *job object* Windows. Tout ce que Lanceur lance en hérite, et ce job ne laisse pas les processus enfants en sortir (`CREATE_BREAKAWAY_FROM_JOB`).

Certains outils, comme `air-session` (le backend IA de Rider), doivent démarrer un processus qui survit à son parent. Ils refusent donc de démarrer dans ce job. Le problème est apparu après une mise à jour de cet outil, alors que Lanceur n'avait pas changé de façon de démarrer.

### Solution

Démarrer Lanceur à l'ouverture de session par la base de registre (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`) plutôt que par une tâche planifiée : réinstallez Lanceur et choisissez **Démarrer l'application via le registre** (voir [Installation](fr/pages/install/1.install.md)). Lanceur ne tourne alors plus dans le job du Planificateur, et les applications qu'il lance non plus.

### Comment le vérifier

- Chaîne de processus : `svchost (Schedule) → Lanceur.Ui.WPF.exe → application`. Si `svchost` (Schedule) est en tête de chaîne, Lanceur a été démarré par une tâche planifiée.
- `IsProcessInJob` renvoie `true` pour Lanceur et pour les applications qu'il a lancées.
- Lancer l'application hors de Lanceur fait disparaître l'erreur.
