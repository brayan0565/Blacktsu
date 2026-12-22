# Lancer Blacktsu

1. Extraire le dossier **complet** (ne pas lancer depuis l'archive).
2. Ouvrir `Jouer.cmd`.
3. Au premier lancement, indiquer le chemin de `game_scarlett_master.exe`
   (une installation du jeu que vous possedez deja). Le chemin est memorise
   dans `game-path.txt`. Pour le changer : `Jouer.cmd --changer`.

Conserver les fichiers du jeu dans leur dossier d'origine : Blacktsu ne les copie pas.

Ce depot fournit la couche de compatibilite, ses bibliotheques Direct3D et FSR,
des shaders de remplacement, les outils de conversion et une configuration.
Les donnees du jeu, les sauvegardes, les caches et les journaux locaux ne sont
pas inclus. En cas de probleme, consulter `logs\jeu.log`.

## Reglages

- Resolution (defaut 1280x720) : `run-Blacktsu.cmd "<chemin du jeu>" 1600x900`.
- FSR : modifier `LARP_UPSCALER_SCALE` dans `run-Blacktsu.cmd`
  (0.50 par defaut ; plus bas = plus de fps, image moins nette).
- Controles : `bindings.ini`.
- Lumiere ambiante : `ambient-live.txt` (rechargee pendant le jeu).

Les anciens profils `Jouer-FPS`, `Jouer-Minimum` et `Jouer-Stable` ont ete retires
de cette version : leurs scripts n'etaient pas fournis. Le dossier `data-minimum/`
(reglages graphiques bas) est conserve a titre de reference.
