# CHANGELOG fiscal — ImpotSource

Journal de toutes les règles et de tous les paramètres fiscaux ajoutés ou modifiés dans le moteur.
Une entrée par paramètre ou par règle ; ajout en tête de liste ; aucune entrée n'est réécrite.
Seules sources admises : CGI (Légifrance), lois de finances (JO), BOFiP-Impôts, brochure pratique IR,
simulateur officiel impots.gouv.fr.

## Format d'une entrée

```
### AAAA-MM-JJ — <Jalon> — <Paramètre ou règle>
- Valeur : <valeur>
- Millésime : revenus <N> / imposition <N+1>
- Référence : CGI art. <…> | BOFiP <BOI-…> ; loi de finances <…>
- Vérifié le : <AAAA-MM-JJ> par verificateur-fiscal — URL officielle : <…>
- Test : <projet/classe/méthode> ; golden : <fichier> (le cas échéant)
- Nature : ajout | correction (référence docs/decisions.md obligatoire pour un millésime publié)
```

## Entrées

### 2026-11-28 — J4 — Correction : frais réels (1AK) retenus seulement s'ils dépassent la déduction forfaitaire (V55)
- Valeur : déduction retenue par personne = max(déduction forfaitaire de 10 % après minimum 509 et plafond 14 555 ; frais réels saisis) ; à égalité ou si les frais sont inférieurs (y compris 1AK à 0), la déduction forfaitaire est conservée ; frais réels retenus : ni plafonnés ni limités aux salaires. Cas V55 : célibataire, 1AJ 50 000, 1AK 4 000 : revenu net imposable 45 000 (l'ancien moteur donnait 46 000) ; contrôle V55b, 1AK 8 000 : 42 000. V02, V03, V05, V06, V07 rejoués avec 1AK (99 000 / 99 000 / 59 400 / 59 400 / 39 600)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 83 3° (aucune base textuelle trouvée pour la règle de comparaison) ; simulateur officiel https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28 (cas V55, V55b)
- Vérifié le : 2026-11-28 (simulateur officiel)
- Test : ImpotSource.Core.Tests/FraisReelsV55Tests, DeductionSalairesTests (cas NON_SOURCE : comparaison avec le forfait après minimum et plafond, par personne) ; golden : simulateur-verdicts-V55-frais-reels-inferieurs-au-forfait.json, simulateur-verdicts-V55b-frais-reels-superieurs-au-forfait.json ; la trace explique le choix retenu
- Nature : correction tracée sur le millésime 2025 (décision D19 dans docs/decisions.md) ; corrige D17 A3 (« 1AK à 0 = frais réels nuls ») ; aucun golden existant modifié

### 2026-11-28 — J3 — Correction : décote arrondie à l'euro avant soustraction (V08)
- Valeur : décote d = arrondi(min(max(0 ; forfait − 45,25 % × I) ; I)), 0,50 compté pour 1 (MidpointRounding.AwayFromZero) ; impôt après décote = I − d arrondie (au lieu d'un seul arrondi de I − d). Cas V08 : célibataire, 1AJ 22 990, revenu net imposable 20 691, droits simples 1 000, décote 445 (444,50 arrondie), impôt 555 (l'ancienne lecture donnait 556). Cas non sourcés (V56) : I = 1 400 seul → 1 136, I = 1 800 seul → 1 717, couple I = 1 400 → 550, I = 1 800 → 1 131
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 197 I-4 a ; arrondi CGI art. 1657, 1 al. 4 (appui textuel partiel : arrondi étendu aux réductions) ; simulateur officiel https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28 (cas V08)
- Vérifié le : 2026-11-28 (simulateur officiel)
- Test : ImpotSource.Core.Tests/DecoteTests (V08 + cas NON_SOURCE), GoldenSimulateurVerdictsTests ; golden : simulateur-verdicts-V08-decote-arrondie.json ; les golden decote-* (figés, non modifiés) portent la décote brute de la brochure : GoldenDecoteTests compare la décote arrondie
- Nature : correction tracée sur le millésime 2025 (décision D19 dans docs/decisions.md) ; corrige la lecture NON SOURCÉE « un seul arrondi » de J3 ; aucun impôt de golden existant modifié

### 2026-11-28 — J5 — Correction : lectures de J5 confirmées ou corrigées par le simulateur (V46 à V53b)
- Valeur : abattement de 40 % sur 2DC + 2FU (arrondi, réintégré au RFR et retiré de R pour la CDHR) ; CSG déductible = arrondi(6,8 % × (2BH + 2DF)) avec l'option 2OP seulement (aucune sans option) ; 3SG supérieur à 3VG refusé à la construction ; frais 2CA plafonnés au revenu restant (pas de déficit) et ignorés sans option ; RCM et plus-values en un seul groupe CSG-CRDS 11,10 % (confirmé) ; PFU des RCM et des plus-values additionnés avant un seul arrondi (V54 : 1003 + 1003 donne 257, des arrondis séparés donneraient 256) ; PER réintégré au RFR = déduction PER effective après limitation au revenu brut global, la CSG déductible (6DE + calculée) étant imputée en premier, puis les pensions alimentaires (NON SOURCÉ), puis le PER
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 158 3 2°, 154 quinquies II, 163 quatervicies, 1417 IV 1° ; simulateur officiel https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/, consulté le 2026-11-28 (décision D18) : cas V46, V47, V47b, V48, V49a, V49b, V50, V51, V52, V52b, V53, V53b, V54
- Vérifié le : 2026-11-28 (simulateur officiel)
- Test : ImpotSource.Core.Tests/CategoriesCalculTests, ModeleCategoriesTests, RevenuImposableCategoriesTests, PrelevementsPfuRfrTests ; golden : simulateur-j5-V46 à V54 (13 fichiers, V48 en rejet)
- Nature : correction (référence docs/decisions.md D18 ; corrige deux lectures NON SOURCÉES de l'entrée J5 du même jour, jamais publiée)

### 2026-11-28 — J5 — Règle : ImpotFoyer.Calculer (résultat global du foyer) et intégration au revenu imposable
- Valeur : RevenuImposable.Calculer(foyer, paramètres, catégories) : revenu brut global = salaires nets + pensions nettes + RCM et plus-values au barème + revenu foncier net ; CSG déductible calculée ajoutée aux charges ; ImpotFoyer.Calculer : barème, PFU, CEHR, CDHR, crédit 2CK, impôt net, RFR, PS, trace concaténée ; golden J1 à J4 inchangés
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 156, 193 ; brochure pratique IR 2026 BR-CALC p. 379-382 ; simulateur officiel https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/, consulté le 2026-11-28 (décision D18) : 27 cas V25 à V45
- Vérifié le : 2026-11-28 (simulateur officiel pour les golden ; fiche J5 du verificateur-fiscal pour les paramètres)
- Test : ImpotSource.Core.Tests/RevenuImposableCategoriesTests, ImpotFoyerTests, GoldenSimulateurCategoriesTests ; golden : simulateur-j5-*.json (27 fichiers)
- Nature : ajout

### 2026-11-28 — J5 — Règle : crédit d'impôt 2CK et impôt net
- Valeur : impôt avant crédits = impôt barème après décote + PFU + CEHR + CDHR ; le crédit 2CK (prélèvement forfaitaire non libératoire déjà acquitté) est imputé et restituable : impôt net = impôt avant crédits − 2CK, négatif = restitution
- Millésime : revenus 2025 / imposition 2026
- Référence : brochure pratique IR 2026 p. 121, 125 ; simulateur officiel https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/, consulté le 2026-11-28 (décision D18) : cas V25, V32a, V32b, V39b, V40a
- Vérifié le : 2026-11-28 (simulateur officiel pour les golden ; fiche J5 du verificateur-fiscal pour les paramètres)
- Test : ImpotSource.Core.Tests/ImpotFoyerTests ; golden : simulateur-j5-V25, V32a, V32b, V39b, V40a
- Nature : ajout

### 2026-11-28 — J5 — Correction : arrondi de A avant la différence A − B (CDHR)
- Valeur : A (impôt minimum après décote CDHR) est arrondi à l'euro AVANT A − B ; B est composé de montants entiers (PFU et CEHR arrondis) ; effet : tests J3 NON_SOURCE à valeur non entière de B ou de A modifiés (MontantA à 330 001 : 66 000 et non 66 000,20 ; cas R = 250 001 avec prélèvements libératoires fractionnaires remplacé) ; aucun golden modifié
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 224 II à V ; simulateur officiel https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/, consulté le 2026-11-28 (décision D18) : cas V41a (A 49 506 = 49 505,775 arrondi), V41b (66 223, B 46 317, CDHR 19 906) ; correction d'une lecture NON SOURCÉE de J3 (D15)
- Vérifié le : 2026-11-28 (simulateur officiel pour les golden ; fiche J5 du verificateur-fiscal pour les paramètres)
- Test : ImpotSource.Core.Tests/CdhrTests (…avant_la_difference), CdhrJ5Tests ; golden : simulateur-j5-V41a, V41b
- Nature : correction (référence docs/decisions.md D18 ; amende D15)

### 2026-11-28 — J5 — Règle : CEHR et CDHR branchées sur le RFR calculé (ou fourni)
- Valeur : assiette de la CEHR = RFR arrondi ; CDHR : R = RFR − abattement de 40 % ; B = impôt barème après décote + PFU + CEHR de droit commun (arrondie) + 1 500 € par personne à charge (enfants à charge exclusive et en résidence alternée) + 12 500 € en imposition commune, avant le crédit 2CK ; le RFR peut être fourni en entrée
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 223 sexies I-1, 224 II 1° et III ; simulateur officiel https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/, consulté le 2026-11-28 (décision D18) : cas V38, V39a, V39b, V40a à V40c, V41a, V41b
- Vérifié le : 2026-11-28 (simulateur officiel pour les golden ; fiche J5 du verificateur-fiscal pour les paramètres)
- Test : ImpotSource.Core.Tests/ImpotFoyerTests, CdhrJ5Tests ; golden : simulateur-j5-V38, V39a, V39b, V40a, V40b, V40c, V41a, V41b
- Nature : ajout

### 2026-11-28 — J5 — Règle : revenu fiscal de référence (RFR)
- Valeur : RNI + revenus et gains au PFU bruts (RCM, 3VG) + abattement de 40 % + 3SG (option 2OP) + déduction PER ; CSG déductible, déficit foncier et autres charges non réintégrés ; prélèvements libératoires hors périmètre
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 1417 IV 1° ; brochure pratique IR 2026 p. 382 ; simulateur officiel https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/, consulté le 2026-11-28 (décision D18) : cas V25, V26, V28, V33, V44, V45
- Vérifié le : 2026-11-28 (simulateur officiel pour les golden ; fiche J5 du verificateur-fiscal pour les paramètres)
- Test : ImpotSource.Core.Tests/PrelevementsPfuRfrTests (Rfr_*) ; golden : simulateur-j5-V25, V26, V28, V33, V44, V45
- Nature : ajout

### 2026-11-28 — J5 — Règle : prélèvements sociaux sur les revenus du patrimoine
- Valeur : bases : RCM = (2DC + 2FU + 2TS + 2TR) − 2BH − 2CG − 2DF ; plus-values = 3VG avant abattement ; foncier = revenu foncier net positif ; CSG-CRDS 11,10 % (RCM et plus-values réunis) et 9,70 % (foncier) arrondies chacune à l'euro ; solidarité 7,5 % sur la base cumulée, arrondie ; aucun seuil de 61 € (V43 : 56)
- Millésime : revenus 2025 / imposition 2026
- Référence : CSS art. L136-8 ; CGI art. 1600-0 G, 235 ter ; brochure pratique IR 2026 p. 124, 137 ; simulateur officiel https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/, consulté le 2026-11-28 (décision D18) : cas V27, V29, V31, V35, V42, V43, V45
- Vérifié le : 2026-11-28 (simulateur officiel pour les golden ; fiche J5 du verificateur-fiscal pour les paramètres)
- Test : ImpotSource.Core.Tests/PrelevementsPfuRfrTests (Ps_*) ; golden : simulateur-j5-V27, V29, V31, V35, V42, V43, V45
- Nature : ajout

### 2026-11-28 — J5 — Règle : revenus fonciers (micro-foncier et régime réel)
- Valeur : micro : 4BE − arrondi(30 % × 4BE) (0,50 → 1 : V42) ; 4BE > 15 000 refusé (exception) ; micro et réel (4BA, 4BB, 4BC) non cumulables (exception, brochure p. 158) ; réel : max(0 ; 4BA − 4BD) − 4BC, 4BC ≤ 21 400 (exception au-delà), 4BD sans effet l'année d'un 4BC et en micro, 4BB sans effet sur l'impôt 2025 ; déficit 4BC imputé sur le revenu global (plancher du revenu brut global à 0)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 32 1, 156 I 3° ; brochure pratique IR 2026 p. 157-158, 349, 363, 379 ; simulateur officiel https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/, consulté le 2026-11-28 (décision D18) : cas V29, V30, V31, V37, V42
- Vérifié le : 2026-11-28 (simulateur officiel pour les golden ; fiche J5 du verificateur-fiscal pour les paramètres)
- Test : ImpotSource.Core.Tests/CategoriesCalculTests (Foncier_*), ModeleCategoriesTests ; golden : simulateur-j5-V29, V30, V31, V37, V42
- Nature : ajout

### 2026-11-28 — J5 — Règle : CSG déductible calculée sur les RCM
- Valeur : arrondi(6,8 % × 2BH) avec l'option 2OP, + 6,8 % × 2DF sans condition d'option (2DF non testé au simulateur, NON SOURCÉ), arrondie à l'euro (0,50 compté pour 1 : V44, 688,50 → 689) ; ajoutée aux charges avec la case 6DE saisie ; non réintégrée au RFR
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 154 quinquies II ; brochure pratique IR 2026 p. 132-133, 380 ; simulateur officiel https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/, consulté le 2026-11-28 (décision D18) : cas V26, V36, V44, V45
- Vérifié le : 2026-11-28 (simulateur officiel pour les golden ; fiche J5 du verificateur-fiscal pour les paramètres)
- Test : ImpotSource.Core.Tests/CategoriesCalculTests (Rcm_Simulateur_V44…), RevenuImposableCategoriesTests ; golden : simulateur-j5-V26, V44, V45
- Nature : ajout

### 2026-11-28 — J5 — Règle : option globale pour le barème (2OP) pour les RCM et les plus-values
- Valeur : RCM au barème = 2DC + 2FU + 2TS + 2TR − abattement de 40 % (arrondi, sur 2DC seul : lecture NON SOURCÉE pour 2FU, voir D18) − frais 2CA (après l'abattement, plancher 0) ; plus-values au barème = 3VG − 3SG (3SG limité à 3VG) ; 2CA ignoré sans option ; 3SG sans 2OP : saisie refusée (exception) ; PFU nul avec l'option
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 200 A 2, 158 3 2°, 150-0 D 1 ter et 1 quater ; brochure pratique IR 2026 p. 125, 139 ; simulateur officiel https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/, consulté le 2026-11-28 (décision D18) : cas V26, V27-refus, V28, V36, V44, V45
- Vérifié le : 2026-11-28 (simulateur officiel pour les golden ; fiche J5 du verificateur-fiscal pour les paramètres)
- Test : ImpotSource.Core.Tests/CategoriesCalculTests (Rcm_*, PlusValues_*), ModeleCategoriesTests ; golden : simulateur-j5-V26, V27-refus, V28, V36, V44, V45
- Nature : ajout

### 2026-11-28 — J5 — Règle : prélèvement forfaitaire unique (PFU)
- Valeur : 12,8 % × (2DC + 2FU + 2TS + 2TR + 3VG) sans abattement ni frais, sans option 2OP ; un seul arrondi à l'euro (0,50 compté pour 1) ; ajouté à l'impôt, non réduit par la décote ; taux unique pour les RCM et les plus-values (une seule valeur, `tauxPfuImpotRevenu` de rcm.json)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 200 A 1 A 1° et 1 B 1° ; brochure pratique IR 2026 p. 124, 137, 382 ; simulateur officiel https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/, consulté le 2026-11-28 (décision D18) : cas V25, V27, V34 (157,952 arrondi à 158), V42, V43
- Vérifié le : 2026-11-28 (simulateur officiel pour les golden ; fiche J5 du verificateur-fiscal pour les paramètres)
- Test : ImpotSource.Core.Tests/PrelevementsPfuRfrTests (Pfu_*) ; golden : simulateur-j5-V25, V27, V34, V35, V42, V43
- Nature : ajout

### 2026-11-28 — J5 — Paramètre : coefficientReintegrationAbattements
- Valeur : 1
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 1417 IV 1° (LEGIARTI000053544248, loi n° 2026-103 du 2026-02-19 de finances pour 2026, art. 42) : le revenu fiscal de référence est majoré a bis) des abattements des art. 150-0 D 1 ter et 1 quater et 158 3 2° (réintégration totale, coefficient 1) ; les revenus soumis au PFU y figurent car ils sont retenus pour l'établissement de l'impôt sur le revenu ; brochure pratique IR 2026, « Calcul de l'impôt » p. 382
- Vérifié le : 2026-11-28 par verificateur-fiscal — fichier `src/ImpotSource.Regles/Millesimes/2025/rfr.json`
- Test : ImpotSource.Regles.Tests/CategoriesParametresTests.Rfr_valeur_et_source et ChargementCategoriesInvalideTests
- Nature : ajout
### 2026-11-28 — J5 — Paramètre : tauxCsgDeductible
- Valeur : 0,068
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 154 quinquies II (LEGIARTI000047288608, en vigueur du 2023-03-11 au 2026-06-27) : CSG déductible du revenu global à hauteur de 6,8 points ; brochure pratique IR 2026, « Charges déductibles » p. 132-133 et fiche de calcul BR-CALC p. 380
- Vérifié le : 2026-11-28 par verificateur-fiscal — fichier `src/ImpotSource.Regles/Millesimes/2025/prelevements-sociaux.json`
- Test : ImpotSource.Regles.Tests/CategoriesParametresTests.PrelevementsSociaux_valeurs_et_sources et ChargementCategoriesInvalideTests
- Nature : ajout
### 2026-11-28 — J5 — Paramètre : tauxPrelevementSolidarite
- Valeur : 0,075
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 235 ter (cité pour mémoire ; valeur vérifiée dans la brochure p. 124 et au simulateur officiel) : prélèvement de solidarité de 7,5 % ; brochure pratique IR 2026, « Revenus de capitaux mobiliers » p. 124
- Vérifié le : 2026-11-28 par verificateur-fiscal — fichier `src/ImpotSource.Regles/Millesimes/2025/prelevements-sociaux.json`
- Test : ImpotSource.Regles.Tests/CategoriesParametresTests.PrelevementsSociaux_valeurs_et_sources et ChargementCategoriesInvalideTests
- Nature : ajout
### 2026-11-28 — J5 — Paramètre : tauxCrds
- Valeur : 0,005
- Millésime : revenus 2025 / imposition 2026
- Référence : Ordonnance n° 96-50 du 1996-01-24 art. 15 et 16 ; CGI art. 1600-0 G (cité pour mémoire ; valeur vérifiée dans la brochure p. 124 et au simulateur officiel) : CRDS de 0,5 % ; brochure pratique IR 2026, « Revenus de capitaux mobiliers » p. 124
- Vérifié le : 2026-11-28 par verificateur-fiscal — fichier `src/ImpotSource.Regles/Millesimes/2025/prelevements-sociaux.json`
- Test : ImpotSource.Regles.Tests/CategoriesParametresTests.PrelevementsSociaux_valeurs_et_sources et ChargementCategoriesInvalideTests
- Nature : ajout
### 2026-11-28 — J5 — Paramètre : tauxCsgRevenusFonciers
- Valeur : 0,092
- Millésime : revenus 2025 / imposition 2026
- Référence : CSS art. L136-8 IV 1° (créé par la loi n° 2025-1403 du 2025-12-30 art. 12 I 2° b) : CSG de 9,2 % sur les revenus du a du I de l'art. L136-6 (revenus fonciers, LEGIARTI000051218166) ; brochure pratique IR 2026, « Revenus fonciers » p. 157-160
- Vérifié le : 2026-11-28 par verificateur-fiscal — fichier `src/ImpotSource.Regles/Millesimes/2025/prelevements-sociaux.json`
- Test : ImpotSource.Regles.Tests/CategoriesParametresTests.PrelevementsSociaux_valeurs_et_sources et ChargementCategoriesInvalideTests
- Nature : ajout
### 2026-11-28 — J5 — Paramètre : tauxCsgPatrimoine
- Valeur : 0,106
- Millésime : revenus 2025 / imposition 2026
- Référence : CSS art. L136-8 I 2° (LEGIARTI000053278668), modifié par la loi de financement de la sécurité sociale pour 2026 (loi n° 2025-1403 du 2025-12-30) art. 12 I 2° a, applicable à compter de l'imposition des revenus de l'année 2025 (art. 12 II 1°) : CSG de 10,6 % sur les revenus du patrimoine (soit 18,6 % de prélèvements sociaux avec la CRDS et le prélèvement de solidarité) ; brochure pratique IR 2026, « Revenus de capitaux mobiliers » p. 124 et « Plus-values » p. 137
- Vérifié le : 2026-11-28 par verificateur-fiscal — fichier `src/ImpotSource.Regles/Millesimes/2025/prelevements-sociaux.json`
- Test : ImpotSource.Regles.Tests/CategoriesParametresTests.PrelevementsSociaux_valeurs_et_sources et ChargementCategoriesInvalideTests
- Nature : ajout
### 2026-11-28 — J5 — Paramètre : plafondDeficitFoncierRevenuGlobal
- Valeur : 21400
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 156 I 3° (LEGIARTI000051765216, en vigueur du 2025-06-19 au 2026-02-21) : déficit foncier imputable sur le revenu global, 10 700 € de droit commun, 15 300 € (Périssol, Cosse), 21 400 € pour la rénovation énergétique (dépenses payées du 2023-01-01 au 2025-12-31) ; la valeur retenue est le plafond maximal admis en 4BC ; brochure pratique IR 2026, déclaration des revenus fonciers p. 349 et 363
- Vérifié le : 2026-11-28 par verificateur-fiscal — fichier `src/ImpotSource.Regles/Millesimes/2025/foncier.json`
- Test : ImpotSource.Regles.Tests/CategoriesParametresTests.Foncier_valeurs_et_sources et ChargementCategoriesInvalideTests
- Nature : ajout
### 2026-11-28 — J5 — Paramètre : tauxAbattementMicroFoncier
- Valeur : 0,3
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 32 1 : abattement forfaitaire de 30 % ; brochure pratique IR 2026, « Revenus fonciers » p. 158 et fiche de calcul BR-CALC p. 379 (« 4BE x 0,7 »)
- Vérifié le : 2026-11-28 par verificateur-fiscal — fichier `src/ImpotSource.Regles/Millesimes/2025/foncier.json`
- Test : ImpotSource.Regles.Tests/CategoriesParametresTests.Foncier_valeurs_et_sources et ChargementCategoriesInvalideTests
- Nature : ajout
### 2026-11-28 — J5 — Paramètre : seuilMicroFoncier
- Valeur : 15000
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 32 1 : régime micro-foncier si le revenu brut foncier n'excède pas 15 000 € (seuil inclus) ; brochure pratique IR 2026, « Revenus fonciers » p. 157-158 (le micro-foncier est exclu si le contribuable relève du régime réel)
- Vérifié le : 2026-11-28 par verificateur-fiscal — fichier `src/ImpotSource.Regles/Millesimes/2025/foncier.json`
- Test : ImpotSource.Regles.Tests/CategoriesParametresTests.Foncier_valeurs_et_sources et ChargementCategoriesInvalideTests
- Nature : ajout
### 2026-11-28 — J5 — Paramètre : tauxAbattementPlusValuesAuPfu
- Valeur : 0
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 200 A 1 A 2° : le PFU s'applique sur l'assiette brute, sans les abattements pour durée de détention des art. 150-0 D 1 ter et 1 quater, qui ne valent qu'avec l'option globale pour le barème (2OP, art. 200 A 2) et se saisissent en 3SG et 3SL ; la taxation au PFU des plus-values utilise le taux unique de 12,8 % de rcm.json (tauxPfuImpotRevenu, art. 200 A 1 B 1°) ; brochure pratique IR 2026, « Plus-values de cession de valeurs mobilières » p. 137-142
- Vérifié le : 2026-11-28 par verificateur-fiscal — fichier `src/ImpotSource.Regles/Millesimes/2025/plus-values.json`
- Test : ImpotSource.Regles.Tests/CategoriesParametresTests.PlusValues_valeurs_et_sources et ChargementCategoriesInvalideTests
- Nature : ajout
### 2026-11-28 — J5 — Paramètre : tauxAbattementDividendes
- Valeur : 0,4
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 158 3 2° (LEGIARTI000053542725) : abattement de 40 % sur les dividendes en cas d'option pour le barème (2OP), frais et charges (2CA) déduits après l'abattement ; brochure pratique IR 2026, « Revenus de capitaux mobiliers » p. 125
- Vérifié le : 2026-11-28 par verificateur-fiscal — fichier `src/ImpotSource.Regles/Millesimes/2025/rcm.json`
- Test : ImpotSource.Regles.Tests/CategoriesParametresTests.Rcm_valeurs_et_sources et ChargementCategoriesInvalideTests
- Nature : ajout
### 2026-11-28 — J5 — Paramètre : tauxPfuImpotRevenu
- Valeur : 0,128
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 200 A 1 B 1° (LEGIARTI000042909847, en vigueur du 2020-12-31 au 2026-02-21 ; version LEGIARTI000053546896 depuis le 2026-02-21, loi n° 2026-103 du 2026-02-19 de finances pour 2026, art. 126, taux inchangé) : taux forfaitaire de 12,8 % de l'impôt sur le revenu applicable aux revenus de capitaux mobiliers et aux gains de cessions de valeurs mobilières (200 A 1 A 1°) ; brochure pratique IR 2026, « Revenus de capitaux mobiliers » p. 124, « Plus-values » p. 137, « Calcul de l'impôt » p. 382 (fiche de calcul, ligne n)
- Vérifié le : 2026-11-28 par verificateur-fiscal — fichier `src/ImpotSource.Regles/Millesimes/2025/rcm.json`
- Test : ImpotSource.Regles.Tests/CategoriesParametresTests.Rcm_valeurs_et_sources et ChargementCategoriesInvalideTests
- Nature : ajout
### 2026-11-28 — J4 — Règle : surcharge ImpotBrut.Calculer(Foyer, ParametresImpot, ParametresRevenuImposable)
- Valeur : revenu imposable calculé depuis le foyer puis impôt brut par la surcharge existante ; trace concaténée ; signatures J1 à J3 inchangées
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 193 ; art. 197 I (impôt brut, J1 à J3) ; chaînage de la fiche 2041 FDC, brochure IR 2026 BR-CALC p. 379-380
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/21-calcul_impot_369a382.pdf (BR-CALC)
- Test : ImpotSource.Core.Tests/ImpotBrutFoyerTests ; golden : simulateur-foyer-01-parent-isole-T-1enfant-invalide-111111.json (simulateur officiel, D16 cas V04)
- Nature : ajout

### 2026-11-28 — J4 — Règle : revenu imposable du foyer (RevenuImposable.Calculer)
- Valeur : revenu brut global = Σ salaires nets + pensions nettes (plancher 0) ; charges = CSG 6DE + pensions alimentaires + PER, limitées au revenu brut global (aucun déficit créé, excédent non reportable) ; revenu net global = brut − charges ; − abattement 157 bis ; arrondi art. 193 (≥ 0) ; trace par personne puis foyer. Frais réels > salaires : le net négatif s'impute sur les autres revenus du foyer (INFÉRENCE NON SOURCÉE, arbitrage A3)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 193 (LEGIARTI000051213183) ; brochure pratique IR 2026, BR-CALC p. 379-380 (fiche 2041 FDC), BR-CHG p. 225, 233, 235
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/21-calcul_impot_369a382.pdf (BR-CALC) ; https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/12-charges_ded_rev_225a236.pdf (BR-CHG)
- Test : ImpotSource.Core.Tests/RevenuImposableTests (cas _NON_SOURCE : aucun exemple officiel d'enchaînement) ; golden simulateur-foyer-01-… (bout en bout)
- Nature : ajout

### 2026-11-28 — J4 — Règle : abattement spécial des plus de 65 ans ou invalides (157 bis)
- Valeur : montant selon le revenu net global lu APRÈS charges, seuils inclus ; multiplié par le nombre de déclarants éligibles (plus de 65 ans au 31/12 OU invalidité art. 195 du déclarant/conjoint ; doublement si les deux membres du couple) ; limité au revenu net global ; jamais pour les personnes à charge
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 157 bis (LEGIARTI000054373677) ; brochure pratique IR 2026, BR-CALC p. 370 et 380
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/21-calcul_impot_369a382.pdf (BR-CALC)
- Test : ImpotSource.Core.Tests/AbattementSpecialTests ; RevenuImposableTests (_NON_SOURCE)
- Nature : ajout

### 2026-11-28 — J4 — Règle : pensions alimentaires déductibles
- Valeur : enfant majeur (6EL, 6EM) : min(versé ; plafond) par enfant, plafond × 2 si l'enfant est marié/pacsé ou chargé de famille (booléen saisi) ; autres pensions (6GU) : montant réel sans plafond ; majoration de 25 % (6GI, 6GJ, 6GP) HORS PÉRIMÈTRE
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 156 II 2° (LEGIARTI000054373682) ; art. 196 B (LEGIARTI000053542632) ; brochure pratique IR 2026, BR-CHG p. 227-228
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/12-charges_ded_rev_225a236.pdf (BR-CHG)
- Test : ImpotSource.Core.Tests/PensionsAlimentairesTests (_NON_SOURCE)
- Nature : ajout

### 2026-11-28 — J4 — Règle : déduction des versements sur un plan d'épargne retraite (PER)
- Valeur : par déclarant : min(cotisations ; plafond de l'année + reliquats N-1, N-2, N-3 saisis) ; ordre d'imputation de la trace : plafond de l'année, puis reliquats du plus ancien au plus récent ; mutualisation (6QR) : min(Σ cotisations ; Σ plafonds) ; excédent ni déductible ni reportable. Divergence signalée : LF 2026 art. 10 porte le report de 3 à 5 ans sans date d'application connue ; la brochure dit 3 ans (millésime 2025 : 3 années saisies)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 163 quatervicies (LEGIARTI000053542827) ; brochure pratique IR 2026, BR-CHG p. 231-234, BR-CALC p. 380
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/12-charges_ded_rev_225a236.pdf (BR-CHG)
- Test : ImpotSource.Core.Tests/EpargneRetraiteTests (_NON_SOURCE) ; golden : per-01-couple-sans-mutualisation-6137.json, per-02-couple-avec-mutualisation-6700.json (exemple officiel E1, BR-CHG p. 233-234)
- Nature : ajout

### 2026-11-28 — J4 — Règle : abattement de 10 % sur les pensions et retraites
- Valeur : a_i = min(max(arrondi(10 % × P_i) ; 454) ; P_i) par pensionné ; abattement du foyer = min(Σ a_i ; 4 439) ; AUCUNE répartition du plafond entre pensionnés n'est codée (non sourcée) : seul le net de pensions du foyer est calculé (arbitrage A4)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 158 5 a (LEGIARTI000054373673) ; brochure pratique IR 2026, BR-PENS p. 117
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/07-pensions_115a120.pdf (BR-PENS p. 117)
- Test : ImpotSource.Core.Tests/AbattementPensionsTests (_NON_SOURCE)
- Nature : ajout

### 2026-11-28 — J4 — Règle : déduction sur les salaires (forfait de 10 % ou frais réels)
- Valeur : d = arrondi(10 % × S) ; si d < 509, d = min(509 ; S) ; si d > 14 555, d = 14 555 ; frais réels saisis (1AK à 1DK) : ils remplacent le forfait, sans plafond (arbitrage A3). Le minimum spécifique demandeurs d'emploi n'a pas été trouvé dans les sources : NON CODÉ (arbitrage A1)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 83 3° (LEGIARTI000054373766) ; brochure pratique IR 2026, BR-SAL p. 107
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/06-traitements_salaires_85a114.pdf (BR-SAL p. 107)
- Test : ImpotSource.Core.Tests/DeductionSalairesTests (_NON_SOURCE) ; RevenuImposableTests ; constat simulateur D16 : 1AJ = 111 111 donne un revenu net imposable de 100 000
- Nature : ajout

### 2026-11-28 — J4 — Règle : arrondi du revenu imposable et de ses éléments (art. 193)
- Valeur : euro le plus proche, la fraction égale à 0,50 comptée pour 1 (Math.Round, MidpointRounding.AwayFromZero) ; appliqué à la déduction de 10 %, à l'abattement des pensions et au revenu imposable (arbitrage A2) ; l'abattement 157 bis n'est pas arrondi (produit de paramètres entiers par un nombre entier de bénéficiaires : arrondi sans objet) ; montants saisis : entiers positifs ou nuls, sinon exception
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 193 (LEGIARTI000051213183, version applicable aux revenus 2025) ; brochure pratique IR 2026, BR-CALC p. 372
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/21-calcul_impot_369a382.pdf (BR-CALC)
- Test : ImpotSource.Core.Tests/RevenuImposableTests ; golden : arrondi-193-01-revenu-imposable-p372.json (exemple officiel E4 : 1 597,30 → 1 597 ; 1 597,50 → 1 598 ; 1 597,75 → 1 598)
- Nature : ajout

### 2026-11-28 — J4 — Paramètre : arrondiRevenuImposable
- Valeur : 0,50 (fraction d'euro comptée pour 1) ; clé documentaire d'arrondi, le comportement est figé dans Core (src/ImpotSource.Regles/Millesimes/2025/abattements.json)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 193 (LEGIARTI000051213183) ; BR-CALC p. 372
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/21-calcul_impot_369a382.pdf (BR-CALC)
- Test : ImpotSource.Regles.Tests/AbattementsDeductionsParametresTests ; ImpotSource.Regles.Tests/ChargementAbattementsDeductionsInvalideTests
- Nature : ajout

### 2026-11-28 — J4 — Paramètre : coefficientPlafondEnfantMarieOuChargeDeFamille
- Valeur : 2 (plafond doublé : 13 710 €) (src/ImpotSource.Regles/Millesimes/2025/deductions.json)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 156 II 2° (LEGIARTI000054373682) : « Lorsque l'enfant est marié, cette limite est doublée » ; BR-CHG p. 227
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/12-charges_ded_rev_225a236.pdf (BR-CHG)
- Test : ImpotSource.Regles.Tests/AbattementsDeductionsParametresTests ; ImpotSource.Regles.Tests/ChargementAbattementsDeductionsInvalideTests
- Nature : ajout

### 2026-11-28 — J4 — Paramètre : plafondPensionEnfantMajeur
- Valeur : 6 855 € par enfant majeur (src/ImpotSource.Regles/Millesimes/2025/deductions.json)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 156 II 2° (LEGIARTI000054373682) renvoyant à l'art. 196 B (LEGIARTI000053542632) ; loi n° 2026-103 du 2026-02-19, art. 4 I A ; BR-CHG p. 227-228
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/12-charges_ded_rev_225a236.pdf (BR-CHG)
- Test : ImpotSource.Regles.Tests/AbattementsDeductionsParametresTests ; ImpotSource.Regles.Tests/ChargementAbattementsDeductionsInvalideTests
- Nature : ajout

### 2026-11-28 — J4 — Paramètre : abattementSpecialSeuil2
- Valeur : 28 430 € (inclus) (src/ImpotSource.Regles/Millesimes/2025/abattements.json)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 157 bis (LEGIARTI000054373677) ; indexation LF 2026 (loi n° 2026-103 du 2026-02-19) art. 4 I B 1° a et II A ; décret n° 2026-562 du 2026-06-29 art. 2 ; BR-CALC p. 370 et 380
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/21-calcul_impot_369a382.pdf (BR-CALC)
- Test : ImpotSource.Regles.Tests/AbattementsDeductionsParametresTests ; ImpotSource.Regles.Tests/ChargementAbattementsDeductionsInvalideTests
- Nature : ajout

### 2026-11-28 — J4 — Paramètre : abattementSpecialMontant2
- Valeur : 1 411 € si 17 670 < revenu net global ≤ 28 430 (src/ImpotSource.Regles/Millesimes/2025/abattements.json)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 157 bis (LEGIARTI000054373677) ; indexation LF 2026 (loi n° 2026-103 du 2026-02-19) art. 4 I B 1° a et II A ; décret n° 2026-562 du 2026-06-29 art. 2 ; BR-CALC p. 370 et 380
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/21-calcul_impot_369a382.pdf (BR-CALC)
- Test : ImpotSource.Regles.Tests/AbattementsDeductionsParametresTests ; ImpotSource.Regles.Tests/ChargementAbattementsDeductionsInvalideTests
- Nature : ajout

### 2026-11-28 — J4 — Paramètre : abattementSpecialSeuil1
- Valeur : 17 670 € (inclus) (src/ImpotSource.Regles/Millesimes/2025/abattements.json)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 157 bis (LEGIARTI000054373677) ; indexation LF 2026 (loi n° 2026-103 du 2026-02-19) art. 4 I B 1° a et II A ; décret n° 2026-562 du 2026-06-29 art. 2 ; BR-CALC p. 370 et 380
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/21-calcul_impot_369a382.pdf (BR-CALC)
- Test : ImpotSource.Regles.Tests/AbattementsDeductionsParametresTests ; ImpotSource.Regles.Tests/ChargementAbattementsDeductionsInvalideTests
- Nature : ajout

### 2026-11-28 — J4 — Paramètre : abattementSpecialMontant1
- Valeur : 2 822 € si revenu net global ≤ 17 670 (src/ImpotSource.Regles/Millesimes/2025/abattements.json)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 157 bis (LEGIARTI000054373677) ; indexation LF 2026 (loi n° 2026-103 du 2026-02-19) art. 4 I B 1° a et II A ; décret n° 2026-562 du 2026-06-29 art. 2 ; BR-CALC p. 370 et 380
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/21-calcul_impot_369a382.pdf (BR-CALC)
- Test : ImpotSource.Regles.Tests/AbattementsDeductionsParametresTests ; ImpotSource.Regles.Tests/ChargementAbattementsDeductionsInvalideTests
- Nature : ajout

### 2026-11-28 — J4 — Paramètre : plafondAbattementPensions
- Valeur : 4 439 € par FOYER (total des pensions de tous les membres) (src/ImpotSource.Regles/Millesimes/2025/abattements.json)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 158 5 a (LEGIARTI000054373673) ; indexation LF 2026 (loi n° 2026-103 du 2026-02-19) art. 4 I B 1° a et II A ; décret n° 2026-562 du 2026-06-29 art. 2 ; BR-PENS p. 117
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/07-pensions_115a120.pdf (BR-PENS p. 117)
- Test : ImpotSource.Regles.Tests/AbattementsDeductionsParametresTests ; ImpotSource.Regles.Tests/ChargementAbattementsDeductionsInvalideTests
- Nature : ajout

### 2026-11-28 — J4 — Paramètre : minimumAbattementPensions
- Valeur : 454 € par pensionné, limité au montant de la pension (src/ImpotSource.Regles/Millesimes/2025/abattements.json)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 158 5 a (LEGIARTI000054373673) ; indexation LF 2026 (loi n° 2026-103 du 2026-02-19) art. 4 I B 1° a et II A ; décret n° 2026-562 du 2026-06-29 art. 2 ; BR-PENS p. 117
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/07-pensions_115a120.pdf (BR-PENS p. 117)
- Test : ImpotSource.Regles.Tests/AbattementsDeductionsParametresTests ; ImpotSource.Regles.Tests/ChargementAbattementsDeductionsInvalideTests
- Nature : ajout

### 2026-11-28 — J4 — Paramètre : tauxAbattementPensions
- Valeur : 0,10 (src/ImpotSource.Regles/Millesimes/2025/abattements.json)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 158 5 a (LEGIARTI000054373673) ; BR-PENS p. 117
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/07-pensions_115a120.pdf (BR-PENS p. 117)
- Test : ImpotSource.Regles.Tests/AbattementsDeductionsParametresTests ; ImpotSource.Regles.Tests/ChargementAbattementsDeductionsInvalideTests
- Nature : ajout

### 2026-11-28 — J4 — Paramètre : plafondDeductionSalaires
- Valeur : 14 555 € par membre du foyer (src/ImpotSource.Regles/Millesimes/2025/abattements.json)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 83 3° (LEGIARTI000054373766) ; indexation LF 2026 (loi n° 2026-103 du 2026-02-19) art. 4 I B 1° a et II A ; décret n° 2026-562 du 2026-06-29 art. 2 ; BR-SAL p. 107 ; BR-CALC p. 379
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/06-traitements_salaires_85a114.pdf (BR-SAL p. 107)
- Test : ImpotSource.Regles.Tests/AbattementsDeductionsParametresTests ; ImpotSource.Regles.Tests/ChargementAbattementsDeductionsInvalideTests
- Nature : ajout

### 2026-11-28 — J4 — Paramètre : minimumDeductionSalaires
- Valeur : 509 € par personne, limité au montant brut des salaires (src/ImpotSource.Regles/Millesimes/2025/abattements.json)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 83 3° (LEGIARTI000054373766) ; indexation LF 2026 (loi n° 2026-103 du 2026-02-19) art. 4 I B 1° a et II A ; décret n° 2026-562 du 2026-06-29 art. 2 ; BR-SAL p. 107
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/06-traitements_salaires_85a114.pdf (BR-SAL p. 107)
- Test : ImpotSource.Regles.Tests/AbattementsDeductionsParametresTests ; ImpotSource.Regles.Tests/ChargementAbattementsDeductionsInvalideTests
- Nature : ajout

### 2026-11-28 — J4 — Paramètre : tauxDeductionSalaires
- Valeur : 0,10 (src/ImpotSource.Regles/Millesimes/2025/abattements.json)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 83 3° (LEGIARTI000054373766) ; BR-SAL p. 107
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/06-traitements_salaires_85a114.pdf (BR-SAL p. 107)
- Test : ImpotSource.Regles.Tests/AbattementsDeductionsParametresTests ; ImpotSource.Regles.Tests/ChargementAbattementsDeductionsInvalideTests
- Nature : ajout

### 2026-11-28 — Étape 0 de J4 — Confirmation : réduction complémentaire de 1 801 € avec plafond parent isolé (case T)
- Valeur : inchangée ; lecture de D14 confirmée (réduction complémentaire maintenue quand le plafond de la case T joue)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 197 I-2, 2e et 4e alinéas (LEGIARTI000053542636) ; simulateur officiel « Calcul de l'impôt 2026 sur les revenus 2025, modèle complet »
- Vérifié le : 2026-11-28 — URL officielle : https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/ (foyer fictif : C, T, 1 enfant invalide, 1AJ = 111 111 ; droits simples 18 732, réduction 1 801, impôt 16 931)
- Test : ImpotSource.Core.Tests/GoldenSimulateurTests ; golden : simulateur-qf-01-parent-isole-T-1enfant-invalide-100000.json
- Nature : confirmation, aucune modification de paramètre ni de code (docs/decisions.md D16 ; cas V04 de docs/fiscal/a-verifier-simulateur.md)

### 2026-11-28 — J3 — Règle : décote de l'impôt sur le revenu
- Valeur : d = min(max(0 ; forfait − 0,4525 × I) ; I), quel que soit le nombre de parts ; forfait 1 483 € pour les mariés ou pacsés, 897 € sinon ; I = impôt DÉJÀ ARRONDI de fin de quotient familial ; aucun seuil en paramètre (les seuils de la brochure, 1 982 € et 3 277 €, se déduisent du forfait et du coefficient) ; décote appliquée avant les réductions d'impôt ; abattement DOM (197 I-3) hors périmètre. Veuf l'année du décès (imposé comme marié) : forfait 1 483 € = inférence non sourcée (l'utilisateur saisit « Marie »)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 197 I-4 a (LEGIARTI000053542636, en vigueur depuis le 2026-02-21) ; loi n° 2026-103 du 2026-02-19 de finances pour 2026, art. 4 I.B.3° (JORFARTI000053508182), applicable à l'IR dû au titre de 2025 (art. 4 II.A) ; brochure pratique IR 2026, « Calcul de l'impôt », p. 371, 378, 381-382
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000053542636
- Test : ImpotSource.Core.Tests/DecoteTests, ImpotBrutTests ; golden : tests/ImpotSource.Core.Tests/Golden/2025/decote-*.json (16 exemples officiels, GoldenDecoteTests)
- Nature : ajout

### 2026-11-28 — J3 — Règle : arrondis autour de la décote
- Valeur : I arrondi à l'euro AVANT la décote (arrondi de fin de quotient familial, exemples D7 : 617,54 → 618 et D13 : 1 021,46 → 1 021) ; impôt après décote = Arrondir(I − d), UN SEUL arrondi à l'euro le plus proche (0,50 compté pour 1). Décote non arrondie séparément : choix NON SOURCÉ (diffère seulement si 0,4525 × I a une partie décimale de 0,50, p. ex. I = 1 000 seul), à confirmer au simulateur officiel en J8
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 1657, 1 (LEGIARTI000051219510) ; brochure pratique IR 2026, « Calcul de l'impôt », p. 372 (tableau 6, règles d'arrondissement) et p. 374, 378 (exemples D7, D8, D13, D14)
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000051219510
- Test : ImpotSource.Core.Tests/DecoteTests (Un_seul_arrondi_apres_decote_cas_1000_seul_NON_SOURCE), ImpotBrutTests ; golden : decote-07, decote-08, decote-13, decote-14
- Nature : ajout (arrondi unique après décote non sourcé : voir docs/decisions.md D15)

### 2026-11-28 — J3 — Règle : contribution exceptionnelle sur les hauts revenus (CEHR), barème
- Valeur : assiette = revenu fiscal de référence (ENTRÉE fournie, calcul en J5) ; personne seule : 3 % de 250 000 à 500 000 €, 4 % au-delà ; imposition commune (Marie) : 3 % de 500 000 à 1 000 000 €, 4 % au-delà ; contribution distincte de l'impôt, non réduite par la décote ; arrondi à l'euro le plus proche de la contribution finale : inférence de l'art. 1657, 1, NON SOURCÉE explicitement, à confirmer en J8 ; aucun exemple officiel chiffré (tests calculés NON SOURCÉS)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 223 sexies I-1 et I-2 (LEGIARTI000036427364, en vigueur depuis le 2018-01-01, loi n° 2017-1837 art. 28) ; brochure pratique IR 2026, « Prélèvement à la source et divers », p. 326
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000036427364
- Test : ImpotSource.Core.Tests/CehrTests (tests NON_SOURCE)
- Nature : ajout

### 2026-11-28 — J3 — Règle : lissage de la CEHR (revenus exceptionnels)
- Valeur : appliqué seulement si les trois conditions sont réunies : RFR N ≥ 1,5 × M avec M = (RFR N-1 + RFR N-2) / 2 ; RFR N-1 et N-2 chacun ≤ 250 000 € (personne seule) ou 500 000 € (imposition commune) ; passible de l'IR en France en N-1 et N-2 pour plus de la moitié de ses revenus. Alors CEHR = 2 × barème(M + (RFR N − M) / 2), sinon droit commun ; la trace donne chaque motif de refus. Aucun exemple officiel : tests calculés NON SOURCÉS
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 223 sexies II-1 (LEGIARTI000036427364) ; brochure pratique IR 2026, « Prélèvement à la source et divers », p. 326
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000036427364
- Test : ImpotSource.Core.Tests/CehrTests (lissage_*_NON_SOURCE)
- Nature : ajout

### 2026-11-28 — J3 — Règle : contribution différentielle sur les hauts revenus (CDHR)
- Valeur : si le revenu R (au sens du II, ENTRÉE fournie) dépasse 250 000 € (personne seule) ou 500 000 € (imposition commune) : A = 0,20 × R, ramené à 0,825 × (R − seuil) si R ≤ 330 000 € (660 000 €) et si ce montant est inférieur ; B = IR retraité + CEHR retraitée (sans lissage) + prélèvements libératoires (ENTRÉES fournies) + 1 500 € × personnes à charge (entrée) + 12 500 € si imposition commune ; CDHR = max(0 ; A − B), arrondie à l'euro (inférence de l'art. 1657, 1, NON SOURCÉE). Version de l'art. 224 applicable aux revenus 2025 (LF 2025 art. 10 IV A) : les modifications de la LF 2026 art. 2 sont réservées aux revenus 2026 et NON codées. Liste du IV A (réductions et crédits réintégrés) non codée ; personnes à charge en résidence alternée NON SOURCÉ ; acompte (95 %) hors périmètre. Aucun exemple officiel : tests calculés NON SOURCÉS
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 224 I, II, III, IV, V (LEGIARTI000051200465, en vigueur du 2025-02-16 au 2026-02-21), créé par la loi n° 2025-127 du 2025-02-14 de finances pour 2025, art. 10, applicable aux revenus 2025 (art. 10 IV A ; version consolidée LEGIARTI000053561857) ; brochure pratique IR 2026, « Prélèvement à la source et divers », p. 326-328
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000051200465/2025-12-31
- Test : ImpotSource.Core.Tests/CdhrTests (tests NON_SOURCE)
- Nature : ajout

### 2026-11-28 — J3 — Décote : forfait de la personne seule (célibataire, divorcé, veuf)
- Valeur : 897 € (anciennement 889 €)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 197 I-4 a (LEGIARTI000053542636, en vigueur depuis le 2026-02-21) ; loi n° 2026-103 du 2026-02-19 de finances pour 2026, art. 4 I.B.3° (JORFARTI000053508182), applicable à l'IR dû au titre de 2025 (art. 4 II.A) ; brochure pratique IR 2026, « Calcul de l'impôt », p. 371 et 381
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000053542636
- Test : ImpotSource.Regles.Tests/DecoteCehrCdhrParametresTests, ChargementDecoteCehrCdhrInvalideTests ; paramètre `forfaitPersonneSeule` de `src/ImpotSource.Regles/Millesimes/2025/decote.json`
- Nature : ajout

### 2026-11-28 — J3 — Décote : forfait de l'imposition commune (mariés ou pacsés)
- Valeur : 1 483 € (anciennement 1 470 €)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 197 I-4 a (LEGIARTI000053542636, en vigueur depuis le 2026-02-21) ; loi n° 2026-103 du 2026-02-19 de finances pour 2026, art. 4 I.B.3° (JORFARTI000053508182), applicable à l'IR dû au titre de 2025 (art. 4 II.A) ; brochure pratique IR 2026, « Calcul de l'impôt », p. 371 et 381
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000053542636
- Test : ImpotSource.Regles.Tests/DecoteCehrCdhrParametresTests, ChargementDecoteCehrCdhrInvalideTests ; paramètre `forfaitImpositionCommune` de `src/ImpotSource.Regles/Millesimes/2025/decote.json`
- Nature : ajout

### 2026-11-28 — J3 — Décote : coefficient appliqué à l'impôt
- Valeur : 0,4525 (45,25 %)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 197 I-4 a (LEGIARTI000053542636, en vigueur depuis le 2026-02-21) ; brochure pratique IR 2026, « Calcul de l'impôt », p. 371 et 381
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000053542636
- Test : ImpotSource.Regles.Tests/DecoteCehrCdhrParametresTests, ChargementDecoteCehrCdhrInvalideTests ; paramètre `coefficient` de `src/ImpotSource.Regles/Millesimes/2025/decote.json`
- Nature : ajout

### 2026-11-28 — J3 — CEHR : début de la 1re tranche (3 %), personne seule
- Valeur : 250 000 € ; sert aussi de seuil des RFR N-1 et N-2 du lissage
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 223 sexies (LEGIARTI000036427364, en vigueur depuis le 2018-01-01, loi n° 2017-1837 art. 28) I-1 et II-1 ; brochure pratique IR 2026, « Prélèvement à la source et divers », p. 326
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000036427364
- Test : ImpotSource.Regles.Tests/DecoteCehrCdhrParametresTests, ChargementDecoteCehrCdhrInvalideTests ; paramètre `seuilTranche1PersonneSeule` de `src/ImpotSource.Regles/Millesimes/2025/cehr.json`
- Nature : ajout

### 2026-11-28 — J3 — CEHR : début de la 2e tranche (4 %), personne seule
- Valeur : 500 000 €
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 223 sexies (LEGIARTI000036427364, en vigueur depuis le 2018-01-01, loi n° 2017-1837 art. 28) I-1 ; brochure pratique IR 2026, « Prélèvement à la source et divers », p. 326
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000036427364
- Test : ImpotSource.Regles.Tests/DecoteCehrCdhrParametresTests, ChargementDecoteCehrCdhrInvalideTests ; paramètre `seuilTranche2PersonneSeule` de `src/ImpotSource.Regles/Millesimes/2025/cehr.json`
- Nature : ajout

### 2026-11-28 — J3 — CEHR : début de la 1re tranche (3 %), imposition commune
- Valeur : 500 000 € ; sert aussi de seuil des RFR N-1 et N-2 du lissage
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 223 sexies (LEGIARTI000036427364, en vigueur depuis le 2018-01-01, loi n° 2017-1837 art. 28) I-1 et II-1 ; brochure pratique IR 2026, « Prélèvement à la source et divers », p. 326
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000036427364
- Test : ImpotSource.Regles.Tests/DecoteCehrCdhrParametresTests, ChargementDecoteCehrCdhrInvalideTests ; paramètre `seuilTranche1ImpositionCommune` de `src/ImpotSource.Regles/Millesimes/2025/cehr.json`
- Nature : ajout

### 2026-11-28 — J3 — CEHR : début de la 2e tranche (4 %), imposition commune
- Valeur : 1 000 000 €
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 223 sexies (LEGIARTI000036427364, en vigueur depuis le 2018-01-01, loi n° 2017-1837 art. 28) I-1 ; brochure pratique IR 2026, « Prélèvement à la source et divers », p. 326
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000036427364
- Test : ImpotSource.Regles.Tests/DecoteCehrCdhrParametresTests, ChargementDecoteCehrCdhrInvalideTests ; paramètre `seuilTranche2ImpositionCommune` de `src/ImpotSource.Regles/Millesimes/2025/cehr.json`
- Nature : ajout

### 2026-11-28 — J3 — CEHR : taux de la 1re tranche
- Valeur : 3 %
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 223 sexies (LEGIARTI000036427364, en vigueur depuis le 2018-01-01, loi n° 2017-1837 art. 28) I-1 ; brochure pratique IR 2026, « Prélèvement à la source et divers », p. 326
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000036427364
- Test : ImpotSource.Regles.Tests/DecoteCehrCdhrParametresTests, ChargementDecoteCehrCdhrInvalideTests ; paramètre `tauxTranche1` de `src/ImpotSource.Regles/Millesimes/2025/cehr.json`
- Nature : ajout

### 2026-11-28 — J3 — CEHR : taux de la 2e tranche
- Valeur : 4 %
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 223 sexies (LEGIARTI000036427364, en vigueur depuis le 2018-01-01, loi n° 2017-1837 art. 28) I-1 ; brochure pratique IR 2026, « Prélèvement à la source et divers », p. 326
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000036427364
- Test : ImpotSource.Regles.Tests/DecoteCehrCdhrParametresTests, ChargementDecoteCehrCdhrInvalideTests ; paramètre `tauxTranche2` de `src/ImpotSource.Regles/Millesimes/2025/cehr.json`
- Nature : ajout

### 2026-11-28 — J3 — CEHR : coefficient du lissage
- Valeur : 1,5 (RFR N ≥ 1,5 × moyenne des RFR N-1 et N-2)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 223 sexies (LEGIARTI000036427364, en vigueur depuis le 2018-01-01, loi n° 2017-1837 art. 28) II-1 ; brochure pratique IR 2026, « Prélèvement à la source et divers », p. 326
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000036427364
- Test : ImpotSource.Regles.Tests/DecoteCehrCdhrParametresTests, ChargementDecoteCehrCdhrInvalideTests ; paramètre `coefficientLissage` de `src/ImpotSource.Regles/Millesimes/2025/cehr.json`
- Nature : ajout

### 2026-11-28 — J3 — CDHR : seuil de revenu, personne seule
- Valeur : 250 000 € (strict : « dépasse »)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 224 (LEGIARTI000051200465, en vigueur du 2025-02-16 au 2026-02-21), créé par la loi n° 2025-127 du 2025-02-14 de finances pour 2025, art. 10, applicable aux revenus 2025 (art. 10 IV A), I ; brochure pratique IR 2026, « Prélèvement à la source et divers », p. 326
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000051200465/2025-12-31
- Test : ImpotSource.Regles.Tests/DecoteCehrCdhrParametresTests, ChargementDecoteCehrCdhrInvalideTests ; paramètre `seuilPersonneSeule` de `src/ImpotSource.Regles/Millesimes/2025/cdhr.json`
- Nature : ajout

### 2026-11-28 — J3 — CDHR : seuil de revenu, imposition commune
- Valeur : 500 000 € (strict : « dépasse »)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 224 (LEGIARTI000051200465, en vigueur du 2025-02-16 au 2026-02-21), créé par la loi n° 2025-127 du 2025-02-14 de finances pour 2025, art. 10, applicable aux revenus 2025 (art. 10 IV A), I ; brochure pratique IR 2026, « Prélèvement à la source et divers », p. 326-328
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000051200465/2025-12-31
- Test : ImpotSource.Regles.Tests/DecoteCehrCdhrParametresTests, ChargementDecoteCehrCdhrInvalideTests ; paramètre `seuilImpositionCommune` de `src/ImpotSource.Regles/Millesimes/2025/cdhr.json`
- Nature : ajout

### 2026-11-28 — J3 — CDHR : taux minimal d'imposition
- Valeur : 20 %
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 224 (LEGIARTI000051200465, en vigueur du 2025-02-16 au 2026-02-21), créé par la loi n° 2025-127 du 2025-02-14 de finances pour 2025, art. 10, applicable aux revenus 2025 (art. 10 IV A), III 1° ; brochure pratique IR 2026, « Prélèvement à la source et divers », p. 326-328
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000051200465/2025-12-31
- Test : ImpotSource.Regles.Tests/DecoteCehrCdhrParametresTests, ChargementDecoteCehrCdhrInvalideTests ; paramètre `tauxMinimal` de `src/ImpotSource.Regles/Millesimes/2025/cdhr.json`
- Nature : ajout

### 2026-11-28 — J3 — CDHR : majoration par personne à charge
- Valeur : 1 500 €
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 224 (LEGIARTI000051200465, en vigueur du 2025-02-16 au 2026-02-21), créé par la loi n° 2025-127 du 2025-02-14 de finances pour 2025, art. 10, applicable aux revenus 2025 (art. 10 IV A), III 2° ; brochure pratique IR 2026, « Prélèvement à la source et divers », p. 326-328
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000051200465/2025-12-31
- Test : ImpotSource.Regles.Tests/DecoteCehrCdhrParametresTests, ChargementDecoteCehrCdhrInvalideTests ; paramètre `majorationPersonneACharge` de `src/ImpotSource.Regles/Millesimes/2025/cdhr.json`
- Nature : ajout

### 2026-11-28 — J3 — CDHR : majoration de l'imposition commune
- Valeur : 12 500 €
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 224 (LEGIARTI000051200465, en vigueur du 2025-02-16 au 2026-02-21), créé par la loi n° 2025-127 du 2025-02-14 de finances pour 2025, art. 10, applicable aux revenus 2025 (art. 10 IV A), III 2° ; brochure pratique IR 2026, « Prélèvement à la source et divers », p. 326-328
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000051200465/2025-12-31
- Test : ImpotSource.Regles.Tests/DecoteCehrCdhrParametresTests, ChargementDecoteCehrCdhrInvalideTests ; paramètre `majorationImpositionCommune` de `src/ImpotSource.Regles/Millesimes/2025/cdhr.json`
- Nature : ajout

### 2026-11-28 — J3 — CDHR : plafond de revenu de la décote, personne seule
- Valeur : 330 000 € (« inférieur ou égal »)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 224 (LEGIARTI000051200465, en vigueur du 2025-02-16 au 2026-02-21), créé par la loi n° 2025-127 du 2025-02-14 de finances pour 2025, art. 10, applicable aux revenus 2025 (art. 10 IV A), V ; brochure pratique IR 2026, « Prélèvement à la source et divers », p. 326-328
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000051200465/2025-12-31
- Test : ImpotSource.Regles.Tests/DecoteCehrCdhrParametresTests, ChargementDecoteCehrCdhrInvalideTests ; paramètre `plafondDecotePersonneSeule` de `src/ImpotSource.Regles/Millesimes/2025/cdhr.json`
- Nature : ajout

### 2026-11-28 — J3 — CDHR : plafond de revenu de la décote, imposition commune
- Valeur : 660 000 € (« inférieur ou égal »)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 224 (LEGIARTI000051200465, en vigueur du 2025-02-16 au 2026-02-21), créé par la loi n° 2025-127 du 2025-02-14 de finances pour 2025, art. 10, applicable aux revenus 2025 (art. 10 IV A), V ; brochure pratique IR 2026, « Prélèvement à la source et divers », p. 326-328
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000051200465/2025-12-31
- Test : ImpotSource.Regles.Tests/DecoteCehrCdhrParametresTests, ChargementDecoteCehrCdhrInvalideTests ; paramètre `plafondDecoteImpositionCommune` de `src/ImpotSource.Regles/Millesimes/2025/cdhr.json`
- Nature : ajout

### 2026-11-28 — J3 — CDHR : coefficient de la décote
- Valeur : 0,825
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 224 (LEGIARTI000051200465, en vigueur du 2025-02-16 au 2026-02-21), créé par la loi n° 2025-127 du 2025-02-14 de finances pour 2025, art. 10, applicable aux revenus 2025 (art. 10 IV A), V ; brochure pratique IR 2026, « Prélèvement à la source et divers », p. 326-328
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000051200465/2025-12-31
- Test : ImpotSource.Regles.Tests/DecoteCehrCdhrParametresTests, ChargementDecoteCehrCdhrInvalideTests ; paramètre `coefficientDecote` de `src/ImpotSource.Regles/Millesimes/2025/cdhr.json`
- Nature : ajout

### 2026-11-28 — J2 — Règle : quotient familial et calcul de l'impôt avec parts (I, A, B, I1, I2)
- Valeur : I = N × barème(R / N), calculé exactement sans division (seuils du barème × N) ; A = parts de base × barème(R / parts de base) ; I1 = max(I, A − B) ; impôt retenu I2 = I1 − H ; arrondi unique de I2 à l'euro le plus proche (0,50 compté pour 1), avant décote
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 197 I-1 et I-2 (LEGIARTI000053542636), art. 1657, 1 (LEGIARTI000051219510) ; brochure pratique IR 2026, « Calcul de l'impôt », p. 369-382 (fiche 2041-FDC p. 380-381)
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/21-calcul_impot_369a382.pdf
- Test : ImpotSource.Core.Tests/QuotientFamilialTests ; golden : tests/ImpotSource.Core.Tests/Golden/2025/qf-*.json (18 exemples officiels, impôt avant décote)
- Nature : ajout (arrondi unique en fin, quarts de part non sourcés : voir docs/decisions.md D13)

### 2026-11-28 — J2 — Règle : plafonnement de l'avantage du quotient familial
- Valeur : B = somme des plafonds des parts au-delà des parts de base ; plafonné si A − B > I ; plafond selon la nature de la majoration (générale, parent isolé : première part supplémentaire à 4 262 € puis 1 807 € par demi-part, case L 1 079 €, invalidité et veuf 1 807 € par demi-part)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 197 I-2 (LEGIARTI000053542636) ; loi n° 2026-103 du 2026-02-19 de finances pour 2026, art. 4 I.B.2° a à e (JORFARTI000053508182) ; brochure pratique IR 2026, p. 370-371, 373-376, 378
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000053542636
- Test : ImpotSource.Core.Tests/QuotientFamilialTests ; golden : qf-*.json
- Nature : ajout

### 2026-11-28 — J2 — Règle : réductions complémentaires (veuf, invalidité, ancien combattant)
- Valeur : F = 2 011 € (veuf avec enfant) + 1 801 € par demi-part d'invalidité ou d'ancien combattant ; G = A − B − I ; H = min(F, G), seulement si le foyer est plafonné
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 197 I-2, 4e et 5e alinéas (LEGIARTI000053542636) ; LF 2026 art. 4 I.B.2° d et e ; brochure pratique IR 2026, p. 370-371, 376
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000053542636
- Test : ImpotSource.Core.Tests/QuotientFamilialTests ; golden : qf-16, qf-17, qf-18 (veuf). Réduction de 1 801 : aucun exemple officiel, tests calculés NON SOURCÉS (J8)
- Nature : ajout

### 2026-11-28 — J2 — Règle : nombre de parts (enfants, résidence alternée, invalidité, veuf, case T, article 195)
- Valeur : base 1 ou 2 ; enfants 0,5 puis 1 ; résidence alternée = moitié, rang compté après les enfants à charge exclusive ; enfant invalide 0,5 (0,25 en résidence alternée) ; veuf avec enfant +1 ; case T +0,5 (+0,25 si un seul enfant en résidence alternée) ; article 195 par condition personnelle (invalidité, ancien combattant) : couple = +0,5 par conjoint invalide (195-3, 195-4), sinon +0,5 une seule fois si un conjoint est ancien combattant (195-6, non cumulable avec 195-3/4) ; célibataire, divorcé ou veuf = une seule demi-part (195-1), ancien combattant exclu avec enfant à charge, invalide avec enfant = 195-5
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 194 I et II (LEGIARTI000033817781), art. 195 (LEGIARTI000046860994) ; brochure pratique IR 2026, « Situation du foyer », p. 77-82 et « Calcul de l'impôt », p. 369
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000033817781
- Test : ImpotSource.Core.Tests/PartsTests, SituationFoyerTests ; golden : tests/ImpotSource.Core.Tests/Golden/2025/parts-*.json (3 exemples officiels, B05 p. 82)
- Nature : ajout

### 2026-11-28 — J2 — Parts de base du célibataire, divorcé ou veuf
- Valeur : 1 part
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 194 I (LEGIARTI000033817781, en vigueur depuis le 2018-01-01) : célibataire, divorcé ou veuf sans personne à charge, 1 part ; brochure pratique IR 2026, « Calcul de l'impôt », p. 369
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000033817781
- Test : ImpotSource.Regles.Tests/QuotientFamilialParametresTests, ChargementQuotientFamilialInvalideTests ; paramètre `partsCelibataireDivorceVeuf` de `src/ImpotSource.Regles/Millesimes/2025/quotient-familial.json`
- Nature : ajout

### 2026-11-28 — J2 — Parts de base du couple marié ou pacsé
- Valeur : 2 parts
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 194 I (LEGIARTI000033817781, en vigueur depuis le 2018-01-01) : marié ou pacsé, 2 parts ; brochure pratique IR 2026, « Calcul de l'impôt », p. 369
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000033817781
- Test : ImpotSource.Regles.Tests/QuotientFamilialParametresTests, ChargementQuotientFamilialInvalideTests ; paramètre `partsMarieOuPacse` de `src/ImpotSource.Regles/Millesimes/2025/quotient-familial.json`
- Nature : ajout

### 2026-11-28 — J2 — Majoration par enfant à charge exclusive, rangs 1 et 2
- Valeur : 0,5 part par enfant
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 194 I (LEGIARTI000033817781, en vigueur depuis le 2018-01-01) : 0,5 part par enfant à charge exclusive ou principale pour chacun des 2 premiers ; brochure pratique IR 2026, « Calcul de l'impôt », p. 369
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000033817781
- Test : ImpotSource.Regles.Tests/QuotientFamilialParametresTests, ChargementQuotientFamilialInvalideTests ; paramètre `majorationEnfantRang1Et2` de `src/ImpotSource.Regles/Millesimes/2025/quotient-familial.json`
- Nature : ajout

### 2026-11-28 — J2 — Majoration par enfant à charge exclusive, à partir du rang 3
- Valeur : 1 part par enfant
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 194 I (LEGIARTI000033817781, en vigueur depuis le 2018-01-01) : 1 part par enfant à charge exclusive ou principale à partir du 3e ; brochure pratique IR 2026, « Calcul de l'impôt », p. 369
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000033817781
- Test : ImpotSource.Regles.Tests/QuotientFamilialParametresTests, ChargementQuotientFamilialInvalideTests ; paramètre `majorationEnfantRang3EtPlus` de `src/ImpotSource.Regles/Millesimes/2025/quotient-familial.json`
- Nature : ajout

### 2026-11-28 — J2 — Coefficient de la résidence alternée
- Valeur : moitié de la majoration du rang (rang compté après les enfants à charge exclusive)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 194 I (LEGIARTI000033817781, en vigueur depuis le 2018-01-01) a, b et c : enfants en résidence alternée comptés après les enfants à charge exclusive, moitié de la majoration du rang ; brochure pratique IR 2026, « Situation du foyer », p. 81
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000033817781
- Test : ImpotSource.Regles.Tests/QuotientFamilialParametresTests, ChargementQuotientFamilialInvalideTests ; paramètre `coefficientResidenceAlternee` de `src/ImpotSource.Regles/Millesimes/2025/quotient-familial.json`
- Nature : ajout

### 2026-11-28 — J2 — Demi-part de l'enfant invalide
- Valeur : 0,5 part (0,25 en résidence alternée)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 195 (LEGIARTI000046860994, en vigueur depuis le 2023-01-01), alinéa 2 : 0,5 part par enfant invalide à charge exclusive, moitié en résidence alternée ; brochure pratique IR 2026, « Situation du foyer », p. 80 ; brochure pratique IR 2026, « Calcul de l'impôt », p. 369 note 1
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000046860994
- Test : ImpotSource.Regles.Tests/QuotientFamilialParametresTests, ChargementQuotientFamilialInvalideTests ; paramètre `demiPartEnfantInvalide` de `src/ImpotSource.Regles/Millesimes/2025/quotient-familial.json`
- Nature : ajout

### 2026-11-28 — J2 — Part supplémentaire du veuf ayant un enfant à charge
- Valeur : 1 part
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 194 I (LEGIARTI000033817781, en vigueur depuis le 2018-01-01) (ligne « marié ou veuf ») : 1 part supplémentaire du veuf ayant un enfant à charge ; brochure pratique IR 2026, « Calcul de l'impôt », p. 369
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000033817781
- Test : ImpotSource.Regles.Tests/QuotientFamilialParametresTests, ChargementQuotientFamilialInvalideTests ; paramètre `partSupplementaireVeuf` de `src/ImpotSource.Regles/Millesimes/2025/quotient-familial.json`
- Nature : ajout

### 2026-11-28 — J2 — Majoration du parent isolé (case T)
- Valeur : 0,5 part
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 194 II (LEGIARTI000033817781, en vigueur depuis le 2018-01-01) : 0,5 part pour le parent isolé (case T) ayant au moins un enfant à charge exclusive ; brochure pratique IR 2026, « Situation du foyer », p. 79
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000033817781
- Test : ImpotSource.Regles.Tests/QuotientFamilialParametresTests, ChargementQuotientFamilialInvalideTests ; paramètre `majorationCaseT` de `src/ImpotSource.Regles/Millesimes/2025/quotient-familial.json`
- Nature : ajout

### 2026-11-28 — J2 — Majoration case T, un seul enfant en résidence alternée
- Valeur : 0,25 part (0,5 si au moins 2 enfants en résidence alternée)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 194 II (LEGIARTI000033817781, en vigueur depuis le 2018-01-01) : 0,25 part pour le parent isolé (case T) n'ayant qu'un enfant, en résidence alternée ; 0,5 part s'il en a au moins 2 ; brochure pratique IR 2026, « Situation du foyer », p. 79
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000033817781
- Test : ImpotSource.Regles.Tests/QuotientFamilialParametresTests, ChargementQuotientFamilialInvalideTests ; paramètre `majorationCaseTResidenceAlterneeSeule` de `src/ImpotSource.Regles/Millesimes/2025/quotient-familial.json`
- Nature : ajout

### 2026-11-28 — J2 — Demi-part de l'article 195 (case L, invalidité, ancien combattant)
- Valeur : 0,5 part
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 195 (LEGIARTI000046860994, en vigueur depuis le 2023-01-01), alinéas 1, 3, 4, 5 et 6 : 0,5 part par cas (case L, invalidité, ancien combattant) ; brochure pratique IR 2026, « Situation du foyer », p. 77 et 79
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000046860994
- Test : ImpotSource.Regles.Tests/QuotientFamilialParametresTests, ChargementQuotientFamilialInvalideTests ; paramètre `demiPartArticle195` de `src/ImpotSource.Regles/Millesimes/2025/quotient-familial.json`
- Nature : ajout

### 2026-11-28 — J2 — Plafond de l'avantage par demi-part
- Valeur : 1 807 € par demi-part (903,50 € par quart de part, non sourcé)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 197 I-2 (LEGIARTI000053542636, en vigueur depuis le 2026-02-21), 1er alinéa ; loi n° 2026-103 du 2026-02-19 de finances pour 2026, art. 4 I.B.2° a (JORFARTI000053508182), applicable à l'IR dû au titre de 2025 (art. 4 II.A) : 1 807 € par demi-part, moitié par quart de part ; brochure pratique IR 2026, « Calcul de l'impôt », p. 370-371
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000053542636
- Test : ImpotSource.Regles.Tests/QuotientFamilialParametresTests, ChargementQuotientFamilialInvalideTests ; paramètre `plafondDemiPart` de `src/ImpotSource.Regles/Millesimes/2025/quotient-familial.json`
- Nature : ajout

### 2026-11-28 — J2 — Plafond de l'avantage du parent isolé (case T)
- Valeur : 4 262 € pour la première part supplémentaire (2 131 € par demi-part)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 197 I-2 (LEGIARTI000053542636, en vigueur depuis le 2026-02-21), 2e alinéa ; loi n° 2026-103 du 2026-02-19 de finances pour 2026, art. 4 I.B.2° b (JORFARTI000053508182), applicable à l'IR dû au titre de 2025 (art. 4 II.A) : 4 262 € pour la première part supplémentaire du parent isolé (case T), soit 2 131 € par demi-part ; brochure pratique IR 2026, « Situation du foyer », p. 79 et 81
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000053542636
- Test : ImpotSource.Regles.Tests/QuotientFamilialParametresTests, ChargementQuotientFamilialInvalideTests ; paramètre `plafondParentIsolePremierePart` de `src/ImpotSource.Regles/Millesimes/2025/quotient-familial.json`
- Nature : ajout

### 2026-11-28 — J2 — Plafond de l'avantage de la case L
- Valeur : 1 079 €
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 197 I-2 (LEGIARTI000053542636, en vigueur depuis le 2026-02-21), 3e alinéa ; loi n° 2026-103 du 2026-02-19 de finances pour 2026, art. 4 I.B.2° c (JORFARTI000053508182), applicable à l'IR dû au titre de 2025 (art. 4 II.A) : 1 079 € pour la demi-part de la case L ; brochure pratique IR 2026, « Situation du foyer », p. 77
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000053542636
- Test : ImpotSource.Regles.Tests/QuotientFamilialParametresTests, ChargementQuotientFamilialInvalideTests ; paramètre `plafondCaseL` de `src/ImpotSource.Regles/Millesimes/2025/quotient-familial.json`
- Nature : ajout

### 2026-11-28 — J2 — Réduction complémentaire par demi-part d'invalidité ou d'ancien combattant
- Valeur : 1 801 € par demi-part si le foyer est plafonné (900,50 € par quart de part, non sourcé)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 197 I-2 (LEGIARTI000053542636, en vigueur depuis le 2026-02-21), 4e alinéa ; loi n° 2026-103 du 2026-02-19 de finances pour 2026, art. 4 I.B.2° d (JORFARTI000053508182), applicable à l'IR dû au titre de 2025 (art. 4 II.A) : 1 801 € par demi-part d'invalidité ou d'ancien combattant (195-1 c à f, 195-2 à 195-6), moitié par quart, si le foyer est plafonné ; brochure pratique IR 2026, « Calcul de l'impôt », p. 370-371
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000053542636
- Test : ImpotSource.Regles.Tests/QuotientFamilialParametresTests, ChargementQuotientFamilialInvalideTests ; paramètre `reductionDemiPartInvaliditeAncienCombattant` de `src/ImpotSource.Regles/Millesimes/2025/quotient-familial.json`
- Nature : ajout

### 2026-11-28 — J2 — Réduction complémentaire du veuf ayant un enfant à charge
- Valeur : 2 011 € si le foyer est plafonné
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 197 I-2 (LEGIARTI000053542636, en vigueur depuis le 2026-02-21), 5e alinéa ; loi n° 2026-103 du 2026-02-19 de finances pour 2026, art. 4 I.B.2° e (JORFARTI000053508182), applicable à l'IR dû au titre de 2025 (art. 4 II.A) : 2 011 € pour la part supplémentaire du veuf ayant un enfant à charge, si le foyer est plafonné ; brochure pratique IR 2026, « Calcul de l'impôt », p. 371
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000053542636
- Test : ImpotSource.Regles.Tests/QuotientFamilialParametresTests, ChargementQuotientFamilialInvalideTests ; paramètre `reductionVeufAvecEnfants` de `src/ImpotSource.Regles/Millesimes/2025/quotient-familial.json`
- Nature : ajout

### 2026-11-28 — J1 — Barème progressif de l'impôt sur le revenu (tranches et taux)
- Valeur : 0 % jusqu'à 11 600 € ; 11 % de 11 600 à 29 579 € ; 30 % de 29 579 à 84 577 € ; 41 % de 84 577 à 181 917 € ; 45 % au-delà de 181 917 € (par part)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 197 I-1 (LEGIARTI000053542636, en vigueur depuis le 2026-02-21) ; loi n° 2026-103 du 2026-02-19 de finances pour 2026, art. 4 I.B.1° (JORFARTI000053508182), applicable à l'IR dû au titre de 2025 (art. 4 II.A)
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000053542636
- Test : ImpotSource.Regles.Tests/BaremeParametresTests ; ImpotSource.Core.Tests/BaremeTests ; golden : tests/ImpotSource.Core.Tests/Golden/2025/bareme-*.json (7 cas, brochure pratique IR 2026, p. 374)
- Nature : ajout

### 2026-11-28 — J1 — Arrondi de l'impôt à l'euro le plus proche
- Valeur : euro le plus proche, fraction égale à 0,50 comptée pour 1 (MidpointRounding.AwayFromZero) ; l'impôt par part n'est pas arrondi, seul l'impôt brut l'est (après multiplication par le nombre de parts, J2)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 1657, 1 (LEGIARTI000051219510, 4e alinéa renvoyant au 1er alinéa) ; brochure pratique IR 2026, p. 372 « Règles d'arrondissement » (1 597,30 -> 1 597 ; 1 597,50 -> 1 598)
- Vérifié le : 2026-11-28 par verificateur-fiscal
- Test : ImpotSource.Core.Tests/BaremeTests (valeurs calculées depuis le barème sourcé, ex. 84 578 -> 18 477,50 -> 18 478)
- Nature : ajout
