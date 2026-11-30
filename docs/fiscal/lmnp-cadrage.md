# Cadrage du module LMNP (jalon J15) — décision D10

Note de cadrage du 2026-11-29. **Aucun code.** Objet : fournir à Broly les éléments pour trancher D10 (régimes couverts,
saisies, articles applicables, articulation avec le millésime). Millésime visé : **revenus 2025 / imposition 2026**.

> **ImpotSource simule, il ne conseille pas.** Simulation indicative, sans valeur de conseil ; seul l'avis d'imposition fait foi (SPEC § 1).
> Quelle que soit l'option retenue, l'application ne choisit pas un régime à la place du contribuable, ne tient pas de comptabilité
> opposable et ne remplace ni un expert-comptable ni un organisme de gestion agréé.

## 1. Demande

Broly demande un module LMNP qui fasse « le travail d'un expert-comptable ». Il couvre les cases de location meublée non
professionnelle de la 2042 C PRO, déficits compris. Sa déclaration revenus 2025 contenait les codes **5NA, 5NM, 5NY, 5WE, 5GH et 5GI**,
que l'import (D32) ne reconnaît pas.

## 2. Règles vérifiées (verificateur-fiscal, 2026-11-29)

Sources lues :
- Légifrance, par extraits : relecture visuelle des citations conseillée avant de figer un paramètre ;
- brochure pratique IR 2026, chapitre « Revenus et plus-values des professions non salariées », p. 161-182 (U1) ;
- formulaire 2042 C PRO 2026, n° 11222*28 (U2) ;
- nouveautés de la brochure, p. 45 (U3) ;
- page de saisie du simulateur officiel (U4), **lue sans soumission**.

Le **BOFiP était inaccessible** (HTTP 403) : aucune règle n'est sourcée par le BOFiP.

- U1 : https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/11-revenus_non_salaries_161a182.pdf
- U2 : https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/2042-CPRO.pdf
- U3 : https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/nouveautes.pdf
- U4 : https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm

Les valeurs ci-dessous sont des **fiches de cadrage**. Elles n'entrent pas au CHANGELOG fiscal tant qu'aucun code ne les utilise.

### 2.1 Micro-BIC meublé (CGI art. 50-0, 1)

| Catégorie | Seuil de recettes | Abattement | Cases D1 / D2 / PAC |
|---|---|---|---|
| Meublé de longue durée (« autres locations meublées ») | 77 700 € | 50 % | 5NI / 5OI / 5PI |
| Meublé de tourisme classé et chambres d'hôtes | 77 700 € | 50 % | 5NG / 5OG / 5PG |
| Meublé de tourisme non classé | 15 000 € | 30 % | 5NH / 5OH / 5PH |

- **Abattement minimal de 305 €.** Résultat nul si les recettes sont inférieures ou égales à 305 € (brochure p. 169).
- **Références et date de vérification :**
  - CGI art. 50-0, 1 (1°, 1° bis, 2°), LEGIARTI000051219252, version du 2025-02-16, modifiée par la loi n° 2025-127 art. 110 ;
  - CGI art. 1414 bis I 1° et 2° ;
  - loi n° 2024-1039 du 19 novembre 2024, art. 7 ;
  - brochure p. 168-174 ;
  - vérifié le 2026-11-29.
- **Date d'effet :** loi 2024-1039 art. 7 II, « revenus perçus à compter du 1er janvier 2025 ». Les revenus 2024 restent régis par l'art. 50-0
  dans sa rédaction antérieure à la LF 2024 (art. 7 III). Le texte lu ne prévoit aucune option.
- **Appréciation des seuils :** recettes de N-1 ou de N-2, ajustées au prorata du temps d'exploitation. On ne sort du micro qu'après deux
  années consécutives de dépassement (brochure p. 168 et 174).
- **Les mêmes catégories existent pour les recettes soumises aux cotisations sociales :** 5NJ / 5NK / 5NL (et colonnes D2 et PAC). Ces
  recettes sont exclues des prélèvements sociaux de la DGFiP.
- **Hors millésime 2025 :** le décret n° 2026-562 (seuils de 83 600 € et 203 100 €, en vigueur au 2026-07-01) ne s'applique pas aux revenus 2025.

### 2.2 Régime réel (CGI art. 39 C II, art. 156 I 1° ter)

- **Limitation de l'amortissement (art. 39 C II.2, LEGIARTI000029355753, vérifié le 2026-11-29) :** l'amortissement n'est admis que dans
  la limite du loyer diminué des autres charges. Il ne peut donc ni créer ni augmenter un déficit.
- **Report (II.3) :** l'amortissement non déduit se reporte sur les exercices suivants, dans les mêmes limites et **sans limite de durée**.
- **Déficits LMNP (art. 156 I 1° ter, LEGIARTI000051765216, vérifié le 2026-11-29) :** ils s'imputent **exclusivement** sur les revenus de
  location meublée non professionnelle des **dix** années suivantes. Ils ne s'imputent ni sur le revenu global ni sur les autres BIC non
  professionnels (brochure p. 174).
- **Autres BIC non professionnels (1° bis) :** même nature d'activité, six ans (5RN à 5RW). Cette série est distincte.
- **Non vérifié :**
  - le principe « recettes − charges » relu dans un texte ;
  - le caractère non amortissable du terrain ;
  - les durées d'amortissement ;
  - aucun cas chiffré officiel trouvé.

### 2.3 Plus-value de cession (CGI art. 150 VB III, LF 2025 art. 84)

- **Règle :** le prix d'acquisition est minoré des amortissements admis en déduction au titre de l'art. 39 C. Vérifié le 2026-11-29
  (LEGIARTI000051202577).
- **Date d'effet :** cessions réalisées à compter du lendemain de la promulgation de la loi n° 2025-127 du 14 février 2025, soit le
  **2025-02-15**. Ce jour est déduit et reste à confirmer.
- **Exceptions :**
  - résidences étudiantes et seniors (CCH L. 631-12 et L. 631-13) ;
  - établissements et services médico-sociaux (CASF L. 312-1 I 6° et 7°) ;
  - soins de longue durée (CSP L. 6143-5).
- **Hors de la 2042 C PRO :** la plus-value privée relève du régime des particuliers (brochure p. 174) et se déclare à part. Elle reste hors
  du calcul IR du module dans toutes les options.

### 2.4 Frontière LMNP / LMP (CGI art. 155 IV 2)

- **Le loueur est professionnel si deux conditions sont réunies :**
  1. les recettes de location meublée du foyer **excèdent 23 000 €** ;
  2. elles **excèdent** les revenus d'activité du foyer.
- **Revenus d'activité retenus pour la comparaison :**
  - traitements et salaires, pensions et rentes viagères comprises (brochure p. 170 et 173) ;
  - rémunérations de l'art. 62 ;
  - BIC hors location meublée ;
  - BA ;
  - BNC.
- **Revenus exclus de la comparaison :** revenus fonciers, revenus de capitaux mobiliers et plus-values.
- **Prorata :** les recettes sont ramenées à douze mois l'année du début ou de la cessation.
- **Références :** LEGIARTI000041468265 ; vérifié le 2026-11-29.
- **Conséquences si LMP :**
  - autres cases : 5KC à 5MC, 5KF à 5MF et 5KP ;
  - déficit imputable sur le revenu global ;
  - plus-values professionnelles (art. 151 septies).
- **Le LMP reste hors du module.** Celui-ci signale seulement que les deux conditions semblent réunies.

### 2.5 Prélèvements sociaux

- **Taux : 18,6 %**, soit CSG 10,6 % (CSS L136-6 I f et L136-8 I 2°, LFSS 2026 art. 12, imposition des revenus 2025) + CRDS 0,5 % +
  prélèvement de solidarité 7,5 % (CGI art. 235 III).
- **CSG déductible :** 6,8 points (CGI art. 154 quinquies II).
- **Concordance avec le moteur :** taux identiques à ceux déjà codés pour les revenus du patrimoine (D18). Les revenus fonciers restent à
  17,2 %.
- **Exclusions :** les montants soumis aux cotisations sociales (5NJ à 5PL, 5NM à 5PM, 5WE à 5YE) sont exclus des prélèvements sociaux de la
  DGFiP.
- **Non vérifié :**
  - l'assiette en micro (après abattement ?) ;
  - l'effet d'un déficit et des déficits antérieurs sur l'assiette.

### 2.6 Cases de la 2042 C PRO 2026 (rubrique « Revenus des locations meublées non professionnelles »)

| Libellé officiel (abrégé) | D1 | D2 | PAC | Régime / nature |
|---|---|---|---|---|
| Durée de l'exercice si moins de 12 mois | 5CD | 5DD | 5FD | réel, information |
| Cession ou cessation en 2025 | 5CF | 5CI | 5CM | case à cocher |
| Chambres d'hôtes et meublés de tourisme classés | 5NG | 5OG | 5PG | micro, recettes |
| Meublés de tourisme non classés | 5NH | 5OH | 5PH | micro, recettes |
| Autres locations meublées | 5NI | 5OI | 5PI | micro, recettes |
| Idem, soumises aux cotisations sociales (3 lignes) | 5NJ, 5NK, 5NL | 5OJ, 5OK, 5OL | 5PJ, 5PK, 5PL | micro, hors PS DGFiP |
| Revenus imposables, cas général | **5NA** | 5OA | 5PA | réel, bénéfice |
| Source étrangère, crédit d'impôt égal à l'impôt français | 5EY | 5FY | 5GY | réel, bénéfice |
| Revenus soumis aux cotisations des organismes sociaux | **5NM** | 5OM | 5PM | réel, bénéfice hors PS DGFiP |
| Déficits, cas général | **5NY** | 5OY | 5PY | réel, déficit 2025 |
| Déficits relevant des organismes sociaux | **5WE** | 5XE | 5YE | réel, déficit 2025 |
| Déficits antérieurs non encore déduits : 5GA (2015) … **5GH** (2022), **5GI** (2023), 5GJ (2024) | foyer | | | report |

- **Codes absents :** 5ND et 5NZ ne figurent ni sur la 2042 C PRO 2026 ni sur le simulateur. Ils ne seront pas codés.
- **5NB** n'est pas une case LMNP : elle relève des BIC non professionnels autres que LMNP (régimes zonés).
- **5GY** est la case PAC « source étrangère » ; elle n'appartient pas à la série des déficits.

### 2.7 Simulateur officiel 2026

La page de saisie (U4) propose **toutes les cases du § 2.6** : micro 5NG à 5PL, réel 5NA à 5YE, déficits antérieurs 5GA à 5GJ. Les libellés
rappellent les seuils et les abattements.

Le simulateur ne propose **aucune saisie de recettes, de charges ou d'amortissements au réel** : il part du bénéfice ou du déficit déjà
déterminé.

Son comportement n'a pas été observé (WebFetch ne peut pas soumettre de formulaire) : abattement minimal, seuils, imputation de 5GA à 5GJ et
prélèvements sociaux à 18,6 % sont à vérifier en saisie manuelle.

### 2.8 Ce qui a changé pour les revenus 2025

1. **Micro-BIC meublé** (loi 2024-1039, revenus perçus à compter du 2025-01-01) :
   - meublé de tourisme non classé : 15 000 € et 30 % ;
   - meublé classé et chambres d'hôtes : 77 700 € et 50 % (auparavant 71 %) ;
   - longue durée : 77 700 € et 50 %.
2. **Formulaire :** nouvelles lignes micro par catégorie (5NG / 5NH / 5NI et 5NJ / 5NK / 5NL).
3. **Plus-value privée** (LF 2025 art. 84) : réintégration des amortissements pour les cessions à compter du 2025-02-15, avec les exceptions
   du § 2.3.
4. **Prélèvements sociaux** (LFSS 2026) : 18,6 % au lieu de 17,2 %, déjà pris en compte par le moteur.
5. **Inchangés :** art. 39 C II, art. 156 I 1° ter (sur le fond) et seuil LMP de 23 000 €.

## 3. Options pour D10

Points communs à toutes les options :
- **Moteur :** une catégorie « BIC location meublée non professionnelle » entre dans Core. Elle alimente le revenu global, le RFR, les
  prélèvements sociaux et le taux de PAS.
- **Saisie :** le module LMNP de la coquille (D40) devient « disponible » et écrit sa section `"lmnp"` dans le fichier (contenu version 2).
- **Import :** l'import PDF (D32) reconnaît les cases du § 2.6.
- **Architecture :** D40 interdit qu'un module dépende de l'IR. Le module LMNP doit donc alimenter le foyer par un contrat neutre, à décider
  au premier jalon.
- **Millésime :** le millésime 2025 n'est pas publié (SPEC § 2). Il peut recevoir ces cases sans correction de millésime figé.
- **Cas non sourcés :** chaque cas sans exemple officiel est inscrit en Vxx dans `docs/fiscal/a-verifier-simulateur.md` au moment où il est
  codé (à partir de V97).

### Option A — Cases micro-BIC et réel saisies, déficits reportés

**Périmètre**
- Saisie des cases 5NG à 5PL (recettes micro par catégorie) avec :
  - abattement de 50 % ou 30 % et minimum de 305 € ;
  - contrôle des seuils de 77 700 € et 15 000 €, signalé sans bascule automatique (la sortie dépend de N-1 et N-2).
- Saisie du **résultat déjà déterminé au réel** : 5NA / 5OA / 5PA, 5NM / 5OM / 5PM, 5NY / 5OY / 5PY, 5WE / 5XE / 5YE, 5EY / 5FY / 5GY.
  C'est le même principe que la 2044 en v1 (D3).
- **Déficits antérieurs 5GA à 5GJ :** imputation limitée au bénéfice LMNP de l'année, solde reporté et déficits de plus de dix ans perdus.
  L'état des reports restants est affiché.
- **Prélèvements sociaux :** 18,6 % hors cases soumises aux cotisations ; CSG déductible pour l'année suivante.
- **Indicateur LMP :** signalement « conditions de l'art. 155 IV 2 apparemment réunies : hors périmètre ».
- **Import :** reconnaissance des cases.
- **Optimiseur :** levier micro / réel, si les deux saisies sont fournies, sur le modèle du levier foncier de D24.

**Charge :** **1 jalon** (J15 : moteur, module, import), plus une campagne de saisies au simulateur sur environ 15 à 20 foyers fictifs.

**Risques de divergence avec le simulateur :** faibles. Chaque case saisie existe à l'identique au simulateur, et tout le calcul y est
vérifiable. Points à lever par Vxx :
- ordre d'imputation de 5GA à 5GJ ;
- assiette des prélèvements sociaux en micro et en cas de déficit ;
- arrondis ;
- effet sur le taux de PAS.

**Hors périmètre :** calcul du résultat réel, amortissements, LMP, plus-values, liasse, acomptes BIC du PAS (D21).

### Option B — A, plus calcul du résultat au réel

**Périmètre**
- Tout A.
- Saisie par bien : recettes, charges déductibles (intérêts, assurances, taxe foncière, frais de gestion, entretien…) et **tableau
  d'amortissements par composant** (valeur, date de mise en service, durée).
- Limitation de l'art. 39 C II et **stock des amortissements différés** reporté d'année en année.
- Le bénéfice ou le déficit calculé alimente 5NA / 5NY.
- Comparaison indicative micro / réel.
- Le fichier conserve l'historique pluriannuel : tableaux, reports, déficits.

**Charge :** **3 jalons**, plus la campagne :
1. A ;
2. résultat réel et art. 39 C II ;
3. pluriannualité, report et reprise du fichier N-1.

**Risques de divergence :**
- **Le simulateur ne calcule pas le résultat réel.** La partie propre à B n'a donc aucun golden officiel. Seule la chaîne résultat → impôt
  reste vérifiable.
- **Règles non sourcées à ce jour** (BOFiP en 403) :
  - terrain non amortissable ;
  - ventilation par composants et durées d'usage, qui relèvent de la pratique comptable et non d'un barème légal ;
  - charges déductibles, frais d'acquisition, régime de TVA ;
  - immobilisations de faible valeur.
- Un écart à ce niveau ne serait détecté ni par les tests ni par le simulateur. Le risque est un **montant faux déclaré tel quel**.
- **Proximité du conseil :** proposer des durées ou une ventilation revient à tenir une comptabilité, ce qui contredit SPEC § 10.

**Hors périmètre :** liasse 2031 / 2033, LMP, plus-value privée (sauf affichage informatif des amortissements à réintégrer), TVA,
comptabilité d'engagement complète.

### Option C — B, plus aide à la liasse 2031 / 2033 (sans télétransmission)

**Périmètre**
- Tout B.
- Préparation des tableaux 2033-A à 2033-G (bilan, compte de résultat, immobilisations, amortissements, provisions, déficits) et de la 2031,
  en fiche de report case par case.

**Charge :** **5 à 6 jalons au moins** :
- vérification des formulaires 2031 et 2033 du millésime ;
- bilan simplifié avec équilibre actif / passif, qui exige une comptabilité complète (trésorerie, capitaux, emprunts) ;
- reprise des soldes N-1.

**Risques :**
- les liasses changent chaque année ;
- **aucune référence officielle n'est calculable** : pas de simulateur pour la liasse ;
- la liasse BIC se dépose en principe par voie dématérialisée (EDI), donc sans l'application. Le dépôt resterait à faire par un autre moyen,
  le plus souvent via un professionnel ;
- c'est du travail d'expert-comptable au sens propre, hors de l'objet du produit (SPEC § 1 et § 2 : simulateur de l'IR) ;
- le risque de responsabilité est maximal.

**Hors périmètre :** télétransmission, LMP, comptabilité générale, TVA.

## 4. Recommandation

**Option A pour J15.**

1. **Vérifiable de bout en bout :** chaque case saisie existe au simulateur officiel. La règle « toute divergence est un bug bloquant » reste
   tenable, ce qui n'est plus le cas pour la partie réelle de B et C.
2. **Utile tout de suite :** elle couvre exactement les codes non reconnus de la déclaration revenus 2025 de Broly (5NA, 5NM, 5NY, 5WE, 5GH,
   5GI). Le résultat réel vient de sa propre liasse ou de son comptable, comme le résultat 2044 en v1.
3. **Cohérente avec le produit :** l'application simule et ne conseille pas. Calculer un amortissement ou une liasse, c'est tenir une
   comptabilité, et les règles nécessaires ne sont pas sourçables aujourd'hui (BOFiP inaccessible, durées d'usage hors barème légal).
4. **Charge maîtrisée :** un jalon contre trois ou six.

**B reste ouverte** pour une décision ultérieure, une fois A vérifiée au simulateur et le BOFiP lisible (BOI-BIC-AMT, BOI-BIC-CHAMP-40-20).
Elle n'aurait alors qu'un statut de calcul indicatif, sans golden officiel sur le résultat.

**C est déconseillée** dans le périmètre d'ImpotSource.

Option A ne fait pas « le travail d'un expert-comptable » : elle part du résultat qu'il a déterminé. Le choix entre A, B et C revient à Broly.

## 5. Points non vérifiables à ce jour

1. Plafond micro-BIC apprécié par personne ou par foyer.
2. Ordre d'imputation des déficits 5GA à 5GJ (les plus anciens d'abord ?) et imputation entre membres du foyer.
3. Assiette des prélèvements sociaux en micro (après abattement ?) et effet d'un déficit ou des déficits antérieurs sur cette assiette.
4. Comportement du simulateur : abattement minimal de 305 €, contrôle des seuils, 5GA à 5GJ, prélèvements sociaux. À observer en saisie manuelle.
5. Tout le contenu BOFiP : tolérances, terrain non amortissable, composants, durées, charges déductibles.
6. Cas chiffrés officiels : abattement micro-BIC meublé et limitation de l'art. 39 C II. Aucun trouvé.
7. Plus-value (art. 150 VB III) : jour exact d'effet, sort des amortissements antérieurs à 2025 et des loueurs au micro.
8. Dérogation pour les non-résidents de l'art. 155 IV (LF 2026 art. 53) : applicabilité aux revenus 2025.
9. Effet des revenus LMNP sur le taux de PAS du foyer (art. 204 H) dans le simulateur.
10. Année de revenus visée par le décret n° 2026-562 : sans effet sur le millésime 2025.

## 6. Étape 2 (D41) : données d'entrée minimales du module « Location meublée »

Ajout du 2026-11-29, après l'arbitrage de Broly (D41). Liste minimale, par bien et par exercice, à préciser au jalon qui l'ouvrira ; **aucune donnée réelle** dans le dépôt (exemples sur
foyers fictifs, cerfa vierges officiels 2031 et 2033 comme référence).

1. **Identification** : déclarant concerné (1, 2 ou personne à charge) ; catégorie (longue durée, tourisme classé ou chambres d'hôtes, tourisme non classé) ; recettes soumises ou non
   aux cotisations sociales ; dates de début et, le cas échéant, de fin d'activité (prorata, case 5CD) ; cession ou cessation (5CF).
2. **Recettes** de l'exercice : loyers et charges refacturées encaissés (ou acquis, selon la comptabilité retenue).
3. **Charges** déductibles par nature : intérêts d'emprunt, assurance emprunteur et habitation, taxe foncière, cotisation foncière des entreprises, charges de copropriété non
   récupérables, frais de gestion et de comptabilité, entretien et réparations, frais d'acquisition passés en charges, autres.
4. **Immobilisations** : prix d'acquisition, frais d'acquisition, part du terrain (non amortissable), ventilation par composant (valeur, date de mise en service, durée d'amortissement),
   mobilier et travaux immobilisés.
5. **Emprunt** : capital emprunté, date, taux, durée ; tableau d'amortissement (intérêts et capital de l'exercice).
6. **Reports** : amortissements différés (art. 39 C II, sans limite de durée), déficits LMNP antérieurs par année d'origine (10 ans, 5GA à 5GJ), stock N-1 repris du fichier de l'exercice
   précédent.
7. **Sorties** : résultat (bénéfice 5NA / 5NM ou déficit 5NY / 5WE), reports mis à jour, et à terme les tableaux 2033-A à 2033-G et la 2031 en fiche de report case par case ; valeurs
   **reprises par le module IR**.

## 7. Points du § 5 tranchés au simulateur (2026-11-29, D42)

Points 1 à 4 du § 5 : tranchés par soumission de foyers fictifs (golden `simulateur-j15-L01` à `L24`), voir D42 (R1 à R4). Ordre d'imputation entre millésimes : non discriminant au simulateur
(V97). Comparaison LMP : V98. Point 9 (taux de PAS) : le résultat LMNP entre dans le taux de foyer (L19). Correction : au § 2.5, lire « CGI art. 235 ter, III ».
