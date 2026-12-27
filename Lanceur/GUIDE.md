# Blacktsu Launcher

Le lanceur Windows x64 est écrit en C# avec WPF et .NET Framework. Les schémas sont interactifs. Voir le [guide Manette](MANETTE.md). Le jeu et les bibliothèques de Blacktsu restent dans leurs dossiers actuels.

## Lancer le jeu

1. Ouvrir `Blacktsu Launcher.exe` à côté de `Jouer.cmd`. Le lanceur reprend le chemin existant.
2. Dans **Lancer**, utiliser **Parcourir** pour choisir `game_scarlett_master.exe`. Le choix est enregistré immédiatement. Pour coller un chemin, le valider avec **Entrée** ou **Enregistrer**.
3. Un double-clic sur `Jouer.cmd` ouvre aussi ce menu. Cliquer sur **Jouer** pour lancer le jeu. **Ctrl + Alt + M** rappelle ou réduit la fenêtre du menu pendant la partie. Utiliser **Alt + Tab** si le raccourci est occupé. La commande `Jouer.cmd --direct` lance le jeu sans menu.
4. Utiliser **Clavier et souris** pour remplacer une touche, lui ajouter une alternative avec **+** ou la retirer. Le bouton **Relire le fichier** récupère les modifications externes.
5. Dans **Terminal GPU**, choisir Stable, Léger, Équilibré ou Qualité, puis régler la résolution et le MVFG 2× séparément. Les profils modifient le FSR, les textures, la netteté, la distance, le flou, les ombres, les volumes, l’eau, les reflets et les particules. Les autres choix restent inchangés. Relancer le jeu pour appliquer les réglages graphiques. `Jouer.cmd --sans-fg` désactive le MVFG pour une session. `Jouer.cmd --changer` force le choix du fichier.

## Profil Xbox

Dans **Manette**, activer le profil puis laisser le lanceur ouvert, éventuellement réduit. Le double-clic sur `Jouer.cmd` seul ne démarre pas le lanceur. La première manette XInput disponible est utilisée. Le profil est désactivé au premier démarrage. La zone morte circulaire vaut 20 % et le seuil des gâchettes 30 %. Le choix ZQSD ou WASD modifie immédiatement les lettres envoyées.

Le bouton **Aligner les déplacements du jeu** met les quatre actions de déplacement de `bindings.ini` en accord avec le stick après confirmation. Vérifier les doublons éventuels, notamment Q sur RB. Les autres touches du profil sont fixes. Les actions accomplies dans le jeu dépendent de ses propres raccourcis. Par exemple, avec les affectations d’origine, K correspond à LookDown.

Par défaut, seul Blacktsu au premier plan reçoit les commandes. Pour vérifier les lettres dans le Bloc-notes, cocher temporairement **Autoriser aussi les autres applications au premier plan**. Ce choix persiste. Le décocher après le test pour éviter des frappes ou des clics involontaires ailleurs. Le lanceur exclut ses propres fenêtres. Utiliser le même niveau de privilèges pour le lanceur et le jeu.

La lecture XInput se fait dans un fil séparé. Le lanceur utilise la disposition de la fenêtre active et SendInput. Chaque touche ou clic reste maintenu jusqu’au relâchement. Les flèches utilisent le drapeau étendu. Le profil libère aussi les commandes lors d’une désactivation, d’un changement de fenêtre ou de mode, d’une déconnexion ou d’une fermeture normale. Blacktsu peut recevoir les boutons natifs en parallèle. Si une action se produit en double, comparer avec le profil désactivé. Le lanceur ne masque pas la manette physique.

## Tests manuels

Ouvrir **Manette** pour vérifier les témoins. Ensuite, contrôler les sorties dans une application de test au premier plan avec le profil actif. Vérifier chaque appui, le maintien et le relâchement. Utiliser les dispositions françaises et américaines standard sans Maj ni verrouillage des majuscules.

| Commande | Sortie attendue |
| --- | --- |
| A | K |
| B | L |
| X | J |
| Y | I |
| View / Affichage | & sur AZERTY, 1 sur QWERTY, rangée du haut |
| Menu | é sur AZERTY, 2 sur QWERTY, rangée du haut |
| Croix haut | Flèche haut |
| Croix bas | Flèche bas |
| Croix gauche | Flèche gauche |
| Croix droite | Flèche droite |
| RT | Maintien du clic gauche |
| LT | Maintien du clic droit |
| RB | Entrée |
| LB | Tabulation |
| Stick gauche vers le haut | Z en ZQSD, W en WASD |
| Stick gauche vers la gauche | Q en ZQSD, A en WASD |
| Stick gauche vers le bas | S |
| Stick gauche vers la droite | D |
| Quatre diagonales | Deux directions simultanées, par exemple Z + D ou W + D |
| Stick droit, L3, R3, Xbox, Partage | Aucune sortie du profil. Windows ou le jeu peuvent y réagir directement. |

- Maintenir A et RT, relâcher A puis RT. Vérifier un seul événement d’appui et de relâchement de chaque commande.
- Tester le centre du stick, puis franchir la zone morte. Tester chaque gâchette de part et d’autre du seuil. Changer les deux valeurs et recommencer.
- Changer de mode, désactiver le profil, changer de fenêtre, débrancher puis rebrancher la manette et fermer le lanceur pendant un maintien. Vérifier à chaque étape qu’aucune touche ni aucun clic ne reste bloqué.
- Rouvrir le lanceur, vérifier les réglages et confirmer en jeu les effets des options graphiques. Tester aussi le lancement direct avec chemin enregistré puis après **Oublier le chemin**.

## Sources et compilation

Depuis la racine du dossier Blacktsu, dans Windows PowerShell avec .NET Framework 4.8 x64 installé, exécuter les commandes suivantes. Aucun paquet à télécharger.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Lanceur\Compiler.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Lanceur\Compiler.ps1 -Tests
& '.\Blacktsu Launcher.exe'
```

La première commande recrée le lanceur à la racine. Fermer une instance déjà ouverte avant de démarrer la nouvelle version. La deuxième commande lance les tests isolés, sans démarrer le jeu ni envoyer de frappes. Elle produit les aperçus `Lanceur/test-0.png` à `test-3.png`. Les dispositions vérifiées dépendent des claviers installés dans Windows.

| Fichier | Fonction |
| --- | --- |
| `Choisir-Jeu.ps1` | Sélection commune du jeu et prise en compte de la résolution et de MVFG pour Jouer.cmd |
| `Lanceur/Fenetre.xaml` et `Lanceur/Launcher.cs` | Interface, chemin, lancement et profil |
| `Lanceur/Controls.cs` | Éditeur de touches et options graphiques |
| `Lanceur/Config.cs` | Lecture et écriture des fichiers de configuration |
| `Lanceur/Xbox.cs` | XInput, zones, conversion des lettres et SendInput |
| `Lanceur/1.png` et `Lanceur/2.png` | Schémas de référence |
| `Lanceur/Compiler.ps1` | Compilation de l’exécutable et des tests |
| `Lanceur/Tests.cs` et `Lanceur/Test-Chemin.ps1` | Tests du profil, de l’interface et du lancement |
| `LANCEMENT.md`, `Lanceur/GUIDE.md`, `.gitignore` | Documentation et sélection des fichiers suivis |

Les préférences personnelles sont enregistrées dans `game-path.txt` et `lanceur.json`. Les touches et les réglages avancés restent dans `bindings.ini` et `data/7952987A/settings.ini`. Une copie portant le suffixe `.avant-lanceur` est conservée avant la première modification de chaque fichier INI existant.
