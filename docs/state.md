# État courant — ImpotSource

_Dernière mise à jour : 2026-11-29 (J10 partie 2 : vues WPF de `ImpotSource.App`, compilées mais non exécutées ; prochain : vérification manuelle sous Windows, puis clôture de J10)_

## J0 — socle (n'attend plus que la première CI Windows)

### Fait
- Solution .NET 10 `ImpotSource.sln` : Core, Regles, Optimiseur, App (WPF) et quatre projets de tests xUnit ;
  filtre `ImpotSource.Linux.slnf` (sans App) pour la VM.
- `Directory.Build.props` : Nullable, TreatWarningsAsErrors, LangVersion latest, InvariantGlobalization (bibliothèques).
- Core : type `Montant` (decimal, sans logique fiscale) ; analyseur d'API bannies (`BannedSymbols.txt`).
- Tests d'architecture NetArchTest (11 tests verts) : pureté de Core, dépendances, aucun `System.Net` hors App,
  aucun `double`/`float` public dans Core.
- Protection des données : `.gitignore`, `tools/garde-donnees.sh`, hook `.githooks/pre-commit` (refus prouvé).
- CI Windows sur push vers `main` uniquement ; contrôle des licences NuGet (`tools/verif-licences.sh`).
- Agents : verificateur-fiscal, dev, validateur, reviewer, debugger.
- Documentation : CLAUDE.md, SPEC.md, decisions.md, CHANGELOG-FISCAL.md, LICENSE (MIT).
- Auteur des commits : adresse noreply GitHub (config git globale de la VM) ; les 8 commits initiaux ont été
  réécrits avant publication. `tools/garde-donnees.sh --indexes` (hook pre-commit) refuse tout auteur hors noreply.
- Branche `travail` poussée vers `archive` ; `origin` toujours vide.

### Reste pour clore J0
- Premier passage de la CI Windows (au premier push vers `main`, lors d'une clôture de journée demandée par Broly).

## J1 — barème progressif (CGI art. 197 I-1) : fait (commité)
- Paramètres 2025 : `src/ImpotSource.Regles/Millesimes/2025/bareme.json` (ressource incorporée) via `FabriqueParametres.Bareme(2025)`.
- Core : `Bareme.Calculer(revenuParPart, ParametresBareme)` -> impôt par part non arrondi, cotisation arrondie pour un foyer d'une seule part (`ImpotArrondiFoyerUnePart`), trace par tranche + arrondi.
- Tests : valeurs calculées (Core), sources des paramètres (Regles), 7 golden officiels brochure IR 2026 p. 374 (`Golden/2025`).
- Validation : `ParametresBareme` valide ses invariants (seuils, taux, sources) ; `FabriqueParametres.Charger` rejette tout champ manquant, date hors AAAA-MM-JJ ou millésime incohérent (`InvalidDataException`).
- `Bareme.ArrondirImpot(impot, ParametreArrondi)` : arrondi réutilisable par J2 (après × nombre de parts) ; `ImpotArrondiFoyerUnePart` ne vaut que pour un foyer d'une seule part.
- Limites : pas de quotient familial (J2) ; l'arrondi s'appliquera après multiplication par le nombre de parts en J2 ; BOFiP non vérifié (aucune référence).
- Dette J1 soldée (étape 0 de J2) : `taux`/`seuilBas` absents et tranche `null` rejetés au chargement (`InvalidDataException`, `tranches[i]…`) ; tests de bout en bout des barèmes incohérents ; `ImpotArrondiPour1Part` renommé `ImpotArrondiFoyerUnePart` ; `Montant` vs `decimal` tranché par D12 (SPEC §3 amendé).

## J2 — quotient familial et plafonnement (CGI art. 194, 195, 197 I-2) : fait (validateur OK, reviewer sans bloquant, commité)
- Paramètres 2025 : `src/ImpotSource.Regles/Millesimes/2025/quotient-familial.json` (15 paramètres sourcés, ressource incorporée) via `FabriqueParametres.QuotientFamilial(2025)` ; chargeur aussi strict que celui du barème (champ absent ou null, paramètre inconnu, date hors format, millésime incohérent, valeur incohérente : `InvalidDataException`).
- Core : `SituationFoyer` (record validé), `Parts.Calculer` (parts de base et majorations avec nature de plafond, trace), `QuotientFamilial.Calculer(revenuImposable, situation, parametres)` (I, A, avantage, plafond B, I1, réductions complémentaires, impôt retenu, UN SEUL arrondi final, trace complète) ; impôt du foyer par `Bareme.CalculerPourParts` (exact, sans division) puis `Bareme.ArrondirImpot`.
- Tests : unitaires Core (parts, plafonnement général, T, L, veuf, réduction 1 801 calculée NON SOURCÉE, quarts de part, revenu nul/négatif), Regles (valeurs, sources, chargement invalide), 18 golden `qf-*.json` (exemples officiels brochure IR 2026, impôt avant décote) et 3 golden `parts-*.json` (B05 p. 82). `GoldenBaremeTests` restreint à `bareme-*.json`.
- Limites : décote, CEHR, abattements et réductions d'impôt de droit commun (J3 et suivants) ; personnes invalides recueillies et enfants majeurs rattachés non modélisés ; aucun exemple officiel d'impôt en résidence alternée ni pour la réduction de 1 801 (tests calculés, à confirmer au simulateur au jalon J8) ; quarts de part (plafond 903,50, réduction 900,50) non sourcés ; combinaison L + invalidité du déclarant traitée comme une seule demi-part de nature invalidité (choix favorable, non sourcé) ; BOFiP toujours inaccessible (aucune référence). Voir D13.
- Corrections après revue : calcul exact sans division (`Bareme.CalculerPourParts`, seuils × N) ; art. 195 modélisé par `ConditionPersonnelle` (non-cumul 195-3/4/6, ancien combattant avec enfant rejeté) ; golden qf-* complétés des valeurs intermédiaires de la fiche (`ImpotAvecPartsAttendu`, `ImpotReferenceAttendu`, `PlafondAttendu`).

## J3 — décote, CEHR, CDHR (CGI art. 197 I-4 a, 223 sexies, 224) : fait (validateur OK, reviewer sans bloquant, commité)
- Paramètres 2025 : `decote.json` (3 paramètres), `cehr.json` (7), `cdhr.json` (8) dans `src/ImpotSource.Regles/Millesimes/2025/` (ressources incorporées, sourcés) via `FabriqueParametres.Decote/Cehr/Cdhr/Impot(2025)` ; chargeur strict mutualisé avec le quotient familial (`LireParametres` : champ absent ou null, paramètre inconnu, date hors format, millésime incohérent, valeur incohérente : `InvalidDataException`). Aucun seuil de décote en paramètre (formule du CGI) ; l'arrondi est celui du barème.
- Core : `Decote.Calculer` (I déjà arrondi, forfait 1 483 € si Marie sinon 897 €, d = min(max(0 ; forfait − 0,4525 × I) ; I), UN arrondi de I − d), `ImpotBrut.Calculer` (barème, quotient familial et plafonnement, décote ; trace concaténée ; renvoie l'impôt avant et après décote), `Cehr.Calculer` (barème personne seule / imposition commune, lissage optionnel `LissageCehr` avec motifs de refus en trace, arrondi final), `Cdhr.Calculer` (`EntreeCdhr` fournie, seuils stricts, décote CDHR, max(0 ; A − B), arrondi final), `ParametresImpot` (quotient familial + décote).
- Choix : la CEHR et la CDHR ne figurent PAS dans `ImpotBrut` : contributions distinctes de l'impôt (non réduites par la décote ; assiette = RFR, calculé en J5 ; entrées de la CDHR retraitées par l'appelant). Elles sont calculées à part et s'additionneront à l'impôt dans un futur résultat de foyer.
- Tests : Core (décote, seuils 1 982 / 3 277, limite à l'impôt, CEHR et lissage, CDHR : tests CEHR/CDHR calculés, marqués NON_SOURCE), Regles (valeurs, sources, chargement invalide), 16 golden `decote-*.json` (exemples officiels brochure IR 2026 D1 à D16) avec `GoldenDecoteTests` (D1 et D16 sur la décote seule, les autres de bout en bout). Golden J1/J2 inchangés (les motifs `bareme-*`, `qf-*`, `parts-*` n'attrapent pas `decote-*`).
- Limites : arrondi unique après décote, arrondi final de la CEHR et de la CDHR : NON SOURCÉS (inférence art. 1657, 1), à confirmer au simulateur officiel (J8) ; aucun exemple officiel pour la CEHR ni la CDHR ; forfait 1 483 € l'année du décès du conjoint : inférence ; CDHR : version de l'art. 224 applicable aux revenus 2025 (LF 2025 art. 10 IV A), modifications de la LF 2026 art. 2 réservées aux revenus 2026 et non codées, liste du IV A non codée (relecture intégrale nécessaire), personnes à charge en résidence alternée NON SOURCÉ, acompte hors périmètre ; abattement DOM (197 I-3), réductions et crédits, calcul du RFR hors périmètre ; BOFiP toujours inaccessible (aucune référence). Voir D15.

## J4 — abattements et déductions (CGI art. 83 3°, 157 bis, 158 5 a, 156 II 2°, 163 quatervicies, 193) : fait (validateur OK, reviewer sans bloquant, commité ; D17, cas V13 à V24)
- Paramètres 2025 : `abattements.json` (11 paramètres : salaires, pensions, 157 bis, arrondi art. 193) et `deductions.json` (2 : plafond de la pension à un enfant majeur, coefficient de doublement) dans `src/ImpotSource.Regles/Millesimes/2025/` (ressources incorporées, sourcés) via `FabriqueParametres.RevenuImposable(2025)` ; chargeur strict mutualisé avec `LireParametres` (champ absent ou null, paramètre inconnu, date hors format, millésime incohérent, valeur incohérente : `InvalidDataException`). `ParametresRevenuImposable` (Core) valide ses invariants (taux dans ]0 ; 1[, minimum < plafond, seuil 1 < seuil 2, montant 2 < montant 1, coefficient > 1).
- Core : modèle de foyer minimal (`RevenusPersonne` 1xJ/1xK/1xS, `VersementsPer`, `PensionEnfantMajeur`, `ChargesDeductibles`, `Foyer` ; montants entiers positifs ou nuls, sinon exception) ; fonctions pures avec trace : `DeductionSalaires`, `AbattementPensions` (individuel puis plafond du foyer), `EpargneRetraite` (avec et sans mutualisation 6QR, ordre d'imputation dans la trace), `PensionsAlimentaires`, `AbattementSpecial` (157 bis) ; `RevenuImposable.Calculer(Foyer, ParametresRevenuImposable)` (trace par personne puis foyer) et `RevenuImposable.Arrondir` (art. 193) ; surcharge `ImpotBrut.Calculer(Foyer, ParametresImpot, ParametresRevenuImposable)`. Signatures et golden J1 à J3 inchangés.
- Tests : unitaires Core calculés (tous suffixés `_NON_SOURCE` sauf validations), Regles (valeurs, sources, chargement invalide), golden `per-01`, `per-02` (exemple officiel E1 BR-CHG p. 233-234), `arrondi-193-01` (exemple officiel E4 BR-CALC p. 372) et `simulateur-foyer-01` (simulateur officiel, D16 cas V04, de bout en bout depuis 1AJ = 111 111).
- Limites : minimum spécifique des demandeurs d'emploi non codé (introuvable dans les sources) ; frais réels supérieurs aux salaires imputés sur les autres revenus du foyer (inférence non sourcée) ; aucune répartition du plafond de 4 439 € entre pensionnés (seul le net du foyer est calculé) ; arrondis par élément (art. 193) appliqués par inférence de « éléments ayant concouru » ; hors périmètre : art. 196 B (personnes rattachées), majoration de 25 % des pensions, forfaits d'hébergement, CSG calculée sur 2DF, déficits antérieurs, 6DD, revenus des capitaux et fonciers, cases 1AA/1GB/1AP ; divergence PER : LF 2026 art. 10 (report porté de 3 à 5 ans, date d'application inconnue) vs brochure (3 ans) ; BOFiP toujours inaccessible (aucune référence).
- Corrections après revue J4 (non commité) : référence dédiée « CGI art. 156 ; BR-CALC p. 379-380 ; BR-CHG p. 225 et 235 » pour les lignes de foyer (plancher, brut global, limitation, net global) au lieu de l'art. 83 3° ; validation des montants conservée par `with` (mot-clé `field`) ; listes du foyer et des pensions en lecture seule (`Array.AsReadOnly`) ; base de la ligne « Revenu imposable » = net global − abattement spécial ; abattement 157 bis sans arrondi inutile et nombre de bénéficiaires dans le libellé (colonne Taux à 0) ; trace de la pension à plafond doublé citant aussi la référence du coefficient ; tests de bornes 44 380 / 44 390 / 44 400 et 145 560 ; `FraisReels` renseigné (même 0) = option frais réels, documenté (null = déduction forfaitaire).
- Correctif V55 (D19) : des frais réels (1AK) ne remplacent la déduction forfaitaire (après minimum et plafond, par personne) que s'ils lui sont supérieurs ; 1AK à 0 conserve le forfait (corrige D17 A3) ; ligne de trace explicative ; golden `simulateur-verdicts-V55` et `V55b`, tests `FraisReelsV55Tests` (V02, V03, V05, V06, V07 avec 1AK) ; comparaison après minimum/plafond et par personne non sourcée (`NON_SOURCE`) ; tests : 919 (Architecture 11, Regles 315, Core 593) ; cas non sourcés : V57.

## J5 — revenus catégoriels, PFU, RFR, prélèvements sociaux (CGI art. 200 A, 158 3 2°, 32, 156 I 3°, 1417 IV, 223 sexies, 224 ; CSS L136-8) : fait (validateur OK, reviewer sans bloquant ; D18, cas V25 à V54)
- Paramètres 2025 : `rcm.json` (2), `plus-values.json` (1), `foncier.json` (3), `prelevements-sociaux.json` (5), `rfr.json` (1) dans `src/ImpotSource.Regles/Millesimes/2025/` (ressources incorporées, sourcés) via `FabriqueParametres.Rcm/PlusValues/Foncier/PrelevementsSociaux/Rfr/Categories/Foyer(2025)` ; chargeur strict existant (`LireParametres`). Le taux du PFU (12,8 %) n'existe qu'une fois (`rcm.json`) ; `plus-values.json` ne porte que l'absence d'abattement au PFU (valeur 0, art. 200 A 1 A 2°) ; `rfr.json` ne porte que le coefficient de réintégration des abattements (1, art. 1417 IV 1°). Les records Core (`ParametresRcm`, `ParametresPlusValues`, `ParametresFoncier`, `ParametresPrelevementsSociaux`, `ParametresRfr`, agrégés dans `ParametresCategories` puis `ParametresFoyer`) valident leurs invariants.
- Core, modèle : `Foyer` étendu par paramètres optionnels (`capitaux`, `plusValues`, `fonciers`) ; records `RevenusCapitaux` (2DC, 2FU, 2TS, 2TR, 2CG, 2BH, 2DF, 2CK, 2CA, 2OP), `PlusValuesMobilieres` (3VG, 3SG, 3VH), `RevenusFonciers` (4BE, 4BA, 4BB, 4BC, 4BD) : montants entiers positifs ou nuls ; rejets : 3SG sans 2OP, micro (4BE) cumulé avec le réel (4BA, 4BB, 4BC), 2BH + 2CG + 2DF supérieur au total des RCM ; 4BE supérieur à 15 000 et 4BC supérieur à 21 400 rejetés au calcul (paramètres du millésime).
- Core, calcul (fonctions pures, trace complète) : `CalculRcm`, `CalculPlusValues`, `CalculFoncier`, `Pfu`, `PrelevementsSociaux`, `Rfr`, `ImpotFoyer.Calculer(foyer, ParametresFoyer, rfr?, lissage?)` (barème, PFU, CEHR, CDHR, crédit 2CK, impôt net négatif = restitution, RFR, PS). `RevenuImposable.Calculer(foyer, paramètres, catégories?)` : revenu brut global = salaires nets + pensions nettes + RCM et plus-values au barème + foncier net ; CSG déductible calculée ajoutée aux charges avec 6DE ; un foyer sans revenus catégoriels donne la même trace qu'en J4. CEHR sur le RFR calculé ou fourni ; CDHR : R = RFR − abattement de 40 %, B = impôt après décote + PFU + CEHR de droit commun arrondie + 1 500 € par enfant (exclusif ou en résidence alternée) + 12 500 € en imposition commune, avant 2CK.
- Correction CDHR (sourcée par le simulateur, V41a et V41b) : A est arrondi à l'euro avant A − B et B est composé de montants entiers (PFU, CEHR) ; `EntreeCdhr` reçoit un champ optionnel `PrelevementForfaitaireUnique`. Deux tests J3 NON_SOURCE changent (`Cdhr_NON_SOURCE_plafond_de_decote_inclus_et_continuite` : A = 66 000 au lieu de 66 000,20 ; `…arrondi_a_l_euro_0_50_compte_pour_1` remplacé par `…a_arrondi_a_l_euro_0_50_compte_pour_1_avant_la_difference`) ; aucun golden modifié.
- Correction décote (sourcée par le simulateur, V08) : la décote est arrondie à l'euro (0,50 compté pour 1) avant soustraction, impôt après décote = I − arrondi(d) ; `ResultatDecote.Decote` est désormais entière ; trace enrichie (décote avant arrondi, arrondi, impôt après décote) ; `GoldenDecoteTests` compare la décote arrondie du golden (JSON figés inchangés) ; golden `simulateur-verdicts-V08-decote-arrondie.json` ; décision D19 (cas non sourcés : V56).
- Tests : 876 à la clôture de J5 (Architecture 11, Regles 315, Core 550) ; 901 après le correctif V08 (Core 575), 919 après le correctif V55 (Core 593) dont 40 golden `simulateur-j5-*.json` (37 calculs et 3 refus « Calcul impossible » V27-refus, V37 et V48, devenus des tests de rejet) portés par `GoldenSimulateurCategoriesTests` (motif `simulateur-j5-*` distinct de tous les motifs existants, vérifié par test dans les deux sens) ; golden J1 à J4 inchangés.
- Lectures confirmées ou corrigées par le simulateur (V46 à V53b) : abattement de 40 % sur 2DC + 2FU ; CSG déductible de 2BH + 2DF avec l'option seulement ; 3SG supérieur à 3VG refusé ; 2CA plafonné sans déficit et ignoré sans option ; RCM et plus-values en un seul groupe CSG-CRDS ; déduction PER réintégrée au RFR = part effective après limitation (CSG imputée en premier, puis pensions, puis PER) ; PFU des RCM et plus-values avec un seul arrondi sur la somme (V54).
- Lectures encore NON SOURCÉES (cas ouverts, dont V11 et V51) : ordre CSG, pensions alimentaires, PER (pensions non testées) ; CEHR de droit commun (sans lissage) dans B de la CDHR ; R de la CDHR = RFR − abattement de 40 % (art. 224 II 1°), non discriminant en V51, à tester sur un cas redevable.
- Limites : réductions et crédits d'impôt (J6), prélèvement à la source (J7), BIC/BNC/LMNP, 2AB, 3SL, 3UA, 3VA, prélèvements libératoires, déficits de RCM reportables, déficit global reportable (plancher du revenu brut global à 0) ; BOFiP toujours inaccessible (aucune référence).

## (réalisée) J4 — abattements et déductions : plan initial
1. verificateur-fiscal : fiche sourcée (CGI art. 83 3°, 158 5 a, 154 quinquies, 156 II, 163 quatervicies) + cas chiffrés officiels.
2. dev : test rouge, code minimal, vert, refactor ; le revenu imposable (entrée de `ImpotBrut`) sera alors calculé à partir des revenus catégoriels (J5).
3. Avant J5 : relire intégralement la liste du IV A de l'art. 224 si la CDHR doit être calculée de bout en bout.

## (réalisée) J5 — revenus catégoriels, RFR et CSG : plan initial
1. (fait) J4 validé et relu ; arbitrages consignés en D17 ; cas non sourcés inscrits (V13 à V24 de `docs/fiscal/a-verifier-simulateur.md`) ; cas V01 à V24 à passer au simulateur officiel (V04 confirmé, D16).
2. verificateur-fiscal : fiche sourcée des revenus fonciers, des capitaux mobiliers, des plus-values et autres catégories ; revenu fiscal de référence (assiette de la CEHR/CDHR) ; CSG déductible calculée sur 2DF.
3. dev : étendre `RevenuImposable` (revenus catégoriels dans `Foyer`), calculer le RFR et brancher la CEHR/CDHR ; avant tout calcul de CDHR de bout en bout, relire intégralement la liste du IV A de l'art. 224.

## (réalisée) Prochaine étape : J6 — réductions et crédits d'impôt
0. (fait) Correctifs V08 (décote arrondie) et V55 (frais réels) consignés en D19 ; cas ouverts : V11 (non vérifiable), V22 (non concluant), V56 et V57 (non sourcés), V51 (R de la CDHR).
1. commit du lot J5 (4 lots : paramètres Regles, Core, golden, docs) puis `git push archive travail` sur demande ; D18 et V25 à V54 sont consignés.
2. verificateur-fiscal : fiche sourcée des réductions d'impôt (dons, emploi à domicile, garde d'enfants, frais de scolarité, PME, investissements locatifs, etc.) et des crédits d'impôt, ordre d'imputation, plafonnement global des niches fiscales ; relecture intégrale de la liste du IV A de l'art. 224 (à coder avec les réductions et crédits) ; cas chiffrés officiels ou résultats du simulateur.
3. dev : réductions et crédits dans `ImpotFoyer` (impôt avant crédits déjà exposé, crédit 2CK déjà imputé) ; vérifier que la CDHR reste calculée avant imputation des crédits.

## Première CI Windows (2026-11-28) : KO sur les licences NuGet, diagnostic (non corrigé)
- Run 46165410832 (commit `cbef3eb` sur `origin/main`) : construction, tests (919 : Architecture 11, Regles 315, Core 593) et garde des données VERTS sous Windows ; seule l'étape « Vérification des licences NuGet » échoue (exit 1, aucune sortie, ~1 s).
- Cause probable (debugger, reproduite sous Linux avec un `jq` simulé en CRLF, non confirmée sur le runner) : le `jq.exe` natif de `windows-latest` écrit en CRLF ; le `\r` reste collé au chemin du paquet, `find` ne trouve pas le dossier, et son échec dans l'affectation `nuspec="$(find … | head -1)"` arrête le script en silence sous `set -e` et `pipefail` (`2>/dev/null` masque l'erreur ; la branche « .nuspec introuvable » n'est jamais atteinte, défaut latent aussi sous Linux).
- Correctif recommandé (à confier à dev, jalon suivant, dans `tools/verif-licences.sh`) : (1) `tr -d '\r'` sur toutes les sorties de `jq` (`packageFolders` et `@tsv`) ; (2) rendre l'échec de `find` non fatal (`{ find … || true; } | head -1`) pour afficher le KO ; (3) option : `trap … ERR` affichant la ligne. Vérifier : script OK sous Linux et avec un `jq` CRLF simulé (« OK (16 paquets) »).
- Première CI verte : non atteinte. À relancer après correctif (nouvelle clôture).
- Correctif appliqué (étape 0 de J6, 2026-11-28) dans `tools/verif-licences.sh` : `tr -d '\r'` sur les sorties de `jq`, échec de `find` non fatal (KO « .nuspec introuvable » explicite), `trap … ERR` affichant la ligne. Preuve Linux avec un `jq` simulé en CRLF : script d'origine rouge (exit 1, silencieux), script corrigé vert (« verif-licences : OK (16 paquets) ») ; `jq` normal vert ; nuspec introuvable simulé : KO explicite par paquet, exit 1. Confirmation sous Windows à la prochaine clôture.

## Étape 0 de J6 (2026-11-28)
- Tâche A : correctif de `tools/verif-licences.sh` (voir section « Première CI Windows »).
- Tâche B1 : la décote utilise `Bareme.ArrondirImpot` (paramètre d'arrondi sourcé, CGI art. 1657, 1) ; `Bareme.ArrondirImpot` s'appuie sur `Montants.Euro`, seule implémentation de l'arrondi à l'euro. Aucun golden modifié, comportement inchangé.
- Tâche B2 : `LigneTrace` porte un `Code` stable (défaut vide, `CodesTrace`) ; les tests de la décote filtrent sur le code. Les autres tests filtrant sur `Libelle` seront convertis au fil de l'eau (EpargneRetraite, CategoriesCalcul, RevenuImposable(Categories), Cehr, Cdhr(J5), DeductionSalaires, AbattementPensions, PensionsAlimentaires, AbattementSpecial, PrelevementsPfuRfr, ImpotFoyer).
- Tests après étape 0 J6 : 919 (Architecture 11, Regles 315, Core 593).

## J6 — réductions et crédits d'impôt (CGI art. 200, 199 sexdecies, 200 quater B, 199 quater F, 199 quater C, 200-0 A, 1657 1 bis, 1665 bis) : fait (validateur et reviewer passés, retouches après revue appliquées ; D20, cas V58 à V76)
### Fait
- Paramètres 2025 : `reductions-credits.json` (26 paramètres sourcés, ressource incorporée) via `FabriqueParametres.ReductionsCredits(2025)` et `Foyer(2025)` ; chargeur strict existant (`LireParametres`) ; `ParametresReductionsCredits` (Core) valide ses invariants (taux dans ]0 ; 1[, plafonds croissants, entiers pour la durée et l'âge, arrondi du barème, année des revenus).
- Core, modèle : `Foyer` étendu par le paramètre optionnel `reductionsCredits` (record `ReductionsCreditsFoyer` : 7UD, 7UQ, 7UF, 7XS à 7XY, 7DB, 7DR, 7DQ, 7DG, 7DL, 7GA à 7GG, 7EA à 7EG, 7AC, 7AE, 8EA, 0DA, 0DB) ; montants entiers positifs ou nuls ; rejets : nombre de cases de garde ou de scolarité supérieur au nombre d'enfants correspondants, 7AE et 0DB hors couple.
- Core, calcul : `Dons`, `SalarieDomicile`, `FraisGarde`, `FraisScolarite`, `CotisationsSyndicales`, `PlafonnementGlobal` (fonctions pures, un arrondi par dispositif via `Montants.ArrondirDispositif`), `ReductionsCredits.Calculer(foyer, revenu, impotApresDecote, paramètres)` (réductions scolarité puis dons limitées à l'impôt après décote, crédits, plafonnement global) ; `ImpotFoyer.Calculer` : impôt avant crédits (réductions et excédent du plafonnement inclus), crédits 2CK + J6, impôt net, seuil de 61 €, restitution, solde avec 8EA ; `ResultatImpotFoyer` enrichi (champs existants conservés) ; lignes de trace avec `Code` stable (`CodesTrace`) et référence.
- Correction CDHR : B calculé après réductions et crédits J6 (2CK toujours exclu), corrige D18 A7 (V62a, V62b).
- Golden : 44 fichiers `simulateur-j6-*.json` (41 cas du cahier des charges + 3 cas de borne du seuil de 61 €, V76) (`GoldenSimulateurJ6Tests`, motif distinct vérifié dans les deux sens), foyers fictifs ; aucun golden existant modifié.
- Tests : 1 166 (Architecture 11, Regles 433, Core 722).
- Retouches après revue : borne du seuil de 61 € « strictement inférieur » sourcée au simulateur (V76, 3 golden `S61-borne-*`, rouge prouvé en inversant `<` en `<=`) ; tests de bornes NON_SOURCE (plafonnement 10 000, limites de 20 % et 1 %, plafond de 12 000) ; libellés de trace construits à partir des paramètres ; référence de la ligne « Restitution » (art. 1965 L) ; préfixe de la ligne « Réductions perdues » ; SPEC : périmètre couvert déplacé au § 2.
- Cas inscrits : V58 à V67 (confirmés ou infirmés), V76 (borne du seuil, confirmée), V68 à V75 non sourcés (`docs/fiscal/a-verifier-simulateur.md`).

### Limites
- Hors v1 : liste en SPEC § 10 (dispositifs d'investissement, outre-mer, 7UH et dons annexes, sous-plafonds des services à la personne, avance immédiate 7HB, 7AG, crédits sur revenus étrangers).
- Seuil de restitution de 8 € non appliqué (le simulateur ne l'applique pas, V61c).
- 0DA absent : le moteur compte « moins de 65 ans », le simulateur « plus de 65 ans » (V74) ; 0DA non relié à `RevenusPersonne.PlusDe65Ans` (157 bis).
- Non sourcés : arrondi des dons (V68), assiette des 20 % avec 157 bis (V69), report et ordre d'imputation des reports (V70), B de la CDHR négatif et plafonnement dans B (V71), arrondi des cotisations syndicales (V72), 8EA avec restitution ou sous le seuil (V73), contrôles du nombre de cases (V75).
- Écart à noter : 41 golden de cas au lieu des 40 annoncés (SAD-age-1960, 1961 et SAD-65 sont trois fichiers), plus 3 golden de borne.
- Résultats hors prélèvements sociaux (V43 : pas de seuil de 61 € sur les PS) ; PAS (8HV, 8HW) : J7 ; BOFiP toujours inaccessible (aucune référence).

## (réalisée) Prochaine étape : J7 — prélèvement à la source (PAS)
1. verificateur-fiscal : fiche sourcée du taux de prélèvement, des acomptes et de la régularisation (8HV, 8HW, taux personnalisé, individualisé, neutre), cas chiffrés officiels ou simulateur.
2. dev : PAS dans `ImpotFoyer` (solde avec 8EA déjà en place), tests d'abord.
3. (réalisé) Validation de J6 par le validateur et le reviewer.

## Étape 0 de J7 (2026-11-28)
- Tâche : correctif de `tools/verif-licences.sh`. Un échec de `jq` (JSON invalide, plantage) était ignoré par la substitution de processus et le script finissait sur « OK (0 paquets) » (exit 0). Désormais : `set -Eeuo pipefail` ; sorties de `jq` (`packageFolders`, `libraries`) capturées par des commandes dont le code de retour est vérifié (message et exit 2) ; exit 2 si aucun paquet n'a été vérifié. Comportement CRLF conservé. Vérifié avec un faux `jq` (échec, vide, CRLF) et en nominal (16 paquets).
- V61 vérifié : golden `simulateur-j6-V61a-restitution-sous-le-seuil.json` et `simulateur-j6-V61c-restitution-de-7-euros.json` verts (GoldenSimulateurJ6Tests, 47 tests verts), aucun correctif.

## J7 — prélèvement à la source (CGI art. 204 A à 204 N, 1663 C) : codé (cas V77 à V87, D21)
### Fait
- Paramètres 2025 : `pas.json` (10 paramètres sourcés et 6 grilles de taux par défaut : 3 zones × grilles 2025 du 2026-01-01 et LF 2026 du 2026-05-01, 20 lignes chacune) dans `src/ImpotSource.Regles/Millesimes/2025/` (ressource incorporée) via `FabriqueParametres.Pas(2025)` et `Foyer(2025)` ; chargeur strict existant (`LireParametres` pour les paramètres, lecture contrôlée des grilles : zone, date, source, lignes) ; `ParametresPas` et `GrilleTauxNeutre` (Core) valident leurs invariants (bornes et taux strictement croissants, taux dans [0 ; 1[, une grille par zone). Le taux des PS fonciers (17,2 %) n'est pas dupliqué : somme des trois taux de `prelevements-sociaux.json`. Le seuil de 61 € vient de `reductions-credits.json`.
- Core, modèle : `Foyer` étendu par le paramètre optionnel `prelevementSource` (record `PrelevementSourceFoyer` : 8HV, 8IV, 8HW, 8IW, 8HX, 8IX, indicateur `ImpotNulDeuxDernieresAnnees` pour l'art. 204 H II) ; montants entiers positifs ou nuls ; 8IV, 8IW, 8IX réservés aux couples. `ParametresFoyer` porte `Pas` (optionnel : null = PAS non calculé).
- Core, calcul (fonctions pures, trace avec codes stables) : `TauxPas.CalculerFoyer` (A, B, C, D = 0, E, F, taux), `TauxPas.CalculerIndividualise` (art. 204 M : réutilise `QuotientFamilial.CalculerPourParts`, `ImpotBrut.CalculerPourParts`, `Parts.Moitie` et `Decote`, sans règle dupliquée), `TauxPas.TauxNeutre` (grille choisie selon année et mois, aucune horloge), `Acomptes.Calculer` (mensuel IR et PS arrondis par ligne, trimestriel ; seuil de 5 € NON appliqué, V87), `Modulation.Calculer` (taux modulé par le même moteur, baisse admise si l'écart dépasse 5 %), `RegularisationPas.Calculer` (solde, restant à payer avec les PS), `PrelevementSource.Calculer` (assemblage) ; `ImpotFoyer.Calculer` expose `ResultatImpotFoyer.PrelevementSource` si les paramètres du PAS sont fournis, sans rien modifier de l'impôt (sa trace reste inchangée ; celle du PAS est dans `ResultatPrelevementSource.Trace`).
- Golden : 38 fichiers `simulateur-j7-*.json` (V87, V87b, V87c, puis V77, V78, V78b, PFU, FR, PEN, DEC, S82, S97, V79, B60, B62, RED, HR, V80, V80b, ENF, I3, I4, I5, MIX, V82, AC1, AC2, AC3, AR10014, AR10021, AR10112, R1 à R7), `GoldenSimulateurJ7Tests` (motif distinct vérifié dans les deux sens) ; aucun golden existant modifié ; tous passent sans correction de la règle.
- Constat porté par le golden I5 : dans le taux individualisé de l'autre conjoint, les taux déduits sont les taux non arrondis E / F (9,8 % arrondi donnerait 9,7 %, le simulateur affiche 9,8 %).
- Tests : 1 425 (Architecture 11, Regles 529, Core 885).
- Cas inscrits : V77 à V85 (confirmés ou ouverts), V86 et V87 (inscrits au codage) dans `docs/fiscal/a-verifier-simulateur.md` ; CHANGELOG fiscal : 20 entrées.

### Limites
- Non simulables, tests `_NON_SOURCE` : modulation (seuil de 5 % et pondération 2/3 – 1/3 issus de la paraphrase Légifrance), taux nul de l'art. 204 H II (RFR de l'année des revenus utilisé, indicateur saisi), acompte trimestriel, date d'effet des grilles LF 2026 au 1er mai 2026 (V81, inférence).
- Taux individualisés : conjoint faible = revenus propres nets les plus faibles (déclarant 2 en cas d'égalité) ; moitié des charges et du 157 bis imputée au conjoint faible, abattement des pensions réparti au prorata, revenus des personnes à charge traités comme communs (NON SOURCÉ, aucun golden).
- Hors v1 : crédit d'impôt étranger (D = 0), BIC / BNC et acomptes correspondants, abattement d'un demi-SMIC des CDD de moins de 2 mois, majoration de 11 % des revenus de l'art. 204 C soumis à la grille, bornes proportionnelles des périodes autres que mensuelles, majoration de l'art. 1729 G, indicateur du solde supérieur à 300 € (art. 1663 B), grilles des millésimes autres que 2025.
- Régularisation : l'avance 8EA reste dans le solde (comme en J6, NON SOURCÉ avec le PAS) ; les PS ne sont pas compensés avec un remboursement d'impôt ; aucun seuil de 8 € (R4).
- 0DA non relié à `RevenusPersonne.PlusDe65Ans` (V74) : les golden PEN et MIX portent `PlusDe65Ans` explicitement.
- BOFiP toujours inaccessible (aucune référence BOFiP).

## Prochaine étape : J8 — golden contre le simulateur officiel
1. commit du lot J7 puis `git push archive travail` sur demande (D21 adoptée dans decisions.md).
2. J8 : passer au simulateur officiel les cas ouverts de `docs/fiscal/a-verifier-simulateur.md` qui sont vérifiables (V11, V22, V51, V56, V57, V68 à V75, V81 non simulable) et transformer les confirmations en golden `simulateur-*` ; relire l'écart V74 (0DA absent).

### Retouche J7 (KO orchestrateur, V87)
- Le simulateur n'applique pas le seuil de 5 € (1663 C) à l'acompte affiché (V87 : 6 €, V87b et V87c : 3 €). Golden V87, V87b, V87c ajoutés (rouge prouvé : attendu 3, moteur 0), puis `Acomptes` n'applique plus le seuil ; `seuilVersementAcompte` reste dans `pas.json` « non appliqué ». V87 mis à jour (lecture infirmée), CHANGELOG fiscal amendé. Golden V80b : texte Source précisé (forfait 897 €, impôt 126). Tests : 1 420.
- Retouches après revue (reviewer) : messages sans dépendance à la culture (test th-TH rouge puis vert), lignes de trace des taux individualisés nuls et de `Parts.Moitie` dotées de codes (constantes de `CodesTrace`), détail du conjoint faible nul quand les taux individualisés sont nuls, grilles de `pas.json` rejetant les clés inconnues, références « paraphrase, à confirmer » de la pondération, seuil de 61 € du conjoint faible ajouté aux points non sourcés de V80. Tests : 1 425 (Architecture 11, Regles 529, Core 885).

## Étape 0 de J8 (2026-11-28) — reliquats non bloquants du reviewer J7
- A : le détail du conjoint faible n'est plus construit par découpage de chaîne. Constantes `CodesTrace.ConjointFaibleImpotA`, `…RevenusB`, `…RevenusC`, `…CreditD`, `…NumerateurE`, `…DenominateurF`, `…Taux` (valeurs inchangées, « pas.conjoint-faible.* ») et ensemble `CodesTrace.CodesConjointFaible` ; correspondance par `switch` explicite dans `TauxPas` (exception pour un code inconnu) ; `PrefixeConjointFaible` supprimé. Test : chaque ligne du détail porte un code connu (aucun « pas.* » brut du taux de foyer, aucun code vide).
- B : libellé de la ligne « Conjoint aux revenus propres les plus faibles : déclarant N » raccourci ; Base = revenus propres nets du conjoint faible, Montant = numéro (1 ou 2) du déclarant (documenté dans le code et testé sur Code, Base et Montant). Aucun test ne filtrait sur ce libellé.
- C : ponctuation ajoutée dans le statut du cas V80 (`a-verifier-simulateur.md`).
- D : test [Theory] de la date de la grille dans la trace du taux neutre sous fr-FR, en-US, th-TH (mois de février et de juin, jamais 2569). Rouge prouvé en retirant temporairement `InvariantCulture` de la ligne (th-TH : 2 échecs), restauré. (`CultureInfo.CurrentCulture` est interdit par l'analyseur d'API bannies : le rouge a été obtenu par interpolation implicite.)
- Rouges par assertion (changement temporaire de `TauxPas.cs`, restauré) : A, une branche du `switch` renvoyant le code brut `pas.impot-a` donne `Expected: 7 / Actual: 6` ; B, Base = revenus du conjoint fort donne `Expected: 18000 / Actual: 72000` ; D, voir ci-dessus (2 échecs th-TH).
- Tests : 1 433 (Architecture 11, Regles 529, Core 893).

### Note pour J9 (coût du PAS)
Le PAS (taux de foyer, taux individualisés qui recalcule un impôt par `ImpotBrut.CalculerPourParts`, acomptes, régularisation) est recalculé à chaque appel de `ImpotFoyer.Calculer` dès que `ParametresFoyer.Pas` est fourni. L'optimiseur (J9), qui appellera le moteur sur de nombreuses variantes, devra mesurer ce coût et pouvoir s'en passer (paramètres sans PAS, ou calcul du PAS à la demande).

## J8 — golden complets contre le simulateur officiel : fait (D22, docs/fiscal/campagne-j8.md)
- Outil `tools/simulateur/` (Python 3, bibliothèque standard, hors solution, exclu de la CI) : interrogation de `cgi-bin/calc-2026.cgi` (une requête à la
  fois, 2 s au moins entre deux, arrêt au premier code HTTP anormal), extraction de tous les champs nommés de la page de résultat, écriture des golden ;
  générateur des foyers aléatoires (graine 20261128).
- Jeux de foyers écrits avant interrogation (`tools/simulateur/foyers/`) : 30 types, 39 bornes, 20 aléatoires, 18 cas Vxx, 15 foyers discriminants
  ajoutés par le debugger ; 122 golden `simulateur-j8-*.json` (2 refus V75a, V75b).
- `GoldenCampagneJ8Tests` : tous les champs comparés sans tolérance, attendus nuls (hors v1) ou écartés avec justification ; un champ inconnu échoue ;
  contrôle que chaque golden reprend un foyer du jeu ; tests de capture `DivergenceJ8D1Tests` à `DivergenceJ8D7Tests`.
- Divergences : 20 foyers en écart au premier passage (107 golden), 6 divergences du moteur corrigées (D1 régularisation et compensation des PS, D2 taux
  individualisés arrondis et revenus égaux, D3 critère de A, D4 arrondi des dons par taux, D5 B de la CDHR non plafonné, D6 PS sous 61 €), 1 erreur de
  correspondance du test (D7, NAPTIR). Aucune divergence inexpliquée : millésime revenus 2025 « vérifié » (SPEC § 2).
- Cas statués : V51, V56, V57, V72, V73, V75 confirmés ; V68, V71 infirmés et corrigés ; V80 et V84 (points non sourcés) corrigés ; V43 précisé ; V69 non
  discriminant ; V11, V22, V70, V81, V83, V85, V86 toujours non vérifiables ; nouveaux cas V88, V89.
- Tests : 1 593 (Architecture 11, Regles 529, Core 1 053).
- Remarques non bloquantes de la revue de l'étape 0, reportées : nom périmé `Lignes_du_conjoint_faible_prefixees_par_la_constante`, `CodesConjointFaible`
  à exposer en `FrozenSet`, sens de la colonne Montant (numéro de déclarant) de la ligne du conjoint faible, fin de phrase du statut V80.

## Prochaine étape : J9 — optimiseur
1. Mesurer le coût du PAS recalculé à chaque appel (note de l'étape 0 de J8) et prévoir un calcul sans PAS pour les variantes.
2. Optimiseur : moteur appelé sur des variantes, aucune règle propre (SPEC § 3).


## Étape 0 de J9 (2026-11-28) — reliquats non bloquants du reviewer J8
Remarques non bloquantes de la revue J8, consignées avant traitement :
1. `DivergenceJ8D7Tests` vérifie la correspondance du test de campagne (`Compares["NAPTIR"]`), pas le moteur : il doit vérifier le moteur (impôt net
   avant seuil, montant mis en recouvrement, régularisation) avec un rouge prouvé si le moteur est faussé.
2. Les 7 fichiers de capture `DivergenceJ8D1Tests` à `DivergenceJ8D7Tests` dupliquent `Cas`, `Rejouer` et les paramètres : factoriser sans changer
   aucun golden.
3. CDHR dans `GoldenCampagneJ8Tests` : les montants intermédiaires (IMPCDHR, COTTAUX, DECCDH, COTCDH) ne sont contrôlés que dans le champ
   d'application de la contribution, et les champs absents de la page ne sont pas tous attendus nuls explicitement.
4. D22 cite « CGI art. 1663 B » pour la compensation de la régularisation : référence à vérifier sur Légifrance ; la règle D6 (PS sous 61 €) n'a aucun
   texte admis et ne suit que le simulateur, ce qui doit être dit explicitement.
5. SPEC § 2 : le statut « vérifié » du millésime 2025 ne mentionne pas les cas restés ouverts ou non vérifiables (V11, V22, V70, V81, V83, V85, V86,
   V88, V89).
6. `tools/simulateur` : agent utilisateur à rendre explicite et générique (nom de l'outil et version), sans donnée personnelle.

### Étape 0 de J9 : traitement des reliquats (2026-11-28)
- Reliquat 1 : `DivergenceJ8D7Tests` vérifie le moteur seul (V73b, D7a), sans réflexion ; rouge prouvé en faussant le montant mis en recouvrement
  (`Expected: 0 / Actual: 46`).
- Reliquat 2 : `CasJ8` (paramètres, `Cas`, `Rejouer`) et `SaisieCases` (saisie en cases → `Foyer`, autonome, liable depuis d'autres projets de tests)
  factorisés ; aucun golden modifié.
- Reliquat 4 : décision D23 (1663 B inexact pour la compensation IR / PS, simulateur seul ; D6 sans texte admis, simulateur seul ; CSS L136-6 III
  signalé, hors sources admises, pour décision de Broly).
- Reliquat 5 : SPEC § 2 liste les cas ouverts ou non vérifiables.
- Reliquat 6 : agent utilisateur `ImpotSource-simulateur-golden/1.0 (outil de test, foyers fictifs)`.
- Divergence J8-D8 (D23) : B de la CDHR inclut l'excédent du plafonnement global (cas D8a, B33) ; correctif dans `ImpotFoyer`
  (`impotRetenuDansB`) ; test de capture `DivergenceJ8D8Tests` ; `Cdhr.Calculer` expose B et 20 % × R hors champ (informatif : `Applicable`, A et
  contribution inchangés). Golden `simulateur-j8-D8a` : 123 golden J8.
- Reliquat 3 : `GoldenCampagneJ8Tests` compare IMPCDHR, COTTAUX (partie entière hors champ : le simulateur tronque à l'affichage), DECCDH et COTCDH
  (nuls hors champ) sur tous les golden ; tout champ comparé absent de la page est attendu nul, sauf NAPTIR, NAPTIRNET, NAPCRP, PSNET, PRELPS, PREVSOCNET,
  comparés à leur équivalent lu sur la même page (`AbsentsEquivalents`, justification écrite ; règle d'affichage exacte du simulateur non établie).


## J9 — optimiseur : socle codé, jeu de foyers prêt pour le simulateur
- Architecture : `Optimiseur_contient_des_types_a_analyser`, `Optimiseur_ne_depend_pas_d_App`, `Optimiseur_ne_depend_pas_de_l_espace_de_noms` (System.IO, System.Net) ;
  `Core_ne_depend_d_aucun_autre_projet` couvre Core -> Optimiseur. Analyseur d'API bannies dans `src/ImpotSource.Optimiseur` (+ `Parallel`).
- Core : `VersementsPer.PlafondDisponible`, `ResultatRegularisation.PrelevementsSociauxDus` (aucun résultat modifié).
- Optimiseur (D24) : `Optimiseur.Optimiser(EntreeOptimisation, ParametresFoyer)` ; leviers frais réels par déclarant, 2OP / PFU, micro-foncier / réel ;
  classement par total payé (`ResultatRegularisation.ImpotDu` + prélèvements sociaux dus) puis identifiant ordinal ; effets marginaux dons 7UF et PER 6NS / 6NT hors classement.
  `Dons.Calculer` renseigne `ResultatDons.Limite` même sans don saisi (autres montants et trace inchangés) : le plafond des dons est lu sur la situation saisie, max(0 ; Limite − Base66Brute), sans sonde.
- Performance (Release, médiane) : `ImpotFoyer.Calculer` 0,094 ms avec PAS, 0,048 ms sans ; optimisation complète (16 variantes + 39 points marginaux) 6,3 ms : aucune optimisation du PAS.
- Jeu `tools/simulateur/foyers/optimiseur.json` (21 foyers, campagne J9), vérifié par `JeuFoyersSimulateurTests` ; `simulateur.py interroger` accepte `--prefixe` et `--campagne`.
- Prochaine étape : interroger le simulateur (préfixe `simulateur-j9-`), golden et tests de campagne J9, cas non sourcés en Vxx.

### J9 — phase 2 : golden du simulateur et mesures
- Mesures (Release, médiane) : `ImpotFoyer.Calculer` 0,094 ms avec PAS, 0,048 ms sans ; optimisation complète 6,3 ms (16 variantes, 39 points) : aucune optimisation du PAS.
- 21 golden `simulateur-j9-OPT*.json` (dont un refus, OPT3d) : égaux au moteur (`GoldenCampagneJ8Tests`, tous champs) et à l'optimiseur (`GoldenOptimiseurTests`) sans tolérance ; aucune divergence ; docs/fiscal/campagne-j9.md. V90 à V93 confirmés, V94 et V95 ouverts.
- Le mécanisme du « don de 1 € » est supprimé (décision de l'orchestrateur) : `Limite` est lue directement ; bornes du plafond testées avec le moteur seul (7UF saisi, excédent 7UD, reliquat 7XS).

### Remarques non bloquantes reportées (revues de l'étape 0 de J9 et de J9, 2026-11-28)
- Code et tests de l'étape 0 : « D8 » encore écrit sans préfixe dans `Cdhr.cs`, `ImpotFoyer.cs`, `DivergenceJ8D8Tests.cs`, `GoldenCampagneJ8Tests.cs` (à écrire
  « J8-D8 ») ; résumé de `CasJ8.cs` (« D1 à D7 » au lieu de « D1 à D8 ») ; équivalents NAPTIRNET, PRELPS, PREVSOCNET reconstruits dans le test à partir
  d'autres champs de la page (hypothèse d'affichage figée) ; `docs/fiscal/campagne-j8.md` et le bilan J8 de ce fichier indiquent 122 golden (123 depuis D8a).
- Optimiseur : `ResultatRegularisation.PrelevementsSociauxDus` en propriété `init` (vaut 0 pour une construction directe du record) ; formule PER
  « plafond disponible − cotisations » (et somme mutualisée) recalculée dans l'optimiseur plutôt qu'exposée par Core ; résumé XML de `Dons.Calculer`
  muet sur `Limite` renseignée sans don ; `Optimiseur.Optimiser` ne contrôle pas `entree.Saisi` contre null et `catch (ArgumentException)` absorbe aussi un
  `ArgumentNullException` interne ; interdit « 61 » de `LibellesTests` fragile si une saisie contient « 61 » ; tests de dons supposant un revenu imposable
  multiple de 5 ; V94 et V95 sans montants chiffrés des deux lectures (à compléter avant soumission au simulateur ; V95 exige les champs A, C, D de 6PS
  dans `tools/simulateur`).
- Hors sources admises, pour décision de Broly : CSS art. L136-6 III (seuil de 61 € des PS, D23). [Levé par D25, 2026-11-28.]

## Amendement des sources admises et fondement de D6 (D25, 2026-11-28)
- Sources admises : code de la sécurité sociale (Légifrance) et ordonnance n° 96-50 ajoutés (CLAUDE.md, SPEC § 9, agent verificateur-fiscal, CHANGELOG-FISCAL).
- D25 : CSS L136-6 III, 4e alinéa, fonde le seuil de 61 € et « strictement inférieur » ; agrégation (E1), acomptes sous le seuil (E3, V89) et périmètre (E6) restent « simulateur seul ». Valeur, golden et code de production inchangés ; référence du paramètre `seuilMiseEnRecouvrement` mise à jour.
- Cas V96 ouvert (E6) : le moteur inclut dans le total soumis au seuil des PS calculés sur tout le RCM, sans isoler ceux prélevés à la source (L136-7).
- Remarque non bloquante reportée : le libellé de trace de `RegularisationPas` dit encore « aucun texte admis ne la fonde » (à corriger au jalon suivant ; code de production non modifié sur consigne). [Fait, étape 0 de J10]

## Travaux futurs
- Jalon dédié « rattachement d'un enfant majeur / pension alimentaire » : modélisation dans Core (CGI art. 6-3 et 196 B), puis levier de l'optimiseur ; hors v1 (SPEC « Optimiseur (D24) »). La comparaison exige la déclaration propre de l'enfant.
- Soumettre V96 au simulateur officiel : voir la section D25 ci-dessus. (Libellé de trace de `RegularisationPas` : [Fait, étape 0 de J10].)
- SPEC amendée le 2026-11-28 (§ 2 « Optimiseur (D24) », décision de Broly) ; acte dans D24.
- Procédure de clôture amendée (D26, 2026-11-29) : commit de clôture par `git commit-tree` (parent `origin/main`), push en fast-forward, jamais de `--force`.

## Deuxième CI Windows (2026-11-29) : KO sur les licences NuGet, diagnostic (non corrigé)
- Run 46245902747 (commit `65cf502` sur `origin/main`, clôture du 2026-11-29) : construction, tests (1715 : Architecture 15, Optimiseur 88, Regles 529, Core 1083) et garde des données VERTS sous Windows ; seule l'étape « Vérification des licences NuGet » échoue : « KO <paquet> : .nuspec introuvable » pour les 16 paquets, puis « verif-licences : 16 paquet(s) refusé(s) » (exit 1). Le correctif CRLF du premier run a fonctionné (l'échec est maintenant explicite).
- Cause probable (debugger, reproduite sous Linux avec un `project.assets.json` à deux `packageFolders`, non confirmée sur le runner) : `tools/verif-licences.sh` lit `jq -r '.packageFolders | keys[0]'` ; `keys` trie les clés par ordre alphabétique. Sur `windows-latest`, `packageFolders` contient en principe un dossier de repli (Visual Studio, `C:\Program Files (x86)\…\NuGetPackages`) qui se trie avant `C:\Users\runneradmin\.nuget\packages\` : le script cherche les `.nuspec` dans le mauvais dossier. Sous Linux un seul dossier existe, donc le script est vert. Hypothèse restante : la présence du dossier de repli dans le fichier du runner (aucun log ne la montre).
- Correctif recommandé (à confier à dev, jalon suivant, dans `tools/verif-licences.sh`) : lire les dossiers avec `keys_unsorted` (sortie de jq capturée d'abord, code de retour contrôlé), chercher le `.nuspec` dans chacun, dans l'ordre du fichier, garder le premier trouvé ; test de capture : `project.assets.json` fictif à deux dossiers, dont un vide qui se trie avant le cache (rouge avant, vert après) ; ligne de diagnostic temporaire sur stderr affichant `jq -c '.packageFolders'` pour confirmer l'hypothèse au prochain run.
- Aucune correction appliquée, aucune deuxième clôture (consigne de Broly). Prochaine clôture : confirmer « verif-licences : OK (16 paquets) » sous Windows.

## Étape 0 de J10 (2026-11-29)
- A. `tools/verif-licences.sh` : les `packageFolders` sont lus avec `keys_unsorted` (ordre du fichier) ; le `.nuspec` est cherché dans chaque dossier, le premier trouvé est retenu ; KO « .nuspec introuvable (N dossier(s) parcouru(s)) » seulement si aucun ne le contient. Ligne de diagnostic temporaire sur stderr (`diag packageFolders <assets> : <jq -c '.packageFolders'>`). Preuves : test de capture rejouable `tools/tests/verif-licences-deux-dossiers.sh` (arbre factice, deux dossiers dont un vide trié avant le cache) : ancien script ROUGE (15 paquets « .nuspec introuvable », exit 1), nouveau VERT ; dossier unique vert, ordre inversé vert, paquet absent de tous les dossiers KO explicite (exit 1) ; dépôt réel : « verif-licences : OK (16 paquets) ». Non branché à la CI. Confirmation sous Windows à la prochaine clôture (ligne de diagnostic packageFolders à lire dans le log, puis à retirer).
- B. `RegularisationPas` : libellé, référence de la ligne de trace `RegularisationPsSousSeuil` et commentaire alignés sur D25 (CSS art. L136-6 III, 4e al. ; ord. 96-50 art. 15 II ; E1, E3, E6 : simulateur officiel seul). Test `RegularisationPasTests` (filtre sur le Code) rouge puis vert ; aucun montant, comportement ni golden modifié. Tests : Architecture 15, Optimiseur 88, Regles 529, Core 1083.

## J10 — interface (partie 1 : Presentation) (2026-11-29)
Cahier des charges : D27. Aucune règle fiscale nouvelle (pas de fiche du verificateur, pas d'entrée CHANGELOG-FISCAL) ; aucun golden modifié ; Core, Regles, Optimiseur inchangés.

### Fait
- Projets `src/ImpotSource.Presentation` (net10.0, références Core, Regles, Optimiseur ; analyseur d'API bannies copié d'Optimiseur, plus `CultureInfo(string)`) et `tests/ImpotSource.Presentation.Tests` ; ajoutés à `ImpotSource.sln` et `ImpotSource.Linux.slnf` ; `ImpotSource.App.csproj` référence Presentation (une ligne, rien d'autre dans App).
- Architecture (rouge puis vert) : Core ne dépend ni de Presentation ni d'App ; Regles et Optimiseur ne dépendent pas de Presentation ; Presentation ne dépend pas d'App, d'aucune assembly WPF, de `System.IO`, `System.Net`, `System.Windows` ; Presentation dans `Assemblies.HorsApp` (aucun réseau). `SourcesAppTests` lit `src/ImpotSource.App/**` (.cs, .xaml, .csproj) et interdit `System.Net`, `HttpClient`, `WebClient`, `Socket`, `System.IO`, `File.`, `Directory.`, `Process.Start`, `PackageReference`, `Registry` (prouvé rouge par injection d'une ligne fautive, restaurée).
- `Formats` : `NumberFormatInfo` explicite, identique sous fr-FR, en-US, th-TH (euros « 1 234 € » avec U+202F et U+00A0, négatif U+2212, écart signé, pourcentage, parts).
- `ValidationSaisie`, `ChampSaisie` (INotifyPropertyChanged, INotifyDataErrorInfo), `FormulaireSaisie` : catalogue = exactement `SaisieCases.CasesSaisie` (test d'égalité), vide = case absente, séparateurs de milliers (espace, U+00A0, U+202F), refus motivés (décimales, signe, caractères, dépassement), 0DA obligatoire, 0DB obligatoire en couple, année entre 1900 et l'année des revenus du millésime, cases du déclarant 2 (dont 0AF, 6QR) en erreur hors couple.
- `CorrespondanceFoyer` : champs vers `Foyer` (mêmes présences de cases que `SaisieCases.Construire`) ; `PlusDe65Ans` = naissance ≤ `AnneeRevenus` − `SalarieDomicileAgeMajoration` (1960 pour 2025 ; mutation `<` prouvée détectée par B21).
- `MainViewModel` : recalcul automatique (moteur avec PAS puis optimiseur), états Incomplet / Refuse / Calcule, jamais de résultat périmé, regroupement de modifications (`GrouperModifications`), résultat détaillé (21 lignes, valeurs brutes et formatées), trace impôt puis PAS formatée, variantes classées dans l'ordre de l'optimiseur, effets marginaux à part, `MentionLegale`.
- Golden : 24 golden J8 rejoués par les champs du ViewModel contre IINETIR / IRESTIR du simulateur ; les 121 golden J8 ayant 0DA (et 0DB en couple) comparés au moteur appelé sur `SaisieCases.Construire` (impôt net, RFR, taux PAS, revenu net imposable, montant à payer) ; V75a et V75b (refus du simulateur) refusés aussi par le ViewModel. Fichiers liés depuis Core.Tests, non dupliqués.

### Décisions de conception (dans le cadre de D27, sans nouvelle décision)
- Codes des champs d'alternatives : `AltFraisReels1`, `AltFraisReels2`, `AltRecettesMicroFoncier`, `Alt4BA` à `Alt4BD` ; maxima de saisie (garde-fous sans portée fiscale) : montant 999 999 999 €, entier 99.
- Libellés des cases : « résultat positif » (4BA) et « percevant l'APA » plutôt que « bénéfice » et « bénéficiaires », pour passer le contrôle des mots de conseil.

### Reste (partie 2 et au-delà)
- Vues XAML de `ImpotSource.App` (ItemsControl à gabarits par `TypeChamp`, panneau de résultat, bandeau de mention légale) ; contrôle de compilation `dotnet build src/ImpotSource.App/ImpotSource.App.csproj -p:EnableWindowsTargeting=true`.
- Hors J10 : préremplissage avis N-1, fiche de report, export PDF, mode vérification, enregistrement des foyers.

## J10 — partie 2 : vues WPF (2026-11-29)
Cahier des charges : D27. Aucune règle fiscale ; aucun golden modifié ; Core, Regles, Optimiseur inchangés.

### Fait
- Retouche Presentation (test rouge puis vert) : `ChampSaisie.Visible` = couple OU champ non vide (une case du déclarant 2 remplie hors couple reste visible et en erreur jusqu'à ce qu'elle soit vidée ; `PropertyChanged` émis).
- Ajout Presentation (test rouge, compilation, puis vert) : `MainViewModel.LignesCles` (impôt net, prélèvements sociaux, RFR, taux de PAS, montant à payer, montant remboursé), `TraceImpot` et `TracePas` (la trace scindée), pour éviter indexeurs et convertisseurs dans le XAML.
- `src/ImpotSource.App` : `App.xaml` (convertisseur booléen vers visibilité intégré, styles, gabarits de champs par type : texte, case à cocher, situation), `App.xaml.cs` (langue fr-FR par `OverrideMetadata`, statique), `MainWindow.xaml` (mention légale en haut, panneau de résultat à droite de 320 px, `TabControl` : Foyer, Revenus, Charges, Réductions et crédits, PAS, Récapitulatif, Variantes), `MainWindow.xaml.cs` (`InitializeComponent` et `DataContext = new MainViewModel()`).
- Contrôle des liaisons : `tests/ImpotSource.Architecture.Tests/LiaisonsXamlTests.cs` lit les `.xaml` d'App, vérifie les premiers niveaux de chemins de `{Binding}`, `DisplayMemberPath`, `SelectedValuePath`, les `x:Static` vers `Libelles` et les valeurs de déclencheurs sur `Type`/`Section`. Rouge prouvé par une liaison fautive et un `x:Static` fautif temporaires (restaurés).
- Compilation : `dotnet build src/ImpotSource.App/ImpotSource.App.csproj -p:EnableWindowsTargeting=true` : 0 avertissement, 0 erreur.

### Vu seulement par compilation, à vérifier sous Windows
- Rendu général (disposition, tailles, défilements, GridSplitter, contraste du bandeau), langue fr-FR des affichages.
- Gabarits de champs : choix du gabarit par `DataTrigger` sur `Type` (comparaison enum / chaîne), liaison `SelectedValue` de la situation, `CheckBox` liée à `Coche`, masquage par `Visible`, message d'erreur sous le champ, bordure d'erreur par défaut de WPF.
- Sections liées par nom (`SectionFoyer`…), `Expander` des données de variantes, `DataGrid` en lecture seule (alignement à droite, retours à la ligne).
- Mise à jour du panneau et des tableaux à chaque frappe (recalcul de ~6 ms), absence de résultat périmé.

### Retouches après revue J10 (2026-11-29)
Retouches non bloquantes du reviewer ; Core, Regles, Optimiseur et golden inchangés. Aucune règle fiscale.
- `Formats` : arrondi d'affichage explicite (`Math.Round` avec `MidpointRounding.AwayFromZero` : 2 décimales euros, pourcentages, parts ; 4 pour l'écart par euro), « entier ou non » et signe décidés après l'arrondi (12,004 devient « 12 € », −0,004 devient « 0 € »). Rouge (« 12,00 € » au lieu de « 12 € ») puis vert.
- Caractères invisibles U+202F, U+00A0, U+2212 écrits en séquences d'échappement dans Presentation et ses tests (commentaires : espace ou « - » ordinaire) ; `grep -P` : aucun littéral restant.
- `MainViewModel.Recalculer` : le `try/catch (ArgumentException)` ne couvre plus que `CorrespondanceFoyer.Construire` et `ImpotFoyer.Calculer` ; l'optimiseur a son propre `catch (ArgumentException)` (résultat principal conservé, variantes et effets vides, nouvelle propriété notifiée `MessageVariantes` affichée dans l'onglet Variantes). L'`InvalidOperationException` de `Optimiser` est inatteignable après acceptation par le moteur : non interceptée (un défaut se propage). Constructeur surchargé avec optimiseur injecté pour tester le refus seul (l'optimiseur réel ne refuse pas une saisie acceptée par le moteur). Tests rouges (compilation) puis verts.
- `SectionFoyer`, `SectionRevenus`, `SectionCharges`, `SectionReductionsCredits`, `SectionPas` et `TitreFenetre` sur le ViewModel ; XAML lié par nom (plus d'indexeurs) ; `Title="{Binding TitreFenetre}"` (DataContext posé après `InitializeComponent` : WPF réévalue la liaison à l'affectation). Test d'architecture (rouge puis vert) : plus de `Sections[`, titre lié, `Mode=OneWay` sur toutes les colonnes `DataGridTextColumn`.
- `DataGrid` : `CanUserSortColumns` et `CanUserReorderColumns` à `False` (style commun d'`App.xaml`).
- Message « obligatoire » porté par `DefinitionChamp.MessageObligatoire` (catalogue) ; le message de 0DB mentionne désormais le déclarant 2 (rouge puis vert).
- 6QR « non » seule : choix conservé (pas de charges), prouvé sans effet sur le moteur par un test (résultat identique à des charges nulles).
- Taux 0 de la trace affiché vide : documenté (« sans objet » par convention du moteur).
- `LiaisonsXamlTests` : limites documentées ; lecture des `DataTrigger` indépendante de l'ordre des attributs (rouge puis vert).
- Contrôles : build Linux 0 avertissement ; tests Architecture 28, Core 1083, Regles 529, Optimiseur 88, Presentation 283 ; build App (`EnableWindowsTargeting`) 0 avertissement, 0 erreur ; `garde-donnees.sh` OK. À revérifier sous Windows : liaison du titre, bloc `MessageVariantes` (masqué si vide).

### Reste
- Hors J10 : préremplissage avis N-1, fiche de report, export PDF, mode vérification, enregistrement des foyers.

### Remarques non bloquantes reportées (revues de l'étape 0 de J10 et de J10, 2026-11-29)
Étape 0 :
- `RegularisationPas` : la référence de trace cite E1, E3, E6 (consigne de Broly) ; D25 classe aussi E2 (appréciation sur les seuls PS, hors IR et PFU, cas D6c) en
  « simulateur seul » : ajouter E2 à la référence (et au test, au CHANGELOG) si Broly le souhaite ; le libellé omet E3 que la référence cite.
- `tools/verif-licences.sh` : ligne de diagnostic `diag packageFolders` émise pour chaque `project.assets.json` (bruit dans le log CI) et sans marqueur
  repérable par grep : à retirer après la prochaine clôture ; contrôle explicite (exit 2) d'un tableau de dossiers vide ; test de capture sans scénario
  CRLF ni chemin avec espaces.
- CLAUDE.md, forme D26 : le contrôle noreply du commit créé n'est qu'affiché ; l'automatiser (`! git log -1 --format='%ae%n%ce' "$C" | grep -qv noreply`
  sous `pipefail`).
J10 :
- `MainViewModel` : le constructeur public à optimiseur injecté ne sert qu'aux tests ; le rendre `internal` (InternalsVisibleTo déjà en place) ;
  `ArgumentNullException` interne de l'optimiseur afficherait « variantes indisponibles » (inoffensif, à mentionner en commentaire).
- `Resultat` : taux 0 affiché vide fondé sur l'hypothèse qu'aucune ligne de trace n'a un vrai taux nul ; à fixer par un test parcourant les traces des golden.
- `Formats` : commentaires de doc avec « -120 € » (trait d'union ASCII, rendu U+2212) ; `FormatsTests` : commentaire citant l'arabe alors que seul th-TH est testé.
- Libellés des cases rédigés sans relecture contre la notice officielle 2042 ; bornes d'ergonomie (montant ≤ 999 999 999 €, entier ≤ 99) choisies sans portée fiscale.
- `LiaisonsXamlTests` ne contrôle que le premier niveau des chemins contre l'union des types de contexte (limite documentée).
- Le `MessageEtat` « Calcul refusé : … » et `MessageRefus` répètent le même texte dans le panneau en cas de refus.
- Commande de contrôle de compilation de l'App sous Linux (`-p:EnableWindowsTargeting=true`, D27) à ajouter au tableau des commandes de CLAUDE.md.
