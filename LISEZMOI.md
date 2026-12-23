# Little Steam

(« Petite Vapeur » reste le nom des dossiers et du programme.) Seul ce nom est en anglais.

Jeu de puzzle 3D original. Dans une cuisine, Anis, une petite théière, fait tourner des plateaux d'ustensiles devant une lampe. Quand l'**ombre** est bien orientée, de la vraie nourriture sort du mur, bout par bout : elle y grimpe et va remplir sa tasse. Mal orientée, l'ombre ne porte pas.

Chaque niveau enchaîne deux ou trois tables, une illusion par table. L'étagère atteinte grâce aux ombres mène à la table suivante ; la tasse est au bout.

**Jouer** : `Builds/Windows/PetiteVapeur.exe`

**Jouer dans un navigateur** : https://littlesteam.ralaikoa.com (ordinateur, clavier ou manette)

**Ouvrir dans Unity** : Unity Hub > Add > Add project from disk > `B:\PetiteVapeur` (version 6000.3.30f1), puis ouvrir `Assets/PetiteVapeur/Jeu.unity` et appuyer sur Lecture. Tout se construit au lancement : la scène paraît vide avant.

| Action | Clavier / souris | Manette (Xbox) |
|---|---|---|
| Marcher, longer le mur, monter sur l'ombre | ZQSD ou flèches | Stick gauche |
| Sauter (par-dessus les insectes ; retomber à côté d'une fourmi la renverse) | Espace | A |
| Bouffée, à garder enfoncée : tourner le plateau ou gonfler le pain jusqu'au chemin, renverser les insectes proches | V | B |
| Attaquer : jet brûlant droit devant | X | X (Carré) |
| Tourner la vue | Glisser la souris, A / E | Stick droit |
| Vue d'ensemble / vue rapprochée | Molette ou C | Y |
| Se replacer face au mur | F | Clic du stick droit |
| Écran titre : choisir une recette (le livre change) / l'ouvrir | ↑ ↓ / Entrée, ou souris | Stick gauche / A |
| Carnet : feuilleter / cuisiner | ← → / Entrée | Stick gauche / A |
| Pause / retour | Échap | Menu / B |
| Recommencer | R | |
| Passer le survol du début | Entrée, Espace ou clic | A |

Au début de chaque recette, la caméra survole toute la cuisine à parcourir, montre la tasse, puis revient sur Anis.

**Cuisine libre** : toutes les recettes du carnet sont ouvertes dès le début, dans l'ordre que tu veux.

En haut à gauche : la théière compte la **vapeur** (les chocs qu'Anis peut encore encaisser ; une recette réussie en rend une, neuf au plus), l'éclat les **éclats d'or**, et les trois cases le **sucre** à trouver.

Les éclats d'or suivent le bon chemin : ils montrent où l'ombre doit passer.

**Insectes**
- **Fourmi** : elle fait sa ronde. Si elle voit Anis (« ! »), elle prévient les autres fourmis de la table et la poursuit. Cachée derrière un plateau ou montée sur un chemin, Anis lui échappe : la fourmi cherche (« ? ») puis repart.
- **Scarabée** : il charge tout droit, puis reste étourdi. Sa carapace arrête le jet : il faut le renverser d'une bouffée, ou attendre qu'il soit étourdi.
- **Souris voleuse** : elle court vite et ne blesse pas. Elle chipe jusqu'à trois éclats d'or, qui retournent à leur place sur le chemin.
- **Guêpe** : elle prend de la hauteur, puis pique vers Anis.
- La **bouffée** les met sur le dos quelques secondes, le **jet** les chasse pour de bon. Les bulles en bas à droite montrent quand la pression est revenue.

**Un repas par recette** : mur, lumière, heure, nappe et objets changent, et le chemin aussi.

| Recette | Heure | Ce qui sort du mur |
|---|---|---|
| Le petit-déjeuner | 8 h | Tartines grillées, piles de crêpes |
| Le grand déjeuner | 12 h 30 | Bouts de baguette, meules de fromage |
| L'heure du goûter | 16 h 30 | Sucres d'orge, macarons |
| Le dîner aux lampes | 20 h 30 | Cierges et grosses bougies allumées |

L'objet posé sur le plateau est celui qui sort du mur : une pile de crêpes donne des crêpes, des bougies donnent des bougies.

**Défis à cloche dorée** (jamais obligatoires ; chaque cloche rend une vapeur)

| Recette | Table | Défi |
|---|---|---|
| Petit-déjeuner | 1 | **Gelée** : monter dessus, elle lance Anis sur l'étagère |
| Petit-déjeuner | 2 | **Couvercle poli** : le tourner (bouffée) jusqu'à renvoyer la lumière vers le mur |
| Grand déjeuner | 1 | **Nuage** : une bouffée au bord du vide fait un pont de vapeur, qui se dissipe |
| Grand déjeuner | 2 | **Louche** : elle se balance, il faut monter et descendre au bon moment |
| Goûter | 2 | **Glace** : le jet brûlant sur les glaçons fait descendre la marche (deux jets suffisent) |
| Goûter | 3 | **Écumoire** : dans son ombre, les insectes ne voient plus Anis |
| Dîner | 1 | **Bougie sur rail** : la pousser (bouffée) jusqu'à ce que l'ombre soit à la bonne taille |
| Dîner | 2 | **Deux lampes** : l'orange, puis la bleue, chacune fait sortir son bout d'escalier |

**Mécaniques**
- **Pains** (grand déjeuner) : garder V les gonfle ; trop gros, ils éclatent et redeviennent petits. L'un d'eux retombe avec le temps ; deux pains reliés par un tuyau : l'un gonfle, l'autre se dégonfle.
- **Sucre** (goûter) : garder X le fait fondre ; trop fondu, un bloc neuf le remplace. Le réchaud fait couler un pont de caramel.
- **Second chemin** : un autre cran du plateau construit un passage vers l'étagère du sucre.
- **Minuteur** (rouge et blanc) : le plateau revient tout seul à son départ, il faut faire vite.
- **Courroies** (rouges) : tourner un plateau en entraîne un autre, dans le même sens ou à l'envers si elle est croisée.
- **Lampe sur rail** : les ombres ne sont justes que si elle est à la bonne place.
- **Moulin à manivelle** : il monte ou descend l'étagère au liseré rouge.

**Modifier le jeu** (`Assets/PetiteVapeur/Scripts`)
- `Levels.cs` : les tables, plateaux, ustensiles, étagères et sucres. Au cran 0, tous les mécanismes donnent la solution ; `Or(n)` est le cran du second chemin.
- `Stage.cs` : calcul des ombres, chemins qui sortent du mur, mécanismes. `Game.cs` : règles, attaque, tasse. `Foe.cs` : comportement des insectes ; leur place est dans `foes`, dans `Levels.cs`.
- `Gadgets.cs` : les huit défis ; leur place est dans `Gadget.For`.
- `Theme.cs` : l'ambiance de chaque repas (couleurs, lumière, heure, nappe, objets). `Food.cs` : la nourriture en 3D. `Lively.cs` : les objets qui apparaissent, se balancent et sautent de joie. `TeapotRig.cs` : l'ossature et les mouvements d'Anis.
- `Kitchen.cs` : la pièce, les tables, la vaisselle et la lampe. `Furniture.cs` : cuisinière, four, frigo, évier, vaisselier, placards et aliments.
- `Book.cs` : le livre en 3D (couverture, feuilles qui se courbent, onglets). `Carnet.cs` : la nappe et ce qui entoure le livre. Le texte des pages est dans `Ui.cs`.
- `Loading.cs` : l'écran de chargement (Anis poursuivie par la fourmi et la souris) et ses conseils. Ses images sont dans `Resources/Chargement` ; le test `PhotosDeChargement` les refait. Le grand « Niveau terminé ! » est dans `Ui.cs` (`EndCard`).
- `Trophy.cs` : les grands titres de fin en 3D (« Niveau terminé ! », « Livre terminé ! »).
- `Relief.cs` : lettres, boutons, cadres, icônes et pointeur en volume. Leurs images sont dans `Resources/Relief` ; le test `PhotosDeRelief` les refait.
- Musique : cinq morceaux originaux dans `Resources/Musique`, composés par `Travail/outils/musique.js` (`node musique.js` les refait).
- `CameraRig.cs` : caméra, et le survol du début (`Tour`). `Ui.cs`, `Icon.cs` : menus et conseils. `Logo.cs` : les lettres du jeu, dessinées par nous. `Art.cs` : couleurs. `Prefs.cs` : options et records. `Sfx.cs` : sons.
- `Editor/TextureForge.cs` : textures (menu Petite Vapeur > Refaire les textures). Les matières se règlent aussi à la main dans `Resources/Matieres`.

**Essayer directement un niveau** : `PetiteVapeur.exe -ile 3`

**La flèche blanche** montre toujours où aller : le mécanisme à souffler, puis le chemin et ses sauts.

**Surprises** : une par recette, cachée au bord de la table. Souffler deux fois à côté de l’œuf, de la cocotte (table 3), du gâteau ou du poulet rôti (table 3). Les quatre donnent une couronne à Anis.

**Si le jeu ralentit** : Options > Qualité de l'image > Légère.

**Vérifier** : Window > General > Test Runner > PlayMode. Les tests cherchent la solution de chaque énigme, et un robot joue les quatre niveaux et les huit défis.

**Exporter** : menu Petite Vapeur > Construire pour Windows.

**Revenir à un ancien style** : fermer Unity, puis remplacer `Assets`, `Packages` et `ProjectSettings` par ceux de `Sauvegardes/style-nuages`, `style-eau` ou `style-cartoon`.

**Revenir à la version avant les défis** : fermer Unity, remettre les `.cs` de `Sauvegardes/avant-defis` dans `Assets/PetiteVapeur/Scripts` (et `GameTests.cs` dans `Tests`, `eclat.png` dans `Resources/Icones`), et supprimer `Gadgets.cs` avec son `.meta`.

**Revenir à la version avant les repas** : fermer Unity, remettre les fichiers de `Sauvegardes/avant-repas` dans `Assets/PetiteVapeur/Scripts`, et supprimer `Gadgets.cs`, `Food.cs`, `Theme.cs`, `Lively.cs` et `TeapotRig.cs` avec leurs `.meta`.

**Grande affiche** : `Apercus/affiche-petite-vapeur.png`. Le test `Affiche` la refait dans `Logs/captures`, le test `Icones` refait les images des compteurs, le test `LogoPhoto` celle du logo (modèle : `Logo.cs`).

`Travail/` contient mes outils et fichiers temporaires ; le jeu n'en a pas besoin.
