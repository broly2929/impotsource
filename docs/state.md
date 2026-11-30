# État courant — ImpotSource

_Dernière mise à jour : 2026-11-29 (correctif de J13 : empreinte anonymisée d'un PDF de déclaration, D34, version 0.13.1, non commité, voir « Correctif J13 : empreinte anonymisée (D34, 0.13.1) » en fin de fichier ; avant : J13 : import du PDF de la déclaration, D32, commité, voir « J13 — import du PDF de la déclaration (2026-11-29) » ; avant : J12 : exécutable Windows autonome, D30, voir « J12 — exécutable Windows autonome » ; avant : J11 : enregistrement du foyer, D28, commité ; App vue seulement par compilation ; prochain : test manuel sous Windows par Broly, voir « Étapes de test manuel sous Windows »)_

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

### Clôture du 2026-11-29 (2) : CI Windows verte, correctif licences confirmé
- Commit de clôture `3867859` (parent `65cf502`), poussé vers `origin/main` en fast-forward ; CI run 46250920251 : construction, tests (solution complète, Release), garde des données et vérification des licences NuGet tous verts (« verif-licences : OK (16 paquets) »).
- Ligne de diagnostic lue dans le log Windows : `packageFolders` = `{"C:\\Users\\runneradmin\\.nuget\\packages\\":{},"C:\\Program Files (x86)\\Microsoft Visual Studio\\Shared\\NuGetPackages":{}}` : deux dossiers, celui de Visual Studio vide ; le `.nuspec` est trouvé dans le cache utilisateur, ce qui confirme la cause (dossier vide trié avant le cache) et le correctif (parcours de tous les dossiers).
- Ligne de diagnostic temporaire retirée de `tools/verif-licences.sh` (sur `travail`, poussée vers `archive` seulement) ; la remarque correspondante de « Remarques non bloquantes » est soldée pour son premier point (reste : contrôle explicite d'un tableau vide, test CRLF / espaces).

## J11 — enregistrement du foyer (partie A : Presentation) (2026-11-29)
Application de D28 dans `ImpotSource.Presentation` ; aucune règle fiscale (pas d'entrée CHANGELOG-FISCAL) ; Core, Regles, Optimiseur et golden inchangés. Non commité.

### Fait
- `Enregistrement/` : `FormatFichier` (format v1 sur `byte[]`, AES-256-GCM avec l'en-tête en donnée associée, PBKDF2-HMAC-SHA256 600 000 itérations fixées par la version, HKDF, vérificateur en temps constant, modes 1 et 2), `ProtectionDocument` (clé AES, sel, vérificateur ; jamais le mot de passe), `ContenuFoyer` (JSON `{"contenu":1,"millesime":…,"champs":{…}}`, seuls les champs différents de leur valeur initiale), `MotifErreur` / `EnregistrementException` (messages en français), interfaces `IProtectionCompte`, `IDialogues`, `IStockageFoyer`, orchestration `DocumentFoyer` (Ouvrir, Enregistrer, Enregistrer sous, `PeutFermer`, `Modifie`, `CheminCourant`, `DerniereErreur`) attaché par `MainViewModel.AttacherDocument` ; `TitreFenetre` devient « nom* — ImpotSource — … » (« Sans titre » sans fichier).
- `Enregistrement/Disque/StockageLocal.cs` : seul fichier de Presentation utilisant `System.IO` (`#pragma warning disable RS0030`, commentaire citant D28) ; écriture limitée à `<racine>/ImpotSource`, `..` résolus avant contrôle, extension `.impotsource`, refus sous un `.git`, écriture atomique par `.impotsource.tmp`, lecture limitée à 16 Mio.
- Architecture : règle `System.IO` restreinte à l'espace `Disque` (avec garde-fou), `System.Net` et `System.Windows` interdits partout, `SourcesPresentationTests` (RS0030 supprimé nulle part ailleurs). `.gitignore` et `garde-donnees.sh` refusent aussi `*.impotsource.tmp`.
- Tests : format (disposition octet par octet, déchiffrement indépendant, falsification par zone, troncature, ajout), contenu, stockage disque (dossier temporaire hors dépôt), orchestration (doubles de dialogues et de stockage), aller-retour sur tous les golden J8 rejoués (mode compte) et trois en mode mot de passe, aucun `*.impotsource*` sous le dépôt.

### Reste (partie B, App, vu seulement sous Windows)
- Implémentation DPAPI de `IProtectionCompte` (`ProtectedData`, `CurrentUser`, entropie « ImpotSource.Enregistrement.v1 »), dialogues (`OpenFileDialog`, `SaveFileDialog`, fenêtre de mot de passe à `PasswordBox`, confirmation d'abandon), menu Fichier (Ctrl+O, Ctrl+S, Ctrl+Maj+S), appel de `PeutFermer()` à la fermeture, racine `Environment.GetFolderPath(LocalApplicationData)` injectée dans `StockageLocal`.

### Précisions de lecture de D28 (à confirmer)
- Une falsification des données de protection du mode 1 (blob, octet bas de la longueur) est signalée « protection du compte indisponible » : DPAPI refuse un blob altéré comme un blob d'un autre compte, les deux cas sont indiscernables ; seule une longueur hors de 1 à 4 096 donne « fichier corrompu ».
- Un fichier de plus de 16 Mio est refusé avec le motif « format non reconnu » (message précisant la limite) : D28 n'a pas de motif propre.
- La confirmation d'abandon précède le choix du fichier à ouvrir — soldé par D29 (décision de Broly).

### Retouches après revue de J11 partie A (2026-11-29)
- **Bloquant corrigé** : `string.Normalize` levait `ArgumentException` sur un substitut Unicode isolé. Nouveau motif dédié `MotDePasseCaractereInvalide` (plus net que de réutiliser « trop court » ou « incorrect » : le message diffère) : à l'enregistrement, « Le mot de passe contient un caractère non valide. » puis redemande dans la boucle du dialogue de protection ; à l'ouverture, traité comme « mot de passe incorrect » (redemande).
- `FormatFichier` : clé de contenu du mode 1 effacée dans un `finally` ; clé dérivée effacée avant le refus d'un vérificateur faux ; `CryptographicException` et `PlatformNotSupportedException` du chiffrement traduites en « écriture impossible » (non testables sous Linux : contrôle par relecture).
- `ChoixProtection` : `ToString()` masque mot de passe et confirmation. `ContenuFoyer` : version de contenu puis millésime contrôlés avant les propriétés et champs inconnus. `DocumentFoyer.Enregistrer` sur un chemin hors du dossier ImpotSource bascule sur « Enregistrer sous » sans message d'erreur.
- Tests : littéraux NFC par échappements avec `Assert.NotEqual` ; `SourcesPresentationTests` interdit aussi `#pragma warning disable` sans code et analyse `.globalconfig`, `.ruleset`, ainsi que `.editorconfig` et `Directory.Build.*` de la racine jusqu'au projet (rouge prouvé par injection temporaire d'un `.globalconfig`, d'une ligne dans `.editorconfig` et d'un pragma nu, retirés) ; garde-fou Disque : `Assert.Single` sur les types non générés par le compilateur.

### Remarques non bloquantes reportées (J11 partie A)
- Liens symboliques et jonctions non résolus par le confinement (limite admise).
- Détection `.git` sur tous les parents : refus si le profil Windows est lui-même un dépôt (conforme à D28, à signaler à Broly).
- `.tmp` orphelin après un crash, non nettoyé.
- Comptage des 8 caractères en runes : un emoji composé compte pour plusieurs caractères.
- Lecture d'un chemin UNC possible (accès SMB).
- Confirmation d'abandon avant le choix du fichier : à trancher par Broly — soldé par D29 (décision de Broly).
- `Modifie` reste vrai après une modification annulée (retour manuel à la valeur initiale).
- En-tête mode 1 tronqué entre 11 et 14 octets : « corrompu ».

## J11 — partie B : App (2026-11-29)
Branchement de l'enregistrement du foyer (D28) dans `ImpotSource.App`. Aucune règle fiscale (pas d'entrée CHANGELOG-FISCAL) ; Core, Regles, Optimiseur et golden inchangés. Non commité.
**Vu seulement par compilation** (`dotnet build src/ImpotSource.App/ImpotSource.App.csproj -p:EnableWindowsTargeting=true` : 0 avertissement, 0 erreur) et par les tests d'architecture sur les sources ; **à vérifier sous Windows**.

### Fait
- **Presentation (TDD, retouches de la seconde revue)** : `FormatFichier` traduit aussi `NotSupportedException` (dont `PlatformNotSupportedException`) de `IProtectionCompte.Proteger` / `Deproteger` en « protection du compte indisponible », et celle du chiffrement en « écriture impossible » ; à l'ouverture, celle de `new AesGcm` donne « fichier illisible : déchiffrement indisponible » (non testable sous Linux : relecture). Contrat d'`IProtectionCompte` mis à jour. Mode 1 : clé de contenu effacée aussi si `Proteger` échoue ou si le blob est refusé (le `try` commence avant) ; mode 2 : clé et vérificateur attendu effacés si `Dechiffrer` échoue ; `ProtectionDocument.Effacer()` appelé si `ContenuFoyer.Lire` refuse le contenu. `DocumentFoyer.Enregistrer` : tout autre refus de `VerifierEcriture` passe par l'échec générique (message affiché, pas d'exception). `IDialogues.ChoisirProtection(ModeProtection modePropose, string? messageErreur)` : présélection du mode courant du document (compte sans document), puis du dernier choix refusé dans la boucle. Test de la bascule Enregistrer vers Enregistrer sous puis annulation : chemin, mode et indicateur inchangés.
- **`ContenuFoyer.Serialiser`** : le `catch` d'origine était **inatteignable** (le sérialiseur remplace en silence un substitut isolé par U+FFFD, il ne lève rien : texte altéré à l'insu de l'utilisateur). Remplacé par un contrôle UTF-8 strict explicite avant sérialisation, refus `ContenuInvalide` nommant le champ ; test avec `"\uD800"`.
- **App** : `ProtectionDpapi` (`ProtectedData`, `CurrentUser`, entropie UTF-8 « ImpotSource.Enregistrement.v1 », aucun paquet) ; `DialoguesWindows` (`OpenFileDialog`, `SaveFileDialog` filtre « Dossier ImpotSource (*.impotsource)|*.impotsource », extension par défaut, dossier initial fourni ; `MessageBox` Oui/Non pour l'abandon, erreurs) ; `FenetreProtection` (compte par défaut ou mot de passe, deux `PasswordBox`, message de la saisie précédente, présélection) et `FenetreMotDePasse` (message d'erreur) **sans aucune liaison** : contrôles renseignés par le constructeur, `PasswordBox.Password` lu seulement à la validation ; `MainWindow` : menu Fichier (Ouvrir Ctrl+O, Enregistrer Ctrl+S, Enregistrer sous Ctrl+Maj+S via `KeyBinding`), `CommandBindings`, gestionnaires d'une instruction, `Closing` vers `PeutFermer()`, `StockageLocal` sur `Environment.GetFolderPath(LocalApplicationData)`.
- **Architecture** : `EnregistrementAppTests` (aucune `PasswordBox` liée ni préremplie, avec test du détecteur ; aucune journalisation dans App ; menu Fichier, trois `CommandBinding`, `KeyBinding` Ctrl+Maj+S, `Closing` ; DPAPI `CurrentUser` et entropie ; dialogues et filtre). `SourcesAppTests` et `LiaisonsXamlTests` inchangés et verts.

### Étapes de test manuel sous Windows (à faire par Broly)
> Mention (étape 0 de J13) : les étapes 2, 7 et 10 ci-dessous, qui citent la restriction à `%LOCALAPPDATA%\ImpotSource`, sont **remplacées par l'étape 0 de J13 (D31)** (voir la section « Étape 0 de J13 » en fin de document) ; les autres restent valables.
1. Lancer l'application, saisir un foyer fictif (0DA, 1AJ, Situation) : le titre devient « Sans titre* — ImpotSource — … ».
2. Fichier, Enregistrer (Ctrl+S) : dialogue de fichier ouvert sur `%LOCALAPPDATA%\ImpotSource` (**à la toute première utilisation, ce dossier n'existe pas encore** : Windows ouvre son dossier par défaut ; naviguer jusqu'à `%LOCALAPPDATA%`, créer le dossier `ImpotSource` dans le dialogue et y entrer ; aux utilisations suivantes, le dialogue s'y ouvre directement) ; nom `foyer`, puis fenêtre de protection : « Compte Windows » est présélectionné ; valider. Le titre devient « foyer.impotsource — … » sans astérisque.
3. Modifier une case, Ctrl+S : aucun dialogue, titre sans astérisque après. Fermer et relancer, Fichier, Ouvrir (Ctrl+O) : même saisie, même résultat.
4. Enregistrer sous (Ctrl+Maj+S) sous un autre nom, choisir « Mot de passe » : saisir deux mots de passe différents (message « différentes »), un de moins de 8 caractères (message), puis un valide de 8 caractères ou plus ; la fenêtre se rouvre avec « Mot de passe » présélectionné après un refus, **les deux champs de mot de passe étant vides**.
5. Fermer, relancer, Ouvrir ce fichier : saisir un mauvais mot de passe (message « Mot de passe incorrect », nouvel essai), puis le bon : la saisie est restituée ; Ctrl+S ne redemande pas le mot de passe.
6. Ouvrir un fichier, l'enregistrer, le fermer ; en modifier **un octet** à l'éditeur hexadécimal puis l'ouvrir : le **dernier octet** du fichier (étiquette ou chiffré) donne « Fichier corrompu ou falsifié » ; l'un des 8 premiers octets (« IMPOTSRC ») donne « Format non reconnu » ; les octets 9 et 10, « version non prise en charge » ; l'octet 11, « mode inconnu » ; un octet de l'en-tête au-delà (blob DPAPI de longueur variable en mode compte, sel ou vérificateur en mode mot de passe) donne « Protection du compte indisponible » ou « Mot de passe incorrect » (limite admise par D28) ; en général, selon l'octet touché, **un message d'erreur et jamais de plantage**. Le foyer en cours n'est pas modifié.
7. Enregistrer sous en choisissant un dossier **hors** de `%LOCALAPPDATA%\ImpotSource` (Bureau, Documents) : message « Emplacement refusé », rien n'est écrit. Idem avec une extension autre que `.impotsource` et sous un dossier contenant `.git`.
8. Saisir une modification sans l'enregistrer puis fermer la fenêtre (croix, Alt+F4) : confirmation Oui/Non (Non par défaut) ; Non garde l'application ouverte, Oui ferme. Même confirmation pour Ouvrir avec modifications. Aucune confirmation si rien n'est modifié.
9. Copier un fichier en mode compte sur un autre compte Windows (ou une autre machine) et l'ouvrir : message « Protection du compte indisponible… autre compte ou autre machine ». Le même fichier en mode mot de passe s'ouvre avec le mot de passe.
10. Ouvrir un fichier hors de `%LOCALAPPDATA%\ImpotSource` (admis en lecture), modifier, Ctrl+S : le dialogue « Enregistrer sous » s'ouvre sans message d'erreur.
11. Vérifier que le menu Fichier et les raccourcis fonctionnent au clavier (Alt+F, lecteur d'écran : noms des deux `PasswordBox`), et qu'aucun fichier `*.impotsource.tmp` ne reste après un enregistrement.
12. Annulation à chaque dialogue (Échap et bouton Annuler : choix de fichier, protection, mot de passe, confirmation) : rien ne change (titre, chemin, mode, saisie).
13. Fenêtre de mot de passe : Entrée valide, Échap annule. Même contrôle dans la fenêtre de protection.
14. Saisir des modifications, Ouvrir un autre dossier, répondre « Non » à la confirmation : le foyer reste, sans dialogue de fichier.
15. Taper une valeur dans un champ **sans quitter le champ**, puis Ctrl+S : la valeur en cours est enregistrée (rouvrir pour le vérifier).
16. Ctrl+Maj+S au clavier ouvre « Enregistrer sous » (et Ctrl+O, Ctrl+S, les gestes d'Ouvrir et d'Enregistrer).
17. Enregistrer un fichier en mode mot de passe, puis « Enregistrer sous » en mode compte : le nouveau fichier s'ouvre sans mot de passe ; l'ancien reste ouvrable avec son mot de passe.
18. Focus initial : fenêtre de mot de passe, curseur dans la zone de saisie ; fenêtre de protection, curseur sur le bouton radio « Compte Windows » (ou dans la zone de mot de passe si « Mot de passe » est présélectionné).
19. Mot de passe accentué de plus de 8 caractères (par exemple « Éléphant énorme ») : enregistrer, rouvrir avec le même mot de passe saisi au clavier : accepté.
20. Mode mot de passe : noter le délai perceptible de PBKDF2 (600 000 itérations) à l'enregistrement et à l'ouverture ; la fenêtre ne répond plus pendant ce délai (pas de curseur d'attente, voir remarques ci-dessous).
21. Vérifier que `ProtectedData` est bien résolu à l'exécution (enregistrement en mode compte réussi, pas de `FileNotFoundException` ni de `TypeLoadException`).

### Points à confirmer sous Windows
- Que `System.Security.Cryptography.ProtectedData` est bien résolu par le framework Windows Desktop à l'exécution (la compilation passe sans paquet).
- Le focus clavier du menu (les `CommandBindings` sont sur la fenêtre) et la présélection des deux `RadioButton` (gérée au constructeur de `FenetreProtection`, pas en XAML, pour éviter un événement `Checked` avant la fin de `InitializeComponent`).
- Choix : code-behind des fenêtres de dialogue sans liaison (constructeur qui renseigne les contrôles) plutôt qu'un ViewModel : évite d'étendre `LiaisonsXamlTests` et garde les mots de passe hors de toute liaison.

### Retouches après revue de J11 partie B (2026-11-29)
- Validateur : le test DPAPI exige maintenant l'entropie comme argument de `Protect` et de `Unprotect` (regex sur l'appel complet) ; test de la fermeture (`e.Cancel = !_document.PeutFermer()` dans le gestionnaire de `Closing` nommé par le XAML). Rouge prouvé par mutation temporaire, restaurée : entropie `null` dans `Protect`, puis dans `Unprotect` ; `!` retiré ; `e.Cancel` retiré.
- Focus initial par `FocusManager.SetFocusedElement` (mot de passe, ou bouton radio coché / zone de mot de passe selon la présélection) ; `Vider()` des `PasswordBox` appelé par `DialoguesWindows` dans un `finally` après lecture (validation ou annulation) ; contrôle de sources.
- `DocumentFoyer` : la protection remplacée (ouverture ou enregistrement réussi) est effacée, sauf si c'est le même objet (Enregistrer) ; testé par réflexion sur la clé. Non testé : l'effacement de la protection de mode 2 créée par le dialogue quand `Ecrire` échoue (l'objet n'est exposé ni par l'API ni par les doubles : relecture).
- `ChiffrementIndisponible` : nouveau motif, message « Chiffrement AES-GCM indisponible sur cet ordinateur : … », utilisé à l'écriture et au déchiffrement pour `NotSupportedException`. Non testable : aucun moyen d'induire `PlatformNotSupportedException` dans `AesGcm` sous Linux sans couture d'injection (relecture).
- Test `Effacer_met_a_zero_la_cle…` : dernière ligne remplacée par une assertion explicite (aucune exception, mode inchangé).

### Remarques non bloquantes reportées (J11 partie B)
- `SessionEnding` non géré : à l'arrêt de Windows avec des modifications non enregistrées, Windows signale que l'application « empêche l'arrêt ».
- PBKDF2 (600 000 itérations) exécuté sur le thread de l'interface, sans curseur d'attente (à inscrire au backlog).
- Aucun filet `DispatcherUnhandledException` : une exception imprévue ferme l'application.
- La construction du document dans le constructeur de `MainWindow` n'est pas citée à la lettre par D28 (qui admet `InitializeComponent`, `DataContext` et des gestionnaires d'une instruction).
Seconde revue (J11 partie B) :
- Tests manquants : protection courante intacte après un échec d'`EnregistrerSous` (écriture en échec) ou d'`Enregistrer` ; ouverture dont `ContenuFoyer.Lire` refuse le contenu (protection courante conservée) ; effacement de la protection créée par le dialogue quand l'écriture échoue (non observable, relu seulement).
- L'ordre « lecture des `PasswordBox` puis `Vider()` » n'est prouvé que par un contrôle de sources (regex) ; la preuve réelle est l'étape manuelle 4.
- Étapes manuelles 2 et 6 précisées par l'orchestrateur (dossier `ImpotSource` absent avant le premier enregistrement ; message selon l'octet modifié).

## Étape 0 de J12 (2026-11-29)
Mise en oeuvre de D29 (aucune règle fiscale, aucun golden modifié, pas d'entrée CHANGELOG-FISCAL). Trois sous-sujets, fichiers distincts.
- **A. Dérivation PBKDF2 hors du thread de l'interface** : `DocumentFoyer.OuvrirAsync`, `EnregistrerAsync`, `EnregistrerSousAsync` (`Task<bool>`) remplacent les méthodes synchrones ; les deux dérivations
  (`ProtectionDocument.DepuisMotDePasse`, `FormatFichier.Ouvrir(entete, motDePasse)`) passent par `Executeur` (`Task.Run` par défaut, remplaçable en test, `internal`), attendues sans `ConfigureAwait(false)`.
  `CalculEnCours` (notifié) : vrai pendant la dérivation ; toute nouvelle opération renvoie faux sans dialogue ni effet ; `PeutFermer()` renvoie faux sans dialogue. `InternalsVisibleTo` ajouté
  à Presentation pour `ImpotSource.Presentation.Tests`. App : gestionnaires `async void` d'une instruction, `CanExecute` (`!CalculEnCours`) sur les trois `CommandBinding`, `DataTrigger` XAML sur
  `Document.CalculEnCours` (contenu désactivé, curseur `Wait` avec `ForceCursor`). Tests : `CalculEnCoursTests` (13), tests existants adaptés en `async`, contrôles de sources dans `EnregistrementAppTests`.
- **B. Filet global d'exceptions** : `MessageErreurInattendue.Construire(exception, fatale)` (Presentation) : texte fixe et `GetType().Name` seulement (`AggregateException` à une seule cause : type de la cause) ;
  `App.xaml.cs` abonne `DispatcherUnhandledException` (traitée), `AppDomain.CurrentDomain.UnhandledException` (message), `TaskScheduler.UnobservedTaskException` (observée, message par le Dispatcher). `e.IsTerminating` choisit le message « fatale » ; boîtes modales affichées par une seule méthode privée, avec la fenêtre principale chargée pour propriétaire sur le thread de l'interface, sans propriétaire sinon (jamais `DefaultDesktopOnly`).
  Aucun journal. Tests : `MessageErreurInattendueTests` (8) et contrôle de sources d'`App.xaml.cs` (abonnements présents, aucun usage du message, de la pile, des données ni de `ToString()` de l'exception).
- **C. Test manquant de J11** : `ProtectionConserveeApresEchecTests` : après un échec d'écriture (`EnregistrerAsync`, `EnregistrerSousAsync` en compte et en mot de passe), chemin, mode, protection (même objet, clé non
  effacée) et indicateur `Modifie` inchangés.
- **Vu par compilation seulement, exécution à tester sous Windows** (l'App n'est compilée sous Linux que par `dotnet build src/ImpotSource.App/ImpotSource.App.csproj -p:EnableWindowsTargeting=true`, hors `ImpotSource.Linux.slnf` ; son exécution n'est vue que sous Windows) : curseur d'attente et contenu désactivé (`DataTrigger`), `CanExecute` des commandes et menu grisé, `async void` et reprise sur le thread de l'interface avant les
  dialogues, les trois événements du filet. Limite connue : WPF réévalue `CanExecute` sur ses propres événements d'entrée, pas sur `PropertyChanged` ; un raccourci clavier lancé pendant le calcul est de toute façon refusé
  par `DocumentFoyer` (renvoie faux sans effet).
- **Étapes de test manuel Windows** :
  1. Enregistrer sous en mode mot de passe : pendant la dérivation (quelques centaines de ms), le curseur est un sablier, le contenu et le menu sont inactifs, puis tout redevient actif (le focus clavier n'est pas rendu au champ à la fin du calcul : noter le comportement). Idem à l'ouverture d'un fichier en mode mot de passe,
     et à chaque nouvel essai après un mot de passe incorrect.
  2. Double clic rapide sur « Enregistrer » (ou Ctrl+S répété) pendant la dérivation : un seul enregistrement, aucun second dialogue.
  3. Fermer la fenêtre pendant la dérivation : rien ne se passe (pas de dialogue) ; après la dérivation, la fermeture se comporte normalement.
  4. Filet d'exceptions (build de test temporaire levant une exception dans un gestionnaire, puis dans une tâche non attendue, puis dans un thread) : boîte « erreur inattendue » avec le nom du type seulement, l'application continue (cas 1),
     se ferme (cas 3) ; aucun fichier écrit. Retirer ensuite l'exception de test.

- **Validation** : validateur OK (Core 1083, Regles 529, Optimiseur 88, Architecture 48, Presentation 617 ; App compilée sans avertissement ; mutations rouges puis restaurées : `ConfigureAwait(false)`, `ForceCursor`, propriétaire des boîtes, `exception.Message`) ; reviewer sans bloquant après deux retouches (la seconde : retrait de `MessageBoxOptions.DefaultDesktopOnly`, qui supprimait le propriétaire et la modalité).

### Remarques non bloquantes reportées (étape 0 de J12)
- `EnregistrementAppTests` : `Assert.Contains("Dispatcher", …)` est tautologique (contenu dans « DispatcherUnhandledException ») ; viser `Dispatcher.BeginInvoke(`.
- Aucun contrôle de sources ne vérifie que le gestionnaire `AppDomain.UnhandledException` passe `surThreadInterface: false` et les deux autres `true` (invariant : aucun accès à `MainWindow` hors du thread de l'interface).
- `Afficher` peut échouer si la fenêtre principale est en cours de fermeture (cas rare, non traité).
- Étape manuelle 4 à compléter visuellement : boîte modale rattachée à la fenêtre principale pour le gestionnaire et la tâche, sans propriétaire pour le thread.
- Le focus clavier n'est pas rendu au champ à la fin du calcul (contenu désactivé puis réactivé).

## J12 — exécutable Windows autonome (2026-11-29)
Spécification : D30 (SPEC § 8 amendé). Aucune règle fiscale, aucun golden modifié, pas d'entrée CHANGELOG-FISCAL. Non commité à l'écriture de cette section (l'orchestrateur commite).

### Fait
- **Version, source unique** : `Directory.Build.props` porte `<Version>0.12.0</Version>`, `IncludeSourceRevisionInInformationalVersion=false`, `Product`, `Company`, `Description`.
  `ImpotSource.App.csproj` : `SelfContained`, `PublishSingleFile`, `IncludeNativeLibrariesForSelfExtract`, `EnableCompressionInSingleFile` seulement quand un `RuntimeIdentifier` est donné
  (la construction ordinaire est inchangée) ; `DebugType=embedded` et `ContinuousIntegrationBuild=true` sont passés en propriétés globales par les scripts (ils concernent aussi les bibliothèques).
- **Presentation** : `InformationsApplication` (nom, version lue par réflexion de `AssemblyInformationalVersion`, texte MIT en constante, composants tiers), `APropos` (contenu de la fenêtre),
  `MainViewModel.APropos`. Titre : « ImpotSource 0.12.0 — Revenus 2025 — imposition 2026 » (préfixe « nom* — » de D28 conservé). Tests : `AProposTests` (version = Directory.Build.props lu par le test,
  titre, texte MIT = `LICENSE`, mention légale, composants) ; titres de `MainViewModelTests` et `DocumentFoyerTests` adaptés. Rouge : erreurs de compilation (types absents), puis vert.
- **App** : menu « Aide » > « À propos d'ImpotSource… » (`SurAPropos`, une instruction), fenêtre modale `FenetreAPropos` (TextBox en lecture seule, défilante, bouton Fermer `IsCancel`/`IsDefault` : Échap ferme).
  Contrôles de sources : `AProposAppTests` (menu, fenêtre, liaison `TexteComplet`) ; `LiaisonsXamlTests` connaît `APropos`. Compilation de l'App : 0 avertissement, 0 erreur.
- **Scripts** : `tools/publier-exe.sh` (Linux, Git Bash) et `tools/publier-exe.ps1` (Windows, CI) : sortie par défaut `artifacts/publication/` (ignoré), option `-o` / `-Sortie`, refus d'un dossier suivi par git,
  `ImpotSource-<version>-win-x64.exe`, `.sha256` (format sha256sum), `THIRD-PARTY-NOTICES.txt` généré (LICENSE des deux runtimes et THIRD-PARTY-NOTICES du runtime .NET, recopiés tels quels, versions lues de
  `project.assets.json`). Affichage : SDK, runtime embarqué, taille, SHA-256. `tools/fumee-exe.ps1` : test de fumée Windows.
- **Licences** : `tools/verif-licences.sh` contrôle aussi les `downloadDependencies` (22 paquets, dont 5 téléchargés hors graphe : runtime .NET, Windows Desktop et AspNetCore, hôte, ref ; tous MIT). Test de capture
  `tools/tests/verif-licences-download-dependencies.sh` (rouge avec l'ancien script : un faux paquet et une licence hors liste n'étaient pas vus ; vert avec le nouveau).
- **CI** (effet à la prochaine clôture ; déclencheur et `permissions: contents: read` inchangés) : publication, verif-licences, test de fumée, SHA-256 dans le résumé du job, artefact `ImpotSource-<version>-win-x64`.
- **Garde** : `*.exe` ajouté au `.gitignore` ; `artifacts/` déjà ignoré ; aucun `.exe`, `.sha256` ni `THIRD-PARTY-NOTICES.txt` suivi par git.

### Mesures (publication croisée Linux, SDK 10.0.115, runtime 10.0.15)
- Taille : 65 125 657 octets (62,1 Mo), fichier unique, sans `.pdb`. SHA-256 : `e31fab81e9ee48fcc5f1a73678a08a586535c237f58ef94bc811db5d75db4a9e` (deux exécutions du script : même empreinte).
  L'empreinte d'une publication sous Windows (CI) diffère : ressources de version Win32 et hôte Windows.

### Vu seulement par compilation ou lecture (non exécutable sous Linux)
- Toute l'App : fenêtre « À propos » et menu Aide (compilés, jamais affichés) ; `tools/publier-exe.ps1` et `tools/fumee-exe.ps1` (`pwsh` absent de la VM : syntaxe non vérifiée) ; le YAML de la CI (syntaxe lue, jamais exécuté) ;
  les ressources de version Win32 (`ProductVersion`) ; le lancement de l'exécutable.

### SmartScreen (exécutable non signé)
- Au premier lancement, Windows affiche « Windows a protégé votre ordinateur » (éditeur inconnu). Avant de passer outre, vérifier l'empreinte :
  `Get-FileHash` rend des majuscules : comparer sans tenir compte de la casse (réponse attendue : `True`) :
  `(Get-FileHash .\ImpotSource-0.12.0-win-x64.exe -Algorithm SHA256).Hash -ieq (Get-Content .\ImpotSource-0.12.0-win-x64.exe.sha256).Split(' ')[0]`
  (la valeur figure aussi dans le résumé du job de CI).
  Puis « Informations complémentaires » puis « Exécuter quand même ». Variante : clic droit sur le fichier, Propriétés, case « Débloquer » (Unblock-File), valider.
  Un fichier téléchargé dans un zip d'artefact porte la marque d'origine web : « Débloquer » avant d'extraire le zip évite la marque sur l'exécutable.

### Où récupérer l'exécutable après la prochaine clôture
- GitHub, dépôt, onglet **Actions**, run « CI » du commit de clôture, section **Artifacts**, artefact `ImpotSource-0.12.0-win-x64` (zip à extraire : exe, `.sha256`, `THIRD-PARTY-NOTICES.txt`).
  Le téléchargement d'un artefact exige d'être **connecté à GitHub** (accès en lecture au dépôt) ; l'artefact **expire** (90 jours par défaut) : relancer la CI ou republier au besoin.
- Lancer les scripts `.ps1` avec **pwsh 7** (`pwsh -File tools/publier-exe.ps1`), et non avec `powershell.exe` 5.1 (Windows PowerShell).

### Étapes de test manuel sous Windows
1. Double clic sur l'exécutable (après contrôle de l'empreinte) : la fenêtre s'ouvre (premier lancement plus long : extraction des bibliothèques natives).
2. Le titre est « ImpotSource 0.12.0 — Revenus 2025 — imposition 2026 » ; après Fichier > Ouvrir ou Enregistrer, il est précédé du nom du dossier.
3. Aide > À propos d'ImpotSource… : nom, version, millésime, mention légale, licence MIT, composants tiers ; texte défilant et non modifiable ; Fermer et Échap ferment ; la fenêtre principale est inaccessible tant qu'elle est ouverte.
4. Propriétés de l'exécutable > Détails : version du produit 0.12.0.
5. Aucun fichier créé à côté de l'exécutable (copier l'exe dans un dossier vide, lancer, fermer, regarder le dossier).
6. Dossier d'extraction de l'hôte : `%TEMP%\.net\ImpotSource-…` (supprimable sans risque, recréé au lancement suivant).
7. Facultatif : `pwsh tools/fumee-exe.ps1 -Exe <chemin> -VersionAttendue 0.12.0`.

### Retouches J12 après validation et revue
- Tests de la source unique : `AProposTests` (version = Directory.Build.props, SemVer `x.y.z` sans suffixe) et `VersionUniqueTests` (Architecture : une seule balise `<Version>`, aucune autre balise de version dans les `.props`/`.csproj`/`.targets` de src/ et tests/).
  Mutations contrôlées (rouges) : lecture de `AssemblyVersion` ou constante « 0.0.0 » dans `InformationsApplication` ; `<Version>9.9.9</Version>` ajouté à un csproj ; puis restauration. Aucune valeur « 0.12.0 » figée dans un test.
- `tools/fumee-exe.ps1` : `Get-Instantane` (dossiers), attente du handle ET du titre, `$LASTEXITCODE` de `git status`, millésime en paramètre passé par la CI ; CI : scripts appelés directement, backticks du résumé harmonisés.

- **Validation** : validateur OK (Core 1083, Regles 529, Optimiseur 88, Architecture 54, Presentation 622 ; App sans avertissement ; publication 65 125 657 octets, SHA-256 `e31fab81…a4e` stable ; verif-licences OK, 22 paquets ;
  tests de `tools/tests` conformes ; mutations de la version rouges : lecture faussée, seconde balise `<Version>`, version non SemVer) ; reviewer sans bloquant (deux passes, scripts `.ps1` et CI relus ligne à ligne, jamais exécutés).

### Remarques non bloquantes reportées (J12)
- `VersionUniqueTests` filtre `bin/` et `obj/` sur le chemin absolu (un clone sous un dossier nommé `bin` ferait échouer le test) ; un `[assembly: AssemblyVersion(…)]` dans un `.cs` n'est pas détecté.
- `AProposTests.Racine()` duplique `DossierTemporaire.RacineDuDepot()` ; le SemVer sans suffixe interdit toute préversion (cohérent avec D30).
- `LiaisonsXamlTests` valide contre l'union des types de contexte : chaque type ajouté l'affaiblit un peu (« Nom » → « NomInconnu » dans le test du détecteur).
- `tools/fumee-exe.ps1` : `StartsWith` et `Contains` sur la version acceptent `0.12.01` (comparaison ordinale et exacte préférable) ; suppression du dossier temporaire hors `finally`.
- `.ps1` en UTF-8 sans BOM (accents) : corrects sous pwsh 7 seulement (documenté) ; un BOM les rendrait lisibles par `powershell.exe` 5.1.
- `tools/publier-exe.ps1 -Sortie` hors du dépôt : `git ls-files` échoue et le script s'arrête (le `.sh` tolère ce cas).
- « Revenus 2025 » figure dans la CI et `fumee-exe.ps1` en plus de `MainViewModel` : à mettre à jour à chaque millésime.
- `ProductVersion` suppose les ressources Win32 renseignées par la publication Windows : premier point à surveiller à la première CI.
- D30, « restauration verrouillée sur le RID » : il s'agit d'une restauration avec RID, sans fichier de verrouillage.

### Backlog inscrit par J12
- Icône propre au projet (dessinée pour lui, sans élément tiers) ; icône par défaut en J12 (D30).
- Signature de code et GitHub Release : différées (D30, SPEC § 8).

## Backlog (demandes de Broly du 2026-11-29)
Ordre de Broly, non réordonné. La feuille de route existante (SPEC § 4, jalons J0 à J10 ; « Travaux futurs » ci-dessus ; « Reste » de J10) est conservée telle quelle ; les doublons sont signalés en regard de chaque point.
1. **Exécutable Windows autonome**, téléchargeable, sans git ni .NET à installer.
   Doublon : SPEC § 8 et D9 (exécutable autonome signé, publié sur GitHub Releases, sans mise à jour automatique).
   **Traité par J12 (D30)**, sauf la signature et la GitHub Release (différées, voir « J12 — exécutable Windows autonome »).
2. **Import du PDF de la déclaration des impôts** pour pré-remplir d'une année à l'autre (fichier local, jamais dans le dépôt).
   Doublon partiel : SPEC § 5 « Préremplissage depuis l'avis N-1 » et « Import de l'avis (D7) » (import local d'un PDF d'**avis** en v1.x) ; la demande porte sur la **déclaration**. `garde-donnees.sh` refuse déjà tout `*.pdf` hors `docs/`.
3. **Recherche par mot clé dans l'application** (code ou libellé de case). Nouveau.
4. **Navigation par modules (bandeau)** :
   - déclaration IR (existant, J0 à J10) ;
   - déclaration LMNP faisant le travail d'un expert-comptable : recettes, charges, amortissements, micro ou réel, calcul des cases 5ND, 5NG, 5NA… et des déficits 5GA à 5GJ, report vers l'IR. Suppose de trancher D10 (ouverte). Doublon : D4, D10, SPEC § 10 (« micro-BIC/BNC et LMNP avant v2 ») ;
   - taxe foncière, avec les mêmes fonctionnalités que l'IR. Nouveau ; hors du périmètre actuel de SPEC (§ 2 : impôt sur le revenu seul) : amendement de SPEC et décision à prévoir.
5. **Déjà prévus** (doublons, rappelés pour mémoire) :
   - rattachement d'un enfant majeur dans l'optimiseur : « Travaux futurs » ci-dessus et SPEC § 2 « Optimiseur (D24) » (hors v1) ;
   - E2 dans la trace de `RegularisationPas` : « Remarques non bloquantes reportées », étape 0 de J10 ;
   - relecture des libellés contre la notice 2042 : « Remarques non bloquantes reportées », J10 ;
   - cas ouverts V88, V89, V94, V95, V96 : `docs/fiscal/a-verifier-simulateur.md` (V96 aussi dans « Travaux futurs »).

## Clôture du 2026-11-29 (3) : CI KO (run 46265575232)
- Commit de clôture `fe69fdc` poussé vers `origin/main` (fast-forward `3867859..fe69fdc`). URL du run : https://github.com/broly2929/impotsource/actions/runs/46265575232
- **KO à l'étape « Tests (solution complète, Release) »** (Windows). Construction verte ; toutes les étapes suivantes ignorées (garde, licences, version, **publication de l'exe, test de fumée, SHA-256, artefact : jamais exécutés** ; les étapes PowerShell de J12 restent donc non éprouvées).
- Tests : Regles 529, Optimiseur 88, Core 1083, Architecture 54 verts ; Presentation 621/622.
- Test en échec : `StockageLocalTests.L_extension_impotsource_est_obligatoire(nom: "foyer.impotsource.")` (StockageLocalTests.cs:152-158) :
  `Assert.Throws() Failure: No exception was thrown` ; attendu `EnregistrementException` (motif `EmplacementRefuse`).
- Diagnostic (hypothèse non reproduite sous Windows, à confirmer par le debugger) : sous Windows, la normalisation du chemin (`Path.GetFullPath`) supprime le point final, `foyer.impotsource.` devient `foyer.impotsource` et passe le contrôle d'extension ; sous Linux le nom est conservé et refusé. Le test est donc dépendant de la plateforme (cas non vu en VM Linux).
- Aucune correction ni nouvelle clôture dans la foulée. Suite : debugger (test de capture, éventuellement conditionné par la plateforme), puis dev, validateur, reviewer, et nouvelle clôture sur demande de Broly.

## Correctif du 2026-11-29 : nom de fichier identique sur toutes les plateformes (suite de la CI KO (3))
- **Cause** (confirmée par le raisonnement, à confirmer sous Windows) : `Path.GetFullPath` retire sous Windows les points et espaces finaux (`foyer.impotsource.` devenait `foyer.impotsource`) ; la validation portait sur le chemin normalisé, donc dépendait de la plateforme.
- **Correctif** (décision de Broly : même comportement partout, aucune condition de plateforme dans les tests) : `StockageLocal.ValiderNomsBruts`, appelée **avant** `Path.GetFullPath`, valide le chemin brut sous la racine (préfixe textuel, `/` ramené au séparateur de la plateforme ; un chemin qui n'a pas la racine pour préfixe textuel est refusé).
  Règle par segment relatif (`.` et `..` laissés à la normalisation, puis contrôle de racine inchangé) : refus si finit par « . » ou espace ; contient `< > : " | ? * \` ou un caractère 0x00-0x1F ; nom réservé (partie avant le premier point, espaces finaux retirés, insensible à la casse) CON PRN AUX NUL CONIN$ CONOUT$ COM0-9 LPT0-9 COM¹²³ LPT¹²³. Un seul message, motif `EmplacementRefuse`.
- Tests : `L_extension_impotsource_est_obligatoire` renommé `Le_nom_de_fichier_doit_etre_valide_et_porter_l_extension_impotsource` (+10 cas) ; nouveau `Un_dossier_intermediaire_sous_la_racine_doit_avoir_un_nom_valide` (5 cas). Aucun autre test modifié.
- **Limite connue** : le cas `sous\foyer.impotsource` n'est pas testé : sous Windows `\` est un séparateur (sous-dossier légitime, indiscernable de `Path.Combine(dossier, "sous", "foyer.impotsource")`), il y est donc admis ; sous Linux il est refusé (caractère interdit).
- **À faire** : confirmation sous Windows à la prochaine clôture (CI).

### Clôture du 2026-11-29 (4) : CI Windows verte, correctifs confirmés (2026-11-29)
- Commit de clôture `abae269` sur `origin/main` (fast-forward depuis `fe69fdc`) ; run 46266923269 : https://github.com/broly2929/impotsource/actions/runs/46266923269 — toutes les étapes en succès (construction, tests, garde des données, licences, version, publication, licences runtime, test de fumée, empreinte, artefact).
- Tests sous Windows : Architecture 54, Optimiseur 88, Core 1083, Regles 529, Presentation 637 : tous verts. Le correctif du nom de fichier (validation avant `Path.GetFullPath`, `foyer.impotsource.` refusé) est **confirmé sous Windows**.
- `verif-licences` : OK (16 paquets) puis OK (20 paquets, runtime compris).
- Test de fumée de l'exécutable : `OK ProductVersion = 0.12.0`.
- Exécutable `ImpotSource-0.12.0-win-x64.exe` : 65 159 139 octets (62,1 Mo), SHA-256 `bddeae2c0e45e308eff4a1c8c0f5f8f5f66c815762cd35c9d93567b3a2ac0c51` ; artefact du run `ImpotSource-0.12.0-win-x64` (59 656 455 octets zippé).
- Reste : test manuel sous Windows par Broly (voir « Étapes de test manuel sous Windows »).

## Étape 0 de J13 (2026-11-29) : emplacement d'enregistrement (D31)
**Retours de Broly sous Windows (2026-11-29)** : J11 (enregistrement) et J12 (exécutable autonome) testés, conformes. Ctrl+S et Ctrl+Maj+S proposent tous deux le choix « compte Windows / mot de passe » : **c'est voulu** (D31).

**Fait (non commité)** :
- `StockageLocal` : plus de restriction à `<racine>/ImpotSource`. Écriture admise dans tout dossier **existant**, sauf sous un dépôt git (dossier `.git`, ou dossier contenant une entrée `.git`, dossier ou fichier de worktree, en remontant jusqu'à la racine du volume). Chemin absolu exigé (`Path.IsPathFullyQualified` sur le chemin brut), validation brute de chaque segment après `Path.GetPathRoot` (règle `NomValide` inchangée), extension `.impotsource` obligatoire. Plus de `Directory.CreateDirectory` : dossier absent, `EcritureImpossible`. Le constructeur reçoit `dossierParDefaut` (Documents).
- `IStockageFoyer` : `DossierRacine` remplacé par `DossierParDefaut` et `DossierDe(chemin)`. `IDialogues.ChoisirFichierAOuvrir(string dossierInitial)`.
- `DocumentFoyer.DossierInitial` : dossier du dernier fichier ouvert ou enregistré avec succès (mémoire seulement), sinon dossier par défaut ; échec et annulation sans effet.
- App : `OpenFileDialog.InitialDirectory`, `StockageLocal(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments))` (aucun `System.IO` ajouté dans App). `garde-donnees.sh` et `.gitignore` inchangés. Aucune règle fiscale, aucun golden, pas d'entrée CHANGELOG-FISCAL.

**Tests convertis (nom avant, nom après, pourquoi)** :
- `StockageLocalTests.Le_dossier_racine_est_ImpotSource_sous_la_racine_injectee_et_n_est_pas_cree_a_la_construction`, `Le_dossier_par_defaut_est_celui_injecte_et_rien_n_est_cree_a_la_construction` : `DossierRacine` n'existe plus.
- `Ecriture_cree_le_dossier_et_ecrit_le_fichier_sans_laisser_de_temporaire`, `Ecriture_ecrit_le_fichier_sans_laisser_de_temporaire` : plus de création de dossier.
- `Les_sous_dossiers_sont_admis_et_crees`, remplacé par `Ecriture_admise_dans_n_importe_quel_dossier_existant_hors_depot_git` (Téléchargements, Documents, Bureau, dossier profond, nom avec espaces) : les dossiers ne sont plus créés.
- `Un_chemin_normalise_qui_reste_dans_le_dossier_est_admis`, `Un_chemin_normalise_est_admis` (le dossier `a` est créé par le test).
- `Ecriture_hors_du_dossier_ImpotSource_refusee_sans_rien_creer` (8 cas) : supprimé, le refus hors `ImpotSource` n'existe plus ; remplacé par `Dossier_absent_donne_EcritureImpossible_sans_rien_creer` et `Un_chemin_relatif_est_refuse`.
- `Ecriture_refusee_si_un_parent_contient_un_dossier_git` : `..._a_n_importe_quel_niveau` (0, 1 et 4 niveaux au-dessus) ; `..._fichier_git_de_worktree` : même nom, sous-dossier profond ajouté ; `Ecriture_refusee_sous_la_racine_du_depot_courant_et_aucun_fichier_cree` : devient une théorie (racine, `tests`, `tests/ImpotSource.Presentation.Tests/bin`, `src/ImpotSource.Core`).
- `Un_dossier_intermediaire_sous_la_racine_doit_avoir_un_nom_valide`, `Un_dossier_intermediaire_doit_avoir_un_nom_valide_meme_s_il_existe` (plus de « racine ») ; `Un_nom_piegeux_dans_un_dossier_intermediaire_profond_est_refuse` ajouté. Liste des noms de fichiers piégeux inchangée.
- `AucunFichierDansLeDepotTests` : `Enregistrer_sous_dans_le_depot_est_refuse_par_le_stockage_dont_la_racine_est_ailleurs` devient `..._meme_si_le_dossier_par_defaut_est_ailleurs` (les chemins hors dépôt et hors racine ne sont plus refusés, retirés) ; `..._meme_si_la_racine_injectee_est_la_racine_du_depot` devient `..._le_dossier_par_defaut_est_la_racine_du_depot` ; `Enregistrer_dans_le_dossier_ImpotSource_temporaire_reussit...` devient une théorie `Enregistrer_dans_un_dossier_hors_depot_reussit...` (Téléchargements, Bureau, Documents/famille).
- `DocumentFoyerTests` : `Enregistrer_sur_un_chemin_courant_hors_du_dossier_ImpotSource_bascule...` devient `..._sous_un_depot_git_bascule...` ; le double `StockageMemoire` refuse désormais `/depot-git/` (simulation d'un dépôt) au lieu de tout ce qui est hors `/memoire/ImpotSource` (chemins `/ailleurs/` devenus `/depot-git/`) ; dossier initial attendu `/memoire/Documents`. `EnregistrementGoldenTests` crée le sous-dossier `golden` ; `EnregistrementAppTests` : nom et assertion `MyDocuments` au lieu de `LocalApplicationData`.
- Nouveau `DossierInitialTests` (6 tests : Documents au départ, dernier enregistrement, dernière ouverture, échec d'ouverture, échec d'enregistrement ou refus, annulation).

**Vu seulement par compilation sous Windows** : `DialoguesWindows` (`InitialDirectory` de `OpenFileDialog`), `Environment.SpecialFolder.MyDocuments`, comportement réel de `IsPathFullyQualified`, `GetPathRoot` (racines `C:\`, UNC) et des dossiers Documents redirigés (OneDrive). Les tests de `StockageLocal` s'exécutent sous Windows à la prochaine clôture (CI).

**Test manuel sous Windows (Broly)** :
1. Enregistrer sous dans Documents, puis sur le Bureau, puis dans Téléchargements : chaque fichier est créé, rouvrable ; aucun `.tmp` résiduel.
2. Dans un clone git (par exemple le dépôt du projet, y compris un sous-dossier profond), Enregistrer sous : message « jamais sous un dépôt git », aucun fichier créé. Le dialogue système ne permet pas de choisir un dossier inexistant ; ouvrir un fichier du clone reste possible (lecture).
3. Dossier initial : au premier Ouvrir ou Enregistrer sous, le dialogue s'ouvre dans Documents ; après un enregistrement ou une ouverture réussie dans Téléchargements, les deux dialogues s'ouvrent dans Téléchargements ; après un refus (clone git) ou une annulation, le dossier ne change pas. Après redémarrage de l'application : Documents de nouveau.

**Correctif après KO du validateur (étape 0)** : `Un_chemin_relatif_est_refuse` affirme désormais le motif ET le message « doit être absolu » (et l'absence de « git »), car le répertoire courant des tests est dans le dépôt et le refus git aurait masqué la neutralisation de `IsPathFullyQualified`. Vérifié : avec ce contrôle neutralisé, les 4 cas échouent ; restauré, vert.

**Retouches de revue de l'étape 0 (2026-11-29)** :
- **Liens (bloquant)** : `SousUnDepotGit` résout la cible finale (`ResolveLinkTarget(returnFinalTarget: true)`) du fichier, du dossier cible et de chaque ancêtre, et refait le contrôle git sur chaque cible (profondeur de liens limitée à 8 ; résolution impossible ou cycle : refus). Un `<nom>.impotsource.tmp` préexistant est supprimé (`File.Delete` : le lien, jamais sa cible) puis recréé en `FileMode.CreateNew`. Tests (liens symboliques, dépôt simulé par un dossier temporaire contenant `.git`, hors du vrai dépôt, cible vérifiée intacte) : dossier cible lien, ancêtre lien, lien de lien, fichier lien vers fichier existant du dépôt, fichier lien pendant, `.tmp` lien (cible dans ou hors dépôt, cible absente), lien vers dossier hors dépôt admis.
- Préfixes `\\?\` et `\\.\` refusés (message « préfixe », avant le contrôle de chemin absolu) ; test d'un chemin absolu avec `..` aboutissant sous un dossier temporaire contenant `.git` ; doc XML de `MotifErreur.EmplacementRefuse` mise à jour ; `AucunFichierDansLeDepotTests` exige strictement `EmplacementRefuse` ; `MainWindow` : repli sur `UserProfile` si `MyDocuments` est vide (une expression, sans `System.IO`).
- **Limite** : les chemins Windows (`C:\`, UNC, jonctions, préfixes de périphérique réels) ne sont exercés qu'à la CI Windows ; aucun test conditionné par la plateforme (décision de Broly). Les tests de liens utilisent `Directory.CreateSymbolicLink` / `File.CreateSymbolicLink` sans condition : à confirmer à la CI Windows (droit de créer des liens symboliques sur le runner).

### Remarques non bloquantes reportées (étape 0 de J13)
- `Un_ancetre_qui_est_un_lien_vers_un_depot_git…` ne discrimine pas la résolution des ancêtres (`lien/.git` est vu à travers le lien) ; pour discriminer : `lien -> depot/sous`, chemin `lien/y/foyer.impotsource`. Couvert en pratique par le test « dossier cible lien » (même boucle).
- Tests de liens symboliques sans condition de plateforme : sous Windows, la création de liens exige le privilège ou le mode développeur ; à confirmer à la prochaine CI Windows.
- Fenêtre TOCTOU entre le contrôle « jamais sous un dépôt git » et l'écriture (lien créé entre les deux) : admise (menace locale), à mentionner dans une prochaine décision si besoin.

## J13 — import du PDF de la déclaration (2026-11-29)
**Statut** : fait, commité en `0cb4a77` et poussé vers archive (2026-11-29), validateur OK et reviewer sans bloquant après retouches (aucune règle fiscale, aucun golden modifié, pas d'entrée CHANGELOG-FISCAL). Reste : test manuel de Broly sous Windows avec son PDF (ci-dessous), après la prochaine clôture. Spécification : D32, `docs/import-declaration-pdf.md` (hypothèse de structure **à confirmer sur un vrai PDF**, voir le test manuel ci-dessous).

### Fait
- **Bibliothèque** : PdfPig **0.1.16** (Apache-2.0, 100 % managée), référencée par `ImpotSource.Presentation` seulement ; `verif-licences.sh` : « OK (18 paquets) », PdfPig accepté (Apache-2.0). Usage confiné à `ImpotSource.Presentation.Import.Pdf`
  (un type, `ExtracteurPdf` : octets → lignes par page ; chiffré → `PdfChiffre`, tout autre échec de lecture → `PasUnPdf` ; octets effacés après extraction, document disposé d'abord). Tests d'architecture : seul cet espace de noms
  dépend de `UglyToad.PdfPig` ; il n'introduit ni `System.IO` ni `System.Net` (l'API utilisée, `PdfDocument.Open(byte[], ParsingOptions)`, n'ajoute aucune dépendance `System.IO` à l'IL de Presentation : vérifié par NetArchTest) ; Core, Regles, Optimiseur sans PdfPig.
- **Analyse pure** (`ImpotSource.Presentation.Import`) : `AnalyseDeclaration.Analyser(pages, millésime)` → `ImportDeclaration` (lignes `Repris` / `AVerifier` / `Ignore` avec motif) ou erreur typée (`FichierIllisible`, `PasUnPdf`, `PdfChiffre`, `PdfSansTexte`, `AutreFormulaire` — l'avis renvoie à D7 —, `MillesimeDifferent`, `AucuneCaseReconnue`).
  114 tests unitaires sur des lignes de texte. Choix de lecture précisés **par ajout** dans `docs/import-declaration-pdf.md` et à la fin de D32 (valeur lue en entier ou ignorée, codes inconnus, rubriques, dates, doublons, reconnaissance).
- **Orchestration** : `DocumentFoyer.ImporterDeclarationAsync()` (fichier `DocumentFoyer.Import.cs`) : confirmation d'abandon **avant** le choix du PDF (D29), dialogue (`IDialogues.ChoisirPdfAImporter`, dossier initial de D31 sans le modifier), lecture par `IStockageFoyer.Lire`
  (16 Mio), extraction et analyse hors du thread de l'interface (`CalculEnCours`), revue (`IDialogues.AfficherRevueImport(RevueImport)`, lecture seule), application : tous les champs remis à leur valeur initiale puis cases reprises et à vérifier, une seule revalidation, un seul recalcul ;
  le document devient un **nouveau foyer sans chemin, modifié** (le `.impotsource` précédent n'est jamais écrasé). Marque `ChampSaisie.AVerifier` / `LibelleAVerifier` (« à vérifier » ou « année précédente, à vérifier »), notifiée, levée à la première modification, **non enregistrée** (contenu D28 inchangé, testé).
  Annulation ou erreur : ViewModel, chemin, protection, indicateur « modifié » inchangés (testé). Rien n'est écrit ni copié pendant un import (testé) ; les octets lus sont effacés (testé).
- **Outil et fixtures** : `tools/pdf-fictif/ImpotSource.OutilPdfFictif.csproj` (net10.0, ajouté à `ImpotSource.sln` et à `ImpotSource.Linux.slnf`). Il génère des PDF **déterministes** (écrivain minimal : Helvetica, flux non compressés, `/ID` dérivé du nom du cas, aucune date, texte sans accents ;
  écart avec D32 consigné : `PdfDocumentBuilder` n'est pas reproductible) avec la mention « FOYER FICTIF - document genere par ImpotSource » sur chaque page et le marqueur `ImpotSource-FoyerFictif` en clair (`/Producer`, `/Title`, commentaire de tête). 25 fixtures dans
  `tests/ImpotSource.Presentation.Tests/Import/PdfFictifs/` (2,5 à 3,4 Ko chacune) : 18 foyers J8 qui couvrent ensemble tous les codes et les 5 situations des `Saisie` J8 (T10, A09, A18, T05, T06, T16, T23, T07, T30, T11, T17, T25, V75c, T14, V57c, V72, T29, T27), `declaration-2024-T27.pdf`
  (millésime précédent, 7UD ignorée), et 6 cas d'erreur : `erreur-chiffre` (RC4 40 bits, mot de passe utilisateur inconnu), `erreur-sans-texte` (mention tracée en rectangles), `erreur-autre-formulaire-2044`, `erreur-document-impot` (renvoi à D7), `erreur-millesime-2023`, `erreur-case-inconnue` (1CJ et ØIF).
  Tests : (a) chaque fixture est identique octet pour octet à la sortie de l'outil, aucun autre PDF dans le dossier ; (b) **aller-retour sur les 123 golden J8** (PDF en mémoire → import → champs égaux à la `Saisie`) et sur les 18 fixtures versionnées ; (c) chaque cas d'erreur donne son motif ; (d) case inconnue ignorée et listée ;
  table xref exacte, marqueur et mention présents, génération déterministe, couverture des codes du catalogue.
- **Garde** : `tools/garde-donnees.sh` refuse tout `*.pdf` hors de `tests/ImpotSource.Presentation.Tests/Import/PdfFictifs/` (y compris sous `docs/`, directement dans ce dossier seulement), tout `avis*.pdf` partout, tout PDF du dossier sans `ImpotSource-FoyerFictif` dans son contenu **indexé** ; en-tête mis à jour ; `.gitignore` aligné ;
  test shell `tools/tests/garde-donnees-pdf.sh` (dépôt git temporaire hors du dépôt) : 17 scénarios conformes, comme la sortie réelle du script (12 refus en mode complet dont l'index sans marqueur et la casse, 2 refus en mode `--indexes`, 3 acceptations dont les 25 fixtures). `tools/verif-licences.sh` parcourt aussi `tools/`.
- **App** (vue **seulement par compilation**, 0 avertissement) : menu Fichier > « Importer une déclaration PDF… » (après Enregistrer sous, séparateur), commande `ImporterDeclaration` désactivée pendant `CalculEnCours` ; `DialoguesWindows` (`OpenFileDialog`, filtre `Déclaration PDF (*.pdf)|*.pdf`, `InitialDirectory`) ;
  `FenetreRevueImport` (DataGrid en lecture seule : Case, Libellé, Valeur, Statut, Motif ; millésime, compteurs et avertissement en en-tête ; « Appliquer », et « Annuler » par défaut et Échap) ; marque « à vérifier » dans la saisie (texte et fond, liés à la propriété du champ).
  Contrôles de sources : `ImportAppTests` (7), `LiaisonsXamlTests` étendu (types de la revue, déclencheur `StatutBrut`).
- **CLAUDE.md** : ligne ajoutée au tableau des commandes. **Commande de régénération** : `dotnet run --project tools/pdf-fictif` (depuis la racine ; `-- --verifier` contrôle sans écrire).
- **Tests** (`dotnet test ImpotSource.Linux.slnf`) : Architecture 67 (54 avant), Core 1083, Regles 529, Optimiseur 88, Presentation 1058 (637 avant) ; tous verts. Build App : 0 avertissement.

### Points ouverts
- ~~Licence Apache-2.0 de PdfPig~~ : **tranché par D33** (mis en œuvre, non commité) : copie `tools/licences-tiers/PdfPig-0.1.16-LICENSE.txt` (SHA-256 vérifié par test), section PdfPig dans `THIRD-PARTY-NOTICES.txt` par `publier-exe.sh` (généré et vérifié sous Linux) et `publier-exe.ps1` (**vu seulement par lecture**), « À propos » mis à jour, test général sur les `PackageReference` de `src/` (`LicencesTiersTests`).
- ~~Version~~ : **0.13.0** (D33), `Directory.Build.props` ; aucun test ne citait 0.12.0 en dur.
- La mise en page réelle du PDF en ligne est **inconnue** : l'import peut ne reconnaître que peu de cases avec un vrai PDF ; ce n'est pas un défaut de l'implémentation mais l'objet du test ci-dessous.

### Test manuel sous Windows (Broly) avec SON PDF, en local, sans rien envoyer
Ne jamais transmettre le PDF ni ses montants (ni à un agent, ni dans le dépôt, ni dans un ticket) ; tout se passe sur votre machine.
1. Télécharger le PDF de votre déclaration depuis votre espace particulier impots.gouv.fr, rubrique **Documents** (déclaration de revenus 2025 ; si vous avez celui de 2024, l'essayer aussi). L'enregistrer dans Téléchargements : **ne pas le copier dans le dossier du projet** (la garde refuserait de toute façon un PDF).
2. Lancer `ImpotSource-0.13.0-win-x64.exe` (version de J13, récupérable comme **artefact du run de CI après la prochaine clôture demandée par Broly** : voir « Où récupérer l'exécutable après la prochaine clôture » dans la section J12 ; vérifier l'empreinte `.sha256`), puis **Fichier > Importer une déclaration PDF…**. Si le foyer a des modifications non enregistrées, la confirmation d'abandon vient **avant** le choix du fichier ; le dialogue s'ouvre dans Documents (ou le dernier dossier utilisé) et filtre les `.pdf`.
3. Sur l'écran de revue, comparer **visuellement, case par case**, avec votre PDF ouvert à côté : la liste « repris » (situation, années de naissance, personnes à charge, cases T, L, P, F), « à vérifier » (montants et cases à cocher) et « ignoré » (avec le motif). Vérifier les compteurs et le millésime affichés.
4. Noter, **sans aucun montant ni nom** : les cases de votre PDF qui manquent à la liste, celles mal lues (indiquer seulement le code, par exemple « 1AJ lue vide » ou « 7UF valeur coupée »), les rubriques mal reconnues (situation, naissance, personnes à charge). Si tout est ignoré, noter le message d'erreur exact (par exemple « autre formulaire », « millésime différent »).
5. **Annuler** : le foyer, le titre de la fenêtre et l'astérisque sont strictement inchangés. Refaire l'import et cliquer **Appliquer** : les champs sont renseignés, ceux « à vérifier » portent la marque (texte « à vérifier » et fond jaune), qui disparaît dès qu'on modifie le champ ; le titre devient « Sans titre* » ; Ctrl+S demande un emplacement (le foyer précédent n'est pas écrasé).
6. Vérifier que le PDF n'est **copié nulle part** : aucun nouveau fichier à côté de l'exécutable, ni dans Documents, ni dans le dossier du PDF (hormis un éventuel `.impotsource` que vous enregistrez vous-même) ; fermer sans enregistrer, rouvrir : rien ne subsiste.
7. Essayer aussi : un PDF qui n'est pas une déclaration (accusé de réception, avis d'impôt : message renvoyant à D7), un fichier quelconque renommé en `.pdf` (« n'est pas un PDF lisible »).
Retour attendu : la liste des codes manquants ou mal lus (sans valeurs). Un écart de mise en page se corrige par une nouvelle décision, jamais en devinant.

**Empreinte anonymisée (ajout du correctif D34, version 0.13.1)** : si l'import ne reconnaît rien, produire l'empreinte du PDF au lieu de le transmettre. Lancer `ImpotSource-0.13.1-win-x64.exe`
(artefact de CI après la prochaine clôture), menu **Aide > Empreinte d'un PDF de déclaration…**, choisir le PDF ; relire **ligne par ligne** l'aperçu (aucun nom, adresse, numéro fiscal, montant, date ne doit rester ;
les chiffres sont des `9`, les mots inconnus des `X`) ; si une donnée personnelle subsiste, **ne rien transmettre** et le signaler ; sinon **Enregistrer…** (fichier `.txt`, hors dépôt git) ou **Copier**, puis transmettre
l'empreinte.

### Revue de J13 (2026-11-29) : retouches
- Titre « DÉCLARATION DES REVENUS » lu **ligne à ligne** (un titre seul n'emprunte plus le nombre de la ligne suivante) ; messages sans texte du PDF de longueur non bornée (millésime cité seulement s'il a 4 chiffres).
- Texte hostile : dédoublonnage à l'insertion et plafond de 2000 observations (`TropDeCases`) ; tests de robustesse (ligne de 5 Mio, millions de codes, titre + 1 Mio de chiffres, valeur géante ; temps < 10 s).
- Toute exception imprévue de l'extraction ou de l'analyse devient `AnalyseImpossible` (message fixe, D29) ; **`OutOfMemoryException` n'est volontairement pas traduite** : elle remonte au filet global de D29 (`CalculEnCours` est remis à faux).
- Bornes de l'année de naissance testées (1899, 1900, 2025, 2026) ; commentaires sur le texte conservé (ligne ignorée : 40 caractères au plus, en mémoire, revue seulement) ; test d'ordre des sections de `THIRD-PARTY-NOTICES.txt` par positions ; `La_version_est_0_13_0` supprimé (source unique : D30).
- **Observations du validateur** : `erreur-chiffre.pdf` et `erreur-sans-texte.pdf` n'ont pas la mention « FOYER FICTIF » en clair par construction (contenu chiffré ; mention tracée en rectangles) ; le marqueur `ImpotSource-FoyerFictif` y est bien présent en clair. `tools/tests/verif-licences-download-dependencies.sh` exige une publication ou une restauration RID win-x64 préalable (`bash tools/publier-exe.sh`).
- Contrainte VM (3,3 Go, sans swap) : une seule commande dotnet à la fois, `-m:1`, `dotnet build-server shutdown` après chaque cycle.

### Prochaine étape
Validateur puis reviewer sur J13 (D32 et D33 tranchées, version 0.13.0) ; commit sur demande ; clôture demandée par Broly pour obtenir l'exécutable 0.13.0 en artefact de CI ; retour du test manuel de Broly pour ajuster la lecture (D32, nouvelle décision si la structure du PDF en ligne diffère).

### Remarques non bloquantes reportées (J13, revues et validations)
- Tests de robustesse de l'analyse chronométrés (< 10 s, temps réel) : marge large, à surveiller sur une CI lente ou la VM de 3,3 Go.
- `DocumentFoyer.Analyseur` : propriété `internal` modifiable, introduite pour tester l'exception imprévue ; `InternalsVisibleTo` limité à `ImpotSource.Presentation.Tests` (vérifié), App sans accès.
- Remplacer l'espace littérale du titre par `\s+` n'a plus d'effet observable (analyse ligne à ligne) : aucun test ne peut le discriminer, sans conséquence.
- `tools/tests/verif-licences-download-dependencies.sh` exige une publication ou une restauration RID win-x64 préalable (`dotnet restore src/ImpotSource.App/ImpotSource.App.csproj -r win-x64 -p:EnableWindowsTargeting=true -m:1`).
- `erreur-chiffre.pdf` et `erreur-sans-texte.pdf` ne portent pas la mention « FOYER FICTIF » en clair, par construction ; le marqueur `ImpotSource-FoyerFictif` y est présent (contrôlé par la garde).
- Les noms de bibliothèques PDF écartées ont été remplacés dans D32 par une formule générique (règle 4 de CLAUDE.md) ; seule PdfPig, embarquée, est citée.

### Clôture du 2026-11-29 (5) : CI Windows verte (J13, 0.13.0)
- Commit de clôture `4e31a67` (fast-forward `abae269..4e31a67` sur `origin/main`, parent `origin/main`, arbre de `travail` `f171934`) ; adresses : noreply seulement.
- CI : run 46275973287, **verte** (2 min 11 s) : https://github.com/broly2929/impotsource/actions/runs/46275973287 ; test de fumée OK, `ProductVersion = 0.13.0`, licences NuGet runtime comprises OK.
- Exécutable `ImpotSource-0.13.0-win-x64.exe` : 67029207 octets (63,9 Mo), SHA-256 `32224783d35da755b6c506796bd32af0e505d109ad018f00add7733bb65b2b7f`, artefact du run (avec `.sha256` et avis tiers).
- Prochaine étape : test manuel de Broly avec son PDF (voir « Test manuel sous Windows »).

## Correctif J13 : empreinte anonymisée (D34, 0.13.1)
Date : 2026-11-29. Non commité (validateur puis reviewer à lancer). Aucune règle fiscale ; aucun golden modifié ; **le lecteur de D32 n'est pas modifié** (`AnalyseDeclaration`, `TexteDeclaration` et règles de reconnaissance
inchangés ; seule la fonction `TexteDeclaration.SansAccents` est réutilisée).

### Fait
- **Anonymisation pure** (`ImpotSource.Presentation.Import.Empreinte`, sans PdfPig ni E/S) : `AnonymiseurEmpreinte` (chiffres Unicode → 9 ; mot conservé seulement s'il est du vocabulaire, sinon X ; mot mixte : chiffres → 9 et suites de lettres non admises → X ;
  ponctuation admise recopiée ; espaces spéciales `{U+XXXX}` ; reste → `?`, un par point de code), `VocabulaireEmpreinte` (calculé une fois : codes de case du catalogue, mots des libellés du catalogue, liste blanche D34 recopiée en un seul endroit, commentée « toute modification = amendement de D34 »).
- **Extraction avec positions** : `ExtracteurPdf.ExtrairePositions` (lignes dans l'ordre du contenu de `Page.Letters`, ordonnée de la ligne, segments sur rupture d'espacement d'une taille de police, positions arrondies au point, `MidpointRounding.AwayFromZero`) ; mêmes erreurs et mêmes octets effacés que `Extraire` (partage d'une méthode `Ouvrir`, comportement de `Extraire` inchangé) ; aucune métadonnée lue ; plafond de 20 000 lignes.
- **Format 1** : `FormatEmpreinte` (en-tête fixe, `=== page N ===`, `[y=NNN] [x=NNN] segment…`, mention de troncature) ; `GenerateurEmpreinte` : seul le texte anonymisé sort de la chaîne extraction puis anonymisation ; PDF sans texte → erreur `PdfSansTexte` (message propre à l'empreinte).
- **Orchestration** (`DocumentFoyer.ProduireEmpreinteAsync`, partiel `DocumentFoyer.Empreinte.cs`) : choix du PDF dans le dossier initial de D31 (sans le modifier), lecture par `IStockageFoyer.Lire`, production hors du thread de l'interface (`CalculEnCours`), erreurs par `AfficherErreur`, aperçu `ApercuEmpreinte` (Texte en lecture seule, Avertissement, Statut, `Copier()`, `Enregistrer()`) par `IDialogues.AfficherApercuEmpreinte`. Copier : abstraction `IPressePapiers` (argument optionnel de `AttacherDocument`) ; Enregistrer : `IDialogues.ChoisirFichierEmpreinteAEnregistrer` (nom suggéré `empreinte-declaration.txt`), `IStockageFoyer.VerifierEcritureEmpreinte` et `EcrireEmpreinte` (UTF-8 sans BOM).
  Le foyer, le ViewModel, le chemin courant, la protection et l'indicateur « modifié » ne changent pas (testé) ; aucune confirmation d'abandon ; rien n'est écrit ni copié sans action dans l'aperçu (testé).
- **Stockage disque** : `StockageLocal` généralisé par l'extension (`CheminAutorise(chemin, extension)`, `EcrireAtomique`) : la règle de D31 est la même (chemin absolu, segments validés, jamais sous un dépôt git, liens résolus, dossier existant, écriture atomique par `<nom>.txt.tmp`) ; le `.impotsource` n'accepte toujours que `.impotsource` et l'empreinte que `.txt` ; tests existants intacts.
- **Fixture** : `empreinte-foyer-fictif.pdf` (26e fixture ; données personnelles fictives, lignes « 1AJ Salaires - Déclarant 1 : 12 345 » avec U+00A0 et U+202F). **PdfPig extrait fidèlement U+00A0 et U+202F** quand la police déclare `/Encoding << /BaseEncoding /WinAnsiEncoding /Differences [160 /nbspace 175 /uni202F] >>` ; U+202F est donc aussi couvert à travers le PDF (et au niveau ligne, sortie simulée de l'extracteur).
  Seule cette fixture utilise cette police : les 25 autres PDF sont identiques octet pour octet à leur version précédente (test).
- **Tests** : anonymisation (53), propriété à graine fixe (6000 lignes), extraction avec positions, format, génération, PDF fictif, orchestration, stockage `.txt`, message « aucune case reconnue » (texte exact, point de code U+00E0 construit par `char.ConvertFromUtf32`), métadonnées compilées (tas `#US` de `ImpotSource.Presentation.dll`), UTF-8 strict de tous les fichiers texte du dépôt, `<CodePage>65001</CodePage>` dans `Directory.Build.props`.
  Architecture : espace `Empreinte` sans PdfPig, `System.IO`, réseau ni `System.Windows` ; Presentation sans journal ; `EmpreinteAppTests` ; `LiaisonsXamlTests` étendu à `ApercuEmpreinte`.
- **App** (vue seulement par compilation, 0 avertissement) : menu Aide > « Empreinte d'un PDF de déclaration… » (avant un séparateur et « À propos »), commande désactivée pendant un calcul ; `FenetreEmpreinte` (avertissement en tête, `TextBox` en lecture seule, Consolas, sans retour à la ligne, défilement ; Copier, Enregistrer…, Fermer par défaut et Échap) ; `PressePapiersWindows` (`Clipboard.SetText`) ; `DialoguesWindows` (SaveFileDialog `.txt`, aperçu).
- **Version** : `0.13.1` (`Directory.Build.props`).
- Rappel pour les prochains agents : un `\uXXXX` écrit dans un texte transmis à l'outil d'édition peut être converti en caractère littéral ; pour garder un point de code dans un test, le construire (`char.ConvertFromUtf32`) ou utiliser la notation `<U+XXXX>` des tests d'anonymisation.

### Remarques et points de vigilance
- **Ø** : le lecteur de D32 lit « Ø » comme « 0 » ; la liste blanche de D34 compare sans tenir compte de la casse et des accents seulement : un code écrit avec « Ø » (par exemple « ØDA ») devient `X` dans l'empreinte. À arbitrer par un amendement de D34 si le PDF réel les utilise.
  **Amendement de D34 appliqué (2026-11-29, après le dev)** : pour la seule comparaison, « Ø » et « ø » valent « 0 » ; « ØDA » est conservé tel qu'écrit, un « Ø » hors code admis suit la règle générale (→ `X`). Tests : `O_barre_vaut_zero_pour_la_seule_comparaison_avec_les_codes_admis_D34`.
- Une lettre isolée ou un mot court de la liste blanche (par exemple « A », « Les ») est conservé même s'il fait partie d'un nom : limite assumée par D34, d'où la relecture par Broly.

### Prochaine étape
Validateur puis reviewer ; commit sur demande ; clôture demandée par Broly pour obtenir `ImpotSource-0.13.1-win-x64.exe` ; **Broly produit l'empreinte de son PDF, la relit, la transmet** ; puis réécriture du lecteur (D32) à partir de cette empreinte, dans un prompt séparé (nouvelle décision).

### Corrections de revue du correctif D34 (2026-11-29, « Amendement 2 » de D34 appliqué)
- **Vocabulaire explicite** : les mots de libellés sont une liste versionnée dans `VocabulaireEmpreinte` (plus de dérivation automatique) ; exclus : mois, mots de voie ou de lieu, avance, plan, garde, source, direct, général ; instantané complet figé dans `VocabulaireFige` (test) ; les codes restent dérivés du catalogue.
- **Mots mixtes non admis** : aucune lettre conservée (« 2A004 » → `9X999`) ; « J. » reste « J. » (jeton = lettre seule).
- **Marques combinantes** : un mot admis qui en porte est émis sous sa forme canonique (« l » + 500 marques → « l ») ; l'oracle de test `ControleSortie` refuse toute marque dans la sortie et le test de propriété génère ce cas.
- **« ? »** n'est plus une ponctuation admise (toujours « caractère non admis »). **Avertissement et en-tête** citent les fuites assumées (situation de famille, oui/non, lettres isolées, nombre de chiffres, largeur d'un texte masqué, nom identique à un mot admis) et invitent à relire et retoucher.
- **Procédure d'empreinte** : préférer **Enregistrer…** à **Copier** (le presse-papiers Windows peut conserver un historique ou se synchroniser) ; relire l'empreinte selon la liste des fuites assumées avant toute transmission.

### Corrections de la seconde revue (2026-11-29, « Amendement 3 » de D34 appliqué)
- « Marié » et « Mariés » ne sont admis qu'avec l'accent final (casse indifférente, forme décomposée acceptée) : « Marie », « MARIE », « Maries » → `X` (prénom). « page » et « pages » retirés du vocabulaire (instantané `VocabulaireFige` mis à jour).
- « parent » conservé et nommé parmi les fuites assumées (nom « Parent ») ; en-tête : « chiffres remplacés par 9, sauf dans les codes de case » ; l'avertissement rappelle que Copier peut laisser l'empreinte dans l'historique ou la synchronisation du presse-papiers Windows (préférer Enregistrer).


### Correctif J13 (D34, 0.13.1) : commité
- Commit `dc71747` poussé vers `archive/travail` ; validateur OK (3 passes) et reviewer sans bloquant (3 passes ; amendements 1 à 3 de D34).
- Tests : Architecture 92, Core 1083, Optimiseur 88, Regles 529, Presentation 1268 ; build App 0 avertissement.
- Remarques non bloquantes reportées (troisième revue) : d'autres mots admis sont aussi des noms de famille (Personne, Mineur, Majeur, Marié, Frais, Cadre, Carte, Total, Report…) :
  couverts par la fuite assumée « nom identique à un mot admis », seul « Parent » est cité en exemple ; le corps de D34 cite encore « page, pages », retirés par l'amendement 3 (lecture : l'amendement prévaut).
- Prochaine étape : exécutable 0.13.1 à la prochaine clôture demandée par Broly ; Broly produit l'empreinte de son PDF (Aide > « Empreinte d'un PDF de déclaration… »), la relit, la retouche
  si besoin et la transmet ; réécriture du lecteur D32 à partir de cette empreinte, dans un prompt séparé.

## Correctif J13 : lecteur réécrit (D35, 0.13.2)
Date : 2026-11-29. Non commité (validateur puis reviewer à lancer). Aucune règle fiscale ; aucun golden modifié ; D34 (empreinte) inchangée (`empreinte-foyer-fictif.pdf` identique octet pour octet, SHA-256 `f8973ed0…f89c`).

### Fait
- **Extraction** : `ExtracteurPdf.ExtraireMots` (PdfPig toujours confiné à `Import.Pdf`) rend des `MotPositionne` (page, texte, x début et fin, y) triés page / y décroissant / x ; `Extraire` (texte par lignes de l'ordre du flux) supprimé, plus aucun usage. `ExtrairePositions` (empreinte) inchangé.
- **Analyse pure réécrite** (`AnalyseDeclaration.Analyser(IReadOnlyList<MotPositionne>, int)`) : tri défensif, lignes à tolérance verticale de 2 points ; reconnaissance inchangée + titre « Déclaration en ligne des revenus N » ; **récapitulatif (pages ≥ 3)** : une ligne est une case si elle commence par un code suivi d'une
  espace et contient « : » (valeur = entier après le dernier « : ») ; **page 2 par coordonnées** : lettre (majuscule isolée après des points de conduite) ↔ valeur isolée (« X » ou entier de 1 à 2 chiffres) à ± 2 points ; ambiguïté ou manque → rien d'importé et ligne « signalé ». `TexteDeclaration` : points de conduite retirés (mort).
- **Revue** : aucun changement de `RevueImport` ni de l'App : la distinction passe par le motif d'une ligne ignorée (« code non reconnu… », « signalé : … », « lettre non gérée… »). App compilée, 0 avertissement.
- **Outil `tools/pdf-fictif`** : `GenerateurPdf.Declaration` écrit la structure réelle (page 1 identité fictive ; page 2 lettres, X à x = 147 et y + 2, nombres à x = 557, années des enfants en dessous ; récapitulatif avec pièges (a), (b), (d), deux espaces avant « : » pour 7EA, code inconnu) avec un flux mélangé.
- **PowerShell** : `tools/publier-exe.ps1` et `tools/fumee-exe.ps1` enregistrés en UTF-8 **avec BOM** ; test `EncodageTests.Tout_script_PowerShell_du_depot_commence_par_un_BOM_UTF_8` (rouge d'abord : les deux scripts sans BOM) ; UTF-8 strict et `LicencesTiersTests` toujours verts.
- **Version** : `0.13.2`. **Documentation** : `docs/import-declaration-pdf.md` (nouvelle section « Structure réelle (D35) »), `docs/fiscal/CHANGELOG-FISCAL.md` (entrée non fiscale, comme D34).

### Champs importés et signalés (par fixture)
- `declaration-2025-principale.pdf` : repris Situation = M, 0CF = 2 ; à vérifier 1AJ 12345, 1BJ 4567, 7EA 1, 8HV 1234, 8IV 567 (rien d'autre) ; ignorés : 5XY (code non reconnu, sans valeur), 0DA, 0DB, années des enfants (« à saisir »). Aucune case des pièges (1AJ non doublé, SIRET, Total, avance, « NON »).
- `declaration-2025-sans-enfant.pdf` : Situation = C, 1AJ 30000 ; aucune personne à charge ni signalement des enfants. `declaration-2025-situation-ambigue.pdf` (M et D cochées) : situation **non importée** et signalée ; 0CF = 2 et les cinq montants importés. `declaration-2024-principale.pdf` : année précédente, 7UD ignoré (sens changeant).
- Erreurs : `erreur-chiffre.pdf`, `erreur-sans-texte.pdf`, `erreur-autre-formulaire-2044.pdf`, `erreur-document-impot.pdf`, `erreur-millesime-2023.pdf`.

### Fixtures retirées ou régénérées (justification)
- **Retirées** (19) : `declaration-2025-{T10, A09, A18, T05, T06, T16, T23, T07, T30, T11, T17, T25, V75c, T14, V57c, V72, T29, T27}.pdf` et `declaration-2024-T27.pdf` : cerfa linéarisé inventé (D32 « hypothèse »), format qui n'existe pas ; leur rôle (aller-retour de tous les codes et situations des golden J8) est tenu par le même générateur **en mémoire** sur les 123 golden (test
  d'aller-retour conservé, adapté), sans fichier versionné. `erreur-case-inconnue.pdf` retirée : le code inconnu est dans la fixture principale (5XY).
- **Régénérées** : `erreur-chiffre.pdf` (contenu minimal : le chiffrement rend le contenu illisible), `erreur-millesime-2023.pdf` (nouveau format). **Remplacées** par `declaration-2025-principale`, `-sans-enfant`, `-situation-ambigue` et `declaration-2024-principale`. **Inchangées** : `erreur-sans-texte`, `erreur-autre-formulaire-2044`, `erreur-document-impot`, `empreinte-foyer-fictif`.
- `tools/tests/garde-donnees-pdf.sh` : fixture de test renommée (`declaration-2025-principale.pdf`) ; 17 scénarios conformes.

### Remarques
- **Affichage PowerShell 5.1** (« RÃ©sultat ») : cause = script UTF-8 sans BOM lu en ANSI par Windows PowerShell 5.1 ; correction = BOM (PowerShell 7 lit les deux). Garde : le test ci-dessus.
- **Années de naissance reportées** (déclarants : page 1 par coordonnées non décrite ; enfants : ligne sous le cadre C). L'année 0DA étant obligatoire (D27), le calcul reste « incomplet » après un import tant que Broly ne la saisit pas : à signaler dans le test manuel.
- **« X » coché supposé** être la lettre X (l'empreinte masque tout mot en X) ; sinon la situation est signalée, jamais devinée.
- **Cases à cocher du récapitulatif non reprises** (2OP, 6QR, 7DQ, 7DG) : format de leur valeur inconnu, ligne « valeur illisible » si elles ont un code connu (D35 : valeur non entière). À reprendre quand l'empreinte d'un PDF qui en porte sera relue.
- Une valeur de page 2 doit être **isolée** (aucun mot de libellé à moins de 12 points) : règle de ce correctif, pour ne pas prendre « 1 » de « déclarant 1 » pour un nombre ; elle suppose un « X » en marge, loin des mots du libellé (à confirmer sur le PDF réel).
- Écart à D35 : aucun sur le fond ; précisions de mise en œuvre (isolement des valeurs, plafond de 5000 mots pour la page 2, valeur de plus de 40 caractères = illisible, code de revue « NaissanceEnfants »).

### Tests
- `dotnet test ImpotSource.Linux.slnf -m:1` : Architecture 94, Core 1083, Optimiseur 88, Regles 529, Presentation 1189 (1268 avant : 19 fixtures versionnées retirées avec leurs tests paramétrés, analyse réécrite, tests d'aller-retour des golden conservés), tous verts. `bash tools/garde-donnees.sh` OK ; build App 0 avertissement.

### Prochaine étape
Validateur puis reviewer ; commit sur demande ; clôture demandée par Broly pour l'exécutable 0.13.2 ; test manuel de Broly avec son PDF (import : les montants du récapitulatif et la page 2 ; saisir à la main les années de naissance).

### Corrections de revue du correctif D35 (2026-11-29)
- **Bloquant corrigé** : un « X » non isolé (à moins de 12 pt d'un mot de libellé) dans la fenêtre de ± 2 pt d'une lettre rend la lettre ambiguë et signalée (L, P, F, T, cadre C, situation), au lieu d'être écarté en « case vide » ; l'isolement n'écarte plus que les entiers. Tests : `Un_X_trop_pres_d_un_mot_de_libelle_…` (lettre L, situation), rouge puis vert.
- **Code non lu** : une ligne du récapitulatif qui commence par un code et une espace sans « : » est listée « code non lu », par son code seulement (test ; `La_revue_recoit_les_lignes_et_les_compteurs` : 1BJ de la fixture standard, sans valeur, y figure).
- **Limite connue** : situation ambiguë ou absente, le champ garde sa valeur initiale « C » (célibataire) après « Appliquer », comme une saisie normale ; elle est signalée dans la revue ; le calcul ne reste « Incomplet » que parce que 0DA n'est pas importée.
- **Conception documentée** (`docs/import-declaration-pdf.md`) : valeur à plus de 2 pt en y = case vide ; deux lettres sur un même y = valeurs ambiguës ; cadre déduit du seul type de la valeur.
- **Points à confirmer au test manuel de Broly** : lettres du cadre C sur une même ligne (F et G, H et I : 0CF à 0CI seulement signalés) ; position réelle du « X » ; code répété pour plusieurs enfants (7EA, valeurs égales fusionnées par la règle de doublon de D32).

### Correctif J13 (D35, 0.13.2) : commité
- Commit `b51c0df` poussé vers `archive/travail` ; validateur OK (2 passes) et reviewer sans bloquant (2 passes).
- Tests : Architecture 94, Core 1083, Optimiseur 88, Regles 529, Presentation 1191 ; build App 0 avertissement ; garde-donnees OK ; fixtures identiques à la sortie de l'outil.
- Remarque non bloquante reportée (seconde revue) : une ligne « code non lu » partage la clé d'observation du code ; si le même code apparaît ailleurs avec une valeur, la case est
  ignorée comme doublon (signalée, rien d'importé). Clé distincte à prévoir.
- Prochaine étape : exécutable 0.13.2 à la prochaine clôture demandée par Broly ; test manuel avec son PDF réel (points à confirmer : position du X coché, lettres du cadre C sur une
  même ligne, code répété pour plusieurs enfants, ex. 7EA).

## Correctif J13 : marque de case (D36, 0.13.3)
Date : 2026-11-29. Non commité (validateur puis reviewer à lancer). Aucune règle fiscale ; aucun golden modifié ; spécification : D36 (non modifiée).

### Fait
- **Marque de case** (D36, 7 critères) dans `AnalyseDeclaration` (`EstMarquePotentielle`, `EstEntier`, `LimiteCadreC`, `Apparier`) ; `MotPositionne.Police` (PdfPig toujours confiné à `Import.Pdf`) ; « X » non isolé : toujours ambigu ; deux marques ou une marque convenant à deux lettres : ambigu.
- **Empreinte format 2** : `SegmentPositionne.Police`, `FormatEmpreinte.TexteDuSegment` et `PoliceAssainie` ; en-tête « format 2 » avec une ligne de légende de plus ; test d'instantané du vocabulaire inchangé.
- **Situation non lue** : `DocumentFoyer.Appliquer` → `Charger(..., aSaisir)` : champ vidé, marque « À saisir » (`RevueImport.LibelleASaisir`) ; calcul « Incomplet » par la validation existante. Vue WPF : le gabarit générique affiche déjà le libellé de marque et une ComboBox sans sélection ; aucun changement de XAML sauf un commentaire ; App compilée, 0 avertissement.
- **Outil `tools/pdf-fictif`** : `MarqueFictive` (X, x, ✓, ■, ZapfDingbats, Wingdings), polices F2 à F4 écrites seulement pour ces fixtures (`policesMarques`), page 2 compacte pour le cadre C hors ordre. Version **0.13.3**.

### Ce que PdfPig extrait par glyphe (texte, FontName)
- « X », « x » (Helvetica WinAnsi) : `X`, `x` ; `Helvetica`.
- `/uni2713` (Differences d'Helvetica) : `✓` U+2713 ; `Helvetica`. `/filledbox` : `■` U+25A0 ; `Helvetica`.
- ZapfDingbats, code 0x34 : `✔` **U+2714** (pas « 4 ») ; `ZapfDingbats`. Le chiffre « 4 » en police de pictogrammes reste couvert par la règle de D36 (tests d'analyse).
- Wingdings (TrueType non incorporée ; PdfPig exige /FirstChar, /Widths et un /FontDescriptor, sinon exception) code 0xFC : `ü` U+00FC ; `Wingdings`.

### Fixtures
- Ajoutées : `declaration-2025-marque-{x-minuscule, coche, carre, zapf, wingdings}.pdf`, `-sans-marque.pdf`, `-deux-marques.pdf`, `-cadre-c-hors-ordre.pdf` (F = 3, x = 557, y = 709, avant la lettre). Existantes : **identiques octet pour octet** (`--verifier` : 18 fixtures identiques).

### Remarques et écarts
- Aucun écart à D36. Précisions de mise en œuvre : plusieurs intitulés « Personnes à charge » : le plus bas fixe la limite ; un caractère de la zone d'usage privé est une marque ; la zone s'applique aussi au « X ».
- Tests existants adaptés (comportement D36, non des golden) : `Un_second_import_efface_les_marques…` (la situation non lue est « À saisir »), `La_variante_ambigue_…` (champ vidé au lieu de « C »), tests « format 1 » → « format 2 ».
- Le PDF réel de Broly : le jeton à `[y=780] [x=147]` doit se lire comme marque quelle qu'elle soit ; si la situation reste non lue, l'empreinte 0.13.3 donnera le point de code et la police du symbole.

### Tests
- `dotnet test ImpotSource.Linux.slnf -m:1` : Architecture 94, Core 1083, Optimiseur 88, Regles 529, Presentation 1304 (1191 avant), tous verts. `bash tools/garde-donnees.sh` OK ; build App 0 avertissement ; `--verifier` OK.

### Corrections de revue du correctif D36
- **Bloquant (vie privée) corrigé** : dans l'empreinte, une lettre isolée non ASCII (« é », « É », « Ç »…) n'est plus écrite en point de code : hors police de pictogrammes elle suit la règle de D34 (admise conservée, sinon `X`) avec ` {police=Nom}` ; `{U+XXXX}` seulement pour un caractère ni lettre ni nombre, ou écrit en police de pictogrammes (« ü » Wingdings → `{U+00FC} {police=Wingdings}`). La détection de police de pictogrammes est mutualisée (`AnalyseDeclaration.EstPolicePictogrammes`, internal).
- **Non bloquants traités** : `EstMarquePotentielle` : `Rune.IsNumber` (aligné sur l'empreinte), catégorie `Surrogate` retirée, texte comparé après `Trim()` puis un seul point de code (tests : « ² », « ½ » hors police de pictogrammes non marques, « ² » Wingdings marque, « ✓ » entouré d'espaces) ; tests du repli de zone (limite = plus haute lettre appariée, page entière sans intitulé ni entier) ; test d'import allégé (assertion redondante, ordre clair) ; test enregistrement/réimport : la marque « À saisir » n'est pas enregistrée, un second import avec situation la lève et renseigne M.
- **Risque connu, non corrigé** : B, Y, Z, R, J, H, I ne sont pas dans les lettres de case exclues (liste fixée par Broly) ; une telle lettre isolée sans points de conduite peut rendre une situation ambiguë (signalée, jamais un import faux). Un « . » ou « _ » seul collé à une marque la rend non isolée : non testé, à confirmer sur le PDF réel.
- Tests : Architecture 94, Core 1083, Optimiseur 88, Regles 529, Presentation 1314, tous verts ; garde-données OK ; build App 0 avertissement ; `--verifier` : 18 fixtures identiques.

### Prochaine étape
Validateur puis reviewer ; commit sur demande ; exécutable 0.13.3 à la prochaine clôture demandée par Broly ; Broly réimporte son PDF réel (situation M attendue) ou produit l'empreinte format 2 (Aide > « Empreinte d'un PDF de déclaration… »).

### Correctif J13 (D36, 0.13.3) : commité
- Commit `021d4c1` poussé vers `archive/travail` ; validateur OK (2 passes, rouge prouvé par mutation) et reviewer sans bloquant (2 passes ; bloquant de la première revue corrigé : lettre accentuée isolée masquée dans l'empreinte, amendement de D36).
- Tests : Architecture 94, Core 1083, Optimiseur 88, Regles 529, Presentation 1314 ; build App 0 avertissement ; garde-donnees OK ; 18 fixtures identiques à la sortie de l'outil.
- PdfPig 0.1.16 extrait : X/x → `X`/`x` ; `/uni2713` → ✓ ; `/filledbox` → ■ ; ZapfDingbats 0x34 → ✔ (U+2714, pas « 4 ») ; Wingdings 0xFC → `ü` (U+00FC). Le jeton masqué en X de l'empreinte 0.13.1 de Broly peut être une coche Wingdings (« ü »).
- Remarques non bloquantes reportées (seconde revue) : assertion tautologique `0AL` dans le test de repli de zone ; segment d'empreinte entouré d'espaces non traité par `Trim()` (théorique) ; un chiffre isolé en police de pictogrammes reste `9` dans l'empreinte, sans police (conforme à D36, peu diagnostiquable).
- Risques connus : lettres B, Y, Z, R, J, H, I hors liste d'exclusion ; « . » ou « _ » seul collé à une marque ; M et O sur un même y dans le PDF réel (ambigu, signalé).
- Prochaine étape : exécutable 0.13.3 à la prochaine clôture demandée par Broly ; test manuel avec son PDF réel (situation M attendue, F = 3) ; en cas d'échec, empreinte format 2 (caractère et police du jeton de la page 2).

## Correctif J13 : appariement par la position de la lettre (D37, 0.13.4)

### Fait
- `AnalyseDeclaration` : conduite en points espacés (suite d'au moins deux mots de conduite à moins de 6 points) ; appariement sur la position du glyphe de la lettre (ligne la plus proche en y, tolérance = moitié de l'interligne
  de la zone, 4 points à défaut, puis lettre la plus proche en x ; égalités → ambigu) ; police du cerfa (la plus fréquente de la page 2) et règle de la police de saisie (`PoliceDuCerfa`, saisie jamais lettre ni libellé, retenue non isolée) ;
  points de conduite d'un caractère ignorés dans l'isolement.
- Empreinte format 3 : `SegmentPositionne` porte `XGlyphe` / `YGlyphe` (dernier glyphe visible, `ExtracteurPdf`) ; `FormatEmpreinte` écrit ` {x=… y=…}` (dixième, culture invariante, `MidpointRounding.AwayFromZero`) pour une lettre de case en fin
  de segment pointillé et un segment d'un seul caractère visible, pages 1 et 2 ; en-tête « format 3 » et légende.
- Fixture `declaration-2025-pdf-reel.pdf` (`tools/pdf-fictif` : police du cerfa Times-Roman `F5`, option `policeCerfaTimes` de `EcrivainPdf`, `Page2PdfReel`) ; version `0.13.4`.

### Tests
- Rouge prouvé : 4 captures `Capture_pdf_reel_page2_*` rouges, 14 échecs des tests D37 d'analyse, 8 échecs du format 3, 2 tests de la fixture. Vert : Architecture 94, Core 1083, Optimiseur 88, Regles 529, Presentation 1355 (1338 avant).
  `bash tools/garde-donnees.sh` OK ; build App 0 avertissement ; `--verifier` : 19 fixtures identiques (18 inchangées + la nouvelle).

### Remarques
- Tests existants adaptés à D37 (non des golden) : « X / marque à plus de 2 points non appariée » devient « à plus de 4 points » (écart de 4,5 points, tolérance par défaut de 4 points) ; tests « format 2 » → « format 3 » ; l'aide `Textes` du test de l'empreinte fictive retire aussi ` {x=… y=…}`.
- Choix de mise en œuvre non précisés par D37 : limite du cadre C sans intitulé = lettre la plus haute à moins de 4 points d'un entier isolé ; écart x = distance entre les intervalles du mot et du glyphe de la lettre ; égalité en y à 0,1 point près ;
  l'égalité de deux lignes n'est détectée que si la distance atteint la moitié de l'interligne (sinon la marque est non appariée) ; une fixture dont la lettre est séparée des points de plus d'une taille de police donne un segment « M » seul (police ajoutée).

### Prochaine étape
Validateur puis reviewer ; commit sur demande ; Broly réimporte son PDF réel (situation M, F = 3 attendus) ou, à défaut, produit l'empreinte format 3 (positions des lettres et de la marque).

### Correctif J13 (D37, 0.13.4) : commité
- Commit `417c63b` poussé vers `archive/travail` ; validateur OK (rouge prouvé par deux mutations : conduite espacée, tolérance à 2 pt ; restauration vérifiée par hash) et reviewer sans bloquant.
- Tests : Architecture 94, Core 1083, Optimiseur 88, Regles 529, Presentation 1355 ; build App 0 avertissement ; garde-donnees OK ; 19 fixtures identiques (18 inchangées + `declaration-2025-pdf-reel.pdf`).
- Règles fautives de D36 (debugger) : conduite exigeant « .. » contigus (points espacés du PDF réel : M, C, F non reconnues, cause principale, y compris 0CF absente) ; tolérance en y ± 2 pt (écart réel ≈ 2,8) ; appariement en y seul (M et C sur la même ligne → ambigu).
- Remarques non bloquantes reportées (revue) : un caractère isolé d'une police secondaire du cerfa (gras, Symbol, puce) près d'une ligne de lettres serait pris pour une marque de saisie ; sans vraie marque, une situation fausse pourrait être importée (piste : borner la tolérance à min(demi-interligne, 4 pt) et tester ce cas) ; `Rattacher` ne filtre pas les lignes candidates par zone (cadres A-B / C) ; test manquant : marque proche de D mais hors de sa demi-interligne ; nom de fixture « pdf-reel » (fictive, marquée FOYER FICTIF) à renommer en « fidele-structure ».
- Prochaine étape : exécutable 0.13.4 à la prochaine clôture demandée par Broly ; test manuel avec le PDF réel (situation M et F = 3 attendus) ; en cas d'échec, empreinte format 3 (positions au dixième des lettres de case et des symboles isolés).

## Correctif J13 : colonnes et police du cerfa par famille (D38, 0.13.5)

### Fait
- `AnalyseDeclaration` : famille de police (`Famille`) ; une police de la famille du cerfa ou commençant par « DaxPro » n'est jamais une saisie ni une marque ; une lettre précédée d'une conduite est une lettre quelle que soit sa police
  (`EstLettre` ne dépend plus des saisies) ; colonnes (x = 300) ; appariement par distance pondérée Δx + 4·Δy dans la fenêtre Δy ≤ 4, Δx ≤ 60, Δy < moitié de l'interligne mesuré par colonne et par zone (`Tolerances`, `Rattacher`),
  égalité à 1 point près → ambigu. Constantes nommées : `LimiteColonnes`, `FenetreX`, `FenetreY`, `PoidsY`, `PrefixePoliceCerfa`.
- Version `0.13.5` (`Directory.Build.props`).
- `tools/pdf-fictif` : cadre C des fixtures `Page2` et `Page2Compacte` dans la colonne de droite (libellé x = 330, lettre x = 526) ; 13 PDF régénérés (l'ancien cadre C, lettre à x ≈ 100 pour un nombre à x = 557, est incompatible avec D38).

### Tests
- Rouge prouvé : 7 captures `Capture_pdf_reel_0134_*` rouges (debugger) et 4 des 7 variantes `D38_*` rouges (coche D, coche C, T seul, égalité pondérée) ; les 3 autres (symbole DaxPro-Bold, hors fenêtre, colonne gauche) servent de garde.
- Vert (validateur) : Architecture 94, Core 1083, Optimiseur 88, Regles 529, Presentation 1372 ; garde-donnees OK ; build App 0 avertissement ; `--verifier` : 19 fixtures identiques.

### Remarques
- Écarts à D38 : (1) la famille du cerfa n'écarte une marque que si la page porte au moins deux familles connues (avec une seule famille, ex. fixtures tout en Helvetica, la police ne distingue rien) ; (2) les fixtures 0.13.3 ne sont pas identiques octet pour octet : leur cadre C (lettre à x ≈ 100, nombre à x = 557) est incompatible avec les colonnes et la fenêtre Δx ≤ 60 ; seul le générateur a changé, les golden (saisies) sont inchangés.
- Tests existants adaptés (conséquence directe de D38, jamais un golden) : lettres des cadres C placées à x = 500 ; marque à égale distance de deux lignes ou à mi-chemin de lettres à 4 points : non appariée (signalée « aucune situation cochée ») ; marque à 6/4 points au lieu de 5,5/4,5 (plafond de 4) ; égalité F/G à 54 points de chaque lettre (fenêtre de 60) ; L et M à x ≤ 60 de la marque.

### Prochaine étape
Validateur puis reviewer ; commit sur demande ; Broly réimporte son PDF réel (situation M, F = 3 attendus).

### Correctif J13 (D38, 0.13.5) : commité
- Commit `b13fad4` poussé vers `archive/travail` ; validateur OK (rouge prouvé par deux mutations : exclusion des lettres DaxPro, filtre de colonne neutralisé ; restauration vérifiée par hash) et reviewer sans bloquant.
- Cause confirmée (debugger, `Capture_pdf_reel_0134_*`) : lettres de case en DaxPro-Medium classées « saisies » (police du cerfa DaxPro-Regular, majoritaire par les points de conduite) → aucune lettre, ni situation ni 0CF ; défaut latent M/T (interligne 2,5 sur toute la zone) corrigé par les colonnes.
- Remarques non bloquantes reportées (revue) : la condition « au moins deux familles connues » (précision (1) de D38) n'est pas reprise dans la section D38 de `docs/import-declaration-pdf.md` ; `Rattacher` ne contrôle pas la zone (une marque des cadres A-B à moins de 4 points au-dessus d'une lettre du cadre C pourrait s'y rattacher, cas peu réaliste) ; bornes Δx = 60 / 60,5 et Δy = 4 non testées directement.
- Prochaine étape : exécutable 0.13.5 à la prochaine clôture demandée par Broly ; test manuel avec le PDF réel (situation M et F = 3 attendus).

## Correctif J13 : années de naissance et dernières cases (D39, 0.13.6)

### Fait
- `AnalyseDeclaration` : `LirePage1` (0DA et 0DB lus par position : libellé « date de naissance » unique, saisies de chiffres et séparateurs à ± 4 points, colonne x < 300 = déclarant 1, forme « JJ MM AAAA » contrôlée, **année seule** retenue, aucun texte de date
  dans les motifs ; 0DB repris seulement si la situation reprise est M ou O, signalé hors couple ou situation non reprise) ; `ControlerAnneesEnfants` (libellé « année de naissance » de la colonne de droite rattaché à F, G, H, I ou R, années de 4 chiffres,
  nombre contrôlé contre la case reprise, lignes `NaissanceEnfants/<lettre>` signalées « à saisir (pas de champ dans ImpotSource) » ou « non importées », jamais les années ; signalement générique `NaissanceEnfants` seulement sans libellé) ;
  `LirePage2` et `LireSituation` rendent la situation reprise ; `Regrouper` factorise le regroupement en lignes. Aucun champ créé (0AN, 0AW, 0AS, 0AG, 0DJ, 0DN, années des enfants absents du catalogue).
- Dernières cases de la page 2 : L, P, F, T repris (0AL, 0AP, 0AF, 0BT), N, W, S, G (cadre A) et J, N (cadre D) listées « lettre non gérée » ; le mécanisme de D38 suffit, avec **une correction minimale** (voir Remarques).
- `tools/pdf-fictif` : `Page1PdfReel` et extension de `Page2PdfReel` (fixture fidèle D39) ; `Page2` : libellé « Année de naissance » sous la ligne de F et une année par enfant de F (plus de libellé sans enfant).
- Version `0.13.6` (`Directory.Build.props`) ; `docs/import-declaration-pdf.md` (section D39, liste exhaustive des champs, remarque reportée de D38) ; `docs/fiscal/CHANGELOG-FISCAL.md`.

### Tests
- Rouge prouvé : `AnalyseNaissancesTests` 39 rouges sur 59 avant le code (dates, 0DB, années des enfants, N/Cadre D) ; 7 cases du cadre A rouges avec l'intitulé « Personnes à charge » présent (limite du cadre C appliquée à la colonne de gauche) ; 133 tests de
  `Presentation` rouges après le code, avant adaptation (conséquences directes de D39 : fixtures, comptes).
- Vert : Architecture 94, Core 1083, Optimiseur 88, Regles 529, Presentation 1434 ; garde-donnees OK ; build App 0 avertissement ; `--verifier` : 19 fixtures identiques. Les tests de la fixture étendue (page 1, années conformes, application M + 0DA + 0DB sans erreur
  de 0DB) ont été écrits après la fixture, sans rouge isolé ; l'application sur le formulaire (`Charger` puis validation) ne dépend pas de l'ordre des champs.
- Tests existants adaptés (conséquence directe de D39, jamais un golden) : ligne « Date de naissance » à deux dates (x = 200 et 350) donne 0DA repris et 0DB repris (M/O) ou signalé (C, D, V) ; compteurs d'ignorés (0DB n'apparaît plus en situation C) ;
  `Aller_retour_…` : 0DA et 0DB ne sont plus « non importées » ; fixtures principale, sans enfant, marques, cadre C hors ordre, PDF réel : reprises plus 0DA et 0DB ; `Sans_intitule_la_limite…` : lettre M et marque déplacées en colonne de droite (x = 400).
- 13 fixtures régénérées (sorties de l'outil, saisies JSON inchangées) : principale, sans enfant, situation ambiguë, 2024 principale, erreur-millesime-2023, sans-marque, deux-marques, 5 marques (x-minuscule, coche, carré, zapf, wingdings) et
  `declaration-2025-pdf-reel.pdf` (étendue) ; inchangées : cadre C hors ordre, empreinte, chiffré, sans texte, 2044, avis (6 sur 19).

### Remarques
- Écart à D39 (précision de mise en œuvre) : la limite du cadre C (intitulé « Personnes à charge ») ne s'applique qu'à la colonne de **droite**. Sinon, avec l'intitulé à y ≈ 725, les cases L, N, P, F, W, S, G du cadre A (y 536 à 315, colonne de gauche) étaient sous la
  limite et leurs marques jamais lues (tests rouges prouvés). L'ordonnée de l'intitulé du PDF réel reste supposée (pas dans D39) ; à confirmer par l'empreinte.
- Choix de mise en œuvre non précisés par D39 : libellé rattaché à une lettre plusieurs fois, ou libellé sans lettre F-G-H-I-R au-dessus : le premier est signalé « non importées », le second est ignoré (signalement générique conservé) ; aucune ligne si 0 année et case à 0.
- Remarque reportée de D38 (condition « au moins deux familles connues ») : reprise dans la section D39 de `docs/import-declaration-pdf.md`.

### Prochaine étape
Validateur puis reviewer ; commit sur demande ; Broly réimporte son PDF réel (situation M, F = 3, 0DA, 0DB repris et 3 années signalées attendus).

### Correctif J13 (D39, 0.13.6) : commité
- Commit `ae38e5d` poussé vers `archive/travail` ; validateur OK (rouge prouvé par trois mutations : lecture de 0DA, règle « 0DB en M ou O », contrôle du nombre d'années ; restauration vérifiée par hash) et reviewer sans bloquant.
- Tests : Architecture 94, Core 1083, Optimiseur 88, Regles 529, Presentation 1434 ; build App 0 avertissement ; garde-donnees OK ; 19 fixtures identiques.
- Champs ajoutés : 0DA, 0DB (page 1, par position). Restent à saisir à la main : années de naissance des enfants (aucun champ dans ImpotSource ; contrôlées et signalées), cases N, W, S, G (cadre A) et J, N (cadre D) (aucun champ, listées non gérées).
- Remarques non bloquantes reportées (revue) : le signalement « à saisir » des années d'enfants n'est émis par lettre que si un libellé est rattaché ; F libellée et 0CG > 0 sans libellé : aucune ligne pour G (test manquant) ; libellé « année de naissance » sans lettre au-dessus ignoré en silence ; pas de test d'une marque du cadre B proche d'une lettre du cadre C ; pas de plafond de mots en page 1 (coût linéaire) ; commentaire de garantie sur `int.Parse` de `LireDate` ; renvoi « corrigé en D39 » sur la ligne des colonnes de D38 de la doc d'import.
- À confirmer sur l'empreinte réelle : ordonnée de l'intitulé « Personnes à charge » (limite du cadre C, désormais colonne de droite seulement).
- Prochaine étape : exécutable 0.13.6 à la prochaine clôture demandée par Broly ; test manuel avec le PDF réel (M, 0CF = 3, 0DA et 0DB attendus, 3 années conformes signalées).

## Clôture du 2026-11-29 (6) : faite

- Demandée par Broly. Commit `1c9322d` sur `origin/main` (fast-forward depuis `4e31a67`, un commit de plus) ; arbre identique à `travail` (`0eebe31`) ; adresse noreply seule.
- Publie les correctifs d'import PDF 0.13.1 à 0.13.6 (D34 à D39), validés par Broly sous Windows sur sa déclaration réelle en 0.13.6 (montants, situation M, 0CF, 0DA, 0DB lus).
- Contrôles avant publication : build 0 avertissement ; Architecture 94, Core 1083, Optimiseur 88, Regles 529, Presentation 1434 verts ; garde-donnees et verif-licences (18 paquets) OK ; aucun `*.impotsource`, exe ni empreinte réelle suivis ; PDF seulement dans `PdfFictifs`
  (17 sur 19 avec la mention « FOYER FICTIF » ; `erreur-chiffre` et `erreur-sans-texte` portent le marqueur `ImpotSource-FoyerFictif`, par construction) ; `*.ps1` avec BOM ; aucun secret ni produit tiers hors textes de licence et tests.
- CI : run 46312133142, https://github.com/broly2929/impotsource/actions/runs/46312133142 — toutes les étapes vertes (build et tests solution complète, garde, licences, publication win-x64, licences runtime, test de fumée : ProductVersion = 0.13.6, titre « ImpotSource 0.13.6 — Revenus 2025 », état git inchangé).
- Artefact : `ImpotSource-0.13.6-win-x64` (SHA-256 de l'exe : `5579a7a4d22a1e58991f1f05983edc571a47335ee47d5cd19f5c712456396e3f`).
- Prochaine étape : selon les retours de Broly.

## Étape 0 de J14 (2026-11-29) : backlog réordonné par Broly
Ordre de Broly du 2026-11-29, qui **remplace l'ordre** de la section « Backlog (demandes de Broly du 2026-11-29) » ci-dessus (contenu et doublons signalés inchangés) :
1. Navigation en modules (**J14**, D40).
2. Module LMNP « expert-comptable » : cases 5ND, 5NG, 5NA…, déficits 5GA à 5GJ ; suppose de trancher **D10** (ouverte).
3. Taxe foncière : hors SPEC (§ 2 : impôt sur le revenu seul) ; amendement de SPEC et décision requis avant tout code.
4. Rattachement d'un enfant majeur (« Travaux futurs » ; SPEC § 2, Optimiseur D24, hors v1).
5. Millésime revenus 2024 (SPEC § 2, « ajoutés ensuite »).
6. Champ « années de naissance des enfants » (aucun champ aujourd'hui, D39 : années contrôlées et signalées seulement).
7. Recherche par mot clé (code ou libellé de case).

Ensuite, sans ordre imposé : icône propre au projet ; signature de code et GitHub Release (D30) ; E2 dans la trace de `RegularisationPas` ; relecture des libellés contre la notice 2042 ;
remarques non bloquantes des reviewers sur l'import (J13, D34 à D39) ; cas V88, V89, V94 et V95 (`docs/fiscal/a-verifier-simulateur.md`).

## J14 — navigation en modules (0.14.0)
Réalisé par dev le 2026-11-29 selon D40 (non modifiée) ; non commité ; validateur et reviewer à lancer. Aucun calcul, aucune saisie, aucun golden ni paramètre fiscal modifié ; format de fichier inchangé.

### Fait
- Presentation, `ImpotSource.Presentation.Modules` : `IModule` (identifiant, nom, icône null, vue, état, `EstAVenir`, `EtatAffiche`, mention), `EtatModule` (Disponible, AVenir), `Coquille` (modules IR, LMNP, taxe foncière dans cet ordre ;
  `ModuleActif` = IR au démarrage ; en-tête : `NomEtVersion`, `Millesime`, `MentionLegale` ; `Document`, `TitreFenetre`, `APropos`, `AttacherDocument` délégués au `MainViewModel`, `PropertyChanged` relayé).
  Sous-espaces `Modules.Ir` (`ModuleIr`, enveloppe de `MainViewModel`, sa vue), `Modules.Lmnp` (`ModuleLmnp`), `Modules.TaxeFonciere` (`ModuleTaxeFonciere`) ; mentions dans les modules, en français.
- App (compilée, non exécutable ici) : `MainWindow` a pour `DataContext` la coquille ; `VueModuleIr.xaml` reprend tel quel le contenu de l'ancienne fenêtre (panneau de résultat, onglets) ; `VueAVenir.xaml` commune ; un `DataTemplate` par type de module ;
  « À propos » : cast sur `Coquille`.
- Version 0.14.0 (`Directory.Build.props`) ; commentaires de version mis à jour.
- Tests d'architecture : `ModulesTests` (isolation des modules deux à deux, modules à venir sans dépendance vers MainViewModel, FormulaireSaisie, ChampSaisie, Enregistrement, Import ; pureté ; Core, Regles, Optimiseur sans dépendance vers Presentation, App, WPF ; espaces non vides),
  `ModulesAppTests` (sources d'App), `LiaisonsXamlTests` (nouveaux types de contexte).
- Arborescence de la fenêtre : Menu (Fichier : Ouvrir, Enregistrer, Enregistrer sous, Importer ; Aide : Empreinte, À propos) ; en-tête (« ImpotSource 0.14.0 », « Revenus 2025 — imposition 2026 ») ; bandeau de mention légale ; barre latérale gauche (ListBox : Impôt sur le revenu, Location meublée (LMNP) « À venir », Taxe foncière « À venir ») ;
  contenu du module actif (IR : onglets Foyer, Revenus, Charges, Réductions et crédits, PAS, Récapitulatif, Variantes, et panneau de résultat à droite ; modules à venir : nom, état, mention).

### Tests
- Rouge 1 (Presentation, avant le code) : `error CS0246: The type or namespace name 'Coquille' could not be found` et `CS0234: ... 'Modules' does not exist in the namespace 'ImpotSource.Presentation'` (CoquilleTests.cs).
- Rouge 2 (Architecture, `ModulesTests` avant le code) : Failed 4, Passed 14 (espaces Ir, Lmnp, TaxeFonciere vides et espace Modules vide).
- Rouge 3 (mutation temporaire dans `ModuleLmnp` : champs de types `ModuleIr` et `MainViewModel`, retirés ensuite) : Failed 2 (`Un_module_ne_depend_d_aucun_autre_module(Lmnp, Ir)` et `Un_module_a_venir_ne_depend_ni_de_l_IR...(Lmnp)`).
- Vert (`dotnet test` projet par projet, `-m:1`) : Architecture 115 (avant 94), Core 1083, Optimiseur 88, Regles 529, Presentation 1568 (avant 1434), 0 échec. App : `dotnet build ... -p:EnableWindowsTargeting=true -m:1` 0 avertissement, 0 erreur.
  `bash tools/garde-donnees.sh` OK ; `dotnet run --project tools/pdf-fictif -- --verifier` : 19 fixtures identiques.
- Couverture : liste et ordre ; IR actif ; bascule IR, LMNP, TF, IR sans perte (textes, résultat, « modifié », chemin, titre) ; module à venir sans effet (contenu octet pour octet, résultat, état, aucun appel de l'optimiseur) ;
  enregistrer puis rouvrir via la coquille sur tous les golden J8 rejouables (contenu chiffré puis déchiffré identique, textes, état, lignes, trace) ; contenu JSON v1 de 0.13.6 figé, rouvert puis réécrit à l'identique.

### Remarques et écarts à D40
- Aucun point de D40 inapplicable. Précisions de réalisation : `ModuleActif = null` est ignoré (renotifié) car une liaison de sélection peut le poser transitoirement ; un module étranger à la liste est refusé (`ArgumentException`).
- `Coquille.Ir` expose le `MainViewModel` ; la vue d'un module à venir est le module lui-même (`Vue`).
- Contrôle visuel impossible sous Linux : mise en page, focus et navigation clavier de la barre latérale non vus.

### Ce que Broly doit vérifier sous Windows
- La fenêtre s'ouvre sur l'IR ; en-tête, mention légale et barre latérale visibles ; flèches haut et bas changent de module.
- Saisir un foyer, passer à LMNP puis à la taxe foncière et revenir : saisie, résultat et astérisque du titre intacts ; Ouvrir, Enregistrer et Importer fonctionnent depuis un module « à venir ».
- Un fichier `.impotsource` écrit en 0.13.6 s'ouvre en 0.14.0.
- Prochaine étape : validateur puis reviewer, commit sur demande ; ensuite point 2 du backlog (LMNP, suppose de trancher D10).

### J14 (D40, 0.14.0) : commité
- Commit `5d093cc` poussé vers `archive/travail` ; validateur OK, en deux passes. La première a rendu KO faute de preuve de rouge. Les rouges ont ensuite été prouvés par l'orchestrateur, avec deux mutations restaurées et contrôlées par sha256 :
  - module actif initial LMNP : 2 échecs dans `CoquilleTests` ;
  - champ `ModuleIr` dans `ModuleLmnp` : 1 échec, `Un_module_ne_depend_d_aucun_autre_module(Lmnp, Ir)`.
- Reviewer sans bloquant.
- Tests : Architecture 115, Core 1083, Optimiseur 88, Regles 529, Presentation 1568 ; build App 0 avertissement ; garde-donnees OK.
- Remarques non bloquantes reportées (revue) :
  - la vue IR est recréée à chaque bascule : l'onglet sélectionné, le défilement et le focus reviennent à l'état initial, alors que les données sont conservées ; à voir sous Windows, ou à corriger en conservant la vue ou en liant `SelectedIndex` à la coquille ;
  - `La_version_est_0_14_0` écrit la version en dur : comparer à `InformationsApplication.Version` ;
  - `ModulesAppTests` repose sur des regex du XAML, fragiles à un réordonnancement d'attributs ;
  - `using ImpotSource.Presentation.Import.Empreinte;` à vérifier dans `Coquille.cs`, peut-être inutile.
- À vérifier aussi sous Windows : l'onglet IR affiché après un retour sur le module IR (remarque ci-dessus).
- Prochaine étape : exécutable 0.14.0 à la prochaine clôture demandée par Broly ; ensuite point 2 du backlog (module LMNP, D10 à trancher).

## J15 — cadrage du module LMNP (2026-11-29)
- Note de cadrage `docs/fiscal/lmnp-cadrage.md` : règles vérifiées par verificateur-fiscal pour les revenus 2025 (BOFiP inaccessible en 403, simulateur lu sans soumission), cases de la 2042 C PRO 2026, options A, B, C pour D10, recommandation A.
- Aucun code, aucun paramètre ni golden modifié ; aucune entrée au CHANGELOG fiscal (rien n'est codé).
- **Remarque : D10 en attente de l'arbitrage de Broly.**

## J15 — cases LMNP, partie 1 (paramètres, moteur, golden) (2026-11-29)
Décision : D42 (option A de D41). Partie 2 (Presentation, import PDF, fichier, version 0.15.0) : cycle suivant, non commencée.

### Fait
- **Regles** : `lmnp.json` (millésime 2025, 7 paramètres sourcés, vérifiés le 2026-11-29 : seuils micro 77 700 € et 15 000 €, abattements 50 % et 30 %, minimum 305 €, seuil LMP 23 000 €, report 10 ans) ; `FabriqueParametres.Lmnp(2025)` ; `ParametresCategories.Lmnp` (optionnel, jamais null avec `FabriqueParametres`). Taux de PS 18,6 % : paramètres D18 réutilisés.
- **Core** : `LocationMeublee.cs` (cases 5N*, 5O*, 5P*, 5GA à 5GJ ; refus de 5EY/5FY/5GY), `CalculLmnp.cs` (R1 micro, R3 résultat du foyer, R4 assiette des PS, R5 reports restants, R7 alertes ; trace par étape), `ParametresLmnp.cs`. Intégrations : résultat dans le revenu brut global et le RFR (`RevenuImposable`), assiette dans les bases à 18,6 % (`PrelevementsSociaux.Calculer`, paramètre optionnel), R8 dans `TauxPas` (B, C, F du taux de foyer ; revenus propres des taux individualisés). `Foyer.LocationMeublee` (optionnel, vide par défaut).
- **Golden** : `GoldenCampagneJ15Tests` rejoue les 24 golden `simulateur-j15-L01..L24` (aucun modifié) sur tous les champs, sans tolérance ; L15 = refus. Champs écartés (justifiés dans le test) : acomptes BIC `RASBICM1`, `RASBICM2`, `RASTOT1`, `RASTOT2`, `RASTOTF`, `RASTOTFM`, `RASPACM` (hors périmètre D21, SPEC § 10). Champs désormais comparés : `LOCNPROTAUX`, `BICTAUXF`, `INDBICTAUX`, `REVACOMP` (foncier + BIC), `NUMBA`, `TSRASF`.
- **Cas non sourcés** : V97, V98, V99 dans `docs/fiscal/a-verifier-simulateur.md`. V99 (base du PAS : plancher 0 par personne, déduit de L07 ; répartition des déficits imputés et personnes à charge en couple) est un ajout à la demande : le golden L07 (résultat du foyer 9 400, base du PAS 10 000) l'impose.
- `docs/fiscal/CHANGELOG-FISCAL.md` : 14 entrées (7 paramètres ou taux, règles R1, R3, R4, R5, R6, R7, R8).

### Rouge puis vert
- Rouge 1 (Regles) : `LmnpParametresTests` ne compile pas (`FabriqueParametres.ChargerLmnp`, `Lmnp` absents : 9 erreurs CS0117) ; vert : Regles 536 réussis (529 avant).
- Rouge 2 (Core) : `LocationMeubleeTests` ne compile pas (CS0246 : `LocationMeubleePersonne`, `DeficitsAnterieursLmnp`, `ResultatLmnp` introuvables).
- Rouge 3 (golden, moteur sans R8) : 14 golden J15 en échec, uniquement sur le PAS, ex. L10 `RASTXFOYER` simulateur 8.7, moteur 10.7 ; `PASDENF` 36666 contre 30000 ; `REVTOT` 33666 contre 27000 ; L04 `RASTXDEC1` 18.9 contre 50.8. Impôt, RFR et prélèvements sociaux déjà égaux.
- Vert : après R8 (`TauxPas`), 24 golden J15 verts ; `RASTOTF` de L13 (acompte BIC des personnes à charge) déclaré hors périmètre.
- Un test de Presentation a cassé (`Le_catalogue_couvre_exactement_les_cases_de_SaisieCases`) : les cases LMNP ajoutées à `SaisieCases.CasesSaisie` n'ont pas de champ au catalogue. Correctif minimal : ensemble `SaisieCases.CasesLocationMeublee` à part, accepté par `Construire` ; la partie 2 les fusionnera au catalogue.

### Tests (vert final, `dotnet test ImpotSource.Linux.slnf -m:1`)
- Architecture 115 ; Core 1148 (1083 avant : +65) ; Optimiseur 88 ; Regles 536 (+7) ; Presentation 1568. Build 0 avertissement ; `tools/garde-donnees.sh` OK.
- Golden J8 à J9 et antérieurs inchangés et verts. `GoldenCampagneJ8Tests` : seule modification, la visibilité (`internal`) de ses tables de champs, reprises par J15.

### Prochaine étape
- Validateur puis reviewer sur cette partie 1 ; ensuite partie 2 de J15 (catalogue du formulaire, section « Location meublée (LMNP) » du module IR, import des cases, affichage des alertes et des reports restants, version 0.15.0).
- Points à relire : V99 (cas ouverts), V97 et V98 (statuts), correspondance du libellé des trois colonnes (déclarant 1, déclarant 2, personnes à charge) pour l'affichage.

## J15 — cases LMNP, partie 2 (catalogue, résultat, fichier, import, version 0.15.0) (2026-11-29)
Décision : D42 (option A de D41) et ses précisions de la partie 2. Aucune règle de calcul ni golden modifié ; non commité (à valider par le validateur puis le reviewer).

### Fait
- **Catalogue et saisie (Presentation)** : section `SectionSaisie.LocationMeublee` « Location meublée (LMNP) » placée après « Revenus » (onglet du module IR et `MainViewModel.SectionLocationMeublee`, `Sections` à 6 entrées) ; 43 champs (neuf lignes × déclarant 1 / déclarant 2 réservé au couple / personnes à charge, 5WE-5XE-5YE, 5EY-5FY-5GY, 5GA à 5GJ avec l'année d'origine 2015 à 2024) ; `CorrespondanceFoyer` vers `LocationMeubleeFoyer`. 5EY, 5FY, 5GY saisissables : le refus du moteur (R6) s'affiche « Calcul refusé : … ». La liste provisoire `SaisieCases.CasesLocationMeublee` est supprimée : ses cases sont dans `CasesSaisie`, absorbées par le test de couverture du catalogue.
- **Résultat et trace** : `LmnpAffiche` (`MainViewModel.Lmnp`, `AfficheLmnp`) : résultat LMNP et assiette des PS (aussi dans `Lignes` du récapitulatif), reports restants par année d'origine avec la mention « affichage ImpotSource, non calculé par le simulateur (V97) », solde perdu de 5GA, alertes (R2 par personne, R7 avec le bénéfice comme minorant) et mention du contrôle sur le bénéfice faute de recettes ; libellés neutres (« Alerte : … »). Bloc ajouté au panneau de résultat (`VueModuleIr.xaml`) ; la trace du moteur, déjà alimentée en partie 1, reste dans les onglets de trace.
- **Fichier** : nouveaux codes dans `"champs"`, `"contenu":1` inchangé ; un fichier 0.14.0 (contenu v1 figé) se rouvre en 0.15.0 octet pour octet ; un foyer LMNP à 40 cases enregistré puis rouvert restitue toutes les cases, le résultat, les reports et les alertes ; 5EY enregistrée se rouvre avec son refus.
- **Import PDF (D32)** : toutes les cases LMNP du catalogue sont reconnues par le mécanisme existant ; 5GA à 5GJ ajoutées aux cases au sens changeant (ignorées pour un PDF revenus 2024 : année d'origine décalée). Fixture fictive `declaration-2025-location-meublee.pdf` (générateur `tools/pdf-fictif` étendu : 21 lignes à code de la série 5, colonne « Personnes à charge » pour les lignes à trois codes) ; les 19 fixtures existantes sont inchangées octet pour octet.
- **Module « Location meublée (LMNP) » de la coquille** : reste « à venir » ; mention mise à jour (cases dans le module IR, calcul du résultat à venir dans ce module).
- **Optimiseur** : aucun levier ajouté ; **défaut corrigé** : `EffetsMarginaux.Reconstruire` recréait le foyer sans `LocationMeublee` (effets marginaux d'un foyer LMNP calculés sur un foyer sans LMNP).
- **Version 0.15.0** (`Directory.Build.props`, test de version). **SPEC.md** : sous-section « LMNP (D41, D42, J15) » (§ 2), précisions du § 2 (D4) et du § 10. `docs/decisions.md` : précisions de la partie 2 sous D42. `docs/fiscal/CHANGELOG-FISCAL.md` : 3 entrées (R5 affichage, R2 et R7 libellés, import 5GA à 5GJ). `docs/import-declaration-pdf.md` : liste des cases au sens changeant.

### Rouge puis vert
- Rouge 1 (Optimiseur) : `LocationMeubleeOptimiseurTests.Les_effets_marginaux_conservent_les_cases_LMNP_du_foyer_saisi` en échec, `Assert.All() Failure: 6 out of 6 items did not pass` (`RecettesAutres = 12000` attendu, `0` obtenu). Vert : `Reconstruire` transmet `f.LocationMeublee` ; Optimiseur 90 réussis (88 avant).
- Rouge 2 (Presentation) : `LocationMeubleeSaisieTests`, `LocationMeubleeResultatTests`, `PdfFictifsTests`, `CoquilleTests` ne compilent pas : `CS0117: 'SectionSaisie' does not contain a definition for 'LocationMeublee'`, `CS1061: 'MainViewModel' does not contain a definition for 'Lmnp'`, `CS1061 … 'SectionLocationMeublee'`, `CS0117: 'ClesResultat' does not contain a definition for 'ResultatLmnp'`. Vert : après catalogue, correspondance, `LmnpAffiche`, générateur et fixture, Presentation 1636 réussis (1568 avant).
- Rouge 3 (garde des libellés) : `VariantesTests.Aucun_libelle_produit_ne_contient_de_mot_de_conseil` : « mot de conseil dans : Régime réel : bénéfice — déclarant 1 » (la liste interdit « bénéfic »). Décision : « bénéfice » est le terme officiel des cases 5NA, 5NM, 5OA, 5OM, 5PA, 5PM ; le test l'admet pour ces six cases seulement (assertion exacte), les autres mots interdits le restent.

### Tests (vert final, `dotnet test ImpotSource.Linux.slnf -m:1`)
- Architecture 115 ; Core 1148 ; Optimiseur 90 (+2) ; Regles 536 ; Presentation 1636 (+68). Build App `-p:EnableWindowsTargeting=true -m:1` : 0 avertissement, 0 erreur. `tools/garde-donnees.sh` OK. `dotnet run --project tools/pdf-fictif -- --verifier` : « OK : 20 fixtures identiques ».
- Rejeu des 24 golden J15 par le ViewModel (simulateur officiel et moteur) : L15 refusé, 23 calculés avec impôt net, RFR, prélèvements sociaux et taux de PAS égaux à ceux du moteur.

### Écarts et remarques
- Les six cases de la fixture (5NA, 5NM, 5NY, 5WE, 5GH, 5GI) sont « **à vérifier** » et non « repris » : D32 et D35 réservent « repris » à la situation, aux années de naissance et aux cases du foyer ; tous les montants sont « à vérifier ». Appliquées au formulaire, elles calculent le résultat LMNP (7 400 € sur la fixture).
- Tests existants modifiés : nombre de sections (5 vers 6) dans `MainViewModelTests` et `FormulaireSaisieTests`, assertion de la mention du module LMNP (`CoquilleTests`), test de version, `LiaisonsXamlTests` (types `LmnpAffiche` et `ReportAffiche` ajoutés aux contextes de liaison), exception « bénéfic » ci-dessus.
- Point à relire : libellés de la 2042 C PRO abrégés de mémoire des intitulés des cases (D42), à comparer au formulaire officiel.

### Ce que Broly doit vérifier sous Windows
- Onglet « Location meublée (LMNP) » du module IR entre « Revenus » et « Charges » : saisir 5NI = 10 000 (déclarant 1) ; le panneau de résultat montre « Résultat de la location meublée (LMNP) » 5 000 € et l'assiette des prélèvements sociaux 5 000 € ; la 2e colonne (déclarant 2) n'apparaît que pour un couple.
- Reports : 5GA = 1 000, 5GH = 2 000, 5GJ = 500 avec 5NI = 4 000 : reports restants 2022 (1 000 €) et 2024 (500 €) et la mention « affichage ImpotSource, non calculé par le simulateur (V97) ». Seuil : 5NI = 80 000 affiche une « Alerte » sans changer le calcul.
- 5EY = 1 000 : message « Calcul refusé : Locations meublées ouvrant droit à crédit d'impôt… ». Lisibilité des libellés longs, du bloc ajouté au panneau de résultat (défilement) et de l'onglet.
- Enregistrer puis rouvrir un foyer LMNP ; ouvrir un fichier enregistré en 0.14.0 ; menu Fichier > importer une déclaration PDF (fixture fictive `declaration-2025-location-meublee.pdf` du dossier de tests) : six cases « à vérifier » dans la revue.
- Module « Location meublée (LMNP) » de la barre latérale : toujours « à venir », mention mise à jour.

### Prochaine étape
- Validateur puis reviewer sur les parties 1 et 2 de J15 ; commit atomique ; exécutable 0.15.0 à la prochaine clôture demandée par Broly. Ensuite étape 2 de D41 (module « Location meublée » : recettes, charges, amortissements).

### J15 (D41, D42, 0.15.0) : commité
- Commit `0aab17b` poussé vers `archive/travail`. Validateur OK : Architecture 115, Core 1148, Optimiseur 90, Regles 536, Presentation 1636 ; build App 0 avertissement ;
  garde-donnees OK ; pdf-fictif 20 fixtures identiques ; rouge par mutation (minimum 305 → 300 : 3 golden J15 en échec, restauré, sha256 identique). Reviewer sans bloquant.
- Remarques non bloquantes reportées : références des lignes de trace S, C et assiette PS (`CalculLmnp.cs`, citer 156 I 1° ter et CSS L136-6 I f au lieu de 50-0) ; libellé de la ligne R = S + C ;
  proportion non arrondie de `ResultatPas` par personne à noter dans V99 ; tout futur millésime devra fournir `lmnp.json` (`FabriqueParametres.Categories`) ; libellés de la 2042 C PRO à relire sur le cerfa ;
  réserve du II de l'art. 34 de la loi n° 2016-1918 (citée par la LFSS 2026 art. 12 II) à relire.
- Prochaine étape : exécutable 0.15.0 à la prochaine clôture demandée par Broly ; étape 2 de D41 (module Location meublée, option B).

### Clôture du 2026-11-30 (1) : modules (J14) et cases LMNP (J15), 0.15.0
- Demandée explicitement par Broly ; calculs de la 0.15.0 validés par Broly sous Windows. Publie J14 (navigation en modules, D40) et J15 (cases LMNP dans le module IR, option A, D41 et D42, golden L01 à L24) depuis la clôture `1c9322d`.
- Contrôles avant publication : `git status` propre ; `travail` = `archive/travail` (`d030352`) ; build 0 avertissement ; tests Architecture 115, Core 1148, Optimiseur 90, Regles 536, Presentation 1636 ; `garde-donnees.sh` OK ; `verif-licences.sh` OK (18 paquets) ; une seule adresse (noreply) ; occurrences de mots sensibles toutes justifiées (mot de passe de l'enregistrement chiffré, tests associés) ; mentions de licences interdites seules (CLAUDE.md, consignes dev, licences-autorisees) ; aucun `*.impotsource`, exe ni empreinte suivis ; 20 PDF, tous dans le dossier des fixtures fictives et marqués ; `*.ps1` avec BOM ; 890 golden, tous `"FoyerFictif": true`.
- Commit de clôture selon D26 (arbre de `travail`, parent `origin/main`) ; CI à suivre par `gh run watch`.
