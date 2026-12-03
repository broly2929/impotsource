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

Les écrans décrits dans ce guide sont ceux de la **Vue experte**. Le bouton placé en haut du module, **Vue experte** ou **Parcours par questions** selon la vue affichée, fait passer de l'une à l'autre : le parcours pose les mêmes questions une à une et remplit les mêmes champs, donc les chiffres et les cases de ce guide valent pour les deux.

- En haut : un rappel que l'application simule et ne conseille pas.
- Au centre, les onglets, en trois groupes repérés par leur couleur et par un repère de groupe (**Saisie**, **Résultats**) qui n'est pas un onglet :
  - **Saisie**, pour saisir : **Biens**, **Titulaires** et **Reprise de l'année précédente** ;
  - **Résultats**, pour lire les résultats : **Résultat**, **Cumul des amortissements et 2033-C**, **Suivi des différés**, **Reprise pour l'année suivante**, **Trace** (le détail de chaque calcul) et **Mentions** ;
  - **Aide** : ce guide.
- À droite : l'état du calcul (« Calcul à jour », « Saisie incomplète » ou « Calcul refusé »), le bouton **Reprendre dans le module IR** et le bouton **Ouvrir l'aide dans une fenêtre**.

Le calcul se refait à chaque frappe. Un champ marqué d'une étoile (*) est obligatoire ; un champ marqué « (facultatif) » peut rester vide. Un champ mal rempli affiche un message juste en dessous, et le panneau de droite indique lequel.

Pour garder ce guide sous les yeux pendant la saisie, cliquez sur **Ouvrir l'aide dans une fenêtre** (en haut de l'onglet **Aide** ou dans le panneau de droite) : le guide s'ouvre dans une fenêtre séparée, que vous pouvez déplacer et redimensionner à côté de la saisie. Une seule fenêtre d'aide est ouverte à la fois ; un second clic la ramène au premier plan.

À côté du libellé de chaque champ, un bouton **?** donne une aide courte : à quoi sert le champ, s'il est obligatoire, ce qui se passe s'il reste vide et où trouver le chiffre dans les documents de votre comptable. Le même texte s'affiche en infobulle quand vous survolez le champ. Au clavier, le bouton **?** s'atteint avec la touche Tab ; Entrée ou Espace affiche ou masque l'aide sous le champ.

Les situations rares sont regroupées dans une zone repliée **Cas particuliers** : date de cession, bien non loué sur tout l'exercice, valeur locative de l'occupation privée, date de sortie d'une immobilisation (dans chaque bien), et case « comptabilité super simplifiée » (en haut de l'onglet **Biens**). La zone se déplie d'elle-même dès qu'une valeur y est saisie ou lue dans un fichier ; son titre indique combien de valeurs elle contient. Si vous n'avez aucun de ces cas, vous n'avez pas à l'ouvrir.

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

Onglet **Biens**, en haut : la liste **Option pour les frais d'acquisition (identique pour tous les biens)**.

Les frais d'acquisition sont les frais liés à l'achat : droits d'enregistrement, rémunération du notaire, commissions. La règle fiscale laisse deux possibilités :

- les incorporer au prix : ils s'ajoutent à la valeur du bien et s'amortissent avec lui ;
- les déduire en charges l'année de l'achat.

Ce choix vaut pour tous vos biens et ne peut plus être changé ensuite (BOI-BIC-AMT-10-30-30-10-20140908 § 50). L'exemple choisit l'incorporation. Ce n'est pas une recommandation : c'est à vous de choisir.

La case **Comptabilité super simplifiée** (zone repliée **Cas particuliers**, en haut de l'onglet **Biens**) correspond à une façon simplifiée de tenir les comptes. Dans l'application, elle n'a aucun effet sur le calcul ; l'exemple la laisse décochée.

### Étape 3 — Créer le bien

Cliquez sur **Ajouter un bien**, puis remplissez :

| Champ | Saisie de l'exemple | Où trouver le chiffre |
|---|---|---|
| Libellé du bien | Studio rue des Lilas | Un nom de votre choix |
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

Les libellés entre guillemets sont ceux de l'onglet **Résultat**, partie **Par bien**.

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

Dans le panneau de droite, cliquez sur **Reprendre dans le module IR**. Le bouton est grisé tant que le calcul n'est pas à jour.

Le module recopie dans le module IR, onglet **Location meublée (LMNP)** :

- la case du résultat de l'année : ici 5NY = <!-- G1:montant-case -->300 € ;
- les déficits des années passées que vous avez saisis dans l'onglet **Reprise de l'année précédente** (ici, aucun).

Le déficit de 300 € de 2025 n'est pas recopié en 5GJ : il ne servira que l'année prochaine. Une case sans objet est vidée. Si une case contenait déjà une autre valeur, une fenêtre affiche l'ancienne et la nouvelle valeur et vous demande de confirmer. Les cases du micro-BIC ne sont pas touchées.

Le module IR calcule ensuite l'impôt du foyer avec ce résultat. Lors de votre déclaration en ligne, vous reportez la même case sur la 2042 C PRO.

### Étape 12 — Enregistrer et noter ce qui servira l'année suivante

Menu **Fichier**, **Enregistrer sous…** : le fichier `.impotsource` garde toute votre saisie (foyer et location meublée). Il est chiffré sur votre ordinateur. Gardez-le : l'année suivante, vous repartirez des mêmes biens et des mêmes immobilisations.

Ouvrez ensuite l'onglet **Reprise pour l'année suivante**. Il affiche ce qu'il faudra saisir l'an prochain :

- **Stocks différés par bien** : Studio rue des Lilas, <!-- G1:stock-reprise -->490,83 € d'origine 2025. L'an prochain, ce montant ira dans la partie **Amortissements différés repris de l'année précédente** du bloc du bien ;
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

1. Onglet **Biens** : option **Frais d'acquisition déduits en charges**, comme le comptable.
2. **Ajouter un bien** : libellé « T2 avenue des Tilleuls », titulaire **Déclarant 1**. Laissez **Date d'acquisition** et **Frais d'acquisition** vides : les frais ont déjà été déduits en 2019. Laissez aussi les dates de location vides : le bien est loué toute l'année 2025.
3. Partie **Immobilisations du bien** : saisissez chaque composant exactement comme dans le tableau du comptable, avec sa **Valeur d'origine (ou valeur d'inscription à l'actif)**, sa **Durée d'amortissement (années)** et sa **Date de mise en service** d'origine, 01/07/2019.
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

Un écart de quelques euros avec le comptable peut venir de la façon de compter les jours de la première année (cas V105, voir les limites). Par exemple, un comptable qui compte six mois de 30 jours en 2019 trouve 24 823,33 €. C'est 18,55 € de moins. Un tel écart ne change ni les dotations des années pleines, ni la limite, ni le stock différé que vous reprenez ; il ne joue que sur la dernière année du plan et sur la valeur restante du bien. Un gros écart signale presque toujours une valeur, une durée ou une date mal recopiée. Le cumul du comptable ne remplace pas celui de l'application, mais vous pouvez le saisir à titre de contrôle : dans l'onglet **Biens**, le champ facultatif **Cumul des amortissements du comptable au 31/12/2024**. L'onglet **Cumul des amortissements et 2033-C** affiche alors, sous la 2033-C, un tableau **Contrôle du cumul repris du comptable** : le cumul calculé, celui du comptable et l'écart (calculé moins saisi). Avec 24 823,33 € saisis pour Alix, l'écart affiché est de <!-- G3:ecart-cumul -->18,55 € et la note renvoie au cas V105. Un écart de l'ordre d'un mois d'amortissement ou moins est présenté comme faible, un écart plus grand comme important : ce seuil est un simple repère d'affichage.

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

Dans l'onglet **Biens**, saisissez `3 960` dans le champ facultatif **Cumul des amortissements du comptable au 31/12/2024**. Le cumul calculé par l'application à cette date est <!-- G4:amort-debut -->3 964,93 € : 1 084,93 € pour 2022 (275 jours sur 365, jours exacts) et 1 440 € pour chacune des années 2023 et 2024. L'écart affiché est de <!-- G4:ecart-cumul -->4,93 €. Il est présenté comme faible : il vient du décompte des jours de 2022 (le comptable a compté neuf mois de 30 jours, cas V105). Il ne change ni la dotation 2025 ni la limite.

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

**VNC (valeur nette comptable)** : la valeur d'origine d'un bien moins les amortissements déjà faits. Exemple : un mobilier de 4 000 € amorti de 335,34 € a une VNC de 3 664,66 €. Le terme apparaît dans la note de l'onglet Biens, sous les dates de cession, et dans la trace du calcul.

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
