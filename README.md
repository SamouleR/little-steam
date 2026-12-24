# Little Steam – Carnet d'ombres

![Anis la théière poursuivie par les fourmis](docs/affiche.jpg)

Un jeu de puzzle 3D original, fait avec Unity. Dans une cuisine réaliste, **Anis**, une petite théière rouge, veut remplir sa tasse. La tasse est en haut du mur, et il n'y a pas d'escalier : il faut le fabriquer avec des **ombres**.

**Jouer dans le navigateur** : https://littlesteam.ralaikoa.com (sur ordinateur, au clavier ou à la manette)

« Petite Vapeur » est l'ancien nom du jeu. Il reste dans les noms de dossiers.

## Le teaser

[![Aperçu animé du teaser : cliquer pour voir la vidéo](docs/teaser.gif)](https://cdn.jsdelivr.net/gh/SamouleR/little-steam@main/docs/teaser.mp4)

**[Voir le teaser avec le son](https://cdn.jsdelivr.net/gh/SamouleR/little-steam@main/docs/teaser.mp4)** (1 min 11). Tout est filmé dans le jeu : Anis, les mécanismes, les quatre petites bêtes et la tasse enfin remplie.

## L'idée

1. Une lampe éclaire la table et projette sur le mur l'ombre de ce qui est posé dessus.
2. Anis change cette ombre avec sa vapeur : elle tourne un plateau, gonfle des petits pains ou fait fondre du sucre.
3. Quand l'ombre est bien orientée, de la vraie nourriture sort du mur : tartines, brioche, sucre glacé ou bougies.
4. Anis monte dessus, sur un chemin sans aucun vide, et rejoint la table suivante, puis sa tasse.

![Les quatre recettes](docs/recettes.jpg)

## Ce qu'il y a dans le jeu

| Recette | Moment | Sa mécanique | Ce qui sort du mur |
|---|---|---|---|
| 1. Le petit-déjeuner | 8 h | **Apprendre les ombres** : un plateau à tourner, un grille-pain qui soulève Anis, des bols à empiler | Tartines grillées, crêpes |
| 2. Le grand déjeuner | 12 h 30 | **Jouer avec le poids** : des pains à faire gonfler au four, une balance à équilibrer (Anis pèse aussi), un robinet à fermer à temps | Brioche dorée, plateaux de porcelaine |
| 3. L'heure du goûter | 16 h 30 | **Changer la matière** : du sucre à fondre, des sirops qui colorent la lumière, un présentoir à coller au caramel | Sucre glacé, gelée |
| 4. Le dîner aux lampes | 20 h 30 | **Maîtriser la lumière** : une bougie à pousser, de la cire qui garde l'ombre, une cloche d'argent qui la retourne | Cierges, bougies, cire |

- **Douze tables, douze mécaniques** : chaque étape apporte la sienne, puis la mélange avec la précédente. Toutes les recettes sont ouvertes dès le début.
- **Une flèche blanche** au sol montre toujours où aller, mais jamais combien de fois souffler.
- **Une mécanique par recette**, qui se complique de table en table.
- **Quatre petites bêtes** : la fourmi, le scarabée, la guêpe et la souris voleuse.
- **À trouver** : trois sucres et des éclats d'or par recette, et huit défis facultatifs à cloche dorée. Les cloches et les éclats trouvés sont comptés en bas des menus.
- **Quatre surprises** cachées, une par recette.

![Le menu : quatre recettes et le livre](docs/menu.jpg)

<details>
<summary>Voir les surprises (attention, ça dévoile tout)</summary>

Souffler deux fois à côté de l'œuf (recette 1), de la cocotte (recette 2), du gâteau (recette 3) et du poulet rôti (recette 4). Les quatre donnent une couronne à Anis.

![Les quatre surprises](docs/surprises.jpg)

</details>

## Les commandes

| Action | Clavier / souris | Manette Xbox |
|---|---|---|
| Marcher | ZQSD ou flèches | Stick gauche |
| Sauter | Espace | A |
| Bouffée, à garder enfoncée : tourner un plateau, gonfler un pain, renverser un insecte | V | B |
| Jet brûlant : chasser un insecte | X | X |
| Tourner la vue | Glisser la souris, A / E | Stick droit |
| Changer de vue | Molette ou C | Y |
| Pause | Échap | Menu |
| Recommencer | R | |

Les règles complètes (insectes, défis, mécanismes) sont dans [LISEZMOI.md](LISEZMOI.md).

## Ouvrir le projet dans Unity

1. Installer **Unity 6000.3.30f1** avec Unity Hub.
2. Récupérer ce dépôt, puis dans Unity Hub : *Add > Add project from disk* et choisir le dossier.
3. Ouvrir `Assets/PetiteVapeur/Jeu.unity` et appuyer sur **Lecture**.

La scène paraît vide avant la lecture, c'est normal : toute la cuisine est construite par le code au lancement.

- **Version Windows** : menu *Petite Vapeur > Construire pour Windows*.
- **Version navigateur** : `Travail/outils/web.sh`. Ce script et les autres outils supposent que le projet est dans `B:\PetiteVapeur` ; adapter les chemins ailleurs.

## Comment c'est fait

Unity 6, URP, Input System et UI Toolkit. Les modèles 3D, les textures, les sons, la musique et les lettres sont fabriqués par le code du projet : aucun modèle ni son acheté ou téléchargé.

![Anis suit la flèche](docs/saut.jpg)

### Du plateau au chemin

Le calcul de l'ombre et le chemin praticable viennent de la même formule, dans `Stage.cs` : on projette chaque objet du plateau depuis la lampe sur le mur, puis on garde les ombres assez douces à monter. Ce que le joueur voit est donc toujours ce sur quoi il peut marcher.

### Où trouver quoi (`Assets/PetiteVapeur/Scripts`)

| Fichier | Rôle |
|---|---|
| `Levels.cs` | Les quatre recettes : tables, plateaux, pains, sucres à fondre, étagères, sucres, insectes |
| `Stage.cs` | Ombres, chemins, sauts et mécanismes |
| `Game.cs` | Règles du jeu, déplacements d'Anis, fin de recette |
| `Guide.cs` | La flèche blanche au sol |
| `Surprise.cs`, `Gadgets.cs` | Surprises cachées et défis à cloche dorée |
| `Foe.cs` | Comportement des petites bêtes |
| `Kitchen.cs`, `Furniture.cs`, `Theme.cs`, `Food.cs`, `Lively.cs` | La cuisine, les meubles, les ambiances, la nourriture et leurs animations |
| `Models.cs`, `TeapotRig.cs`, `Shapes.cs`, `Art.cs` | Anis et les insectes, leurs mouvements, les formes et les matières |
| `CameraRig.cs` | La caméra et le survol de début de recette |
| `Ui.cs`, `Relief.cs`, `Icon.cs`, `Logo.cs`, `Trophy.cs` | Menus, conseils, lettres et titres en volume |
| `Book.cs`, `Carnet.cs`, `Loading.cs` | Le livre qui se feuillette et l'écran de chargement |
| `Sfx.cs`, `Prefs.cs` | Sons, options et records |

### Les essais

*Window > General > Test Runner > PlayMode*. Des robots jouent vraiment au jeu :

- chaque énigme a une solution, et un robot finit les quatre recettes ;
- un autre les finit en suivant **seulement la flèche** ;
- les huit défis, les surprises, les chemins sans vide, les pains, le sucre et les menus sont essayés aussi.

`node Travail/outils/sauts.js 1` vérifie en plus qu'aucune énigme ne se contourne en sautant.

## Organisation du dépôt

| Dossier | Contenu |
|---|---|
| `Assets/PetiteVapeur` | Le jeu : scripts, matières, textures, musique, essais |
| `Assets/WebGLTemplates` | La page de la version navigateur |
| `Packages`, `ProjectSettings` | Réglages Unity |
| `Travail/outils` | Petits outils : preuve des sauts, musique, version web, tournage et montage du teaser |
| `docs` | Les images et le teaser de cette page |

## Droits

Le genre s'inspire des jeux de puzzle en diorama, mais les personnages, les niveaux, les images et la musique sont originaux. Aucune licence n'est donnée pour l'instant : tous droits réservés.
