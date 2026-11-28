# Journal des décisions — ImpotSource

Chaque décision est datée et numérotée. Une décision n'est jamais réécrite : elle est amendée ou remplacée par
une nouvelle entrée qui la référence. Les divergences expliquées avec le simulateur officiel sont consignées ici.

---

## D1 — Millésime pivot de la v1 — 2026-11-28
**Statut** : adoptée.
La v1 cible les **revenus 2025 / imposition 2026**. Les revenus 2024 / imposition 2025 sont ajoutés ensuite.
Un millésime publié est figé.

## D2 — Jalons — 2026-11-28
**Statut** : adoptée.
J0 socle ; J1 barème (CGI 197 I-1) ; J2 quotient familial et plafonnement (194, 195, 197 I-2) ; J3 décote et
CEHR (197 I-4, 223 sexies) ; J4 abattements et déductions (83 3°, 158 5 a, 154 quinquies, 156 II,
163 quatervicies) ; J5 revenus catégoriels, PFU, RFR, prélèvements sociaux (79, 158, 200 A, 32, 1417 IV) ;
J6 réductions et crédits (200, 199 sexdecies, 200 quater B, 199 quater F, 200-0 A) ; J7 PAS (204 A à 204 N) ;
J8 golden contre le simulateur officiel ; J9 optimiseur (moteur appelé sur des variantes, aucune règle propre) ;
J10 interface WPF. Golden dès J1. Chaque calcul produit une trace (libellé, montant, référence).

## D3 — Revenus couverts en v1 — 2026-11-28
**Statut** : adoptée.
Salaires, pensions, revenus de capitaux mobiliers, plus-values mobilières, micro-foncier ; foncier réel par saisie
du résultat de la 2044. Indépendants hors v1.

## D4 — Micro-BIC/BNC et LMNP — 2026-11-28
**Statut** : adoptée (report).
Reportés en v2 ; cadrage en cours, voir D10.

## D5 — Données utilisateur — 2026-11-28
**Statut** : adoptée.
Aucune donnée utilisateur dans git. Golden sur foyers fictifs ou exemples officiels uniquement (marqueur
`"FoyerFictif": true`, contrôlé par `tools/garde-donnees.sh`). Dossiers utilisateur dans `%LOCALAPPDATA%\ImpotSource`.

## D6 — Chiffrement local — 2026-11-28
**Statut** : adoptée.
Chiffrement DPAPI par défaut ; mot de passe en option.

## D7 — Import de l'avis d'imposition — 2026-11-28
**Statut** : adoptée.
Saisie manuelle en v1 ; import PDF local en v1.x (aucun envoi réseau).

## D8 — Interface utilisateur — 2026-11-28
**Statut** : adoptée.
Saisie par écrans (foyer, revenus, charges, réductions et crédits, PAS, récapitulatif) et panneau de résultat
permanent recalculé à chaque champ ; préremplissage depuis l'avis N-1 ; fiche de report case par case ; mode
vérification (prérempli, récapitulatif, avis ; tolérance 0 €) ; export PDF local.

## D9 — Distribution — 2026-11-28
**Statut** : adoptée.
Exécutable autonome signé publié sur GitHub Releases, sans mise à jour automatique.

## CI — Intégration continue — 2026-11-28
**Statut** : adoptée.
CI uniquement sur push vers `main` du dépôt impotsource (clôture de journée, sur demande explicite de Broly) :
Windows, build et tests de la solution complète en Release, garde des données, licences NuGet en liste blanche.
Aucune CI sur le dépôt d'archive. Le travail quotidien est poussé sur la branche `travail` du dépôt d'archive.

## Agents — Cycle de développement — 2026-11-28
**Statut** : adoptée.
verificateur-fiscal (opus) → dev (sonnet ; rouge, vert, refactor) → validateur (haiku) → reviewer (sonnet) →
commit + push archive ; KO → dev, ou debugger (opus) si la cause n'est pas évidente. Définitions dans
`.claude/agents/`, cycle dans `CLAUDE.md`.

## D10 — Cadrage micro-BIC/BNC et LMNP — 2026-11-28
**Statut** : **ouverte**.
À instruire avant la v2 : régimes couverts, saisies, articles applicables, articulation avec le millésime figé.

## D11 — J1 : sources, arrondi et golden du barème 2025 — 2026-11-28
**Statut** : adoptée.
- **Sources** : barème vérifié sur Légifrance (CGI art. 197 I-1, LEGIARTI000053542636 ; loi n° 2026-103 du
  19 février 2026 de finances pour 2026, art. 4) et dans la brochure pratique IR 2026. Le BOFiP était
  inaccessible lors de la vérification (HTTP 403) : aucune référence BOFiP n'est citée dans le code.
- **Arrondi** : l'impôt par part n'est pas arrondi ; la cotisation est arrondie à l'euro le plus proche, 0,50
  compté pour 1 (CGI art. 1657, 1), après multiplication par le nombre de parts (J2, fonction
  `Bareme.ArrondirImpot`). L'arrondi du revenu imposable (CGI art. 193, euro le plus proche) est une étape amont.
- **Golden** : seuls des exemples officiels (brochure IR 2026, p. 374, personnes seules, 1 part) dont la décote
  est nulle, donc égaux à l'impôt brut : 0, 30 000, 84 000, 85 000, 180 000, 185 000 et 200 000 €. Les cas aux
  seuils exacts et dans la tranche à 11 % n'ont pas d'exemple officiel d'impôt brut : ils sont couverts par des
  tests unitaires calculés depuis le barème sourcé, à confirmer sur le simulateur officiel au jalon J8.
- **Montants** : le moteur manipule des `decimal` ; l'emploi du type `Montant` (SPEC §3) sera arbitré avant J2.
- **Renvoi (2026-11-28)** : cas à vérifier au simulateur, voir `docs/fiscal/a-verifier-simulateur.md` : V01.

## D12 — Montant et decimal dans le moteur — 2026-11-28
**Statut** : adoptée.
Amende D11 (dernier point).
- Le moteur (Core) calcule et expose des `decimal` : exactitude décimale garantie, aucun `double`/`float`,
  contrôlé par les tests d'architecture.
- `Montant` n'est pas généralisé dans Core : son seul apport serait le typage (euros, taux, nombre de parts), au
  prix d'opérateurs et de conversions sans gain d'exactitude. Il reste un type sans logique, candidat comme type
  de frontière (dossier utilisateur, App), à réexaminer au plus tard à J10. Pas de refonte.
- La mention « (type Montant) » de SPEC §3 s'entend « decimal » au sens de D12.

## D13 — J2 : quotient familial, plafonnement, arrondi et golden — 2026-11-28
**Statut** : adoptée.
Complète D11 (arrondi).
- **Arrondi** : un seul arrondi, en fin de calcul, sur l'impôt retenu I2 (`Bareme.ArrondirImpot`, CGI art. 1657, 1) ;
  aucun arrondi intermédiaire (ni de I, ni de A, ni du plafond, ni de la réduction complémentaire). Cohérent avec D11.
  Les quarts de part (plafond 903,50 € et réduction 900,50 €) ne sont confirmés par aucun exemple officiel : arrondi
  unique en fin retenu, à confirmer au simulateur officiel au jalon J8.
- **Non sourcé** : aucun exemple officiel d'impôt en résidence alternée (seuls les nombres de parts, B05 p. 82) ni pour
  la réduction complémentaire de 1 801 € : les tests correspondants sont calculés depuis les paramètres sourcés et marqués
  NON SOURCÉS, à confirmer au simulateur au jalon J8.
- **Golden retenus avant décote** : 18 exemples officiels (brochure IR 2026, p. 371 et 373-378) comparés à l'impôt brut avant
  décote. L'exemple 5 (marié, 2 enfants, 54 000 €) vaut 2 112 € : impôt brut de l'exemple rédigé p. 371 ; la table p. 378
  donne 1 585 € après décote. Trois golden de nombre de parts (B05 p. 82). Le tableau 4 de B21 p. 370 (« premier revenu
  imposable plafonné ») est écarté : coquilles relevées par le verificateur-fiscal.
- **Choix de modélisation non sourcés** : une seule demi-part de l'article 195-1 lorsque la case L et l'invalidité du
  déclarant sont réunies, de nature invalidité (plafond 1 807 + réduction 1 801) ; la réduction complémentaire joue dès que le
  foyer est plafonné, quel que soit l'alinéa du plafond ; le veuf avec enfant (exclusif ou en résidence alternée) a la part
  supplémentaire ; case L admise pour un veuf sans enfant (art. 195-1) et refusée pour un couple ; l'invalidité du conjoint
  n'a de sens que pour un couple. À confirmer au simulateur (J8).
- **Sources** : BOFiP toujours inaccessible (HTTP 403) : aucune référence BOFiP.
- **Hors périmètre J2** : personnes invalides recueillies (art. 195-7), enfants majeurs rattachés, décote, CEHR, abattements,
  réductions d'impôt de droit commun.
- **Modèle ConditionPersonnelle (art. 195)** : `SituationFoyer` porte, pour le déclarant et pour le conjoint (autre que `Aucune`
  seulement pour un couple), une `ConditionPersonnelle` (`Aucune`, `Invalidite` = 195-1 c, d, d bis / 195-3 / 195-4 / 195-5,
  `AncienCombattant` = 195-1 f / 195-6). Marié : +0,5 par conjoint invalide (+1 si les deux) ; aucune demi-part 195-6 si un
  conjoint est invalide (non-cumul) ; sinon +0,5 une seule fois si au moins un conjoint est ancien combattant. Seul :
  une seule demi-part (195-1) ; ancien combattant avec enfant à charge rejeté (B05 p. 79) ; invalide avec enfant = 195-5.
- **Calcul exact sans division** : l'impôt du foyer est la somme taux × base avec des seuils multipliés par le nombre de parts
  (`Bareme.CalculerPourParts`), au lieu de N × barème(R / N) qui introduisait une erreur de représentation (ex. N = 3,
  R = 40 450 : 621,4999… au lieu de 621,50, soit 621 au lieu de 622). `Bareme.Calculer` est inchangé.
- **Doutes à confirmer au simulateur au jalon J8** : (1) case L et condition personnelle du déclarant réunies = une seule
  demi-part de nature invalidité/ancien combattant ; (2) réduction complémentaire de 1 801 appliquée dès que le foyer est
  plafonné, y compris par le plafond parent isolé (test `…NON_SOURCE`) ; (3) part supplémentaire du veuf (194 I) accordée
  aussi quand ses seuls enfants sont en résidence alternée ; (4) arrondi des quarts de part (903,50 / 900,50).
- **Golden J1 et filtre de `GoldenBaremeTests`** : les golden J2 (`qf-*`, `parts-*`) partagent le dossier `Golden/2025`
  avec les golden J1. `GoldenBaremeTests` lit désormais `bareme-*.json` au lieu de `*.json` : seul ce motif change, ses
  assertions et les 7 fichiers `bareme-*.json` sont inchangés (règle « millésime figé » respectée : elle porte sur les
  paramètres et les golden, non sur le code de test). Arbitrage du validateur (KO sur ce seul point) tranché ainsi.
- **Renvoi (2026-11-28)** : cas à vérifier au simulateur, voir `docs/fiscal/a-verifier-simulateur.md` : V02 (quarts de part,
  arrondi), V03 (réduction de 900,50), V04 (doute (2), voir D14), V05 (doute (1)), V06 (doute (3)), V07 (case L du veuf).

## D14 — Réduction complémentaire du quotient familial et case T — 2026-11-28
**Statut** : adoptée (interprétation provisoire, à confirmer au jalon J8).
Amende D13 (« Choix de modélisation non sourcés » et doute (2)).
- **Texte** (CGI art. 197 I-2, LEGIARTI000053542636, en vigueur depuis le 2026-02-21, vérifié le 2026-11-28 par
  verificateur-fiscal ; restitution par extraits, à relire mot pour mot sur Légifrance) :
  - 4e alinéa : « Les contribuables qui bénéficient d'une demi-part au titre des a, b, c, d, d bis, e et f du 1 ainsi que
    des 2 à 6 de l'article 195 ont droit à une réduction d'impôt égale à 1 801 € pour chacune de ces demi-parts lorsque la
    réduction de leur cotisation d'impôt est plafonnée en application du premier alinéa du présent 2. Cette réduction
    d'impôt ne peut toutefois excéder l'augmentation de la cotisation d'impôt résultant du plafonnement. » ;
  - 5e alinéa : même condition (« plafonnée en application du premier alinéa du présent 2 ») pour la réduction de 2 011 €
    des veufs ayant des enfants à charge ;
  - le 2e alinéa (parent isolé, 4 262 €) commence par « Toutefois » ; le 3e (case L, 1 079 €) par « Par dérogation aux
    dispositions du premier alinéa ».
- **Lecture retenue** : la réduction complémentaire suppose un plafonnement au titre du 1er alinéa. La case L, plafonnée
  « par dérogation » (3e alinéa), n'y ouvre pas droit (comportement déjà codé). Pour un parent isolé (case T) ayant une
  demi-part d'invalidité, celle-ci reste plafonnée par le 1er alinéa et le 2e alinéa n'est qu'une modulation
  (« Toutefois ») : la réduction est maintenue (comportement codé inchangé). La formule de D13 « quel que soit l'alinéa du
  plafond » est remplacée par cette lecture.
- **Non tranché par les sources** : ni la fiche 2041-FDC ni l'exemple B05 p. 84 n'ont pu être relus lors de cette
  vérification ; BOFiP inaccessible (HTTP 403). Cas à soumettre au simulateur officiel en J8 (foyer fictif) : parent
  isolé, 1 enfant invalide à charge exclusive, 2,5 parts, revenu imposable 100 000 € : 16 931 € (lecture retenue) ou
  18 732 € (sans réduction). Test `Reduction_complementaire_foyer_plafonne_par_case_T_enfant_invalide_NON_SOURCE` conservé.
- **Renvoi (2026-11-28)** : cas à vérifier au simulateur, voir `docs/fiscal/a-verifier-simulateur.md` : V04.

## D15 — J3 : décote, CEHR, CDHR — 2026-11-28
**Statut** : adoptée (arrondis et inférences à confirmer au simulateur officiel au jalon J8).
Complète D11 et D13 (arrondi). Amende D2 : le jalon J3 est étendu à la CDHR (CGI art. 224), applicable aux revenus 2025 ;
SPEC §4 amendée en conséquence.
- **Décote** (CGI art. 197 I-4 a ; LF 2026 art. 4 I.B.3°, applicable à l'IR dû au titre de 2025) : forfait 897 € (personne
  seule) ou 1 483 € (imposition commune), coefficient 0,4525 ; d = min(max(0 ; forfait − 0,4525 × I) ; I). Aucun seuil en
  paramètre : les seuils de la brochure (1 982 € et 3 277 €) se déduisent de la formule et servent de tests de cohérence.
  Le forfait ne dépend que de l'imposition commune, non du nombre de parts.
- **Arrondi avant décote (sourcé)** : I est l'impôt DÉJÀ ARRONDI de fin de quotient familial. Exemples officiels qui le
  prouvent : D7 (17 214 €, impôt 617,54 arrondi à 618, après décote 1 €) et D13 (32 486 €, impôt 1 021,46 arrondi à 1 021,
  après décote 0 €). `Decote.Calculer` rejette un impôt négatif ou non entier.
- **Arrondi après décote** : impôt après décote = Arrondir(I − d), UN SEUL arrondi (`Bareme.ArrondirImpot`). La décote n'est
  pas arrondie séparément : **choix NON SOURCÉ**. Les deux lectures ne diffèrent que si 0,4525 × I a une partie décimale de
  0,50 (ex. I = 1 000 seul : 556 ou 555 ; I = 1 400 ou 1 800 en couple). Test `…_cas_1000_seul_NON_SOURCE` ; à confirmer en J8.
  Les 16 exemples officiels D1 à D16 (golden `decote-*`) sont tous cohérents avec cette lecture.
- **Veuf l'année du décès** (imposé comme marié) : forfait 1 483 € par inférence, non sourcée ; dans le modèle, l'utilisateur
  saisit alors « Marie ».
- **Décote et CEHR/CDHR** : `ImpotBrut.Calculer` enchaîne barème, quotient familial et plafonnement, décote et renvoie l'impôt
  avant et après décote. La CEHR et la CDHR n'en font pas partie : contributions distinctes de l'impôt (223 sexies I-2),
  non réduites par la décote, dont l'assiette est le RFR (J5) ou des montants retraités ; elles sont calculées à part.
- **CEHR** (CGI art. 223 sexies) : barème 3 % / 4 % (250 000 et 500 000 € pour une personne seule ; 500 000 et 1 000 000 €
  en imposition commune) ; RFR fourni en entrée (calcul en J5). Lissage (II-1) appliqué seulement si les trois conditions
  sont réunies (RFR N ≥ 1,5 × M, RFR N-1 et N-2 ≤ seuil, passible de l'IR en France pour plus de la moitié des revenus en
  N-1 et N-2) ; la trace donne chaque motif de refus. **Arrondi** : à l'euro le plus proche de la contribution finale, par
  inférence de l'art. 1657, 1 (« cotisations d'impôts directs de toute nature ») et du renvoi de 223 sexies I-2 aux règles de
  l'IR : NON SOURCÉ explicitement. **Aucun exemple officiel chiffré** (brochure p. 326) : tous les tests sont calculés
  depuis les paramètres et marqués `NON_SOURCE`.
- **CDHR** (CGI art. 224) : la version applicable aux revenus 2025 est celle de la LF 2025 art. 10 (IV A de ce même article)
  (LEGIARTI000051200465) ; les modifications de la LF 2026 art. 2 ne valent qu'à compter des revenus 2026 et ne sont pas
  codées. Entrées fournies par l'appelant : revenu au sens du II, IR retraité (IV A), CEHR retraitée sans lissage (IV B),
  prélèvements libératoires, nombre de personnes à charge. **La liste du IV A n'est pas codée** (elle n'a été lue que
  partiellement : relecture intégrale nécessaire avant tout calcul de bout en bout). Seuils stricts (« dépasse »), décote CDHR
  si R ≤ 330 000 / 660 000 € (« inférieur ou égal »), CDHR = max(0 ; A − B), arrondi final à l'euro par inférence (NON SOURCÉ).
  Le traitement des enfants en résidence alternée parmi les personnes à charge est NON SOURCÉ. L'acompte (95 %, LF 2025
  art. 10 III) est hors périmètre. Aucun exemple officiel : tests calculés `NON_SOURCE`.
- **Hors périmètre J3** : abattements, revenus catégoriels, calcul du RFR, réductions et crédits d'impôt, abattement DOM
  (197 I-3), acompte de CDHR.
- **Sources** : BOFiP toujours inaccessible (HTTP 403) : aucune référence BOFiP.
- **Golden** : `decote-*.json` (16 exemples officiels, brochure IR 2026 p. 371, 374, 378 et B17 p. 332) ; l'impôt avant décote est
  recalculé depuis le barème sourcé quand il n'est pas imprimé (mention dans la `Source`). D1 et D16 (revenu non exploitable)
  sont testés sur `Decote.Calculer` seule, les autres de bout en bout par `ImpotBrut.Calculer`. Les motifs de
  `GoldenBaremeTests` (`bareme-*`) et de `GoldenQuotientFamilialTests` (`qf-*`, `parts-*`) n'attrapent pas `decote-*`.
- **Renvoi (2026-11-28)** : cas à vérifier au simulateur, voir `docs/fiscal/a-verifier-simulateur.md` : V08 (arrondi
  après décote), V09 (décote l'année du décès), V10 (arrondi de la CEHR), V11 (lissage de la CEHR), V12 (CDHR).

## D16 — Réduction complémentaire avec plafond parent isolé : confirmée au simulateur — 2026-11-28
**Statut** : adoptée.
Confirme la lecture retenue par D14 (D14 n'est pas réécrite) ; clôt le cas V04 de `docs/fiscal/a-verifier-simulateur.md`.
- **Source** : simulateur officiel « Calcul de l'impôt 2026 sur les revenus 2025, modèle complet »
  (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/), consulté le 2026-11-28.
- **Foyer fictif saisi** : situation C, case T, 1 enfant à charge titulaire d'une carte d'invalidité ; 1AJ = 111 111.
- **Résultat du simulateur** : 1 personne à charge ; 2,5 parts ; revenu fiscal de référence 100 000 ; revenu brut global 100 000 ;
  revenu net imposable 100 000 ; droits simples 18 732 ; réduction d'impôt complémentaire 1 801 ; impôt avant crédits 16 931 ;
  impôt sur le revenu net 16 931.
- **Constat** : la réduction complémentaire de 1 801 € s'applique quand le plafond de la case T (2e alinéa de l'art. 197 I-2)
  joue. Le moteur donne les mêmes valeurs sans modification de code (droits simples 18 731,52 arrondis à 18 732 ; réduction
  1 801 ; impôt 16 931).
- **Conséquences** : golden officiel au niveau du quotient familial
  `tests/ImpotSource.Core.Tests/Golden/2025/simulateur-qf-01-parent-isole-T-1enfant-invalide-100000.json` ; le même foyer saisi
  depuis 1AJ = 111 111 deviendra un golden de bout en bout au jalon J4. Le test
  `Reduction_complementaire_foyer_plafonne_par_case_T_enfant_invalide_NON_SOURCE` garde son nom (code inchangé) mais est
  désormais couvert par ce golden. Le résultat confirme aussi, pour J4, que la déduction de 10 % de 11 111,10 € n'est pas
  arrondie à l'euro supérieur (revenu net imposable 100 000 et non 99 999).

## D17 — J4 : abattements et déductions, revenu imposable 2025 — 2026-11-28
**Statut** : adoptée (inférences à confirmer au simulateur officiel : cas V13 à V24 de `docs/fiscal/a-verifier-simulateur.md`).
Complète D11 (arrondi du revenu imposable, étape amont) et D16.
- **Sources** : CGI art. 83 3°, 158 5 a, 157 bis, 156 II 2°, 163 quatervicies, 193 (Légifrance) ; brochure pratique IR 2026
  (salaires p. 107, pensions p. 117, charges p. 225-235, calcul de l'impôt p. 370, 372, 379-380). Les montants des revenus 2025
  (509, 14 555, 454, 4 439, 2 822, 17 670, 1 411, 28 430) résultent de l'indexation prévue par chaque article (comme la limite
  de la 1re tranche, 11 497 → 11 600 €, LF 2026 art. 4 I B 1° a et II A) et figurent au CGI depuis le décret n° 2026-562 du
  2026-06-29 (art. 2) ; 6 855 € (art. 196 B) est fixé par LF 2026 art. 4 I A. BOFiP toujours inaccessible (HTTP 403).
- **A1** : le minimum spécifique des demandeurs d'emploi inscrits depuis plus d'un an n'existe dans aucune source admise
  consultée (art. 83 en vigueur et versions antérieures, brochure p. 107 et 379) : non codé.
- **A2 — Arrondi** (art. 193 : « le revenu imposable ainsi que les différents éléments ayant concouru à sa détermination sont
  arrondis à l'euro le plus proche », 0,50 compté pour 1) : les montants saisis sont des euros entiers (montant négatif ou non
  entier rejeté) ; la déduction de 10 % (par personne) et l'abattement de 10 % des pensions (par pensionné) sont arrondis ; le
  revenu imposable est arrondi en fin. Arrondi de la déduction elle-même plutôt que du net : inférence (V14, V17). Le cas D16
  (1AJ = 111 111 → 100 000) écarte l'arrondi à l'euro supérieur.
- **A3 — Salaires** : déduction d = arrondi(10 % × S) ; si d < 509, d = min(509 ; S) ; si d > 14 555, d = 14 555 (par membre du
  foyer). Frais réels saisis (1AK) : ils remplacent la déduction forfaitaire, même à 0 (null = déduction forfaitaire ; une case
  1AK saisie à 0 vaut option pour des frais réels nuls). Ils peuvent dépasser le salaire : le net négatif s'impute sur les autres
  revenus du foyer (inférence, V15) ; revenu brut global plancher à 0 (déficit global reportable hors périmètre).
- **A4 — Pensions** : abattement individuel a_i = min(max(arrondi(10 % × P_i) ; 454) ; P_i), puis abattement du foyer
  min(Σ a_i ; 4 439). Aucune répartition du plafond entre pensionnés (non sourcée) : seul le net de pensions du foyer est calculé ;
  la trace donne a_i par personne puis le plafond du foyer (V16 à V18).
- **A5 — Art. 157 bis** : seuils inclusifs (≤ 17 670 ; ≤ 28 430) ; assiette = revenu net global, après charges (V19) ; condition
  par déclarant : plus de 65 ans au 31 décembre (saisie) ou condition d'invalidité de l'art. 195 (`ConditionPersonnelle.Invalidite`) ;
  l'ancien combattant n'y ouvre pas droit ; montant doublé si les deux déclarants d'un couple la remplissent (V20, V21) ; jamais
  pour une personne à charge ; abattement limité au revenu net global.
- **A6 — Charges** : CSG déductible (6DE, saisie), pensions alimentaires (enfant majeur : plafond 6 855 €, doublé si l'enfant est
  marié ou pacsé ou chargé de famille et que le contribuable en assume seul l'entretien, V22 ; autres pensions 6GU au montant
  réel), PER (déduction = min(cotisations ; plafond de l'année + non-utilisés des 3 années précédentes saisis depuis l'avis) ;
  mutualisation 6QR par addition des plafonds et des cotisations du couple ; trace : plafond de l'année puis reliquats du plus
  ancien au plus récent ; excédent perdu, V23). Total des charges limité au revenu brut global (aucun déficit créé, brochure
  p. 225 et 235, V24) ; l'ordre d'imputation entre charges, non documenté, est sans effet sur le revenu imposable.
- **A7 — Hors périmètre J4** : art. 196 B (personnes rattachées), majoration de 25 % des pensions alimentaires (6GI, 6GJ, 6GP :
  texte légal non vérifié), forfaits d'hébergement (4 075 €), CSG déductible calculée sur 2DF (J5), déficits antérieurs
  (6FA à 6FL), 6DD, cases salariales autres que 1AJ-1DJ et 1AK-1DK, pensions autres que 1AS-1DS, revenus de capitaux et fonciers (J5).
- **PER, report des plafonds** : la LF 2026 art. 10 porte de 3 à 5 ans le report des plafonds non utilisés, sans date
  d'application lue ; la brochure 2026 dit 3 ans. Le millésime 2025 saisit les non-utilisés de 2022, 2023 et 2024. À trancher
  avant tout calcul de plafond pour un millésime ultérieur.
- **Golden** : seuls deux mécanismes ont des exemples officiels : PER (brochure p. 233-234, exemple E1, golden `per-01` et `per-02` ;
  le reliquat de 1 200 € de Monsieur est placé en N-1, sans effet sur les totaux) et l'arrondi de l'art. 193 (p. 372, golden
  `arrondi-193-01`). Golden de bout en bout depuis la déclaration : `simulateur-foyer-01` (D16). Les autres tests de J4 sont
  calculés et suffixés `_NON_SOURCE`.
- **Modèle** : `Foyer` (déclarants 1 et 2, personnes à charge, charges) ; `RevenuImposable.Calculer(foyer, parametres)` ; nouvelle
  surcharge `ImpotBrut.Calculer(Foyer, ParametresImpot, ParametresRevenuImposable)`, signatures J1 à J3 inchangées. Les montants
  des records de saisie sont validés dans leurs accesseurs, y compris sous `with`. Clé documentaire `arrondiRevenuImposable`
  (0,5) ajoutée à `abattements.json` pour sourcer l'arrondi de l'art. 193.
- **Renvoi** : cas à vérifier au simulateur V13 à V24.

## D18 — J5 : revenus catégoriels, PFU, RFR, prélèvements sociaux ; corrections de la CDHR — 2026-11-28
**Statut** : adoptée (lectures confirmées au simulateur officiel sauf mention NON SOURCÉ : cas V25 à V54, V10 et V12 de
`docs/fiscal/a-verifier-simulateur.md`).
Complète D15 (CEHR, CDHR) et D17 (revenu imposable). **Amende D15** sur deux points de la CDHR (arrondi, résidence alternée).
- **Sources** : CGI art. 200 A, 158 3 2°, 154 quinquies II, 150-0 A et 150-0 D, 32, 156 I 3°, 1417 IV 1°, 223 sexies, 224 ; CSS
  art. L136-6 et L136-8 ; LFSS 2026 (loi n° 2025-1403 du 2025-12-30) art. 12 ; LF 2026 (n° 2026-103) art. 42 et 126 (Légifrance) ;
  brochure pratique IR 2026 p. 121-135, 137-155, 157-159, 341-363, 369-382. BOFiP toujours inaccessible (HTTP 403). La brochure
  ne contient **aucun exemple chiffré** pour ces mécanismes : les golden J5 viennent du **simulateur officiel** (« Calcul de
  l'impôt 2026 sur les revenus 2025, modèle complet », https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/,
  consulté le 2026-11-28 ; calibrage : le foyer V04 redonne D16 à l'euro près).
- **Taux** : PFU 12,8 % (200 A 1 B 1°, inchangé par la LF 2026). **PS sur les revenus du patrimoine imposés par rôle : 18,6 %**
  (CSG 10,6 % + CRDS 0,5 % + solidarité 7,5 %) : la LFSS 2026 art. 12 I 2° a porte la CSG de L136-8 I 2° de 9,2 % à 10,6 %
  « à compter de l'imposition des revenus de l'année 2025 » (II 1°) ; **revenus fonciers maintenus à 17,2 %** (CSG 9,2 %, L136-8
  IV 1°). Produits de placement versés en 2025 (L136-7) : PS prélevés à la source à 17,2 % en 2025, non recalculés (la hausse ne
  vaut qu'à compter du 1.1.2026). CSG déductible : 6,8 points (154 quinquies II). La LF 2026 ne modifie aucun de ces taux pour
  les revenus 2025 ; la loi n° 2026-534 art. 65 ne vise que les revenus 2026 et suivants.
- **A1 — RCM** : sans 2OP, PFU sur l'assiette brute (2DC + 2FU + 2TS + 2TR), ni abattement ni frais, montant arrondi à l'euro,
  un seul arrondi sur la somme RCM + plus-values (V34, V54) et non réduit par la décote (V25). Avec 2OP (option globale, 200 A 2) : (2DC + 2FU) − arrondi(40 % × (2DC + 2FU)) + 2TS + 2TR − 2CA
  (2FU ouvre droit à l'abattement, V46), frais après abattement (V36), revenu net plancher 0 et frais ignorés sans 2OP (V49) ;
  CSG déductible = arrondi(6,8 % × (2BH + 2DF)) **seulement si 2OP** (V26, V44, V47 : la brochure p. 133 laissait entendre une
  déduction de 2DF sans option, le simulateur ne l'applique pas), ajoutée à 6DE. 2CK : crédit imputé après l'impôt total, restituable (V32).
- **A2 — Plus-values** : 3VG (déjà nette des moins-values de l'année et antérieures) au PFU ; avec 2OP, 3VG − 3SG au barème ;
  3SG sans 2OP ou supérieure à 3VG refusée comme par le simulateur (V27, V48) ; 3VH sans effet sur l'impôt 2025 (moins-value reportable). 3SL, 3UA, 3VA
  hors périmètre.
- **A3 — Revenus fonciers** : micro-foncier 4BE ≤ 15 000 (au-delà, saisie refusée, V37), net = 4BE − arrondi(30 % × 4BE) (V42) ;
  micro et réel non cumulables. Réel : 4BA − 4BD (plancher 0) ; 4BB sans effet sur l'impôt 2025 ; 4BC (≤ 21 400, plafonné par
  la 2044) imputé sur le revenu global, 4BD alors sans effet (V30, V31).
- **A4 — RFR** (1417 IV 1°) = revenu net imposable + revenus et plus-values au PFU (montant brut) + abattement de 40 % et 3SG
  (si 2OP) + déduction PER **effective**, après limitation des charges au revenu brut global, la CSG déductible s'imputant en
  premier (V52, V53) ; CSG déductible, pensions alimentaires, 157 bis et déficit foncier non réintégrés (V25, V26, V28, V33, V45).
  Ordre d'imputation des pensions alimentaires entre la CSG et le PER : non testé (NON SOURCÉ).
- **A5 — PS par rôle** : base RCM = (2DC + 2FU + 2TS + 2TR) − 2BH − 2CG − 2DF ; base plus-values = 3VG avant abattement ; base
  foncière = revenu foncier net. **Arrondi** : un montant CSG-CRDS arrondi par taux (11,10 % et 9,70 %) et un montant de
  solidarité (7,5 %) sur la base cumulée (V29 : 1 807 et non 1 806 ; V42). Le seuil de recouvrement de 61 € n'est pas modélisé
  (V43). La CSG déductible sur les PS payés en 2026 relève des revenus 2026.
- **A6 — CEHR** : assiette = RFR calculé (ou fourni) ; arrondi à l'euro le plus proche **confirmé** (V10 : 1 501,50 → 1 502 ;
  V38). Lissage : V11 reste ouvert.
- **A7 — CDHR (amende D15)** : R = RFR − abattement de 40 % (224 II 1°, l'abattement pour durée de détention restant inclus ;
  non discriminé au simulateur, V51 : NON SOURCÉ pour un foyer redevable) ;
  B = impôt au barème après décote + PFU + CEHR, avant imputation du 2CK (V39), + majorations ; la CEHR retenue
  dans B est celle de droit commun, sans lissage (IV B ; NON SOURCÉ au simulateur, aucun cas de lissage passé, voir V11). **Résidence alternée : 1 500 € par
  enfant** comme pour un enfant à charge exclusive (V40 ; la lecture « 750 € » envisagée en D15/V12 est infirmée). **Arrondi :
  A est arrondi à l'euro avant la différence, B est une somme de montants entiers** (V41b : 19 906 ; l'arrondi final unique de
  D15 donnerait 19 907, lecture infirmée). Millésime non publié : correction directe de `Cdhr.Calculer`, les tests calculés
  `NON_SOURCE` de J3 concernés étant mis à jour ; aucun golden modifié. Liste du IV A de l'art. 224 (réductions et crédits
  rajoutés) : relue, aucun de ces dispositifs n'entre dans le périmètre J5 ; à coder avec J6.
- **Statut des textes cités** : la valeur de chaque paramètre repose sur des sources admises par CLAUDE.md (brochure pratique
  IR 2026, simulateur officiel, CGI et lois de finances sur Légifrance). Le Code de la sécurité sociale (L136-6, L136-8), la LFSS
  2026 (loi publiée au JO, assimilée à une loi de finances pour l'application de CLAUDE.md) et l'ordonnance n° 96-50 sont cités en
  référence complémentaire ; les textes de la CRDS et du prélèvement de solidarité n'ont pas été relus, leurs taux reposent sur
  la brochure p. 124 et sur le simulateur (V29, V42, V50, V54).
- **Hors périmètre J5** : réductions et crédits d'impôt (J6), PAS (J7), BIC/BNC/LMNP (v2), 2AB, abattements 3SL/3UA/3VA,
  prélèvements libératoires (2DH, 2XX…) et cases CDHR associées, déficits RCM reportables, revenus exceptionnels (quart).
- **Renvoi** : cas V25 à V54 ; statuts de V10 (confirmé) et V12 (infirmé sur deux points, corrigé).

## D19 — Correctifs V08 (décote arrondie) et V55 (frais réels et déduction forfaitaire) — 2026-11-28
**Statut** : adoptée (V08 et V55 infirmés par le simulateur officiel, puis corrigés). Corrige D15 (V08) et D17 (V55) sans les
réécrire. Aucun millésime publié (revenus 2025 non encore publié) : correction directe, tracée dans `docs/fiscal/CHANGELOG-FISCAL.md`.
- **Source** : simulateur officiel « Calcul de l'impôt 2026 sur les revenus 2025, modèle complet »
  (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm), consulté le 2026-11-28.
- **V08 — décote arrondie avant soustraction (corrige D15, « arrondi après décote »)** : D15 retenait un seul arrondi de
  I − d (choix expressément NON SOURCÉ). Le simulateur, pour C et 1AJ = 22 990 (revenu net imposable 20 691), donne droits
  simples 1 000, décote 445, impôt 555 (l'ancien moteur : décote 444,50, impôt 556). Nouvelle règle : décote d arrondie à
  l'euro le plus proche (0,50 compté pour 1), impôt après décote = I − arrondi(d). Appui textuel partiel : CGI art. 1657, 1,
  al. 4 (l'arrondi s'applique aussi aux « majorations, réductions et dégrèvements ») ; art. 197 I-4 a ne dit rien de l'arrondi.
  Le simulateur fait foi. Les 16 golden brochure `decote-*` (D1 à D16) restent verts et inchangés : ils ne divergent que si
  0,4525 × I a une partie décimale de 0,50 (I ≡ 200 mod 400), ce qu'aucun n'est ; plusieurs portent une décote non arrondie
  (ex. 514,65), le test compare donc la décote arrondie sans modifier les JSON. Cas discriminants non sourcés : V56.
- **Golden** : `simulateur-verdicts-V08-decote-arrondie.json` (attendu 555), rouge prouvé (556) avant correction.
- **V55 — frais réels et déduction forfaitaire (corrige D17 A3)** : D17 A3 faisait remplacer la déduction de 10 % par les
  frais réels saisis (1AK…), même inférieurs, et même à 0. Le simulateur, pour C, 1AJ = 50 000, 1AK = 4 000, conserve la
  déduction forfaitaire de 10 % (5 000) : revenu net imposable 45 000 (ancien moteur : 46 000) ; contrôle 1AK = 8 000 :
  42 000. Nouvelle règle : par membre du foyer, déduction retenue = max(déduction forfaitaire, frais réels), les frais réels
  ne l'emportant que s'ils lui sont strictement supérieurs ; une case 1AK à 0 donne donc la déduction forfaitaire. Base
  textuelle : CGI art. 83 3° présente les frais réels comme une option du salarié mais ne contient aucune règle de comparaison ;
  brochure p. 107 et BOFiP non lus (PDF illisible, BOFiP 403) : **le simulateur fait foi** (règle du projet). La trace porte une
  ligne expliquant le choix retenu. Points non sourcés (V57) : forfait de comparaison pris après minimum et plafond, comparaison
  par personne, frais réels retenus sans plafond.
- **Rejeux** : V02, V03, V05, V06, V07 avec leur saisie d'origine en 1AK (revenu net imposable 99 000 / 99 000 / 59 400 /
  59 400 / 39 600) sont des tests `NON_SOURCE` (`FraisReelsV55Tests`) ; leurs verdicts simulateur (saisie sans 1AK) sont des
  golden. Golden V55 et V55b. Aucun golden existant modifié.
- **Statuts** : V08 et V55 passent à « corrigé ». Fiches V56 (décote sur 0,50) et V57 (frais réels) inscrites ouvertes.
