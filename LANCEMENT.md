# Lancer Blacktsu

1. Extraire le dossier **complet** (ne pas lancer depuis l'archive).
2. Ouvrir `Jouer.cmd`. Le jeu demarre directement en 1280x720 avec FSR a 40 % et MVFG 2x.
3. Si le chemin manque ou ne fonctionne plus, le lanceur cherche `game_scarlett_master.exe` a cote de `Jouer.cmd`, dans les sous-dossiers `jeu` et `game`, puis dans le dossier parent. Sinon, indiquer le chemin complet une fois. Utiliser `Jouer.cmd --changer` pour le modifier.

`Push-Main.cmd` publie sur `brayan0565/Blacktsu` depuis la branche locale `main`. Il enregistre tous les changements Git, suppressions comprises, puis envoie aussi les commits en attente. Les nouveaux fichiers ignores restent locaux.

Conserver les fichiers du jeu dans leur dossier d'origine : Blacktsu ne les copie pas.

Ce depot fournit la couche de compatibilite, ses bibliotheques Direct3D et FSR,
des shaders de remplacement, les outils de conversion et une configuration.
Les donnees du jeu, les sauvegardes, les caches et les journaux locaux ne sont
pas inclus. En cas de probleme, consulter `logs\jeu.log`.

## Generation d'images sur GTX 10

`Jouer.cmd` demande MVFG en 2x avec FSR. Entre deux images rendues par le jeu,
MVFG essaie d'ajouter une image intermediaire. A 15 FPS de rendu, la cible est
donc de 30 FPS affiches si le GPU garde le meme rythme. La reactivite des
commandes depend toujours du rendu du jeu. Le plafond de 30 FPS concerne
le rendu avant interpolation.

F9 affiche le panneau de performances. Compare la meme scene en mouvement
apres le chargement. En cas de traces ou de saccades, ferme le jeu et lance
`Jouer.cmd --sans-fg` pour retrouver le rendu d'origine pendant cette session.
Le lancement suivant reactive MVFG 2x.

## Reglages

- Le script ignore les preferences de l'ancien lanceur.
- Le rendu interne cible 512x288 avec FSR a 40 %.
- Les commandes sont enregistrees dans `bindings.ini`.
- La lumiere ambiante est ajustable dans `ambient-live.txt`.

Les anciens profils `Jouer-FPS`, `Jouer-Minimum` et `Jouer-Stable` ont ete retires
de cette version : leurs scripts n'etaient pas fournis. Le dossier `data-minimum/`
(reglages graphiques bas) est conserve a titre de reference.
