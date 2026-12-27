# Onglet Manette

Les vues utilisent les fichiers 1.png et 2.png de la racine. Les cases deviennent cliquables et leur texte change sur place. Cliquer sur une case ouvre la capture. Échap annule, Suppr retire l’affectation et un doublon entre deux commandes Xbox affiche un avertissement après la sauvegarde. Un même raccourci reste maintenu si deux commandes actives l’utilisent.

Les clés `Xbox.Button…` de `bindings.ini` servent au profil Xbox. Les raccourcis du jeu restent dans les clés existantes. ZQSD et WASD remplacent les quatre directions du stick gauche. Réinitialiser restaure les valeurs par défaut avec le mode de déplacement sélectionné.

## Installation et compilation

À la racine de Blacktsu, placer l’exécutable à côté de `Jouer.cmd`. Pour compiler, copier les sources dans `Lanceur` puis exécuter dans PowerShell depuis la racine.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Lanceur\Compiler.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Lanceur\Compiler.ps1 -Tests
```

| Fichier dans Lanceur | Rôle |
| --- | --- |
| PadEditor.cs | Schémas, éditeur et conversion des affectations |
| Fenetre.xaml et Launcher.cs | Intégration de l’onglet |
| Xbox.cs | Lecture des deux sticks et envoi des commandes |
| Compiler.ps1 et Tests.cs | Compilation et vérifications |

## Tests manuels

1. Réinitialiser. Vérifier A/B/X/Y → K/L/J/I, View/Menu → &/é en AZERTY et 1/2 en QWERTY, puis les quatre flèches de la croix.
2. Sur la vue de dos, vérifier RT/LT → clic gauche/droit, RB → Entrée et LB → Tab.
3. Vérifier les quatre directions et les diagonales du stick gauche en ZQSD puis en WASD. Vérifier que le stick droit démarre sans affectation, puis affecter et tester ses quatre directions.
4. Capturer une lettre et chacun des cinq boutons de souris, annuler avec Échap puis retirer avec Suppr. Affecter deux cases à la même touche et vérifier que l’avertissement s’affiche et que les deux valeurs sont enregistrées.
5. Avec le profil activé, vérifier le changement en cours de jeu. Débrancher la manette pendant un appui puis la rebrancher. Vérifier le relâchement des commandes et l’état de connexion.
6. Fermer puis rouvrir le lanceur. Vérifier la persistance des valeurs et les raccourcis de l’onglet Clavier et souris. Réinitialiser en WASD puis en ZQSD.
7. Réduire la fenêtre à sa hauteur et à sa largeur minimales. Faire défiler jusqu’à la vue de dos et vérifier que les cases restent accessibles.
