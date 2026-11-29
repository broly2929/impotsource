# Campagne J8 — golden complets contre le simulateur officiel (revenus 2025 / imposition 2026)

_Campagne du 2026-11-28. Décision : D22 (`docs/decisions.md`). Document incrémental._

## 1. Méthode

- **Source** : simulateur officiel « Calcul de l'impôt 2026 sur les revenus 2025, modèle complet »
  (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm), interrogé par requête POST sur
  `https://simulateur-ir-ifi.impots.gouv.fr/cgi-bin/calc-2026.cgi`, consulté le 2026-11-28.
- **Outil** : `tools/simulateur/simulateur.py` (Python 3, bibliothèque standard, hors solution, exclu de la CI ; voir `tools/simulateur/README.md`).
  Une requête à la fois, au moins 2 s entre deux requêtes, arrêt au premier code HTTP anormal (aucun rencontré).
- **Jeu de foyers écrit avant toute interrogation** (`tools/simulateur/foyers/`), foyers fictifs saisis en cases de la déclaration 2042, année de
  naissance toujours saisie (V74).
- **Golden** : un fichier `tests/ImpotSource.Core.Tests/Golden/2025/simulateur-j8-<Cas>.json` par foyer : saisie, requête exacte, **tous les champs
  nommés** de la page de résultat (y compris ceux de la fiche de calcul du taux de prélèvement et du bloc de régularisation), libellés, source.
- **Comparaison** : `GoldenCampagneJ8Tests` rejoue chaque golden dans le moteur et compare **chaque champ**, sans tolérance (égalité à l'euro, à la
  décimale pour les taux). Chaque champ est soit comparé, soit attendu nul (revenus hors v1 : BIC, BNC, BA, personnes à charge, crédit d'impôt
  étranger), soit écarté avec une justification écrite dans le test (taux marginal, plafonds d'épargne retraite de l'année suivante, composantes de B
  par déclarant non exposées par le moteur, indicateur d'affichage). Un champ inconnu fait échouer le test. Les montants intermédiaires de la CDHR
  (20 % × R, décote, A, B), que le simulateur affiche même quand R ne dépasse pas le seuil, ne sont comparés que dans le champ d'application de la
  contribution ; le détail du PER mutualisé (6QR) est comparé en somme.
- **Âge de l'art. 157 bis** déduit de l'année de naissance : plus de 65 ans pour une naissance en 1960 ou avant (confirmé par les bornes B21 et B22).

## 2. Foyers

| Jeu | Fichier | Foyers |
|---|---|---|
| Foyers types réalistes (couples, célibataires, 0 à 4 enfants, résidence alternée, cases T, L, P, F, salaires, pensions, RCM, plus-values, foncier, frais réels, PER, pensions alimentaires, dons, emploi à domicile, garde, scolarité, PAS déjà prélevé) | `types.json` | 30 (T01 à T30) |
| Bornes (seuils des tranches, décote, plafonnement du QF : couple, case T, case L, 157 bis et âge, micro-foncier 15 000, 4BC 21 400, seuil de 61 €, CEHR, CDHR, plafond de 10 000 € des niches, dons, déduction de 10 %, abattement des pensions) | `bornes.json` | 39 (B01 à B39) |
| Foyers aléatoires, graine fixe **20261128** (`generer_aleatoires.py`, reproductibilité vérifiée) | `aleatoires.json` | 20 (A01 à A20) |
| Cas ouverts de `a-verifier-simulateur.md` | `verifications.json` | 18 (V51, V56a à d, V57a à d, V68, V69, V71, V72, V73a, V73b, V75a à c) |
| Foyers discriminants ajoutés par le debugger pour cerner les divergences | `divergences.json` | 15 (D2a à D2f, D3a à D3c, D6a à D6e, D7a) |
| **Total** | | **122 golden** (89 foyers de campagne + 33 de vérification) |

Deux refus « Calcul impossible » sont des golden de refus (V75a : « ENFANTS BENEFICIANT DE FRAIS DE GARDE > AU NOMBRE D'ENFANTS » ; V75b :
« TOTAL LIGNES 7 EA + 7 EC + 7 EF > TOTAL PAC ») : le moteur refuse les mêmes saisies.

## 3. Divergences

Premier passage (107 golden) : 20 foyers en écart, dont un (V73b) dû à la seule correspondance du test. Après ajout des 15 foyers discriminants :
**6 divergences du moteur**, toutes corrigées (D22).

| # | Divergence | Foyers révélateurs | Cause dans le moteur | Règle adoptée (simulateur) |
|---|---|---|---|---|
| D1 | Montant restant à payer / remboursé | T04, T06, T07, T10, T13, T25, T27, A02, A09, A17, A18 | `RegularisationPas` ne compensait pas le remboursement d'impôt et les prélèvements sociaux, et ne remboursait pas l'excédent d'acomptes 8HX | somme signée : solde d'IR (8EA compris) + (PS dus − 8HX − 8IX) ; positif = à payer, négatif = remboursé |
| D2 | Taux individualisé du conjoint aux revenus les plus élevés (± 0,1) | T02, T10, A08, V57c ; D2a à D2f | `TauxPas.CalculerIndividualise` déduisait les taux non arrondis (E / F) | taux du conjoint faible et taux du foyer **arrondis** dans la formule de l'autre conjoint ; revenus propres égaux : taux du foyer pour les deux (explique I5) |
| D3 | A du taux de foyer annulé à tort | B35, V69 ; D3a à D3c | A ramené à 0 si l'impôt avant crédits était inférieur à 61 € | A = 0 seulement si A (impôt du barème après décote) est strictement inférieur à 61 € |
| D4 | Arrondi de la réduction pour dons | V68 | un seul arrondi sur 75 % + 66 % | un arrondi par taux (lecture alternative de V68) |
| D5 | B de la CDHR | V71 | part « impôt − réductions − crédits » plafonnée à 0 | part non plafonnée (lecture alternative de V71) |
| D6 | Prélèvements sociaux inférieurs à 61 € | A03 ; D6a à D6e | PS toujours mis en recouvrement | PS affichés mais non mis en recouvrement si leur total est strictement inférieur à 61 € (seuil apprécié sur les seuls PS) ; acomptes 8HX imputés en entier |

Erreurs de correspondance corrigées dans le test (aucun effet sur le moteur) : NUMBA/TSRASF = B hors revenus fonciers ; CHTOT = charges hors CSG
déductible (affichée en RDCSG) ; NAPTIR = impôt net avant le seuil de 61 € (V73b, D7a) ; dons affichés imputés (RREPA, RDONS) ; champs de la CDHR.

## 4. Cas Vxx statués

Voir les statuts datés du 2026-11-28 dans `docs/fiscal/a-verifier-simulateur.md`.

- Confirmés (lecture retenue) : V51 (R = RFR − abattement de 40 %, RFRCDHR 212 800), V56 (a à d), V57 (a à d), V72 (arrondi de la somme du foyer : 1),
  V73 (a, b), V75 (a, b refusés ; c accepté).
- Infirmés puis corrigés (lecture alternative) : V68, V71 ; lectures NON SOURCÉES de V80 et V84 corrigées (D2, D1).
- V69 : non discriminant pour la limite de 20 % (réduction imputée 619 dans les deux lectures), mais il a révélé D3.
- Restent non vérifiables au simulateur : V11 (aucune rubrique de lissage de la CEHR), V22 (aucune case « enfant majeur marié » pour 6EL / 6EM),
  V70 (report de dons non affiché), V81 (taux par défaut non affiché), V83 (modulation : service authentifié), V85 (une seule année), V86 (aucune option
  trimestrielle).

## 5. Commits

Ordre TDD : le test de campagne (rouge : 20 golden en écart, plus les golden discriminants) est commité avant les correctifs ; chaque correctif,
avec son test de capture `DivergenceJ8Dx_Tests`, réduit les échecs ; la suite est entièrement verte après D6.

| Divergence | Commit (branche `travail`) |
|---|---|
| D4 | 3a04bbe |
| D5 | 059dbfb |
| D3 | d0c63b7 |
| D2 | d162198 |
| D1 | 9c14087 |
| D6 | a97d5d5 |

Outil : 4dc8f45 ; jeux de foyers : 59587f0 ; golden : a137e82 ; test de campagne : ffdcb75.
