# Cadrage de la « surcouche utilisateur » : parcours par questions — jalon J28

Note de cadrage du 2026-12-03. **Aucun code.** Décision proposée : **D50** (en attente de Broly). Aucun amendement de SPEC dans ce jalon : il suivra les arbitrages (§ 10).
Base : `archive/travail` en `58195d2` (version 0.27.0). Notes modèles : `docs/fiscal/lmnp-reel-cadrage.md` (J16), `docs/fiscal/taxe-fonciere-cadrage.md` (J24).

> **ImpotSource simule, il ne conseille pas.** Simulation indicative, sans valeur de conseil ; seul l'avis d'imposition fait foi (SPEC § 1).
> Le parcours par questions aide à **remplir** les cases ; il ne dit ni quelle option choisir, ni quelle démarche engager.

**Retour de Broly du 2026-12-03** (à l'origine du jalon) : « l'outil contient toutes les infos possibles mais je me retrouve devant une feuille d'impôt ou un formulaire de l'administration
sans rien y comprendre. L'aide apporte des précisions mais l'outil reste pour un spécialiste des impôts. Les termes techniques sont difficilement compréhensibles. »

**Orientation validée par Broly (2026-12-03)** : une surcouche qui pose des questions de la vie courante (« Vous louez un logement meublé ? », « Quel âge avez-vous ? », « Combien touchez-vous
de loyers par an ? ») et remplit elle-même les cases ; la **vue experte** est l'écran actuel, conservé tel quel et toujours accessible ; ne montrer que ce qui concerne l'utilisateur.
Pistes complémentaires **à évaluer, non validées** : résultat expliqué en phrases (§ 7), vocabulaire à deux niveaux et glossaire testé (§ 6), foyers types fictifs à ouvrir d'un clic (§ 8, § 10).

Tous les exemples de cette note sont **fictifs**.

## 1. Constat : ce qu'un non-spécialiste ne comprend pas

Relevé fait sur les libellés actuels (`src/ImpotSource.Presentation/` : `Catalogue.cs`, `Resultat.cs`, `Modules/Lmnp/ElementsSaisie.cs`, `Modules/Lmnp/AideChampsLmnp.cs`, `Modules/TaxeFonciere/ChampTaxeFonciere.cs`, `Modules/TaxeFonciere/AideChampsTaxeFonciere.cs` ; `src/ImpotSource.App/VueModuleIr.xaml` ; guide LMNP).

### 1.1 Module Impôt sur le revenu

- **Organisation** : six onglets calqués sur la déclaration (Foyer, Revenus, Charges, Réductions et crédits, PAS, Location meublée (LMNP)), puis Récapitulatif et Variantes. Tous les champs de chaque
  onglet sont affichés, qu'ils concernent ou non le foyer (Revenus : 24 champs ; Location meublée : plus de 40 cases). **Aucune aide par champ** dans ce module (D45 ne vaut que pour la Location meublée,
  D48 pour la Taxe foncière).
- **Sigles et codes** : onglet « PAS » ; cases « 0DA », « 0BT », « 2OP », « 4BE », « 5NA »… affichées dans la colonne « Code » ; « Option pour le barème progressif (2OP) » ;
  « Crédit d'impôt : prélèvement forfaitaire non libératoire acquitté » (2CK) ; « Frais et charges des revenus de capitaux (option 2OP) » (2CA) ; « CSG déductible » (6DE) ;
  « Revenus déjà soumis aux prélèvements sociaux, avec CSG déductible (2DF) ».
- **Termes de la déclaration** : « Case T — parent isolé », « Case L — personne seule ayant élevé un enfant » ; « Enfants en résidence alternée » ; « Abattement pour durée de détention » (3SG) ;
  « Moins-values reportables » (3VH) ; « Micro-foncier : recettes » ; « Revenus fonciers réels : déficit imputable sur les revenus fonciers / sur le revenu global » (4BB, 4BC) ;
  « Plafond d'épargne retraite de l'année » (6PS) ; « Mutualisation des plafonds du couple » (6QR) ; « Report de dons — année N-5 » (7XS) ; « Avance de janvier de réductions et crédits d'impôt reçue » (8EA) ;
  « Retenue à la source », « Acomptes de prélèvements sociaux » (8HV, 8HX).
- **Location meublée en cases** : « Meublés de tourisme classés, chambres d'hôtes : recettes soumises aux cotisations sociales (micro-BIC) » ; « Régime réel : déficit soumis aux cotisations sociales » ;
  « Locations meublées ouvrant droit à crédit d'impôt égal à l'impôt français (refusé par le moteur) » ; « Déficit de location meublée reportable — année d'origine 2015 ».
- **Résultat** : « Revenu brut global », « Droits simples (barème après quotient familial et plafonnement, avant décote) », « Décote », « Prélèvement forfaitaire unique (PFU) »,
  « Contribution exceptionnelle sur les hauts revenus (CEHR) », « Contribution différentielle sur les hauts revenus (CDHR) », « Revenu fiscal de référence », « Taux de prélèvement à la source du foyer »,
  « Impôt mis en recouvrement », « Solde de l'impôt après prélèvement à la source et acomptes » ; trace « CDHR — Impôt retenu dans B : barème après décote, … (cas V71, D22) ».
- **Variantes** : « Total payé », « Écart par euro », « Plafond disponible » : utiles, mais sans phrase qui dise ce qui est comparé.

### 1.2 Module Location meublée (réel)

- **Comptabilité** : « Titulaire », « Exercice », « Immobilisation », « Valeur d'origine (ou valeur d'inscription à l'actif) », « Date de mise en service », « Date de sortie »,
  « Durée d'amortissement (années) », « Agencements, installations, travaux », « Charges non afférentes », « Frais d'acquisition incorporés au prix de revient / déduits en charges ».
- **Fiscalité** : « limite de l'article 39 C », « Différé repris », « Montant différé », « Cumul des amortissements du comptable au 31/12/2024 », « Valeur locative de l'occupation privée »,
  « comptabilité super simplifiée », « recettes soumises aux cotisations sociales (V124) », « 2033-C », « 2033-B », « VNC ».
- **Renvois internes** : aides qui citent des cas (« V107 », « V122 », « V128 », « V131 ») et des paragraphes BOFiP au milieu d'une phrase d'usage.
- Le guide (`docs/guide/guide-lmnp.md`) explique bien ces mots (lexique, partie A pas à pas) ; mais il est **séparé** de la saisie : l'utilisateur lit le guide, puis retraduit lui-même dans les champs.

### 1.3 Module Taxe foncière

- **Saisie de l'avis** : « Revenu net cadastral » ; lignes « Commune », « Intercommunalité (EPCI) », « Syndicat », « TSE », « GEMAPI », « taxe additionnelle spéciale annuelle d'Île-de-France » ;
  « base nette », « taux (%) », « cotisation lue sur l'avis » ; « TEOM : part incitative », « TEOM : cinq premières années de la part incitative » ; frais de gestion « (CGI art. 1641) ».
- **Ma situation** : « Titulaire de l'ASPA ou de l'ASI », « Titulaire de l'AAH », « Maintien : dispositif d'origine » (« Art. 1390 (ASPA, ASI ou AAH) », « Art. 1391 (exonération liée à l'âge) »),
  « Maintien : dernière année d'exonération », « Quote-part de la personne (%) », « Revenu fiscal de référence (revenus 2025) », « Nombre de parts ».
- **Contrôle** : « Exonération (art. 1391, I) », « Dégrèvement (art. 1391 B) », mention « un plafonnement en fonction du revenu peut s'appliquer ; il n'est pas calculé ».
- Limite propre : les intitulés exacts de l'avis **ne sont pas reproduits** (D48 : « aucune source admise ne décrit les libellés de l'avis » ; D47, arbitrage 2 (a) : sources admises actuelles seulement) ; l'aide dit « cherchez-le sur votre avis », sans pouvoir dire où.

### 1.4 Ce qui manque, en commun

1. Tout est montré, y compris ce qui ne concerne pas le foyer : l'utilisateur ne sait pas ce qu'il peut ignorer.
2. Les champs sont nommés par la case ou le terme du formulaire, non par la situation de vie qui y mène.
3. Le résultat est une liste de lignes techniques, sans phrase qui relie la saisie au montant.

## 2. Principe

```
question de la vie courante → réponse → case(s) de la vue experte remplie(s) → même moteur → même résultat
```

- La surcouche est une **autre façon de remplir la même saisie**. Elle écrit dans les champs existants (`FormulaireSaisie` de l'IR, éléments de saisie des modules Location meublée et
  Taxe foncière) et ne possède **aucune donnée propre** qui entre dans un calcul.
- **Elle ne calcule rien** : aucun montant, seuil, abattement ni total n'y est calculé ; les montants affichés viennent du moteur, par le module, comme aujourd'hui (D27 : « aucune règle fiscale
  dans Presentation »). Une réponse est recopiée dans une case, ou choisit entre des cases ; elle n'est jamais transformée par une règle fiscale (pas de « loyers × 50 % »).
- **Le moteur, les golden et les paramètres ne changent pas.** Un millésime publié reste figé ; aucun golden n'est modifié par les jalons de la surcouche.
- **Condition d'affichage** : une question ne dépend que des réponses précédentes (« oui » à « Vivez-vous en couple ? »), **jamais d'un seuil fiscal** ; un dépassement de seuil reste signalé
  par les alertes existantes du moteur (exemple : recettes du micro au-delà de 77 700 €, SPEC § 2, règle R2 de D42, à ne pas confondre avec la question R2 du § 3.1).
- **Une question qui exige un choix** (une option fiscale : régime réel, barème 2OP, frais réels) est posée comme un **fait** (« Avez-vous choisi le régime réel ? ») ; elle ne recommande rien.
  Les comparaisons restent celles de l'optimiseur (SPEC § 2, « Optimiseur »), avec ses libellés neutres.
- **Ce que la surcouche ne sait pas exprimer** reste dans la vue experte, où il est saisi comme aujourd'hui (§ 5).

## 3. Arbres de questions

Notation : **Q** question ; *si* condition d'affichage ; → case(s) remplie(s) ; ⇢ renvoi vers la vue experte (« ce cas se saisit dans la vue experte, onglet … »). Les formulations sont des
propositions à affiner avec le glossaire (§ 6) ; chaque formulation et chaque correspondance question → case est **sourcée** et relue (notice de la 2042, brochure pratique IR) par le verificateur-fiscal avant d'être codée.

### 3.1 Impôt sur le revenu

**Situations courantes couvertes** : personne seule, couple marié ou pacsé ; enfants à charge (dont résidence alternée) ; parent isolé (case T) ; salaires, avec déduction forfaitaire de 10 % ou frais réels ;
pensions et retraites ; intérêts et dividendes simples ; location vide au micro-foncier, ou résultat de la 2044 déjà établi ; location meublée au micro (recettes « autres locations meublées » et
meublés de tourisme) ou résultat déjà établi au réel ; épargne retraite (PER) ; dons ; emploi à domicile ; garde d'un enfant de moins de 6 ans ; frais de scolarité ; cotisations syndicales ;
avance de janvier ; prélèvement à la source et acomptes.

**Situations renvoyées vers la vue experte** : invalidité (0AP, 0AF, 0CG, 0CI) ; case L ; pensions alimentaires (6EL, 6EM, 6GU) ; CSG déductible (6DE) ; mutualisation des plafonds PER (6QR) ;
autres revenus distribués (2FU) ; revenus déjà soumis aux prélèvements sociaux et crédit 2CK (2CG, 2BH, 2DF, 2CK, 2CA) ; plus-values et moins-values (3VG, 3SG, 3VH) ; reports de dons (7XS à 7XY) ; cases particulières de l'emploi
à domicile (7DQ, 7DG, 7DL) ; location meublée soumise aux cotisations sociales (5NJ à 5NL, 5NM, 5WE et équivalents) ; déficits de location meublée antérieurs (5GA à 5GJ, repris du module
Location meublée ou saisis en vue experte) ; cases refusées par le moteur (5EY, 5FY, 5GY) ; variantes de l'optimiseur (elles restent dans l'onglet « Variantes »).

| Ordre | Question (proposition) | Condition d'affichage | Case(s) remplie(s) |
|---|---|---|---|
| F1 | Quelle est votre situation de famille : célibataire, marié(e), pacsé(e), divorcé(e) ou séparé(e), veuf(ve) ? | toujours | Situation (C, M, O, D, V) |
| F2 | En quelle année êtes-vous né(e) ? | toujours | 0DA |
| F3 | En quelle année votre conjoint ou partenaire est-il né ? | F1 = marié ou pacsé | 0DB |
| F4 | Avez-vous des enfants à charge ? Combien vivent avec vous tout le temps ? Combien en garde alternée ? | toujours | 0CF, 0CH |
| F5 | Êtes-vous parent isolé (case T) : vous vivez seul(e) et vos enfants sont à votre charge ? (formulation à valider, § 6.1 règle 5) | F1 ≠ marié, pacsé ; F4 > 0 | 0BT |
| R1 | Avez-vous reçu des salaires pendant l'année de vos revenus ? Quel montant figure sur votre déclaration préremplie ? (par personne) | toujours | 1AJ, 1BJ |
| R2 | Avez-vous choisi de déclarer vos frais professionnels réels (au lieu de la déduction forfaitaire) ? Quel montant ? | R1 > 0 | 1AK, 1BK |
| R3 | Avez-vous reçu une retraite ou une pension ? Quel montant ? (par personne) | toujours | 1AS, 1BS |
| R4 | Avez-vous reçu des intérêts ou des dividendes ? | toujours | — (ouvre R4a à R4c) |
| R4a | Dividendes (montant du relevé de votre banque) | R4 = oui | 2DC |
| R4b | Intérêts (livrets imposables, comptes à terme…) | R4 = oui | 2TR (2TS si le relevé le précise) |
| R4c | Avez-vous choisi l'imposition au barème pour ces revenus (case 2OP) ? | R4 = oui | 2OP |
| L1 | Louez-vous un logement **vide** ? | toujours | — |
| L1a | Avez-vous rempli une déclaration 2044 (régime réel) ? Si oui, quels résultats y lisez-vous ? | L1 = oui | 4BA, 4BB, 4BC, 4BD |
| L1b | Sinon, combien de loyers avez-vous encaissés dans l'année ? | L1 = oui et L1a = non | 4BE |
| M1 | Louez-vous un logement **meublé** ? | toujours | — |
| M2 | Qui perçoit ces loyers : vous, votre conjoint, une personne à charge ? | M1 = oui | colonne (N, O, P) |
| M3 | Votre résultat est-il calculé au réel (par un comptable ou par le module Location meublée) ? | M1 = oui | — (oriente M4 ou M5) |
| M4 | Quel type de location ? (meublé de tourisme classé ou chambre d'hôtes ; meublé de tourisme non classé ; autre location meublée) ; puis : combien de loyers avez-vous encaissés dans l'année ? | M3 = non | 5NG, 5NH ou 5NI et équivalents |
| M5 | Quel bénéfice ou quel déficit votre comptable a-t-il calculé ? (ou : reprendre depuis le module Location meublée) | M3 = oui | 5NA ou 5NY et équivalents |
| C1 | Avez-vous versé sur un plan d'épargne retraite (PER) ? Quel montant ? Quel plafond est indiqué sur votre dernier avis d'impôt ? | toujours | 6NS, 6PS, 6NT, 6PT |
| D1 | Avez-vous fait des dons à des associations ? Dons aux organismes d'aide aux personnes en difficulté (avant le 14 octobre, puis à partir du 14 octobre) ; autres dons | toujours | 7UD, 7UQ, 7UF |
| D2 | Employez-vous quelqu'un à domicile (ménage, jardinage, aide à domicile) ? Dépenses de l'année ; aides reçues | toujours | 7DB, 7DR |
| D3 | Faites-vous garder un enfant de moins de 6 ans hors de chez vous (crèche, assistante maternelle) ? Montant par enfant | F4 > 0 | 7GA à 7GC, 7GE à 7GG |
| D4 | Avez-vous des enfants au collège, au lycée ou dans l'enseignement supérieur ? Combien dans chacun ? | F4 > 0 | 7EA à 7EG |
| D5 | Avez-vous payé des cotisations syndicales ? | R1 > 0 ou R3 > 0 | 7AC, 7AE |
| D6 | Avez-vous reçu en janvier un versement des impôts au titre de vos réductions et crédits (avance) ? Le montant figure sur votre déclaration préremplie | toujours (zone repliée) | 8EA |
| P1 | Quel montant de prélèvement à la source a été retenu sur vos salaires et pensions ? (déclaration préremplie) | R1 > 0 ou R3 > 0 | 8HV, 8IV |
| P2 | Avez-vous payé des acomptes (prélevés sur votre compte, pour des loyers par exemple) ? Impôt ; prélèvements sociaux | toujours (zone repliée « Acomptes ») | 8HW, 8IW, 8HX, 8IX |

Remarques de cadrage :
- **F2 au lieu de « Quel âge avez-vous ? »** : la case 0DA est une **année** de naissance ; l'indicateur « plus de 65 ans » en est déjà déduit dans Presentation, avec les paramètres du millésime (D27, seule
  dérivation admise, lecture V74), et cette dérivation reste où elle est, hors de la surcouche. Demander l'âge obligerait la surcouche à convertir un âge en année (une dérivation de plus, non
  admise par le § 2) et pourrait la fausser d'un an. Exemple de la règle du § 6 : simplifier la question, jamais la règle.
- **R2, R4c, L1a, M3** sont des options ou des faits déjà acquis : la question ne dit pas laquelle est la plus favorable ; l'onglet « Variantes » reste le seul endroit où des choix sont comparés.
- **F1** : la date d'un mariage, d'un Pacs ou d'un décès dans l'année n'est pas modélisée (comme dans la vue experte) ; la question le dit et renvoie à la notice.
- **Personne à charge** : seul le nombre d'enfants est demandé (0CF, 0CH) ; invalidité et rattachement d'un majeur (hors v1, SPEC § 2) ⇢ vue experte.

### 3.2 Location meublée (module, réel)

Le parcours suit la partie A du guide (« Je démarre ») et le cas « bilan seul » de D46 ; il remplit les mêmes éléments (bien, immobilisations, loyers, charges, titulaires).

| Ordre | Question (proposition) | Condition | Élément(s) rempli(s) |
|---|---|---|---|
| B1 | Comment appelez-vous ce logement ? Qui perçoit les loyers ? | par bien | Libellé du bien, titulaire |
| B2 | Avez-vous un comptable, ou des bilans des années précédentes ? | toujours | oriente « je démarre » (B3) ou « je repars du comptable » (B8) |
| B3 | Quand l'avez-vous acheté ? Combien avez-vous payé de frais de notaire et d'agence ? | B2 = non | Date d'acquisition, frais d'acquisition |
| B4 | Ces frais : les ajoutez-vous au prix, ou les déduisez-vous l'année de l'achat ? (choix laissé à l'utilisateur, avec la source) | B3 rempli | Option des frais d'acquisition |
| B5 | Prix du logement ; part du terrain ; montant des meubles ; travaux | B2 = non | Immobilisations (terrain, construction, agencements, mobilier) |
| B6 | Sur combien d'années répartissez-vous chaque élément ? | par immobilisation amortissable | Durée (**aucune valeur proposée**, D43 arbitrage 2) |
| B7 | Depuis quand le louez-vous ? Le louez-vous encore au 31 décembre ? Loyers encaissés ; charges (intérêts d'emprunt, taxe foncière, assurance, copropriété…) | toujours | Période de location, loyers, charges par nature |
| B8 | Recopiez les lignes de votre bilan : terrain, constructions, cumul des amortissements | B2 = oui | Immobilisations, cumul du comptable ; zone « Je n'ai pas la durée » (D46) |
| B9 | Votre comptable vous a-t-il indiqué des amortissements mis de côté ou des déficits à reporter ? | B2 = oui | Stock différé, 5GA à 5GJ |
| B10 | Reprendre le résultat dans l'impôt sur le revenu | résultat sans erreur | commande existante (J19) |

⇢ Vue experte : cession, logement non loué de l'année, occupation privée, sortie d'une immobilisation, comptabilité super simplifiée, recettes soumises aux cotisations sociales, charges non afférentes,
plusieurs composants d'un même immeuble avec des durées différentes. Le partage du prix entre terrain et construction et les durées restent **des choix de l'utilisateur** : le parcours le dit et cite la
source (D44), il ne propose aucune valeur.

### 3.3 Taxe foncière

| Ordre | Question (proposition) | Condition | Champ(s) rempli(s) |
|---|---|---|---|
| T1 | Avez-vous sous les yeux votre dernier avis de taxe foncière ? | toujours | — (sans avis : le module ne peut rien recalculer ; message) |
| T2 | Quel est le revenu cadastral net indiqué ? (ou : je n'ai que la valeur locative ; zone existante de J26) | T1 = oui | Revenu net cadastral |
| T3 | Pour la commune : base et taux | T1 = oui | Commune (base, taux) |
| T4 | Votre avis comporte-t-il une ligne pour l'intercommunalité ? Base et taux | T1 = oui | EPCI |
| T5 | Votre avis comporte-t-il une taxe d'ordures ménagères ? Taux | T1 = oui | TEOM (taux) ; part incitative ⇢ vue experte |
| T6 | Pour la comparaison (facultatif) : recopiez les montants totaux de votre avis | T1 = oui | valeurs lues sur l'avis |
| S1 | Quelle est votre date de naissance ? | toujours | Date de naissance |
| S2 | Percevez-vous l'allocation de solidarité aux personnes âgées (« minimum vieillesse », ASPA) ou l'allocation supplémentaire d'invalidité (ASI) ? L'allocation aux adultes handicapés (AAH) ? | toujours | ASPA ou ASI ; AAH |
| S3 | Ce logement est-il votre résidence principale (habitation principale) ? Sinon, l'habitez-vous ? (formulation à valider) | toujours | Occupation |
| S4 | Ce logement vous appartient-il entièrement ? Sinon, quelle part ? | toujours (zone « Ma situation », facultative) | Quote-part |
| S5 | Revenu fiscal de référence et nombre de parts : les reprendre de l'impôt sur le revenu, ou les recopier de votre avis d'impôt sur le revenu | toujours (zone « Ma situation », facultative) | RFR, parts (bouton existant, J27) |

⇢ Vue experte : syndicat, TSE, GEMAPI, taxe additionnelle d'Île-de-France (zone « Cas particuliers »), part incitative de la TEOM, frais lus par catégorie, maintien d'une exonération ancienne.
**S1 à S5 sans condition tirée d'un âge ou d'un seuil** : la zone « Ma situation » du parcours est entièrement facultative et toujours proposée (« Ces questions servent aux exonérations et
dégrèvements liés à votre situation ; vous pouvez les passer ») ; la surcouche ne déduit jamais d'une date de naissance qu'un dispositif est possible (ce serait une règle fiscale, D27) ; le module
dit ensuite « appliqué » ou « non appliqué », avec son motif (J27).
Limite (§ 1.3) : la surcouche ne peut pas désigner la ligne exacte de l'avis ; elle reprend la formule générique actuelle.

## 4. Correspondance question → case : où elle vit, comment elle se teste

### 4.1 Emplacement

- **ImpotSource.Presentation**, comme la saisie qu'elle remplit (D27). Un socle neutre (`ImpotSource.Presentation.Parcours` : question, réponse, condition, correspondance, état d'une question)
  et un parcours par module dans le sous-espace du module (`Modules.Ir.Parcours`, `Modules.Lmnp.Parcours`, `Modules.TaxeFonciere.Parcours`), pour garder la règle de D40 : **aucun module ne dépend
  d'un autre module**.
- Chaque correspondance est une **table déclarative** (question, réponse, case cible, transformation admise : recopie, choix d'une case parmi plusieurs, case cochée), lisible en revue et contrôlée
  par test ; aucune transformation arithmétique.
- **Tests d'architecture** (à ajouter au premier jalon de code) : les types `*.Parcours` ne dépendent ni de Regles, ni d'Optimiseur, ni des points d'entrée de calcul de Core (`ImpotFoyer.Calculer` et calculs
  des modules) : ils ne calculent rien ; les types de Core qui décrivent la saisie restent admis si la saisie les expose ; ils n'utilisent ni WPF, ni
  `System.IO`, ni réseau (interdits de D27 et D28) ; App ne porte que la vue.

### 4.2 Tests

1. **Aller** : pour chaque golden et jeu de guide qu'un parcours sait exprimer, un fichier de réponses fictif (`"FoyerFictif": true`) ; test : réponses appliquées → saisie obtenue **identique**,
   champ par champ, à la saisie (`"Saisie"`) du golden. Le résultat est alors le même par construction ; un second test passe la saisie obtenue au moteur et compare les lignes du golden.
2. **Retour** : saisie du golden → réponses déduites → réponses réappliquées → même saisie (aucune perte, aucune case ajoutée).
3. **Couverture** : liste des golden IR (361 aujourd'hui, sur 434 golden du millésime 2025), Location meublée (G1 à G4 et 29 golden `lmnp*`) et Taxe foncière (13 `tf-*` et 31 `tfp-*`) exprimables par le parcours ; un test fige le
   compte (il ne peut que croître) et nomme ceux qui ne le sont pas, avec le motif (case renvoyée vers la vue experte).
4. **Conditions** : pour chaque question, cas « affichée » et « masquée » ; une case remplie dont la question serait masquée reste visible (§ 5).
5. **Aucun golden, aucun paramètre ni aucun résultat attendu n'est modifié** ; le validateur le vérifie comme aujourd'hui.
6. **Cas non sourcés** : une correspondance qui demande une lecture (exemple : intérêts en 2TR ou 2TS selon le relevé) est inscrite dans `docs/fiscal/a-verifier-simulateur.md` **au moment où
   elle est codée**, sous un nouveau numéro (V145 et suivants), avec un foyer fictif en cases ; sinon, la source de la correspondance (notice ou brochure) est citée dans la table.

## 5. Passage entre les deux vues

- **Une seule saisie** : les deux vues lisent et écrivent les mêmes champs ; une réponse est visible tout de suite dans la vue experte, et une case saisie en vue experte est relue par le parcours.
  L'état d'une question est **déduit des cases** (réponse « non » à « Louez-vous un logement meublé ? » = aucune case 5N*, 5O*, 5P* remplie), jamais stocké à part.
- **Bascule sans perte**, comme entre modules (D40) : la vue change, la saisie, le résultat et le document restent.
- **Saisie experte que le parcours ne sait pas exprimer** (exemple : 3VG, 0AP, 5NJ) : la question concernée, ou une section « Saisies faites dans la vue experte » en bas du parcours, l'affiche en lecture
  seule (« Plus-values (case 3VG) : 1 200 € — à modifier dans la vue experte ») ; le parcours **ne l'efface jamais** et **ne la réinterprète pas**. Répondre « non » à une question dont des cases
  sont remplies demande une confirmation (ancienne → nouvelle valeur), sur le modèle de la reprise LMNP (J19).
- **Résultat** : le même panneau de résultat (et les phrases du § 7) dans les deux vues.
- **Enregistrement** : recommandation **rien de nouveau** dans le fichier du foyer : les réponses se déduisent des cases ; contenus 1, 2 et 3 inchangés, octet pour octet ; un fichier écrit depuis le
  parcours s'ouvre avec 0.27.0. Variante écartée sauf besoin avéré : section `"parcours"` dans une nouvelle version de contenu (4, aujourd'hui refusée à la lecture) pour mémoriser une réponse « je ne sais pas encore » ; elle rendrait le fichier illisible par
  0.27.0 et dédoublerait la source de vérité (arbitrage 7).

## 6. Vocabulaire

### 6.1 Règles de rédaction (parcours, aides et phrases du résultat)

1. Phrases courtes, à la deuxième personne (« vous ») : une idée par phrase ; la question elle-même en 20 mots au plus, les choix et exemples affichés en dessous ; toute ligne des tableaux
   du § 3 qui pose plus d'une question, ou dépasse cette limite, résume plusieurs questions : à l'écran, chacune est découpée en sous-questions qui respectent cette limite. L'année des revenus n'est jamais
   écrite en dur : elle vient du millésime du foyer.
2. **Pas de sigle seul** : un sigle est toujours précédé de son mot simple (« prélèvement à la source (PAS) », « revenu fiscal de référence ») ; un numéro de case apparaît **en petit, après**
   (« … (case 1AJ) »).
3. **Mot simple d'abord, terme officiel entre parenthèses** : « le montant de vos loyers (recettes) », « la part du prix déduite chaque année (amortissement) ».
4. Aucune référence d'article, de BOFiP ni de cas Vxx dans la question elle-même ; elles vont dans l'aide « En savoir plus » et dans la trace.
5. **Ne jamais déformer la règle pour simplifier** : un mot simple qui changerait le sens est refusé (« revenu fiscal de référence » n'est pas « vos revenus » ; « nombre de parts » n'est pas
   « nombre de personnes » ; « année de naissance » n'est pas « âge » ; « déficit » n'est pas « perte déductible de vos revenus »). En cas de doute, le terme officiel reste, expliqué.
6. Aucun verbe de conseil (« il faut », « vous devriez », « intéressant », « optimiser », « économiser ») : même règle que l'optimiseur (SPEC § 2, D24 : aucun verbe de conseil), avec la liste de mots déjà contrôlée par `tests/ImpotSource.Optimiseur.Tests/LibellesTests.cs`.

### 6.2 Glossaire

- **Source unique** dans Presentation (`Glossaire` : terme officiel, mot simple, définition d'une à trois phrases, source admise : CGI, BOFiP ou brochure pratique IR) ; consultable dans
  la fenêtre d'aide (D45) et par un bouton « ? » à côté de chaque terme ; reprend et complète le lexique du guide LMNP (une seule définition par terme, le guide renvoie au glossaire).
- **Test** : tout texte visible du parcours (questions, aides, phrases du résultat) est analysé ; un terme du glossaire doit y figurer sous la forme « mot simple (terme officiel) » ou être absent ;
  un sigle (deux majuscules ou plus) hors parenthèses est refusé ; une liste de termes techniques connus non encore au glossaire fait échouer le test (« terme technique sans traduction : décote »).
- **Revue** : chaque définition est relue par le verificateur-fiscal (sens exact, source citée) ; le reviewer bloque une définition sans source.

## 7. Résultat expliqué en phrases

- **Ce qu'on peut dire** : décrire le calcul fait, à partir des lignes du résultat et de la trace (aucun calcul nouveau) : « Votre impôt sur les revenus de [année des revenus] (payé en [année d'imposition]) est estimé à 1 234 €.
  Il est calculé sur un revenu imposable de 27 000 €, après la déduction forfaitaire sur les salaires. Votre foyer compte 2,5 parts. Une décote (réduction de l'impôt des foyers aux revenus modestes)
  de 120 € s'applique. Le prélèvement à la source déjà retenu sur vos salaires ou pensions est de 1 100 € : il resterait 134 € à payer. » (exemple fictif ; mots simples à valider au glossaire) Chaque phrase porte la ligne de trace dont elle vient (libellé, montant, référence).
- **Ce qu'on ne dit pas** : aucun conseil ni comparaison orientée (« vous auriez intérêt », « pensez à »), aucune projection, aucune invitation à réclamer ou contester (règle de D48 pour la taxe
  foncière, étendue) ; les variantes restent présentées par l'optimiseur, en termes neutres (« variante », « écart »).
- **Mention légale** : la mention du § 1 accompagne le bloc de phrases (bandeau commun inchangé), avec « ImpotSource simule, il ne conseille pas ».
- **Test** : phrases construites depuis le résultat de chaque golden exprimable ; chaque montant cité égal à la ligne du résultat ; liste des verbes de conseil interdite (§ 6.1, règle 6) ;
  aucun montant formaté hors `Formats` (D27).

## 8. Découpage en jalons (J29 et suivants)

> Ajout du 2026-12-03 (J29) : découpage retenu avec un écart, voir § 12 (acomptes P2 avancés en J29 ; SPEC amendée § 2, § 5 et § 7).

Estimation en journées de travail de la chaîne d'agents (ordre de grandeur des jalons J23c à J27). Découpage écrit pour les recommandations du § 10 ; il change si Broly en retient d'autres.

| Jalon | Contenu | Estimation | Ce que Broly peut tester sous Windows |
|---|---|---|---|
| **J29** | Socle du parcours (types, conditions, tables, tests d'architecture), bascule parcours / vue experte, **IR partie 1** : foyer (F1 à F5), salaires et pensions (R1 à R3), prélèvement à la source (P1) ; glossaire de départ ; amendement de SPEC (§ 5) et adoption de D50 à l'étape 0 | 1,5 jour | Un foyer fictif saisi par questions donne le même résultat que saisi en vue experte ; bascule dans les deux sens ; une case saisie en vue experte (3VG) apparaît en lecture seule dans le parcours |
| **J30** | **IR partie 2** : épargne (R4), locations vide et meublée en cases (L1, M1 à M5), PER, dons, emploi à domicile, garde, scolarité, syndicats, avance, acomptes ; résultat en phrases de l'IR | 1,5 jour | Foyers fictifs avec loyers, dons, garde ; phrases du résultat, chacune rattachée à sa ligne de trace |
| **J31** | **Taxe foncière** : T1 à T6 et S1 à S5 ; phrases du contrôle de l'avis | 1 jour | Les scénarios 2 à 7 de la liste de 0.27.0 rejoués par questions, mêmes totaux |
| **J32** | **Location meublée** : B1 à B10 (« je démarre » et « je repars du comptable ») | 1,5 jour | Les exemples G1 et G4 du guide refaits par questions, mêmes cases 5NA / 5NY |
| **J33** | Foyers types fictifs (un clic, foyer neuf non enregistré) ; glossaire complété ; guide relu | 1 jour | Ouvrir chaque foyer type, lire le résultat expliqué, basculer en vue experte |

Total : environ 6,5 jours. L'import des avis et des bilans en PDF (§ 11) relève d'un cadrage propre ; sa place avant ou après la surcouche est l'arbitrage 9 (recommandation : après).

## 9. Risques

- **Double maintenance** : chaque case nouvelle doit être ajoutée au parcours ou classée « vue experte ». Parade : test qui échoue si une case du catalogue n'est ni dans une table de
  correspondance ni dans la liste des renvois.
- **Divergence entre les vues** : impossible pour le calcul (une seule saisie, un seul moteur) ; possible pour la compréhension (une question qui remplit la mauvaise case). Parade : tests aller,
  retour et couverture du § 4.2 sur les golden ; correspondances sourcées.
- **Simplification fautive** : une formulation qui change la règle (§ 6.1, règle 5). Parade : relecture du verificateur-fiscal ; une question ambiguë reste en vue experte.
- **Glissement vers le conseil** : questions sur des options (R2, R4c, M3) et phrases du résultat. Parade : formulation en faits, liste de verbes interdits testée, mention légale.
- **Accessibilité** : questions apparaissant au fil des réponses (ordre de tabulation, annonce au lecteur d'écran). Parade : ordre fixe, aucune question qui se déplace, nom accessible de chaque
  question, contrôle clavier dans la liste de test sous Windows.
- **Taille de l'écran** : contrainte de 1 000 px de large (D44) ; un panneau à côté de la vue experte (forme (c) du § 10) ne tient pas. Parade : page qui se déroule, panneau de résultat conservé.
- **Taxe foncière** : la surcouche ne peut pas désigner les lignes de l'avis sans source admise (D47 arbitrage 2, D48) ; le gain y est plus faible que pour l'IR.
- **Fausse assurance** : un parcours fluide peut faire croire qu'il couvre tout ; chaque parcours finit par la liste de ce qu'il n'a pas demandé (« Si vous avez aussi … : vue experte »).

## 10. Arbitrages pour Broly

Chaque question est fermée ; 2 à 4 options ; conséquence en une ligne ; une recommandation.

1. **Premier module couvert** :
   (a) Impôt sur le revenu, situations courantes — module ouvert au lancement, le plus utilisé, socle éprouvé sur le cas le plus large ;
   (b) Taxe foncière — le plus petit (socle plus vite livré), mais gain limité par l'absence des intitulés de l'avis ;
   (c) Location meublée — le plus technique, mais un guide pas à pas existe déjà.
   **Recommandation : (a).**
2. **Forme** :
   (a) assistant pas à pas (une question par écran, Précédent / Suivant) — simple à lire, mais on perd de vue l'ensemble et le retour en arrière est lourd ;
   (b) page unique qui se déroule (les questions utiles apparaissent au fil des réponses, panneau de résultat à droite) — vue d'ensemble, recalcul visible, un seul ordre de tabulation ;
   (c) panneau de questions à côté de la vue experte — garde les cases sous les yeux, mais trop large à 1 000 px et laisse visible l'écran qui déroute.
   **Recommandation : (b).**
3. **Vue par défaut au lancement** :
   (a) parcours par questions au lancement, bouton « Vue experte » toujours visible — répond au retour de Broly ; amende SPEC § 5 et D40 (IR reste le module actif) ;
   (b) vue experte au lancement, bouton « Répondre à des questions » — rien ne change pour qui connaît l'outil ;
   (c) choix posé à chaque lancement — un écran de plus à chaque ouverture.
   Aucune préférence mémorisée d'une session à l'autre (comme le module actif, D40). **Recommandation : (a).**
4. **Vocabulaire à deux niveaux et glossaire** :
   (a) deux niveaux dans le parcours seulement, glossaire testé consultable dans la fenêtre d'aide ; vue experte inchangée — fidèle à « vue experte conservée telle quelle » ;
   (b) comme (a), plus un renvoi au glossaire (infobulle) sur les libellés de la vue experte — aide aussi l'expert, mais modifie l'écran actuel ;
   (c) glossaire seul, sans deux niveaux dans les questions — moins de travail, questions moins lisibles.
   **Recommandation : (a)** ; (b) pourra suivre par une décision propre.
5. **Résultat en phrases** :
   (a) oui, dès le premier module couvert (J30 pour l'IR), lignes du résultat seulement, variantes exclues ;
   (b) oui, dans un jalon séparé après les trois parcours ;
   (c) non — le panneau de résultat actuel reste seul.
   **Recommandation : (a).**
6. **Foyers types fictifs** :
   (a) oui, ouverts d'un clic comme foyer neuf non enregistré, tirés des golden et jeux de guide existants (`"FoyerFictif": true`), en J33 ;
   (b) oui, mais décrits dans l'aide seulement (à recopier à la main) ;
   (c) non.
   **Recommandation : (a).**
7. **Enregistrement des réponses** :
   (a) rien de nouveau : réponses déduites des cases, contenus 1 à 3 inchangés ;
   (b) section `"parcours"` dans une nouvelle version de contenu (4) pour les réponses non déductibles — fichier illisible par 0.27.0, deux sources de vérité.
   **Recommandation : (a).**
8. **Étendue du parcours IR** :
   (a) la liste du § 3.1 (situations courantes, renvois nommés) ;
   (b) plus restreinte : famille, salaires, pensions, prélèvement à la source seulement — plus vite livré, plus de renvois ;
   (c) plus large : toutes les cases du catalogue — plus de questions, plus de risque de simplification fautive.
   **Recommandation : (a).**
9. **Ordre des jalons** :
   (a) J29 à J33 à la suite, avant le reste du backlog et avant l'import PDF ;
   (b) J29 et J30 (IR), puis le backlog, puis le reste ;
   (c) l'import PDF des avis avant la surcouche.
   **Recommandation : (a).**

## 11. Décision de principe : import PDF des avis et des bilans (hors de ce cadrage)

- **Pas d'API d'intelligence artificielle ni de service en ligne** pour lire un document : 100 % local, aucune donnée envoyée (confidentialité ; SPEC § 7, « Aucune communication réseau »).
- Lecture prévue : **extraction locale du texte** du PDF et reconnaissance par **libellés repères**, puis **écran de relecture** (rien n'est appliqué sans confirmation), sur le modèle de l'import de
  la déclaration (D32 à D39).
- **OCR local** pour les documents scannés, sous licence compatible (`tools/licences-autorisees.txt`), **plus tard**, par une décision propre.
- **État actuel (J13)** : l'import lit la **couche texte** du PDF (bibliothèque PdfPig, lettres et coordonnées, `ExtracteurPdf`) ; un PDF scanné ou image est refusé (« PDF sans texte »,
  `MotifImport.PdfSansTexte`) ; aucune reconnaissance d'image.

## 12. Arbitrages retenus (ajout du 2026-12-03, J29)

Broly a retenu toutes les recommandations du § 10 (« Ok reco », 2026-12-03) : 1 (a), 2 (b), 3 (a), 4 (a), 5 (a), 6 (a), 7 (a), 8 (a), 9 (a). **D50 est adoptée** (ajout daté sous D50) ; SPEC est
amendée (§ 2, § 5, § 7, ajouts datés J29). La mention « Décision proposée : D50 (en attente de Broly) » de l'en-tête et « Aucun amendement de SPEC dans ce jalon » valent pour J28 seulement.
Précision de J29 : les acomptes (P2) sont avancés de J30 à J29 ; le taux de prélèvement à la source reste une ligne du résultat, sans question.

## 13. Amendement du 2026-12-03 (J31) : corrections du § 3.1 et parcours « Taxe foncière » tel que livré (§ 3.3)

Ajout daté ; le texte des paragraphes précédents n'est pas réécrit.

**§ 3.1 (impôt sur le revenu), deux énoncés devenus faux après V148 (J31).** (1) La liste des situations renvoyées vers la vue experte citait « revenus déjà soumis aux prélèvements sociaux et crédit 2CK (2CG, 2BH, 2DF, 2CK, 2CA) » :
2BH et 2CK ne sont plus renvoyés, ils sont demandés par **R4d** (2BH, « revenus déjà soumis aux prélèvements sociaux ») et **R4e** (2CK, « prélèvement forfaitaire non libératoire déjà versé »), sous la condition R4 = oui ; le renvoi se limite à 2CG, 2DF et 2CA.
(2) La ligne « R4 … — (ouvre R4a à R4c) » du tableau devient « ouvre R4a à R4e ».

**§ 3.3 (taxe foncière), tel que livré en J31 (passe A).** Deux sections. **« Lire votre avis de taxe foncière »** : T1 (avis sous les yeux, état déduit, n'efface jamais), T2 (revenu net cadastral), T3a à T3c (commune : base, taux, cotisation lue),
T4 (intercommunalité) et T4a à T4c, T5 (taxe d'enlèvement des ordures ménagères) avec T5a (taux) et T5b (cotisation lue), T6 (autres lignes) avec T7 à T10 (syndicat de communes, taxe spéciale d'équipement, taxe pour les milieux aquatiques et les
inondations, taxe de la région Île-de-France ; chacune avec base, taux et cotisation lue), puis T11 (comparaison, facultative) avec T11a à T11d (frais de gestion par catégorie) et T11e, T11f (total et montant à payer lus) : l'ordre place les autres
lignes avant les frais parce que les questions de frais dépendent d'elles. **« Votre situation »** (facultative, toujours proposée) : S1 (date de naissance complète, jamais l'âge), S2 (minimum vieillesse ou allocation supplémentaire d'invalidité),
S3 (allocation aux adultes handicapés), S4 (occupation du logement), S5 et S5a (indivision et quote-part), S7a et S7b (revenu fiscal de référence et nombre de parts, avec le texte d'accompagnement du bouton existant de reprise depuis l'IR).
Par rapport à la proposition du § 3.3 : les quatre lignes de la zone « Cas particuliers » et les frais lus ne sont plus renvoyés à la vue experte ; la date de naissance remplace l'année ; l'occupation et l'indivision (quote-part) sont ajoutées ;
S6 (maintien) reste en vue experte. **Restent en vue experte** : base de la taxe des ordures lue sur l'avis, part incitative, cinq premières années, valeur locative cadastrale, maintien d'une exonération perdue (renvoi de fin de parcours, lecture seule
si rempli). Aucune condition d'affichage ne dépend d'un âge, d'un seuil ou d'un montant ; le message « sans votre avis, rien à recalculer » s'affiche quand T1 est « non ». Voir l'ajout du 2026-12-03 (J31) sous D50 (`docs/decisions.md`).

## 14. Amendement du 2026-12-03 (J32) : parcours « Location meublée » tel que livré (passe A)

Ajout daté ; le texte des paragraphes précédents n'est pas réécrit. Le module Location meublée a son parcours, sur le même socle (`ParcoursBase`), complété par un type de question Texte, des groupes répétables, la lecture seule d'un champ et des choix filtrés.

**Huit sections.** **« Vos locations meublées »** : pour chaque personne (vous ; votre conjoint ou partenaire, en couple seulement, lu dans la saisie de l'IR ; les personnes à charge), A1x (régime : aucun, régime simplifié, réel calculé par ImpotSource, réel déjà calculé, déduit des logements et des cases), A2x (cotisations sociales, régime simplifié), A2xc (cotisations sociales, réel déjà calculé), A3x (cotisations sociales, réel calculé par ImpotSource). **« Vos loyers au régime simplifié »** : M1x à M6x (cases 5xI, 5xG, 5xH, puis 5xL, 5xJ, 5xK soumises aux cotisations). **« Votre résultat déjà calculé »** : R1x à R4x (5xA, 5xY, 5xM, 5WE/5XE/5YE). **« Votre location »** (logement affiché) : B1 le nom, **B2 les loyers (deuxième question, jamais « facultatif »)**, B3 la personne, B4 et B5 les dates. **« Ce que vous avez payé pour ce logement »** : C1 à C5 (charges nommées) et C6 (autres charges, groupe répétable). **« Votre bien et ses achats »** : A4 (option des frais, pour tous les logements), I1 (bilan du comptable), I2 à I13c (je démarre : achat, frais, terrain, construction, agencements, mobilier, travaux) ou I20 à I25 (bilan). **« Vos frais sans lien avec un logement »** : A5x, A5xa et groupe. **« Cas particuliers »** : P0 (déduite), P1 (vente), P2 (amortissements mis de côté, groupe répétable), P3 et P3a à P3j (déficits des années passées, dans le module dès qu'il a un logement, sinon dans les cases 5GA à 5GJ).

**Ce qui reste en vue experte** (renvoi de fin de parcours, lecture seule si rempli, jamais effacé par une question) : logement loué aucun jour de l'année, valeur de l'occupation privée, date de sortie d'un élément, comptabilité super simplifiée, plusieurs éléments de construction aux durées différentes, plusieurs ensembles de meubles ou de travaux, revenus de source étrangère (5EY, 5FY, 5GY), colonne mêlant régime simplifié et réel. Aucune condition d'affichage ne dépend d'un âge, d'un seuil ou d'un montant. Le bouton de reprise depuis le module Taxe foncière n'existe pas (voir D50, ajout du 2026-12-03, J32). Résultat en phrases : L1 à L12 (module), M et Rc (régime simplifié, réel déjà calculé), I1 à I6 et états sans calcul (impôt du foyer). Voir l'ajout du 2026-12-03 (J32) sous D50 (`docs/decisions.md`).
