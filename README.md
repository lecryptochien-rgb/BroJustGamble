# BroJustGamble — récupération NightShift

Cette branche privée contient les deux archives originales, découpées uniquement pour le transfert. **Ne pas fusionner cette branche dans `main`.**

1. Télécharge le ZIP de cette branche (**Code → Download ZIP**).
2. Dans l’Explorateur Windows, clic droit sur le ZIP → **Extraire tout**.
3. Dans le dossier extrait, ouvre `Preparer-les-fichiers.cmd`. Le script reconstitue les deux ZIP, vérifie leurs empreintes SHA-256 et les extrait dans `Fichiers`. Il ne télécharge rien, n’installe rien et n’écrase pas un dossier `Fichiers` existant.
4. **Jouer sans Unity** : ouvre `Fichiers/Jeu/Visite.html` dans Chrome ou Edge. ZQSD pour bouger, souris pour regarder, E pour interagir.
5. **Ouvrir le projet Unity** : dans Unity Hub, ajoute le dossier `Fichiers/Unity/BroJustGamble`, puis ouvre `Assets/Scenes/NightShift.unity`. Le projet de cette archive a été enregistré avec **6000.0.62f1**. Si tu fais une mise à niveau, fais-la sur une copie de ce dossier.
