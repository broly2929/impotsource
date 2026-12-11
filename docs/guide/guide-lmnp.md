# Guide du module Location meublée (LMNP au réel)

> Simulation indicative, sans valeur de conseil ; seul l'avis d'imposition fait foi.
>
> ImpotSource simule, il ne conseille pas. Ce guide explique comment saisir vos chiffres et lire les résultats. Il ne dit pas quel régime, quelle durée ou quelle option choisir : ces choix restent les vôtres.

Les personnes, les biens et les montants de ce guide sont **fictifs**. Ils servent seulement d'exemple.

## Avant de commencer

### À qui s'adresse ce guide

À une personne qui loue un logement meublé et qui déclare ses revenus au **régime réel**. Vous n'avez jamais tenu de comptabilité, ou c'était le travail de votre expert-comptable. Les mots techniques sont expliqués au fil du texte et dans le lexique, à la fin.

### Ce que fait le module

Le module calcule le résultat de votre location meublée pour une année : les loyers, moins les charges, moins l'amortissement (la part du prix du logement et des meubles que vous déduisez chaque année). Il donne le montant à reporter sur votre déclaration de revenus. Il prépare aussi les chiffres à reprendre l'année suivante.

Le module ne remplit pas les formulaires comptables à votre place (la « liasse » 2031 et 2033) et n'envoie rien à l'administration. Tout reste sur votre ordinateur.

### Les mots que vous lirez partout

- **Exercice** : l'année comptable, du 1er janvier au 31 décembre. L'exercice 2025 correspond aux revenus 2025, déclarés au printemps 2026.
- **Titulaire** : la personne du foyer au nom de qui le résultat est déclaré : déclarant 1, déclarant 2, ou une personne à charge (par exemple un enfant rattaché au foyer qui loue lui-même un logement).
- **Module IR** : la partie de l'application qui calcule l'impôt sur le revenu du foyer (barre de gauche : « Impôt sur le revenu »).
- **CGI** : le code général des impôts, le texte de loi. **BOFiP** : la documentation officielle de l'administration fiscale, qui explique la loi. Le guide les cite entre parenthèses pour que vous puissiez vérifier ; vous n'avez pas besoin de les lire pour suivre le guide.

*Ajout du 2026-12-10 (version 0.48.0) : vocabulaire unifié. L'écran dit « logement » (avant « bien »), « impôt sur le revenu » (avant « module IR »), onglet « Logements » (avant « Biens »), « Prélèvement à la source » (avant « PAS »), « Relecture de l'import » pour la déclaration (avant « Revue de l'import »). Le texte du guide qui dit encore « bien » ou « module IR » désigne la même chose. De même, les titres d'étapes du guide qui disent encore « bien » ou « module IR » désignent le logement et l'impôt sur le revenu.*

### Les cases de la déclaration

Le résultat de la location meublée au réel se déclare sur la **déclaration complémentaire 2042 C PRO**, que vous ajoutez à votre déclaration en ligne. Chaque personne a sa colonne.

| Case (déclarant 1) | Signification |
|---|---|
| 5NA | Bénéfice |
| 5NY | Déficit (une perte) |
| 5NM | Bénéfice, si les recettes sont soumises aux cotisations sociales |
| 5WE | Déficit, si les recettes sont soumises aux cotisations sociales |

Pour le déclarant 2, les cases équivalentes sont 5OA, 5OY, 5OM et 5XE.

Les cases **5GA à 5GJ** servent aux **déficits des années passées** qui n'ont pas encore été utilisés. Il y a une case par année, sur dix ans : 5GA pour la plus ancienne, 5GJ pour la plus récente. Sur la déclaration des revenus 2025, 5GA correspond à 2015 et 5GJ à 2024. Chaque année, tout se décale d'une case : sur la déclaration des revenus 2026, 5GJ correspond à 2025. L'application affiche toujours l'année qui va avec chaque case.

### Version et millésime

Cette version calcule **uniquement l'exercice 2025**. La partie A montre aussi une année 2026, pour expliquer comment fonctionne l'amortissement mis de côté ; ces chiffres 2026 sont calculés par le même moteur, mais **vous ne pouvez pas encore saisir l'année 2026 dans l'application**. Ce sera possible avec la version qui prendra en charge les revenus 2026.

### Comment l'écran est organisé

Les écrans décrits dans ce guide sont ceux de la vue experte. Le bouton placé en haut du module, **Afficher toutes les cases** ou **Revenir aux questions** selon la vue affichée, fait passer de l'une à l'autre : le parcours pose les mêmes questions une à une et remplit les mêmes champs, donc les chiffres et les cases de ce guide valent pour les deux.

*Ajout du 2026-12-10 (version 0.49.0) : le bouton du haut du module dit désormais ce qu'il fait. Dans le parcours par questions, il s'appelle **Afficher toutes les cases** (touche Alt+T) et mène à la vue experte ; dans la vue experte, il s'appelle **Revenir aux questions** (touche Alt+Q) et ramène au parcours. Son infobulle garde les noms « Vue experte » et « Parcours par questions », que ce guide emploie. Le petit bouton « ? » à côté d'un champ est le même dans tout le module : un clic, Entrée ou Espace quand il a le focus, déplie le texte d'aide sous le champ ; un second clic le replie.*

- En haut : un rappel que l'application simule et ne conseille pas.
- Au centre, les onglets, en trois groupes repérés par leur couleur et par un repère de groupe (**Saisie**, **Résultats**) qui n'est pas un onglet :
  - **Saisie**, pour saisir : **Logements**, **Titulaires** et **Reprise de l'année précédente** ;
  - **Résultats**, pour lire les résultats : **Résultat**, **Cumul des amortissements et 2033-C**, **Suivi des différés**, **Reprise pour l'année suivante**, **Trace** (le détail de chaque calcul) et **Mentions** ;
  - **Aide** : ce guide.
- À droite : l'état du calcul (« Calcul à jour », « Saisie incomplète » ou « Calcul refusé »), le bouton **Reprendre dans l'impôt sur le revenu** et le bouton **Ouvrir l'aide dans une fenêtre**.

Le calcul se refait à chaque frappe. Un champ marqué d'une étoile (*) est obligatoire ; un champ marqué « (facultatif) » peut rester vide. Un champ mal rempli affiche un message juste en dessous, et le panneau de droite indique lequel.

*Ajout du 2026-12-10 (version 0.49.0) : le bouton **Ouvrir le guide** (touche Alt+G), dans la barre du haut du module, à côté du bouton d'import, ouvre ce guide dans la fenêtre d'aide, depuis le parcours par questions comme depuis la vue experte. Il s'agit de la même fenêtre que **Ouvrir l'aide dans une fenêtre** : une seule est ouverte à la fois.*

Pour garder ce guide sous les yeux pendant la saisie, cliquez sur **Ouvrir l'aide dans une fenêtre** (en haut de l'onglet **Aide** ou dans le panneau de droite) : le guide s'ouvre dans une fenêtre séparée, que vous pouvez déplacer et redimensionner à côté de la saisie. Une seule fenêtre d'aide est ouverte à la fois ; un second clic la ramène au premier plan.

À côté du libellé de chaque champ, un bouton « ? » donne une aide courte : à quoi sert le champ, s'il est obligatoire, ce qui se passe s'il reste vide et où trouver le chiffre dans les documents de votre comptable. Le même texte s'affiche en infobulle quand vous survolez le champ. Au clavier, le bouton « ? » s'atteint avec la touche Tab ; Entrée ou Espace affiche ou masque l'aide sous le champ.

Les situations rares sont regroupées dans une zone repliée **Cas particuliers** : date de cession, bien non loué sur tout l'exercice, valeur locative de l'occupation privée, date de sortie d'une immobilisation (dans chaque bien), et case « comptabilité super simplifiée » (en haut de l'onglet **Logements**). La zone se déplie d'elle-même dès qu'une valeur y est saisie ou lue dans un fichier ; son titre indique combien de valeurs elle contient. Si vous n'avez aucun de ces cas, vous n'avez pas à l'ouvrir.

Sous chaque immobilisation amortissable, une zone **Je n'ai pas la durée** se déplie à la demande : elle déduit la durée de la valeur d'origine et d'une dotation annuelle (ou de deux cumuls du comptable), et ne remplit le champ **Durée d'amortissement (années)** que si vous cliquez sur **Utiliser cette durée**. Rien de ce qui s'y saisit n'est enregistré. Elle n'existe pas pour un terrain. Voir la partie B, « Mon document ne montre que Terrains et Constructions ».

Comment écrire les nombres : un montant s'écrit avec une virgule pour les centimes, par exemple `1 327,96`. Une date s'écrit `JJ/MM/AAAA`, par exemple `01/03/2025`.

## Partie A — Je démarre

### L'exemple

Camille et Dominique sont mariés et font une déclaration commune. En février 2025, ils achètent un studio de 20 m² et le louent meublé à partir du 1er mars 2025.

| Élément | Montant ou date |
|---|---|
| Date de l'acte d'achat | 03/02/2025 |
| Prix du studio | 120 000 € |
| Frais de notaire | 9 000 € |
| Meubles et électroménager (lit, table, chaises, réfrigérateur…) | 4 000 € |
| Mise en location | 01/03/2025 |
| Loyer charges comprises | 600 € par mois |

Ils ont emprunté une partie du prix. En 2025, ils paient aussi des charges de copropriété, une assurance « propriétaire non occupant » et un service de comptabilité.

### Étape 1 — Rassembler les documents

| Document | Ce que vous y trouvez |
|---|---|
| Acte notarié (acte de vente) | Date d'achat, prix, parfois la valeur du terrain |
| Décompte du notaire pour l'achat | Les frais d'achat : droits d'enregistrement (taxes perçues sur la vente), rémunération du notaire et frais avancés par lui |
| Factures des meubles | Le prix de chaque meuble |
| Offre de prêt et tableau d'amortissement du prêt | Les intérêts de l'année, les frais de dossier et de garantie du prêt |
| Relevés de compte ou quittances | Les loyers |
| Relevé annuel du syndic | Les charges de copropriété de l'année |
| Avis de taxe foncière | La taxe foncière de l'année |
| Contrats d'assurance | Les primes de l'année |

Attention : si le notaire vous remet aussi un décompte pour le prêt (par exemple pour la garantie du prêt), l'exemple range ces frais avec les charges du bien (étape 6). Ne les comptez pas aussi dans les frais d'achat (étape 3).

### Étape 2 — Choisir l'option des frais d'acquisition

Onglet **Logements**, en haut : la liste **Option pour les frais d'acquisition (identique pour tous les logements)**.

Les frais d'acquisition sont les frais liés à l'achat : droits d'enregistrement, rémunération du notaire, commissions. La règle fiscale laisse deux possibilités :

- les incorporer au prix : ils s'ajoutent à la valeur du bien et s'amortissent avec lui ;
- les déduire en charges l'année de l'achat.

Ce choix vaut pour tous vos biens et ne peut plus être changé ensuite (BOI-BIC-AMT-10-30-30-10-20140908 § 50). L'exemple choisit l'incorporation. Ce n'est pas une recommandation : c'est à vous de choisir.

La case **Comptabilité super simplifiée** (zone repliée **Cas particuliers**, en haut de l'onglet **Logements**) correspond à une façon simplifiée de tenir les comptes. Dans l'application, elle n'a aucun effet sur le calcul ; l'exemple la laisse décochée.

### Étape 3 — Créer le bien

Cliquez sur **Ajouter un logement**, puis remplissez :

| Champ | Saisie de l'exemple | Où trouver le chiffre |
|---|---|---|
| Libellé du logement | Studio rue des Lilas | Un nom de votre choix |
| Titulaire | Déclarant 1 | Voir ci-dessous |
| Date d'acquisition | 03/02/2025 | Acte notarié |
| Frais d'acquisition | 9 000 | Décompte du notaire pour l'achat |

Titulaire. Le module rattache chaque bien à une seule personne. Le résultat ira dans les cases de cette personne. L'exemple choisit le déclarant 1. Le partage d'un même bien entre deux déclarants n'est pas pris en charge (voir les limites, à la fin).

Dans la partie **Période de location** du bien, remplissez **Début de la période de location** : `01/03/2025`. Laissez **Fin de la période de location** vide : le studio est encore loué au 31 décembre. La vente du bien se saisit ailleurs, dans la zone repliée **Cas particuliers** : laissez **Date de cession** vide (la cession est la vente du bien, il n'y en a pas) et la case **Non loué sur tout l'exercice** décochée. Vous n'avez pas à ouvrir cette zone.

### Étape 4 — Découper le prix en immobilisations

Une immobilisation est un bien que vous gardez plusieurs années. Son coût ne se déduit pas en une fois : il se répartit sur sa durée d'utilisation. C'est l'amortissement. La part de l'année s'appelle la dotation.

Le prix du studio se découpe en morceaux, car ils ne s'usent pas au même rythme :

- le terrain : la part du prix qui correspond au sol. Il ne s'use pas, donc il n'est jamais amorti ;
- la construction, ou gros œuvre : murs, planchers, toiture ;
- les agencements et équipements fixés au logement : électricité, plomberie, chauffage, cuisine aménagée, salle de bains, menuiseries ;
- le mobilier : ce qui se déplace (lit, table, chaises, électroménager).

Ces morceaux s'appellent des composants (BOI-BIC-AMT-10-30-20-20130923 § 70 ; BOI-BIC-CHAMP-40-20-20260819 § 57).

La part du terrain. C'est à vous de la fixer, en principe d'après l'acte notarié, sinon par une méthode d'évaluation. La fiche du BOFiP ne donne aucun pourcentage forfaitaire (BOI-BIC-CHAMP-40-20-20260819 § 58). L'exemple choisit 18 000 € de terrain (15 % du prix). C'est un choix de l'exemple, pas une règle : saisissez votre propre montant.

La part de la construction et des agencements. Les textes consultés ne donnent pas non plus de clé de partage. L'exemple choisit 72 000 € de construction et 30 000 € d'agencements. Saisissez vos propres montants.

Les durées. La durée d'amortissement est la durée réelle d'utilisation du composant (BOI-BIC-AMT-10-40-20170104 § 1). Le BOFiP consulté ne donne aucun chiffre, et l'application n'impose ni ne remplit aucune durée d'elle-même (la zone **Je n'ai pas la durée** en déduit une, à votre demande, quand vous avez un document du comptable). L'exemple choisit 50 ans pour la construction, 20 ans pour les agencements et 10 ans pour le mobilier. Saisissez vos propres durées.

La date de mise en service. L'amortissement commence le jour où le bien est prêt à servir, ici le jour de la mise en location (BOI-BIC-AMT-20-10-20120912 § 120). Ce n'est pas forcément la date d'achat.

Dans le bloc du bien, cliquez quatre fois sur **Ajouter une immobilisation**. Pour les quatre, la **Date de mise en service** est `01/03/2025`.

| Libellé | Nature de l'immobilisation | Valeur d'origine (ou valeur d'inscription à l'actif) | Durée d'amortissement (années) |
|---|---|---|---|
| Terrain | Terrain (non amorti) | 18 000 | aucune |
| Gros œuvre | Construction | 72 000 | 50 |
| Agencements et équipements | Agencements, installations, travaux | 30 000 | 20 |
| Mobilier | Mobilier et autres immobilisations | 4 000 | 10 |

Pour le terrain, le champ **Durée d'amortissement (années)** et la zone **Je n'ai pas la durée** disparaissent : c'est normal. Laissez **Date de sortie** vide (champ de la zone repliée **Cas particuliers**) : elle sert seulement si vous remplacez ou jetez un composant.

Vérifiez que les trois premières lignes font bien le prix d'achat : 18 000 + 72 000 + 30 000 = 120 000 €.

Ce que fait l'application des frais de notaire. Avec l'option « incorporés », les 9 000 € sont partagés entre le terrain et la construction, au prorata de leurs valeurs (c'est-à-dire en proportion) : <!-- G1:frais-terrain -->1 800 € pour le terrain et <!-- G1:frais-construction -->7 200 € pour la construction. Le terrain vaut donc <!-- G1:brut-terrain -->19 800 € et la construction <!-- G1:brut-construction -->79 200 €. Les agencements et le mobilier ne reçoivent rien. Ce partage est un choix du logiciel : les textes disent seulement que les frais suivent le bien auquel ils se rapportent (cas V113, voir les limites).

Les petits achats. Le BOFiP admet, si vous le souhaitez, de déduire directement certains biens de 500 € hors taxes au plus, au lieu de les amortir. Pour le mobilier, cela vise seulement son renouvellement courant, pas l'équipement de départ. La fiche ne parle pas des logements meublés (BOI-BIC-CHG-20-30-10-20170301 § 20 et 30 ; cas V103 et V118). L'application ne classe rien elle-même : c'est vous qui saisissez un achat comme immobilisation ou comme charge. L'exemple saisit tout le mobilier comme une immobilisation.

### Étape 5 — Saisir les loyers

Dans le bloc du bien, partie **Recettes** :

- **Loyers de l'année** : `6 000`. C'est 600 € × 10 mois (de mars à décembre). Saisissez les loyers charges comprises : la part des charges payée par le locataire fait partie de vos recettes.
- **Valeur locative de l'occupation privée** (zone repliée **Cas particuliers**) : laissez vide. Ce champ sert seulement si vous occupez vous-même le logement une partie de l'année.

Comptez les loyers dus pour l'année : le loyer de décembre 2025 compte en 2025, même s'il est arrivé sur votre compte en janvier 2026 (BOI-BIC-AMT-20-40-10-20-20170301 § 50).

### Étape 6 — Saisir les charges du bien

Dans le bloc du bien, partie **Charges**, cliquez sur **Ajouter une charge** pour chaque ligne :

| Libellé | Nature de la charge | Montant |
|---|---|---|
| Intérêts d'emprunt | Charges financières | 1 100 |
| Frais de dossier et de garantie du prêt | Charges financières | 1 400 |
| Assurance emprunteur | Autres charges externes | 150 |
| Charges de copropriété | Autres charges externes | 800 |
| Assurance propriétaire non occupant | Autres charges externes | 120 |

Où trouver les chiffres :

- intérêts : le tableau d'amortissement du prêt donne, échéance par échéance, la part d'intérêts. Additionnez celles de 2025. Ne saisissez pas le capital remboursé : ce n'est pas une charge ;
- frais de dossier et de garantie : l'offre de prêt, ou le décompte du notaire pour le prêt ;
- copropriété : le relevé annuel du syndic ;
- assurances : les échéanciers ou attestations des assureurs.

Les textes citent les charges de l'emprunt et l'assurance de l'immeuble parmi les charges du bien (BOI-BIC-AMT-20-40-10-20-20170301 § 60), sans en donner la liste complète. Dans l'exemple, les frais de dossier, la garantie, l'assurance emprunteur et la copropriété sont rangés avec les charges du bien.

Taxe foncière. Elle est établie au nom de la personne propriétaire au 1er janvier, pour toute l'année (CGI, art. 1400 et 1415). En 2025, c'est donc le vendeur, et l'exemple n'en saisit pas. Le cas d'une part de taxe foncière remboursée au vendeur chez le notaire n'est pas traité par ce guide.

### Étape 7 — Saisir la comptabilité dans l'onglet Titulaires

Certaines dépenses ne concernent pas un logement précis, mais votre activité de loueur en général : la comptabilité, des honoraires de conseil, une domiciliation. On les appelle des charges non afférentes aux biens.

Onglet **Titulaires**, bloc **Déclarant 1** : cliquez sur **Ajouter une charge non afférente**, puis saisissez le libellé « Comptabilité », la nature **Autres charges externes** et le montant `300`.

Pourquoi à part ? Parce que ces charges ne comptent pas dans la limite de l'amortissement expliquée à l'étape 9 (BOI-BIC-AMT-20-40-10-20-20170301 § 70).

La case **Recettes soumises aux cotisations sociales (choix de l'utilisateur)** (onglet **Titulaires**, au-dessus des charges non afférentes). Certains loueurs paient des cotisations sociales sur leurs loyers, comme des indépendants. C'est le cas notamment de certaines locations de courte durée au-delà de 23 000 € de recettes par an (code de la sécurité sociale, art. L. 611-1, 6° ; CGI, art. 155, IV, 2). Si c'est votre cas, cochez la case : le résultat ira en 5NM ou 5WE au lieu de 5NA ou 5NY. L'application ne vérifie pas ces conditions à votre place. L'exemple laisse la case décochée.

### Étape 8 — L'amortissement de la première année

La première année, l'amortissement est calculé au prorata des jours : du 1er mars au 31 décembre 2025, soit <!-- G1:jours-loues -->306 jours sur 365 (BOI-BIC-AMT-20-10-20120912 § 240).

Exemple pour le gros œuvre : 79 200 € ÷ 50 ans = 1 584 € par an ; pour 2025, 1 584 € × 306 ÷ 365 = <!-- G1:dotation-construction -->1 327,96 €.

L'onglet **Cumul des amortissements et 2033-C** affiche le tableau des immobilisations, comme le formulaire 2033-C de la liasse. La colonne **Brut fin** donne la valeur brute, c'est-à-dire la valeur d'origine, frais incorporés compris ; la colonne **Dotations** donne la dotation de l'année.

| Ligne | Brut fin | Dotations |
|---|---|---|
| Terrains | <!-- G1:brut-terrain -->19 800 € | 0 € |
| Constructions | <!-- G1:brut-construction -->79 200 € | <!-- G1:dotation-construction -->1 327,96 € |
| Agencements, installations, travaux | <!-- G1:brut-agencements -->30 000 € | <!-- G1:dotation-agencements -->1 257,53 € |
| Autres immobilisations corporelles | <!-- G1:brut-mobilier -->4 000 € | <!-- G1:dotation-mobilier -->335,34 € |
| Total | <!-- G1:brut-total -->133 000 € | <!-- G1:dotation -->2 920,83 € |

### Étape 9 — La limite de l'amortissement (article 39 C du CGI)

Règle simple : l'amortissement ne peut pas créer de déficit. L'excédent est mis de côté pour les années suivantes.

Plus précisément, l'amortissement déduit dans l'année ne peut pas dépasser les loyers moins les autres charges du bien. La part qui dépasse n'est pas perdue : c'est un amortissement différé. On le reporte sur les années suivantes. Il se déduit, en plus de l'amortissement de l'année, quand la limite le permet. Le texte ne fixe aucun délai de report. (CGI, art. 39 C, II ; BOI-BIC-AMT-20-40-10-20-20170301 § 50 et 60 ; BOI-BIC-AMT-20-40-10-30-20120912 § 1 et 10.)

Dans l'exemple :

Les libellés entre guillemets sont ceux de l'onglet **Résultat**, partie **Par logement**.

| Calcul | Montant |
|---|---|
| « Recettes » (loyers) | 6 000 € |
| Moins « Charges » du bien | <!-- G1:charges-bien -->3 570 € |
| « Limite de déduction (art. 39 C) » | <!-- G1:limite -->2 430 € |
| « Dotation aux amortissements » | <!-- G1:dotation -->2 920,83 € |
| « Dotation déduite » | <!-- G1:dotation-deduite -->2 430 € |
| « Amortissement différé de l'exercice » | <!-- G1:differe -->490,83 € |

Si vous avez plusieurs biens au nom de la même personne, la limite se calcule sur l'ensemble de ses biens (BOI-BIC-AMT-20-40-10-20-20170301 § 100).

### Étape 10 — Lire le résultat

Onglet **Résultat**, partie **Par titulaire** (libellés de l'écran) :

| Ligne de l'écran | Montant | Explication |
|---|---|---|
| Recettes | 6 000 € | Les loyers |
| Charges | <!-- G1:charges-titulaire -->3 870 € | Charges du bien et comptabilité |
| Dotation | <!-- G1:dotation -->2 920,83 € | Amortissement de l'année |
| Résultat comptable | <!-- G1:resultat-comptable -->−790,83 € | Recettes − charges − dotation |
| Limite 39 C (globale) | <!-- G1:limite -->2 430 € | Étape 9 |
| Dotation déduite | <!-- G1:dotation-deduite -->2 430 € | Étape 9 |
| Amortissement différé | <!-- G1:differe -->490,83 € | Mis de côté |
| Différés imputés | <!-- G1:differes-imputes -->0 € | Aucun stock des années passées |
| Réintégration | <!-- G1:reintegration -->490,83 € | Le différé, rajouté au résultat |
| Déduction | <!-- G1:deduction -->0 € | Les différés imputés, retirés du résultat |
| Résultat fiscal arrondi | <!-- G1:resultat-fiscal -->−300 € | Le résultat déclaré |
| Case d'affectation | <!-- G1:case -->5NY | Case de la déclaration |
| Montant affecté à la case | <!-- G1:montant-case -->300 € | Montant à reporter |

Le résultat comptable déduit toute la dotation : 6 000 − 3 870 − 2 920,83 = −790,83 €. Le résultat fiscal rajoute l'amortissement différé, qui n'est pas déductible cette année (ligne « Réintégration ») : −790,83 + 490,83 = −300 €. Les montants de la liasse sont arrondis à l'euro.

Le résultat est négatif : c'est un déficit. Il va en case 5NY. La case reçoit le montant sans signe moins (300 €), car la case elle-même dit « déficit ».

Pourquoi un déficit, si l'amortissement ne peut pas en créer ? Parce que la comptabilité (300 €) est déduite en dehors de la limite. C'est elle qui crée le déficit.

Un déficit de location meublée non professionnelle ne se déduit pas de vos salaires ni de vos autres revenus. Il se reporte sur les bénéfices de location meublée des dix années suivantes (CGI, art. 156, I, 1° ter). C'est le rôle des cases 5GA à 5GJ.

L'onglet **Cumul des amortissements et 2033-C** affiche aussi le cumul des amortissements pratiqués (<!-- G1:cumul-pratique -->2 920,83 €) et le cumul des amortissements admis en déduction (<!-- G1:cumul-admis -->2 430 €). La différence est l'amortissement différé.

### Étape 11 — Reprendre le résultat dans le module IR

Dans le panneau de droite, cliquez sur **Reprendre dans l'impôt sur le revenu**. Le bouton est grisé tant que le calcul n'est pas à jour : une phrase sous le bouton, reprise dans l'infobulle (survolez le bouton grisé), dit alors pourquoi et quoi faire (corriger les champs signalés en rouge, ajouter un logement, corriger la saisie qui fait refuser le calcul). Les boutons **Utiliser cette durée** et **Importer une liasse ou un bilan (PDF)…** grisés affichent de même leur raison en infobulle.

La reprise n'est pas automatique au régime réel : tant que vous n'avez pas cliqué, les cases de l'onglet **Location meublée** du module IR ne changent pas, même si vous modifiez la saisie du module. Au micro-BIC, le parcours par questions écrit directement la case des loyers (5NI pour le déclarant 1, case des loyers du micro-BIC) : il n'y a rien à reprendre.

Le module recopie dans le module IR, onglet **Location meublée** :

- la case du résultat de l'année : ici 5NY = <!-- G1:montant-case -->300 € ;
- les déficits des années passées que vous avez saisis dans l'onglet **Reprise de l'année précédente** (ici, aucun).

Le déficit de 300 € de 2025 n'est pas recopié en 5GJ : il ne servira que l'année prochaine. Une case sans objet est vidée. Si une case contenait déjà une autre valeur, une fenêtre affiche l'ancienne et la nouvelle valeur et vous demande de confirmer. Les cases du micro-BIC ne sont pas touchées.

Le module IR calcule ensuite l'impôt du foyer avec ce résultat. Lors de votre déclaration en ligne, vous reportez la même case sur la 2042 C PRO.

### Étape 12 — Enregistrer et noter ce qui servira l'année suivante

Menu **Fichier**, **Enregistrer sous…** : le fichier `.impotsource` garde toute votre saisie (foyer et location meublée). Il est chiffré sur votre ordinateur. Gardez-le : l'année suivante, vous repartirez des mêmes biens et des mêmes immobilisations.

Ouvrez ensuite l'onglet **Reprise pour l'année suivante**. Il affiche ce qu'il faudra saisir l'an prochain :

- **Stocks différés par logement** : Studio rue des Lilas, <!-- G1:stock-reprise -->490,83 € d'origine 2025. L'an prochain, ce montant ira dans la partie **Amortissements différés repris de l'année précédente** du bloc du bien ;
- **Déficits antérieurs de l'année suivante** : 5GJ (année d'origine 2025) = <!-- G1:deficit-reprise -->300 €. L'an prochain, ce montant ira dans l'onglet **Reprise de l'année précédente**.

Notez ces montants : ils ne sont pas recopiés automatiquement.

### Année 2 (2026) — utiliser l'amortissement mis de côté

Rappel : vous ne pouvez pas encore saisir 2026 dans l'application. Cette section montre ce que donnera l'année 2026, calculée par le même moteur. Les formulaires des revenus 2026 ne sont pas encore publiés : les numéros de cases 5GA à 5GJ indiqués ici supposent que les cases se décalent d'un an, comme les années précédentes.

En 2026, le studio est loué toute l'année : 600 € × 12 = 7 200 €. Par rapport à 2025 :

- ne changent pas : l'option des frais d'acquisition, la date d'acquisition (03/02/2025), les frais d'acquisition (9 000) et les quatre immobilisations, avec leurs valeurs, durées et dates de mise en service (01/03/2025). Ne videz pas les frais : ils font partie de la valeur de la construction. L'application recalcule elle-même ce qui a déjà été amorti ;
- **Début de la période de location** : videz-le. Une date de 2025 serait refusée (« doit appartenir à l'exercice »). Vide, le bien est considéré comme loué toute l'année ;
- **Loyers de l'année** : `7 200` ;
- partie **Charges** du bien (bouton **Ajouter une charge**) : intérêts 1 150 (charges financières) ; assurance emprunteur 150, copropriété 800, assurance propriétaire non occupant 120 (autres charges externes) ; taxe foncière 600 (impôts et taxes, montant de l'avis 2026). Les frais de dossier du prêt ne reviennent pas ;
- charge non afférente « Comptabilité » (onglet **Titulaires**) : 300 ;
- **Amortissements différés repris de l'année précédente** (bloc du bien) : cliquez sur **Ajouter un stock différé**, puis **Année d'origine** `2025` et **Montant différé** `490,83` ;
- onglet **Reprise de l'année précédente** : case 5GJ (année d'origine 2025) = `300`.

Ce que donne le calcul :

| Calcul | Montant |
|---|---|
| Dotation 2026 (année pleine) | <!-- G2:dotation -->3 484 € |
| dont gros œuvre | <!-- G2:dotation-construction -->1 584 € |
| dont agencements | <!-- G2:dotation-agencements -->1 500 € |
| dont mobilier | <!-- G2:dotation-mobilier -->400 € |
| Charges du bien | <!-- G2:charges-bien -->2 820 € |
| Limite (7 200 − 2 820) | <!-- G2:limite -->4 380 € |
| Dotation déduite | <!-- G2:dotation-deduite -->3 484 € |
| « Différés antérieurs imputés » (le différé de 2025 utilisé) | <!-- G2:differes-imputes -->490,83 € |
| Amortissement différé restant | <!-- G2:stock-fin -->0 € |
| Résultat fiscal arrondi | <!-- G2:resultat-fiscal -->105 € |
| Case d'affectation | <!-- G2:case -->5NA |

Ce qui s'est passé : la dotation de l'année (3 484 €) passe d'abord. Il reste de la place sous la limite : 4 380 − 3 484 = 896 €. L'amortissement mis de côté en 2025 (490,83 €) y entre en entier. Après la comptabilité, il reste un bénéfice de <!-- G2:montant-case -->105 € en case 5NA.

L'onglet **Suivi des différés** montre le stock de début (<!-- G2:stock-debut -->490,83 €), le montant utilisé (dit « imputé ») et le stock de fin (0 €). L'onglet **Cumul des amortissements et 2033-C** montre, colonne **Amort. début**, les amortissements déjà faits au début de 2026 (<!-- G2:amort-debut -->2 920,83 €, ceux de 2025) et, colonne **Amort. fin**, le total à la fin de 2026 (<!-- G2:amort-fin -->6 404,83 €).

Le déficit de 2025. Le module IR utilise le bénéfice de 105 € pour absorber une partie du déficit de 300 € : <!-- G2:deficits-imputes -->105 € sont utilisés (« imputés »), et l'impôt ne porte sur aucun bénéfice de location meublée cette année-là. Le reste, <!-- G2:deficit-reprise -->195 €, se reporte encore : l'onglet Reprise pour l'année suivante l'affiche en case 5GI, année d'origine 2025, pour la déclaration des revenus 2027.

## Partie B — J'avais un expert-comptable

### L'exemple

Alix loue un deux-pièces meublé depuis juillet 2019, au régime réel. Un expert-comptable faisait la liasse chaque année. Pour l'exercice 2025, Alix fait le calcul avec ImpotSource : c'est la bascule du comptable vers l'outil. Alix déclare seul, comme déclarant 1.

L'idée principale : vous ne recommencez pas à zéro. Vous reprenez l'historique tel que le comptable l'a tenu.

### Les documents à demander au comptable

Demandez la liasse de l'année précédente (exercice 2024) et les états de suivi :

| Document | À quoi il sert | Où le saisir |
|---|---|---|
| 2031 (déclaration de résultat) | Résultat 2024 | Rien à saisir (contrôle) |
| 2033-A (bilan simplifié) | Vue d'ensemble | Rien à saisir (contrôle) |
| 2033-B (compte de résultat) | Loyers et charges 2024 | Rien à saisir (contrôle) |
| 2033-C et tableau détaillé des immobilisations | Valeur, mise en service, durée et cumul de chaque composant | Onglet Biens, immobilisations (le cumul : champ facultatif de contrôle du bien) |
| 2033-D (provisions, amortissements dérogatoires, déficits) | Déficits | Rien à saisir (contrôle) |
| État des amortissements différés (art. 39 C) | Le stock mis de côté, par année d'origine | Onglet Biens, amortissements différés repris |
| Suivi des déficits reportables (5GA à 5GJ) | Les déficits pas encore utilisés | Onglet Reprise de l'année précédente |
| 2033-E, F et G | Sans usage pour ce calcul | Rien à saisir |

Demandez aussi l'option retenue pour les frais d'acquisition (incorporés ou en charges). Ce choix est irrévocable : l'option à sélectionner dans l'outil est celle du comptable.

Le tableau des immobilisations (ou plan d'amortissement) liste chaque composant avec sa valeur, sa date de mise en service, sa durée, les amortissements déjà faits et souvent les dotations prévues des années suivantes.

### Ce que contiennent les documents d'Alix

- Achat en juin 2019. Le comptable a déduit les frais de notaire en charges en 2019 : option « Frais d'acquisition déduits en charges ».
- Immobilisations, toutes mises en service le 01/07/2019 :

| Composant | Valeur d'origine | Durée retenue par le comptable |
|---|---|---|
| Terrain | 21 000 € | non amorti |
| Gros œuvre | 84 000 € | 50 ans |
| Agencements et équipements | 35 000 € | 15 ans |
| Mobilier | 5 000 € | 10 ans |

- Amortissements cumulés au 31/12/2024 : <!-- G3:amort-debut -->24 841,88 €.
- Amortissements différés au 31/12/2024 : 1 200 € d'origine 2019 et 800 € d'origine 2020.
- Déficit pas encore utilisé : 1 300 € d'origine 2019 (case 5GE de la déclaration des revenus 2025). En 2019, les frais de notaire déduits et les charges ont dépassé les six mois de loyers : un déficit est né, et tout l'amortissement de 2019 a été mis de côté. Une partie a servi depuis. L'exemple ne détaille pas les années 2020 à 2024.
- L'exemple suppose qu'aucune facture du comptable n'est payée en 2025 : aucune charge non afférente.

### La saisie de la bascule, pas à pas

1. Onglet **Logements** : option **Frais d'acquisition déduits en charges**, comme le comptable.
2. **Ajouter un logement** : libellé « T2 avenue des Tilleuls », titulaire **Déclarant 1**. Laissez **Date d'acquisition** et **Frais d'acquisition** vides : les frais ont déjà été déduits en 2019. Laissez aussi les dates de location vides : le bien est loué toute l'année 2025.
3. Partie **Immobilisations du logement** : saisissez chaque composant exactement comme dans le tableau du comptable, avec sa **Valeur d'origine (ou valeur d'inscription à l'actif)**, sa **Durée d'amortissement (années)** et sa **Date de mise en service** d'origine, 01/07/2019.
4. Partie **Recettes** du bien, champ **Loyers de l'année** : `9 600`.
5. Partie **Charges** du bien (bouton **Ajouter une charge**) : intérêts 1 400 (charges financières) ; taxe foncière 900 (impôts et taxes) ; copropriété 1 100, assurance propriétaire non occupant 150, petit entretien 300 (autres charges externes).
6. Partie **Amortissements différés repris de l'année précédente** du bien (bouton **Ajouter un stock différé**) : deux lignes, `2019` / `1 200` et `2020` / `800`.
7. Onglet **Reprise de l'année précédente** : case 5GE (année d'origine 2019) = `1 300`.

Si votre comptable avait incorporé les frais. Choisissez l'option « Frais d'acquisition incorporés au prix de revient ». Saisissez pour le terrain et la construction la valeur d'origine du tableau du comptable, qui comprend déjà les frais, et laissez **Frais d'acquisition** vide : sinon les frais seraient comptés deux fois.

### Les trois pièges

Piège 1 : ressaisir les immobilisations comme si elles étaient neuves. Ne saisissez pas la valeur restante avec une date de mise en service en 2025 : l'application amortirait à nouveau ce qui l'a déjà été. Saisissez la valeur d'origine et la date d'origine : l'application recalcule elle-même les amortissements déjà faits.

Piège 2 : ne pas comparer les cumuls. L'application recalcule le cumul à partir des dates et des durées : elle n'a pas besoin de celui du comptable. Comparez la colonne **Amort. début** de l'onglet **Cumul des amortissements et 2033-C** avec les amortissements cumulés fin 2024 du comptable :

| Ligne | Amort. début |
|---|---|
| Constructions | <!-- G3:amort-debut-construction -->9 246,90 € |
| Agencements, installations, travaux | <!-- G3:amort-debut-agencements -->12 842,92 € |
| Autres immobilisations corporelles | <!-- G3:amort-debut-mobilier -->2 752,05 € |
| Total | <!-- G3:amort-debut -->24 841,88 € |

Chaque montant est arrondi au centime séparément : l'addition des trois lignes donne 24 841,87 €, le total exact arrondi donne 24 841,88 €. Ce centime n'est pas une erreur.

Un écart de quelques euros avec le comptable peut venir de la façon de compter les jours de la première année (cas V105, voir les limites). Par exemple, un comptable qui compte six mois de 30 jours en 2019 trouve 24 823,33 €. C'est 18,55 € de moins. Un tel écart ne change ni les dotations des années pleines, ni la limite, ni le stock différé que vous reprenez ; il ne joue que sur la dernière année du plan et sur la valeur restante du bien. Un gros écart signale presque toujours une valeur, une durée ou une date mal recopiée. Le cumul du comptable ne remplace pas celui de l'application, mais vous pouvez le saisir à titre de contrôle : dans l'onglet **Logements**, le champ facultatif **Cumul des amortissements du comptable au 31/12/2024**. L'onglet **Cumul des amortissements et 2033-C** affiche alors, sous la 2033-C, un tableau **Contrôle du cumul repris du comptable** : le cumul calculé, celui du comptable et l'écart (calculé moins saisi). Avec 24 823,33 € saisis pour Alix, l'écart affiché est de <!-- G3:ecart-cumul -->18,55 € et la note renvoie au cas V105. Un écart de l'ordre d'un mois d'amortissement ou moins est présenté comme faible, un écart plus grand comme important : ce seuil est un simple repère d'affichage.

Piège 3 : recalculer le stock différé. Reprenez le stock du comptable tel quel, année d'origine par année d'origine.

### Le résultat de 2025

| Calcul | Montant |
|---|---|
| Dotation 2025 | <!-- G3:dotation -->4 513,33 € |
| dont gros œuvre | <!-- G3:dotation-construction -->1 680 € |
| dont agencements | <!-- G3:dotation-agencements -->2 333,33 € |
| dont mobilier | <!-- G3:dotation-mobilier -->500 € |
| Charges du bien | <!-- G3:charges-bien -->3 850 € |
| Limite (9 600 − 3 850) | <!-- G3:limite -->5 750 € |
| « Différés antérieurs imputés » (stock utilisé) | <!-- G3:differes-imputes -->1 236,67 € |
| Amortissement différé restant | <!-- G3:stock-fin -->763,33 € |
| Résultat fiscal arrondi | <!-- G3:resultat-fiscal -->0 € |

La dotation de l'année passe d'abord (4 513,33 €). Il reste <!-- G3:differes-imputes -->1 236,67 € sous la limite. Le stock le plus ancien est utilisé en premier : <!-- G3:impute-2019 -->1 200 € d'origine 2019, puis <!-- G3:impute-2020 -->36,67 € d'origine 2020. Il reste <!-- G3:stock-fin-2020 -->763,33 € d'origine 2020 pour les années suivantes.

Le résultat est nul : aucune des cases 5NA, 5NY, 5NM ou 5WE n'est remplie. Le déficit de 2019 n'est donc pas utilisé en 2025. Il se reporte : l'onglet Reprise pour l'année suivante l'affiche en case 5GD, année d'origine 2019, pour <!-- G3:deficit-reprise -->1 300 €. Un déficit non utilisé au bout de dix ans est perdu.

Fin 2025, le cumul des amortissements pratiqués est de <!-- G3:cumul-pratique -->29 355,21 € et le cumul des amortissements admis en déduction de <!-- G3:cumul-admis -->28 591,88 €. La différence est le stock différé restant.

### Contrôler la bascule

Le contrôle le plus complet consiste à refaire dans l'outil la dernière année tenue par le comptable (2024) et à comparer avec sa liasse. Cette version calcule seulement l'exercice 2025 : ce contrôle n'y est pas encore possible.

Trois contrôles sont possibles dès maintenant :

- la colonne **Amort. début** de l'outil comparée aux amortissements cumulés fin 2024 du comptable (piège 2) ;
- les dotations 2025 de chaque composant comparées à celles prévues par le tableau des immobilisations du comptable ;
- le cumul du comptable saisi dans le champ de contrôle du bien, dont l'application affiche l'écart avec son propre cumul (piège 2).

### Mon document ne montre que Terrains et Constructions

Certains bilans, surtout simplifiés, n'affichent que deux lignes d'immobilisations, « Terrains » et « Constructions », avec une ligne « Amortissement constructions ». Aucune durée n'y figure. Voici comment reprendre un tel document. L'exemple est fictif : Sacha, déclarant 1, loue un studio meublé « Studio rue des Acacias » depuis le 01/04/2022, au régime réel. Aucun nom, aucune adresse ni aucun chiffre ne vient d'un vrai dossier.

Documents fictifs du comptable de Sacha :

| Bilan | Terrains | Constructions | Amortissement constructions (cumul) |
|---|---|---|---|
| Fin 2022 | 18 000 € | 72 000 € | 1 080 € |
| Fin 2023 | 18 000 € | 72 000 € | 2 520 € |
| Fin 2024 | 18 000 € | 72 000 € | 3 960 € |

Sacha loue le studio toute l'année 2025 : loyers 7 200 €, intérêts d'emprunt 900 €, taxe foncière 700 €, copropriété 800 €, assurance propriétaire non occupant 120 €. Le comptable avait déduit les frais d'acquisition en charges en 2022. Sacha n'a ni amortissement différé ni déficit à reprendre.

La valeur d'origine est le montant brut. Saisissez le montant des lignes « Terrains » et « Constructions » tel qu'il figure au bilan (18 000 € et 72 000 €), jamais la valeur nette (valeur après amortissements). Référence : BOI-BIC-AMT-20-10-20120912 § 190. Si vous possédiez le bien avant de le louer, voyez le cas V131 dans les limites.

La ligne « Amortissement constructions » est un cumul. C'est le total des amortissements déjà pratiqués, pas la dotation d'une année. Elle ne sert pas à trouver la durée directement : elle sert à contrôler le cumul calculé par l'application (voir plus bas).

La date de mise en service est celle d'origine, le 01/04/2022, et non le 01/01/2025 (piège 1). L'application recalcule elle-même les amortissements déjà faits.

Les frais d'acquisition restent vides pour un achat d'une année passée. Choisissez quand même l'option du comptable, ici « Frais d'acquisition déduits en charges » : sans frais saisis, elle est sans effet, et la date d'acquisition vide ne bloque rien.

#### Retrouver la durée

Votre document ne donne pas la durée. Dans la ligne de l'immobilisation, ouvrez **Je n'ai pas la durée**. Deux méthodes, une seule à la fois :

- Champ **Dotation d'une année pleine**. Saisissez la dotation d'une année entière : la durée proposée est la valeur d'origine divisée par cette dotation. Elle convient quand une seule immobilisation est amortie sur la ligne des dotations du compte de résultat d'une année entière de location.
- Champs **Cumul des amortissements à la fin de la première année pleine** puis **Cumul des amortissements à la fin de l'année pleine suivante**. Saisissez le cumul de fin d'une année pleine, puis celui de l'année suivante. La dotation est la différence des deux cumuls.

Pour Sacha : 2 520 € fin 2023 et 3 960 € fin 2024, soit une dotation de 3 960 − 2 520 = 1 440 €. La durée proposée est 72 000 / 1 440 = <!-- G4:duree-par-cumuls -->50 ans. Le bouton **Utiliser cette durée** la reporte dans le champ **Durée d'amortissement (années)** : c'est le seul moyen de la remplir, l'application ne le fait jamais seule.

Pourquoi pas la première année ? La première année est presque toujours partielle : l'amortissement commence à la mise en service et se calcule au prorata de la durée de possession (BOI-BIC-AMT-20-10-20120912 § 240 ; cas V105). Le cumul de fin 2022 de Sacha, 1 080 €, ne donne donc pas la dotation d'une année : 72 000 / 1 080 = <!-- G4:duree-cumul-seul -->66,67, ce qui est faux. Deux précautions pour la méthode des cumuls : la seconde année doit être une année pleine et non la dernière du plan d'amortissement ; les deux cumuls doivent être ceux des amortissements pratiqués (les dotations différées de l'article 39 C comprises), comme la ligne d'amortissement du bilan.

Une durée qui ne tombe pas rond. Avec une valeur de 100 000 € et une dotation de 2 380 €, la durée exacte est 42,02 : l'application l'affiche, propose l'entier le plus proche (42) et vous prévient. Un comptable découpe souvent la ligne en plusieurs composants (gros œuvre, toiture, agencements…), chacun avec sa durée (BOI-BIC-AMT-10-30-20-20130923 § 70). Une seule durée ne reproduira alors pas exactement ses chiffres. L'écart se lit dans le contrôle du cumul. Pour le supprimer, demandez au comptable le tableau des immobilisations et des amortissements (plan d'amortissement) : il donne chaque composant.

#### Contrôler avec le cumul du comptable

Dans l'onglet **Logements**, saisissez `3 960` dans le champ facultatif **Cumul des amortissements du comptable au 31/12/2024**. Le cumul calculé par l'application à cette date est <!-- G4:amort-debut -->3 964,93 € : 1 084,93 € pour 2022 (275 jours sur 365, jours exacts) et 1 440 € pour chacune des années 2023 et 2024. L'écart affiché est de <!-- G4:ecart-cumul -->4,93 €. Il est présenté comme faible : il vient du décompte des jours de 2022 (le comptable a compté neuf mois de 30 jours, cas V105). Il ne change ni la dotation 2025 ni la limite.

#### Le résultat de Sacha en 2025

| Calcul | Montant |
|---|---|
| Dotation 2025 | <!-- G4:dotation -->1 440 € |
| Limite (7 200 − 2 520) | <!-- G4:limite -->4 680 € |
| Résultat fiscal arrondi | <!-- G4:resultat-fiscal -->3 240 € |
| Case de la déclaration | <!-- G4:case -->5NA |
| Montant reporté | <!-- G4:montant-case -->3 240 € |

Fin 2025, le cumul des amortissements pratiqués est de <!-- G4:cumul-pratique -->5 404,93 € et celui des amortissements admis en déduction est le même, <!-- G4:cumul-admis -->5 404,93 € : rien n'est mis de côté.

#### Les amortissements différés et les déficits

Le bilan ne les montre pas. Ils figurent dans l'état de suivi des amortissements différés (article 39 C) et dans le suivi des déficits reportables (déclaration 2033-D) : voir le tableau des documents, plus haut dans cette partie. S'ils manquent, demandez-les au comptable : l'application ne les reconstitue pas. Sacha n'en a pas : c'est un choix de l'exemple, pas une règle.

### Importer la liasse 2033 du comptable

Si votre comptable vous remet sa liasse fiscale au format PDF, le module peut en lire quelques montants à votre place. L'import est une aide : chaque valeur est relue par vous avant d'être écrite, et rien n'est écrit sans votre accord. Il ne remplace aucune des vérifications du guide.

Pas à pas, avec le studio de Sacha (exemple fictif ci-dessus) :

1. Le mieux est de créer d'abord le logement dans l'onglet **Logements**, avec sa ligne Terrain et sa ligne Construction, et de saisir la date de mise en service d'origine : l'import remplit les champs d'un logement qui existe déjà. Sans logement dans le module, la relecture propose **Nouveau logement** : vous saisissez son nom dans **Nom du nouveau logement** (il n'est jamais tiré du PDF) et le logement n'est créé qu'au clic sur « Appliquer » ; « Annuler » ne crée rien. L'import ne crée jamais d'immobilisation : sa nature (terrain, construction, agencements…) ne se devine pas. Sur un nouveau logement, seul le cumul des amortissements du comptable est repris ; ajoutez ensuite les immobilisations dans l'onglet Logements, puis relancez l'import pour reprendre leurs valeurs.
2. Dans l'onglet **Logements**, choisissez **Importer une liasse ou un bilan (PDF)…**, puis le fichier. Le PDF peut contenir uniquement la liasse ou un bilan complet de plusieurs dizaines de pages : seules les pages de la liasse (2033-B et 2033-C) fournissent des valeurs à reprendre ; les pages rédigées par le cabinet, si elles sont reconnues, ne servent qu'à des vérifications (voir « Importer le bilan de mon cabinet », plus bas). Un fichier d'un autre exercice que celui du module est refusé.
3. Dans la fenêtre de relecture, choisissez le logement dans la liste **Logement concerné par la liasse**, puis cochez **Cette liasse ne concerne que ce logement**. La liasse est établie par entreprise : si vous louez plusieurs logements, elle les regroupe tous, et l'application ne sait pas les séparer. Tant que le logement n'est pas choisi et la case cochée, aucune ligne ne peut être cochée. Changer de logement décoche la case.
4. Relisez chaque ligne : valeur trouvée (modifiable), repère lu dans le document, page, confiance (« lu », « à vérifier »), valeur actuelle du champ. Une valeur peut être corrigée dans la fenêtre : c'est celle qui sera écrite. Les postes qui ne servent qu'à contrôler la cohérence de la liasse (les autres lignes du compte de résultat et du tableau des immobilisations) sont masqués ; une case permet de les afficher, sans qu'ils puissent être appliqués.
5. Choisissez « Appliquer ». Si un champ contenait déjà une autre valeur, l'application demande confirmation champ par champ avant de la remplacer. « Annuler » ne change rien.

Ce qui est lu, et dans quel champ du logement choisi :

| Poste de la liasse | Champ du module | Conditions |
|---|---|---|
| Terrains, valeur brute au début de l'exercice (case 420) | **Valeur d'origine (ou valeur d'inscription à l'actif)** de la ligne Terrain | une seule ligne de nature Terrain dans le logement |
| Constructions, valeur brute au début de l'exercice (case 430) | **Valeur d'origine (ou valeur d'inscription à l'actif)** de la ligne Construction | une seule ligne de nature Construction dans le logement |
| Total des amortissements au début de l'exercice (case 570) | **Cumul des amortissements du comptable au 31/12/2024** du logement | lu « à vérifier » si une case de terrain (510, 512) est non nulle, ou si 540 ou 560 est non nulle alors que le logement n'a qu'un terrain et une construction, ou si l'une de ces quatre cases n'a pas pu être lue |
| Constructions, dotations de l'exercice (case 522) | **Dotation d'une année pleine**, dans la zone **Je n'ai pas la durée** | aucune diminution (cases 524 et 434 à 0) et construction en service au plus tard le 01/01/2025 ; toujours « à vérifier » : l'exercice doit durer 12 mois et ne pas être la dernière année du plan d'amortissement |

*Ajout du 2026-12-10 (version 0.52.0), remplace la condition de la ligne de la case 522 : amortissements au début de l'exercice (case 520 positive), dotation positive, aucune entrée, sortie ni reprise (cases 432, 434 et 524 à 0), pas la dernière année du plan (526 inférieure à 436), terrain séparé et non amorti ; la date de mise en service n'est plus exigée ; la ligne est cochée d'office (non cochée seulement si la date saisie contredit la liasse) ; toujours « à vérifier » : l'exercice doit durer 12 mois. Pour un bilan de cabinet, la date reste exigée.*

Si une ligne manque ou est en double (aucune ligne Terrain, deux lignes Construction), la ligne de la relecture n'est pas cochable et dit pourquoi : saisissez alors la valeur à la main. L'import ne choisit jamais à votre place.

Ajout du 2026-12-09 (J53) : créer le terrain et la construction pendant l'import. Changements par rapport au texte ci-dessus : l'import peut désormais créer le terrain et la construction (cases décochées d'office, voir ci-dessous) ; le cumul de la case 570 est aussi lu « à vérifier » si l'une des cases 495, 500, 530, 540, 550 ou 560 est non nulle alors que le logement n'a qu'un terrain et une construction, ou si l'une de ces huit cases n'a pas pu être lue ; la dotation de la case 522 exige aussi une case 432 à 0 ; quand elle est proposée, la case de création remplace la saisie à la main ; la case 430 étant une valeur brute, saisir en plus des frais d'acquisition déjà incorporés les compterait deux fois. Dans la fenêtre de relecture, le bloc des immobilisations à créer apparaît quand le logement choisi (et confirmé) n'a pas de terrain ou pas de construction. Chaque case est décochée au départ ; rien n'est créé avant **Appliquer**, et **Annuler** ne crée rien. La case **Créer le terrain** est proposée si la case 420 est lue et positive, et si les cases 422, 424, 510 et 512 sont lues à 0 (un terrain n'est jamais amorti). La case **Créer la construction** est proposée si la case 430 est lue et positive, si 432 et 434 sont lues à 0 et si la liasse ne renseigne aucune autre immobilisation (cases 495, 497, 500, 502, 530, 532, 540, 542, 550, 552, 560, 562) : sinon l'écran nomme ces lignes ; créez alors ces immobilisations dans l'onglet Biens avec leur nature, puis relancez l'import, ou saisissez à la main. Les cases 400 à 416 et 440 à 486 du cadre I (valeurs brutes des autres immobilisations) ne sont pas lues : vérifiez-les sur votre liasse.

*Ajout du 2026-12-10 (version 0.52.0) : les cases « Créer le terrain » et « Créer la construction » restent décochées d'office ; en revanche la ligne de la dotation (case 522) est cochée d'office quand la liasse le permet (voir l'ajout ci-dessous).*

L'immobilisation créée ne porte que sa valeur : la liasse ne donne ni la date de mise en service, ni la durée d'amortissement, ni le découpage en composants, et rien n'est inventé. Saisissez la date de mise en service (et, pour la construction, la durée ou « Je n'ai pas la durée ») dans l'onglet Biens : tant que ces champs sont vides, le module n'affiche aucun résultat, ni le contrôle du cumul, ni la reprise vers l'impôt sur le revenu, et le message « Saisie incomplète » nomme le logement, l'immobilisation et le champ manquant. Pour la construction, le découpage en composants figure dans le tableau des immobilisations et des amortissements de votre comptable. Sur une construction créée, la dotation de la case 522 est proposée, non cochée, seulement si des amortissements existent au début de l'exercice (case 520) ; elle ouvre « Je n'ai pas la durée » et n'est pas enregistrée tant que vous n'avez pas cliqué sur **Utiliser cette durée**.

*Ajout du 2026-12-10 (version 0.52.0), remplace la phrase précédente sur la ligne 522 d'une construction créée : la dotation de la case 522 est désormais cochée d'office, même sans date de mise en service, quand des amortissements existent au début de l'exercice (case 520 positive) et que les autres conditions tiennent ; elle n'est plus « non cochée ». Elle alimente seulement la durée proposée sous le champ Durée, qui n'est remplie que par **Utiliser cette durée**. La date ne figure toujours pas dans la liasse : saisissez-la d'après votre comptable.*

Ce que l'import ne fait pas, et qui reste à saisir à la main :

- la date de mise en service d'origine et la durée d'amortissement (premier piège). La dotation importée remplit seulement la zone **Je n'ai pas la durée** : la durée n'est remplie que lorsque vous choisissez **Utiliser cette durée**, comme dans la méthode décrite plus haut (pour Sacha : 72 000 / 1 440 = 50 ans) ;

*Ajout du 2026-12-10 (version 0.52.0), remplace la puce précédente pour la durée : la date de mise en service d'origine reste à saisir à la main (premier piège) ; la durée d'amortissement est proposée par l'écran sous le champ Durée après l'import (voir l'ajout ci-dessous), et n'est remplie que par **Utiliser cette durée**.*
- le stock d'amortissements différés (article 39 C du CGI) et les déficits antérieurs : ils ne figurent pas dans la liasse et ne sont pas importés ;
- les frais d'acquisition : s'ils sont incorporés à la valeur des immobilisations de la liasse, le champ **Frais d'acquisition** reste vide ;
- le cumul du comptable est un contrôle sans effet sur le calcul : un écart de quelques euros avec le cumul calculé est attendu, la liasse étant sans centimes.

*Ajout du 2026-12-10 (version 0.52.0) : où lire la date, et comment la durée est proposée après l'import.*

- La date de mise en service est celle de l'origine du logement, point de départ de l'amortissement ; elle peut différer de la date d'achat (BOI-BIC-AMT-20-10 § 120 et 140). La liasse (formulaire 2033-C) ne porte aucune date : demandez-la à votre comptable. Tant que le champ est vide, il le dit sous lui, et l'application ne la devine jamais.
- La durée est proposée par l'application, sous le champ **Durée d'amortissement (années)** et sans déplier **Je n'ai pas la durée**, quand la liasse (ou le bilan) vient d'être importée : valeur brute des constructions divisée par la dotation de l'exercice (cases 430 et 522 de la liasse). La phrase porte la marque « importé, à vérifier » et ne répète aucun montant. Le bouton **Utiliser cette durée** la reporte d'un geste ; rien n'est rempli sans lui.
- Pour une liasse, la dotation est proposée sans la date, si des amortissements existaient au début de l'exercice (case 520 positive), si la dotation est positive, si aucune entrée, sortie ou reprise n'a modifié la ligne Constructions (cases 432, 434 et 524 à 0), si la construction n'est pas à sa dernière année (526 inférieure à 436) et si le terrain est séparé et non amorti. Cette ligne est cochée d'office, même sans date ; elle reste non cochée si la date saisie est postérieure au 1er janvier de l'exercice alors que des amortissements existent (contradiction) : cochez-la alors dans la relecture pour que la durée soit proposée. Sinon, la phrase sous le champ dit pourquoi aucune durée n'est proposée.
- Une date saisie postérieure au 1er janvier de l'exercice alors que la liasse montre des amortissements au début de l'exercice est signalée comme une contradiction ; rien n'est tranché à votre place.
- Réserves écrites avec la proposition : le comptable peut avoir réparti la construction en plusieurs composants (une durée entière ne prouve pas le contraire), l'exercice doit compter douze mois, aucune réévaluation ne doit avoir modifié la valeur brute. Pour un bilan seul, la date de mise en service reste nécessaire : le bilan ne donne pas l'amortissement du début de l'exercice.

Chaque champ écrit par l'import porte la marque « importé, à vérifier », dans l'écran du module comme dans le parcours par questions. La marque disparaît dès que vous modifiez le champ ; elle n'est jamais enregistrée dans le fichier. Le fichier du foyer est le même que si vous aviez saisi les mêmes valeurs à la main : la dotation de la zone **Je n'ai pas la durée** n'y figure pas, comme pour une saisie manuelle.

Si le PDF ne peut pas être lu (chiffres illisibles, document protégé, aucun exercice reconnu), l'application l'indique par un message et ne reprend rien : saisissez les montants à la main.


### Importer le bilan de mon cabinet

Cette section s'adresse à quelqu'un qui n'a jamais lu un bilan comptable. Elle explique d'abord les deux sortes de pages que le comptable peut vous remettre, puis ce que l'application en fait.

#### Bilan de cabinet et liasse fiscale : deux documents, souvent dans le même PDF

- Le bilan du cabinet : ce sont des pages rédigées par le cabinet comptable, avec sa propre mise en page. Le bilan actif liste ce que l'entreprise possède (ici : le terrain, la construction, avec leur valeur d'achat « brute », les amortissements déjà pratiqués et la valeur « nette » qui reste). Le compte de résultat liste les produits (les loyers) et les charges de l'année, dont la dotation aux amortissements (la part de la valeur des biens déduite chaque année), et se termine par le résultat de l'exercice (bénéfice ou perte).
- La liasse fiscale : ce sont les formulaires officiels que le comptable remplit pour l'administration. Pour ce module, deux tableaux comptent : la 2033-B (le compte de résultat) et la 2033-C (les immobilisations et leurs amortissements). Chaque ligne porte un numéro de case (420, 430, 570…). Le contenu et la présentation sont ceux du formulaire, identiques d'un cabinet à l'autre.

Le PDF que vous remet le comptable est souvent un seul fichier de plusieurs dizaines de pages qui contient les deux. L'application les distingue elle-même. Elle ne lit que l'exercice clos au 31/12/2025.

#### Ce que l'application fait selon le contenu du PDF

Le bouton est le même dans tous les cas : onglet **Logements**, **Importer une liasse ou un bilan (PDF)…**.

*Ajout du 2026-12-10 (version 0.46.0) : le bouton **Importer une liasse ou un bilan (PDF)…** n'est plus dans l'onglet **Logements**. Il est en haut de la page, dans la barre du module, à côté du bouton qui change de vue : il est donc au même endroit dans le parcours par questions et dans la vue experte, et il ne bouge pas quand vous changez de vue. Grisé, il dit pourquoi quand vous passez la souris dessus (aucun foyer ouvert). Quand aucun logement n'est encore saisi, la liste vide et le parcours renvoient à ce bouton : la relecture propose alors « Nouveau logement » et les cases « Créer le terrain » et « Créer la construction ». Partout où ce guide dit « onglet Biens, Importer une liasse ou un bilan », lire « bouton en haut de la page ».*

| Le PDF contient | Ce que fait l'application |
|---|---|
| La liasse seule | La lecture décrite dans la section précédente, inchangée. |
| La liasse et les pages du cabinet | Seules les valeurs de la liasse sont reprises. Les pages du cabinet ne servent qu'à des vérifications. |
| Les pages du cabinet seules | Trois valeurs au plus sont proposées, sous conditions, toutes « à vérifier ». |
| Rien de reconnu | Un refus, sans fenêtre de relecture : « Ce PDF ne contient ni la liasse fiscale 2033 ni les pages de bilan et de compte de résultat reconnues : rien ne peut être importé. Saisissez les montants à la main. » |

Une liasse reconnue mais refusée (exercice autre que 2025, page manquante ou en double) est refusée telle quelle : les pages du cabinet ne la remplacent jamais.

#### Avec une liasse : les pages du cabinet servent à vérifier

Quand le PDF contient la liasse, seules ses valeurs peuvent être écrites dans le logement. Les valeurs lues sur les pages du cabinet apparaissent en plus dans la relecture, sur des lignes préfixées « Cabinet — », visibles en cochant « Afficher les postes de contrôle seul (jamais applicables) ». Elles servent à quatre vérifications, repliées sous la ligne « Contrôles de cohérence : … » (dépliez pour voir une ligne par contrôle et le détail du calcul) :

- le résultat de l'exercice du cabinet est comparé au bénéfice ou à la perte de la liasse (ligne 310) ;
- le total des produits d'exploitation du cabinet est comparé à la ligne 232 de la liasse ;
- le total des charges d'exploitation du cabinet est comparé à la ligne 264 ;
- les dotations aux amortissements du cabinet sont comparées à la ligne 254.

Chaque contrôle dit « réussi », « en écart de … € » ou « non vérifiable » (dans le détail déplié : « non évaluable » : l'une des deux valeurs n'a pas été lue). Un écart d'au plus 1 € est toléré, la liasse étant sans centimes. Les trois derniers contrôles sont marqués « Informatif » : un écart n'est pas forcément une erreur, car le cabinet et la liasse peuvent ne pas classer les comptes de la même façon. Un écart n'est jamais enregistré et ne modifie ni les valeurs de la liasse ni leur niveau de confiance : il invite seulement à relire.

Si les pages du cabinet sont présentes mais n'ont pas pu être lues, la liasse est reprise seule et la relecture le dit : « Les pages du cabinet n'ont pas pu être lues (…) : aucun contrôle croisé. »

#### Sans liasse : ce qui est repris, et pourquoi si peu

Quand le PDF ne contient que les pages du cabinet, la relecture porte le titre **Logement concerné par le bilan** et la case à cocher s'appelle **Ce bilan ne concerne que ce logement** : le bilan est établi pour toute l'entreprise, donc pour tous vos logements, et l'application ne sait pas les séparer. Elle propose au plus trois valeurs, toutes « à vérifier » :

| Poste du bilan | Champ du module | Conditions |
|---|---|---|
| Terrains, valeur brute | **Valeur d'origine (ou valeur d'inscription à l'actif)** de la ligne Terrain | une seule ligne de nature Terrain dans le logement |
| Constructions, valeur brute | **Valeur d'origine (ou valeur d'inscription à l'actif)** de la ligne Construction | une seule ligne de nature Construction et aucune ligne « Agencements, installations, travaux » |
| Dotations aux amortissements sur immobilisations | **Dotation d'une année pleine**, dans la zone **Je n'ai pas la durée** | exercice civil de 12 mois lu sur la page de garde, construction en service au plus tard le 01/01/2025, une seule immobilisation amortissable dans le logement, aucun des deux cumuls de la zone saisi |

Les raisons de ces conditions :

- Constructions et agencements regroupés. La ligne « Constructions » d'un bilan peut regrouper la construction et ses agencements, que le bilan ne sépare pas. Si votre logement a une ligne « Agencements, installations, travaux », la reprise est refusée ; sinon elle est proposée avec une réserve. Dans les deux cas, comparez avec le tableau des immobilisations du comptable.
- Une dotation pour toutes les immobilisations. La ligne de dotation du bilan porte sur toutes les immobilisations amorties de l'entreprise. Elle n'est la dotation de la construction que si c'est la seule immobilisation amortie, et l'exercice ne doit être ni le dernier du plan d'amortissement ni marqué par une cession. Si la période de l'exercice n'est pas lue sur la page de garde, la dotation n'est pas proposée.
- Pas de cumul des amortissements. Le cumul du bilan est celui du 31/12/2025, alors que le champ **Cumul des amortissements du comptable au 31/12/2024** attend celui de la fin de l'exercice précédent. Il n'est jamais tiré du bilan : la relecture le rappelle. Saisissez-le d'après le bilan de l'exercice précédent ou d'après la liasse.

Si une ligne n'est pas cochable, elle dit pourquoi (aucune ligne Terrain, deux lignes Construction, agencements présents…) : saisissez alors la valeur à la main. L'application ne choisit jamais à votre place.

#### Créer le logement depuis la relecture

Si le module n'a encore aucun logement, la relecture propose **Nouveau logement**, seul choix possible, et une zone **Nom du nouveau logement**. Le nom est celui que vous saisissez : il n'est jamais tiré du PDF. Tant que le nom est vide, la case de confirmation non cochée ou qu'aucune ligne n'est applicable, **Appliquer** reste grisé et une phrase rouge en bas de la fenêtre dit pourquoi (par exemple « Saisissez le nom du nouveau logement. »). Le logement n'est créé qu'au clic sur **Appliquer**, et seulement si au moins une valeur est écrite ; **Annuler** ne crée rien.

L'application ne crée jamais d'immobilisation : ni la liasse ni les pages du cabinet ne listent les immobilisations une à une avec leur nature, et cette nature (terrain, construction, agencements, mobilier) ne se devine pas. Vous la choisissez dans l'onglet **Logements**. Conséquences :

- avec une liasse, un nouveau logement reçoit seulement le cumul des amortissements du comptable ; ajoutez ensuite les immobilisations, puis relancez l'import pour reprendre leurs valeurs ;
- avec des pages du cabinet seules, rien ne peut être repris dans un nouveau logement : aucun logement n'est créé et la relecture le dit. Créez d'abord le logement et ses immobilisations dans l'onglet **Logements**, puis relancez l'import.

#### L'exemple de Sacha (exemple fictif)

Sacha (voir « Mon document ne montre que Terrains et Constructions ») a reçu de son comptable un PDF qui ne contient que les pages du cabinet. Sacha crée d'abord le logement « Studio rue des Acacias » dans l'onglet **Logements**, avec une ligne Terrain et une ligne Construction, et saisit la date de mise en service d'origine, le 01/04/2022. Sacha lance l'import, choisit le logement, coche **Ce bilan ne concerne que ce logement** et lit la relecture :

- Terrains : 18 000 €, « à vérifier », proposé pour la ligne Terrain ;
- Constructions : 72 000 €, « à vérifier », proposé pour la ligne Construction ;
- dotation aux amortissements : 1 440 €, « à vérifier », proposée comme dotation d'une année pleine (l'exercice est civil, la construction est la seule immobilisation amortie).

Sacha compare chaque valeur avec le papier, puis applique. Restent à saisir à la main : le cumul des amortissements au 31/12/2024 (3 960 €, d'après le bilan de fin 2024), puis le bouton **Utiliser cette durée** (72 000 / 1 440 = 50 ans). Le résultat est le même qu'avec une saisie entièrement manuelle : 3 240 € pour la case 5NA, comme dans l'exemple plus haut.

#### Ce qui reste à saisir à la main

Quel que soit le contenu du PDF, l'import ne reprend jamais :

- la date de mise en service d'origine et la durée d'amortissement (premier piège) : la durée n'est remplie que lorsque vous choisissez **Utiliser cette durée** ;
- le cumul des amortissements au 31/12/2024, quand il vient d'un bilan de cabinet seul ;
- les frais d'acquisition : s'ils sont incorporés à la valeur des immobilisations du document, le champ **Frais d'acquisition** reste vide ;
- le stock d'amortissements différés (article 39 C du CGI) et les déficits antérieurs ;
- la nature des immobilisations, qui est toujours votre choix.

#### Une lecture mise au point sur un seul cabinet

La lecture des pages du cabinet a été mise au point sur la mise en page d'un seul cabinet ; aucune source officielle ne la décrit. Toute valeur lue est « à vérifier ». Un autre cabinet peut donner des lignes « non trouvé » : saisissez-les à la main.

Cette réserve ne concerne que les pages rédigées par le cabinet : la liasse, elle, suit la présentation officielle du formulaire.

#### Quand les chiffres sont illisibles

Certains PDF écrivent leurs chiffres avec une police dont l'application ne sait pas lire les caractères (aucune table de correspondance). Plutôt que de deviner un chiffre, l'application refuse :

- si ce sont les pages retenues de la liasse ou, sans liasse, celles du cabinet, le refus dit : « Ce PDF écrit des chiffres avec une police dont l'application ne sait pas lire les caractères (aucune table de correspondance) : l'import automatique est impossible, saisissez les montants à la main. » ;
- si la liasse est lisible mais que les pages du cabinet ne le sont pas, la liasse est reprise seule, avec le rappel « Les pages du cabinet n'ont pas pu être lues (chiffres écrits avec une police illisible) : aucun contrôle croisé. »

Dans les deux cas, rien n'est écrit à votre place : saisissez les montants à la main, comme dans la méthode de la partie B.

## Lexique

**Amortissement** : façon de déduire le coût d'un bien durable petit à petit, sur sa durée d'utilisation. La part de l'année s'appelle la **dotation**.

**BIC** : bénéfices industriels et commerciaux. C'est la catégorie de revenus dans laquelle l'impôt classe la location meublée.

**Cession** : la vente d'un bien.

**Charges non afférentes** : dépenses de votre activité de loueur qui ne concernent pas un logement précis (la comptabilité, par exemple). Elles ne comptent pas dans la limite de l'amortissement.

**Composant** : morceau d'un immeuble qui s'use à son propre rythme (gros œuvre, agencements…). Chaque composant a sa durée d'amortissement.

**Différé (art. 39 C)** : la part de l'amortissement de l'année qui dépasse la limite (loyers moins charges du bien). Elle est mise de côté (on parle de **stock** différé) et déduite les années suivantes, quand la limite le permet.

**Exercice** : l'année comptable, du 1er janvier au 31 décembre.

**Imputer** : utiliser un montant mis de côté (amortissement différé ou déficit) pour le déduire d'un résultat.

**Liasse** : l'ensemble des formulaires de la déclaration de résultat (2031 et 2033-A à G). Ce module ne la remplit pas ; il en calcule les principaux montants.

**LMNP** : loueur en meublé non professionnel.

**Micro-BIC et réel** : les deux façons de déclarer une location meublée. Au **micro-BIC**, vous déclarez vos loyers et l'impôt applique un abattement forfaitaire, sans tenir compte de vos charges réelles. Au **réel**, vous calculez le vrai résultat : loyers moins charges moins amortissements. Ce module concerne le réel. Les cases du micro-BIC se saisissent dans le module IR.

**Prorata** : en proportion. Par exemple, 306 jours sur 365 de l'amortissement annuel.

**Valeur brute** : la valeur d'origine d'une immobilisation, frais incorporés compris.

**VNC (valeur nette comptable)** : la valeur d'origine d'un bien moins les amortissements déjà faits. Exemple : un mobilier de 4 000 € amorti de 335,34 € a une VNC de 3 664,66 €. Le terme apparaît dans la note de l'onglet Logements, sous les dates de cession, et dans la trace du calcul.

## Limites de l'outil

### Ce que le module ne fait pas

- Il ne calcule que **l'exercice 2025**. Une autre année ne peut pas être saisie dans cette version.
- Il ne recopie pas d'une année sur l'autre : les stocks différés et les déficits se ressaisissent à la main, à partir de l'onglet Reprise pour l'année suivante.
- Le **cumul des amortissements du comptable** ne remplace pas le calcul : l'application le recalcule à partir des dates et des durées, et le champ facultatif de contrôle n'en tire qu'un écart affiché (piège 2 de la partie B).
- Un logement que vous **possédiez déjà avant de le louer** en meublé : saisissez sa valeur réelle à la date d'inscription à l'actif, répartie entre terrain et construction à cette date (cas V131). Le module ne calcule rien de plus.
- La **réduction d'impôt de l'article 199 sexvicies** du CGI et le **régime de l'article 39 G** du CGI ne sont pas pris en charge.
- La **vente d'un bien** : la plus-value immobilière n'est pas calculée, ni le résultat de la vente des **meubles** (cas V128). Un message l'indique dès qu'une date de cession est saisie.
- Le **loueur en meublé professionnel** (LMP), la TVA, les acomptes et l'amortissement dégressif ne sont pas traités.
- Un **bien partagé** entre deux déclarants n'est pas pris en charge : chaque bien a un seul titulaire.
- La **liasse** (2031, 2033) n'est ni remplie ni envoyée.

### Les points que les textes ne tranchent pas (cas V)

Sur ces points, ImpotSource applique une lecture qu'il annonce, faute de règle écrite ou d'exemple officiel. Le détail est dans le document des cas à vérifier du projet.

- **V105** : la façon de compter les jours de la première et de la dernière année (ImpotSource compte les jours exacts, sur 365 ou 366).
- **V113** : le partage des frais de notaire incorporés entre le terrain et la construction (ImpotSource les partage au prorata de leurs valeurs).
- **V103 et V118** : la limite de 500 € des petits achats s'entend hors taxes ; le cas d'un logement meublé et celui d'un loueur qui ne récupère pas la TVA ne sont pas tranchés.
- **V119** : l'arrondi à l'euro des lignes de la liasse (ImpotSource arrondit chaque ligne puis recalcule le résultat).
- **V120 et V121** : avec plusieurs biens, le partage de l'amortissement différé entre les biens et l'ordre d'utilisation des stocks.
- **V122** : une seule période de location par bien et par an ; un mois vide entre deux locataires compte comme loué.
- **V123 et V127** : l'année de la vente, l'amortissement s'arrête la veille de la vente ; la dispense d'amortissement cette année-là n'est pas proposée.
- **V126** : la part du loyer qui correspond au terrain n'est pas isolée.
- **V129 et V130** : un composant retiré ou mis en service le jour de la vente ou après.
- **V111** : quand un bien n'est plus loué, l'ordre d'utilisation de son stock différé.
- **V124 et V125** : le choix « recettes soumises aux cotisations sociales » est le vôtre ; l'alerte au-delà de 23 000 € est une simple information.

*Ajout du 2026-12-10 (J54, étape 4) : dans la fenêtre de relecture de la liasse ou du bilan, une phrase juste au-dessus de **Appliquer** dit combien de valeurs seront reprises, combien ne le seront pas (lignes décochées, non trouvées ou non applicables à ce logement : voir la colonne « Remarque »), et nomme les cases **Créer le terrain** et **Créer la construction** qui ne sont pas cochées. Ces cases, situées sous le choix du logement, restent décochées d'office : cochez-les pour reprendre le terrain et la construction de la liasse, rien n'est créé avant **Appliquer**.*
