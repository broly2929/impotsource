# Campagne J52 — millésime revenus 2024 / imposition 2025 contre le simulateur officiel

Passe 2b du jalon J52 (2026-12-09). Même méthode que `campagne-j8.md` : des foyers fictifs saisis en cases de la déclaration sont soumis au simulateur officiel
des revenus 2024 ; le moteur (`FabriqueParametres.Foyer(2024)`) rejoue chaque champ de la page de résultat sans tolérance.

## Méthode

- **Simulateur** (consulté le 2026-12-09) : formulaire https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2025/complet/index.htm (« Calcul de l'impôt 2025 sur les revenus 2024 »),
  envoi `cgi-bin/calc-2025.cgi`, fiche du taux `calcul_impot/2025/taux/taux_pas.php`. Même forme de champs qu'en 2025.
- **Outil** : `tools/simulateur/simulateur.py interroger … --millesime 2024 --prefixe simulateur-j52- --campagne "campagne J52, millésime revenus 2024"`.
  `--millesime 2025` (défaut) est inchangé : requêtes identiques (93 requêtes de `types.json`, `bornes.json`, `lmnp.json` comparées avant et après) et golden T01 régénéré octet pour octet
  (résultats compris). Politesse inchangée (2 s entre deux requêtes, arrêt au premier code HTTP non 200).
- **Jeu de foyers** (écrit avant toute interrogation) : `tools/simulateur/foyers/millesime-2024.json`, 174 foyers, tous `"FoyerFictif": true`, identifiants préfixés `A`.
- **Golden** : `tests/ImpotSource.Core.Tests/Golden/2024/simulateur-j52-<Cas>.json` (174 fichiers, Millésime « revenus 2024 / imposition 2025 »). Rejeu : `GoldenMillesime2024Tests`
  (saisie : `SaisieCases.Construire(saisie, 2024)`).

## Jeu de foyers

| Famille | Nb | Cas | Origine |
|---|---|---|---|
| Types | 30 | `AT01` à `AT30` | même saisie que T01 à T30 (2025) ; `AT17` sans 7UQ (case inexistante en 2024) |
| Bornes | 39 | `AB01` à `AB39` | saisies recalculées sur les seuils 2024 avec le moteur ; `AB30` et `AB31` gardent la saisie de 2025 (aucune CDHR) |
| Rattachement | 19 | `AR01` à `AR14` (dont `AR02b`, `AR03b`, `AR04b`, `AR11a` à `c`, `AR12a` à `c`) | même saisie que R01 à R14 ; `AR11a` : 6EL 6 855 dépasse de 61 le plafond 2024 (6 794) |
| Location meublée | 24 | `AL01` à `AL24` | transposition des cases (ci-dessous) |
| Vérifications | 18 | `AV51`, `AV56a` à `d`, `AV57a` à `d`, `AV68` à `AV75c` | même saisie que V51 à V75c |
| Case W | 10 | `AW0b` à `AW11b` | même saisie que W0b à W11b |
| Différences | 21 | `AF1` à `AF8`, `AS1` à `AS10` (+ `AS6a`, `AS6b`, `AS7a`, `AS7b`, `AF6a`, `AF6b`) | fiche de vérification (§ 5 et passe B) |

**Bornes 2024** : barème 11 497 / 29 315 / 83 823 / 180 294 (AB01 à AB06, revenu net imposable égal au seuil et seuil + 1 ; AB06 : 1AJ 194 720 = 180 294 + 14 426) ; décote (AB07 : revenu net imposable 29 325, juste en dessous du premier revenu sans décote 29 327 ; AB08 : 29 328, juste au-dessus ; AB09 : couple 52 510, juste en dessous du premier revenu sans décote 52 517 ; AB10 : 52 520, juste au-dessus) ; plafonnement du quotient familial (AB11 : 64 728, juste en dessous du premier revenu plafonné 64 729 à 1 791 ; AB12 : 64 738, juste au-dessus ; AB13 : parent isolé T 44 891, premier revenu plafonné à 4 224, juste au-dessus ; AB14 : 44 881, juste en dessous ; AB15 : case L 31 613, juste en dessous du premier revenu plafonné 31 614 à 1 069 ; AB16 : 31 623, juste au-dessus) ; 157 bis (AB17 à AB22 : 17 510 / 28 170, nés en 1959 et 1960) ; seuil de 61 € (AB26, AB27 : 59 et 61 ; l'impôt après décote ne prend jamais la valeur 60 en 2024, la borne est donc
59 / 61) ; CEHR (AB28, AB29 : RFR 250 000 et 500 045 avec la déduction plafonnée à 14 426) ; déduction de 10 % (AB36 : 144 260, AB37 : 5 040) ; pensions (AB39 : 4 500).

**Transposition de la location meublée** (cases de la 2042 C PRO 2025) : 5NI et 5NH → 5ND ; 5NK et 5NL → 5NW ; idem 5O* → 5OD / 5OW et 5P* → 5PD / 5PW ; 5NG, 5NJ et le réel inchangés.
Fusions (deux cases 2025 sur une seule case 2024, montants additionnés) : `AL03` (5NI 400 + 5NH 400 → 5ND 800), `AL05` (5NK 2 000 + 5NL 6 000 → 5NW 8 000). Les descriptions des golden renvoient à la
description d'origine (taux et libellés de 2025). Le sens fiscal change pour `AL02`, `AL03`, `AL24` (non classé à 30 % en 2025, 50 % en 2024) et `AL17`, `AL22` (5NI et 5NJ du même groupe en 2025, de
deux groupes en 2024 : 50 % et 71 %).

## Correspondance des champs de la page (écarts avec le rejeu de 2025)

- **Champs de CDHR** (`RFRCDHR`, `IMPCDHR`, `COTTAUX`, `DECCDH`, `COTCDH`, `CDHRNET`, `CDHRACI`) : absents de la page 2024 (aucune CDHR) ; attendus nuls. Correctif Core : `ImpotFoyer.RevenuCdhr` vaut 0
  quand `ParametresCdhr.Applicable` est faux (test `Millesime2024ResultatsTests`, rouge d'abord).
- **CSG et CRDS** : le moteur répartit les bases par taux (« 1110 » patrimoine, « 970 » revenus fonciers) ; en 2024 le taux de la CSG du patrimoine est unique (9,2 %), la page n'affiche qu'une ligne
  `BCSG` / `CSGC` qui totalise les deux bases du moteur (13 cas : par exemple 80 000 + 30 000 = 110 000) et aucune ligne `BCSGTD` / `CSGCTD`. Comparé : somme des deux postes du moteur, sans tolérance.
- **RASTOT1** : ligne affichée seulement avec une pension alimentaire perçue (1AO) ; sinon absente, équivalent `RASTOTFM` (déjà le cas en 2025, où le champ n'était comparé que sur les cas de pension).
- **RECOMP** (réduction d'impôt complémentaire, cas de la case W) : le simulateur affiche la différence des deux montants arrondis `IDRS2 − impôt avant décote`, ni la troncature ni l'arrondi de H
  (AW3b : H = 1 253,955 affiché 1 254 ; AW4b et AW11b : 1 518,345 affiché 1 519). Les 4 golden W de 2025 sont aussi conformes à cette forme (la troncature y coïncidait). Le test J52W de 2025 reste inchangé.
- **Location meublée** : champs de la campagne J15 (résultat BIC dans la base du PAS, acomptes sur BIC hors périmètre) appliqués dès que la saisie comporte une case `5**`.

## Divergences de la première série : instruites et corrigées (Core, millésimes 2024 et 2025)

Les trois écarts constatés (AS7a, AT04, AV51) valaient aussi pour 2025 (sondes du simulateur des revenus 2025) : le moteur 2025 divergeait donc du simulateur officiel. Sondes ajoutées au jeu 2024 (13 foyers
`ATA`, `ATB`, `ATC`, `AQ0` à `AQ2`, `AS12a` à `AS12g`, famille « sonde » ; AS12f et AS12g : bornes du seuil, reste net 11 € puis 12 € : `IINET` 0 puis 12, relevé au simulateur le 2026-12-09) et jeu 2025 `reprise-j52-divergences-2025.json` (5 golden `simulateur-j52d-*` : `BTA25`, `BQ0` à `BQ2`, `BS7`).

| Règle | Source | Correctif |
|---|---|---|
| Seuil de 12 € : total net à payer (impôt et prélèvements sociaux après PAS, acomptes, crédits, avance 8EA) strictement entre 0 et 12 € : non recouvré (`IINET` 0, `NAPTIRNET` inchangé) ; à 12 € recouvré ; restitutions sans seuil | CGI art. 1657, 2 (LEGIARTI000051219510) ; BOI-IR-LIQ-20-20-40 § 60 (version du 04/07/2018) | `RegularisationPas` ; paramètre `seuilRecouvrementSolde` = 12 dans le nouveau `recouvrement.json` (2024 et 2025) |
| Taux individualisé : impôt du conjoint faible inférieur à 61 € ramené à 0 avant le calcul du taux | constat du simulateur 2024 et 2026, sans texte (V226) | `TauxPas.CalculerIndividualise` |
| Plafonnement du quotient familial : second terme = arrondi(A) − arrondi(somme des plafonds) (0,50 compté pour 1), pas d'arrondi plafond par plafond | BOI-IR-LIQ-20-20-20 § 20 et exemple § 40 | `QuotientFamilial` (A − arrondi(B), même arrondi final) |

Correspondances d'affichage supplémentaires du rejeu 2024 : `NAPTIRNET` absent de la page quand il égale `IINETIR` (cas AS12a : crédit d'impôt, impôt avant crédits 1 588 ≥ 61 €, net 6 € recouvrable : équivalent = `IINETIR + RASSALIR + RASACOIR`).

**Précision sur le test W de 2025** (`GoldenCampagneJ52CaseWTests`, inchangé) : le champ `RECOMP` y est comparé tronqué ; la forme exacte du simulateur est `IDRS2 − impôt avant décote` (différence de deux montants arrondis), que la troncature reproduit sur les 4 golden W de 2025 par coïncidence.

## Vérification de la forme de RECOMP (test jetable, non commité, 2026-12-09)

`IDRS2 − impôt avant décote` du moteur égale `RECOMP` de la page pour **tous** les golden portant ce champ : 5 golden en 2025 (5 égaux, aucun écart) et 5 en 2024 (5 égaux, aucun écart) ; les golden sans `RECOMP` (plafonnement sans réduction complémentaire) ne portent pas le champ.

## Résultat

174 golden 2024 et 5 golden 2025 (`simulateur-j52d-*`) égaux champ par champ, sans tolérance ; aucun golden existant modifié.
