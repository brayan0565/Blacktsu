# Lancer Blacktsu
     
Sur Windows, extraire le dossier complet ou cloner le depot, puis ouvrir Jouer.cmd.
A la premiere ouverture, indiquer le chemin de game_scarlett_master.exe dans
une installation de jeu existante. Conserver les fichiers du jeu dans leur
dossier d'origine.
     
Le depot fournit Blacktsu, ses bibliotheques Direct3D et FSR, ses shaders de
remplacement, les outils de conversion et la configuration enregistree.
Les donnees du jeu, les parties, les caches et les journaux locaux sont exclus.

## Profils de performances

Jouer.cmd et Jouer-Stable.cmd demandent le chemin du jeu au premier lancement. Ensuite,
fermer le jeu et lancer un des profils suivants.

- Jouer-FPS.cmd utilise le FSR a 40 %.
- Jouer-Minimum.cmd utilise FSR Ultra Performance et des details plus bas.
- Jouer-Stable.cmd reduit aussi la distance d affichage et les pietons d ambiance.
  Si la chaussee disparait, revenir a Jouer-Minimum.cmd.

Les profils Minimum et Stable partagent les sauvegardes du profil principal.
Ils creent les jonctions locales au premier lancement. Utiliser un dossier
accessible en ecriture sur un volume NTFS.
