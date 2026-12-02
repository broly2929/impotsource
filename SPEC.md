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
- Un millésime publié est figé (paramètres et golden).

### Revenus couverts en v1 (D3)
- Traitements et salaires ;
- pensions et retraites ;
- revenus de capitaux mobiliers ;
- plus-values mobilières ;
- revenus fonciers en micro-foncier ;
- revenus fonciers au régime réel : **saisie du résultat de la déclaration 2044** (pas de calcul de la 2044).
- Revenus des indépendants : **hors v1**.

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

### Import de l'avis (D7)
- v1 : saisie manuelle des éléments de l'avis.
- v1.x : import local d'un PDF d'avis (traitement en local uniquement, aucun envoi).

### Import de la déclaration (D32, J13)
- Import local du PDF de la **déclaration de revenus** (2042) téléchargé depuis l'espace particulier, millésime courant ou précédent ; écran de revue (case, valeur, statut : repris /
  à vérifier / ignoré) ; rien n'est appliqué sans confirmation ; le PDF n'est ni copié ni conservé. Structure attendue : `docs/import-declaration-pdf.md` (hypothèse à confirmer sur un vrai PDF).

## 6. Mode vérification (D8)

Comparaison de trois sources pour un même foyer : **déclaration préremplie**, **récapitulatif de la déclaration**,
**avis d'imposition**. Tolérance : **0 €**. Tout écart est signalé avec la ligne de trace concernée.

Pendant le développement : toute divergence avec le simulateur officiel est un bug bloquant jusqu'à son
explication dans `docs/decisions.md`.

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
