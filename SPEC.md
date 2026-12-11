# SPEC — ImpotSource

Référence fonctionnelle unique du projet. Toute évolution de périmètre passe par une entrée datée dans
`docs/decisions.md`, puis par une modification incrémentale de ce document.

## 1. Objet et mention légale

ImpotSource est un simulateur et optimiseur de l'impôt sur le revenu français (IR), prélèvement à la source
compris. C'est un client lourd Windows (C# / .NET 10 LTS, WPF), 100 % local, sous licence MIT.

> **Simulation indicative, sans valeur de conseil ; seul l'avis d'imposition fait foi.**

Cette mention figure dans l'application (écran d'accueil, récapitulatif, exports PDF) et dans la documentation.

## 2. Périmètre

### Millésimes (D1)
- **v1 — millésime pivot : revenus 2025 / imposition 2026.**
  Statut : **vérifié au simulateur officiel** (campagne J8, 2026-11-28, D22 : 122 golden, aucune divergence inexpliquée, dans le périmètre v1) ; non encore publié.
  Cas restés ouverts ou non vérifiables au simulateur (`docs/fiscal/a-verifier-simulateur.md`), hors du statut « vérifié » : V11 (lissage de la CEHR),
  V22 (pension à un enfant majeur marié, 6EL / 6EM), V70 (report et ordre d'imputation des dons), V81 (date d'effet des grilles LF 2026), V83 (modulation),
  V85 (taux nul de l'art. 204 H II), V86 (acompte trimestriel), V88 (taux individualisés à revenus propres égaux), V89 (PS sous 61 € avec acomptes 8HX
  supérieurs) ; point resté non sourcé de V71 (B total négatif de la CDHR).
- Revenus 2024 / imposition 2025 ajoutés ensuite.
- **Ajout J52 (D62, 2026-12-09) — millésime revenus 2024 / imposition 2025** : disponible dans le moteur et dans l'optimiseur (`FabriqueParametres.Foyer(2024)`, 17 fichiers sourcés, 174 golden du simulateur officiel des revenus 2024), **non exposé à l'écran** : l'interface reste figée sur les revenus 2025 (pas de sélecteur de millésime ; exposition renvoyée à un jalon d'écran). Taxe foncière et location meublée au réel hors périmètre 2024.
  Règles propres à 2024, portées par le millésime : CDHR sans objet ; location meublée à deux groupes (cumul des seuils non modélisé, V227) ; case 7UQ inexistante ; CSG du patrimoine à 9,2 % ; plafond de la pension à un enfant majeur de 6 794 € ; grilles du taux par défaut des 2025-01-01 et 2025-05-01.
  Règles corrigées par la campagne, valables pour 2024 et pour 2025 (le simulateur 2025 les confirme) : **seuil de recouvrement de 12 €** du solde à payer (CGI art. 1657, 2 ; total net strictement inférieur à 12 € non recouvré, restitutions sans seuil ; V228) ; **seuil de 61 € sur l'impôt du conjoint** dans le taux individualisé (art. 204 M : un impôt inférieur à 61 € est ramené à 0 avant le calcul du taux ; constat du simulateur, V226) ; **arrondi du plafonnement du quotient familial** : somme des plafonds arrondie à l'euro (0,50 compté pour 1) avant soustraction (BOI-IR-LIQ-20-20-20 § 20 et exemple § 40).
- Un millésime publié est figé (paramètres et golden).

### Revenus couverts en v1 (D3)
- Traitements et salaires ;
- pensions et retraites ;
- revenus de capitaux mobiliers ;
- plus-values mobilières ;
- revenus fonciers en micro-foncier ;
- revenus fonciers au régime réel : **saisie du résultat de la déclaration 2044** (pas de calcul de la 2044).
- Revenus des indépendants : **hors v1**.
- **Ajout J51 (D61, 2026-12-09) — enfant majeur rattaché** : case J (célibataire sans enfant : majoration du quotient familial comme un enfant mineur, rang avant la résidence alternée)
  et case N (marié ou pacsé, ou célibataire chargé de famille : abattement de 6 855 € par personne prise en charge, CGI art. 196 B) ; conditions d'âge de l'art. 6-3 contrôlées, rattachement hors conditions
  refusé avec un motif ; revenus des rattachés ajoutés au foyer ; pension alimentaire perçue (1AO). Moteur et optimiseur seulement : **aucune saisie à l'écran** avant un jalon ultérieur.

### Micro-BIC / BNC et LMNP (D4)
- Prévus en **v2** ; cadrage en cours (**D10 ouverte**).
- Amendement (D41, 2026-11-29) : **D10 est close** ; la LMNP est couverte **en cases** depuis J15 (sous-section suivante) ; le micro-BIC et le micro-BNC hors LMNP restent prévus en v2.

### LMNP (D41, D42, J15)
Location meublée non professionnelle, **option A de D41** : saisie des cases de la série 5 de la 2042 C PRO dans le module IR (section « Location meublée (LMNP) »), règles vérifiées au simulateur officiel du millésime 2025 (24 golden J15).
- **Cases** (déclarant 1 / déclarant 2 / personnes à charge) : micro, recettes 5NG, 5NH, 5NI, 5NJ, 5NK, 5NL / 5OG à 5OL / 5PG à 5PL ; réel, 5NA (bénéfice), 5NM (bénéfice soumis aux cotisations), 5NY (déficit),
  5WE (déficit soumis aux cotisations) / 5OA, 5OM, 5OY, 5XE / 5PA, 5PM, 5PY, 5YE ; déficits antérieurs 5GA (2015) à 5GJ (2024) pour le foyer ; 5EY, 5FY, 5GY saisissables, **refusées** par le moteur (message du simulateur).
- **Micro (R1)** : abattement de 50 % (5G, 5I, 5J, 5L) ou de 30 % (5H, 5K), minimum de 305 €, par personne et par groupe de taux, arrondi à l'euro (0,5 vers le haut) ; part soumise aux prélèvements sociaux au prorata.
- **Résultat du foyer (R3)** : réel et micro compensés au niveau du foyer ; résultat négatif : déficit de l'année reportable, jamais imputé sur le revenu global ; sinon, déficits antérieurs imputés du plus ancien
  au plus récent ; le résultat entre au revenu brut global et au RFR.
- **Prélèvements sociaux (R4)** : assiette = part soumise aux prélèvements sociaux au prorata du résultat, à 18,6 % avec les revenus du patrimoine ; les recettes soumises aux cotisations sociales en sont exclues.
- **Reports restants (R5)** : affichés par année d'origine ; **affichage ImpotSource, non calculé par le simulateur** (ordre d'imputation : V97) ; le solde de 5GA est perdu après dix ans.
- **Prélèvement à la source (R8)** : le résultat entre dans le taux de foyer ; les acomptes sur BIC restent hors périmètre (§ 10).
- **Alertes (R2, R7), sans effet de calcul, libellés neutres** : recettes du micro d'une personne au-delà de 77 700 € ou des meublés de tourisme non classés au-delà de 15 000 € (l'abattement reste appliqué) ;
  recettes du foyer au-delà de 23 000 € et des revenus d'activité (indice du loueur en meublé professionnel ; le bénéfice du réel sert de minorant des recettes non saisies ; lecture : V98).
- **Fichier et import** : les cases sont des champs du fichier du foyer (contenu 1 inchangé, D40) ; l'import PDF (D32) les reconnaît ; 5GA à 5GJ sont ignorées pour un PDF du millésime précédent (année d'origine décalée).
- **Hors périmètre de cette étape** : calcul du résultat réel (recettes, charges, amortissements ; étape 2, module « Location meublée », D41), loueur en meublé professionnel (LMP), plus-values de cession,
  acomptes sur BIC, cases 5CD, 5CF et voisines (sans effet de calcul au simulateur).

- **Immobilisations et amortissements du réel (D43, J17)** : le moteur calcule, par bien meublé (logement et meubles) et par immobilisation (terrain, construction, agencements et travaux, mobilier), les dotations de l'exercice,
  les cumuls et la VNC (amortissement linéaire, prorata en jours, durées et dates saisies sans valeur par défaut, frais d'acquisition en charge ou incorporés) et les totaux de la 2033-C ; calcul seul, sans écran ni lien avec le module IR avant J18 et J19 (V101 à V106, V113).
- **Compte de résultat et art. 39 C II (D43, J18)** : le moteur calcule, par bien meublé, les recettes (loyers et valeur locative de l'occupation privée), les autres charges (externes, impôts, intérêts, frais d'acquisition passés en charge, VNC des sorties), le plafond de déduction de l'amortissement (loyer acquis diminué des autres charges, par bien), la dotation déduite, le différé de l'exercice et l'imputation des différés antérieurs, les résultats comptable et fiscal, puis une liasse 2033-B par titulaire (lignes arrondies à l'euro, résultat recalculé) et le cumul des amortissements admis en déduction ; calcul seul, sans écran ni lien avec le module IR avant J19 ; cessation de la location, cession et cases 5NM / 5WE hors J18 (V107 à V112, V117 à V119).

### Cases de la déclaration 2042
Les numéros de cases ne figurent pas encore dans ce document : ils y entreront jalon par jalon, après
vérification sur les formulaires et notices officiels du millésime.

### Réductions et crédits d'impôt (D20)
Couverts en v1 (jalon J6, cases 2042 vérifiées au simulateur officiel du millésime 2025) ; la liste des dispositifs non modélisés est au § 10 :
- dons : 7UD, 7UQ (taux de 75 %, plafonds de 1 000 € puis 2 000 € cumulés), 7UF (66 %, limite de 20 % du revenu imposable), reports 7XS, 7XT, 7XU, 7XW, 7XY ;
- salarié à domicile : 7DB, 7DR, 7DQ, 7DG, 7DL, avec les années de naissance 0DA et 0DB des déclarants (majoration pour les plus de 65 ans) ;
- frais de garde des enfants de moins de 6 ans : 7GA, 7GB, 7GC, 7GE, 7GF, 7GG ;
- frais de scolarité : 7EA, 7EB, 7EC, 7ED, 7EF, 7EG ;
- cotisations syndicales : 7AC, 7AE ;
- avance de janvier : 8EA (art. 1665 bis) ;
- plafonnement global des avantages fiscaux (10 000 €), ordre d'imputation, seuil de mise en recouvrement de 61 €, restitution, CDHR calculée après réductions et crédits J6.

### Prélèvement à la source (D21)
Couvert en v1 (jalon J7, cases 8HV, 8IV, 8HW, 8IW, 8HX, 8IX, résultats vérifiés au simulateur officiel du millésime 2025 sauf mention) :
- taux de foyer (CGI art. 204 H) : A, B, C, E, F, arrondi à une décimale, taux nul de l'art. 204 H II sur indicateur saisi ;
- taux individualisés des conjoints (art. 204 M) ;
- grilles de taux par défaut (art. 204 H III) : trois zones, grilles 2025 et loi de finances 2026, choisies selon le mois de versement ;
- acomptes sur revenus fonciers (art. 204 C, 204 G) : IR et prélèvements sociaux, mensuels (sourcés) et trimestriels (non sourcés), sans seuil de 5 € ;
- modulation du taux (art. 204 J), non vérifiable au simulateur ;
- régularisation : impôt dû − 8HV − 8IV − 8HW − 8IW, sans seuil de 8 €, prélèvements sociaux séparés.
- amendements de la campagne J8 (D22) : montant restant à payer ou remboursé = solde d'IR + prélèvements sociaux restants (compensation) ;
  prélèvements sociaux inférieurs à 61 € non mis en recouvrement ; taux individualisés calculés avec les taux arrondis (revenus égaux : taux de foyer) ;
  A du taux de foyer nul seulement si l'impôt après décote est inférieur à 61 €.
- **Ajout J51 (D61, 2026-12-09)** : dans les taux individualisés (art. 204 M), les revenus des personnes à charge et des rattachés sont des revenus communs retenus pour moitié, avec la moitié
  de l'abattement 196 B (BOI-IR-PAS-20-20-20 § 30 et § 60) ; pension alimentaire perçue (1AO) soumise à acompte pour son montant net imposable (art. 204 C, 204 G).

### Optimiseur (D24)
L'optimiseur (`ImpotSource.Optimiseur`) compare des variantes d'un même foyer saisi en appelant le moteur ; il n'ajoute aucune règle fiscale (§ 3).
- **Leviers v1** :
  1. frais réels ou déduction de 10 %, par déclarant (montant des frais réels saisi ou fourni) ;
  2. option pour le barème (2OP) ou PFU ;
  3. micro-foncier ou régime réel foncier, si les deux saisies sont fournies (4BE ; résultat de la 2044 en 4BA / 4BB / 4BC) et admises par le moteur.
  Une variante que le moteur refuse est signalée « non calculable » avec son message ; le classement se fait par total payé croissant.
- **Total payé** (amendement du 2026-11-29, repris de D24) : impôt dû (impôt net positif mis en recouvrement, 0 si l'impôt **avant crédits** est inférieur au
  seuil de 61 € (CGI art. 1657, 1 bis ; appliqué par le moteur dans `ImpotFoyer`), ou opposé de la restitution si l'impôt net est négatif ;
  `ResultatRegularisation.ImpotDu`) + prélèvements sociaux dus (0 sous leur propre seuil de 61 €) ; il exclut l'avance 8EA, le PAS et les acomptes d'impôt
  déjà versés (8HV, 8IV, 8HW, 8IW) et les acomptes de prélèvements sociaux (8HX, 8IX), qui ne changent pas d'une variante à l'autre. Écart d'une variante = son total payé − total payé de la situation saisie.
- **Départage** (amendement du 2026-11-29) : à total payé égal, les variantes sont ordonnées par identifiant de variante, en comparaison ordinale (`StringComparer.Ordinal`,
  indépendante de la culture) ; les variantes non calculables viennent après toutes les variantes calculables, ordonnées entre elles par identifiant. Le
  classement est donc total et déterministe.
- **Effets marginaux** : dons (7UF) et versements PER (6NS / 6NT) jusqu'au plafond disponible lu dans le moteur ; présentés à part, hors classement,
  sans recommandation.
- **Hors v1** : rattachement d'un enfant majeur et pension alimentaire (modélisation dans Core, CGI art. 6-3 et 196 B), jalon dédié ultérieur.
  - **Amendement J51 (D61, 2026-12-09)** : la puce ci-dessus ne vaut plus. Comparaison pour un même enfant majeur (`ComparaisonRattachement`) : rattachement, pension saisie déduite (imposée chez
    l'enfant pour le montant déduit) ou aucun des deux, sur le total payé des deux foyers (parents, et enfant imposé seul) ; trois totaux et écarts avec « aucun des deux », options au total le
    plus bas citées sans conseil ; la pension comparée est celle saisie, le forfait d'hébergement (4 075 €) n'est proposé que comme hypothèse nommée ; ce qui n'est pas pris en compte (aides
    et bourses de l'enfant, coût de la pension, condition de besoin, effets hors impôt sur le revenu, réductions liées aux enfants) est écrit dans le résultat. Aucune règle fiscale propre (D24).
- **Mention légale** : la mention du § 1 (simulation, pas un conseil), reprise à l'identique, est portée par le modèle de résultat ; libellés neutres (« variante », « écart »), aucun verbe de conseil.

### Modules (D40, J14)
L'application est une coquille à modules, dans cet ordre : **IR** (disponible : tout le périmètre ci-dessus, sans changement de calcul), **LMNP** (à venir : écran vide avec mention ; D4, D10)
et **taxe foncière** (à venir : mention seulement, **hors du périmètre fonctionnel actuel**, voir § 10). Un module « à venir » ne lit ni ne modifie le foyer, la saisie ou le résultat.
- **Amendement J19 (passe B, 0.19.0)** : le module **LMNP est disponible** (ViewModel testé sous Linux ; l'écran XAML suit en passe C). Il ne dépend ni du module IR ni de l'enregistrement : la coquille le relie au fichier
  (section « locationMeublee ») et au module IR (reprise des cases calculées).
- **Amendement J19 (passe C, 0.19.0)** : l'écran XAML du module LMNP est livré en J19 passe C (la mention « l'écran XAML suit en passe C » ci-dessus est périmée).
- **Location meublée au réel, module LMNP (D43, J19)** : saisie par bien (titulaire, acquisition, période de location, case « non loué sur tout l'exercice », cession, immobilisations, loyers, valeur locative de l'occupation privée,
  charges, stock différé repris par année d'origine), charges non afférentes et choix « recettes soumises aux cotisations sociales » par titulaire, option des frais d'acquisition, déficits antérieurs 5GA à 5GJ ; montants en euros
  avec virgule décimale, dates JJ/MM/AAAA. Résultats recalculés à chaque modification : par bien et par titulaire (limite de l'art. 39 C II globale par titulaire, différés, case 5NA / 5NY / 5NM / 5WE et équivalents), 2033-C,
  cumuls des amortissements pratiqués et admis, suivi des différés, reprise de l'exercice suivant, trace complète. Mentions : hors périmètre (art. 199 sexvicies, art. 39 G), faible valeur (500 €, information), alerte d'information
  au-delà de 23 000 € (CSS art. L. 611-1, 6°), « ImpotSource simule, il ne conseille pas » et la mention du § 1.
- **Reprise dans le module IR (J19)** : une commande du module LMNP remplace dans le module IR les cases du réel des trois titulaires (5NA, 5NM, 5NY, 5WE et équivalents ; une case sans objet est vidée) et 5GA à 5GJ ;
  les cases du micro ne sont pas touchées ; confirmation (ancienne → nouvelle valeur) si une saisie existante différente est écrasée ; refus sans effet ; commande refusée si le calcul du module est en erreur.
- **Aide (D44, J22)** : onglet « Aide » du module Location meublée : guide utilisateur `docs/guide/guide-lmnp.md` en lecture seule (titres, paragraphes, listes, tableaux), embarqué dans l'application
  (ressource, aucun accès réseau ni lecture de fichier à l'exécution), défilement, clavier et lecteur d'écran, sans débordement à 1 000 px ; mention légale du § 1 en tête du guide ; exemples chiffrés
  contrôlés par test contre le résultat du module (jeux « construits, guide » G1 à G3, foyers fictifs).
- **Ergonomie de la saisie (D45, J23c)** : aide courte par champ (infobulle et bouton « ? » accessibles au clavier et au lecteur d'écran ; usage, obligatoire ou facultatif, effet si vide, où trouver
  le chiffre chez le comptable ; textes centralisés dans Presentation) ; guide ouvrable dans une fenêtre non modale et redimensionnable, une seule à la fois, même contenu que l'onglet « Aide » ;
  onglets groupés **Saisie** (Biens, Titulaires, Reprise de l'année précédente), **Résultats** (Résultat, Cumul des amortissements et 2033-C, Suivi des différés, Reprise pour l'année suivante, Trace,
  Mentions), puis **Aide** ; légende « * obligatoire » et mention « (facultatif) » ; zones « Cas particuliers » repliées par défaut (cession, non loué sur tout l'exercice, valeur locative de l'occupation
  privée, sortie des immobilisations ; comptabilité super simplifiée), dépliées dès qu'une valeur y figure ; libellé du cumul du comptable daté de l'exercice précédent. Sans effet de calcul.
- **Reprise du bilan d'un comptable (D46, J23d)** : dans chaque immobilisation amortissable, zone « Je n'ai pas la durée » : durée proposée = valeur d'origine ÷ dotation d'une année pleine (saisie, ou
  différence de deux cumuls de fin d'années pleines successives), valeur exacte et entier le plus proche, avertissements (première année partielle, durée non entière : composants) ; la durée n'est
  remplie qu'à la demande et rien de la zone n'est enregistré. Guide : cas « bilan seul » (jeu G4). Sans effet de calcul.
- **Amendement J25 (D47, 2026-12-02) — taxe foncière** : la **taxe foncière entre dans le périmètre** : taxe foncière sur les propriétés bâties (TFPB) de l'année **2026**, rangée dans le
  millésime revenus 2025 / imposition 2026 ; **option A** (recalcul et contrôle de l'avis : base × taux par collectivité, frais de gestion de l'art. 1641, arrondis de l'art. 1657, 1, seuil de 12 €
  de l'art. 1657, 2, trace), puis **option B sans l'art. 1391 B ter** (exonérations et dégrèvement personnels, J27). Taux et bases **saisis** depuis l'avis de l'utilisateur ; aucun taux communal fourni.
  Avis saisi tel quel (indivision : sans répartition). Découpage : J25 Core et Regles (aucun effet à l'écran), J26 écran, fichier et mode vérification, J27 dispositifs personnels. L'état
  **« à venir » est conservé à l'écran jusqu'à J26**.
- **Amendement J26 (D48, 2026-12-02, 0.26.0) — module Taxe foncière disponible** : le module **taxe foncière est disponible** ; l'état « à venir » ne vaut plus pour aucun module (la mention des premières lignes de cette section et celle de l'amendement J25 sont périmées).
  Écran « Taxe foncière 2026 » : revenu net cadastral (art. 1388) ; commune et intercommunalité, puis zone repliable « Cas particuliers » (syndicat, TSE, GEMAPI, taxe additionnelle d'Île-de-France) ; zone repliable « TEOM » (taux, base lue, part incitative,
  case « cinq premières années de la part incitative », cotisation lue) ; valeurs lues sur l'avis (frais par catégorie, total, montant à payer), toutes facultatives ; zone « J'ai la valeur locative cadastrale » (base proposée = valeur locative réduite de l'abattement
  de l'art. 1388, arrondie à l'euro, recopiée sur demande dans le seul champ « Revenu net cadastral », jamais enregistrée). Libellés génériques, aide par champ et fenêtre d'aide non modale (D45). **Contrôle de l'avis** : recalcul à chaque modification, tableau ligne par ligne,
  écarts à 0 €, trace, mentions (« ImpotSource simule, il ne conseille pas » ; propriétés non bâties et taxe d'habitation sur les résidences secondaires non prises en compte). Aucune règle nouvelle ; le module ne lit rien du module IR (RFR et parts : J27).
- **Amendement J27 (D49, 2026-12-03, 0.27.0) — dispositifs personnels** : zone « Ma situation » (date de naissance, ASPA ou ASI, AAH, occupation, maintien, quote-part, RFR des revenus 2025, parts) ; exonérations des art. 1390 I (ASPA, ASI), de l'extension AAH (BOFiP) et de l'art. 1391 I,
  maintien (1390 II, 1391 II), dégrèvement de 100 € de l'art. 1391 B ; seuils de l'art. 1417 I de la métropole ; TEOM jamais concernée. RFR et parts saisis, ou repris du module IR **au clic** sur « Reprendre de l'impôt sur le revenu » (contrat neutre de la coquille, jamais de copie continue).
  Plafonnement de l'art. 1391 B ter non calculé (mention neutre sous le seuil de l'art. 1417 II). Cas non sourcés V138 à V144.
- **Amendement J29 (D50, 2026-12-03, 0.28.0) — parcours par questions** : le module **IR** a deux vues sur **une seule saisie** : le **parcours par questions** (vue d'ouverture) et la **vue experte**
  (l'écran existant, inchangé). Le parcours pose des questions de la vie courante et remplit les mêmes cases ; il **ne calcule rien** (aucun appel au moteur ni à l'optimiseur, aucune constante fiscale) et
  ne recommande rien (une option est demandée comme un fait). J29 couvre la famille (situation, années de naissance, enfants à charge et en résidence alternée, parent isolé), les salaires (frais réels ou
  déduction forfaitaire de 10 %), les pensions et retraites et le prélèvement à la source (retenue à la source, acomptes) ; les autres cases sont nommées et renvoyées vers la vue experte. Suite : J30
  (reste de l'IR, résultat en phrases), J31 (taxe foncière), J32 (location meublée), J33 (foyers types, glossaire complet) ; note `docs/cadrage-parcours-questions.md`.
- **Ajout J31 (D50, 2026-12-03, 0.30.0)** : le module **Taxe foncière** a aussi un **parcours par questions** (même principe que celui de l'IR : une seule saisie, partagée avec la vue experte existante, qui reste inchangée) et un **résultat en phrases** (montants lus dans le résultat du moteur, « d'où vient ce montant » pour chaque phrase, mentions légales). Le parcours lit l'avis de taxe foncière (lignes des collectivités, taxe des ordures ménagères, frais, totaux) puis, facultativement, la situation de la personne (date de naissance, allocations, occupation, indivision, revenu fiscal de référence, nombre de parts) ; il ne calcule rien. Le maintien d'une exonération, la base de la taxe des ordures ménagères lue sur l'avis, la part incitative, ses cinq premières années et la valeur locative cadastrale restent en vue experte. Suite : J32 (location meublée), J33.
- **Ajout J32 (D50, 2026-12-03, 0.31.0)** : le module **Location meublée** a aussi un **parcours par questions** et un **résultat en phrases** (même principe : une seule saisie, partagée avec la vue experte existante, qui reste inchangée ; montants lus dans le résultat, jamais recalculés ; mentions légales). Le parcours demande, pour chaque personne du foyer, le régime (aucun, régime simplifié, réel calculé par ImpotSource, réel déjà calculé) ; le régime simplifié et le résultat déjà calculé s'écrivent dans les cases du module Impôt sur le revenu, le réel calculé par ImpotSource se décrit logement par logement (loyers, charges, achats, vente, amortissements mis de côté), puis les frais de l'activité et les déficits des années passées. Il ne calcule rien. Un régime est exclusif par personne ; les éléments qu'il ne demande pas (logement loué aucun jour de l'année, valeur de l'occupation privée, dates de sortie, comptabilité super simplifiée, plusieurs éléments de même nature, revenus de source étrangère, colonne mêlant régime simplifié et réel) restent dans la vue experte. Pas de reprise de la taxe foncière dans ce parcours (seule la taxe foncière de l'avis est une question).

## 3. Architecture

| Projet | Rôle | Références autorisées |
|---|---|---|
| `ImpotSource.Core` | Moteur de calcul pur | aucune |
| `ImpotSource.Regles` | Paramètres fiscaux par millésime, sourcés | Core |
| `ImpotSource.Optimiseur` | Recherche de variantes ; appelle le moteur, aucune règle propre | Core, Regles |
| `ImpotSource.Presentation` | ViewModels, validation de saisie, mise en forme (net10.0, testable sous Linux, D27) | Core, Regles, Optimiseur |
| `ImpotSource.App` | Interface WPF (net10.0-windows) : vues XAML seulement (D27) | Core, Regles, Optimiseur, Presentation |

Contraintes vérifiées par `tests/ImpotSource.Architecture.Tests` et par l'analyseur d'API bannies :
- Core : aucune dépendance vers Regles, Optimiseur, App, `System.Windows`, `System.Net`, `System.IO` ;
  pas de `DateTime.Now`, pas de culture implicite ; montants en `decimal` (D12), jamais `double`/`float`.
- Regles : aucune dépendance vers Optimiseur ni App.
- Presentation (D27) : aucune dépendance vers App ni vers une assembly WPF, pas de `System.Net` ni de `System.IO` ; Core, Regles et Optimiseur ne dépendent pas de Presentation.
- Aucun projet hors App ne dépend de `System.Net` (application 100 % locale).
- Modules (D40) : contrat de module et coquille dans `ImpotSource.Presentation.Modules`, un sous-espace par module ; aucun module ne dépend d'un autre module ; les modules « à venir »
  ne dépendent pas des types de l'IR.

**Trace** : chaque calcul produit une trace ordonnée de lignes (libellé, montant, référence CGI/BOFiP).

## 4. Jalons (D2)

| Jalon | Contenu | Références |
|---|---|---|
| J0 | Socle : solution, tests d'architecture, garde des données, CI, agents, documentation | — |
| J1 | Barème progressif | CGI art. 197 I-1 |
| J2 | Quotient familial et plafonnement | CGI art. 194, 195, 197 I-2 |
| J3 | Décote, contribution exceptionnelle et contribution différentielle sur les hauts revenus (D15) | CGI art. 197 I-4, 223 sexies, 224 |
| J4 | Abattements et déductions | CGI art. 83 3°, 158 5 a, 154 quinquies, 156 II, 163 quatervicies |
| J5 | Revenus catégoriels, PFU, revenu fiscal de référence, prélèvements sociaux | CGI art. 79, 158, 200 A, 32, 1417 IV |
| J6 | Réductions et crédits d'impôt | CGI art. 200, 199 sexdecies, 200 quater B, 199 quater F, 200-0 A |
| J7 | Prélèvement à la source | CGI art. 204 A à 204 N |
| J8 | Golden contre le simulateur officiel impots.gouv.fr | — |
| J9 | Optimiseur : moteur appelé sur des variantes, aucune règle propre | — |
| J10 | Interface WPF | — |

- **Golden dès J1** : chaque jalon fiscal ajoute des cas golden (foyers fictifs ou exemples officiels).
- Chaque paramètre : valeur, millésime, article CGI ou référence BOFiP, date de vérification.

## 5. Saisie (D8)

- Saisie par écrans : **foyer**, **revenus**, **charges**, **réductions et crédits**, **PAS**, **récapitulatif**.
- **Panneau de résultat permanent**, recalculé à chaque modification de champ.
- **Préremplissage depuis l'avis N-1** (saisie manuelle en v1, voir D7).
- **Fiche de report case par case** pour la déclaration en ligne.
- **Export PDF local** (aucun envoi réseau), portant la mention légale.

### Navigation en modules (D40, J14)
- **Barre latérale** à gauche (liste des modules, sélection unique) ; **IR actif au démarrage** ; changer de module ne fait perdre aucune saisie.
- **En-tête commun** toujours visible : nom et version, millésime du foyer, **mention légale du § 1** (bandeau non masquable).
- **Menu Fichier commun** (Ouvrir, Enregistrer, Enregistrer sous, Importer une déclaration PDF), qui agit sur le foyer quel que soit le module actif.
- **Amendement (D45, J23c)** : dans un module, les onglets de saisie précèdent les onglets de résultat et les groupes sont visibles ; chaque champ porte une aide courte ; le guide d'un module
  peut s'ouvrir dans une fenêtre non modale à côté de la saisie.
- **Amendement J29 (D50, 2026-12-03)** : le module IR s'ouvre sur le **parcours par questions** (page unique qui se déroule : les questions utiles apparaissent au fil des réponses, panneau de résultat
  permanent à droite, mis à jour à chaque réponse, sans défilement horizontal à 1 000 px) ; un bouton **« Vue experte »** toujours visible y mène, et **« Parcours par questions »** en revient, sans perte
  (aucune vue mémorisée d'une session à l'autre ; le module actif au démarrage reste l'IR). Une réponse est visible dans la vue experte et une case saisie en vue experte est relue par le parcours ; une
  question ne dépend que d'une réponse précédente, jamais d'un seuil fiscal ni d'un âge ; une case remplie que le parcours ne sait pas exprimer y est affichée **en lecture seule** (« Renseigné dans la vue
  experte : case … »), jamais effacée ; répondre « non » à une question dont des cases sont remplies demande une confirmation. Vocabulaire : mot simple d'abord, terme officiel entre parenthèses, jamais un
  sigle seul ; aide par question (infobulle et bouton « ? », D45) ; **glossaire** (terme, explication simple, source admise) dans le parcours seulement ; la vue experte est inchangée.
- **Ajout J31 (D50, 2026-12-03, 0.30.0)** : le module **Taxe foncière** s'ouvre lui aussi sur le **parcours par questions** (page unique, deux sections : « Lire votre avis de taxe foncière » et « Votre situation », cette dernière facultative), avec le résultat **en phrases** à droite ; le bouton **« Vue experte »** (toujours visible) mène à l'écran existant du module, qui est inchangé, et **« Parcours par questions »** en revient, sans perte ni saisie dupliquée (aucune vue mémorisée d'une session à l'autre). Une case saisie en vue experte que le parcours ne demande pas est affichée en lecture seule ; elle n'est jamais effacée par une question, sauf par la réponse « non » à la question des ordures ménagères, qui efface après confirmation toutes les cases de cette taxe (la confirmation liste chaque case, sans code). Aucun code de case n'est affiché dans ce parcours. Fenêtre à 1 000 px : aucun défilement horizontal.
- **Ajout J32 (D50, 2026-12-03, 0.31.0)** : le module **Location meublée** s'ouvre lui aussi sur le **parcours par questions** (page unique : régimes par personne, loyers du régime simplifié, résultat déjà calculé, zone « Vos logements loués au régime réel » avec son sélecteur, charges, achats, frais de l'activité, cas particuliers), avec le résultat **en phrases** à droite ; le bouton **« Vue experte »** (toujours visible) mène à l'écran existant du module, inchangé, et **« Parcours par questions »** en revient, sans perte ni saisie dupliquée (aucune vue mémorisée d'une session à l'autre). Le bouton « Reprendre dans l'impôt sur le revenu » existant est repris dans le parcours. Supprimer un logement demande une confirmation.
- **Ajout J47 (D60 arbitrage 2 (a), D69, 2026-12-10, 0.47.0)** : **l'application s'ouvre sur l'Accueil**, premier élément de la barre latérale ; l'IR n'est plus actif au démarrage (les lignes ci-dessus qui parlent de l'IR actif au démarrage sont remplacées par celle-ci ; le module d'ouverture d'un exemple reste celui de l'exemple). L'accueil propose six tâches (Connaître mon impôt et mon taux ; Vérifier ma taxe foncière ; Déclarer une location meublée ; Importer mes documents ; Comparer des options ; Ouvrir un exemple) et quatre étapes conseillées dont l'état (« À faire », « Fait », « Sans objet ») est lu sur l'existant, sans aucun calcul ni recalcul ; « L'ordre est conseillé, jamais imposé. » « Importer mes documents » n'ouvre aucun sélecteur de fichier : il déplie la liste « Où importer » (la déclaration par le menu Fichier ; l'avis d'impôt, la liasse ou le bilan et l'avis de taxe foncière par un bouton vers leur module). La mention légale reste dans le bandeau unique de la fenêtre.
- **Ajout J48 (D60 arbitrage 8 (a), 2026-12-10, 0.48.0)** : vocabulaire unique, libellés seulement. Le module s'appelle « Location meublée » (le sigle LMNP n'est plus dans le libellé affiché, y compris dans la section « Location meublée (LMNP) » citée plus haut, qui s'affiche « Location meublée »), l'onglet « Biens » du module devient « Logements », la fenêtre « Revue de l'import » de la déclaration devient « Relecture de l'import », l'onglet « PAS » de la vue experte de l'IR devient « Prélèvement à la source », « module IR » devient « impôt sur le revenu » dans les libellés. Aucune règle de calcul changée.

### Import de l'avis (D7)
- v1 : saisie manuelle des éléments de l'avis.
- v1.x : import local d'un PDF d'avis (traitement en local uniquement, aucun envoi). Voir « Import des avis et des bilans » ci-dessous (D53, J36).

### Import de la déclaration (D32, J13)
- Import local du PDF de la **déclaration de revenus** (2042) téléchargé depuis l'espace particulier, millésime courant ou précédent ; écran de revue (case, valeur, statut : repris /
  à vérifier / ignoré) ; rien n'est appliqué sans confirmation ; le PDF n'est ni copié ni conservé. Structure attendue : `docs/import-declaration-pdf.md` (hypothèse à confirmer sur un vrai PDF).

### Import des avis et des bilans (D53, ajout J36 du 2026-12-03)
- **Périmètre** : import local, en PDF à couche texte, de l'**avis d'impôt sur le revenu**, de l'**avis de taxe foncière**, de la **liasse 2033** (2033-B et 2033-C pour les valeurs, 2033-A pour la reconnaissance et les contrôles de cohérence) et des **bilans de cabinet** LMNP
  (postes de G4), en jalons successifs (J37 à J40, ordre de D53) ; la déclaration reste régie par D32 à D39. Ni l'OCR (PDF scanné refusé, décision reportée après J40), ni le stock
  d'amortissements différés (art. 39 C), ni les déficits ne sont importés.
- **Lecture sans règle fiscale** : un descripteur par document et par millésime (repères d'identité obligatoires, postes attendus, synonymes versionnés et figés comme un millésime) ;
  montant lu sur la même ligne, dans une colonne désignée ou après un code de ligne ; contrôles de cohérence arithmétiques seulement ; trois niveaux de confiance fixes (« lu »,
  « à vérifier », « non trouvé / ambigu / illisible ») ; rien n'est deviné ; refus explicite d'un document non reconnu, d'un repère d'identité manquant ou d'un PDF sans couche texte.
- **Relecture obligatoire** : chaque valeur est montrée avec son libellé source, son niveau de confiance et l'ancienne valeur du champ ; seules les lignes cochées sont écrites, après
  confirmation de chaque remplacement ; « Annuler » ne change rien.
- **Marque « importé, à vérifier »** sur chaque champ écrit par l'import, visible dans la vue experte et dans le parcours par questions, levée à la première modification du champ ; non enregistrée.
- **Le foyer ouvert est complété** (champs du module visé seulement), jamais remplacé.
- **Avis IR** (D53, arbitrage 7) : les reports gérés par le moteur sont proposés en saisie ; le RFR et le nombre de parts sont proposés au module Taxe foncière ; impôt, RFR, parts et taux
  sont comparés au recalcul du module IR ; l'impôt et le taux ne sont jamais saisis. **Plafonds d'épargne retraite (6PS/6PT)** (arbitrage 9) : lus sur le PDF de la déclaration si l'empreinte montre
  le plafond (lecture inscrite en cas V), sinon saisis à la main (D51).
- **Empreinte anonymisée (D34)** étendue à tout PDF accepté (déclaration, avis IR, avis de taxe foncière, liasse 2033, bilan de cabinet ; amendement de D34 par une décision du jalon J36) : libellés, codes de case alphanumériques et positions conservés ; montants, noms,
  adresses, numéros (codes de ligne numériques de la liasse compris), références et dates remplacés par un jeton neutre ; affichée pour relecture avant tout enregistrement, écrite seulement à l'emplacement choisi par l'utilisateur.
- **Ajout J37 (D55, D56, 2026-12-07) — liasse 2033 et chiffres sans correspondance Unicode** : la liasse fiscale 2033 (tableaux 2033-B, compte de résultat, et 2033-C, immobilisations et
  amortissements ; édition 2026, exercice clos en 2025), seule ou incluse dans un bilan de cabinet, est le premier document importable : le moteur retient ses pages et ignore les autres ;
  la 2033-A n'est pas lue. Document refusé si l'édition ou l'année de clôture est autre. Sont proposés à la relecture le terrain, la construction, le cumul d'amortissement de début d'exercice
  et la dotation de l'année ; les autres lignes ne servent qu'aux contrôles. Les montants étant arrondis à l'euro, une somme tolère un écart d'au plus ⌊(n + 1) / 2⌋ euros. Une valeur dont le
  code de ligne manque, dont un contrôle échoue ou dont la lecture est ambiguë n'est jamais corrigée : elle est « à vérifier » ou absente. Un glyphe sans correspondance Unicode n'est résolu
  que par son nom standard (chiffres et ponctuation des nombres) ; sinon il n'est jamais lu, et un document dont les pages utiles en contiennent est refusé (saisie manuelle). L'empreinte
  (format 5) décrit les polices sans aucune séquence de glyphes.
  La liasse se reprend depuis le module Location meublée (« Importer une liasse 2033 (PDF)… », onglet Biens ; libellé devenu « Importer une liasse ou un bilan (PDF)… » en J40, voir l'ajout J40) : l'utilisateur choisit le logement et confirme que la liasse ne concerne que lui
  (rien n'est réparti entre logements), relit chaque valeur, puis applique. Sont repris, sous conditions, la valeur brute du terrain et de la construction, le cumul des amortissements du
  comptable (contrôle sans effet sur le calcul) et la dotation d'une année pleine (toujours à vérifier) ; la date de mise en service, la durée, les frais d'acquisition, le stock
  d'amortissements différés et les déficits antérieurs ne sont jamais importés.
  Ajout J37b (2026-12-07) — écran de relecture : sans bien dans le module Location meublée, le clic sur le bouton d'import affiche un message (ouvrir l'onglet Biens, ajouter un logement puis un terrain et une
  construction) avant le choix du PDF ; l'écran de relecture défile, ses boutons et une phrase d'explication de l'inactivité de « Appliquer » restent visibles en bas ; les contrôles de cohérence sont repliés
  (résumé d'une ligne, détail du calcul à la demande).
- **Ajout J38 (D57, 2026-12-08, 0.36.0) — avis de taxe foncière** : l'avis de taxe foncière 2026 (partie « Propriétés bâties » ; avis d'un autre millésime ou autre document refusé) s'importe depuis le bouton « Importer un avis de taxe foncière (PDF)… » du module Taxe foncière (vue experte et parcours par questions), le bouton est inactif, avec une infobulle qui le dit, tant qu'aucun foyer n'est attaché à la fenêtre. Sont proposés à la relecture : base, taux et cotisation lue de chaque collectivité (commune, syndicat, intercommunalité, taxes spéciales, GEMAPI), taux, base et cotisation lue de la TEOM, montant de l'impôt et montant à payer lus. Ne sont jamais importés : le revenu net de l'article 1388, les frais de gestion (l'avis n'en donne qu'un total, comparé au recalcul), la part incitative, la taxe additionnelle d'Île-de-France et les données du foyer (RFR et parts : avis d'impôt sur le revenu, J39). Un avis portant plusieurs biens arrête l'import (renvoi à la saisie) ; la colonne « Taxes spéciales » et le montant de l'impôt sont toujours « à vérifier ». Le montant lu est comparé au recalcul du module (sur une copie ; non évaluable tant que le revenu net n'est pas saisi) : un écart est affiché, met les lignes concernées « à vérifier » et n'est jamais enregistré. Le fichier du foyer est identique à celui d'une saisie manuelle des mêmes valeurs.
- **Ajout J39 (D58, 2026-12-08, 0.37.0) — avis d'impôt sur le revenu et déclaration** : l'avis d'impôt sur le revenu s'importe depuis le bouton « Importer un avis d'impôt (PDF)… » de la barre du module Impôt sur le revenu (visible au-dessus de la vue experte et du parcours par questions ; inactif, avec une infobulle, sans foyer attaché). L'usage dépend de l'année des revenus lue sur l'avis, sans aucun mélange de millésimes : **avis des revenus 2025** : le revenu fiscal de référence est proposé au champ « Revenu fiscal de référence (revenus 2025) » du module Taxe foncière et comparé au RFR recalculé par le module Impôt sur le revenu (un écart est affiché, met la ligne « à vérifier » et n'est jamais enregistré) ; les déficits de location meublée restant à reporter et le plafond d'épargne retraite qu'il imprime valent pour la déclaration des revenus 2026 : montrés, jamais applicables. **Avis des revenus 2024** : seuls ses reports sont proposés, toujours « à vérifier » : déficits de location meublée par année d'origine (2015 à 2024) vers 5GA à 5GJ, plafond « pour les cotisations versées en 2025 » de chaque déclarant vers 6PS / 6PT ; son RFR n'est ni proposé ni comparé. **Autre année** ou autre document : refus. Le nombre de parts et l'impôt net ne sont pas lus (repère non établi) ; les taux moyen et marginal imprimés sont montrés, jamais comparés ; le taux de prélèvement à la source n'est pas imprimé sur l'avis. L'impôt et les taux ne sont jamais saisis. Rien n'est écrit dans le module Location meublée. Le fichier du foyer est identique à celui d'une saisie manuelle des mêmes valeurs. **Déclaration** : les cases de location meublée du catalogue (5NA, 5NM, 5NY, 5WE, 5GA à 5GJ et voisines) sont lues sur le récapitulatif depuis J15 ; leur forme réelle (« CODE libellé - Déclarant n : valeur ») est éprouvée ; 6PS / 6PT sont lus s'ils figurent au récapitulatif, sinon saisis à la main. La fenêtre de revue de l'import de la déclaration reçoit la structure de la fenêtre de relecture (zone défilante unique, boutons toujours visibles en bas).
- **Ajout J39b (D58, 2026-12-08, 0.37.1) — avis d'impôt sur le revenu** : le **nombre de parts** de l'avis (nombre à virgule du cadre de la situation, reconnu par sa position) est lu ; pour un avis des revenus 2025 il est proposé au champ « Nombre de parts » du module Taxe foncière et comparé aux parts du recalcul (un écart est affiché, met la ligne « à vérifier », jamais enregistré) ; le nombre entier du cadre est montré « à vérifier » avec sa colonne, jamais écrit. L'**impôt net** (« Total de l'impôt sur le revenu net » et « Impôt sur le revenu … dû ») est lu et montré, les deux lignes devant être égales ; il n'est comparé à aucun calcul (périmètre non établi). L'avis des revenus 2024 est relu par la version 3 du descripteur. Les taux moyen et marginal sont montrés « à vérifier ». La fenêtre de revue de l'import de la déclaration permet de nouveau de sélectionner, copier (Ctrl+C, menu) et parcourir les lignes au clavier.
- **Ajout J40 (D59, 2026-12-09, 0.38.0) — bilan de cabinet comptable** : le bouton de l'onglet Biens du module Location meublée devient « Importer une liasse ou un bilan (PDF)… ». Un PDF de bilan
  de cabinet (bilan actif, compte de résultat, exercice clos au 31/12/2025) est lu avec la réserve « mise en page d'un seul cabinet, non sourcée » : toute valeur est « à vérifier », la colonne de l'exercice
  précédent n'est jamais lue, aucun mot illisible n'est deviné. Si le PDF contient la liasse 2033, elle reste la seule source des valeurs reprises ; les pages du cabinet servent alors aux contrôles croisés
  (résultat, produits, charges, dotations ; écart affiché, jamais enregistré). Sans liasse, sont repris, sous conditions et toujours à vérifier, la valeur brute du terrain, celle des constructions (si le
  logement n'a pas d'agencements) et la dotation de l'exercice comme dotation d'une année pleine (exercice civil, une seule immobilisation amortie) ; le cumul des amortissements au 31/12/2024 n'est jamais tiré
  du bilan. Un PDF sans liasse ni pages reconnues est refusé par une phrase. Sans logement, la fenêtre de relecture propose d'en créer un, nommé par l'utilisateur, créé seulement à « Appliquer » (le message
  préalable de l'ajout J37b est retiré) ; aucune immobilisation n'est jamais créée, leur nature est toujours choisie par l'utilisateur.
- **Ajout J53 (D63, 2026-12-09, 0.41.0) — correctifs de la recette Windows de l'import** : l'avis de taxe foncière dont les intitulés du tableau ne sont pas du texte est lu par la position des nombres (version 2 du descripteur), chaque valeur « à vérifier », cochée seulement si les contrôles de cohérence réussissent ; l'import d'une liasse 2033 dans un logement sans terrain ou sans construction propose deux cases « Créer le terrain » / « Créer la construction » (non cochées), l'immobilisation créée restant « à compléter » (date de mise en service, durée, composants jamais inventés) ; la ligne 262 de la 2033-B est lue quand son code est sur une ligne voisine du libellé ; les contrôles non vérifiables nomment les lignes non lues ; des pages de cabinet aux chiffres illisibles sont signalées par une phrase, sans rien deviner ; l'empreinte anonymisée passe au format 6 (caractères rejetés comptés par catégorie et bloc Unicode) ; après l'import de l'avis d'impôt de l'année, une phrase dit que l'avis sert à vérifier et que la saisie de l'impôt sur le revenu se remplit depuis la déclaration.
- **Ajout J46 (2026-12-10, 0.46.0) — import guidé** : les trois boutons d'import d'un document (« Importer un avis d'impôt (PDF)… », « Importer une liasse ou un bilan (PDF)… », « Importer un avis de taxe foncière (PDF)… ») sont dans la barre du haut de leur module, après le bouton de bascule, et visibles dans les deux vues ; ils ne sont plus dans les pages (l'emplacement « onglet Biens » et « vue experte et parcours » des ajouts J37, J38 et J40 est remplacé par celui-ci). Libellés inchangés. La relecture d'un avis d'impôt des revenus 2025 dit en tête où iront les valeurs cochées (module Taxe foncière, zone « Ma situation »), et le module Impôt sur le revenu affiche après « Appliquer » ce qui a été écrit dans la taxe foncière, effacé au nouvel import et au changement de foyer. Dans la location meublée, chaque liste vide dit quoi faire au-dessus de son bouton d'ajout, et le parcours sans logement renvoie au bouton d'import. Aucune règle fiscale.
- **Ajout J54, étape 1 (D73, 2026-12-10) — un bouton d'import par module qui reconnaît le document** : le module Impôt sur le revenu importe la déclaration de revenus ou l'avis d'impôt par un seul bouton, « Importer une déclaration ou un avis d'impôt (PDF)… » (le menu Fichier mène au même chemin). Le document est reconnu après le choix du PDF : une déclaration ouvre la revue de l'import de la déclaration, un avis ouvre la relecture de l'import. **La déclaration complète le foyer ouvert, elle ne le remplace plus** (D53) : seules les cases de l'impôt sur le revenu reprises sont écrites, « à vérifier », après confirmation de chaque remplacement d'une valeur renseignée ; les autres modules, le chemin du fichier et la protection ne sont pas touchés. Un PDF d'un autre type connu (déclaration, avis d'impôt, avis de taxe foncière, liasse 2033, bilan de cabinet) présenté à un bouton qui ne l'importe pas est refusé en disant ce que c'est et par quel bouton, dans quel module, l'importer. Aucune règle de calcul changée.
- **Ajout J54 étape 3 (D73 partie 3, 2026-12-10)** : l'import de l'avis de taxe foncière **propose le revenu net cadastral** d'après les bases par colonne de l'avis (jamais deviné) : bases toutes égales, y compris celle des ordures ménagères et contrôles base × taux réussis : proposé et coché, « importé, à vérifier » ; bases égales sans base des ordures ménagères : proposé non coché ; bases différentes ou toutes à 0 : rien, la relecture et l'écran du module disent que le revenu net reste à saisir. La question du parcours et l'aide du champ disent où lire le chiffre sur l'avis. Cet ajout amende « le revenu net n'est jamais importé » (D57, J38).

## 6. Mode vérification (D8)

Comparaison de trois sources pour un même foyer : **déclaration préremplie**, **récapitulatif de la déclaration**,
**avis d'imposition**. Tolérance : **0 €**. Tout écart est signalé avec la ligne de trace concernée.

Pendant le développement : toute divergence avec le simulateur officiel est un bug bloquant jusqu'à son
explication dans `docs/decisions.md`.

**Amendement J25 (D47, 2026-12-02) — module Taxe foncière** : le mode vérification compare le **recalcul** de la taxe foncière à l'**avis saisi**, ligne par ligne ; tolérance **0 €** par ligne et
sur le total, avec la lecture retenue du niveau d'arrondi (V132) ; tout écart est signalé avec la ligne de trace concernée. Aucun simulateur officiel n'existe pour ce module : la règle du
paragraphe précédent y est remplacée par celle du § 9.

**Amendement J26 (D48, 2026-12-02) — le contrôle est à l'écran** : le mode vérification de la taxe foncière est affiché par le module (tableau ligne par ligne : recalcul, valeur lue sur l'avis, écart ; total ; montant à payer) ; chaque écart non nul est signalé par un message neutre
(« Écart de 1 € sur la ligne Commune »), avec le rappel de V132 (autre lecture du niveau d'arrondi, à titre d'information) et la trace ; aucune invitation à réclamer, aucun conseil.

**Amendement J27 (D49, 2026-12-03) — dispositifs personnels** : sans dispositif, le contrôle est inchangé ; quand un dispositif s'applique, des lignes « Exonération (art. …) » et « Dégrèvement (art. 1391 B) » (négatives, sans valeur d'avis) s'ajoutent avant le total ; le total et le montant à payer
comparés à l'avis sont ceux **après** dispositifs, seuil de 12 € apprécié après eux (V140). Chaque dispositif est affiché « appliqué » ou « non appliqué » avec le motif et la valeur en cause, en termes neutres (« d'après la saisie »).

## 7. Données et sécurité (D5, D6)

- **Aucune donnée utilisateur dans git.** Golden uniquement sur foyers fictifs ou exemples officiels, marqués
  `"FoyerFictif": true` ; contrôle par `tools/garde-donnees.sh` (hook pre-commit et CI).
- Dossiers utilisateur (extension `.impotsource`) : enregistrables dans n'importe quel dossier **sauf sous un dépôt git** ; dialogues ouverts dans Documents ou le dernier dossier utilisé pendant la session (**D31**, amende D28 ; était : `%LOCALAPPDATA%\ImpotSource` seulement).
- **Chiffrement local DPAPI par défaut** (compte Windows) ; **mot de passe en option**.
- Format, algorithmes, dérivation de clé, emplacement du code et erreurs d'ouverture : **D28** (AES-256-GCM ; DPAPI ou PBKDF2-HMAC-SHA256 ; format `.impotsource` v1).
- **Un seul fichier `.impotsource` par foyer** pour tous les modules (D40) : contenu inchangé en J14 (fichiers 0.13.x et 0.14.0 interchangeables) ; les modules futurs y ajouteront leurs
  sections (contenu version 2, rétrocompatible et versionné ; toute version ou section inconnue est refusée).
- **Amendement J19 (0.19.0) — contenu version 2** : section `"locationMeublee"` (la **saisie** du module LMNP, textes tels que saisis, jamais un résultat). Règle d'écriture : **contenu 1 si la section est vide**
  (fichier toujours lisible par 0.15 à 0.18), **contenu 2 sinon**. Règle de lecture : contenus 1 et 2 ; un fichier contenu 1 (0.15 à 0.18) s'ouvre avec un module LMNP vide ; toute version autre que 1 et 2,
  toute section inconnue ou répétée, une section dans un contenu 1, un contenu 2 sans section ou un champ de section invalide est refusé, sans rien modifier. Chiffrement inchangé (D28).
  - **Amendement J19 (correctifs de relecture)** : une section dont la **forme** est invalide (objet, propriétés connues et non répétées, types JSON, valeurs énumérées, au plus 1 000 éléments par tableau) est refusée ; un **texte de champ invalide** (montant, date, entier) est rechargé tel quel et signalé à l'écran par le champ, comme dans l'IR (le fichier reste lisible). À l'écriture, un substitut Unicode isolé dans un texte de section est refusé (jamais de U+FFFD silencieux).
- **Amendement J26 (0.26.0) — contenu version 3** : section `"taxeFonciere"` (la **saisie** du module Taxe foncière : textes tels que saisis et état de la case, jamais un résultat ni la valeur locative). Règle d'écriture : **contenu 3 si la section « taxeFonciere » n'est pas vide**
  (avec la section « locationMeublee » si elle n'est pas vide) ; sinon **contenu 2 si « locationMeublee » n'est pas vide** ; sinon **contenu 1** ; les contenus 1 et 2 sont écrits octet pour octet comme en 0.25.0. Règle de lecture : contenus 1, 2 et 3 ; contenu 1 : aucune section ; contenu 2 : au moins une
  section, « taxeFonciere » refusée ; contenu 3 : « taxeFonciere » obligatoire, « locationMeublee » facultative ; toute autre version, toute section inconnue, répétée ou de forme invalide est refusée, sans rien modifier (ni IR, ni LMNP, ni taxe foncière) ; un texte de champ invalide est rechargé tel quel et signalé
  par le champ. Un fichier de contenu 3 **n'est pas lisible par 0.25.0 et les versions antérieures** ; ouvrir un fichier de contenu 1 ou 2 vide le module Taxe foncière. Chiffrement inchangé (D28).
- **Amendement J27 (0.27.0, D49)** : objet facultatif `"situation"` dans la section « taxeFonciere » (saisie de « Ma situation », textes tels que saisis) ; **contenu 3 inchangé** ; un fichier de 0.26.0 se relit tel quel ; contenus 1 et 2, et contenu 3 sans « situation », écrits octet pour octet comme en 0.26.0 ;
  un fichier portant « situation » n'est pas lisible par 0.26.0.
- **Amendement J29 (0.28.0, D50)** : le parcours par questions **n'ajoute rien au fichier** : les réponses se déduisent des cases ; contenus 1, 2 et 3 écrits octet pour octet comme en 0.27.0 ; un fichier
  écrit depuis le parcours s'ouvre avec 0.27.0, et réciproquement.
- **Ajout J31 (0.30.0, D50)** : le parcours par questions de la taxe foncière **n'ajoute rien au fichier** non plus : les réponses se déduisent des champs ; contenus 1, 2 et 3 écrits octet pour octet comme en 0.29.0 ; un fichier écrit depuis ce parcours s'ouvre avec 0.29.0, et réciproquement.
- **Ajout J32 (0.31.0, D50)** : le parcours par questions de la location meublée **n'ajoute rien au fichier** non plus : les réponses se déduisent des champs ; contenus 1, 2 et 3 écrits octet pour octet comme en 0.30.0 ; un fichier écrit depuis ce parcours s'ouvre avec 0.30.0, et réciproquement.
- **Ajout J36 (0.34.0, D53, 2026-12-03)** : l'import des avis et des bilans **n'ajoute rien au fichier** : seules les valeurs des champs y sont écrites ; la marque « importé, à vérifier » n'est pas
  enregistrée ; contenus 1, 2 et 3 écrits octet pour octet comme en 0.33.0 (un foyer complété par import puis enregistré est identique à la même saisie faite à la main). Le PDF est lu en mémoire,
  **jamais copié, écrit ni conservé** ; aucun fichier temporaire ; traitement 100 % local, sans API d'intelligence artificielle ni service en ligne ; **rien en clair sur le disque** hors le fichier
  chiffré du foyer (D28), à la seule exception de l'empreinte anonymisée que l'utilisateur choisit d'enregistrer.
- Aucune communication réseau, aucune télémétrie.

## 8. Distribution (D9)

- Exécutable autonome (self-contained), **signé**, publié sur **GitHub Releases**.
- **Pas de mise à jour automatique.**
- **J12 (D30)** : exécutable unique `ImpotSource-<version>-win-x64.exe` (autonome, fichier unique compressé, win-x64), publié par `tools/publier-exe.ps1` / `tools/publier-exe.sh`
  et joint comme artefact à chaque run de CI (avec son SHA-256 et `THIRD-PARTY-NOTICES.txt`) ; version unique dans `Directory.Build.props`, affichée dans le titre et « À propos ».
  **Pas encore signé ni publié sur GitHub Releases** (à décider avec Broly) : avertissement SmartScreen attendu, voir `docs/state.md`.

## 9. Agents et CI

- Agents Claude Code (`.claude/agents/`) : verificateur-fiscal → dev → validateur → reviewer → commit + push
  vers le dépôt d'archive ; debugger sur anomalie. Détails dans `CLAUDE.md`.
- **Sources fiscales admises** (D25) : CGI et code de la sécurité sociale (Légifrance), ordonnance n° 96-50 (JO / Légifrance), lois de finances (JO),
  BOFiP-Impôts, brochure pratique IR, simulateur officiel impots.gouv.fr ; toute autre source est refusée.
- **Amendement J25 (D47, 2026-12-02) — règle de remplacement du simulateur pour le module Taxe foncière** (aucun simulateur officiel de la taxe foncière) : toute divergence entre le
  calcul du module et un exemple officiel, ou entre deux calculs indépendants d'un cas construit, est un bug bloquant jusqu'à son explication dans `docs/decisions.md` ; un écart constaté par
  Broly entre le module et son propre avis, **hors dépôt**, devient un cas construit fictif équivalent (jamais une copie), puis suit la même règle. Golden du module, par ordre de force probante :
  exemple officiel BOFiP, cas construit à double calcul indépendant du verificateur-fiscal, avis fictif reconstitué ; tous `"FoyerFictif": true` avec une `"Source"` explicite ; un golden construit
  est remplacé dès qu'un exemple officiel existe.
- **CI** (`.github/workflows/ci.yml`) : **uniquement sur push vers `main` du dépôt impotsource** (clôture de
  journée), Windows : build et tests de la solution complète en Release, garde des données, contrôle des
  licences NuGet. **Rien sur le dépôt d'archive.**

## 10. Hors périmètre

- Revenus des indépendants en v1 ; micro-BIC/BNC et LMNP avant v2 (D4, D10).
- Précision (J15, D41, D42) : la **LMNP en cases** (saisie des cases 5N*, 5O*, 5P*, 5GA à 5GJ) est **couverte depuis J15** ; restent hors périmètre le **micro-BIC et le micro-BNC hors LMNP**, le calcul du résultat de la
  location meublée (étape 2), le loueur en meublé professionnel, les plus-values de cession et les acomptes sur BIC.
- Calcul de la déclaration 2044 (seul son résultat est saisi).
- Télédéclaration, envoi de données à l'administration ou à un tiers.
- Conseil fiscal personnalisé.
- Mise à jour automatique, télémétrie, synchronisation en ligne.
- Applications mobiles ou web, autres systèmes d'exploitation que Windows pour l'application.
- **Taxe foncière** (D40) : module affiché « à venir », sans saisie ni calcul ; son entrée dans le périmètre exige un amendement de ce document et une décision.
  - **Amendement J25 (D47, 2026-12-02)** : la TFPB 2026 entre dans le périmètre (§ 2, « Modules ») ; la puce ci-dessus ne vaut plus que pour l'écran, « à venir » jusqu'à J26.
    **Restent hors périmètre** : la taxe foncière sur les propriétés non bâties (TFPNB) ; la taxe d'habitation sur les résidences secondaires ; le calcul de la valeur locative cadastrale ;
    le plafonnement de l'art. 1391 B ter ; la projection de l'année suivante ; plusieurs biens (un seul avis) ; l'import du PDF de l'avis ; le téléchargement ou l'embarquement de taux communaux.
  - **Amendement J26 (D48, 2026-12-02)** : la puce « à venir » ci-dessus ne vaut plus : le module est disponible (§ 2, amendement J26) ; les exclusions de l'amendement J25 restent hors périmètre.
  - **Amendement J27 (D49, 2026-12-03)** : restent aussi hors périmètre le calcul du plafonnement de l'art. 1391 B ter, les dégrèvements sur demande (art. 1389), les seuils d'outre-mer et de l'art. 1417 I bis, le veuvage (BOI-IF-TFB-10-55-20 § 30), l'indivision successorale (BOI-IF-TFB-10-55-10 § 140) et l'art. 1391 B bis.
  - **Amendement J36 (D53, 2026-12-03)** : l'import du PDF de l'avis de taxe foncière sort de la liste des exclusions de l'amendement J25 : il est prévu au jalon J38 (§ 5, « Import des avis et des bilans »).

### Réductions et crédits d'impôt hors v1 (D20)
Le périmètre couvert est décrit au § 2, « Réductions et crédits d'impôt (D20) ».

Non modélisés :
- investissements locatifs : Pinel, Duflot, Denormandie, Scellier, Censi-Bouvard, Malraux, Loc'Avantages, monuments historiques ; investissements forestiers ;
- participations : PME, ESUS, SFS, JEI, FCPI, FIP, presse, SOFICA ;
- outre-mer (2042 IOM) et crédits de la 2042 C PRO ;
- dépendance (7CD, 7CE), rente-survie, prestation compensatoire ;
- PPRT et équipements, bornes de recharge ;
- dons annexes : 7UH (partis politiques), 7UJ, 7UO, 7VA, 7VM, 7VC ;
- sous-plafonds des services à la personne (BDA à BEA) et avance immédiate (7HB) ;
- 7AG (cotisations syndicales d'une personne à charge) ;
- crédits sur revenus étrangers.

### Prélèvement à la source hors v1 (D21)
Le périmètre couvert est décrit au § 2, « Prélèvement à la source (D21) ». Non modélisés : BIC, BNC, BA ; crédit d'impôt étranger (D) ; abattement d'un demi-SMIC des contrats courts ;
majoration de 11 % des revenus de l'art. 204 C soumis à la grille ; bornes proportionnelles des périodes non mensuelles ; majoration de l'art. 1729 G ;
mensualisation du solde de plus de 300 € (art. 1663 B) ; zones d'outre-mer pour le taux de foyer (seules les grilles sont codées).
- **Ajout J54 étape 4 (D73 partie 4, 2026-12-10)** : la relecture d'un document importé affiche, près de « Appliquer » tant qu'il est actif, une **phrase de bilan** : combien de valeurs seront reprises, combien ne le seront pas, et, pour la liasse ou le bilan, les cases « Créer le terrain » / « Créer la construction » non cochées qui retiennent des valeurs. Ces cases restent décochées par défaut (rien n'est créé sans geste). Aucune règle de calcul changée ; version 0.51.0.
- **Ajout J55, étape 1 (D74, 2026-12-10) — lecture du détail des revenus de l'avis d'impôt** : les colonnes du détail des revenus de l'avis sont repérées sans lire le mot de leur en-tête (masqué dans l'empreinte de l'avis réel), et chaque libellé n'est reconnu que par ses mots visibles. La relecture n'est plus jamais muette : chaque ligne attendue (salaires, déduction, location meublée, forfait de scolarité, avance, situation, nombre d'enfants) est proposée non cochée ou dite par une ligne visible « non lue : … » ou « non proposée : … » ; une ligne facultative absente de l'avis est dite en une seule phrase ; des colonnes non repérées sont dites par un rappel en tête. L'absence d'année de naissance ne retire aucune proposition. Aucune règle de calcul changée.
- **Ajout J55, étape 2 (D74 partie 2, 2026-12-10) — durée proposée après l'import, date de mise en service expliquée** : après l'import d'une liasse ou d'un bilan, la durée d'amortissement de la construction est **proposée par l'écran sous le champ Durée**, hors du repli « Je n'ai pas la durée », avec la marque « importé, à vérifier », une phrase sans montant (sauf la durée) et des réserves ; le bouton « Utiliser cette durée » la reporte d'un geste, rien n'est rempli sans lui. Pour une liasse, la dotation de la ligne 522 est proposée **sans la date de mise en service** si des amortissements existaient au début de l'exercice, si la dotation est positive, si rien n'a modifié la ligne Constructions, si ce n'est pas la dernière année et si le terrain est séparé et non amorti ; sinon une phrase dit pourquoi aucune durée n'est proposée. La date n'est jamais inventée : le champ vide dit d'où elle vient (point de départ de l'amortissement, peut différer de la date d'achat, à demander au comptable). Aucune règle de calcul changée ; version 0.52.0.
- **Ajout J55, étape 2, retouche (D74 partie 2, 2026-12-10)** : la ligne 522 est cochée d'office sans date de mise en service (l'écran propose la durée sans rien cocher) ; elle reste non cochée si la date saisie contredit la liasse. Un bilan sans date affiche « Saisissez d'abord la date de mise en service : la durée pourra alors être proposée. »
