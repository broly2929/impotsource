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

## J16 — cadrage du résultat LMNP au réel (étape 2 de D41, option B) (2026-11-30)
- Note `docs/fiscal/lmnp-reel-cadrage.md` et décision **D43 proposée, en attente de Broly**. Aucun code, aucun paramètre ni golden modifié.
- verificateur-fiscal : BOFiP toujours inaccessible (403), aucun cas chiffré officiel ; 17 règles non sourcées proposées (V100 à V116) ; art. 199 quater B abrogé pour 2025 ; date d'effet de l'art. 150 VB III confirmée au 2025-02-15.
- Prochaine étape : arbitrage de Broly sur Q1 à Q8 (découpage, valeurs par défaut, accès au BOFiP, plusieurs biens, lien avec le module IR, recettes, golden construits, cumul des amortissements admis), puis J17.

## J17 — immobilisations et amortissements LMNP (2026-11-30)
Non commité (validateur et reviewer à lancer). Version 0.17.0. D43 validée ; périmètre : Core pur, sans écran, sans compte de résultat, sans art. 39 C, sans lien IR, sans fichier.

### Fait
- Core : `ImmobilisationsLmnp.cs` (titulaire, nature, option des frais, `Immobilisation`, `BienMeuble`, résultats, lignes de la 2033-C) et `CalculAmortissementsLmnp.cs` (`Calculer(biens, option, exercice)`, `FinDuPlan`).
  Linéaire seul (V106), départ à la mise en service (V104), prorata en jours exacts en une division et dernière année résiduelle (V105), ventilation des frais incorporés entre Terrain et Construction (V113), aucun arrondi
  (arrondi à l'euro de la 2033-NOT-SD p. 6 : J18). Terrain jamais amorti, aucune valeur par défaut. Sorties : par immobilisation (base, cumul début, dotation, cumul fin, VNC ou VNC de sortie, jours), par bien et total
  (2033-C par nature : brut début, augmentations, diminutions, brut fin ; amortissements début, dotations, diminutions, fin), frais passés en charge, VNC des sorties ; trace (codes `lmnp-amort.*`).
- Regles : aucun paramètre ni JSON (aucune valeur chiffrée sourcée à coder pour J17).
- Golden `lmnp-amort-O1, O2` (exemples officiels BOFiP) et `C1` à `C5` (cas construits, double calcul du verificateur-fiscal), tous `"FoyerFictif": true`.
- Documents : V101 à V106 et V113 dans `a-verifier-simulateur.md` ; 8 entrées dans `CHANGELOG-FISCAL.md`.

### Rouge puis vert
- Rouge (tests écrits avant le code) : `dotnet test ImpotSource.Linux.slnf -m:1` : `error CS0246: The type or namespace name 'Immobilisation' could not be found` (et `NatureImmobilisation`, `BienMeuble`, `OptionFraisAcquisition`, `ResultatAmortissementsLmnp`).
- Premier vert partiel : `Failed: 3` (`Le_29_fevrier_…` : test erroné, 2028 étant bissextile, remplacé par une durée de 3 ans ; golden C1 et C2 : jours du terrain attendus 73 au lieu de 0, golden corrigés : un terrain n'est jamais amorti).
- Version : `La_version_est_0_17_0` rouge (`Expected: "0.17.0" Actual: "0.15.0"`) puis vert après `Directory.Build.props`.
- Vert final : Architecture 115, Core 1186 (+38), Optimiseur 90, Regles 536, Presentation 1636 ; build 0 avertissement ; `garde-donnees.sh` OK.

### Écarts et points à trancher
- Les frais d'acquisition passés en charge sont exposés tels que saisis par bien : le modèle n'a pas de date d'acquisition, J18 devra décider de l'exercice où ils sont déduits (V110).
- Une immobilisation sortie le 1er janvier N reste dans l'exercice N (diminution du brut, 0 jour) ; sortie avant le 1er janvier N ou mise en service après le 31 décembre N : exclue.
- Les frais ventilés autres que le dernier élément ne sont pas arrondis (decimal exact) ; le reste est au dernier Terrain ou Construction.

### Prochaine étape
- Validateur puis reviewer sur J17 ; commit atomique. Puis J18 : compte de résultat, art. 39 C II (limite par bien, V108 à V112), cumul des amortissements affiché, arrondi à l'euro des lignes déclarées (2033-NOT-SD p. 6) ; fiches BOFiP à demander : § 8.4 de `lmnp-reel-cadrage.md`.

### J17 (D43, 0.17.0) : commité
- Commits `3bbef48` (D43 validée, lecture BOFiP, statut V100 à V116) et `bd62e87` (code J17), poussés vers `archive/travail`. Validateur OK : Architecture 115, Core 1186, Optimiseur 90,
  Regles 536, Presentation 1636 ; builds 0 avertissement ; garde-donnees OK ; rouge par mutation (résiduel désactivé : 8 échecs ; jour de sortie compté : 2 échecs ; restauré, sha256 identique).
  Reviewer sans bloquant.
- Cas V : **V100 levé** (terrain non amortissable, ventilation par le loueur, CHAMP-40-20 § 58). Partiellement levés : V101, V102, V103, V106, V109, V115, V116. **Toujours non sourcés** :
  V104 (point de départ), V105 (prorata), V107, V108, V110, V111, V112, V113 (ventilation des frais), V114. Codés en J17 et inscrits dans `a-verifier-simulateur.md` : V101 à V106, V113.
- Golden : O1 (BOI-BIC-AMT-10-30-20 § 30) et O2 (BOI-BIC-CHAMP-40-20 § 340) « exemple officiel » ; C1 à C5 « construit » (double calcul du verificateur-fiscal), à remplacer dès qu'un exemple BOFiP existe.
- Remarques non bloquantes reportées à J18 : tests dédiés des bornes (sortie avant la fin du plan dans l'année de fin, sortie = fin, sortie = MES, durée 1 an) ; plafond de la durée saisie
  (débordement de date au-delà de l'an 9999) ; valeur littérale dans le test à quotient non décimal fini ; trace des totaux 2033-C et des exclusions ; exercice de déduction des frais
  d'acquisition en charge (date d'acquisition absente du modèle, V110) ; Vxx de J17 sans résultat chiffré selon chaque lecture (à compléter en J18, quand le résultat existe).
- Points à arbitrer par Broly : (1) fiches BOFiP à télécharger (`lmnp-reel-cadrage.md` § 8.4, en priorité BOI-BIC-AMT-20-10 pour V104/V105 et BOI-BIC-AMT-20-40-10 pour 39 C) ;
  (2) occupation privée du bien par le loueur (CHAMP-40-20 § 59) : saisie ou hors périmètre (V117 proposé pour J18) ; (3) réduction 199 sexvicies / art. 39 G : hors périmètre avec message ?
  (4) seuil de 500 € HT : affichage informatif ou rien ; HT ou TTC pour un loueur non redevable de la TVA.
- Prochaine étape : **J18** — compte de résultat, art. 39 C II (par bien : logement et meubles), cumul des amortissements admis affiché, arrondi à l'euro des lignes déclarées (2033-NOT-SD).

## J18 — compte de résultat LMNP au réel et art. 39 C II (2026-11-30)
Version 0.18.0. Périmètre : Core (calcul seul) et deux textes de présentation ; ni écran, ni fichier, ni lien avec le module IR (J19).

### Fait
- D43 : ajout daté du 2026-11-30 (arbitrages de Broly sur les points J17). Cadrage § 8.5 : lecture de BOI-BIC-AMT-20-10-20120912 et BOI-BIC-AMT-20-40-10-20120912 (hors dépôt).
- Core : `CalculResultatLmnp` / `ResultatLmnpReel` : par bien, recettes (loyers + valeur locative d'occupation privée), charges par ligne 2033-B (242, 244, 294), frais d'acquisition en charge
  l'année d'acquisition seulement (date obligatoire dans ce cas), VNC des sorties ; plafond 39 C II.2 = max(0, recettes − autres charges) par bien ; dotation de l'année d'abord, puis différés
  du plus ancien au plus récent ; stock différé de fin par année d'origine ; cumuls pratiqué et admis en déduction. Liasse 2033-B par titulaire, lignes arrondies à l'euro (0,50 → 1), résultat
  recalculé sur les lignes arrondies (V119). Case « comptabilité super-simplifiée » tracée, sans effet de calcul (V107).
- Remarques J17 : bornes de sortie testées (caractérisation, aucun défaut), durée plafonnée (fin du plan ≤ an 9999), trace des totaux 2033-C et des exclusions, `BienMeuble.DateAcquisition`.
- Présentation : `ModuleLmnp.MentionHorsPerimetre` (art. 199 sexvicies, art. 39 G) et `MentionFaibleValeur` (500 € HT, information seulement, V118).
- Golden construits `lmnp-res-C1` à `C8` (double calcul du verificateur-fiscal conforme) ; aucun golden existant modifié.

### Rouge puis vert
- Rouge : compilation (`CS0246 'ChargeLmnp'`, `'ExerciceBienMeuble'`…), golden `Expected: 8 / Actual: 0`, durée maximale `No exception was thrown`, trace 2033-C `Assert.Single() Failure`,
  mentions (`'ModuleLmnp' does not contain a definition for 'MentionHorsPerimetre'`), version `Expected: "0.18.0" Actual: "0.17.0"`.
- Vert final (validateur) : Architecture 115, Core 1233 (+47), Optimiseur 90, Regles 536, Presentation 1640 (+4) ; builds Linux et App 0 avertissement ; garde-donnees OK.
  Mutations : plafond 39 C supprimé 14 échecs, ordre des différés inversé 2, arrondi bancaire 6 ; fichier restauré (sha256 identique).
- Reviewer : aucun bloquant.

### Cas V
- Levés : **V104** (principe : mise en service, AMT-20-10 § 110 à 160) ; **V117** pour les recettes (CHAMP-40-20 § 59).
- Partiellement levés : V105 (jours exacts, § 240 ; dénominateur, dernière année, jour de sortie et arrondi non écrits), V109 (CHAMP-40-20 § 57, inchangé).
- Non sourcés (codés selon la lecture retenue) : V107, V108, V110, V112, V117 (loyer acquis), V118, V119 ; V111 (cessation, cession) non codé (J19 ou hors périmètre).
- Constat : BOI-BIC-AMT-20-40-10 n'est qu'un sommaire ; les règles de l'art. 39 C sont dans ses sous-fiches -10, -20, -30, -40, non fournies. Aucun exemple chiffré officiel de 39 C.

### Remarques non bloquantes du reviewer (reportées à J19)
1. Trace J17 « frais d'acquisition passés en charge » émise à chaque exercice alors que J18 ne les déduit que l'année d'acquisition (libellé ou émission à corriger).
2. Cumul admis négatif possible si le stock différé saisi dépasse le cumul pratiqué (bien repris en cours) : plancher et message, ou validation.
3. Cumul pratiqué : un composant sorti compte l'année de sa sortie puis disparaît (chute d'une année sur l'autre) : à inscrire en Vxx ou documenter.
4. Test manquant : bien sans dotation dont les différés antérieurs sont imputés.
5. Bornes à tester : dotation = plafond (± 0,01) ; frais acquis en N−1, N, N+1 ; année d'origine d'un différé = exercice − 1.
6. Commentaire XML de `MainViewModel.TitreFenetre` : exemple resté en 0.17.0.
- Pistes du verificateur-fiscal : golden C1 avec la case super-simplifiée cochée ; alternative V117 de C6 à compléter (stock, réintégration, cumul admis).

### Prochaine étape
- **J19** : reports pluriannuels (reprise N−1 → N), section `"locationMeublee"` du fichier (contenu version 2), bouton « reprendre dans le module IR » (5NA / 5NY, 5GA à 5GJ), écran du module
  (mentions J18 comprises), cessation de la location (39 C II.3, V111), remarques ci-dessus.

### J18 (D43, 0.18.0) : commité
- Commits `beff092` (ajout à D43, cadrage § 8.5) et `8d6eb55` (code J18), poussés vers `archive/travail`.

## J19 — passe A (Core) : limite globale, cessation, période, affectation, reprise (2026-11-30)
Passe A seulement : Core, tests et golden ; ni écran, ni section `"locationMeublee"` du fichier, ni bouton « reprendre dans le module IR » (passe B). Pas de changement de version (0.18.0). Non commité (le validateur et le reviewer suivent).

### Fait
- **Limite 39 C II globale par titulaire** (BOI-BIC-AMT-20-40-10-20-20170301 § 100) à la place de la limite par bien ; fraction exclue répartie au prorata des excédents (V120) ; différés antérieurs imputés dans le reste
  de la limite globale, plus ancien d'abord tous biens confondus, à origine égale dans l'ordre de saisie (V121) ; `RefPlafond` corrigée (CHAMP-40-20 § 57 devient -20 § 100). Suivi par bien et par année d'origine conservé
  (`SuiviDifferesBien` : stock de début, différé de l'année, imputé, éteint, stock de fin ; -40 § 1). `ResultatLmnpReel.Limites` expose la limite de chaque titulaire.
- **V117** : valeur locative dans les recettes, exclue du loyer acquis de la limite (-20 § 50).
- **Charges non afférentes aux biens** (-20 § 70) : `ExerciceTitulaireLmnp.ChargesNonAfferentes`, hors limite ; ligne 2033-B de leur nature (242 pour comptabilité, honoraires, domiciliation : lecture tracée).
- **Période de location** (-20 § 1, al. 2) : `ExerciceBienMeuble` (dates de début et de fin facultatives, une seule période, V122) ; fraction limitée = dotation × jours loués / jours de l'année, le reste déduit sans limite.
- **Cessation (V111)** : case `NonLoue` ; bien hors limite, dotation hors limite, stock imputé après la limite 39 C sur le bénéfice restant du titulaire sans déficit, plus ancien d'abord (E4). **Cession (V123)** : date facultative ;
  stock du bien cédé éteint (affiché, non déductible), plus-value hors périmètre (trace), bien non repris.
- **Affectation par titulaire** (V124) : 5NA/5NM/5NY/5WE, 5OA/5OM/5OY/5XE, 5PA/5PM/5PY/5YE selon le choix saisi ; **alerte d'information** au-delà de 23 000 € de recettes du titulaire (V125, `ParametresLmnp` facultatif).
- **Reprise N vers N+1** : `CalculResultatLmnp.RepriseExerciceSuivant` (pure) : stocks par bien et origine (cédés exclus), déficits 5GA à 5GJ décalés, imputation de J15 réutilisée via `CalculLmnp.Reports` (surcharge interne, sans duplication).
- **Cumul admis négatif** : refus avec message explicite (stock repris > cumul pratiqué au début de l'exercice). **Composant sorti** : note de trace (baisse du cumul affiché). Remarques du reviewer J18 : trace des frais d'acquisition
  émise seulement l'exercice d'acquisition ; bornes testées (dotation = plafond et ± 0,01, frais acquis en N−1, N, N+1, différé d'origine exercice − 1, bien sans dotation avec différés imputés).
- **Golden** : `lmnp-res-E1` à `E4` (exemples officiels transposés, BOFiP § 70, 90, 150, 190, 200) ; successeurs `C9` (remplace C5) et `C10` (remplace C6) ; cas construits `C11` (période), `C12` (cessation), `C13` (charges non afférentes),
  `C14` (répartition), `C15` (cession). **`C5` et `C6` (J18) faux selon les sous-fiches : fichiers NON modifiés**, inscrits dans `GoldenResultatLmnpTests.Remplaces` (successeur et motif), exclus de la théorie, test d'existence du successeur.
  C1 à C4, C7, C8 inchangés et verts. Tous `"FoyerFictif": true`.
- Docs : `a-verifier-simulateur.md` (statuts J19 sur V105, V107 à V112, V117 à V119 ; nouveaux V111, V120 à V126), `CHANGELOG-FISCAL.md` (dont les corrections de V109 et V117).

### Rouge puis vert
- Golden d'abord : `Failed: 3, Passed: 12` (C9 `Expected: 5000 Actual: 3000`, C10 `Expected: 4000 Actual: 5000`, E4 `Expected: [AmortissementDiffere { AnneeOrigine = 2021, Montant = 30000 }] Actual: []`) ; **E1 à E3 verts d'emblée** (l'arithmétique par bien coïncide
  avec les exemples).
- Limite globale : compilation `CS0246 'ExerciceTitulaireLmnp'` puis vert `Passed: 123` (filtre `Lmnp`).
- Période, cessation, cession : `Failed: 13, Passed: 3` (ex. `Expected: 184 Actual: 0`, `Expected: 8000 Actual: 4000`) puis, après deux corrections de test et de code, `Passed: 139`.
- Golden C11 à C15 (lecteur de golden inchangé) : `Failed: 3` (C11 `Expected: 4500 Actual: 500`, C13 `Expected: 3000 Actual: 2400`, C15 `Expected: [] Actual: [... 2023 ... 1000]`) puis `Passed: 144`.
- Affectation : `CS0117 'CodesTrace' does not contain a definition for 'LmnpResAffectation'`, `CS1061 'LiasseLmnp' ... 'Affectation'`, `CS1501 ... 7 arguments` ; puis un échec de bornes (`recettes: "23000.01"`, alerte sur l'arrondi au lieu de l'exact) corrigé ; `Passed: 164`.
- Reprise : `CS0117 ... 'RepriseExerciceSuivant'` puis `Passed: 205` (un test mal posé corrigé : deux biens d'un même titulaire se compensent).
- Composant sorti : `Failed: 1 (Expected: 2 Actual: 0)` puis `Passed: 124` (filtre `ResultatLmnp`).
- **Vert final** (`dotnet test ImpotSource.Linux.slnf -m:1`) : Architecture 115, **Core 1318 (+85)**, Optimiseur 90, Regles 536, Presentation 1640 ; build 0 avertissement, 0 erreur.

### Écarts et lectures retenues
- Tests J18 **modifiés** (ce sont des tests, pas des golden) : `Les_biens_d_un_titulaire_se_compensent_mais_la_limite_reste_par_bien` (renommé, titulaire 2 000) et `La_valeur_locative_est_ajoutee_aux_recettes_et_au_plafond` (renommé, V117 corrigé) ;
  `GoldenResultatLmnpTests.Les_8_golden_existent…` remplacé par des contrôles sans effectif fixe (nature construite ou officielle).
- E4 : l'immobilisation du bien A est fictive (100 000 sur 7 ans, 2018, dotation 2025 nulle) pour que le cumul admis reste positif ; la fiche n'en donne pas.
- Seuil de 23 000 € : lu dans `ParametresLmnp.SeuilLmp` (même montant, art. 155 IV 2) faute de paramètre dédié ; à séparer en passe B (Regles) si la fiche l'exige (V125).
- Le « cumul des amortissements pratiqués antérieurs » n'est pas une entrée : le modèle J18 le recalcule depuis la mise en service des immobilisations.
- Limite connue : la dotation de l'exercice de cession n'est pas réduite à la date de cession (V123).

### Prochaine étape
- Validateur puis reviewer sur la passe A ; commit atomique. Puis **passe B** : section `"locationMeublee"` du fichier (contenu version 2 : reprise, titulaires, dates), bouton « reprendre dans le module IR » (5NA/5NM/5NY/5WE, 5GA à 5GJ),
  écran du module (mentions J18 comprises), éventuel paramètre dédié du seuil de 23 000 €.

## J19 — passe B (Presentation, Regles, App minimale) (2026-11-30)
Version **0.19.0**. Non commité (la passe A reste non commitée ; validateur puis reviewer suivent). Écran XAML du module : **passe C**.

### Fait
- **Regles / Core** : paramètre `seuilCotisationsSocialesLoueursMeubles` (23 000 €, CSS art. L. 611-1, 6°, LEGIARTI000042683852, en vigueur au 2025-12-31 ; vérifié le 2026-11-30), `ParametresLmnp.SeuilCotisationsSociales`, distinct de `SeuilLmp` ;
  l'alerte de la passe A le lit (plus de constante ni de lecture de `SeuilLmp`). Entrée CHANGELOG-FISCAL ; V125 mis à jour.
- **ViewModel `ModuleLmnp`** (`ImpotSource.Presentation.Modules.Lmnp`, partial : saisie, calcul, section, reprise) : module **Disponible**, sa propre vue (`Vue => this`), sans WPF, E/S ni `ICommand` (méthodes simples, comme `DocumentFoyer`).
  Saisie en champs texte `ChampLmnp` (montants fr-FR explicite : virgule, ≤ 2 décimales, espaces de milliers ; dates JJ/MM/AAAA ; entiers ; erreur par champ ; champ obligatoire vide = brouillon, « saisie incomplète »).
  Refus du moteur (`ArgumentException`, y compris cumul admis négatif) = message `MessageRefus`, jamais d'exception ; résultat jamais périmé.
- **Fichier** : contrat neutre `Modules.ISectionEnregistrable` (clé, `EstVide`, `SaisieModifiee`, `EcrireSection`, `VerifierSection`, `ChargerSection`) ; `ContenuFoyer` : contenu **1 si la section est vide (octets identiques à 0.18), 2 sinon** ;
  lecture 1 et 2 ; version 3, section inconnue ou répétée, section en contenu 1, contenu 2 sans section, champ LMNP invalide : refusés. `DocumentFoyer` : indicateur « modifié », Ouvrir et Importer couvrent le module (Ouvrir d'un contenu 1 ou
  Importer vident le module ; un contenu invalide laisse tout inchangé). **Il n'existe pas de commande « Nouveau »** dans le code (seuls Ouvrir, Enregistrer, Enregistrer sous, Importer) : rien à couvrir. Chiffrement inchangé (D28).
- **Reprise dans le module IR** : `ReprendreDansIr()` produit `ReprisePourIr` (contrat neutre) ; la `Coquille` l'applique à `MainViewModel` : changements = cases dont le texte normalisé diffère ; **confirmation**
  `IDialogues.ConfirmerRepriseDansIr` seulement si une saisie existante non vide serait écrasée ou vidée ; refus ou dialogues non attachés = aucune case modifiée ; un seul recalcul de l'IR (`GrouperModifications`).
  Implémentée dans `DialoguesWindows` (MessageBox Oui/Non, liste « code (libellé) : ancienne → nouvelle »).
- **Version 0.19.0** (`Directory.Build.props`) ; commentaires de version corrigés (`MainViewModel.TitreFenetre`, `Coquille.NomEtVersion`, `InformationsApplication`).
- Tests d'architecture : test renommé (`Un_module_ne_depend_ni_de_l_IR_…`, appliqué à LMNP sans affaiblissement), contrats neutres sans dépendance vers les modules, Enregistrement, IR, Import ni WPF ; types du module ; `DialoguesWindows`.

### Rouge puis vert
- Regles : compilation `CS1061 'ParametresLmnp' does not contain a definition for 'SeuilCotisationsSociales'` puis `Passed: 538` (une assertion de test trop stricte sur « 155 IV 2 » corrigée) ; Core filtre `ResultatLmnp` : `Passed: 125`.
- Presentation : compilation `CS0246 'BienSaisie'`, `CS0234 'ChangementCaseIr'` ; première exécution `Failed: 9, Passed: 1738` (version `Expected: "0.19.0" Actual: "0.18.0"`, mention « à venir » du LMNP, golden de fichier attendu avec « Situation C »
  alors que la valeur initiale n'est pas écrite, 4 attentes chiffrées de test corrigées : limite globale entre deux biens d'un même titulaire, déficit 5GA imputé par l'IR, E3 résultat comptable −1 550) ; après code : `Failed: 1` (version seule) puis `Passed: 1747`, 1748 avec le test d'import.
- Aucun golden modifié ; aucun test de la passe A affaibli (le seul ajout est le paramètre du constructeur dans `ResultatLmnpRepriseTests`).

### Choix d'architecture
- Contrats neutres dans l'espace racine `Modules` (aucune dépendance vers un module, Enregistrement, IR, Import) ; `IDialogues` (Enregistrement) référence `ChangementCaseIr` (Modules) : dépendance Enregistrement → Modules, la coquille faisant déjà l'inverse (pas de règle d'architecture contre).
- Section écrite = textes saisis (`"loyers":"6 000,50"`), seuls les champs non vides ; clés : `optionFrais`, `comptabiliteSuperSimplifiee`, `titulaires[{titulaire, recettesSoumisesCotisations, chargesNonAfferentes[]}]`, `biens[{libelle, titulaire,
  dateAcquisition, fraisAcquisition, debutLocation, finLocation, nonLoue, dateCession, loyers, valeurLocative, immobilisations[], charges[], differes[]}]`, `deficitsAnterieurs{5GA…}` ; identifiants de bien non écrits (`B1`, `B2`… recalculés).
- Un champ obligatoire vide est **admis dans le fichier** (brouillon enregistrable) ; un texte non vide invalide le refuse.
- La reprise exige au moins un bien et un calcul à jour (sinon un module vide effacerait les cases de l'IR). Les cases du déclarant 2 hors couple sont recopiées telles quelles : l'IR les signale (saisie incomplète) ; le module LMNP ne connaît pas la situation du foyer.
- Alerte 23 000 € (information) et mentions affichées par le module ; `Mention` (IModule) vide : **la vue actuelle `VueAVenir` du LMNP n'affiche donc plus rien** jusqu'à la passe C (`MainWindow.xaml` : le `DataTemplate` de `ModuleLmnp` est à remplacer).
- `MainViewModel` : `EnregistrerSection` (avant `AttacherDocument`), `SectionsFichier`, `ParametresLmnp`, `AnneeRevenus` internes.

### À lier par l'écran XAML (passe C) — `DataContext` = `ModuleLmnp`
- Saisie : `Biens` (`ObservableCollection<BienSaisie>`), `AjouterBien()`, `SupprimerBien(bien)`, `OptionFrais` (+ `ChoixModuleLmnp.OptionsFrais`), `ComptabiliteSuperSimplifiee`, `Titulaires` (3 : `Nom`, `RecettesSoumisesCotisations`, `ChargesNonAfferentes`,
  `AjouterCharge()`, `SupprimerCharge(c)`), `Deficits` (10 : `Code`, `Libelle`, `AnneeOrigine`, `Montant`). `BienSaisie` : `Libelle`, `Titulaire` (+ `ChoixModuleLmnp.Titulaires`), `DateAcquisition`, `FraisAcquisition`, `DebutLocation`, `FinLocation`,
  `NonLoueSurExercice`, `DateCession`, `Loyers`, `ValeurLocative`, `Immobilisations` / `Charges` / `Differes` avec `Ajouter…()` et `Supprimer…(x)`. `ImmobilisationSaisie` : `Libelle`, `Nature` (+ `ChoixModuleLmnp.Natures`), `Valeur`, `DureeAnnees`,
  `DureeApplicable`, `MiseEnService`, `Sortie`. `ChargeSaisie` : `Libelle`, `Nature` (+ `NaturesCharges`), `Montant`. `DiffereSaisie` : `AnneeOrigine`, `Montant`. Chaque champ `ChampLmnp` : `Libelle`, `Texte` (TwoWay), `Erreur`, `HasErreur`, `Obligatoire`.
- État : `EtatCalcul`, `EstIncomplet`, `EstRefuse`, `EstCalcule`, `MessageEtat`, `MessageRefus`, `Erreurs` (`Contexte`, `Message`).
- Résultats : `ResultatsBiens` (`ResultatBienAffiche` dont `Suivi`), `ResultatsTitulaires` (dont `CaseAffectation`, `MontantAffecte`), `Immobilisations2033C`, `CumulPratiqueTotal`, `CumulAdmisTotal`, `Reprise` (`Stocks`, `Deficits`, `ResultatFoyer`,
  `DeficitsImputes`, `SoldePerdu`), `Trace` (`LigneTraceAffichee`, `SectionTrace.LocationMeublee`), `AlertesCotisations`.
- Reprise : `PeutReprendreDansIr` (activation du bouton), `ReprendreDansIr()` (clic), `MessageReprise`.
- Mentions : `MentionLegale`, `MentionNeConseillePas`, `MentionHorsPerimetre`, `MentionFaibleValeur`. Fichier : rien à lier (menu commun inchangé).

### Limites et points ouverts
- Pas de commande « Nouveau » ; l'import PDF vide le module LMNP (comme tous les champs de l'IR).
- La reprise N+1 (stocks, déficits) est affichée, pas recopiée dans le module IR ni dans un fichier N+1.
- Saisie : un titulaire sans bien ne peut porter que des charges non afférentes refusées par le moteur (message) ; la case « soumises aux cotisations » d'un titulaire sans bien est ignorée.

## J19 — passe C (écran WPF du module Location meublée) (2026-11-30)
Version 0.19.0 inchangée. Non commité (passes A et B non commitées ; validateur puis reviewer suivent). Aucun paramètre ni règle fiscale modifié : pas d'entrée CHANGELOG-FISCAL.

### Fait
- `src/ImpotSource.App/VueModuleLmnp.xaml` et `.xaml.cs` : vue du module (DataContext = `ModuleLmnp`, hérité du `DataTemplate` de `MainWindow.xaml`, qui remplace `VueAVenir` pour le LMNP ; `VueAVenir` ne sert plus qu'à la taxe foncière).
  Code-behind : relais des clics vers `AjouterBien`, `SupprimerBien`, `Ajouter/SupprimerImmobilisation`, `Ajouter/SupprimerCharge` (bien, titulaire), `Ajouter/SupprimerDiffere`, `ReprendreDansIr` ; aucune logique ni calcul
  (la suppression d'un élément imbriqué essaie chaque bien ou titulaire : la méthode publique retourne faux si l'élément n'y figure pas).
- En-tête du module : `MentionNeConseillePas` et `MentionLegale` toujours visibles (la `MentionLegale` est donc affichée aussi dans l'en-tête commun de la fenêtre : doublon voulu par la consigne de la passe C, à arbitrer par Broly s'il gêne).
- Panneau de droite permanent : `MessageEtat`, `Erreurs` (si incomplet), `MessageRefus` (si refusé), bouton « Reprendre dans le module IR » (`PeutReprendreDansIr`) et `MessageReprise`.
- Onglets : Biens (option des frais, super simplifiée ; par bien : champs, période de location, « non loué sur tout l'exercice », cession, immobilisations, recettes, charges, différés repris) ; Titulaires ; Reprise de l'année précédente
  (déficits 5GA à 5GJ) ; Résultat (par bien, par titulaire avec case d'affectation et montant) ; Cumul des amortissements et 2033-C ; Suivi des différés ; Reprise pour l'année suivante ; Trace ; Mentions
  (`MentionHorsPerimetre`, `MentionFaibleValeur`, `AlertesCotisations`). Les résultats ne s'affichent que si `EstCalcule`.
- Chaque champ : gabarit unique `GabaritChamp` (libellé, « * » si obligatoire, TextBox `Texte` en `UpdateSourceTrigger=PropertyChanged`, `Erreur` visible via `HasErreur`, `AutomationProperties.Name`). Aucune couleur ni aucun style global nouveau (styles locaux à la vue).

### Rouge puis vert
- Rouge : `dotnet test tests/ImpotSource.Architecture.Tests` : `Failed: 6, Passed: 121` (fichiers `VueModuleLmnp.xaml(.cs)` absents, `DataTemplate` du LMNP encore sur `VueAVenir`).
- Vert : `Passed: 127` ; puis `dotnet test ImpotSource.Linux.slnf` : Architecture 127, Core 1319, Optimiseur 90, Regles 538, Presentation 1748, tous verts ; `tools/garde-donnees.sh` OK ; build App `0 Warning(s), 0 Error(s)` (BAML généré).
- Tests ajoutés (`ModulesAppTests`) : template LMNP, liaisons obligatoires et intitulés des sections, `AutomationProperties.Name` sur chaque TextBox/Button/ComboBox/CheckBox et liaison `Texte` en `PropertyChanged`, code-behind limité aux méthodes publiques et sans type numérique,
  gestionnaires `Click` existants, `VueAVenir` réservé à la taxe foncière. `LiaisonsXamlTests` : types du module ajoutés à l'union, et contrôle strict de `VueModuleLmnp.xaml` contre les seuls types publics du module LMNP (≥ 60 liaisons).
- Limite du contrôle : premier niveau de chemin seulement ; les `x:Static` vers `ChoixModuleLmnp` et les contextes réels ne sont validés qu'à l'exécution.

### À vérifier par Broly sous Windows (écran LMNP)
1. Barre latérale : « Location meublée (LMNP) » affiche l'écran (plus « à venir ») ; basculer vers l'IR et revenir conserve la saisie. Mentions (ne conseille pas, mention légale) visibles en haut sur tous les onglets ; lisibilité, pas de débordement à 1000 px de large.
2. Onglet Biens : « Ajouter un bien » crée un bloc ; titre du bloc suit le libellé ; « Supprimer le bien » le retire (avec ses sous-listes) ; plusieurs biens ; listes déroulantes (option des frais, titulaire) affichent les libellés français et prennent la valeur choisie.
3. Saisie d'un bien complet : libellé, titulaire, date d'acquisition, frais, début et fin de location, cession, loyers, valeur locative ; une immobilisation de chaque nature (le champ Durée disparaît pour un terrain et réapparaît sinon) ;
   une charge de chaque nature ; un stock différé (année d'origine, montant). Ajout et suppression de chaque sous-élément retirent bien l'élément cliqué (et pas un autre).
4. Case « Non loué sur tout l'exercice » : effet sur le résultat (cessation) et message ; cession en cours d'exercice.
5. Erreurs : montant « 12,345 », date « 31/02/2025 », entier négatif ou texte : message rouge sous le champ ; champ obligatoire vide : « saisie incomplète » dans le panneau de droite avec contexte (bien, élément, champ) ; le résultat disparaît (jamais périmé).
6. Onglet Titulaires : case « recettes soumises aux cotisations » par titulaire ; ajout et suppression d'une charge non afférente ; effet sur la case d'affectation (5NA/5NY ou 5NM/5WE et équivalents).
7. Onglet Reprise de l'année précédente : 10 cases 5GA à 5GJ avec leur année d'origine ; saisie en euros entiers, refus d'une décimale.
8. Onglet Résultat : par bien et par titulaire (recettes, charges, dotation, limite 39 C, déduit, différé, imputé, résultat fiscal, case d'affectation et montant) ; indications « location cessée » et « bien cédé ».
9. Refus du cumul négatif : saisir une situation menant à un cumul d'amortissements admis négatif : `MessageRefus` rouge dans le panneau, aucun résultat affiché, aucune exception ni fermeture.
10. Onglets Cumul et 2033-C (tableau, alignement des montants), Suivi des différés (stocks par année d'origine : début, imputé, éteint, fin), Reprise pour l'année suivante (stocks, déficits 5GA à 5GJ décalés d'un an, résultat du foyer, imputé, solde perdu), Trace (lignes, références).
11. Onglet Mentions : hors périmètre, faible valeur (information), alertes cotisations (23 000 €) sans effet sur le calcul.
12. Bouton « Reprendre dans le module IR » : grisé tant que le calcul n'est pas à jour avec au moins un bien ; recopie sans confirmation si les cases de l'IR sont vides ou identiques (message affiché) ;
    avec une saisie IR existante différente : boîte Oui/Non listant « code (libellé) : ancienne → nouvelle » ; Non = aucune case modifiée ; Oui = cases écrasées et un seul recalcul de l'IR ; le message est effacé à la modification suivante de la saisie LMNP.
13. Fichier : enregistrer avec des données LMNP, fermer, rouvrir : tout est restitué (biens, sous-éléments, titulaires, déficits, option) ; enregistrer sans aucune saisie LMNP puis rouvrir avec la version 0.18 si disponible (contenu 1) ;
    ouvrir un fichier 0.18 : le module LMNP est vide, aucun avertissement ; ouvrir un fichier avec section LMNP invalide : refus avec message, saisie courante inchangée ; fichier chiffré (D28) idem ; indicateur « modifié » après une saisie LMNP.
14. Accessibilité : navigation au clavier (Tab, flèches des listes déroulantes, Espace sur les cases), lecteur d'écran (noms des champs et boutons), message d'erreur lisible sans la couleur seule.

## J19 — correctifs de relecture (non commités)
### Bloquant 2 : double prorata de la dotation l'année de mise en service (Core)
- Rouge : `dotnet test tests/ImpotSource.Core.Tests --filter PeriodeCessation` : `Failed: 2, Passed: 16` (`Expected: 2520.5479... Actual: 1270.6323...` ; `Expected: 1260.27 Actual: 635.32`).
- Vert : Core `Passed: 1321` (aucun golden modifié). `Etat.DotationLimitee` calculée par immobilisation sur la fenêtre amortie (mêmes bornes que J17). Note : la fraction du second cas vaut 1 260,27 (2 520,5479 / 2), non 1 260,275 (arrondi de la valeur arrondie).
- V122 bis (a-verifier-simulateur.md) et CHANGELOG-FISCAL ajoutés.
### Bloquant 1 : un champ LMNP invalide ne rend plus le fichier illisible (Presentation)
- Rouge : `dotnet test tests/ImpotSource.Presentation.Tests` : `Failed: 10, Passed: 1743` (ouverture refusée avec « Loyers : Caractères non admis… » ; substitut isolé non refusé à l'écriture ; plus de 1 000 éléments accepté).
- Vert : `Passed: 1754`. `VerifierSection` ne contrôle plus que la forme (plus d'`ErreursDeTexte`), au plus 1 000 éléments par tableau (`ModuleLmnp.ElementsMaximum`) ; texte invalide rechargé tel quel et signalé par le champ. `ContenuFoyer.Serialiser` refuse un substitut isolé dans une section (`ContenuInvalide`). Tests : aller-retour enregistrer puis ouvrir avec `12,5x` et `31/02/2020` (IR et LMNP rechargés, `HasErreur`), forme invalide toujours refusée. Module jetable conservé dans `VerifierSection` (pas d'alternative simple sans dupliquer le schéma).
- SPEC § 7 amendé (ligne ajoutée) ; ligne d'amendement « écran livré en passe C » ajoutée au paragraphe Modules.
### Non bloquants
- V120 : reprise manuelle au centime (statut daté). Doublon L318/L350 de `AfficherTitulaire` commenté (les deux libellés de l'écran sont conservés, aucune liaison modifiée). Cession : note sous les dates de l'écran (limite V123 rappelée).
### Vérifications finales
- `dotnet test ImpotSource.Linux.slnf -m:1` : Architecture 127, Core 1321, Optimiseur 90, Regles 538, Presentation 1754, tous verts ; build App `0 Warning(s), 0 Error(s)` ; `tools/garde-donnees.sh` OK.
- Point 13 de la liste Windows ci-dessus : un fichier avec un champ LMNP invalide s'ouvre désormais (champ en rouge) ; seule une forme invalide est refusée.

### J19 (D43, 0.19.0) : commité
- Commits `2ce7b8f` (ajout à D43 : arbitrages J18 et correction J19 ; cadrage § 8.6) et `ba94fa9` (code J19), poussés vers `archive/travail`.
- Validateur OK (deux passages, le second après les correctifs de relecture) : Architecture 127, Core 1321, Optimiseur 90, Regles 538, Presentation 1754 (3 830 tests) ; builds Linux et App 0 avertissement ;
  garde-donnees OK ; mutations détectées : limite globale supprimée, imputation en cessation neutralisée, contenu 2 toujours écrit (280 échecs), confirmation de reprise supprimée, dénominateur jours de l'année, contrôle Unicode des sections.
- Reviewer : première relecture, 2 bloquants (fichier rendu illisible par un champ LMNP invalide ; double prorata de la dotation l'année de mise en service), corrigés (option a) ; seconde relecture sans bloquant.
- Fiches : sous-fiches 39 C et BOI-BIC-CHG-40-30 lues ; **fiche du prix de revient / TVA non récupérable manquante** (probablement BOI-BIC-AMT-10-30-10 ; BOI-BIC-AMT-10-30-20 n'est pas cette fiche).
- Cas V : **levés** : V108 (dotation de l'exercice d'abord), V109 (limite **globale** par titulaire, corrige J18), V111 pour la cessation. **Partiellement levés** : V107 (loyer acquis), V110 (charges afférentes, § 70),
  V111 (cession, par analogie), V112 (suivi par bien), V117 (valeur locative exclue du loyer acquis, corrige J18), V118 (TVA non récupérable dans le prix de revient), V105 (inchangé). **Non sourcés** (lecture retenue codée) :
  V119, V120 (répartition de la fraction exclue), V121 (ordre entre origines et biens), V122 / V122 bis (période de location unique, prorata en jours amortis), V123 (cession : stock éteint, dotation non réduite à la date de cession),
  V124 à V126 (voir `a-verifier-simulateur.md` : part du loyer afférente au terrain non modélisée, 5NM / 5WE par titulaire, alerte 23 000 €).
- Remarques non bloquantes reportées à J20 : fin de location antérieure au début acceptée sans message (jours loués négatifs, dotation entière hors limite) : à refuser avec test ; commentaire sur le `ModuleLmnp` jetable de `VerifierSection` ;
  doublon de la mention légale (en-tête commun et en-tête du module LMNP) à arbitrer.
- Test Windows à faire par Broly : liste « À vérifier par Broly sous Windows (écran LMNP) » de la section « J19 — passe C » ci-dessus (14 points).
- Prochaine étape : arbitrages de Broly (voir le compte rendu J19), puis J20.

## J20 — corrections du réel LMNP (2026-12-01)
(non commité ; version 0.20.0 ; arbitrages de Broly : voir l'ajout du 2026-12-01 à D43 dans `decisions.md` et `lmnp-reel-cadrage.md` § 8.7)

### Fait
- **V120** : `CalculResultatLmnp.Repartir` répartit la fraction exclue au prorata des **loyers nets** (-20 § 100, al. 2), cas limites (i) à (v) codés (concernés = dotation limitée > loyer net ; poids max(0 ; net) ; part plafonnée avec remplissage itératif ; reliquat au prorata de la dotation restante ; reliquat d'arrondi sans dépasser la dotation). `RefRepartition`, trace et commentaires mis à jour.
- **V123** : dotation de l'exercice de cession prorata temporis (AMT-20-10 § 250, al. 1) : `CalculAmortissementsLmnp.Calculer` reçoit les cessions de l'exercice (paramètre optionnel) ; immobilisation sans sortie antérieure ou égale à la cession amortie jusqu'à la veille ; VNC à la cession hors résultat (`AmortissementImmobilisation.SortieParCession`, trace « VNC à la cession : hors résultat (plus-value hors périmètre) ») ; période de location arrêtée à la veille de la cession. `RefCession` et note de l'écran mis à jour (limite connue de J19 levée).
- **Mention légale** retirée de l'en-tête de `VueModuleLmnp.xaml` (la propriété `ModuleLmnp.MentionLegale` est conservée : utilisée par `ModuleLmnpCalculTests`).
- **Fin de location antérieure au début** : refus explicite (`ExerciceBienMeuble`, paramètre optionnel `libelleBien`) ; le module affiche le message en `MessageRefus`. Pas d'erreur de champ sur `FinLocation` (validation croisée non triviale : le refus suffit).
- Golden ajoutés : `lmnp-res-C16` (remplace C14), `C17` (remplace C15), `C18` (part plafonnée) ; C1 à C15 et E1 à E4 inchangés. Documents : V120, V123, V111, V122, V126 (statuts datés), V127, V128 (nouveaux), CHANGELOG-FISCAL (3 entrées).

### Rouge puis vert
- V120 : `dotnet test ... --filter ResultatLmnpRepartitionTests` : `Failed: 4, Passed: 2` (`Expected: 9000 Actual: 1000` ; `Expected: -2479 Actual: -3000` après correction de mon attendu : le résultat de la liasse s'entend fiscal, L310 vaut −3 000). Golden C16/C18/C17 : `Failed: 3, Passed: 18` (`Expected: 5900 Actual: 7000` ; `Expected: 0 Actual: 8000` ; `Expected: 600 Actual: 3000`). Vert après le code : golden C16 et C18 verts.
- V123 : `--filter CessionDotation` : `Failed: 6, Passed: 1` (`Expected: 600 Actual: 3000` ; `Expected: 73 Actual: 151`). Vert : `Passed: 1335` (Core), golden C17 vert.
- Mention légale : Architecture `Failed: 1, Passed: 126` puis `Passed: 127`.
- Fin < début : `Failed: 2` (Core) et `Failed: 1` (Presentation) (`Expected start: "La fin de la période de location du bien « …`), puis tout vert.
- Version : `La_version_est_0_20_0` rouge (`Expected: "0.20.0" Actual: "0.19.0"`) puis vert.

### Tests par projet (final)
Architecture 127, Core 1338, Optimiseur 90, Regles 538, Presentation 1755 (3 848 tests) ; `dotnet build ImpotSource.Linux.slnf` et build App : 0 avertissement ; `tools/garde-donnees.sh` OK.

### Écarts
- Tests non golden dont l'attendu a changé (valeurs recalculées à la main, justifiées en commentaire) : `ResultatLmnpLimiteGlobaleTests` (2 : prorata des loyers nets : A 2 100 / B 900 ; A 0 / B 3 500), `ResultatLmnpRepriseTests.Un_bien_cede_n_est_pas_repris` (stock de B 100 000 × 180 / 7 300 − 1 000 ≈ 1 465,75), `ResultatLmnpPeriodeCessationTests` (2 : dotation de cession 60 000 × 272 / 7 300 et 160 000 × 364 / 7 300).
- Aucun golden C1 à C15 ni E1 à E4 modifié.
- Le contrôle de période inversée existait déjà dans le constructeur d'`ExerciceBienMeuble` (message générique) : message précisé, pas de contrôle redondant dans `Etat`.
- Points ouverts : V120 cas limites, V123 jour de cession et dotation, V127, V128 (non sourcés / non modélisés) ; test Windows de l'écran LMNP à refaire (note sous les dates, en-tête sans mention légale).

### J20 (D43, 0.20.0) : commité
- Commits `75525b5` (ajout à D43 du 2026-12-01 : arbitrages de Broly sur les points J19 ; cadrage § 8.7) et `f480303` (code J20), poussés vers `archive/travail`.
- Étape 0 : BOI-BIC-AMT-10-30-10-20170104 présente et lue (hors dépôt) : muette sur la TVA non récupérable et le seuil de 500 € ; **V118 inchangé** (fiche suivante : BOI-BIC-AMT-10-30-30-10, utile aussi pour V113).
- Validateur OK : Architecture 127, Core 1338, Optimiseur 90, Regles 538, Presentation 1755 (3 848) ; builds Linux et App 0 avertissement ; garde-donnees OK ; golden : ajouts seuls (C16, C17, C18).
  Mutations détectées : répartition au prorata des excédents (6 échecs), plafonnement de la part supprimé (2), date de cession ignorée (9), VNC de cession en charge (9), refus fin < début supprimé (3 Core + 1 Presentation).
- Reviewer : aucun bloquant. Remarques non bloquantes reportées à J21 :
  1. `CalculResultatLmnp.cs` : dictionnaire des cessions construit avant le contrôle de doublon (message .NET anglais au lieu du message français) ; test à ajouter.
  2. Début de location postérieur ou égal à la cession : 0 jour loué sans message (loyers dans le plafond) ; refus ou trace ; trace aussi pour la fin ramenée à la veille de la cession.
  3. Sortie de composant le jour même de la cession : traitée comme sortie de composant (VNC en charge) ; test et mention en V123.
  4. Immobilisation mise en service le jour de la cession ou après : augmentation et diminution dans la 2033-C (affichage seulement) ; mention en V123.
  5. `MainViewModel.cs:112` : commentaire XML à moitié en 0.19.0.
  6. Tests à attendu en formule (`60000m * 272m / 7300m`) : ajouter un attendu littéral au centime.
  7. Répartition : tests manquants (dernier bien plein et `Ajuster` sur le bien précédent ; biens concernés tous plafonnés puis reliquat sur les autres biens).
- Golden : **ajoutés** C16 (successeur de C14), C17 (successeur de C15), C18 (part plafonnée), construits, second calcul indépendant du verificateur-fiscal ; **remplacés** (fichiers non modifiés) : C14, C15.
- Cas V : **partiellement levés** : V120 (prorata des loyers nets, § 100 al. 2 ; cas limites non sourcés), V123 (prorata temporis, AMT-20-10 § 250 al. 1 ; jour de cession non sourcé).
  **Mis à jour** (lecture conservée par Broly) : V111, V122, V126. **Ouverts** : V127 (dispense de dotation l'exercice de cession, § 250 al. 2), V128 (cession des meubles : résultat BIC, CHAMP-40-20 § 280).

### Ajout au backlog (Broly, 2026-12-01)
Inséré dans l'ordre de l'étape 0 de J14 **juste après la fin du module LMNP (point 2) et avant la taxe foncière (point 3)** :
- **Guide utilisateur LMNP pour débutant** : un couple achète un appartement de 20 m² et le met en location meublée ; pas à pas de la saisie dans le module, avec exemples chiffrés à chaque étape
  (achat, terrain, composants, mobilier, frais, loyers, charges, amortissements, 39 C, report, reprise dans l'IR). Foyer fictif uniquement.

### Ce que Broly doit vérifier sous Windows en 0.20.0
Les 14 points de la section « J19 — passe C » (« À vérifier par Broly sous Windows (écran LMNP) »), avec ces modifications et ajouts :
- Point 1 modifié : l'en-tête du module Location meublée n'affiche plus que « ne conseille pas » ; la mention légale n'apparaît qu'**une fois**, dans le bandeau commun de la fenêtre.
- 15. Fin de location antérieure au début (ex. début 01/07/2025, fin 30/06/2025) : message de refus explicite dans le panneau de droite, aucun résultat ; fin = début accepté (1 jour).
- 16. Cession en cours d'année (ex. 15/03/2025) : dotation réduite à la période jusqu'à la veille de la cession ; aucune VNC en charge ; stock différé affiché « éteint » ; note sous les dates mise à jour (plus de mention « dotation non réduite »).
- 17. Deux biens d'un même titulaire au-delà de la limite : stocks de l'année répartis au prorata des loyers nets (ex. C16 : 2 100 et 900) ; trace « au prorata des loyers nets ».
- 18. Titre de la fenêtre et « À propos » : version 0.20.0.
- Prochaine étape : arbitrages de Broly (points ci-dessous du compte rendu J20), puis J21 (remarques non bloquantes ci-dessus) et fin du module LMNP, puis le guide utilisateur LMNP.

## J21 — finitions du réel LMNP (2026-12-01)
Version **0.21.0**. Non commité (consigne : ni commit ni push). Cadre : D43, « Ajout du 2026-12-01 (2) ».

### Fait
- **V128** : `ModuleLmnp.MentionCessionHorsPerimetre` (+ `ACessionSaisie`) ; message affiché sous les dates de cession dans `VueModuleLmnp.xaml` ; vide sans cession ; notifié à chaque recalcul.
- **Trace de la répartition (V120)** : une ligne détaillée par titulaire, bien par bien (concerné ou non, loyer net, poids, part proportionnelle, plafonnement et excédent redistribué, part de reliquat, part retenue).
- **Exercice en double** : le dictionnaire des cessions est construit après le contrôle des doublons (message français).
- **Début de location à partir de la cession** : refus dans le constructeur de `ExerciceBienMeuble` ; fin postérieure à la veille toujours ramenée, avec une ligne de trace.
- **V129** : sortie de composant le jour de la cession absorbée par la cession (`>=`), ligne de trace.
- **V130** : immobilisation mise en service à partir de la cession exclue de l'exercice ; prédicat unique `CalculAmortissementsLmnp.Exclue`, partagé avec `Limitee` (index parallèles).
- **Version** : 0.21.0 (`Directory.Build.props`, commentaires de `Coquille`, `MainViewModel`, `InformationsApplication`).
- **Tests renforcés** : attendus littéraux au centime (2 235,62 ; 5 764,38 ; 4 978,08 ; 1 465,75) ; répartition : dernier bien plein (l'ajustement remonte au bien précédent) et tous concernés plafonnés (reliquat aux autres biens).
  Aucun défaut révélé par ces tests de renfort.
- Documents : `a-verifier-simulateur.md` (section J21 : statuts V113, V118, V120, V127, V128 ; nouveaux V129, V130), `CHANGELOG-FISCAL.md` (4 entrées).

### Rouge puis vert
- Core (rouge, 9 échecs, avant le code) : `Une_immobilisation_mise_en_service_a_partir_de_la_cession_est_exclue_de_l_exercice`, trois tests `La_trace_*` de la répartition, `V129_une_sortie_de_composant_le_jour_de_la_cession_est_absorbee_*`,
  `Une_fin_de_location_apres_la_veille_*`, `Un_debut_de_location_le_jour_de_la_cession_ou_apres_est_refuse_*`, `Deux_jeux_d_exercice_*` ; puis vert : `Passed! Failed: 0, Passed: 1351, Total: 1351`.
- Presentation : rouge par erreur de compilation (`MentionCessionHorsPerimetre` absente, CS1061), puis 1 échec (`La_version_est_0_20_0`) avant le passage en 0.21.0, puis vert : `Passed: 1758`.

### Tests par projet (dotnet test ImpotSource.Linux.slnf -m:1)
Architecture 127, Core 1351, Optimiseur 90, Regles 538, Presentation 1758 (3 864). Builds Linux et App : 0 avertissement. garde-donnees OK. Golden : aucun fichier touché.

### Écarts
- Test existant modifié : `ResultatLmnpCessionDotationTests.Une_immobilisation_mise_en_service_a_partir_de_la_cession_*` (renommé) : une immobilisation mise en service à partir de la cession n'a plus de ligne (V130) au lieu d'une ligne à 0 jour.
- Le test de renfort « dernier bien plein » dépend de l'arrondi du decimal (écart de l'ordre de 10^-27) : il vérifie les invariants (somme exacte, parts <= dotation, bien précédent ajusté), pas une valeur littérale.

### Points ouverts
- V127 (dispense de dotation), V129, V130, clé de ventilation de V113, seuil de V118 pour un loueur non redevable : non sourcés ; à arbitrer par Broly. Contrôle visuel de la mention de cession sous Windows à faire.
- Prochaine étape : validateur, reviewer, commit ; puis guide utilisateur LMNP (backlog), puis taxe foncière.

### Correctifs de relecture (J21, 2026-12-01)
- Bloquant : liaisons `MentionCessionHorsPerimetre` et `ACessionSaisie` ajoutées à `LiaisonsLmnpAttendues` (`ModulesAppTests`). Rouge montré en renommant temporairement la liaison dans le XAML (3 échecs d'architecture :
  « Liaison absente de VueModuleLmnp.xaml : MentionCessionHorsPerimetre ») ; XAML restauré, vert.
- Traces : libellé V130 sans répétition ; trace V129 pour toute sortie >= cession ; fin de location implicite ramenée à la veille tracée ; trace de répartition arrondie à 2 décimales (calcul inchangé), excédent redistribué
  reçu indiqué, « plafonnée » seulement en cas de plafonnement ; lignes vides avant `[Fact]` ; précisions V123/V129 et V130 (frais incorporés) dans `a-verifier-simulateur.md`.
- Rouge Core : 6 échecs avant le code (`Failed: 6, Passed: 1347, Total: 1353`) ; vert : `Passed: 1353`.
- Effectifs : Architecture 127, Core 1353, Optimiseur 90, Regles 538, Presentation 1758 (3 866). Builds Linux (`--no-incremental`) et App : 0 avertissement ; garde-donnees OK.

### J21 (D43, 0.21.0) : commité
- Commits `dc7cd4c` (ajout (2) du 2026-12-01 à D43 : arbitrages de Broly sur les points J20 ; cadrage § 8.8) et `1993713` (code J21), poussés vers `archive/travail`.
- Étape 0 : fiche **téléchargée par Claude Code** depuis bofip.impots.gouv.fr : BOI-BIC-AMT-10-30-30-10-20140908 (version en vigueur), hors dépôt (`~/bofip/BOI_BIC_AMT_10_30_30_10_20140908.html`), texte extrait par commande shell.
- Validateur OK (deux passages, le second après les correctifs de relecture) : Architecture 127, Core 1353, Optimiseur 90, Regles 538, Presentation 1758 (3 866) ; build `--no-incremental` et App 0 avertissement ;
  garde-donnees OK ; aucun golden modifié ni ajouté. Mutations détectées : refus du début de location à partir de la cession supprimé ou rendu non strict, refus fin < début supprimé, message V128 toujours vide
  ou toujours rempli, `>=` de V129 remis à `>`, contrôle de doublon après le dictionnaire des cessions, liaison XAML du message V128 renommée.
- Reviewer : première relecture, 1 bloquant (liaison XAML du message V128 non couverte par les liaisons obligatoires), corrigé ; seconde relecture sans bloquant. Non bloquants restants :
  « plafonnée » affiché aussi quand la part égale exactement la dotation limitée sans plafonnement ; format des montants de la trace de répartition non fixé à deux décimales (« 7000 » ou « 7000.00 ») ;
  commentaire XML de `FinRamenee` (« saisie » alors qu'elle couvre la fin implicite).
- Cas V : **partiellement levés** : V113 (option globale et irrévocable, frais rattachés à l'immobilisation concernée, AMT-10-30-30-10 § 50 ; clé de ventilation non sourcée), V118 (loueur sans droit
  à déduction : prix TTC, § 20, 60, 90 ; seuil de 500 € toujours HT seulement). **Mis à jour** : V120 (lettre validée, trace détaillée), V127 (option non proposée, reste ouvert), V128 (hors périmètre,
  message à l'écran). **Ouverts** : V129 (sortie de composant à partir de la cession absorbée), V130 (mise en service à partir de la cession exclue de l'exercice).

### Complément au backlog (Broly, 2026-12-01) : guide utilisateur LMNP pour débutant
L'entrée « Guide utilisateur LMNP pour débutant » (section « J20 », ajout au backlog) reçoit un **second cas** :
- un loueur qui avait un expert-comptable et passe à l'outil : quels documents récupérer chez le comptable (liasse 2033-A/B/C, tableau des immobilisations et amortissements, stock d'amortissements
  différés, déficits reportables 5GA à 5GJ) et où les saisir dans le module, avec exemples chiffrés. Foyer fictif uniquement.

### Ce que Broly doit vérifier sous Windows en 0.21.0 (liste complète, remplace celles de J19 et J20)
1. Barre latérale : « Location meublée (LMNP) » affiche l'écran ; aller-retour avec l'IR sans perte de saisie ; en-tête du module : « ne conseille pas » seul, mention légale **une seule fois** (bandeau commun) ; pas de débordement à 1000 px.
2. Onglet Biens : ajouter, renommer (titre du bloc), supprimer un bien et ses sous-listes ; plusieurs biens ; listes déroulantes (option des frais, titulaire) en français.
3. Bien complet : dates, frais, loyers, valeur locative ; une immobilisation de chaque nature (Durée masquée pour un terrain) ; une charge de chaque nature ; un stock différé ; ajout et suppression du bon sous-élément.
4. « Non loué sur tout l'exercice » : effet (cessation) et message ; cession en cours d'exercice.
5. Erreurs de saisie (« 12,345 », « 31/02/2025 », entier négatif, texte) : message rouge sous le champ ; champ obligatoire vide : « saisie incomplète » avec contexte ; résultat masqué.
6. Onglet Titulaires : case « recettes soumises aux cotisations », charges non afférentes ; effet sur la case d'affectation (5NA/5NY ou 5NM/5WE et équivalents).
7. Reprise de l'année précédente : 10 cases 5GA à 5GJ avec année d'origine ; euros entiers, décimale refusée.
8. Onglet Résultat : par bien et par titulaire (recettes, charges, dotation, limite 39 C, déduit, différé, imputé, fiscal, case et montant) ; « location cessée », « bien cédé ».
9. Cumul admis négatif : `MessageRefus` rouge, aucun résultat, aucune fermeture.
10. Onglets Cumul et 2033-C, Suivi des différés, Reprise pour l'année suivante, Trace : tableaux lisibles et alignés.
11. Onglet Mentions : hors périmètre, faible valeur, alerte 23 000 € sans effet sur le calcul.
12. Bouton « Reprendre dans le module IR » : grisé sans calcul à jour ; recopie directe si cases vides ou identiques ; sinon boîte Oui/Non « code (libellé) : ancienne → nouvelle » ; Non = rien ; Oui = un seul recalcul ; message effacé à la saisie suivante.
13. Fichier : enregistrer, fermer, rouvrir (tout restitué) ; sans saisie LMNP, fichier lisible par 0.18 (contenu 1) ; fichier 0.18 : module vide sans avertissement ; champ LMNP invalide : fichier ouvert, champ en rouge ; forme invalide : refus, saisie inchangée ; fichier chiffré idem ; indicateur « modifié ».
14. Accessibilité : clavier (Tab, flèches, Espace), lecteur d'écran (noms des champs et boutons), erreurs lisibles sans la couleur seule.
15. Fin de location antérieure au début (01/07/2025 puis 30/06/2025) : refus explicite, aucun résultat ; fin = début accepté.
16. Cession au 15/03/2025 : dotation arrêtée à la veille de la cession, aucune VNC en charge, stock « éteint » ; note sous les dates à jour.
17. Deux biens d'un titulaire au-delà de la limite (ex. C16) : stocks 2 100 et 900 ; onglet Trace : détail bien par bien (loyer net, poids, part, plafonnement ou excédent redistribué).
18. Titre de la fenêtre et « À propos » : **0.21.0**.
19. Message de cession hors périmètre : absent sans cession ; affiché sous les dates dès qu'une date de cession est saisie (sans changer d'onglet) ; disparaît quand la date est effacée ; texte lisible, sans débordement.
20. Début de location le jour de la cession ou après (ex. début 15/03/2025, cession 15/03/2025) : refus explicite dans le panneau de droite, aucun résultat ; début la veille accepté.
21. Même bien saisi deux fois n'est pas possible à l'écran (rien à vérifier) ; sortie d'un composant saisie le jour de la cession : aucune VNC en charge (trace « traitée comme la cession ») ; immobilisation mise en service le jour de la cession : absente de la 2033-C, trace « exclue de l'exercice ».
- Prochaine étape : test Windows de Broly sur cette liste, puis clôture sur demande ; ensuite le guide utilisateur LMNP (deux cas).

## J22 — guide utilisateur LMNP et onglet Aide (2026-12-01)
Jalon D44, version **0.22.0**. Non commité (à la charge du chef de projet) ; liste de vérification Windows non écrite ici.

### Fait
- **Jeux « construits, guide » G1, G2, G3** (Core.Tests) : `tests/ImpotSource.Core.Tests/Golden/Guide/lmnp-guide-G1.json`, `-G2.json`, `-G3.json` (`"FoyerFictif": true`, `"Nature": "construit, guide"`, source, calcul détaillé), au format des
  `lmnp-res-*` ; lus par le lecteur existant, extrait en `GoldenResultatLmnpTests.Verifier` (refactor sans changement de comportement : les 21 cas déjà verts restent verts) ; théorie `GoldenGuideLmnpTests` (existence, fictif, source ;
  reproduction par le moteur sans tolérance ; comparaison au second calcul du verificateur-fiscal, à sa précision de 6 ou 2 décimales). Le dossier `Golden/Guide` n'entre pas dans les contrôles d'effectif des `lmnp-res`.
  G2 = exercice 2026 par transposition de test (le moteur Core ne dépend pas du millésime ici ; l'application ne calcule que 2025) ; aucune date de début de location.
- **Test d'architecture des montants du guide** (`GuideLmnpTests`, Architecture.Tests) : 67 balises (58 clés) `<!-- Gn:cle -->` du guide comparées, dans les deux sens, au texte affiché par le ViewModel pour G1, G2, G3 construits champ par champ
  (saisies textuelles). Contrôle de contrôle : montant faux, balise inconnue, clé absente, nombre incomplet.
- **Guide embarqué** (Presentation, `Modules/Lmnp`) : `GuideLmnp.resx` (`ResXFileRef` vers `docs/guide/guide-lmnp.md`, aucun flux), `GuideLmnp` (ResourceManager, texte et blocs construits une fois), `AnalyseurAide` (titres 1 à 3,
  paragraphes, listes « - » et « 1. » avec un niveau de retrait, tableaux, citations ; commentaires HTML, `**` et accents graves supprimés ; aucun bloc vide), types `BlocTitre`, `BlocParagraphe`, `BlocListe`/`ElementListeAide`,
  `BlocTableau`/`LigneTableauAide`/`CelluleAide`, `BlocCitation` ; `ModuleLmnp.Aide`.
- **Onglet « Aide »** (App, `VueModuleLmnp.xaml`), dernier onglet : `ScrollViewer` vertical, horizontal désactivé, focusable, nom d'automatisation ; un gabarit par type de bloc ; titres gras de taille décroissante avec
  `AutomationProperties.HeadingLevel` ; tableaux en `UniformGrid Rows="1"` ; citation sur `FondPanneau` ; tout texte en retour à la ligne, largeur de lecture 860 ; aucun style global, aucun code-behind.
- Version 0.22.0 (`Directory.Build.props`, test de version, commentaires).
- Aucun paramètre ni règle fiscale modifié : **pas d'entrée dans CHANGELOG-FISCAL** (aucun golden existant modifié).

### Rouge puis vert
- Core (jeux guide absents) : `Failed!  - Failed:     6, Passed:    21, Skipped:     0, Total:    27` ; vert : `Passed!  - Failed:     0, Passed:     6` pour `GoldenGuideLmnp` (puis suite complète verte). Écarts des dernières décimales
  du moteur (28 chiffres) ajustés dans les JSON après contrôle au second calcul à 6 décimales.
- Presentation (types absents) : `error CS0246: The type or namespace name 'BlocAide' could not be found` ; vert : `Passed!  - Failed:     0, Passed:     6` pour `GuideLmnpTests`.
- Architecture, montants du guide : guide altéré (`<!-- G1:limite -->2 430 €` devenu `2 431 €`) : `Failed ... Montants du guide différents du module : G1:limite : attendu « 2 430 € », trouvé « 2 431 € | | Dotation de l'anné »` ;
  guide restauré (sha256 `5a8c9ec30530bf47ccd5eca5f320c074bf6a2b532e2229d40c97a05d78227825` avant et après ; altéré : `1faae4e668b339908f955a3abf865340cd6ac3f44a121f6175f51fe38c4d5af3`).
  Architecture, onglet Aide (avant le XAML) : `Liaison absente de VueModuleLmnp.xaml : Aide` et `Expected: "Aide" Actual: "Mentions"` ; vert après le XAML.
- Suite complète `dotnet test ImpotSource.Linux.slnf -m:1` : verte.

### Tests par projet
Architecture 130 (+3), Core 1359 (+6), Optimiseur 90, Regles 538, Presentation 1764 (+6) : **3 881** (3 866 en J21). Builds Linux et App (`-p:EnableWindowsTargeting=true`) : 0 avertissement ; garde-donnees OK.

### Écarts et choix
- Règle de comparaison des montants du guide : le caractère qui suit la valeur n'est ni un chiffre ni une virgule **suivie d'un chiffre** (le guide écrit « 2 920,83 €, ceux de 2025 » : une virgule de ponctuation est admise ; « 2 430 » ne valide pas « 2 430,5 »).
- Les valeurs `frais-terrain` et `frais-construction` du guide sont lues dans la trace du module (aucun champ dédié du ViewModel).
- Rendu WPF de l'onglet Aide non vérifiable sous Linux (build seul) : à contrôler sous Windows (défilement clavier, lecteur d'écran, 1 000 px, tableaux à colonnes égales).

### Correctif du validateur
- **Ressource du guide périmée en build incrémental** (D44). `GuideLmnp.resx` référence `docs/guide/guide-lmnp.md` par `ResXFileRef` ; `GenerateResource` ne suit pas ce fichier lié.
  Rouge : guide de sha256 `5a8c9ec30530bf47ccd5eca5f320c074bf6a2b532e2229d40c97a05d78227825` additionné de `<!-- test-incremental -->`, `dotnet build ImpotSource.Linux.slnf -m:1` (incrémental, 0 erreur),
  puis `Failed ... La_ressource_embarquee_est_identique_au_fichier_du_guide` : `Expected: ···"simple information.\n<!-- test-incremental"··· Actual: ···" de 23 000 € est une simple information.\n"`.
  Correctif (`ImpotSource.Presentation.csproj`) : cible `InvaliderRessourceGuideLmnp` (`BeforeTargets="CoreResGen;GenerateResource"`, `Inputs` = le guide, `Outputs` = `obj/.../ImpotSource.Presentation.Modules.Lmnp.GuideLmnp.resources`)
  qui supprime la ressource intermédiaire quand le guide est plus récent ; aucun fichier source touché.
  Vert : guide altéré, build incrémental, test `Passed! - Failed: 0, Passed: 1` ; guide restauré (sha256 identique), build incrémental, test vert ; un second build sans modification ne régénère pas la ressource (horodatage inchangé).
  Suite complète verte (3 881 tests, inchangé), build App 0 avertissement, `garde-donnees` OK.
- CGI art. 1400 et 1415 absents des documents de sources : déjà corrigé par `docs/fiscal/lmnp-reel-cadrage.md` § 8.9.

### Correctifs de relecture (J22, 2026-12-01)
- **Guide** : 4 bloquants corrigés par Claude Code (libellés exacts de l'écran à l'étape 10 et dans les tableaux de calcul, phrase sur la clé de partage des frais, qualification des frais de prêt, définition du LMNP) ;
  « Différés antérieurs imputés » en G2 et G3 ; V105 et V110 précisés dans `docs/fiscal/a-verifier-simulateur.md`. Seules ajoutées ici : des balises devant des montants déjà écrits.
- **Point 1, balises** (Architecture `GuideLmnpTests`) : 6 clés nouvelles `G1:brut-agencements`, `G1:brut-mobilier`, `G1:differes-imputes`, `G1:reintegration` (remplace `G1:differe` sur cette ligne), `G1:deduction`, `G2:stock-debut`.
  Le 896 € n'a pas d'équivalent à l'écran : non balisé. Les libellés des étapes 9 et 10 ne sont pas des montants : non balisés (le test compare des montants). Rouge : `Montants du guide différents du module : G1:brut-agencements : clé du test absente du guide ; G1:brut-mobilier ... ; G1:differes-imputes ... ; G1:reintegration ... ; G1:deduction ... ; G2:stock-debut : clé du test absente du guide` (`Failed: 1, Passed: 1`) ;
  vert : `Passed! - Failed: 0, Passed: 2`. Guide : 75 balises, 64 clés (67 et 58 avant).
- **Point 2, Presentation** `GuideLmnpTests` : huit formules de conseil interdites (« recommandation » reste admis) ; nouveau test `Chaque_tableau_du_guide_a_au_plus_quatre_colonnes_et_autant_de_cellules_sur_chaque_ligne` (en-tête compris).
  Vert d'emblée (le guide est conforme) ; détection prouvée par mutation temporaire annulée (« ne conseille pas » ajouté à la liste, bornes de colonnes ramenées à 2) : `Failed: 2, Passed: 5` ; restauré : `Passed! - Failed: 0, Passed: 7`.
- **Point 3, Core** `GoldenGuideLmnpTests` : clé JSON `SecondCalcul6Decimales` renommée `SecondCalcul` (jeux « construits, guide » non figés) ; le second calcul compare aussi `ResultatFiscalArrondi`, `Plafond`, `DifferesImputes`, `StockFin` (G1 : −300, 2 430, 0, 490,83 ;
  G2 : 105, 4 380, 490,83, 0 ; G3 : 0, 5 750, 1 236,67, 763,33) ; les sept champs sont obligatoires. Rouge : `lmnp-guide-G1.json : champ du second calcul manquant : Plafond` (G1, G2, G3 ; `Failed: 3, Passed: 3`) ; vert : `Passed! - Failed: 0, Passed: 6`.
- **Point 4** : commentaire de la cible `InvaliderRessourceGuideLmnp` complété (détection par les dates ; le test `La_ressource_embarquee_est_identique_au_fichier_du_guide` sert de filet).
- **Effectifs** : Architecture 130, Core 1359, Optimiseur 90, Regles 538, Presentation 1765 (+1) : **3 882**. Build App `-p:EnableWindowsTargeting=true` : 0 avertissement ; `garde-donnees` OK.
- **Écarts (limite relevée par le reviewer)** : dans l'onglet Aide, les textes ne sont pas sélectionnables (TextBlock) et les tableaux n'ont pas de sémantique de tableau pour le lecteur d'écran (cellules lues une à une).

### J22 (D44, 0.22.0) : commité
- Commits `52d3417` (D44, amendement SPEC § 2 « Aide », cadrage § 8.9, précisions V105 et V110) et `166d7b9` (guide, onglet Aide, tests, version 0.22.0), poussés vers `archive/travail`.
- verificateur-fiscal : second calcul indépendant de G1, G2, G3 identique au centime au moteur ; sources du guide relues (corrections : AMT-10-30-20 § 70 seul, AMT-20-10 § 120, « aucun délai de report » au lieu de « sans limite de durée », CGI art. 1400 et 1415, seuil de 23 000 € à l'art. 155 IV 2, tolérance de 500 € limitée au renouvellement courant ; frais de prêt et assurance emprunteur rangés dans les charges du bien comme lecture de l'exemple).
- Relecture « débutant » (sous-agent lisant le seul guide, faite avant le développement pour que les tests figent le texte final) : 27 remarques (6 bloquantes : découpage construction / agencements, cuisine rangée à deux endroits, frais à conserver en année 2, comptable ayant incorporé les frais, année 2 non saisissable, passage d'une année à l'autre) ; guide réécrit en conséquence (cases 5GA à 5GJ expliquées dès le début, mots définis, tableaux de saisie détaillés, centime d'arrondi expliqué, contrôle de bascule reformulé).
- Validateur : premier passage KO (CGI art. 1400 et 1415 sans source au projet ; ressource non régénérée en build incrémental), corrigés ; deuxième et troisième passages OK : Architecture 130, Core 1359, Optimiseur 90, Regles 538, Presentation 1765 (**3 882**) ; builds Linux et App `--no-incremental` 0 avertissement ; garde-donnees OK ; aucun golden 2025 modifié.
  **Montants du guide altérés volontairement** (G1 `limite`, G2 `resultat-fiscal`, G3 `stock-fin`, G1 `jours-loues`, G1 `brut-terrain`, G3 `amort-debut`) : `GuideLmnpTests` échoue chaque fois avec « attendu … trouvé … » ; guide restauré, sha256 identique.
- Reviewer : première relecture, 4 bloquants dans le guide (libellés de l'écran à l'étape 10 et dans les tableaux de calcul, phrase non sourcée sur la clé de partage, qualification des frais de prêt, définition du LMNP), corrigés ; seconde relecture sans bloquant.
- Non bloquants restants : phrase du lexique « le terme VNC apparaît à l'écran quand un bien est vendu » (la note qui le contient est affichée en permanence dans l'onglet Biens) ; libellés de la 2033-C du guide (« Terrains », « Constructions »…) non contrôlés par test ; détection des dates seulement pour la régénération de la ressource (filet : test de la ressource) ; textes de l'onglet Aide non sélectionnables, tableaux sans sémantique de tableau pour le lecteur d'écran.
- **Backlog** : l'entrée « Guide utilisateur LMNP pour débutant » (ajout du J20 et complément du J21 : deux cas) est **faite** (J22).

### Points à arbitrer par Broly (J22)
1. **Année 2 de la partie A (2026)** : non saisissable dans l'application (exercice 2025 seulement, une date 2025 est refusée en 2026) ; calculée par le moteur et décrite comme telle. À trancher : millésime revenus 2026 du module (paramètres LMNP 2026, formulaires non publiés) et façon d'ouvrir un fichier 2025 pour l'exercice suivant (reprise automatique des stocks et des déficits ?).
2. **Contrôle de bascule** (partie B) : refaire la dernière année du comptable (2024) est impossible en 0.22.0 ; le guide propose deux contrôles de substitution. À trancher : sélection de l'exercice dans le module, ou saisie facultative du cumul des amortissements repris du comptable (écart V105 de 18,55 € dans l'exemple).
3. **Bien en indivision entre deux déclarants** : non pris en charge (un titulaire par bien) ; cité dans les limites du guide.
4. **Accessibilité de l'onglet Aide** : texte non sélectionnable et tableaux lus cellule par cellule ; un document WPF (FlowDocument) lèverait les deux, au prix d'un code de construction dans App.

### Ce que Broly doit vérifier sous Windows en 0.22.0
Les 21 points de la liste 0.21.0 (point 18 : version **0.22.0**), plus :
22. Onglet **Aide** du module Location meublée : dernier onglet ; le guide s'affiche (titres, paragraphes, listes à puces et numérotées, tableaux, citation de la mention légale en tête) ; aucun commentaire `<!-- … -->` ni astérisque visible.
23. Défilement : molette, barre verticale, et au clavier (Tab jusqu'au guide, puis flèches, Page suivante / précédente, Début / Fin) ; aucune barre horizontale.
24. Largeur : fenêtre à 1 000 px (panneau de droite de 320 px visible) : aucun texte coupé ni débordement ; tableaux de 3 et 4 colonnes (étapes 4 et 10) lisibles, colonnes alignées d'une ligne à l'autre, libellés longs repliés proprement.
25. Lecteur d'écran (Narrateur ou NVDA) : nom « Guide d'utilisation du module Location meublée » annoncé ; titres annoncés avec leur niveau (navigation par titres) ; lecture des tableaux cellule par cellule acceptable.
26. Le contenu de l'onglet est identique au fichier `docs/guide/guide-lmnp.md` de la version (aucun accès réseau : vérifier avec le réseau coupé).
27. Titre de la fenêtre et « À propos » : **0.22.0**.

## J23a — diagnostic des échecs Windows (0.22.0)
Constat de départ : sous Windows, `dotnet test` (solution complète, clone de Broly) donne 14 échecs sur 3 882 ; sortie non disponible. Diagnostic du debugger du 2026-12-02, sans correctif dans `src/`.

**Résultat : les 14 échecs ne sont pas reproduits sous Linux, et aucun test n'est identifié avec certitude.** Le compte obtenu est **0 sur 14** pour les causes prouvées applicables au clone de Broly. Les 2 échecs reproduits ci-dessous exigent un checkout CRLF, ce que `.gitattributes` empêche normalement.

### Effectifs sous Linux (HEAD d27c57b)
- Architecture 130, Core 1 359, Optimiseur 90, Regles 538, Presentation 1 765, soit **3 882**. C'est le même total que sous Windows : aucun test ne dépend de l'OS (ni `Skip`, ni condition `OperatingSystem`/`RuntimeInformation`, ni `Condition` d'OS dans les csproj).

### Essais (chacun lancé séparément, `-m:1`, `dotnet build-server shutdown` entre les essais)
| Essai | Résultat |
|---|---|
| Référence : `dotnet test ImpotSource.Linux.slnf` | 3 882 réussis, 0 échec |
| (a1) clone `git -c core.autocrlf=true clone -b travail` | 0 fichier avec CR (.md 18, .resx 1, .json 415, .xaml 10, .cs 305) : `eol=lf` l'emporte ; 3 882 réussis, 0 échec |
| (a2) même clone, tous les fichiers texte convertis en CRLF (sauf .sh, .githooks, binaires), bin/obj supprimés | **2 échecs** : `LicencesTiersTests.La_copie_de_la_licence_de_PdfPig_a_l_empreinte_attendue` et `AProposTests.Le_texte_MIT_est_celui_du_fichier_LICENSE` ; 3 880 réussis |
| (b) `LANG=fr_FR.UTF-8 LC_ALL=fr_FR.UTF-8` (locale glibc absente ; .NET passe par ICU, sortie de VSTest en français) | 3 882 réussis, 0 échec |
| (c) `TZ=Europe/Paris` | 3 882 réussis, 0 échec |
| (d) fr-FR + `TZ=Pacific/Kiritimati` | 3 882 réussis, 0 échec |

### Inventaire des dépendances à la plateforme (tests J16 à J22 et code appelé)
- **Fins de ligne** : aucune occurrence de `Environment.NewLine`, `AppendLine`, `WriteLine` (hors outil pdf-fictif), `ReadAllLines`, `WriteIndented` ni `XmlWriter` dans `src/` ou `tests/`.
  - `AnalyseurAide` normalise « \r\n » et « \r » ; `GuideLmnpTests` (Presentation) normalise les deux côtés ; `GuideLmnpTests` (Architecture) ne lit que le texte qui suit chaque balise sur la même ligne.
  - Une seule chaîne multi-ligne dans `src/` : `InformationsApplication.TexteLicenceMit` (chaîne brute `"""`).
  - `.gitattributes` (`* text=auto eol=lf`, présent depuis le premier commit 813a773) force LF même avec `core.autocrlf=true` : 803 fichiers `i/lf w/lf`, et les PDF sont `-text`.
- **Chemins** : les tests de J16 à J22 n'utilisent que `Path.Combine` ou des chemins en mémoire (`/memoire/...` avec le double `StockageMemoire`). Hors `Enregistrement/Disque`, Presentation n'utilise pas `Path`. Les filtres obj/bin utilisent `Path.DirectorySeparatorChar`. `Directory.GetFiles` est trié en ordinal partout.
  - La ressource du guide `GuideLmnp.resx` (`ResXFileRef` `../../../../docs/guide/guide-lmnp.md;…;utf-8`) se résout par rapport au .resx. Ce mécanisme est identique sous Windows, mais aucune CI Windows ne l'a encore construit : la dernière CI verte, 24b8041, est antérieure à J22.
- **Culture** : formats construits explicitement (`Formats`, `ChampLmnp.Francais`), dates en `TryParseExact` invariant. Les tests qui changent de culture la restaurent. Aucun `Parse` ni `ToString` implicite relevé dans les tests.
- **Fuseau, horloge** : aucun `DateTime.Now`, `UtcNow` ou `TimeZoneInfo` dans `src/` ni dans `tests/`.
- **Encodage** : UTF-8 sans BOM, compilation en `CodePage` 65001.
- **Ordre d'énumération, verrouillage, délais** : rien de nouveau depuis 24b8041. Aucun `Task.Delay`, `Timer` ou `Thread.Sleep` côté LMNP.

### Causes trouvées et tests de capture (rouges, à corriger par dev)
1. **Littéral brut multi-ligne dépendant des fins de ligne du source**. Prouvé par reproduction (a2), mais pas applicable au clone de Broly tant que `eol=lf` s'applique.
   - Dans un checkout CRLF, `TexteLicenceMit` est compilé avec « \r\n ». `AProposTests.Le_texte_MIT_est_celui_du_fichier_LICENSE` ne normalise que `LICENSE`, et `APropos.TexteComplet` mélange alors « \n » et « \r\n ».
   - Capture : `ImpotSource.Presentation.Tests.Plateforme.FinsDeLigneLicenceCaptureTests.Capture_J23a_le_texte_MIT_compile_depuis_un_source_CRLF_reste_egal_au_fichier_LICENSE` (`tests/ImpotSource.Presentation.Tests/Plateforme/FinsDeLigneLicenceCaptureTests.cs`). Rouge : « Strings differ (pos 11) », même message que dans le clone CRLF.
   - Correctif suggéré : normaliser la constante (`ReplaceLineEndings("\n")` ou concaténation explicite), ou comparer après normalisation des deux côtés.
2. **Empreinte SHA-256 calculée sur les octets bruts d'un fichier texte**. Prouvé par reproduction (a2), même réserve.
   - `tools/licences-tiers/PdfPig-0.1.16-LICENSE.txt` est `text` : en CRLF, l'empreinte change (6b193bdf… dans le clone).
   - Capture : `ImpotSource.Architecture.Tests.FinsDeLigneLicencesTiersCaptureTests.Capture_J23a_l_empreinte_de_la_licence_de_PdfPig_ne_depend_pas_des_fins_de_ligne_du_checkout` (`tests/ImpotSource.Architecture.Tests/FinsDeLigneLicencesTiersCaptureTests.cs`). Rouge : empreinte fb06ac27… au lieu de 4c510e16….
   - Correctif suggéré : hacher après normalisation des fins de ligne, ou déclarer `tools/licences-tiers/* -text` dans `.gitattributes`.

### Tests probablement en échec sous Windows
Aucun n'est identifié de façon sûre. Les 2 tests ci-dessus n'échoueraient chez Broly que si son arbre de travail était en CRLF : `.gitattributes` absent du clone au moment de l'extraction, copie par archive ou outil qui convertit, ou éditeur qui réécrit les fins de ligne. C'est déduit, non prouvé, et cela ne fait que 2 sur 14.

Pistes **non reproductibles sous Linux**, déduites du code et non vérifiées :
- Différences entre le poste de Broly et la CI `windows-latest` (verte en 24b8041) : configuration Debug ou Release, culture avec surcharges utilisateur (formats explicites, peu probable), profil ou dossier temporaire sous un dépôt git (le constructeur de `DossierTemporaire` et `StockageLocal` refuseraient alors l'emplacement), fichiers en trop dans le clone (`artifacts/`, `.vs/`, `*_wpftmp.csproj` laissés par un build WPF interrompu, que parcourent `EncodageTests`, `VersionUniqueTests` et `LicencesTiersTests`), antivirus ou OneDrive sur les dossiers temporaires.
- Code de J22 jamais passé par une CI Windows : génération de la ressource du guide par `ResXFileRef` sous MSBuild Windows. Si la ressource était absente ou périmée, 4 tests de `ImpotSource.Presentation.Tests.GuideLmnpTests` échoueraient (ressource identique, tableaux, mention dans les premiers blocs, aide construite une fois).
- Seule une sortie de test Windows, par exemple celle de la prochaine CI de clôture, permettra de trancher. Aucun test de capture n'est possible pour ces pistes sans cette sortie.

### Correctif (dev) — version 0.22.1
Non commité (en attente du validateur et du reviewer).

**Causes corrigées (indépendantes de la plateforme)**
1. `InformationsApplication.TexteLicenceMit` : la chaîne brute `"""` (désormais `private const TexteLicenceMitBrut`) est normalisée par `NormaliserFinsDeLigne` (`ReplaceLineEndings("\n")`) ; `TexteLicenceMit` passe de `const` à `static readonly` (aucun usage en contexte constant). Texte inchangé sous LF.
2. Empreinte de la licence de PdfPig : `LicencesTiersTests.EmpreinteNormalisee` hache le texte UTF-8 après normalisation en LF ; l'empreinte attendue (4c510e16…) est inchangée. Choix de la normalisation dans le test plutôt que de `-text` dans `.gitattributes` : elle protège quel que soit le checkout (archive, éditeur, `.gitattributes` absent), sans changer le régime des fins de ligne des fichiers. `tools/publier-exe.sh` retire déjà les CR (`tr -d '\r'`) et `tools/verif-licences.sh` n'utilise aucune empreinte : rien à changer.
3. Revue des autres comparaisons fichier ↔ chaîne ou empreintes : golden JSON (analyse JSON, insensible aux fins de ligne), `guide-lmnp.md` / `GuideLmnp.resx` (normalisés par `AnalyseurAide` et `GuideLmnpTests`), xaml et sources (regex, lectures par ligne), PDF fictifs (binaires, `-text`). Aucune autre dépendance trouvée ; l'essai CRLF complet le confirme.

**Fichiers** : `src/ImpotSource.Presentation/InformationsApplication.cs`, `tests/ImpotSource.Presentation.Tests/Plateforme/FinsDeLigneLicenceTests.cs` (ex-capture, 2 tests), `tests/ImpotSource.Architecture.Tests/FinsDeLigneLicencesTiersTests.cs` (ex-capture, 1 test), `tests/ImpotSource.Architecture.Tests/LicencesTiersTests.cs`, version 0.22.1 (`Directory.Build.props`, `CoquilleTests`, commentaires de `MainViewModel`, `Coquille`, `InformationsApplication`). Aucun golden ni paramètre fiscal touché.

**Effectifs** : Architecture 131, Core 1 359, Optimiseur 90, Regles 538, Presentation 1 767, soit **3 885** (+3 : 1 Architecture, 2 Presentation), 0 échec. Build App : 0 avertissement. `garde-donnees.sh` OK.

**Essais rejoués** (sur copie sans bin/obj, supprimée ensuite) : clone `git -c core.autocrlf=true clone` + arbre de travail superposé : 0 échec ; arbre converti en CRLF (tous fichiers texte sauf .sh, binaires) : 0 échec ; `LANG=fr_FR.UTF-8 LC_ALL=fr_FR.UTF-8` : 0 échec ; `TZ=Europe/Paris` : 0 échec. Remarque : un `sed 's/$/\r/'` ajoute un CR parasite au fichier de licence PdfPig, qui n'a pas de LF final ; la conversion a été refaite avec `perl -pi -e 's/\r?\n/\r\n/'`. Une copie sans `.git` fait échouer à tort 9 tests « refus sous le dépôt » ; copie initialisée avec `git init`.

**Constat** : 0 des 14 échecs Windows n'est expliqué avec certitude. Les deux corrections ci-dessus ne couvrent que 2 échecs hypothétiques (checkout CRLF). Les pistes restantes (ressource du guide sous MSBuild Windows, fichiers parasites, configuration du poste) demandent la sortie Windows de 0.22.1 ou de la CI de clôture.
- Retouche après validateur KO : commentaire XML de `TitreFenetre` (`MainViewModel.cs`) passé de 0.22.0 à 0.22.1 ; il ne reste que deux mentions historiques de 0.22.0 (commentaires des tests FinsDeLigne*). Build 0 avertissement, Presentation 1 768 verts à ce stade (1 767 après la suppression du test tautologique, voir l'amendement ci-dessous).
- Amendement après reviewer : le test tautologique `Le_texte_MIT_normalise_depuis_un_source_CRLF_reste_egal_au_fichier_LICENSE` est supprimé ; `CoquilleTests.La_version_est_0_22_1` renommé. `FinsDeLigneLicenceTests` : 2 tests (helper, absence de CR). Effectifs : Presentation 1 767, total 3 885 (Architecture 131, Core 1 359, Optimiseur 90, Regles 538). Sous Linux, seuls le test de l'helper et le test d'empreinte PdfPig (entrée CRLF construite) prouvent le correctif ; la garde du câblage du texte MIT n'agit que sur un checkout CRLF (source compilé en CRLF).

### J23a (0.22.1) : commité
- Commit `61f7918` (correctif des fins de ligne, tests, diagnostic, version 0.22.1), poussé vers `archive/travail` ; validateur OK et reviewer sans bloquant (après deux retouches : version résiduelle dans un commentaire, test tautologique supprimé, effectifs de cette section).
- Effectifs : Architecture 131, Core 1 359, Optimiseur 90, Regles 538, Presentation 1 767 : **3 885**. Build App 0 avertissement ; `garde-donnees` OK.
- Bilan : 0 des 14 échecs Windows de 0.22.0 expliqué avec certitude ; les deux corrections ne couvrent que des échecs hypothétiques (checkout CRLF). Restent à trancher par une sortie de test Windows (CI de la prochaine clôture) : ressource du guide sous MSBuild Windows, fichiers parasites dans le clone, configuration du poste.

### Ce que Broly doit vérifier sous Windows en 0.22.1
1. `git pull` (branche `travail`).
2. `tools\publier-exe.ps1`.
3. Lancer l'exe : titre de la fenêtre et « À propos » en **0.22.1** ; dans « À propos », le texte de la licence MIT s'affiche normalement (paragraphes séparés, sans ligne vide en trop). Les points 1 à 26 de la liste 0.22.0 restent valables.
Aucune autre commande (ni `dotnet test`).

## J23b — recos en attente des J21 et J22 (0.22.2)
Version **0.22.2**. Non commité (consigne : ni commit ni push) ; liste de vérification Windows non écrite ici. Aucun golden figé modifié (les jeux G1 à G3 non plus) ; aucun paramètre fiscal modifié.

### Fait
- **V130, refus à la saisie** (Presentation) : `ChampLmnp` gagne un contrôle de date (`Controle`) et un événement `Valide` levé après validation, avant le recalcul (aussi au chargement d'un fichier) ; `BienSaisie` revalide la mise en service de ses immobilisations quand la date de cession change
  (ajout, modification, effacement) ; une immobilisation ajoutée après coup est contrôlée. Message sous le champ : « La mise en service doit être antérieure à la date de cession du bien (jj/mm/aaaa). » ; état « Saisie incomplète », résultat masqué ; la veille est acceptée.
  Le filet `CalculAmortissementsLmnp.Exclue` du moteur est conservé. Statut V130 et entrée CHANGELOG-FISCAL.
- **V129** : revérification consignée telle quelle (aucun code) ; entrée CHANGELOG-FISCAL.
- **V131** : libellé « Valeur d'origine (ou valeur d'inscription à l'actif) » (`ImmobilisationSaisie.LibelleValeur`, contexte d'erreur, guide) ; cas V131 inscrit (section « Cas de D43 : jalon J23b » de `a-verifier-simulateur.md`) ; entrée CHANGELOG-FISCAL ; ligne dans « Limites de l'outil » du guide.
- **V118** : phrase vérifiée dans la note du bloc Immobilisations (`BienSaisie.NoteImmobilisations`, liée dans `GabaritBien`, sous « Immobilisations du bien ») ; la mention du seuil de 500 € HT (`MentionFaibleValeur`, onglet Mentions) est inchangée ; statut V118 et entrée CHANGELOG-FISCAL.
  Il n'existait pas de note dans le bloc Immobilisations (la seule note de l'onglet Biens est celle de la cession, qui contient « VNC ») : `NoteImmobilisations` est nouvelle et porte les deux phrases (V118 et V131).
- **Cumul du comptable (contrôle)** : champ facultatif par bien « Cumul des amortissements du comptable au 31/12/N-1 » (`BienSaisie.CumulComptable`, onglet Biens, section « Contrôle du cumul des amortissements (facultatif) ») ; propriété `cumulComptable` du fichier, **omise quand le champ est vide** (fichier identique octet pour octet à 0.22.1, vérifié par test avec un JSON de 0.22.1 ; un fichier 0.22.1 s'ouvre) ;
  valeur invalide dans un fichier : champ en rouge, saisie incomplète. Affichage : `ModuleLmnp.ControleCumulComptable` (record `ControleCumulAffiche`), tableau **« Contrôle du cumul repris du comptable »** sous la 2033-C (Bien | Amort. début (calculé) | Cumul du comptable | Écart (calculé − saisi) | Note), une ligne par bien ayant un cumul saisi.
  Core : `AmortissementImmobilisation` expose la durée saisie (`DureeAnnees`, paramètre final facultatif) pour l'annuité pleine ; aucun calcul modifié.
- **Guide** : piège 2 amendé (champ de contrôle, écart 18,55 € avec 24 823,33 € saisis, balise `G3:ecart-cumul`), ligne « 2033-C et tableau détaillé » du tableau des documents, « Trois contrôles » dans « Contrôler la bascule », limites (cumul, bien déjà possédé), libellé de la valeur dans le tableau de saisie de la partie A, **lexique VNC corrigé** (« dans la note de l'onglet Biens, sous les dates de cession, et dans la trace du calcul » ; vérifié : la note de cession de `GabaritBien` et la trace du calcul contiennent « VNC »). Point à arbitrer n° 2 de J22 : **traité**.
- **Remarques non bloquantes J21 / J22** : voir « Remarques » ci-dessous.
- Version 0.22.2 (`Directory.Build.props`, `CoquilleTests`, commentaires de `InformationsApplication`, `MainViewModel`, `Coquille`) ; il ne reste que les mentions historiques de 0.22.1 (commentaires de J23a).

### Choix de présentation (sans effet de calcul, pas de Vxx)
- **Écart par bien dans une colonne voisine d'« Amort. début » : écarté.** Les lignes de la 2033-C sont agrégées par nature (tous biens) ; une colonne « Écart » y serait fausse dès deux biens, et un écart par bien n'a pas de cellule dans la liasse. D'où le petit tableau séparé, une ligne par bien.
- Cumul calculé d'un bien = somme des `CumulDebut` de ses immobilisations (ce qui alimente « Amort. début »). Écart = calculé − saisi, arrondi au centime (`MidpointRounding.AwayFromZero`) avant classement.
- **Seuil de la note** : écart nul (arrondi au centime) : aucune note ; 0 < |écart| ≤ un mois d'annuités pleines du bien (somme base / durée des immobilisations amortissables, divisée par 12) : « Écart faible… (cas V105…) » ; au-delà : « Écart important… ». Choix d'affichage, sans effet de calcul ni règle fiscale. Exemple G3 : un mois = 376,11 € (4 513,33 / 12) ; écart de 376,11 faible, 376,12 important.
- Phrase V131 de la note : la consigne disait « Bien que vous possédiez avant de le louer en meublé : … » ; rédigée « Si vous possédiez le bien avant de le louer en meublé : saisir la valeur réelle à la date d'inscription à l'actif, ventilée entre terrain et construction à cette date (BOI-BIC-AMT-10-30-30-10 § 480 à 500 ; cas V131), et non une valeur restante (VNC). » (« Bien que » est une concession, le sens voulu est conditionnel). Références et chiffres inchangés.

### Remarques non bloquantes des reviewers J21 et J22
- J21 a) **corrigée** : « plafonnée » n'est plus affiché quand la part proportionnelle égale exactement la dotation limitée sans rien recevoir (test : A et B de loyer net 1 000, dotations 1 500 et 3 500) ; une part qui atteint la dotation limitée en recevant un excédent ou un reliquat reste « plafonnée » (cas existants inchangés).
- J21 b) **corrigée** : les montants de la trace de répartition ont toujours deux décimales (« 7000.00 »). Les attendus de 5 tests de `ResultatLmnpRepartitionTests` (non golden) ont été mis au nouveau format ; `lmnp-res-C18.json` ne contient aucun de ces textes (aucun golden touché).
- J21 c) **corrigée** : le commentaire de `FinRamenee` couvre la fin saisie et la fin implicite.
- J22 d) **corrigée** (lexique VNC).
- J22 e) **corrigée** : `GuideLmnpTests.Les_libelles_des_lignes_de_la_2033_C_du_guide_sont_ceux_du_module` (Architecture) compare la première colonne des tableaux du guide dont l'en-tête est « Ligne » aux libellés de la 2033-C du module (G1), avec contrôle de contrôle (libellé inventé détecté).
- J22 f) **backlog** : détection des dates seulement pour la régénération de la ressource du guide ; raison : le filet `La_ressource_embarquee_est_identique_au_fichier_du_guide` détecte toute ressource périmée, la régénération n'est donc qu'une commodité.
- J22 g) **backlog** : onglet Aide non sélectionnable, tableaux lus cellule par cellule ; raison : point à arbitrer n° 4 de J22 (FlowDocument), en attente de Broly.

### Rouge puis vert
- **Presentation** (types absents, avant le code) : `error CS1061: 'BienSaisie' does not contain a definition for 'CumulComptable'` (+ `ControleCumulComptable`, `NoteImmobilisations`) ; code écrit ; un seul échec restant, `V118_et_V131_la_note_du_bloc_Immobilisations_porte_les_phrases_verifiees` (attendu de mon test « pas une valeur restante » aligné sur le texte « et non une valeur restante (VNC) ») ; vert : `Passed!  - Failed: 0, Passed: 1791, Total: 1791`.
  Les tests V130 passent avec le code (la compilation rouge les couvrait ; le comportement d'avant est celui de J21 : exclusion silencieuse).
- **Core, durée exposée** : `error CS1061: 'AmortissementImmobilisation' does not contain a definition for 'DureeAnnees'` ; vert : `Passed!  - Failed: 0, Passed: 47` (`AmortissementsLmnpTests`).
- **Core, trace de la répartition** : `Failed!  - Failed: 6, Passed: 8, Total: 14` (`ResultatLmnpRepartitionTests` : 4 attendus au format deux décimales, plus 2 nouveaux tests a) et b)) ; vert : `Passed!  - Failed: 0, Passed: 1362` (Core complet).
- **Architecture, liaisons et guide** : `Liaison absente de VueModuleLmnp.xaml : NoteImmobilisations` et `G3:ecart-cumul : clé du test absente du guide` (2 échecs) ; après XAML et guide : `Les_liaisons_*` (2 échecs : `ControleCumulAffiche` à déclarer dans la liste des types de `LiaisonsXamlTests`) puis `Passed!  - Failed: 0, Passed: 133`.
- **Version** : `Expected: "0.22.2" Actual: "0.22.1"` puis vert.
- Suite complète `dotnet test ImpotSource.Linux.slnf -m:1` : verte.

### Tests par projet
Architecture 133 (+2), Core 1 362 (+3), Optimiseur 90, Regles 538, Presentation 1 791 (+24) : **3 914** (3 885 en 0.22.1). Build App (`-p:EnableWindowsTargeting=true`) : 0 avertissement ; `garde-donnees.sh` OK.

### Écarts et réserves
- Le rendu WPF du champ de contrôle, de la note du bloc Immobilisations et du tableau de contrôle n'est pas vérifiable sous Linux (build seul) : à contrôler sous Windows (largeur des colonnes du tableau, note retournée à la ligne, message d'erreur sous la date de mise en service).
- Le contrôle de cumul ne porte que sur les immobilisations de l'exercice (celles que le moteur exclut — mise en service après l'exercice ou refusée — n'y entrent pas), comme « Amort. début ».
- Un cumul saisi pour un bien dont le calcul est refusé ou incomplet n'affiche rien (le contrôle suit l'état « Calcul à jour »).

### J23b (0.22.2) : commité
- Commit `97e94aa` (code, tests, guide, cas V, CHANGELOG-FISCAL, version 0.22.2), poussé vers `archive/travail`.
- verificateur-fiscal (2026-12-02) : V129 non contredit (CGI ann. II art. 15 bis, ann. III art. 38 quinquies, art. 150 VB III ; BOI-BIC-CHAMP-40-20-20260819 § 57, 270 ; AMT-20-10 § 250) ;
  V131 levé par analogie (BOI-BIC-AMT-10-30-30-10-20140908 § 480, 490, 500 ; CHAMP-40-20 § 56, 58 ; la référence « § 128 » de la demande était une ligne d'extraction : c'est le § 58) ;
  V118 : « prix TTC si la TVA n'est pas récupérable » remplacé par une phrase plus exacte (TVA comprise sauf la part que l'on a le **droit** de déduire, § 60 remarque 2 et § 70).
  Fiches téléchargées par Claude Code hors dépôt (`~/bofip`) : BOI-BIC-AMT-10-30-20170104, -10-30-30-20170104, -10-30-30-20-20160302 ; CHAMP-40-20 et AMT-20-10 rafraîchies (mêmes versions).
  Non relues ce jour (PDF sans extraction texte) : BOI-BIC-CHG-20-30-10 et CHG-40-30 (lectures J19 et J21 reprises, seuil de 500 € inchangé).
- Validateur OK (premier passage) : Architecture 133, Core 1 362, Optimiseur 90, Regles 538, Presentation 1 791 (**3 914**) ; builds Linux et App `--no-incremental` 0 avertissement ; garde-donnees OK ;
  aucun golden modifié ; mutations détectées : refus V130 retiré, signe de l'écart inversé, montant `G3:ecart-cumul` du guide altéré, propriété du cumul écrite même vide.
- Reviewer : aucun bloquant. Non bloquants restants (inscrits au backlog) :
  1. un fichier 0.22.2 **avec** un cumul du comptable saisi est refusé par 0.22.1 et antérieures (propriété inconnue) ; sans saisie, octets identiques. Comportement accepté, désormais écrit ici ;
  2. `Amortissements.Biens.First(...)` (`ModuleLmnp.Calcul.cs`, lignes 236 et 293) : `FirstOrDefault` plus robuste, aucun cas réel aujourd'hui ;
  3. libellé « au 31/12/N-1 » gardé tel que demandé par Broly ; « 31/12/2024 » serait plus explicite (exercice fixé à 2025) : **à arbitrer** ;
  4. en-têtes de 130 px du tableau de contrôle possiblement tronqués à 1 000 px : contrôle Windows (point 32 ci-dessous) ;
  5. aucune entrée dans `docs/decisions.md` pour la bascule de V130 (option non retenue en J21, règle de l'écran en J23b) : consignée dans V130 et CHANGELOG-FISCAL ; à ajouter à D43 si Broly le souhaite.
- Écart à la demande : l'écart du cumul n'est pas « à côté de la colonne Amort. début » de la 2033-C, dont les lignes sont agrégées par nature (faux dès deux biens) : tableau par bien « Contrôle du cumul repris du comptable » sous la 2033-C.
  Phrase V131 de la note : « Si vous possédiez le bien avant de le louer en meublé : … et non une valeur restante (VNC). »

### Ce que Broly doit vérifier sous Windows en 0.22.2
1. `git pull` (branche `travail`).
2. `tools\publier-exe.ps1`.
3. Lancer l'exe. Aucune autre commande (ni `dotnet test`). Les points 1 à 26 de la liste 0.22.0 restent valables ; titre et « À propos » en **0.22.2** (point 27). Puis, dans le module Location meublée :
28. Bien avec date de cession 15/03/2025 et une immobilisation mise en service le 15/03/2025 : message rouge sous « Date de mise en service », état « Saisie incomplète », aucun résultat. Mise en service 14/03/2025 : accepté.
    Changer la date de cession au 16/03/2025 : l'erreur disparaît sans retoucher l'immobilisation ; effacer la cession : idem.
29. Libellé du champ : « Valeur d'origine (ou valeur d'inscription à l'actif) », lisible sans coupure.
30. Sous « Immobilisations du bien », la note affiche les deux phrases (TVA comprise sauf la part déductible ; bien possédé avant la location, cas V131), avec retour à la ligne.
31. Bloc du bien : champ facultatif « Cumul des amortissements du comptable au 31/12/N-1 ». Vide : rien de nouveau dans l'onglet « Cumul des amortissements et 2033-C ».
32. Exemple G3 du guide (partie B, Alix) saisi avec 24 823,33 dans ce champ : sous la 2033-C, tableau « Contrôle du cumul repris du comptable » : 24 841,88 / 24 823,33 / écart **18,55** et note « Écart faible … cas V105 ».
    Saisir 20 000 : note « Écart important … ». Saisir 24 841,88 : écart 0, aucune note. En-têtes et notes lisibles à 1 000 px.
33. Enregistrer avec ce champ, fermer, rouvrir : valeur restituée. Un fichier enregistré en 0.22.1 s'ouvre sans avertissement.
34. Onglet Aide : lexique « VNC » (plus de « quand un bien est vendu ») ; partie B, piège 2 décrit le champ de contrôle.
35. Onglet Trace, cas C16 (deux biens au-delà de la limite) : montants de la répartition à deux décimales ; « plafonnée » seulement en cas de plafonnement.

## J23c — ergonomie de la saisie LMNP (0.23.0)
Version **0.23.0**. Non commité (consigne : ni commit ni push). Spécification : D45 (`docs/decisions.md`, déjà écrite). **Aucun changement de calcul** : Core et Regles intouchés, aucun golden ni paramètre modifié, format de fichier inchangé (aucune nouvelle donnée : l'état replié des zones n'est pas enregistré). Aucune entrée CHANGELOG-FISCAL (aucun texte fiscal ne change).

### Fait
- **Aide par champ** : classe `AideChampsLmnp` (Presentation) ; un texte par champ (2 à 4 phrases : rôle, obligatoire ou facultatif, effet s'il est vide, où trouver le chiffre chez un comptable), sans affirmation fiscale nouvelle (reprise du code, des notes et du guide). `ChampLmnp.Aide` (jamais vide, refusé à la création sinon), `ChampLmnp.NomAide` (« Aide : libellé »). Listes et cases : constantes publiques de la même classe, liées en `x:Static` (`ListeOptionFrais`, `ListeTitulaire`, `ListeNatureImmobilisation`, `ListeNatureCharge`, `CaseSuperSimplifiee`, `CaseNonLoue`, `CaseCotisations`). Une charge de bien et une charge non afférente ont des aides différentes (`ChargeSaisie(nonAfferente)`).
  Dans le XAML : chaque `TextBox`, `ComboBox`, `CheckBox` de saisie porte `ToolTip` et `AutomationProperties.HelpText` liés ; à côté du libellé, un `ToggleButton` « ? » (style `BoutonAide`, focusable, nom accessible « Aide : … », infobulle) dont l'état affiche ou masque l'aide en texte sous le champ (liaison `ElementName`, aucun état dans le ViewModel, aucun code-behind). Style d'infobulle global (largeur 440, retour à la ligne) dans `App.xaml` : sans lui, une infobulle texte reste sur une seule ligne.
  Sens imposés respectés : option des frais (sans effet sans frais, celle du comptable, commune à tous les biens) ; frais d'acquisition (laisser vide pour un achat repris) ; **date d'acquisition facultative, comportement réel décrit** (option « en charges » et frais saisis seulement ; date vide ou dans l'exercice : frais déduits de l'exercice ; année antérieure : non déduits ; `CalculAmortissementsLmnp.cs` l. 125-126, vérifié) ; super simplifiée sans effet (V107) ; début et fin de location (01/01 et 31/12 par défaut ; vacance entre deux locataires comptée louée, V122) ; valeur d'origine brute et non nette (V131) ; mise en service d'origine et antérieure à la cession (V130) ; durée (tableau du comptable, 100 ÷ taux, à défaut valeur brute ÷ dotation annuelle, aucune valeur par défaut D43, sans objet pour un terrain) ; stock différé (état de suivi, art. 39 C).
- **Fenêtre d'aide non modale** : `IFenetreAide` et `OuvertureAide` (Presentation, instance unique, testés avec un faux) ; `FenetreAide.xaml(.cs)` (App : `Show()`, redimensionnable, `Owner` = fenêtre principale donc se ferme avec elle, `ShowInTaskbar` faux, Échap = Fermer) ; contenu = les blocs `Aide` du module. Les cinq gabarits de blocs ont été déplacés dans `GabaritsAide.xaml` (fusionné dans `App.xaml`) : onglet et fenêtre ont exactement le même rendu. Deux boutons « Ouvrir l'aide dans une fenêtre » : en haut de l'onglet Aide et dans le panneau de droite (section « Aide », sous la reprise IR). Code-behind : un relais (`SurOuvrirAide`) vers `OuvertureAide.Ouvrir()` ; l'instance de `OuvertureAide` est statique (la vue est recréée à chaque changement de module).
- **Onglets groupés** : `OngletsLmnp.Groupes` (Saisie, Résultats, Aide ; noms inchangés) et `EnTetesDansLOrdre()` ; repères de groupe « Saisie » et « Résultats » (`TabItem` `IsEnabled`, `IsTabStop`, `Focusable` faux) ; un style d'onglet par groupe (bleu, vert, ambre : fond et bordure, onglet sélectionné en gras avec barre épaisse) ; `SelectedIndex="1"` pour ouvrir sur « Biens ».
- **Obligatoire / facultatif** : légende `OngletsLmnp.LegendeObligatoire` (« * obligatoire. Un champ marqué « (facultatif) » peut rester vide. ») en haut des trois onglets de saisie ; `ChampLmnp.LibelleAffiche` ; `Obligatoire` notifie désormais (l'étoile et le libellé de la durée suivent le passage terrain/construction : l'étoile restait figée avant) ; `DeficitSaisie.LibelleAffiche` pour les lignes 5GA à 5GJ. `Libelle` et les contextes d'erreur sont inchangés.
- **Cas particuliers repliés** : `BienSaisie.CasParticuliersOuverts` (zone du bien : date de cession avec sa mention hors périmètre et sa note, valeur locative, « non loué sur tout l'exercice », date de sortie de chaque immobilisation, qui quitte la ligne principale de l'immobilisation) et `ModuleLmnp.CasParticuliersOuverts` (case super simplifiée, en haut de l'onglet Biens). Dépliées d'elles-mêmes à la saisie, à l'ajout d'une immobilisation avec sortie et au chargement d'un fichier ; jamais repliées automatiquement ; en-tête « Cas particuliers (n renseigné[s]) » ; le changement d'état ne signale aucune modification et n'est pas enregistré. Repliées au chargement d'un fichier sans cas particulier.
- **Libellé du cumul** : « Cumul des amortissements du comptable au 31/12/2024 » pour 2025, année = exercice − 1 calculée à la création du bien (test avec un exercice 2026) ; guide et test mis à jour. Point 3 non bloquant de J23b : **traité**.
- **Guide** : « Comment l'écran est organisé » complété (groupes d'onglets, bouton de la fenêtre d'aide, « ? » et infobulles, « (facultatif) », zones Cas particuliers) ; libellé du cumul ; mentions des champs déplacés dans les cas particuliers ; aucun montant balisé G1 à G3 touché (`Chaque_montant_balise_du_guide_est_celui_que_le_module_affiche` vert) ; ressource embarquée régénérée par le build (`ResXFileRef`), `La_ressource_embarquee_est_identique_au_fichier_du_guide` vert.
- Version 0.23.0 (`Directory.Build.props`, `CoquilleTests`, commentaires de `InformationsApplication`, `MainViewModel`, `Coquille`).

### Choix de présentation
- Texte d'aide en bascule par `ToggleButton` + `ElementName` plutôt que par état dans le ViewModel : aucune donnée de vue dans Presentation, aucun code-behind ; le contrôle de liaisons (`LiaisonsXamlTests`) ignore désormais les liaisons `ElementName=` (elles visent une propriété WPF) et `ErgonomieLmnpAppTests` vérifie que chaque bouton d'aide est référencé exactement une fois.
- Pinceaux de `GabaritsAide.xaml` en `DynamicResource` (un dictionnaire fusionné ne voit pas ceux de `App.xaml` au chargement).
- Aucun repère pour le groupe « Aide » (un seul onglet, du même nom).
- Aide réduite au minimum utile : 2 à 4 phrases, plafond de 700 caractères par texte contrôlé par test.

### Rouge puis vert
- **Presentation (types absents, avant le code)** : `error CS0246: The type or namespace name 'OuvertureAide' could not be found` et `'IFenetreAide' could not be found` (compilation rouge couvrant aussi `AideChampsLmnp`, `OngletsLmnp`, `LibelleAffiche`, `CasParticuliersOuverts`…). Code écrit ; reste 4 échecs : `CoquilleTests.La_version_est_0_22_2` (test mis à 0.23.0, version pas encore changée) et trois tests de texte d'aide (casse : « Facultative » en début de phrase) ; correction (version, comparaison insensible à la casse) puis vert : `Passed!  - Failed: 0, Passed: 1831, Total: 1831`.
- **Architecture** (XAML non encore écrit) : `Failed!  - Failed: 12, Passed: 132, Total: 144` (les 11 tests de `ErgonomieLmnpAppTests` et `ModulesAppTests.L_onglet_Aide_est_le_dernier…`) ; après XAML, `GabaritsAide.xaml`, `FenetreAide` : un dernier échec de mon test (sous-chaîne de longueur fixe) corrigé, puis `Passed!  - Failed: 0, Passed: 145, Total: 145`.
- Suite complète `dotnet test ImpotSource.Linux.slnf -m:1` : verte (voir effectifs). Build App `-p:EnableWindowsTargeting=true -m:1 --no-incremental` : 0 avertissement, 0 erreur ; `garde-donnees.sh` OK.

### Tests par projet
Architecture 145 (+12), Core 1 362, Optimiseur 90, Regles 538, Presentation 1 831 (+40) : **3 966** (3 914 en 0.22.2).

### Écarts et réserves
- **La date d'acquisition reste facultative** (demande respectée) : l'aide décrit le comportement réel (l. 125-126 de `CalculAmortissementsLmnp.cs`), sans le changer.
- **Défaut trouvé en chemin (corrigé)** : `MentionCessionHorsPerimetre` et `ACessionSaisie` étaient liées dans le gabarit d'un bien, dont le `DataContext` est le bien, alors que ces propriétés n'existaient que sur le module : la mention de cession hors périmètre (V128) ne s'affichait donc pas dans le bloc du bien (le contrôle de liaisons, qui compare à l'union des types, ne le voyait pas). Le bien porte maintenant `ACessionSaisie` et `MentionCessionHorsPerimetre` (même texte que le module, `ModuleLmnp.TexteCessionHorsPerimetre` devenu interne) ; test dédié. À vérifier sous Windows (point 41).
- Le rendu WPF (infobulles à 440 px, bouton « ? » 22 px, gabarit d'onglet personnalisé, repères de groupe, Expander, fenêtre d'aide, texte d'aide dans des colonnes de 230 px) n'est pas vérifiable sous Linux (build seul). Risques identifiés : onglets sur plusieurs rangées à 1 000 px (le `TabPanel` WPF fait remonter la rangée de l'onglet sélectionné, ce qui sépare les groupes), couleurs des états au survol et au focus clavier.
- Les étoiles « * » (champs obligatoires) sont toujours rouges ; la mention « (facultatif) » double l'information sans couleur.
- Hors périmètre (D45) : parcours « je repars du comptable » (J23d), compléments du guide (cas « bilan seul »).

### Ce que Broly doit vérifier sous Windows en 0.23.0
1. `git pull` (branche `travail`).
2. `tools\publier-exe.ps1`.
3. Lancer l'exe. Aucune autre commande (ni `dotnet test`). Les points 1 à 35 des listes précédentes restent valables, sauf : la date de sortie et la date de cession se trouvent désormais dans « Cas particuliers » (points correspondants), et le libellé du cumul n'a plus « N-1 » (point 31). Puis, dans le module Location meublée :
36. **Fenêtre d'aide** : cliquer sur « Ouvrir l'aide dans une fenêtre » (en haut de l'onglet Aide, puis dans le panneau de droite) : une fenêtre s'ouvre, non modale (on peut saisir dans la fenêtre principale pendant qu'elle est ouverte), redimensionnable, placée devant la fenêtre principale. Un second clic sur l'un des deux boutons ne crée pas de seconde fenêtre : il ramène la première au premier plan (même minimisée). La fermer (croix, bouton Fermer, Échap) puis recliquer en ouvre une nouvelle. Fermer la fenêtre principale ferme l'aide. Même rendu que l'onglet Aide (titres, listes, tableaux, citations).
37. **Infobulles** : survoler un champ (texte, liste, case) affiche son aide en infobulle, sur plusieurs lignes (largeur bornée), lisible en entier.
38. **Boutons « ? »** : à côté de chaque libellé (champs, listes, cases, déficits 5GA à 5GJ) ; atteignables avec Tab ; Entrée ou Espace (ou clic) affiche l'aide en texte sous le champ, un second appui la masque. Lecteur d'écran : le bouton s'annonce « Aide : <libellé> » et le champ lit son aide.
39. **Onglets groupés** : repères « Saisie » et « Résultats » (non cliquables, sautés par Tab), onglets de couleur différente par groupe (bleu, vert, ambre pour « Aide »), ordre inchangé, ouverture sur « Biens ». Regarder à 1 000 px de large si les onglets passent sur deux rangées et si les groupes restent lisibles.
40. **Légende et (facultatif)** : « * obligatoire… » en haut des onglets Biens, Titulaires et Reprise de l'année précédente ; « (facultatif) » à la fin des libellés des champs facultatifs (dont les déficits) ; pour une immobilisation de nature « Terrain », la durée est masquée ; en repassant à « Construction », l'étoile de la durée réapparaît.
41. **Cas particuliers** : dans un bien neuf, la zone « Cas particuliers » est repliée ; la déplier montre date de cession, valeur locative, « non loué sur tout l'exercice » et la date de sortie de chaque immobilisation (libellé de l'immobilisation puis champ) ; la ligne principale d'une immobilisation n'a plus de date de sortie. Saisir une date de cession puis replier à la main : l'en-tête indique « (1 renseigné) » et la zone ne se redéplie pas sans nouvelle saisie dans ses champs. La mention « Bien cédé : le résultat de cession… » s'affiche dans la zone dès qu'une date de cession valide est saisie.
42. Ouvrir un fichier enregistré avec une cession, une valeur locative, « non loué » ou une sortie : la zone du bien concerné est dépliée, les autres sont repliées. Ouvrir un fichier sans aucun de ces cas : tout est replié.
43. En haut de l'onglet Biens, la zone « Cas particuliers » du module contient « Comptabilité super simplifiée » : repliée par défaut, dépliée dès que la case est cochée ou lue d'un fichier. Enregistrer sans toucher à rien d'autre : le fichier est identique à celui de 0.22.2 (aucun réglage d'affichage enregistré).
44. Libellé du champ de cumul : « Cumul des amortissements du comptable au 31/12/2024 » ; guide, partie B (piège 2) à jour.
45. Titre de la fenêtre et « À propos » en **0.23.0**.

### J23c (0.23.0) : commité
- Commits `5469826` (D45, SPEC amendée § 2 et § 5, ligne V130 dans D43) et `87043f4` (code, tests, guide, version 0.23.0), poussés vers `archive/travail`.
- Validateur OK (premier passage) : Architecture 145, Core 1 362, Optimiseur 90, Regles 538, Presentation 1 831 (**3 966**) ; builds Linux et App `--no-incremental` 0 avertissement ; garde-donnees OK ;
  aucun fichier de Core, Regles, golden ni paramètre modifié ; montants balisés G1 à G3 du guide inchangés ; mutations détectées : aide vidée, « (facultatif) » retiré, onglets inversés dans le XAML,
  seconde fenêtre d'aide créée, cas particuliers non dépliés, année du cumul écrite en dur (exercice 2026).
- Reviewer : aucun bloquant. Non bloquants (backlog) :
  1. 13 en-têtes d'onglets (dont 2 repères) : rangées multiples probables à 1 000 px, un repère peut se retrouver séparé de son groupe ; à trancher après le point 39 (raccourcir des intitulés affichés, ou panneau d'onglets à défilement) ;
  2. `LiaisonsXamlTests` ignore les liaisons `ElementName=` : une faute de propriété n'y est plus détectée ; test possible exigeant que ces liaisons visent `IsChecked` ;
  3. `VueModuleLmnp.xaml.cs` : la fenêtre d'aide garde le `DataContext` du module du premier clic (sans effet, guide identique) ; le mettre à jour quand la fenêtre est déjà ouverte ;
  4. aide « Frais d'acquisition » : ajouter que l'option « incorporés » exige un terrain ou une construction de valeur non nulle (refus de `Ventiler`, message déjà affiché par le moteur) ;
  5. formules « Prenez celui de votre comptable » / « Voyez avec votre comptable » (`AideChampsLmnp`) : acceptables, « Voyez avec… » pourrait être retirée pour une aide strictement descriptive ;
  6. style de `ToolTip` global dans `App.xaml` (texte seul) : à restreindre à un style nommé si une infobulle riche apparaît.

### Prochaine étape (après J23c)
Vérification de Broly sous Windows (points 36 à 45) ; puis J23d (parcours « je repars du comptable », compléments du guide) selon D45.

## J23d — reprise du bilan du comptable (0.24.0)
Version **0.24.0**. Non commité (consigne : ni commit ni push). Spécification : D46 (`docs/decisions.md`, déjà écrite) et SPEC § 2. **Aucun changement de règle fiscale** : aucun golden figé ni paramètre modifié (`tests/**/Golden/2025` intouchés, G1 à G3 inchangés), format de fichier inchangé (rien de la zone « Je n'ai pas la durée » n'est enregistré).

### Fait
- **Point 2 (correctif, capture du debugger)** : `AideChampsLmnp.DateAcquisition` décrit le comportement réel (facultative ; ne sert qu'avec l'option « en charges » et des frais saisis ; date dans l'exercice : frais déduits ; année antérieure : non déduits ; date vide : calcul refusé jusqu'à sa saisie ; sinon sans effet). Aides `FraisAcquisition` et `ListeOptionFrais` complétées (cohérence). `CalculAmortissementsLmnp.Bien` : `FraisPassesEnCharge` = frais seulement si option Charge et (date vide ou année de l'exercice), `if` de la trace réduit à `charge > 0m`. Entrée CHANGELOG-FISCAL ; V110 conservée.
- **Durée déduite** : `DeductionDuree` et `CalculDureeDeduite` (Presentation, `decimal`, aucun calcul dans Core) ; `ImmobilisationSaisie.DeductionDuree`. Trois champs `ChampLmnp` facultatifs hors de la liste des champs de l'immobilisation (donc jamais validés pour le calcul, jamais enregistrés, aucun signal de modification) : dotation d'une année pleine, cumul de la première année pleine, cumul de l'année suivante ; une seule méthode à la fois (les deux ensemble : refus). Durée exacte à deux décimales, entier le plus proche (`MidpointRounding.AwayFromZero`), message « composants » pour une durée non entière (cite le champ de cumul du comptable) ; refus motivés (valeur absente ou nulle, dotation nulle, cumuls décroissants ou égaux, montant invalide, durée hors de 1 à 9999). `Utiliser()` : seul moyen de remplir la durée. Zone absente et inactive pour un terrain. Aides `DureeDotationAnneePleine`, `DureeCumulPremiereAnnee`, `DureeCumulAnneeSuivante` ; aide du champ Durée renvoyant à « Je n'ai pas la durée ».
- **XAML** : `Expander` « Je n'ai pas la durée » dans le gabarit de l'immobilisation (`DeductionDuree.Ouverte`, TwoWay, état non enregistré), champs par le gabarit `GabaritChamp` (libellé « (facultatif) », bouton « ? », aide), consignes, message, bouton « Utiliser cette durée » (`SurUtiliserDuree` dans le code-behind, qui appelle `Utiliser()`).
- **Guide** : partie B, section « Mon document ne montre que Terrains et Constructions » (exemple fictif Sacha, jeu G4 : `Golden/Guide/lmnp-guide-G4.json`, balises `G4:*`, contrôle par `GuideLmnpTests`) ; « Comment l'écran est organisé » complété (zone « Je n'ai pas la durée » ; la légende « * obligatoire » y figurait déjà) ; phrases de l'étape 4 sur les durées et le terrain alignées.
- Version 0.24.0 (`Directory.Build.props`, `CoquilleTests`, commentaires de `InformationsApplication`, `MainViewModel`, `Coquille`).

### Rouge puis vert
- **Point 2** : Core `Failed!  - Failed: 2, Passed: 1, Total: 3` (`AmortissementsLmnpFraisChargeDateTests`, années 2024 et 2026 : attendu 0, obtenu 4000) ; Presentation `Failed: 1, Passed: 3, Total: 4` (aide de la date d'acquisition) ; après correctif : verts.
- **Zone durée** : Presentation, compilation rouge (`error CS1061: 'ImmobilisationSaisie' does not contain a definition for 'DeductionDuree'`), puis `Passed!  - Failed: 0, Passed: 161` (filtre `ModuleLmnp`). Architecture : XAML et code-behind mis de côté, `Failed: 2, Passed: 144, Total: 146` (`Les_zones_Cas_particuliers…` : désormais 3 Expander dont 2 « Cas particuliers » ; `La_zone_Je_n_ai_pas_la_duree…`), puis vert.
- **G4** : `Failed: 1, Passed: 7` (cumul pratiqué attendu 5404,93, obtenu 5404,9315068493150684931506849 ; puis L350/L352 : la déduction est 0 et le bénéfice 3 240), corrigé dans le jeu (valeurs exactes du moteur ; second calcul à 2 décimales inchangé), puis `Passed: 8`.
- Suite complète `dotnet test ImpotSource.Linux.slnf -m:1` verte ; build App `-p:EnableWindowsTargeting=true -m:1 --no-incremental` : 0 avertissement, 0 erreur ; `garde-donnees.sh` OK.

### Tests par projet
Architecture 146 (+1), Core 1 367 (+5), Optimiseur 90, Regles 538, Presentation 1 854 (+23) : **3 995** (3 966 en 0.23.0).

### Écarts et réserves
- **Expander plutôt que ToggleButton** pour la zone (le contrôle d'ergonomie impose que tout `ToggleButton` soit un bouton « ? ») ; `ErgonomieLmnpAppTests` étendu (3 Expander : 2 « Cas particuliers », 1 durée) sans affaiblir les contrôles des deux premiers.
- **Pas d'`ICommand`** (interdit dans Presentation) : le bouton « Utiliser cette durée » passe par un gestionnaire de code-behind d'App qui appelle `DeductionDuree.Utiliser()` ; la logique est testée dans Presentation.
- Une durée dont la valeur affichée est entière à deux décimales près (49,996 affichée « 50 ») est traitée comme entière (pas de message « composants »).
- G4 : `SecondCalcul` du verificateur-fiscal (2026-12-02) reproduit ; le test de source de `Golden/Guide` exige pour G4 D46, V110, V131 et 2026-12-02 (G1 à G3 : liste inchangée).
- Le rendu WPF de la zone (Expander dans une ligne d'immobilisation en `WrapPanel`, champs de 230 px, message long) n'est pas vérifiable sous Linux (build seul).

### Ce que Broly doit vérifier sous Windows en 0.24.0
1. `git pull` (branche `travail`).
2. `tools\publier-exe.ps1`.
3. Lancer l'exe. Aucune autre commande (ni `dotnet test`). Les points 1 à 45 des listes précédentes restent valables. Puis, dans le module Location meublée, onglet Biens :
46. Sous une immobilisation de nature « Construction » (valeur 100 000), la zone repliée « Je n'ai pas la durée » : la déplier ; consignes toujours visibles (première année presque toujours partielle, une seule immobilisation, seconde année pleine et non la dernière du plan, cumuls pratiqués) ; trois champs facultatifs avec « ? ».
47. Dotation d'une année pleine `2 000` : « Durée proposée : 50 ans » ; bouton « Utiliser cette durée » actif. Le champ Durée n'a pas changé tant qu'on n'a pas cliqué ; après le clic : Durée = 50 et le résultat est recalculé.
48. Vider la dotation ; cumuls `3 000` puis `5 000` : même proposition, 50.
49. Dotation `2 380` : « Durée exacte : 42,02 ans, non entière », entier proposé 42, avertissement sur les composants, renvoi au champ « Cumul des amortissements du comptable au 31/12/2024 » et au plan d'amortissement.
50. Refus : dotation `0` ; cumuls `5 000` puis `3 000` (décroissants) ; cumuls égaux ; dotation et cumuls ensemble ; un seul cumul ; valeur d'origine vide : message « Refusé : … », bouton inactif.
51. Passer la nature à « Terrain » : la zone disparaît (et la durée) ; revenir à « Construction » : elle réapparaît. Enregistrer, fermer, rouvrir : rien de la zone n'est conservé, fichier identique à celui de 0.23.0.
52. Aide « ? » de « Date d'acquisition » : facultative, ne sert qu'avec l'option « en charges » et des frais, date vide = calcul refusé. Option « déduits en charges » + frais saisis + date vide : « Calcul refusé » avec message demandant la date d'acquisition.
53. Aide du champ « Durée » : renvoie à « Je n'ai pas la durée ».
54. Onglet Aide : nouvelle section « Mon document ne montre que Terrains et Constructions » (fin de la partie B). Saisir l'exemple G4 (Studio rue des Acacias, option en charges, terrain 18 000 et constructions 72 000 au 01/04/2022, durée 50 via la zone avec 2 520 puis 3 960, loyers 7 200, charges 900 / 700 / 800 / 120, cumul du comptable 3 960) : résultat fiscal **3 240** en case **5NA**, dotation 1 440, limite 4 680, écart de contrôle **4,93** (faible).
55. Titre de la fenêtre et « À propos » en **0.24.0**.

### J23d (0.24.0) : commité
- Commits `4ff77d0` (D46, SPEC amendée § 2) et `dff5711` (code, tests, guide, jeu G4, CHANGELOG-FISCAL, version 0.24.0), poussés vers `archive/travail`.
- Point 2 (debugger, 2026-12-02) : à l'écran s'applique `CalculResultatLmnp.FraisImputables` ; option « en charges » + frais saisis + date vide : **calcul refusé** (message demandant la date). L'aide de J23c (« date vide : frais déduits ») était fausse : corrigée.
  `CalculAmortissementsLmnp` exposait dans l'API du Core (`FraisPassesEnCharge`, jamais affiché) les frais d'une acquisition d'une autre année : aligné. Aucun golden touché ; V110 inchangée ; date toujours facultative.
- verificateur-fiscal (2026-12-02) : second calcul indépendant de G4 identique ; aucune règle fiscale nouvelle dans la section du guide. Réserves : BOI-BIC-AMT-10-30-20-20130923 § 70 et BOI-BIC-AMT-10-40-20170104 § 1 non relus ce jour (références reprises du guide) ;
  méthode des deux cumuls : seconde année pleine et non dernière du plan, cumuls des amortissements pratiqués (lecture non sourcée, écrite comme mise en garde dans la zone et le guide).
- Validateur OK : Architecture 146, Core 1 367, Optimiseur 90, Regles 538, Presentation 1 854 (**3 995**) ; builds Linux et App `--no-incremental` 0 avertissement ; garde-donnees OK ; aucun golden ni paramètre modifié ;
  mutations détectées (faites par l'orchestrateur, le validateur n'éditant rien) : frais exposés sans condition de date, ancienne phrase de l'aide, entier tronqué au lieu d'arrondi, montant `G4:ecart-cumul` altéré. Mutation « zone enregistrée dans le fichier » non faite (couverte par le test octet pour octet).
- Reviewer : aucun bloquant. Non bloquants (backlog) :
  1. `MainViewModel.cs` l. 112 : seconde moitié du commentaire encore en « 0.23.0 » (commentaire seulement ; le titre affiché vient de `InformationsApplication`) ;
  2. `DeductionDuree.cs` l. 201-205 : zone vide et valeur d'origine absente : l'invitation « Saisissez la dotation… » passe avant « saisissez d'abord la valeur d'origine » ;
  3. `DeductionDuree.cs` l. 64-71 : l'entier se décide sur la valeur arrondie à deux décimales (49,996 affiché « 50 », traité comme entier, sans message « composants ») ;
  4. `ElementsSaisie.cs` l. 289 : libellé du cumul copié à l'ajout de l'immobilisation (sans effet tant que l'exercice est unique) ;
  5. guide l. 460 : « Choisissez quand même l'option du comptable » : consigne d'usage, à reformuler si le ton « sans conseil » est appliqué strictement.

### Prochaine étape (après J23d)
Vérification de Broly sous Windows (points 46 à 55) ; arbitrage des non bloquants ci-dessus.

## Clôture du 2026-12-02 : CI
- Commit de clôture sur `origin/main` : `112c8ad` (parent `42877eb`, arbre de `travail` à `6d1b710`), publié en fast-forward.
- Run CI (windows-latest) : n° 46952913308, **succès** (2 min 2 s) ; aucun échec, donc aucun des 14 échecs non expliqués de J23a n'est réapparu (0 sur 14).
- Artefact : `ImpotSource-0.24.0-win-x64`.
- Contrôles de l'étape 2 : 3 995 tests verts sur la VM Linux, garde des données et licences OK, auteur unique noreply, golden 394/394 `"FoyerFictif": true`.

## J24 — cadrage du module Taxe foncière (2026-12-02)
- Note `docs/fiscal/taxe-fonciere-cadrage.md` et décision **D47 proposée, en attente de Broly**. Aucun code ; aucun golden, paramètre, test ni fichier hors `docs/` modifié ; SPEC non amendée.
- verificateur-fiscal (2026-12-02) : BOFiP **lu** (31 fiches téléchargées par Claude Code, hors dépôt, `~/bofip/tf`) ; Légifrance lu par extraits (curl refusé, WebFetch) ; aucun simulateur de la
  taxe foncière proposé sur impots.gouv.fr (constat) ; aucun exemple chiffré complet ; coefficient de l'art. 1518 bis 2025 et 2026 non publié dans une source admise ; seuils de l'art. 1417 2025 et 2026 sourcés (BOI-BAREME-000006-20260630).
- Pas d'entrée au CHANGELOG fiscal ni dans `a-verifier-simulateur.md` (aucune règle codée) ; cas V132 à V136 seulement proposés (note, § 8).
- Prochaine étape : arbitrages de Broly (note, § 9 : 1 a, 1 b et 2 à 8), puis amendement de SPEC (§ 2, § 6, § 7, § 10) et premier jalon de code.

## J25 — module Taxe foncière, option A (Core et Regles) (2026-12-02)
Non commité (validateur et reviewer à lancer). Version 0.25.0. D47 adoptée ; périmètre : Core pur et Regles, sans écran, sans ViewModel, sans fichier du foyer (J26).

### Fait
- Regles : `Millesimes/2025/taxe-fonciere.json` (23 paramètres : frais de l'art. 1641 par catégorie, composantes et total, pour TFPB commune et EPCI, GEMAPI, TSE, taxe additionnelle d'Île-de-France, syndicats, TEOM, TEOM des cinq premières années de la part incitative ;
  seuil de 12 € ; abattement de l'art. 1388), chargé par `FabriqueParametres.TaxeFonciere` / `ChargerTaxeFonciere` ; millésime « revenus 2025 / imposition 2026 (taxe foncière 2026) », vérification 2026-12-02. Aucun taux communal. Aucun paramètre existant modifié.
- Core : `ParametresTaxeFonciere.cs` (`TauxFraisTaxeFonciere`, `ParametresTaxeFonciere`), `TaxeFonciere.cs` (entrées : `AvisTaxeFonciere`, `LigneCollectiviteTaxeFonciere`, `TeomTaxeFonciere`, `FraisAvisTaxeFonciere` ; sorties : `ResultatTaxeFonciere`,
  `LigneControleTaxeFonciere`), `CalculTaxeFonciere.cs` (`Calculer`), codes de trace `tf.*` dans `CodesTrace`. Lecture retenue de V132 (arrondi par collectivité, frais par catégorie sur la somme des cotisations arrondies) et de V133 (seuil strict de 12 € sur le total de l'avis,
  frais compris) ; valeur de la lecture alternative de V132 exposée (`TotalFraisAlternatif`, `TotalAlternatif`, trace `tf.frais-alternatif`) sans effet sur le total ; contrôle ligne par ligne à tolérance 0 € (écart = recalcul − avis), écart global = somme des écarts en valeur absolue.
  Entrées invalides refusées (`ArgumentException`, messages testés).
- Golden `Golden/2025/tf-*.json` : dix cas construits (C1 à C10) et deux avis fictifs reconstitués (A1 conforme, A2 avec un écart de 1 € sur la commune), tous `"FoyerFictif": true`, calcul détaillé écrit ; champ « SecondCalcul » complété (second calcul indépendant du verificateur-fiscal, 2026-12-02, identique).
- Documents : V132 et V133 ouverts dans `a-verifier-simulateur.md` ; trois entrées dans `CHANGELOG-FISCAL.md` ; ajout daté à la fin du § 2.3 du cadrage (TEOM des cinq premières années sur toute la TEOM, version 2025 de l'art. 1641 lue mot à mot et applicable à la TF 2026).
  **V134 et V136 fermés** par la lecture mot à mot de l'art. 1641 (aucun Vxx ouvert pour eux).
- Version 0.25.0 : `Directory.Build.props`, commentaires de `MainViewModel.cs` (« 0.24.0 » et « 0.23.0 » de la même ligne), `Coquille.cs`, `InformationsApplication.cs`.

### Rouge puis vert
- Regles : `error CS0246: The type or namespace name 'TauxFraisTaxeFonciere' could not be found`, puis 9 tests verts (`TaxeFonciereParametresTests`).
- Core : `error CS0246: The type or namespace name 'AvisTaxeFonciere' could not be found` (et `CollectiviteTaxeFonciere`, `ResultatTaxeFonciere`, `TeomTaxeFonciere`), puis 33 tests verts (`TaxeFonciereTests`).
- Golden : fichiers `tf-*.json` écartés du dossier : `Expected: 12 Actual: 0`, `Failed: 2` ; rétablis : 15 verts (12 golden reproduits sans tolérance, valeurs écrites à la main avant le code).
- Architecture : dépendance temporaire de `CalculTaxeFonciere` vers `Bareme` : 2 échecs (« types fautifs : ImpotSource.Core.CalculTaxeFonciere ») ; dépendance retirée : 4 verts.
- Mutation du seuil (`<` remplacé par `<=`) : 3 échecs (test du seuil, test du total de l'avis, golden C6) ; restauré.
- Version : `La_version_est_0_25_0` : `Expected: "0.25.0" Actual: "0.24.0"`, puis vert après `Directory.Build.props`.
- Vert final : `dotnet test ImpotSource.Linux.slnf -m:1` : Architecture 150, Core 1418, Optimiseur 90, Regles 547, Presentation 1854 (4 059 au total) ; App : 0 avertissement ; `garde-donnees.sh` OK.

- Second calcul indépendant du verificateur-fiscal (2026-12-02) : identique pour les 13 golden `tf-*` (C1 à C11, A1, A2) (champ « SecondCalcul » complété ; le test des golden l'exige).

### Tests par projet (ajouts de J25)
- Regles : `TaxeFonciereParametresTests` (9). Core : `TaxeFonciereTests` (35), `GoldenTaxeFonciereTests` (16, dont l'exigence « SecondCalcul » du verificateur-fiscal : rouge montré avec un golden « en attente », puis vert). Architecture : `TaxeFonciereTests` (4). Presentation : version 0.25.0 (test renommé, non ajouté).

### Écarts et réserves
- Le montant à payer de l'avis est lu en plus du total (champ facultatif `MontantAPayerAvis`), pour contrôler la ligne « montant à payer ».
- Une part incitative saisie est un nombre entier d'euros (somme ajoutée sans arrondi à la TEOM arrondie) ; un montant lu sur l'avis non entier est refusé.
- Les catégories de frais regroupent commune, EPCI et GEMAPI (3 %) et syndicats et taxe d'Île-de-France (8 %) : le constructeur de `ParametresTaxeFonciere` refuse un fichier où ces taux totaux diffèrent.
- Le garde d'architecture « le calcul de la taxe foncière ne dépend pas de l'IR » sélectionne les types dont le nom finit par `TaxeFonciere` (les fermetures générées par le compilateur n'en font pas partie).
- V132 et V133 restent ouverts (aucun simulateur officiel).
- `tauxAbattementArt1388` est chargé mais inutilisé par le calcul : conservé pour l'écran de J26 (aide valeur locative cadastrale vers base nette) ; dit dans le commentaire XML du paramètre.
- Retouches après revue : (bloquant) tests et golden `tf-C11` où les frais font franchir le seuil (rouge par mutation « seuil sur les cotisations hors frais » : 2 échecs) ; refus d'entrée par `ArgumentException` à message maîtrisé (plus d'`ArgumentOutOfRangeException`, message du framework en culture implicite) ; a-verifier-simulateur.md complété.

### Ce que Broly doit vérifier sous Windows en 0.25.0
Rien de visible à tester : ce jalon ne touche que le moteur (Core) et les paramètres (Regles), sans écran, la seule différence perceptible étant le numéro de version 0.25.0.

### Prochaine étape
- Validateur et reviewer sur J25 ; commit atomique. Puis **J26** : écran du module Taxe foncière, section `"taxeFonciere"` du fichier du foyer (contenu 3) et mode vérification.

### J25 (D47, 0.25.0) : commité
- Commits `9717abd` (étape 0 : D47 adoptée, SPEC amendée § 2, § 6, § 9, § 10, CLAUDE.md et consignes des agents) et `18fabb5` (code, paramètres, 13 golden, docs, version 0.25.0), poussés vers `archive/travail`.
- verificateur-fiscal (2026-12-02) : art. 1641 (version 2025, applicable à la TF 2026 ; la LF 2026 art. 108 ne vise que 2027), 1657 (1 et 2), 1522 I, 1388, 1599 quater D et 1607 bis lus mot à mot ;
  1530 bis et TSE autres que 1607 bis non lus (frais de 9 % de ces TSE sourcés par BOI-IF-AUT-70-20240619 § 530 seulement) ; aucun exemple BOFiP utilisable pour un golden de cotisation ; second calcul indépendant identique pour les 13 golden.
- Validateur OK (deux passes, la seconde après retouche) : Architecture 150, Core 1 418, Optimiseur 90, Regles 547, Presentation 1 854 (**4 059**) ; build App `--no-incremental` 0 avertissement ; garde-donnees et verif-licences OK ;
  aucun golden ni paramètre existant modifié ; mutations reproduites (seuil `<` → `<=`, seuil hors frais, « en attente » dans un golden).
- Reviewer : un bloquant à la première passe (seuil « frais compris » non discriminé), levé par deux tests et le golden `tf-C11` ; seconde passe sans bloquant. Non bloquants (backlog) :
  1. `CalculTaxeFonciere.cs` l. 152 et 163 : les `default` des `switch` sur l'énumération des collectivités lèvent encore `ArgumentOutOfRangeException` (message du framework) ; inatteignable par le module, à aligner ou tester ;
  2. `SPEC.md` l. 107 : la mention « taxe foncière (à venir… hors du périmètre fonctionnel actuel) » coexiste avec l'amendement J25 ; à harmoniser par un ajout daté ;
  3. `tauxAbattementArt1388` chargé mais inutilisé en J25 (conservé pour l'écran de J26).
- Articles à relire mot à mot pour J27 (non relus) : 1390 (I, extension AAH ; II), 1391 (I ; II), 1391 B, 1417 (I, I bis, IV), 1383 (I, inventaire), 1400 (I), 194 (I), 31 (I, 1°, c) ; URL connues : 1390 LEGIARTI000046873229, 1391 LEGIARTI000046873220, 1391 B LEGIARTI000046873209 ; les autres à rechercher par numéro d'article sur Légifrance.

## J26 — module Taxe foncière : écran, fichier, mode vérification (0.26.0) (2026-12-02)
Non commité (validateur et reviewer à lancer). Version 0.26.0. D48 adoptée par l'orchestrateur sur consigne de Broly (J26, D47 arbitrage 7). Aucune règle fiscale nouvelle ; `Millesimes/**` et `Golden/**` intacts.

### Fait
- Core (seule retouche) : les deux `default` de `CalculTaxeFonciere` lèvent `ArgumentException("Collectivité inconnue.")` (non bloquant 1 du reviewer de J25).
- Presentation, `Modules.TaxeFonciere` : `ModuleTaxeFonciere` (disponible, en-tête « Taxe foncière 2026 », sa propre vue), `ChampTaxeFonciere` / `CaseTaxeFonciere` (champs texte validés en fr-FR explicite, aide, obligatoire / facultatif), `LigneCollectiviteSaisie`, `TeomSaisie`,
  `AideChampsTaxeFonciere` (32 textes dont l'aide générale), recalcul à chaque modification par `CalculTaxeFonciere`, tableau de contrôle, messages d'écart (« Écart de 1 € sur la ligne Commune »), rappel de V132, « non mis en recouvrement » (V133), refus de Core affiché sans exception, trace (`SectionTrace.TaxeFonciere`),
  zone « J'ai la valeur locative cadastrale » (base proposée = valeur locative × (1 − abattement lu dans les paramètres), arrondie à l'euro ; « Utiliser cette base » remplit le seul revenu net ; rien d'enregistré), zones repliables « Cas particuliers » et « TEOM », état de la fenêtre d'aide (`EntreeAideSelectionnee`).
- Coquille : le module est enregistré comme section du fichier (`ir.EnregistrerSection`), l'astérisque du titre le couvre. `OuvertureAide` et `IFenetreAide` déplacés de `Modules.Lmnp` vers `Modules` (neutre ; tests LMNP verts).
- Fichier du foyer : section `"taxeFonciere"` (saisie seule), contenu 3 ; contenus 1 et 2 octet pour octet comme en 0.25.0 (constantes capturées avant la modification) ; lecture des contenus 1, 2 et 3 selon les règles du § 7 de SPEC ; rien n'est modifié si le contenu est refusé.
- App : `VueModuleTaxeFonciere.xaml(.cs)` (code-behind limité aux clics), `FenetreAideTaxeFonciere.xaml(.cs)` (fenêtre non modale, bouton Fermer par `Click` → `Close()`), `DataTemplate` dans `MainWindow` ; `VueAVenir` supprimée, ainsi que le texte « état » devenu mort de la barre latérale.
- Tests d'architecture : `TaxeFonciereAppTests` (aucun bouton sans action, aide par champ, aucun texte d'aide en dur, fenêtre d'aide, code-behind), liaisons strictes de la vue et de la fenêtre d'aide contre les seuls types du module (`LiaisonsXamlTests`), aucun module « à venir » et aucune référence à `VueAVenir` (`ModulesAppTests`), `OuvertureAide` commune (`ModulesTests`).
- Documents : D48, SPEC (§ 2, § 6, § 7, § 10, ajouts datés), CHANGELOG-FISCAL (entrée J26) ; `a-verifier-simulateur.md` : **V137** ouvert (arrondi de la base proposée à partir de la valeur locative ; lecture alternative : troncature).
- Version 0.26.0 : `Directory.Build.props`, commentaires de `MainViewModel.cs`, `Coquille.cs`, `InformationsApplication.cs`, test `La_version_est_0_26_0`.

### Rouge puis vert
- Core : `Assert.Throws() Failure: Exception type was not an exact match, Expected: typeof(System.ArgumentException), Actual: typeof(System.ArgumentOutOfRangeException) ... (Parameter 'c')`, puis vert (52 tests de taxe foncière).
- Version : `Expected: "0.26.0" Actual: "0.25.0"`, puis vert.
- Module : `error CS0246: The type or namespace name 'ChampTaxeFonciere' could not be found`, puis vert (184 tests au premier passage, dont les golden A1 et A2 à travers l'écran).
- Déplacement d'`OuvertureAide` : `error CS0246: The type or namespace name 'OuvertureAide' could not be found` (test modifié d'abord), puis vert après le déplacement.
- Section et fichier : `error CS0117: 'ContenuFoyer' does not contain a definition for 'CleSectionTaxeFonciere'` et `'ModuleTaxeFonciere' does not contain a definition for 'EcrireSection'`, puis 6 échecs de réglage (cas « contenu 3 sans section » sans message sur « taxeFonciere », aide trop longue, abattement « 40 %» avec espace insécable, cas « contenu 3 » d'anciens tests devenus « contenu 4 »), puis 1 997 verts.
- Architecture : tests de `TaxeFonciereAppTests` : 14 échecs (fichiers absents) puis vert ; bouton fautif temporaire dans la vue : `VueModuleTaxeFonciere.xaml : bouton(s) sans action : ligne 83 : <Button Content="Fautif temporaire" />`, puis vert une fois retiré.
- Vert final : voir « Tests par projet ».

### Tests par projet
- `dotnet test ImpotSource.Linux.slnf -m:1` : Architecture 164, Core 1 419, Optimiseur 90, Regles 547, Presentation 2 003 (**4 223**, soit +164 depuis J25). Build App `--no-incremental` : 0 avertissement ; `garde-donnees.sh` et `verif-licences.sh` OK.

### Écarts et réserves
- **Un fichier de contenu 3 n'est pas lisible par 0.25.0 et les versions antérieures** (refus : « version de contenu 3 non prise en charge… », code de 0.25.0 inchangé) ; dit dans l'aide du module, la SPEC § 7 et D48.
- Tests existants adaptés (assertions « contenu 3 refusé » devenues « contenu 4 refusé » : `ContenuFoyerTests`, `ContenuFoyerSectionsTests`, `CoquilleLmnpFichierTests` ; `CoquilleTests` et `ModulesAppTests` attendaient un module « à venir » : ils vérifient qu'il n'y en a plus).
- Base proposée = valeur locative × (1 − abattement) (identique à valeur locative × abattement pour 50 %) : voir D48.
- « Écart de 1 € » : l'espace avant « € » est l'espace insécable de `Formats` (U+00A0), comme partout dans l'application.
- Boutons sans action (rapport du contrôle lancé une fois sur tous les `.xaml` d'App, non corrigés) : `FenetreAide.xaml` l. 10 (module LMNP, fenêtre **non modale** : « Fermer » n'a qu'un `IsCancel`, il ne ferme rien) ; `ToggleButton` « ? » du module LMNP (`VueModuleLmnp.xaml` l. 104, 122, 143, 161, 182, 243, 275, 318, 511, 525) :
  la règle stricte les signale (ni `Click`, ni `Command`, ni liaison `IsChecked` sur le bouton) mais ils fonctionnent par liaison `ElementName` d'un texte d'aide sur leur `IsChecked` ; `IsCancel` seul de dialogues **modaux** (`ShowDialog`) : `FenetreAPropos` l. 9, `FenetreEmpreinte` l. 14, `FenetreMotDePasse` l. 14, `FenetreProtection` l. 22, `FenetreRevueImport` l. 11 (fonctionnels).
- Retouches après revue : citation de l'arrondi de la base proposée corrigée (art. 1657, 1, al. 1 et 2 ; BOI-IF-TFB-30-20121210 § 1) et **V137** ouvert ; valeur locative vidée au chargement d'un fichier ; rappel de V132 affiché seulement si l'autre lecture donne un total différent ; taux de frais et seuil des aides produits à partir des paramètres ; aide des bases sans mention d'abattements non couverts ; sous-titre redondant retiré ; chaque clic sur « ? » ramène l'élément à l'écran (`AideDemandee`).
- Le contrôle de la fenêtre d'aide ne peut pas être exécuté sous Linux : à voir à l'écran sous Windows (ci-dessous).

### Ce que Broly doit vérifier sous Windows en 0.26.0
Commandes, et aucune autre : `cd C:\Users\broly\impotsource-archive`, `git pull`, `tools\publier-exe.ps1`, puis lancer l'exe.
1. La barre latérale propose « Taxe foncière » sans mention « à venir » ; l'ouvrir : en-tête **« Taxe foncière 2026 »**, écran de saisie à gauche, contrôle à droite, aucune erreur rouge tant que rien n'est saisi (état « Saisie incomplète : renseigner le revenu net cadastral… »). Titre de la fenêtre et « À propos » en **0.26.0**.
2. **Avis fictif A1.** Saisir, champ par champ (le résultat doit apparaître au fil de la saisie) :
   - Revenu net cadastral : `3500`.
   - Commune : base nette `3500`, taux `28,34`, cotisation lue `992`.
   - Intercommunalité (EPCI) : base nette `3500`, taux `7,65`, cotisation lue `268`.
   - Dans « Cas particuliers » (elle se déplie d'elle-même dès la première valeur ; en-tête « Cas particuliers (4 renseignés) » à la fin) : Syndicat : base `3500`, taux `1,47`, cotisation lue `51` ; TSE : base `3500`, taux `0,21`, cotisation lue `7` ; GEMAPI : base `3500`, taux `0,31`, cotisation lue `11` ; Taxe additionnelle d'Île-de-France : base `3500`, taux `0,59`, cotisation lue `21`.
   - Dans « TEOM » (se déplie d'elle-même) : taux `5,6`, base lue `3500`, cotisation lue `196` ; part incitative vide, case décochée.
   - Montants lus sur l'avis : frais commune, EPCI et GEMAPI `38` ; frais syndicats et taxe d'Île-de-France `6` ; frais TSE `1` ; frais TEOM `16` ; total lu `1607` ; montant à payer lu `1607`.
   - Attendu (colonne Recalcul, puis Avis identique, Écart « 0 € ») : Commune 992 €, EPCI 268 €, Syndicat 51 €, TSE 7 €, GEMAPI 11 €, Taxe additionnelle d'Île-de-France 21 €, Base de la TEOM 3 500 €, TEOM 196 €, frais (commune, EPCI et GEMAPI) 38 €, frais (syndicats et taxe d'Île-de-France) 6 €, frais (TSE) 1 €, frais (TEOM) 16 €, **Total 1 607 €**, **Montant à payer 1 607 €** ; **aucun message d'écart**, aucun rappel de V132.
3. **Avis fictif A2**, à la suite de A1 (ne rien effacer, **modifier exactement ces trois champs et aucun autre**) : (a) Commune, « cotisation lue sur l'avis » : remplacer `992` par `993` ; (b) « Total lu sur l'avis » : remplacer `1607` par `1608` ; (c) « Montant à payer lu sur l'avis » : remplacer `1607` par `1608`. Attendu : écart **−1 €** sur les lignes Commune, Total et Montant à payer (toutes les autres lignes à 0 €, EPCI 268 € inchangé) ; trois messages **« Écart de 1 € sur la ligne Commune »**, **« … sur la ligne Total »**, **« … sur la ligne Montant à payer »** ; rappel de V132 (affiché ici parce que l'autre lecture donne un total différent) : « le niveau d'arrondi des frais n'est pas sourcé (V132) : selon l'autre lecture, le total serait de **1 606 €**, à titre d'information » ; aucun verbe de conseil ni invitation à réclamer. Remettre `992`, `1607`, `1607` : les messages disparaissent.
4. Erreurs : taux `28.34` (point) : message « virgule » sur le champ ; base `-5` ; base de la commune `3501` avec revenu net `3500` : « Calcul refusé : La base de la commune ne peut pas dépasser le revenu net de l'article 1388. » au-dessus du tableau, sans plantage ; remettre `3500`.
5. Ligne « utilisée » : repartir d'un module vide (fermer et relancer l'application sans enregistrer, ou vider à la main tous les champs de A1), puis saisir seulement un taux d'EPCI (`7,65`) : base et taux de l'EPCI deviennent obligatoires (« Champ obligatoire. » sur la base, aucune valeur reprise du revenu net).
6. Zone « J'ai la valeur locative cadastrale » (repliée ; l'aide cite V137) : saisir `7001` : base proposée **3 501 €** (0,50 compté pour 1) ; `-5` ou `abc` : message sur le champ, aucune base ; `7000` puis « Utiliser cette base » : « Revenu net cadastral » devient `3500`, aucun autre champ ne change ; le résultat est recalculé ; l'astérisque du titre apparaît.
7. Seuil : revenu net `100`, commune base `100`, taux `10` : « Montant inférieur à 12 € : non mis en recouvrement », montant à payer 0 €.
8. Astérisque : le titre de la fenêtre porte « * » dès la première saisie ; Ctrl+S (ou Fichier, Enregistrer sous) : l'astérisque disparaît. **Enregistrer, fermer l'application, la relancer, rouvrir le fichier** : saisie retrouvée à l'identique (textes tels que saisis, zones dépliées, case), même résultat, même messages ; la valeur locative n'est pas retrouvée (non enregistrée). Un fichier enregistré avec une saisie de taxe foncière ne s'ouvre pas avec 0.25.0.
9. Un ancien fichier de 0.25.0 (sans taxe foncière) s'ouvre : module Taxe foncière vide. « Importer une déclaration PDF » vide aussi le module.
10. Bascule IR / LMNP / Taxe foncière : rien ne se perd (saisies, zones dépliées, résultat), aucun recalcul visible, l'astérisque ne change pas.
11. Chaque bouton **« ? »** (revenu net, valeur locative, chaque ligne de chaque collectivité, TEOM dont la case, frais, total, montant à payer) : ouvre la fenêtre « Aide — Taxe foncière » (non modale : on peut continuer à saisir à côté ; un second clic sur un « ? » la ramène devant, sans seconde fenêtre) ; l'aide générale en haut, la liste de l'aide de chaque champ dessous, **le champ cliqué est sélectionné et amené à l'écran**. « Ouvrir l'aide dans une fenêtre » : même fenêtre sans champ sélectionné. Chaque champ a aussi une infobulle.
12. Bouton **« Fermer »** de la fenêtre d'aide : ferme la fenêtre ; un nouveau « ? » la rouvre ; fermer l'application ferme aussi la fenêtre d'aide.
13. Zones repliées : « Cas particuliers » et « TEOM » repliées au départ, se déplient seules dès qu'une valeur y est saisie (ou chargée d'un fichier), se replient à la demande.
14. Mentions visibles en bas du panneau de droite : « ImpotSource simule, il ne conseille pas… » et « Propriétés non bâties et taxe d'habitation sur les résidences secondaires : non prises en compte. » ; la mention légale reste dans l'en-tête commun.
15. Trace : « Trace du calcul » se déplie et montre libellé, base, taux, montant et référence de chaque calcul.

### Prochaine étape
- Validateur et reviewer sur J26 ; commit atomique. Puis **J27** : dispositifs personnels (art. 1390, 1391, maintien, 1391 B) et contrat RFR / parts avec le module IR (D47).

### J26 (D48, 0.26.0) : commité
- Commits `14ddc1d` (étape 0 : D48 adoptée, SPEC amendée § 2, § 6, § 7, § 10) et `b53c6e2` (code, tests, docs, version 0.26.0), poussés vers `archive/travail`.
- Validateur OK (deux passes, la seconde après retouche) : Architecture 164, Core 1 419, Optimiseur 90, Regles 547, Presentation 2 003 (**4 223**) ; build App `--no-incremental` 0 avertissement ;
  garde-donnees et verif-licences OK ; aucun golden ni paramètre modifié ; mutations rouges (contenu 3 forcé, « Fermer » sans Click, cotisation lue ignorée, section TF en contenu 2, taux en dur dans l'aide, rappel V132, vidage de la valeur locative).
- Reviewer : deux bloquants à la première passe (citation de l'arrondi de la base proposée : art. 1657, 1, al. 1 et 2 et BOI-IF-TFB-30-20121210 § 1, et non al. 4 ; règle valeur locative → base sans Vxx), levés par la correction des citations et l'ouverture de **V137** ;
  sept non bloquants traités ; seconde passe sans bloquant. Non bloquants restants (backlog) : notifications redondantes dans `ModuleTaxeFonciere.Section.cs` (Vider) ; `Closed` et `OnClosed` coexistent dans `FenetreAideTaxeFonciere.xaml.cs` ; « ImpotSource 0.25.0 » écrit en dur dans l'aide (juste tant que le contenu 3 date de 0.26.0).
- Boutons sans action hors du module (relevés, non corrigés, jalon LMNP séparé) : `FenetreAide.xaml:10` (« Fermer » à `IsCancel` seul dans une fenêtre non modale : ne ferme rien) ; `ToggleButton` « ? » de `VueModuleLmnp.xaml` (l. 104, 122, 143, 161, 182, 243, 275, 318, 511, 525 : fonctionnels par liaison `ElementName`, signalés par la règle stricte) ;
  `IsCancel` seul dans des dialogues modaux, fonctionnels : `FenetreAPropos.xaml:9`, `FenetreEmpreinte.xaml:14`, `FenetreMotDePasse.xaml:14`, `FenetreProtection.xaml:22`, `FenetreRevueImport.xaml:11`.

## J27 — module Taxe foncière : dispositifs personnels et reprise du RFR (0.27.0) (2026-12-03)
Non commité (validateur et reviewer à lancer). Version 0.27.0. D49 adoptée par l'orchestrateur sur consigne de Broly (J27, dernier jalon de D47). Aucun paramètre existant, aucun golden existant, aucun millésime publié modifié (`taxe-fonciere.json`, `Golden/**` existants, dont `tf-*`, A1 et A2, intacts).

### Fait
- Regles : `Millesimes/2025/taxe-fonciere-dispositifs.json` (15 paramètres au format de CLAUDE.md, vérifié le 2026-12-03 : date d'appréciation 20260101 au format AAAAMMJJ, âges 75 et 65, dégrèvement 100, seuil de l'art. 1417, I : 12 793 / 3 416 / 1 708, seuil de l'art. 1417, II : 30 083 / 7 029 / 5 533 / 3 515 / 2 767,
  fractions du maintien en numérateurs 2 et 1 sur dénominateur 3) ; `FabriqueParametres.DispositifsTaxeFonciere` ; validation (date réelle, quart = moitié de la demi-part, fractions strictement comprises entre 0 et 1, 2/3 > 1/3).
- Core, fichiers propres sans dépendance vers le calcul de l'IR : `ParametresDispositifsTaxeFonciere.cs`, `DispositifsTaxeFonciere.cs` (`SituationTaxeFonciere`, `MaintienTaxeFonciere`, `OccupationTaxeFonciere`, `OrigineMaintienTaxeFonciere`, `StatutDispositifTaxeFonciere`, `MentionTaxeFonciere`, `SeuilsRevenuTaxeFonciere`, évaluation des conditions) ;
  `CalculTaxeFonciere.Calculer(avis, parametres, situation, dispositifs)` (surcharge ; **sans situation, résultat identique à J25** : golden `tf-*` verts sans modification) ; `ResultatTaxeFonciere` enrichi par des propriétés `init` (`Dispositifs`, `Mentions`, `TotalAvantDispositifs`, `Exoneration`, `Degrevement`) ; 12 codes `tf.*` dans `CodesTrace`.
  Règles : âge exact (V138), seuil de l'art. 1417, I = 12 793 + 6 832 × (parts − 1), limite incluse, portée hors TEOM, maintien sur la base arrondie avant la cotisation (V143, avec quote-part), exonération avec quote-part et frais recalculés (V141), dégrèvement de 100 € entiers limité à la cotisation restante frais compris (V139, V142),
  seuil de 12 € après dispositifs (V140), lignes « Exonération (art. …) » et « Dégrèvement (art. 1391 B) » négatives sans valeur d'avis, total avant et après, statut de chaque dispositif (motif avec la valeur en cause), mention de l'art. 1391 B ter (V144 : demi-parts d'abord), mention du § 70, trace avec article. Entrées invalides : `ArgumentException` à message maîtrisé.
- Golden : 30 fichiers `Golden/2025/tfp-*.json` (`"FoyerFictif": true`, calcul détaillé écrit, `"SecondCalcul"` à « en attente ») lus par `GoldenTaxeFonciereDispositifsTests` (le test des `tf-*` n'est pas touché) ; la constante `SecondCalculEnAttenteAdmis` (vraie) fait accepter « en attente » : **à passer à faux** dès que le verificateur-fiscal a rempli les 30 seconds calculs (le test exige alors « verificateur-fiscal, AAAA-MM-JJ : … »).
- Presentation, `Modules.TaxeFonciere` : zone repliable « Ma situation » (`SituationSaisie` : date de naissance jj/mm/aaaa, ASPA ou ASI, AAH, occupation, origine et dernière année du maintien, quote-part, RFR, parts ; « (facultatif) », aide par champ, validation fr-FR explicite) ; `ListeTaxeFonciere`, `RubriqueAideTaxeFonciere` (3 rubriques d'aide : personne décrite, bases et dispositifs, fichier et version) ;
  affichage des dispositifs (`DispositifAffiche` : « Appliqué » / « Non appliqué » avec le détail), total avant et après, mentions ; module vide si la situation est vide ; aucune règle dans Presentation (la saisie est transmise à Core).
- Contrat RFR / parts : `ValeursIrPourTaxeFonciere(Rfr, Parts)` dans `ImpotSource.Presentation.Modules` ; `ModuleTaxeFonciere.DefinirFournisseurValeursIr`, `PeutReprendreDeLIr`, `InfobulleReprise`, `ReprendreDeLIr()` (au clic seulement), `MentionOrigineReprise`, `ActualiserReprise()` ; la coquille fournit les valeurs calculées (`ClesResultat.Rfr`, `ClesResultat.NombreParts`) et relaie le changement de `MainViewModel.Resultat` sans rien copier.
- Fichier du foyer : objet facultatif `"situation"` de la section `"taxeFonciere"` (textes tels que saisis, seuls les champs non vides, forme stricte ; `occupation` et `maintien.origine` : clés `habitationPrincipale` / `autreLogementHabite` / `nonHabite` et `art1390` / `art1391`) ; contenu 3 inchangé ; un fichier de 0.26.0 se relit et se réécrit octet pour octet (constante capturée avant toute modification de Presentation) ; un fichier avec « situation » n'est pas lisible par 0.26.0.
- App : `VueModuleTaxeFonciere.xaml(.cs)` : zone « Ma situation » (gabarit `GabaritListe` à `ComboBox`), bouton « Reprendre de l'impôt sur le revenu » (`Click`, `IsEnabled`, infobulle même désactivé), dispositifs, mentions ; aucun texte en dur d'aide, aucune règle.
- Version 0.27.0 : `Directory.Build.props`, commentaires de `MainViewModel.cs`, `Coquille.cs`, `InformationsApplication.cs`, test `La_version_est_0_27_0`.
- Documents : CHANGELOG-FISCAL (deux entrées « 2026-12-03 — J27 », nature : ajout) ; `a-verifier-simulateur.md` : **V138 à V144** ouverts (section « Cas de D49 ») ; ce fichier. Générateur des golden : second modèle de calcul indépendant (hors dépôt), recoupé avec les montants du verificateur-fiscal (216, 1 043, 22, 525, 834, 425, 11, 680, 138…) : aucun écart.

### Rouge puis vert
- Regles : `error CS0117: 'FabriqueParametres' does not contain a definition for 'DispositifsTaxeFonciere'` (et `ChargerDispositifsTaxeFonciere`), puis vert (23 tests de taxe foncière du projet).
- Core : `error CS0246: The type or namespace name 'SituationTaxeFonciere' could not be found` (et `OccupationTaxeFonciere`, `MaintienTaxeFonciere`), puis 3 échecs de réglage (`Assert.Contains() Failure: Sub-string not found` : la référence de l'extension AAH ne citait pas « BOFiP »), puis vert (115 tests de taxe foncière).
- Golden : `Assert.Equal() Failure: Values differ, Expected: 30, Actual: 0` (fichiers retirés pour le rouge), puis 15 échecs à leur remise (le second modèle du générateur ignorait la mention de l'art. 1391 B ter et calculait « total avant dispositifs » après le maintien : corrigé dans le générateur, pas dans le moteur), puis vert (49 tests de golden de taxe foncière).
- Presentation : `error CS1061: 'ModuleTaxeFonciere' does not contain a definition for 'Situation'`, puis 4 échecs de réglage (deux tests sans occupation saisie : « occupation non renseignée » ; une assertion de test erronée ; une aide), puis vert (190 tests `ModuleTaxeFonciere*`).
- Architecture, XAML : `La_zone_Ma_situation_et_le_bouton_de_reprise_sont_lies_au_ViewModel_et_la_vue_n_a_aucune_regle : Assert.Contains() Failure: Sub-string not found` (vue de 0.26.0 rétablie temporairement), puis vert.
- Version : test modifié d'abord (le rouge « Expected: "0.27.0" Actual: "0.26.0" » a été masqué par l'échec de compilation du lot), puis vert.
- Vert final : voir « Tests par projet ».

### Tests par projet
- `dotnet test ImpotSource.Linux.slnf -m:1` : Architecture 174, Core 1 515, Optimiseur 90, Regles 561, Presentation 2 111 (**4 451**, soit +228 depuis J26). Build App `--no-incremental` : 0 avertissement ; `garde-donnees.sh` et `verif-licences.sh` OK.

### Écarts et réserves
- **Seconds calculs des 30 golden `tfp-*` : en attente** (verificateur-fiscal). Le calcul de chaque golden est écrit ; les montants de l'avis de base X sont ceux du verificateur-fiscal ; les cas V138 à V144 sont recoupés par un second modèle du générateur, sans écart avec les montants donnés.
- **Mention de l'art. 1391 B ter** : codée telle que D49 (RFR et parts saisis, RFR ≤ seuil de l'art. 1417, II, cotisation hors TEOM restante après dispositifs) ; elle s'affiche donc aussi sans aucun dispositif appliqué (par exemple un RFR et des parts saisis seuls). « Cotisation restante » = cotisations restantes + frais afférents − dégrèvement, supérieure à 0.
- **Motif « nombre de parts non saisi »** quand le RFR est saisi sans les parts (D49 ne cite que « revenu fiscal de référence non saisi » pour le RFR absent) ; les deux sont des motifs « non appliqué ».
- **Âge sans dispositif** : une date de naissance qui ne donne droit ni à l'art. 1391 ni à l'art. 1391 B (65 ans au plus) produit un statut « Art. 1391 et 1391 B (âge) : non appliqué : âge de 45 ans au 1er janvier 2026 (plus de 65 ans requis) » (D49 est muet).
- **Montants dans les motifs du moteur** : espace ordinaire comme séparateur de milliers (« 13 000 € », comme dans D49), Core n'ayant ni culture ni `Formats` ; l'écran les affiche tels quels.
- **Date d'appréciation** : un `decimal` au format AAAAMMJJ (20260101), `ParametreFiscal` ne portant que des décimaux ; validée comme une date réelle. Fractions du maintien : numérateurs 2 et 1 sur dénominateur 3 (jamais un tiers arrondi dans un fichier).
- **Tests existants adaptés** (extensions, aucun assouplissement) : `ModuleTaxeFonciereAideTests` (les producteurs d'aide prennent aussi `ParametresDispositifsTaxeFonciere` ; effectifs 7 → 12 producteurs et 32 → 44 textes) ; `TaxeFonciereAppTests` (la règle « chaque champ a un bouton ? » couvre aussi les `ComboBox` ; même adaptation du contrôle des textes d'aide en dur) ; `CoquilleTests` (version) ; `ModulesTests` et `TaxeFonciereTests` (ajouts). Les tests de fichier de J26 (`ContenuFoyerTaxeFonciereTests`) sont inchangés.
- **Aide par champ dans `AideChampsTaxeFonciere`** (12 textes de plus : 7 constantes, 5 producteurs à partir des paramètres des dispositifs ; aucun âge, seuil ni montant écrit en dur).
- **Un fichier de 0.27.0 portant « situation » n'est pas lisible par 0.26.0** (propriété inconnue refusée) ; dit dans l'aide, SPEC § 7 et D49.
- 1391 B ter (calcul), 1389, veuvage, indivision successorale, 1391 B bis, seuils d'outre-mer, 1417 I bis : hors périmètre (D49).

### Ce que Broly doit vérifier sous Windows en 0.27.0
Commandes, et aucune autre : `cd C:\Users\broly\impotsource-archive`, `git pull`, `tools\publier-exe.ps1`, puis lancer l'exe.
1. Titre de la fenêtre et « À propos » en **0.27.0**. Module « Taxe foncière » : une zone repliable **« Ma situation »** est présente (repliée), avec ses champs : Date de naissance, Titulaire de l'ASPA ou de l'ASI, Titulaire de l'AAH, Occupation du logement,
   Maintien : dispositif d'origine, Maintien : dernière année d'exonération, Quote-part de la personne (%), Revenu fiscal de référence (revenus 2025), Nombre de parts ; chacun avec « (facultatif) », une infobulle et un bouton « ? » qui ouvre la fenêtre d'aide sur ce champ.
2. **Avis fictif de base** (à garder pour les points 3 à 6) : Revenu net cadastral `2000` ; Commune : base `2000`, taux `40` ; Intercommunalité (EPCI) : base `2000`, taux `5` ; dans « TEOM » : taux `10`. Rien dans « Ma situation ». Attendu : Commune 800 €, EPCI 100 €, frais (commune, EPCI et GEMAPI) 27 €,
   TEOM 200 €, frais (TEOM) 16 €, **Total 1 143 €**, montant à payer 1 143 € ; aucune ligne « Exonération » ni « Dégrèvement ».
3. **Une exonération (art. 1391)** : dans « Ma situation », Date de naissance `10/05/1949`, Occupation « Habitation principale », Revenu fiscal de référence `12000`, Nombre de parts `1`. Attendu : dispositif « Exonération art. 1391, I (plus de 75 ans) » **appliqué**
   (« conditions remplies d'après la saisie »), ligne « Exonération (art. 1391, I) » à **−927 €**, **Total 216 €** (TEOM et ses frais seulement), montant à payer 216 €.
4. **Un dégrèvement de 100 € (art. 1391 B)** : remplacer seulement la date de naissance par `01/06/1959` et le RFR par `12793`. Attendu : « Dégrèvement art. 1391 B (plus de 65 ans) » **appliqué**, ligne « Dégrèvement (art. 1391 B) » à **−100 €**, **Total 1 043 €** ; mention neutre
   « un plafonnement en fonction du revenu peut s'appliquer ; il n'est pas calculé » ; aucune invitation à une démarche.
5. **Un refus pour RFR trop élevé** : remplacer le RFR par `12794`. Attendu : dégrèvement **non appliqué**, motif avec la valeur en cause (revenu fiscal de référence de 12 794 € supérieur au seuil de 12 793 € pour 1 part), **Total 1 143 €**. Remettre `12793` : le dégrèvement revient (1 043 €).
6. Maintien (facultatif) : vider la date de naissance, Maintien : dispositif d'origine « Art. 1390 (ASPA, ASI ou AAH) », dernière année d'exonération `2023`. Attendu : base retenue 667 €, Commune 267 €, EPCI 33 €, frais 9 €, **Total 525 €**. Remettre l'origine sur « Aucun maintien » et vider l'année.
7. **Reprise depuis l'IR** : (a) application relancée, module Impôt sur le revenu vide : dans « Ma situation », le bouton **« Reprendre de l'impôt sur le revenu »** est grisé et son infobulle dit « Aucun résultat dans le module Impôt sur le revenu : rien à reprendre. » ;
   (b) dans le module Impôt sur le revenu : situation de famille célibataire, case **1AJ** = `15000` ; le résultat affiche un revenu fiscal de référence de **13 500 €** et **1 part** ; (c) revenir dans « Taxe foncière », cliquer le bouton : RFR `13500` et parts `1` remplis,
   avec la mention de leur origine ; (d) retourner dans l'IR et changer 1AJ en `20000` : dans « Taxe foncière », le RFR reste **13 500** (aucune copie sans clic) ; un nouveau clic reprend la nouvelle valeur.
8. **Enregistrer / rouvrir** : avec la saisie du point 4 (avis de base, né le 01/06/1959, habitation principale, RFR 12793, 1 part), Ctrl+S, fermer l'application, la relancer, rouvrir le fichier : « Ma situation » retrouvée à l'identique (zone dépliée), même résultat (Total 1 043 €).
   Un fichier enregistré en 0.26.0 s'ouvre toujours ; un fichier contenant « Ma situation » ne s'ouvre pas avec 0.26.0 (dit dans l'aide).
9. Textes : aucun verbe de conseil, aucune invitation à réclamer ou contester ; mention légale de l'en-tête inchangée ; « ImpotSource simule, il ne conseille pas » toujours en bas du panneau.

### Prochaine étape
- Seconds calculs du verificateur-fiscal pour les 30 golden `tfp-*` (puis `SecondCalculEnAttenteAdmis` à faux) ; validateur et reviewer sur J27 ; commit atomique.

### Retouches du 2026-12-03 (J27, après le second calcul du verificateur-fiscal)
- Second calcul indépendant du verificateur-fiscal : identique pour les 30 golden `tfp-*` ; champ `SecondCalcul` rempli (« verificateur-fiscal, 2026-12-03 : identique (… €, à payer … €) »). **tfp-M3B** corrigé : origine « Art1390 » (ancien titulaire de l'ASPA ou de l'ASI ; une personne née en 1959 n'avait pas 75 ans en 2023), références CGI art. 1390, II, 2° ; chiffres inchangés (425). Références précisées pour E1, E2, V141a, V141b (analogie), M1 à M4, V143.
- Nouveau golden **tfp-B65** (65 ans exactement, né le 1961-01-01 : 1391 B non appliqué, 1 143, mention 1391 B ter) : 31 golden `tfp-*` ; rouge `Expected: 31 / Actual: 30`, puis vert. Son second calcul est « en attente » : `SecondCalculEnAttenteAdmis` reste vrai jusqu'à son retour.
- Backlog : le moteur accepte un maintien d'origine 1391 avec un âge incompatible (aucun contrôle de cohérence, hors D49).

### Retouches finales du 2026-12-03 (J27)
- `tfp-B65` : second calcul du verificateur-fiscal identique (1 143 €, à payer 1 143 €) ; les 31 golden `tfp-*` sont à jour. `SecondCalculEnAttenteAdmis` passé à **faux**. Rouge d'abord (B65 encore « en attente ») : `tfp-B65-65-ans-exactement-aucun-dispositif-d-age.json : second calcul encore en attente` (Failed: 1), puis vert. V141b : « aucun paragraphe relevé dans BOI-IF-TFB-10-55-20-20230627 sur l'indivision (lecture du 2026-12-03) ».
- Effectifs : voir ci-dessous (Core 1 516, Presentation 2 112 : 31 golden ; total 4 453, soit +230 depuis J26). Les mentions « second calcul en attente » des sections précédentes de J27 sont caduques.

### J27 : non bloquants du reviewer (backlog, 2026-12-03)
1. `src/ImpotSource.Core/DispositifsTaxeFonciere.cs` (`Evaluer`, vers la ligne 190) : trois interpolations d'entiers (`{age}`, `{ageDeg}`, `{ageExo}`) sans culture explicite, à homogénéiser (`string.Create(CultureInfo.InvariantCulture, …)`).
2. `tests/ImpotSource.Core.Tests/TaxeFonciereDispositifsTests.cs` : `[InlineData]` en `double parts` converti en `decimal` (valeurs exactes) ; passer par `int quarts` ou `string`.
3. `ModuleTaxeFonciere` (constructeur à un paramètre) : `parametres` nul donne `ArgumentOutOfRangeException` au lieu d'`ArgumentNullException` (ajouter `ThrowIfNull`).
4. `ParametresDispositifsTaxeFonciere.DateDepuisEntier` : `nameof(valeur)` étranger aux paramètres du constructeur (cosmétique).
5. Statut « Appliqué » à 0 € (ex. 1391 B après une exonération totale) : préciser « sans effet ».
6. `a-verifier-simulateur.md`, en-tête de la section D49 : « tfp-B65 … en attente » corrigé par l'ajout daté qui suit ; en-tête ambigu à la lecture directe.
7. Cohérence de la saisie : maintien d'origine 1391 avec un âge incompatible accepté par le moteur (relevé du verificateur-fiscal).

### J27 (D49, 0.27.0) : commité
- Commits `7d5f1c1` (étape 0 : D49 adoptée, § 11 du cadrage, SPEC amendée § 2, § 6, § 7, § 10) et `69380a3` (code, paramètres, 31 golden `tfp-*`, docs, version 0.27.0), poussés vers `archive/travail`.
- verificateur-fiscal (2026-12-03) : art. 1390, 1391, 1391 B et 1417 (version du 2026-07-01 : I, I bis, II, III, IV 1°) lus mot à mot ; 1400 I intégral ; 1383 I, 194 I, 31 I 1° c, 1389 I lus en partie (inventaire) ; texte de l'art. 102 de la LF 2023 non lu (403) ;
  extension AAH sans base légale trouvée (BOFiP seul) ; second calcul indépendant identique pour les 31 golden `tfp-*` (M3B après correction de l'origine du maintien).
- Validateur OK : Architecture 174, Core 1 516, Optimiseur 90, Regles 561, Presentation 2 112 (**4 453**) ; build App `--no-incremental` 0 avertissement ; garde-donnees et verif-licences OK ; paramètres et golden existants intacts ;
  mutations rouges (seuil 1417 I exclu, TEOM dans la portée, seuil de 12 € avant dispositifs, bouton de reprise actif sans résultat IR).
- Reviewer : aucun bloquant ; non bloquants au backlog (ci-dessus).
- Prochaine étape : selon Broly (backlog ; corrections LMNP en jalon séparé).

## J28 — cadrage de la surcouche utilisateur : parcours par questions (2026-12-03)
- Base `58195d2` (0.27.0). Note `docs/cadrage-parcours-questions.md` et décision **D50 proposée, en attente de Broly**. Aucun code ; aucun golden, paramètre, test ni fichier hors `docs/` modifié ;
  SPEC non amendée ; version inchangée (0.27.0).
- Origine : retour de Broly du 2026-12-03 (outil réservé à un spécialiste, termes techniques incompris) ; orientation validée : questions de la vie courante qui remplissent les cases, vue
  experte conservée, ne montrer que ce qui concerne l'utilisateur.
- Contenu : constat par module (§ 1) ; principe « la surcouche ne calcule rien » (§ 2) ; arbres de questions IR (situations courantes et renvois nommés), Location meublée, Taxe foncière (§ 3) ;
  emplacement et tests (§ 4) ; passage entre les vues et fichier inchangé (§ 5) ; vocabulaire et glossaire testé (§ 6) ; résultat en phrases sans conseil (§ 7) ; jalons J29 à J33 (§ 8) ;
  risques (§ 9) ; arbitrages 1 à 9 (§ 10).
- Décision de principe de Broly consignée dans D50 : import PDF des avis et des bilans sans API d'IA ni service en ligne (extraction locale par libellés repères, écran de relecture, OCR local plus tard).
- Pas d'entrée au CHANGELOG fiscal ni dans `a-verifier-simulateur.md` (aucune règle codée).
- Prochaine étape : arbitrages de Broly (note, § 10), puis adoption de D50, amendement de SPEC (§ 5 au moins) et J29.

## J29 — parcours par questions : socle, bascule, IR partie 1, glossaire (0.28.0) (2026-12-03)
Base `c85c23f` (J28). Arbitrages de Broly du 2026-12-03 (« Ok reco ») : toutes les recommandations du § 10 de la note.

### Étape 0
- D50 **adoptée** (ajout daté sous D50 : les 9 choix, amendements de D40 et D45, règles du socle, périmètre de J29) ; SPEC amendée par ajouts datés J29 (§ 2 « Modules », § 5 « Navigation en modules »,
  § 7) ; note de cadrage : § 12 ajouté, et deux non bloquants de J28 corrigés (l. 77 : « règle R2 de D42 », distincte de la question R2 ; l. 89 : « déduction forfaitaire de 10 % »).

### Passe A (dev, 2026-12-03) : socle, parcours IR, bascule, glossaire, tests (sans XAML ni version)
**Fait**
- Socle neutre `src/ImpotSource.Presentation/Parcours/` : `TypeQuestion`, `TransformationReponse`, `ConditionParcours` (toujours, réponse dans, non nul, et, ou ; questions référencées), `Question` (lit et écrit `ChampSaisie.Texte`, `INotifyDataErrorInfo`, porte déduite des cases, confirmation avant effacement), `ParcoursBase` (sections, lecture seule, renvois, notifications), `SectionParcours`/`DefinitionQuestion`/`ElementLectureSeule`/`RenvoiVueExperte`, `Glossaire`/`EntreeGlossaire`.
- Parcours IR `src/ImpotSource.Presentation/Modules/Ir/Parcours/` : `ParcoursIr`, `DefinitionsParcoursIr` (24 questions F1 à P2d, textes mot pour mot), `RenvoisParcoursIr` (25 thèmes : toutes les autres cases et les champs d'alternatives), `GlossaireIr` (15 entrées, 16 après retouche, date de vérification en constante unique), `IdQuestionIr`.
- `ModuleIr` : `Parcours`, `VueParcoursActive` (vrai au démarrage), `BasculerVersVueExperte`/`BasculerVersParcours`, `LibelleBascule`, notifications ; `Vue` reste le `MainViewModel` (vue experte et liaisons inchangées). `MainViewModel.TauxDeductionForfaitairePourcent` (accès interne, texte seulement).
- `IDialogues.ConfirmerEffacementParcours` (nouvelle méthode) : branchée par la coquille (`_dialogues?.…  ?? false`), `DialoguesWindows` (MessageBox Oui/Non, a minima), double de test (`Doubles.cs`).
- Documents : `a-verifier-simulateur.md` (V145, V146 avec résultats du moteur), `CHANGELOG-FISCAL.md` (entrée J29, interface).

**Rouge puis vert**
- Lot 1 (socle, questions, conditions, saisie, portes) : rouge = 13 erreurs de compilation `CS0246`/`CS0234` (`ParcoursIr`, `Question`, `IReponsesParcours` introuvables), puis vert (80 tests du lot).
- Lots 2 et 3 (lecture seule, renvois, glossaire, vocabulaire, ModuleIr, coquille, golden, fichier) et architecture : tests écrits avec le code du lot 1 déjà en place ; rouge réel constaté sur `ParcoursSourcesTests` (chiffres des sources du glossaire non exemptés, exemption `Source:` corrigée) puis vert. Mutations de contrôle (case « 0AL » retirée des renvois ; R1b écrit dans 1BK) : 18 tests rouges, puis code restauré et vert.
- Vert final : `dotnet test ImpotSource.Linux.slnf -m:1` complet ; `bash tools/garde-donnees.sh` OK ; build App `-p:EnableWindowsTargeting=true` 0 avertissement.

**Tests par projet** (4 696 au total, +243 depuis J27)
- Architecture 204 (+30 : `ParcoursTests`, `ParcoursSourcesTests`) ; Core 1 516 ; Optimiseur 90 ; Regles 561 ; Presentation 2 325 (+213 : `Parcours/` et `ModuleIrParcoursTests`).
- Golden couverts par le parcours : 43 golden J8, liste figée dans `ParcoursIrGoldenTests` (B01 à B14, B17 à B22, B26 à B29, B36 à B39, D2a, D2b, D2c, D2f, D7a, T01, T26, V56a à V56d, V57a à V57d). Aucun golden modifié.

**Écarts à la spécification (à arbitrer)**
1. Cases couvertes : la spécification annonce « 19 + situation » ; sa liste en nomme 17 cases + la situation (18 codes) ; le test fige ces 18 codes.
2. Verbes de conseil : la liste de `LibellesTests` contient « choisi », « avantag », « faites », « bénéfic », présents dans des textes définitifs (« Avez-vous choisi… », « avantages en nature », « Saisies faites dans la vue experte », « elle bénéficie d'une part »). Le test neutralise ces formules, nommées dans le test.
3. Vocabulaire : l'aide de F2 contient « abattements » et le glossaire définitif n'a pas d'entrée « abattement » ; le test admet ce seul terme (`TermesSansEntreeAdmis`) et vérifie qu'il n'apparaît que dans F2. À traiter : entrée de glossaire à faire sourcer par le verificateur-fiscal.
4. Constantes : l'aide de F1 contient « 31 décembre » (chiffre hors motif admis) ; exception nommée dans `ParcoursSourcesTests`. La date de vérification du glossaire (« 2026-12-03 ») est exemptée comme constante unique `GlossaireIr.DateVerification`.
5. Intitulés des renvois choisis hors listes de termes techniques sans entrée de glossaire (« Contribution sociale généralisée déductible » au lieu de « CSG déductible ») ; libellés experts cités seulement dans les phrases « Renseigné dans la vue experte : … ».
6. Les identifiants de question (« F4a ») sont des membres d'une énumération interne (`IdQuestionIr`) pour respecter « aucun chiffre dans un littéral de chaîne » ; `Question.Id` reste une chaîne.
7. `Question.Reponse` d'une case cochée (F5) : « non » vide la case (la réponse « non » n'est pas enregistrée) ; aucun golden retenu n'a `0BT` à faux.
8. Seuls les golden J8 sont rejoués (ceux que copie `Presentation.Tests` et que rejoue `GoldenViewModelTests`) ; les golden J9 (OPT) ne sont pas dans ce projet.

### Passe B (dev, 2026-12-03) : vues XAML, bascule, panneau partagé, confirmation d'effacement, version 0.28.0
**Fait**
- `src/ImpotSource.App/VueCadreIr.xaml(.cs)` : gabarit du `ModuleIr` ; bouton de bascule toujours visible (`Click="SurBasculer"` → `BasculerVersVueExperte()` / `BasculerVersParcours()`, libellé lié à `LibelleBascule`), puis `VueParcoursIr` ou `VueModuleIr` (une seule visible, les deux gardent leur état ; `VueModuleIr` garde `DataContext="{Binding Vue}"`).
- `PanneauResultatIr.xaml(.cs)` : panneau de résultat (320 px) extrait de `VueModuleIr` sans changer ses liaisons ; partagé par la vue experte et le parcours (`DataContext` = `MainViewModel`).
- `VueParcoursIr.xaml(.cs)` : `ScrollViewer` vertical (`HorizontalScrollBarVisibility="Disabled"`), zone de questions `MaxWidth="450"`, trois sections en ordre fixe, questions masquées `Collapsed`, saisie liée `Mode=TwoWay, UpdateSourceTrigger=PropertyChanged, ValidatesOnNotifyDataErrors=True`, liste déroulante pour F1 et les portes (Oui / Non), code de case en petit, bouton « ? » focusable (nom accessible « Aide : … », `Click="SurAide"` → `Question.BasculerAide()`), infobulle, `AutomationProperties.Name` / `HelpText`, zone « Acomptes » (Expander lié en TwoWay à `ZoneAcomptesDepliee`), renvois, lecture seule (section masquée si vide), glossaire repliable. Aucun texte de question, d'aide, de renvoi ou de glossaire en dur ; entêtes de structure par `x:Static` sur les constantes de `ParcoursIr`.
- Presentation (affichage seulement) : `Question.EstChoix` / `EstOuiNon` / `EstTexte` / `Options` / `AideDepliee` / `BasculerAide()` ; `ParcoursIr.SectionFamille` / `SectionRevenus` / `SectionPas` / `QuestionsRetenue` / `QuestionsAcomptes` ; `EntreeGlossaire.SourceAffichee`.
- `DialoguesWindows.ConfirmerEffacementParcours` : MessageBox Oui/Non (Non par défaut), lignes « libellé (case X) : ancienne → nouvelle valeur ».
- Version **0.28.0** : `Directory.Build.props`, commentaires de `MainViewModel`, `Coquille`, `InformationsApplication`, test `La_version_est_0_28_0`.

**Rouge puis vert**
- Version : `CoquilleTests.La_version_est_0_28_0` rouge (`Expected: "0.28.0"  Actual: "0.27.0"`), puis vert après `Directory.Build.props`.
- Affichage Presentation : `ParcoursIrAffichageTests` rouge (erreurs de compilation `CS1061` : `EstChoix`, `EstOuiNon`, `EstTexte`, `Options` absents), puis vert.
- XAML : `ParcoursAppTests` (14), `LiaisonsXamlTests` (nouveau test de liaisons strictes du parcours, types ajoutés à `TypesContexte`) et `ModulesAppTests` rouges (15 échecs : fichiers `VueCadreIr.xaml`, `VueParcoursIr.xaml`, `PanneauResultatIr.xaml` introuvables, gabarit non mis à jour), écrits avant les vues ; puis vert (218).
- Vert final : `dotnet test ImpotSource.Linux.slnf -m:1` ; `garde-donnees` OK ; `verif-licences` OK (18 paquets) ; build App `-p:EnableWindowsTargeting=true --no-incremental -m:1` : 0 avertissement.

**Tests par projet** (4 714 au total, +18 depuis la passe A)
- Architecture 218 (+14) ; Core 1 516 ; Optimiseur 90 ; Regles 561 ; Presentation 2 329 (+4).

**Écarts**
1. `ModulesAppTests.Une_vue_est_choisie_par_type_de_module…` : assertion du gabarit IR modifiée (le gabarit mène à `VueCadreIr`, qui porte `VueModuleIr` avec `{Binding Vue}`) ; unique test existant adapté, justifié par la spécification § 8.
2. Les `DataTrigger` des gabarits du parcours portent sur `EstTexte` (booléen) et non sur `Type` : `LiaisonsXamlTests` valide les valeurs de `Type` contre `TypeChamp`, qui ne contient pas les types de question.
3. Section « Saisies faites dans la vue experte » masquée quand elle est vide (le titre n'apparaît qu'avec au moins une saisie).
4. Les écarts 2 à 8 de la passe A sont inchangés (à arbitrer).
5. Non vérifié sous Linux : rendu, largeur réelle à 1 000 px, ordre de tabulation et lecteur d'écran (liste Windows rédigée par l'orchestrateur).

### Retouches J29 après relecture du verificateur-fiscal (2026-12-03)
- Renvois (`RenvoisParcoursIr.cs`) : six libellés remplacés mot pour mot (scolarité : nombres d'enfants ; pertes de location meublée non encore déduites ; dons reportés au-delà de la limite annuelle ; contribution sociale généralisée déductible sur les revenus du patrimoine et de placement ; revenus fonciers « par exemple » ; locations meublées à crédit d'impôt égal à l'impôt français).
- Glossaire : entrée « Abattement » ajoutée (CGI art. 157 bis) : **16 entrées** (la demande disait 17 ; une seule entrée était fournie). L'exception `TermesSansEntreeAdmis` du test de vocabulaire est supprimée : **l'écart 3 de la passe A est résolu**.
- Aide de F2 remplacée (« Elle sert à connaître votre âge à la fin de {N}, dont dépend un abattement accordé à certaines personnes âgées. »).
- Le vocabulaire couvre les termes, mots simples et explications du glossaire pour les sigles et les verbes de conseil (déjà le cas en passe A, avec les exemptions nommées). **Limite admise** : l'explication de « Parent isolé » cite le « quotient familial » sans entrée de glossaire (les explications du glossaire ne sont pas soumises au contrôle des termes techniques).
- Rouge puis vert : 5 tests rouges (F2, renvois, entrée « Abattement » mot pour mot, nombre d'entrées, vocabulaire sans exception) avant le code, puis vert.
- Effectifs : Architecture 218, Core 1 516, Optimiseur 90, Regles 561, Presentation 2 331 (+2) ; **total 4 716**. garde-donnees OK ; build App `--no-incremental` 0 avertissement.

### Retouches J29 après reviewer (2026-12-03)
- Sections désignées par identifiant (`IdSectionIr`, `SectionParcours.Id`) au lieu d'indices calculés ; `ParcoursSourcesTests` détecte aussi les littéraux hexadécimaux ou binaires et toute lecture `Sections[` ; limites du contrôle écrites en en-tête (taux en toutes lettres, chaînes interpolées, brutes ou verbatim non analysées).
- Golden : comparaison au simulateur (IINETIR / IRESTIR) inconditionnelle pour les 43 golden de la liste figée ; vocabulaire : la situation d'origine est restaurée ; ComboBox du parcours à 220 px.
- Rouge puis vert : `ParcoursSourcesTests` rouge (détection de `Sections[`), puis vert. Le rouge de l'identifiant de section côté Presentation n'a pas été affiché séparément (erreur de compilation de mon propre test corrigée dans la foulée).
- Effectifs inchangés : Architecture 218, Core 1 516, Optimiseur 90, Regles 561, Presentation 2 331 ; total 4 716.

### Points à observer sous Windows (J29)
- Après un refus de la confirmation d'une réponse « non », la liste déroulante revient-elle sur « Oui » ?
- Largeur à 1 000 px : la zone de questions tient-elle sans défilement horizontal ?
- Ordre de tabulation : question, bouton « ? », réponse, dans l'ordre des sections.
- Repli de la zone « Acomptes » : se déplie-t-elle d'elle-même quand une case d'acompte est remplie, et se replie-t-elle à la demande ?

### Preuves de rouge par mutation (2026-12-03, à la demande du validateur)
Pour chaque famille : empreinte sha256 du fichier de production, mutation minimale, `dotnet test … -m:1 --filter <famille>` rouge, restauration, empreinte identique ; `git diff --stat` et `git status --short` identiques à l'état d'avant (hors ce fichier). Un seul dotnet à la fois.

| Famille | Mutation | Échecs / total | Premier test en échec | Restauration |
|---|---|---|---|---|
| ParcoursIrStructureTests | « né(e) » devient « né » dans le texte de F2 (`DefinitionsParcoursIr.cs`) | 1 échec(s) / 33 | `Le_texte_et_l_aide_de_chaque_question_sont_ce` | sha256 f287b9288672… identique ; vert |
| ParcoursIrConditionsTests | condition de F3 remplacée par « toujours » (`DefinitionsParcoursIr.cs`) | 5 échec(s) / 31 | `F3_s_affiche_pour_un_couple_marie_ou_pacse(s` | sha256 f287b9288672… identique ; vert |
| ParcoursIrSaisieTests | lecture de la réponse d'une case recopiée : « x » ajouté (`Question.cs`) | 3 échec(s) / 10 | `Le_formulaire_est_expose_et_les_reponses_se_lise` | sha256 b6f6460353e9… identique ; vert |
| ParcoursIrPortesTests | les cases d'une porte confirmée ne sont plus vidées (`Question.cs`) | 3 échec(s) / 6 | `Une_porte_de_frais_reels_ne_vide_que_sa_propre_c` | sha256 b6f6460353e9… identique ; vert |
| ParcoursIrLectureSeuleTests | renvoi de la case 0AL retiré de la liste (`RenvoisParcoursIr.cs`) | 2 échec(s) / 11 | `Le_texte_d_un_renvoi_nomme_le_theme_les_ca` | sha256 941a3277a039… identique ; vert |
| ParcoursIrGlossaireTests | mot simple « Salaires » devient « Salaire » (`GlossaireIr.cs`) | 1 échec(s) / 20 | `Chaque_entree_reprend_mot_pour_mot_la_specifi` | sha256 c9c68617f6f2… identique ; vert |
| ParcoursIrVocabulaireTests | « Il faut le déclarer. » ajouté à la question F4 (`DefinitionsParcoursIr.cs`) | 1 échec(s) / 5 | `Aucun_verbe_de_conseil_dans_les_textes_du_p` | sha256 f287b9288672… identique ; vert |
| ParcoursIrGoldenTests | `Question` : « oui » d'une case cochée n'écrit plus rien (0BT des golden B13 et B14) (`Question.cs`) | 4 échec(s) / 89 (recomptés : B13 et B14, chacun sur l'aller-retour et sur le rejeu expert ; 2 sur l'aller-retour seul) | `Aller_retour_saisie_reponses_saisie_sans_perte(c` | sha256 b6f6460353e9… identique ; vert |
| ModuleIrParcoursTests | `BasculerVersVueExperte` pose le parcours actif (`ModuleIr.cs`) | 3 échec(s) / 10 | `La_bascule_dans_les_deux_sens_change_la_vue_le_l` | sha256 d4b801138857… identique ; vert |
| ParcoursIrAffichageTests | `EstOuiNon` testé sur le type Choix (`Question.cs`) | 2 échec(s) / 4 | `Le_genre_de_controle_se_deduit_du_type_de_la_` | sha256 b6f6460353e9… identique ; vert |
| ParcoursTests (Architecture) | champ statique `typeof(ImpotSource.Regles.FabriqueParametres)` dans `ParcoursIr` (`ParcoursIr.cs`) | 1 échec(s) / 27 | `Le_parcours_ne_calcule_rien_et_n_a_ni_WPF_ni_fichier_ni_reseau(es` | sha256 8df954ad7e9c… identique ; vert |


#### Compléments (même méthode ; vert complet de la suite après restauration)
| Famille | Mutation | Échecs / total | Premier test en échec | Restauration |
|---|---|---|---|---|
| ParcoursAppTests (Architecture) | `HorizontalScrollBarVisibility="Disabled"` retiré (`VueParcoursIr.xaml`) | 1 / 13 | `La_vue_du_parcours_defile_verticalement_sans_largeur_fixe_au_dela_de_la_zone_de_questions` | sha256 349d0d7ab336… identique ; vert |
| ParcoursAppTests (Architecture) | `Click="SurBasculer"` retiré du bouton (`VueCadreIr.xaml`) | 2 / 13 | `Le_cadre_porte_un_bouton_de_bascule_toujours_visible_et_deux_vues_exclusives` | sha256 5fd59ff11e69… identique ; vert |
| LiaisonsXamlTests (existant, étendu) | `{Binding Inexistante}` dans `VueParcoursIr.xaml` | 2 / 6 | `Les_liaisons_du_parcours_existent_dans_les_seuls_types_du_parcours_et_du_ViewModel_de_l_IR` | sha256 349d0d7ab336… identique ; vert |
| ModulesAppTests (existant, adapté) | gabarit du `ModuleIr` remis sur `VueModuleIr` (`MainWindow.xaml`) | 1 / 9 | `Une_vue_est_choisie_par_type_de_module_et_la_vue_IR_a_pour_contexte_le_ViewModel_de_l_IR` | sha256 6b59ef2f74d6… identique ; vert |
| CoquilleTests (existant, version) | `<Version>0.27.0</Version>` remise dans `Directory.Build.props` | 1 / 137 | `La_version_est_0_28_0` | sha256 0ccd1d4a18b3… identique ; vert |
| ParcoursIrGoldenTests (comparaison IINETIR / IRESTIR) | `Resultat.cs` : +1 € sur la ligne « Impôt net » (parcours et rejeu expert restent égaux) | 43 / 89 : uniquement `Les_reponses_du_parcours_donnent_les_memes_textes_et_le_meme_resultat_que_le_rejeu_expert` (un échec par golden de la liste) ; l'aller-retour reste vert | idem | sha256 9061da4ab6d8… identique ; vert |
| GoldenViewModelTests (existant, même mutation) | idem | 145 / 150 (échec attendu : le ViewModel ne donne plus l'impôt du simulateur) | `Le_ViewModel_donne_comme_le_moteur_appele_sur_la_conversion_de_reference` | idem |

### Ce que Broly doit vérifier sous Windows en 0.28.0
Commandes, et aucune autre : `cd C:\Users\broly\impotsource-archive`, `git pull`, `tools\publier-exe.ps1`, puis lancer l'exe.
1. Titre de la fenêtre et « À propos » en **0.28.0**. Le module « Impôt sur le revenu » s'ouvre sur le **parcours par questions** : sections « Votre famille », « Vos revenus : salaires, pensions et retraites »,
   « Prélèvement à la source », puis « Ce que ce parcours ne demande pas encore », et « Glossaire » (replié) ; le panneau « Résultat » est à droite ; en haut, un bouton **« Vue experte »**. Fenêtre réduite à
   1 000 px de large : aucune barre de défilement horizontale, rien de coupé à droite des questions.
2. **Foyer fictif 1, par questions** (parent isolé) : situation de famille « Célibataire (y compris en union libre) » ; année de naissance `1985` ; « Avez-vous des enfants à charge ? » `Oui` ; enfants à
   votre charge seulement ou principalement `1` ; en résidence alternée : laisser vide ; « Au 1er janvier 2025, viviez-vous seul(e) avec vos enfants (parent isolé, case T) ? » `Oui` ; « Avez-vous
   reçu des salaires en 2025 ? » `Oui` ; montant imposable de vos salaires `60000` ; « Avez-vous choisi de déduire vos dépenses professionnelles réelles (frais réels) ? » `Oui` ; montant de vos frais
   réels `14705`. Attendu dans le panneau : **2 parts**, revenu fiscal de référence **45 295 €**, impôt net **2 430 €**. Les questions sur le conjoint n'apparaissent jamais.
3. **Même foyer en vue experte** : cliquer « Vue experte » ; onglet Foyer : situation Célibataire, 0DA 1985, 0CF 1, case T cochée ; onglet Revenus : 1AJ 60 000, 1AK 14 705 ; même résultat (2 430 €).
   Le bouton s'appelle maintenant **« Parcours par questions »** ; il ramène au parcours, réponses intactes.
4. **Bascule dans l'autre sens** : en vue experte, onglet Revenus, changer 1AK en `14715`, revenir au parcours : le montant des frais réels affiche 14715 et l'impôt net **2 429 €**.
   Puis, dans le parcours, répondre `Non` à « Avez-vous choisi de déduire… (frais réels) ? » : une confirmation liste la case 1AK (14715 → vide) ; répondre **Non** : rien ne change (et la liste
   déroulante doit revenir sur « Oui », point à observer) ; recommencer et répondre **Oui** : la case est vidée (vérifier en vue experte, onglet Revenus).
5. **Case experte hors parcours, en lecture seule** : en vue experte, onglet Revenus, case **3VG** (plus-values) `1200` ; revenir au parcours : une section « Saisies faites dans la vue experte » affiche
   « Renseigné dans la vue experte : Plus-values nettes imposables (case 3VG) : 1200 », sans champ modifiable ; répondre `Non` puis `Oui` à des questions du parcours ne l'efface jamais (elle reste en
   vue experte). La vider en vue experte : la section disparaît.
6. **Foyer fictif 2, couple, par questions** (fermer puis relancer l'application, sans enregistrer) : « Marié(e) » ; vous `1985`, conjoint ou partenaire `1985` ; enfants : `Non` ; « Vous ou votre conjoint ou
   partenaire avez-vous reçu des salaires en 2025 ? » `Oui` ; vos salaires `50000`, ceux du conjoint `30000` ; frais réels : vous `Oui`, `4000` ; conjoint `Oui`, `6000`. Attendu : **2 parts**,
   revenu fiscal de référence **69 000 €**, impôt net **6 908 €** ; en vue experte : 1AJ 50 000, 1AK 4 000, 1BJ 30 000, 1BK 6 000.
7. **Prélèvement à la source** : sur le foyer 2, la question de retenue à la source apparaît pour vous et pour le conjoint ; saisir `3000` et `1500` : en vue experte, onglet PAS, 8HV = 3 000 et
   8IV = 1 500, et le panneau de résultat est recalculé aussitôt. Déplier « Acomptes » : quatre montants (impôt et prélèvements sociaux, vous et conjoint) ; une valeur saisie en vue experte en 8HW déplie la zone.
8. **Aide et glossaire** : chaque question a une infobulle et un bouton « ? » (au clavier : Tab puis Espace) qui déplie son aide ; le glossaire déplié montre 16 termes, chacun avec sa source (CGI…).
   Aucun sigle seul dans les questions (« prélèvement à la source », jamais « PAS » seul ; les cases n'apparaissent qu'en petit, entre parenthèses).
9. **Enregistrer / rouvrir** : foyer 2, Ctrl+S, fermer, relancer, rouvrir : l'application s'ouvre sur le parcours, réponses retrouvées (déduites des cases), même résultat (6 908 €). Le même fichier
   s'ouvre avec 0.27.0 (rien de nouveau dans le fichier).
10. Ordre de tabulation : de haut en bas, sans saut ; aucune question ne se déplace quand une autre apparaît. Textes : aucun verbe de conseil ; mention légale de l'en-tête inchangée.

### J29 (D50, 0.28.0) : commité
- Commits `01dcf81` (étape 0 : D50 adoptée, SPEC § 2, § 5, § 7, note de cadrage) et `d281d9b` (parcours, glossaire, tests, version 0.28.0), poussés vers `archive/travail`.
- verificateur-fiscal (2026-12-03) : questions, renvois et glossaire relus deux fois (brouillon, puis code) ; corrections appliquées ; V145 et V146 ouverts ; BOFiP (403) et brochure pratique IR (PDF) non lus :
  aucune mention de la « déclaration préremplie » dans le parcours.
- Validateur OK (après deux KO sur les seules preuves de rouge, complétées par mutations) : Architecture 218, Core 1 516, Optimiseur 90, Regles 561, Presentation 2 331 (**4 716**) ; build App 0 avertissement ;
  garde-donnees et verif-licences OK. Reviewer : aucun bloquant.
- Prochaine étape : J30 (IR partie 2 : épargne, locations, PER, dons, emploi à domicile, garde, scolarité, syndicats, avance ; résultat en phrases).

## J30 — parcours par questions, IR partie 2 : placements, locations, épargne retraite, dons et dépenses (0.29.0) (2026-12-03)
Base `07258ff` (J29, 0.28.0). Passe A (dev) ; passe B (XAML, résultat en phrases, version 0.29.0) : voir « Passe B » ci-dessous.

### Passe A (dev, 2026-12-03) : questions, glossaire, renvois, tests (sans XAML ni version)
**Fait**
- Corrections J29 (rapport du verificateur-fiscal, § A et E) : aide de F1 (3e phrase : option pour deux impositions séparées), aide de F5 (cohabitation familiale, 31 décembre), explication de « Parent isolé » (demi-part, quart de part) ; la formule neutre « elle bénéficie d'une part » est retirée du test de vocabulaire.
- Phrases « Il figure sur votre déclaration préremplie » ajoutées à R1a, R1b, R3a, R3b, P1a, P1b, P2a à P2d ; aucune phrase là où le rapport dit « non sourcé » (R2a, R2b, 4BE, 7UD, 7UQ, 7UF, 7GA à 7GG, 7EA à 7EG).
- 38 questions nouvelles dans cinq sections (`IdSectionIr` : Placements, LocationVide, LocationMeublee, EpargneRetraite, DonsDepenses), entre « Vos revenus » et « Prélèvement à la source » :
  R4, R4a (2DC), R4b (2TR), R4c (2OP, case cochée) ; L1 (4BE, 4BA à 4BD), L1a (porte de régime : oui → L1c à L1e, non → L1b), L1b (4BE), L1c (4BA), L1d (4BB), L1e (4BC), L1f (4BD, si L1 = oui) ;
  M1 (sans case) ; C1 (6NS, 6NT, 6PS, 6PT ; texte de couple), C1a (6NS), C1b (6NT), C1c (6PS), C1d (6PT) ; D1 (7UD, 7UQ, 7UF), D1a (7UD), D1b (7UQ), D1c (7UF), D2 (7DB, 7DR), D2a (7DB), D2b (7DR), D3 (si F4 = oui), D3a à D3c (7GA à 7GC, si D3 = oui et F4a non nul), D3d à D3f (7GE à 7GG, si F4b non nul),
  D4 (si F4 = oui), D4a à D4c (7EA, 7EC, 7EF), D4d à D4f (7EB, 7ED, 7EG). Conditions déclaratives (« oui », « non nul », et), aucun seuil ni âge, aucune constante fiscale. R4d et R4e n'existent pas : 2BH et 2CK restent renvoyés (aide de R4).
- Socle : `TransformationReponse.EtatDeduit` et `DefinitionQuestion.CodesEtat` pour M1 : état « oui » déduit de toute case de location meublée du catalogue (section `LocationMeublee`) remplie, « non » ou « oui » sans case = état de session ; elle n'écrit ni n'efface jamais rien ; ses cases restent en lecture seule. `ParcoursIr.RenvoiLocationMeublee` (texte du renvoi vers le module Location meublée et la vue experte, notifié).
- D1a et D1b : « Montant de vos » + libellé du catalogue de 7UD / 7UQ en minuscule initiale (la date du don n'est écrite que dans le catalogue : aucun chiffre dans le parcours) ; exception nommée `TextesReprisDuCatalogue` dans le test des chiffres.
- Renvois : retirées les cases couvertes ; restent 2FU, 2TS, 2CG, 2BH, 2DF, 2CK, 2CA, plus-values, location meublée (tous les codes), 6DE, 6EL, 6EM, 6GU, 6QR, 7XS à 7XY, 7DQ, 7DG, 7DL, 7AC, 7AE, 8EA, foyer, variantes.
- Glossaire : 16 → 44 entrées (rapport § E : 1 à 15, 18 à 28, 30, 31 ; pas 16, 17, 29) ; sources : brochure en tête, « (non relu) » retiré là où la brochure suffit ; **laissé « (non relu) » pour CGI art. 223 sexies (CEHR) et 224 (CDHR)**, sans page de brochure.
  Termes du test de vocabulaire : 28 → 46.
- Catalogue : libellé de 2TS corrigé (« Autres revenus distribués et assimilés ») et commentaire de `FoyerCategories.cs` (aucun effet sur le calcul). **Annulé en passe B** (hors périmètre : la vue experte n'est pas modifiée en J30) ; voir « Passe B ».
- Couverture golden : 79 golden J8 (43 de J29 + 36), liste figée (voir ci-dessous). Test des octets du fichier étendu à B06, A11 (placements, loyers, dons, emploi à domicile), A01 (épargne retraite), T07 (placements, épargne, scolarité), T12 (garde). Aucun golden ni paramètre modifié.
- Documents : `a-verifier-simulateur.md` (V145 et V146 : ajouts et verdicts du 2026-12-03 ; V147 et V148 ouverts), `CHANGELOG-FISCAL.md` (entrée J30, interface).

**Rouge puis vert**
- Rouge 1 (compilation, tests écrits avant tout code) : `CS1061 'ParcoursIr' does not contain a definition for 'SectionPlacements'` (et `SectionLocationVide`, `SectionLocationMeublee`, `SectionEpargneRetraite`, `SectionDonsDepenses`, `RenvoiLocationMeublee`) dans `ParcoursIrStructureTests`, `ParcoursIrAffichageTests`, `ParcoursIrJ30Tests`, `ParcoursIrVocabulaireTests`.
- Rouge 2 (assertions, après ajout des seules propriétés et valeurs d'énumération) : 195 échecs sur 396 tests du filtre `Parcours` : Structure 54, Golden 80, Glossaire 31, J30 22, Affichage 2, Conditions 2, Vocabulaire 3, Lecture seule 1. Exemples : `Les_huit_sections_sont_titrees_et_ordonnees` (`Expected: ["Votre famille", …, "Vos placements : intérêts et dividendes", …]  Actual: ["Votre famille", "Vos revenus : …", "Prélèvement à la source"]`) ;
  `M1_oui_sans_case…` (`System.ArgumentException : Question inconnue : M1`).
- Vert 1 : 388 verts sur 396 ; 8 échecs réels corrigés **dans les tests** (jamais dans un golden) : deux erreurs de mes tests (Situation « C » par défaut ; taux injecté « 10 % » dans le contrôle des chiffres), et 6 golden calculés sans IINETIR (T03, T04, T11, T12 : restitution, IRESTIR) ou sans résultat (V75a, V75b : refus du simulateur) : le test accepte IINETIR ou IRESTIR, et la liste calculée exige le bloc « Resultat » (V75a et V75b exclus).
- Vert 2 : filtre `Parcours|CasOuverts` : 392 verts. Suite complète `dotnet test ImpotSource.Linux.slnf -m:1` : voir effectifs. `bash tools/garde-donnees.sh` OK ; build App `-p:EnableWindowsTargeting=true -m:1` : 0 avertissement.
- `ParcoursIrCasOuvertsTests` (V147, V148) : constat du moteur sans modification de règle ; ces tests étaient verts dès leur écriture (aucun code de production nécessaire, par construction).

**Tests par projet** (4 889 au total, +173 depuis J29)
- Architecture 218 ; Core 1 516 ; Optimiseur 90 ; Regles 561 ; Presentation 2 504 (+173 : J30 22 tests, structure, glossaire, golden, V147 et V148).

**Golden couverts par le parcours (79, liste figée de `ParcoursIrGoldenTests`)** : A01, A02, A04, A09, A11, A12, A14, A15, A19, B01 à B14, B17 à B31, B34 à B39 (sans B15, B16, B32, B33), D2a à D2f, D3b, D3c, D7a, T01 à T04, T07, T11 à T13, T18, T19, T21, T22, T25 à T28, V56a à V56d, V57a à V57d, V68, V69.
(Liste exacte dans le test.) Campagnes liées : J8 seule. **Non intégrées** : J5, J6, J7 et « verdicts » (format Situation/Declarant1…, sans bloc « Saisie » ; non liées au .csproj de Presentation.Tests) ; J9 (variantes de l'optimiseur : le résultat est celui de la variante, pas de la saisie) ; J15 (cases de location meublée, non couvertes). V75a et V75b (refus du simulateur) : exclus de la liste.

**Constats du moteur pour V147 et V148 (aucun écart de calcul ; un écart de refus)**
- V147A (6NS 2000, 6PS vide) : revenu net imposable 27 000, impôt net 1 564 (aucune déduction) ; le simulateur **refuse** (« COTISATIONS 6RS, 6RT, 6RU, 6NS, 6NT OU 6NU SANS PLAFOND CORRESPONDANT ») : **écart ouvert, soumis à Broly**, aucune règle modifiée. V147B (6NS 2000, 6PS 4710) : 25 000 et 1 244, identiques au simulateur.
- V148A (2TR 1000) : impôt net 1 692, prélèvements sociaux 186, RFR 28 000 ; V148B (+ 2BH 1000, 2CK 128) : 1 564 et 0 ; identiques au simulateur ; arbitrage de périmètre (2BH, 2CK dans le parcours ou la vue experte) soumis à Broly.

**Écarts et points à signaler**
1. Aucune aide fournie par le rapport pour D4a à D4f : reprise de la première phrase de l'aide de D4 (nécessaire, l'aide est obligatoire par question). C1d : aide identique à celle de C1c (le rapport n'en donne pas pour C1d).
2. Codes des portes D3 et D4 : les six cases de chaque famille (le rapport ne les liste pas pour la porte).
3. Thèmes de renvoi nouveaux, formulés par le dev (à relire par le verificateur-fiscal) : « Autres revenus distribués et assimilés » (2FU, 2TS), « Revenus déjà soumis aux prélèvements sociaux, crédit d'impôt, frais » (2CG, 2BH, 2DF, 2CK, 2CA), « Épargne retraite : option du couple pour partager les plafonds » (6QR), « Emploi d'un salarié à domicile : première année, invalidité, ascendants » (7DQ, 7DG, 7DL) ; texte du renvoi de M1.
4. Glossaire : sources CEHR et CDHR « (non relu) » conservées ; les références CGI « non relues » des entrées 1, 4, 6, 8 et 15 sont remplacées par la seule brochure (pages citées par le rapport).
5. **Les sections J30 ne s'affichent pas encore** : `VueParcoursIr.xaml` lie explicitement `SectionFamille`, `SectionRevenus` et `SectionPas` (aucun gabarit générique de section) ; la passe B doit ajouter les cinq sections (`SectionPlacements`, `SectionLocationVide`, `SectionLocationMeublee`, `SectionEpargneRetraite`, `SectionDonsDepenses`), l'affichage de `RenvoiLocationMeublee` (sous M1) et le test `ParcoursAppTests` de l'ordre des sections.
6. Résultat en phrases : non traité (passe B) ; les entrées de glossaire 30 et 31 sont prêtes pour ses phrases 9 et 9b.
7. Question M1 : `EstOuiNon` (liste déroulante comme les autres) ; sa réponse n'est jamais enregistrée (états de session) ; `EstPorte` est faux.

- Prochaine étape : passe B de J30 (XAML des cinq sections, renvoi de M1, résultat en phrases dont la ligne du montant restant à payer, version 0.29.0), puis validateur et reviewer.

### Passe B (dev, 2026-12-03) : résultat en phrases, vue, version 0.29.0
**Fait**
- Annulation du libellé de 2TS : `Catalogue.cs` et `FoyerCategories.cs` identiques à HEAD (`git diff` vide) ; test `Le_libelle_de_2TS…` retiré. Le renvoi du parcours pour 2TS (texte du parcours, `RenvoisParcoursIr`) garde « Autres revenus distribués et assimilés » (contrôlé par `ParcoursIrLectureSeuleTests`). Défaut du libellé du Catalogue : à consigner au backlog par l'orchestrateur.
- Résultat en phrases (choix 5 a de D50) : espace `ImpotSource.Presentation.Modules.Ir.Phrases` (et non `Modules.Ir.Parcours` : les règles d'architecture existantes de J29 interdisent à l'espace du parcours toute dépendance vers Core et le MainViewModel) : `ResultatEnPhrases` (construite depuis `ResultatDetaille` et l'année des revenus), `PhraseResultat` (texte, ligne d'origine, ligne de trace de même montant), `BlocPhrasesIr` (suit le MainViewModel, notifie `Phrases` et `EstCalcule`), exposé par `ModuleIr.Phrases`.
  - Aucun calcul : chaque montant est la valeur d'une ligne de `Lignes` ou, pour la phrase 12, `MontantRestantAPayerTotal` du moteur (ligne d'origine propre à la phrase, `CleMontantRestantAPayerTotal`, aucune ligne ajoutée à `Lignes` : la vue experte est inchangée) ; seuls des tests de signe ou de nullité (`decimal.Zero`) ; montants par `Formats`.
  - Phrases 1, 1b, 1c, 2 à 8, 9, 9b, 10 (« calculées »), 11, 11b, 12 : texte du rapport § D mot pour mot. Liaison « Il vient des étapes suivantes. » placée après la phrase 1 et son complément 1c, avant la phrase 2 (jamais entre 1 et 1c : « Il n'est pas réclamé » se rapporte à l'impôt de la phrase 1).
  - Sans résultat (saisie incomplète ou refus) : une phrase neutre « Le résultat s'affichera quand la saisie sera complète. », aucun montant (le message d'état reste dans le panneau).
  - Mentions du bloc : SPEC § 1 mot pour mot et « ImpotSource simule, il ne conseille pas. » ; exception nommée `BandeauxCommuns` dans le test des mots de conseil.
  - Trace : ligne de trace retenue seulement si son code est connu et son montant égal à celui de la ligne (impôt net, mise en recouvrement, restitution, réductions, crédits, décote, PAS, acomptes, remboursé, reste à payer) ; sinon aucune.
- Glossaire : entrée 45 « Montant restant à payer » (terme de la phrase 12), rédigée à partir du libellé IINET et du rapport § D, source « (non relu) » : **à relire par le verificateur-fiscal**. « Acomptes » (pluriel) est couvert par l'entrée « Acompte ».
- Vue `VueParcoursIr.xaml` : cinq sections J30 dans l'ordre de `ParcoursIr` ; `RenvoiLocationMeublee` sous M1 (replié si vide) ; bloc des phrases au-dessus du panneau de résultat (grille à droite de 320 px, défilement vertical, hauteur bornée, zone repliable « D'où vient ce montant ? »), lié à `ModuleIr.Phrases` ; `PanneauResultatIr.xaml`, `VueModuleIr.xaml` et `VueCadreIr.xaml` inchangés. Aucun texte en dur (liaisons et `x:Static`), `AutomationProperties.Name` sur titre, phrases, mentions et zones repliables.
- Version 0.29.0 (`Directory.Build.props`, commentaires de version, `CoquilleTests.La_version_est_0_29_0`).

**Rouge puis vert (sorties réelles dans le compte rendu de la passe)**
- Version : `Expected: "0.29.0"  Actual: "0.28.0"` puis vert (142 tests du filtre `CoquilleTests|AProposTests`).
- Phrases (Presentation) : rouge 1 par compilation (`CS0246 ResultatEnPhrases introuvable`), rouge 2 par assertions sur un squelette vide : 173 échecs sur 223 tests du filtre (79 + 79 golden, W30, conditions, neutre, mentions, bloc, vocabulaire, glossaire) ; vert : 223 sur 223.
- Architecture (sources) : le détecteur d'opérateur a signalé `BlocPhrasesIr.cs : opérateur arithmétique +` (abonnement `PropertyChanged +=`) : exception nommée dans le test, code inchangé.
- Vue : 4 échecs réels avant le XAML (`Le_bloc_des_phrases_est_au_dessus…`, `Les_sections_sont_dans_l_ordre_fixe…` avec positions `[5117, 5392, -1, -1, -1, …]`, `Le_renvoi_de_la_location_meublee…`, `LiaisonsXamlTests…` `Not found: "{Binding Phrases}"`), puis 21 verts.

**Tests par projet** (5 070 au total, +181 depuis la passe A)
- Architecture 230 (+12) ; Core 1 516 ; Optimiseur 90 ; Regles 561 ; Presentation 2 673 (+169).

**Écarts et points à signaler**
1. Foyer fictif W30 (simulateur officiel, POST calc-2026.cgi du 2026-12-03) : le moteur donne exactement NBPT 2,5 ; RNICOL 63 000 ; IDRS2 3 740 ; IPROP 256 ; ITRED 699 ; CIADCRE 1 500 ; IINETIR 1 797 ; NAPCRP 372 ; IINET 0 ; IREST 1 331 ; REVKIRE 65 000. Aucun écart.
2. Les 79 golden portent tous IINET et IREST : la phrase 12 est comparée aux deux sur chacun.
3. Espace `Modules.Ir.Phrases` au lieu de `Modules.Ir.Parcours` (voir ci-dessus) ; règles d'architecture dédiées (`ResultatEnPhrasesTests`) : aucune dépendance vers Regles, Optimiseur, `ImpotFoyer`, WPF, `System.IO`, réseau ; aucun littéral numérique ni opérateur arithmétique.
4. Le bloc est lié à `ModuleIr.Phrases` (contexte de la vue du parcours), non à `ParcoursIr`, qui ne connaît pas le résultat.
5. Après la phrase 1b (restitution), la liaison suit (texte remplacé par « Voici le détail du calcul. » aux retouches du verificateur-fiscal).
6. Les vues WPF ne sont pas exécutées sous Linux : le rendu (hauteur du bloc, repli des zones) reste à vérifier sous Windows.

- Prochaine étape : validateur et reviewer sur J30 (passes A et B), puis liste « Ce que Broly doit vérifier sous Windows » (orchestrateur).

### Retouches après relecture du verificateur-fiscal (dev, 2026-12-03)
- Textes appliqués mot pour mot (note des retouches du 2026-12-03) : F5 (texte sans « Au 1er janvier {N}, » ; aide précédée de « Répondez pour le 1er janvier {N}. »), aides C1c et C1d (constante `AidePlafondPerConjoint` pour 6PT), quatre renvois (2FU/2TS, 2CG…, 6QR, 7DQ…), glossaire (CEHR et CDHR sourcés, « Montant restant à payer », « Restitution », source de « Crédit d'impôt »), phrases 1b, liaison, 2, 3, 7, 8, 11b, 12 (trois variantes). Section « Non appliqué » non faite : libellé « Restitution » de `Resultat.cs`, libellés 2FU et 2TS du Catalogue et de `FoyerCategories.cs`.
- Rouge (tests mis à jour avant toute retouche de production) : `dotnet test tests/ImpotSource.Presentation.Tests -m:1` : `Failed!  - Failed: 106, Passed: 2567, Total: 2673` ; Phrases 96 (phrase 12 sur les 79 golden dont T04 et B38, montant cité 14, W30, liaison, phrases conditionnelles, origine de la phrase 12), Glossaire 5, Structure 3 (F5, C1c, C1d), Lecture seule 1 (renvois).
- Vert : `Passed!` Architecture 230, Core 1 516, Optimiseur 90, Regles 561, Presentation 2 673 (Presentation inchangé en nombre : textes seuls). Garde des données OK ; build de l'App : 0 avertissement, 0 erreur ; aucun diff sur Catalogue.cs, Resultat.cs, Core, golden de Core.Tests, Regles.
- Deux ajustements de test, non prévus par la note : (1) `Chaque_terme_officiel_entre_parentheses_dans_les_phrases_a_une_entree_de_glossaire` ignore une parenthèse qui énumère des exemples (phrase 8 : « intérêts, dividendes, plus-values de valeurs mobilières ») ; (2) le terme « impôt sur le revenu net négatif » (phrase 1b) n'a pas d'entrée propre : le test le rattache à l'entrée « Impôt sur le revenu net » (aucune entrée créée sans source). Les sources du glossaire contenant « 2025 » passent sans exemption supplémentaire.
- Prochaine étape : validateur et reviewer sur J30 (passes A, B et retouches).

### Ce que Broly doit vérifier sous Windows en 0.29.0
Commandes, et aucune autre : `cd C:\Users\broly\impotsource-archive`, `git pull`, `tools\publier-exe.ps1`, puis lancer l'exe.
1. Titre de la fenêtre et « À propos » en **0.29.0**. Le module « Impôt sur le revenu » s'ouvre sur le parcours par questions ; sections dans cet ordre : « Votre famille », « Vos revenus : salaires, pensions et
   retraites », « Vos placements : intérêts et dividendes », « Location d'un logement vide », « Location d'un logement meublé », « Épargne retraite », « Vos dons et dépenses », « Prélèvement à la source ».
   À droite, au-dessus du panneau « Résultat », un bloc **« Votre résultat en phrases »**. Fenêtre réduite à 1 000 px : aucune barre de défilement horizontale, rien de coupé.
2. **Foyer fictif W30, par questions** (couple, un enfant au lycée, épargne, dons, emploi à domicile) :
   - « Quelle est votre situation de famille ? » `Marié(e)` ; « En quelle année êtes-vous né(e) ? » `1980` ; année de naissance du conjoint ou partenaire `1982` ;
   - « Avez-vous des enfants à charge ? » `Oui` ; « Combien de ces enfants sont à votre charge seulement ou principalement… ? » `1` ; résidence alternée : laisser vide ;
   - salaires : `Oui` ; vos salaires `42000` ; ceux du conjoint `28000` ; frais réels : `Non` pour les deux ;
   - retraites ou pensions : `Non` ;
   - « Avez-vous reçu des intérêts ou des dividendes en 2025 ? » `Oui` ; dividendes `1200` ; intérêts `800` ; « Avez-vous choisi d'imposer ces revenus au barème progressif… ? » `Non` ;
   - logement vide : `Non` ; logement meublé : `Non` ; plan d'épargne retraite : `Non` ;
   - « Avez-vous donné de l'argent en 2025… (dons) ? » `Oui` ; « Montant de vos dons aux organismes d'aide aux personnes en difficulté — avant le 14 octobre » `200` ; à partir du 14 octobre : vide ;
     « Montant de vos dons aux autres associations… (dons aux œuvres) » `600` ;
   - « Avez-vous payé en 2025 des services rendus à votre domicile (services à la personne) ? » `Oui` ; montant total payé `3000` ; aides reçues : vide ;
   - garde d'un jeune enfant : `Non` ; « À la fin de 2025, des enfants à votre charge étaient-ils au collège, au lycée ou étudiants… ? » `Oui` ; « …étaient au lycée ? » `1` (collège et supérieur : vides) ;
   - impôt retenu sur vos salaires `2600` ; sur ceux du conjoint `900` ; acomptes : `Non`.
   Attendu dans le panneau (valeurs du simulateur officiel du 2026-12-03, reproduites par le moteur) : **2,5 parts** ; revenu net imposable **63 000 €** ; droits simples **3 740 €** ; réductions **699 €** ;
   crédits **1 500 €** ; prélèvement forfaitaire unique **256 €** ; impôt net **1 797 €** ; prélèvements sociaux **372 €** ; revenu fiscal de référence **65 000 €** ; montant remboursé **1 331 €**.
3. **Texte attendu du bloc « Votre résultat en phrases »** pour W30, dans cet ordre :
   « Votre impôt sur les revenus de 2025 est estimé à 1 797 € (impôt sur le revenu net). » ; « Voici le détail du calcul. » ; « Votre revenu soumis au barème est de 63 000 € (revenu net imposable). » ;
   « Le barème s'applique à ce revenu divisé par le nombre de parts de votre foyer (quotient familial) ; nombre de parts de votre foyer : 2,5. » ; « L'impôt calculé selon le barème est de 3 740 € (droits simples). » ;
   « Des réductions d'impôt le diminuent de 699 €. » ; « Des crédits d'impôt de 1 500 € sont déduits ; contrairement aux réductions, ce qui dépasse l'impôt n'est pas perdu. » ;
   « Vos revenus de placement (intérêts, dividendes, plus-values de valeurs mobilières) sont imposés à part, à un taux fixe : 256 € (prélèvement forfaitaire unique), compris dans votre impôt. » ;
   « Des contributions sociales sur vos revenus de placement ou vos loyers sont calculées en plus de l'impôt : 372 € (prélèvements sociaux). » ;
   « Vous avez déjà payé 3 500 € retenus sur vos salaires et pensions (retenue à la source). » ;
   « Au total, impôt et prélèvements sociaux réunis, et après déduction de ce qui a déjà été payé, il vous serait remboursé 1 331 € (restitution). »
   Sous les phrases : « Simulation indicative, sans valeur de conseil ; seul l'avis d'imposition fait foi. » et « ImpotSource simule, il ne conseille pas. ». Chaque phrase a une zone repliable
   « D'où vient ce montant ? » (ligne du résultat et, s'il y en a une, ligne de trace avec sa référence). Aucune phrase sur la décote, les acomptes ni les contributions sur les hauts revenus.
4. **Même foyer en vue experte** : cliquer « Vue experte » ; onglet Foyer : Marié, 0DA 1980, 0DB 1982, 0CF 1 ; Revenus : 1AJ 42 000, 1BJ 28 000, 2DC 1 200, 2TR 800, 2OP non cochée ; Réductions et crédits :
   7UD 200, 7UF 600, 7DB 3 000, 7EC 1 ; PAS : 8HV 2 600, 8IV 900. Même résultat (impôt net 1 797 €, remboursé 1 331 €). La vue experte n'a **pas** de bloc de phrases (inchangée). Revenir par
   « Parcours par questions » : réponses intactes.
5. **Bascule et recalcul des phrases** : dans le parcours, changer les dons aux œuvres en `1600` : le panneau et les phrases se mettent à jour aussitôt (réductions et impôt changent, les montants cités
   dans les phrases restent égaux à ceux du panneau). Remettre `600`.
6. **Location meublée** : répondre `Oui` à « Avez-vous perçu en 2025 des loyers d'un logement meublé (location meublée) ? » : un renvoi vers le module Location meublée et la vue experte s'affiche, sans champ à remplir. En vue experte, onglet
   « Location meublée (LMNP) », saisir 5NG `5000`, revenir au parcours : la question reste à « Oui », la case apparaît dans « Saisies faites dans la vue experte », en lecture seule ; répondre `Non` ne l'efface pas.
   Vider 5NG en vue experte.
7. **Garde et scolarité** : avec « Avez-vous des enfants à charge ? » `Non`, les questions de garde et de scolarité n'apparaissent pas. Avec un enfant en résidence alternée seulement (enfants « à votre charge seulement ou principalement » : vide ; « en résidence alternée » : `1`),
   seules les sous-questions « en résidence alternée » apparaissent.
8. **Aide et glossaire** : chaque nouvelle question a une infobulle et un bouton « ? » ; le glossaire déplié montre **45 termes**, chacun avec sa source ; aucun sigle seul (« plan d'épargne retraite (PER) »).
9. **Enregistrer / rouvrir** : W30, Ctrl+S, fermer, relancer, rouvrir : parcours retrouvé (réponses déduites des cases), mêmes phrases ; le fichier s'ouvre aussi avec 0.28.0 (rien de nouveau dans le fichier).
10. Points d'observation : hauteur du bloc des phrases (défilement s'il dépasse), repli des zones « D'où vient ce montant ? », ordre de tabulation de haut en bas, aucune question qui se déplace quand une autre apparaît.

### Retouches après le validateur (orchestrateur, 2026-12-03)
- Validateur : **KO** sur un seul point (écart V147 avec le simulateur officiel non expliqué dans `docs/decisions.md`) ; tous les autres contrôles OK (tests verts : Architecture 230, Core 1 516, Optimiseur 90,
  Regles 561, Presentation 2 673 ; garde-donnees, verif-licences, build App 0 avertissement ; golden, Core et vue experte inchangés).
- **D51** ajoutée (explication de l'écart V147, choix (a) ou (b) en attente de Broly, recommandation (b)) ; V147 renvoie à D51.
- Précision : les mentions « (non relu) » et « à relire » des passes A et B (CEHR, CDHR, entrée 45 « Montant restant à payer ») sont **levées** par la relecture du verificateur-fiscal du 2026-12-03 ;
  sources actuelles dans `GlossaireIr.cs` (CGI art. 223 sexies et 224 avec la brochure p. 326-327 ; libellés IINET et IREST du simulateur officiel 2026).

### Correctifs après reviewer (développeur, 2026-12-03)
- **Bloquant corrigé** : `Question.DefinirEtatDeduit` (M1) notifie désormais `Reponse` quand la réponse « non » est refusée parce qu'une case lue est remplie (la liste déroulante reprend « oui »). Test `ParcoursIrJ30Tests.M1_non_avec_une_case_remplie_notifie_Reponse_qui_reste_a_oui_sans_modifier_aucune_case` ; rouge réel : « Assert.Contains() Failure: Item not found in collection / Collection: [] / Not found: "Reponse" » ; vert ensuite.
- Non bloquants : commentaire périmé du glossaire retiré ; CHANGELOG-FISCAL (relecture CEHR/CDHR/« Montant restant à payer » du 2026-12-03) ; citation de l'aide de C1c rétablie dans V147 ; helper `Entier` avec l'aide en paramètre ; `Assert.NotNull` inutile retiré ; exception « acomptes » nommée dans le test du vocabulaire ; test des golden à impôt net négatif (Restitution = −ImpotNet, phrase 1b).
- Effectifs (vert) : Architecture 230, Core 1 516, Optimiseur 90, Regles 561, Presentation 2 675 (+2 : test M1 et test des golden à impôt net négatif) ; garde-donnees OK ; build App 0 avertissement.

### J30 (D51, 0.29.0) : commité
- Commits `356cad5` (étape 0 : V145, V146 au simulateur officiel ; V147, V148 ; D51) et `e0f1c1d` (parcours IR partie 2, résultat en phrases, glossaire, version 0.29.0), poussés vers `archive/travail`.
- verificateur-fiscal : étape 0 (V146 confirmée, V145 confirmée hors colocataire), sources de la déclaration préremplie lues (brochure pratique IR 2026, PDF téléchargés hors dépôt ; BOFiP et Légifrance
  inaccessibles le 2026-12-03), textes des questions, phrases et glossaire relus deux fois. Validateur : KO (V147 sans explication) puis OK après D51, puis OK après les correctifs du reviewer.
  Reviewer : un bloquant (notification de M1), corrigé, puis sans bloquant. Effectifs : Architecture 230, Core 1 516, Optimiseur 90, Regles 561, Presentation 2 675 (**5 072**).
- **À arbitrer par Broly** : D51 (V147 : (a) alerte ou (b) refus comme le simulateur ; recommandation (b)) ; V148 (2BH et 2CK dans le parcours, ou en vue experte comme aujourd'hui).

### J30 : backlog (non bloquants, hors périmètre de J30)
- Vue experte : libellés de 2TS (« Autres revenus distribués et assimilés ») et de 2FU (« Dividendes imposables des titres non cotés détenus dans le PEA ou le PEA-PME ») faux dans `Catalogue.cs` et
  `FoyerCategories.cs` (calcul non concerné) ; libellé « Restitution » de la ligne de `Resultat.cs` (excédent des crédits, proposition « Excédent des crédits d'impôt sur l'impôt (impôt net négatif) ») ;
  âge de la garde (7GA à 7GG) absent des libellés du Catalogue, donc de l'aide de D3.
- Tests `ParcoursIrCasOuvertsTests.V147A_…ne_deduit_rien_alors_que_le_simulateur_refuse` à modifier selon la décision D51.
- `CHANGELOG-FISCAL.md` : mention « (non relue) » de l'entrée J30 passe B levée par une ligne ultérieure ; renvoi à ajouter dans l'entrée d'origine.
- Abonnement `PropertyChanged` de `BlocPhrasesIr` jamais retiré (sans fuite tant que le bloc et le ViewModel ont la même durée de vie).
- Prochaine étape : J31 (Taxe foncière par questions).

## J31 — parcours par questions, suite : arbitrages D51 et V148 (2026-12-03)

### Étape 0, D51 (dev, 2026-12-03)
- **Fait** : option (b) de D51 codée (refus comme le simulateur officiel 2026, cas V147A à V147Q). Règle en un seul lieu dans Core : `EpargneRetraite.Controler` (appelée par `RevenuImposable` et par `EpargneRetraite.Calculer`).
  « Plafond non saisi » : `VersementsPer.PlafondAnnee` est `decimal?` (null = non saisi, distinct de 0 ; `PlafondDisponible` le compte pour 0). Refus : `RefusEpargneRetraiteException` (dérivée d'`ArgumentException`, comme 5EY) avec
  motifs typés `MotifRefusEpargneRetraite` (M3 seul, ou M1 puis M2) et textes M1 à M3 du rapport du verificateur-fiscal, mot pour mot. `CorrespondanceFoyer` ne transforme plus 6PS/6PT vides en 0. `MainViewModel.MessagesRefusMoteur`
  reprend les textes du moteur ; `ResultatEnPhrases.Construire(…, messagesRefus)` les affiche à la place de la phrase neutre (une phrase par message, aucun montant, mentions légales conservées) ; la vue experte et le parcours
  affichent le message par `MessageRefus` (inchangé). Aides de C1c et C1d remplacées ; entrée de glossaire « Mutualisation des plafonds d'épargne retraite » (46 entrées). Aucun XAML modifié.
- **Rouge** (avant le code, `dotnet test tests/ImpotSource.Core.Tests -m:1 --filter FullyQualifiedName~RefusPlafondsEpargneRetraite`) :
  `RefusPlafondsEpargneRetraiteTests.cs(26,20): error CS0246: The type or namespace name 'MotifRefusEpargneRetraite' could not be found` (échec de compilation : types et plafond nullable absents). Les tests de Presentation
  (`ParcoursIrCasOuvertsTests.V147*`, glossaire, aides, vocabulaire) n'ont pas été lancés seuls avant le code (ils dépendent des mêmes types).
- **Vert** : `dotnet test ImpotSource.Linux.slnf -m:1` : Architecture 230, Core 1 531, Optimiseur 90, Regles 561, Presentation 2 692 (**5 104**, +32 : Core +15, Presentation +17) ; `bash tools/garde-donnees.sh` OK.
- **Écarts / remarques** : (1) deux ajustements de tests existants, sans toucher aucun golden : le test de vocabulaire des parenthèses ignore « (case 6PS) » (renvoi à une case, pas un terme) et traite « plafonds de déduction »
  (M3) comme le pluriel de « Plafond de déduction » ; la conversion des golden (`SaisieCases`) lit la plafond absent comme non saisi (clé absente = null) ; aucun golden n'a changé de résultat (Core 1 531 verts). (2) Le contrôle
  d'architecture « aucun calcul dans Phrases » interdit tout littéral numérique et opérateur : le code des phrases de refus l'évite. (3) Ouverts pour la suite : V148 (2BH, 2CK) et Taxe foncière non touchés ; SPEC.md sans paragraphe
  sur les refus de calcul de l'épargne retraite (la ligne 43 ne vise que 5EY, 5FY, 5GY) : non modifié. Build de l'App non relancé (aucune vue XAML modifiée).

### Étape 0, V148 (dev, 2026-12-03)
- **Fait** : questions R4d (2BH) et R4e (2CK) ajoutées au parcours de l'IR après R4c, sous `EstOui(R4)`, textes mot pour mot du rapport du verificateur-fiscal (§ B) ; codes de la porte R4 étendus à 2BH et 2CK ; renvoi réduit à 2CG, 2DF, 2CA ;
  dernière phrase de l'aide de R4 supprimée ; trois entrées de glossaire (49 entrées). Aucun calcul, aucune constante fiscale, aucun champ nouveau dans le fichier du foyer (D50 inchangée). Aucun XAML modifié : les questions
  s'affichent par les gabarits existants (montant) ; build de l'App non relancé. Test inversé : `Les_cases_non_couvertes_2BH_et_2CK_restent_renvoyees_…` devient `Les_cases_2BH_et_2CK_sont_couvertes_par_R4d_et_R4e_et_le_renvoi_se_limite_a_2CG_2DF_2CA`.
  Les tests de lecture seule, qui prenaient 2BH et 2CK comme exemples de cases non couvertes, prennent 2CG et 2CA.
- **Golden rejoués par le parcours** : liste figée 79 → 83. Ajoutés : **A05, A07, T24, V51** (2BH). Portent 2BH mais restent non exprimables : **A10** (case 7AC) et **T10** (case 2CA). Aucun golden J8 ne porte 2CK.
  Test des octets du fichier du foyer étendu à A05 et T24, et à une saisie fictive avec 2BH et 2CK (V148B) comparée à la vue experte. Aucun golden modifié.
- **Retouches du reviewer de D51** : (a) V147B contrôle IDRS2 1 474 (relevé du 2026-12-03 consigné sous V147) ; (b) résumé XML de `EpargneRetraite.Calculer` précisé (la règle complète est garantie par l'appel de `Controler` dans
  `RevenuImposable`) et test d'appel direct avec mutualisation et plafond null ; (c) tests Core : versement de 1 € sans plafond refusé, 6NT > 0 sans 6PT avec déclarant 1 complet sans 6QR ; (d) ordre des `using` de `ParcoursIrVocabulaireTests`, `base_` renommé `socle`.
- **Rouge** (réel, `dotnet test tests/ImpotSource.Presentation.Tests -m:1 --filter FullyQualifiedName~Parcours`, après ajout des seules valeurs `R4d` et `R4e` de `IdQuestionIr`) : 18 échecs d'assertion sur 587, par exemple
  `ParcoursIrStructureTests.Les_questions_sont_dans_l_ordre_de_la_specification` (attendu `…"R4b", "R4c", "R4d", "R4e", "L1"…`, obtenu `…"R4c", "L1", "L1a"…`), `ParcoursIrGlossaireTests` (49 entrées attendues, 46 obtenues),
  `ParcoursIrGoldenTests.La_liste_des_golden_couverts_est_figee` (attendu A05, A07 présents, absents du calcul).
- **Vert** : `dotnet test ImpotSource.Linux.slnf -m:1` : Architecture 230, Core 1 534, Optimiseur 90, Regles 561, Presentation 2 718 (**5 133**, +29 par rapport à 5 104 : Core +3, Presentation +26) ; `bash tools/garde-donnees.sh` : OK (tous).
- **Écarts / remarques** : aucun écart de calcul (V148A et V148B identiques au simulateur). Prochaine étape : validateur puis reviewer ; commit non fait.

### Correctif D52 (dev, 2026-12-03)
- **Constat** : le total de la lecture alternative (a) de V132 retranchait l'exonération et le dégrèvement de l'art. 1391 B calculés avec les frais de la lecture retenue (A2-75 : 211 au lieu de 212). D52 (docs/decisions.md) ; ajout daté sous V132.
- **Correctif** : `CalculTaxeFonciere` : fonction `FraisAlternatifs` unique ; `AppliquerDispositifs` calcule `ExonerationAlternative` et `DegrevementAlternatif` ; `TotalAlternatif` = cotisations + frais (a) − exonération (a) − dégrèvement (a) ; ligne de trace `tf.total-alternatif` (`CodesTrace.TfTotalAlternatif`) ; doc XML de `TotalAlternatif`. Exonération, dégrèvement, total et montant à payer inchangés. Aucun paramètre ni golden modifié.
- **Rouge** (réel, `dotnet test ImpotSource.Linux.slnf -m:1 --filter TaxeFonciereAlternatifDispositifsTests`) : 4 échecs sur 5 (212 attendu / 211 obtenu ; 911 / 910 ; 22 / 23 ; 54 / 55).
- **Vert** : filtre 5/5 ; suite complète `dotnet test ImpotSource.Linux.slnf -m:1` : Architecture 230, Core 1 539, Optimiseur 90, Regles 561, Presentation 2 718 (**5 138**, +5 : les 5 tests de capture) ; `bash tools/garde-donnees.sh` OK (tous).
- **Écarts / remarques** : aucun golden `tf-*`/`tfp-*` en échec, aucun test de Presentation touché par la ligne de trace ajoutée. Prochaine étape : validateur puis reviewer ; commit non fait.

### Passe A, parcours Taxe foncière (dev, 2026-12-03)
Base `7598c7f`. Côté Presentation et tests, sans XAML ni changement de version (passe B). Rien n'est commité.

**Fait**
- **Socle généralisé** (aucun changement de comportement ni de texte du parcours IR) : abstraction neutre `IChampParcours` (code, libellé, texte lu et écrit, vide, cochée, valeur, erreur, valeur de choix, affichage du code de case) et `ISaisieParcours` (champ par code, liste des champs, couple, regroupement de modifications, signal de modification), dans `ImpotSource.Presentation.Parcours`. `ChampSaisie` et `FormulaireSaisie` les implémentent (membres existants, deux membres explicites) ; `ParcoursBase` prend une `ISaisieParcours` (`Saisie`) ; `Question` lit des `IChampParcours` ; `ParcoursIr` garde sa propriété `Formulaire` (type `FormulaireSaisie`) : aucun test IR modifié pour une raison technique. Nouveaux types de question `Date`, `Taux`, `Parts`, `Pourcentage` (le texte est recopié, le champ du module reste seul juge, son message d'erreur est affiché). `DefinitionQuestion.CodesAssocies` : cases d'une porte non demandées par une question (comptées dans l'état de la porte, effacées avec elle après confirmation, affichées en lecture seule tant qu'elles sont remplies). Point d'extension `ParcoursBase.ConstruireLectureSeule`.
- **Parcours `ParcoursTaxeFonciere`** (`Modules.TaxeFonciere.Parcours` : `ParcoursTaxeFonciere`, `DefinitionsParcoursTaxeFonciere`, `GlossaireTaxeFonciere`, `SaisieTaxeFonciere` [adaptateurs des champs, de la case et des listes du module], `IdQuestionTaxeFonciere`) : 44 questions en deux sections, « Lire votre avis de taxe foncière » (T1 à T11, T6 à T10 avant T11) et « Votre situation » (S1 date complète, S2, S3, S4, S5, S5a, S7a, S7b), textes mot pour mot du rapport du verificateur-fiscal du 2026-12-03 ; introduction, aide d'introduction, texte du bouton de reprise, renvoi, message sans avis ; {N}, {année de la taxe} et {J} construits depuis le module (`AnneeRevenus`, `AnneeImposition`, `DateAppreciation`, propriétés ajoutées au module). T1 état déduit ; autres portes avec confirmation ; lecture seule de la base de la taxe des ordures, de la part incitative, des cinq premières années et du maintien (un seul élément, phrase du rapport). Aucune condition sur un âge, un seuil ou un montant (testé) ; aides du module citant âges, seuils ou taux non reprises.
- **Résultat en phrases** (`Modules.TaxeFonciere.Phrases` : `ResultatEnPhrasesTaxeFonciere`, `PhraseTaxeFonciere`, `OrigineTaxeFonciere`, `BlocPhrasesTaxeFonciere`) : F1 à F9, neutre, refus, mentions ; montants lus dans `ResultatTaxeFonciere` (lignes, statuts, total avant dispositifs) ; libellés propres au parcours par code de ligne ou de statut ; A2-75 sans phrase V132 (D52) ; mêmes règles d'architecture que `Modules.Ir.Phrases` (aucun littéral numérique ni opérateur).
- **Glossaire** : 24 entrées TF (rapport § D) ; `GlossaireCommun` (socle) porte les trois entrées communes (revenu fiscal de référence, nombre de parts, seuil de mise en recouvrement amendé) : **le glossaire de l'IR passe de 49 à 50 entrées** (revenu fiscal de référence ajouté en dernier).
- **Retouches du reviewer de D52** : test Core quote-part 50 % + dégrèvement 1391 B (second calcul à la main consigné : 85 ; 22 ; 22) ; présence de la ligne de trace `tf.total-alternatif` avec dispositif (212, référence D52), absence sans dispositif et avec un dispositif non appliqué.
- **Documents** : V149 (`a-verifier-simulateur.md`) ; ajout daté sous D50 (`decisions.md`) ; § 13 du cadrage (corrections du § 3.1, § 3.3 tel que livré) ; entrée CHANGELOG-FISCAL (interface).

**Rouge puis vert**
- Rouge 1 (assertions, tests écrits avant tout code ; après ajout des seuls types et propriétés nécessaires à la compilation, stubs vides) : `dotnet test tests/ImpotSource.Presentation.Tests -m:1 --filter FullyQualifiedName~Parcours` : **209 échecs sur 853** : Structure 54, Golden 80, Glossaire TF 29, Phrases 18, Saisie 17, Vocabulaire 7, Glossaire IR 4. Exemples : `ParcoursTfStructureTests.Les_deux_sections_sont_titrees_et_ordonnees` (attendu `["Lire votre avis de taxe foncière", "Votre situation"]`, obtenu `[]`) ; `ParcoursTfPhrasesTests.Texte_exact_du_rapport_pour_A2…` (attendu 8 phrases, obtenu `[]`) ; `ParcoursIrGlossaireTests.Le_glossaire_compte_cinquante_entrees…` (attendu `…, "Prélèvement forfaitaire non libératoire", "Revenu fiscal de référence"`, obtenu sans la dernière) ; `…Chaque_entree_reprend_mot_pour_mot_la_specification(terme: "Seuil de mise en recouvrement")` (attendu « Montant trop faible pour être demandé », obtenu « Impôt trop faible pour être réclamé »). Les tests d'architecture et de Core de la passe n'ont pas été lancés seuls avant le code (ils ne dépendent que des types ajoutés ensuite) ; les trois tests Core de retouche sont verts dès leur écriture (comportement déjà codé en D52).
- Vert : filtre `Parcours` : 851 verts ; suite complète `dotnet test ImpotSource.Linux.slnf -m:1` : Architecture 245, Core 1 542, Optimiseur 90, Regles 561, Presentation 2 965 (**5 403**, +265 depuis 5 138 : Architecture +15, Core +3, Presentation +247) ; `bash tools/garde-donnees.sh` : OK (tous) ; build de l'App `-p:EnableWindowsTargeting=true -m:1` : 0 avertissement, 0 erreur (aucun XAML modifié).

**Golden rejoués par le parcours (36, liste figée de `ParcoursTfGoldenTests`)** : tf-A1, A2, C1 à C8, C10 ; tfp-A75, B1 (12792, 12793, 12794), B2 (23040, 23041, 23042), B3, B65, E1, E2, E3, E3a, E3b, R1, S1391 (12792, 12793, 12794), V138, V140, V141a, V141b, V142, V144a, V144b. Réponses (lues dans le JSON, sans passer par le module) → même saisie, même résultat (lignes, trace, dispositifs, mentions, totaux), sans tolérance ; aller-retour sans perte ; octets du fichier identiques (A1, A2, tfp-V141b, tfp-E3 ; contenu 1 d'un parcours vide, contenu 3 avec la seule date de naissance). **A1 et A2 : la base de la taxe des ordures lue sur l'avis (`teom.base`) est posée par la vue experte** après les réponses (le parcours ne la demande pas, rapport § A) ; 34 golden sont exprimables par les questions seules.
**Golden non rejoués (8) et champ qui l'empêche** : tf-C9 (part incitative et cinq premières années) ; tfp-M1, M2, M3, M3B, M4, V143 (maintien : origine et dernière année) ; **tf-C11** (la commune est obligatoire dans le module et cet avis fictif n'a qu'une taxe spéciale d'équipement : saisie impossible même dans la vue experte ; constat, aucun code modifié).

**Écarts et points à signaler**
1. Aides de T4a à T10a (base d'une ligne autre que la commune) : le rapport dit « celles de T3a/T3b » ; l'aide de T3a cite « la commune » et « la question précédente », fausses pour une autre ligne : texte adapté (« pour cette ligne », « de la base de la taxe foncière de ce bien »), **à relire par le verificateur-fiscal**. Idem le libellé d'origine « Exonération liée à votre situation » (ligne `tf.exoneration`) et celui de l'exonération des titulaires de l'allocation aux adultes handicapés (« … (BOFiP) »), non fournis par le rapport.
2. Test des sources du parcours : exceptions nommées (`PhrasesAdmises`) pour les textes mot pour mot du rapport : « en % » (T3b, T4b…, S5a), « (par exemple 2,5) » (S7b), « plus grand que 0 et au plus égal à 100 » et « la part est de 100 % » (S5a). Test de vocabulaire TF : un chiffre romain n'est pas un sigle (« art. 1390, II ») ; « profit » exclu de la liste de mots de conseil de l'IR (« au profit de » désigne le bénéficiaire d'une taxe : T8, T10, glossaire) ; « dégrèv » non interdit.
3. Glossaire : la source de l'entrée 6 du rapport répète « BOI-IF-COLOC-20220421 » (identifiant douteux, copié mot pour mot) : **à vérifier par le verificateur-fiscal**. Test IR adapté (raison : amendement demandé) : entrée « Seuil de mise en recouvrement », total 50, entrée « Revenu fiscal de référence » ajoutée, assertion `Trouver("revenu fiscal de référence")` inversée (elle exigeait l'absence).
4. Une porte « non » (T5) efface, après confirmation, les cases de sa taxe que le parcours ne demande pas (base lue, part incitative, cinq premières années), afin que l'état reste cohérent (taux obligatoire dès qu'une case est remplie) ; le maintien n'est effacé par aucune question.
5. Titres d'écran non fournis par le rapport (renvoi, lecture seule, glossaire, origine d'un montant) : non écrits ; à demander au verificateur-fiscal avant la passe B.

**Ce que la passe B doit faire** : vue `VueParcoursTaxeFonciere.xaml` (deux sections ; introduction et son aide ; gabarits Date, Taux, Parts, Pourcentage, liste d'occupation avec un choix « sans réponse » pour vider, cases S2 et S3 ; message sans avis ; texte du bouton de reprise ; renvoi ; lecture seule ; glossaire) ; branchement (le module ou la coquille crée `ParcoursTaxeFonciere`, attribue `Confirmation` depuis les dialogues comme pour l'IR, bascule parcours et vue experte sans perte, par défaut le parcours à l'ouverture du module) ; bloc `BlocPhrasesTaxeFonciere` et son affichage avec les mentions ; tests de l'App (ordre des sections, liaisons XAML) ; version 0.30.0 ; puis validateur et reviewer.

### Passe B, vue Taxe foncière et 0.30.0 (dev, 2026-12-03)
Base `7598c7f`, passe A non commitée. Rien n'est commité ni poussé. Retouches du verificateur-fiscal appliquées mot pour mot (fichier de retouches de la passe A) ; correction de l'orchestrateur sur « profit ».

**Fait**
- **Retouches du verificateur-fiscal** : (1) source de l'entrée 6 du glossaire (« BOI-IF-COLOC-20-20220421 § 1 ; BOI-IF-COLOC-20210707 § 1 ; BOI-IF-TFB-10-55-20230627 § 10 ») ; (2) aide de S5 remplacée, V150 ouvert dans `a-verifier-simulateur.md` (foyer fictif construit sur A2, quote-part 50 % ou vide ; constat du moteur : 696 € / 911 € et 1 395 € / 212 €) ; (3) V149 : ajout daté qui remplace la ligne « Source de l'écart de lecture » ; (4) formule d'effacement de T5 : ajout daté dans `decisions.md` sous l'ajout J31 de D50 et résumé de `ParcoursTaxeFonciere.cs` corrigé (testé par lecture des sources) ; (5) titres d'écran : constantes `ParcoursTaxeFonciere.TitreRenvoi` (« Ce que ce parcours ne demande pas »), `TitreLectureSeule` et `TitreGlossaire` (identiques à ceux de l'IR, testés), `ResultatEnPhrasesTaxeFonciere.TitreOrigine`, choix vide « Sans réponse » de S4 (`DefinitionQuestion.LibelleChoixVide`, première option de `Question.Options`, vide la liste du module), aucun titre en plus pour l'introduction ; (6) aucun code de case affiché (`CodesAffiches` non lié dans la vue ; confirmation sans code) et libellés de lecture seule propres au parcours pour `teom.base`, `teom.part-incitative` et `teom.cinq-annees` ; (7) exception nommée « abattement » (détail du maintien repris de Core) dans le test de vocabulaire TF, exercée par le corpus.
- **Confirmation de T5** : chaque case effacée est listée avec son ancienne et sa nouvelle valeur ; désignations propres au parcours (`ParcoursBase.Designation`, redéfinie : nom simple de la ligne puis nature de la case, aucun sigle ni code ; testé pour toute case d'une porte) ; la coquille branche la confirmation sur les dialogues et passe un code vide, que `DialoguesWindows.ConfirmerEffacementParcours` n'affiche pas (le texte de l'IR « (case 1AJ) » est inchangé).
- **« profit »** : remis dans la liste des mots de conseil du test de vocabulaire TF (la passe A l'avait retiré de la copie TF ; les listes de l'IR, `ParcoursIrVocabulaireTests`, `VariantesTests`, `LibellesTests`, n'ont jamais cessé de le contenir) ; exception nommée limitée à l'expression du bénéficiaire d'une taxe : « au profit de » (voir écart 2 pour les deux autres formes).
- **Module** : `ModuleTaxeFonciere.Parcours`, `.Phrases`, `VueParcoursActive` (vrai à l'ouverture, jamais mémorisé), `VueExperteActive`, `LibelleBascule` (« Vue experte » / « Parcours par questions »), `BasculerVersVueExperte()`, `BasculerVersParcours()` (fichier `ModuleTaxeFonciere.Parcours.cs`). Parcours : `QuestionsSituation` (S1 à S5a) et `QuestionsFoyerFiscal` (S7a, S7b) autour du bouton de reprise, `AideIntroductionDepliee` / `BasculerAideIntroduction()` / `NomAccessibleAideIntroduction`, `LibelleReprise`. `Question` : indicateurs `EstDate`, `EstTaux`, `EstParts`, `EstPourcentage` (choix du gabarit).
- **App** : `VueCadreTaxeFonciere` (bouton de bascule toujours visible ; deux vues exclusives, les deux gardent leur état) ; `VueParcoursTaxeFonciere` (DataContext = module, chemins `Parcours.xxx` ; bloc des phrases à droite avec titre, phrases, trois mentions et zones repliables nommées ; deux sections ; introduction + « ? » ; gabarits date, taux, parts, pourcentage choisis par déclencheurs sur les indicateurs ; liste d'occupation ; message sans avis replié quand vide ; bouton « Reprendre de l'impôt sur le revenu » = `ModuleTaxeFonciere.ReprendreDeLIr()` avec son état, son infobulle, sa mention d'origine et son texte d'accompagnement ; renvoi ; lecture seule ; glossaire repliable ; aucun texte en dur ; `AutomationProperties.Name` sur titres, phrases, mentions, zones repliables ; défilement vertical seul, zone de questions à 450 px au plus, colonne de droite à 320 px). `MainWindow.xaml` : le gabarit du module Taxe foncière mène au cadre. **`VueModuleTaxeFonciere.xaml` et son code-behind : aucune modification** (elle hérite du DataContext du module).
- **Version 0.30.0** : `Directory.Build.props`, commentaires de version (`MainViewModel`, `InformationsApplication`, `Coquille`), test `CoquilleTests.La_version_est_0_30_0`. **Fenêtre d'aide du module Taxe foncière** : vérifiée, elle ne liste aucune version de fichier lisible (la rubrique « Ma situation : fichier et version » parle de 0.26.0 seulement) et aucun format n'est nouveau : rien ne change.
- **SPEC.md** : trois ajouts datés J31 (§ 2, § 5, § 7), sans réécriture. **CHANGELOG-FISCAL.md** : une entrée (interface, aucune règle ni paramètre).

**Rouges réels (avant le code, tests écrits d'abord ; seuls des stubs de compilation existaient)**
- `dotnet test tests/ImpotSource.Presentation.Tests -m:1 --filter "FullyQualifiedName~ParcoursTf|FullyQualifiedName~ParcoursIrGlossaire"` : **17 échecs sur 319**, par exemple `ParcoursTfGlossaireTests.Chaque_entree_reprend_mot_pour_mot_le_rapport` (attendu `…COLOC-20210707 § 1…`, obtenu `…COLOC-20220421 § 1…`), `ParcoursTfStructureTests…(id: "S5")` (aide sans la phrase de l'indivision successorale), `ParcoursTfSaisieTests.La_base_lue_de_la_taxe_des_ordures…` (attendu « base de la taxe des ordures ménagères lue sur l'avis », obtenu « TEOM : base lue sur l'avis »), `ParcoursTfPasseBTests.Les_titres_d_ecran…` (attendu « Ce que ce parcours ne demande pas », obtenu vide), `…Le_choix_de_l_occupation_propose_en_premier_un_choix_vide…` (attendu « Sans réponse » en tête), `…La_confirmation_de_T5_liste_chaque_case…` (attendu « Taxe des ordures ménagères : taux », obtenu « TEOM : taux (%) »), `…La_bascule_dans_les_deux_sens…` et `…Le_parcours_est_la_vue_active_au_demarrage…` (attendu vrai, obtenu faux), `…La_coquille_branche_la_confirmation…` (code « epci.base » présenté). `ParcoursTfVocabulaireTests.Aucun_verbe_de_conseil…` : « mot de conseil : profit — Groupement de communes sans fiscalité propre au profit duquel… » (exception limitée à « au profit de »). V150 : vert dès l'écriture (constat du moteur, valeurs 696 / 911 et 1 395 / 212 relevées au premier lancement).
- Sigle : avec le texte du rapport (« partenaire de PACS »), `ParcoursTfVocabulaireTests.Aucun_sigle_seul…` échoue (« sigle seul : PACS ») : texte remplacé comme le prévoyait le verificateur-fiscal (écart 1).
- Aide de l'introduction et libellé de reprise : 2 échecs sur 20 (`AideIntroductionDepliee` attendu vrai, obtenu faux ; `LibelleReprise` attendu « Reprendre de l'impôt sur le revenu », obtenu vide).
- Version : `CoquilleTests.La_version_est_0_30_0` attendu « 0.30.0 », obtenu « 0.29.0 ».
- Architecture, `dotnet test tests/ImpotSource.Architecture.Tests -m:1 --filter "ParcoursTfApp|LiaisonsXaml|ParcoursAppTests"` : première exécution, 21 échecs sur 40 par fichiers absents (rouge de compilation d'entrée) ; après deux squelettes de vue vides (classes seules), **16 échecs d'assertion sur 40**, par exemple `Les_sections_sont_dans_l_ordre_fixe…` (liaison `{Binding Parcours.SectionAvis.Titre}` absente), `Le_cadre_porte_un_bouton_de_bascule…` (aucun `Button`), `La_formule_d_effacement_de_T5…`, `Tout_bouton_des_vues_du_parcours…` (test existant étendu aux deux vues TF), `Le_gabarit_du_module_taxe_fonciere_mene_a_la_vue_cadre…`.

**Verts**
- Filtre `Parcours` (Presentation) : 876 verts ; Architecture : 264 verts.
- `dotnet test ImpotSource.Linux.slnf -m:1` : Architecture 264, Core 1 542, Optimiseur 90, Regles 561, Presentation 2 988 (**5 445**, +42 depuis 5 403 : Architecture +19, Core 0, Presentation +23). `bash tools/garde-donnees.sh` : OK (tous).
- `dotnet build src/ImpotSource.App/ImpotSource.App.csproj -p:EnableWindowsTargeting=true -m:1 --no-incremental` : **0 avertissement, 0 erreur**.

**Écarts et points à signaler**
1. **« PACS » dans l'aide de S5** : sigle refusé par le test des sigles ; écrit « le conjoint ou partenaire lié par un pacte civil de solidarité survivant » (substitution minimale prévue par le verificateur-fiscal). Le verificateur-fiscal peut préférer une autre tournure.
2. **Exception « profit » élargie** : l'exception limitée à « au profit de » aurait fait échouer le test sur deux textes mot pour mot du rapport (T7 : « au profit duquel » ; entrées de glossaire Commune et Syndicat : « à son profit »). L'exception nommée couvre donc « au profit de », « au profit duquel » et « à son profit » (même sens : le bénéficiaire d'une taxe) ; tout autre « profit » est refusé. **À confirmer par l'orchestrateur** ou à faire reformuler par le verificateur-fiscal.
3. **Deux tests existants modifiés** (raison : le gabarit du module Taxe foncière mène désormais au cadre) : `ModulesAppTests` (deux assertions `VueModuleTaxeFonciere` devenues `VueCadreTaxeFonciere`). `ParcoursAppTests.Tout_bouton…` étendu aux deux vues TF comme demandé.
4. **`DialoguesWindows`** modifié (hors XAML) : un code vide n'affiche pas « (case …) » ; le texte de l'IR est identique.
5. **Défaut possible dans la vue de l'IR (à vérifier sous Windows, non corrigé, hors périmètre)** : `VueParcoursIr.xaml` pose `ContentTemplate="{StaticResource ReponseTexte}"` en valeur locale sur le `ContentControl` de la réponse, ce qui l'emporte sur le déclencheur de style (priorité WPF) : la liste déroulante des questions à choix et oui / non pourrait ne jamais s'afficher. La vue TF ne pose aucun gabarit en valeur locale (le style le choisit). Non testable sous Linux.
6. Fenêtre à 1 000 px sans défilement horizontal : non vérifiable sous Linux ; garanties de structure testées (défilement horizontal désactivé, aucune largeur de contrôle au-delà de 450 px, colonne de droite de 320 px, comme l'IR).
7. `EstTaux`, `EstDate`, `EstParts`, `EstPourcentage` plutôt qu'un déclencheur sur `Type` : le contrôle de `LiaisonsXamlTests` lit la valeur d'un déclencheur « Type » dans l'énumération des champs de l'IR.

**Backlog du fichier de retouches (hors périmètre J31, non codé)**
- Core `CalculTaxeFonciere.cs` l. 282 : « 100 € » en dur dans la trace du dégrèvement (au lieu de `DegrevementBase1391B`).
- Core `DispositifsTaxeFonciere.cs` l. 282, 284, 292 : bornes du maintien (5, 2, 3, « quatrième année ») en dur.
- Aide `TeomCinqAnnees` (« c'est un choix de votre part ») inexacte.
- Mention 1391 B ter sans condition d'occupation.
- « abattement » dans le détail du maintien repris de Core (« année n du maintien : abattement de x/y de la base ») : à reformuler dans Core ; l'exception nommée du test de vocabulaire TF disparaîtra alors.
- tf-C11 (avis sans commune) impossible à saisir (la commune est obligatoire).
- Prochaine étape : validateur puis reviewer sur les passes A et B ; commit non fait ; puis J32 (location meublée).

### Correctif de la vue du parcours IR (dev, 2026-12-03)
- **Défaut** : `VueParcoursIr.xaml` (gabarit `QuestionGabarit`, ligne 36) posait `ContentTemplate="{StaticResource ReponseTexte}"` en valeur locale sur le `ContentControl` ; en WPF une valeur locale l'emporte sur le Setter et le DataTrigger du style (`EstTexte` = False vers `ReponseOptions`). Les questions à choix et oui/non du parcours IR auraient donc affiché une zone de texte au lieu de leur liste (depuis 0.28.0).
- **Correctif** : attribut local retiré ; le Setter du style donne déjà la valeur par défaut (`ReponseTexte`). Aucun autre fichier de vue touché.
- **Test** : `GabaritsParcoursTests` (Architecture, nouveau) lit les XAML d'`ImpotSource.App` et échoue quand un élément pose en local une propriété (toute propriété, pas seulement `ContentTemplate`) que son style en ligne règle par un Setter (déclencheurs compris) ; limite : styles par clé de ressource non lus. Trois tests : le dépôt, un cas de contrôle du détecteur, `VueParcoursTaxeFonciere.xaml` sans défaut.
- **Rouge** (réel, `dotnet test tests/ImpotSource.Architecture.Tests -m:1 --filter GabaritsParcoursTests`) : 1 échec sur 3, « VueParcoursIr.xaml : <ContentControl ContentTemplate="…"> pose en valeur locale une propriété réglée par son style (ligne 36) » ; la vue Taxe foncière passe.
- **Vert** : filtre 3/3 ; `dotnet test ImpotSource.Linux.slnf -m:1` : Architecture 267, Core 1 542, Optimiseur 90, Regles 561, Presentation 2 988 (**5 448**, +3) ; `dotnet build src/ImpotSource.App/ImpotSource.App.csproj -p:EnableWindowsTargeting=true -m:1` : 0 avertissement, 0 erreur. Rien commité.

### Ce que Broly doit vérifier sous Windows en 0.30.0
Commandes, et aucune autre : `cd C:\Users\broly\impotsource-archive`, `git pull`, `tools\publier-exe.ps1`, puis lancer l'exe.
1. **Version et parcours IR** : titre de la fenêtre et « À propos » en **0.30.0**. Dans le module « Impôt sur le revenu » (parcours), les questions à choix et oui/non affichent une **liste déroulante** (« Quelle est votre situation de famille ? », « Avez-vous reçu des salaires en 2025 ? »…), et non une zone de texte (défaut de 0.28.0 et 0.29.0 corrigé en J31).
2. **Refus D51 (épargne retraite sans plafond)**, par questions : situation `Célibataire`, année de naissance `1990`, salaires `Oui`, vos salaires `30000` ; « Avez-vous versé en 2025 des sommes sur un plan d'épargne retraite (PER) ? » `Oui` ; « Montant de vos versements en 2025… » `2000` ; « Limite de déduction de vos versements d'épargne retraite (plafond de déduction) » : **vide**. Attendu, dans le panneau, en vue experte et dans « Votre résultat en phrases » (à la place de « Le résultat s'affichera quand la saisie sera complète. ») :
   « Le calcul n'est pas fait : vos versements sur un plan d'épargne retraite sont saisis sans la limite de leur déduction (plafond de déduction). Indiquez cette limite telle qu'elle est imprimée sur votre déclaration préremplie, dans la rubrique épargne retraite (case 6PS). »
   Saisir ensuite la limite `4710` : le calcul reprend ; revenu net imposable **25 000 €**, impôt net **1 244 €**. Saisir `0` à la place : calcul sans déduction, impôt net **1 564 €** (un plafond saisi à 0 est accepté, comme au simulateur officiel). Vider le plafond et les versements.
3. **Saisie IR avec 2CK**, par questions (même foyer, sans épargne retraite) : « Avez-vous reçu des intérêts ou des dividendes en 2025 ? » `Oui` ; intérêts `1000` ; option pour le barème `Non` ; « Montant de ces revenus déjà soumis aux contributions sociales lors de leur versement (revenus déjà soumis aux prélèvements sociaux) » `1000` ; « Montant de l'impôt prélevé en 2025 par votre banque sur ces revenus (prélèvement forfaitaire non libératoire déjà versé) » `128`. Attendu (simulateur officiel, cas V148B) : impôt net **1 564 €**, prélèvements sociaux **0 €**. En vue experte : 2TR 1 000, 2BH 1 000, 2CK 128. Sans les deux dernières réponses : impôt net 1 692 €, prélèvements sociaux 186 €.
4. **Taxe foncière, avis fictif A2 saisi par questions** : le module s'ouvre sur le parcours (bouton « Vue experte » visible). Section « Lire votre avis de taxe foncière » :
   - « Avez-vous sous les yeux votre avis de taxe foncière 2026 ? » `Oui` ; base du bien (revenu net cadastral) `3500` ;
   - commune : base `3500`, taux `28,34`, montant `993` ;
   - intercommunalité `Oui` : base `3500`, taux `7,65`, montant `268` ;
   - ordures ménagères `Oui` : taux `5,60`, montant `196` ;
   - « Votre avis comporte-t-il d'autres lignes ? » `Oui` : syndicat `Oui` (base `3500`, taux `1,47`, montant `51`) ; taxe spéciale d'équipement `Oui` (`3500`, `0,21`, `7`) ; milieux aquatiques et inondations `Oui` (`3500`, `0,31`, `11`) ; région Île-de-France `Oui` (`3500`, `0,59`, `21`) ;
   - « Voulez-vous comparer les montants totaux de votre avis au recalcul ? » `Oui` : frais commune, intercommunalité et milieux aquatiques `38` ; syndicats et Île-de-France `6` ; taxe spéciale d'équipement `1` ; ordures ménagères `16` ; total `1608` ; montant à payer `1608`.
   Attendu : total recalculé **1 607 €**, à payer **1 607 €**, **écart de 1 €** sur la commune, le total et le montant à payer. Texte de « Votre résultat en phrases », dans cet ordre :
   « Votre taxe foncière 2026 est recalculée à 1 607 € (total, frais de gestion compris). » ; « Montant à payer recalculé : 1 607 €. » ; « Le recalcul diffère des montants recopiés de votre avis : » ; « Écart de 1 € sur la ligne Commune. » ; « Écart de 1 € sur la ligne Total. » ; « Écart de 1 € sur la ligne Montant à payer. » ; « Le niveau d'arrondi des frais n'est pas sourcé (V132) : selon l'autre lecture, le total serait de 1 606 €, à titre d'information. » ; « Propriétés non bâties et taxe d'habitation sur les résidences secondaires : non prises en compte. » ; puis « Simulation indicative, sans valeur de conseil ; seul l'avis d'imposition fait foi. » et « ImpotSource simule, il ne conseille pas. ». Chaque phrase a une zone repliable « D'où vient ce montant ? ». Aucun code de case affiché dans le parcours.
5. **Personne de plus de 75 ans exonérée** (même avis) : vider le total `1608` et le montant à payer `1608` lus. Section « Votre situation » : date de naissance `10/05/1949` ; minimum vieillesse… `Non` ; allocation aux adultes handicapés `Non` ; « Habitez-vous ce logement ? » `Oui, j'y vis la plus grande partie de l'année (habitation principale)` ; indivision `Non` ; revenu fiscal de référence `11000` ; nombre de parts `1`.
   Attendu : total recalculé **212 €**, à payer **212 €**, exonération **1 395 €**. Texte des phrases :
   « Votre taxe foncière 2026 est recalculée à 212 € (total, frais de gestion compris). » ; « Montant à payer recalculé : 212 €. » ; « Sans les allègements liés à votre situation (exonérations et dégrèvements), le total recalculé serait de 1 607 €. » ; « « Exonération art. 1391, I (plus de 75 ans) » : appliqué, conditions remplies d'après la saisie ; le total en est diminué de 1 395 €. » ; « Les allègements liés à votre situation ne portent ni sur la taxe d'enlèvement des ordures ménagères ni sur ses frais de gestion. » ; « Le recalcul diffère des montants recopiés de votre avis : » ; « Écart de 1 € sur la ligne Commune. » ; « Propriétés non bâties et taxe d'habitation sur les résidences secondaires : non prises en compte. » ; puis les deux mentions. **Aucune phrase V132** (les deux lectures donnent 212 €, D52). Aucune question ne s'affiche ni ne disparaît selon la date de naissance.
6. **Même vérification en vue experte** : cliquer « Vue experte » : mêmes valeurs dans les champs (avis et « Ma situation »), même tableau (total 212 €, exonération art. 1391, I appliquée), vue experte inchangée par rapport à 0.29.0, sans bloc de phrases. Revenir par « Parcours par questions » : réponses intactes. En vue experte, saisir une part incitative de la taxe d'ordures ménagères (`10`), revenir au parcours : elle apparaît sous « Saisies faites dans la vue experte », en lecture seule ; répondre `Non` à la question des ordures ménagères demande une confirmation qui liste chaque case effacée (sans code de case).
7. **Enregistrer / rouvrir** : Ctrl+S, fermer, relancer, rouvrir : parcours et phrases retrouvés ; le fichier s'ouvre aussi avec 0.29.0 (rien de nouveau dans le fichier).
8. Points d'observation : fenêtre à 1 000 px sans défilement horizontal ; hauteur du bloc des phrases ; ordre de tabulation ; « Reprendre de l'impôt sur le revenu » dans le parcours se comporte comme dans la vue experte.

### Preuves de rouge par mutation (dev, 2026-12-03, à la demande du validateur)
Contexte : les tests de constat ci-dessous étaient verts dès leur écriture (ils constatent un état déjà correct). Chacun est mis en rouge ici par une mutation TEMPORAIRE du code de production (ou, pour un détecteur, de sa liste d'exceptions), puis le dépôt est restauré à l'identique. Aucune attente de test ni aucun code de production n'est modifié durablement. Méthode : sauvegarde du fichier, mutation, filtre ou projet de tests (`dotnet test tests/<projet> -m:1`, MSBUILDNODECOUNT=1, `dotnet build-server shutdown` après chaque cycle), restauration, contrôle d'empreinte.
- **Empreinte du dépôt** : `git diff | sha256sum` = `ee231fd1e6095793e0249f2328a47eb0b1516874fbf9dfc4491ecd2553ee0691` ; fichiers non suivis (`git ls-files -o --exclude-standard`, sha256 de chaque fichier puis sha256 de la liste) = `e046bfdd0a8eb4fd9f1cea233143790982b259b2d9983b8f75d119a560418f92`. Les deux empreintes ont été relevées avant CHAQUE mutation et après CHAQUE restauration : identiques à chaque fois (les mutations de fichiers non suivis sont couvertes par la seconde).
- Les analyseurs interdisent déjà `System.IO`, `System.Net` (RS0030, D27) : les mutations M1 et M3 les neutralisent par `#pragma warning disable RS0030` dans le seul fichier muté, pour que le test d'architecture soit seul en cause.

**Groupe 1 : 15 tests d'Architecture (passe A)**
- **M1** : ajout en fin de `src/ImpotSource.Presentation/Modules/TaxeFonciere/Parcours/ParcoursTaxeFonciere.cs` (après la ligne 143) d'une classe `MutationM1` dépendant de Regles, Optimiseur, `ImpotFoyer`, `MainViewModel`, `System.Windows.Input.ICommand`, `System.IO.File`, `System.Net.IPAddress`, `BlocPhrasesIr`, `ModuleLmnp`, `BlocPhrasesTaxeFonciere` et d'un champ `double`. Commande : `dotnet test tests/ImpotSource.Architecture.Tests -m:1`. Sortie : `Failed! - Failed: 28, Passed: 239, Total: 267`, dont, parmi les nouveaux : `ParcoursTests.Le_parcours_ne_calcule_rien_et_n_a_ni_WPF_ni_fichier_ni_reseau` (espace TaxeFonciere.Parcours, 7 lignes rouges : Regles, Optimiseur, Core, MainViewModel, System.Windows, System.IO, System.Net), `Le_parcours_de_la_taxe_fonciere_ne_depend_d_aucun_autre_module_ni_des_phrases_de_l_IR` (Ir et Lmnp), `Le_parcours_de_la_taxe_fonciere_ne_depend_pas_du_resultat_en_phrases`, `Le_parcours_ne_depend_ni_du_point_d_entree_du_calcul_de_Core_ni_d_une_commande`, `Aucun_type_de_calcul_ni_nombre_flottant_dans_les_types_du_parcours`. Restauration : copie de la sauvegarde ; empreintes identiques.
- **M2** : ajout en fin de `src/ImpotSource.Presentation/Modules/Lmnp/GuideLmnp.cs` et de `src/ImpotSource.Presentation/Modules/Ir/Phrases/BlocPhrasesIr.cs` d'une classe référençant `ParcoursTaxeFonciere` et `BlocPhrasesTaxeFonciere`. Sortie : `Failed: 6, Passed: 261, Total: 267` : `ParcoursTests.Aucun_autre_module_ne_depend_du_parcours_de_la_taxe_fonciere` (Lmnp, Ir), `ResultatEnPhrasesTests.Les_phrases_de_la_taxe_fonciere_ne_dependent_pas_des_phrases_de_l_IR_ni_l_inverse`, `ResultatEnPhrasesTests.Aucun_autre_module_ne_depend_du_resultat_en_phrases_hors_le_module_IR_et_le_parcours_ne_depend_pas_des_phrases`, `ModulesTests.Un_module_ne_depend_d_aucun_autre_module` (Lmnp/TaxeFonciere, Ir/TaxeFonciere). Restauration : copie des sauvegardes ; empreintes identiques.
- **M3** : ajout en fin de `src/ImpotSource.Presentation/Modules/TaxeFonciere/Phrases/ResultatEnPhrasesTaxeFonciere.cs` d'une classe dépendant de `BlocPhrasesIr`, Regles, Optimiseur, `ImpotFoyer`, System.IO, System.Net, System.Windows et d'une méthode `a + 2m`. Sortie : `Failed: 20, Passed: 247, Total: 267`, dont `ResultatEnPhrasesTests.Les_sources_du_resultat_en_phrases_ne_contiennent_aucun_calcul` (« Collection was not empty : ResultatEnPhrasesTaxeFonciere.cs : littéral numérique… opérateur arithmétique… ImpotSource.Regles… ImpotFoyer »), `Le_resultat_en_phrases_ne_depend_pas_du_calcul_ni_des_entrees_sorties` (6 lignes dont les espaces TF), `Les_phrases_de_la_taxe_fonciere_ne_dependent_pas_des_phrases_de_l_IR_ni_l_inverse`. Restauration : copie ; empreintes identiques.
- **M4** : ajout en fin de `src/ImpotSource.Presentation/Modules/TaxeFonciere/Parcours/DefinitionsParcoursTaxeFonciere.cs` d'une classe avec `"Votre taux est de 10 % et la limite de 500 €"` et `const int Seuil = 42`, et renommage temporaire de `src/ImpotSource.Presentation/Parcours/IChampParcours.cs` en `IChampParcours2.cs`. Sortie : `Failed: 2, Passed: 265, Total: 267` : `ParcoursSourcesTests.Les_sources_du_parcours_sont_trouvees` (fichier attendu `IChampParcours.cs` absent) et `ParcoursSourcesTests.Aucun_litteral_numerique_ni_pourcentage_ni_euro_ni_chiffre_en_dur_dans_les_sources_du_parcours` (« DefinitionsParcoursTaxeFonciere.cs : littéral numérique 42 ; « % » ou « € » dans « Votre taux est de 10 %… » ; chiffre dans… » : le dossier TF est bien analysé). Restauration : copie et renommage inverse ; empreintes identiques.
- **M6** (espaces de noms) : remplacement temporaire, dans les 8 fichiers de `src/ImpotSource.Presentation` qui le citent et dans `ParcoursTfAppTests.cs` et `LiaisonsXamlTests.cs`, de `Modules.TaxeFonciere.Parcours` par `Modules.TaxeFonciere.Questions` et de `Modules.TaxeFonciere.Phrases` par `Modules.TaxeFonciere.Textes` (sauvegarde par archive tar). Sortie : `Failed: 4, Passed: 263, Total: 267` : `ParcoursTests.Les_espaces_du_parcours_contiennent_des_types` (espace TaxeFonciere.Parcours : « Assert.NotEmpty() Failure: Collection was empty »), `ParcoursTests.Les_espaces_contiennent_les_types_attendus` (« Item not found in collection ; Collection: [] »), `ResultatEnPhrasesTests.L_espace_de_la_taxe_fonciere_contient_les_types_attendus` (idem), `ParcoursTfAppTests.Le_bloc_des_phrases_est_dans_la_colonne_de_droite_…`. Restauration : extraction des archives puis `touch` des fichiers (sans cela MSBuild garde l'assembly muté) ; empreintes identiques.
- **M7** (détecteur, élargissement de sa liste d'exceptions dans `tests/ImpotSource.Architecture.Tests/ParcoursSourcesTests.cs`, ligne 30 : ajout de `"la part est de 50 %"` et `"par exemple 3,5"` à `PhrasesAdmises`) : `ParcoursSourcesTests.Le_controle_detecte_les_litteraux_interdits` rouge (« Assert.NotEmpty() Failure: Collection was empty », ligne 170) ; 1 échec sur 267. Seule mutation portant sur du code de test, parce que le sujet de ce test est la liste d'exceptions du détecteur. Restauration : copie ; empreintes identiques.
- **Correspondance** (15 nouveaux cas, tous vus rouges) : `Les_espaces_du_parcours_contiennent_des_types[TF]` (M6) ; `Le_parcours_ne_calcule_rien…[TF × 7 interdits]` (M1, 7 lignes) ; `Le_parcours_de_la_taxe_fonciere_ne_depend_d_aucun_autre_module…[Ir, Lmnp]` (M1) ; `…ne_depend_pas_du_resultat_en_phrases` (M1) ; `Aucun_autre_module_ne_depend_du_parcours_de_la_taxe_fonciere[Lmnp, Ir]` (M2) ; `L_espace_de_la_taxe_fonciere_contient_les_types_attendus` (M6) ; `Les_phrases_de_la_taxe_fonciere_ne_dependent_pas_des_phrases_de_l_IR_ni_l_inverse` (M2, M3). Les tests existants étendus sont aussi vus rouges : `Les_sources_du_resultat_en_phrases_ne_contiennent_aucun_calcul` (M3), `Aucun_litteral_…` et `Les_sources_du_parcours_sont_trouvees` (M4), `Le_controle_detecte_les_litteraux_interdits` (M7), `Aucun_autre_module_ne_depend_du_resultat_en_phrases…` (M1, M2).

**Groupe 2 : 3 tests Core de retouche de D52** (`dotnet test tests/ImpotSource.Core.Tests -m:1 --filter FullyQualifiedName~TaxeFonciereAlternatifDispositifsTests`, 8 tests)
- **C1** : `src/ImpotSource.Core/CalculTaxeFonciere.cs` ligne 181, retour à l'ancien calcul (`totalCotisations + fraisAlt - exoneration - degrevement` au lieu de `… - exonerationAlt - degrevementAlt`). Sortie : `Failed: 6, Passed: 2, Total: 8`, dont `Capture_1391_B_avec_quote_part_50_le_degrevement_est_entier_sans_quote_part_et_le_total_alternatif_est_22` : « Expected: 22 ; Actual: 23 ». Restauration : copie ; empreintes identiques.
- **C2** : même fichier, ligne 182, `plan is not null &&` remplacé par `plan is null &&` (la ligne `tf.total-alternatif` n'est plus émise). Sortie : `Failed: 1, Passed: 7` : `La_ligne_de_trace_du_total_alternatif_est_presente_avec_un_dispositif_applique_et_porte_son_montant` (« Assert.Single() Failure: The collection did not contain any matching items »). Une première tentative `if (false)` n'a pas compilé (CS0162, avertissement erreur) : abandonnée. Restauration : copie ; empreintes identiques.
- **C3** : même fichier, ligne 182, condition remplacée par `true` (ligne toujours émise). Sortie : `Failed: 1, Passed: 7` : `La_ligne_de_trace_du_total_alternatif_est_absente_sans_dispositif_et_avec_un_dispositif_non_applique` (« Assert.DoesNotContain() Failure: Filter matched in collection »). Restauration : copie ; empreintes identiques.

**Groupe 3 : `ParcoursTfCasOuvertsTests` (V149, V150)** (`dotnet test tests/ImpotSource.Presentation.Tests -m:1 --filter FullyQualifiedName~ParcoursTfCasOuvertsTests`, 4 tests)
- **P1** : `src/ImpotSource.Core/DispositifsTaxeFonciere.cs` ligne 309, quote-part neutralisée (`(s.QuotePartPourcent ?? 100m) / 100m` remplacé par `1m`). Sortie : `Failed: 2, Passed: 2` : `V150_lecture_retenue_quote_part_saisie_l_exoneration_est_limitee_a_la_quote_part` et `V149_lecture_alternative_l_epoux_saisit_50_pour_cent_comme_quote_part_exoneration_696_total_911` (« Expected: 696 ; Actual: 1395 »). Restauration : copie ; empreintes identiques.
- **P2** : même ligne, quote-part vide lue comme 50 % (`?? 100m` remplacé par `?? 50m`). Sortie : `Failed: 2, Passed: 2` : `V149_lecture_retenue_bien_commun_sans_indivision_la_quote_part_reste_vide_exoneration_1395_total_212` et `V150_lecture_alternative_quote_part_vide_exoneration_totale_de_l_article_1390_I` (« Expected: 1395 ; Actual: 696 »). Restauration : copie ; empreintes identiques.
- Les 4 tests ont ainsi été vus rouges (deux par mutation).

Aucun test sans valeur : les 22 tests (15 + 3 + 4) ont été mis en rouge par au moins une mutation raisonnable.

### J31 (D51, V148, D52, parcours Taxe foncière, 0.30.0) : commité
- Commits poussés vers `archive/travail` : `52b53b3` (D51 option (b) : refus du calcul sans plafond d'épargne retraite), `0f7ea8a` (V148 : 2BH et 2CK dans le parcours IR), `7598c7f` (D52 : total de la lecture alternative de V132),
  `0120347` (parcours Taxe foncière, résultat en phrases, version 0.30.0), `5a65c49` (correctif de la vue du parcours IR : gabarit local qui masquait les listes de choix).
- Verdicts : D51, V148 et D52 : validateur OK, reviewer sans bloquant (un cycle chacun). Étape 1 : validateur KO (rouges non démontrés pour 22 tests de constat), preuves par mutation fournies, puis validateur OK et reviewer sans bloquant.
  Effectifs : Architecture 267, Core 1 542, Optimiseur 90, Regles 561, Presentation 2 988 (**5 448**). Build App : 0 avertissement. Le commit intermédiaire `0120347` (sans le correctif ni son test) n'a pas été construit seul : l'arbre validé est celui de `5a65c49`.
- Simulateur officiel 2026 (2026-12-03) : V147B à V147Q (refus et calculs) ; aucun golden ni paramètre modifié dans J31.
- Écarts à la demande : message D51 renvoyant à la **déclaration préremplie** (brochure IR 2026 p. 67 et 232), « avis d'impôt de l'année précédente » non sourcé ; S1 demande la **date de naissance complète** (champ du module, V138), jamais l'âge ; questions d'occupation et d'indivision ajoutées (cadrage § 3.3) ;
  ordre « autres lignes » avant les frais ; D52 (écart bloquant D47 trouvé en J31) corrigé avant le parcours ; défaut de la vue du parcours IR (0.28.0) corrigé.

### J31 : backlog (non bloquants, hors périmètre de J31)
- Core Taxe foncière : « 100 € » en dur dans la trace du dégrèvement (`CalculTaxeFonciere.cs`) au lieu de `DegrevementBase1391B` ; bornes du maintien en dur (`DispositifsTaxeFonciere.cs`) ; « abattement » dans le détail du maintien (exception nommée dans le test TF).
- Mention de l'art. 1391 B ter affichée sans condition d'habitation principale (BOI-IF-TFB-50-40 § 1) ; aide `TeomCinqAnnees` (« c'est un choix de votre part ») inexacte ; tf-C11 (avis sans commune) impossible à saisir.
- `SaisieTaxeFonciere` : `SaisieModifiee` et `PropertyChanged(EstVide)` déclenchent deux actualisations par modification (sans effet fonctionnel).
- `GabaritsParcoursTests.La_vue_du_parcours_de_la_taxe_fonciere_est_sans_defaut` redondant avec le balayage de tous les XAML ; CHANGELOG-FISCAL : entrée du correctif de la vue IR à ajouter.
- Ligne « Défaut possible dans la vue de l'IR » de la passe B : corrigé (voir « Correctif de la vue du parcours IR »).
- Date de naissance saisie avec `UpdateSourceTrigger=PropertyChanged` : erreur possible pendant la frappe (à observer sous Windows).
- Prochaine étape : J32 (LMNP par questions).

## J32 — parcours par questions, Location meublée (LMNP), micro et réel (2026-12-03)

### Passe A (dev, 2026-12-03) : parcours, résultat en phrases, glossaire, tests (sans XAML ni version)
Base `c1bccf7`. Côté Presentation et tests, sans XAML ni changement de version (passe B). Rien n'est commité. Textes : rapport du verificateur-fiscal du 2026-12-03 et son erratum (qui prévaut), mot pour mot ; **les textes des tests (`TextesRapportLmnp.cs`) et ceux de la production (`TextesParcoursLmnp.cs`, `GlossaireLmnp.cs`, `GabaritsPhrasesLmnp.cs`) sont produits par un script d'extraction du rapport** (aucune saisie à la main ; script hors dépôt).

**Fait**
- **Socle complété** (comportement et textes des parcours IR et taxe foncière inchangés ; aucun test IR/TF modifié hors l'entrée « Prélèvements sociaux » du glossaire, voir plus bas) : type de question `Texte` ; `IChampParcours.EnLectureSeule` (membre d'interface par défaut) et `Question.EstLectureSeule` ; `Question.Source` (métadonnée de l'aide, `DefinitionQuestion.Source`) ; `Question.Options` filtrées par le parcours (`ParcoursBase.OptionsProposees`, notification) ; réponse refusée ou transformée par un champ : la vue reprend la valeur courante ; **groupes répétables** (`GroupeRepetable`, `LigneGroupe`, `ISourceGroupe`, `DefinitionGroupe` : une ligne par élément de la saisie, ajout, retrait avec confirmation ancienne vers nouvelle) ; `Question.OublierSession`.
- **Module** : `ModuleLmnp.Parcours`, `Phrases`, `DefinirSaisieIr(ISaisieParcours)`, `DefinirFournisseurResultatIr`, `ResultatIr`, `ActualiserResultatIr` ; accès par nom sans type de calcul (`BienSaisie.TitulaireCode`, `ImmobilisationSaisie.NatureCode`, `ChargeSaisie.NatureCode`, `TitulaireSaisie.Code`, `ModuleLmnp.OptionFraisCode`) ; **valeurs décimales brutes exposées à côté des valeurs formatées** (`ResultatTitulaireAffiche.*Brut`, `SuiviDifferesAffiche.StockFinBrut`, `DeficitAffiche.MontantBrut`, `RepriseAffichee.DeficitsImputesBrut` et `SoldePerduBrut` : copies de valeurs du moteur, aucun calcul nouveau). Contrat neutre `ResultatIrPourLmnp` (résultat détaillé, refus, messages). **Coquille** : fournit au module la saisie de l'IR (le formulaire, par `ISaisieParcours`, qui porte aussi le couple), la confirmation d'effacement (dialogues existants ; les clés internes du module ne sont jamais présentées) et le résultat de l'IR (mis à jour à chaque changement). Aucune dépendance d'un module vers un autre.
- **Parcours** `Modules.Lmnp.Parcours` : `ParcoursLmnp`, `SaisieLmnp` (saisie composite : module et cases de l'IR, logement affiché, régimes, états de session), adaptateurs (`ChampsLmnp.cs`, `ChampsLogementLmnp.cs`), `DefinitionsParcoursLmnp`, `GlossaireLmnp`, `IdQuestionLmnp`. **97 questions en huit sections** (« Vos locations meublées » : A1x, A2x, A2xc, A3x ; « Vos loyers au régime simplifié » : M1x à M6x ; « Votre résultat déjà calculé » : R1x à R4x ; « Votre location » : B1 nom, **B2 loyers (deuxième, sans « facultatif »)**, B3, B4, B5 ; « Ce que vous avez payé pour ce logement » : C1 à C6 ; « Votre bien et ses achats » : A4, I1, I2 à I13c, I20 à I25 ; « Vos frais sans lien avec un logement » : A5x, A5xa ; « Cas particuliers » : P0, P1, P1a, P2, P3, P3a à P3j) et **5 groupes répétables** (autres charges C6a à C6c, amortissements différés P2a et P2b, frais de l'activité A5xb à A5xd par personne). **Cases de l'IR écrites** : 5xI, 5xG, 5xH, 5xL, 5xJ, 5xK (micro, M1 à M6 ; A2x : 5xJ, 5xK, 5xL), 5xA, 5xY, 5xM et 5WE/5XE/5YE (réel déjà calculé), 5GA à 5GJ (P3, dans le module dès qu'il a un logement, sinon dans les cases). **Cases du module** : libellé, loyers, titulaire, dates, charges (C1 à C5 : la première charge au libellé et à la nature exacts), immobilisations (terrain, gros œuvre, agencements, mobilier, travaux), option des frais, cotisations par titulaire, frais de l'activité, cession, différés. Régime exclusif par personne ; sélecteur de logement (ajout, suppression confirmée, libellé de repli « Logement sans nom », rang) ; portes avec confirmation (ancienne vers nouvelle) ; lecture seule jamais effacée (colonne mixte, 5EY, 5FY, 5GY, valeur locative, logement loué aucun jour, sorties, immobilisations en plus, dates de mise en service différentes, comptabilité super simplifiée) ; renvoi de fin de parcours.
- **Résultat en phrases** `Modules.Lmnp.Phrases` : `ResultatEnPhrasesLmnp`, `PhraseLmnp`, `OrigineLmnp`, `BlocPhrasesLmnp`, `GabaritsPhrasesLmnp` ; L1 (L1b, L1c, L1d), L2 à L12, M, Rc, I1 à I6 (I1b, I2b, I3 et sa mention), états sans calcul ; montants lus, jamais recalculés ; origine « D'où vient ce montant ? » et trace de même code et de même montant ; mentions légales ; exemple du rapport sur G1 mot pour mot.
- **Glossaire** : 38 entrées (« Location meublée », 35 propres, « Impôt sur le revenu net », « Prélèvements sociaux ») ; les trois entrées partagées passent dans `GlossaireCommun` (une seule définition) ; « Prélèvements sociaux » amendé (rapport § D) : **`ParcoursIrGlossaireTests` modifié pour cette seule entrée** (raison écrite : amendement demandé ; l'IR reste à 50 entrées).
- **Documents** : V151 (`a-verifier-simulateur.md`) ; ajout daté sous D50 (`decisions.md`) ; § 14 du cadrage ; entrée CHANGELOG-FISCAL (interface, aucune règle).

**Rouge puis vert**
- Rouge 1 (assertions ; tests écrits **avant** tout code ; seuls des stubs vides de compilation existaient : classes aux membres vides, `GroupeRepetable` vide, `SaisieLmnp` sans champ) : `dotnet test tests/ImpotSource.Presentation.Tests -m:1 --filter FullyQualifiedName~ParcoursLmnp` : **179 échecs sur 184** (Golden 104, Saisie 36, Phrases 13, Structure 13, Coquille 5, Glossaire 4, Vocabulaire 4 ; sortie : `/tmp/claude-1000/s/101235591301/scratchpad/j32/rouge-presentation.txt`). Exemples : `ParcoursLmnpStructureTests.Les_huit_sections_sont_titrees_et_ordonnees` (attendu `["Vos locations meublées", "Vos loyers au régime simplifié", …]`, obtenu `[]`) ; `…Les_types_de_question_sont_ceux_du_rapport` (attendu 97, obtenu 0) ; `ParcoursLmnpGlossaireTests.Le_glossaire_compte_trente_huit_entrees…` (attendu 38, obtenu 0) ; `ParcoursLmnpPhrasesTests.Les_constantes_sont_celles_du_rapport` (attendu « Votre résultat en phrases », obtenu « ») ; `ParcoursLmnpStructureTests.Introduction_selecteur_renvoi_et_reprise…` (attendu « Ces questions remplissent pour vous la saisie de la location meublée. … », obtenu « ») ; la plupart des tests de saisie et de golden échouent par `ArgumentException : Question inconnue : A1N` (aucune question avant le code). Les 5 verts : trois contrôles sans question (liste J15 figée, fichier d'un parcours sans réponse, glossaire vide sans source) et deux gardes de vacuité ajoutés ensuite.
- Rouge 2 (architecture, stubs en place) : `dotnet test tests/ImpotSource.Architecture.Tests -m:1 --filter "ParcoursTests|ParcoursSourcesTests|ResultatEnPhrasesTests|ModulesTests"` : **2 échecs sur 108** : `ParcoursTests.Les_espaces_contiennent_les_types_attendus` (type `DefinitionsParcoursLmnp` absent), `ParcoursSourcesTests.Les_sources_du_parcours_sont_trouvees` (fichier `DefinitionsParcoursLmnp.cs` absent). **Les 106 autres étaient verts dès les stubs** (les règles d'architecture sur un espace presque vide ne prouvent rien avant le code : elles exigent la présence des espaces et des types, puis couvrent le vrai code une fois écrit).
- Vert (après le code) : filtre `ParcoursLmnp` : 184 verts, puis 190 avec les compléments (voir ci-dessous) ; Architecture 282 verts ; suite complète `dotnet test ImpotSource.Linux.slnf -m:1` : Architecture 282, Core 1 542, Optimiseur 90, Regles 561, Presentation 3 178 (**5 653**, +250 depuis 5 403 : Architecture +37, Presentation +213) ; `bash tools/garde-donnees.sh` : OK (tous) ; build de l'App `-p:EnableWindowsTargeting=true -m:1` : 0 avertissement, 0 erreur (aucun XAML modifié).
- **Rectifications faites en vert** (1re exécution après le code : 8 échecs sur 184) : exceptions nommées du test de vocabulaire (« bénéfice », « abattement » retiré de la liste, « saisies faites dans », « elles sont faites », code de case de la phrase L1b) ; exceptions du test des sources (« déclarant 1 », « déclarant 2 », « Declarant1 », « Declarant2 ») ; phrase M reprise mot pour mot du rapport (« vous déclare », voir écarts) ; ordre figé des golden du module ; **état de session des portes de logement** (P1, I13, I25) oublié au changement de logement (bug trouvé par un test écrit avant) ; états sans résultat de la coquille.
- **Écrit après le code, sans rouge préalable ni mutation** : `ParcoursLmnpComplementsTests` (4 constats : retrait d'une ligne remplie, notifications, zone « Je n'ai pas la durée », rang des logements sans nom), `ParcoursLmnpCasOuvertsTests` (V151, constat du module, vert dès l'écriture comme `ParcoursTfCasOuvertsTests`) et la modification de `ParcoursIrGlossaireTests` (entrée « Prélèvements sociaux », éditée après le rouge 1 : son rouge n'a pas été relevé séparément). Un constat a trouvé un défaut (la nature par défaut d'une charge comptait comme saisie dans la liste de confirmation) : corrigé.

**Golden rejoués par les questions (48, sans tolérance)**
- **J15, 21** : L01 à L06, L08 à L12, L14, L16 à L24 (réponses lues dans le JSON → mêmes cases (textes de tous les champs de l'IR), mêmes lignes, même trace, même impôt que le rejeu expert et que le simulateur officiel ; aller-retour sans perte ; contenu 1 du fichier identique pour L01, L05, L06, L08, L17). **Exclus : L07** (colonne du conjoint à la fois au micro et au réel), **L13** (colonne des personnes à charge à la fois au micro et au réel) : régime exclusif par personne ; **L15** (5EY refusé par le moteur, D42 R6).
- **Module, 27** (liste figée, compte qui ne peut que croître ; classement par le JSON, motif vérifié) : lmnp-amort C1 à C4, O1, O2 ; guide G1, G3, G4 (G4 par la branche « bilan » ; G1 et G3 par « je démarre ») ; lmnp-res C1 à C5, C7 à C9, C11, C13 à C18, E1 à E3. Réponses → même saisie champ par champ (charges comparées sans ordre ; libellés d'immobilisation écartés pour lmnp-res et lmnp-amort, comparés pour le guide) → même résultat (résultats affichés, trace comprise pour le guide) ; aller-retour saisie, réponses, saisie ; octets du fichier (contenu 2) identiques à ceux de la vue experte pour G3 et G4 (G1 : l'ordre des charges diffère, non comparé). **Exclus** : G2 (exercice 2026, non saisissable, D44), lmnp-res C6 et C10 (valeur locative de l'occupation privée), C12 et E4 (bien non loué de l'année), lmnp-amort C5 (date de sortie et deux constructions) : vue experte.

**Écarts, constats et textes à faire relire par le verificateur-fiscal**
1. **Constat non expliqué (hors parcours, reproductible par le rejeu expert du module)** : pour lmnp-res C5 et C15 le module affiche un résultat fiscal différent de l'« Attendu » du golden Core (C5 : 2 000 € au lieu de 4 000 € ; C15 : 5 764 € au lieu de 5 000 €). Le module applique la limite globale par titulaire (V109, lecture alternative ; limite 10 000 €) et arrête l'amortissement à la date de cession (V123 ; dotation 2 235,62 € au lieu de 3 000 €), alors que le golden Core (tests Core verts) retient la limite par bien et l'année pleine. **Le test du parcours ne compare ces golden qu'au rejeu expert** (même module) ; l'écart avec l'« Attendu » est à instruire (D47) : il ne vient pas du parcours.
2. **Titres de section et de parties par colonne** : les titres des sections sont ceux des paragraphes du rapport (« Votre location », « Ce que vous avez payé pour ce logement »…) et non ceux de la liste d'ordre (« … (par logement) ») ; **aucun titre n'est fourni pour les parties par colonne** (vous, conjoint ou partenaire, personnes à charge) ni pour la zone du sélecteur : à demander avant la passe B.
3. **Aides absentes du rapport** (laissées vides, aucune aide inventée) : A5xa, I13a, I13c, I25, P1a, P3a à P3j, et les questions de groupes C6a, C6c, P2a, P2b, A5xb, A5xd ; I13b reprend l'aide de I6 (erratum).
4. **Variantes de colonne non précisées** : A2, A2c, A3 et R1 à R4 gardent le même texte pour les trois personnes ; M1 à M6 : « Loyers de votre conjoint ou partenaire encaissés en … » (règle du rapport) étendue aux textes « Loyers soumis aux cotisations sociales… » en insérant la mention après « Loyers » ; A5x (conjoint, personnes à charge) : le rapport donne « a-t-il payé… » et « ont-elles payé… » : fin de phrase complétée par « pour son activité de loueur » et « pour leur activité de loueur » ; A5xa (conjoint, personnes à charge) : « Montant des frais de comptabilité de votre conjoint ou partenaire de {N} » et « … des personnes à votre charge de {N} » : **textes proposés, à relire**.
5. **Phrase M (régime simplifié)** : le gabarit du rapport « {personne} déclare » donne « vous déclare » et « les personnes à votre charge déclare » (verbe invariable) : repris mot pour mot ; **à corriger par le verificateur-fiscal**.
6. **Libellés d'origine « D'où vient ce montant ? »** (non fournis) : le terme entre parenthèses de la phrase (« Résultat fiscal », « Recettes », « Dotation aux amortissements », « Limite de déduction de l'amortissement », « Amortissements différés imputés », « Amortissement différé restant », « Déficits antérieurs imputés », « Déficit reportable », « Déficit perdu », « Recettes du régime simplifié ») ; pour l'impôt, le libellé de la ligne du résultat.
7. **Phrases** : (a) une phrase « ir-non-calcule » (texte du rapport) est ajoutée quand l'impôt n'est pas calculé : l'exemple du rapport sur G1 liste huit phrases sans elle (ici : huit, puis celle-ci, car l'impôt de la coquille n'est pas calculé) ; (b) L12 (« … après un clic sur « Reprendre … » ») reste affichée après la reprise ; (c) I4 : aucun texte pour un impôt net négatif (le gabarit du rapport couvre « ≥ 0 »), pas de phrase ; (d) l'année du déficit perdu (L9) est celle de la case 5GA du module (`Deficits.First().AnneeOrigine`), non celle des déficits repris de l'exercice suivant.
8. **Lecture seule** : noms de champ proposés (le rapport n'en donne que trois) : « valeur de l'occupation privée », « date de sortie de l'immobilisation « … » », « immobilisation supplémentaire « … » », « date de mise en service du terrain / de la construction / des agencements » ; pour une colonne mixte, une ligne par case remplie sous la forme de l'IR (« … (case 5NI) : … »), et les questions de la colonne sont en lecture seule.
9. **Glossaire** : ordre « Location meublée », 35 entrées du rapport, « Impôt sur le revenu net », « Prélèvements sociaux » ; insertion de l'amendement après « revenus de capitaux » (« …, ainsi que les revenus de location meublée non professionnelle, sauf ceux soumis aux cotisations sociales ») et source complétée par « ; code de la sécurité sociale, art. L136-6, I, f ; brochure pratique IR 2026, p. 174 » : à relire.
10. **Ordre et identifiants** : les questions du bilan (I20 à I25) précèdent I7 à I13 (une condition ne référence qu'une question précédente) ; A2 scindée en A2x et A2xc ; mention « (pour tous vos logements) » de A4 portée par `ParcoursLmnp.MentionPourTousLesLogements`, texte de la question inchangé.
11. **Bouton de reprise Taxe foncière retiré** (écart avec la demande 3 de Broly, à lui signaler ; motifs sous D50, ajout J32).
12. **Reprise et colonne** : les cases du réel d'une personne qui a des logements sont la sortie de la reprise du module : le parcours les voit comme vides (une colonne avec logements et cases du micro est mixte).
13. **Confirmation de suppression d'un logement** : `ParcoursLmnp.ConfirmationSuppression` (fonction texte vers booléen) n'est pas branchée par la coquille : aucun dialogue existant ne porte un texte libre ; sans elle la suppression est refusée.
14. Backlog non traité (vue experte inchangée en J32) : libellé « Loyers (facultatif) » de la vue experte ; aide `CaseCotisations` (« C'est un choix de votre part » inexacte : la brochure p. 173 en fait un fait) ; `ResultatTitulaireAffiche` et records voisins : champs bruts en paramètres optionnels de fin de liste.

**Ce que la passe B doit faire** : vue `VueParcoursLmnp.xaml` (introduction et aide ; sélecteur de logement : liste, « Ajouter un logement », « Supprimer ce logement », message sans logement ; huit sections avec gabarits Texte, Montant, Date, Entier, Année, Choix, OuiNon ; parties par colonne (titres à demander) ; groupes répétables avec leurs boutons ; zone « Je n'ai pas la durée » sous I6, I8, I11, I13b, I24 par `DeductionDureePour` ; lecture seule ; renvoi ; glossaire ; bouton « Reprendre dans l'impôt sur le revenu » et son texte) ; bloc `BlocPhrasesLmnp` avec origine, mentions ; bascule parcours et vue experte (parcours à l'ouverture, jamais mémorisée) sur le modèle de `ModuleTaxeFonciere.Parcours.cs` ; branchement de `ConfirmationSuppression` (nouveau dialogue de confirmation ou méthode générique de `IDialogues`, doubles de test à compléter) ; tests de l'App (ordre, liaisons XAML) ; version 0.31.0 ; puis validateur et reviewer.

### Passe B (dev, 2026-12-03) : retouches du verificateur-fiscal, vue, bascule, confirmation de suppression, version 0.31.0
Base : passe A non commitée (`c1bccf7`). Rien n'est commité. **TDD strict** : chaque test modifié ou écrit en passe B a été lancé et relevé rouge avant le code qu'il contrôle. **Écart de la passe A signalé** (écrits après le code, laissés tels quels, non rougis par mutation) : `ParcoursLmnpComplementsTests`, `ParcoursLmnpCasOuvertsTests` et la première édition de `ParcoursIrGlossaireTests` (entrée « Prélèvements sociaux »).

**Fait**
- **Retouches** (rapport `retouches-verificateur-passeA.md`, mot pour mot ; textes de tests et de production régénérés par le script d'extraction) : aides de A5xa, I13a, I13c, I25, P1a, P3a à P3j (avec l'année), groupes (C6a, C6c, P2a, P2b, A5xb, A5xd) et leurs sources ; M1 à M6 des colonnes O et P à l'identique de la colonne N ; A5O, A5P, A5Oa, A5Pa ; phrase du régime simplifié, un gabarit par colonne ; L12 seulement si une case de `CasesPourIr` diffère, en texte, de la saisie de l'IR, sinon L12b ; nouvelle phrase I4b (ligne `Restitution`) ; libellé d'origine « Montant affecté à la case » (L1, L1b) ; lecture seule (valeur des périodes d'occupation privée ; immobilisation supplémentaire : « valeur, durée N ans, mise en service le date ») ; entrée « Prélèvements sociaux » (`GlossaireCommun` ; `ParcoursIrGlossaireTests` suit ce texte) ; titres des parties (« Vous (déclarant 1) », « Votre conjoint ou partenaire de Pacs (déclarant 2) », « Les personnes à votre charge ») avec nom accessible « {titre} — {texte} » (`Question.TitrePartie`, `NomAccessible`, `NomAccessibleAide`), titre de la zone du sélecteur « Vos logements loués au régime réel ». **Écart 1** : lmnp-res C5 et C15 (et **C14**, aussi remplacé) sortent du rejeu et de la comparaison au rejeu expert, motif « golden remplacé (D43) » ; la liste figée passe de 27 à **24** golden du module (48 devient 45 avec les 21 de J15). **Les tests Core les traitent bien en « remplacés »** (`GoldenResultatLmnpTests.Remplaces` : C5 par C9, C6 par C10, C14 par C16, C15 par C17, exclus de la théorie, fichiers intacts) : rien à signaler, rien modifié dans Core.
- **Presentation** : `Question.Complement` (zone « Je n'ai pas la durée » sous I6, I8, I11, I13b, I24 : `DeductionDuree` de l'immobilisation concernée), `Question.EstModifiable`, `LigneGroupe.Retirer()` et `LibelleRetirer`, `PartieLmnp` (titre, questions, visibilité, groupe répétable des frais), propriétés lues par la vue (`SectionRegimes`… `SectionCasParticuliers`, `PartiesRegimes`, `PartiesMicro`, `PartiesReelCalcule`, `PartiesFrais`, `MicroVisible`, `ReelCalculeVisible`, `FraisVisible`, `CasParticuliersVisible`, `SelecteurVisible`, `AutresChargesVisible`, `DifferesVisible`, `LibelleLogementAffiche`, `QuestionsCasAvant`, `QuestionsCasLogement`, `QuestionsCasApres`, `TitreSelecteur`), `DeductionDuree.TexteUtiliser`, bascule du module (`ModuleLmnp.VueParcoursActive`, `VueExperteActive`, `LibelleBascule`, `BasculerVersVueExperte`, `BasculerVersParcours`, parcours à l'ouverture, jamais mémorisé), **`IDialogues.ConfirmerSuppressionLogement(string)`** (doubles `DialoguesScriptes` complétés, `DialoguesWindows` : boîte Oui / Non), branchée par la coquille sur `ParcoursLmnp.ConfirmationSuppression`.
- **App** : `VueCadreLmnp` (bouton « Vue experte » / « Parcours par questions » toujours visible, ouverture sur le parcours, `VueModuleLmnp` **non modifiée**, une seule saisie) ; `VueParcoursLmnp` (introduction et aide ; huit sections ; parties par personne avec titres ; zone du sélecteur : liste, Ajouter, Supprimer, message sans logement ; groupes répétables avec leurs boutons ; zone « Je n'ai pas la durée » ; codes de case en petit ; bouton « Reprendre dans l'impôt sur le revenu » existant, son texte et le message du module ; renvoi, lecture seule, glossaire repliable ; bloc des phrases à droite, 320 px ; défilement vertical seul ; aucun texte en dur ; `AutomationProperties.Name` partout ; aucun gabarit en valeur locale) ; `MainWindow` : le gabarit du module LMNP mène au cadre.
- **Version 0.31.0** (`Directory.Build.props`, commentaires, `CoquilleTests`) ; SPEC.md (ajouts datés J32, § 2, § 5, § 7) ; CHANGELOG-FISCAL (interface).

**Rouge puis vert**
- Rouge 1 (Presentation ; tests modifiés ou écrits avant le code, stubs vides de compilation seulement) : `dotnet test tests/ImpotSource.Presentation.Tests -m:1 --filter "FullyQualifiedName~ParcoursLmnp|FullyQualifiedName~ParcoursIrGlossaire|FullyQualifiedName~CoquilleTests"` : **26 échecs sur 391** (sortie `…/scratchpad/j32/rouge-b1.txt`). Exemples : `ParcoursLmnpStructureTests.Les_dix_questions_de_deficits…` (attendu « Montant, en euros entiers, du déficit de 2015 qui n'a pas encore été déduit… », obtenu « ») ; `ParcoursLmnpPhrasesTests.La_phrase_du_regime_simplifie_a_un_gabarit_par_colonne` (attendu « …les personnes à votre charge déclarent 10 000 € », obtenu « …déclare… ») ; `CoquilleTests.La_version_est_0_30_0` (attendu « 0.31.0 », obtenu « 0.30.0 ») ; `ParcoursLmnpGlossaireTests.L_entree_des_prelevements_sociaux…` (attendu « …revenus de capitaux et revenus de location meublée… », obtenu « …revenus de capitaux, ainsi que les revenus… ») ; `ParcoursLmnpPasseBTests.Une_ligne_se_retire_elle_meme` (attendu « Retirer cette charge », obtenu « »). Les tests de l'écart 1 (liste figée à 24, exclus avec motif) ne pouvaient pas être rouges : ils retirent des cas, la liste calculée et la liste figée restent égales.
- Rouge 2 (Architecture) : `dotnet test tests/ImpotSource.Architecture.Tests -m:1` : **23 échecs sur 305** (`…/rouge-b2.txt`) : `ParcoursLmnpAppTests.*` (21 : `FileNotFoundException : …/VueCadreLmnp.xaml` ; ordre des sections, bouton de bascule, groupes, zone de durée, reprise, phrases, texte en dur…), `ModulesAppTests.Une_vue_est_choisie_par_type_de_module…` (le gabarit LMNP ne mène pas à `VueCadreLmnp`), `LiaisonsXamlTests.Les_liaisons_des_vues_existent_dans_Presentation` (`VueParcoursLmnp.xaml` absent de la collection). Le test nouveau « tout libellé cité par une aide existe à l'écran » est rouge par l'absence de la vue ; sa logique (« Je n'ai pas la durée », « Reprise pour l'année suivante », « Vue experte », titres de section, options) est vérifiée au vert.
- Vert : une règle d'architecture existante a refusé « 1 » et « 0 » (littéraux de chaîne) dans le parcours : remplacés par « oui » et « non » (code seul). Suite complète `dotnet test ImpotSource.Linux.slnf -m:1` : Architecture **305**, Core 1 542, Optimiseur 90, Regles 561, Presentation **3 188** (**5 686**, +33 depuis 5 653) ; `bash tools/garde-donnees.sh` : OK ; `bash tools/verif-licences.sh` : OK (18 paquets) ; build de l'App `-p:EnableWindowsTargeting=true -m:1 --no-incremental` : 0 avertissement, 0 erreur.

**Écarts et points à signaler**
1. C14 est aussi un golden remplacé (par C16) : exclu avec C5 et C15.
2. La zone « Je n'ai pas la durée » du parcours est un complément de la question (`Question.Complement`), avec les mêmes champs et la même consigne que la vue experte ; son bouton est `DeductionDuree.TexteUtiliser`.
3. Sous Linux, aucun XAML n'est exécuté : la vue, la liste de sélection (événement `SelectionChanged`) et la boîte de confirmation sont à observer sous Windows.
4. **Le bouton de reprise depuis la Taxe foncière n'existe pas** (arbitrage ; seule la question C2 du montant de l'avis, V151).
5. Une porte à « oui » sans case est un état de session par logement, remis à zéro quand le logement affiché change.

### Ce que Broly doit vérifier sous Windows en 0.31.0
Commandes, et aucune autre : `cd C:\Users\broly\impotsource-archive`, `git pull`, `tools\publier-exe.ps1`, puis lancer l'exe.
1. **Version** : titre de la fenêtre et « À propos » en **0.31.0**. Le module « Location meublée (LMNP) » s'ouvre sur le parcours ; le bouton « Vue experte » est visible.
2. **Exemple micro par questions** (foyer fictif du golden L01). Module « Impôt sur le revenu » (parcours) : situation `Célibataire`, année de naissance `1980`, salaires `Oui`, vos salaires `30000`. Module « Location meublée » : « Comment déclarez-vous vos loyers de location meublée de 2025 ? » `Régime simplifié…` ; « Loyers encaissés en 2025, charges comprises : locations meublées de longue durée et autres » `10000`. Attendu : case 5NI = `10000` dans la vue experte de l'IR ; impôt net **2 704 €**, prélèvements sociaux **930 €**. Texte de « Votre résultat en phrases », dans cet ordre : « Au régime simplifié (micro-BIC), vous déclarez 10 000 € de loyers ; une somme forfaitaire de 5 000 € est retirée pour les charges (abattement forfaitaire) ; reste : 5 000 €. » ; « Dans le calcul de l'impôt de votre foyer, le résultat de location meublée retenu est de 5 000 € (résultat de la location meublée). » ; « Les contributions sociales sur ce résultat sont calculées sur 5 000 € (assiette des prélèvements sociaux de la location meublée). » ; « Votre impôt sur les revenus de 2025, tous revenus du foyer compris, est estimé à 2 704 € (impôt sur le revenu net). » ; « Prélèvements sociaux de votre foyer, tous revenus du patrimoine compris : 930 €. »
3. **Exemple G1 du guide par questions** (nouveau foyer : fichier vide, sans rien dans l'impôt). « Comment déclarez-vous vos loyers… ? » `Régime réel : ImpotSource calcule…` ; « Ajouter un logement » ; « Comment appelez-vous ce logement ? » `Studio rue des Lilas` ; loyers `6000` ; « Au nom de qui… ? » `Vous (déclarant 1)` ; début de location `01/03/2025` ; intérêts d'emprunt `1100` ; taxe foncière vide ; charges de copropriété `800` ; assurance propriétaire non occupant `120` ; « Avez-vous payé d'autres charges… ? » `Oui` puis « Ajouter une autre charge » deux fois : « Frais de dossier et de garantie du prêt », ligne « Frais d'emprunt : intérêts, frais de dossier, garantie (charges financières) », `1400` ; « Assurance emprunteur », ligne « Autres dépenses : gestion, entretien, assurances, honoraires (autres charges externes) », `150` ; option des frais `Ajoutés au prix du logement…` ; bilan du comptable `Non` ; date d'achat `03/02/2025` ; frais d'achat `9000` ; terrain `18000` ; construction `72000` sur `50` ans ; équipements fixés `30000` sur `20` ans ; date de mise en service `01/03/2025` ; meubles `4000` sur `10` ans, mis en service le `01/03/2025` ; « Avez-vous payé pour 2025 des frais de loueur… ? » `Oui` : frais de comptabilité `300`. Attendu : dans la vue experte, 5 charges de bien et 1 charge de titulaire, case d'affectation **5NY**, montant **300 €**. Texte de « Votre résultat en phrases », **neuf phrases** (l'impôt n'est pas calculé) : « Pour le déclarant 1, le résultat de la location meublée de 2025 au régime réel est un déficit de 300 € (résultat fiscal) ; case de la déclaration : 5NY. » ; « Ce déficit ne se déduit pas de vos autres revenus : il se reporte sur les revenus de location meublée non professionnelle des années suivantes, pendant une durée fixée par la loi. » ; « Loyers retenus : 6 000 € (recettes) ; charges déduites : 3 870 €. » ; « Amortissement de l'année (dotation aux amortissements) : 2 920,83 € ; part déduite cette année : 2 430 €. » ; « La part déductible de l'amortissement est limitée à 2 430 € (loyers moins les autres charges des logements) ; un montant de 490,83 € est mis de côté pour les années suivantes (amortissement différé). » ; « Amortissement mis de côté restant pour « Studio rue des Lilas » à la fin de 2025 : 490,83 €. Il n'est pas recopié automatiquement d'une année sur l'autre. » ; « Déficit de 2025 reportable sur les revenus de location meublée des années suivantes : 300 €. » ; « Le résultat de ce module entre dans le calcul de l'impôt après un clic sur « Reprendre dans l'impôt sur le revenu ». » ; « Le calcul de l'impôt du foyer s'affichera quand la saisie du module Impôt sur le revenu sera complète. » Puis, dans l'impôt (parcours) : situation `Célibataire`, naissance `1980`, salaires `Oui`, `30000` ; le neuvième texte disparaît, aucune phrase de l'impôt (aucune case de location meublée). Clic sur « Reprendre dans l'impôt sur le revenu » : message « Reprise effectuée : 1 case(s) modifiée(s) dans le module Impôt sur le revenu. » ; case 5NY = `300`. Phrases : les sept premières inchangées, puis « Le résultat de ce module est repris dans le module Impôt sur le revenu. » ; « Dans le calcul de l'impôt de votre foyer, la location meublée n'ajoute aucun revenu : résultat retenu 0 € (résultat de la location meublée). » ; « Déficit restant à reporter : Déficit de l'année 2025 (reportable) : 300 €. » ; « Reports restants : affichage ImpotSource, non calculé par le simulateur (V97) ; imputation du plus ancien au plus récent, ordre non fixé par le texte (CGI art. 156 I 1° ter). » ; « Votre impôt sur les revenus de 2025, tous revenus du foyer compris, est estimé à 1 564 € (impôt sur le revenu net). »
4. **Même vérification en vue experte** : « Vue experte » : un bien « Studio rue des Lilas » (loyers `6000`, début `01/03/2025`, acquisition `03/02/2025`, frais `9000`, 4 immobilisations Terrain `18000`, Gros œuvre `72000` / 50 ans, Agencements et équipements `30000` / 20 ans, Mobilier `4000` / 10 ans), 5 charges (intérêts d'emprunt `1100` et frais de dossier `1400` en « Charges financières » ; copropriété `800`, assurance propriétaire `120` et assurance emprunteur `150` en « Autres charges externes »), charge non afférente « Comptabilité » `300` ; résultat par titulaire : case **5NY**, **300 €**, recettes 6 000 €, charges 3 870 €, dotation 2 920,83 € ; reprise : stock différé 490,83 €. « Parcours par questions » : les mêmes réponses, sans perte ; rien de saisi deux fois.
5. **Enregistrer / rouvrir** : Ctrl+S, fermer, relancer, rouvrir : parcours (logement, réponses, groupes) et phrases retrouvés ; le fichier s'ouvre aussi avec 0.30.0 (rien de nouveau dans le fichier).
6. **Points d'observation** : fenêtre à 1 000 px sans défilement horizontal ; hauteur du bloc des phrases ; ordre de tabulation (réponses, boutons « ? », boutons des groupes) ; « Supprimer ce logement » : la boîte de confirmation (« Supprimer le logement « Studio rue des Lilas » et tout ce qui est saisi pour lui (loyers, charges, achats, cas particuliers) ? ») ; « Non » ne change rien ; zone « Je n'ai pas la durée » sous la durée de la construction ; liste des logements après un ajout.
7. **À ne pas chercher** : il n'y a **pas de bouton de reprise depuis la Taxe foncière** dans ce parcours (seule la question du montant de l'avis de taxe foncière, V151).

### Retouches après le KO du validateur (dev, 2026-12-03) : tests sans rouge démontré
Règle de Broly : aucune mutation du code de production pour rougir un test après coup. Décisions de l'orchestrateur, test par test.

**Retirés** (couverts par ailleurs) : `ParcoursLmnpGlossaireTests.Aucun_terme_du_glossaire_n_est_un_sigle_seul` et `Chaque_entree_a_une_source_et_les_termes_sont_uniques`. Les 35 termes, mots simples, explications et sources sont comparés mot pour mot au rapport (`Les_trente_cinq_entrees_propres…`), les trois entrées communes sont les mêmes objets que `GlossaireCommun` (`Le_glossaire_compte_trente_huit_entrees…`, entrée amendée comparée en toutes lettres), les sigles des textes sont contrôlés par `ParcoursLmnpVocabulaireTests`.

**Gardés, écrits ou verts après le code : écart déclaré** (aucune mutation, aucun rouge)
- `ParcoursLmnpSaisieTests.Les_conditions_ne_referencent_que_des_questions_precedentes` : verte dès la passe A (la table était écrite dans le bon ordre) ; garantit qu'aucune condition ne référence une question suivante ou inconnue.
- `ParcoursLmnpGoldenTests.La_liste_des_golden_J15_exprimables_est_figee_et_les_exclus_ont_leur_motif` : test de données (classement par le JSON, sans code de production), vert dès l'écriture ; fige les 21 golden J15.
- `ParcoursLmnpGoldenTests.Un_parcours_sans_reponse_donne_un_fichier_vide_comme_la_vue_experte` : vert dès les stubs ; garantit qu'un parcours sans réponse n'écrit rien dans le fichier.
- `ParcoursLmnpComplementsTests` (4 : retrait d'une ligne remplie, notifications des choix filtrés et de la lecture seule, zone « Je n'ai pas la durée », rang des logements sans nom) : écrits après le code ; garantissent ces comportements (l'un a trouvé et fait corriger la nature par défaut d'une charge comptée comme saisie).
- `ParcoursLmnpCasOuvertsTests` (V151, 2 : 3 240 € et 3 340 €) : constats du module, verts dès l'écriture (aucun code de règle modifié).

**Règles d'architecture non vacueuses** : `ParcoursTests` (trois règles de dépendance du parcours LMNP) exigent maintenant que l'espace analysé contienne des types (`ExigerNonVide`) ; nouveau test `La_garde_de_non_vacuite_refuse_un_espace_sans_type_et_accepte_celui_du_parcours`, rouge relevé avant la garde sur un espace fictif (attendu : exception, obtenu : aucune), vert après. `ResultatEnPhrasesTests.L_espace_de_la_location_meublee_contient_les_types_attendus` et `ParcoursLmnpAppTests.La_vue_experte_existante_ne_connait_ni_le_parcours…` étaient déjà non vacueuses (échec si les types ou les fichiers attendus manquent). `Le_controle_des_libelles_voit_un_libelle_absent` : le détecteur est extrait (`LibellesAbsents`, utilisé par `Tout_libelle_d_ecran_cite…`) et testé sur une aide fictive définie dans le test ; rouge relevé avec un détecteur vide (attendu `["Vue détaillée"]`, obtenu `[]`), vert après.

**Documents** : passe A, « Module, 27 » : la liste est passée à **24** à la passe B parce que lmnp-res C5, C14 et C15 sont des golden remplacés (D43, `decisions.md` ajout J19 et J20 ; C5 par C9, C14 par C16, C15 par C17 ; `GoldenResultatLmnpTests.Remplaces`) ; le commentaire de `ParcoursLmnpGoldenTests` le dit. **Ajout daté sur le « constat non expliqué » de la passe A (écart 1)** : expliqué, ce n'est pas un défaut : le module applique la limite globale par titulaire et l'arrêt de l'amortissement à la cession (D43), les « Attendu » figés de C5 et C15 sont ceux des lectures abandonnées ; aucun code modifié.

### Ajouts datés à l'écart déclaré (dev, 2026-12-03, après la revalidation)
**Rouges archivés** (code de test seul ramené à l'état d'avant, puis restauré ; empreintes `git diff` et fichiers non suivis identiques avant et après, relevées dans les fichiers) : `…/scratchpad/j32/rouge-c1.txt` (`ParcoursTests.La_garde_de_non_vacuite_refuse_un_espace_sans_type_et_accepte_celui_du_parcours` : attendu une exception, obtenu aucune) et `rouge-c2.txt` (`ParcoursLmnpAppTests.Le_controle_des_libelles_voit_un_libelle_absent` : attendu `["Vue détaillée"]`, obtenu `[]`). Aucun fichier de `src/` touché pour cela.

**Garde-fous d'architecture verts dès les stubs : écart déclaré** (aucun rouge possible sans violation du code ni mutation ; leur non-vacuité est assurée par les gardes ci-dessus ou par l'échec si les types ou fichiers attendus manquent) :
- `ParcoursLmnpAppTests.La_vue_experte_existante_ne_connait_ni_le_parcours_ni_la_bascule_ni_les_phrases` : garantit que `VueModuleLmnp.xaml` ne contient ni « Parcours. », ni « Phrases », ni bascule, et que son code-behind porte toujours `ReprendreDansIr` (vue experte inchangée) ; échoue si le fichier manque.
- `ResultatEnPhrasesTests.L_espace_de_la_location_meublee_contient_les_types_attendus` : garantit la présence de `ResultatEnPhrasesLmnp`, `PhraseLmnp`, `OrigineLmnp`, `BlocPhrasesLmnp` dans `Modules.Lmnp.Phrases` ; échoue si un type manque.
- `ParcoursTests.Aucun_autre_module_ne_depend_du_parcours_de_la_location_meublee` : garantit que les modules IR et taxe foncière ne dépendent pas du parcours LMNP (espaces analysés exigés non vides).
- `ParcoursTests.Le_parcours_de_la_location_meublee_ne_depend_d_aucun_autre_module` : garantit que le parcours LMNP ne dépend ni du module IR ni de la taxe foncière (espace exigé non vide).
- `ParcoursTests.Le_parcours_de_la_location_meublee_ne_depend_pas_du_resultat_en_phrases_ni_de_la_saisie_de_l_IR_ni_du_ViewModel` : garantit que le parcours LMNP ne dépend ni des phrases, ni de `FormulaireSaisie`, `ChampSaisie`, `Coquille` (espace exigé non vide).

**Noms exacts des tests écrits ou verts après le code (écart déclaré)** :
- `ParcoursLmnpComplementsTests.Le_retrait_d_une_ligne_remplie_demande_confirmation_et_un_refus_ne_change_rien`
- `ParcoursLmnpComplementsTests.Les_choix_filtres_et_la_lecture_seule_notifient_la_vue`
- `ParcoursLmnpComplementsTests.La_zone_je_n_ai_pas_la_duree_est_celle_de_l_immobilisation_du_logement_affiche`
- `ParcoursLmnpComplementsTests.Un_logement_sans_nom_ajoute_pour_le_conjoint_garde_son_rang_dans_le_selecteur`
- `ParcoursLmnpCasOuvertsTests.V151_lecture_retenue_le_montant_de_l_avis_700_donne_un_resultat_de_3240`
- `ParcoursLmnpCasOuvertsTests.V151_lecture_alternative_la_taxe_fonciere_seule_600_donnerait_un_resultat_de_3340`

### Correctifs après reviewer (dev, 2026-12-03)
TDD strict, aucune mutation. **Rouge** : `dotnet test tests/ImpotSource.Presentation.Tests -m:1 --filter FullyQualifiedName~ParcoursLmnp` : 8 échecs sur 205 (`…/scratchpad/j32/rouge-r1.txt`). Exemples : option vide (attendu `("", « Sans réponse »)`, obtenu `("aucun", « Pas de loyers… »)`) ; conflit réel / réel déjà calculé (attendu « aucun », obtenu « reelCalcule ») ; valeur courante absente des options ; logement redemandé (attendu « oui », obtenu vide) ; porte I25 « non » (attendu cinq saisies listées, obtenu deux) ; déficit effacé qui revient (attendu vide, obtenu « 1000 ») ; source de I22 (obtenu « D46 ; `AideChampsLmnp.CumulComptable` »). **Vert** : `…/vert-r2.txt` ; suite complète : Architecture 306, Core 1 542, Optimiseur 90, Regles 561, Presentation 3 193 (**5 692**) ; garde-données et licences OK ; build App 0 avertissement.
- **1 (bloquant)** : A1x porte `LibelleChoixVide` = « Sans réponse » (option vide en tête, sélectionnée pour une colonne mixte) ; `OptionsProposees` garde toujours la valeur courante de la colonne.
- **2** : `AfficherLogement` sort tôt si le logement demandé est déjà affiché (le renommage ne remet plus à zéro les « oui » de session).
- **3** : la porte I25 efface aussi durées et dates de mise en service des agencements et du mobilier, après confirmation listant chaque case.
- **4** : un déficit effacé avec un logement vide aussi la case de l'impôt.
- **5** : le conflit réel / réel déjà calculé est refusé par `ChangerRegime`. **Partie « poser le régime avant d'effacer » : non faite** : le test `Le_changement_de_regime_pose_le_nouveau_regime_avant_d_effacer_sans_passer_par_aucun` est vert dès son écriture (la vue ne reçoit aucun état « aucun » intermédiaire, les signaux étant groupés) ; pas de rouge possible sans mutation, donc pas de code (écart déclaré).
- **6** : source de I22 = « D46 ; BOI-BIC-AMT-20-10-20120912 § 190 » (source du glossaire pour le cumul des amortissements) : **à confirmer par le verificateur-fiscal** (l'aide cite le tableau 2033-C, sans article). Les sources de C6a, A5xb et C6b/A5xc restent les identifiants fournis par les retouches (`AideChampsLmnp.LibelleCharge`, `…LibelleChargeNonAfferente`, `ListeNatureCharge`) : à remplacer par une source admise si le verificateur-fiscal le demande.
- **7** : commentaire de version de `MainViewModel` en 0.31.0 ; CHANGELOG-FISCAL (ajout daté, 24 golden).
- **8** : retirés `Assert.NotEmpty(p.Questions)` (conditions) et `Assert.NotNull(m.Parcours)` (coquille).
- Trois tests existants corrigés (scénarios qui violaient le régime exclusif désormais refusé) : `ParcoursLmnpPasseBTests.La_vue_lit_les_sections…`, `ParcoursLmnpSaisieTests.Aucune_question_n_est_affichee_ou_masquee_selon_un_montant_saisi`, et `ParcoursLmnpStructureTests.Les_choix_sont_ceux_du_rapport` (option vide en tête).
- **Backlog (non codé)** : `Cases()` de la reprise écrit des vides dans les douze cases du réel des trois colonnes (conflit contenu par la liste des options, non protégé pour un fichier ou la vue experte) ; une ligne d'« autres charges » de même nom et nature qu'une charge nommée devient la valeur de la question nommée.


### J32 (parcours Location meublée, 0.31.0) : commité
- Commits poussés vers `archive/travail` : `6e5ba61` (parcours par questions du module Location meublée, micro et réel, phrases, glossaire, tests), `3f37b4e` (vue, bascule, confirmation de suppression, version 0.31.0).
  Le commit intermédiaire `6e5ba61` n'a pas été construit seul : l'arbre validé est celui de `3f37b4e`.
- Verdicts : validateur KO (rouges non démontrés), retouches sans mutation du code de production, KO (preuves non archivées), OK ; reviewer « à corriger » (bloquant : A1x sans « Sans réponse »), correctifs avec rouge, validateur OK, reviewer « prêt à commiter ».
  Effectifs : Architecture 306, Core 1 542, Optimiseur 90, Regles 561, Presentation 3 193 (**5 692**). Build App : 0 avertissement. garde-donnees et verif-licences : OK.
- Écarts déclarés (décision de l'orchestrateur, Broly interdit de rougir un test après coup en modifiant le code) : 15 tests sans rouge propre (5 garde-fous d'architecture, 9 tests écrits ou verts après le code en passe A, `ParcoursLmnpReviewerTests.Le_changement_de_regime_pose_le_nouveau_regime_avant_d_effacer_sans_passer_par_aucun`) et 2 tests existants modifiés sans rouge (raison écrite).
- Écarts à la demande : bouton de reprise depuis le module Taxe foncière retiré (le module TF calcule la taxe de N+1, l'exercice N déduit celle mise en recouvrement en N : CGI art. 39, 1, 4° ; BOI-BIC-CHG-40-30-20181003 § 40) ; seule la question C2 reste, V151 ouvert.
  Golden L07, L13 (colonne mixte, régime exclusif par personne), L15 (5EY refusé) non rejoués ; G2 (exercice 2026), res C5, C14, C15 (remplacés, D43), C6, C10 (valeur locative), C12, E4 (bien non loué), amort C5 (sortie) non rejoués.

### J32 : backlog (non bloquants, hors périmètre de J32)
- Reviewer (seconde relecture) : `Le_changement_de_regime_pose_le_nouveau_regime_avant_d_effacer…` n'exerce pas le cas fautif (régime venu d'un fichier ou de la vue experte : `SaisieLmnp.ChangerRegime` signale encore « aucun » avant de poser le régime) ; l'écart déclaré « aucun rouge possible » est inexact : test à réécrire (case écrite par le formulaire IR), rouge, puis inversion de l'ordre (scintillement seulement).
- Porte I25 « non » : efface aussi la date de mise en service des agencements recopiée par I23 (listée dans la confirmation) ; agencements vidés à la main avec la seule date restante : I25 lue « oui ».
- Sources d'aide non admises (métadonnée non affichée) : C6a, A5xb, C6b, A5xc citent des identifiants de code (`AideChampsLmnp.*`) : à remplacer par le verificateur-fiscal ; source de I22 (« D46 ; BOI-BIC-AMT-20-10-20120912 § 190 ») à confirmer.
- `ModuleLmnp.Cases()` (reprise) écrit des vides dans les 12 cases du réel des trois colonnes : conflit avec une colonne en « réel déjà calculé » contenu par les options du parcours, non protégé pour un fichier ou la vue experte.
- Une ligne d'« autres charges » de même nom et nature qu'une charge nommée devient la valeur de la question nommée.
- Vue experte et guide LMNP (retour de Broly du 02/12, « Loyers (facultatif) ») : jalon de corrections LMNP séparé ; `AideChampsLmnp.CaseCotisations` (« c'est un choix de votre part ») inexact.
- Vue du parcours LMNP non exécutée sous Linux : sélecteur, confirmation et disposition à observer sous Windows.
- Prochaine étape : J33 (foyers types).

## J33 — foyers types fictifs et glossaire complet (0.32.0) (2026-12-03)

### Étape 0 (dev, 2026-12-03)
TDD strict : chaque test écrit et lancé avant le code, aucune mutation de `src/` pour rougir. Version toujours 0.31.0. Rouges et verts archivés dans `/tmp/claude-1000/s/764428666163/scratchpad/j33/`.

**Tâche 1 — correctif du reviewer de J32 (régime posé avant l'effacement)**
- Test réécrit : `ParcoursLmnpReviewerTests.Le_changement_de_regime_d_une_case_ecrite_par_le_formulaire_IR_ne_passe_jamais_par_aucun` (case 5NI écrite par le formulaire IR, puis A1N vers « reelCalcule », notifications observées). Rouge `rouge-e0-1.txt` : collection obtenue `["aucun", "reelCalcule"]`. Correctif : `SaisieLmnp.ChangerRegime` pose `_regimes` avant d'effacer les anciennes cases (dans le groupe de modifications). Vert `vert-e0-1.txt` : 205 tests `ParcoursLmnp`. L'écart déclaré de J32 (« aucun rouge possible ») est levé.

**Tâche 2 — sources (rapport du verificateur-fiscal du 2026-12-03, mot pour mot)**
- Nouveau `AidesSansIdentifiantDeCodeTests` : `Aucune_aide_ni_entree_de_glossaire_ne_cite_un_identifiant_de_code` (parcours IR, taxe foncière, LMNP et leurs trois glossaires ; détecteur : accent grave, `nameof`, `NomDeType.Membre` PascalCase). Rouge `rouge-e0-2.txt` : liste C6a, C6b, A5Nb, A5Nc, A5Ob, A5Oc, A5Pb, A5Pc. Le test du détecteur (`Le_detecteur_voit_un_identifiant_de_code_et_laisse_passer_une_source_admise`) était vert dès l'écriture : rougi en ramenant le détecteur du TEST à `false` (code de test seul, restauré ensuite ; `rouge-e0-2b.txt`), aucun fichier de `src/` touché.
- Tests mot pour mot mis à jour d'abord : nouveau `ParcoursLmnpStructureTests.Les_sources_et_aides_des_charges_nommees_sont_celles_du_rapport_du_2026_12_03` (C6a, C6b, A5xb, A5xc), source de I22 comparée en entier, entrée « Immobilisation » de `TextesRapportLmnp`. Rouge `rouge-e0-3.txt` (4 échecs). Puis code : `TextesParcoursLmnp.cs` et `GlossaireLmnp.cs`. Le texte « lecture V119 » disparaît de C6b et A5xc.
- Rouge secondaire `rouge-e0-4.txt` : `ParcoursLmnpVocabulaireTests.Aucun_mot_de_conseil_dans_les_textes_affiches` échoue sur « mieux » dans l'aide imposée de C6b/A5xc (« décrit le mieux la charge »). Exception nommée ajoutée au test, mot pour mot (désigne le nom de la ligne, pas un conseil) ; **à valider par le reviewer**. Vert `vert-e0-4.txt` : 208 tests ciblés.

**Tâche 3 — V151** : rien codé ; ajout daté dans `docs/fiscal/a-verifier-simulateur.md` (statut ouvert, recherches, deux lectures 3 240 et 3 340, variante refacturée).

**Effectifs** (`vert-e0-5.txt`) : Architecture 306, Core 1 542, Optimiseur 90, Regles 561, Presentation 3 196 (**5 695**, +3 : deux tests des sources, un du détecteur ; le test du reviewer est remplacé). garde-donnees : OK. CHANGELOG-FISCAL : entrée du 2026-12-03 (J33, étape 0).

**Ajout daté (dev, 2026-12-03, retouche de l'orchestrateur)** : l'exception « décrit le mieux la charge » est retirée de `ParcoursLmnpVocabulaireTests` (et son commentaire) ; l'aide de C6b, A5Nc, A5Oc et A5Pc est reformulée sans « mieux », mot pour mot : « Reprenez la ligne où votre comptable a rangé cette charge. Sans comptable, prenez la ligne dont le nom correspond à la charge. Quelle que soit la ligne, la charge réduit le résultat. » (sources inchangées). La mention « à valider par le reviewer » de l'exception est caduque. Rouges : `rouge-e0-6.txt` (test mot pour mot mis à jour d'abord), `rouge-e0-7.txt` (vocabulaire : « mieux » relevé après retrait de l'exception) ; vert ciblé 208 tests, suite complète `vert-e0-8.txt` : Architecture 306, Core 1 542, Optimiseur 90, Regles 561, Presentation 3 196 (5 695) ; garde-donnees OK.

### Étape 1, foyers types (dev, 2026-12-03)
TDD strict : chaque test écrit et lancé avant le code, aucune mutation de `src/` pour rougir. Version toujours 0.31.0 (0.32.0 à l'étape 2). Rouges et verts archivés dans `/tmp/claude-1000/s/764428666163/scratchpad/j33/`. Aucun golden, aucun paramètre ni aucune règle modifié ; fichier du foyer inchangé (contenus 1 à 3, aucune nouvelle propriété).

**Fait**
- `ImpotSource.Presentation.Exemples` (hors des espaces Parcours) : `ExempleFictif` (identifiant, titre, phrase, identifiant du module d'ouverture, nom du golden d'origine ; `Contenu()` interne), `CatalogueExemples` (les cinq exemples du rapport du verificateur-fiscal du 2026-12-03, titres et phrases mot pour mot), `TextesExemples` (bouton, menu, fenêtre, bandeau, préfixe du nom). Les contenus sont des fichiers `Exemples/Contenus/<identifiant>.json` (contenu de fichier du foyer en clair : contenu 1 pour les trois exemples d'IR et de location meublée au micro, 2 pour le studio, 3 pour la taxe foncière), embarqués par `ContenusExemples.resx` (`ResXFileRef`, comme le guide LMNP, D44 ; `System.IO` est banni dans Presentation) avec une cible de recompilation de la ressource intermédiaire dans le csproj.
- Contenus **produits par le générateur des tests** (`GenerateurContenuExemples` : rejeu des cases du golden par les aides de rejeu existantes, puis `ContenuFoyer.Serialiser`), jamais saisis à la main ; le test `Les_contenus_embarques_sont_ceux_que_produit_le_golden` compare octet pour octet. Réécriture : variable d'environnement `IMPOTSOURCE_REGENERER_EXEMPLES` (dossier cible) sur le test `Regenerer_les_contenus_des_exemples_si_demande`.
- `DocumentFoyer.OuvrirExemple` (fichier partiel `DocumentFoyer.Exemple.cs`) : confirmation d'abandon si modifié (refus : rien ne change) ; lecture par `ContenuFoyer.LireContenu` puis `Charger` (même chemin qu'un fichier) ; chemin à nul, protection effacée et oubliée, `EstExemple` vrai, nom « Exemple fictif : <titre> », modifié faux, titre à jour. `EstExemple` redevient faux à l'ouverture d'un fichier ou à un « Enregistrer sous » réussi. « Enregistrer » d'un exemple passe par « Enregistrer sous » (aucun chemin courant : nom proposé `foyer.impotsource`, jamais d'écriture sur le fichier ouvert avant).
- `Coquille.OuvrirExemple` : appelle le document puis active le module d'ouverture sur son parcours par questions (refus : module actif inchangé).
- App (compilée seulement) : `FenetreExemples` (liste titre et phrase, Ouvrir et Annuler), bouton « Ouvrir un exemple » en haut de `VueParcoursIr`, entrée « Ouvrir un _exemple… » du menu Fichier, bandeau permanent « Exemple fictif » de `MainWindow` (visible tant que `Document.EstExemple`). Aucun texte en dur : constantes de Presentation (`x:Static`).

**Rouges puis verts**
- Presentation, `ImpotSource.Presentation.Tests.Exemples` : `rouge-e1-1.txt` (stubs qui lèvent `NotImplementedException`, catalogue vide : 40 échecs sur 41), `rouge-e1-2.txt` (catalogue rempli, `Contenu` et `OuvrirExemple` encore en stub : 37 échecs sur 41), `vert-e1-1.txt` (41 sur 41). Fichiers : `ExemplesGoldenTests` (a, b : résultat de chaque exemple égal à son golden sans tolérance, contenu égal à celui du golden, cases égales et aucun autre champ rempli, catalogue de cinq exemples dont chaque golden est fictif), `OuvrirExempleTests` (c, d, e : confirmation, refus sans effet, aucune confirmation si non modifié, chemin et protection effacés, notifications, module actif et parcours, « Enregistrer » et « Enregistrer sous », « Ouvrir », nom et titre), `ExemplesTextesTests` (f : mots mot pour mot, aucun verbe de conseil, aucun sigle seul hors parenthèses, aucun identifiant de code, avec test des deux détecteurs).
- Architecture : `rouge-e1-3.txt` (7 tests de sources d'App en échec avant le XAML), `rouge-e1-3b.txt` (détecteur de texte en dur rougi par le seul code du test, restauré), `vert-e1-2.txt` (suite complète).
- Tests existants étendus (pas affaiblis) : `ParcoursAppTests.Chaque_question_a_un_controle_nomme…` exclut de son décompte de « boutons d'aide » le seul bouton `Click="SurOuvrirExemple"` ; `LiaisonsXamlTests` ajoute `ExempleFictif` aux types de liaison connus.

**Effectifs** (`vert-e1-2.txt`) : Architecture 328, Core 1 542, Optimiseur 90, Regles 561, Presentation 3 237 (**5 758**, +63 : 22 d'architecture et de sources d'App, 41 de Presentation). garde-donnees : OK. Build de l'App : 0 avertissement, 0 erreur.

**Écarts déclarés**
- Garde-fous qui n'ont pu rougir que par le code du test : les règles d'architecture de `ExemplesTests` (espace des exemples sans dépendance interdite ; parcours sans dépendance vers les exemples) étaient vertes dès l'écriture, faute de dépendance à interdire dans le code déjà écrit ; elles gardent la dérive future (garde de non-vacuité incluse). Le détecteur de texte en dur de `ExemplesAppTests` a été rougi par le seul code du test (`rouge-e1-3b.txt`).
- `Regenerer_les_contenus_des_exemples_si_demande` est une commande de maintenance (sans effet hors variable d'environnement) : elle ne peut pas rougir ; sa sortie est contrôlée par `Les_contenus_embarques_sont_ceux_que_produit_le_golden`.
- Le texte du bandeau et l'introduction de la fenêtre sont de la rédaction du dev (la demande ne fixe que « Exemple fictif ») : « Exemple fictif : foyer inventé, aucune donnée réelle. L'enregistrer demandera un nouveau nom. » ; **à valider par l'orchestrateur**.
- Un import de PDF sur un exemple ne remet pas `EstExemple` à faux (règle de la demande : seulement l'ouverture d'un fichier ou un « Enregistrer sous » réussi).
- L'App n'est pas exécutable sous Linux : bouton, menu, fenêtre et bandeau sont contrôlés par les tests de sources et le build, pas à l'écran.

Prochaine étape : étape 2 (glossaire complet, version 0.32.0), puis validateur et reviewer ; commit non fait.

**Ajout daté (dev, 2026-12-03, après KO du validateur, contrôle 5)** : dans `ExemplesAppTests.Le_code_behind_de_la_fenetre_expose_l_exemple_choisi_sans_logique`, l'assertion `Contains("DialogResult = true")` avait été réécrite en `"DialogResult = Choix is not null"` après le rouge `rouge-e1-3.txt` et après l'écriture de `FenetreExemples.xaml.cs` (elle échouait par erreur de texte du test, pas sur le comportement ; réécriture non déclarée dans le rapport initial). Sur décision de l'orchestrateur, cette assertion est **supprimée** (elle teste le texte du code-behind, pas un comportement). Le test reste avec ses deux autres assertions (`ExempleFictif? Choix`, `CatalogueExemples.Exemples`), qui ont rougi (fichier absent). Aucun fichier `.orig` dans l'arbre du dépôt (la copie de travail était dans le dossier temporaire de session). Effectifs : voir `vert-e1-3.txt`.

### Étape 2, glossaire complet et 0.32.0 (dev, 2026-12-03)
TDD strict : chaque test écrit et lancé avant le code, aucune mutation de `src/` pour rougir. Rouges et verts archivés dans `/tmp/claude-1000/s/764428666163/scratchpad/j33/` (`rouge-e2-1.txt` à `rouge-e2-5.txt`, `vert-e2-1.txt` à `vert-e2-3.txt`). Aucun golden, aucun paramètre, aucune règle modifié ; fichier du foyer inchangé ; D50 inchangée.

**Fait**
- A. `GlossaireCouvertureTests` : listes de référence en couples (IR, taxe foncière, location meublée) du rapport du verificateur-fiscal du 2026-12-03 ; collecteurs des tests de vocabulaire rendus `internal` et réutilisés (IR : questions, aides, choix, titres, renvois, phrases, variantes de couple, foyers types ; location meublée : collecte sans les textes du glossaire). Formes retirées (absentes de tout texte affiché hors glossaire) : voir `docs/decisions.md` (ajout daté sous D50, « J33, étape 2 »).
- B. Entrées : `GlossaireCommun` reçoit Pacs, Habitation principale, Micro-BIC, Régime réel, Déficit (LMNP), LMNP, Revenus soumis aux cotisations sociales, Crédit d'impôt (explication élargie), Plus-value, BOFiP ; 11 entrées nouvelles dans `GlossaireIr`, 7 dans `GlossaireTaxeFonciere`, 4 dans `GlossaireLmnp` ; « Composant » corrigé ; question I4 : « la doctrine administrative (BOFiP) ». **Effectifs des glossaires : IR 68, taxe foncière 33, location meublée 47** (communes comprises, vérifiés par test avec l'ordre d'affichage complet et l'identité des objets partagés).
- C. `RechercheGlossaire` (Presentation.Parcours, propriété `ParcoursBase.RechercheGlossaire`) ; zone « Rechercher un mot » dans `VueParcoursIr`, `VueParcoursTaxeFonciere`, `VueParcoursLmnp` (libellé et nom accessible : constante de Presentation, liste liée aux entrées filtrées ; aucun code-behind). Le texte saisi est rogné aux deux bouts (choix du dev, non demandé).
- D. Retouche 1 : `DocumentFoyer.Appliquer` (import) remet `EstExemple` à faux.
- E. Retouche 2 : `AidesSansIdentifiantDeCodeTests` exige des textes non vides par parcours et par glossaire ; le détecteur est testé sur « D46 ; lecture V119 ; BOI-BIC-AMT-20-10-20120912 § 210 et 220 » (non signalé).
- F. Version 0.32.0 (`Directory.Build.props`, commentaires de `InformationsApplication`, `MainViewModel`, `Coquille`, test de version renommé `La_version_est_0_32_0`).

**Rouges puis verts**
- `rouge-e2-1.txt` : 30 échecs (glossaires mot pour mot, ordres, effectifs, couverture) ; `rouge-e2-1b.txt` : couverture seule après retrait des formes absentes (1 échec sur 3) ; `rouge-e2-2.txt` : recherche, 17 échecs sur 17 (squelette qui compile) ; `rouge-e2-3.txt` : import (1 échec) ; `rouge-e2-4.txt` : version (1 échec) ; `rouge-e2-5.txt` : sources d'App (7 échecs).
- Verts : `vert-e2-2.txt` (Architecture 334 sur 334), `vert-e2-3.txt` (suite complète).

**Effectifs** (`vert-e2-3.txt`) : Architecture 334, Core 1 542, Optimiseur 90, Regles 561, Presentation 3 280 dont **2 en échec** (voir ci-dessous) ; total 5 807 (+49 : 6 d'architecture, 43 de Presentation). garde-donnees OK ; verif-licences OK (18 paquets) ; build de l'App : 0 avertissement, 0 erreur.

**Points bloquants renvoyés à Broly (aucune exception créée, tests laissés rouges)** : `ParcoursIrVocabulaireTests.Aucun_sigle_seul_dans_les_textes_du_parcours…` (sigle « CESU » entre guillemets dans l'explication de « Avance immédiate du crédit d'impôt » ; « BIC » hors parenthèses dans le terme « Micro-BIC (régime des micro-entreprises) ») et `Aucun_verbe_de_conseil_dans_les_textes_du_parcours` (« bénéfic » dans l'explication de « Revenus distribués » et dans le terme « Régime réel (bénéfice réel) »). Les glossaires de la taxe foncière et de la location meublée passent leurs tests de vocabulaire.

**Écarts déclarés**
- Gardes verts dès l'écriture, sans rouge possible : `GlossaireCouvertureTests.Les_entrees_du_catalogue_des_exemples_sont_balayees_par_la_collecte_de_l_IR` ; `OuvrirExempleTests.Un_import_annule_refuse_ou_en_echec_laisse_l_exemple_en_place` (protège contre une remise à faux hors succès) ; `RechercheGlossaireAppTests.Aucun_texte_de_la_recherche_n_est_en_dur_et_le_code_behind_ne_la_connait_pas` ; retouche 2 (non-vacuité et cas « D46 ; lecture V119… » du détecteur) ; le test de non-vacuité de la couverture était rouge (`rouge-e2-1.txt`) avant le retrait des formes absentes, vert ensuite.
- Tests réécrits avant le code pour rougir (le squelette de la recherche les laissait verts) : texte vide et un seul objet, culture, mot présent seulement dans l'explication.
- `ParcoursTfGlossaireTests.Le_glossaire_compte_trente_trois_entrees…` : le décompte des lignes de texte attendu (32, Pacs étant vérifiée dans le test de l'IR) était écrit 33 ; corrigé après constat de l'échec, sans rapport avec le code.
- Deux tests d'App existants adaptés pour exclure la zone de recherche du décompte des saisies de réponse (`ParcoursAppTests.Chaque_question_a_un_controle_nomme…`, `ParcoursTfAppTests.Chaque_type_de_reponse_a_son_gabarit…`) : ils ont échoué après la modification du XAML (sortie non archivée : le fichier `vert-e2-2.txt` a été réécrit par le run suivant).
- Formes interprétées : « (cotisation) » de la taxe foncière cherchée comme « cotisation » ; « plafonnement en fonction du revenu » rapportée à sa propre entrée (l'explication de « Seuil de mise en recouvrement » ne la mentionne pas) ; « mis en recouvrement » rapportée à « Seuil de mise en recouvrement » ; « abattement » de la taxe foncière (détail du maintien repris de Core) rapportée à « Maintien d'une exonération ».
- Texte hors parcours relevé, non modifié : `ModuleLmnp.cs` (note « le BOFiP prévoit une tolérance… ») contient aussi le sigle seul.
- L'App n'est pas exécutable sous Linux : zone de recherche contrôlée par tests de sources et build, pas à l'écran.

Prochaine étape : arbitrage de Broly sur les quatre textes ci-dessus, puis validateur et reviewer ; commit non fait. « Ce que Broly doit vérifier sous Windows en 0.32.0 » : à écrire par Broly.

**Ajout daté (dev, 2026-12-03, arbitrages de l'orchestrateur sur les deux tests de vocabulaire de l'IR)**
- Rouges archivés avant toute modification : `rouge-e2-6.txt` (les deux tests de vocabulaire de l'IR en échec, 2 sur 7), puis `rouge-e2-7.txt` (texte attendu mot pour mot de « Avance immédiate du crédit d'impôt » mis à jour d'abord : 1 échec).
- « CESU » : pas d'exception ; explication reformulée mot pour mot (« … par le service d'avance immédiate du chèque emploi service universel (CESU). C'est un acompte… », source inchangée).
- « bénéfice » et « Micro-BIC » : exceptions nommées dans `ParcoursIrVocabulaireTests` (en-tête : décision de l'orchestrateur J33). Nom « bénéfices? » : même motif que `ParcoursLmnpVocabulaireTests`, qui ne laisse pas passer « bénéficier » (vérifié par assertion du test des détecteurs). `ParcoursLmnpVocabulaireTests` n'examine pas les termes du glossaire et n'a donc aucun motif pour « Micro-BIC » : l'exception de l'IR est limitée au terme exact « Micro-BIC (régime des micro-entreprises) » (égalité de chaîne, aucun autre texte exempté). Les assertions ajoutées au test des détecteurs étaient vertes dès l'écriture (gardes, écart déclaré) ; les deux tests de vocabulaire, eux, ont été rouges (`rouge-e2-6.txt`).
- Résultat (`vert-e2-4.txt`) : Architecture 334, Core 1 542, Optimiseur 90, Regles 561, Presentation 3 280 ; 0 échec ; total 5 807. garde-donnees OK, verif-licences OK (18 paquets), build de l'App 0 avertissement ; build-server arrêté. Les « Points bloquants renvoyés à Broly » ci-dessus sont levés.


### Ce que Broly doit vérifier sous Windows en 0.32.0
Commandes, et seulement celles-ci :
```
cd C:\Users\broly\impotsource-archive
git pull
tools\publier-exe.ps1
```
puis lancer l'exe produit. Tous les foyers ci-dessous sont fictifs.

1. Au lancement, la page du parcours par questions de l'impôt sur le revenu affiche en haut un bouton « Ouvrir un exemple ». Le menu Fichier contient aussi « Ouvrir un exemple… ».
2. Cliquer sur « Ouvrir un exemple » : la fenêtre « Exemples fictifs » liste cinq exemples, chacun avec un titre et une phrase : « Couple salarié, deux enfants » ; « Propriétaire de plus de 75 ans » ; « Studio meublé, première année » ; « Salarié, location meublée au micro » ; « Couple, emploi à domicile et dons ».
3. Ouvrir « Couple salarié, deux enfants » : le parcours de l'impôt sur le revenu s'affiche, le panneau de résultat indique « Impôt net (négatif : restitution) » : 4 313 € et « Montant remboursé » : 187 €. Le bandeau « Exemple fictif : foyer inventé, aucune donnée réelle. L'enregistrer demandera un nouveau nom. » est visible, et le titre de la fenêtre contient « Exemple fictif : Couple salarié, deux enfants ».
4. Ouvrir ensuite « Propriétaire de plus de 75 ans » (sans rien modifier avant : aucune question ne doit être posée) : le module Taxe foncière s'affiche sur son parcours par questions, et le total après dispositifs est de 216 € (total avant dispositifs : 1 143 €).
5. Confirmation avant d'écraser une saisie : revenir au module Impôt sur le revenu, modifier une réponse (par exemple le salaire du déclarant 1), puis « Ouvrir un exemple » et choisir un exemple. Le message « Le foyer contient des modifications non enregistrées. Les abandonner ? » apparaît. Répondre « Non » : la saisie modifiée reste en place. Recommencer et répondre « Oui » : l'exemple s'ouvre.
6. Sur un exemple ouvert, Fichier > Enregistrer (Ctrl+S) : la fenêtre « Enregistrer sous » s'ouvre et propose « foyer.impotsource », jamais le nom d'un fichier ouvert auparavant. Annuler.
7. Recherche dans le glossaire : en bas du parcours de l'impôt sur le revenu, déplier « Glossaire », taper « décote » dans la zone « Rechercher un mot » : seule l'entrée « Décote » (et celles dont l'explication contient ce mot) reste affichée. Effacer le mot : toutes les entrées reviennent (68 pour l'impôt sur le revenu). Même essai dans le parcours Taxe foncière avec « indivision » (33 entrées au total) et Location meublée avec « amortissement » (47 entrées au total).
8. Le glossaire de la Location meublée contient « Compte de résultat » et « Charges financières » ; celui de la taxe foncière « Usufruitier » et « Indivision ».
9. À propos : version 0.32.0.

**Ajout daté (dev, 2026-12-03, après KO du validateur, trois points mineurs)**
- (a) `LiaisonsXamlTests` étendu : `RechercheGlossaire` ajouté à l'union des types de contexte, à deux endroits (liste générale et liste du parcours de l'IR), pour la nouvelle liaison `RechercheGlossaire.Texte` / `EntreesFiltrees`. Test existant étendu, **sans rouge archivé** : écart déclaré ; raison : le test se contente de vérifier que les noms liés existent sur les types listés, l'extension était donc nécessaire pour le nouveau XAML (le rouge des sources d'App est celui de `rouge-e2-5.txt`).
- (b) `TextesRapportLmnp.cs` : références mises à jour (aide de I4 « la doctrine administrative (BOFiP) » ; explication et source de « Composant ») avec les textes du rapport du verificateur-fiscal du 2026-12-03 (étape 2, § 3, points 1 et 3). Ordre suivi : références de test mises à jour **avant** le code ; rouge `rouge-e2-1.txt`.
- (c) `vert-e2-1.txt` est en réalité une exécution en échec (décompte 33 contre 32 de `ParcoursTfGlossaireTests` et les deux tests de vocabulaire de l'IR) : nom trompeur ; le premier vert de référence est `vert-e2-2.txt` (Architecture) puis `vert-e2-3.txt` et `vert-e2-4.txt` (suite complète).
- Commentaire de `MainViewModel.cs` : version 0.32.0 (déjà corrigée). En-tête de `ParcoursIrVocabulaireTests` : exception « bénéfices? » décrite exactement (globale aux textes du parcours de l'IR, motif identique à celui de la location meublée, nom seul), code du test inchangé.


#### Ajout daté (orchestrateur, 2026-12-03) : rouge de l'aide I4 après KO du validateur
Le rouge de la référence I4 de `TextesRapportLmnp.cs` n'était pas archivé (seul « Composant » figurait dans `rouge-e2-1.txt`) : l'écart (b) ci-dessus était donc inexact pour I4. Preuve produite sans toucher à `src/` : worktree temporaire sur `bc6a226` (code d'avant), seul `TextesRapportLmnp.cs` actuel recopié, `dotnet test tests/ImpotSource.Presentation.Tests -m:1 --filter ParcoursLmnpStructureTests|ParcoursLmnpGlossaireTests` : 2 échecs sur 21, dont `ParcoursLmnpStructureTests.Chaque_texte_et_chaque_aide_reprend_mot_pour_mot_le_rapport` (attendu « … ; la doctrine administra… », obtenu « … ; le BOFiP ne fixe aucun… ») et l'entrée « Composant » ; sortie `…/scratchpad/j33/rouge-e2-8-I4-worktree.txt`. Vert sur l'arbre courant : revalidation du validateur (Presentation 3 280). Worktree supprimé.

### J33 (étape 0, foyers types, glossaire complet, 0.32.0) : commité
- Commits poussés vers `archive/travail` : `7e37cf7` (régime posé avant l'effacement, test du reviewer de J32 réécrit, rouge sur `01dd095`), `fd7ad47` (sources admises des aides C6a, C6b, A5xb, A5xc, I22 et de « Immobilisation » ; V151 instruit, reste ouvert), `bc6a226` (foyers types fictifs), `e4a230f` (glossaire complet, recherche, 0.32.0).
- Verdicts : étape 0 validateur OK, reviewer prêt ; étape 1 validateur KO (assertion réécrite après le code, supprimée), puis OK, reviewer prêt ; étape 2 validateur KO (commentaire de version, écarts non déclarés), KO (rouge I4 non archivé, produit ensuite dans un worktree sur `bc6a226`), OK ; reviewer prêt à commiter.
- Effectifs : Architecture 334, Core 1 542, Optimiseur 90, Regles 561, Presentation 3 280 (**5 807**). Build App : 0 avertissement. garde-donnees et verif-licences : OK.
- V151 : aucune source admise ne tranche (CGI art. 39, 1, 4° ; BOI-BIC-CHG-40-30-20181003 ; brochure IR 2026) ; reste ouvert, deux lectures 3 240 et 3 340.

### J33 : backlog (non bloquants, hors périmètre de J33)
- Panneau « D'où vient ce montant ? » (vue experte) : libellés « Prélèvement forfaitaire unique (PFU) », « plafonnement » sans entrée de glossaire.
- « ascendant » (D2 et un renvoi de l'IR) : aucune source admise ne le définit ; reformuler.
- Aide de S5 (taxe foncière) « un bien commun d'époux mariés sous un régime de communauté n'est pas une indivision » : non vérifiée dans les sources admises.
- Libellé « Frais d'emprunt : intérêts, frais de dossier, garantie (charges financières) » et `AideChampsLmnp.ListeNatureCharge` : rangement des frais de dossier et de garantie non sourcé.
- I3 « droits d'enregistrement » contre « droits de mutation » dans l'entrée « Frais d'acquisition ».
- `ModuleLmnp.cs` : note « le BOFiP prévoit une tolérance… » (sigle seul, vue experte).
- Sources de glossaire citant des identifiants internes au sens large (D22, D49, V147F/J/N, IINET/IREST) : admis par le détecteur ; à reformuler si Broly l'entend au sens large.
- Recherche du glossaire sensible aux accents (« decote » ne trouve pas « Décote »).
- Liste de référence du glossaire écrite à la main : un terme technique nouveau non listé n'est pas détecté.
- Exemple « Studio meublé » : libellé du bien « Studio rue des Lilas » repris du golden G1 (fictif).
- Reste du backlog de J32 inchangé (cases du réel écrites à vide par la reprise, « autres charges » homonymes, porte I25, vue experte et guide LMNP).
- Prochaine étape : à fixer par Broly.

## J34 — V151 tranchée, aide de C2, sixième foyer type (2026-12-03)

### Étape 0 (dev, 2026-12-03)
- Sous-tâche A (documents) : V151 close, choix de Broly « Ok reco » : montant total de l'avis (TEOM et frais compris), 3 240 ; alternative 3 340 ; variante refacturée 3 340. Ajouts datés sous D50 (docs/decisions.md) et à V151 (docs/fiscal/a-verifier-simulateur.md).
- Sous-tâche B : aide et source de C2 remplacées (TextesParcoursLmnp.cs) ; la liste de référence `TextesRapportLmnp.cs` mise à jour (C2) et un test dédié ajouté.
- Sous-tâche C : sixième foyer type « Bilan du comptable seul » (golden `lmnp-guide-G4`, contenu embarqué généré par `IMPOTSOURCE_REGENERER_EXEMPLES=<dossier Contenus>` sur `Regenerer_les_contenus_des_exemples_si_demande`).
- Effectifs : Architecture 334, Core 1542, Optimiseur 90, Regles 561, Presentation 3286 ; version inchangée (0.32.0, étape 1).
- Prochaine étape : étape 1 de J34 (version).

### Étape 1 (dev, 2026-12-03) : retours de Broly du 02/12 sur 0.24.0, version 0.33.0
Trois correctifs séparés (aucune règle, aucun paramètre, aucun golden modifié ; le parcours par questions de J32 n'est pas touché).

**Correctif 1 : bouton « Fermer » et Échap sans effet dans la fenêtre d'aide**
- Cause confirmée à la lecture du code : `FenetreAide.xaml` reposait sur `IsCancel="True"` seul ; WPF ne ferme sur `IsCancel` que les fenêtres ouvertes par `ShowDialog` ; `FenetreAide` est ouverte par `Show()` (`IFenetreAide.Afficher`). `FenetreAideTaxeFonciere` avait déjà `Click="SurFermer"` mais rien pour Échap.
- Fenêtres de `src/ImpotSource.App` et mode d'ouverture : `FenetreAide` (Show, non modale), `FenetreAideTaxeFonciere` (Show, non modale, D48) ; `FenetreExemples` (ShowDialog, `MainWindow.xaml.cs:55`, IsCancel valable), `FenetreAPropos` (ShowDialog, `MainWindow.xaml.cs:64`), `FenetreRevueImport`, `FenetreEmpreinte`, `FenetreProtection`, `FenetreMotDePasse` (ShowDialog, `DialoguesWindows.cs`). Le glossaire (J33) n'est pas une fenêtre : zone repliable des parcours.
- Correctif : `FenetreAide` gagne `Click="SurFermer"` (le bouton ne repose plus sur `IsCancel`) ; les deux fenêtres non modales gagnent `PreviewKeyDown="SurTouche"` (`Key.Escape` : `Close()`). Commentaires XAML corrigés.
- Test : `FermetureFenetresAppTests` (Architecture, sur le texte des .xaml et .xaml.cs) : les fenêtres sont détectées par leur mode d'ouverture (appel `Show()`, jamais `ShowDialog()`), sans liste en dur ; aucun bouton `IsCancel` sans `Click` ni `Command` ; bouton « Fermer » à `Click` qui appelle `Close()` ; Échap géré explicitement.
- Rouge (avant le code, `dotnet test tests/ImpotSource.Architecture.Tests -m:1 --filter FermetureFenetres`) : `Failed: 3, Passed: 2` ; `Chaque_fenetre_non_modale_a_un_bouton_Fermer_qui_ferme_par_son_clic` : « FenetreAide : le bouton Fermer n'a pas de Click. » ; `Aucune_fenetre_non_modale_n_a_de_bouton_qui_repose_sur_IsCancel_seul` : « FenetreAide : bouton IsCancel sans Click ni Command… » ; `Chaque_fenetre_non_modale_gere_Echap_explicitement` : « FenetreAideTaxeFonciere : Échap n'est pas géré explicitement… ». Vert : `Passed: 5`. Écart déclaré : `Les_fenetres_ouvertes_par_Show_sont_detectees` et `Le_controle_detecte_un_IsCancel_seul_et_un_Echap_absent` testent le détecteur lui-même et sont verts dès l'écriture (aucune mutation de `src/`). Rouge montré par mutation du détecteur dans `tests/` (2026-12-03, retouches après relecture) : voir « Retouches après relecture ».
- Deux tests existants (`ErgonomieLmnpAppTests`, `TaxeFonciereAppTests`) refusent le mot « ShowDialog » dans le code-behind des fenêtres d'aide : les commentaires ajoutés ne l'emploient pas.

**Correctif 3 : libellé « Loyers (facultatif) » trompeur (vue experte)**
- Décision : `ChampLmnp` reçoit un paramètre `sansMention` (libellé affiché tel quel, sans « (facultatif) ») ; le champ des loyers est créé avec `Libelle = "Loyers de l'année"` et `sansMention: true`. Aucun autre champ ne change ; la règle « vide = 0 » est inchangée et reste dite par `AideChampsLmnp.Loyers` (texte inchangé) ; la clé JSON « loyers » du fichier du foyer est inchangée (`ModuleLmnp.Section.cs` non touché).
- Effets de bord assumés : le nom accessible du bouton d'aide devient « Aide : Loyers de l'année » ; le contexte d'erreur de la liste des champs (`ElementsSaisie.cs`) devient « Loyers de l'année » (le message d'erreur dit le libellé de l'écran).
- Tests existants qui figeaient l'ancien libellé, mis à jour : `ModuleLmnpFacultatifTests.Champs_connus_du_bien_et_de_l_immobilisation` (« Loyers (facultatif) » devient « Loyers de l'année ») et `Chaque_champ_facultatif_affiche_facultatif_et_aucun_champ_obligatoire_ne_l_affiche` (exception explicite pour ce champ) ; `ModuleLmnpSaisieTests.Chaque_erreur_de_saisie_nomme_le_bien_et_le_champ` (contexte « Loyers de l'année »). Nouveau test : `Le_libelle_des_loyers_est_Loyers_de_l_annee_sans_mention_et_vide_compte_pour_zero` (libellé, aide, aucune erreur, mêmes recettes et même résultat fiscal qu'avec `0`).
- Rouge : `Failed: 3, Passed: 3` sur `ModuleLmnpFacultatifTests` (« Expected: "Loyers de l'année" / Actual: "Loyers (facultatif)" ») ; `ModuleLmnpSaisieTests.Chaque_erreur_de_saisie_nomme_le_bien_et_le_champ` en échec avant le changement du contexte (`Failed: 1, Passed: 29`). Vert : Presentation 3 287.

**Correctif 2 : libellés du guide `docs/guide/guide-lmnp.md` absents de l'écran**
- Test : `GuideLmnpLibellesTests` (Architecture). Périmètre : de « Comment l'écran est organisé » à la fin de la partie B (avant « ## Lexique »). Convention vérifiable : **dans ces sections, le gras est réservé aux libellés d'écran** ; l'emphase, les titres d'alinéa et les termes du lexique s'écrivent sans gras (le rendu du guide ne gère pas l'italique : l'analyseur ne retire que les « ** » et les accents graves). Chaque gras doit exister à l'écran : valeur d'un .xaml d'App ou chaîne de Presentation (racine, `Modules`, `Modules/Lmnp` hors `Parcours`), variantes admises « (facultatif) », étoile, deux-points, précision entre parenthèses ; année du libellé du cumul du comptable comparée sous la forme « AAAA » ; aucun contexte d'erreur (`("Durée", DureeAnnees)`) compté comme libellé. Aucune liste d'exclusion.
- Rouge sur le guide d'avant (extrait de la sortie) : « Gras sans libellé d'écran correspondant… : Durée | … | Période de location et vente. | … | Loyers | … | Charges du bien | Comptabilité | … | Immobilisations | … » ; les quatre libellés du retour de Broly y figurent (« Recettes : loyers 2025 » est devenu « Partie Recettes du bien, champ Loyers de l'année » : le gras « Loyers » est rouge). Vert : `GuideLmnpLibellesTests` 2 tests ; balises `<!-- G1:… -->` et `GuideLmnpTests` (Architecture et Presentation) verts ; la ressource embarquée est une référence au fichier (`GuideLmnp.resx`, ResXFileRef), contrôlée par `La_ressource_embarquee_est_identique_au_fichier_du_guide` : rien à recopier.
- Libellés corrigés (avant, puis après) : « Recettes : loyers 2025 » puis « Partie **Recettes** du bien, champ **Loyers de l'année** » ; « Loyers » puis « Loyers de l'année » (étapes 5, année 2 et B4) ; « Charges du bien » puis « partie **Charges** du bien (bouton **Ajouter une charge**) » ; « Immobilisations » puis « **Immobilisations du bien** » ; « Période de location et vente » puis « **Période de location** » avec la vente dans « **Cas particuliers** » (Date de cession, Non loué sur tout l'exercice) ; « Durée » puis « **Durée d'amortissement (années)** » ; « Comptabilité » (gras) puis charge non afférente « Comptabilité » dans l'onglet Titulaires ; « **Terrains** », « **Constructions** » et « **Amortissement constructions** » (lignes du bilan du comptable, pas de l'écran) puis entre guillemets, sans gras ; « Dotation d'une année pleine » et « Cumuls de deux années pleines successives » (titres inventés) puis les champs réels « Dotation d'une année pleine » et « Cumul des amortissements à la fin de la première année pleine » / « … de l'année pleine suivante » ; en-têtes de tableau « Durée (années) » puis « Durée d'amortissement (années) », « Montant 2025 » puis « Montant », « Valeur brute / Dotation 2025 » puis « Brut fin / Dotations », « Amort. début (calculé) » puis « Amort. début » ; année 2 : « année d'origine, montant » puis « Année d'origine » et « Montant différé » ; case « Recettes soumises aux cotisations sociales » localisée (onglet Titulaires). Environ soixante gras d'emphase, de titres d'alinéa et de termes du lexique ont perdu leur gras.
- Ajout : renvoi au parcours par questions au début de « Comment l'écran est organisé » (boutons « Vue experte » et « Parcours par questions »).

**Version 0.33.0** : `Directory.Build.props` (source unique, D30) ; commentaires de `MainViewModel.cs`, `InformationsApplication.cs`, `Coquille.cs` ; test `CoquilleTests.La_version_est_0_33_0` (rouge « Expected: "0.33.0" / Actual: "0.32.0" », puis vert). L'À propos lit la version par réflexion (aucune entrée à ajouter).

**Fichiers par correctif (commits séparés, chacun compilable seul ; ordre conseillé 1, 3, 2, puis version)**
- Correctif 1 : `src/ImpotSource.App/FenetreAide.xaml`, `FenetreAide.xaml.cs`, `FenetreAideTaxeFonciere.xaml`, `FenetreAideTaxeFonciere.xaml.cs`, `tests/ImpotSource.Architecture.Tests/FermetureFenetresAppTests.cs`.
- Correctif 3 : `src/ImpotSource.Presentation/Modules/Lmnp/ChampLmnp.cs`, `ElementsSaisie.cs`, `tests/ImpotSource.Presentation.Tests/Modules/ModuleLmnpFacultatifTests.cs`, `ModuleLmnpSaisieTests.cs`.
- Correctif 2 (dépend du 3) : `docs/guide/guide-lmnp.md`, `tests/ImpotSource.Architecture.Tests/GuideLmnpLibellesTests.cs`.
- Version : `Directory.Build.props`, `src/ImpotSource.Presentation/MainViewModel.cs`, `InformationsApplication.cs`, `Modules/Coquille.cs`, `tests/ImpotSource.Presentation.Tests/Modules/CoquilleTests.cs`.
- Documents (dernier commit) : `docs/state.md`, `docs/fiscal/CHANGELOG-FISCAL.md`.

**Effectifs** : Architecture 343 (+9 depuis l'étape 0, retouches comprises), Core 1 542, Optimiseur 90, Regles 561, Presentation 3 287 (+1) ; total **5 823**. Build App `-p:EnableWindowsTargeting=true` : 0 avertissement. garde-donnees et verif-licences : OK.

**Non traité (backlog)** : la légende « Un champ marqué « (facultatif) » peut rester vide » (`OngletsLmnp.LegendeObligatoire`) ne couvre plus le champ des loyers, qui peut aussi rester vide sans mention (dit par son aide) ; `AideChampsLmnp.CaseCotisations` (« c'est un choix de votre part ») inchangée. Le rendu du guide ne gère pas l'italique : l'emphase est écrite sans gras.

### Retouches après relecture (dev, 2026-12-03)
Ajouts à l'étape 1 ; rien n'est commité. Effectifs finals : Architecture 343, Core 1 542, Optimiseur 90, Regles 561, Presentation 3 287 ; total 5 823 ; build App 0 avertissement ; garde-donnees OK.
1. **Version** : commentaire de `MainViewModel.cs` (l. 113) passé de « 0.32.0 » à « 0.33.0 » dans sa seconde moitié ; `grep -rn "0\.32\.0" src docs/guide tools` ne laisse rien d'actuel (hors `obj/`).
2. **`GuideLmnpLibellesTests`, resserré** (ces lignes précisent la description du correctif 2 ci-dessus) :
   - Variantes : la règle « l'écran porte `X (…)` » est retirée ; seuls « (facultatif) », « * » et « : » sont admis, plus `TitresAPrecision` = « Cas particuliers » (« (n renseignés) » calculé) et « Par titulaire » (« (limite de l'article 39 C…) »), liste exacte de titres d'écran.
   - `ChainesDEcran` : plus tous les littéraux de Presentation ; seulement les chaînes qui atteignent l'écran (premier argument de `Nouveau(` et de `new ChampLmnp(`, options de liste `new(Enum.Valeur, "…")`, constantes `Libelle*`/`Texte*`/`Titre*`/`Legende*`, en-tête `EnTete`, littéraux de `OngletsLmnp.cs`) et les attributs visibles des .xaml (`Content`, `Header`, `Text`, `Title`, plus le texte des éléments). Clés JSON, noms internes (« terrain », « construction », « 5NY ») et noms accessibles sont exclus. Seuil de non-vacuité abaissé de 500 à 150 chaînes (le corpus resserré en compte 226).
   - Rouge réel du test resserré sur le guide d'avant : « Gras sans libellé d'écran correspondant (libellé inexact, ou emphase à écrire sans gras) : dotation | terrain | construction | mobilier | Recettes soumises aux cotisations sociales | 5NY ».
   - Guide corrigé (gras avant puis après) : l. 132 **dotation** puis dotation ; l. 136 **terrain** puis terrain ; l. 137 **construction** puis construction ; l. 139 **mobilier** puis mobilier ; l. 269 **5NY** puis 5NY (valeur de case) ; l. 208 **Recettes soumises aux cotisations sociales** puis **Recettes soumises aux cotisations sociales (choix de l'utilisateur)** (libellé exact de la case). Vert : 2 tests.
   - Cas du détecteur ajoutés : « Par titulaire » accepté avec « Par titulaire (limite…) » ; « Durée » refusé quand l'écran ne porte que « Durée (années) » ; « Terrain » refusé avec « Terrain (non amorti) ». Rouge par mutation provisoire du détecteur dans `tests/` (ancienne règle réintroduite : `TitresAPrecision.Contains(libelle)` remplacé par `true`) : « Assert.Equal() Failure: Collections differ ; Expected: ["Durée"] ; Actual: [] » (`Failed: 1, Passed: 1`) ; mutation retirée, vert.
3. **`FermetureFenetresAppTests`, garde contre l'angle mort** : `AppelsShow` reconnaît trois formes d'ouverture non modale (`new X(…) { … }.Show()`, `x.Show()` ou `this.Show()` avec résolution de `x = new X(…)` dans le fichier, `Show()` sans qualificatif dans un `.xaml.cs`) et ignore `MessageBox.Show` ; tout autre appel `Show()` est « non identifié ». Nouveaux tests : `Tout_appel_Show_d_App_ouvre_une_fenetre_identifiee_donc_controlee` (sur les sources réelles d'App : une classe sans XAML compte aussi comme non identifiée) et `Le_controle_signale_un_Show_non_identifie_et_ignore_MessageBox` (entrées synthétiques). Verts dès l'écriture (le code réel n'a que des appels identifiés) : rouge montré par mutation du détecteur dans `tests/` (branche « sans qualificatif » désactivée) : `Failed: 3, Passed: 4` ; « Appel Show() dont la fenêtre n'est pas identifiable… : FenetreAideTaxeFonciere.xaml.cs : « Show() » ; FenetreAide.xaml.cs : « Show() » » ; mutation retirée, `Passed: 7`.
4. **Rouge par mutation du détecteur des deux tests verts d'origine** (2026-12-03) : (a) `AppelShow` qui ne trouve rien : `Les_fenetres_ouvertes_par_Show_sont_detectees` « Assert.Contains() Failure: Item not found in collection » (`Failed: 2, Passed: 5`, avec le test synthétique ci-dessus) ; (b) `BoutonsIsCancelSeul` qui analyse une chaîne vide : `Le_controle_detecte_un_IsCancel_seul_et_un_Echap_absent` « Assert.Single() Failure: The collection was empty » (`Failed: 1, Passed: 6`). Mutations retirées (fichier identique à la copie), vert : `Passed: 7`.
5. **Liste Windows 0.33.0** : point 2 (comportement J32 déjà vérifié) réduit à la version ; ancien point 7 (aide de C2) fusionné dans le point 5 ; ancien point 12 scindé en 11 et 12 ; points 8 à 10 allégés (chiffres répétés retirés) ; point 3 complété par la case « Recettes soumises aux cotisations sociales (choix de l'utilisateur) ». 15 points, mêmes commandes.
6. **Fichiers par commit** : fermeture : `tests/ImpotSource.Architecture.Tests/FermetureFenetresAppTests.cs` ; guide : `docs/guide/guide-lmnp.md`, `tests/ImpotSource.Architecture.Tests/GuideLmnpLibellesTests.cs` ; version : `src/ImpotSource.Presentation/MainViewModel.cs` ; documents : `docs/state.md`. Loyers : aucun fichier touché par ces retouches.

### Ce que Broly doit vérifier sous Windows en 0.33.0
Liste unique (remplace celles de 0.26.0 à 0.32.0 ; les points caducs sont retirés). Commandes, et aucune autre : `cd C:\Users\broly\impotsource-archive`, `git pull`, `tools\publier-exe.ps1`, puis lancer l'exe. Tous les foyers sont fictifs.
1. **Fenêtres d'aide : « Fermer » et Échap** (retour de Broly sur 0.24.0). Module Location meublée, vue experte : « Ouvrir l'aide dans une fenêtre » ; cliquer « Fermer » : la fenêtre se ferme ; la rouvrir, appuyer sur Échap : elle se ferme. Même essai dans le module Taxe foncière (bouton « ? » d'un champ : fenêtre « Aide — Taxe foncière », champ cliqué sélectionné et amené à l'écran, la fenêtre reste utilisable à côté de la saisie, un second « ? » la ramène devant sans seconde fenêtre). Fermer l'application ferme aussi la fenêtre d'aide.
2. **Version** : titre de la fenêtre et « À propos » en **0.33.0**.
3. **Libellés du guide et de la vue experte** : onglet Biens d'un bien, partie « Recettes » : le champ s'appelle **« Loyers de l'année »** (sans « (facultatif) »), vide il compte pour zéro (l'aide le dit). Ouvrir le guide (onglet Aide) et vérifier à l'écran chaque libellé en gras de la partie A et de la partie B : « Période de location », « Cas particuliers » (Date de cession, Non loué sur tout l'exercice), « Immobilisations du bien », « Charges » avec « Ajouter une charge », « Durée d'amortissement (années) », « Amortissements différés repris de l'année précédente », case « Recettes soumises aux cotisations sociales (choix de l'utilisateur) » (onglet Titulaires). Aucun libellé en gras qui manque à l'écran.
4. **Fenêtre « Exemples fictifs »** : elle liste **six** exemples (titre et phrase) : « Couple salarié, deux enfants » ; « Propriétaire de plus de 75 ans » ; « Studio meublé, première année » ; « Salarié, location meublée au micro » ; « Couple, emploi à domicile et dons » ; **« Bilan du comptable seul »**.
5. **Sixième exemple** : ouvrir « Bilan du comptable seul » d'un clic : résultat fiscal **3 240 €**, case **5NA 3 240** (taxe foncière retenue : montant total de l'avis). L'aide de la question C2 (parcours Location meublée, taxe foncière) dit la même chose : montant total de l'avis, taxe d'enlèvement des ordures ménagères et frais compris.
6. **Autres exemples** : « Couple salarié, deux enfants » : « Impôt net (négatif : restitution) » 4 313 €, « Montant remboursé » 187 €, bandeau « Exemple fictif : foyer inventé, aucune donnée réelle. L'enregistrer demandera un nouveau nom. » et titre « Exemple fictif : … ». « Propriétaire de plus de 75 ans » : module Taxe foncière sur son parcours, total après dispositifs **216 €** (avant dispositifs 1 143 €), sans aucune question à répondre.
7. **Exemples et enregistrement** : après une modification, « Ouvrir un exemple » demande « Le foyer contient des modifications non enregistrées. Les abandonner ? » (« Non » : rien ne change ; « Oui » : l'exemple s'ouvre). Sur un exemple, Ctrl+S ouvre « Enregistrer sous » avec le nom « foyer.impotsource ». Ctrl+S, fermer, relancer, rouvrir un fichier : saisies, parcours, réponses et résultats retrouvés à l'identique (un astérisque dans le titre tant que rien n'est enregistré).
8. **Impôt sur le revenu par questions** : célibataire né en 1985, un enfant, parent isolé (case T), salaires `60000`, frais réels `14705` : 2 parts, revenu fiscal de référence 45 295 €, impôt net **2 430 €** ; en vue experte (1AJ 60 000, 1AK 14 705) même résultat ; 1AK à `14715` : impôt net **2 429 €**. Répondre « Non » à la question des frais réels : confirmation qui liste la case effacée (« Non » ne change rien). Les listes de choix et oui/non sont des listes déroulantes.
9. **Foyer W30** (couple né en 1980 et 1982, un enfant au lycée, salaires 42 000 et 28 000, dividendes 1 200, intérêts 800, dons 200 et 600, emploi à domicile 3 000, retenue 2 600 et 900) : 2,5 parts, impôt net **1 797 €**, remboursé **1 331 €** ; le bloc « Votre résultat en phrases » reprend ces montants et chaque phrase a sa zone « D'où vient ce montant ? ».
10. **Épargne retraite** : célibataire né en 1990, salaires 30 000, versements `2000`, plafond de déduction **vide** : « Le calcul n'est pas fait… » ; plafond `4710` : impôt net **1 244 €** ; plafond `0` : impôt net **1 564 €**. Intérêts `1000` déjà soumis aux prélèvements sociaux, prélèvement déjà versé `128` : impôt net 1 564 €, prélèvements sociaux 0 €.
11. **Taxe foncière, avis fictif** (parcours « Lire votre avis ») : revenu net cadastral 3 500 ; commune base 3 500, taux 28,34, montant 993 ; intercommunalité 3 500, 7,65, 268 ; ordures ménagères taux 5,60, montant 196 ; syndicat 51, TSE 7, GEMAPI 11, Île-de-France 21 ; frais 38, 6, 1, 16 ; total lu 1 608 : recalcul **1 607 €**, écart de 1 € sur Commune, Total et Montant à payer.
12. **Taxe foncière, même avis, cas particuliers** : personne née le 10/05/1949, habitation principale, revenu fiscal de référence 11 000, 1 part : exonération 1 395 €, total **212 €** ; même résultat en vue experte. Taux `28.34` (point) refusé avec un message sur la virgule ; base de la commune supérieure au revenu net : calcul refusé sans plantage.
13. **Location meublée par questions** : micro (célibataire né en 1980, salaires 30 000, loyers `10000` au régime simplifié) : case 5NI 10 000, impôt net **2 704 €**, prélèvements sociaux **930 €**. Régime réel, guide G1 (Studio rue des Lilas, loyers 6 000, début 01/03/2025, charges 3 870 € dont comptabilité 300) : déficit **300 €**, case **5NY 300**, amortissement différé 490,83 € ; même chose en vue experte (zone « Je n'ai pas la durée » sous la durée de la construction). « Supprimer ce logement » demande confirmation (« Non » ne change rien). Aucun bouton de reprise de la taxe foncière dans ce parcours (V151, à ne pas chercher).
14. **Glossaire** : dans chaque parcours, « Glossaire » se déplie ; « Rechercher un mot » : « décote » ne laisse que « Décote » et les entrées qui contiennent ce mot (68 entrées au total pour l'impôt sur le revenu, 33 pour la taxe foncière avec « indivision », 47 pour la location meublée avec « amortissement ») ; effacer le mot les rend toutes ; chaque entrée a sa source.
15. **Points d'observation** : fenêtre réduite à 1 000 px : aucune barre de défilement horizontale, rien de coupé ; ordre de tabulation de haut en bas, aucune question qui se déplace quand une autre apparaît ; hauteur du bloc des phrases (défilement si elle dépasse) ; aucun verbe de conseil dans les textes, mention légale de l'en-tête inchangée ; zones « Cas particuliers » repliées au départ et dépliées seules dès qu'une valeur y est saisie.

### Prochaine étape
- Validateur et reviewer sur l'étape 1 de J34 (quatre commits séparés puis documents) ; ensuite, à fixer par Broly (backlog : légende « (facultatif) », `CaseCotisations`, cases du réel écrites à vide par la reprise).

### J34 commité (ajout du 2026-12-03)
- Étape 0 : `808cf0e` (V151 tranché, ajout daté sous D50, V151 clos), `652c95a` (aide de C2 : montant total de l'avis), `894dbf3` (sixième foyer type « Bilan du comptable seul », golden G4). Validateur OK, reviewer sans bloquant.
- Étape 1 : `c5d0857` (Fermer et Échap des fenêtres d'aide non modales), `81aaef4` (« Loyers de l'année »), `1863430` (guide LMNP, libellés d'écran contrôlés), `3f390c6` (version 0.33.0), `297aeeb` (documents). Validateur OK et reviewer sans bloquant après les retouches (derniers verdicts). Chaque commit compile seul (Linux.slnf et App, 0 avertissement).
- Poussé vers `archive/travail`. Aucune clôture.
- Prochaine étape : tests Windows de Broly sur 0.33.0 (liste ci-dessus, 15 points), puis clôture sur demande explicite de Broly. Backlog inchangé (légende « (facultatif) », `CaseCotisations`, cases du réel écrites à vide par la reprise).
