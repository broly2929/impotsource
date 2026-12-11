# CHANGELOG fiscal — ImpotSource

Journal de toutes les règles et de tous les paramètres fiscaux ajoutés ou modifiés dans le moteur.
Une entrée par paramètre ou par règle ; ajout en tête de liste ; aucune entrée n'est réécrite.
Seules sources admises : CGI (Légifrance), code de la sécurité sociale (Légifrance) et ordonnance n° 96-50 (D25), lois de finances (JO),
BOFiP-Impôts, brochure pratique IR, simulateur officiel impots.gouv.fr.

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

### 2026-12-03 — J36 (étape 1) — empreinte anonymisée étendue à tout PDF, format 4 (interface, D54)
- Ajout daté ; **aucune règle ni aucun paramètre fiscal modifié, aucun golden modifié** ; fichier du foyer inchangé.
- Interface : l'empreinte anonymisée (D34) accepte tout PDF à couche texte (déclaration, avis d'impôt sur le revenu, avis de taxe foncière, liasse 2033, bilan de cabinet) ; tout nombre devient le jeton `{N}`
  (codes numériques de la liasse compris), les mots inconnus et jetons mixtes deviennent `X` ; liste de mots « MotsAvisEtBilans » (version 1) ; menu Aide renommé.
- Vérifié le : sans objet (aucune source fiscale) ; Test : `AnonymiseurEmpreinteTests`, `ValeursPiegesTests`, `FormatEmpreinteTests`, `EmpreinteAppTests` ; Nature : interface.

### 2026-12-03 — J31 (V148) — Questions R4d (2BH) et R4e (2CK) dans le parcours de l'IR (interface)
- Valeur : aucune règle fiscale, aucun paramètre, aucun golden modifié. R4d remplit 2BH (montant des revenus déjà soumis aux prélèvements sociaux, avec CSG déductible) et R4e remplit 2CK (prélèvement forfaitaire non libératoire déjà versé), sous la condition R4 = oui ; la porte R4 couvre désormais 2DC, 2TR, 2OP, 2BH et 2CK ; renvoi à la vue experte réduit à 2CG, 2DF et 2CA ; trois entrées de glossaire (revenus déjà soumis aux prélèvements sociaux ; CSG déductible ; prélèvement forfaitaire non libératoire). Aucun calcul, aucune question conditionnée par un seuil ou un âge (D50).
- Millésime : revenus 2025 / imposition 2026
- Référence : rapport du verificateur-fiscal du 2026-12-03 (§ B) ; brochure pratique IR 2026, p. 121, 123, 125, 132, 134, 225 ; CGI art. 117 quater, 125 A, 154 quinquies II (cités par la brochure) ; V148 (a-verifier-simulateur.md) ; chiffres V148A et V148B du simulateur officiel 2026 (identiques au moteur)
- Vérifié le : 2026-12-03 par verificateur-fiscal (textes) ; Broly, « Ok reco », 2026-12-03
- Test : ParcoursIrStructureTests, ParcoursIrJ30Tests, ParcoursIrGlossaireTests, ParcoursIrConditionsTests, ParcoursIrLectureSeuleTests, ParcoursIrGoldenTests (Presentation) ; 83 golden J8 rejoués par le parcours (79 + A05, A07, T24, V51)
- Nature : interface — aucun millésime publié modifié, aucun paramètre ni golden modifié ; fichier du foyer inchangé (mêmes octets que la vue experte)

### 2026-12-03 — J31 (D51) — Refus du calcul des versements d'épargne retraite sans plafond saisi (6PS, 6PT) et de la mise en commun (6QR) sans les deux plafonds
- Valeur : refus si 6NS > 0 et 6PS non saisie ; si 6NT > 0 et 6PT non saisie ; si 6QR est cochée et 6PS ou 6PT non saisie, même sans versement (message M3, qui prime). Plafond saisi à 0 : calcul sans déduction ; versement à 0 sans plafond : calcul ; plafond sans versement : calcul. Deux plafonds manquants sans 6QR : M1 puis M2. Lecture V91 inchangée (déduction = min(versements ; plafond disponible)) ; aucun paramètre chiffré.
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 163 quatervicies ; brochure pratique IR 2026, p. 67 et p. 232-233 ; simulateur officiel 2026 (cas V147A à V147Q) ; docs/decisions.md D51 (ajout J31)
- Vérifié le : 2026-12-03 par verificateur-fiscal — URL officielle : https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm
- Test : RefusPlafondsEpargneRetraiteTests (Core) ; ParcoursIrCasOuvertsTests.V147* ; golden : aucun (aucun golden existant ne relève d'un cas refusé, aucun modifié)
- Nature : correction du comportement J30 (plafond vide lu comme 0) selon D51 ; millésime non publié, aucun golden figé touché

### 2026-11-30 — J19 (passe A) — Art. 39 C II, 2 : limite appréciée globalement par titulaire (correction de V109, J18)
- Valeur : plafond = max(0 ; somme des loyers acquis − somme des autres charges afférentes) de tous les biens loués du titulaire ; si les dotations soumises à la limite dépassent le plafond, la fraction exclue (= différé de l'exercice) est répartie entre les biens dont l'amortissement excède le loyer net (V120) ; plafond affiché par bien = loyer net du bien ; résultats des biens d'un titulaire compensés. **Corrige la lecture « par bien » de J18** : le golden figé lmnp-res-C5 (titulaire 4 000) est faux, titulaire 2 000 ; C5 n'est pas modifié, il est marqué remplacé par lmnp-res-C9
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 39 C II, 2 ; BOI-BIC-AMT-20-40-10-20-20170301 § 100 (limite globale), § 50, § 60 ; V109 (levé), V120 (non sourcé) ; docs/decisions.md D43 (ajout J19)
- Vérifié le : 2026-11-30 par verificateur-fiscal (sous-fiches BOFiP de l'art. 39 C lues hors dépôt, § 8.6 de docs/fiscal/lmnp-reel-cadrage.md)
- Test : ResultatLmnpLimiteGlobaleTests (La_fraction_exclue_est_repartie…, Un_bien_dont_les_charges_depassent…, Sans_excedent…, La_reference_du_plafond…) ; GoldenResultatLmnpTests (Remplaces : C5 → C9) ; golden lmnp-res-C9, C14, E1, E3
- Nature : correction (docs/decisions.md D43, ajout du 2026-11-30 J19 ; golden C5 remplacé, non modifié)

### 2026-11-30 — J19 (passe A) — Valeur locative de l'occupation privée : exclue du loyer acquis de la limite (correction de V117, J18)
- Valeur : la valeur locative reste dans les recettes (2033-B ligne 218) mais n'entre pas dans le loyer acquis du plafond 39 C II ; C6 (loyers 6 000, valeur locative 1 000, entretien 2 000, dotation 6 000) : plafond 4 000, différé 2 000, fiscal 1 000 (J18 : 0). **Corrige J18** : le golden figé lmnp-res-C6 est faux ; il n'est pas modifié, il est marqué remplacé par lmnp-res-C10
- Millésime : revenus 2025 / imposition 2026
- Référence : BOI-BIC-AMT-20-40-10-20-20170301 § 50 (loyer acquis), § 1 al. 2 ; BOI-BIC-CHAMP-40-20-20260819 § 59 ; V117 (levé)
- Vérifié le : 2026-11-30 par verificateur-fiscal (sous-fiches BOFiP de l'art. 39 C lues hors dépôt, § 8.6 de docs/fiscal/lmnp-reel-cadrage.md)
- Test : ResultatLmnpLimiteGlobaleTests.La_valeur_locative_de_l_occupation_privee… ; ResultatLmnpTests.La_valeur_locative_est_ajoutee_aux_recettes_mais_pas… ; GoldenResultatLmnpTests (Remplaces : C6 → C10) ; golden lmnp-res-C10
- Nature : correction (docs/decisions.md D43, ajout du 2026-11-30 J19 ; golden C6 remplacé, non modifié)

### 2026-11-30 — J19 (passe A) — Art. 39 C II, 3 : différés antérieurs dans le reste de la limite globale, ordre entre origines et entre biens (V108 levé, V121)
- Valeur : différés antérieurs de tous les biens loués du titulaire imputés dans le reste de la limite globale (plafond − dotations), après la dotation de l'exercice (en sus de l'annuité), du plus ancien au plus récent, à origine égale dans l'ordre de saisie des biens ; suivi par bien et par année d'origine conservé (stock de début, différé de l'année, imputé, éteint, stock de fin)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 39 C II, 3 ; BOI-BIC-AMT-20-40-10-30-20120912 § 10, 40 (en sus de l'annuité, dans la limite) ; BOI-BIC-AMT-20-40-10-40-20130826 § 1 (suivi par bien) ; V108 (levé), V121 (ordre non sourcé), V112
- Vérifié le : 2026-11-30 par verificateur-fiscal (sous-fiches BOFiP de l'art. 39 C lues hors dépôt, § 8.6 de docs/fiscal/lmnp-reel-cadrage.md)
- Test : ResultatLmnpLimiteGlobaleTests (Les_differes_anterieurs_sont_imputes…, A_origine_egale…, Le_suivi_par_bien…) ; golden lmnp-res-C4, E1, E2
- Nature : ajout

### 2026-11-30 — J19 (passe A) — Charges de l'activité non afférentes aux biens : déductibles hors limite
- Valeur : catégorie de charges au niveau du titulaire (comptabilité, honoraires juridiques, domiciliation, CFE) : déduites du résultat, exclues du plafond ; ligne de la 2033-B selon la nature de la charge (242 pour la comptabilité, les honoraires et la domiciliation : lecture tracée) ; exemple de la fiche : loyers 12 000, charges 3 000 dont 600 non afférentes, dotation 10 000 : plafond 9 600, différé 400, résultat −600
- Millésime : revenus 2025 / imposition 2026
- Référence : BOI-BIC-AMT-20-40-10-20-20170301 § 70 ; 2033-NOT-SD 2026 p. 8 ; V110 (partiellement levé)
- Vérifié le : 2026-11-30 par verificateur-fiscal (sous-fiches BOFiP de l'art. 39 C lues hors dépôt, § 8.6 de docs/fiscal/lmnp-reel-cadrage.md)
- Test : ResultatLmnpLimiteGlobaleTests (Les_charges_non_afferentes…) ; golden lmnp-res-C13
- Nature : ajout

### 2026-11-30 — J19 (passe A) — Location sur une partie de l'année : fraction de la dotation limitée (V122)
- Valeur : dates facultatives de début et de fin de location (une seule période par bien ; absentes : loué tout l'exercice) ; fraction limitée = dotation × jours loués / jours de l'année (fin incluse), sans arrondi ; le reste de la dotation est déduit sans limite ; exemple de la fiche (184 jours, loyers 3 000, charges 2 000) : fraction limitée 2 520,55, différé 1 520,55, résultat −2 479,45
- Millésime : revenus 2025 / imposition 2026
- Référence : BOI-BIC-AMT-20-40-10-20-20170301 § 1, al. 2 ; V122 (période unique et prorata en jours : non sourcés)
- Vérifié le : 2026-11-30 par verificateur-fiscal (sous-fiches BOFiP de l'art. 39 C lues hors dépôt, § 8.6 de docs/fiscal/lmnp-reel-cadrage.md)
- Test : ResultatLmnpPeriodeCessationTests (Seule_la_fraction…, Un_bien_loue_73_jours…, La_fin_seule…) ; golden lmnp-res-C11
- Nature : ajout

### 2026-11-30 — J19 (passe A) — Cessation de la location : stock imputé sur le bénéfice restant, sans déficit (V111)
- Valeur : bien sans aucun jour de location sur l'exercice entier : hors limite (dotation déduite sans limite), stock non imputable dans la limite 39 C ; après la limite 39 C, stocks des biens en cessation imputés sur le bénéfice restant du titulaire sans créer de déficit, du plus ancien au plus récent ; imputations en ligne 350 ; exemple officiel transposé E4 : 30 000 imputés, stock A {2021 : 2 250 ; 2022 : 20 759 ; 2023 : 13 013}
- Millésime : revenus 2025 / imposition 2026
- Référence : BOI-BIC-AMT-20-40-10-30-20120912 § 130 à 150, § 200 ; V111 (cessation levée, ordre d'imputation non sourcé)
- Vérifié le : 2026-11-30 par verificateur-fiscal (sous-fiches BOFiP de l'art. 39 C lues hors dépôt, § 8.6 de docs/fiscal/lmnp-reel-cadrage.md)
- Test : ResultatLmnpPeriodeCessationTests (Le_stock_d_un_bien_en_cessation…, L_imputation_de_la_cessation…, La_limite_39_C_passe_avant…) ; golden lmnp-res-E4, C12
- Nature : ajout

### 2026-11-30 — J19 (passe A) — Cession du bien : stock différé éteint, plus-value hors périmètre (V123)
- Valeur : date de cession facultative par bien (dans l'exercice) : stock différé du bien (reports de l'année compris) éteint, affiché, non déductible, non imputé sur les autres biens ; cumul admis = cumul pratiqué − stock éteint ; plus-value hors périmètre (message de trace) ; bien cédé non repris à l'exercice suivant
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 150 VB III ; BOI-BIC-CHAMP-40-20-20260819 § 270 ; BOI-BIC-AMT-20-40-10-30-20120912 § 160 (par analogie) ; V123 (non sourcé pour le LMNP)
- Vérifié le : 2026-11-30 par verificateur-fiscal (sous-fiches BOFiP de l'art. 39 C lues hors dépôt, § 8.6 de docs/fiscal/lmnp-reel-cadrage.md)
- Test : ResultatLmnpPeriodeCessationTests (Le_stock_differe_d_un_bien_cede…, Le_differe_de_l_annee_du_bien_cede…) ; ResultatLmnpRepriseTests.Un_bien_cede_n_est_pas_repris ; golden lmnp-res-C15
- Nature : ajout

### 2026-11-30 — J19 (passe A) — Affectation du résultat par titulaire : 5NA / 5NM / 5NY / 5WE et équivalents ; alerte au-delà de 23 000 € (V124, V125)
- Valeur : choix SAISI par titulaire « recettes soumises aux cotisations sociales » : bénéfice en 5NM / 5OM / 5PM ou déficit en 5WE / 5XE / 5YE, sinon 5NA / 5OA / 5PA ou 5NY / 5OY / 5PY (montant de la liasse arrondie) ; information sans effet de calcul si les recettes du titulaire dépassent 23 000 € (seuil lu dans ParametresLmnp.SeuilLmp), libellé neutre
- Millésime : revenus 2025 / imposition 2026
- Référence : 2042 C PRO ; CSS art. L. 611-1, 6° (LEGIARTI000042683852, en vigueur au 2025-12-31) ; brochure IR 2026 p. 173-174 ; V124, V125 (non sourcés comme critères automatiques)
- Vérifié le : 2026-11-30 par verificateur-fiscal (CSS L. 611-1 et brochure IR 2026)
- Test : ResultatLmnpAffectationTests
- Nature : ajout

### 2026-11-30 — J19 (passe A) — Reprise d'un exercice sur le suivant : stocks par bien et déficits du foyer
- Valeur : fonction pure RepriseExerciceSuivant : stock de fin de chaque bien non cédé par année d'origine ; déficits antérieurs LMNP du foyer (5GA à 5GJ) décalés d'un an, déficit de l'année ajouté, déficits imputés sur le bénéfice réel du foyer (somme des liasses arrondies) du plus ancien au plus récent, solde de dix ans perdu ; imputation de J15 réutilisée (CalculLmnp.Reports)
- Millésime : revenus 2025 / imposition 2026
- Référence : BOI-BIC-AMT-20-40-10-40-20130826 § 1 ; CGI art. 156 I 1° ter ; D42 R5, V97
- Vérifié le : 2026-11-30 (règle de J15 inchangée ; sous-fiches BOFiP de l'art. 39 C)
- Test : ResultatLmnpRepriseTests (dont Aller_retour_2025_vers_2026…)
- Nature : ajout

### 2026-11-30 — J19 (passe A) — Cumul des amortissements admis : refus d'un stock repris supérieur au cumul pratiqué ; note du composant sorti
- Valeur : stock différé repris d'un bien supérieur au cumul des amortissements pratiqués au début de l'exercice : saisie refusée avec un message explicite (pas de plancher) ; un composant sorti donne une note de trace expliquant la baisse du cumul affiché d'une année sur l'autre (simple affichage, pas de cas V) ; trace des frais d'acquisition passés en charge émise seulement l'exercice d'acquisition
- Millésime : revenus 2025 / imposition 2026
- Référence : LF 2025 art. 84 ; CGI art. 150 VB III (affichage) ; docs/decisions.md D43 (ajout du 2026-11-30, points 2 et 3)
- Vérifié le : 2026-11-30 (arbitrage de Broly, D43)
- Test : ResultatLmnpLimiteGlobaleTests (Un_stock_differe_repris_superieur…, Un_composant_sorti…, La_trace_des_frais…)
- Nature : ajout

### 2026-11-30 — J19 (passe A) — Exemples officiels transposés de l'art. 39 C (golden E1 à E4, exercice 2025)
- Valeur : E1 (-30 § 200 : plafond 40 000, différé 45 000, stock 90 000, cumul admis 80 000), E2 (-30 § 70 et § 190 : 3 000 imputés sur l'origine 2018, stock 82 800, cumul admis 17 200), E3 (-20 § 90 : déduit 1 500, différé 1 550), E4 (-30 § 150 : cessation, 30 000 imputés) ; arithmétique de l'art. 39 C II seule (contexte société de personnes ou location transposé en titulaire unique) ; E4 omet un différé intermédiaire dans la fiche : stock d'entrée repris tel quel
- Millésime : revenus 2025 / imposition 2026
- Référence : BOI-BIC-AMT-20-40-10-30-20120912 § 70, 150, 190, 200 ; BOI-BIC-AMT-20-40-10-20-20170301 § 90
- Vérifié le : 2026-11-30 par verificateur-fiscal (sous-fiches BOFiP de l'art. 39 C lues hors dépôt, § 8.6 de docs/fiscal/lmnp-reel-cadrage.md)
- Test : GoldenResultatLmnpTests.Le_moteur_reproduit_le_golden ; golden lmnp-res-E1 à E4 (E1 à E3 verts d'emblée ; E4 : cessation)
- Nature : ajout

### 2026-11-30 — J18 (passe 2) — Compte de résultat LMNP au réel : recettes, charges par nature, résultats comptable et fiscal
- Valeur : recettes R = loyers + valeur locative ; autres charges C = charges saisies (242 externes, 244 impôts, 294 financières) + frais d'acquisition en charge + VNC des sorties ; résultat comptable = R − C − dotation ; résultat fiscal = R − C − dotation déduite − différés imputés ; totaux annuels saisis, aucun arrondi par bien (decimal exact) ; comptabilité super-simplifiée recopiée et tracée sans effet de calcul (V107)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 38, 39 ; 2033-NOT-SD 2026 p. 8 ; CGI art. 302 septies A ter A (V107)
- Vérifié le : 2026-11-30 par verificateur-fiscal (2033-NOT-SD 2026) ; V107 non sourcé
- Test : ResultatLmnpTests (Sans_limite…, La_comptabilite_super_simplifiee…, L_invariant…) ; golden lmnp-res-C1 à C8 (construits)
- Nature : ajout

### 2026-11-30 — J18 (passe 2) — Art. 39 C II, 2 : plafond de déduction de l'amortissement, par bien
- Valeur : plafond P = max(0 ; loyer acquis − autres charges) apprécié **par bien** (logement et meubles) ; dotation déduite = min(dotation comptabilisée, P) ; fraction non déduite = différé de l'exercice, réintégrée ; un déficit des charges ne déduit aucun amortissement ; la dotation comptabilisée n'est jamais réduite (art. 39 B)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 39 C II, 2 ; CGI art. 39 B ; BOI-BIC-CHAMP-40-20-20260819 § 57 (par bien) ; V109 (partiellement levé), V110 (non sourcé)
- Vérifié le : 2026-11-30 par verificateur-fiscal (fiches BOFiP hors dépôt, § 8.5 de docs/fiscal/lmnp-reel-cadrage.md) ; lecture non sourcée inscrite en V109, V110
- Test : ResultatLmnpTests (La_limite_39_C…, Un_deficit_des_charges…, Les_biens_d_un_titulaire_se_compensent…) ; golden lmnp-res-C1, C2, C3, C5
- Nature : ajout

### 2026-11-30 — J18 (passe 2) — Art. 39 C II, 3 : report des amortissements différés et ordre d'imputation (V108)
- Valeur : stock différé par année d'origine, sans terme ; imputé dans le reste du plafond **après** la dotation de l'exercice, du plus ancien au plus récent ; stock de fin = restes par origine + différé de l'exercice ; montants exacts ; cessation de la location et cession hors J18 (V111)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 39 C II, 3 (déduits des exercices suivants dans les mêmes limites, sans terme) ; V108 non sourcé ; V111 non sourcé (hors J18)
- Vérifié le : 2026-11-30 par verificateur-fiscal (fiches BOFiP hors dépôt, § 8.5 de docs/fiscal/lmnp-reel-cadrage.md) ; lecture non sourcée inscrite en V108
- Test : ResultatLmnpTests (Les_differes_anterieurs_sont_imputes…, Un_differe_anterieur_n_est_pas_impute…) ; golden lmnp-res-C4
- Nature : ajout

### 2026-11-30 — J18 (passe 2) — Frais d'acquisition passés en charge : exercice de déduction (V110)
- Valeur : option Charge : frais déduits l'exercice de l'acquisition (date d'acquisition obligatoire si frais > 0), nuls les autres exercices ; inclus dans les autres charges du plafond 39 C II ; option Incorporation : aucune charge
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI ann. III art. 38 quinquies 1 a (option irrévocable) ; CGI art. 39 C II, 2 ; V110 non sourcé
- Vérifié le : 2026-11-30 par verificateur-fiscal (fiches BOFiP hors dépôt, § 8.5 de docs/fiscal/lmnp-reel-cadrage.md) ; lecture non sourcée inscrite en V110
- Test : ResultatLmnpTests (Les_frais_d_acquisition_en_charge_sont_deduits…, Les_frais_en_charge_nuls…) ; golden lmnp-res-C8
- Nature : ajout

### 2026-11-30 — J18 (passe 2) — VNC des immobilisations sorties : charge de l'exercice
- Valeur : la VNC de sortie d'un composant remplacé (J17) est ajoutée aux autres charges de l'exercice de la sortie ; incluse dans le plafond 39 C II (V110)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI ann. II art. 15 bis ; CGI art. 39 C II, 2 ; V110 non sourcé
- Vérifié le : 2026-11-30 par verificateur-fiscal (fiches BOFiP hors dépôt, § 8.5 de docs/fiscal/lmnp-reel-cadrage.md) ; lecture non sourcée inscrite en V110
- Test : ResultatLmnpTests.La_vnc_des_sorties_est_une_charge_de_l_exercice
- Nature : ajout

### 2026-11-30 — J18 (passe 2) — Valeur locative de l'occupation privée (V117)
- Valeur : champ facultatif (≥ 0, défaut 0) ajouté aux recettes du bien, et au loyer acquis du plafond 39 C II (lecture retenue)
- Millésime : revenus 2025 / imposition 2026
- Référence : BOI-BIC-CHAMP-40-20-20260819 § 59, al. 1 et 2 ; CGI art. 38 ; V117 (levé pour les recettes, non sourcé pour le loyer acquis)
- Vérifié le : 2026-11-30 par verificateur-fiscal (CHAMP-40-20) ; V117
- Test : ResultatLmnpTests.La_valeur_locative_est_ajoutee_aux_recettes_et_au_plafond ; golden lmnp-res-C6
- Nature : ajout

### 2026-11-30 — J18 (passe 2) — Lignes 318 (réintégration) et 350 (déduction) de la 2033-B (V112)
- Valeur : réintégration = dotation comptabilisée − dotation déduite (ligne 318) ; déduction = différés imputés (ligne 350) ; invariant fiscal = comptable + 318 − 350 ; liasse par titulaire (déclarant 1, déclarant 2, personnes à charge) : lignes 218, 242, 244, 294, frais, VNC, 254, 310, 318, 350, 352 (bénéfice) et 354 (déficit)
- Millésime : revenus 2025 / imposition 2026
- Référence : 2033-NOT-SD 2026 p. 8 ; V112 non sourcé (intitulés des lignes 318 et 350)
- Vérifié le : 2026-11-30 par verificateur-fiscal (fiches BOFiP hors dépôt, § 8.5 de docs/fiscal/lmnp-reel-cadrage.md) ; lecture non sourcée inscrite en V112
- Test : ResultatLmnpTests (L_invariant…, Une_liasse_par_titulaire…) ; golden lmnp-res-C1 à C8 (construits)
- Nature : ajout

### 2026-11-30 — J18 (passe 2) — Arrondi à l'euro des lignes de la liasse du titulaire (V119)
- Valeur : chaque ligne de la liasse arrondie à l'euro le plus proche (0,50 compté pour 1 : `MidpointRounding.AwayFromZero` sur la valeur absolue) ; résultat comptable et fiscal déclarés recalculés à partir des lignes arrondies ; arrondi du résultat exact exposé en alternative ; stocks différés exacts
- Millésime : revenus 2025 / imposition 2026
- Référence : 2033-NOT-SD 2026 p. 6 (arrondi) ; V119 non sourcé (calcul des totaux)
- Vérifié le : 2026-11-30 par verificateur-fiscal (fiches BOFiP hors dépôt, § 8.5 de docs/fiscal/lmnp-reel-cadrage.md) ; lecture non sourcée inscrite en V119
- Test : ResultatLmnpTests (L_arrondi_a_l_euro…, Le_resultat_declare_est_recalcule…) ; golden lmnp-res-C7
- Nature : ajout

### 2026-11-30 — J18 (passe 2) — Cumul des amortissements pratiqués et admis en déduction (affichage)
- Valeur : cumul pratiqué = somme des cumuls de fin des immobilisations du bien ; cumul admis en déduction = cumul pratiqué − stock différé de fin ; exposés exacts et arrondis pour l'affichage ; aucun calcul de plus-value
- Millésime : revenus 2025 / imposition 2026
- Référence : LF 2025 art. 84 ; CGI art. 150 VB III ; D43 arbitrage 8
- Vérifié le : 2026-11-30 par verificateur-fiscal (D43)
- Test : ResultatLmnpTests (Le_cumul_admis…, Le_stock_differe_reste_exact…) ; golden lmnp-res-C1 à C8 (construits)
- Nature : ajout

### 2026-11-30 — J18 (passe 2) — Présentation : mentions hors périmètre et biens de faible valeur (texte seul)
- Valeur : mention : réduction d'impôt de l'article 199 sexvicies du CGI et régime de l'article 39 G du CGI non pris en charge ; mention d'information : tolérance facultative pour les biens de valeur unitaire ≤ 500 € hors taxes, aucun classement automatique, HT ou TTC d'un loueur non redevable de la TVA non traité (V118) ; module toujours « à venir », aucun écran avant J19
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 199 sexvicies ; CGI art. 39 G ; BOI-BIC-CHG-20-30-10-20170301 § 20, 30, 40 ; V103, V118 non sourcé
- Vérifié le : 2026-11-30 par verificateur-fiscal (fiche CHG-20-30-10) ; V118
- Test : ModuleLmnpMentionsTests (Presentation.Tests)
- Nature : ajout

### 2026-11-30 — J18 (passe 1) — Robustesse : durée d'amortissement et fin du plan
- Valeur : la fin du plan (mise en service + durée) ne peut pas dépasser l'an 9999 ; refus avec message à la construction de l'immobilisation. Validation **technique** (limite du calendrier `DateOnly`), aucune durée maximale fiscale. Ajouts sans effet fiscal : date d'acquisition facultative du bien (`BienMeuble.DateAcquisition`, pour J18 passe 2) ; trace des totaux 2033-C par nature, du total et des immobilisations exclues de l'exercice (`lmnp-amort.total-*`, `lmnp-amort.exclue`)
- Millésime : sans objet (aucun paramètre fiscal)
- Référence : sans objet (technique) ; totaux : 2033-NOT-SD (tableau des immobilisations et amortissements)
- Vérifié le : 2026-11-30 (sans objet fiscal)
- Test : AmortissementsLmnpTests (Une_duree_dont_la_fin_du_plan_depasse_l_an_9999…, bornes de sortie, durée d'un an, La_trace_porte_les_totaux_2033_C…, La_trace_signale_chaque_immobilisation_exclue…) ; golden J17 inchangés
- Nature : ajout (robustesse, sans changement de calcul)

### 2026-11-30 — J18 (passe 1) — V104 levé en principe, V105 partiellement levé : changement de référence
- Valeur : calcul inchangé (départ à la mise en service, prorata en jours exacts, dernière année résiduelle) ; seules les références de la trace changent
- Millésime : revenus 2025 / imposition 2026
- Référence : BOI-BIC-AMT-20-10-20120912 § 110, 120, 140, 160 (V104), § 190, 210, 240, 250 (V105) ; dénominateur, dernière année, jour de sortie et arrondi non écrits (lecture J17 maintenue, aucune contradiction)
- Vérifié le : 2026-11-30 par verificateur-fiscal — lecture de la fiche BOFiP (hors dépôt), voir § 8.5 de docs/fiscal/lmnp-reel-cadrage.md
- Test : AmortissementsLmnpTests.La_trace_porte_libelle_montant_et_reference_pour_chaque_calcul ; golden lmnp-amort-* inchangés
- Nature : correction de référence, sans changement de valeur

### 2026-11-28 — Clôture (D25) — seuil de 61 € des prélèvements sociaux : correctif de référence
- Valeur : 61 € (inchangée) ; règle D6 inchangée
- Millésime : revenus 2025 / imposition 2026
- Référence : CSS art. L136-6 III, 4e alinéa (LEGIARTI000051218166, en vigueur depuis le 2025-02-16) ; ordonnance n° 96-50 art. 15 II (LEGIARTI000037949589) ; CGI art. 235 ter (renvoi) ; agrégation des trois prélèvements, acomptes sous le seuil et périmètre : simulateur officiel seul ; docs/decisions.md D25
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000051218166
- Test : aucun changement (RegularisationPasTests, DivergenceJ8D6Tests, golden simulateur-j8-D6* inchangés)
- Nature : correction de référence, sans changement de valeur (D25)

### 2026-11-28 — J9 (étape 0) — divergence J8-D8 — CDHR : excédent du plafonnement global inclus dans B
- Valeur : B = (impôt après décote − réductions − crédits J6 + excédent du plafonnement global des avantages fiscaux) + CEHR retraitée + PFU + prélèvements libératoires + majorations ; B et 20 % × R exposés aussi hors champ (informatif, sans effet sur la contribution)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 224 IV ; simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28), cas D8a (IMPCDHR 147 720, CDHR 55 880, IAVIM 212 350, IINET 388 100) et B33 (hors champ, IMPCDHR 4 397) ; docs/decisions.md D23
- Vérifié le : 2026-11-28 au simulateur officiel — URL officielle : https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm
- Test : ImpotSource.Core.Tests/DivergenceJ8D8Tests ; GoldenCampagneJ8Tests (IMPCDHR, COTTAUX, DECCDH, COTCDH comparés hors champ) ; golden simulateur-j8-D8a, simulateur-j8-B33 ; V71, B30, B31 inchangés
- Nature : correction (millésime non publié ; D23)

### 2026-11-28 — J8 — D6 — Prélèvements sociaux inférieurs à 61 € non mis en recouvrement
- Valeur : PS affichés ; PS dus = 0 si leur total est strictement inférieur à 61 € (paramètre existant `seuilMiseEnRecouvrement`) ; acomptes 8HX + 8IX imputés en entier
- Millésime : revenus 2025 / imposition 2026
- Référence : simulateur officiel uniquement (CGI art. 1657 1 bis ne vise que l'IR) ; cas A03, D6a à D6e ; docs/decisions.md D22
- Vérifié le : 2026-11-28 au simulateur officiel — URL officielle : https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm
- Test : ImpotSource.Core.Tests/DivergenceJ8D6Tests ; RegularisationPasTests.Prelevements_sociaux_sous_le_seuil_affiches_mais_non_dus_acomptes_imputes_D6 ; golden simulateur-j8-A03, D6a à D6e
- Nature : correction (millésime non publié ; D22)

### 2026-11-28 — J8 — D1 — Régularisation : compensation de l'impôt et des prélèvements sociaux
- Valeur : montant global = solde d'IR (8EA compris) + (PS dus − 8HX − 8IX) ; positif à payer, négatif remboursé
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 204 A 3, 1663 B ; simulateur officiel (T04, T06, T07, T10, T13, T25, T27, A02, A09, A17, A18) ; docs/decisions.md D22
- Vérifié le : 2026-11-28 au simulateur officiel — URL officielle : https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm
- Test : ImpotSource.Core.Tests/DivergenceJ8D1Tests ; RegularisationPasTests ; golden simulateur-j8-* ; golden J7 R1 à R7 inchangés
- Nature : correction (millésime non publié ; D22)

### 2026-11-28 — J8 — D2 — Taux individualisés : taux arrondis dans la formule de l'autre conjoint, revenus égaux
- Valeur : taux du conjoint faible et taux de foyer arrondis à une décimale dans la déduction ; revenus propres nets égaux : taux de foyer pour les deux
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 204 M ; simulateur officiel (T02, T10, A08, V57c, D2a à D2f, I5) ; docs/decisions.md D22
- Vérifié le : 2026-11-28 au simulateur officiel — URL officielle : https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm
- Test : ImpotSource.Core.Tests/DivergenceJ8D2Tests ; golden simulateur-j8-D2a à D2f ; golden J7 I5 inchangé
- Nature : correction (millésime non publié ; D22)

### 2026-11-28 — J8 — D3 — Taux de foyer : A nul seulement si l'impôt après décote est inférieur à 61 €
- Valeur : A = 0 si impôt du barème après décote < 61 € (strict), et non plus si l'impôt avant crédits < 61 €
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 204 H I, 1657 1 bis ; simulateur officiel (B35, V69, D3a à D3c) ; docs/decisions.md D22
- Vérifié le : 2026-11-28 au simulateur officiel — URL officielle : https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm
- Test : ImpotSource.Core.Tests/DivergenceJ8D3Tests ; golden simulateur-j8-B35, V69, D3a à D3c ; golden J7 V79, B60, B62 inchangés
- Nature : correction (millésime non publié ; D22)

### 2026-11-28 — J8 — D5 — CDHR : part « impôt » de B non plafonnée à 0
- Valeur : B = impôt après décote − réductions − crédits J6 (éventuellement négatif) + PFU + CEHR + majorations
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 224 IV ; simulateur officiel (V71 : B 150 346, CDHR 53 254) ; docs/decisions.md D22
- Vérifié le : 2026-11-28 au simulateur officiel — URL officielle : https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm
- Test : ImpotSource.Core.Tests/DivergenceJ8D5Tests ; ReductionsCreditsTests.ImpotFoyer_V71_B_de_la_CDHR_retient_la_part_impot_negative ; golden simulateur-j8-V71
- Nature : correction (millésime non publié ; D22)

### 2026-11-28 — J8 — D4 — Dons : un arrondi par taux
- Valeur : arrondi(75 % × base 75) + arrondi(66 % × base 66 retenue)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 200, 1657, 1 ; simulateur officiel (V68 : 1 + 1 = 2) ; docs/decisions.md D22
- Vérifié le : 2026-11-28 au simulateur officiel — URL officielle : https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm
- Test : ImpotSource.Core.Tests/DivergenceJ8D4Tests ; DispositifsJ6Tests.Dons_V68_un_arrondi_par_taux_simulateur_1_plus_1_egale_2 ; golden simulateur-j8-V68
- Nature : correction (millésime non publié ; D22)

### 2026-11-28 — J7 — Paramètre : arrondi du taux de prélèvement (une décimale, 0,50 compté pour un)
- Valeur : 1 décimale, arrondi au plus proche, 0,50 compté pour un (MidpointRounding.AwayFromZero)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 204 H I-3 (LEGIARTI000054373568, en vigueur depuis le 2026-07-01 ; décret 2026-562 ; loi n° 2026-103 art. 4) ; fiche de calcul du simulateur officiel (taux = E / F × 100 « arrondi à la première décimale »)
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000054373568
- Test : ImpotSource.Regles.Tests/PasParametresTests, ChargementPasInvalideTests ; ImpotSource.Core.Tests/ParametresPasTests ; ImpotSource.Core.Tests/TauxPasTests.Taux_arrondi_a_la_decimale_la_plus_proche_0_50_compte_pour_un ; paramètre `arrondiTauxDecimales` de src/ImpotSource.Regles/Millesimes/2025/pas.json
- Nature : ajout

### 2026-11-28 — J7 — Paramètre : arrondi du numérateur E du taux (euro le plus proche)
- Valeur : 0 décimale (euro le plus proche, 0,50 compté pour 1)
- Millésime : revenus 2025 / imposition 2026
- Référence : Fiche de calcul du taux de prélèvement à la source du simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/taux/taux_pas.php), consultée le 2026-11-28 : E = A × (B / C) − D « arrondi à l'euro le plus proche » ; CGI art. 204 H I-1
- Vérifié le : 2026-11-28 (simulateur officiel)
- Test : ImpotSource.Regles.Tests/PasParametresTests, ChargementPasInvalideTests ; ImpotSource.Core.Tests/ParametresPasTests ; golden simulateur-j7-* (numérateurs) ; paramètre `arrondiNumerateurDecimales` de src/ImpotSource.Regles/Millesimes/2025/pas.json
- Nature : ajout

### 2026-11-28 — J7 — Paramètre : seuil du taux nul (impôt nul deux ans et RFR inférieur à 29 310 € par part)
- Valeur : 29 310 € par part (28 792 € dans les versions antérieures)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 204 H II (LEGIARTI000054373568, en vigueur depuis le 2026-07-01) ; non simulable (une seule année au simulateur), cas V85
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000054373568
- Test : ImpotSource.Regles.Tests/PasParametresTests, ChargementPasInvalideTests ; ImpotSource.Core.Tests/ParametresPasTests ; ImpotSource.Core.Tests/TauxPasTests.Taux_nul_204_H_II_* (NON_SOURCE) ; paramètre `seuilTauxNulParPart` de src/ImpotSource.Regles/Millesimes/2025/pas.json
- Nature : ajout

### 2026-11-28 — J7 — Paramètre : seuil de modulation à la baisse (5 %)
- Valeur : 5 % : baisse admise si le prélèvement estimé est inférieur de plus de 5 % au prélèvement sans modulation (seuil de 200 € et 10 % supprimés)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 204 J III-1 (LEGIARTI000046860839, en vigueur depuis le 2023-01-01, loi n° 2022-1726 art. 3) ; service authentifié non simulable, cas V83
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000046860839
- Test : ImpotSource.Regles.Tests/PasParametresTests, ChargementPasInvalideTests ; ImpotSource.Core.Tests/ParametresPasTests ; ImpotSource.Core.Tests/ModulationPasTests (NON_SOURCE) ; paramètre `seuilModulationBaisse` de src/ImpotSource.Regles/Millesimes/2025/pas.json
- Nature : ajout

### 2026-11-28 — J7 — Paramètres : pondération du prélèvement sans modulation (2/3 de janvier à août, 1/3 de septembre à décembre)
- Valeur : numérateur 2 et dénominateur 3 (septembre à décembre : (3 − 2)/3)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 204 J III-4 (LEGIARTI000046860839) : assiette estimée × (2/3 × taux de janvier à août + 1/3 × taux de septembre à décembre) ; CGI art. 204 J III-4 (LEGIARTI000046860839) — paraphrase, texte exact non relu (Légifrance inaccessible en lecture intégrale), à confirmer ; cas V83
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000046860839
- Test : ImpotSource.Regles.Tests/PasParametresTests, ChargementPasInvalideTests ; ImpotSource.Core.Tests/ParametresPasTests ; ImpotSource.Core.Tests/ModulationPasTests.Ponderation_deux_tiers_un_tiers_NON_SOURCE ; paramètres `ponderationNumerateurJanvierAout` et `ponderationDenominateur` de src/ImpotSource.Regles/Millesimes/2025/pas.json
- Nature : ajout

### 2026-11-28 — J7 — Paramètres : périodicité des acomptes (12 mensuels, 4 trimestriels)
- Valeur : 12 échéances par an (le 15 de chaque mois) ; option trimestrielle : 4 échéances (15 février, 15 mai, 15 août, 15 novembre)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 204 C (LEGIARTI000046860880) ; trimestriel non simulable, cas V86
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000046860880
- Test : ImpotSource.Regles.Tests/PasParametresTests, ChargementPasInvalideTests ; ImpotSource.Core.Tests/ParametresPasTests ; ImpotSource.Core.Tests/AcomptesPasTests ; paramètres `acomptesParAnMensuel` et `acomptesParAnTrimestriel` de src/ImpotSource.Regles/Millesimes/2025/pas.json
- Nature : ajout

### 2026-11-28 — J7 — Paramètre : arrondi des acomptes (euro le plus proche, par ligne IR et PS)
- Valeur : 0 décimale ; IR et prélèvements sociaux arrondis chacun séparément
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 204 G (LEGIARTI000046860858) ; simulateur officiel, consulté le 2026-11-28 : arrondi par ligne confirmé par V82, AC1, AC2, AC3, AR10014 (175), AR10021 (176), AR10112 (176) ; l'arrondi du total ou de l'annuel est infirmé
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000046860858
- Test : ImpotSource.Regles.Tests/PasParametresTests, ChargementPasInvalideTests ; ImpotSource.Core.Tests/ParametresPasTests ; ImpotSource.Core.Tests/AcomptesPasTests ; golden simulateur-j7-V82, AC1-3, AR10014, AR10021, AR10112 ; paramètre `arrondiAcomptesDecimales` de src/ImpotSource.Regles/Millesimes/2025/pas.json
- Nature : ajout

### 2026-11-28 — J7 — Paramètre : seuil de 5 € par versement d'acompte (non appliqué)
- Valeur : 5 € (paramètre conservé) ; NON APPLIQUÉ par le moteur : le simulateur officiel affiche des acomptes de 3 € (V87b, V87c) et 6 € (V87), sans seuil
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 1663 C (LEGIARTI000037985908) ; simulateur officiel, consulté le 2026-11-28 (cas V87, V87b, V87c) ; correction de la lecture initiale (seuil appliqué au total IR + PS), à consigner en D21
- Vérifié le : 2026-11-28 par verificateur-fiscal et simulateur officiel — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000037985908
- Test : ImpotSource.Regles.Tests/PasParametresTests, ChargementPasInvalideTests ; ImpotSource.Core.Tests/AcomptesPasTests.Seuil_de_5_euros_non_applique_comme_le_simulateur_V87, PrelevementSourceIntegrationTests.Cas_V87_* ; golden simulateur-j7-V87, V87b, V87c ; paramètre `seuilVersementAcompte` de src/ImpotSource.Regles/Millesimes/2025/pas.json
- Nature : ajout (non appliqué)

### 2026-11-28 — J7 — Paramètre : grille de taux par défaut LF 2026, métropole (20 lignes, à compter du 2026-05-01)
- Valeur : 0 % ; 0,5 % dès 1 635 (métropole), 1 875 (Antilles, Réunion), 2 008 (Guyane, Mayotte) ; … ; 43 % dès 55 558, 60 893 et 64 341 € de base mensuelle (20 lignes, voir `pas.json`)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 204 H III (LEGIARTI000054373568), loi de finances 2026 n° 2026-103 art. 4 I.C ; date d'application 2026-05-01 inférée de l'art. 4 II.B (premier jour du troisième mois suivant la promulgation du 2026-02-19), cas V81 (non sourcé)
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000054373568
- Test : ImpotSource.Regles.Tests/PasParametresTests, ChargementPasInvalideTests ; ImpotSource.Core.Tests/ParametresPasTests ; ImpotSource.Core.Tests/TauxNeutrePasTests (bornes du texte de loi : 1 634 → 0 %, 1 635 → 0,5 %, 2 500 → 5,3 %, 55 558 → 43 %) ; grille Metropole de src/ImpotSource.Regles/Millesimes/2025/pas.json
- Nature : ajout

### 2026-11-28 — J7 — Paramètre : grille de taux par défaut 2025, métropole (20 lignes, du 2026-01-01 au 2026-04-30)
- Valeur : 20 lignes de la zone métropole (voir `pas.json`) ; la ligne 0 % sous la première borne est celle de la grille
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 204 H III (LEGIARTI000051765116, grille 2025) ; date de fin déduite de l'art. 4 II.B de la loi n° 2026-103, cas V81
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000051765116
- Test : ImpotSource.Regles.Tests/PasParametresTests, ChargementPasInvalideTests ; ImpotSource.Core.Tests/ParametresPasTests ; ImpotSource.Core.Tests/TauxNeutrePasTests.Base_de_1630_en_mars_2026_grille_2025_et_en_juin_2026_grille_LF_2026 ; grille Metropole de src/ImpotSource.Regles/Millesimes/2025/pas.json
- Nature : ajout

### 2026-11-28 — J7 — Paramètre : grille de taux par défaut LF 2026, Guadeloupe, Martinique, La Réunion (20 lignes, à compter du 2026-05-01)
- Valeur : 20 lignes de la zone Guadeloupe, Martinique, La Réunion (voir `pas.json`) : 0,5 % dès 1 875 € ; 43 % dès 60 893 € de base mensuelle
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 204 H III (LEGIARTI000054373568), loi de finances 2026 n° 2026-103 art. 4 I.C ; date d'application 2026-05-01 inférée de l'art. 4 II.B (premier jour du troisième mois suivant la promulgation du 2026-02-19), cas V81 (non sourcé)
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000054373568
- Test : ImpotSource.Regles.Tests/PasParametresTests, ChargementPasInvalideTests ; ImpotSource.Core.Tests/ParametresPasTests ; ImpotSource.Core.Tests/TauxNeutrePasTests (bornes du texte de loi : 1 634 → 0 %, 1 635 → 0,5 %, 2 500 → 5,3 %, 55 558 → 43 %) ; grille GuadeloupeMartiniqueReunion de src/ImpotSource.Regles/Millesimes/2025/pas.json
- Nature : ajout

### 2026-11-28 — J7 — Paramètre : grille de taux par défaut 2025, Guadeloupe, Martinique, La Réunion (20 lignes, du 2026-01-01 au 2026-04-30)
- Valeur : 20 lignes de la zone Guadeloupe, Martinique, La Réunion (voir `pas.json`) ; la ligne 0 % sous la première borne est celle de la grille
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 204 H III (LEGIARTI000051765116, grille 2025) ; date de fin déduite de l'art. 4 II.B de la loi n° 2026-103, cas V81
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000051765116
- Test : ImpotSource.Regles.Tests/PasParametresTests, ChargementPasInvalideTests ; ImpotSource.Core.Tests/ParametresPasTests ; ImpotSource.Core.Tests/TauxNeutrePasTests.Base_de_1630_en_mars_2026_grille_2025_et_en_juin_2026_grille_LF_2026 ; grille GuadeloupeMartiniqueReunion de src/ImpotSource.Regles/Millesimes/2025/pas.json
- Nature : ajout

### 2026-11-28 — J7 — Paramètre : grille de taux par défaut LF 2026, Guyane, Mayotte (20 lignes, à compter du 2026-05-01)
- Valeur : 20 lignes de la zone Guyane, Mayotte (voir `pas.json`) : 0,5 % dès 2 008 € ; 43 % dès 64 341 € de base mensuelle
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 204 H III (LEGIARTI000054373568), loi de finances 2026 n° 2026-103 art. 4 I.C ; date d'application 2026-05-01 inférée de l'art. 4 II.B (premier jour du troisième mois suivant la promulgation du 2026-02-19), cas V81 (non sourcé)
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000054373568
- Test : ImpotSource.Regles.Tests/PasParametresTests, ChargementPasInvalideTests ; ImpotSource.Core.Tests/ParametresPasTests ; ImpotSource.Core.Tests/TauxNeutrePasTests (bornes du texte de loi : 1 634 → 0 %, 1 635 → 0,5 %, 2 500 → 5,3 %, 55 558 → 43 %) ; grille GuyaneMayotte de src/ImpotSource.Regles/Millesimes/2025/pas.json
- Nature : ajout

### 2026-11-28 — J7 — Paramètre : grille de taux par défaut 2025, Guyane, Mayotte (20 lignes, du 2026-01-01 au 2026-04-30)
- Valeur : 20 lignes de la zone Guyane, Mayotte (voir `pas.json`) ; la ligne 0 % sous la première borne est celle de la grille
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 204 H III (LEGIARTI000051765116, grille 2025) ; date de fin déduite de l'art. 4 II.B de la loi n° 2026-103, cas V81
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000051765116
- Test : ImpotSource.Regles.Tests/PasParametresTests, ChargementPasInvalideTests ; ImpotSource.Core.Tests/ParametresPasTests ; ImpotSource.Core.Tests/TauxNeutrePasTests.Base_de_1630_en_mars_2026_grille_2025_et_en_juin_2026_grille_LF_2026 ; grille GuyaneMayotte de src/ImpotSource.Regles/Millesimes/2025/pas.json
- Nature : ajout

### 2026-11-28 — J7 — Règle : taux de prélèvement du foyer (A, B, C, D, E, F)
- Valeur : taux = arrondi1(E / F × 100) ; E = arrondi(A × B / C − D), D = 0 ; A = impôt après décote avant réductions et crédits hors PFU, CEHR, CDHR (0 si l'impôt avant crédits est inférieur à 61 €) ; B = salaires nets + pensions nettes + revenus fonciers nets positifs ; C = B + RCM et plus-values au barème (avant CSG déductible, charges et 157 bis) ; F = salaires et pensions déclarés + revenus fonciers nets positifs
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 204 H I-1 et I-3 ; fiche de calcul du taux du simulateur officiel https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/taux/taux_pas.php, consultée le 2026-11-28 ; décisions V77, V78, V79
- Vérifié le : 2026-11-28 (simulateur officiel)
- Test : ImpotSource.Core.Tests/TauxPasTests ; golden : tests/ImpotSource.Core.Tests/Golden/2025/simulateur-j7-*.json (35 cas : V77, V78, V78b, PFU, FR, PEN, DEC, S82, S97, V79, B60, B62, RED, HR, V80 à MIX, V82, AC1 à AC3, AR*, R1 à R7)
- Nature : ajout

### 2026-11-28 — J7 — Règle : taux individualisés des conjoints
- Valeur : conjoint aux revenus personnels les plus faibles : impôt sur ses revenus propres + la moitié des revenus communs, moitié des parts, décote de la personne seule, même formule E / F ; autre conjoint : (E du foyer − taux non arrondi du conjoint faible × F propre − taux non arrondi du foyer × revenus communs soumis au PAS) / F propre ; arrondi à une décimale. Choix non sourcés : répartition par moitié des charges et de l'abattement 157 bis, déclarant 2 en cas d'égalité, taux nuls si l'impôt n'est pas recouvré
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 204 M (LEGIARTI000048806572, en vigueur depuis le 2025-09-01) ; simulateur officiel, cas V80, V80b, ENF, I3, I4, I5 (taux non arrondis dans la déduction), MIX
- Vérifié le : 2026-11-28 (simulateur officiel) — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000048806572
- Test : ImpotSource.Core.Tests/TauxIndividualisePasTests ; golden simulateur-j7-V80, V80b, ENF, I3, I4, I5, MIX
- Nature : ajout

### 2026-11-28 — J7 — Règle : taux par défaut (taux neutre) et choix de la grille selon le mois de versement
- Valeur : ligne de la grille de la zone dont la borne est ≤ à la base mensuelle ; grille = celle dont la date d'application la plus récente est ≤ au premier jour du mois de versement (année et mois en paramètres)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 204 H III (LEGIARTI000054373568) ; loi n° 2026-103 art. 4 I.C et II.B ; cas V81 (date d'effet non sourcée)
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000054373568
- Test : ImpotSource.Core.Tests/TauxNeutrePasTests
- Nature : ajout

### 2026-11-28 — J7 — Règle : acomptes sur revenus fonciers (mensuel IR et PS, trimestriel, seuil)
- Valeur : assiette = revenus fonciers nets positifs ; IR mensuel = arrondi(assiette × taux du foyer / 12) ; PS mensuel = arrondi(assiette × 17,2 % / 12) (taux déjà sourcé en J5, non dupliqué) ; trimestriel : même calcul sur 4 échéances (non sourcé) ; versement < 5 € non dû
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 204 C (LEGIARTI000046860880), 204 G (LEGIARTI000046860858), 1663 C (LEGIARTI000037985908) ; simulateur officiel, cas V82, AC1, AC2, AC3, AR10014, AR10021, AR10112, I4 (taux du foyer et non individualisé)
- Vérifié le : 2026-11-28 (simulateur officiel)
- Test : ImpotSource.Core.Tests/AcomptesPasTests, PrelevementSourceIntegrationTests ; golden simulateur-j7-V82, AC1, AC2, AC3, AR10014, AR10021, AR10112, I4
- Nature : ajout

### 2026-11-28 — J7 — Règle : modulation du prélèvement à la source
- Valeur : taux modulé = taux de foyer recalculé sur le foyer estimé (même moteur) ; prélèvement estimé = taux modulé × assiette estimée ; prélèvement sans modulation = assiette estimée × (2/3 × taux de janvier à août + 1/3 × taux de septembre à décembre) ; hausse toujours admise ; baisse admise si l'écart est strictement supérieur à 5 % ; aucun arrondi (non sourcé)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 204 J III-1, III-3, III-4 (LEGIARTI000046860839) ; service authentifié non simulable, cas V83
- Vérifié le : 2026-11-28 par verificateur-fiscal — URL officielle : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000046860839
- Test : ImpotSource.Core.Tests/ModulationPasTests (tous NON_SOURCE)
- Nature : ajout

### 2026-11-28 — J7 — Règle : régularisation (solde de l'impôt après prélèvement à la source)
- Valeur : solde = impôt sur le revenu dû (impôt net, 0 si non mis en recouvrement, négatif si restitution de crédits ; avance 8EA conservée comme en J6) − (8HV + 8IV) − (8HW + 8IW) ; positif = à payer, négatif = remboursé ; aucun seuil de 8 € ; prélèvements sociaux séparés (restant à payer total = solde positif + PS − 8HX − 8IX)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 204 A 3, 1663 B, 1657 1 bis, 1965 L ; simulateur officiel, consulté le 2026-11-28 : « Calcul du solde de votre impôt pour 2025 », cas R1 à R7 ; 8EA et compensation IR / PS non sourcés, cas V84
- Vérifié le : 2026-11-28 (simulateur officiel)
- Test : ImpotSource.Core.Tests/RegularisationPasTests, PrelevementSourceFoyerTests ; golden simulateur-j7-R1 à R7, V82
- Nature : ajout

### 2026-11-28 — J6 — Règle : borne du seuil de mise en recouvrement (impôt avant crédits strictement inférieur à 61 €)
- Valeur : impôt avant crédits (PFU compris) < 61 € : non mis en recouvrement ; ≥ 61 € : dû. Simulateur : 2DC 469 → PFU 60, IR non dû (à payer 87 = PS) ; 2DC 477 → 61 dû (150 − PS 89) ; 2DC 485 → 62 dû (152 − PS 90)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 1657, 1 bis (LEGIARTI000051219510) ; simulateur officiel https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28 (cas V76)
- Vérifié le : 2026-11-28 (simulateur officiel)
- Test : ImpotSource.Core.Tests/GoldenSimulateurJ6Tests ; golden : simulateur-j6-S61-borne-469.json, simulateur-j6-S61-borne-477.json, simulateur-j6-S61-borne-485.json (44 golden J6 au total)
- Nature : ajout

### 2026-11-28 — J6 — Correction : B de la CDHR calculé après les réductions et les crédits J6 (2CK toujours exclu)
- Valeur : B = (impôt après décote − réductions − crédits J6 : garde, cotisations syndicales, salarié à domicile ; plancher 0, V71 non sourcé) + PFU + CEHR de droit commun arrondie + majorations ; le crédit 2CK reste hors de B (V39) ; l'excédent du plafonnement global n'est pas compté dans B (V71 non sourcé). V62a : CDHR 42 299 avec 7UF 10 000 (réductions 6 600) ; V62b : 40 699 avec 7DB 10 000 (crédit 5 000). Avant correction (J5) : B = impôt après décote avant toute réduction ou crédit : CDHR 35 699 dans les deux cas (lecture infirmée)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 224 IV A (LEGIARTI000051200465, version applicable aux revenus 2025) ; simulateur officiel https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28 (cas V62a, V62b)
- Vérifié le : 2026-11-28 (simulateur officiel)
- Test : ImpotSource.Core.Tests/ReductionsCreditsTests (ImpotFoyer_V62b_B_de_la_CDHR_apres_les_credits_J6, ImpotFoyer_2CK_reste_hors_de_B_de_la_CDHR_V39, ImpotFoyer_B_de_la_CDHR_ne_devient_pas_negatif_NON_SOURCE) ; golden : simulateur-j6-V62a-cdhr-apres-reductions.json, simulateur-j6-V62b-cdhr-apres-credits.json
- Nature : correction tracée sur le millésime 2025 non publié (décision D20 dans docs/decisions.md) ; corrige D18 A7 (B avant imputation des réductions) ; aucun golden existant modifié

### 2026-11-28 — J6 — Règle : ordre d'imputation, seuil de mise en recouvrement de 61 €, restitution et avance 8EA (ImpotFoyer)
- Valeur : impôt au barème après décote I ; réductions (scolarité puis dons) limitées à I, l'excédent perdu (V64) ; impôt avant crédits = I − réductions + PFU + CEHR + CDHR + excédent du plafonnement global ; impôt net = impôt avant crédits − crédits (2CK, garde, cotisations syndicales, salarié à domicile en dernier), négatif = restitution (V61a : −454 ; V61c : −7, aucun seuil de restitution de 8 €) ; si l'impôt avant crédits (PFU compris) est inférieur à 61 € et l'impôt net positif, montant mis en recouvrement 0 (V61b, S61b à S61d, S61-pfu-a) ; impôt avant crédits d'au moins 61 € : dû même si le net est inférieur (S61f : 55) ; hors prélèvements sociaux (V43) ; solde = montant mis en recouvrement (ou impôt net négatif) + 8EA (V67 : 6 104 + 1 200 = 7 304). Lectures non sourcées : 8EA avec restitution ou sous le seuil (V73)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 197 I-5, art. 1657 1 bis, art. 1665 bis ; brochure pratique IR 2026, « Calcul de l'impôt » p. 381-382 et p. 332 ; simulateur officiel, cas V61a à V61c, S61b à S61f, S61-pfu-a et b, V64, V67
- Vérifié le : 2026-11-28 (simulateur officiel https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28 ; décision D20 dans docs/decisions.md)
- Test : ImpotSource.Core.Tests/ReductionsCreditsTests ; golden : simulateur-j6-V61a, V61b, V61c, S61b à S61f, S61-pfu-a, S61-pfu-b, V64, V67
- Nature : ajout

### 2026-11-28 — J6 — Règle : plafonnement global des avantages fiscaux (J6 : salarié à domicile et garde)
- Valeur : excédent = max(0 ; crédit salarié à domicile + crédit de garde − 10 000 €), ajouté à l'impôt avant crédits ; dons, scolarité et cotisations syndicales exclus ; les crédits restent imputés en totalité (V63 : 14 250 − 10 000 = 4 250 ; impôt avant crédits 38 423)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 200-0 A (LEGIARTI000051213369) ; brochure pratique IR 2026, plafonnement p. 319-320 ; simulateur officiel, cas V63
- Vérifié le : 2026-11-28 (simulateur officiel https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28 ; décision D20 dans docs/decisions.md)
- Test : ImpotSource.Core.Tests/DispositifsJ6Tests (plafonnement) ; golden : simulateur-j6-V63-plafonnement-global.json
- Nature : ajout

### 2026-11-28 — J6 — Règle : cotisations syndicales (crédit d'impôt)
- Valeur : par déclarant : 66 % × min(7AC ou 7AE ; 1 % × (salaires + pensions avant déduction de 10 %)) ; crédit du foyer arrondi sur la somme (V72, non sourcé) ; nul si les frais réels (1AK) sont retenus, dû si 1AK est saisi mais inférieur au forfait (V66 : 198 ; V66b : 0) ; exemple officiel brochure p. 246 : 27 000, 300 → 178 ; 7AG hors v1
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 199 quater C (LEGIARTI000030949107) ; brochure pratique IR 2026 p. 246 ; simulateur officiel, cas brochure-p246, V61c, S61b, S61e, V66, V66b, Synd
- Vérifié le : 2026-11-28 (simulateur officiel https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28 ; décision D20 dans docs/decisions.md)
- Test : ImpotSource.Core.Tests/DispositifsJ6Tests, ReductionsCreditsTests ; golden : simulateur-j6-brochure-p246, V66, V66b, Synd
- Nature : ajout

### 2026-11-28 — J6 — Règle : réduction pour frais de scolarité
- Valeur : arrondi(61 × 7EA + 153 × 7EC + 183 × 7EF + 0,5 × (61 × 7EB + 153 × 7ED + 183 × 7EG)) ; réduction (non restituable, limitée à l'impôt) ; Sco : 473,50 → 474 ; nombres de cases limités au nombre d'enfants correspondants (V75, non sourcé)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 199 quater F (LEGIARTI000006303194) ; brochure pratique IR 2026 p. 246-247 ; simulateur officiel, cas Sco, V60c
- Vérifié le : 2026-11-28 (simulateur officiel https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28 ; décision D20 dans docs/decisions.md)
- Test : ImpotSource.Core.Tests/DispositifsJ6Tests ; golden : simulateur-j6-Sco, V60c
- Nature : ajout

### 2026-11-28 — J6 — Règle : crédit d'impôt pour frais de garde des enfants de moins de 6 ans
- Valeur : arrondi(50 % × Σ min(frais de l'enfant ; plafond)) avec 3 500 € par enfant à charge exclusive (7GA à 7GC) et 1 750 € en résidence alternée (7GE à 7GG) ; montants nets des aides ; G-ra : 1 375 ; V63 : 5 250 ; l'âge de l'enfant est déclaratif
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 200 quater B (LEGIARTI000051213135) ; brochure pratique IR 2026 p. 247 ; simulateur officiel, cas G-ra, V63
- Vérifié le : 2026-11-28 (simulateur officiel https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28 ; décision D20 dans docs/decisions.md)
- Test : ImpotSource.Core.Tests/DispositifsJ6Tests ; golden : simulateur-j6-G-ra, V63
- Nature : ajout

### 2026-11-28 — J6 — Règle : crédit d'impôt pour emploi d'un salarié à domicile
- Valeur : plafond : 20 000 € si invalidité (7DG), sinon 12 000 € (15 000 € la première année, 7DQ) + 1 500 € × (enfants à charge exclusive + déclarants nés en 1960 ou avant + 7DL) + 750 € × enfants en résidence alternée, au plus 15 000 € (18 000 € la première année) ; crédit = arrondi(50 % × min(max(0 ; 7DB − 7DR) ; plafond)), aides déduites avant le plafond ; imputé en dernier, restituable ; une année de naissance absente est comptée « moins de 65 ans », à la différence du simulateur (V74)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 199 sexdecies 3 et 4 (LEGIARTI000051212983) ; brochure pratique IR 2026 p. 238-240 ; simulateur officiel, cas V60b, V63, V65, V67, SAD-*
- Vérifié le : 2026-11-28 (simulateur officiel https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28 ; décision D20 dans docs/decisions.md)
- Test : ImpotSource.Core.Tests/DispositifsJ6Tests ; golden : simulateur-j6-SAD-*, V60b, V63, V65, V67
- Nature : ajout

### 2026-11-28 — J6 — Règle : réduction d'impôt pour dons (7UD, 7UQ, 7UF, reports 7XS à 7XY)
- Valeur : base à 75 % = min(7UD ; 1 000) + min(7UQ ; 2 000 − min(7UD ; 1 000)), l'excédent basculant à 66 % (V58) ; base à 66 % = reports + 7UF + excédents, retenue dans la limite de 20 % du revenu imposable ; les dons à 75 % retenus ne sont pas soumis à la limite (D20c : 7 350 ; D20d : 6 975) ; réduction = arrondi(75 % × base 75 + 66 % × base 66 retenue), un seul arrondi par dispositif (V68 non sourcé) ; assiette des 20 % = revenu net imposable (V69 non sourcé) ; report de l'excédent et perte du 7XS : trace seulement (V70 non sourcé) ; non restituable, limitée à l'impôt (V64)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 200-1, 200-1 bis, 200-1 ter ; loi n° 2026-103 art. 28 II ; brochure pratique IR 2026 p. 241-244 ; simulateur officiel, cas V58, V59, V60a, D20b, D20c, D20d, D-report, V64
- Vérifié le : 2026-11-28 (simulateur officiel https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28 ; décision D20 dans docs/decisions.md)
- Test : ImpotSource.Core.Tests/DispositifsJ6Tests, ReductionsCreditsTests ; golden : simulateur-j6-V58, V59, V60a, D20b, D20c, D20d, D-report, V64
- Nature : ajout

### 2026-11-28 — J6 — Dons de droit commun (7UF) : taux de la réduction
- Valeur : 66 %
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 200-1, 1er al. (LEGIARTI000051200406, vigueur 16/02/2025–21/02/2026, https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000051200406) : réduction de 66 % des dons (7UF) ; brochure pratique IR 2026, réductions et crédits d'impôt 2042 RICI p. 237-256 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/13-RICI_2042_237a256.pdf) p. 244
- Vérifié le : 2026-11-28 par verificateur-fiscal (fiche J6) puis simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28)
- Test : ImpotSource.Regles.Tests/ReductionsCreditsParametresTests, ChargementReductionsCreditsInvalideTests ; paramètre `donsTauxDroitCommun` de `src/ImpotSource.Regles/Millesimes/2025/reductions-credits.json`
- Nature : ajout

### 2026-11-28 — J6 — Dons de droit commun : limite en part du revenu imposable
- Valeur : 20 %
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 200-1 (LEGIARTI000051200406) : dons retenus dans la limite de 20 % du revenu imposable ; brochure pratique IR 2026, réductions et crédits d'impôt 2042 RICI p. 237-256 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/13-RICI_2042_237a256.pdf) p. 242 note 1 ; brochure pratique IR 2026, « Calcul de l'impôt » p. 382 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/21-calcul_impot_369a382.pdf)
- Vérifié le : 2026-11-28 par verificateur-fiscal (fiche J6) puis simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28)
- Test : ImpotSource.Regles.Tests/ReductionsCreditsParametresTests, ChargementReductionsCreditsInvalideTests ; paramètre `donsLimiteRevenuImposable` de `src/ImpotSource.Regles/Millesimes/2025/reductions-credits.json`
- Nature : ajout

### 2026-11-28 — J6 — Dons aux organismes d'aide aux personnes en difficulté : taux majoré
- Valeur : 75 %
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 200-1 ter (LEGIARTI000051200406) : taux de 75 % des dons aux organismes d'aide aux personnes en difficulté ; brochure pratique IR 2026, réductions et crédits d'impôt 2042 RICI p. 237-256 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/13-RICI_2042_237a256.pdf) p. 241
- Vérifié le : 2026-11-28 par verificateur-fiscal (fiche J6) puis simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28)
- Test : ImpotSource.Regles.Tests/ReductionsCreditsParametresTests, ChargementReductionsCreditsInvalideTests ; paramètre `donsTauxAidePersonnesDifficulte` de `src/ImpotSource.Regles/Millesimes/2025/reductions-credits.json`
- Nature : ajout

### 2026-11-28 — J6 — Dons 7UD (1er janvier au 13 octobre 2025) : plafond au taux de 75 %
- Valeur : 1 000 €
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 200-1 ter (version LEGIARTI000051200406) : plafond de 1 000 € des dons 7UD (versés du 1er janvier au 13 octobre 2025) ; brochure pratique IR 2026, réductions et crédits d'impôt 2042 RICI p. 237-256 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/13-RICI_2042_237a256.pdf) p. 241 ; brochure pratique IR 2026, « Calcul de l'impôt » p. 382 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/21-calcul_impot_369a382.pdf)
- Vérifié le : 2026-11-28 par verificateur-fiscal (fiche J6) puis simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28)
- Test : ImpotSource.Regles.Tests/ReductionsCreditsParametresTests, ChargementReductionsCreditsInvalideTests ; paramètre `donsPlafondAidePersonnes7UD` de `src/ImpotSource.Regles/Millesimes/2025/reductions-credits.json`
- Nature : ajout

### 2026-11-28 — J6 — Dons 7UQ (14 octobre au 31 décembre 2025) : plafond au taux de 75 % (7UD compris)
- Valeur : 2 000 €
- Millésime : revenus 2025 / imposition 2026
- Référence : loi n° 2026-103 de finances pour 2026, art. 28 II ; CGI art. 200-1 ter (LEGIARTI000053543932) : plafond de 2 000 € des dons 7UD et 7UQ cumulés (7UQ : versés du 14 octobre au 31 décembre 2025) ; brochure pratique IR 2026, réductions et crédits d'impôt 2042 RICI p. 237-256 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/13-RICI_2042_237a256.pdf) p. 241 ; brochure pratique IR 2026, « Calcul de l'impôt » p. 382 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/21-calcul_impot_369a382.pdf) ; simulateur officiel impots.gouv.fr (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28), cas V58
- Vérifié le : 2026-11-28 par verificateur-fiscal (fiche J6) puis simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28)
- Test : ImpotSource.Regles.Tests/ReductionsCreditsParametresTests, ChargementReductionsCreditsInvalideTests ; paramètre `donsPlafondAidePersonnes7UQ` de `src/ImpotSource.Regles/Millesimes/2025/reductions-credits.json`
- Nature : ajout

### 2026-11-28 — J6 — Dons : durée du report de l'excédent
- Valeur : 5 ans
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 200-1 bis : report de l'excédent de dons sur les cinq années suivantes ; brochure pratique IR 2026, réductions et crédits d'impôt 2042 RICI p. 237-256 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/13-RICI_2042_237a256.pdf) p. 244
- Vérifié le : 2026-11-28 par verificateur-fiscal (fiche J6) puis simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28)
- Test : ImpotSource.Regles.Tests/ReductionsCreditsParametresTests, ChargementReductionsCreditsInvalideTests ; paramètre `donsDureeReportAnnees` de `src/ImpotSource.Regles/Millesimes/2025/reductions-credits.json`
- Nature : ajout

### 2026-11-28 — J6 — Salarié à domicile : taux du crédit d'impôt
- Valeur : 50 %
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 199 sexdecies 4 (LEGIARTI000051212983, https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000051212983) : crédit d'impôt de 50 % des dépenses de services à la personne ; brochure pratique IR 2026, réductions et crédits d'impôt 2042 RICI p. 237-256 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/13-RICI_2042_237a256.pdf) p. 238-240
- Vérifié le : 2026-11-28 par verificateur-fiscal (fiche J6) puis simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28)
- Test : ImpotSource.Regles.Tests/ReductionsCreditsParametresTests, ChargementReductionsCreditsInvalideTests ; paramètre `salarieDomicileTaux` de `src/ImpotSource.Regles/Millesimes/2025/reductions-credits.json`
- Nature : ajout

### 2026-11-28 — J6 — Salarié à domicile : plafond de base des dépenses
- Valeur : 12 000 €
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 199 sexdecies 3 : plafond de base de 12 000 € des dépenses ; brochure pratique IR 2026, réductions et crédits d'impôt 2042 RICI p. 237-256 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/13-RICI_2042_237a256.pdf) p. 238-240 ; brochure pratique IR 2026, « Calcul de l'impôt » p. 382 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/21-calcul_impot_369a382.pdf)
- Vérifié le : 2026-11-28 par verificateur-fiscal (fiche J6) puis simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28)
- Test : ImpotSource.Regles.Tests/ReductionsCreditsParametresTests, ChargementReductionsCreditsInvalideTests ; paramètre `salarieDomicilePlafondBase` de `src/ImpotSource.Regles/Millesimes/2025/reductions-credits.json`
- Nature : ajout

### 2026-11-28 — J6 — Salarié à domicile : majoration par enfant à charge, membre du foyer de plus de 65 ans ou ascendant APA (7DL)
- Valeur : 1 500 €
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 199 sexdecies 3 : majoration de 1 500 € par enfant à charge, membre du foyer de plus de 65 ans ou ascendant bénéficiaire de l'APA (7DL) ; brochure pratique IR 2026, réductions et crédits d'impôt 2042 RICI p. 237-256 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/13-RICI_2042_237a256.pdf) p. 238-240 ; brochure pratique IR 2026, « Calcul de l'impôt » p. 382 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/21-calcul_impot_369a382.pdf)
- Vérifié le : 2026-11-28 par verificateur-fiscal (fiche J6) puis simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28)
- Test : ImpotSource.Regles.Tests/ReductionsCreditsParametresTests, ChargementReductionsCreditsInvalideTests ; paramètre `salarieDomicileMajorationParPersonne` de `src/ImpotSource.Regles/Millesimes/2025/reductions-credits.json`
- Nature : ajout

### 2026-11-28 — J6 — Salarié à domicile : majoration par enfant en résidence alternée
- Valeur : 750 €
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 199 sexdecies 3 : majoration de 750 € par enfant en résidence alternée ; brochure pratique IR 2026, réductions et crédits d'impôt 2042 RICI p. 237-256 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/13-RICI_2042_237a256.pdf) p. 238-240 ; brochure pratique IR 2026, « Calcul de l'impôt » p. 382 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/21-calcul_impot_369a382.pdf)
- Vérifié le : 2026-11-28 par verificateur-fiscal (fiche J6) puis simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28)
- Test : ImpotSource.Regles.Tests/ReductionsCreditsParametresTests, ChargementReductionsCreditsInvalideTests ; paramètre `salarieDomicileMajorationResidenceAlternee` de `src/ImpotSource.Regles/Millesimes/2025/reductions-credits.json`
- Nature : ajout

### 2026-11-28 — J6 — Salarié à domicile : plafond majoré maximal
- Valeur : 15 000 €
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 199 sexdecies 3 : plafond majoré au plus de 15 000 € ; brochure pratique IR 2026, réductions et crédits d'impôt 2042 RICI p. 237-256 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/13-RICI_2042_237a256.pdf) p. 238-240 ; brochure pratique IR 2026, « Calcul de l'impôt » p. 382 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/21-calcul_impot_369a382.pdf)
- Vérifié le : 2026-11-28 par verificateur-fiscal (fiche J6) puis simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28)
- Test : ImpotSource.Regles.Tests/ReductionsCreditsParametresTests, ChargementReductionsCreditsInvalideTests ; paramètre `salarieDomicilePlafondMajoreMaximal` de `src/ImpotSource.Regles/Millesimes/2025/reductions-credits.json`
- Nature : ajout

### 2026-11-28 — J6 — Salarié à domicile : plafond de la première année d'emploi (7DQ)
- Valeur : 15 000 €
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 199 sexdecies 3 : plafond de 15 000 € la première année d'emploi direct d'un salarié à domicile (7DQ) ; brochure pratique IR 2026, réductions et crédits d'impôt 2042 RICI p. 237-256 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/13-RICI_2042_237a256.pdf) p. 238-240 ; brochure pratique IR 2026, « Calcul de l'impôt » p. 382 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/21-calcul_impot_369a382.pdf)
- Vérifié le : 2026-11-28 par verificateur-fiscal (fiche J6) puis simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28)
- Test : ImpotSource.Regles.Tests/ReductionsCreditsParametresTests, ChargementReductionsCreditsInvalideTests ; paramètre `salarieDomicilePlafondPremiereAnnee` de `src/ImpotSource.Regles/Millesimes/2025/reductions-credits.json`
- Nature : ajout

### 2026-11-28 — J6 — Salarié à domicile : plafond majoré maximal de la première année
- Valeur : 18 000 €
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 199 sexdecies 3 : plafond majoré au plus de 18 000 € la première année (7DQ) ; brochure pratique IR 2026, réductions et crédits d'impôt 2042 RICI p. 237-256 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/13-RICI_2042_237a256.pdf) p. 238-240 ; brochure pratique IR 2026, « Calcul de l'impôt » p. 382 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/21-calcul_impot_369a382.pdf)
- Vérifié le : 2026-11-28 par verificateur-fiscal (fiche J6) puis simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28)
- Test : ImpotSource.Regles.Tests/ReductionsCreditsParametresTests, ChargementReductionsCreditsInvalideTests ; paramètre `salarieDomicilePlafondMajoreMaximalPremiereAnnee` de `src/ImpotSource.Regles/Millesimes/2025/reductions-credits.json`
- Nature : ajout

### 2026-11-28 — J6 — Salarié à domicile : plafond en cas d'invalidité (7DG), sans majoration
- Valeur : 20 000 €
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 199 sexdecies 3 : plafond de 20 000 € pour un contribuable invalide ou un enfant invalide à charge (7DG), sans majoration ; brochure pratique IR 2026, réductions et crédits d'impôt 2042 RICI p. 237-256 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/13-RICI_2042_237a256.pdf) p. 238-240 ; brochure pratique IR 2026, « Calcul de l'impôt » p. 382 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/21-calcul_impot_369a382.pdf)
- Vérifié le : 2026-11-28 par verificateur-fiscal (fiche J6) puis simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28)
- Test : ImpotSource.Regles.Tests/ReductionsCreditsParametresTests, ChargementReductionsCreditsInvalideTests ; paramètre `salarieDomicilePlafondInvalidite` de `src/ImpotSource.Regles/Millesimes/2025/reductions-credits.json`
- Nature : ajout

### 2026-11-28 — J6 — Salarié à domicile : âge de la majoration (65 ans au 31 décembre ; simulateur : né en 1960 ou avant pour les revenus 2025)
- Valeur : 65 ans
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 199 sexdecies 3 : majoration pour un membre du foyer de plus de 65 ans au 31 décembre de l'année des revenus (le simulateur compte les personnes nées en 1960 ou avant pour les revenus 2025, cas SAD-age-1960 et SAD-age-1961) ; brochure pratique IR 2026, réductions et crédits d'impôt 2042 RICI p. 237-256 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/13-RICI_2042_237a256.pdf) p. 238-240 ; simulateur officiel impots.gouv.fr (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28)
- Vérifié le : 2026-11-28 par verificateur-fiscal (fiche J6) puis simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28)
- Test : ImpotSource.Regles.Tests/ReductionsCreditsParametresTests, ChargementReductionsCreditsInvalideTests ; paramètre `salarieDomicileAgeMajoration` de `src/ImpotSource.Regles/Millesimes/2025/reductions-credits.json`
- Nature : ajout

### 2026-11-28 — J6 — Garde des enfants de moins de 6 ans : taux du crédit d'impôt
- Valeur : 50 %
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 200 quater B (LEGIARTI000051213135, en vigueur depuis le 16/02/2025, https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000051213135) : crédit d'impôt de 50 % des frais de garde des enfants de moins de 6 ans ; brochure pratique IR 2026, réductions et crédits d'impôt 2042 RICI p. 237-256 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/13-RICI_2042_237a256.pdf) p. 247
- Vérifié le : 2026-11-28 par verificateur-fiscal (fiche J6) puis simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28)
- Test : ImpotSource.Regles.Tests/ReductionsCreditsParametresTests, ChargementReductionsCreditsInvalideTests ; paramètre `gardeTaux` de `src/ImpotSource.Regles/Millesimes/2025/reductions-credits.json`
- Nature : ajout

### 2026-11-28 — J6 — Garde des enfants : plafond par enfant à charge exclusive
- Valeur : 3 500 €
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 200 quater B (LEGIARTI000051213135) : plafond de 3 500 € par enfant à charge exclusive ; brochure pratique IR 2026, réductions et crédits d'impôt 2042 RICI p. 237-256 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/13-RICI_2042_237a256.pdf) p. 247
- Vérifié le : 2026-11-28 par verificateur-fiscal (fiche J6) puis simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28)
- Test : ImpotSource.Regles.Tests/ReductionsCreditsParametresTests, ChargementReductionsCreditsInvalideTests ; paramètre `gardePlafondEnfant` de `src/ImpotSource.Regles/Millesimes/2025/reductions-credits.json`
- Nature : ajout

### 2026-11-28 — J6 — Garde des enfants : plafond par enfant en résidence alternée
- Valeur : 1 750 €
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 200 quater B (LEGIARTI000051213135) : plafond de 1 750 € par enfant en résidence alternée (moitié) ; brochure pratique IR 2026, réductions et crédits d'impôt 2042 RICI p. 237-256 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/13-RICI_2042_237a256.pdf) p. 247 ; simulateur officiel impots.gouv.fr (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28), cas G-ra
- Vérifié le : 2026-11-28 par verificateur-fiscal (fiche J6) puis simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28)
- Test : ImpotSource.Regles.Tests/ReductionsCreditsParametresTests, ChargementReductionsCreditsInvalideTests ; paramètre `gardePlafondEnfantResidenceAlternee` de `src/ImpotSource.Regles/Millesimes/2025/reductions-credits.json`
- Nature : ajout

### 2026-11-28 — J6 — Frais de scolarité : réduction par enfant au collège
- Valeur : 61 €
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 199 quater F (LEGIARTI000006303194, en vigueur depuis le 01/01/2003, identifiant à recontrôler) : réduction de 61 € par enfant à charge au collège ; brochure pratique IR 2026, réductions et crédits d'impôt 2042 RICI p. 237-256 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/13-RICI_2042_237a256.pdf) p. 246-247
- Vérifié le : 2026-11-28 par verificateur-fiscal (fiche J6) puis simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28)
- Test : ImpotSource.Regles.Tests/ReductionsCreditsParametresTests, ChargementReductionsCreditsInvalideTests ; paramètre `scolariteCollege` de `src/ImpotSource.Regles/Millesimes/2025/reductions-credits.json`
- Nature : ajout

### 2026-11-28 — J6 — Frais de scolarité : réduction par enfant au lycée
- Valeur : 153 €
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 199 quater F (LEGIARTI000006303194, identifiant à recontrôler) : réduction de 153 € par enfant à charge au lycée ; brochure pratique IR 2026, réductions et crédits d'impôt 2042 RICI p. 237-256 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/13-RICI_2042_237a256.pdf) p. 246-247
- Vérifié le : 2026-11-28 par verificateur-fiscal (fiche J6) puis simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28)
- Test : ImpotSource.Regles.Tests/ReductionsCreditsParametresTests, ChargementReductionsCreditsInvalideTests ; paramètre `scolariteLycee` de `src/ImpotSource.Regles/Millesimes/2025/reductions-credits.json`
- Nature : ajout

### 2026-11-28 — J6 — Frais de scolarité : réduction par enfant dans l'enseignement supérieur
- Valeur : 183 €
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 199 quater F (LEGIARTI000006303194, identifiant à recontrôler) : réduction de 183 € par enfant à charge dans l'enseignement supérieur ; brochure pratique IR 2026, réductions et crédits d'impôt 2042 RICI p. 237-256 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/13-RICI_2042_237a256.pdf) p. 246-247
- Vérifié le : 2026-11-28 par verificateur-fiscal (fiche J6) puis simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28)
- Test : ImpotSource.Regles.Tests/ReductionsCreditsParametresTests, ChargementReductionsCreditsInvalideTests ; paramètre `scolariteSuperieur` de `src/ImpotSource.Regles/Millesimes/2025/reductions-credits.json`
- Nature : ajout

### 2026-11-28 — J6 — Frais de scolarité : coefficient de la résidence alternée
- Valeur : 0,5
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 199 quater F (LEGIARTI000006303194, identifiant à recontrôler) : réduction réduite de moitié en résidence alternée ; brochure pratique IR 2026, réductions et crédits d'impôt 2042 RICI p. 237-256 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/13-RICI_2042_237a256.pdf) p. 246-247 ; simulateur officiel impots.gouv.fr (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28), cas Sco (473,50 arrondi à 474)
- Vérifié le : 2026-11-28 par verificateur-fiscal (fiche J6) puis simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28)
- Test : ImpotSource.Regles.Tests/ReductionsCreditsParametresTests, ChargementReductionsCreditsInvalideTests ; paramètre `scolariteCoefficientResidenceAlternee` de `src/ImpotSource.Regles/Millesimes/2025/reductions-credits.json`
- Nature : ajout

### 2026-11-28 — J6 — Cotisations syndicales : taux du crédit d'impôt
- Valeur : 66 %
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 199 quater C (LEGIARTI000030949107, en vigueur depuis le 30/07/2015, https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000030949107) : crédit d'impôt de 66 % des cotisations syndicales ; brochure pratique IR 2026, réductions et crédits d'impôt 2042 RICI p. 237-256 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/13-RICI_2042_237a256.pdf) p. 246 ; brochure pratique IR 2026, « Calcul de l'impôt » p. 382 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/21-calcul_impot_369a382.pdf)
- Vérifié le : 2026-11-28 par verificateur-fiscal (fiche J6) puis simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28)
- Test : ImpotSource.Regles.Tests/ReductionsCreditsParametresTests, ChargementReductionsCreditsInvalideTests ; paramètre `syndicatsTaux` de `src/ImpotSource.Regles/Millesimes/2025/reductions-credits.json`
- Nature : ajout

### 2026-11-28 — J6 — Cotisations syndicales : limite en part des salaires et pensions de l'adhérent
- Valeur : 1 %
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 199 quater C (LEGIARTI000030949107) : cotisations retenues dans la limite de 1 % des salaires et pensions de l'adhérent (avant déduction de 10 %) ; brochure pratique IR 2026, réductions et crédits d'impôt 2042 RICI p. 237-256 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/13-RICI_2042_237a256.pdf) p. 246 ; brochure pratique IR 2026, « Calcul de l'impôt » p. 382 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/21-calcul_impot_369a382.pdf)
- Vérifié le : 2026-11-28 par verificateur-fiscal (fiche J6) puis simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28)
- Test : ImpotSource.Regles.Tests/ReductionsCreditsParametresTests, ChargementReductionsCreditsInvalideTests ; paramètre `syndicatsLimiteSalairesPensions` de `src/ImpotSource.Regles/Millesimes/2025/reductions-credits.json`
- Nature : ajout

### 2026-11-28 — J6 — Plafonnement global des avantages fiscaux
- Valeur : 10 000 €
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 200-0 A (LEGIARTI000051213369, vigueur 16/02/2025–21/02/2026, https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000051213369) : plafonnement global des avantages fiscaux à 10 000 € ; brochure pratique IR 2026, plafonnement p. 319-320 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/plafonnement.pdf) ; simulateur officiel impots.gouv.fr (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28), cas V63
- Vérifié le : 2026-11-28 par verificateur-fiscal (fiche J6) puis simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28)
- Test : ImpotSource.Regles.Tests/ReductionsCreditsParametresTests, ChargementReductionsCreditsInvalideTests ; paramètre `plafonnementGlobal` de `src/ImpotSource.Regles/Millesimes/2025/reductions-credits.json`
- Nature : ajout

### 2026-11-28 — J6 — Seuil de mise en recouvrement de l'impôt
- Valeur : 61 €
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 1657, 1 bis (LEGIARTI000051219510, https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000051219510) : impôt inférieur à 61 € non mis en recouvrement ; simulateur officiel impots.gouv.fr (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28), cas V61b, S61b à S61f ; le seuil de restitution de 8 € (art. 1965 L) n'est pas appliqué par le simulateur (cas V61c)
- Vérifié le : 2026-11-28 par verificateur-fiscal (fiche J6) puis simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28)
- Test : ImpotSource.Regles.Tests/ReductionsCreditsParametresTests, ChargementReductionsCreditsInvalideTests ; paramètre `seuilMiseEnRecouvrement` de `src/ImpotSource.Regles/Millesimes/2025/reductions-credits.json`
- Nature : ajout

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

### 2026-11-28 — J9 — Exposition de grandeurs du moteur pour l'optimiseur (aucune règle ni aucun paramètre modifié)
- Valeur : `VersementsPer.PlafondDisponible` (plafond de l'année + reliquats N-1 à N-3, implémentation unique, reprise par `EpargneRetraite` : résultats inchangés) ;
  `ResultatRegularisation.PrelevementsSociauxDus` (prélèvements sociaux après le seuil de 61 € de D22, déjà calculés) ; aucun résultat existant modifié, aucun golden modifié
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 163 quatervicies (plafond disponible) ; D22 et D23 (seuil des prélèvements sociaux) ; D24 (l'optimiseur lit ces grandeurs, il ne les recalcule pas)
- Vérifié le : sans objet (refactor sans règle nouvelle)
- Test : ImpotSource.Core.Tests/EpargneRetraiteTests (Plafond_disponible_*) ; ImpotSource.Core.Tests/RegularisationPasTests (Prelevements_sociaux_dus_apres_le_seuil_de_61_euros_J9)
- Nature : modification (exposition seule)

### 2026-11-29 — J10 (étape 0) — libellé et référence de trace du seuil de 61 € des prélèvements sociaux
- Valeur : 61 € (inchangée) ; aucun montant ni comportement modifié, aucun golden modifié
- Millésime : revenus 2025 / imposition 2026
- Référence : CSS art. L136-6 III, 4e alinéa ; ordonnance n° 96-50 art. 15 II ; E1, E3, E6 : simulateur officiel seul ; docs/decisions.md D25
- Vérifié le : 2026-11-28 par verificateur-fiscal (D25)
- Test : ImpotSource.Core.Tests/RegularisationPasTests.Prelevements_sociaux_sous_le_seuil_affiches_mais_non_dus_acomptes_imputes_D6
- Nature : correction de libellé et de référence de trace, sans changement de règle

### 2026-11-29 — Correctif de J13 (D34, version 0.13.1) — empreinte anonymisée d'un PDF de déclaration (aucune règle fiscale)
- Valeur : aucune règle fiscale ajoutée ni modifiée ; aucun paramètre, aucun résultat de calcul, aucun golden modifié ; fonction d'aide au diagnostic de l'import (D32) : empreinte du texte d'un PDF, chiffres remplacés par 9 et mots hors liste blanche par X
- Millésime : sans objet
- Référence : docs/decisions.md D34 (liste blanche, mise en page, version 0.13.1) ; D32 (import du PDF) ; D31 (règle d'emplacement de l'enregistrement, étendue à l'extension .txt de l'empreinte)
- Vérifié le : sans objet (aucune règle fiscale)
- Test : ImpotSource.Presentation.Tests/Import/Empreinte/* (anonymisation, propriété à graine fixe, extraction avec positions, format, PDF fictif empreinte-foyer-fictif.pdf, orchestration) ; ImpotSource.Presentation.Tests/Enregistrement/StockageLocalEmpreinteTests ; ImpotSource.Architecture.Tests/EncodageTests, EmpreinteAppTests
- Nature : ajout (aucune règle fiscale)

### 2026-11-29 — Correctif de J13 (D35, version 0.13.2) — lecteur du PDF « Déclaration en ligne » réécrit d'après sa structure réelle (aucune règle fiscale)
- Valeur : aucune règle fiscale ajoutée ni modifiée ; aucun paramètre, aucun résultat de calcul, aucun golden modifié ; l'import (D32) lit le récapitulatif (pages 3 et suivantes) et la page 2 par coordonnées ; années de naissance non importées (signalées)
- Millésime : sans objet
- Référence : docs/decisions.md D35 (lecteur, structure réelle, version 0.13.2) ; D32 (import du PDF) ; D34 (empreinte, inchangée) ; docs/import-declaration-pdf.md, section « Structure réelle (D35) »
- Vérifié le : sans objet (aucune règle fiscale)
- Test : ImpotSource.Presentation.Tests/Import/AnalyseDeclarationTests, PdfFictifsTests (fixtures principale, sans enfant, situation ambiguë, millésime précédent ; aller-retour des golden J8), ExtracteurPdfTests ; ImpotSource.Architecture.Tests/EncodageTests (BOM des scripts PowerShell)
- Nature : correction d'un format de lecture (aucune règle fiscale)

### 2026-11-29 — Correctif de J13 (D36, version 0.13.3) — marque de case de la page 2, empreinte format 2, situation non lue « à saisir » (aucune règle fiscale)
- Valeur : aucune règle fiscale ajoutée ni modifiée ; aucun paramètre, aucun résultat de calcul, aucun golden modifié ; l'import reconnaît une marque de case quelconque (un caractère isolé, police de pictogrammes comprise) ; l'empreinte (format 2) décrit les symboles isolés (`{U+XXXX}`, `{police=Nom}`) ; une situation non lue vide le champ et le marque « À saisir »
- Millésime : sans objet
- Référence : docs/decisions.md D36 (marque de case, empreinte format 2, situation non lue, version 0.13.3) ; D35 (lecteur) ; D34 (empreinte) ; docs/import-declaration-pdf.md, section « Marque de case… (D36, 0.13.3) »
- Vérifié le : sans objet (aucune règle fiscale)
- Test : ImpotSource.Presentation.Tests/Import/AnalyseDeclarationTests (marques), PdfFictifsTests (fixtures de marques, cadre C hors ordre, texte et police extraits), Empreinte/FormatEmpreinteTests et GenerateurEmpreinteTests (format 2), ImportDeclarationDocumentTests (situation « À saisir »)
- Nature : correction d'un format de lecture et de l'empreinte (aucune règle fiscale)

### 2026-11-29 — Correctif de J13 (D37, version 0.13.4) — appariement de la page 2 par la position de la lettre, conduite en points espacés, police de saisie, empreinte format 3 (aucune règle fiscale)
- Valeur : aucune règle fiscale ajoutée ni modifiée ; aucun paramètre, aucun résultat de calcul, aucun golden modifié ; l'import reconnaît les points de conduite espacés, rattache une marque ou un entier à la lettre la plus proche (ligne puis abscisse, égalités = ambigu) et utilise la police de saisie comme indice ; l'empreinte (format 3) ajoute la position du glyphe des lettres de case et des symboles isolés (pages 1 et 2)
- Millésime : sans objet
- Référence : docs/decisions.md D37 (appariement, police de saisie, empreinte format 3, version 0.13.4) ; D36 (marque de case) ; D35 (lecteur) ; D34 (empreinte) ; docs/import-declaration-pdf.md, section « Appariement par la position de la lettre (D37, 0.13.4) »
- Vérifié le : sans objet (aucune règle fiscale)
- Test : ImpotSource.Presentation.Tests/Import/AnalyseDeclarationTests (capture du PDF réel, appariement D37, police de saisie), PdfFictifsTests (fixture `declaration-2025-pdf-reel.pdf`), Empreinte/FormatEmpreinteTests, ExtractionPositionsTests et GenerateurEmpreinteTests (format 3)
- Nature : correction d'un format de lecture et de l'empreinte (aucune règle fiscale)

### 2026-11-29 — Correctif de J13 (D38, version 0.13.5) — colonnes, distance pondérée, police du cerfa par famille (aucune règle fiscale)
- Valeur : aucune règle fiscale ajoutée ni modifiée ; aucun paramètre, aucun résultat de calcul, aucun golden modifié ; l'import de la page 2 distingue deux colonnes (x = 300), apparie une marque ou un entier à la lettre de sa colonne de plus petite distance pondérée Δx + 4·Δy (fenêtre Δy ≤ 4, Δx ≤ 60) et ne traite plus la famille de police du cerfa (« DaxPro-… ») comme une saisie
- Millésime : sans objet
- Référence : docs/decisions.md D38 (colonnes, distance pondérée, famille de police, version 0.13.5) ; D37 (appariement) ; D36 (marque de case) ; docs/import-declaration-pdf.md, section « Colonnes, distance pondérée, famille de police (D38, 0.13.5) »
- Vérifié le : sans objet (aucune règle fiscale)
- Test : ImpotSource.Presentation.Tests/Import/AnalyseDeclarationTests (captures `Capture_pdf_reel_0134_*`, variantes `D38_*`), PdfFictifsTests (fixtures régénérées)
- Nature : correction d'un format de lecture (aucune règle fiscale)

### 2026-11-29 — Correctif de J13 (D39, version 0.13.6) — années de naissance lues par position, dernières cases de la page 2 (aucune règle fiscale)
- Valeur : aucune règle fiscale ajoutée ni modifiée ; aucun paramètre, aucun résultat de calcul, aucun golden modifié ; l'import lit 0DA et 0DB (année seule) par position sur la page 1, contrôle et signale les années de naissance des enfants (page 2, jamais importées : aucun champ), et la limite du cadre C ne s'applique plus qu'à la colonne de droite
- Millésime : sans objet
- Référence : docs/decisions.md D39 (années de naissance, dernières cases, version 0.13.6) ; D38 (colonnes) ; D35 (lecteur) ; docs/import-declaration-pdf.md, section « Années de naissance et dernières cases (D39, 0.13.6) »
- Vérifié le : sans objet (aucune règle fiscale)
- Test : ImpotSource.Presentation.Tests/Import/AnalyseNaissancesTests, AnalyseDeclarationTests, PdfFictifsTests (fixture `declaration-2025-pdf-reel.pdf` étendue, fixtures à cadre C régénérées)
- Nature : correction d'un format de lecture (aucune règle fiscale)

### 2026-11-29 — J14 (D40, version 0.14.0) — navigation en modules (aucun changement fiscal)
- Valeur : aucune règle fiscale ajoutée ni modifiée ; aucun paramètre, aucun résultat de calcul, aucun golden modifié ; coquille à modules (IR disponible, LMNP et taxe foncière « à venir »), contenu du fichier du foyer inchangé (contenu 1, octet pour octet)
- Millésime : sans objet
- Référence : docs/decisions.md D40 (navigation en modules) ; SPEC § 2 « Modules », § 5 « Navigation en modules »
- Vérifié le : sans objet (aucune règle fiscale)
- Test : ImpotSource.Presentation.Tests/Modules/CoquilleTests (golden J8 enregistrés puis rouverts via la coquille), ImpotSource.Architecture.Tests/ModulesTests et ModulesAppTests
- Nature : interface (aucune règle fiscale)

### 2026-11-29 — J15 (partie 1) — Paramètre seuilMicroBic (lmnp.json)
- Valeur : 77 700 € (recettes d'une personne ; alerte seulement)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 50-0, 1, 2° (LEGIARTI000051219252 ; loi n° 2024-1039 art. 7) ; docs/decisions.md D42 R2
- Vérifié le : 2026-11-29 — URL officielle : https://www.legifrance.gouv.fr/ (textes cités) ; simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-29)
- Test : ImpotSource.Regles.Tests/LmnpParametresTests.Valeurs_et_sources_2025 ; ImpotSource.Core.Tests/LocationMeubleeTests.Alerte_du_seuil_micro_par_personne_sans_effet_de_calcul ; golden simulateur-j15-L04
- Nature : ajout (millésime non publié ; D42)

### 2026-11-29 — J15 (partie 1) — Paramètre seuilMicroTourismeNonClasse (lmnp.json)
- Valeur : 15 000 € (5NH + 5NK d'une personne ; alerte seulement)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 50-0, 1, 1° bis (LEGIARTI000051219252 ; loi n° 2024-1039 art. 7) ; docs/decisions.md D42 R2
- Vérifié le : 2026-11-29 — URL officielle : https://www.legifrance.gouv.fr/ (textes cités) ; simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-29)
- Test : ImpotSource.Regles.Tests/LmnpParametresTests.Valeurs_et_sources_2025 ; ImpotSource.Core.Tests/LocationMeubleeTests.Alerte_du_seuil_de_15000_des_meubles_de_tourisme_non_classes ; golden simulateur-j15-L04
- Nature : ajout (millésime non publié ; D42)

### 2026-11-29 — J15 (partie 1) — Paramètres tauxAbattementMicroBic50 et tauxAbattementMicroBic30 (lmnp.json)
- Valeur : abattements de 50 % (tourisme classé, chambres d'hôtes, longue durée : 5xG, 5xI, 5xJ, 5xL) et de 30 % (tourisme non classé : 5xH, 5xK)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 50-0, 1, 6e alinéa (LEGIARTI000051219252) ; loi n° 2024-1039 du 2024-11-19 art. 7 ; docs/decisions.md D42 R1
- Vérifié le : 2026-11-29 — URL officielle : https://www.legifrance.gouv.fr/ (textes cités) ; simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-29)
- Test : ImpotSource.Regles.Tests/LmnpParametresTests.Valeurs_et_sources_2025 ; ImpotSource.Core.Tests/LocationMeubleeTests.Micro_arrondi_de_l_abattement_a_l_euro_le_plus_proche_0_5_vers_le_haut ; golden simulateur-j15-L01, L02
- Nature : ajout (millésime non publié ; D42)

### 2026-11-29 — J15 (partie 1) — Paramètre minimumAbattementMicroBic (lmnp.json)
- Valeur : 305 € par personne et par groupe de taux (50 % : G, I, J, L ; 30 % : H, K), non apprécié par ligne ni par foyer
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 50-0, 1 (LEGIARTI000051219252) ; docs/decisions.md D42 R1
- Vérifié le : 2026-11-29 — URL officielle : https://www.legifrance.gouv.fr/ (textes cités) ; simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-29)
- Test : ImpotSource.Regles.Tests/LmnpParametresTests.Valeurs_et_sources_2025 ; ImpotSource.Core.Tests/LocationMeubleeTests.Micro_abattement_minimal_de_305_aux_bornes, Micro_le_minimum_est_apprecie_par_groupe_de_taux_et_non_par_ligne ; golden simulateur-j15-L03, L20, L21, L23, L24
- Nature : ajout (millésime non publié ; D42)

### 2026-11-29 — J15 (partie 1) — Paramètre seuilLmp (lmnp.json)
- Valeur : 23 000 € (recettes du foyer ; alerte seulement, comparaison aux revenus d'activité nets catégoriels : V98)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 155 IV 2 (LEGIARTI000041468265) ; docs/decisions.md D42 R7 ; docs/fiscal/a-verifier-simulateur.md V98
- Vérifié le : 2026-11-29 — URL officielle : https://www.legifrance.gouv.fr/ (textes cités) ; simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-29)
- Test : ImpotSource.Regles.Tests/LmnpParametresTests.Valeurs_et_sources_2025 ; ImpotSource.Core.Tests/LocationMeubleeTests.Alerte_LMP_* ; golden simulateur-j15-L14 (aucun effet de calcul)
- Nature : ajout (millésime non publié ; D42)

### 2026-11-29 — J15 (partie 1) — Paramètre dureeReportDeficits (lmnp.json)
- Valeur : 10 ans (déficits 5GA, année 2015, à 5GJ, année 2024 ; solde de 5GA perdu après 2025)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 156 I 1° ter (LEGIARTI000051765216) ; docs/decisions.md D42 R3 et R5 ; V97
- Vérifié le : 2026-11-29 — URL officielle : https://www.legifrance.gouv.fr/ (textes cités) ; simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-29)
- Test : ImpotSource.Regles.Tests/LmnpParametresTests.Valeurs_et_sources_2025 ; ImpotSource.Core.Tests/LocationMeubleeTests.Le_solde_de_5GA_non_impute_est_perdu_apres_dix_ans_V97
- Nature : ajout (millésime non publié ; D42)

### 2026-11-29 — J15 (partie 1) — Prélèvements sociaux sur les BIC de location meublée : taux réutilisés (aucun nouveau paramètre)
- Valeur : 18,6 % (CSG 10,6 % + CRDS 0,5 % + solidarité 7,5 %), paramètres de prelevements-sociaux.json inchangés ; le foncier reste à 17,2 %
- Millésime : revenus 2025 / imposition 2026
- Référence : CSS art. L136-6 I f et L136-8 I 2° ; LFSS 2026 (loi n° 2025-1403) art. 12 I 2° a et II ; ordonnance n° 96-50 art. 19 I ; docs/decisions.md D18 A5, D42
- Vérifié le : 2026-11-29 — URL officielle : https://www.legifrance.gouv.fr/ (textes cités) ; simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-29)
- Test : ImpotSource.Regles.Tests/LmnpParametresTests.Taux_de_prelevements_sociaux_reutilises_18_6_pour_cent ; golden simulateur-j15-L16 (cumul foncier, RCM, BIC)
- Nature : ajout de règle sans nouveau paramètre

### 2026-11-29 — J15 (partie 1) — Règle R1 — micro-BIC par personne et par groupe de taux
- Valeur : R = recettes du groupe ; abattement = max(arrondi(taux × R), min(305, R)) ; net = R − abattement ; part soumise aux PS = arrondi(net × recettes G, H, I / R) ; arrondis à l'euro, 0,50 vers le haut (MidpointRounding.AwayFromZero)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 50-0, 1 ; docs/decisions.md D42 R1 ; part PS au prorata : non sourcée hors simulateur (L22, L24)
- Vérifié le : 2026-11-29 — URL officielle : https://www.legifrance.gouv.fr/ (textes cités) ; simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-29)
- Test : ImpotSource.Core.Tests/LocationMeubleeTests ; GoldenCampagneJ15Tests ; golden simulateur-j15-L01 à L05, L13, L20 à L24
- Nature : ajout (millésime non publié ; D42)

### 2026-11-29 — J15 (partie 1) — Règle R3 — résultat LMNP du foyer et déficits
- Valeur : S = Σ personnes (5NA − 5NY + part micro PS) ; C = Σ (5NM − 5WE + part micro hors PS) ; R = S + C compensé au niveau du foyer ; R ≤ 0 : résultat 0, déficit −R reportable, 5GA à 5GJ non utilisés ; sinon imputation min(Σ 5G, R) ; le résultat entre au revenu brut global et au RFR, un déficit ne s'impute jamais sur le revenu global
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 156 I 1° ter (LEGIARTI000051765216) ; docs/decisions.md D42 R3
- Vérifié le : 2026-11-29 — URL officielle : https://www.legifrance.gouv.fr/ (textes cités) ; simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-29)
- Test : ImpotSource.Core.Tests/LocationMeubleeTests ; GoldenCampagneJ15Tests ; golden simulateur-j15-L06 à L12, L17, L18
- Nature : ajout (millésime non publié ; D42)

### 2026-11-29 — J15 (partie 1) — Règle R4 — assiette des prélèvements sociaux des BIC
- Valeur : 0 si S ≤ 0 ou R ≤ 0 ; sinon arrondi(S × résultat / R), ajoutée aux bases à 18,6 % des revenus du patrimoine (CSG-CRDS 11,10 % et solidarité 7,5 %) ; foncier inchangé à 17,2 %
- Millésime : revenus 2025 / imposition 2026
- Référence : CSS art. L136-6 I et I f ; docs/decisions.md D18 A5, D42 R4 (prorata non sourcé hors simulateur)
- Vérifié le : 2026-11-29 — URL officielle : https://www.legifrance.gouv.fr/ (textes cités) ; simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-29)
- Test : ImpotSource.Core.Tests/LocationMeubleeTests ; GoldenCampagneJ15Tests ; golden simulateur-j15-L06, L07, L10 à L12, L16, L17
- Nature : ajout (millésime non publié ; D42)

### 2026-11-29 — J15 (partie 1) — Règle R5 — reports restants par année d'origine
- Valeur : imputation du plus ancien (5GA) au plus récent (5GJ) ; solde de 5GA perdu après 2025 ; déficit de l'année ajouté aux reports ; affichage seulement (non calculé par le simulateur)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 156 I 1° ter ; docs/decisions.md D42 R5 ; ordre d'imputation non fixé par le texte : docs/fiscal/a-verifier-simulateur.md V97
- Vérifié le : 2026-11-29 — URL officielle : https://www.legifrance.gouv.fr/ (textes cités) ; simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-29)
- Test : ImpotSource.Core.Tests/LocationMeubleeTests ; GoldenCampagneJ15Tests.Reports_imputes_du_plus_ancien_au_plus_recent_V97, Le_solde_de_5GA_non_impute_est_perdu_apres_dix_ans_V97, Le_deficit_de_l_annee_s_ajoute_aux_reports_restants
- Nature : ajout (millésime non publié ; D42)

### 2026-11-29 — J15 (partie 1) — Règle R6 — refus de 5EY, 5FY, 5GY
- Valeur : saisie refusée (ArgumentException) avec le message « Locations meublées ouvrant droit à crédit d'impôt égal à l'impôt français : contactez votre service des impôts des particuliers »
- Millésime : revenus 2025 / imposition 2026
- Référence : docs/decisions.md D42 R6 ; simulateur officiel, cas L15
- Vérifié le : 2026-11-29 — URL officielle : https://www.legifrance.gouv.fr/ (textes cités) ; simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-29)
- Test : ImpotSource.Core.Tests/LocationMeubleeTests ; GoldenCampagneJ15Tests.Source_etrangere_5EY_5FY_5GY_refusee_avec_le_message_du_simulateur ; golden simulateur-j15-L15 (refus)
- Nature : ajout (millésime non publié ; D42)

### 2026-11-29 — J15 (partie 1) — Règle R7 — alertes seuils micro par personne et LMP (sans effet de calcul)
- Valeur : alertes : recettes micro d'une personne > 77 700 € ; 5NH + 5NK > 15 000 € ; LMP si recettes du foyer (micro, plus bénéfices 5NA et 5NM du réel) > 23 000 € et > revenus d'activité nets catégoriels (traitements, salaires, pensions) ; aucun effet sur l'impôt
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 50-0, 1 et 155 IV 2 ; docs/decisions.md D42 R2 et R7 ; lecture nette et pensions incluses non sourcées : V98
- Vérifié le : 2026-11-29 — URL officielle : https://www.legifrance.gouv.fr/ (textes cités) ; simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-29)
- Test : ImpotSource.Core.Tests/LocationMeubleeTests ; GoldenCampagneJ15Tests.Alerte_* ; golden simulateur-j15-L04, L14
- Nature : ajout (millésime non publié ; D42)

### 2026-11-29 — J15 (partie 1) — Règle R8 — prélèvement à la source (taux de foyer et taux individualisés)
- Valeur : le résultat LMNP entre dans B, C et F du taux de foyer ; base = résultats positifs par personne (plancher 0, sans compensation entre personnes), moins les déficits antérieurs imputés ; taux individualisés : résultat de chaque déclarant = revenu propre, celui des personnes à charge = revenu commun par moitié ; acomptes BIC (RASBICM1, RASBICM2, RASTOT1, RASTOT2, RASTOTF, RASTOTFM, RASPACM) hors périmètre
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 204 H I, 204 M ; docs/decisions.md D21, D42 R8 ; SPEC § 10 ; règles non sourcées hors golden : docs/fiscal/a-verifier-simulateur.md V99
- Vérifié le : 2026-11-29 — URL officielle : https://www.legifrance.gouv.fr/ (textes cités) ; simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-29)
- Test : ImpotSource.Core.Tests/LocationMeubleeTests ; GoldenCampagneJ15Tests ; golden simulateur-j15-L04, L07, L10, L13, L16, L19
- Nature : ajout (millésime non publié ; D42)

### 2026-11-29 — J15 (partie 2) — Règle R5 — affichage des reports restants et mention V97
- Valeur : le panneau de résultat liste les reports de déficits restants strictement positifs par année d'origine (5GA à 5GJ, déficit de l'année), le solde perdu de 5GA, avec la mention « affichage ImpotSource, non calculé par le simulateur (V97) » ; valeurs du moteur, aucun calcul nouveau
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 156 I 1° ter ; docs/decisions.md D42 R5 et précisions de la partie 2 ; ordre d'imputation non fixé par le texte : docs/fiscal/a-verifier-simulateur.md V97
- Vérifié le : 2026-11-29 — URL officielle : https://www.legifrance.gouv.fr/ (textes cités) ; simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-29)
- Test : ImpotSource.Presentation.Tests/LocationMeubleeResultatTests.Les_reports_restants_sont_listes_par_annee_d_origine_avec_la_mention_V97, Le_solde_perdu_de_la_plus_ancienne_annee_est_affiche
- Nature : ajout (affichage ; millésime non publié ; D42)

### 2026-11-29 — J15 (partie 2) — Règles R2 et R7 — libellés des alertes (seuils du micro, loueur en meublé professionnel)
- Valeur : alertes neutres sans effet de calcul, seuils lus dans les paramètres du millésime (77 700 € et 15 000 € par personne, 23 000 € pour le foyer, bénéfice du réel comme minorant des recettes) ; aucun seuil ni règle nouveau
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 50-0, 1 et 155 IV 2 ; docs/decisions.md D42 R2 et R7 ; lecture nette et pensions incluses non sourcées : V98
- Vérifié le : 2026-11-29 — URL officielle : https://www.legifrance.gouv.fr/ (textes cités)
- Test : ImpotSource.Presentation.Tests/LocationMeubleeResultatTests.Les_seuils_du_micro_sont_signales_par_personne_sans_effet_sur_le_calcul, L_alerte_LMP_avec_du_reel_precise_que_le_benefice_est_un_minorant_des_recettes, Les_libelles_d_alerte_sont_neutres_sans_conseil
- Nature : ajout (affichage ; millésime non publié ; D42)

### 2026-11-29 — J15 (partie 2) — Import PDF — 5GA à 5GJ au sens changeant d'un millésime à l'autre
- Valeur : pour un PDF du millésime précédent, 5GA à 5GJ sont ignorées avec le motif « sens différent d'un millésime à l'autre » (l'année d'origine de chaque case est décalée d'un an) ; pour le millésime courant, elles sont « à vérifier »
- Millésime : revenus 2025 / imposition 2026 (PDF 2025) ; PDF revenus 2024 : ignorées
- Référence : CGI art. 156 I 1° ter (report sur dix ans, année d'origine par case) ; docs/decisions.md D32 (liste des cases au sens changeant), D42
- Vérifié le : 2026-11-29 — URL officielle : https://www.legifrance.gouv.fr/ (texte cité)
- Test : ImpotSource.Presentation.Tests/Import/AnalyseDeclarationTests.Les_cases_au_sens_changeant_sont_ignorees_pour_l_annee_precedente_seulement (5GA à 5GJ)
- Nature : ajout (règle d'import ; millésime non publié ; D42)

### 2026-11-30 — J17 (étape 2) — Vérification BOFiP des cas V100 à V116 (aucun paramètre modifié)
- Valeur : aucune valeur nouvelle ; statuts : V100 levé (principe : terrain non amortissable, ventilation par le loueur, aucune quote-part forfaitaire) ; V101, V102, V103, V106, V109, V115, V116 partiellement levés ; V104, V105, V107, V108, V110 à V114 toujours non sourcés ; détail : docs/fiscal/lmnp-reel-cadrage.md § 8
- Millésime : revenus 2025 / imposition 2026
- Référence : BOFiP BOI-BIC-CHAMP-40-20-20260819 § 56 à 59, 240, 250 ; BOI-BAREME-000044-20260819 § 60 ; BOI-BIC-AMT-10-30-20-20130923 § 20, 30, 70, 80 ; BOI-BIC-AMT-10-40-20170104 § 1 ; BOI-BIC-AMT-20-20-20-30-20120912 § 1, 10, 60 ; BOI-BIC-CHG-20-30-10-20170301 § 1, 20, 30, 40 ; BOI-BIC-DEF-20-20-20120912 § 110, 120 (fiches lues hors dépôt)
- Vérifié le : 2026-11-30 — fiches BOFiP exportées le 2026-11-30 (version en vigueur), conservées hors dépôt
- Test : sans objet (vérification) ; les règles codées en J17 ont leurs propres entrées
- Nature : vérification (D43) ; correction de la note de cadrage § 3 : seuil de dispense de bilan du LMNP = 61 000 € seulement (V115)

### 2026-11-30 — J17 — Règle V101 — durées d'amortissement saisies
- Valeur : durée en années entières ≥ 1, obligatoire sauf terrain, saisie sans valeur par défaut (D43, arbitrage 2)
- Millésime : revenus 2025 / imposition 2026
- Référence : BOFiP BOI-BIC-AMT-10-40-20170104 § 1 (durée réelle d'utilisation, aucun chiffre) ; D43
- Vérifié le : 2026-11-30 — fiches BOFiP lues hors dépôt ; cas docs/fiscal/a-verifier-simulateur.md
- Test : AmortissementsLmnpTests.Une_duree_manquante_ou_inferieure_a_1_est_refusee_hors_terrain, Une_duree_sur_un_terrain_est_refusee
- Nature : ajout (règle de saisie ; non publié ; partiellement levé)

### 2026-11-30 — J17 — Règle V102 — composants libres, bien = logement et meubles, sortie d'un composant
- Valeur : immobilisations saisies librement par bien (Terrain, Construction, AgencementsTravaux, Mobilier) ; mobilier rattaché à un bien ; sortie datée, VNC de sortie exposée
- Millésime : revenus 2025 / imposition 2026
- Référence : BOFiP BOI-BIC-AMT-10-30-20-20130923 § 70, 80 ; BOI-BIC-CHAMP-40-20-20260819 § 56, 57 ; CGI ann. II art. 15 bis
- Vérifié le : 2026-11-30 — fiches BOFiP lues hors dépôt ; cas docs/fiscal/a-verifier-simulateur.md
- Test : AmortissementsLmnpTests.C5_sortie_en_cours_d_annee_et_remplacement_de_composant ; golden lmnp-amort-C5
- Nature : ajout (modèle ; non publié ; partiellement levé)

### 2026-11-30 — J17 — Règle V103 — faible valeur : non modélisée
- Valeur : aucun seuil automatique de 500 € HT ; l'utilisateur classe chaque bien en immobilisation ou en charge
- Millésime : revenus 2025 / imposition 2026
- Référence : BOFiP BOI-BIC-CHG-20-30-10-20170301 § 1, 20, 30, 40 (tolérance facultative)
- Vérifié le : 2026-11-30 — fiches BOFiP lues hors dépôt ; cas docs/fiscal/a-verifier-simulateur.md
- Test : sans objet (absence de règle) ; aucun test ne suppose de bascule automatique
- Nature : ajout (décision de non-modélisation ; partiellement levé)

### 2026-11-30 — J17 — Règle V104 — point de départ et fin du plan
- Valeur : départ = date de mise en service saisie ; fin du plan = mise en service + durée (DateOnly.AddYears : 29 février devient 28 février) ; mise en service après le 31/12/N ou sortie avant le 1/1/N : exclue de l'exercice
- Millésime : revenus 2025 / imposition 2026
- Référence : non sourcé par le BOFiP (fiche à lire : BOI-BIC-AMT-20-10) ; CGI ann. II art. 15 bis pour la sortie
- Vérifié le : 2026-11-30 — fiches BOFiP lues hors dépôt ; cas docs/fiscal/a-verifier-simulateur.md
- Test : AmortissementsLmnpTests.O1_160000_sur_4_ans_depuis_le_1er_janvier_donne_40000_et_la_derniere_annee_est_2028, Le_29_fevrier_de_mise_en_service_donne_une_fin_de_plan_au_28_fevrier, Une_mise_en_service_apres_l_exercice_ou_une_sortie_avant_l_exercice_exclut_l_immobilisation ; golden lmnp-amort-O1, C3
- Nature : ajout (règle construite, non sourcée)

### 2026-11-30 — J17 — Règle V105 — prorata en jours et dernière année résiduelle (sans arrondi)
- Valeur : dotation = base × jours / (durée × jours de l'année) en une division ; jour de mise en service compté, jour de sortie non compté ; année du jour précédant la fin du plan = base − cumul antérieur ; aucun arrondi (arrondi à l'euro de la 2033-NOT-SD p. 6 en J18)
- Millésime : revenus 2025 / imposition 2026
- Référence : BOFiP BOI-BIC-AMT-10-30-20-20130923 § 20, 30 (année pleine, exemple officiel O1) ; BOI-BIC-CHAMP-40-20-20260819 § 340 (O2) ; prorata non sourcé
- Vérifié le : 2026-11-30 — fiches BOFiP lues hors dépôt ; cas docs/fiscal/a-verifier-simulateur.md
- Test : AmortissementsLmnpTests.C1_*, C3_*, C5_*, Quotient_non_decimal_fini_*, Invariants_* ; golden lmnp-amort-O1, O2, C1, C3, C5
- Nature : ajout (année pleine : exemples officiels ; prorata : règle construite)

### 2026-11-30 — J17 — Règle V106 — amortissement linéaire seul
- Valeur : linéaire uniquement ; aucun dégressif
- Millésime : revenus 2025 / imposition 2026
- Référence : BOFiP BOI-BIC-AMT-20-20-20-30-20120912 § 1, 10, 60 (non infirmé)
- Vérifié le : 2026-11-30 — fiches BOFiP lues hors dépôt ; cas docs/fiscal/a-verifier-simulateur.md
- Test : AmortissementsLmnpTests.O2_construction_350000_sur_50_ans_donne_7000 ; golden lmnp-amort-O2
- Nature : ajout (règle construite ; partiellement levé)

### 2026-11-30 — J17 — Règle V113 — frais d'acquisition : option globale et ventilation terrain / construction
- Valeur : option globale irrévocable (charge ou incorporation) ; incorporés : répartis entre Terrain et Construction au prorata des valeurs d'origine, reste au dernier élément ; mobilier et travaux exclus ; refus s'il n'y a ni terrain ni construction ; en charge : montant exposé pour J18 ; base = valeur + frais, sans valeur résiduelle
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI ann. III art. 38 quinquies, 1, a (option, irrévocable) ; BOFiP BOI-BIC-AMT-10-30-20-20130923 § 20 (base) ; ventilation non sourcée
- Vérifié le : 2026-11-30 — fiches BOFiP lues hors dépôt ; cas docs/fiscal/a-verifier-simulateur.md
- Test : AmortissementsLmnpTests.C2_*, Frais_en_charge_*, La_ventilation_laisse_le_reste_*, Des_frais_incorpores_sans_terrain_*; golden lmnp-amort-C2
- Nature : ajout (règle construite, non sourcée pour la ventilation)

### 2026-11-30 — J17 — Tableau 2033-C des immobilisations et amortissements par nature (calcul J17)
- Valeur : brut début, augmentations, diminutions, brut fin ; amortissements début, dotations, diminutions, fin ; par nature (terrains, constructions, agencements, autres immobilisations corporelles) et total, par bien et pour l'ensemble ; aucun arrondi
- Millésime : revenus 2025 / imposition 2026
- Référence : 2033-SD et 2033-NOT-SD 2026 (cadre des immobilisations et amortissements) ; D43
- Vérifié le : 2026-11-30 — fiches BOFiP lues hors dépôt ; cas docs/fiscal/a-verifier-simulateur.md
- Test : AmortissementsLmnpTests.C4_totaux_2033_C_par_nature_de_deux_biens, Un_bien_ou_deux_biens_sans_frais_donnent_les_memes_totaux ; golden lmnp-amort-C4
- Nature : ajout (présentation ; règle construite)

### 2026-11-30 — J19 passe B — Paramètre `seuilCotisationsSocialesLoueursMeubles` (23 000 €)
- Valeur : 23 000 € de recettes : seuil d'information de l'affiliation des loueurs en meublé aux cotisations sociales des non-salariés ; paramètre distinct de `seuilLmp` (même montant, autre texte) ; alerte d'information seulement, aucun effet de calcul (le rattachement 5NM / 5WE suit le choix saisi par titulaire)
- Millésime : revenus 2025 / imposition 2026
- Référence : CSS art. L. 611-1, 6° (LEGIARTI000042683852, version en vigueur au 2025-12-31) ; brochure pratique IR 2026 p. 173-174
- Vérifié le : 2026-11-30 — fiche du verificateur-fiscal (hors dépôt) ; cas V125 dans docs/fiscal/a-verifier-simulateur.md
- Test : LmnpParametresTests.Le_seuil_des_cotisations_sociales_*, ResultatLmnpAffectationTests.L_alerte_lit_le_parametre_des_cotisations_sociales_et_non_le_seuil_du_loueur_professionnel ; ModuleLmnpCalculTests.Une_alerte_d_information_*
- Nature : ajout (remplace la lecture provisoire de `SeuilLmp` par la passe A ; Core lit le paramètre passé, aucune constante)

### 2026-11-30 — J19 — Correction avant publication : fraction de la dotation soumise à la limite (V122 bis)
- Valeur : fraction limitée par immobilisation = dotation × (jours loués ∩ jours amortis de l'exercice) / jours amortis de l'exercice ; 0 si aucun jour amorti ; remplace dotation × jours loués / jours de l'année (double prorata l'année de mise en service)
- Millésime : revenus 2025 / imposition 2026
- Référence : BOI-BIC-AMT-20-40-10-20-20170301 § 1, al. 2 (principe) ; dénominateur non sourcé : V122 bis dans docs/fiscal/a-verifier-simulateur.md
- Vérifié le : 2026-11-30 — cas fictif chiffré (mise en service 2025-07-01, loué dès le 2025-07-01 : tout limité, 2 520,55 ; dès le 2025-10-01 : 1 260,27)
- Test : ResultatLmnpPeriodeCessationTests.L_annee_de_mise_en_service_* ; golden existants inchangés (année pleine)
- Nature : correction avant publication de 0.19.0 (aucun millésime publié modifié)

### 2026-12-01 — J20 — Réel LMNP : répartition de la fraction exclue de la limite au prorata des loyers nets (V120)
- Valeur : fraction exclue (limite globale du titulaire) répartie entre les biens concernés (dotation limitée strictement supérieure au loyer net) au prorata de max(0 ; loyer net) ; part plafonnée à la dotation limitée du bien avec remplissage itératif ; reliquat au prorata de la dotation limitée restante (biens concernés, puis autres biens loués) ; reliquat d'arrondi au dernier bien ayant une part ; remplace le prorata des excédents de J19
- Millésime : revenus 2025 / imposition 2026
- Référence : BOI-BIC-AMT-20-40-10-20-20170301 § 100, al. 2 (prorata des loyers nets) ; cas limites non sourcés : V120 dans docs/fiscal/a-verifier-simulateur.md
- Vérifié le : 2026-12-01 — fiche BOFiP lue hors dépôt ; cas chiffrés du verificateur-fiscal (E1, E2, E3, C16, C18)
- Test : ResultatLmnpRepartitionTests.* ; ResultatLmnpLimiteGlobaleTests (deux attendus corrigés) ; golden lmnp-res-C16, C18
- Nature : correction d'une lecture non publiée — aucun millésime publié modifié ; golden `lmnp-res-C14` figé, remplacé par `C16` (non modifié)

### 2026-12-01 — J20 — Réel LMNP : dotation de l'exercice de cession prorata temporis (V123)
- Valeur : chaque immobilisation sans sortie antérieure ou égale à la cession est amortie jusqu'à la veille de la cession (jour de cession non compté, dénominateur 365 / 366) ; VNC à la cession hors résultat (aucune charge, aucune ligne de liasse) ; période de location arrêtée à la veille de la cession ; stock différé du bien cédé toujours éteint ; immobilisation mise en service à partir de la cession non amortie ; dispense (V127) et résultat de cession des meubles (V128) non modélisés
- Millésime : revenus 2025 / imposition 2026
- Référence : BOI-BIC-AMT-20-10-20120912 § 250, al. 1 ; CGI art. 150 VB III ; BOI-BIC-CHAMP-40-20-20260819 § 270, 280 ; décompte non sourcé : V123, V127, V128
- Vérifié le : 2026-12-01 — fiche BOFiP lue hors dépôt ; cas chiffré C17 (dotation 600, résultat 7 400 contre 5 000)
- Test : ResultatLmnpCessionDotationTests.* ; ResultatLmnpRepriseTests.Un_bien_cede_n_est_pas_repris et ResultatLmnpPeriodeCessationTests (deux cas) : attendus recalculés ; golden lmnp-res-C17
- Nature : correction d'une lecture non publiée — aucun millésime publié modifié ; golden `lmnp-res-C15` figé, remplacé par `C17` (non modifié)

### 2026-12-01 — J20 — Réel LMNP : refus d'une fin de période de location antérieure au début
- Valeur : `ArgumentException` « La fin de la période de location du bien « X » (AAAA-MM-JJ) est antérieure à son début (AAAA-MM-JJ). » ; fin = début admis (un jour loué) ; le module affiche le message en refus sans résultat
- Millésime : revenus 2025 / imposition 2026
- Référence : BOI-BIC-AMT-20-40-10-20-20170301 § 1, al. 2 (période de location) ; contrôle de cohérence de la saisie, sans règle fiscale nouvelle ; V122
- Vérifié le : 2026-12-01 — cas fictifs (bornes fin = début, fin = début − 1 jour)
- Test : ResultatLmnpPeriodeInverseTests.* ; ModuleLmnpCalculTests.Une_fin_de_location_anterieure_au_debut_*
- Nature : correction d'une lacune de saisie non publiée — aucun millésime publié modifié, aucun golden modifié


### 2026-12-01 — J21 — Réel LMNP : sortie de composant le jour de la cession absorbée par la cession (V129)
- Valeur : une sortie de composant saisie le jour de la cession ou après est traitée comme la cession (amortissement jusqu'à la veille, VNC hors résultat) ; seule une sortie strictement antérieure reste une sortie de composant (VNC en charge) ; ligne de trace dédiée ; auparavant `sortie > cession` seulement
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI ann. II art. 15 bis (sortie de composant) ; BOI-BIC-AMT-20-10-20120912 § 250, al. 1 ; lecture non sourcée : V129 dans docs/fiscal/a-verifier-simulateur.md
- Vérifié le : 2026-12-01 — cas chiffré du verificateur-fiscal (cession 2025-03-15, sortie le 15 : résultat 7 300 ; sortie le 14 : 4 900)
- Test : ResultatLmnpFinitionsJ21Tests.V129_*
- Nature : fixation d'une lecture non publiée — aucun millésime publié modifié, aucun golden modifié

### 2026-12-01 — J21 — Réel LMNP : immobilisation mise en service à partir de la cession exclue de l'exercice (V130)
- Valeur : une immobilisation mise en service le jour de la cession ou après est exclue de l'exercice (aucune ligne 2033-C, dotation 0, aucune VNC, 0 jour) avec une ligne de trace ; auparavant ligne à 0 jour avec augmentation et diminution dans la 2033-C ; prédicat d'exclusion unique partagé avec le calcul de la limite (index parallèles)
- Millésime : revenus 2025 / imposition 2026
- Référence : BOI-BIC-AMT-20-10-20120912 § 110, 250 (aucune dotation avant la mise en service ; amortissement jusqu'à la cession) ; lecture non sourcée : V130
- Vérifié le : 2026-12-01 — cas fictif (mobilier 1 000 mis en service le 2025-03-15, cession le même jour : résultat 7 300 dans les deux lectures)
- Test : ResultatLmnpFinitionsJ21Tests.V130_* ; ResultatLmnpCessionDotationTests.Une_immobilisation_mise_en_service_a_partir_de_la_cession_est_exclue_de_l_exercice (attendu modifié : plus de ligne)
- Nature : fixation d'une lecture non publiée — aucun millésime publié modifié, aucun golden modifié

### 2026-12-01 — J21 — Réel LMNP : refus d'un début de location à partir de la cession ; fin ramenée à la veille tracée
- Valeur : `ArgumentException` « Le début de la période de location du bien « X » (AAAA-MM-JJ) n'est pas antérieur à sa date de cession (AAAA-MM-JJ). » ; début = veille de la cession admis (un jour loué), début = cession refusé ; une fin de location postérieure à la veille reste ramenée à la veille, avec une ligne de trace ; le module affiche le refus sans résultat
- Millésime : revenus 2025 / imposition 2026
- Référence : BOI-BIC-AMT-20-10-20120912 § 250, al. 1 (période d'utilisation jusqu'à la cession) ; BOI-BIC-AMT-20-40-10-20-20170301 § 1, al. 2 ; contrôle de cohérence de la saisie, V122, V123
- Vérifié le : 2026-12-01 — cas fictifs (bornes début = veille, début = cession)
- Test : ResultatLmnpFinitionsJ21Tests.* ; ModuleLmnpCalculTests.Un_debut_de_location_a_partir_de_la_cession_*
- Nature : correction d'une lacune de saisie non publiée — aucun millésime publié modifié, aucun golden modifié

### 2026-12-01 — J21 — Réel LMNP : message de cession hors périmètre (V128) et trace détaillée de la répartition (V120)
- Valeur : le module affiche « Bien cédé : le résultat de cession des meubles et autres éléments de l'actif (BIC, BOI-BIC-CHAMP-40-20-20260819 § 280) et la plus-value immobilière ne sont pas calculés par le module ; la dotation de l'exercice est arrêtée à la date de cession. » dès qu'une date de cession est saisie ; la trace de la répartition de la fraction exclue détaille bien par bien le loyer net, le poids, la part proportionnelle, le plafonnement, le reliquat et la part retenue ; aucun calcul modifié
- Millésime : revenus 2025 / imposition 2026
- Référence : BOI-BIC-CHAMP-40-20-20260819 § 280 ; BOI-BIC-AMT-20-40-10-20-20170301 § 100, al. 2 ; V120, V128 (arbitrages de Broly du 2026-12-01)
- Vérifié le : 2026-12-01 — foyers fictifs C16 et C18 (trace) ; aucun chiffre modifié
- Test : ModuleLmnpMentionsTests.La_mention_de_cession_* ; ResultatLmnpRepartitionTests.La_trace_* (C16, C18, bien non concerné) ; Quand_le_dernier_bien_* ; Quand_tous_les_biens_concernes_*
- Nature : présentation et trace — aucun millésime publié modifié, aucun golden modifié

### 2026-12-02 — 0.22.1 — Correctif technique : indépendance aux fins de ligne du checkout (J23a)
- Valeur : aucun paramètre ni règle fiscale modifié ; le texte MIT de « À propos » est normalisé en « \n » (`InformationsApplication.NormaliserFinsDeLigne`) et l'empreinte de la licence de PdfPig est calculée après normalisation des fins de ligne en LF
- Millésime : revenus 2025 / imposition 2026
- Référence : sans objet fiscal (D30, D33)
- Vérifié le : 2026-12-02 — essais en clone `core.autocrlf=true`, arbre converti en CRLF, locale fr_FR, fuseau Europe/Paris : 0 échec
- Test : FinsDeLigneLicenceTests.* (helper, garde LF) ; FinsDeLigneLicencesTiersTests.* ; LicencesTiersTests.La_copie_de_la_licence_de_PdfPig_a_l_empreinte_attendue
- Nature : technique — aucun millésime publié modifié, aucun golden modifié, aucun calcul modifié
- Précision : sous Linux, seuls le test de l'helper et le test d'empreinte PdfPig (entrée CRLF construite) prouvent le correctif ; la garde du câblage du texte MIT n'agit que sur un checkout CRLF.

### 2026-12-02 — J23b — Réel LMNP : refus de saisie d'une immobilisation mise en service à partir de la cession (V130)
- Valeur : erreur de saisie « La mise en service doit être antérieure à la date de cession du bien (jj/mm/aaaa). » sous le champ « Date de mise en service » ; état « Saisie incomplète », résultat masqué ; mise en service la veille de la cession acceptée ; validation refaite quand la date de cession ou la date de mise en service change ; exclusion du moteur conservée comme filet ; résultat 7 300 inchangé
- Millésime : revenus 2025 / imposition 2026
- Référence : BOI-BIC-AMT-20-10-20120912 § 110, 250 (aucune dotation avant la mise en service ; amortissement jusqu'à la cession) ; V130 (« option non retenue » de J21 devenue la règle de l'écran)
- Vérifié le : 2026-12-02 — cas fictif de V129 / V130 (non vérifiable au simulateur)
- Test : ModuleLmnpJ23bTests.V130_* ; ResultatLmnpFinitionsJ21Tests.V130_* (filet du moteur, inchangés)
- Nature : refus de saisie d'une lecture non publiée — aucun millésime publié modifié, aucun golden modifié, aucun calcul modifié

### 2026-12-02 — J23b — Réel LMNP : V129 revérifié, aucune source ne contredit
- Valeur : aucun changement de calcul ni de golden ; la VNC en charge vise le composant remplacé ; l'immeuble cédé relève des plus-values privées ; amortissement jusqu'à la date de cession ; la sortie le jour même de la cession n'est écrite nulle part : lecture retenue maintenue (7 300 contre 4 900)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI ann. II art. 15 bis, II, 1°, al. 2 ; ann. III art. 38 quinquies, 2 ; CGI art. 150 VB, III ; BOI-BIC-CHAMP-40-20-20260819 § 57, 270 ; BOI-BIC-AMT-20-10-20120912 § 250, al. 1 ; art. 39 B sans objet
- Vérifié le : 2026-12-02 par verificateur-fiscal (Légifrance : LEGIARTI000006293673, LEGIARTI000006296549, LEGIARTI000053544785 ; fiches BOFiP hors dépôt)
- Test : sans objet (aucun code) ; ResultatLmnpFinitionsJ21Tests.V129_* inchangés
- Nature : revérification — aucun millésime publié modifié, aucun golden modifié

### 2026-12-02 — J23b — Réel LMNP : bien personnel mis en location, libellé « Valeur d'origine (ou valeur d'inscription à l'actif) » (V131, ouvert)
- Valeur : le champ de valeur de l'immobilisation s'intitule « Valeur d'origine (ou valeur d'inscription à l'actif) » ; la note du bloc Immobilisations précise, pour un bien possédé avant sa mise en location, la valeur réelle à la date d'inscription à l'actif ventilée entre terrain et construction, et non une valeur restante (VNC) ; aucun calcul, aucun golden
- Millésime : revenus 2025 / imposition 2026
- Référence : BOI-BIC-AMT-10-30-30-10-20140908 § 480, 490, 500 ; BOI-BIC-CHAMP-40-20-20260819 § 56, 58 ; CGI ann. III art. 38 quinquies, 1 ; BOI-BIC-AMT-20-10-20120912 § 120, 240 ; V131 (levé par analogie, non vérifiable au simulateur)
- Vérifié le : 2026-12-02 par verificateur-fiscal — cas fictif V131 (dotation 3 125, résultat 3 875 selon la lecture retenue ; 2 500 et 4 500 selon la lecture alternative)
- Test : ModuleLmnpJ23bTests.V131_le_libelle_du_champ_valeur_* ; ModuleLmnpJ23bTests.V118_et_V131_la_note_du_bloc_Immobilisations_*
- Nature : libellé et note de présentation d'une lecture non publiée — aucun millésime publié modifié, aucun golden modifié, aucun calcul modifié

### 2026-12-02 — J23b — Réel LMNP : TVA dans la valeur d'origine, phrase de la note du bloc Immobilisations (V118)
- Valeur : « La valeur d'origine comprend la TVA, sauf la part que vous avez le droit de déduire (BOI-BIC-AMT-10-30-30-10 § 20, 60, 90). » ; seuil de 500 € toujours formulé hors taxes (mention inchangée) ; chiffres J21 inchangés (540 TTC : 3 892 en immobilisation, 3 460 en charge)
- Millésime : revenus 2025 / imposition 2026
- Référence : BOI-BIC-AMT-10-30-30-10-20140908 § 20, 60 et remarque 2, 70, 90 ; BOI-BIC-CHG-20-30-10-20170301 § 20, 30, 40 (seuil, non relu ce jour) ; V118
- Vérifié le : 2026-12-02 par verificateur-fiscal (non vérifiable au simulateur)
- Test : ModuleLmnpJ23bTests.V118_et_V131_la_note_du_bloc_Immobilisations_* ; ModuleLmnpJ23bTests.V118_le_seuil_de_500_euros_reste_hors_taxes_dans_sa_mention
- Nature : texte de présentation d'une lecture sourcée — aucun millésime publié modifié, aucun golden modifié, aucun calcul modifié

### 2026-12-02 — J23d — Réel LMNP : frais d'acquisition passés en charge, aide de la date d'acquisition et API du Core alignées (V110)
- Valeur : aucune lecture fiscale changée (V110 conservée : frais passés en charge déduits l'exercice d'acquisition seulement ; date vide avec frais saisis : calcul refusé jusqu'à sa saisie ; date d'une année antérieure : non déduits). L'aide du champ « Date d'acquisition » décrit désormais ce comportement réel (elle disait à tort « date vide ou dans l'exercice, frais déduits ») ; `CalculAmortissementsLmnp` expose `FraisPassesEnCharge` selon la même règle que `CalculResultatLmnp` (avant : le montant des frais quelle que soit la date d'une année antérieure, sans effet sur le résultat)
- Millésime : revenus 2025 / imposition 2026
- Référence : V110 (docs/fiscal/a-verifier-simulateur.md)
- Vérifié le : 2026-12-02 (lecture V110 déjà retenue ; aucune nouvelle affirmation fiscale)
- Test : AmortissementsLmnpFraisChargeDateTests ; ModuleLmnpDateAcquisitionChargeTests ; ModuleLmnpAideChampsTests (date facultative, comportement décrit)
- Nature : correction d'aide et alignement d'une valeur exposée — aucun millésime publié modifié, aucun golden modifié, aucun résultat de calcul modifié (G1 à G3 et golden 2025 inchangés)

### 2026-12-02 — J23d — Réel LMNP : durée déduite « Je n'ai pas la durée » et jeu G4 du guide (D46)
- Valeur : aide à la saisie dans Presentation (aucun calcul fiscal, rien d'enregistré) : durée proposée = valeur d'origine ÷ dotation d'une année pleine, ou ÷ (second cumul − premier cumul) de deux années pleines successives ; arrondi au plus proche (demi éloigné de zéro) ; refus si valeur absente ou nulle, dotation nulle, cumuls décroissants ou égaux, durée hors de 1 à 9999 ; le champ Durée n'est rempli que par « Utiliser cette durée ». Jeu G4 (foyer fictif Sacha, exercice 2025) : dotation 1 440, plafond 4 680, résultat fiscal 3 240 (5NA), cumul début 3 964,93 (écart de contrôle 4,93 avec 3 960), cumuls fin 5 404,93
- Millésime : revenus 2025 / imposition 2026
- Référence : D46 ; BOI-BIC-AMT-20-10-20120912 § 190, 240 ; BOI-BIC-AMT-10-30-20-20130923 § 70 ; V105, V110, V131
- Vérifié le : 2026-12-02 par second calcul indépendant du verificateur-fiscal (cumul début 3 964,931507 ; dotation 1 440,000000 ; plafond 4 680 ; résultat fiscal arrondi 3 240 ; cumul pratiqué et admis 5 404,93), identique au centime ; foyer fictif, non vérifiable au simulateur
- Test : ModuleLmnpDureeDeduiteTests ; GoldenGuideLmnpTests (G4) ; GuideLmnpTests (balises G4) ; ErgonomieLmnpAppTests ; Golden/Guide/lmnp-guide-G4.json
- Nature : aide de saisie et exemple de guide — aucun millésime publié modifié, aucun golden figé modifié (G4 ajouté, G1 à G3 inchangés), aucun paramètre modifié, format de fichier inchangé

### 2026-12-02 — J25 — Taxe foncière 2026 : frais de gestion de l'art. 1641 par catégorie (paramètres)
- Valeur : TFPB commune et EPCI à fiscalité propre 2 % + 1 % = 3 % ; GEMAPI 2 % + 1 % = 3 % ; TSE 3,6 % + 5,4 % = 9 % ; taxe additionnelle spéciale annuelle d'Île-de-France 3,6 % + 4,4 % = 8 % ; syndicats de communes 3,6 % + 4,4 % = 8 % ; TEOM (cas général) 3,6 % + 4,4 % = 8 % ; TEOM pendant les cinq premières années de la part incitative, **sur toute la TEOM, part fixe comprise** 2 % + 1 % = 3 % (composante « dégrèvement et non-valeurs », composante « assiette et recouvrement » et total pour chaque catégorie ; 21 paramètres, `Millesimes/2025/taxe-fonciere.json`)
- Millésime : revenus 2025 / imposition 2026 (taxe foncière 2026)
- Référence : CGI art. 1641, I-A, al. 1, a, g et h ; I-B, 1, al. 1 et d ; I-B, 2 ; II (1re phrase : 1 % ; 2e phrase : 5,4 % réduit à 4,4 % pour les collectivités locales) (LEGIARTI000053546093, version du 2025-02-16 au 2026-02-21, applicable à la TF 2026 ; la version en vigueur depuis le 2026-02-21, LF 2026 art. 108, ne s'applique qu'à compter de 2027 et fixe les mêmes taux) ; CGI art. 1599 quater D, 1607 bis ; BOI-IF-AUT-40-20211220 § 10, 20, 190, 210 ; BOI-IF-AUT-70-20240619 § 530 ; BOI-IF-AUT-90-10-20240703 § 410
- Vérifié le : 2026-12-02 par verificateur-fiscal (articles lus mot à mot sur Légifrance ; art. 1530 bis et TSE autres que l'art. 1607 bis non lus mot à mot, sourcés par le BOFiP) ; aucun simulateur officiel de la taxe foncière
- Test : TaxeFonciereParametresTests (Regles) ; TaxeFonciereTests (Core)
- Nature : ajout — aucun millésime publié modifié, aucun paramètre existant modifié, aucun golden existant modifié. **Correction du cadrage** (`taxe-fonciere-cadrage.md`, § 2.3, tableau) : le taux réduit de 3 % des cinq premières années de la part incitative porte sur **toute la TEOM, part fixe comprise** (art. 1641, I-A, h, lu mot à mot), et non sur la seule part incitative ; **V134 et V136 fermés** par cette lecture mot à mot (aucun Vxx ouvert) ; condition « délibérations à compter du 1er janvier 2018 » non codée (saisie « cinq premières années : oui / non »)

### 2026-12-02 — J25 — Taxe foncière 2026 : seuil de mise en recouvrement de 12 € et abattement de l'art. 1388 (paramètres)
- Valeur : seuil 12 €, strict (« inférieur à 12 € » : un total strictement inférieur n'est pas mis en recouvrement, montant à payer 0 €) ; abattement de l'art. 1388 : 50 % (la base nette TFPB est saisie depuis l'avis ; le taux est exposé pour information)
- Millésime : revenus 2025 / imposition 2026 (taxe foncière 2026)
- Référence : CGI art. 1657, 2 (LEGIARTI000051219510, version du 2025-02-16) ; BOI-IF-AUT-90-10-20240703 § 410 ; CGI art. 1388 (LEGIARTI000006311555) ; BOI-IF-TFB-30-20121210 § 10
- Vérifié le : 2026-12-02 par verificateur-fiscal (Légifrance, lu mot à mot) ; aucun simulateur officiel de la taxe foncière
- Test : TaxeFonciereParametresTests ; TaxeFonciereTests.Le_seuil_de_12_euros_est_strict_* ; golden tf-C5, tf-C6, tf-C11 (les frais font franchir le seuil)
- Nature : ajout — **V133 ouvert** (seuil par article de rôle ou par avis, frais compris ou non : lecture retenue = total de l'avis, frais compris)

### 2026-12-02 — J25 — Taxe foncière 2026 : règle d'arrondi (règle codée) et recalcul d'un avis (V132)
- Valeur : cotisation de chaque collectivité = arrondi à l'euro (base × taux / 100), taux saisi tel que sur l'avis (aucun arrondi de taux) ; TEOM = arrondi(base TEOM × taux) + part incitative saisie (euros entiers) ; base TEOM = revenu net de l'art. 1388 (sans les abattements des art. 1388 bis à nonies) ; frais de chaque catégorie (3 % : commune, EPCI, GEMAPI ; 8 % : syndicats, taxe d'Île-de-France ; 9 % : TSE ; TEOM 8 % ou 3 %) = arrondi(somme des cotisations arrondies de la catégorie × taux total) ; total = somme des cotisations et des frais arrondis ; total strictement inférieur à 12 € : montant à payer 0 € ; contrôle ligne par ligne à tolérance 0 € (écart = recalcul − avis)
- Millésime : revenus 2025 / imposition 2026 (taxe foncière 2026)
- Référence : règle d'arrondi (codée, non paramétrée) : CGI art. 1657, 1, al. 1, 2, 4 et 5 (euro le plus proche, la fraction égale à 0,50 comptée pour 1, `MidpointRounding.AwayFromZero`) ; BOI-IF-TFB-30-20121210 § 1 ; base TEOM : CGI art. 1522, I ; BOI-IF-AUT-90-10-20240703 § 320 ; le 3e alinéa de l'art. 1657, 1 (taux à trois chiffres significatifs) n'est pas codé
- Vérifié le : 2026-12-02 par verificateur-fiscal (lecture mot à mot) ; niveau d'application de l'arrondi non sourcé : **V132 ouvert** (alternative : frais par composante arrondie séparément ; valeur exposée en information, sans effet sur le total) ; aucun simulateur officiel de la taxe foncière
- Test : TaxeFonciereTests (Core, 33 tests) ; GoldenTaxeFonciereTests ; golden tf-C1 à tf-C10 (cas construits) et tf-A1, tf-A2 (avis fictifs reconstitués) ; second calcul indépendant du verificateur-fiscal du 2026-12-02 : identique pour les 12 golden
- Nature : ajout (Core et Regles seuls, aucun écran ni fichier) — aucun millésime publié modifié, aucun golden existant modifié ; **V134 et V136 fermés** par la lecture mot à mot de l'art. 1641 (aucun Vxx ouvert pour eux)

### 2026-12-02 — J26 — Taxe foncière 2026 : écran, contrôle de l'avis et aide valeur locative vers base nette (aucune règle nouvelle)
- Valeur : **aucune règle ni aucun paramètre nouveau ou modifié**. (1) Alignement des `default` des deux `switch` de `CalculTaxeFonciere` sur `CollectiviteTaxeFonciere` : `ArgumentException("Collectivité inconnue.")` au lieu d'`ArgumentOutOfRangeException` (message maîtrisé, sans effet sur un calcul valide).
  (2) Aide de saisie dans Presentation : base nette proposée = valeur locative cadastrale × (1 − abattement de 50 %), arrondie à l'euro le plus proche, 0,50 compté pour 1, jamais enregistrée, jamais reprise seule dans un calcul (le calcul de l'avis part toujours du revenu net saisi).
- Millésime : revenus 2025 / imposition 2026 (taxe foncière 2026)
- Référence : CGI art. 1388 (abattement de 50 %, paramètre `tauxAbattementArt1388` sourcé en J25, lu dans les paramètres et jamais écrit en dur) ; CGI art. 1657, 1, al. 1 et 2 (bases arrondies à l'euro le plus proche, 0,50 compté pour 1) ; BOI-IF-TFB-30-20121210 § 1 ; **V137** (arrondi de la base proposée : cas non sourcé ouvert, lecture alternative troncature 3 500 au lieu de 3 501) ; V132 et V133 inchangés (lectures de J25 affichées à l'écran : rappel de V132 avec la valeur de l'autre lecture, mention « non mis en recouvrement » de V133)
- Vérifié le : 2026-12-02 (règles de J25 déjà vérifiées par verificateur-fiscal ; **V137 ouvert** dans `a-verifier-simulateur.md` pour l'arrondi de la base proposée, sans exemple officiel) ; aucun simulateur officiel de la taxe foncière
- Test : TaxeFonciereTests.Une_collectivite_inconnue_* (Core) ; ModuleTaxeFonciereValeurLocativeTests, ModuleTaxeFonciereCalculTests, ModuleTaxeFonciereGoldenTests (A1 et A2 à travers l'écran, sans tolérance) (Presentation)
- Nature : écran et fichier (contenu 3) — aucun millésime publié modifié, aucun golden modifié, aucun paramètre modifié

### 2026-12-03 — J27 — Taxe foncière 2026 : paramètres des dispositifs personnels (date d'appréciation, âges, dégrèvement de 100 €, seuils de l'art. 1417, fractions du maintien)
- Valeur : date d'appréciation 2026-01-01 ; âges : plus de 75 ans (exonération de l'art. 1391, I), plus de 65 ans et 75 ans au plus (dégrèvement de l'art. 1391 B) ; dégrèvement de **100 €** ; seuil de l'art. 1417, I (métropole) : **12 793 €** pour la première part + **3 416 €** par demi-part supplémentaire + **1 708 €** par quart, limite incluse ;
  seuil de l'art. 1417, II (mention de l'art. 1391 B ter seulement) : **30 083 €**, première demi-part **7 029 €**, demi-parts suivantes **5 533 €**, premier quart **3 515 €**, quarts suivants **2 767 €** ; fractions du maintien : abattement de **2/3** la troisième année et de **1/3** la quatrième (numérateurs 2 et 1, dénominateur 3) (15 paramètres, `Millesimes/2025/taxe-fonciere-dispositifs.json`, fichier propre : `taxe-fonciere.json` inchangé)
- Millésime : revenus 2025 / imposition 2026 (taxe foncière 2026)
- Référence : BOI-IF-TFB-10-30-20160706 § 10 (conditions appréciées au 1er janvier) ; CGI art. 1391, I ; art. 1391 B ; BOI-IF-TFB-10-55-40-20230627 § 30, 50, 80 ; CGI art. 1417, I, II et III (version en vigueur depuis le 2026-07-01, décret n° 2026-562 du 29 juin 2026 ; la version du 2026-01-01 portait 12 679 € et 3 386 €, valeurs de la TF 2025) ;
  BOI-BAREME-000006-20260630 § 30 et 50 ; CGI art. 1390, II, 2° et art. 1391, II, 2° ; BOI-IF-TFB-10-55-30-20230627 § 20
- Vérifié le : 2026-12-03 par verificateur-fiscal (Légifrance lu mot à mot, BOFiP lu intégralement : `taxe-fonciere-cadrage.md`, § 11) ; aucun simulateur officiel de la taxe foncière
- Test : TaxeFonciereDispositifsParametresTests (Regles) ; TaxeFonciereDispositifsTests (Core)
- Nature : ajout — aucun millésime publié modifié, aucun paramètre existant modifié, aucun golden existant modifié ; seuils d'outre-mer et de l'art. 1417, I bis non codés

### 2026-12-03 — J27 — Taxe foncière 2026 : exonérations des art. 1390 I et 1391 I, extension AAH, maintien, dégrèvement de l'art. 1391 B (règles codées ; V138 à V144)
- Valeur : (1) **art. 1390, I** : titulaire de l'ASPA ou de l'ASI, habitation principale : exonération, sans condition de revenu ni d'âge ; (2) **extension AAH** (BOFiP seul, aucune base légale trouvée sur Légifrance) : titulaire de l'AAH, habitation principale, RFR ≤ seuil de l'art. 1417, I ; (3) **art. 1391, I** : plus de 75 ans au 1er janvier 2026
  (âge exact, V138), immeuble habité, RFR ≤ seuil ; (4) **maintien** (art. 1390, II ; 1391, II) : années 1 et 2 après la dernière exonération du I : exonération ; année 3 : abattement de 2/3 sur la base ; année 4 : 1/3 ; au-delà : rien ; s'efface si une exonération du I s'applique ; base retenue = arrondi à l'euro de base × (1 − quote-part × fraction) (V143) ;
  (5) **art. 1391 B** : plus de 65 ans et 75 ans au plus, habitation principale, RFR ≤ seuil : dégrèvement de 100 € entiers (aucune quote-part, V142), limité à la cotisation restante frais compris (V139) ; (6) quote-part (V141) : exonération et maintien, cotisation de chaque ligne = arrondi(cotisation × (1 − quote-part)), frais recalculés ;
  (7) portée : cotisations des six collectivités et frais afférents, **jamais la TEOM ni ses frais** ; (8) ordre : maintien (base), exonération, dégrèvement, total, seuil de 12 € **après** les dispositifs (V140) ; (9) seuil de l'art. 1417, I : 12 793 + 6 832 × (parts − 1), limite incluse ; (10) mention de l'art. 1391 B ter (non calculé) sous le seuil de l'art. 1417, II
  (demi-parts d'abord, V144) ; (11) mention du § 70 du BOI-IF-TFB-10-55-30 après un abattement de maintien suivi du 1391 B
- Millésime : revenus 2025 / imposition 2026 (taxe foncière 2026)
- Référence : CGI art. 1390, I et II ; art. 1391, I et II ; art. 1391 B ; art. 1417, I, II et III ; art. 1657, 1 et 2 ; art. 1641 ; BOI-IF-TFB-10-55-20230627 § 10 et 20 ; BOI-IF-TFB-10-55-10-20230627 § 10, 40 et 130 ; BOI-IF-TFB-10-55-20-20230627 ; BOI-IF-TFB-10-55-30-20230627 § 20, 30, 50, 60 et 70 ; BOI-IF-TFB-10-55-40-20230627 § 30, 50, 80 et 90 ; BOI-IF-TFB-10-30-20160706 § 10 ;
  cohabitation : condition supprimée par la LF 2023 art. 102 (BOI-IF-TFB-10-55-20-20230627 § 50) ; cas non sourcés **V138 à V144** ouverts dans `a-verifier-simulateur.md`
- Vérifié le : 2026-12-03 par verificateur-fiscal (lecture des sources, cadrage § 11 ; montants de l'avis de base X calculés à la main) ; calculs recoupés par un second modèle indépendant du générateur des golden (30 cas) ; **second calcul formel du verificateur-fiscal des golden `tfp-*` : en attente** ; aucun simulateur officiel de la taxe foncière
- Test : TaxeFonciereDispositifsTests (Core) ; GoldenTaxeFonciereDispositifsTests (30 golden `tfp-*`) ; ModuleTaxeFonciereSituationTests, ModuleTaxeFonciereRepriseTests, ModuleTaxeFonciereDispositifsGoldenTests (Presentation)
- Nature : ajout — aucun millésime publié modifié, aucun paramètre existant modifié, aucun golden existant modifié ; aucun verbe de conseil dans les textes affichés ; 1391 B ter (calcul), 1389, veuvage, indivision successorale, 1391 B bis, seuils d'outre-mer et 1417 I bis : hors périmètre

### 2026-12-03 — J29 — Parcours par questions de l'IR, partie 1 (interface ; V145 et V146)
- Valeur : aucune règle fiscale, aucun paramètre, aucun golden. Nouvelle présentation (D50) : questions qui écrivent les cases existantes Situation, 0DA, 0DB, 0CF, 0CH, 0BT, 1AJ, 1BJ, 1AK, 1BK, 1AS, 1BS, 8HV, 8IV, 8HW, 8IW, 8HX, 8IX (aucune transformation arithmétique) ; glossaire de seize entrées sourcées
- Millésime : revenus 2025 / imposition 2026
- Référence : textes des questions et du glossaire relus par le verificateur-fiscal le 2026-12-03 (CGI art. 6, 79, 83, 157 bis, 194, 196, 196 bis, 204 A, 204 C, 1663 C, 235 ter ; code de la sécurité sociale art. L136-6 ; ordonnance n° 96-50 art. 15 ; simulateur officiel 2026) ; cas non sourcés **V145** (case T et autre adulte) et **V146** (changement de situation dans l'année) ouverts dans `a-verifier-simulateur.md`
- Vérifié le : 2026-12-03 par verificateur-fiscal (textes) ; résultats de V145 et V146 calculés par le moteur
- Test : ParcoursIr*Tests, ModuleIrParcoursTests (Presentation) ; ParcoursTests, ParcoursSourcesTests (Architecture) ; 43 golden J8 rejoués par le parcours
- Nature : interface — aucun millésime publié modifié, aucun paramètre ni golden modifié ; une entrée de glossaire par définition, aucun verbe de conseil

### 2026-12-03 — J30 — Parcours par questions de l'IR, partie 2 (interface ; V145 et V146 confirmés, V147 et V148 ouverts)
- Valeur : aucune règle fiscale, aucun paramètre, aucun golden modifié. Questions R4 (placements), L1 (location d'un logement vide), M1 (location d'un logement meublé, sans case : renvoi vers le module et la vue experte), C1 (épargne retraite), D1 à D4 (dons, emploi à domicile, garde, scolarité) qui écrivent les cases existantes 2DC, 2TR, 2OP, 4BE, 4BA à 4BD, 6NS, 6NT, 6PS, 6PT, 7UD, 7UQ, 7UF, 7DB, 7DR, 7GA à 7GG, 7EA à 7EG ; glossaire porté à 44 entrées ;
  aides J29 corrigées (F1 : option pour deux impositions séparées ; F5 : cohabitation familiale et date du 31 décembre ; « Parent isolé » : demi-part au lieu de « une part ») ; phrases « figure sur votre déclaration préremplie » ajoutées là où la brochure le dit ; libellé de la case 2TS du catalogue corrigé (« Autres revenus distribués et assimilés », sans effet sur le calcul) [annulé en passe B : hors périmètre, la vue experte n'est pas modifiée en J30]
- Millésime : revenus 2025 / imposition 2026
- Référence : textes relus par le verificateur-fiscal le 2026-12-03 (brochure pratique IR 2026 ; CGI art. 6, 14, 32, 35, 108, 156, 158, 163 quatervicies, 194, 199 quater F, 199 sexdecies, 200, 200 quater B, 204 A, 1657, 196 bis ; simulateur officiel 2026) ; CGI art. 223 sexies et 224 : « non relu » (Légifrance inaccessible) ; BOFiP inaccessible (HTTP 403) le 2026-12-03 ; V145 et V146 confirmés par le simulateur officiel ; cas non sourcés **V147** (6NS sans 6PS : le simulateur refuse le calcul, le moteur ne déduit rien) et **V148** (intérêts sans 2BH ni 2CK) ouverts dans `a-verifier-simulateur.md`
- Vérifié le : 2026-12-03 par verificateur-fiscal (textes) ; résultats de V147 et V148 : simulateur officiel 2026, consulté le 2026-12-03, comparés au moteur
- Test : ParcoursIr*Tests (Presentation, dont ParcoursIrJ30Tests et ParcoursIrCasOuvertsTests) ; ParcoursTests, ParcoursSourcesTests (Architecture) ; 79 golden J8 rejoués par le parcours
- Nature : interface — aucun millésime publié modifié, aucun paramètre ni golden modifié ; une entrée de glossaire par définition, aucun verbe de conseil ; écart V147 (refus du simulateur) soumis à Broly, aucune règle modifiée

### 2026-12-03 — J30 (passe B) — Résultat en phrases du parcours de l'IR (interface ; version 0.29.0)
- Valeur : aucune règle fiscale, aucun paramètre, aucun golden modifié. Phrases 1 à 12 du rapport du verificateur-fiscal (§ D), chaque montant étant la valeur d'une ligne du résultat détaillé ou le montant global restant à payer déjà calculé par le moteur ; mentions « Simulation indicative, sans valeur de conseil ; seul l'avis d'imposition fait foi. » et « ImpotSource simule, il ne conseille pas. » ; entrée de glossaire « Montant restant à payer » (non relue). Libellé de 2TS du Catalogue : changement de la passe A annulé.
- Millésime : revenus 2025 / imposition 2026
- Référence : rapport du verificateur-fiscal du 2026-12-03 (§ D, E) ; libellés IINETIR, IINET, IREST du simulateur officiel 2026 ; foyer fictif W30 : simulateur officiel, POST calc-2026.cgi du 2026-12-03 (NBPT 2,5 ; RNICOL 63 000 ; IDRS2 3 740 ; IPROP 256 ; ITRED 699 ; CIADCRE 1 500 ; IINETIR 1 797 ; NAPCRP 372 ; IINET 0 ; IREST 1 331 ; REVKIRE 65 000) ; D22
- Vérifié le : 2026-12-03 par verificateur-fiscal (textes) ; valeurs de W30 et des 79 golden J8 comparées au moteur
- Test : ParcoursIrPhrasesTests, ParcoursIrVocabulaireTests, ParcoursIrGlossaireTests (Presentation) ; ResultatEnPhrasesTests, ParcoursAppTests, LiaisonsXamlTests (Architecture) ; CoquilleTests (0.29.0)
- Nature : interface — aucun millésime publié modifié, aucun paramètre ni golden modifié ; aucun calcul dans la classe des phrases
- 2026-12-03 : l'entrée de glossaire « Montant restant à payer » et les sources CEHR (CGI art. 223 sexies) et CDHR (CGI art. 224) ont été relues par le verificateur-fiscal ; la mention « (non relue) » est levée.

### 2026-12-03 — J31 — Total de la lecture alternative de V132 avec dispositifs personnels (correctif ; D52)
- Valeur : aucune règle ni aucun paramètre modifié ; le total de la lecture alternative (a) de V132 est désormais calculé entièrement selon cette lecture (frais (a), exonération et dégrèvement de l'art. 1391 B limité à la cotisation restante frais (a) compris). Total, montant à payer, exonération et dégrèvement de la lecture retenue inchangés. Cas : A2-75 212 (211 avant) ; quote-part 50 % 911 (910) ; 1391 B limité 22 (23) ; maintien année 3 puis 1391 B limité 54 (55)
- Millésime : revenus 2025 / imposition 2026
- Référence : CGI art. 1641, 1391, 1391 B, 1657, 1 ; décision D52 ; V132, V139 ; second calcul indépendant du verificateur-fiscal et du debugger, 2026-12-03
- Vérifié le : 2026-12-03
- Test : TaxeFonciereAlternatifDispositifsTests (Core, 5 tests)
- Nature : correctif d'une information affichée ; aucun millésime publié modifié, aucun golden modifié

### 2026-12-03 — J31 (passe A) — Parcours par questions du module Taxe foncière et résultat en phrases (interface ; sans version)
- Valeur : aucune règle fiscale, aucun paramètre, aucun golden modifié. Questions T1 à T11 (lecture de l'avis) et S1 à S7b (situation) qui écrivent les champs existants du module (revenu net cadastral, lignes des six collectivités, taxe d'enlèvement des ordures ménagères, frais, total et montant à payer lus, date de naissance, cases ASPA ou ASI et AAH, occupation, quote-part, revenu fiscal de référence, nombre de parts) ; phrases F1 à F9 du résultat, montants lus dans le résultat du moteur ; glossaire de 24 entrées dont trois communes à l'IR (revenu fiscal de référence, nombre de parts, seuil de mise en recouvrement amendé : l'ancien mot simple contenait « réclam »). Reste en vue experte : maintien, base de la taxe des ordures lue, part incitative, cinq premières années, valeur locative.
- Millésime : revenus 2025 / imposition 2026
- Référence : textes relus par le verificateur-fiscal le 2026-12-03 (CGI art. 1388, 1417 IV 1°, 1522, 1530 bis, 1599 quater D, 1641, 1657 ; code de la sécurité sociale art. L. 815-1, L. 815-24, L. 821-1 ; BOFiP BOI-IF-TFB-10-55, BOI-IF-TFB-30, BOI-IF-COLOC-20, BOI-IF-AUT-40, -70, -90-10) ; cas non sourcé **V149** (quote-part d'un bien commun d'époux) ouvert dans `a-verifier-simulateur.md` ; D50, D52
- Vérifié le : 2026-12-03 par verificateur-fiscal (textes) ; A2-75 (212 € ; 1 607 € ; 1 395 €) : second calcul à la main du verificateur-fiscal
- Test : ParcoursTf*Tests (Presentation) ; ParcoursTests, ParcoursSourcesTests, ResultatEnPhrasesTests (Architecture) ; 36 golden `tf-*` et `tfp-*` rejoués par le parcours ; TaxeFonciereAlternatifDispositifsTests (Core, 3 tests de retouche de D52)
- Nature : interface — aucun millésime publié modifié, aucun paramètre ni golden modifié ; une entrée de glossaire par définition, aucun verbe de conseil ; fichier du foyer inchangé (contenus 1 à 3)

### 2026-12-03 — J31 (passe B) — Vue du parcours Taxe foncière, bascule, bloc des phrases, retouches du verificateur-fiscal ; version 0.30.0 (interface)
- Valeur : aucune règle fiscale, aucun paramètre, aucun golden modifié. Vue `VueParcoursTaxeFonciere` (deux sections, gabarits date, taux, nombre de parts et pourcentage, liste d'occupation avec le choix vide « Sans réponse », bouton « Reprendre de l'impôt sur le revenu » avec son texte, renvoi, lecture seule, glossaire, bloc « Votre résultat en phrases » avec ses trois mentions et ses zones « D'où vient ce montant ? ») et vue cadre `VueCadreTaxeFonciere` (bouton « Vue experte » / « Parcours par questions » toujours visible, ouverture du module sur le parcours, une seule saisie) ; la vue experte existante n'est pas modifiée. Retouches du verificateur-fiscal sur la passe A : source de l'entrée 6 du glossaire (« BOI-IF-COLOC-20-20220421 § 1 ; BOI-IF-COLOC-20210707 § 1 ; BOI-IF-TFB-10-55-20230627 § 10 »), aide de S5 (indivision successorale non traitée ; BOI-IF-TFB-10-55-10-20230627 § 50, 130 et 140 ; BOI-IF-TFB-10-55-30-20230627 § 30), libellés de lecture seule de la taxe des ordures ménagères sans sigle ni code de case, formule d'effacement de T5 corrigée (D50, ajout daté).
- Millésime : revenus 2025 / imposition 2026
- Référence : textes relus par le verificateur-fiscal le 2026-12-03 ; cas non sourcés **V150** (indivision successorale du conjoint ou partenaire survivant) ouvert et **V149** (source de l'écart de lecture) précisé dans `a-verifier-simulateur.md` ; D50
- Vérifié le : 2026-12-03 par verificateur-fiscal (textes) ; V150 : constat du moteur (696 € / 911 € avec quote-part 50 % ; 1 395 € / 212 € quote-part vide)
- Test : ParcoursTfPasseBTests, ParcoursTfCasOuvertsTests (V150), ParcoursTfVocabulaireTests (« profit » de nouveau mot de conseil sauf « au profit de », « au profit duquel » et « à son profit » ; « abattement » sauf dans le détail du maintien repris de Core) (Presentation) ; ParcoursTfAppTests, LiaisonsXamlTests, ParcoursAppTests (Architecture) ; CoquilleTests.La_version_est_0_30_0
- Nature : interface — aucun millésime publié modifié, aucun paramètre ni golden modifié ; fichier du foyer inchangé (contenus 1 à 3, aucun format nouveau) ; version 0.30.0

### 2026-12-03 — J32 (passe A) — Parcours par questions du module Location meublée, résultat en phrases, glossaire (interface)
- Valeur : aucune règle fiscale, aucun paramètre, aucun golden modifié. Parcours `Modules.Lmnp.Parcours` (régime de chaque personne, loyers et résultat déjà calculé écrits dans les cases de l'IR par l'interface neutre `ISaisieParcours` fournie par la coquille, questions par logement avec sélecteur, groupes répétables, frais de l'activité, déficits), résultat en phrases `Modules.Lmnp.Phrases` (montants lus, jamais recalculés), glossaire de 38 entrées (trois entrées communes, « Prélèvements sociaux » amendé), socle complété (type Texte, groupes répétables, lecture seule d'un champ, choix filtrés). Aucun code de calcul modifié ; le module expose des valeurs brutes à côté des valeurs formatées (aucun calcul nouveau).
- Millésime : revenus 2025 / imposition 2026
- Référence : textes du rapport du verificateur-fiscal du 2026-12-03 et de son erratum, mot pour mot ; cas non sourcé **V151** (taxe foncière déductible au réel : montant de l'avis ou taxe foncière seule) ouvert dans `a-verifier-simulateur.md` ; D50 (ajout du 2026-12-03, J32)
- Vérifié le : 2026-12-03 par verificateur-fiscal (textes) ; V151 : constat du module (3 240 € lecture retenue, 3 340 € lecture alternative)
- Test : ParcoursLmnpStructureTests, ParcoursLmnpSaisieTests, ParcoursLmnpGoldenTests (21 golden J15, 27 golden du module), ParcoursLmnpPhrasesTests, ParcoursLmnpGlossaireTests, ParcoursLmnpVocabulaireTests, ParcoursLmnpCoquilleTests, ParcoursLmnpCasOuvertsTests (V151) (Presentation) ; ParcoursTests, ParcoursSourcesTests, ResultatEnPhrasesTests, ModulesTests (Architecture)
- Nature : interface — aucun millésime publié modifié, aucun paramètre ni golden modifié ; fichier du foyer inchangé (contenus 1 à 3, aucun format nouveau) ; pas de changement de version (passe B : vues, branchement App, 0.31.0)

### 2026-12-03 — J32 (passe B) — Vue du parcours Location meublée, bascule, confirmation de suppression d'un logement, retouches du verificateur-fiscal ; version 0.31.0 (interface)
- Valeur : aucune règle fiscale, aucun paramètre, aucun golden modifié. Vue `VueParcoursLmnp` (sélecteur de logement, parties par personne, groupes répétables, zone « Je n'ai pas la durée », bouton de reprise existant, renvoi, lecture seule, glossaire, bloc des phrases) et cadre `VueCadreLmnp` (bascule « Vue experte » / « Parcours par questions », ouverture sur le parcours) ; vue experte inchangée ; nouvelle méthode `IDialogues.ConfirmerSuppressionLogement`. Retouches du verificateur-fiscal du 2026-12-03 : aides des questions et groupes sans aide, titres des parties et de la zone du sélecteur, textes de colonne, phrase du régime simplifié par colonne, L12 et L12b, I4b, libellé d'origine, noms de lecture seule, entrée « Prélèvements sociaux » (source : art. L136-6, I, a, b, c et f). Golden lmnp-res C5, C14 et C15 sortis du rejeu (« golden remplacé (D43) », comme `GoldenResultatLmnpTests.Remplaces`).
- Millésime : revenus 2025 / imposition 2026
- Référence : retouches du verificateur-fiscal du 2026-12-03 (mot pour mot) ; D50 (ajout du 2026-12-03, J32) ; V151 inchangé (ouvert)
- Vérifié le : 2026-12-03 par verificateur-fiscal (textes)
- Test : ParcoursLmnpPasseBTests, ParcoursLmnp{Structure,Saisie,Phrases,Glossaire,Vocabulaire,Golden}Tests, ParcoursIrGlossaireTests (Presentation) ; ParcoursLmnpAppTests, LiaisonsXamlTests, ModulesAppTests (Architecture)
- Nature : interface — fichier du foyer inchangé (contenus 1 à 3, aucun format nouveau) ; version 0.31.0

### 2026-12-03 — J32 (correctifs après reviewer) — précision sur les golden du module (interface)
- Ajout daté, sans réécrire l'entrée de la passe A : **24 golden du module** (et non 27) sont rejoués par les questions, car lmnp-res C5, C14 et C15 sont des golden remplacés (D43 : C5 par C9, C14 par C16, C15 par C17 ; `GoldenResultatLmnpTests.Remplaces`), exclus avec le motif « golden remplacé (D43) ». Aucune règle, aucun paramètre, aucun golden modifié. Correctifs d'interface : choix « Sans réponse » du régime, valeur courante toujours proposée, logement affiché stable, porte des autres immobilisations du bilan, déficits, conflit réel / réel déjà calculé refusé, source de I22.


### 2026-12-03 — J33 (étape 0) — sources d'aides et entrée de glossaire du parcours Location meublée corrigées (interface)
- Ajout daté ; **aucune règle ni aucun paramètre modifié**. Rapport du verificateur-fiscal du 2026-12-03, recopié mot pour mot.
- Sources d'aide : C6a = `BOI-BIC-AMT-20-40-10-20-20170301 § 60 ; D43` ; A5Nb, A5Ob, A5Pb = `… § 70 ; D43` ; C6b = `… § 60 ; D43` avec une aide réécrite (« Reprenez la ligne où votre comptable a rangé cette charge… ») ; A5Nc, A5Oc, A5Pc = même aide, `… § 70 ; D43` ; I22 = `D46 ; BOI-BIC-AMT-20-10-20120912 § 210 et 220`. Les identifiants de code (`AideChampsLmnp.*`) et le texte « lecture V119 » disparaissent des sources.
- Glossaire, « Immobilisation » : explication « Bien utilisé pendant un an ou plus… Le terrain ne s'amortit pas. » ; source `BOI-BIC-CHG-20-10-10-20141013 § 60 ; BOI-BIC-CHG-20-20-20-20120912 § 10, 60 et 140 ; BOI-BIC-CHAMP-40-20-20260819 § 58`.
- V151 : ajout daté dans `a-verifier-simulateur.md` (recherches sans issue, statut ouvert, aucun code).
- Vérifié le : 2026-12-03 par verificateur-fiscal ; Test : `AidesSansIdentifiantDeCodeTests`, `ParcoursLmnpStructureTests`, `ParcoursLmnpGlossaireTests` ; Nature : interface — fichier du foyer inchangé
- Ajout daté 2026-12-03 (retouche de l'orchestrateur) : aide de C6b et A5xc reformulée, « … prenez la ligne dont le nom correspond à la charge. » (sans « décrit le mieux ») ; sources inchangées.

### 2026-12-03 — J33 (étape 1) — foyers types fictifs ouverts d'un clic (interface)
- Ajout daté ; **aucune règle ni aucun paramètre modifié, aucun golden modifié**. Cinq exemples tirés de golden fictifs existants (`simulateur-j8-T02`, `tfp-S1391-12792-1391-1-part-rfr-12792-seuil-12-793`, `lmnp-guide-G1`, `simulateur-j15-L01`, `simulateur-j8-T04`) ; choix de l'orchestrateur sur rapport du verificateur-fiscal du 2026-12-03, titres et phrases mot pour mot.
- Résultats comparés sans tolérance aux golden : IINETIR 4313 et IREST 187 (T02) ; Total 216, MontantAPayer 216, Exoneration 927 (taxe foncière, art. 1391) ; résultat fiscal −300 et dotation déduite 2 430 (G1) ; IINETIR 2 704, IINET 3 634, NAPCRP 930 (L01) ; IRESTIR −1 269, IREST 1 911, PSNET 558 (T04). Les valeurs sont lues dans les golden par les tests, non recopiées.
- Vérifié le : 2026-12-03 (rapport du verificateur-fiscal) ; Test : `ExemplesGoldenTests` ; Nature : interface — fichier du foyer inchangé (contenus 1 à 3).

### 2026-12-03 — J33 (étape 2) — glossaire complet, recherche dans le glossaire, version 0.32.0 (interface)
- Ajout daté ; **aucune règle ni aucun paramètre modifié, aucun golden modifié** ; fichier du foyer inchangé. Entrées de glossaire recopiées mot pour mot du rapport du verificateur-fiscal du 2026-12-03 (sources admises : CGI, code de la sécurité sociale, BOFiP, brochure pratique IR 2026, simulateur officiel).
- Glossaire de l'IR : 11 entrées nouvelles (Plan d'épargne en actions (PEA), Valeurs mobilières, Revenus distribués, Revenu global, Recettes brutes (revenus fonciers), Chèque emploi service universel (CESU), Pajemploi, Allocation personnalisée d'autonomie (APA), Prestation de compensation du handicap (PCH), Avance immédiate du crédit d'impôt, Carte d'invalidité), plus les entrées communes (Plus-value ; Habitation principale, Micro-BIC, Régime réel, Déficit, Loueur en meublé non professionnel, Revenus soumis aux cotisations sociales venues des autres parcours). Glossaire de la taxe foncière : 7 entrées nouvelles (Cotisation (taxe foncière), Propriétés bâties, Taxe d'habitation sur les résidences secondaires, Usufruitier, Indivision, Bien commun (bien de communauté), Maintien d'une exonération) plus Pacs et BOFiP communes. Glossaire de la location meublée : 4 entrées nouvelles (Assiette (des prélèvements sociaux), Compte de résultat, Charges financières, Valeur nette comptable) plus Pacs, Habitation principale, Plus-value, BOFiP, Crédit d'impôt communes.
- « Crédit d'impôt » : explication élargie (emploi à domicile, garde des jeunes enfants, impôt déjà prélevé par la banque ; l'excédent est remboursé), source complétée de `BOI-IR-RICI-150-20-20260812 § 340`. « Composant » (location meublée) : explication et source corrigées (`CGI ann. II art. 15 bis, I et II (version en vigueur depuis le 2005-11-25) ; BOI-BIC-AMT-10-30-20-20130923 § 70`).
- Texte affiché : question I4 du parcours Location meublée, « le BOFiP » devient « la doctrine administrative (BOFiP) ».
- Vérifié le : 2026-12-03 par verificateur-fiscal ; Test : `GlossaireCouvertureTests`, `ParcoursIrGlossaireTests`, `ParcoursTfGlossaireTests`, `ParcoursLmnpGlossaireTests`, `RechercheGlossaireTests` ; Nature : interface — fichier du foyer inchangé.

### 2026-12-03 — J34 (étape 0) — V151 tranchée, aide de C2 et sixième foyer type (interface)
- Règle : en location meublée au régime réel, la taxe foncière déductible est le **montant total de l'avis**, taxe d'enlèvement des ordures ménagères et frais compris (3 240 sur le foyer fictif `lmnp-guide-G4`) ; lecture alternative écartée : taxe foncière seule, 3 340. TEOM refacturée au locataire : recette (loyers 7 300) et charge 700, résultat 3 340. Choix de Broly du 2026-12-03 ; décision sous D50 (docs/decisions.md), V151 close (docs/fiscal/a-verifier-simulateur.md). Aucun paramètre ni code de règle modifié.
- Texte affiché : aide et source de la question C2 du parcours Location meublée remplacées (CGI art. 39, 1, 4° ; BOI-BIC-CHG-40-30-20181003 § 1, 30 et 40 ; BOI-ANNX-000121-20210526 ; location nue : brochure pratique IR 2026, p. 350 et BOI-RFPI-BASE-20-50-20200506 § 100) ; aide de la vue experte inchangée.
- Foyers types : sixième exemple « Bilan du comptable seul » (module Location meublée, golden `lmnp-guide-G4` inchangé, résultat 3 240, 5NA 3 240) ; contenu embarqué `Contenus/bilan-comptable-seul.json` produit par le générateur.
- Vérifié le : 2026-12-03 par verificateur-fiscal (brochure p. 350 citée d'après le rapport J33, non relue) ; Test : `ParcoursLmnpStructureTests.J34_l_aide_de_C2_*`, `ExemplesGoldenTests`, `ExemplesTextesTests`, `OuvrirExempleTests` ; Nature : interface — fichier du foyer inchangé.

### 2026-12-03 — J34 (étape 1) — fermeture des fenêtres d'aide, libellé « Loyers de l'année », libellés du guide, version 0.33.0 (interface)
- Ajout daté ; **aucune règle ni aucun paramètre modifié, aucun golden modifié** ; fichier du foyer inchangé (clé « loyers » conservée).
- Texte affiché : libellé du champ des loyers de la vue experte du module Location meublée, « Loyers (facultatif) » devient « Loyers de l'année » (vide = 0, aide inchangée sur le fond). Guide `docs/guide/guide-lmnp.md` : libellés alignés sur l'écran (Loyers de l'année, Charges, Immobilisations du bien, Période de location, Durée d'amortissement (années), champs de la zone « Je n'ai pas la durée », en-têtes de tableaux) ; renvoi au parcours par questions.
- Interface : le bouton « Fermer » et Échap ferment les fenêtres d'aide non modales (Location meublée et Taxe foncière).
- Vérifié le : sans objet (aucune source fiscale nouvelle) ; Test : `FermetureFenetresAppTests`, `GuideLmnpLibellesTests`, `ModuleLmnpFacultatifTests` ; Nature : interface — fichier du foyer inchangé.

### 2026-12-03 — J36 (étape 2b) — écran de relecture et application d'un document importé, version 0.34.0 (interface)
- Ajout daté ; **aucune règle ni aucun paramètre fiscal modifié, aucun golden modifié** ; fichier du foyer inchangé octet pour octet (la marque « importé, à vérifier » n'est jamais enregistrée).
- Interface : écran de relecture générique d'un document décrit par un descripteur (valeur trouvée modifiable, repère lu et page, confiance, ancienne valeur, case « Retenir »), confirmation de chaque remplacement d'une valeur non vide avant écriture, marque « importé, à vérifier » visible dans la vue experte et dans le parcours IR, levée à la première modification. Aucune entrée de menu : aucun descripteur réel avant J37.
- Lecture : un renvoi « (n) » n'est jamais un montant ; une ligne « même ligne » qui porte plusieurs montants lisibles à droite du libellé est ambiguë (candidats montrés) ; occurrences concordantes d'origines différentes : confiance la plus basse ; accents décomposés (U+0300 à U+036F) retirés par la normalisation ; JSON des descripteurs en casse stricte ; titre obligatoire du descripteur.
- Vérifié le : sans objet (aucune source fiscale nouvelle) ; Test : `RelectureImportTests`, `ImportDocumentTests`, `MarqueImporteParcoursTests`, `MoteurLectureTests`, `RelectureAppTests` ; Nature : interface — fichier du foyer inchangé.

### 2026-12-07 — J37 (étape 1) — lecture des chiffres sans correspondance Unicode, empreinte format 5 (interface, D55)
- Ajout daté ; **aucune règle ni aucun paramètre fiscal modifié, aucun golden modifié** ; fichier du foyer inchangé ; version inchangée (0.34.0). Précédents : D34 (liste blanche), D54 (format 4).
- Lecture : quand la police d'un montant n'a pas de table ToUnicode ou qu'elle ne couvre pas tous les codes (PdfPig rend alors le code brut : caractère de contrôle, ou chiffre imprimable faux), l'extraction ne garde le texte que s'il est une traduction connue de la police (échec fermé), sinon lit le nom du glyphe dans le programme de police intégré
  (table « post » du TrueType) et ne retient que les noms standard des chiffres et de la ponctuation des nombres (zero à nine, comma, period, space, hyphen, minus, Euro). Tout autre glyphe devient U+FFFD (rien n'est deviné) ; un mot qui en contient n'est jamais passé comme un
  jeton sans chiffre par le moteur de lecture (valeur « illisible », jamais « lue ») ; un document dont des glyphes restent non résolus est refusé (motif `GlyphesIllisibles`, message fixe : saisir les montants à la main ; pas d'OCR, D53).
- Empreinte format 5 : bloc « Polices » en fin d'empreinte (alias « police N », famille générique, type, ToUnicode, nombre de glyphes distincts non résolus, nombre de noms de glyphe, jamais écrits, présence de glyphes sans nom), sans séquence de glyphes ni nom de police non standard ; les marqueurs `{police=…}` du corps portent le même alias.
- Vérifié le : sans objet (aucune source fiscale nouvelle) ; Test : `PoliceSansUnicodeTests`, `NomsGlyphesStandardTests`, `EmpreintePolicesTests`, `FormatEmpreinteTests`, `ValeursPiegesTests`, `MoteurLectureTests`, `ImportDocumentTests` ; Nature : interface — fichier du foyer inchangé.

### 2026-12-07 — J37 (étape 2a) — descripteur de la liasse 2033 (2033-B et 2033-C), pages logiques, sections, contrôles signés (interface, D56 adoptée)
- Ajout daté ; **aucune règle fiscale ni aucun paramètre fiscal modifié, aucun golden figé modifié** ; fichier du foyer inchangé ; version inchangée (0.34.0). Précédents : D53 (cadrage et descripteurs), D55 (étape 1).
- Premier descripteur réel `Documents/Descripteurs/liasse-2033-2026.json` (id `liasse-2033-2026`, version 1, module Location meublée, inscrit à la liste publiée figée du registre, SHA-256 `D6C66181…4174`) : **formulaire 2033-SD 2026 (cerfa 15948*08)**, p. 2 (2033-B, compte de résultat simplifié) et p. 3 (2033-C, immobilisations et amortissements), notice 2033-NOT-SD 2026 (n° 50448#28) ; libellés et codes de ligne repris du formulaire (référence cerfa et code pour chaque synonyme officiel, date 2026-12-07, consultée par le verificateur-fiscal le 2026-12-07) ; synonymes `ConstateSurEmpreinte` (date 2026-12-07) pour les écarts d'une empreinte de document : « Bénéfice ou perte » (310), « Installations générales, aménagements divers » (540 et 542). Quatre postes cibles : 420 terrain et 430 construction (cadre I, valeur brute en début d'exercice), 570 total des amortissements en début d'exercice, 522 dotation de la construction (cadre II) ; 53 postes de contrôle seul (2033-B : 27 lignes ; 2033-C : 26 cases) ; 11 contrôles (232, 264, 270, 310, 570, 572, 576, 526, 426, 436 ; 572 = 254 informatif). Millésime : édition « 2033-B-SD 2026 » et « 2033-C-SD 2026 » et année de clôture lue sous « N clos le » (jj/mm/aaaa) = 2025, toutes obligatoires.
- Lectures retenues (cas V152 à V155 de `a-verifier-simulateur.md`) : millésime double (V152), contrôle informatif 572 / 254 (V153), égalités non imprimées avec tolérance d'arrondi ⌊(n + 1) / 2⌋ euros (V154), case vide de la 2033-B = 0 (V155). Seules les égalités 270 et 310 sont imprimées par le formulaire.
- Moteur : pages logiques (une page physique retenue si tous ses repères y sont, exactement une fois), sections (cadre I / cadre II), règle « libellé + colonne confirmée par le code de ligne » avec repli par la colonne (valeur « à vérifier »), postes de contrôle seul (sans champ cible, montrés en relecture sans être applicables), contrôles signés avec tolérance et contrôles informatifs ; le refus `GlyphesIllisibles` ne porte que sur les pages retenues.
- Vérifié le : 2026-12-07 par verificateur-fiscal (formulaire et notice) ; Test : `LiasseLectureTests`, `GoldenLiasseTests` (golden `golden-liasse-2033-2026.json`, `"FoyerFictif": true`), `LecteurDescripteurPagesTests`, `RegistreDescripteursTests`, `RelectureLiasseTests` ; Nature : interface — fichier du foyer inchangé.

### 2026-12-07 — J37 (étape 2b) — import de la liasse 2033 dans le module Location meublée (interface, amendement 2b de D56)
- Ajout daté ; **aucune règle fiscale ni aucun paramètre fiscal modifié, aucun golden existant modifié, descripteur `liasse-2033-2026` (version 1) inchangé** ; fichier du foyer inchangé (octet pour octet identique à la même saisie à la main) ; version inchangée (0.34.0).
- Le module Location meublée est la cible du descripteur : `lmnp.terrain.valeurOrigine` (420), `lmnp.construction.valeurOrigine` (430), `lmnp.bien.cumulComptable` (570, total du cadre II), `lmnp.construction.dotationAnneePleine` (522) ; les 53 autres postes restent de contrôle seul. La liasse est établie par entreprise : la relecture demande le logement visé et la confirmation « Cette liasse ne concerne que ce logement » (rien n'est réparti). Conditions : une seule immobilisation Terrain (resp. Construction) dans le logement ; 522 seulement si 524 = 0, 434 = 0 et mise en service au plus tard le 01/01/2025, toujours « à vérifier » ; 570 « à vérifier » si 510 / 512 non nuls (V157) ou 540 / 560 non nuls pour un logement à terrain et construction seuls (V162) ; échec fermé : 570 « à vérifier » si l'un des postes 510, 512, 540, 560 n'est pas lu. L'import n'écrit jamais la durée, la date de mise en service, les frais, le stock différé (art. 39 C) ni les déficits.
- Marque « importé, à vérifier » dans la vue experte et le parcours du module (levée à la première modification, jamais enregistrée) ; bouton « Importer une liasse 2033 (PDF)… » dans l'onglet Biens ; confirmation de chaque remplacement (socle).
- Lectures retenues (cas V156 à V162 de `a-verifier-simulateur.md`) : millésime et colonnes (V156), amortissement de terrain (V157), logement unique confirmé (V158), dotation d'une année pleine (V159), composants (V160), colonne de réévaluation (V161), cumul sur le total (V162).
- Vérifié le : sans objet (aucune source fiscale nouvelle) ; Test : `ImportLiasseLmnpTests`, `GoldenImportLiasseG4Tests` (golden `golden-import-liasse-g4.json`, `"FoyerFictif": true`), `RelectureAppTests`, `LiaisonsXamlTests` ; Nature : interface — fichier du foyer inchangé.

### 2026-12-07 — J37 (étape 3) — version 0.35.0, bouton de reprise conservé, guide LMNP précisé (interface)
- Preuve par tests de caractérisation que la reprise des cases calculées du module Location meublée vers l'IR n'est pas automatique au régime réel ; bouton « Reprendre dans le module IR » conservé ; phrase ajoutée à l'étape 11 du guide LMNP.
- Ajout daté ; **aucune règle fiscale ni aucun paramètre fiscal modifié, aucun golden modifié** ; fichier du foyer inchangé ; version 0.35.0 (0.34.0 auparavant).

### 2026-12-08 — J38 (étape 1) — descripteur de l'avis de taxe foncière 2026 (propriétés bâties), lecture par colonnes (interface, D57)
- Ajout daté ; **aucune règle fiscale ni aucun paramètre fiscal modifié, aucun golden existant modifié** ; descripteur `liasse-2033-2026` (version 1) et son SHA-256 `D6C66181…4174` intacts ; fichier du foyer inchangé ; version inchangée. Entrée d'interface : le descripteur ne porte que des **libellés repères** (intitulés), jamais un montant, un taux ni une règle de calcul. Aucune source fiscale nouvelle.
- Descripteur `Documents/Descripteurs/avis-taxe-fonciere-2026.json` (id `avis-taxe-fonciere-2026`, version 1, module Taxe foncière, millésime revenus 2025 / avis 2026, inscrit à la liste publiée figée du registre, SHA-256 `0CE0CC61…E8C8`) : 25 postes (20 cibles aux clés provisoires `tf.<collectivité>.base | tauxPourcent | cotisationAvis`, `tf.teom.*`, `tf.totalAvis`, `tf.montantAPayerAvis`, **branchées à l'étape 2** ; 5 de contrôle seul : total des cotisations, frais de gestion, trois lignes de dégrèvement), un tableau à sept colonnes, une section « Propriétés bâties », un contrôle de somme.
- **Provenance des libellés (réserve de D57)** : aucune notice officielle lisible ; les intitulés viennent du relevé fait par le propriétaire d'un avis réel (hors dépôt, intitulés seulement, 2026-12-08) ; nouvelle origine de synonyme `ReleveSurAvisReel` (référence obligatoire, jamais « officielle »). La brochure impôts locaux 2026 n'est pas une source admise.
- Lectures retenues (cas V163 à V168 de `a-verifier-simulateur.md`) : contrôle base × taux à ± 1 € (V163), somme des cotisations égale au total, colonnes vides pour zéro (V164), colonne « Taxes spéciales » toujours « à vérifier » (V165), « Montant de votre impôt » « à vérifier » et dégrèvements (V166), un seul bien et frais non répartis (V167), attribution des nombres aux colonnes par leur position, libellés relevés (V168).
- Moteur et modèle (extensions sans effet sur la liasse) : tableaux par colonnes (en-têtes situés par le centre de leur libellé, zone de chaque colonne à mi-chemin des centres voisins, nombre attribué par sa position, jamais par son rang ; à moins de 3 points d'une frontière : ambigu) ; règle « cellule de tableau » (libellé de ligne entier, jamais un préfixe) ; règle « sous le libellé » ; ligne ou colonne **vide** (sans valeur et sans erreur) ; pages logiques facultatives ; fin de section facultative ; blocs « par bien » (plus d'un bloc à valeurs : refus `PlusieursBiens`, rien n'est lu) ; termes vides d'un contrôle valant 0 ; année lue rapportée dans le refus de millésime ; un repère de page peut libeller un poste de la même page.
- Adaptateur `Import/Avis/LectureAvisTaxeFonciere` : valeurs typées (clé provisoire, valeur, niveau lu / à vérifier / ambigu / non trouvé, motif, page), contrôles internes affichés (jamais enregistrés), rappels (revenu net 1388, frais non répartis, taxe additionnelle d'Île-de-France, part incitative, champs du foyer non importés). Ne branche aucun module.
- Vérifié le : sans objet (aucune source fiscale nouvelle) ; Test : `AvisTaxeFonciereLectureTests`, `LectureAvisTaxeFonciereTests`, `GoldenAvisTaxeFonciereTests` (golden `golden-avis-taxe-fonciere-2026.json`, `"FoyerFictif": true`), `LecteurDescripteurTableauxTests`, `DescripteurAvisTaxeFonciereTests`, `RegistreDescripteursTests` ; Nature : interface — fichier du foyer inchangé.

### 2026-12-08 — J38 (étape 2) — import de l'avis de taxe foncière dans le module Taxe foncière, version 0.36.0 (interface, D57)
- Ajout daté ; **aucune règle fiscale ni aucun paramètre fiscal modifié, aucun golden existant modifié** ; descripteurs `liasse-2033-2026` (SHA-256 `D6C66181…4174`) et `avis-taxe-fonciere-2026` (SHA-256 `0CE0CC61…E8C8`) intacts ; Core non touché ; fichier du foyer inchangé (octet pour octet, test) ; version 0.36.0 (0.35.1 auparavant). Aucune source fiscale nouvelle : le comparatif réutilise le moteur de calcul existant (`CalculTaxeFonciere`) sur une copie du module.
- Branchement du descripteur `avis-taxe-fonciere-2026` au module Taxe foncière (cible `CibleImportTaxeFonciere`, hors de l'espace du module, D40) : 20 postes écrits après relecture et confirmation de chaque remplacement (base, taux, cotisation lue des cinq collectivités du descripteur ; taux, base et cotisation lues de la TEOM ; total lu ; montant à payer lu) ; **jamais écrits** : revenu net de l'art. 1388, frais de gestion par catégorie, part incitative, taxe additionnelle d'Île-de-France, zone « Ma situation » ; marque « importé, à vérifier » (levée à la première modification et au chargement, jamais enregistrée) ; bouton dans la vue experte et dans le parcours par questions.
- Comparaison des montants lus au recalcul du module, sur une copie, affichée en relecture (jamais enregistrée) : montant de votre impôt, montant à payer (un écart les met « à vérifier »), total des frais (contrôle seul) ; sans revenu net saisi : « non évaluable, saisissez le revenu net » ; lecture alternative de V132 affichée à titre d'information sans trancher. Lectures retenues : cas **V169 à V174** de `a-verifier-simulateur.md`.
- Retouches de l'étape 1 : le « bloc 0 » avant la première adresse ne compte plus comme un bien ; plus de contrôle base × taux « non évaluable » pour une colonne dont aucune valeur n'est servie ; double appel de l'association « même ligne » supprimé (refactor).
- Vérifié le : sans objet (aucune source fiscale nouvelle) ; Test : `ImportAvisTaxeFonciereTests`, `GoldenImportAvisTaxeFonciereTests` (golden `golden-import-avis-taxe-fonciere-2026.json`, `"FoyerFictif": true`, double calcul indépendant), `ModuleTaxeFonciereImportTests`, `AdaptationDocumentAvisTaxeFonciereTests`, `RetouchesAvisTaxeFonciereTests`, `ImportAvisTaxeFonciereAppTests`, `CoquilleTests.La_version_est_0_36_0` ; Nature : interface — fichier du foyer inchangé.


### 2026-12-08 — J38b (étape 3) — contrôle base × taux : tolérance déduite de la précision du taux imprimé, motif du nombre à droite de la dernière colonne, version 0.36.1 (interface, D57)
- Aucun paramètre ni règle fiscale (aucun effet sur un montant de taxe) : contrôle de cohérence affiché seulement. Tolérance du contrôle « cotisation ≈ base × taux » : 0,5 € + base × 0,5 × 10^(−d) / 100, d = décimales du texte lu du taux, borne incluse (D57, ajouts du 2026-12-08 ; V175 amende V163). Verdict changé : base 1 000, taux « 20,00 », cotisation 201 (tolérée à 1 € avant) est signalée.
- Un nombre lu à droite de la dernière colonne du tableau met « à vérifier » les valeurs lues de sa ligne, avec une phrase explicite.
- Vérifié le : sans objet (aucune source fiscale nouvelle) ; Test : `ToleranceEtMotifsAvisTaxeFonciereTests`, `LectureAvisTaxeFonciereTests.Base_fois_taux_retrouve_la_cotisation_a_l_arrondi_pres`, `CoquilleTests.La_version_est_0_36_1`.

### 2026-12-08 — J39 (étape 0.2) — contrôle base × taux : motif propre quand le texte imprimé du taux n'a pas été conservé (interface, D57)
- Aucun paramètre ni règle fiscale : seul le motif affiché change. Taux, base et cotisation lus mais texte imprimé du taux absent : motif « contrôle base × taux non évaluable : le texte imprimé du taux n'a pas été conservé, sa précision est inconnue » (jusqu'ici : « l'une des trois valeurs manque », faux). Valeur manquante : motif inchangé.
- Vérifié le : sans objet ; Test : `ToleranceEtMotifsAvisTaxeFonciereTests` (`Un_taux_lu_dont_le_texte_imprime_manque_a_un_motif_propre_...`, `Une_valeur_manquante_garde_son_motif_...`).

### 2026-12-08 — J39 (étape 1, passe A) — descripteur et adaptateur de lecture de l'avis d'impôt sur le revenu (interface, D58)
- Aucun paramètre ni règle fiscale : descripteur `avis-impot-revenu-2026` (version 1, module IR, revenus 2025, SHA-256 E15188E0…5C18, inscrit à la liste publiée figée) et adaptateur `LectureAvisImpotRevenu` ; aucun écran, aucune cible d'import, aucune version nouvelle (passe B). Lus : revenu fiscal de référence, déficits par année d'origine (ligne « … de l'année Y »), plafond d'épargne retraite par déclarant, deux taux imprimés (contrôle seul, jamais comparés) ; jamais lus : impôt, nombre de parts, détail des revenus, taux de prélèvement à la source (non imprimé).
- Millésimes : avis des revenus 2025 (RFR proposé au module Taxe foncière en passe B ; déficits et plafond hors millésime, jamais applicables) ; avis des revenus 2024 (seuls les reports sont applicables : déficits 2015 à 2024 → 5GA à 5GJ, plafond des cotisations versées en 2025 → 6PS / 6PT, toujours « à vérifier ») ; toute autre année refusée par une phrase qui cite l'année lue et les années admises. Origine des libellés : `ReleveSurAvisReel` (empreinte de l'avis IR revenus 2025, relevé du 2026-12-08), jamais « Officiel ».
- Moteur de lecture : nouvelle lecture libre d'une section (`MoteurLecture.LireSection`) pour les libellés à mot masqué et les lignes en nombre variable ; aucune règle d'avis dans le moteur ; refus de millésime des autres descripteurs inchangé.
- Cas à vérifier : V176 à V182 (`docs/fiscal/a-verifier-simulateur.md`, « Cas de D58 »).
- Vérifié le : sans objet (aucune source fiscale nouvelle ; FAQ impots.gouv.fr du taux moyen et marginal consultée le 2026-12-08, V179) ; Test : `DescripteurAvisImpotRevenuTests`, `LectureLibreSectionTests`, `LectureAvisImpotRevenuTests`, `ReglesAvisImpotRevenuTests`, `RefusEtAiguillageAvisImpotRevenuTests`.

### 2026-12-08 — J39 (étape 1, passe B, et étape 3) — import de l'avis d'impôt sur le revenu dans les modules, version 0.37.0 (interface, D58)
- Aucun paramètre ni règle fiscale du calcul : branchement de l'adaptateur de la passe A. Nouvelle commande « Importer un avis d'impôt (PDF)… » du module Impôt sur le revenu (barre de la vue cadre, vue experte et parcours par questions), cible d'import `CibleImportAvisImpotRevenu` (hors des espaces des modules, D40, composée par la coquille). Avis des revenus 2024 : déficits dans 5GA à 5GJ et plafonds dans 6PS / 6PT, marque « importé, à vérifier », confirmation de chaque remplacement. Avis des revenus 2025 : RFR proposé au champ « Revenu fiscal de référence » de la zone « Ma situation » du module Taxe foncière (jamais le nombre de parts, l'impôt, les taux) ; comparaison du RFR lu au RFR calculé par le module IR en contrôle de la relecture (jamais enregistrée). Aucune écriture dans le module Location meublée.
- Le refus d'un avis par l'import de la déclaration (J13) renvoie désormais vers cette commande (la référence à la décision D7 disparaît du message).
- Version 0.37.0.
- Cas à vérifier : V183 (RFR de l'avis comparé au RFR du module, égalité stricte), V184 (RFR de l'avis des revenus 2025 proposé au champ des revenus 2025 de la taxe foncière), V185 (valeur lue proposée en cas d'écart) ; V176 à V182 inchangés.
- Vérifié le : sans objet (aucune source fiscale nouvelle) ; Test : `ImportAvisImpotRevenuTests`, `ComparaisonRfrAvisImpotRevenuTests`, `DocumentRelectureAvisImpotRevenuTests`, `GoldenImportAvisImpotRevenuTests` (golden `golden-import-avis-impot-revenu-2024.json`), `ImportAvisImpotRevenuAppTests`, `CoquilleTests.La_version_est_0_37_0`.

### 2026-12-08 — J39 (étape 2) — import de la déclaration : cases de location meublée (série 5) à la forme réelle, fenêtre de revue (interface, D53 choix 9)
- Aucun paramètre ni règle fiscale : l'import de la déclaration (J13) lisait déjà les cases de la série 5 du catalogue depuis J15 (D42) ; J39 étape 2 ajoute des tests de garde sur la forme réelle des lignes du récapitulatif (« - Déclarant 1 : N », mot quelconque après le tiret de 5WE, année dans le libellé de 5GH à 5GJ, ligne d'identification et blocs de détail non lus), vérifie que le module Location meublée (au réel) n'est jamais écrit, et que 5CD, 5DD, 5FD, 5CF, 5CI, 5CM restent « code non reconnu » (valeur ni affichée ni conservée).
- Aucun défaut de lecture constaté : aucune correction de calcul. Commentaire périmé de `LireCase` corrigé.
- Interface : la fenêtre de revue de l'import de la déclaration (`FenetreRevueImport`) n'avait pas de zone défilante ; une seule zone défilante verticale (en-tête et lignes, `ItemsControl` à colonnes partagées à la place de la grille de données), barre des boutons fixe, taille initiale 1000 × 620, minimum 720 × 380, redimensionnable. Liaisons et textes inchangés.
- Refactor de la passe B : textes de la cible de l'avis d'impôt qui nomment la taxe foncière ou le RFR recalculé déplacés de `Modules/Ir/TextesImportAvisImpotRevenu` vers `Modules/TextesCibleImportAvisImpotRevenu` (aucun changement de texte) ; test d'architecture : aucun espace de module ne dépend d'une cible d'import.
- Cas à vérifier : V186 (montant sous le code 6PS = plafond de la case).
- Vérifié le : sans objet (aucune source fiscale nouvelle ; codes de la 2042 C PRO 2026 transmis par le vérificateur, simulateur officiel, 2026-12-08) ; Test : `AnalyseDeclarationFormeReelleTests`, `ImportDeclarationLocationMeubleeTests`, `FenetreRevueImportStructureTests`, `ModulesTests`.

### 2026-12-08 — J39b (parties 1 et 2) — nombre de parts, impôt net et impôt dû de l'avis d'impôt sur le revenu, version 2 du descripteur (interface, D53 choix 7, D58)
- Aucun paramètre ni règle de calcul fiscal : lecture seule de l'avis. Descripteur `avis-impot-revenu-2026` **version 2** (SHA-256 927D1DD5…FAEE) ajouté à côté de la version 1 (E15188E0…5C18, intacte, figée) : sections `situation` (de « Impôt sur les revenus de » à « Détail des revenus » exclu), `detail` (« Détail des revenus ») et `recapitulatif` (« de votre avis », page de synthèse) ; la lecture ne voit que la version la plus récente de chaque identifiant (`RegistreDescripteurs.Tous`), les versions publiées restent embarquées et inscrites à la liste figée (`ToutesLesVersions`). Libellés relevés par Broly sur son avis (copie hors dépôt, non sourcée officiellement : réserve) ; aucun autre descripteur ni golden modifié.
- Moteur : `LigneLibre.Abscisses` (abscisse de chaque jeton, ajout rétrocompatible).
- Nombre de parts : lu par sa position (zone centrée sur x ≈ 497, constante calibrée sur un seul avis, réserve), proposé au champ « Nombre de parts » de la zone « Ma situation » de la Taxe foncière (`tf.situation.parts`) pour un avis des revenus du millésime, comparé aux parts du module Impôt sur le revenu (jamais enregistré) ; avis des revenus précédents : non applicable. Entiers de la rangée : montrés « à vérifier », ni écrits ni comparés. Impôt net (colonne « Total » du détail) et impôt dû (page 3) : valeurs de contrôle seul, égalité stricte entre elles, aucune comparaison au recalcul (périmètre non établi par une source admise).
- Cas à vérifier : V187 (impôt net et impôt dû), V188 (nombre de parts).
- Vérifié le : sans objet (aucune source fiscale nouvelle ; fiche du verificateur-fiscal du 2026-12-08 : composition de l'impôt, format des parts et sens des colonnes non établis par une source admise) ; Test : `DescripteurAvisImpotRevenuVersion2Tests`, `RegistreDescripteursTests`, `PartsEtImpotNetAvisImpotRevenuTests`, `ImportPartsAvisImpotRevenuTests`, `ComparaisonRfrAvisImpotRevenuTests`, `LectureLibreSectionTests`.

### 2026-12-08 — J39b (partie 2) — version 3 du descripteur de l'avis d'impôt sur le revenu (fin de section « première occurrence »), réserve des taux (interface, D58)
- Aucun paramètre ni règle de calcul fiscal : lecture seule de l'avis. Descripteur `avis-impot-revenu-2026` **version 3** (SHA-256 4B1C35E6…8C92) ajouté à côté des versions 1 (E15188E0…5C18) et 2 (927D1DD5…FAEE), intactes et figées : seule la section « plafond » change (`"finPremiere": true`). Raison : sur l'avis des revenus 2024 reconstitué d'après les positions relevées par Broly, la phrase d'explication d'un taux (« Le taux … d'imposition … du taux de prélèvement à la … ») reprend les mots du repère de fin « PRELEVEMENT A LA » : le repère était présent sur deux lignes, la section ambiguë, les deux plafonds « non trouvés » (version 2 : constat par test). `RegistreDescripteurs.Tous()` ne rend que la version 3.
- Modèle et moteur : `SectionDePage.FinPremiere` (JSON `finPremiere`, faux par défaut, refusé sans repère de fin) : la fin de section est la première ligne **sous le début** qui porte le repère ; les lignes au-dessus du début et les suivantes sont ignorées. Les autres sections et les descripteurs publiés ne changent pas de comportement.
- Réserve des deux taux imprimés (V179) : motif remplacé (« libellés copiés par Broly, non sourcés officiellement ; définition du taux moyen contradictoire entre FAQ et avis : jamais comparé ni saisi : à vérifier ») ; l'ordre moyen puis marginal est celui confirmé par Broly (copie non sourcée officiellement), le mot masqué du libellé n'est pas deviné (repère d'identité : « Taux … d'imposition »).
- Avis des revenus 2024 : aucun autre écart de mise en page constaté sur le PDF fictif reconstitué (signe collé au montant, points collés, impôt dû à l'année au milieu, trois déficits) ; V178 mis à jour.
- Vérifié le : sans objet (aucune source fiscale nouvelle ; positions et libellés copiés par Broly, non sourcés officiellement) ; Test : `AvisImpotRevenu2024Tests`, `DescripteurAvisImpotRevenuVersion3Tests`, `LectureLibreSectionTests`, `LecteurDescripteurTableauxTests`, `RegistreDescripteursTests`, `LectureAvisImpotRevenuTests`.

### 2026-12-09 — J40 (étape 1) — lecture des pages de bilan et de compte de résultat d'un cabinet, descripteur `bilan-cabinet-2026`, contrôles croisés avec la liasse (interface, D59)
- Aucun paramètre ni règle de calcul fiscal : lecture seule de pages de cabinet, aucune valeur appliquée au module Location meublée (étape 2). Descripteur `bilan-cabinet-2026` **version 1** (SHA-256 A025373F…FE66), module Location meublée, 13 postes (3 champs cibles provisoires `lmnp.cabinet.terrainBrut`, `lmnp.cabinet.constructionsBrut`, `lmnp.cabinet.dotationAmortissements`, jamais branchés ; 10 postes de contrôle seul), 1 contrôle informatif (brut − amortissements = net de la ligne Constructions) ; descripteur `liasse-2033-2026` version 1 (SHA-256 D6C66181…4174) et tous les autres descripteurs, golden et paramètres inchangés.
- Provenance : libellés **constatés sur l'empreinte d'un bilan réel de 33 pages** (formes seulement, hors dépôt, mots masqués non reproduits, relevé du 2026-12-09, origine `ConstateSurEmpreinte`), complétés par la fiche du verificateur-fiscal du 2026-12-09 (formulaires 2050-SD à 2053-SD 2026, cerfa 15949*08 : libellés « Impôts, taxes et versements assimilés » et « Sur immobilisations : dotations aux amortissements », ligne GA, origine `Officiel`). Réserve générale du descripteur : « mise en page d'un seul cabinet, non sourcée » ; toute valeur lue est au plus « à vérifier ».
- Modèle et moteur (ajouts rétrocompatibles, descripteurs publiés inchangés) : repère de page « ligne entière » (`reperesLigneEntiere`), page qui suit immédiatement une autre (`suitDe`), réserve générale (`reserve`), hauteur maximale sous le libellé du millésime (`hauteurMax`, 16 points pour la date de clôture du bilan actif, 12 par défaut), pages retenues exposées (`PagesRetenues`), groupe de 1 à 3 chiffres débordant à gauche de la zone des valeurs d'un tableau rattaché à ses valeurs (V198), nom de glyphe « uni202F » ajouté aux noms résolus par le repli D55 (espace fine insécable, séparateur de milliers) ; D55 couvrait déjà le reste de la forme d'une ligne de soldes intermédiaires (chiffres de noms zero à nine et comma, séparateur d'une police à ToUnicode).
- Adaptateur `LectureBilanLmnp` : liasse et cabinet lus séparément (le moteur refuse un document que plusieurs descripteurs reconnaissent) ; quatre issues (liasse seule, liasse et cabinet, cabinet seul, aucun des deux : phrase fixe) ; période de la page de garde exposée (civile de 12 mois, autre, non lue) ; quatre contrôles croisés (résultat de l'exercice = ligne 310 ; produits, charges, dotations = lignes 232, 264, 254 « en principe »), tolérance 1 €, jamais enregistrés, aucune valeur de la liasse rétrogradée.
- Cas à vérifier : V189 à V199 (`docs/fiscal/a-verifier-simulateur.md`, « Cas de D59 »), tous « ouvert ».
- Vérifié le : 2026-12-09 (fiche du verificateur-fiscal) ; Test : `BilanCabinetLectureTests`, `LectureBilanLmnpTests`, `AiguillageBilanLmnpTests`, `MoteurLectureCabinetTests`, `LectureChiffresSigTests`, `LecteurDescripteurCabinetTests`, `DescripteurBilanCabinetTests`, `RegistreDescripteursTests`, `GoldenBilanCabinetTests`.

### 2026-12-09 — J40 (étape 2) — valeurs du bilan de cabinet reprises dans le module Location meublée, création du logement depuis l'import, version 0.38.0 (interface, D59)
- Aucun paramètre ni règle de calcul fiscal ; aucun golden existant, descripteur publié (`bilan-cabinet-2026` v1, `liasse-2033-2026` v1) ni fichier du foyer modifié ; Core non touché. Le fichier du foyer est celui de la même saisie faite à la main.
- **Bilan de cabinet sans liasse** (avec liasse : rien ne change, les valeurs du cabinet restent de contrôle seul) : trois valeurs applicables, toujours « à vérifier » avec la réserve du descripteur : Terrains brut → valeur d'origine de l'unique « Terrain (non amorti) » ; Constructions brut → valeur d'origine de l'unique « Construction », seulement sans aucune immobilisation « Agencements, installations, travaux » (sinon non cochable ; même cochable, rappel du regroupement possible, V200) ; dotation aux amortissements → « Dotation d'une année pleine » de la zone « Je n'ai pas la durée », seulement si la période de la garde est l'exercice civil de 12 mois, la construction est en service au plus tard le 01/01/2025, le logement n'a qu'une immobilisation amortissable et aucun des deux cumuls n'est saisi (V201). Le cumul au 31/12/2024 n'est jamais tiré du bilan (V202) ; la durée n'est jamais écrite. Les champs cibles du descripteur sont inchangés (JSON identique) : l'adaptateur de lecture les conserve pour le cabinet seul et les retire quand une liasse est lue.
- **Création du logement** : le message « Créez d'abord le logement… » avant le sélecteur de PDF est retiré ; sans logement, le choix propose « Nouveau logement » et une zone « Nom du nouveau logement » (obligatoire, saisi par l'utilisateur, accepté par la même validation que le libellé d'un bien) ; le logement est créé au clic sur « Appliquer », après les confirmations, par la fabrique du bouton « Ajouter un bien », sans aucune immobilisation (V204) ; « Annuler » ne crée rien. Bouton de l'onglet Biens : « Importer une liasse ou un bilan (PDF)… ». Version 0.38.0.
- Cas à vérifier : V200 à V204 (`docs/fiscal/a-verifier-simulateur.md`), tous « ouvert ».
- Vérifié le : sans objet (aucune source fiscale nouvelle ; règles de D59, fiche du verificateur-fiscal du 2026-12-09) ; Test : `ImportBilanCabinetLmnpTests`, `CreationLogementImportTests`, `GoldenImportBilanCabinetG4Tests`, `FenetreRelectureStructureTests`, `LectureBilanLmnpTests`, `LiasseLectureTests`.

### 2026-12-09 — J51 (passe A, moteur) — complément au millésime revenus 2025 : rattachement d'un enfant majeur (cases J et N), pension alimentaire perçue 1AO (D61)
- **Raison** : le rattachement d'un enfant majeur (cases J et N de la déclaration) n'était pas modélisé et avait été écarté en J9 ; le millésime publié n'est pas modifié (aucun paramètre ni golden existant touché), la règle et ses paramètres sont **ajoutés** dans un nouveau fichier, comme complément.
- **Règle ajoutée** (fiche du verificateur-fiscal du 2026-12-09) : conditions d'âge au 1er janvier de l'année des revenus (CGI art. 6-3 ; BOFiP BOI-IR-LIQ-10-10-20-20160229 § 100 ; brochure IR 2026, « Situation du foyer » p. 82 : nés du 1.1.2004 au 31.12.2006, étudiants du 1.1.2000 au 31.12.2006) ; né en 2007 : mineur, case F ; célibataire infirme : à charge (art. 196, case F ou G), refusé en J ; un enfant marié ou chargé de famille (case N) est rattachable si l'un des deux conjoints remplit la condition d'âge, ou l'infirmité. Un rattachement qui ne remplit pas ses conditions est **refusé avec un motif** (`ArgumentException`), jamais calculé en silence.
- **Parts** : un célibataire sans enfant rattaché (case J) compte comme un enfant mineur (BOFiP BOI-IR-LIQ-10-10-10-20-20140502 § 160 ; SF p. 81, 83 ; CI p. 369, 380), après les enfants à charge exclusive et **avant** la résidence alternée ; plafonnement des enfants (1 807 € par demi-part ; parent isolé 4 262 €) ; ouvre la case T et maintient le quotient du veuf ; incompatible avec la case L. Un enfant en case N n'ouvre aucune part ni la case T.
- **Abattement de 196 B (alinéa 2)** : 6 855 € par personne prise en charge (enfant marié ou pacsé, son conjoint, leurs enfants à charge exclusive ; ou enfant célibataire chargé de famille et ses enfants), sur le revenu net global après l'abattement de 157 bis (dont les seuils sont appréciés sur le revenu net global, avant), ramené au revenu restant (aucun revenu imposable négatif) ; trace par personne.
- **Revenus des rattachés** : revenus de l'année entière ajoutés au foyer en colonne « personnes à charge », avec leur propre déduction de 10 % (minimum 509 €, maximum 14 555 €) et l'abattement des pensions ; fraction imposable seule saisie (les exonérations de 81 36° et 81 bis ne sont pas codées). Pension alimentaire perçue 1AO : comptée avec les pensions (BOFiP BOI-IR-BASE-20-30-20-20-20200529 § 270).
- **Paramètres nouveaux** (`src/ImpotSource.Regles/Millesimes/2025/rattachement.json`, chargé par `FabriqueParametres.Rattachement`) : `ageLimiteRattachement` = 21, `ageLimiteRattachementEtudes` = 25, `ageMajorite` = 18 (CGI art. 6-3, 196 1° ; brochure SF p. 82), `abattementRattachementParPersonne` = 6 855 (CGI art. 196 B al. 2, LEGIARTI000053542632 ; loi n° 2026-103 art. 4 ; SF p. 83 ; CI p. 370) ; millésime « revenus 2025 / imposition 2026 », vérifiés le 2026-12-09 ; l'abattement égale `plafondPensionEnfantMajeur` (CGI art. 156 II 2° renvoie à 196 B : test Regles).
- **Golden nouveaux** : 19 golden du simulateur officiel `simulateur-j51-*.json` (consultés le 2026-12-09, foyers fictifs, jeu `tools/simulateur/foyers/rattachement.json`) : R01 à R07, R10, R11a à R11c, R12a à R12c, R13, R14. **Comparaison au moteur** : égalité sur les 19 après la correction du PAS (entrée suivante : V216, V217, V210).
- **Limites** : service militaire non modélisé ; petit-enfant en résidence alternée refusé (demi-abattement non établi) ; exonérations des revenus des rattachés (81 36° : étudiant, 5 405 € ; 81 bis : apprentis et stages, 21 622 €) non codées ; âge à l'année de naissance seulement ; aucun écran (Presentation inchangée), l'optimiseur conserve le rattachement dans ses variantes.
- Cas à vérifier : V205 à V220 (`docs/fiscal/a-verifier-simulateur.md`, « Cas de J51 (D61) »).
- Vérifié le : 2026-12-09 ; Test : `RattachementParametresTests`, `RattachementTests`, `GoldenCampagneJ51Tests`, `EnfantsRattachesTests`. Version 0.39.0.

### 2026-12-09 — J51 (passe A, suite) — prélèvement à la source : revenus communs des personnes à charge et rattachées (V216, V217), pension alimentaire perçue 1AO (V210) (D61)
- **Défaut antérieur corrigé (millésime publié, correction tracée, D61)** : taux individualisés du couple (CGI art. 204 M, 2 et 3, LEGIARTI000048806572 ; BOI-IR-PAS-20-20-20-20250507 § 30, 60, exemple 3 § 140) : les revenus des personnes à charge ou rattachées (art. 196, 196 A bis, 196 B) sont des revenus communs retenus pour moitié. Le moteur les excluait de la base du conjoint faible, y compris pour un enfant mineur à charge avec revenus (1CJ) : correction dans `TauxPas.CalculerIndividualise` (base : ½ des revenus nets moins ½ de l'abattement de 196 B ; B, C : ½ des revenus nets ; F : ½ des montants déclarés ; désignation du conjoint faible inchangée). Aucun golden existant ne change (aucun ne comporte 1CJ chez un couple). Moitié laissée en decimal, sans arrondi intermédiaire (arrondi d'une moitié impaire non établi).
- **1AO (pension alimentaire perçue)** : champ distinct `RevenusPersonne.PensionsAlimentairesPercues` (entier, défaut 0, rétrocompatible) ; impôt inchangé (même abattement de 10 % que les pensions) ; PAS : revenu soumis à acompte (CGI art. 204 C, 204 G 2-5° ; BOI-IR-PAS-10-10-20-20230706 § 80 ; BOI-IR-PAS-20-20-10-20260407 § 10, 30, 60) pour son montant net imposable, hors retenue ; acompte d'impôt arrondi séparément, sans prélèvement social ; F = retenue déclarée + net. Plafond de l'abattement atteint avec 1AO : refus motivé (ventilation non établie).
- **Résultat** : les 19 golden J51 sont égaux au simulateur sur tous les champs (aucune exception).
- Cas à vérifier : V210 et V216 fermés ; V217 fermé ; V218, V219, V220 ouverts.
- Vérifié le : 2026-12-09 (fiche du verificateur-fiscal) ; Test : `TauxIndividualiseRevenusCommunsTests`, `PensionAlimentairePercueTests`, `GoldenCampagneJ51Tests`.

### 2026-12-09 — J51 (passe B) — paramètres `forfaitHebergementEnfantMajeur` et `coefficientForfaitHebergementEnfantMarie` (complément au millésime 2025)
- **Ajout** dans `src/ImpotSource.Regles/Millesimes/2025/rattachement.json` (fichier créé en J51 passe A) ; aucune valeur existante modifiée. Raison : l'optimiseur compare, en hypothèse facultative, la pension d'un enfant majeur hébergé toute l'année sous le toit des parents au forfait d'hébergement.
- `forfaitHebergementEnfantMajeur` : Valeur = 4 075 ; Millésime = revenus 2025 / imposition 2026 ; Référence = CGI art. 156 II 2° (LEGIARTI000054373682) ; BOFiP BOI-IR-BASE-20-30-20-20-20200529 § 220-250 ; brochure pratique IR 2026, « Charges déductibles » p. 228 (12-charges_ded_rev_225a236.pdf) ; Vérifié le = 2026-12-09.
- `coefficientForfaitHebergementEnfantMarie` : Valeur = 2 (forfait doublé pour un enfant marié ou pacsé) ; même référence ; paramètre distinct du coefficient du plafond de pension (`coefficientPlafondEnfantMarieOuChargeDeFamille`, dont la référence ne couvre pas le forfait) ; Vérifié le = 2026-12-09.
- **Limite** : année entière, prorata mensuel non modélisé (V224). Aucune règle de calcul du moteur modifiée ; le forfait n'est lu que par l'optimiseur (pension saisie dans le moteur, plafonnée par le moteur).
- Test : `RattachementParametresTests.Forfait_d_hebergement_2025_…`, `Le_forfait_d_hebergement_porte_sa_source_complete`, `ComparaisonRattachementTests`.

### 2026-12-09 — J52, étape 0 — reprises de J51
- **Case W (ancien combattant de plus de 74 ans, CGI art. 195-1 f) : le refus est remplacé par le calcul** (règle indépendante du millésime, code Core ; aucun paramètre modifié). Sources : CGI art. 195, 1 (LEGIARTI000046860994) : la division par 1,5 est réservée aux célibataires, divorcés ou veufs « n'ayant pas d'enfant à leur charge, exclusive, principale ou réputée également partagée entre les parents » ; art. 195, 5 : la demi-part avec enfant n'est réintroduite que pour c, d et d bis (pas f) ; brochure pratique IR 2026, « Situation du foyer » p. 79 (« Si vous avez des enfants à charge ou rattachés, vous ne pouvez pas bénéficier de la demi-part supplémentaire de la case W ou G » : la demi-part est exclue, pas le foyer) ; BOFiP BOI-IR-LIQ-10-10-10-20-20140502 § 160 et § 420 ; simulateur officiel 2026, consulté le 2026-12-09 (golden `simulateur-j52w-*`, 10 foyers fictifs).
- **Règle** : célibataire, divorcé ou veuf avec W et au moins un enfant à charge exclusive ou principale (F), en résidence alternée (H) ou majeur rattaché célibataire (J) : foyer accepté, W sans effet (ni demi-part, ni réduction complémentaire), ligne de trace à 0 (« Ancien combattant (art. 195-1 f) : demi-part non applicable avec un enfant à charge ou rattaché »). W avec seulement un enfant marié rattaché (N) : demi-part et réduction complémentaire accordées (alignement sur le simulateur : W3b, 1,5 part, impôt 2 690, RECOMP 1 162 ; le BOFiP § 420 donnerait W sans effet, 5 659 : V225, D61). Couples (art. 195-6) inchangés ; refus de la case L inchangé.
- **Refus supprimés** : `SituationFoyer` (W avec enfant F ou H, présent depuis J1) et `Foyer` (W avec rattaché, J51).
- **Résultat** : 10 golden J52 égaux au simulateur (impôt, parts, RFR, taux). Seul l'affichage de RECOMP diffère : le simulateur le tronque à l'euro (1 429 pour 1 429,58), le moteur le garde non arrondi et n'arrondit que l'impôt final ; comparé tronqué dans le test.
- Cas à vérifier : V221 fermé ; V225 ouvert en doctrine (vérifié au simulateur). Test : `RattachementTests.Ancien_combattant_…`, `SituationFoyerTests.Ancien_combattant_seul_avec_enfant_a_charge_accepte_…`, `GoldenCampagneJ52CaseWTests`.

### 2026-12-09 — J52, étape 0 — référence des 6 855 € corrigée (valeur inchangée)
- **Modification de référence seulement** (valeur 6 855 inchangée, millésime revenus 2025 / imposition 2026) : `rattachement.json` `abattementRattachementParPersonne` et `deductions.json` `plafondPensionEnfantMajeur`.
- Référence exacte (fiche du verificateur-fiscal, 2026-12-09) : CGI art. 196 B, second alinéa, 1re phrase (LEGIARTI000053542632, en vigueur depuis le 2026-02-21) ; montant fixé par la loi n° 2026-103 du 19 février 2026 de finances pour 2026, art. 4, I, A (JORFARTI000053508182), applicable à l'IR dû au titre de 2025 (art. 4, II, A) ; pour le plafond, CGI art. 156 II 2° (LEGIARTI000054373682, version en vigueur depuis le 2026-07-01, consultée le 2026-12-09).
- **Identifiant BOFiP corrigé** dans l'abattement : « BOI-IR-LIQ-10-10-20-20160229 § 420 » remplacé par « BOI-IR-LIQ-10-10-10-20-20140502 § 420 ».
- Date de vérification de l'abattement : 2026-12-09 (inchangée). Plafond : référence corrigée le 2026-12-09, valeur vérifiée le 2026-11-28 inchangée, date conservée (décision : `AbattementsDeductionsParametresTests` non retouché).
- Test : `References6855Tests`.

### 2026-12-09 — J52 (étape 2, passe 2a) — millésime revenus 2024 / imposition 2025 (`src/ImpotSource.Regles/Millesimes/2024/`, 16 fichiers)
- **Création** d'un millésime : aucun fichier de `Millesimes/2025/` ni golden 2025 modifié. Taxe foncière hors périmètre : `TaxeFonciere(2024)` et `DispositifsTaxeFonciere(2024)` lèvent « millésime sans paramètres ». Chaque paramètre : valeur, `"revenus 2024 / imposition 2025"`, référence (article, LEGIARTI et dates de la version, loi ou décret, page de la brochure pratique IR 2025), vérifié le 2026-12-09 (fiches du verificateur-fiscal, passes A et B, complétées des relevés du simulateur officiel des revenus 2024).
- **Valeurs différentes de 2025** : barème 11 497 / 29 315 / 83 823 / 180 294 (CGI art. 197 I-1, LEGIARTI000051212954, loi n° 2025-127 art. 2 I B et II) ; décote 889 / 1 470, coefficient 0,4525 ; plafonds du quotient familial 1 791 / 4 224 / 1 069 / 1 785 / 1 993 ; déduction salaires 504 / 14 426 (CGI art. 83 3°, LEGIARTI000051765287), abattement pensions 450 / 4 399 (CGI art. 158 5 a, LEGIARTI000051765203), abattement 157 bis 2 796 / 17 510 / 1 398 / 28 170 (LEGIARTI000051765211), tous actualisés par le décret n° 2025-547 du 17 juin 2025 art. 2 (versions à partir du 2025-06-19 : celles du 2025-06-01 portent encore les montants 2023) ; plafond de pension d'un enfant majeur et abattement de rattachement 6 794 (CGI art. 196 B, LEGIARTI000051212977), forfait d'hébergement 4 039 ; CSG du patrimoine 0,092 (CSS art. L136-8 I 2°, LEGIARTI000051287395) ; seuil du taux nul du PAS 28 792 par part (CGI art. 204 H II, LEGIARTI000051765116).
- **Valeurs identiques à 2025** (millésime et sources 2024) : CEHR (RFR de référence 2022 et 2023), taux des abattements 10 %, micro-foncier, déficit foncier 21 400, PFU 12,8 %, abattement dividendes 40 %, RFR, dons 66 / 20 / 75 %, 7UD 1 000, salarié à domicile, garde (enfants nés après le 31.12.2017), scolarité, syndicats, plafonnement global 10 000, seuil de recouvrement 61, âges de rattachement 21 / 25 / 18 (nés du 1.1.2003 au 31.12.2005 ; études du 1.1.1999), arrondis. Années décalées : 157 bis pour les personnes nées avant le 1.1.1960, 5GA à 5GJ = 2014 à 2023, 7XS à 7XY = 2019 à 2023.
- **Règles propres à 2024, portées par le millésime (aucun test d'année dans Core)** :
  - **CDHR sans objet** (loi n° 2025-127 art. 10 IV A : applicable à l'imposition des revenus de l'année 2025) : `cdhr.json` 2024 ne porte que la clé sourcée `applicable` = 0 ; `ParametresCdhr.SansObjet`, `Applicable` = faux ; `Cdhr.Calculer` renvoie une contribution nulle avec une ligne de trace « non applicable » et la référence ; `ImpotFoyer` n'ajoute pas les lignes de trace propres à la CDHR. Cas F8 du simulateur : 2DC 400 000 → CEHR 4 500, impôt 55 700, PS 68 800, aucune CDHR.
  - **Location meublée à deux groupes** (CGI art. 50-0 dans sa rédaction antérieure à la loi n° 2023-1322, LEGIARTI000047622490, loi n° 2024-1039 art. 7 III) : chambres d'hôtes et meublés de tourisme classés (taux 0,71, seuil 188 700) et cas général (longue durée et tourisme non classé : taux 0,50, seuil 77 700) ; minimum 305 par groupe ; aucun seuil propre au tourisme non classé (aucune alerte). `lmnp.json` 2024 : clés `seuilMicroTourismeClasse`, `tauxAbattementMicroBic71`, `tauxAbattementMicroBic50` (schéma distinct, clés exactes contrôlées) ; `ParametresLmnp.DeuxGroupes` ; `CalculLmnp` regroupe les recettes de même taux (revenus 2025 : résultat identique). Cases 2024 → modèle : 5ND/5OD/5PD → `RecettesAutres` ; 5NG/5OG/5PG → `RecettesTourismeClasse` ; 5NW/5OW/5PW → `RecettesAutresCotisations` ; 5NJ/5OJ/5PJ → `RecettesTourismeClasseCotisations` (71 %, établi au simulateur, F3). Limite : le cumul éventuel des deux seuils n'est pas modélisé (alertes sans effet de calcul).
  - **Case 7UQ inexistante** (loi n° 2026-103 art. 28, revenus 2025) : `reductions-credits.json` 2024 déclare `case7UqExiste` = 0 à la place de `donsPlafondAidePersonnes7UQ` ; 7UD plafonné seul à 1 000 ; un montant en 7UQ est refusé (`ArgumentException`, « Case 7UQ inexistante pour les revenus 2024 »).
  - **Prélèvements sociaux** : taux unique de CSG sur le patrimoine de 9,2 % (17,2 % au total) ; `tauxCsgRevenusFonciers` = 0,092 (IV de l'art. L136-8 abrogé).
  - **PAS** : six grilles `applicableDepuis` 2025-01-01 (loi de finances 2024, CGI art. 204 H version LEGIARTI000049641730, BOI-BAREME-000037-20240228) et 2025-05-01 (loi n° 2025-127, LEGIARTI000051765116, BOI-BAREME-000037-20250410) ; avant le 2025-01-01, aucune grille (refus). Le millésime calcule le taux appliqué à partir de septembre 2025.
- **Cas officiels rejoués** (brochure pratique IR 2025, « Calcul de l'impôt » p. 361, 364, 368) : 1 part, revenu imposable 27 000 → 1 588 ; couple 3 parts, 54 000 → impôt brut 2 146 ; décote 502, impôt 1 638 pour 2 140 ; mariés 3 parts 105 000 → 14 249, 110 000 → 15 749, 108 000 → 15 149 (plafond 1 791 par demi-part). Foyers fictifs F1 à F8 du simulateur officiel des revenus 2024 (consulté le 2026-12-09) : égaux, y compris 157 bis (F6a 1 398, F6b aucun), rattachement (né en 2003 accepté, 2002 refusé).
- **Limite signalée** : les références en dur de Core (traces) citent encore la brochure IR 2026 ; à traiter dans une passe ultérieure. Références du millésime 2025 signalées par la fiche (204 C au lieu de 1663 C 1 et 2 ; 204 G au lieu de 1663 C 4), non corrigées (millésime figé).
- Vérifié le : 2026-12-09 ; Test : `Millesime2024ParametresTests`, `Millesime2024Tests`.

### 2026-12-09 — J52 (étape 2, passe 2b) — golden du millésime revenus 2024 / imposition 2025 (`Golden/2024`, 161 fichiers)
- **Source** : simulateur officiel des revenus 2024 (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2025/complet/index.htm, consulté le 2026-12-09), foyers fictifs `millesime-2024.json` ; détail dans `docs/fiscal/campagne-j52.md`. Aucun paramètre de `Millesimes/2024` modifié ; aucun fichier ni golden de 2025 modifié.
- **Règle modifiée (Core)** : `ImpotFoyer.RevenuCdhr` vaut 0 quand la CDHR est sans objet (revenus 2024, loi n° 2025-127 art. 10 IV A) ; le simulateur 2024 n'affiche aucun champ de CDHR. Millésime 2025 inchangé. Test : `Millesime2024ResultatsTests`.
- **Constat sans changement de règle** : le champ `RECOMP` du simulateur est la différence `IDRS2 − impôt avant décote` (et non la troncature de H) ; CSG et CRDS en une seule ligne en 2024 (taux unique de 9,2 % pour le patrimoine).
- **Divergences ouvertes (3, non corrigées, à instruire)** : seuil de 12 € du solde à payer (règle absente du moteur, aussi pour 2025), taux individualisé du conjoint faible (`AT04`), arrondi du plafond du quart de part (`AV51`).
- Vérifié le : 2026-12-09 ; Test : `GoldenMillesime2024Tests`, `SaisieCasesMillesimeTests`, `Millesime2024ResultatsTests`.

### 2026-12-09 — J52 (étape 2, passe 2b, suite) — trois correctifs de Core valant pour les millésimes 2024 ET 2025 ; nouveau fichier `recouvrement.json`
- **Seuil de recouvrement du solde** : `seuilRecouvrementSolde` = 12 (nouveau fichier `Millesimes/2024/recouvrement.json` et `Millesimes/2025/recouvrement.json`, complément au millésime publié sur le modèle de `rattachement.json` en J51 ; aucun fichier ni paramètre 2025 existant modifié). Référence : CGI art. 1657, 2 (LEGIARTI000051219510) ; BOFiP BOI-IR-LIQ-20-20-40 § 60 (version du 04/07/2018). Règle : total net à payer (impôt + prélèvements sociaux, après PAS, acomptes, crédits, avance 8EA) strictement compris entre 0 et 12 € : montant restant à payer (`IINET`) nul ; restitutions sans seuil. Vérifié le : 2026-12-09 ; Test : golden `AS7a`, `AS12a` à `AS12e`, `simulateur-j52d-BS7`.
- **Taux individualisé (CGI art. 204 M)** : l'impôt du conjoint faible inférieur au seuil de 61 € (paramètre `seuilMiseEnRecouvrement` existant) est ramené à 0 avant le calcul de son taux ; règle constatée au simulateur, sans texte (V226). Test : golden `AT04`, `ATA` à `ATC`, `simulateur-j52d-BTA25`.
- **Plafonnement du quotient familial** : second terme = arrondi de l'impôt de référence − arrondi de la somme des plafonds (0,50 compté pour 1) ; BOFiP BOI-IR-LIQ-20-20-20 § 20 et exemple § 40 ; effet seulement quand la somme des plafonds est fractionnaire (quart de part : 895,5 en 2024, 903,5 en 2025). Test : golden `AV51`, `AQ0` à `AQ2`, `simulateur-j52d-BQ0` à `BQ2`.
- **Millésime 2025** : correctifs de comportement du moteur (le simulateur officiel des revenus 2025 les confirme) ; aucun paramètre ni golden 2025 existant modifié. Deux tests unitaires existants de `QuotientFamilialTests` (valeur intermédiaire non arrondie 23 897,02 → 23 896,52, résultat final inchangé 23 897) restent à mettre à jour.

### 2026-12-09 — J52 (passe 2b, corrections de revue)
- **Golden 2024** : 174 (et non 172) après les sondes AS12f (reste 11 €, `IINET` 0) et AS12g (reste 12 €, `IINET` 12), bornes du seuil de 12 € (V228). Seuil et assiette : voir V228 ; D62.
- **Tests existants mis à jour (autorisation de Broly)** : `QuotientFamilialTests.Arrondi_unique_en_fin_et_non_double_arrondi_NON_SOURCE` et `Quart_de_part_plafond_moitie_de_celui_de_la_demi_part` (intermédiaire 23 897,02 → 23 896,52, `ImpotBrut` 23 897 inchangé) ; `Millesime2024ParametresTests` (17 fichiers).
- **Traces** : ligne « somme des plafonds arrondie » (BOI-IR-LIQ-20-20-20 § 20 et § 40) seulement si la somme n'est pas entière ; ligne « ramené à 0 » du conjoint faible seulement si 0 < impôt < 61 €.

### 2026-12-09 — J52 — passe 2c : optimiseur sur 2024, tests d'architecture des millésimes, version 0.40.0
- **Aucune règle ni aucun paramètre fiscal ajouté ou modifié** dans cette passe ; aucun golden ajouté, modifié ou retiré ; aucun paramètre ni golden 2025 touché.
- **Optimiseur** : sans règle propre, il lit les paramètres reçus ; comparaison rattachement / pension / aucun des deux égale aux golden 2024 AR02, AR10, AR11a à AR11c, AR12a à AR12c (pension plafonnée à 6 794). Test : `Optimiseur.Tests/Millesime2024Tests`.
- **Garde-fous** : `Architecture.Tests/MillesimesTests` (aucune année littérale dans Core et Optimiseur, liste blanche de Presentation, aucun 2024 à l'écran, dossiers 2024 et 2025 de même contenu et sourcés, ressources incorporées) ; `Presentation.Tests/MillesimeExposeTests` (interface sur les revenus 2025). Décision : D62.
- **Récapitulatif du millésime revenus 2024 / imposition 2025 (J52)** : 17 fichiers `Millesimes/2024/` (passe 2a, 16 fichiers, puis `recouvrement.json`) ; 174 golden `Golden/2024/simulateur-j52-*` égaux au simulateur officiel des revenus 2024 (consulté le 2026-12-09) ; règles propres : CDHR sans objet, location meublée à deux groupes, 7UQ inexistante, CSG du patrimoine à 9,2 %, pension à un enfant majeur plafonnée à 6 794, grilles du PAS de 2025 ; trois correctifs de Core valant aussi pour 2025 (seuil de recouvrement de 12 €, V228 ; seuil de 61 € du conjoint dans le taux individualisé, V226 ; arrondi du plafonnement du quotient familial) ; cas ouverts V225 à V228. Version 0.40.0.
- Vérifié le : sans objet pour cette passe (aucune source fiscale nouvelle) ; Nature : tests et garde-fous.

### 2026-12-09 — J53, étape 0 — réserves sur J52 (aucune valeur, aucune règle, aucun golden modifiés)
- **Réserve 1 — location meublée au micro-BIC, revenus 2024 : meublé de tourisme non classé.** Fiche du verificateur-fiscal du 2026-12-09 : **pas de seuil ni d'abattement propres** au non classé pour les revenus 2024 ; il relève du cas général (seuil 77 700 €, abattement 50 %, minimum 305 €), déclaré en 5ND / 5OD / 5PD (5NW / 5OW / 5PW si les recettes sont soumises aux cotisations sociales). L'ancienne rédaction de l'art. 50-0 s'applique **de droit** aux revenus 2024 (rédaction à l'indicatif, aucune option ni case d'option). Le millésime 2024 codé en J52 est juste et complet sur ce point ; aucune correction.
  - Sources : BOFiP BOI-BIC-CHAMP-40-20-20260819 § 55 (« Pour l'imposition des revenus perçus en 2024, l'article 50-0 du CGI s'applique dans sa rédaction antérieure à la loi n° 2023-1322 du 29 décembre 2023 de finances pour 2024 (loi n° 2024-1039 du 19 novembre 2024, art. 7, III) » ; « ces dispositions s'appliquent aux revenus perçus à compter du 1er janvier 2025 ») ; version antérieure BOI-BIC-CHAMP-40-20-20240214 § 55 (loi n° 2023-1322 art. 45 : 15 000 € / 30 % pour le non classé, tolérance limitée aux revenus 2023) ; brochure pratique IR 2025, « Revenus non salariés » p. 165, 170 et 171 (https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2025/pdf_som/11-revenus_non_salaries_157a178.pdf : « 77 700 € pour les locations de locaux d'habitation meublés et de meublés de tourisme non classés ; 188 700 € pour les locations de chambres d'hôtes et de meublés de tourisme classés » ; 5ND « Locations meublées cas général », 5NW « locations meublées cas général » soumises aux cotisations ; aucune case 5NH, 5NI, 5NK, 5NL) ; formulaire du simulateur officiel des revenus 2024 (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2025/complet/index.htm, consulté le 2026-12-09) : cases 5ND, 5NG, 5NW, 5NJ seulement.
  - Vérification au simulateur des revenus 2024 : golden J52 déjà relevés le 2026-12-09 (même URL) sur des foyers fictifs dont la saisie de 2025 portait un meublé de tourisme non classé, transposé en 5ND : ce que prouve chaque cas : `AL02` (5ND 10 003 → BIC imposable 5 001) : abattement de 50 % et non de 30 % sur un montant de non classé ; `AL03` (5ND 800, fusion d'un 5NI et d'un 5NH de 2025 → 400) et `AL24` (5ND 333 + 5NW 334 → 333, un seul groupe à 50 %, minimum non déclenché) : même taux de 50 % ; `AL04` (5ND 80 000, au-delà de 15 000 et de 77 700) : abattement conservé (alerte seulement), aucun seuil propre au non classé. Le minimum de 305 € (par personne et par groupe) est établi par `AL21` (5ND 400 et 5OD 400 → 190, soit 95 par personne) et `AL20` (5ND 305 + 5NG 306 → 1).
  - Non vérifié par lecture directe : texte de l'art. 50-0 (LEGIARTI000047622490), de la loi n° 2023-1322 art. 45 et de la loi n° 2024-1039 art. 7 sur Légifrance (HTTP 403 le 2026-12-09) ; le contenu est établi par le BOFiP et la brochure.
  - Les citations du BOFiP ci-dessus (versions du 2026-08-19 et du 2024-02-14) sont celles de la fiche du verificateur-fiscal du 2026-12-09 (pages consultées en ligne, non conservées dans le dépôt).
  - Précision de référence (non reportée dans `Millesimes/2024/lmnp.json`, références inchangées) : le § 55 cité vient de la version du BOFiP publiée le 2026-08-19 ; pendant la campagne 2025, la version du 2024-02-14 ne traitait que de la loi de finances pour 2024 et de la tolérance pour 2023.
- **Réserve 2 — sources des quatre changements de comportement de J52** (les entrées de la passe 2b suite et de l'étape 0 de J52 restent en vigueur ; compléments seulement) :
  - Seuil de 12 € du solde à payer : CGI art. 1657, 2 (LEGIARTI000051219510) ; BOFiP BOI-IR-LIQ-20-20-40 § 60 (version du 04/07/2018) ; simulateurs officiels des revenus 2024 (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2025/complet/index.htm) et 2025 (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm), consultés le 2026-12-09 (`AS7a`, `AS12a` à `AS12g`, `simulateur-j52d-BS7`). Vérifié le : 2026-12-09.
  - Taux individualisé ramené à 0 sous 61 € (impôt du conjoint faible) : **constat des deux simulateurs officiels, sans texte** (V226) : simulateurs des revenus 2024 (URL ci-dessus, `AT04`, `ATA` à `ATC`) et 2025 (URL ci-dessus, `simulateur-j52d-BTA25`), consultés le 2026-12-09 ; seuil : paramètre existant `seuilMiseEnRecouvrement` (CGI art. 1657, 1 bis). Vérifié le : 2026-12-09.
  - Arrondi de la somme des plafonds du quotient familial (règle : entrée « passe 2b, suite », 0,50 compté pour 1) : BOFiP BOI-IR-LIQ-20-20-20 § 20 et exemple § 40 ; simulateurs des revenus 2024 (`AV51`, `AQ0` à `AQ2`) et 2025 (`simulateur-j52d-BQ0` à `BQ2`), consultés le 2026-12-09. Vérifié le : 2026-12-09.
  - Case W avec enfant : refus remplacé par le calcul (entrée « J52, étape 0 — reprises de J51 », sources complètes) ; changement de comportement du **millésime 2025 figé** (règle de Core, aucun paramètre ni golden 2025 modifié), confirmé par le simulateur des revenus 2025 (golden `simulateur-j52w-*`, 2026-12-09) ; écart doctrinal ouvert V225.
  - **Mentions devenues inexactes** dans les entrées de la passe 2b (non réécrites) : « Divergences ouvertes (3, non corrigées, à instruire) » : les trois sont corrigées (entrée « passe 2b, suite ») ; « Deux tests unitaires existants de `QuotientFamilialTests` … restent à mettre à jour » : mis à jour (entrée « passe 2b, corrections de revue », autorisation de Broly) ; statut de V227 « aucun golden ne dépasse un seuil en 2024 » : `AL04` dépasse 77 700 € (V227 amendé par ajout daté).
- Vérifié le : 2026-12-09 (fiche du verificateur-fiscal pour la réserve 1 ; relecture des entrées J52 pour la réserve 2) ; Test : aucun nouveau (golden J52 existants `GoldenMillesime2024Tests`).

## 2026-12-10 — J54 étape 1 (D73) : aucun paramètre ni règle fiscale
- Un seul bouton d'import (déclaration ou avis d'impôt) dans le module Impôt sur le revenu ; la déclaration importée complète le foyer au lieu de le remplacer ; refus nommés des PDF d'un autre type connu. Aucune règle de calcul, aucun paramètre, aucun millésime, aucun golden modifié. Vérifié le : 2026-12-10 ; Test : `ImportDeclarationParLeModuleIrTests`, `RefusNommesParBoutonTests`.

## 2026-12-10 — J54 étape 2a (D73 partie 2, D58) : l'avis du millésime propose des cases de l'impôt sur le revenu, non cochées
- **Aucun paramètre, aucun millésime, aucun golden, aucune règle de calcul modifiés** (Core non touché). Règles de lecture ajoutées, toutes **non sourcées par un texte** (aucune source admise ne décrit la mise en page de l'avis) et proposées non cochées avec une phrase fixe : un par cas ouvert V243 à V252.
  - V243 : ligne « Salaires » D1 / D2 → 1AJ / 1BJ. V244 : « Déduction 10 % ou frais réels » différente du forfait recalculé (`DeductionSalaires`, paramètres 2025) → 1AK / 1BK. V245 : « Salaires, pensions, rentes nettes » → contrôle seul. V246 : locations meublées (abattement 50 % ou 30 % recalculé par `CalculLmnp`, minimum > 305 du millésime) → 5NI / 5NH (5OI / 5OH), jamais si le module Location meublée a un logement. V247 : déficits LMNP → contrôle seul, jamais 5GA à 5GJ. V248 : forfait de scolarité (montants 61, 153, 183 de `reductions-credits.json`, décomposition unique) → 7EA / 7EC / 7EF. V249 : lettre de situation → Situation ; entier de résidence exclusive → 0CF si les parts recalculées (`Parts.Calculer`) égalent les parts lues. V250 : bouclage, passe b. V251 : 8EA ; retenue à la source en contrôle seul. V252 : foyer fictif à passer au simulateur officiel avant tout gel de golden.
- Sources de la fiche du verificateur-fiscal (consultées le 2026-12-10) : BOI-RSA-BASE-30-50-10 § 170, 200, 210 ; BOI-RSA-BASE-30-50-20 § 40, 80, 90, 210 ; BOI-BAREME-000035 § 70 ; BOI-BIC-CHAMP-40-20 § 240 à 250 ; simulateur officiel 2026 (libellés des cases). Elles fondent les calculs de contrôle, pas la correspondance ligne ↔ case.
- Vérifié le : 2026-12-10 ; Test : `DetailDesRevenusAvisImpotRevenuTests`, `ImportDetailRevenusAvisImpotRevenuTests`.

## 2026-12-10 — J54 étape 2, passe b (D73 partie 2, D58, V250) : contrôle de bouclage affiché après « Appliquer »
- **Aucun paramètre, millésime, golden ni règle de calcul modifiés** (Core non touché). Règle de contrôle ajoutée (sans effet sur un montant d'impôt) : revenu imposable et impôt après décote avant réductions, recalculés par le moteur avec la saisie, comparés à ceux de l'avis ; impôt net et impôt dû jamais comparés (V187). Aide, ne bloque rien.
- Vérifié le : 2026-12-10 ; Test : `ImportDetailRevenusAvisImpotRevenuTests` (bouclage), `DetailDesRevenusAvisImpotRevenuTests`.

## 2026-12-10 — J54 étape 3 (D73 partie 3, D57, D63, V253, V172) : revenu net cadastral proposé d'après les bases de l'avis de taxe foncière
- **Aucun paramètre, millésime, golden, descripteur publié ni règle de calcul modifiés** (Core et Regles non touchés). **Règle de lecture ajoutée** (sans effet sur un montant de taxe) : un poste dérivé « revenu net cadastral » est proposé dans la relecture de l'avis de taxe foncière, pour la question « Quelle est la base de la taxe foncière de ce bien (revenu net cadastral) ? » : bases toutes égales et > 0 : proposé ; coché si la base de la TEOM (CGI art. 1522, établie d'après le revenu net) et une autre colonne sont lues et si les contrôles base × taux réussissent, non coché sinon ; bases différentes, toutes à 0 ou illisibles : rien. Le revenu net cadastral reste la moitié de la valeur locative cadastrale (CGI art. 1388), jamais déduit ici.
- Sources de la fiche du verificateur-fiscal : CGI art. 1388 et 1522 I et II ; BOI-IF-AUT-90-10-20240703 § 80, 320, 330 ; BOI-IF-TFB-10-60-20211220 ; BOI-IF-AUT-70 § 80, 160, 170 ; BOI-IF-TFB-10-55-30 § 20 ; BOI-IF-TFB-20-30 § 20 (Légifrance non relu le 2026-12-10, 403 ; art. 1388 et 1522 I d'après la lecture du 2026-12-02). Cas chiffrés A, B, C : V253 (deux calculs indépendants, D47).
- Vérifié le : 2026-12-10 ; Test : `ImportAvisTaxeFonciereBaseDuBienTests`, `ImportAvisTaxeFonciereTests`.

## 2026-12-10 — J54 (étapes 1 à 4, version 0.51.0) : aucune règle fiscale nouvelle
- **Aucun paramètre, aucune règle de calcul ajouté ou modifié** (Core et Regles non touchés ; aucun golden modifié ; descripteurs publiés intacts). Le jalon porte sur la lecture et la présentation des imports (D73 parties 1 à 4) : bouton d'import unique du module Impôt sur le revenu (déclaration ou avis), cases proposées par l'avis d'impôt de l'année avec contrôle de bouclage (lectures V243 à V252), revenu net cadastral proposé par l'avis de taxe foncière (lecture V253, CGI art. 1388 et 1522 d'après la fiche du verificateur-fiscal du 2026-12-10), phrase de bilan de la relecture de la liasse.
- Vérifié le : 2026-12-10 ; Test : `ImportDeclarationParLeModuleIrTests`, `ImportAvisImpotRevenuTests`, `ImportAvisTaxeFonciereBaseDuBienTests`, `PhraseBilanRelectureTests`.

## 2026-12-10 — J55 étape 1 : lecture du détail des revenus de l'avis d'impôt, aucune règle fiscale
- **Aucun paramètre, aucune règle de calcul ajouté ou modifié** (Core et Regles non touchés ; aucun golden modifié ; descripteurs publiés intacts). Correctif de lecture (D74) : colonnes du détail des revenus repérées sans lire le mot masqué de l'en-tête, libellés reconnus par leurs seuls mots visibles, chaque ligne attendue proposée ou dite « non lue » / « non proposée ». Les règles de proposition de D73 partie 2 (forfait de 10 %, micro-BIC, forfait de scolarité, quotient familial, tirés des paramètres du millésime) sont inchangées ; lectures V243 à V252 complétées, V254 ouvert.
- Vérifié le : 2026-12-10 ; Test : `DispositionReelleAvisImpotRevenuTests`, `DetailDesRevenusAvisImpotRevenuTests`, `ImportDetailRevenusAvisImpotRevenuTests`, `ImportAvisImpotRevenuTests`.

## 2026-12-10 — J55 étape 2 (version 0.52.0) : durée proposée après l'import, date de mise en service expliquée, aucune règle de calcul
- **Aucun paramètre, aucune règle de calcul ajouté ou modifié** (Core et Regles non touchés ; aucun golden modifié ; descripteurs publiés intacts). Règle de **proposition** (aide à la saisie, D74 partie 2, V255) : la dotation 522 d'une construction (existante ou créée) est proposée sans exiger la date de mise en service si 520 > 0, 522 > 0, 432 = 434 = 524 = 0, 526 < 436 et terrain séparé et non amorti (réserve si ces lignes ne sont pas lues). Sources : BOI-BIC-AMT-20-10 § 120, 140, 190, 210 à 250, 330 ; BOI-BIC-AMT-10-40-10 § 70, 80, 130 ; BOI-BIC-AMT-20-40-10-20 § 20, 80, 90 ; BOI-BIC-CHAMP-40-20 § 58 ; 2033-SD 2026. Vérifié le : 2026-12-10.
- Message du champ « Date de mise en service » vide expliqué (BOI-BIC-AMT-20-10 § 120 et 140) ; date approchée non codée. Test : `ImportDureeProposeeLiasseTests`, `MessageDateMiseEnServiceTests`.
- Ajout daté (2026-12-10, J55 étape 2, retouche) : ligne 522 cochée d'office sans date (520 > 0 établit l'année pleine), non cochée en contradiction ; bilan sans date : phrase dédiée. Aucune règle de calcul. Vérifié le : 2026-12-10 ; Test : `ImportDureeProposeeLiasseTests`.
