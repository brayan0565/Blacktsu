# Blacktsu

**Francais** | [English](#english)

Blacktsu est un **fork** de [PascalVODKA](https://github.com/CheatoOfficial/pascalvodka)
(lui-meme base sur [VODKA](https://github.com/skuza-oss/vodka) et larp) : une couche de
compatibilite qui permet d'executer sur PC Windows un build **Xbox Series** d'un titre
(`game_scarlett_master.exe`). Il cible les cartes anciennes sans mesh shaders ni ray tracing
materiel (famille GTX 10, par exemple GTX 1060 6 Go).

> **Ce depot ne contient aucun fichier du jeu et n'est pas le jeu.**
> Vous devez fournir vous-meme le fichier du jeu, obtenu legalement.
> Ce projet n'est affilie ni a Rockstar Games ni a Take-Two. Les marques appartiennent a leurs proprietaires.

## Utilisation rapide

1. Extraire l'archive complete sur un volume NTFS.
2. Lancer `Jouer.cmd` et indiquer le chemin de `game_scarlett_master.exe`.

Details et reglages : [LANCEMENT.md](LANCEMENT.md).

## Performances (non verifiees independamment)

Resultats rapportes par l'auteur sur GTX 1060 6 Go, jeu seul au premier plan :

| Situation | FPS |
|---|---|
| Interieur | 28-30 |
| Exterieur (monde ouvert) | 20-25 |
| Avec Discord + OBS ouverts | 23-27 (interieur), 15-19 (exterieur) |

Ces chiffres dependent du CPU, des drivers et des reglages (par defaut : 1280x720, FSR 50 %).
La carte peut chauffer 2 a 3 degres de plus que d'habitude.

## Ce qui vient d'ailleurs

La quasi-totalite du travail technique (emulation des mesh shaders, eclairage indirect de
remplacement, generation d'images, FSR, etc.) vient des projets amont. La liste complete est dans
[CREDITS.md](CREDITS.md). Merci a leurs auteurs.

## Licence et code source

Le projet est sous **GPL-3.0** ([LICENSE](LICENSE)). Les binaires sont fournis avec leurs
sources : voir [SOURCE.md](SOURCE.md). Les composants tiers gardent leurs licences
([meshemu/THIRD_PARTY_NOTICES.md](meshemu/THIRD_PARTY_NOTICES.md), dossier `licenses/`).

## Verifier les fichiers

`SHA256SUMS.txt` contient l'empreinte des binaires. Sous PowerShell :
`Get-FileHash .\Blacktsu.exe -Algorithm SHA256`.

---

## English

Blacktsu is a **fork** of [PascalVODKA](https://github.com/CheatoOfficial/pascalvodka)
(itself based on [VODKA](https://github.com/skuza-oss/vodka) and larp): a compatibility layer
that runs an **Xbox Series** build of a title (`game_scarlett_master.exe`) on Windows PCs. It targets
older GPUs without hardware mesh shaders or ray tracing (GTX 10 series, e.g. GTX 1060 6 GB).

> **This repository contains no game files and is not the game.**
> You must supply your own, legally obtained copy. Not affiliated with Rockstar Games or Take-Two.

**Quick start:** extract the full archive to an NTFS volume, run `Jouer.cmd`, and enter the path to
`game_scarlett_master.exe`. See [LANCEMENT.md](LANCEMENT.md).

**Performance (author-reported, not independently verified), GTX 1060 6 GB, game alone:**
indoors 28-30 fps, outdoors 20-25 fps; with Discord + OBS open, 23-27 fps indoors and 15-19 fps outdoors.
Defaults: 1280x720, FSR 50 %. The GPU may run 2-3 degrees hotter than usual.

**Credits:** most of the technical work comes from upstream projects, see [CREDITS.md](CREDITS.md).
**License:** GPL-3.0, source information in [SOURCE.md](SOURCE.md). Checksums in `SHA256SUMS.txt`.
