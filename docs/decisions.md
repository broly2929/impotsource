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
**Renvoi (2026-11-29)** : close par D41 (arbitrage de Broly).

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

## D20 — Réductions et crédits d'impôt du jalon J6 (règles adoptées, source simulateur) — 2026-11-28
**Statut** : adoptée. Corrige D18 (A7, B de la CDHR) sans la réécrire. Millésime revenus 2025 non publié : correction directe, tracée dans
`docs/fiscal/CHANGELOG-FISCAL.md`. Cas V58 à V75 dans `docs/fiscal/a-verifier-simulateur.md`.
- **Source** : simulateur officiel « Calcul de l'impôt 2026 sur les revenus 2025, modèle complet »
  (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm), consulté le 2026-11-28 ; textes : CGI art. 200, 199 sexdecies,
  200 quater B, 199 quater F, 199 quater C, 200-0 A, 1657, 1665 bis, 224 ; loi n° 2026-103 art. 28 II (7UQ) ; brochure pratique IR 2026. BOFiP inaccessible.
- **Nature** : dons et scolarité = réductions (non restituables, limitées à l'impôt après décote, l'excédent est perdu, V64) ; salarié à domicile, garde et
  cotisations syndicales = crédits restituables, comme le 2CK.
- **Dons (D20c, D20d)** : l'excédent de 7UD et 7UQ au-delà de 1 000 € / 2 000 € bascule à 66 % (V58) ; les dons à 75 % retenus ne sont pas soumis à la limite
  de 20 % du revenu imposable ; reports imputés avec 7UF dans cette limite.
- **Salarié à domicile** : plafonds 12 000 / 15 000 (première année) / 20 000 (invalidité) + majorations, aides déduites avant le plafond. Le simulateur
  compte comme âgé de plus de 65 ans (majoration de 1 500 €) un déclarant né en 1960 ou avant, et un déclarant sans 0DA ; le moteur compte « moins de 65 ans »
  sans année de naissance (V74, écart expliqué : l'application exigera 0DA).
- **Correction du B de la CDHR (V62a, V62b)** : le simulateur calcule B après les réductions et après les crédits J6 (aucun dispositif J6 ne figure dans la
  liste du IV A de l'art. 224) ; le 2CK reste hors de B (V39). Lecture « B avant réductions » infirmée (CDHR 35 699 au lieu de 42 299 et 40 699).
- **Plafonnement global** : seuls le salarié à domicile et la garde sont plafonnés parmi les dispositifs J6 ; l'excédent au-delà de 10 000 € est ajouté à
  l'impôt avant crédits, les crédits restant imputés en totalité (V63 : 4 250).
- **Seuil de 61 €** (art. 1657, 1 bis) : impôt avant crédits (PFU compris) inférieur à 61 € et impôt net positif : montant mis en recouvrement 0 ; impôt avant
  crédits d'au moins 61 € : dû même si l'impôt net est inférieur (S61f) ; impôt net négatif : restitution même sous le seuil (V61a). Hors prélèvements sociaux (V43).
- **Seuil de 8 €** (art. 1965 L) : NON appliqué, le simulateur restitue 7 € (V61c) ; aucun code, documenté seulement.
- **8EA** (art. 1665 bis) : solde = impôt net (ou montant mis en recouvrement) + 8EA (V67 : 6 104 + 1 200 = 7 304). 8HV et 8HW (PAS) : J7.
- **Arrondi** : un arrondi à l'euro par dispositif (V60), paramètre d'arrondi existant (art. 1657, 1) ; arrondis non discriminés par le simulateur : V68 (dons),
  V72 (cotisations syndicales).
- **Hors v1** : liste en SPEC § 10 (investissements locatifs et forestiers, participations, outre-mer, crédits 2042 C PRO, dépendance, rente-survie, prestation
  compensatoire, PPRT, bornes de recharge, dons annexes 7UH/7UJ/7UO/7VA/7VM/7VC, sous-plafonds des services à la personne, avance immédiate 7HB, 7AG, crédits sur
  revenus étrangers).
- **Golden** : 44 fichiers `simulateur-j6-*.json` (le cahier des charges annonçait 40 : le tableau compte 41 cas, auxquels s'ajoutent les 3 cas de borne V76), foyers fictifs saisis en cases ; aucun golden existant modifié.
- **Borne du seuil de 61 € (V76, confirmée après revue)** : « strictement inférieur à 61 € » ; PFU 60 : IR non mis en recouvrement ; 61 et 62 : dus (S61-borne-469, 477, 485). Le cahier des charges ne la donnait pas.
- **SPEC (amendement)** : le périmètre couvert par J6 est au § 2 (« Réductions et crédits d'impôt (D20) »), la liste hors v1 reste au § 10.
- **Cas non sourcés ouverts** : V68 à V75.

## D21 — Prélèvement à la source du jalon J7 (règles adoptées, source simulateur) — 2026-11-28
**Statut** : adoptée. Millésime revenus 2025 non publié. Paramètres : `src/ImpotSource.Regles/Millesimes/2025/pas.json`, tracés dans
`docs/fiscal/CHANGELOG-FISCAL.md`. Cas V77 à V87 dans `docs/fiscal/a-verifier-simulateur.md`.
- **Sources** : CGI art. 204 A, 204 C, 204 D, 204 F, 204 G, 204 H (LEGIARTI000054373568, en vigueur depuis le 2026-07-01, et versions antérieures
  LEGIARTI000053542654, LEGIARTI000051765116), 204 J, 204 M, 1657, 1663 B, 1663 C, 1965 L ; loi n° 2026-103 art. 4 (grilles) (Légifrance) ;
  simulateur officiel « Calcul de l'impôt 2026 sur les revenus 2025, modèle complet »
  (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm) et sa « Fiche de calcul du taux de prélèvement à la source »
  (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/taux/taux_pas.php), consultés le 2026-11-28. BOFiP inaccessible (HTTP 403) ; chapitre PAS de
  la brochure IR 2026 non extrait (aucun exemple officiel de la brochure utilisé). Le simulateur affiche le taux de foyer applicable à compter de
  septembre 2026, les taux individualisés, l'acompte mensuel et le solde après 8HV/8HW : il est la source des golden J7.
- **Taux de foyer (204 H I)** : taux = E / F × 100 arrondi à la première décimale (0,50 compté pour un) ; E = A × B / C arrondi à l'euro (D, crédit
  conventionnel, nul en v1) ; A = impôt du barème après quotient familial et décote, avant réductions et crédits, hors PFU, CEHR et CDHR (RED, HR, PFU) ;
  A = 0 si l'impôt n'est pas mis en recouvrement (< 61 €, V79 : 60 → 0 %, 62 → 0,3 %) ; B = revenus nets imposables soumis au PAS ; C = revenu brut
  global avant CSG déductible, charges et abattement 157 bis (V78, V78b, MIX) ; F = salaires et pensions pour leur montant **déclaré** (avant déduction
  de 10 %, frais réels ou abattement) + revenus fonciers nets (V77, FR, PEN).
- **Taux nul (204 H II)** : impôt nul les deux dernières années et RFR < 29 310 € par part ; codé sur indicateur saisi, non vérifiable au simulateur (V85).
- **Taux individualisés (204 M)** : conjoint aux revenus propres les plus faibles : impôt sur ses revenus propres + moitié des revenus communs, moitié des
  parts, décote de la personne seule ; l'autre conjoint : (E du foyer − taux non arrondi du premier × ses revenus PAS − taux non arrondi du foyer ×
  revenus communs PAS) / ses revenus PAS ; seuls les taux finals sont arrondis (I5 infirme l'usage des taux arrondis) (V80, golden V80, V80b, ENF, I3, I4,
  I5, MIX).
- **Grilles par défaut (204 H III)** : grilles LF 2026 pour les revenus versés à compter du 2026-05-01, grilles 2025 avant ; date d'effet inférée de la
  LF 2026 art. 4 II.B (V81, non vérifiable au simulateur).
- **Acomptes (204 C, 204 G, 1663 C)** : assiette = revenus fonciers nets de 2025 ; acompte IR mensuel = arrondi(assiette × taux / 12), acompte de
  prélèvements sociaux = arrondi(assiette × 17,2 % / 12), chaque ligne arrondie séparément (V82, AR10014, AR10021, AR10112) ; trimestriel sur option
  (V86, non sourcé). **Seuil de 5 €** (1663 C) : non appliqué, le simulateur affiche des acomptes de 3 € (V87b, V87c) ; documenté seulement, comme le seuil
  de 8 € (D20).
- **Modulation (204 J)** : baisse admise si le prélèvement estimé est inférieur de plus de 5 % au prélèvement sans modulation (pondération 2/3 – 1/3) ;
  la règle « 10 % et 200 € » de la consigne est abrogée depuis 2023 (loi n° 2022-1726). Non vérifiable au simulateur (service authentifié) : V83.
- **Régularisation (204 A 3)** : solde = impôt dû (impôt net, 0 sous 61 €, négatif en cas de restitution de crédits) − 8HV − 8IV − 8HW − 8IW ; positif :
  à payer ; négatif : remboursé ; pas de seuil de 8 € (R4 : 5) ; sous 61 €, PAS remboursé en totalité (R3) ; prélèvements sociaux ajoutés à part (R5 :
  3 408) (V84, golden R1 à R7). L'avance 8EA reste dans le solde (J6), sans golden combiné.
- **Hors v1** : BIC, BNC, BA ; crédit d'impôt étranger (D) ; abattement d'un demi-SMIC des contrats courts ; majoration de 11 % des revenus de 204 C soumis
  à la grille ; bornes proportionnelles des périodes non mensuelles ; majoration de 1729 G ; mensualisation du solde de plus de 300 € (1663 B) ; zones
  d'outre-mer pour le taux de foyer (seules les grilles sont codées).
- **Golden** : 38 fichiers `simulateur-j7-*.json` (35 cas du tableau de la fiche + V87, V87b, V87c ajoutés après constat du seuil de 5 € non
  appliqué ; lecture initiale « seuil appliqué » corrigée avant commit), foyers fictifs saisis en cases ; aucun golden existant modifié.

## D22 — Campagne J8 contre le simulateur officiel : six correctifs du moteur (source simulateur) — 2026-11-28
**Statut** : adoptée. Corrige D20 (V68, V71) et D21 (taux individualisés, A du taux de foyer, régularisation) sans les réécrire. Millésime revenus 2025
non publié : correction directe, tracée dans `docs/fiscal/CHANGELOG-FISCAL.md`. Rapport : `docs/fiscal/campagne-j8.md` ; cas V88, V89 inscrits.
- **Source** : simulateur officiel « Calcul de l'impôt 2026 sur les revenus 2025, modèle complet »
  (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, requête `cgi-bin/calc-2026.cgi`), consulté le 2026-11-28 :
  122 golden `simulateur-j8-*.json` (30 foyers types, 39 bornes, 20 aléatoires de graine 20261128, 18 cas Vxx, 15 foyers discriminants), outil
  `tools/simulateur/` (hors solution, exclu de la CI). Comparaison de tous les champs, sans tolérance (`GoldenCampagneJ8Tests`).
- **D1 — Régularisation (corrige la lecture NON SOURCÉE de V84, D21)** : montant global = solde d'IR (impôt dû − 8HV − 8IV − 8HW − 8IW, 8EA compris) +
  prélèvements sociaux restants (PS dus − 8HX − 8IX, signés) ; positif : montant restant à payer ; négatif : montant remboursé. Le remboursement d'impôt
  est donc imputé sur les PS, et un excédent d'acomptes 8HX est remboursé (T04, T27). Références : CGI art. 204 A 3, 1663 B ; la compensation n'est
  sourcée que par le simulateur.
- **D2 — Taux individualisés (art. 204 M ; corrige D21)** : taux de l'autre conjoint = (E du foyer − taux **arrondi** du conjoint faible × ses revenus
  − taux de foyer **arrondi** × revenus communs) / ses revenus, arrondi à une décimale (T02, T10, A08, V57c ; D2d, D2e départagent) ; revenus propres
  nets égaux : taux de foyer pour les deux conjoints (I5, T29, D2a, D2c, D2f). La lecture de D21 « I5 infirme l'usage des taux arrondis » est erronée :
  I5 relève de l'égalité des revenus. Égalité sur les revenus nets : NON SOURCÉE (V88).
- **D3 — A du taux de foyer (art. 204 H I ; corrige D21)** : A = 0 seulement si A lui-même (impôt du barème après décote, avant réductions) est
  strictement inférieur à 61 € ; le moteur testait l'impôt avant crédits (B35 : A 2 104, taux 5,3 % alors que les dons annulent l'impôt ; V69 ; D3a :
  A 46 + PFU 102 → A = 0 ; D3b, D3c). V79, B60, B62 inchangés.
- **D4 — Dons (corrige D20 ; V68 infirmé)** : un arrondi par taux : arrondi(75 % × base 75) + arrondi(66 % × base 66 retenue) (V68 : 1 + 1 = 2).
- **D5 — B de la CDHR (corrige D20 ; V71 infirmé)** : la part « impôt après décote − réductions − crédits J6 » de B n'est pas plafonnée à 0 (V71 :
  B 150 346, CDHR 53 254). B total négatif et excédent du plafonnement global dans B : NON SOURCÉS.
- **D6 — Prélèvements sociaux sous 61 € (précise V43)** : PS affichés mais non mis en recouvrement si leur total est strictement inférieur à 61 €
  (même paramètre `seuilMiseEnRecouvrement`), seuil apprécié sur les seuls PS ; acomptes 8HX / 8IX imputés en entier (A03, D6a à D6e). Aucun texte
  admis ne fonde cette règle (l'art. 1657 1 bis ne vise que l'IR) : le simulateur fait foi. Cas V89 (acomptes supérieurs aux PS) non sourcé.
- **Correspondance des champs** (test seulement) : NAPTIR = impôt net avant le seuil de 61 € (V73b, D7a), NUMBA = B hors foncier, CHTOT hors CSG
  déductible, montants intermédiaires de la CDHR comparés dans son seul champ d'application, PER mutualisé comparé en somme ; champs écartés justifiés
  dans `GoldenCampagneJ8Tests`.
- **Cas statués** : confirmés V51, V56, V57, V72, V73, V75 ; infirmés et corrigés V68, V71 (et lectures non sourcées de V80, V84) ; V43 précisé ; V69
  non discriminant ; toujours non vérifiables : V11, V22, V70, V81, V83, V85, V86.
- **Codes de trace** : `DonsReductionBrute` et `DonsArrondi` remplacés par des codes par taux (75 / 66) ; nouveaux codes `PasIndividualiseRevenusEgaux`,
  `RegularisationRembourse`, `RegularisationPsSousSeuil`.
- **Millésime** : aucune divergence inexpliquée ne reste : le millésime revenus 2025 / imposition 2026 passe au statut « vérifié au simulateur officiel »
  (SPEC § 2), dans le périmètre v1 ; il n'est pas encore publié (figé à la publication).

## D23 — Références de D22 (art. 1663 B, seuil des prélèvements sociaux) et divergence J8-D8 (excédent du plafonnement global dans B de la CDHR) — 2026-11-28
**Statut** : adoptée. Corrige les références de D22 sans la réécrire (deux premiers points : documentaires, aucune règle modifiée) et corrige une règle
(dernier point, divergence J8-D8 : B de la CDHR, corrige D20 et D22 D5) avec un golden ajouté (`simulateur-j8-D8a.json`) ; aucun golden existant modifié.
Millésime revenus 2025 non publié : correction directe, tracée dans `docs/fiscal/CHANGELOG-FISCAL.md`. Vérification par verificateur-fiscal sur
Légifrance le 2026-11-28 (BOFiP : HTTP 403 ; impots.gouv.fr : connexion réinitialisée, brochure non consultée).
- **D22, D1 (compensation du solde d'IR et des PS) : la référence « CGI art. 1663 B » est inexacte comme fondement de la compensation.**
  L'art. 1663 B (LEGIARTI000033780786, en vigueur depuis le 2019-01-01,
  https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000033780786) dit au 1 que le solde de l'IR est recouvré « après imputation des réductions et
  crédits d'impôt, prélèvements, retenues à la source et acomptes », et au 3 qu'un solde de plus de 300 € est mensualisé ; il ne mentionne ni les
  prélèvements sociaux ni aucune compensation. L'art. 204 A 3 (LEGIARTI000033812067) fonde l'imputation du PAS sur l'IR et la restitution de l'excédent,
  sans plus. Aucun texte admis trouvé ne fonde la compensation IR / PS : **elle est sourcée par le seul simulateur officiel** (cas T04, T27, A02, A09, A17,
  A18). Références à retenir : solde d'IR : « CGI art. 204 A 3, 1663 B 1, 1657 1 bis » ; compensation : « simulateur officiel seul ». La référence 1663 B
  de D21 (mensualisation du solde de plus de 300 €, 1663 B 3) reste exacte. La constante de référence de `RegularisationPas` (solde d'IR) reste valable ;
  ses lignes de compensation citent déjà le simulateur et D22.
- **D22, D6 (PS inférieurs à 61 € non mis en recouvrement) : aucun texte admis ne fonde cette règle ; elle suit le simulateur officiel seul.**
  L'art. 1657 1 bis du CGI (LEGIARTI000051219510) ne vise que les cotisations d'impôt sur le revenu. Signalé pour décision de Broly, sans l'adopter :
  le code de la sécurité sociale, art. L136-6 III (LEGIARTI000051218166, version du 2025-02-16), publié sur Légifrance mais hors de la liste des sources
  admises de CLAUDE.md (qui ne nomme que le CGI), prévoit un seuil de 61 € « par article de rôle » pour la contribution sociale sur les revenus du
  patrimoine, avant imputation des prélèvements de l'art. L136-6-1 ; son extension à la CRDS et au prélèvement de solidarité n'a pas été vérifiée.
  Tant que la liste des sources n'est pas amendée, D6 reste « simulateur seul ».
  → Voir D25 (2026-11-28) : la liste des sources est amendée et le fondement de D6 précisé.
- **Divergence J8-D8 — B de la CDHR : excédent du plafonnement global inclus (corrige D20 et D22 D5 ; divergence trouvée à l'étape 0 de J9).** Le contrôle des
  montants intermédiaires de la CDHR hors champ d'application a révélé un écart d'un euro sur IMPCDHR (B33 : 4 397 au simulateur, 4 396 au moteur,
  excédent du plafonnement global 1). Foyer discriminant `D8a` ajouté à `tools/simulateur/foyers/divergences.json` avant interrogation (C, 0DA = 1985,
  0CF = 1, 1AJ = 20 000, 3VG = 1 000 000, 7DB = 17 000, 7DG, 7GA = 3 500 ; dans le champ de la CDHR) : simulateur officiel
  (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28) : excédent 250, IMPCDHR 147 720, CDHR 55 880,
  impôt net 202 100 ; moteur avant correctif : 147 470, 56 130, 202 350. Règle adoptée : B = impôt après décote − réductions − crédits J6 + excédent du
  plafonnement global (art. 200-0 A) + PFU + CEHR + majorations, c'est-à-dire l'impôt effectivement dû. Texte : CGI art. 224 III 2° et IV A 2°
  (LEGIARTI000051200465, version du 2025-02-16 au 2026-02-21, https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000051200465/2025-12-31) muet
  sur l'art. 200-0 A (LEGIARTI000051213369) ; le IV A 2° raisonne sur « l'avantage en impôt procuré », ce qui concorde avec le simulateur sans le dire :
  **règle sourcée par le simulateur**. Aucun dispositif J6 ne figure dans la liste du IV A 2°, la question d'un double compte ne se pose pas en v1.
  Golden `simulateur-j8-D8a.json` (123 golden de campagne) ; test de capture `DivergenceJ8D8Tests`.

## D24 — Conception de l'optimiseur (jalon J9) — 2026-11-28
**Statut** : proposée par l'orchestrateur le 2026-11-28, appliquée au jalon J9. Aucune règle fiscale nouvelle ; aucun golden existant modifié.
- **Rôle** : `ImpotSource.Optimiseur` construit des variantes d'un même foyer fictif saisi, appelle le moteur (`ImpotFoyer.Calculer` avec
  `ParametresFoyer` fournis par l'appelant, PAS compris) sur chacune et compare les résultats. Il n'ajoute aucune règle fiscale : toute grandeur
  fiscale (plafond, limite, admissibilité d'une saisie) est lue dans un résultat du moteur ou dans la saisie ; une variante que le moteur refuse
  (exception de validation) est signalée « non calculable » avec le message du moteur, sans contrôle propre.
- **Dépendances** : Core et Regles (SPEC § 3) ; jamais App ; Core ne dépend jamais d'Optimiseur. Tests d'architecture : Optimiseur -> App interdit,
  Core -> Optimiseur interdit, aucun `System.Net` ni `System.IO` ; analyseur d'API bannies (horloge, aléa, culture implicite, environnement, console,
  E/S, réseau) comme pour Core.
- **Déterminisme et localité** : calcul séquentiel (aucun parallélisme), aucune horloge, aucun aléa ; même entrée, même sortie et même ordre.
- **Leviers v1** (SPEC ne les énumérant pas, liste retenue sur consigne de Broly ; amendement de SPEC proposé, non appliqué) :
  1. frais réels ou déduction de 10 %, par déclarant (montant des frais réels saisi ou fourni) ;
  2. option pour le barème (2OP) ou PFU ;
  3. micro-foncier ou régime réel, si les deux saisies sont fournies (recettes brutes 4BE, résultat de la 2044 en 4BA / 4BB / 4BC) et admises par
     le moteur ;
  4. dons (7UF) et versements PER (6NS / 6NT) jusqu'au plafond disponible lu dans le moteur : **simulations d'effet marginal**, présentées à part,
     hors classement, sans recommandation de dépenser.
  Écarté en v1 : rattachement d'un enfant majeur ou pension alimentaire (le moteur ne modélise pas le rattachement, art. 196 B ; l'ajouter est une règle
  fiscale de Core, hors J9 ; la comparaison exige en outre la déclaration propre de l'enfant). Amendement proposé, non appliqué.
- **Variantes** : produit cartésien des leviers 1 à 3 applicables (au plus 16 variantes, situation saisie comprise) ; identifiant stable construit à
  partir des choix ; ordre de génération fixe.
- **Sortie** (`ResultatOptimisation`) : pour chaque variante, impôt net, prélèvements sociaux dus, total payé (impôt dû + PS dus, hors 8EA, PAS et
  acomptes déjà versés), RFR, taux PAS de foyer, écart avec la situation saisie, trace complète du moteur (impôt puis PAS). Classement par total
  croissant, à égalité par identifiant (ordinal). Libellés neutres (« variante », « écart ») ; aucun verbe de conseil. Mention légale de SPEC § 1
  portée par le modèle de résultat.
- **Performance** : le PAS reste calculé pour chaque variante (le taux de foyer est une sortie demandée) ; optimisation seulement si une mesure la
  rend nécessaire. Mesure (Release, médianes) : `ImpotFoyer.Calculer` 0,094 ms avec PAS, 0,048 ms sans ; optimisation complète d'un foyer type
  (16 variantes, 39 points d'effet marginal) 6,3 ms : aucune optimisation (détail dans `docs/state.md`).
- **Amendement de SPEC appliqué le 2026-11-28 sur décision de Broly** : les deux amendements « proposés, non appliqués » ci-dessus (leviers v1 ; rattachement d'un enfant
  majeur et pension écartés, jalon dédié ultérieur) figurent désormais dans SPEC § 2 « Optimiseur (D24) » ; aucune règle de D24 modifiée.
- **Expositions dans Core** (sans effet sur aucun résultat ni aucune trace existants) : `VersementsPer.PlafondDisponible`,
  `ResultatRegularisation.PrelevementsSociauxDus`, `ResultatDons.Limite` renseignée même sans don. Golden : 21 `simulateur-j9-*.json`
  (`docs/fiscal/campagne-j9.md`), cas V90 à V95.
- **Précision (2026-11-29, étape 0 de J10)** : SPEC § 2 définit le « total payé » et le départage, sans changer le code : les variantes non calculables viennent
  après toutes les variantes calculables, ordonnées entre elles par identifiant (ordinal), comme le fait déjà `Optimiseur.Optimiser`.

## D25 — Sources admises : code de la sécurité sociale et ordonnance n° 96-50 ; fondement de D6 (PS sous 61 €) — 2026-11-28
**Statut** : adoptée sur décision de Broly (2026-11-28, option A). Amendement documentaire : valeur du paramètre, golden et code de production inchangés.
Vérification par verificateur-fiscal sur Légifrance le 2026-11-28 (BOFiP : HTTP 403).
- **Sources admises** : s'ajoutent « code de la sécurité sociale (Légifrance) » et « ordonnance n° 96-50 du 24 janvier 1996 (JO / Légifrance) » à la liste
  de CLAUDE.md (CGI art. 235 ter est couvert par le CGI). Reportées dans CLAUDE.md, SPEC § 9, l'agent verificateur-fiscal et l'en-tête de CHANGELOG-FISCAL.
- **Fondement de D6** : CSS art. L136-6 III, 4e alinéa (LEGIARTI000051218166, version en vigueur depuis le 2025-02-16, inchangée au 2026-11-28 ; applicable
  aux revenus 2025 ; https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000051218166). Passage, confirmé mot à mot par lecture en fragments qui se
  chevauchent (deux lectures concordantes ; WebFetch passe par un modèle intermédiaire, un contrôle visuel de la page reste prudent) :
  « Il n'est pas procédé au recouvrement de la contribution lorsque le montant total par article de rôle, avant imputation des prélèvements prévus à
  l'article L. 136-6-1, est inférieur à 61 euros. » Pour la CRDS : ordonnance n° 96-50 art. 15 II (LEGIARTI000037949589) : « Il n'est pas procédé au
  recouvrement lorsque le montant total par article de rôle est inférieur à 61 euros » et renvoi au III de L136-6. Pour le prélèvement de solidarité :
  CGI art. 235 ter (LEGIARTI000037949145), renvoi « mêmes règles » que L136-6, sans seuil exprès.
- **Ce que ces textes fondent** : le seuil de 61 €, son caractère exclusif (« strictement inférieur » : 60 non recouvré, 61 recouvré), l'appréciation
  avant imputation des prélèvements de L136-6-1 (acomptes 8HX / 8IX, sous réserve de la correspondance des cases, non vérifiée), l'inclusion des revenus fonciers.
- **Ce qui reste « simulateur officiel seul »** : (E1) l'agrégation CSG + CRDS + prélèvement de solidarité en un seul total (les textes énoncent le seuil
  pour chaque contribution ; une lecture par prélèvement ne recouvrerait rien pour un total de PS voisin de 61 €) ; (E2) l'appréciation sur les seuls PS,
  hors IR et PFU (cas D6c) : compatible avec le texte, non énoncée ; (E3) le sort des acomptes 8HX / 8IX sous le seuil, imputés en entier (L136-6-1 les impute
  sur le montant « dû », sans dire si une contribution non recouvrée reste due ; V89, ouvert) ; (E6) le périmètre exact (ci-dessous).
- **Périmètre (E6)** : le seuil des textes vise les contributions sur les revenus du patrimoine recouvrées par rôle (L136-6, L136-6-1) ; les prélèvements
  déjà opérés à la source sur les produits de placement (L136-7) sont exclus de l'assiette (L136-6 I). Or le moteur calcule les PS sur tout le RCM
  déclaré (2DC, 2FU, 2TS, 2TR, `CalculCategories`), sur les plus-values (3VG) et sur le foncier, et inclut ce montant dans le total comparé à 61 € (`RegularisationPas`) : il n'isole pas les PS
  prélevés à la source. Le simulateur officiel concorde avec le moteur sur les golden existants, mais la frontière n'est pas établie par un texte :
  **cas V96 ouvert** (`docs/fiscal/a-verifier-simulateur.md`).
- **Références mises à jour** : paramètre `seuilMiseEnRecouvrement` (`reductions-credits.json`, valeur 61 inchangée) ; D23 : renvoi seul vers D25 (aucune réécriture ; D22 inchangée) ; CHANGELOG-FISCAL (correctif de référence). Le libellé de trace de `RegularisationPas` (« aucun texte admis ne la fonde ») n'est pas modifié
  (code de production inchangé, consigne de Broly) : écart de libellé consigné dans `docs/state.md`, à corriger au jalon suivant.

## D26 — Procédure des clôtures suivantes : commit de clôture par `git commit-tree`, sans force-push — 2026-11-29
**Statut** : adoptée sur décision de Broly (2026-11-29, option 1). Aucune règle fiscale ; procédure seulement.
- **Constat** (2026-11-28) : `main` est issue de `git checkout --orphan` (première clôture, `cbef3eb`) ; `travail` et `main` n'ont aucune base commune, et `git merge --squash travail`
  échoue (« refusing to merge unrelated histories »).
- **Décision** : la clôture crée un commit dont l'arbre est celui de `travail` et dont le parent est `origin/main` (`git commit-tree "travail^{tree}" -p origin/main`), amène `main` sur ce commit
  (`git reset --hard`, `main` seule), vérifie `git diff main travail` vide, puis pousse en fast-forward. Jamais de `--force`. « Un seul commit » = un commit de plus par jour sur `main`.
- **Conséquence** : l'historique de `origin/main` n'est jamais réécrit ; deux clôtures le même jour sont possibles (2026-11-28 : `cbef3eb`, puis celle du 2026-11-29). CLAUDE.md, « Clôture de journée », amendé (incrémental).

## D27 — Interface WPF (jalon J10) : projet `ImpotSource.Presentation` (MVVM testable sous Linux) — 2026-11-29
**Statut** : adoptée par l'orchestrateur le 2026-11-29 sur consigne de Broly (J10 : « si la logique de présentation exige un projet hors des 4 projets cibles, créer
une décision avant de coder »). Aucune règle fiscale nouvelle ; aucun golden modifié.
- **Constat** : `ImpotSource.App` cible `net10.0-windows` (WPF) ; un projet de tests qui la référence ne s'exécute pas sous Linux (framework Windows Desktop absent à
  l'exécution), et `ImpotSource.Linux.slnf` l'exclut. La logique de présentation (validation de saisie, correspondance cases → `Foyer`, mise en forme, trace, optimiseur)
  doit pourtant être testée sous Linux, en TDD.
- **Décision** : un cinquième projet `src/ImpotSource.Presentation` (`net10.0`, bibliothèque, mêmes réglages que les autres bibliothèques : `InvariantGlobalization`,
  pas d'usings implicites, analyseur d'API bannies comme Optimiseur : horloge, aléa, culture implicite, environnement, console, E/S, réseau). Il porte les ViewModels
  (`INotifyPropertyChanged`, `INotifyDataErrorInfo` du BCL ; aucune bibliothèque MVVM tierce), la validation de saisie, la correspondance vers le `Foyer` du Core,
  la mise en forme des résultats et de la trace, l'appel de l'optimiseur. Références : Core, Regles, Optimiseur. `ImpotSource.App` référence Presentation et ne
  contient que les vues XAML, les convertisseurs d'affichage et un code-behind réduit à `InitializeComponent` et au `DataContext`.
  Tests : `tests/ImpotSource.Presentation.Tests` (xUnit, `Assert` natif), dans `ImpotSource.Linux.slnf` et `ImpotSource.sln`.
- **Tests d'architecture** : Core ne dépend ni de Presentation ni d'App (référence et types) ; Regles et Optimiseur ne dépendent ni de Presentation ni d'App ;
  Presentation ne dépend pas d'App, ne référence aucune assembly WPF (`PresentationCore`, `PresentationFramework`, `WindowsBase`, `System.Xaml`), ni `System.Net`,
  ni `System.IO` (aucune E/S en J10) ; Presentation entre dans les projets « hors App » sans réseau. App n'étant pas construite sous Linux, un contrôle de ses sources
  (fichiers `.cs`, `.xaml`, `.csproj`) interdit tout usage réseau, toute E/S de fichier et toute référence de paquet.
- **Aucune règle fiscale dans Presentation** : tout montant affiché vient du moteur (`ImpotFoyer.Calculer`, PAS compris, paramètres `FabriqueParametres.Foyer(2025)`)
  ou de l'optimiseur. Seule dérivation : l'indicateur « plus de 65 ans » de l'art. 157 bis (`RevenusPersonne.PlusDe65Ans`) est déduit de l'année de naissance par
  `naissance ≤ année des revenus − âge` avec les paramètres du millésime (`ParametresReductionsCredits.AnneeRevenus`, `SalarieDomicileAgeMajoration`), lecture confirmée
  au simulateur (V74, bornes B21 et B22 de la campagne J8) et identique à celle des tests (`SaisieCases`). Les refus du moteur (`ArgumentException`) sont affichés
  avec leur message, sans contrôle propre de cohérence fiscale.
- **Saisie** : cases de la 2042 que le moteur gère (celles de `SaisieCases.CasesSaisie`) ; montants en euros entiers, positifs ou nuls ; espaces (dont insécables)
  admis comme séparateurs de milliers ; refus motivé (en français) des décimales, du signe, des lettres. **Année de naissance obligatoire** pour chaque déclarant
  (0DA, et 0DB pour un couple) : sans elle, le simulateur officiel suppose plus de 65 ans et le moteur moins de 65 ans (V74) ; l'obligation supprime l'ambiguïté.
- **Recalcul** : à chaque modification, si la saisie est valide, le moteur et l'optimiseur sont rappelés (mesure J9 : 6,3 ms) ; si elle ne l'est pas, le panneau
  de résultat affiche « saisie incomplète » et la liste des erreurs, jamais un résultat périmé.
- **Formats fr-FR indépendants de la machine** : mise en forme par un `NumberFormatInfo` construit explicitement (séparateur décimal « , », séparateur de milliers
  U+202F espace fine insécable, « € » précédé de U+00A0, pourcentage « 7,2 % » avec U+00A0), jamais par `CultureInfo("fr-FR")` (indisponible en mode
  `InvariantGlobalization` et différente entre NLS et ICU) ni par la culture courante ; tests sous fr-FR, en-US et th-TH.
- **Mention légale** : la mention de SPEC § 1 (`Optimiseur.MentionLegale`) est exposée par le ViewModel principal et affichée en permanence (bandeau non masquable).
- **Données** : 100 % local, aucune télémétrie, aucun appel réseau. **En J10, aucun foyer n'est enregistré** : l'enregistrement de SPEC § 7
  (`%LOCALAPPDATA%\ImpotSource`, extension `.impotsource`, DPAPI, mot de passe en option) est reporté à un jalon ultérieur ; `.gitignore` et `tools/garde-donnees.sh`
  refusent déjà tout fichier `*.impotsource` et `*.impotsource.bak`.
- **Écrans en J10** (SPEC § 5) : foyer, revenus, charges, réductions et crédits, PAS, récapitulatif (résultat détaillé et trace), variantes de l'optimiseur ; panneau
  de résultat permanent. **Hors J10** : préremplissage depuis l'avis N-1, fiche de report case par case, export PDF, mode vérification (SPEC § 6), enregistrement.
- **Compilation de l'App** : construite par la CI Windows (solution complète) ; sur la VM Linux, contrôle de compilation complémentaire par
  `dotnet build src/ImpotSource.App/ImpotSource.App.csproj -p:EnableWindowsTargeting=true` (XAML compilé, exécution impossible) ; l'affichage et l'exécution ne
  sont vus que sous Windows.


## D28 — Enregistrement du foyer (jalon J11) : format `.impotsource` v1, chiffrement, emplacement — 2026-11-29
**Statut** : adoptée par l'orchestrateur le 2026-11-29 sur consigne de Broly (J11 : « si un point manque [à SPEC § 7], créer une décision avant de coder, avec des
primitives .NET uniquement »). Précise D5, D6 et SPEC § 7 ; amende D27 sur deux points (E/S confinées dans Presentation, code-behind d'App). Aucune règle fiscale ; aucun golden modifié.
- **Manques de SPEC § 7** : algorithme, dérivation de la clé, format du fichier, gestion des versions, emplacement du code d'E/S (D27 interdit `System.IO` dans Presentation).
- **Primitives** : BCL .NET 10 seulement — `AesGcm`, `Rfc2898DeriveBytes.Pbkdf2`, `HKDF`, `RandomNumberGenerator`, `CryptographicOperations.FixedTimeEquals`, `System.Text.Json` ;
  DPAPI par `System.Security.Cryptography.ProtectedData`, fourni par le framework partagé Windows Desktop (`Microsoft.WindowsDesktop.App`) : **aucun paquet NuGet ajouté**,
  `verif-licences.sh` inchangé. `RandomNumberGenerator` est un aléa cryptographique, distinct de `System.Random` (toujours banni).
- **Contenu en clair** : JSON UTF-8 `{"contenu":1,"millesime":2025,"champs":{"<code>":"<texte saisi>",…}}` : le texte brut de chaque champ du `FormulaireSaisie` (cases et alternatives de
  l'optimiseur) dont la valeur diffère de la valeur initiale ; au chargement, tous les champs sont remis à leur valeur initiale puis renseignés (une seule revalidation, un seul recalcul).
  L'aller-retour porte sur la saisie, non sur un résultat : le résultat est recalculé par le moteur. Refus : `contenu` ≠ 1, millésime différent de celui du ViewModel, code de champ inconnu,
  JSON invalide. Aucune date ni information machine dans le fichier.
- **Chiffrement** : AES-256-GCM, nonce aléatoire de 12 octets à chaque enregistrement, étiquette de 16 octets ; **l'en-tête entier (octets 0 à la fin des données de protection)
  est la donnée associée** : toute modification d'un octet de l'en-tête ou du chiffré est détectée.
- **Mode 1, compte Windows (défaut, D6)** : clé de contenu aléatoire de 32 octets, protégée par DPAPI (`DataProtectionScope.CurrentUser`, entropie complémentaire UTF-8
  « ImpotSource.Enregistrement.v1 ») ; nouvelle clé à chaque enregistrement. Fichier lisible par le seul compte Windows qui l'a écrit, sur la même machine.
- **Mode 2, mot de passe (option, D6)** : remplace DPAPI (fichier portable d'un compte ou d'une machine à l'autre). Mot de passe normalisé NFC, encodé UTF-8, 8 caractères au moins,
  saisi deux fois à l'enregistrement. Clé maîtresse = PBKDF2-HMAC-SHA256 (sel aléatoire de 16 octets, **600 000 itérations, fixées par la version 1 du format**, non lues du fichier),
  32 octets ; clé AES = HKDF-Expand(SHA-256, maîtresse, 32, « ImpotSource v1 cle ») ; vérificateur = HKDF-Expand(SHA-256, maîtresse, 32, « ImpotSource v1 verificateur »),
  stocké dans l'en-tête et comparé en temps constant : il distingue un mot de passe faux d'un fichier falsifié. Le mot de passe n'est pas conservé en mémoire : après ouverture ou
  enregistrement, seuls la clé AES, le sel et le vérificateur le sont, pour « Enregistrer » sans redemande.
- **Format v1** (entiers little-endian) :
  `0` magie ASCII « IMPOTSRC » (8) ; `8` version du format, uint16 = 1 ; `10` mode, octet (1 = compte Windows, 2 = mot de passe) ;
  mode 1 : `11` longueur du blob DPAPI, uint32 (1 à 4 096), puis le blob ; mode 2 : `11` sel (16), `27` vérificateur (32) ;
  puis nonce (12), étiquette (16), chiffré (reste). Fichier limité à 16 Mio à la lecture.
- **Erreurs d'ouverture** (motif et message en français, ViewModel inchangé en cas d'échec) : fichier introuvable ou illisible ; format non reconnu (magie absente, fichier trop court) ;
  version de format inconnue (« version N non prise en charge, version maximale 1 ») ; mode de protection inconnu ; mot de passe incorrect (vérificateur différent) ;
  protection du compte indisponible (DPAPI refuse : autre compte Windows ou autre machine) ; fichier corrompu ou falsifié (longueurs incohérentes, étiquette GCM invalide) ;
  contenu invalide (JSON, version de contenu, millésime, champ inconnu). Sel ou vérificateur falsifiés sont signalés comme « mot de passe incorrect » (limite admise).
- **Emplacement (SPEC § 7, à la lettre)** : enregistrement **uniquement** dans `%LOCALAPPDATA%\ImpotSource` (ou un sous-dossier), extension `.impotsource` ; tout autre
  chemin est refusé avec un message. Refus supplémentaire si le chemin ou l'un de ses parents contient un dossier `.git` (jamais sous un clone). Écriture atomique : fichier
  temporaire `<nom>.impotsource.tmp` dans le même dossier puis remplacement. Ouverture : depuis n'importe quel dossier (lecture seule). Le dossier racine est fourni par App
  (`Environment.GetFolderPath(LocalApplicationData)`), injecté dans Presentation (tests : dossier temporaire hors dépôt). `.gitignore` et `garde-donnees.sh` refusent aussi `*.impotsource.tmp`.
- **Architecture (amende D27)** : format, chiffrement, contenu et orchestration (Ouvrir, Enregistrer, Enregistrer sous) dans `ImpotSource.Presentation`, espace de noms
  `ImpotSource.Presentation.Enregistrement`, testables sous Linux. `System.IO` n'est admis que dans l'espace de noms `ImpotSource.Presentation.Enregistrement.Disque` (stockage
  local, un type) : test d'architecture restreint en conséquence, et suppression de l'analyseur d'API bannies (RS0030) limitée à ce seul fichier, contrôlée par un test de sources.
  `System.Net`, `System.Windows` et WPF restent interdits dans tout Presentation. Interfaces injectées : protection du compte (DPAPI), dialogues (choix de fichier, mode de
  protection et mot de passe, confirmation d'abandon des modifications, message d'erreur). App : implémentation DPAPI et dialogues (`Microsoft.Win32.OpenFileDialog` /
  `SaveFileDialog`, fenêtre de mot de passe à `PasswordBox`), menu Fichier (Ouvrir Ctrl+O, Enregistrer Ctrl+S, Enregistrer sous Ctrl+Maj+S) ; le code-behind d'App peut contenir
  des gestionnaires d'événements d'une instruction déléguant au ViewModel ou aux services (en plus de `InitializeComponent` et du `DataContext`). Les interdits de `SourcesAppTests`
  (réseau, `System.IO`, `File.`, `Directory.`, `Process.Start`, `PackageReference`, `Registry`) restent en vigueur pour App.
- **État du document** : chemin courant, indicateur « modifié » (titre de fenêtre suffixé d'un astérisque), confirmation avant d'abandonner des modifications (ouverture d'un autre
  dossier, fermeture de la fenêtre). « Enregistrer » sans chemin courant équivaut à « Enregistrer sous ».
- **Réseau** : aucun ; contrôlé par les tests d'architecture existants (Presentation sans `System.Net`) et `SourcesAppTests`.

## D29 — Reliquats de J11 : confirmation d'abandon, dérivation hors du thread de l'interface, filet global d'exceptions — 2026-11-29
**Statut** : adoptée par l'orchestrateur le 2026-11-29 sur consigne de Broly (étape 0 de J12). Précise D28 par renvoi, sans le réécrire. Aucune règle fiscale ; aucun golden modifié.
- **Confirmation d'abandon (décision de Broly, 2026-11-29)** : à l'ouverture d'un autre dossier, la confirmation d'abandon des modifications **précède** le choix du fichier
  (comportement de J11, conservé). Solde la « précision de lecture » et la remarque non bloquante correspondantes de J11 partie A (`docs/state.md`).
- **Dérivation du mot de passe hors du thread de l'interface** : les deux dérivations PBKDF2 de D28 (création de la protection par mot de passe à l'enregistrement, ouverture d'un
  fichier en mode 2) s'exécutent sur un thread de travail (`Task.Run`), attendues de façon asynchrone ; les dialogues restent sur le thread de l'interface (reprise par le contexte
  de synchronisation). `DocumentFoyer` expose `OuvrirAsync`, `EnregistrerAsync`, `EnregistrerSousAsync` et un indicateur `CalculEnCours` (notifié) ; pendant un calcul, une nouvelle
  opération est refusée sans effet (pas de double clic), `PeutFermer()` renvoie faux sans dialogue. App : commandes Ouvrir / Enregistrer / Enregistrer sous désactivées, contenu de la
  fenêtre principale désactivé et curseur d'attente tant que `CalculEnCours` est vrai. `Task.Run` (thread de travail unique, séquentiel) n'est pas un parallélisme au sens de D24 :
  `System.Threading.Tasks.Parallel` reste banni.
- **Filet global d'exceptions** (App) : `Application.DispatcherUnhandledException` (exception marquée traitée : l'application continue, la saisie peut être enregistrée),
  `AppDomain.CurrentDomain.UnhandledException` (fin inévitable : message seulement), `TaskScheduler.UnobservedTaskException` (exception marquée observée, message). Le message est
  construit par Presentation (testable sous Linux) : texte fixe en français et **nom du type** de l'exception seulement, **jamais** son `Message`, sa pile ni ses données (un message
  du moteur peut contenir des montants du foyer). **Aucun journal**, aucun fichier écrit, aucun envoi.
- **Code-behind d'App** : les gestionnaires du filet (App.xaml.cs) comptent deux ou trois instructions (marquer traité / observé, afficher le message) ; exception admise à la règle « une instruction » de D28, limitée à ces trois gestionnaires et à une méthode d'affichage privée.

## D30 — Exécutable Windows autonome (jalon J12) : publication, version, licences du runtime, CI — 2026-11-29
**Statut** : adoptée par l'orchestrateur le 2026-11-29 sur consigne de Broly (J12 : « si un point manque [à SPEC § 8 et D9], décision avant de coder »). Précise D9 et SPEC § 8 ;
diffère deux de leurs points (signature, GitHub Releases). Aucune règle fiscale ; aucun golden modifié.
- **Manques de SPEC § 8 / D9** : mode de déploiement, fichier unique, architectures, ReadyToRun, trimming, nom et version de l'exécutable, icône, reproductibilité, licences du runtime embarqué.
- **Déploiement** : `dotnet publish` de `ImpotSource.App`, **autonome** (`--self-contained`), **fichier unique** (`PublishSingleFile`), bibliothèques natives incluses dans le fichier
  (`IncludeNativeLibrariesForSelfExtract`), **compression** du contenu (`EnableCompressionInSingleFile` : 65 Mo au lieu de 140 Mo mesurés le 2026-11-29, décompression en mémoire au lancement).
  Les bibliothèques natives de WPF sont extraites par l'hôte .NET au premier lancement dans `%TEMP%\.net\…` (dossier de l'hôte, hors du dossier de l'exécutable) ; aucun autre
  fichier n'est écrit. Aucun .NET, aucun git à installer ; lancement par double clic.
- **Architecture** : **win-x64 seule**. win-arm64 non publiée en J12 (Windows 11 sur Arm exécute les binaires x64 par émulation) ; à reprendre sur demande.
- **ReadyToRun : non** (les assemblies du runtime sont déjà précompilées dans les paquets runtime ; gain marginal sur nos cinq assemblies). **Trimming : non** (non pris en charge par WPF).
- **Nom** : `ImpotSource-<version>-win-x64.exe` (renommage du fichier publié ; le nom d'assembly `ImpotSource.App` est inchangé : les tests d'architecture le citent).
- **Version, source unique** : `<Version>` dans `Directory.Build.props` (SemVer ; avant la v1, `0.<jalon>.<correctif>` : **0.12.0**) ; `IncludeSourceRevisionInInformationalVersion=false`
  (pas de hash git dans la version : même version sur `travail` et `main`). Lue à l'exécution par Presentation (attribut `AssemblyInformationalVersion` de son assembly, toutes les assemblies
  partageant la même source) ; le **millésime** est celui du ViewModel (« Revenus 2025 — imposition 2026 »). Affichage : **titre** « ImpotSource 0.12.0 — Revenus 2025 — imposition 2026 »
  (précédé du nom du dossier, D28) et fenêtre **« À propos »** (menu Aide) : nom, version, millésime, mention légale de SPEC § 1, licence MIT (texte de `LICENSE`), composants tiers
  embarqués (runtime .NET et Windows Desktop, MIT) avec renvoi à `THIRD-PARTY-NOTICES.txt`. Les ressources de version Win32 de l'exécutable (`FileVersion`, `ProductVersion`) ne sont
  renseignées que par une publication **sous Windows** (CI) ; la publication croisée depuis Linux sert au contrôle du développeur seulement.
- **Icône** : icône par défaut en J12 ; une icône propre au projet (dessinée pour lui, sans élément tiers) est inscrite au backlog.
- **Reproductibilité** : `Deterministic` (déjà), `ContinuousIntegrationBuild=true` (chemins de sources normalisés), `DebugType=embedded` (aucun `.pdb` à côté de l'exécutable),
  restauration verrouillée sur le RID ; à SDK identique, deux publications donnent la même empreinte SHA-256 (contrôlé par double publication). Le script affiche la version du SDK
  et celle du runtime embarqué.
- **Script** : `tools/publier-exe.ps1` (Windows, CI) et `tools/publier-exe.sh` (Linux, publication croisée) : sortie par défaut dans `artifacts/publication/` (ignoré par `.gitignore`),
  affichage de la taille et de l'empreinte SHA-256, fichier `<exe>.sha256` (format `sha256sum`), `THIRD-PARTY-NOTICES.txt` généré.
- **Licences du runtime embarqué** : les paquets runtime (`downloadDependencies` des `project.assets.json` : `Microsoft.NETCore.App.Runtime.win-x64`,
  `Microsoft.WindowsDesktop.App.Runtime.win-x64`, hôte, etc.) sont contrôlés par `tools/verif-licences.sh` comme les autres paquets (expression SPDX du `.nuspec`, liste blanche).
  `THIRD-PARTY-NOTICES.txt` est **généré à la publication** depuis les paquets runtime réellement embarqués (fichiers `LICENSE` et `THIRD-PARTY-NOTICES` des paquets, recopiés tels quels,
  versions citées) : il accompagne l'exécutable (dossier de publication, artefact de CI) et n'est pas versionné (il suit exactement la version du runtime embarquée).
- **CI** (effet à la prochaine clôture) : après les tests, publication sous Windows par `tools/publier-exe.ps1`, contrôle des licences (runtime compris), **test de fumée** de
  l'exécutable publié (copié hors du dépôt : démarrage, fenêtre principale affichée, titre et `ProductVersion` cohérents avec `<Version>`, aucun fichier créé à côté de l'exécutable ni
  sous le dépôt), puis **artefact du run** `ImpotSource-<version>-win-x64` : exécutable, `.sha256`, `THIRD-PARTY-NOTICES.txt`. **Pas de GitHub Release automatique** (à décider avec Broly).
- **Signature de code : non faite en J12** (pas de certificat) : SmartScreen avertit au premier lancement (« Windows a protégé votre ordinateur », éditeur inconnu) ; procédure de
  contournement et contrôle de l'empreinte documentés dans `docs/state.md`. SPEC § 8 (« signé », « GitHub Releases ») reste la cible ; amendé de façon incrémentale pour le signaler.

## D31 — Emplacement d'enregistrement : partout sauf sous un dépôt git ; dossier initial des dialogues (étape 0 de J13) — 2026-11-29
**Statut** : adoptée le 2026-11-29 sur **décision de Broly**. **Amende D28 par renvoi** (point « Emplacement (SPEC § 7, à la lettre) »), sans le réécrire ; les autres points de D28 et D29
sont inchangés. Aucune règle fiscale ; aucun golden modifié.
- **Emplacement d'écriture** : l'enregistrement d'un fichier `.impotsource` est admis **dans n'importe quel dossier** (Documents, Bureau, Téléchargements, clé USB…), **sauf** si le dossier
  cible ou l'un de ses parents, **en remontant jusqu'à la racine du volume**, est un dossier nommé `.git` ou contient une entrée `.git` (dossier, ou fichier d'un worktree) : jamais sous
  un clone, même profond. La restriction à `%LOCALAPPDATA%\ImpotSource` de D28 est levée ; ce dossier n'a plus de rôle particulier.
- **Règles conservées de D28 et du correctif du 2026-11-29** : extension `.impotsource` obligatoire ; chemin **absolu** exigé (un chemin relatif est refusé) ; validation du chemin
  **brut**, avant `Path.GetFullPath`, identique sur toutes les plateformes, appliquée à **chaque segment situé après la racine du volume** (`Path.GetPathRoot`), « . » et « .. » laissés à la
  normalisation : refus d'un point ou d'un espace final, des caractères `< > : " | ? * \` et 0x00-0x1F, des noms réservés Windows (noms piégeux toujours refusés) ; écriture atomique par
  `<nom>.impotsource.tmp` dans le même dossier puis remplacement. Un seul motif de refus d'emplacement, `EmplacementRefuse` (un dossier absent donne `EcritureImpossible`, ci-dessous).
- **Liens (revue de l'étape 0, 2026-11-29)** : le contrôle « jamais sous un dépôt git » porte aussi sur la **cible réelle** : liens symboliques et jonctions du fichier, du dossier
  cible et de chacun de ses parents résolus (cible finale) avant le contrôle ; un `<nom>.impotsource.tmp` préexistant est supprimé (le lien lui-même, jamais sa cible) puis recréé sans
  suivre de lien. Les préfixes `\\?\` et `\\.\` sont refusés.
- **Dossiers** : l'écriture ne crée plus de dossier : le dossier cible doit exister (il est choisi dans le dialogue système) ; sinon `EcritureImpossible`.
- **Dossier initial des dialogues** (Ouvrir et Enregistrer sous) : **Documents** de l'utilisateur (`Environment.SpecialFolder.MyDocuments`, fourni par App et injecté dans Presentation ;
  dossier temporaire dans les tests), ou, s'il existe, le **dossier du dernier fichier ouvert ou enregistré avec succès pendant la session** (mémoire seulement, rien n'est écrit sur
  disque, rien n'est conservé d'une session à l'autre). Un échec d'ouverture ou d'enregistrement ne change pas le dernier dossier.
- **SPEC § 7** : amendée de façon incrémentale (« Dossiers utilisateur stockés dans %LOCALAPPDATA%\ImpotSource » remplacé par renvoi à D31).
- **Garde** : `tools/garde-donnees.sh` et `.gitignore` inchangés (ils refusent déjà `*.impotsource`, `.bak`, `.tmp`) ; le refus sous un dépôt git reste la protection côté application.
- **Retours de Broly sous Windows (2026-11-29)** : J11 et J12 testés, conformes ; Ctrl+S et Ctrl+Maj+S proposent tous deux le choix « compte Windows / mot de passe » : **c'est voulu**.

## D32 — Import du PDF de la déclaration de revenus (jalon J13) : document visé, cases reprises, bibliothèque, format attendu — 2026-11-29
**Statut** : adoptée par l'orchestrateur le 2026-11-29 sur consigne de Broly (J13 : « cadrage avant code »). Précise SPEC § 5 (préremplissage) ; **s'articule avec D7 sans le réécrire** :
D7 (import d'un PDF d'**avis d'impôt**, v1.x) reste inchangée et non réalisée ; D32 porte sur la **déclaration**. Aucune règle fiscale ; aucun golden modifié.
- **Document visé** : le PDF de la **déclaration de revenus** (formulaire 2042, et ses annexes éventuelles dans le même fichier) téléchargé par l'usager depuis son espace particulier
  impots.gouv.fr, rubrique « Documents » (« les déclarations de revenus et les avis d'impôt correspondants » : impots.gouv.fr, page « Quels documents puis-je consulter ? », consultée le
  2026-11-29). Ne sont **pas** visés : l'avis d'impôt (D7), l'avis de situation déclarative (ASDIR, notice 2041-NOT 2026 p. 3), l'accusé de réception (notice p. 1), la 2044. Ils sont refusés
  (« autre formulaire »), l'avis avec un message renvoyant à D7.
- **Mise en page** : **aucune source publique ne décrit le texte du PDF de la déclaration en ligne** (fiche du verificateur-fiscal du 2026-11-29). La structure attendue est donc
  déduite du **formulaire 2042 officiel** (revenus 2025, impots.gouv.fr `formulaires/2042/2026/2042_5535.pdf`, texte lu le 2026-11-29) et décrite dans `docs/import-declaration-pdf.md` ;
  c'est une **hypothèse à confirmer** par Broly avec son propre PDF, en local (voir `docs/state.md`). Toute ligne non reconnue est ignorée ; rien n'est deviné.
- **Millésimes admis** : le millésime du PDF (« DÉCLARATION DES REVENUS N ») doit être celui du ViewModel (revenus 2025) ou le précédent (revenus 2024) ; tout autre millésime, ou un PDF
  sans millésime lisible, est refusé.
- **Cases reprises et statuts** (écran de revue, colonne « statut ») :
  - **repris** : situation de famille (M, O, D, C, V), années de naissance des déclarants (0DA, 0DB, tirées des dates de naissance de la rubrique « état civil »), personnes à charge
    (lettres F, G, H, I de la rubrique « personnes à charge » → 0CF, 0CG, 0CH, 0CI), cases T (0BT), L (0AL), P (0AP), F de la rubrique « situation » (0AF) ;
  - **à vérifier** : tous les montants et cases à cocher des revenus, charges, réductions, crédits et PAS gérés par le moteur (catalogue de `Presentation`) ; libellé « année précédente,
    à vérifier » si le PDF est du millésime précédent, « à vérifier » s'il est du même millésime ;
  - **ignoré** (toujours listé, avec son motif) : code inconnu du catalogue ou non géré par le moteur (ex. 1CJ, ØIF, lettres W, S, G de la demi-part, R, J, N, B, Y, Z) ; valeur illisible ;
    même case présente deux fois avec des valeurs différentes ; et, **pour un PDF du millésime précédent seulement**, les cases dont le sens change d'un millésime à l'autre selon le
    simulateur officiel (pages revenus 2024 et 2025 consultées le 2026-11-29) : 7UD (période des dons), 7UQ (absente en revenus 2024), 7XS, 7XT, 7XU, 7XW, 7XY (année d'origine des
    reports décalée), 3VH (année de la moins-value). Aucune case n'est renumérotée ni recalculée.
- **Application** : rien n'est appliqué sans confirmation explicite (« Appliquer » sur l'écran de revue ; « Annuler » ne change rien). Si le document courant a des modifications non enregistrées,
  la confirmation d'abandon précède le choix du PDF (même ordre que D29). L'application remet tous les champs à leur valeur initiale puis renseigne les cases « repris » et « à vérifier »
  (une seule revalidation, un seul recalcul, comme l'ouverture D28) ; le document devient un **nouveau foyer non enregistré** (pas de chemin courant, indicateur « modifié ») : un
  `.impotsource` existant n'est jamais écrasé. Les champs « à vérifier » portent une marque visible dans la saisie, levée dès que l'utilisateur modifie le champ ; cette marque n'est pas
  enregistrée dans le fichier (contenu D28 inchangé).
- **Confidentialité** : le PDF est lu en mémoire (limite de 16 Mio, comme D28), jamais copié, écrit ni conservé ; ses octets sont effacés après extraction, le texte extrait n'est pas
  conservé après l'analyse ; seuls les couples (case, valeur) de l'écran de revue restent en mémoire jusqu'à « Appliquer » ou « Annuler ». Aucun réseau, aucun journal. Le dialogue de choix
  s'ouvre dans le dossier initial de D31 et ne le modifie pas.
- **Erreurs** (message en français, ViewModel inchangé) : fichier introuvable, illisible ou trop volumineux ; fichier qui n'est pas un PDF ; **PDF chiffré** (protégé par mot de passe) ;
  **PDF sans texte** (scanné ou image) ; **autre formulaire** ; **millésime différent** ; aucune case reconnue.
- **Bibliothèque d'extraction : PdfPig 0.1.16** (paquet NuGet `PdfPig`, UglyToad), **Apache-2.0** (expression SPDX du `.nuspec`, admise par `licences-autorisees.txt`) ; code 100 % managé,
  **aucune dépendance native** (aucun `DllImport`), aucune dépendance NuGet pour net6.0 et au-delà, **aucune référence à `System.Net`** (assemblies du paquet inspectées le 2026-11-29) ; elle
  lit un tableau d'octets en mémoire. Version épinglée. Écartées : bibliothèques sous AGPL ou GPL, bibliothèques à moteur natif, bibliothèques sans extraction de texte.
- **Architecture** : PdfPig est référencé par `ImpotSource.Presentation` seulement ; son usage est confiné à l'espace de noms `ImpotSource.Presentation.Import.Pdf` (un type : octets → texte
  par page, ou erreur), contrôlé par un test d'architecture. L'analyse du texte (`ImpotSource.Presentation.Import`) est pure et testable sous Linux. La lecture du fichier passe par le
  stockage (`IStockageFoyer.Lire`, seul code d'E/S, D28). App : menu Fichier > « Importer une déclaration PDF… », dialogue de choix, fenêtre de revue (vue seulement).
- **Fixtures** : PDF **fictifs** générés par un outil du dépôt (`tools/pdf-fictif`, PdfPig `PdfDocumentBuilder`, sortie déterministe) à partir de la saisie des golden J8 (foyers fictifs) et
  des cas d'erreur ; chacun porte la mention visible « FOYER FICTIF » et le marqueur `ImpotSource-FoyerFictif` dans ses métadonnées. Ils sont versionnés dans
  `tests/ImpotSource.Presentation.Tests/Import/PdfFictifs/` ; un test vérifie qu'ils sont identiques, octet pour octet, à la sortie de l'outil. **Aucun vrai PDF de contribuable**, même
  anonymisé. `tools/garde-donnees.sh` refuse tout `*.pdf` hors de ce dossier (y compris sous `docs/`, ce qui amende la règle de J0), tout `avis*.pdf`, et tout PDF de ce dossier sans le
  marqueur ; `.gitignore` aligné. `tools/verif-licences.sh` contrôle aussi les projets de `tools/`.
- **Précisions de J13 (ajout du 2026-11-29, sans modifier ce qui précède)** : (1) les choix de lecture que le format laissait ouverts (valeur de code lue en entier ou ignorée, codes inconnus listés
  selon leur valeur, rubriques, dates, doublons, reconnaissance) sont consignés dans `docs/import-declaration-pdf.md`, section « Précisions de lecture retenues par l'implémentation » ;
  (2) **écart avec la ligne « Fixtures » ci-dessus** : l'outil `tools/pdf-fictif` n'utilise pas `PdfDocumentBuilder` pour écrire les PDF (`/ID` aléatoire, compression dépendante de la plateforme :
  sortie non reproductible octet pour octet) mais un écrivain minimal propre à l'outil (flux non compressés, `/ID` dérivé du nom du cas) ; PdfPig n'y sert qu'à la relecture de contrôle ;
  (3) **point ouvert, non tranché** : PdfPig (Apache-2.0) est désormais embarqué dans l'exécutable ; l'obligation de reproduire la licence et les avis (Apache-2.0, § 4) n'est pas encore
  couverte par la fenêtre « À propos » ni par `THIRD-PARTY-NOTICES.txt` (D30, qui ne listent que les paquets runtime) : à décider (D33 ou amendement de D30). (4) **revue de J13** : une ligne ignorée porte le texte lu, tronqué à 40 caractères, affiché dans la revue seulement et gardé en mémoire jusqu'à « Appliquer » ou « Annuler » (c'est le seul extrait du PDF
  conservé) ; titre et millésime lus ligne à ligne ; plafond de 2000 observations (`TropDeCases`) ; exception imprévue traduite en `AnalyseImpossible` à message fixe, `OutOfMemoryException` laissée au
  filet de D29 ; détail dans `docs/import-declaration-pdf.md`, section « Précisions de la revue de J13 ».

## D33 — Licence de PdfPig embarqué (jalon J13) : avis tiers, « À propos », version 0.13.0 — 2026-11-29
**Statut** : adoptée par l'orchestrateur le 2026-11-29 (point ouvert de D32). **Amende D30 par renvoi** (avis tiers et « À propos »), sans le réécrire. Aucune règle fiscale.
- **Obligation** : Apache-2.0 § 4 a et c : remettre une copie de la licence et conserver les avis. Le paquet NuGet `PdfPig` 0.1.16 ne contient **aucun** fichier de licence ; le fichier
  `LICENSE` du dépôt amont au commit cité par son `.nuspec` (`a7bb35662bbbf405efddad50aedc9bcdcf515afc`, récupéré le 2026-11-29, SHA-256
  `4c510e162f896ea43b4b1cf1b743641d7c756f1004d0e5eaf0615b28b7ded409`) contient le texte Apache-2.0 **suivi d'une section sous licence BSD (Adobe Systems)** ; aucun fichier `NOTICE` à ce commit.
- **Copie versionnée** : ce fichier, tel quel, dans `tools/licences-tiers/PdfPig-0.1.16-LICENSE.txt` ; un test vérifie son empreinte SHA-256 et que la version épinglée dans
  `ImpotSource.Presentation.csproj` est celle du nom du fichier (toute montée de version impose une nouvelle copie).
- **Avis tiers** : `tools/publier-exe.sh` et `tools/publier-exe.ps1` ajoutent ce fichier à `THIRD-PARTY-NOTICES.txt`, section « PdfPig 0.1.16 (Apache-2.0 ; inclut une section BSD) »,
  après les paquets runtime de D30.
- **« À propos »** : la liste des composants tiers embarqués cite PdfPig 0.1.16 (Apache-2.0, avec une section BSD), avec renvoi à `THIRD-PARTY-NOTICES.txt`.
- **Contrôle général** : un test vérifie que tout `PackageReference` d'un projet embarqué dans l'exécutable (`src/`) est cité dans « À propos » et possède sa copie de licence sous
  `tools/licences-tiers/` (les analyseurs `PrivateAssets=all` exceptés).
- **Version** : `0.13.0` dans `Directory.Build.props` (schéma `0.<jalon>.<correctif>` de D30).

## D34 — Empreinte anonymisée d'un PDF de déclaration (correctif de J13) : liste blanche, mise en page, version 0.13.1 — 2026-11-29
**Statut** : adoptée le 2026-11-29 sur **décision de Broly**. Complète D32 sans la réécrire. Aucune règle fiscale ; aucun golden modifié ; **le lecteur de D32 n'est pas modifié** (sauf le contrôle du
message d'erreur, ci-dessous). Il sera réécrit plus tard à partir de l'empreinte du PDF réel de Broly, par une décision distincte.
- **Constat** : sur son PDF réel « Déclaration en ligne des revenus 2025 » (texte extractible), la 0.13.0 répond « Aucune case reconnue dans ce PDF ». Une ligne réelle a la forme
  « 1AJ Salaires - Déclarant 1 : <montant> ». Le reste de la structure (en-tête, situation de famille, personnes à charge) est inconnu. **On ne devine plus** : l'application produit une
  empreinte anonymisée du PDF, que Broly relit avant de la transmettre.
- **Anonymisation par liste blanche, jamais par liste noire** (fonction pure, ligne par ligne) :
  - **chiffres** : tout caractère numérique Unicode (catégories Nd, Nl, No) devient `9` ; la ponctuation, les séparateurs et la longueur des nombres sont conservés ;
  - **mots** (suites maximales de lettres et de marques combinantes, chiffres compris pour un code de case) : un mot n'est conservé, **tel qu'il est écrit**, que s'il est (a) un **code de
    case du référentiel du millésime** (codes du catalogue de `Presentation` et codes que l'analyse de D32 connaît), (b) un mot des **libellés du catalogue**, ou (c) un mot de la **liste
    fixe des mots de structure**, versionnée dans le code et relue (comparaison sans tenir compte de la casse ni des accents). **Tout autre mot devient `X`** (un seul `X`, quelle que
    soit sa longueur) ; dans un mot mixte non admis, les chiffres deviennent `9` et chaque suite de lettres non admise `X` ;
  - **autres caractères** : seuls une ponctuation et des symboles courants fixés dans le code (espace, `. , ; : / - ( ) ' " % € + * = _ & # ° @ < >`, etc.) sont recopiés ; les espaces
    spéciales (U+00A0, U+202F, autres espaces Unicode, tabulation) sont rendues **visibles** sous la forme `{U+00A0}`, `{U+202F}`… ; tout autre caractère devient `?`.
  - Conséquence : noms, prénoms, adresses, numéro fiscal, référence d'avis, e-mail et téléphone deviennent `X` ou `9`. Limite assumée : un nom identique à un mot admis (par
    exemple « LE », ou une lettre isolée de la liste) est conservé : c'est l'objet de la relecture par Broly avant toute transmission.
- **Mise en page** : l'empreinte conserve le **numéro de page**, l'**ordre des lignes tel que PdfPig l'extrait** (ordre du contenu), et pour chaque ligne la position verticale et, pour
  chaque segment de la ligne (rupture d'espacement), la **position horizontale** arrondie au point PDF : `[y=…]` et `[x=…]`. **Aucun nom de fichier, aucune métadonnée du PDF**
  (auteur, titre, producteur), aucune date de génération dans l'empreinte. Un en-tête fixe rappelle la version, le format (1) et la légende.
- **Confidentialité** : traitement 100 % local, **sans réseau ni journal** ; PDF lu en mémoire par le stockage (16 Mio au plus, D32), octets effacés après extraction, texte brut jamais
  conservé ni affiché : seul le texte anonymisé sort de l'extraction. Rien n'est écrit sans action de Broly : **Copier** (presse-papiers) ou **Enregistrer** (fichier `.txt` choisi
  dans le dialogue, **règle d'emplacement de D31** : chemin absolu, segments validés, jamais sous un dépôt git, liens résolus, dossier existant, écriture atomique ; seule
  l'extension diffère). Le dialogue de choix du PDF s'ouvre dans le dossier initial de D31 et ne le modifie pas ; le foyer en cours n'est pas touché (aucune confirmation d'abandon).
- **Architecture** : PdfPig reste confiné à `ImpotSource.Presentation.Import.Pdf` (extraction avec positions ajoutée à `ExtracteurPdf`) ; l'anonymisation est pure et testable sous Linux ;
  App : menu **Aide > « Empreinte d'un PDF de déclaration… »**, fenêtre d'aperçu en lecture seule avec un avertissement invitant à vérifier qu'aucune donnée personnelle ne reste, boutons
  Copier, Enregistrer, Fermer.
- **Liste des mots de structure (version 1)** : Déclarant, Déclarants, Déclaration, Situation, famille, Marié, Mariés, Pacsé, Pacsés, Célibataire, Divorcé, Divorcée, Séparé,
  Séparés, Veuf, Veuve, Enfant, Enfants, Personne, Personnes, charge, charges, rattaché, rattachés, majeur, majeurs, mineur, mineurs, résidence, alternée, invalidité, titulaire, carte,
  né, née, nés, naissance, date, état, civil, adresse, numéro, fiscal, référence, avis, conjoint, partenaire, rubrique, case, cases, cadre, ligne, montant, montants, revenus, revenu,
  impôt, année, page, pages, total, totaux, oui, non, euros, le, la, les, l, d, de, du, des, en, et, ou, à, au, aux, sur, par, pour, avec, sans, vous, votre, vos ; lettres isolées des
  cases de la déclaration (D32) : M, O, D, C, V, F, G, H, I, J, N, R, T, L, P, W, S, B, Y, Z. Toute modification de cette liste passe par un amendement de D34.
- **Message « aucune case reconnue »** : Broly a lu « rien â importer ». Contrôle du 2026-11-29 : le source est en UTF-8 valide (C3 A0) et la chaîne compilée dans le
  `ImpotSource.Presentation.dll` de l'exécutable 0.13.0 de la CI (run 46275973287, extrait du paquet unique) vaut bien « rien à importer » (U+00E0) : **aucun défaut d'encodage dans
  le binaire**. Garde-fous ajoutés quand même : `<CodePage>65001</CodePage>` (le compilateur lit les sources en UTF-8 sans dépendre de la détection), test d'encodage UTF-8 strict de
  tous les sources et ressources versionnés, test du message exact (« Aucune case reconnue dans ce PDF : rien à importer. », point final compris) écrit avec `à`.
- **Version** : `0.13.1` (schéma `0.<jalon>.<correctif>` de D30).
- **Amendement (2026-11-29, après le dev)** : pour la seule comparaison avec la liste blanche, « Ø » et « ø » valent « 0 » (comme la normalisation de D32) ; un code écrit « ØDA » est donc
  conservé **tel qu'il est écrit** (« ØDA »). Un « Ø » hors d'un code admis suit la règle générale (lettre d'un mot non admis → `X`).
- **Amendement 2 (2026-11-29, après la revue, vie privée)** :
  - **Vocabulaire explicite** : la règle (b) « mots des libellés du catalogue » n'est plus dérivée automatiquement. Les mots admis issus des libellés forment une **liste explicite,
    versionnée et relue** dans le code (à côté de la liste de structure), et un test fige le **vocabulaire effectif complet** (instantané : toute modification fait échouer le test et
    impose une relecture). Les codes de case restent dérivés du catalogue (forme chiffre + deux lettres). **Exclus** de la liste : les noms de mois (janvier à décembre), les mots de voie
    ou de lieu (rue, avenue, boulevard, chemin, allée, impasse, place, route, quai, cours, square, lotissement, bâtiment, appartement, étage, escalier), et les mots des libellés
    qui sont aussi des noms ou prénoms courants : avance, plan, garde, source, direct, général. Un test vérifie que ces mots sont absents du vocabulaire. « résidence » reste admis
    (« résidence alternée »).
  - **Mots mixtes** : dans un jeton mixte non admis (lettres et chiffres mêlés), aucune lettre n'est conservée (« J. » reste « J. » car le jeton est la lettre seule ; « 2A004 » → « 9X999 »).
  - **Marques combinantes** : un mot admis qui contient des marques combinantes est émis sous la forme du vocabulaire (canonique), jamais recopié avec ses marques.
  - **« ? »** n'est plus une ponctuation admise : un « ? » de la sortie signifie toujours « caractère non admis ».
  - **Fuites assumées, nommées** : l'avertissement de la fenêtre et l'en-tête de l'empreinte citent explicitement ce qui reste visible par construction : la situation de famille et
    les mots oui/non (invalidité, parent isolé, résidence alternée), les lettres isolées conservées (possibles initiales), le **nombre de chiffres** de chaque montant (ordre de grandeur),
    la largeur d'un texte masqué déductible des positions [x], et tout nom identique à un mot admis ; Broly relit et peut retoucher l'empreinte avant de la transmettre.
  - **Mémoire** : « texte brut jamais conservé » se lit comme en D32 : le texte extrait n'est ni affiché, ni écrit, ni conservé par l'application après l'anonymisation ; il reste en
    mémoire gérée (chaînes .NET non effaçables) jusqu'au ramasse-miettes.
  - **Copier** : le presse-papiers Windows peut conserver un historique ou se synchroniser : signalé dans la procédure de test (préférer Enregistrer).
- **Amendement 3 (2026-11-29, seconde revue, vie privée)** :
  - **Accent exigé pour « Marié », « Mariés »** : sans accent, ces mots sont le prénom « Marie » ; ils ne sont admis que si l'accent final est présent (casse indifférente : « Marié »,
    « MARIÉ ») ; « Marie », « MARIE », « Maries » → `X`. Les autres mots restent comparés sans tenir compte des accents.
  - **« page », « pages » retirés** du vocabulaire (noms de famille courants ; l'empreinte porte déjà ses propres marques `=== page N ===`).
  - **« parent » conservé** (case T, « parent isolé ») et nommé explicitement parmi les fuites assumées : un nom de famille « Parent » reste visible.
  - La règle (b) du premier point (« mots des libellés du catalogue », dérivation automatique) est **remplacée par l'Amendement 2** ; la liste explicite des mots admis est figée par
    le test d'instantané `tests/ImpotSource.Presentation.Tests/Import/Empreinte/VocabulaireFige.cs`, qui fait foi.
  - En-tête : « chiffres remplacés par 9, sauf dans les codes de case » ; l'avertissement de la fenêtre rappelle aussi que **Copier** peut laisser l'empreinte dans l'historique ou la
    synchronisation du presse-papiers Windows (préférer Enregistrer).

## D35 — Lecteur du PDF « Déclaration en ligne » réécrit d'après sa structure réelle (correctif de J13) : récapitulatif, lecture par coordonnées, version 0.13.2 — 2026-11-29
**Statut** : adoptée le 2026-11-29 sur consigne de Broly. **Remplace**, pour la lecture du texte, la structure supposée de D32 (« Mise en page », « Cases reprises » pour 0DA/0DB, et
`docs/import-declaration-pdf.md` jusqu'à la section D34) ; D32 reste en vigueur pour tout le reste (document visé, millésimes admis, statuts, application, confidentialité, erreurs,
bibliothèque, architecture, fixtures). D34 (empreinte) est inchangée. Aucune règle fiscale ; aucun golden modifié.
- **Constat (debugger, 2026-11-29)** : la 0.13.0 reconnaissait le document (texte imprimé du cerfa 2042, pages 1 et 2) mais n'importait rien : (1) la valeur d'un code était attendue
  **juste après le code** (`LireCodes`/`LireValeur`), si bien que « 1AJ Salaires - Déclarant 1 : 12345 » donnait la valeur illisible « Salaires - … : 12345 » ; le séparateur « : » était
  inconnu ; (2) les lettres de situation et de personnes à charge exigeaient la valeur **sur la même ligne de texte, juste après la lettre**, alors que les saisies du PDF sont placées par
  coordonnées, ailleurs dans le flux de contenu (le « X » est même à gauche de la lettre) ; (3) l'extraction (`Extraire`) ne rendait que des chaînes dans l'ordre du flux, sans
  positions ; (4) les dates de naissance étaient attendues sur la ligne « Date de naissance ».
- **Structure réelle** (empreinte 0.13.1 du PDF de Broly, relue par lui ; **l'empreinte n'entre pas dans le dépôt**) : pages 1 et 2, le cerfa 2042 imprimé avec les saisies placées par
  coordonnées (page 1 : état civil ; page 2 : cadres A, B, C, D) ; page 3 et suivantes : un **récapitulatif linéaire**, une ligne par case, « <code> <libellé> : <valeur> », marge gauche
  commune. Description détaillée dans `docs/import-declaration-pdf.md`, section D35.
- **Extraction** : mots positionnés (page, texte, x de début et de fin, y de la ligne de base), puis **tri par page, y décroissant, x croissant** (l'ordre du flux n'est pas monotone en y) ;
  regroupement en lignes à tolérance verticale fixe. PdfPig reste confiné à `ImpotSource.Presentation.Import.Pdf` ; l'analyse reste pure.
- **Reconnaissance** : inchangée (« 2042 » et « DÉCLARATION DES REVENUS N ») ; le titre « Déclaration en ligne des revenus N » est aussi admis (même millésime).
- **Source primaire des montants : le récapitulatif (pages 3 et suivantes)**. Une ligne est une case si et seulement si elle **commence** par un code (chiffre + deux lettres) **suivi d'une
  espace** (jamais d'un « ) »), et **se termine** par « : <entier> » (piège (e) : une ou plusieurs espaces avant « : »). Le montant est l'entier final (chiffres seuls ; un groupement par espaces de trois
  chiffres est admis). Le code est filtré par le référentiel du millésime (catalogue de `Presentation`) :
  - code connu, géré par le moteur → **à vérifier** ;
  - code inconnu ou non géré (piège (c) : déclarants non résidents, série 5…) → listé parmi les **codes non reconnus**, **par son code seulement** (valeur jamais affichée ni conservée), jamais importé ;
  - doublons : règle de D32 (même valeur : une ligne ; valeurs différentes : ignorée).
  **Ne produisent jamais de case** : (a) les blocs de détail « 1AJ) … » et leurs lignes « <SIRET> - <employeur> : … euros », « Retenue à la source … : … euros », « Total : … euros »
  (double compte) ; (b) « Déclarant 1 : … / Déclarant 2 : … » ; (d) les réponses oui/non hors case (« Cadre … : NON ») ; les intertitres sans code. Ces lignes sont passées sous silence.
  Une ligne à code dont la valeur finale n'est pas un entier (ex. « : OUI ») : code connu → ignoré « valeur illisible » ; code inconnu → « code non reconnu ». Les pages 1 et 2 ne
  fournissent aucun montant.
- **Page 2, lecture par coordonnées** : une **lettre** est un mot d'une seule majuscule terminant une ligne pointillée ; sa **valeur** est un mot isolé sur le **même y (± 2 points)** :
  « X » (case cochée) ou un entier (nombre de personnes). Le type de la valeur distingue les cadres : lettre + « X » → cadres A et B (situation M, C, D, V, O ; cases L, P, F, T ; W, S, G,
  N, B, Y, Z non gérés, listés) ; lettre + entier → cadres C et D (F, G, H, I → 0CF, 0CG, 0CH, 0CI, **repris** ; R, J, N non gérés, listés). Lettre sans valeur sur son y : case vide.
  **Jamais deviner** : si l'appariement est **ambigu** (deux valeurs sur le y d'une lettre, une valeur entre deux lettres, la même lettre deux fois avec le même type de valeur, plusieurs
  situations cochées) ou s'il **manque** quelque chose (aucune situation cochée, lettre attendue introuvable), **rien n'est importé pour ce champ** et l'écran de revue le **signale**.
  Le « X » coché est supposé être la lettre X (l'empreinte, qui masque tout mot en `X`, ne permet pas de le confirmer) ; à défaut, la situation est signalée, jamais devinée.
- **Non importé en v1, signalé dans la revue** : années de naissance des déclarants (0DA, 0DB : page 1 placée par coordonnées, non décrite) ; années de naissance des enfants (page 2,
  ligne sous le cadre C) : **reporté** à une version ultérieure.
- **Fixtures** : les fixtures de D32 reposaient sur un format inventé (cerfa linéarisé) ; celles qui ne décrivent plus le document réel sont **retirées** ou **régénérées** au nouveau
  format (justification dans `docs/state.md`). Nouvelle fixture principale, fidèle à la structure (coordonnées comprises) et aux pièges (a) à (e) : 1AJ, 1BJ, 7EA, 8HV, 8IV, situation M,
  F = 2, un code inconnu ; variantes : C sans enfant ; situation ambiguë.
- **Version** : `0.13.2`.
- **Amendement (D36, 2026-11-29)** : la valeur « X » des cadres A et B est remplacée par la **marque de case** définie en D36 ; voir D36 (lecture de la situation de famille, empreinte format 2, situation non lue après « Appliquer »).

## D36 — Marque de case de la page 2, empreinte des symboles, situation non lue « à saisir » (correctif de J13) : version 0.13.3 — 2026-11-29
**Statut** : adoptée le 2026-11-29 sur consigne de Broly. **Amende D35** (page 2) et **D34** (empreinte) sans les réécrire ; ce qui n'est pas cité ici reste en vigueur. Aucune règle fiscale ; aucun golden modifié.
- **Constat** (retour de Broly, 0.13.2, PDF réel : couple marié, 3 enfants) : la revue affiche « Situation : ignoré, signalé : aucune situation cochée ». L'empreinte 0.13.1 montrait pourtant, page 2, un jeton isolé
  `[y=780] [x=147]` sur la ligne « Marié(e)s … M » (y = 778). L'empreinte masque tout mot en `X` : le caractère réel est inconnu (X, x, ✓, ■, glyphe d'une police symbole…). L'hypothèse « la marque est la lettre X »
  de D35 est **fausse ou incomplète**. 7EA sur une seule ligne : correct (nombre d'enfants).
- **Marque de case** (remplace « X » dans D35, page 2) : un mot de la page 2 est une marque si :
  1. son texte (sans espaces autour) est **un seul caractère visible** (un seul point de code Unicode, ni espace, ni contrôle, ni format) ;
  2. ce n'est **pas une lettre de case** : M, C, D, V, O, L, N, P, F, W, S, G, T (comparaison exacte, majuscules), ni un mot déjà reconnu comme lettre (précédé de points de conduite) ;
  3. ce n'est **pas un point de conduite** (« . », « … », « · », « _ ») ;
  4. ce n'est **pas un chiffre** (un chiffre reste un entier, cadres C et D), **sauf** s'il est écrit dans une **police de pictogrammes** (nom de police PDF, sans préfixe de sous-ensemble `ABCDEF+`,
     contenant sans tenir compte de la casse « ZapfDingbats », « Dingbats », « Wingdings » ou « Webdings ») : dans une telle police, **tout** caractère isolé est une marque (le ✔ de ZapfDingbats peut être extrait « 4 ») ;
  5. il est **isolé** (règle de D35 : aucun mot de libellé à moins de 12 points) ; un « X » non isolé garde la règle de la revue de D35 (lettre ambiguë, signalée) ; tout autre caractère non isolé est du texte de libellé et n'est pas une marque ;
  6. il se trouve dans la **zone de saisie des cadres A et B** : page 2, ordonnée strictement supérieure à la limite du cadre C, qui est l'ordonnée de la ligne de l'intitulé contenant « Personnes à charge »
     (sans accents ni casse) ; à défaut d'intitulé, l'ordonnée la plus haute d'une lettre appariée à un entier isolé ; à défaut des deux, toute la page 2 ;
  7. il est sur le **même y (± 2 points)** qu'une lettre de case (appariement de D35 inchangé : deux marques ou valeurs sur le y d'une lettre, ou une marque convenant à deux lettres → ambigu).
- **Situation** : exactement une situation (M, C, D, V, O) marquée → reprise. **Zéro ou plusieurs** marques, ou appariement ambigu → **signalée**, rien d'importé (inchangé).
- **Cadre C** : un entier isolé à ± 2 points d'une lettre F, G, H, I est lu **quel que soit l'ordre du flux de contenu** (la valeur peut précéder la lettre ou le libellé dans le flux) ; cas de Broly : F = 3,
  valeur vers x ≈ 557, y ≈ 709. Couvert par une fixture.
- **Extraction** : `MotPositionne` porte en plus le **nom de police PDF** du mot (police de sa première lettre, `null` si inconnue), lu par PdfPig dans `Import.Pdf` ; l'analyse reste pure.
- **Empreinte (amende D34, format 2)** : pour un **segment** de l'empreinte formé d'**un seul caractère visible qui n'est pas un chiffre** :
  - lettre A-Z ou a-z : règle de D34 inchangée (lettre admise conservée, sinon `X`) ;
  - tout autre caractère : écrit sous la forme `{U+XXXX}` (point de code, 4 à 6 chiffres hexadécimaux majuscules), au lieu de `?` ou `X` (un symbole isolé n'est pas une donnée personnelle) ;
  - dans les deux cas, le **nom de police PDF** est ajouté sous la forme ` {police=Nom}` : préfixe de sous-ensemble `ABCDEF+` retiré, caractères admis A-Z, a-z, 0-9, « - », « , », « _ », tout autre caractère remplacé par `?`,
    40 caractères au plus ; `{police=?}` si inconnue. Le nom de police n'est pas une donnée personnelle.
  - Un chiffre isolé reste `9` (D34), sans police. L'en-tête de l'empreinte annonce le **format 2** et sa légende décrit ces deux formes.
- **Situation non lue après « Appliquer »** : « Appliquer » reste possible (montants et autres champs appliqués) ; si la situation n'est pas reprise, le champ Situation est **vidé** (jamais laissé ou remis à « C ») et
  marqué **« À saisir »** (mise en évidence de l'import, comme « à vérifier », libellé distinct) ; la validation existante (« Situation de famille obligatoire. ») tient le calcul **« Incomplet »** jusqu'à la saisie.
  Situation reprise : comportement inchangé.
- **Fixtures** (`tools/pdf-fictif`, marqueur FOYER FICTIF) : marque du cadre A « X », « x », « ✓ » (U+2713), « ■ » (U+25A0) et un glyphe ZapfDingbats → situation M dans chaque cas ; zéro marque et deux marques →
  signalée ; cadre C hors ordre (F = 3, x ≈ 557, y ≈ 709). Les fixtures existantes sont régénérées à l'identique sauf justification dans `docs/state.md`.
- **Version** : `0.13.3`.
- **Amendement (2026-11-29, après la revue, vie privée)** : dans l'empreinte, une **lettre** isolée (catégorie Unicode lettre, ASCII ou non : « É », « Ç », « ö »…) n'est **jamais** écrite en point de code
  hors police de pictogrammes : elle suit la règle de D34 (lettre admise conservée, sinon `X`), avec ` {police=Nom}`. Seuls les caractères qui ne sont **ni lettres ni chiffres** (catégorie Unicode « nombre »
  au sens large, comme côté analyse), ou **tout** caractère écrit dans une police de pictogrammes (critère 4), sont écrits `{U+XXXX}` (ex. « ü » de Wingdings → `{U+00FC} {police=Wingdings}`).
  Côté analyse, « chiffre » au critère 4 s'entend de la catégorie Unicode « nombre » (Nd, Nl, No), comme dans l'empreinte. Risque connu, non corrigé : B, Y, Z, R, J, H, I ne sont pas dans la liste des
  lettres de case exclues (liste fixée par Broly) ; une telle lettre isolée sans points de conduite peut rendre une situation ambiguë (signalée, jamais un import faux).
- **Amendement (D37, 2026-11-29)** : le critère 7 (même y ± 2 points) est remplacé par l'appariement sur la position de la lettre de D37 ; conduite en points espacés, police de saisie et empreinte format 3 : voir D37.

## D37 — Appariement de la page 2 par la position de la lettre, conduite en points espacés, police de saisie, empreinte format 3 (correctif de J13) : version 0.13.4 — 2026-11-29
**Statut** : adoptée le 2026-11-29 sur consigne de Broly. **Amende D36** (et, par elle, D35, page 2) **et D34** (empreinte) sans les réécrire ; ce qui n'est pas cité ici reste en vigueur. Aucune règle fiscale ; aucun golden modifié.
- **Constat** (retour de Broly, 0.13.3, empreinte format 2 du PDF réel) : page 2, « [y=778] [x=037] Marié(X)s . . . M [x=177] Célibataire . . . C » ; marque « [y=780] [x=147] X {police=Helvetica} »
  (cerfa en DaxPro ; surcouche de saisie extraite après tout le texte du cerfa) ; cadre C « [y=709] [x=557] 9 » contre « … F » à y=708. La revue affiche « aucune situation cochée ».
- **Cause (debugger, tests de capture `Capture_pdf_reel_page2_*`)** : trois règles, chacune suffisante :
  1. **Conduite** : une lettre n'était reconnue que précédée d'un mot finissant par « .. » ou « … » ; dans le PDF réel, les points de conduite sont **espacés** (un mot « . » par point), donc M, C et F
     n'étaient pas des lettres : aucune lecture de situation, et le « 3 » du cadre C, à moins de 12 points du F devenu « libellé », n'était pas isolé (0CF absente de la revue). Cause principale ;
     les fixtures 0.13.3 n'utilisaient que des points contigus.
  2. **Tolérance en y de ± 2 points** : l'écart réel marque/ligne de base peut atteindre ≈ 2,8 points (marque au-dessus de la ligne de base ; l'empreinte arrondit).
  3. **Appariement en y seulement** : M et C sont sur la même ligne du cerfa ; une marque sur ce y « convenait » aux deux lettres → ambigu.
  Hors de cause (vérifié) : zone du cadre C, isolement du X, police Helvetica, ordre d'extraction.
- **Conduite (amende D35)** : est aussi une conduite une suite d'**au moins deux** mots consécutifs de la même ligne formés chacun d'un seul caractère de conduite (« . », « · », « _ », « … »),
  chacun à moins de 6 points du suivant ; le dernier de la suite tient lieu du mot qui précède la lettre (règle d'adjacence de D35 inchangée).
- **Appariement sur la position de la lettre** (remplace le critère 7 de D36 et l'appariement de D35) : la position d'une lettre est celle **de son propre glyphe** (x de début et de fin, y de sa
  ligne de base), jamais le début du segment ou de la ligne. Pour chaque marque ou valeur candidate :
  - **ligne** : la ligne de lettres dont le y est le plus proche, à condition que l'écart soit **strictement inférieur à la moitié de l'interligne** du cadre (interligne = plus petit écart en y,
    supérieur à la tolérance de ligne, entre deux lignes de lettres de case de la même zone : cadres A et B au-dessus de la limite du cadre C, cadres C et D au-dessous) ; à défaut d'interligne
    mesurable (une seule ligne de lettres dans la zone), **4 points** ; à égale distance de deux lignes → **ambigu** ;
  - **lettre** : sur cette ligne, la lettre de case la plus proche **en x** (distance entre la marque et le glyphe de la lettre, à gauche comme à droite) ; deux lettres à égale distance (à 1 point
    près) → **ambigu** ;
  - deux marques ou valeurs rattachées à la même lettre → ambigu (inchangé) ; plusieurs situations marquées → signalée (inchangé) ; zéro marque → signalée (inchangé).
  Même règle pour les cases L, N, P, F, W, S, G, T (cadres A et B) et pour le cadre C (F, G, H, I, R et entiers).
- **Police de saisie (indice fort, amende D36)** : la **police du cerfa** est la police la plus fréquente parmi les mots de la page 2 (nom sans préfixe de sous-ensemble ; égalité ou aucune police
  connue → pas d'indice). Un mot d'un seul caractère visible écrit dans une police **connue et différente** de celle du cerfa est une **saisie** : il n'est jamais lettre de case ni mot de libellé
  (il n'entre pas dans le calcul d'isolement des autres mots) ; il est une marque (caractère non numérique ou police de pictogrammes) ou un entier (chiffres), **même non isolé** (le critère 5 de D36
  et la règle « X non isolé → ambigu » ne s'appliquent pas à lui). Les autres critères (zone, appariement) restent applicables. Sans indice de police, D36 s'applique telle quelle.
- **Empreinte format 3 (amende D34 et D36)** : pages 1 et 2 seulement, pour **une lettre de case** terminant un segment après des points de conduite et pour **un segment d'un seul caractère visible**
  (symbole, lettre ou chiffre isolé), la position du glyphe est ajoutée au dixième de point, culture invariante : ` {x=157.0 y=777.6}`. Aucune autre donnée n'est ajoutée ; le texte reste masqué
  selon D34 et D36. L'en-tête annonce le **format 3** et la légende décrit cette forme.
- **Fixtures** (`tools/pdf-fictif`, marqueur FOYER FICTIF) : nouvelle fixture fidèle au PDF réel (police du cerfa distincte de celle de la saisie, points espacés, M et C sur la même ligne, marque « X »
  Helvetica à x = 147 écrite après tout le texte, y non entiers, cadre C F = 3) → situation M et 0CF = 3. Variantes (tests d'analyse) : marque à droite de la lettre, marque à ± 3,5 points en y,
  deux lignes voisines (M à 778, D à 767) sans ambiguïté, zéro marque, deux marques. Les fixtures 0.13.3 restent **identiques octet pour octet** et vertes.
- **Version** : `0.13.4`.
- **Précisions de mise en œuvre (2026-11-29)** : sans intitulé « Personnes à charge », la limite du cadre C est la plus haute lettre à moins de 4 points en y d'un entier isolé ; les distances en x
  sont mesurées entre l'intervalle du mot et celui du glyphe de la lettre ; égalités : 0,1 point en y, 1 point en x ; une marque à égale distance de deux lignes voisines est à la moitié de
  l'interligne, donc hors tolérance (non appariée) : la situation est signalée dans les deux cas. Les tests existants qui plaçaient une marque à 3 points de la ligne (hors tolérance de D36)
  la placent désormais à 4,5 points (conséquence directe de D37 ; aucun golden).
- **Amendement (D38, 2026-11-29)** : la règle « police de saisie » ne s'applique plus à la famille de la police du cerfa ni aux lettres de case précédées d'une conduite ; l'appariement se fait par colonne (x = 300), en distance pondérée Δx + 4·Δy dans une fenêtre Δy ≤ 4 et Δx ≤ 60, tolérance en y plafonnée à 4 points : voir D38.

## D38 — Page 2 : colonnes, distance pondérée, police du cerfa par famille (correctif de J13) : version 0.13.5 — 2026-11-29
**Statut** : adoptée le 2026-11-29 sur consigne de Broly. **Amende D37** (et, par elle, D36 et D35, page 2) sans la réécrire ; ce qui n'est pas cité ici reste en vigueur. Aucune règle fiscale ; aucun golden modifié.
- **Constat** (retour de Broly, 0.13.4, empreinte format 3 du PDF réel, page 2) : revue « aucune situation cochée » et 0CF absente. Positions relevées : M (134.0 ; 777.7), C (273.2 ; 777.7), D (134.0 ; 767.0),
  V (273.2 ; 767.0), O (134.0 ; 756.3) ; T du cadre B (550.5 ; 780.2) en DaxPro-Medium ; F du cadre C (526.2 ; 708.4) ; marque « X » Helvetica (147.0 ; 780.0) ; « 3 » (557.0 ; 709.0), police inconnue.
- **Cause (debugger, tests de capture `Capture_pdf_reel_0134_*`)** :
  1. **Cause principale, suffisante pour les deux symptômes : la règle « police de saisie » de D37.** La police du cerfa est la police la plus fréquente de la page 2, en pratique celle des points de
     conduite (un mot par point), DaxPro-Regular ; les lettres de case sont dans une autre graisse de la même famille (DaxPro-Medium, comme T) ; chacune, mot d'un seul caractère dans une police connue
     et différente, devient une « saisie », donc jamais une lettre (`EstLettre`). Aucune lettre : aucune situation lue, et le « 3 » n'a pas de F auquel se rattacher.
  2. **Défaut latent, confirmé par capture** : lignes et interligne calculés sur toute la largeur de la zone. Si T est une lettre, M (777.7) et T (780.2), à 2,5 points, sont deux lignes ; l'interligne
     vaut 2,5, la tolérance 1,25 ; la marque (Δy 0,2 de T, 2,3 de M) part à T malgré Δx ≈ 403 ; même sans T candidat, la tolérance de 1,25 perd M.
  Hors de cause (vérifié) : distance en x F → « 3 », isolement du « 3 », limite du cadre C (avec ou sans intitulé), police inconnue du « 3 ».
- **Famille de police du cerfa** (amende la règle « police de saisie » de D37) : la **famille** d'une police est son nom sans préfixe de sous-ensemble, coupé au premier « - » (« DaxPro-Medium » → « DaxPro ») ;
  la famille du cerfa est celle de la police du cerfa (D37). Un mot écrit dans la famille du cerfa, ou dans une police dont le nom commence par « DaxPro » (sans casse), n'est **jamais une saisie ni une
  marque** (un symbole isolé du cerfa, gras ou non, près d'une ligne de lettres n'est pas une coche). Seule une police connue d'une **autre famille** fait une saisie.
- **Lettre de case** : une lettre de `LettresDeCase` précédée d'une conduite (D35, D37) est une lettre de case **quelle que soit sa police** ; la règle de saisie ne l'écarte jamais.
- **Colonnes** : la page 2 a deux colonnes séparées à x = 300 : gauche (x < 300 : cadres A et D), droite (x ≥ 300 : cadres B et C). La colonne d'une lettre est celle de son glyphe ; celle d'une marque ou
  d'une valeur, celle de son début (x). Une marque ou une valeur n'est appariée qu'aux lettres de **sa** colonne.
- **Appariement** (remplace, dans D37, le choix « ligne la plus proche en y, puis lettre la plus proche en x ») : parmi les lettres de sa colonne dans la **fenêtre** Δy ≤ 4 points et Δx ≤ 60 points,
  la marque ou la valeur est rattachée à la lettre de plus petite **distance pondérée** Δx + 4·Δy, où Δy est l'écart entre les lignes de base et Δx la distance entre l'intervalle du mot et celui du glyphe
  de la lettre (0 s'ils se chevauchent). Deux lettres à égale distance pondérée (à 1 point près) → **ambigu**, signalé. Aucune lettre dans la fenêtre → non appariée.
- **Tolérance en y plafonnée** (proposition de la revue de D37) : la tolérance en y est min(moitié de l'interligne, 4 points), l'interligne étant mesuré **par colonne et par zone** (cadres A et B au-dessus de la
  limite du cadre C, cadres C et D au-dessous) ; Δy doit être strictement inférieur à la moitié de l'interligne et au plus 4 points. Le reste de D37 (deux valeurs sur une lettre, plusieurs situations,
  zéro marque, zone du cadre C) est inchangé.
- **Fixtures et tests** : capture du debugger (coordonnées au dixième, T à 780.2) → situation M et 0CF = 3. Variantes (tests d'analyse) : coche D (y 769.3) → D ; coche C (x 286) → C ; T coché seul
  (x 563 ; y 780) → 0BT, situation signalée ; symbole DaxPro-Bold isolé près d'une ligne de lettres, sans marque → situation signalée. Fixtures existantes inchangées et vertes.
- **Version** : `0.13.5`.
- **Précisions de mise en œuvre (2026-11-29)** : (1) la famille du cerfa n'écarte une marque que si la page 2 porte au moins deux familles de polices connues (sinon pas d'indice, comme en D37 : fixtures tout en Helvetica) ;
  le préfixe « DaxPro » écarte toujours. (2) Les fixtures 0.13.3 plaçaient la lettre F du cadre C à x ≈ 100 et sa valeur à x = 557, disposition étrangère au cerfa et incompatible avec les colonnes : `tools/pdf-fictif`
  place désormais le libellé du cadre C à x = 330 et la lettre à x = 526 ; 13 PDF fictifs sont **régénérés** (sorties de l'outil, non des golden ; saisies JSON inchangées), par exception à « fixtures inchangées » ;
  `declaration-2025-pdf-reel.pdf` et `empreinte-foyer-fictif.pdf` restent identiques. Tests d'analyse existants adaptés aux colonnes et à la fenêtre (conséquence directe de D38) : une marque à mi-distance de deux lignes ou
  de deux lettres sort de la tolérance stricte et n'est pas appariée (situation signalée « aucune situation cochée », au lieu d'« ambigu »).

## D39 — Années de naissance lues par position (page 1 et cadre C), dernières cases de la page 2 (correctif de J13) : version 0.13.6 — 2026-11-29
**Statut** : adoptée le 2026-11-29 sur consigne de Broly. **Amende D35** (« non importé en v1 » : 0DA, 0DB, années des enfants) **et D38** (page 2) sans les réécrire ; ce qui n'est pas cité ici reste en vigueur.
Aucune règle fiscale ; aucun golden modifié.
- **Constat** (retour de Broly, 0.13.5, PDF réel) : situation M et 0CF = 3 lus ; les années de naissance ne le sont pas (non importées en v1, D35). Structure relevée (empreinte du PDF réel, coordonnées arrondies ;
  l'empreinte n'entre pas dans le dépôt) :
  - page 1, état civil, deux colonnes : « DÉCLARANT 1 » (x ≈ 90) et « DÉCLARANT 2 » (x ≈ 323), y ≈ 614 ; libellé « Date de naissance » (x ≈ 31, y ≈ 564) ; saisies « JJ » « MM » « AAAA », trois mots, à y ≈ 566 :
    déclarant 1 x ≈ 96, 117, 138 ; déclarant 2 x ≈ 334, 355, 377 ; police distincte de celle du cerfa (DaxPro), mots extraits hors d'ordre ;
  - page 2, cadre C : lettre F à y = 708,4 ; libellé « Année de naissance » (x ≈ 307, y ≈ 698) ; saisies « AAAA » à x ≈ 418, 446, 472, y ≈ 687 (une par enfant) ; même schéma attendu sous G (libellé y ≈ 664),
    H (≈ 532), I (≈ 498) et R (≈ 354) ;
  - page 2, x des lettres au dixième : cadre A L 278,8 ; N 277,0 ; P 277,9 ; F 278,7 ; W 275,8 ; S 278,3 ; G 277,4 ; cadre B T 550,5 ; cadre D J 545,9 ; N 543,0. Le cadre D est donc dans la colonne
    **de droite**, sous le cadre C (et non à gauche comme l'écrit D38) ; les colonnes de D38 (x = 300) sont inchangées, seule leur description est corrigée : gauche = cadre A, droite = cadres B, C et D.
- **0DA et 0DB (page 1)** :
  - **Libellé** : ligne de la page 1 dont le texte (sans accents ni casse) contient « date de naissance ». Aucun libellé : 0DA (et 0DB si couple) signalés « à saisir ». Plusieurs libellés : signalés, rien d'importé.
  - **Saisies** : mots de la page 1 formés uniquement de chiffres et des séparateurs « / », « . », « - », dont l'ordonnée est à **± 4 points** de celle du libellé, quel que soit leur ordre dans le flux. **Colonne** :
    x de début < 300 → déclarant 1, sinon déclarant 2.
  - **Date lisible** : les mots d'une colonne, triés par x, séparateurs remplacés par des espaces, forment exactement « JJ MM AAAA » (1 à 2, 1 à 2, 4 chiffres), jour 1 à 31, mois 1 à 12, année admise par la
    validation existante (1900 à l'année des revenus du ViewModel). Toute autre forme, ou une colonne portant deux dates : **illisible**, signalée, rien d'importé, **aucun texte de la date affiché** (motif seul).
  - **Minimisation** : seule l'**année** est retenue ; le jour et le mois ne sont ni conservés, ni affichés, ni journalisés.
  - **0DA** : date lisible en colonne 1 → **repris** ; absente ou illisible → signalé « à saisir ».
  - **0DB** : importé (**repris**) seulement si la situation est **reprise** et vaut **M ou O**, et la date de la colonne 2 est lisible. Situation M ou O et date absente ou illisible → signalé « à saisir ».
    Situation reprise C, D ou V : une date (lisible ou non) en colonne 2 → signalé (« déclarant 2 hors situation M ou O »), rien d'importé ; aucune date → aucune ligne. Situation non reprise (signalée) :
    0DB signalé, rien d'importé.
- **Années des enfants (page 2)** : le modèle du foyer n'a **aucun champ** pour les années de naissance des enfants (catalogue et Core vérifiés le 2026-11-29) ; **aucun champ n'est créé** : elles ne sont **jamais
  importées**, seulement **contrôlées et signalées « à saisir »** (pas de champ dans ImpotSource).
  - **Libellé** : mot(s) de la page 2, colonne de droite, dont la ligne contient « annee de naissance » (sans accents ni casse) ; il appartient à la **lettre de case** la plus proche **au-dessus** de lui dans la même colonne,
    parmi F, G, H, I, R du cadre C.
  - **Saisies** : mots de **4 chiffres** de la colonne de droite situés strictement **sous** le libellé (y inférieur) et strictement **au-dessus** de la lettre de case suivante de la colonne (à défaut, jusqu'au bas de la page).
  - **Contrôle** : nombre de saisies = valeur de la case reprise (0CF, 0CG, 0CH, 0CI) → ligne « signalé : n années lues, conformes à la case ; à saisir (pas de champ dans ImpotSource) » ; nombre différent, case non reprise
    ou lettre R (non gérée) → ligne « signalé : nombre d'années différent de la case, non importées ». La valeur affichée est le **nombre** d'années, jamais les années elles-mêmes (minimisation).
  - Personnes à charge reprises sans libellé trouvé : signalement de D35 inchangé (« à saisir »).
- **Dernières cases de la page 2** : même mécanisme que D38 (colonne, fenêtre, distance pondérée). Correspondance avec le **référentiel du millésime** (catalogue de `Presentation`, vérifié le 2026-11-29) :
  L → 0AL, P → 0AP, F → 0AF, T → 0BT (**repris**, inchangé) ; N, W, S, G (cadre A) et J, N (cadre D) n'ont **aucun champ** dans le catalogue (0AN, 0AW, 0AS, 0AG, 0DJ, 0DN absents) : ils restent **listés « lettre
  non gérée »** (a/N, a/W, a/S, a/G, d/J, d/N), jamais importés, aucun champ créé.
- **Jamais deviner** : tout cas ambigu (libellé multiple, date illisible, nombre d'années discordant, appariement ambigu) est signalé, rien n'est importé pour le champ.
- **Fixtures et tests** : la fixture fidèle `declaration-2025-pdf-reel.pdf` est étendue (deux dates de naissance en colonnes, police de saisie distincte, mots hors d'ordre ; 3 années sous F) → 0DA, 0DB repris, 3 années
  conformes signalées. Variantes : case L ou T cochée aux positions réelles ; nombre d'années différent de 0CF ; déclarant 2 en situation C (0DB signalé) ; date illisible. Les autres fixtures restent vertes.
- **Version** : `0.13.6`.
- **Précisions de mise en œuvre (2026-11-29)** : (1) la **limite du cadre C** (D36, critère 6 ; ordonnée de l'intitulé « Personnes à charge ») ne s'applique qu'à la **colonne de droite** (cadres B, C, D) ; dans la colonne
  de gauche, tout le cadre A est zone de marques (sinon les cases L à G, plus bas que l'intitulé du cadre C, ne seraient jamais lues) ; les zones d'interligne de D38 suivent la même règle. À confirmer sur l'empreinte réelle.
  (2) Lignes des années des enfants : code `NaissanceEnfants/<lettre>` ; un libellé rattaché deux fois à la même lettre → signalé ; aucune ligne si zéro année et case à 0 ; sans libellé, signalement générique de D35.
  (3) Variantes de D39 en tests d'analyse sur mots positionnés ; 13 PDF fictifs régénérés (date et libellé « Année de naissance » placés selon D39 ; saisies JSON inchangées).

## D40 — Navigation en modules (jalon J14) : coquille, contrat de module, en-tête commun, fichier du foyer — 2026-11-29
**Statut** : adoptée par l'orchestrateur le 2026-11-29 sur consigne de Broly (J14, backlog réordonné, point 1). Amende D8 (saisie par écrans) et D27 (fenêtre principale) sans les réécrire ;
précise D28 (contenu du fichier) pour les modules futurs. **Aucune règle fiscale ; aucun golden ni paramètre modifié ; aucun changement de calcul.** D10 reste ouverte.
- **Modules** (ordre d'affichage fixe) :
  1. **IR** (« Impôt sur le revenu ») : **disponible** ; enveloppe l'existant (saisie par sections, panneau de résultat permanent, récapitulatif, trace, variantes, import), sans aucun changement de calcul ni de saisie ;
  2. **LMNP** (« Location meublée (LMNP) ») : **à venir** ; écran vide portant une mention (« à venir ; aucune saisie ni aucun calcul ; les revenus de location meublée ne sont pas pris en compte (SPEC § 10, D4, D10) ») ;
  3. **Taxe foncière** : **à venir** ; **hors du périmètre fonctionnel actuel** (SPEC § 2 : impôt sur le revenu seul) ; mention seulement, aucune saisie ni aucun calcul. Son entrée dans le périmètre exigera un
     amendement de SPEC et une décision propres.
  Un module « à venir » ne lit ni ne modifie le foyer, la saisie ou le résultat, et n'écrit rien dans le fichier.
- **Navigation : barre latérale** (liste verticale à gauche, sélection unique), et non des onglets de premier niveau. Justification WPF : le module IR est déjà organisé en `TabControl`
  (sections, récapitulatif, variantes) et le récapitulatif contient lui-même un `TabControl` (trace) ; des onglets de modules donneraient trois niveaux d'onglets imbriqués, de lecture et de
  navigation clavier confuses. Une `ListBox` liée à la liste des modules (`ItemsSource`, `SelectedItem` = module actif) et un `ContentControl` choisissant la vue par `DataTemplate` (par type de
  module) sont du WPF standard sans code-behind, navigables au clavier (flèches), et laissent la place à un état visible (« à venir ») et à des modules supplémentaires sans élargir la fenêtre.
- **Module actif au démarrage : IR**, toujours (aucun module mémorisé d'une session à l'autre). Ouvrir, enregistrer ou importer ne change pas le module actif.
- **Bascule sans perte** : chaque module garde son ViewModel pendant toute la session ; changer de module ne recrée ni ne réinitialise la saisie, le résultat, le document (chemin, indicateur « modifié »).
  Seule la vue WPF est recréée (les champs de saisie sont liés en `UpdateSourceTrigger=PropertyChanged` : aucune frappe n'est en attente au moment de la bascule).
- **En-tête commun** (au-dessus de la barre latérale et du module, toujours visible) : nom et version de l'application, millésime du foyer (« Revenus 2025 — imposition 2026 »), et la
  **mention légale « simulation indicative »** de SPEC § 1, bandeau non masquable quel que soit le module actif. Titre de fenêtre inchangé (D28, D30 : nom du fichier, astérisque, version, millésime).
- **Foyer et modules** : **un seul fichier `.impotsource` par foyer** ; le document (D28 : chemin, « modifié », confirmation d'abandon) appartient à la coquille, non à un module.
  - **Menu Fichier commun** à tous les modules (Ouvrir, Enregistrer, Enregistrer sous, Importer une déclaration PDF) ; il agit sur le foyer, quel que soit le module actif. Menu Aide inchangé.
  - **Format** : en J14, le contenu écrit reste **exactement** celui de D28 (`"contenu":1`, millésime, `"champs"` de l'IR), octet pour octet ; un fichier écrit par 0.13.x se rouvre en 0.14.0 et
    réciproquement. En-tête binaire (format v1, D28) inchangé.
  - **Modules futurs** : le premier module qui enregistre des données passera le contenu en **version 2** : `"champs"` reste la section de l'IR, et un objet facultatif `"modules"` reçoit une
    section par identifiant de module (`"lmnp"`, …), chacune versionnée par son module. La lecture accepte toute version de contenu ≤ la version maximale connue (rétrocompatibilité) ; une version
    supérieure, un identifiant de module inconnu ou une section invalide sont **refusés** avec un message (« contenu invalide »), jamais ignorés en silence. Un module sans données n'écrit aucune section.
- **Architecture** (Presentation, espace de noms `ImpotSource.Presentation.Modules`) :
  - **contrat de module** : identifiant stable (« ir », « lmnp », « taxe-fonciere »), nom affiché, icône éventuelle (null en J14 ; icône propre au backlog), vue (objet servant de `DataContext`
    à la vue du module, choisie par App par `DataTemplate`), état « disponible » ou « à venir », mention (texte affiché pour un module « à venir ») ;
  - **coquille** : liste ordonnée des modules, module actif (IR au démarrage), en-tête commun, document du foyer et titre de fenêtre (délégués au ViewModel existant de l'IR) ;
  - chaque module dans son sous-espace (`Modules.Ir`, `Modules.Lmnp`, `Modules.TaxeFonciere`) ; le module IR enveloppe `MainViewModel` existant, inchangé dans ses calculs ;
  - **tests d'architecture** : Core et Regles ne dépendent ni de Presentation (donc de ses modules) ni d'App ni d'une assembly WPF (existant, complété si besoin) ; **aucun module ne dépend d'un
    autre module** (un type de `Modules.X` ne dépend d'aucun type de `Modules.Y`, Y ≠ X) ; les modules « à venir » ne dépendent pas des types de l'IR (`MainViewModel`, `FormulaireSaisie`,
    `Enregistrement`, `Import`) ; les interdits de D27 et D28 (WPF, réseau, E/S) s'appliquent aux modules.
  - Limite admise : les types existants de l'IR restent dans l'espace de noms `ImpotSource.Presentation` (et ses sous-espaces) pour ne rien changer à l'existant ; leur déplacement sous
    `Modules.Ir` n'est pas fait en J14.
- **App** : `MainWindow` a pour `DataContext` la coquille ; en-tête, menu Fichier commun, barre latérale ; la vue IR (contenu actuel de la fenêtre : onglets et panneau de résultat) passe dans une vue
  dédiée sans changement de liaison sur le ViewModel de l'IR ; une vue « à venir » commune affiche nom et mention.
- **Version** : `0.14.0`.
- **Amendement (D50, J29, 2026-12-03)** : le module IR, toujours actif au démarrage, s'ouvre sur le parcours par questions ; voir l'ajout du 2026-12-03 sous D50.

## D41 — Arbitrage de D10 : LMNP en deux étapes (option A dans le module IR, puis B et C dans le module Location meublée) — 2026-11-29
**Statut** : adoptée le 2026-11-29 sur arbitrage de Broly. **Clôt D10** (et lève le report de D4 pour la location meublée non professionnelle), sans les réécrire ; note de cadrage :
`docs/fiscal/lmnp-cadrage.md` (options A, B, C, § 3 ; recommandation A, § 4).
- **Étape 1 (jalon J15) : option A, dans le module IR.** Saisie des cases de la série 5 LMNP de la 2042 C PRO : micro (recettes par catégorie) et réel (résultat déjà déterminé),
  déficits antérieurs 5GA à 5GJ, prélèvements sociaux, **alerte** LMP (aucune bascule, le LMP reste hors périmètre) et reconnaissance de ces cases à l'import PDF (D32).
  L'optimiseur **n'ajoute pas** de levier micro / réel LMNP dans ce jalon. Règles et cas : décision propre au jalon (D42).
- **Étape 2 (jalons suivants) : option B, puis option C, dans le module « Location meublée » (D40).** Le module calcule le résultat et les cases 5 à partir des recettes, des charges,
  des immobilisations, de l'emprunt et des reports ; plus tard, aide à la liasse 2031 / 2033, **sans télétransmission**. Les **cerfa vierges officiels** servent de référence. Aucune
  donnée réelle n'entre dans le dépôt. Le module **produit des valeurs que le module IR reprend** (contrat neutre, D40 : aucun module ne dépend d'un autre module). Données d'entrée
  minimales : `docs/fiscal/lmnp-cadrage.md`, § 6.
- **Limites rappelées** (note, § 3 et § 4) : la partie propre à B et C n'a pas de golden officiel (le simulateur part du résultat) ; ImpotSource simule et ne conseille pas (SPEC § 1).

## D42 — Cases LMNP dans le module IR (jalon J15, option A de D41) : règles adoptées, source simulateur — 2026-11-29
**Statut** : adoptée par l'orchestrateur le 2026-11-29 (D41). Lève D4 pour la location meublée non professionnelle (option A seulement ; micro-BIC/BNC hors LMNP toujours hors périmètre).
- **Sources** : CGI art. 50-0, 1 (version du 2025-02-16, LEGIARTI000051219252 ; loi 2024-1039 art. 7), 155 IV 2 (LEGIARTI000041468265), 156 I 1° ter (LEGIARTI000051765216), 235 ter III ;
  CSS L136-6 I f et L136-8 I 2° ; **LFSS 2026 (loi n° 2025-1403 du 30 décembre 2025, JORFTEXT000053226384) art. 12 I 2° a et II** : CSG des revenus de L136-6 portée à 10,6 %
  « à compter de l'imposition des revenus de l'année 2025 » ; les BIC (L136-6 I f) ne relèvent pas de l'exception à 9,2 % (L136-8 IV, qui ne vise que le a : revenus fonciers) ;
  ordonnance n° 96-50 art. 19 I (CRDS 0,5 %). **PS à 18,6 % sur les BIC LMNP confirmé** (texte et simulateur). Point à relire, non bloquant : la réserve du II de l'art. 34 de
  la loi n° 2016-1918, citée par l'art. 12 II. Simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, requête `cgi-bin/calc-2026.cgi`),
  consulté le 2026-11-29 : 24 golden `simulateur-j15-L01` à `L24` (jeu `tools/simulateur/foyers/lmnp.json`). BOFiP : site joignable avec un agent de navigateur, fiches utiles non
  localisées ; rien n'est sourcé par le BOFiP. Correction de référence : le § 2.5 de la note de cadrage cite « CGI art. 235 III » ; lire **art. 235 ter, III**.
- **Cases** (2042 C PRO 2026, toutes présentes au simulateur) — déclarant 1 / déclarant 2 / personnes à charge :
  micro, recettes : 5NG/5OG/5PG (tourisme classé, chambres d'hôtes, 50 %), 5NH/5OH/5PH (tourisme non classé, 30 %), 5NI/5OI/5PI (autres, 50 %), et les mêmes soumises aux
  cotisations sociales 5NJ/5OJ/5PJ (50 %), 5NK/5OK/5PK (30 %), 5NL/5OL/5PL (50 %) ; réel : 5NA/5OA/5PA (bénéfice), 5NM/5OM/5PM (bénéfice soumis aux cotisations), 5NY/5OY/5PY
  (déficit), 5WE/5XE/5YE (déficit soumis aux cotisations), 5EY/5FY/5GY (source étrangère) ; foyer : 5GA (2015) à 5GJ (2024). Non codées : 5CD/5DD/5FD, 5CF/5CI/5CM (sans effet de calcul au simulateur, non demandées).
- **R1 — Micro** (L01 à L05, L13, L20 à L24) : par **personne** (déclarant 1, déclarant 2, colonne des personnes à charge) et par **groupe de taux** (50 % : G, I, J, L ; 30 % : H, K) :
  R = somme des recettes du groupe ; abattement = max(arrondi(taux × R), min(305, R)) ; net = R − abattement. Arrondi à l'euro le plus proche, **0,5 vers le haut** (5NI 10 001 → 5 000 ;
  5NH 10 003 → 7 002). Part soumise aux PS du groupe = arrondi(net × recettes G, H, I du groupe / R), 0,5 vers le haut (L22 : 500,5 → 501) ; le reste est hors PS. Le minimum de 305 €
  n'est **pas** apprécié par ligne (L20 : 5NI 305 + 5NG 306 → 305) ni par foyer (L21, L23). Lecture compatible avec CGI 50-0, 1 (« Ces abattements ne peuvent être inférieurs à 305 € »).
- **R2 — Seuils** : 77 700 € (recettes micro d'une personne, toutes catégories) et 15 000 € (5NH + 5NK d'une personne) : **alerte seulement**, l'abattement reste appliqué (L04 ; le
  simulateur ne refuse rien, la sortie du régime dépend de N-1 et N-2 : CGI 50-0, 1). Seuil apprécié par personne (le texte raisonne par entreprise ou contribuable, jamais par foyer).
- **R3 — Résultat LMNP du foyer** (L06 à L12, L17, L18) : S = Σ personnes (5NA − 5NY + parts micro soumises aux PS) ; C = Σ personnes (5NM − 5WE + parts micro hors PS) ; R = S + C
  (compensation au niveau du foyer, art. 156 I 1° ter « déficits du foyer fiscal », L07). Si R ≤ 0 : résultat 0, déficit de l'année −R reportable, 5GA à 5GJ non utilisés (L18). Sinon
  imputé = min(5GA + … + 5GJ, R), résultat = R − imputé (L08, L09). Le résultat entre au revenu brut global (BIC) et au RFR ; un déficit LMNP ne s'impute jamais sur le revenu global (L18).
- **R4 — Assiette des PS** (L06, L07, L10 à L12, L16, L17) : 0 si S ≤ 0 ou R ≤ 0 ; sinon arrondi(S × résultat / R), à l'euro le plus proche (L10 : 4 665,73 → 4 666). Elle s'ajoute aux
  bases des revenus du patrimoine à 18,6 % (CSG-CRDS 11,10 % et solidarité 7,5 %, cumulées avec RCM et plus-values selon D18 A5 ; foncier inchangé à 17,2 %, L16). Non sourcé hors simulateur
  (aucun texte lu ne décrit la répartition par nature et le prorata) ; conforme à L136-6 I (montant net retenu pour l'IR) et I f (exclusion des revenus soumis aux cotisations).
- **R5 — Reports restants** (affichage, non calculé par le simulateur) : 5GA à 5GJ imputés **du plus ancien au plus récent** ; solde de 5GA perdu après 2025 (dix ans) ; déficit de
  l'année ajouté pour 2025. Ordre non fixé par le texte (156 I 1° ter) : **V97**.
- **R6 — 5EY, 5FY, 5GY** : saisie **refusée** comme par le simulateur (L15), message « Locations meublées ouvrant droit à crédit d'impôt égal à l'impôt français : contactez votre service des
  impôts des particuliers ».
- **R7 — Alerte LMP** (CGI 155 IV 2 ; L14, sans effet au simulateur) : recettes du foyer = recettes micro (toutes lignes, toutes personnes) + bénéfices du réel 5NA et 5NM (minorant des recettes,
  non saisies) ; alerte si elles **excèdent 23 000 €** et excèdent les revenus d'activité du foyer (traitements, salaires et pensions **nets catégoriels**, art. 79 ; autres BIC, BA, BNC et art. 62
  hors périmètre, donc nuls). Alerte seulement, aucun effet de calcul ; si du réel est saisi sans alerte, mention que le contrôle porte sur le bénéfice faute de recettes. Lecture nette ou brute
  et inclusion des pensions non sourcées : **V98**.
- **R8 — PAS** : le résultat LMNP entre dans le taux de foyer (RASTXFOYER des golden, L19). **Acomptes BIC** (RASBICM1, RASTOT1, RASTOTFM) **hors périmètre** (SPEC § 10, D21) : champs
  écartés des comparaisons avec cette justification ; aucune autre exception.
- **Saisie et fichier** : les cases sont des champs du **module IR** (section « Location meublée (LMNP) ») ; fichier `"contenu":1` inchangé dans sa structure (nouveaux codes dans `"champs"` ; un
  fichier 0.14.0 se rouvre en 0.15.0). Le module « Location meublée » de la coquille reste « à venir » (étape 2, D41), mention mise à jour.
- **Import PDF (D32)** : les cases du catalogue LMNP sont reconnues par le mécanisme existant ; 5NA, 5NM, 5NY, 5WE, 5GH, 5GI testées sur une fixture fictive.
- **Optimiseur** : aucun levier ajouté (D41). **Version** : 0.15.0.
- **Amendement de R8 (2026-11-29, partie 1 de J15, source simulateur)** : la base LMNP du taux de foyer n'est **pas** le résultat du foyer de R3 : c'est la somme des résultats **positifs par personne**
  (plancher 0, sans compensation entre personnes), diminuée des déficits antérieurs imputés (L07 : résultat du foyer 9 400, base du PAS 10 000, RASTXFOYER 5,7 et non 5,8 ; L10, L14 rouges avant
  correction). Taux individualisés (art. 204 M) : le résultat LMNP de chaque déclarant est un revenu propre ; celui de la colonne des personnes à charge est commun, par moitié (L04 : 18,9 / 6,7 ;
  L07 : 8,3 / 0,6). Points sans golden (répartition des déficits antérieurs entre personnes, personne à charge dans un couple, résultat du foyer ≤ 0 avec une personne bénéficiaire, désignation du
  conjoint le plus faible) : **V99**. Champs d'acomptes BIC écartés des comparaisons (hors périmètre, D21) : RASBICM1, RASBICM2, RASPACM, RASTOT1, RASTOT2, RASTOTF, RASTOTFM.
- **Précisions de la partie 2 de J15 (2026-11-29, sans modifier ce qui précède ; aucune règle de calcul ni golden modifié)** :
  - **Saisie** : section « Location meublée (LMNP) » du module IR, placée **après « Revenus »** (onglet et `Sections` du ViewModel) ; 43 champs : pour chacune des neuf lignes (5G, 5H, 5I, 5J, 5K, 5L, 5A, 5M, 5Y) les colonnes
    déclarant 1, déclarant 2 (réservée au couple) et personnes à charge, puis 5WE / 5XE / 5YE, 5EY / 5FY / 5GY, puis 5GA à 5GJ avec l'année d'origine (2015 à 2024) dans le libellé. 5EY, 5FY, 5GY sont saisissables ;
    le refus du moteur (R6) s'affiche comme les autres refus (« Calcul refusé : … »). Libellés abrégés de la 2042 C PRO ; « bénéfice » y est le terme officiel des cases 5NA, 5NM, 5OA, 5OM, 5PA, 5PM : le contrôle des mots de
    conseil des libellés (`VariantesTests`) l'admet pour ces seules cases, tous les autres mots interdits le restent.
  - **Résultat** : le panneau de résultat (module IR) montre, si des cases LMNP sont saisies, le résultat LMNP, l'assiette des prélèvements sociaux, les reports restants par année d'origine (R5, mention « affichage
    ImpotSource, non calculé par le simulateur (V97) »), le solde perdu de 5GA, les alertes (« Alerte : … », R2 par personne, R7 avec le bénéfice comme minorant s'il y a du réel) et la mention du contrôle porté sur le
    bénéfice faute de recettes ; le résultat et l'assiette figurent aussi dans les lignes du récapitulatif. Aucun conseil : aucun verbe d'injonction.
  - **Import PDF** : 5GA à 5GJ rejoignent les cases au sens changeant (D32) : **ignorées pour un PDF du millésime précédent** (l'année d'origine de chaque case est décalée d'un an, comme 7XS à 7XY) ; toutes les
    autres cases LMNP du catalogue sont reconnues par le mécanisme existant et passent en « à vérifier » (comme tous les montants, D35).
  - **Optimiseur** : aucun levier ajouté ; **défaut corrigé** : `EffetsMarginaux.Reconstruire` recréait le foyer sans ses cases LMNP, faussant l'effet marginal d'un foyer LMNP ; elles sont maintenant conservées
    (test `LocationMeubleeOptimiseurTests`).
  - **Version** : `0.15.0` ; fichier `.impotsource` : `"contenu":1` inchangé, un fichier 0.14.0 se rouvre.

## D43 — Cadrage de l'étape 2 de D41 (option B) : résultat LMNP au réel dans le module « Location meublée » — 2026-11-30
**Statut** : **validée** le 2026-11-30 par Broly (« OK reco » ; arbitrages en fin de décision ; initialement proposée). Note de cadrage : `docs/fiscal/lmnp-reel-cadrage.md` (jalon J16, phase de cadrage ; aucun code). Ne modifie ni D41 ni D42.
- **Objet** : calculer à partir des totaux annuels (recettes, charges par nature, immobilisations par composant, intérêts de l'année, reports) le résultat 5NA / 5NY (ou 5NM / 5WE),
  le stock d'amortissements différés (CGI art. 39 C II) et les déficits reportables (art. 156 I 1° ter, 5GA à 5GJ), repris par le module IR (contrat neutre, D40).
- **Sources** (verificateur-fiscal, 2026-11-30) : CGI art. 38, 39, 39 B, 39 C II, 150 VB III (LF 2025 art. 84, cessions à compter du 2025-02-15), 156 I 1° ter, 302 septies A ter A ;
  ann. II art. 15 bis ; ann. III art. 38 quinquies ; 2033-SD, 2033-NOT-SD et 2031-SD 2026. **BOFiP inaccessible (403)** : aucun cas chiffré officiel ; règles non sourcées proposées en V100 à V116
  (inscrites dans `a-verifier-simulateur.md` seulement au moment où elles seront codées).
- **Constat** : la réduction d'impôt pour frais de comptabilité et d'adhésion à un OGA (CGI art. 199 quater B) est **abrogée** pour les revenus 2025 (LF 2025 art. 11, 4°) : rien à coder.
  La réintégration des amortissements dans la plus-value (LF 2025 art. 84) ne touche pas le calcul annuel (cession hors périmètre).
- **Proposition** : découpage D1 en trois jalons (J17 immobilisations et amortissements ; J18 compte de résultat et art. 39 C II ; J19 reports pluriannuels, fichier, lien IR et écran) ;
  durées, quote-part du terrain et dates **saisies sans valeur par défaut** ; golden en « cas construits » (double calcul, source article + Vxx) complétés par la chaîne résultat → IR au simulateur.
- **À trancher par Broly** : questions Q1 à Q8 du § 7 de la note.
- **Arbitrages de Broly (2026-11-30, « OK reco » : recommandations de la note retenues)** :
  1. **Découpage D1 (Q1)** : J17 immobilisations et amortissements ; J18 compte de résultat, art. 39 C II et cumul des amortissements affiché ; J19 reports pluriannuels, fichier, lien avec le module IR et écran.
  2. **Durées d'amortissement et quote-part du terrain (Q2, a)** : tout est **saisi par l'utilisateur, aucune valeur par défaut** (ni durée, ni quote-part, ni date).
  3. **Accès au BOFiP (Q3, a)** : fiches BOFiP téléchargées par Broly en PDF, **hors dépôt** (`~/bofip`), lues par le verificateur-fiscal ; seules les références (n° BOI, §, date de publication) entrent dans le dépôt, jamais le contenu des fiches.
  4. **Plusieurs biens dès J17 (Q4, a)** : plusieurs biens par déclarant ; limite de l'art. 39 C II par bien (V109, à coder en J18).
  5. **Lien avec le module IR (Q5, c)** : bouton « reprendre dans le module IR » (J19).
  6. **Recettes (Q6, a)** : total annuel et case « comptabilité super-simplifiée » (V107).
  7. **Golden construits (Q7)** : acceptés, marqués « construit » (source : article + Vxx, double calcul indépendant), **remplacés dès qu'un exemple BOFiP existe**.
  8. **Cumul des amortissements admis en déduction (Q8)** : affiché dès J18 (information, sans calcul de plus-value).
- **Ajout du 2026-11-30 — arbitrages de Broly sur les points ouverts du J17 (« OK reco »)** :
  1. **Fiches BOFiP** : BOI-BIC-AMT-20-10 et BOI-BIC-AMT-20-40-10 téléchargées par Broly (hors dépôt, `~/bofip`), pour V104, V105 et l'art. 39 C (V108, V110, V111).
  2. **Occupation privée du bien par le loueur** (BOI-BIC-CHAMP-40-20 § 59) : champ **facultatif** « valeur locative de la période occupée », ajouté aux recettes du bien ; nouveau cas **V117**.
  3. **Art. 199 sexvicies et art. 39 G** : **hors périmètre**, avec un message clair à l'écran (texte dans la couche présentation en J18, écran en J19).
  4. **Biens de faible valeur** : seuil affiché **à titre d'information seulement**, sans classement automatique (V103) ; HT ou TTC pour un loueur non redevable de la TVA : **à sourcer**
     (nouveau cas **V118**), aucune hypothèse codée.
  5. **Remarques non bloquantes du reviewer sur J17** : traitées en J18 (bornes de sortie, plafond de la durée saisie, trace des totaux 2033-C, exercice de déduction des frais d'acquisition passés en charge).
- **Ajout du 2026-11-30 — arbitrages de Broly sur les points ouverts du J18 (« OK reco »)** :
  1. **Fiches BOFiP** : sous-fiches BOI-BIC-AMT-20-40-10-10, -20, -30 et -40 (art. 39 C) et fiche du prix de revient et de la TVA non récupérable téléchargées par Broly (hors dépôt, `~/bofip`),
     pour V105, V107, V108, V110, V111, V112, V117, V118 et V119 (lecture en J19 ; seules les références entrent dans le dépôt).
  2. **Cumul admis négatif** (stock différé saisi en reprise supérieur au cumul des amortissements pratiqués) : **saisie refusée avec un message explicite**, pas de plancher silencieux.
  3. **Composant sorti** : la baisse du cumul des amortissements affiché d'une année sur l'autre (composant compté l'année de sa sortie puis retiré) est acceptée comme **simple affichage**,
     avec une note dans la trace ; pas de cas V.
  4. **Cases 5NM / 5WE** (recettes soumises aux cotisations sociales) : **incluses en J19** (affectation du résultat selon le choix saisi).
  5. **Remarques non bloquantes du reviewer sur J18** : traitées en J19.
- **Ajout du 2026-11-30 (J19) — correction de lectures J18 par les sous-fiches de l'art. 39 C** (millésime LMNP au réel non publié ; golden J18 non modifiés, marqués remplacés) :
  limite de l'art. 39 C II appréciée **globalement par titulaire** (BOI-BIC-AMT-20-40-10-20-20170301 § 100 ; remplace la lecture « par bien » de V109, golden `lmnp-res-C5` remplacé) ;
  valeur locative de l'occupation privée **exclue du loyer acquis** (§ 50 ; V117, golden `lmnp-res-C6` remplacé) ; charges de l'activité non afférentes aux biens hors limite (§ 70) ;
  fraction de dotation hors période de location hors limite (§ 1, al. 2) ; cessation de la location (BOI-BIC-AMT-20-40-10-30-20120912 § 130 à 150). Détail : `lmnp-reel-cadrage.md` § 8.6 ; trace dans `CHANGELOG-FISCAL.md`.
- **Ajout du 2026-12-01 — arbitrages de Broly sur les points ouverts du J19 (« OK reco »)** (jalon J20, version 0.20.0) :
  1. **V120** : la fraction de dotation exclue par la limite globale de l'art. 39 C II est répartie entre les biens concernés **au prorata de leur loyer net** (excédent du loyer acquis sur les autres
     charges afférentes au bien), lettre de BOI-BIC-AMT-20-40-10-20-20170301 § 100, al. 2, et non plus au prorata des excédents de dotation (lecture J19). Cas limites non sourcés (poids nul, part plafonnée
     à la dotation du bien, reliquat) : lecture inscrite en V120. Golden `lmnp-res-C14` remplacé par `C16` ; nouveau golden `C18` (part plafonnée).
  2. **V123 — cession** : la dotation de l'exercice de cession est calculée **prorata temporis jusqu'à la date de cession** (BOI-BIC-AMT-20-10-20120912 § 250, al. 1) ; convention de décompte de V105
     (jour de cession non compté : lecture non sourcée) ; la VNC à la date de cession n'est pas une charge du résultat (immeuble d'habitation : plus-value des particuliers, BOI-BIC-CHAMP-40-20-20260819 § 270) ;
     le stock différé du bien cédé **reste éteint**. Golden `lmnp-res-C15` remplacé par `C17`. Non modélisés, inscrits en cas V : dispense de dotation l'exercice de cession (AMT-20-10 § 250, al. 2 ; V127) ;
     résultat de cession des meubles et autres éléments de l'actif dans le BIC (CHAMP-40-20 § 280 ; V128).
  3. **Cessation de la location** : lecture codée conservée (imputation dans la limite 39 C d'abord, puis stock des biens non loués sur le bénéfice restant, sans créer de déficit) ; tracée en V111.
  4. **Période de location** : une seule période par bien, vacance intercalaire comptée comme location : conservé ; tracé en V122.
  5. **Part du loyer afférente au terrain** (-20 § 50, al. 3) : non modélisée ; cas V126 (déjà ouvert en J19) mis à jour.
  6. **5NM / 5WE** : choix saisi par titulaire, alerte simple au-delà de 23 000 € : **validé** (V124, V125).
  7. **Mention légale** : le doublon de l'en-tête du module Location meublée est retiré ; l'en-tête commun de la fenêtre la porte seul.
  8. **Fiche BOI-BIC-AMT-10-30-10-20170104** téléchargée par Broly (hors dépôt) et lue : elle ne traite ni de la TVA non récupérable ni du seuil de 500 € ; V118 inchangé (cadrage § 8.7).
  9. **Fin de location antérieure au début** : saisie **refusée** avec un message explicite.
  10. **Format de fichier** : un fichier en contenu 2 (avec données LMNP) illisible par 0.18 est accepté ; sans données LMNP, le fichier reste en contenu 1 (octets identiques à 0.18).
- **Ajout du 2026-12-01 (2) — arbitrages de Broly sur les points ouverts du J20 (« OK reco »)** (jalon J21, version 0.21.0) :
  1. **V127** (dispense de dotation l'exercice de cession, BOI-BIC-AMT-20-10-20120912 § 250, al. 2) : **option non proposée** ; le prorata jusqu'à la date de cession reste la règle codée ; le cas V reste ouvert.
  2. **V128** (cession de meubles et autres éléments de l'actif : résultat dans le BIC, BOI-BIC-CHAMP-40-20-20260819 § 280) : **hors périmètre**, avec un message clair à l'écran dès qu'un bien est cédé.
  3. **Répartition du § 100** (BOI-BIC-AMT-20-40-10-20-20170301 § 100, al. 2 ; golden `lmnp-res-C18`) : **validée telle quelle** (lettre du BOFiP) ; la trace explique la répartition bien par bien.
  4. **Remarques non bloquantes du reviewer sur J20** : traitées en J21 (message d'exercice en double en français, début de location à partir de la cession refusé, sortie de composant le jour de la
     cession, 2033-C d'une immobilisation mise en service à partir de la cession, commentaire de version, tests à ajouter ou renforcer).
  5. **Fiches BOFiP** : désormais **téléchargées par Claude Code** depuis bofip.impots.gouv.fr (source officielle uniquement), conservées hors dépôt (`~/bofip`, nom = n° BOI et date de publication) ;
     remplace sur ce point l'arbitrage 3 (Q3, a) et les ajouts des 2026-11-30 (fiches téléchargées par Broly). Seules les références entrent dans le dépôt.
- **Ajout du 2026-12-02 — V130 devient la règle de l'écran** (jalon J23b, version 0.22.2 ; consigné ici en J23c à la demande de Broly) : une immobilisation mise en service **le jour de la cession
  du bien ou après** est **refusée à la saisie** (message sous « Date de mise en service », état « Saisie incomplète ») ; la veille est admise. L'« option non retenue » de J21 (exclusion silencieuse) est
  abandonnée côté écran ; l'exclusion du moteur (`CalculAmortissementsLmnp.Exclue`) reste un filet. Détail : V130 (`a-verifier-simulateur.md`) et `CHANGELOG-FISCAL.md`.

## D44 — Guide utilisateur du module Location meublée et onglet « Aide » (jalon J22) — 2026-12-01
**Statut** : adoptée le 2026-12-01 sur demande de Broly (backlog J20 et J21 : guide LMNP pour débutant, deux cas). Amende SPEC § 2 (« Modules ») sans modifier D40 ni D43.
- **Objet** : un guide en français pour un particulier qui n'a jamais tenu de comptabilité de location meublée, consultable dans l'application : `docs/guide/guide-lmnp.md` (source unique).
  Partie A « Je démarre » (couple fictif, achat d'un studio, année 1 = 2025 et année 2 = 2026) ; partie B « J'avais un expert-comptable » (loueur fictif, bascule sur l'exercice 2025) ;
  lexique et limites de l'outil (cas hors périmètre et cas V ouverts, en mots simples).
- **Ton et contenu** : mention légale du § 1 et « ImpotSource simule, il ne conseille pas » en tête ; aucune formule de conseil ; toute durée d'amortissement, quote-part de terrain ou option
  choisie par un exemple est présentée comme **un choix de l'exemple**, avec la source qui laisse ce choix à l'utilisateur (BOFiP, §) ; aucune valeur par défaut présentée comme une règle (D43, arbitrage 2).
- **Onglet « Aide » du module Location meublée** : affiche le guide en lecture seule (titres, paragraphes, listes, tableaux), défilement vertical, accessible au clavier et au lecteur d'écran,
  sans débordement horizontal à 1 000 px de large. Le guide est **embarqué** dans l'application (ressource de `ImpotSource.Presentation`, fichier `.resx` qui référence `docs/guide/guide-lmnp.md`) :
  aucun accès réseau, aucune lecture de fichier à l'exécution (interdits de D27 inchangés : pas de `System.IO` dans Presentation hors `StockageLocal`, ni dans App).
- **Exemples chiffrés vérifiés** : chaque exemple (G1 : partie A année 1 ; G2 : partie A année 2 ; G3 : partie B) est un jeu de test sur foyer fictif, **construit, guide** (ce ne sont pas des golden
  officiels), avec un second calcul indépendant du verificateur-fiscal ; un test d'architecture compare chaque montant balisé du guide (`<!-- G1:cle -->montant`) au résultat affiché par le module.
- **Limite connue** : le module calcule l'exercice 2025 seulement (millésime pivot, D1). L'année 2 de la partie A (2026) est calculée par le moteur et décrite dans le guide, mais n'est saisissable
  dans l'application qu'avec le millésime revenus 2026 (non encore disponible) ; le guide le dit.
- **Version** : `0.22.0`.

## D45 — Ergonomie de la saisie du module Location meublée : aide par champ, fenêtre d'aide, onglets groupés, champs facultatifs, cas particuliers repliés (jalon J23c) — 2026-12-02
**Statut** : adoptée le 2026-12-02 sur demande de Broly (retour d'usage sous Windows en 0.22.0, en repartant du bilan d'un comptable : trop de champs, aide inutilisable pendant la saisie, onglets de saisie
et de résultat mélangés, obligatoire et facultatif peu clairs, option, frais d'acquisition, fin de location, durée et stock différé difficiles à remplir). Amende SPEC § 2 (« Modules ») et § 5 ;
ne modifie ni D40, ni D43, ni D44. **Aucun changement de calcul**, aucun golden ni paramètre modifié, format de fichier inchangé.
- **Aide par champ** : chaque champ de saisie du module (texte, liste, case à cocher) porte une aide courte : infobulle et bouton « ? » focusable, dont le nom accessible annonce le champ ; l'aide est aussi
  exposée au lecteur d'écran (texte d'aide du champ). Elle dit à quoi sert le champ, s'il est obligatoire ou facultatif, son effet s'il reste vide et où trouver le chiffre dans les documents d'un comptable.
  Textes **centralisés dans `ImpotSource.Presentation`** (aucun texte d'aide en dur dans le XAML) ; un test vérifie qu'aucun champ n'a d'aide vide. Les textes décrivent le comportement **du code actuel**
  (exemple : la date d'acquisition reste facultative ; avec l'option « en charges » et des frais saisis, date vide ou dans l'exercice : frais déduits de l'exercice ; date d'une année antérieure : non déduits).
- **Fenêtre d'aide** : le guide de D44 s'ouvre aussi dans une fenêtre **non modale et redimensionnable**, utilisable à côté de la fenêtre principale pendant la saisie ; même contenu que l'onglet « Aide »
  (mêmes blocs, mêmes gabarits) ; bouton « Ouvrir l'aide dans une fenêtre » dans l'onglet « Aide » et dans le panneau de droite ; **une seule fenêtre à la fois** (un second clic la ramène au premier plan).
  Aucun accès réseau ni lecture de fichier (interdits de D27 et D44 inchangés).
- **Onglets groupés** : ordre inchangé, groupes rendus visibles (repère de groupe et style distinct) : **Saisie** (Biens, Titulaires, Reprise de l'année précédente), **Résultats** (Résultat, Cumul des
  amortissements et 2033-C, Suivi des différés, Reprise pour l'année suivante, Trace, Mentions), puis **Aide**. Noms d'onglets inchangés (ceux que cite le guide). Ordre et groupes décrits dans
  Presentation et contrôlés par test contre le XAML.
- **Obligatoire / facultatif** : légende « * obligatoire » en haut de chaque onglet de saisie ; « (facultatif) » à la fin du libellé affiché de chaque champ texte facultatif (y compris quand l'obligation
  change, durée d'un terrain par exemple). Listes déroulantes et cases à cocher : toujours renseignées, sans mention.
- **Cas particuliers repliés** : dans chaque bien, une zone repliable « Cas particuliers » regroupe la date de cession, la case « non loué sur tout l'exercice », la valeur locative de l'occupation privée et
  la date de sortie de chaque immobilisation ; en haut de l'onglet « Biens », une zone repliable de même nom porte la case « comptabilité super simplifiée ». Repliées par défaut ; **dépliées d'elles-mêmes
  dès qu'une valeur y est saisie ou chargée d'un fichier** ; l'utilisateur peut les replier, l'en-tête signale alors les valeurs présentes.
- **Cumul du comptable** (point 3 non bloquant de J23b, accepté par Broly) : libellé « Cumul des amortissements du comptable au 31/12/<exercice − 1> » (« au 31/12/2024 » pour l'exercice 2025), année
  calculée à partir de l'exercice du module, jamais écrite en dur.
- **V130** (point 5 non bloquant de J23b, accepté par Broly) : ligne ajoutée à D43 (« Ajout du 2026-12-02 »).
- **Hors périmètre (J23d)** : parcours « je repars du comptable » avec saisie du taux ou de la dotation annuelle à la place de la durée ; compléments du guide (cas « bilan seul »).
- **Version** : `0.23.0`.
- **Amendement (D50, J29, 2026-12-03)** : l'aide par champ vaut aussi pour chaque question du parcours par questions de l'IR ; voir l'ajout du 2026-12-03 sous D50.

## D46 — Parcours « je repars du bilan du comptable » : durée déduite d'une dotation, cohérence frais / date d'acquisition, guide « bilan seul » (jalon J23d) — 2026-12-02
**Statut** : adoptée le 2026-12-02 sur demande de Broly (retour d'usage en 0.23.0 : les documents du comptable ne donnent ni durée ni taux ; le bilan de la première année ne montre que Terrains (brut),
Constructions (brut) et une ligne « amortissement constructions » (cumul), sans mobilier ni tableau des immobilisations). Amende SPEC § 2 (« Modules ») ; ne modifie ni D40, ni D43, ni D44, ni D45.
**Aucune règle fiscale nouvelle**, aucun golden ni paramètre modifié, format de fichier inchangé ; la durée reste un entier d'années ; la date d'acquisition reste facultative.
- **Durée déduite (aide à la saisie, sans effet de calcul)** : dans chaque immobilisation amortissable, un lien « Je n'ai pas la durée » ouvre une zone à deux façons de faire :
  (a) « Dotation d'une année pleine » (€), lue au compte de résultat d'une année entière de location (ligne des dotations aux amortissements) quand une seule immobilisation est amortie ;
  (b) « Cumul des amortissements à la fin de deux années pleines successives » (deux montants), dotation = différence des deux. Durée proposée = valeur d'origine ÷ dotation (annuité linéaire =
  prix de revient ÷ durée, BOI-BIC-AMT-20-10-20120912 § 190, déjà cité par V105). Messages : la première année est presque toujours partielle (prorata, § 240) et son cumul ne donne pas la dotation ;
  durée non entière : valeur exacte affichée, entier le plus proche proposé, avertissement (ligne probablement découpée par le comptable en plusieurs composants ; une seule durée ne reproduira pas
  exactement ses chiffres ; écart lisible dans le contrôle du cumul de J23b ; document à demander : tableau des immobilisations et des amortissements). Dotation nulle ou négative, cumuls non croissants : refus avec message.
  La durée n'est remplie qu'au clic sur « Utiliser cette durée » ; les montants de la zone ne sont **pas enregistrés** dans le fichier.
- **Cohérence frais d'acquisition / date (point 2, constat du debugger du 2026-12-02)** : à l'écran s'applique `CalculResultatLmnp.FraisImputables` (lecture V110) : option « en charges » et frais
  saisis : date dans l'exercice, frais déduits ; date d'une autre année, non déduits ; **date vide, calcul refusé** avec un message demandant la date. L'aide du champ de J23c (« date vide : frais
  déduits ») était fausse : **corrigée**. `CalculAmortissementsLmnp` exposait dans l'API du Core (`FraisPassesEnCharge`, non affiché) les frais d'une acquisition d'une autre année : **aligné** sur la
  condition de sa trace (aucun golden concerné). La date reste un champ facultatif (sans étoile) ; aucune règle nouvelle.
- **Guide, partie B** : section « Mon document ne montre que Terrains et Constructions » (valeur brute et non nette, ligne d'amortissement = cumul pour le contrôle, mise en service d'origine, frais
  vides pour un achat antérieur, durée retrouvée par dotation d'une année pleine ou deux cumuls, document à demander, contrôle du cumul, stock différé et déficits à demander au comptable :
  l'application ne les reconstitue pas). Exemple fictif chiffré, jeu « construit, guide » **G4** contrôlé par test comme G1 à G3, second calcul indépendant du verificateur-fiscal.
- **Version** : `0.24.0`.

## D47 — Cadrage du module Taxe foncière (jalon J24) — 2026-12-02
**Statut** : **proposée, en attente de Broly.** Aucune option retenue. Note de cadrage : `docs/fiscal/taxe-fonciere-cadrage.md` (jalon J24 ; aucun code). Ne modifie ni D40 ni SPEC :
le module reste « à venir » et hors du périmètre (SPEC § 2 et § 10) jusqu'aux arbitrages, à un amendement de SPEC et à une décision d'adoption.
- **Objet** : instruire la demande de Broly du 2026-11-29 (« taxe foncière, avec les mêmes fonctionnalités que l'IR ») pour la taxe foncière sur les propriétés bâties 2026 (comparaison 2025).
- **Sources** (verificateur-fiscal, 2026-12-02) : BOFiP séries BOI-IF-TFB, BOI-IF-AUT (TEOM, frais, TSE), BOI-IF-COLOC, BOI-BAREME-000006 (seuils de l'art. 1417) et BOI-RFPI-BASE-20-50,
  téléchargées par Claude Code et conservées hors dépôt ; CGI art. 1388, 1391, 1391 B, 1391 B ter, 1415, 1518 bis, 1522, 1657 et 39 lus par extraits sur Légifrance, art. 1641 et 1390 en résumé.
- **Constats** : aucun simulateur de la taxe foncière proposé sur impots.gouv.fr (constat sur des pages non admises comme sources fiscales) ; aucun exemple chiffré complet de cotisation ; valeur du coefficient de l'art. 1518 bis, valeur locative et taux d'une commune
  publiés dans aucune source admise ; seuil de mise en recouvrement de 12 € (CGI art. 1657, 2), non de 61 € (1657, 1 bis : IR seul) ; aucune option du contribuable, donc rien d'« optimisable »
  au sens de l'optimiseur de l'IR.
- **Options instruites** : A (recalcul et contrôle de l'avis), B (A + exonérations et dégrèvements personnels, RFR et parts repris du module IR), C (B + projection, plusieurs biens, import du PDF
  de l'avis), D (aide seule), E (calcul de la valeur locative : hors de portée). Recommandation de la note : A puis B sans l'art. 1391 B ter, en trois jalons.
- **À trancher par Broly** : arbitrages 1 a, 1 b et 2 à 8 du § 9 de la note (module de calcul ou aide seule, étendue du calcul, sources, référence des golden et règle remplaçant celle du simulateur officiel, millésime, TFPNB et taxe d'habitation
  sur les résidences secondaires, indivision, découpage, tolérance du mode vérification).

### Ajout du 2026-12-02 (J25, étape 0) : D47 adoptée
**Statut** : **adoptée le 2026-12-02 sur décision de Broly (« OK reco »)** : toutes les recommandations du § 9 de `docs/fiscal/taxe-fonciere-cadrage.md` sont retenues. Le texte d'origine ci-dessus
(« proposée, en attente de Broly ») est conservé tel quel ; il est remplacé par le présent ajout.
- **Les neuf choix** :
  1. **1 a (a)** : un module qui calcule (options A à C, étendue fixée en 1 b) ; l'option D (aide seule) n'est pas retenue, l'option E (valeur locative) reste hors de portée ;
  2. **1 b (b)** : option A (recalcul et contrôle de l'avis), puis option B **sans l'art. 1391 B ter** (exonérations des art. 1390 et 1391, maintien, dégrèvement de l'art. 1391 B) ;
  3. **2 (a)** : sources admises actuelles seulement ; taux et bases saisis par l'utilisateur depuis son avis ; aucun taux communal téléchargé ni embarqué, aucune commune réelle dans le dépôt ;
  4. **3 (a)** : golden par exemples BOFiP, cas construits à double calcul indépendant et avis fictifs reconstitués, avec la règle de remplacement ci-dessous ;
  5. **4 (a)** : taxe foncière **2026** seule, rangée dans le millésime revenus 2025 / imposition 2026 (`Millesimes/2025`) ;
  6. **5 (a)** : TFPNB et taxe d'habitation sur les résidences secondaires hors du module (mention seulement) ;
  7. **6 (a)** : avis saisi tel quel, sans répartition entre indivisaires ; quote-part saisie seulement pour les dispositifs personnels (J27) ;
  8. **7 (a)** : J25, J26 et J27 à la suite, avant le reste du backlog ;
  9. **8 (a)** : tolérance du mode vérification de **0 €** par ligne et sur le total, avec la lecture V132 de l'arrondi ; tout écart affiché avec sa ligne de trace.
- **Découpage** : **J25** Core et Regles (calcul de l'option A, paramètres, golden ; version 0.25.0 ; ni écran ni fichier) ; **J26** écran, section du fichier du foyer (contenu 3), mode vérification ;
  **J27** dispositifs personnels (1390, 1391, maintien, 1391 B) et contrat RFR / parts avec le module IR.
- **Règle de remplacement du simulateur officiel pour ce module** (note, § 5, adoptée telle quelle) : *toute divergence entre le calcul du module et un exemple officiel, ou entre deux calculs
  indépendants d'un cas construit, est un bug bloquant jusqu'à son explication dans `docs/decisions.md` ; un écart constaté par Broly entre le module et son propre avis, **hors dépôt**, devient
  un cas construit fictif équivalent (jamais une copie), puis suit la même règle.* Un golden construit est remplacé dès qu'un exemple officiel existe.
- **SPEC amendée** le 2026-12-02 (§ 2 « Modules », § 6, § 9, § 10) ; CLAUDE.md (« Principes ») et consignes de verificateur-fiscal et de validateur complétés d'un renvoi à cette règle.

## D48 — Écran du module Taxe foncière, section « taxeFonciere » (contenu 3) et mode vérification de l'avis (jalon J26) — 2026-12-02
**Statut** : **adoptée le 2026-12-02 par l'orchestrateur, sur consigne de Broly** (J26 : découpage de D47, arbitrage 7). Amende SPEC § 2 (« Modules »), § 6, § 7 et § 10 ; ne modifie ni D40, ni D43, ni D45, ni D47.
**Aucune règle fiscale nouvelle**, aucun paramètre ni golden modifié (fichiers `Millesimes/**` et `Golden/**` intacts) ; version **0.26.0**. Une seule retouche de Core : l'alignement des `default` (voir ci-dessous).
- **Module disponible** : `ModuleTaxeFonciere` passe « disponible » (`Etat`, `EstAVenir` faux, `EtatAffiche` « Disponible », `Mention` vide) ; en-tête « Taxe foncière 2026 » (année des revenus + 1). L'état « à venir » ne vaut plus pour aucun
  module : la vue commune `VueAVenir` (xaml, code-behind, `DataTemplate`) et le texte « état » de la barre latérale, devenus morts, sont supprimés ; `IModule.EstAVenir`, `EtatModule.AVenir` et `Mention` restent dans le contrat (D40, sans usage actuel).
  Le module est sa propre vue (ViewModel) ; une seule instance pendant toute la session : la bascule entre modules ne perd rien (testé comme pour LMNP).
- **Saisie** (libellés génériques : aucune source admise ne décrit les libellés de l'avis, cadrage § 6 ; textes saisis gardés tels quels ; montants `decimal` ; fr-FR construit explicitement, jamais la culture courante) :
  - **Revenu net cadastral** (art. 1388), obligatoire, euros entiers → `RevenuNet1388` (c'est aussi la base de la TEOM dans Core).
  - **Lignes par collectivité** : commune (obligatoire) et intercommunalité (EPCI) visibles ; syndicat, TSE, GEMAPI et taxe additionnelle d'Île-de-France dans la zone repliable « Cas particuliers ». Chaque ligne : base nette (euros entiers), taux (%, tel que
    sur l'avis, virgule décimale, au plus quatre décimales, de 0 à 100), cotisation lue (facultative). Une ligne autre que la commune est **« utilisée » dès qu'un de ses champs est rempli** ; ses base et taux deviennent alors obligatoires (message « Champ obligatoire. »
    sur le champ). **Aucune valeur par défaut** : une base vide n'est jamais remplacée par le revenu net.
  - **TEOM** (zone repliable) : taux (%), base lue (facultative, `BaseAvis`), part incitative (euros entiers), case « cinq premières années de la part incitative », cotisation lue. Utilisée dès qu'un champ est rempli ou la case cochée ; le taux devient alors obligatoire.
  - **Valeurs lues sur l'avis** : frais par catégorie (commune, EPCI et GEMAPI ; syndicats et taxe d'Île-de-France ; TSE ; TEOM), total, montant à payer : tous facultatifs.
  - **Un écran vide n'affiche aucune erreur** : « Champ obligatoire. » n'est signalé qu'une fois la saisie commencée (module non vide) ; module vide : « Saisie incomplète : renseigner… », sans erreur de champ.
  - **Zones repliables** (D45) : « Cas particuliers » et « TEOM », repliées par défaut, dépliées d'elles-mêmes dès qu'une valeur y est saisie ou chargée, repliables par l'utilisateur (en-tête « Cas particuliers (1 renseigné) ») ; réglage d'affichage, jamais enregistré.
- **Zone « J'ai la valeur locative cadastrale »** (repliée, facultative) : champ valeur locative ; **base proposée = valeur locative × (1 − abattement de l'art. 1388)**, l'abattement étant lu dans le paramètre `tauxAbattementArt1388` du millésime (jamais 50 écrit en dur ; 0,5 donne
  valeur locative × 0,5), **arrondie à l'euro le plus proche, 0,50 compté pour 1** (CGI art. 1657, 1, al. 1 : bases arrondies à l'euro le plus proche, 0,50 compté pour 1 selon l'al. 2 ; BOI-IF-TFB-30-20121210 § 1 ; **cas non sourcé V137**, ouvert dans `a-verifier-simulateur.md` : lecture alternative, troncature (7 001 → 3 500) ; aide de saisie sans effet de calcul ; `Math.Round` avec `MidpointRounding.AwayFromZero` dans Presentation, car `Montants.Euro` de Core est interne à Core : même arrondi, répété et testé sur 7001 → 3501). Le bouton
  « Utiliser cette base » remplit **seulement** le champ « Revenu net cadastral ». Le champ n'est **pas enregistré** dans le fichier, n'est pas compté dans « module vide », ne signale aucune modification. Valeur négative ou non numérique : message sur le champ, aucune base proposée.
  Lecture retenue : le paramètre est « abattement de 50 % » (art. 1388 : « sous déduction de 50 % »), donc base = valeur locative − abattement ; le brief de J26 écrivait « valeur locative × tauxAbattementArt1388 », identique à 50 % (écart de rédaction, aucun effet tant que le paramètre vaut 0,5).
- **Mode vérification** : recalcul à chaque modification par `CalculTaxeFonciere` (aucune règle dans Presentation) ; tableau ligne par ligne (lignes de `ResultatTaxeFonciere.Lignes` : libellé générique, recalcul, valeur lue, écart = recalcul − avis, tolérance 0 €), total, montant à payer ;
  « Montant inférieur à 12 € : non mis en recouvrement » (lecture V133) ; **écart non nul : un message neutre par ligne, « Écart de 1 € sur la ligne Commune » (valeur absolue, fr-FR)**, et rappel de V132 (« le niveau d'arrondi des frais n'est pas sourcé (V132) : selon l'autre lecture, le total serait de … »,
  à titre d'information). **Aucun verbe de conseil, aucune invitation à réclamer** (test : « réclam », « contest », « conseill », « devez », « recommand »). Trace consultable (libellé, base, taux, montant, référence, code). Mentions : « ImpotSource simule, il ne conseille pas » et
  « Propriétés non bâties et taxe d'habitation sur les résidences secondaires : non prises en compte » ; la mention légale du § 1 reste dans l'en-tête commun.
  Si toutes les saisies sont valides champ par champ mais que Core refuse (`ArgumentException`, par exemple base supérieure au revenu net), **le message de Core est repris tel quel au niveau du module** (« Calcul refusé : … »), sans exception ni résultat périmé.
- **Alignement des `default` de Core** (point 1 non bloquant du reviewer de J25) : les deux `switch` sur `CollectiviteTaxeFonciere` (`CodeCotisation`, `Nom`) lèvent `ArgumentException("Collectivité inconnue.")` (plus d'`ArgumentOutOfRangeException` au message du framework) ; test avec `(CollectiviteTaxeFonciere)99`.
- **Aide** : texte par champ centralisé dans `AideChampsTaxeFonciere` (Presentation ; aucun texte d'aide en dur dans le XAML ; test : aucune aide vide, aucune aide orpheline) ; bouton « ? » (un `Button` avec `Click`) qui ouvre une **fenêtre d'aide non modale** du module, à instance unique, affichant l'aide générale
  et l'aide de chaque champ, le champ cliqué étant sélectionné (`EntreeAideSelectionnee`, état testable sans WPF) ; infobulle et texte d'aide pour le lecteur d'écran ; « (facultatif) » à la fin du libellé des champs facultatifs ; légende « * obligatoire ». L'aide dit où trouver chaque valeur **en termes génériques**
  (sans reproduire les intitulés de l'avis) et ne cite que des règles déjà couvertes (art. 1388, 1522, 1641, 1657 ; V132, V133) ; elle dit qu'un fichier contenant une saisie de taxe foncière (contenu 3) ne s'ouvre pas avec ImpotSource 0.25.0 ou antérieur.
  `OuvertureAide` et `IFenetreAide` sont **déplacés** de `Modules.Lmnp` vers `Modules` (déplacement neutre : le module Taxe foncière ne peut dépendre du module LMNP ; aucun changement de comportement, tests LMNP inchangés).
- **Aucun bouton sans action** : test d'architecture sur `VueModuleTaxeFonciere.xaml` et `FenetreAideTaxeFonciere.xaml` (un `Button` sans `Click` ni `Command`, un `ToggleButton` sans `Click`, `Command` ni liaison `IsChecked` échoue ; un `IsCancel` sans `Click` compte comme fautif dans une fenêtre non modale). Le bouton « Fermer » de la fenêtre d'aide a un `Click` qui appelle `Close()`.
- **Fichier du foyer** (chiffrement D28 inchangé) : section `"taxeFonciere"` : **saisie seulement** (textes tels que saisis, état de la case ; jamais un résultat, jamais la valeur locative ; seuls les champs non vides sont écrits), forme validée comme `"locationMeublee"`.
  **Écriture** : section « taxeFonciere » non vide → **contenu 3** (avec « locationMeublee » si elle n'est pas vide) ; sinon « locationMeublee » non vide → contenu 2 ; sinon contenu 1 ; **contenus 1 et 2 octet pour octet identiques à 0.25.0** (test contre des constantes capturées avant la modification).
  **Lecture** : contenus 1, 2 et 3 ; contenu 1 sans section ; contenu 2 avec au moins une section, « taxeFonciere » refusée ; contenu 3 avec « taxeFonciere » obligatoire et « locationMeublee » facultative ; toute autre version, toute section inconnue, répétée ou de forme invalide refusée (« contenu invalide »), rien n'est modifié (ni IR, ni LMNP, ni taxe foncière).
  Un texte de champ invalide est rechargé tel quel et signalé sur le champ. Ouvrir un fichier de contenu 1 ou 2, ou importer une déclaration, **vide** le module Taxe foncière. **Un fichier de contenu 3 n'est pas lisible par 0.25.0 et les versions antérieures** (message de refus de 0.25.0 : « version de contenu 3 non prise en charge… », code inchangé).
  Tests existants adaptés : les cas « contenu 3 refusé » deviennent « contenu 4 refusé » (le contenu 3 est désormais valide).
- **Golden à travers l'écran** : les avis fictifs A1 (conforme) et A2 (écart de 1 € sur la commune) du jalon J25 sont saisis champ par champ dans le ViewModel (textes fr-FR) ; recalcul, avis, écart de chaque ligne, total, montant à payer, écart global et conformité identiques au golden, sans tolérance ; fichiers lus par lien du csproj (aucune duplication).
- **Version** : `0.26.0`.
- **Retouches après revue (2026-12-02, avant commit)** : le rappel de V132 n'est affiché que s'il y a un écart **et** que l'autre lecture donne un total différent ; les textes d'aide qui citent un taux de frais (3 %, 8 %, 9 %) ou le seuil de 12 € sont produits à partir des paramètres du millésime (mis en forme par `Formats`) ;
  l'aide des bases ne mentionne plus d'abattements non couverts (art. 1388 bis et suivants) ; charger un fichier (ou `null`) vide aussi la valeur locative et la base proposée et referme la zone ; chaque demande d'aide (`AideDemandee`) ramène l'élément à l'écran, même déjà sélectionné.

## D49 — Module Taxe foncière : dispositifs personnels (art. 1390, 1391, maintien, 1391 B) et reprise du RFR et des parts depuis le module IR (jalon J27) — 2026-12-03
**Statut** : **adoptée le 2026-12-03 par l'orchestrateur, sur consigne de Broly** (J27 : dernier jalon de D47, arbitrages 1 b (b), 2 (a), 3 (a), 4 (a), 6 (a), 8 (a)). Amende SPEC § 2, § 6, § 7 et § 10 (ajouts datés J27) ; ne modifie ni D40, ni D47, ni D48.
Sources : `docs/fiscal/taxe-fonciere-cadrage.md`, § 11 (lecture du verificateur-fiscal du 2026-12-03). Paramètres existants et golden existants (`tf-*`) inchangés ; version **0.27.0**.
- **Date d'appréciation** : 1er janvier 2026 (BOI-IF-TFB-10-30-20160706 § 10), paramètre du millésime (jamais `DateTime.Now`).
- **Dispositifs codés** (Core, calcul pur ; paramètres dans Regles, fichier propre au millésime 2025, sans toucher `taxe-fonciere.json`) :
  1. **Art. 1390 I** : titulaire de l'ASPA ou de l'ASI, logement = habitation principale : exonération ; **aucune condition de revenu ni d'âge**.
  2. **Extension AAH** (BOI-IF-TFB-10-55-10-20230627 § 10 et 40, **seul fondement** : aucune base légale trouvée sur Légifrance, cadrage § 11.2) : titulaire de l'AAH, habitation principale, RFR ≤ seuil de l'art. 1417 I : exonération. Réserve dite dans la trace et l'aide.
  3. **Art. 1391 I** : plus de 75 ans au 1er janvier 2026, immeuble habité par la personne (habitation principale ou autre logement qu'elle habite), RFR ≤ seuil 1417 I : exonération.
  4. **Maintien (1390 II, 1391 II)** : personne qui n'a plus l'exonération du I (de 1390, AAH comprise, ou de 1391) et remplit encore la condition d'habitation du dispositif d'origine ; année du maintien = 2026 − dernière année d'exonération au titre du I :
     années 1 et 2 : exonération ; année 3 : abattement de 2/3 ; année 4 : abattement de 1/3 ; au-delà : rien. Saisie : dispositif d'origine et dernière année d'exonération. Le maintien s'efface si une exonération du I s'applique (§ 50). Sans effet si la perte
     résulte d'une régularisation (aide seulement).
  5. **Art. 1391 B** : plus de 65 ans et 75 ans au plus au 1er janvier 2026, habitation principale, RFR ≤ seuil 1417 I, pas d'exonération au titre de 1391 : dégrèvement de **100 €**, limité à la cotisation restante (portée ci-dessous) ; un seul par logement.
     Après un abattement de maintien : appliqué sur la cotisation restante, avec la mention neutre « dans ce cas, ce dégrèvement n'est pas accordé d'office (BOI-IF-TFB-10-55-30 § 70) : l'avis peut ne pas le comporter ». Trace : « en pratique, la condition de revenu est appréciée
     d'abord d'après les revenus 2024, puis régularisée d'après les revenus 2025 (BOI-IF-TFB-10-55-40 § 90) ».
- **Âge** : saisi par **date de naissance** (jj/mm/aaaa). Lecture retenue de **V138** (âge exact au 2026-01-01) : 1391 si né au plus tard le 1950-12-31 ; 1391 B si né du 1951-01-01 au 1960-12-31 (75 ans exactement : 1391 B, pas 1391).
- **Seuil 1417 I** (métropole) : 12 793 € pour la première part + 3 416 € par demi-part supplémentaire + 1 708 € par quart (art. 1417 III), soit 12 793 + 6 832 × (parts − 1) ; **limite incluse** (« n'excède pas »). RFR = revenu fiscal de référence des **revenus 2025** ;
  parts = celles de l'IR sur les revenus 2025. Parts saisies : multiple de 0,25, au moins 1. RFR ou parts non saisis : tout dispositif soumis à condition de revenu est « non appliqué : revenu fiscal de référence non saisi » (ASPA et ASI s'appliquent sans eux).
  Seuils d'outre-mer et 1417 I bis **non codés** (aide : « seuils de la métropole ; outre-mer et anciens bénéficiaires de 2014 non pris en compte »).
- **Portée** (BOI-IF-TFB-10-55 § 10 et 20) : cotisations des six collectivités (commune, EPCI, syndicat, TSE, GEMAPI, taxe additionnelle d'Île-de-France) et frais de l'art. 1641 afférents ; **jamais la TEOM ni ses frais**.
- **Bases saisies** : bases de l'avis **avant tout dispositif personnel** (dit dans l'aide). L'abattement du maintien s'applique aux bases des six lignes (jamais à la base de la TEOM) : base retenue = arrondi à l'euro de base × (1 − quote-part × fraction) (**V143**, avec la quote-part) ;
  les cotisations et les frais des lignes du contrôle sont calculés sur la base retenue.
- **Quote-part** (D47, 6 a ; BOI-IF-TFB-10-55-10 § 130, BOI-IF-TFB-10-55-30 § 30) : champ facultatif « quote-part de la personne (%) », vide = 100 %, de 0 exclu à 100 inclus ; s'applique à l'exonération et au maintien : cotisation de chaque ligne exonérée = arrondi(cotisation × (1 − quote-part)),
  frais recalculés (**V141**) ; **ne s'applique pas** au 1391 B : 100 € entiers, un par logement (**V142**).
- **Imputation** : maintien (base) → exonération → 1391 B sur la cotisation restante, frais compris (**V139**) → total → seuil de 12 € apprécié **après** dispositifs (**V140**) → montant à payer.
- **Résultat** : lignes du contrôle inchangées sans dispositif (golden A1, A2 et `tf-*` identiques) ; quand un dispositif s'applique, lignes ajoutées « Exonération (art. …) » et « Dégrèvement (art. 1391 B) » (montants négatifs, sans valeur d'avis), cotisation avant et après dispositifs,
  dispositif appliqué ou **motif de non-application avec la valeur en cause** (« revenu fiscal de référence de 13 000 € supérieur au seuil de 12 793 € pour 1 part ») ; trace avec article. Libellés : « conditions remplies d'après la saisie » / « conditions non remplies d'après la saisie ».
- **Art. 1391 B ter** : non calculé. Mention neutre « un plafonnement en fonction du revenu peut s'appliquer ; il n'est pas calculé » quand RFR et parts sont saisis, que le RFR n'excède pas le seuil de l'art. 1417 II (30 083 + 7 029 pour la première demi-part + 5 533 par demi-part suivante ;
  quarts : 3 515 pour le premier, 2 767 pour les suivants) et qu'il reste une cotisation hors TEOM. Ordre d'un quart combiné à des demi-parts non sourcé : **V144** (lecture retenue : demi-parts d'abord, le seuil le plus élevé).
- **Saisie « Ma situation »** (zone repliable du module, facultative ; module vide si elle est vide) : date de naissance ; case « titulaire de l'ASPA ou de l'ASI » ; case « titulaire de l'AAH » ; occupation (habitation principale / autre logement habité par la personne / non habité) ;
  maintien : dispositif d'origine (aucun / art. 1390 / art. 1391) et dernière année d'exonération ; quote-part ; RFR des revenus 2025 ; nombre de parts. **Aucun champ de cohabitation** : condition supprimée par la LF 2023 art. 102 (dit dans l'aide). La personne décrite est celle au nom
  de laquelle le bien est imposé, ou dont c'est le bien propre ou un bien commun (BOFiP § 10 et § 50 ; aide).
- **Reprise depuis l'IR** : bouton « Reprendre de l'impôt sur le revenu » ; au clic seulement, copie dans les champs RFR et parts le revenu fiscal de référence et le nombre de parts **calculés** par le module IR (remplacement des valeurs saisies, mention « repris du module Impôt sur le revenu »
  jusqu'à la modification suivante) ; jamais de copie continue. Contrat neutre dans `ImpotSource.Presentation.Modules` (valeurs reprises, nulles si l'IR n'a pas de résultat), fourni par la coquille ; le module Taxe foncière ne connaît ni `MainViewModel` ni `Modules.Ir` (test d'architecture).
  Module IR sans résultat : bouton inactif, infobulle « Aucun résultat dans le module Impôt sur le revenu : rien à reprendre. ».
- **Fichier du foyer** : objet facultatif `"situation"` dans la section `"taxeFonciere"` (textes tels que saisis, seuls les champs non vides) ; **contenu 3 inchangé** ; un fichier de 0.26.0 se relit tel quel (« situation » absente = vide) ; contenus 1 et 2, et contenu 3 sans « situation »,
  octet pour octet comme en 0.26.0. Un fichier de 0.27.0 portant « situation » **n'est pas lisible par 0.26.0** (propriété inconnue refusée) : dit dans l'aide.
- **Aucun verbe de conseil, aucune invitation à réclamer** (test existant étendu aux nouveaux textes) ; mention légale inchangée.
- **Hors périmètre** : 1391 B ter calculé, dégrèvements sur demande (art. 1389), plusieurs avis, import PDF, projection, TFPNB.

## D50 — Cadrage de la surcouche utilisateur : parcours par questions au-dessus de la vue experte (jalon J28) — 2026-12-03
**Statut** : **proposée, en attente de Broly**, **adoptée le 2026-12-03 (voir l'ajout daté en fin de décision)** ; sauf la décision de principe sur l'import PDF ci-dessous, prise par Broly le 2026-12-03 et seulement consignée ici. Aucune option retenue.
Note de cadrage : `docs/cadrage-parcours-questions.md` (jalon J28 ; aucun code). Ne modifie ni SPEC, ni D27, ni D40, ni D45, ni D48 : les amendements (SPEC § 5 au moins) suivront les arbitrages et
une décision d'adoption.
- **Objet** : instruire le retour de Broly du 2026-12-03 (« l'outil reste pour un spécialiste des impôts. Les termes techniques sont difficilement compréhensibles. ») et l'orientation qu'il a
  validée : une surcouche qui pose des questions de la vie courante et remplit elle-même les cases ; la vue experte (écran actuel) conservée telle quelle et toujours accessible ; ne montrer que
  ce qui concerne l'utilisateur.
- **Principe proposé** (note, § 2 à § 5) : question → réponse → case(s) de la vue experte → même moteur ; la surcouche **ne calcule rien** (aucune dépendance vers Core, Regles ni Optimiseur,
  contrôlée par test d'architecture) ; **moteur, golden et paramètres inchangés** ; conditions d'affichage portées par les réponses, jamais par un seuil fiscal ; options posées comme des faits,
  sans recommandation ; une seule saisie partagée par les deux vues ; saisie experte non exprimable affichée en lecture seule, jamais effacée ; tests aller, retour et couverture sur les golden
  existants ; correspondances sourcées, cas de lecture inscrits en V145 et suivants au moment où ils seront codés.
- **Pistes évaluées** : vocabulaire à deux niveaux et glossaire testé (§ 6) ; résultat expliqué en phrases, tiré du résultat et de la trace, sans conseil (§ 7) ; foyers types fictifs (§ 10).
- **Découpage proposé** (§ 8) : J29 socle et IR partie 1 ; J30 IR partie 2 et résultat en phrases ; J31 Taxe foncière ; J32 Location meublée ; J33 foyers types et glossaire (environ 6,5 jours).
- **À trancher par Broly** : arbitrages 1 à 9 du § 10 de la note (premier module, forme, vue par défaut, vocabulaire et glossaire, résultat en phrases, foyers types, enregistrement des réponses,
  étendue du parcours IR, ordre des jalons).
- **Décision de principe (Broly, 2026-12-03) : import PDF des avis et des bilans** (cadrage ultérieur ; sa place avant ou après la surcouche reste ouverte : arbitrage 9 de la note) : **pas d'API d'intelligence artificielle ni de service en ligne**
  (100 % local, confidentialité ; SPEC § 7) ; extraction locale du texte du PDF par **libellés repères**, puis **écran de relecture** sans application automatique ; **OCR local** sous licence
  compatible pour les documents scannés, plus tard, par une décision propre. Rappel : l'import de J13 lit la couche texte du PDF (PdfPig) et refuse un PDF scanné (« PDF sans texte »).
- **Ajout du 2026-12-03 (J29) — D50 adoptée** : Broly a retenu le 2026-12-03 (« Ok reco ») toutes les recommandations du § 10 de la note ; le statut ci-dessus (« proposée ») est remplacé par **adoptée**.
  Choix : **1 (a)** impôt sur le revenu d'abord ; **2 (b)** page unique qui se déroule, panneau de résultat existant à droite ; **3 (a)** parcours par questions à l'ouverture du module IR, bouton « Vue experte »
  toujours visible et retour « Parcours par questions » depuis la vue experte ; **4 (a)** vocabulaire à deux niveaux et glossaire dans le parcours seulement, vue experte inchangée ; **5 (a)** résultat en phrases
  dès J30 ; **6 (a)** foyers types fictifs ouverts d'un clic, tirés des golden (J33) ; **7 (a)** rien de nouveau dans le fichier du foyer, les réponses se déduisent des cases ; **8 (a)** parcours IR = liste du
  § 3.1 de la note ; **9 (a)** J29 à J33 à la suite, avant l'import PDF.
  - **Amendements** : **D40** (au démarrage, le module actif reste l'IR, désormais ouvert sur le parcours par questions ; aucune vue mémorisée d'une session à l'autre ; la bascule entre les deux vues est
    sans perte, comme entre modules) ; **D45** (l'aide par champ, infobulle et bouton « ? », vaut aussi pour chaque question du parcours) ; **SPEC § 2, § 5 et § 7** (ajouts datés J29). D27 (aucune règle
    fiscale dans Presentation) et D28 (format du fichier) sont inchangés.
  - **Règles de J29 (socle)** : le parcours est une couche de Presentation (`ImpotSource.Presentation.Parcours` pour le socle et le glossaire, `ImpotSource.Presentation.Modules.Ir.Parcours` pour l'IR) qui
    lit et écrit les champs du `FormulaireSaisie` de la vue experte ; il n'appelle ni le moteur ni l'optimiseur, ne référence ni Regles ni Optimiseur, et ne porte aucune constante fiscale (seuil, taux,
    âge, année) : l'année des revenus et le taux de la déduction forfaitaire affichés dans les libellés lui sont fournis depuis les paramètres du millésime ; contrôlé par tests d'architecture et de
    sources. Une question ne s'affiche que selon une réponse précédente (condition déclarative), ou parce qu'une de ses cases est déjà remplie ; jamais selon un seuil fiscal ni un âge. Une option
    fiscale est demandée comme un fait (« Avez-vous choisi… ? »), sans recommandation. Une réponse « oui » sans montant encore saisi est un état de la session, jamais enregistré ; à la réouverture,
    l'état des questions est déduit des cases. Répondre « non » à une question dont des cases sont remplies demande une confirmation (ancienne → nouvelle valeur) ; refusée, rien ne change.
    Les saisies expertes que le parcours ne sait pas exprimer sont affichées en lecture seule (« Renseigné dans la vue experte : case 2OP »), jamais effacées ni réinterprétées.
  - **Périmètre de J29** : famille (F1 à F5), salaires et frais réels (R1, R2), pensions et retraites (R3), prélèvement à la source (P1 : retenue à la source ; P2 : acomptes, zone repliée, avancée de
    J30 à J29 par la consigne de Broly « taux et acomptes ») ; le taux de prélèvement à la source n'est pas une question : c'est une ligne du résultat, affichée par le panneau existant ; liste nommée des
    cases non couvertes avec renvoi vers la vue experte ; glossaire des seuls termes affichés par J29 (terme, explication simple, source : CGI, BOFiP ou brochure pratique IR). Version **0.28.0**.
- **Ajout du 2026-12-03 (J31, passe A) — parcours « Taxe foncière »** : le parcours par questions du module Taxe foncière (`ImpotSource.Presentation.Modules.TaxeFonciere.Parcours`) applique D50 sans la modifier : il lit et écrit les champs du module (une seule saisie partagée avec la vue experte), ne calcule rien, ne porte aucune constante fiscale (l'année des revenus, l'année de la taxe et la date d'appréciation lui viennent du module, donc des paramètres du millésime), n'ajoute rien au fichier du foyer (contenu 3 inchangé, octets identiques à ceux de la vue experte). Précisions retenues, textes du rapport du verificateur-fiscal du 2026-12-03 :
  - **S1 demande la date de naissance complète** (jj/mm/aaaa), non l'année : le champ du module est une date et le motif du moteur cite l'âge exact (V138) ; jamais l'âge, jamais un jour ou un mois inventé.
  - **Occupation et indivision ajoutées** depuis le cadrage (§ 3.3 : S3 de la note devient S4 « Habitez-vous ce logement ? » ; S4 devient S5 et S5a « quote-part » ; cas V149) ; S2 (minimum vieillesse ou allocation supplémentaire d'invalidité) et S3 (allocation aux adultes handicapés) sont deux questions.
  - **Ordre** : les autres lignes de l'avis (T6 à T10 : syndicat, taxe spéciale d'équipement, taxe pour les milieux aquatiques et les inondations, taxe de la région Île-de-France) précèdent les frais et totaux (T11), parce que T11b à T11d dépendent des réponses T5, T7, T8 et T10 ; elles sont dans le parcours (le cadrage les renvoyait à la vue experte).
  - **Ce qui reste en vue experte** (renvoi de fin de parcours, lecture seule si rempli, jamais effacé par une question) : maintien d'une exonération perdue (S6), base de la taxe d'enlèvement des ordures ménagères lue sur l'avis, part incitative, cinq premières années de cette part, valeur locative cadastrale (zone d'aide à la saisie, jamais enregistrée). Une porte « non » (T5) efface après confirmation les cases de sa taxe, y compris celles qu'elle ne demande pas ; T1 est un état déduit et n'efface jamais rien.
  - **Aucune condition sur un âge, un seuil ou un montant** (testé) ; les aides du module qui citent âges, seuils ou taux ne sont pas reprises ; aucun « avis d'impôt sur le revenu » : « le revenu fiscal de référence figure sur votre avis d'impôt sur le revenu » n'est pas sourcé et n'est pas écrit.
  - **Glossaire** : vingt-quatre entrées du rapport (§ D) ; « Revenu fiscal de référence », « Nombre de parts » et « Seuil de mise en recouvrement » (amendée : l'ancien mot simple contenait « réclam ») sont **une seule définition pour les deux parcours** (`GlossaireCommun`) ; le glossaire de l'IR passe de 49 à 50 entrées ; « Abattement » reste défini pour l'IR seulement.
  - **Exceptions du test des sources du parcours** (aucun littéral numérique, « % » ni « € » dans les textes) : l'unité « en % » des questions de taux et de quote-part, l'exemple « 2,5 » de l'aide du nombre de parts, et les bornes « 0 » et « 100 » de la quote-part, textes mot pour mot du rapport ; des définitions d'un pourcentage, pas des constantes fiscales du millésime.
- **Ajout du 2026-12-03 (J31, passe B) — formule d'effacement de T5 corrigée** (retouche du verificateur-fiscal sur la passe A) : la formule « ce qui est saisi dans la vue experte sur une case que le parcours ne demande pas n'est jamais effacé » est inexacte pour la taxe des ordures ménagères. La formule retenue est : « **jamais effacé par une question, sauf par la réponse « non » à T5, qui efface après confirmation toutes les cases de la taxe d'enlèvement des ordures ménagères** » (taux, cotisation, base lue sur l'avis, part incitative, cinq premières années), afin que l'état reste cohérent (taux obligatoire dès qu'une case de la taxe est remplie). La confirmation liste chaque case effacée avec son ancienne et sa nouvelle valeur ; les cases y sont désignées par le nom simple de leur ligne, sans code de case ni sigle (aucun code de la déclaration n'existe pour la taxe foncière). Le maintien d'une exonération n'est effacé par aucune question.
- **Ajout du 2026-12-03 (J32, passe A) — parcours « Location meublée »** : le parcours par questions du module Location meublée (`ImpotSource.Presentation.Modules.Lmnp.Parcours`, résultat en phrases dans `Modules.Lmnp.Phrases`) applique D50 sans la modifier ; textes du rapport du verificateur-fiscal du 2026-12-03 et de son erratum (qui prévaut), mot pour mot. Précisions retenues :
  - **Le micro et le réel déjà calculé s'écrivent dans les cases de l'impôt sur le revenu** (5xI, 5xG, 5xH, 5xJ, 5xK, 5xL ; 5xA, 5xM, 5xY, 5WE, 5XE, 5YE ; déficits 5GA à 5GJ quand le module n'a aucun logement) **au travers d'une interface neutre** : le module reçoit de la coquille la saisie de l'IR sous la forme de `ISaisieParcours` (le socle, déjà implémenté par le formulaire) ; il ne connaît ni le module IR, ni son ViewModel. Le couple (condition de la question du conjoint, car le moteur ignore la colonne O hors couple) est lu par `ISaisieParcours.EstCouple` ; le résultat de l'IR pour les phrases passe par un contrat neutre `ResultatIrPourLmnp` (résultat détaillé, refus et messages). Aucun module ne dépend d'un autre (règle D40, testée pour le nouvel espace).
  - **Régime exclusif par personne** (arbitrage de l'orchestrateur, rapport § E, point 7) : aucun, régime simplifié, réel calculé par ImpotSource, réel déjà calculé ; « réel » et « réel déjà calculé » s'excluent d'une personne à l'autre (la reprise du module écrit les douze cases du réel des trois colonnes et en effacerait une saisie directe) ; une colonne qui mêle régime simplifié et réel est en lecture seule, jamais effacée. Conséquence : **L07 et L13 (golden J15) ne sont pas exprimables** par les questions (colonnes mixtes), **L15** non plus (5EY refusé par le moteur, D42 R6) : vue experte. Les cases du réel d'une personne qui a des logements sont la sortie de la reprise du module : le parcours les voit comme vides et ne les montre pas.
  - **Bouton de reprise depuis le module Taxe foncière : retiré** (arbitrage de l'orchestrateur, rapport § E, point 2 ; écart avec la demande de Broly à lui signaler). Le module Taxe foncière du millésime des revenus N recalcule la taxe de l'année N+1 alors que l'exercice N déduit l'impôt mis en recouvrement en N (CGI art. 39, 1, 4° ; BOI-BIC-CHG-40-30-20181003 § 40) ; il ne sait pas à quel logement correspond l'avis ; le traitement de la taxe d'enlèvement des ordures ménagères relève d'une lecture (V151). Seule la question C2 (montant de l'avis de ce logement) reste, avec son aide qui le dit.
  - **Sélecteur de logement** : les questions de loyers, de charges, d'achats, de vente et d'amortissements différés portent sur le logement affiché ; ajouter un logement l'affiche, le met au nom de la première personne au réel ; le supprimer demande une confirmation (texte du rapport ; sans dialogue la suppression est refusée). Les états « oui sans case » des portes d'un logement ne suivent pas le logement affiché (jamais enregistrés).
  - **Rien de nouveau dans le fichier** : les états (régime, bilan, cas particuliers) se déduisent des champs ; la date de mise en service d'origine (I9, I23) est recopiée dans le terrain, la construction et le premier agencement, sans inventer de date, et la question passe en lecture seule si leurs dates diffèrent ; les immobilisations au-delà de la première de chaque nature (et de la seconde d'agencements, « travaux »), les dates de sortie, la valeur de l'occupation privée, le logement non loué de l'année, la comptabilité super simplifiée sont en lecture seule. Contenus 1 à 3 inchangés.
  - **Aucune condition sur un âge, un seuil ou un montant** (testé : le même ensemble de questions est visible quel que soit le montant saisi) ; aucune constante fiscale dans les sources du parcours (années injectées). Exceptions nommées du test des sources : « déclarant 1 », « déclarant 2 » et les noms de titulaires du module (« Declarant1 », « Declarant2 »), identifiants et non constantes fiscales.
  - **Glossaire** : trente-cinq entrées propres du rapport (§ D, erratum appliqué) ; « Location meublée », « Impôt sur le revenu net » et « Prélèvements sociaux » deviennent des entrées communes (`GlossaireCommun`, une seule définition), « Prélèvements sociaux » amendé (revenus de location meublée non professionnelle ; source complétée) : le glossaire de l'IR reste à 50 entrées ; « Abattement » reste défini pour l'IR seulement.
  - **Ordre** : les questions du bilan (I20 à I25) précèdent I7 à I13 pour que les conditions ne référencent que des questions précédentes ; la porte des cotisations sociales de A2 est scindée en A2x (régime simplifié) et A2xc (réel déjà calculé), même texte.

- **Ajout du 2026-12-03 (J33) — foyers types** : choix 6 (a) du § 10 de la note de cadrage, mis en œuvre sans modifier D50. Cinq foyers types fictifs s'ouvrent d'un clic (`ImpotSource.Presentation.Exemples`), chacun tiré d'un golden fictif (`"FoyerFictif": true`) ; choix de l'orchestrateur sur rapport du verificateur-fiscal du 2026-12-03, titres et phrases recopiés mot pour mot : (1) « Couple salarié, deux enfants », `simulateur-j8-T02`, module Impôt sur le revenu ; (2) « Propriétaire de plus de 75 ans », `tfp-S1391-12792-1391-1-part-rfr-12792-seuil-12-793`, module Taxe foncière ; (3) « Studio meublé, première année », `lmnp-guide-G1`, module Location meublée ; (4) « Salarié, location meublée au micro », `simulateur-j15-L01`, module Location meublée ; (5) « Couple, emploi à domicile et dons », `simulateur-j8-T04`, module Impôt sur le revenu. Règles :
  - **Aucun changement du format du fichier** : le contenu d'un exemple est un contenu de fichier du foyer en clair (contenus 1, 2 et 3 inchangés), embarqué en ressource et relu par le chemin de lecture d'un fichier (`ContenuFoyer.LireContenu` puis chargement) ; produit par le rejeu des cases du golden puis la sérialisation de `ContenuFoyer` (générateur dans les tests, jamais saisi à la main). Le résultat est calculé par le moteur comme pour tout foyer ; il est égal, sans tolérance, à celui du golden (testé).
  - **Ouverture** : si la saisie est modifiée, confirmation d'abandon d'abord (refus : rien ne change) ; chemin courant à nul, protection courante effacée et oubliée, indicateur `EstExemple` vrai, nom affiché « Exemple fictif : <titre> », « modifié » faux. La coquille active le module d'ouverture de l'exemple sur son parcours par questions. L'indicateur reste vrai jusqu'à l'ouverture d'un fichier ou un « Enregistrer sous » réussi (un bandeau permanent « Exemple fictif » l'affiche dans la fenêtre principale).
  - **Enregistrement** : « Enregistrer » d'un exemple passe par « Enregistrer sous » (nouveau nom demandé, nom proposé par défaut) ; jamais d'écriture sur le fichier ouvert avant l'exemple.
  - **Interface** : bouton « Ouvrir un exemple » en haut du parcours de l'impôt sur le revenu et entrée « Ouvrir un _exemple… » du menu Fichier ; la fenêtre présente le titre et la phrase de chaque exemple. Aucun texte en dur dans le XAML (constantes de Presentation). Le parcours ne calcule rien et ne porte aucune constante fiscale.
- **Ajout du 2026-12-03 (J33, étape 2) — glossaire complet** : sans modifier D50 (le parcours ne calcule rien, aucune constante fiscale, aucune nouvelle propriété du fichier, vue experte inchangée).
  - **Liste de référence en couples** : pour chaque parcours (IR, taxe foncière, location meublée), `GlossaireCouvertureTests` tient une liste de couples (forme cherchée, terme exact de l'entrée attendue) issue du rapport du verificateur-fiscal du 2026-12-03. Toute forme présente dans un texte affiché (questions, aides, choix, titres, renvois, phrases sur les golden exprimables, et, pour l'IR, titres et phrases des foyers types) exige l'entrée de ce terme dans le glossaire du parcours (« terme technique sans entrée : … (parcours) ») ; un second test exige que chaque forme apparaisse dans au moins un texte et que chaque collecte soit non vide. Formes retirées faute d'apparaître dans un texte affiché (hors glossaire) : IR « enfant à charge » (seul le pluriel apparaît), « déficit foncier » (seul le pluriel), « réduction d'impôt » (seul le pluriel) ; location meublée « déficits antérieurs », « cession », « assiette » (présentes dans le glossaire seulement). IR « régime réel des revenus fonciers » remplacée par la forme réellement affichée « (régime réel) » (question L1a).
  - **Entrées communes déplacées dans `GlossaireCommun`** (texte inchangé, un seul objet partagé) : « Pacte civil de solidarité (Pacs) » (IR, taxe foncière, location meublée), « Habitation principale » (taxe foncière, IR, location meublée), « Micro-BIC (régime des micro-entreprises) », « Régime réel (bénéfice réel) », « Déficit (location meublée non professionnelle) », « Loueur en meublé non professionnel (LMNP) » et « Revenus soumis aux cotisations sociales » (location meublée, IR), « Crédit d'impôt » (IR, location meublée). Entrées nouvelles communes : « Plus-value » (IR, location meublée) et « Bulletin officiel des finances publiques-Impôts (BOFiP) » (taxe foncière, location meublée).
  - **« Crédit d'impôt » élargi** : nouvelle explication (« Somme retirée de l'impôt dans les cas prévus par la loi, par exemple pour l'emploi à domicile, la garde des jeunes enfants ou l'impôt déjà prélevé par la banque sur les placements. Pour ces crédits, ce qui dépasse l'impôt est remboursé. »), source complétée de `BOI-IR-RICI-150-20-20260812 § 340`. **« Composant » corrigé** (location meublée) : explication et source du rapport du 2026-12-03 ; terme et mot simple inchangés.
  - **Effectifs** : glossaire de l'IR 68 entrées, de la taxe foncière 33, de la location meublée 47 (communes comprises). Texte affiché corrigé : question I4 de la location meublée, « le BOFiP » devient « la doctrine administrative (BOFiP) » (sigle seul interdit, § 6.1 règle 2).
  - **Recherche dans le glossaire** : `RechercheGlossaire` (Presentation.Parcours), un objet par parcours : texte saisi, entrées dont le terme, le mot simple ou l'explication contient le texte (casse ignorée, comparaison ordinale, espaces de début et de fin ignorés), texte vide : toutes les entrées, notification de la liste filtrée. Zone « Rechercher un mot » au-dessus de la liste dans les trois vues de parcours ; simple filtre local, aucun effet sur le foyer.
  - **Retouche (reviewer de l'étape 1)** : un import PDF réussi sur un exemple remet `EstExemple` à faux (le bandeau « aucune donnée réelle » serait inexact) ; un import annulé ou en échec le laisse vrai.
  - **Hors périmètre, à traiter séparément** : libellés du panneau « D'où vient ce montant ? » de la vue experte, dont « (PFU) » et « plafonnement » ; « ascendant » (aucune source admise ne le définit) ; l'aide de S5 « un bien commun… n'est pas une indivision », non vérifiée ; le libellé « Frais d'emprunt … (charges financières) » à confirmer ; I3 « droits d'enregistrement » / « droits de mutation » (deux formes pour le même frais).
  - **Points renvoyés à l'arbitrage de Broly (aucune exception créée)** : les tests de vocabulaire de l'IR refusent quatre textes des entrées demandées mot pour mot : le sigle « CESU » (entre guillemets, hors parenthèses) dans l'explication de « Avance immédiate du crédit d'impôt » ; « BIC » hors parenthèses dans le terme « Micro-BIC (régime des micro-entreprises) » (la liste « Sigles » du test du glossaire de l'IR examine le terme) ; « bénéfic » (mot de conseil) dans l'explication de « Revenus distribués » et dans le terme « Régime réel (bénéfice réel) ». **Arbitrage de l'orchestrateur (J33)** : « CESU » : explication reformulée (« … par le service d'avance immédiate du chèque emploi service universel (CESU). … »), pas d'exception ; « bénéfice(s) » (nom, terme du CGI art. 109) et le terme exact « Micro-BIC (régime des micro-entreprises) » : exceptions nommées du test de vocabulaire de l'IR, limitées à ces textes.
  - **Ajout du 2026-12-03 (J33, orchestrateur)** : la puce précédente est dépassée sur un point : « aucune exception créée » valait au moment du renvoi. L'orchestrateur a ensuite tranché : « CESU » est reformulé sans exception ; « bénéfices? » (nom seul, motif identique à celui du test de la location meublée) et le terme exact « Micro-BIC (régime des micro-entreprises) » sont deux exceptions nommées de `ParcoursIrVocabulaireTests`. Limite connue : la liste de référence de `GlossaireCouvertureTests` est écrite à la main (rapport du verificateur-fiscal du 2026-12-03) ; le test garantit l'entrée de chaque forme listée et la présence de chaque forme dans un texte affiché, il ne détecte pas un terme technique absent de la liste.
- **Ajout du 2026-12-03 (J34, étape 0) — V151 tranchée : taxe foncière déductible en location meublée au réel, montant total de l'avis** : choix de Broly du 2026-12-03 (« Ok reco »), mis en œuvre sans modifier D50 ni aucun paramètre.
  - **Choix** : en location meublée au régime réel, la taxe foncière déductible est le **montant total de l'avis**, taxe d'enlèvement des ordures ménagères (TEOM) et frais compris. Foyer fictif du golden `lmnp-guide-G4` (avis de 700 dont 100 de TEOM) : résultat **3 240** (lecture retenue) ; lecture alternative écartée (taxe foncière seule, 600) : 3 340.
  - **Motif** : l'exclusion de la TEOM (brochure pratique IR 2026, p. 350 ; BOI-RFPI-BASE-20-50-20200506 § 100) vise les revenus fonciers (location nue) au titre d'une condition de l'art. 31, I, 1°, c du CGI, absente de l'art. 39, 1, 4° (BIC) ; ni l'art. 39, 1, 4° ni BOI-BIC-CHG-40-30-20181003 § 1, 30 et 40 ne distinguent la TEOM ou les frais du montant de l'impôt ; BOI-ANNX-000121-20210526 cité avec eux. Brochure p. 350 citée d'après le rapport de J33, non relue ce jour.
  - **Variante refacturée au locataire** : la TEOM remboursée par le locataire est une recette (BOI-BIC-AMT-20-40-10-20-20170301 § 50 : le remboursement fait partie des loyers) et la charge reste le montant total de l'avis : loyers 7 300, charge 700, résultat **3 340** (traitement déjà instruit sous V151, repris tel quel).
  - **Texte affiché** : l'aide et la source de la question C2 du parcours Location meublée sont remplacées (texte de la question inchangé, aide de la vue experte inchangée) ; le module Taxe foncière d'ImpotSource ne porte pas sur l'avis de l'année des revenus (mention conservée). Aucun code de règle ni paramètre modifié ; le test V151 existant reste tel quel.
  - **Foyers types** : sixième foyer type fictif « Bilan du comptable seul » (golden `lmnp-guide-G4`), voir le CHANGELOG-FISCAL du 2026-12-03 (J34, étape 0).
  - Vérifié le 2026-12-03 par le verificateur-fiscal.

## D51 — Écart V147 avec le simulateur officiel : versements d'épargne retraite sans plafond saisi (jalon J30) — 2026-12-03
**Statut** : **explication de l'écart consignée ; choix de traitement en attente de Broly**. Aucune règle, aucun paramètre ni golden modifié en J30.
- **Constat** (J30, cas V147 de `docs/fiscal/a-verifier-simulateur.md`) : foyer fictif C, 0DA 1990, 1AJ 30 000, 6NS 2 000, **6PS vide**. Le simulateur officiel 2026 (POST `cgi-bin/calc-2026.cgi`,
  formulaire https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-12-03) **refuse le calcul** (« COTISATIONS 6RS, 6RT, 6RU, 6NS, 6NT OU 6NU SANS PLAFOND
  CORRESPONDANT ») ; le moteur **calcule sans déduction** (revenu net imposable 27 000, impôt net 1 564 €).
- **Explication** : la lecture V91 (D24, confirmée au simulateur le 2026-11-28 sur OPT5a à OPT5c) retient déduction = min(6NS ; plafond disponible) ; une case 6PS vide est lue comme un plafond nul,
  donc aucune déduction. Le simulateur, lui, tient la saisie pour incomplète et ne calcule pas. **Sur les foyers vérifiés que le simulateur calcule, le moteur donne le même résultat** (et la lecture V91 est confirmée sur OPT5a à OPT5c) : avec un plafond saisi
  (V147B, 6PS 4 710 : revenu net imposable 25 000, impôt net 1 244 €) et sans versement (V147R : 1 564 €), les deux sont identiques. L'écart ne porte donc pas sur une règle de calcul mais sur la
  réponse à une saisie incomplète (refus d'un côté, calcul à plafond nul de l'autre) ; aucun golden n'est concerné. Le résultat du moteur est celui d'un foyer qui n'aurait aucun plafond, ce que dit
  l'aide de la question C1c du parcours (« Sans ce montant, ImpotSource ne déduit pas vos versements, sauf mise en commun des plafonds d'un couple (vue experte). »).
- **Choix à trancher par Broly** (jalon ultérieur, avec test rouge d'abord) : **(a)** garder le calcul à plafond nul, en ajoutant une alerte neutre du moteur (« versements sans plafond saisi : aucune
  déduction ») ; **(b)** refuser le calcul comme le simulateur (message équivalent, état « refusé » comme les cases 5EY, 5FY, 5GY) ; recommandation : **(b)**, qui suit la règle « le simulateur officiel
  fait foi » et évite un résultat chiffré sur une saisie que l'administration tient pour incomplète. Même question pour 6NT sans 6PT (et 6PU, hors v1).
- **Tests** : `ParcoursIrCasOuvertsTests.V147*` constatent le comportement actuel ; ils seront modifiés par la décision de Broly.
- **Ajout du 2026-12-03 (J31) — option (b) adoptée** : Broly a retenu le 2026-12-03 (« Ok reco ») l'option **(b)** ; le statut ci-dessus (« choix de traitement en attente de Broly ») est remplacé par **tranchée : (b), refus du calcul comme le simulateur officiel**.
  - **Règle** (simulateur officiel 2026, POST `cgi-bin/calc-2026.cgi`, formulaire https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-12-03) : calcul refusé si 6NS > 0 et 6PS non saisie (V147A, V147G, V147H) ; si 6NT > 0 et 6PT non saisie (V147C) ; si 6QR est cochée et 6PS ou 6PT non saisie, même sans versement (V147F, V147J, V147N) ; quand 6QR s'applique, son message prime (V147F). Une case de plafond saisie à 0 est une saisie : calcul sans déduction (V147D, V147E, V147L). Un plafond sans versement est accepté (V147M). Un versement saisi à 0 sans plafond est accepté (V147O). Un champ envoyé vide vaut une case absente (V147H). Deux plafonds manquants : un seul message au simulateur (V147P) ; ImpotSource affiche les deux messages, même refus. Les cases 6RS à 6RU, 6NU et 6PU (hors v1) ne sont pas traitées.
  - **Cas joués le 2026-12-03** : V147C refus ; V147D NBPT 1, RNICOL 27 000, IINETIR 1 564 ; V147E NBPT 2, RNICOL 45 000, IINETIR 2 000 ; V147F refus (mise en commun) ; V147G refus ; V147H refus ; V147I RNICOL 42 000, IDRS2 2 068, IINETIR 1 521, REVKIRE 45 000 ; V147J refus (mise en commun) ; V147K RNICOL 43 000, IDRS2 2 178, IINETIR 1 681 ; V147L RNICOL 44 000, IDRS2 2 288, IINETIR 1 840 ; V147M RNICOL 27 000, IINETIR 1 564 ; V147N refus (mise en commun) ; V147O RNICOL 27 000, IINETIR 1 564 ; V147P refus ; V147Q RNICOL 45 000, IDRS2 2 398, IINETIR 2 000.
  - **Inchangé** : lecture V91 (déduction = min(versements ; plafond disponible)) ; aucun paramètre ; aucun golden (scan de 168 golden à bloc « Saisie » et des 7 golden d'épargne retraite d'autres formats : aucun cas refusé). La saisie distingue désormais une case de plafond vide d'une case saisie à 0.
  - **Messages** (vue experte, parcours, résultat en phrases) : M1, M2 et M3 (rapport du verificateur-fiscal du 2026-12-03), renvoyant à la déclaration préremplie (brochure p. 67 et p. 232) ; « avis d'impôt de l'année précédente » non sourcé, non écrit. Aides de C1c et C1d remplacées. Glossaire : entrée « Mutualisation des plafonds d'épargne retraite ».
  - **Tests** : `ParcoursIrCasOuvertsTests.V147*` modifiés, rouge d'abord.
  - **Réalisation (J31, développeur)** : la règle vit dans Core, en un seul lieu (`EpargneRetraite.Controler`, appelée par `RevenuImposable` et par `EpargneRetraite.Calculer`) ; `VersementsPer.PlafondAnnee` est `decimal?` (null = non saisi, distinct de 0) ; le refus est une `RefusEpargneRetraiteException` (dérivée d'`ArgumentException`, comme le refus 5EY) portant des motifs typés (`MotifRefusEpargneRetraite`), jamais analysés par chaîne ; la présentation reprend les textes du moteur (`MainViewModel.MessagesRefusMoteur`) et ne refait aucune condition.

## D52 — Écart D47 sur le total de la lecture alternative de V132 en présence de dispositifs personnels (jalon J31) — 2026-12-03
**Statut** : **adoptée le 2026-12-03 par l'orchestrateur** (principe D47 : divergence entre deux calculs indépendants d'un cas construit, bug bloquant jusqu'à son explication) ; correction par le développeur, tests de capture rouges d'abord. Ne modifie ni D48 ni D49.
- **Constat** (verificateur-fiscal, 2026-12-03 ; second calcul indépendant du debugger identique) : foyer fictif A2-75 (avis du golden `tf-A2` sans total ni montant à payer lus ; né le 10/05/1949, habitation principale, RFR 11 000, 1 part : exonération de l'art. 1391, I). `TotalAlternatif` vaut 211 € au module, 212 € par second calcul (frais exonérés selon la lecture (a) : 38 + 6 + 0 = 44 ; reste TEOM 196 + frais 7 + 9 = 212).
- **Explication** : le total de la lecture (a) de V132 ajoutait les frais arrondis composante par composante mais retranchait l'exonération et le dégrèvement de l'art. 1391 B calculés avec les frais de la lecture retenue (TSE 7 € : frais 1 € retenus, 0 € selon (a)). Défaut de calcul de l'information affichée, et non une nouvelle lecture : aucune règle, aucun paramètre ni golden n'est modifié ; le total, le montant à payer, l'exonération et le dégrèvement (lecture retenue) sont inchangés.
- **Règle** : le total de la lecture (a) est calculé entièrement selon cette lecture : frais (a) des cotisations, moins l'exonération (cotisations exonérées + frais (a) afférents, quote-part comprise), moins le dégrèvement de l'art. 1391 B limité à la cotisation restante frais (a) compris (V139) ; une ligne de trace l'expose.
- **Cas** : A2-75 : 212 ; quote-part 50 % : 911 ; 1391 B limité (revenu net 200, commune 41,5 %, TEOM 10 %) : 22 ; maintien année 3 puis 1391 B limité (revenu net 498, commune 50 %, TEOM 10 %) : 54. Tests `TaxeFonciereAlternatifDispositifsTests`.
- **Conséquence** : pour A2-75, les deux lectures donnent le même total ; le rappel de V132 n'est pas affiché.

## D53 — Cadrage de l'import PDF des avis et des bilans (jalon J35) — 2026-12-03
**Statut** : **adoptée le 2026-12-03** (voir l'Adoption ci-dessous ; état au dépôt de la note, conservé pour l'historique : proposée, en attente de Broly). Aucune option retenue au dépôt de la note. Note de cadrage : `docs/cadrage-import-avis-bilans.md` (jalon J35 ; aucun code). Ne modifie ni SPEC, ni D7, ni D32 à D39,
ni D48, ni D50 : les amendements (SPEC § 5 et § 7 au moins) suivront les arbitrages et une décision d'adoption.
- **Objet** : instruire l'orientation de Broly du 2026-12-03 (« importer un PDF et que l'application en sorte les informations utiles, pour remplir le parcours par questions sans recopier à la
  main ») dans le cadre de la décision de principe consignée dans D50 (100 % local, aucune API d'intelligence artificielle ni service en ligne, libellés repères, écran de relecture, OCR local plus tard).
  Documents : avis d'impôt sur le revenu, déclaration préremplie (J13), avis de taxe foncière, liasse ou bilan LMNP du comptable.
- **Sources** (verificateur-fiscal, 2026-12-03 ; note, § 2) : brochure pratique IR 2026 ; BOI-IR-PAS-20-20-10 (2026-04-07), BOI-IR-PAS-20-20-30 (2022-05-16), BOI-IR-BASE-20-50-20 (2026-08-10),
  BOI-IF-AUT-90-10 (2024-07-03), BOI-IF-AUT-70 (2024-06-19), BOI-IF-TFB-10-55-40 (2023-06-27), BOI-BIC-AMT-20-40-10-40-20130826 et BOI-FORM-000038-20130826 ; CGI art. 204 H, 204 M, 1417 ;
  formulaires 2033-SD, 2033-NOT-SD, 2031-SD et 2031 bis-SD 2026.
- **Constats** : aucune source admise ne décrit la mise en page de l'avis IR ni de l'avis TF, ni celle d'un bilan de cabinet ; la liasse 2031 / 2033 a une forme officielle (libellés et codes de ligne) ;
  les **plafonds d'épargne retraite sont imprimés sur la déclaration préremplie (2042 K), non sourcés sur l'avis** (écart avec la demande ; confirme D51) ; taux de PAS, nombre de parts et acomptes
  non sourcés sur l'avis ; le suivi de l'art. 39 C a un modèle BOFiP facultatif, global par bien, sans année d'origine ; erreur d'attribution de source relevée dans le cadrage TF § 6 (RFR et parts).
- **Proposition** : chaîne d'extraction commune (descripteur par document, repères versionnés et testés, position relative de D35 à D39, contrôles de cohérence arithmétiques, trois niveaux de
  confiance déterministes, refus explicite) ; écran de relecture avant toute application ; fichier du foyer inchangé ; OCR reporté ; jalons J36 à J40 (environ 7 jours), J41 OCR conditionnel.
- **À trancher par Broly** : arbitrages 1 à 9 du § 9 de la note (ordre des documents, périmètre du bilan LMNP, OCR, source des libellés repères, usage des valeurs trouvées, format du fichier,
  usage de l'avis IR, portée de l'application, plafonds d'épargne retraite).
- **Adoption (2026-12-03, jalon J36, étape 0)** : **adoptée** sur décision de Broly du 2026-12-03 (« Ok reco ») : toutes les recommandations du § 9 de la note sont retenues.
  1. **(a) Ordre** : liasse 2033 (J37), avis de taxe foncière (J38), avis IR et déclaration (J39), bilans de cabinet (J40).
  2. **(c) Périmètre du bilan LMNP** : 2033-C, 2033-B et bilans de cabinet aux postes de G4 (Terrains, Constructions, cumul d'amortissement, dotation) par synonymes ; le stock d'amortissements
     différés (art. 39 C) et les déficits restent saisis à la main.
  3. **(b) OCR** : reporté ; décidé après J40 selon les documents réellement scannés (option O1 seulement si le besoin est constaté). D'ici là, un PDF sans couche texte est refusé.
  4. **(a) Source des libellés repères** : empreinte anonymisée (D34) des documents de Broly, relue par lui, hors dépôt ; repères décrits dans le dépôt sans aucun montant ; PDF fictifs reconstitués.
  5. **(a) Valeurs trouvées** : écran de relecture, puis écriture des seules lignes cochées dans les champs (les réponses du parcours s'en déduisent), marquées « importé, à vérifier ».
  6. **(a) Fichier du foyer inchangé** : rien du PDF, marques non enregistrées ; contenus 1 à 3 écrits octet pour octet comme avant.
  7. **(a) Avis IR** : reports gérés par le moteur en saisie ; RFR et nombre de parts proposés au module Taxe foncière ; impôt, RFR, parts et taux comparés au recalcul du module IR ; l'impôt et le taux ne sont jamais saisis.
  8. **(a) Portée** : un import complète le foyer ouvert (champs du module visé seulement), avec confirmation de chaque remplacement (ancienne → nouvelle valeur).
  9. **(a) Plafonds d'épargne retraite (6PS/6PT)** : lus sur le PDF de la déclaration si l'empreinte montre le plafond (lecture inscrite en cas V) ; sinon saisis à la main (aide existante, D51).
  **Contraintes fermes confirmées** : 100 % local, aucune API d'intelligence artificielle ni service en ligne ; aucun PDF réel ni donnée de Broly dans le dépôt ; aucun produit tiers cité ; aucune
  copie du PDF conservée ; rien en clair sur le disque hors le fichier chiffré du foyer (D28), sauf l'empreinte anonymisée que l'utilisateur choisit d'enregistrer (D34). SPEC amendée le même jour (§ 5, § 7, § 10). Les amendements de D34 propres à l'empreinte étendue
  (documents acceptés, jeton des nombres, vocabulaire) font l'objet d'une décision distincte du jalon J36.

- **Amendement (J36, étape 2a, 2026-12-03) — socle commun de la lecture des avis et des bilans.** Aucune règle fiscale, aucun paramètre, aucun golden figé modifié, aucun paquet ajouté.
  - **Descripteurs** (`ImpotSource.Regles.Documents`, données seules, dépendant de Core et de la BCL) : un descripteur par document et par millésime (id, version entière, module cible Ir | TaxeFonciere |
    LocationMeublee, millésime = année des revenus + année lue + libellé qui la porte, repères d'identité tous requis, postes, contrôles). Un poste porte son champ cible, son libellé en mots simples,
    ses synonymes (origine Officiel avec référence cerfa et code, ConstateSurEmpreinte, VarianteDeCabinet ; date AAAA-MM-JJ) et sa règle d'association (MemeLigne, Colonne(en-tête), CodeDeLigne(code)).
    Contrôle de cohérence : total égal à la somme de postes (seule forme en J36).
  - **Lecteur JSON strict** (propriétés inconnues et doublons refusés, champs obligatoires, énumérations par nom, au plus 60 postes) et **validation** (ids uniques, aucun synonyme partagé entre deux
    postes après normalisation, aucun repère d'identité synonyme). `Normalisation` (casse, accents, espaces multiples et spéciales U+00A0 / U+202F, apostrophes et tirets typographiques, renvois,
    ponctuation finale) est unique et partagée par la validation et la lecture.
  - **Registre figé** : ressources embarquées `Documents/Descripteurs/*.json`, vide jusqu'en J37. Chaque version publiée est inscrite dans un test (id, version, SHA-256 du JSON, fins de ligne
    neutralisées) ; toute modification d'une version publiée, suppression ou version non inscrite fait échouer le test : une correction passe par une nouvelle version (comme un millésime).
  - **Moteur** (`ImpotSource.Presentation.Import.Lecture`, pur, sans PdfPig : n'utilise que les mots positionnés) : regroupement en lignes à la tolérance de D35 ; reconnaissance (tous les repères
    présents ; aucun ou plusieurs descripteurs : refus, jamais de choix au hasard ; repère partiel : « repère d'identité manquant ») ; millésime différent ou illisible : refus ; repérage par
    synonymes normalisés, le plus long l'emporte ; association selon la règle (même ligne ; colonne par la distance pondérée de D38 ; code de ligne) ; lecture des nombres sans culture implicite
    (groupes par espaces ou points, virgule, moins, parenthèses, « € » final ; tout autre texte illisible) ; ambiguïté : candidats montrés (5 au plus), aucun retenu ; contrôles arithmétiques rapportés
    avec leurs termes, rien n'est corrigé, un terme manquant rend le contrôle « non évaluable ». Nouveaux motifs : `DocumentNonReconnu`, `RepereIdentiteManquant`, `AucuneValeurReconnue`.
  - **Confiance** (trois niveaux, déterministes) : Lu = synonyme officiel, règle MemeLigne ou CodeDeLigne, contrôle réussi quand le poste en a un ; À vérifier = synonyme constaté ou de cabinet,
    règle Colonne, contrôle en échec ou non évaluable ; NonTrouveOuAmbigu = aucune valeur. Plafonds anti-hostile comme J13 ; messages d'erreur jamais tirés du PDF.
  - **Démonstration** : descripteur et PDF fictifs générés en mémoire dans les tests seulement (aucun vrai format, aucun PDF versionné) ; golden « PDF → valeurs » marqué `"FoyerFictif": true`.
  - **À trancher en J37/J38** : un poste de contrôle seul (total) sans champ cible ; en J36 le champ cible reste obligatoire.

- **Amendement (J36, étape 2b, 2026-12-03) — relecture, application, marque, confirmation ; correctifs de lecture.**
  1. **Relecture** : écran générique : titre du descripteur (champ `Titre` ajouté au modèle, obligatoire), millésime, compteurs par niveau de confiance, contrôles avec leurs termes, puis une ligne par
     poste (poste en mots simples, champ visé, valeur trouvée modifiable, repère lu et page, confiance, ancienne valeur, case « Retenir »). Lignes « lu » et « à vérifier » cochées par défaut ; une
     ligne « non trouvé / ambigu » n'a jamais de valeur pré-remplie (candidats montrés) et n'est cochable qu'avec une valeur valide. La valeur saisie est lue comme le document puis validée par le champ
     visé, sans arrondi ni correction (une valeur décimale ou négative n'est pas retenable pour un champ en euros entiers positifs).
  2. **Application** : le foyer est complété, jamais remplacé (aucune confirmation d'abandon) ; seules les lignes cochées sont écrites, dans les champs du module visé (module IR en J36, interface
     `ICibleImport`) ; « Annuler » est sans effet ; « modifié » n'est levé que si une valeur a été écrite ; chemin et protection inchangés ; fichier du foyer identique octet pour octet à la même
     saisie faite à la main ; un foyer d'exemple complété n'est plus un exemple (comme J13).
  3. **Confirmation** : avant toute écriture, chaque ligne cochée qui remplacerait une valeur non vide différente est confirmée (« Remplacer <ancienne> par <nouvelle> pour <champ> ? », Non par
     défaut) ; un refus n'écrit pas la ligne ; une valeur identique n'est ni confirmée ni écrite.
  4. **Marque** « importé, à vérifier » sur tout champ écrit, visible dans la vue experte et dans le parcours IR, levée à la première modification, jamais enregistrée. Parcours Taxe foncière et
     Location meublée : avec leurs descripteurs (J37, J38).
  5. **Pas de menu en J36** : aucun descripteur réel avant J37, tout PDF serait « non reconnu » ; la commande sera exposée en J37.
  6. **Renvois** : un jeton « (n) » (parenthèses autour d'un entier seul) n'est jamais un montant ; la forme comptable d'un négatif garde séparateur ou décimales.
  7. **Candidats multiples** : pour la règle « même ligne », plus d'un montant lisible à droite du libellé (année puis montant, deux exercices) rend le poste ambigu : candidats montrés, aucun retenu.
     Des occurrences concordantes d'origines différentes retiennent la confiance la plus basse. Accents décomposés repliés par la normalisation ; code de ligne avec espace refusé ; lecteur JSON
     sensible à la casse. « 1.234 » vaut 1 234 (format admis du cadrage).
  Version 0.34.0.

## D54 — Empreinte anonymisée, format 4, étendue à tout PDF (jalon J36, étape 1) — 2026-12-03
**Statut** : adoptée le 2026-12-03, en application de D53 (arbitrage 4 (a), « Ok reco » de Broly) ; amende D34 (et ses amendements 1 à 3) sans le réécrire. Aucune règle fiscale ; aucun golden
modifié ; fichier du foyer inchangé.
- **Documents acceptés** : tout PDF à couche texte (déclaration, avis d'impôt sur le revenu, avis de taxe foncière, liasse 2033, bilan de cabinet), sans reconnaissance ni refus selon le type ; un PDF
  sans couche texte reste refusé (D32 ; OCR reporté par D53). Même menu Aide, même aperçu en lecture seule avant tout enregistrement, même règle d'emplacement (D31) ; commande renommée
  « Empreinte anonymisée d'un PDF (déclaration, avis, liasse, bilan)… » ; nom suggéré `empreinte-document.txt`.
- **Nombres (remplace la règle « chiffres → 9 » de D34)** : toute suite de chiffres (catégories Nd, Nl, No), séparateurs de groupe internes compris (espace de catégorie Zs, dont U+00A0 et U+202F,
  ou point, entre deux suites de chiffres), devient un seul jeton `{N}` : le nombre de chiffres n'apparaît plus. Une partie décimale après une virgule entre deux chiffres donne `{N},{N}`. Signes,
  parenthèses, « € » et « / » restent visibles (« (1 234,56) € » → « ({N},{N}) € » ; « 31/07/2026 » → « {N}/{N}/{N} »). Un chiffre isolé devient `{N}` et ne porte plus de position de glyphe (D37).
- **Codes de ligne numériques de la liasse masqués** comme tout nombre (écart délibéré à la demande « garder les codes de ligne ») : le verificateur-fiscal a confirmé le 2026-12-03 les 54 codes de la
  2033-SD 2026 cités au § 2.4 du cadrage, mais une conservation par valeur laisserait passer un montant égal à un code (420 €, 136 €), et une conservation par position n'est pas sûre (codes et montants
  alternent sur une même ligne de la 2033-C ; 310 existe aussi sur la 2033-E). Les codes étant connus par le cerfa, l'empreinte n'en a pas besoin : libellés et positions suffisent. Les codes de case
  alphanumériques du référentiel (« 1AJ », « ØDA ») restent conservés tels qu'écrits. Tout jeton mixte non admis (« FR76 », « 2A004 ») devient un seul `X`.
- **Vocabulaire** : liste séparée « MotsAvisEtBilans » (version 1, 180 mots : libellés des avis IR et TF, de la liasse 2033 et des bilans de cabinet), figée par le test d'instantané `VocabulaireFige` ;
  retirés après relecture : « somme », « hauts » (mots de lieu) ; exclus testés ajoutés : France, Paris, civilités, cité, résidences, zone, hameau, villa, passage, ruelle, chaussée, cedex. Toute
  modification de cette liste passe par un amendement de D54.
- **Fuites assumées restantes** (en-tête et avertissement) : situation de famille et réponses oui/non ; lettres isolées conservées ; largeur d'un nombre ou d'un texte masqué, déductible des positions
  `[x]` ; tout nom identique à un mot admis ; nom de police du PDF. Transmission : contenu du `.txt` relu collé dans le chat claude.ai, jamais dans le dépôt ; historique du presse-papiers effacé.
- **Tests** : valeurs pièges sur cinq PDF fictifs générés en mémoire (aucun PDF versionné) : noms, IBAN, numéro fiscal, référence d'avis, adresse, e-mail, téléphone, dates, montants à séparateurs
  variés, montant égal à un code de ligne ; échec si une suite d'au moins deux chiffres ou un chiffre hors code de case alphanumérique apparaît ; libellés repères et positions conservés.

### D54 — Ajout daté (2026-12-09, J53 étape 3) : empreinte format 6, caractères rejetés par police
**Amende D54 et D55 (empreinte, format 6)** sans les réécrire. Constat de la recette (empreinte format 5 du vrai bilan, page 4) : les 42 polices Type3 « famille symbole » ont toutes une ToUnicode et aucun glyphe non résolu, et pourtant chaque chiffre des pages 4 à 17, les parenthèses, le « + » et le trait d'union sortent « ? » (« caractère non admis »). Le format 5 ne dit pas **quels** caractères ont été rejetés ; la cause réelle n'est pas établie.
- **Ajout au bloc « Polices »** : à la fin de chaque ligne de police, `; rejetés : N` (nombre de caractères que l'anonymiseur rend « ? », hors glyphe non résolu U+FFFD qui a déjà son compte) puis, par **classe**, `; Co (zone d'usage privé U+E000–U+F8FF) : N`, c'est-à-dire catégorie générale Unicode (deux lettres), nom français du bloc et **bornes publiques du bloc** de la norme. Classes triées par bloc puis catégorie (jamais dans l'ordre d'apparition). Un caractère hors des 41 blocs listés tombe dans « autre bloc du plan N » (bornes du plan). Aucun point de code exact, aucune séquence, aucun compte par caractère. Même définition du rejet que l'anonymiseur (`AnonymiseurEmpreinte.EstRejete`) : ni lettre, marque ou chiffre, ni ponctuation admise, ni espace rendue visible.
- **Plafonds bornés comme en D55** : 32 classes distinctes par police (au-delà : seulement comptées, `; autres classes : N`) ; chaque compte plafonné à 1 000 000 000 ; polices standard de même famille réunies sous un alias, comptes additionnés avec les mêmes plafonds.
- **Fuites assumées (s'ajoutent à D55 point 5)** : le nombre de caractères rejetés par police et sa répartition par catégorie et par bloc (ce nombre est déjà lisible dans le corps, un « ? » par caractère). Tests : deux documents aux mêmes formes mais aux chiffres (et à l'ordre) différents donnent le même bloc ; seules les bornes publiques d'un bloc (`U+E000`, `U+F8FF`) sont des points de code du bloc ; l'en-tête et ses commentaires annoncent le format 6.
- **Limites** : un caractère isolé en segment d'un seul symbole garde sa représentation du format 4 (`{U+XXXX}`) dans le corps ; le bloc ne dit pas à quel endroit du document les caractères rejetés se trouvent.

## D55 — Lecture des chiffres sans correspondance Unicode et empreinte format 5 (jalon J37, étape 1) — 2026-12-07
**Statut** : adoptée le 2026-12-07 (consigne J37 de Broly). **Amende D54** (empreinte, format 5) et complète D53 (lecture) sans les réécrire ; ce qui n'est pas cité ici reste en vigueur.
Aucune règle fiscale ; aucun paramètre ni golden modifié ; fichier du foyer inchangé.
- **Constat** : dans les pages propres au cabinet du bilan de Broly (empreinte format 4, p. 17), les montants sortaient « ??{U+202F}??? » ; dans les pages de la liasse 2033 (p. 19 à 32), les montants
  sortaient `{N}` (chiffres reconnus). Cause reproduite sur PDF fictif : police composite Type0 / Identity-H / CIDFontType2 sans table ToUnicode ; PdfPig 0.1.16 rend alors le numéro de glyphe
  comme caractère (caractère de contrôle, ou **chiffre imprimable faux** si les numéros tombent dans l'ASCII). La cause réelle sur le PDF de Broly reste à confirmer par le bloc « Polices » (point 4).
- **Décisions** :
  1. **Repli de lecture, échec fermé** (dans `Import/Pdf`, seul espace qui utilise PdfPig) : le texte rendu par PdfPig pour une lettre n'est conservé que s'il est l'une des traductions
     que la police sait produire. Sinon le glyphe est non résolu : son nom est lu (table « post » du TrueType intégré d'une police composite dont `/Encoding` est Identity-H ou Identity-V en nom
     direct et la CIDToGIDMap absente ou Identity ; `/Differences` d'une police simple), et seuls les noms zero à nine, comma, period, space, hyphen, minus et Euro le résolvent, par comparaison
     exacte. Sont non résolus : dictionnaire de police introuvable, Type3, police simple symbolique sans codage ni ToUnicode, codage en flux ou CMap nommé, CIDToGIDMap en flux, codes non couverts
     par une ToUnicode partielle (PdfPig rend alors le code brut : constaté sur PDF fictif), exception de traduction. Les polices de pictogrammes (D36, détection par le nom) gardent le texte de PdfPig.
  2. **Rien n'est deviné** : tout autre glyphe devient U+FFFD, est compté (glyphes distincts) et sa page est signalée. Le moteur de lecture ne saute jamais un jeton contenant U+FFFD : la valeur
     est « non trouvé / ambigu », jamais « lu » ; un mot non résolu collé à un nombre le rend illisible. Lecture bornée : les traductions d'une police sont établies paresseusement, à la
     première lettre qui en a besoin, dans un tableau de 65 536 bits (8 Kio par police) qui ne mémorise que les traductions d'un seul caractère ; le calcul s'arrête après 256 exceptions au
     total (image vide : tout glyphe de la police est non résolu) ; les noms de glyphe distincts mémorisés sont plafonnés à 4 096 par police (au-delà, comptés sans être stockés).
  3. **Refus** : motif `GlyphesIllisibles` (message fixe, jamais tiré du PDF, renvoi à la saisie manuelle des montants) quand des glyphes restent non résolus sur les pages utiles (tout le
     document en l'absence de pages repérées ; pages repérées par le descripteur à partir de l'étape 2 de J37). Pas d'OCR (D53). La déclaration (D32) n'est pas refusée pour ce motif.
  4. **Empreinte format 5** : en plus du format 4, un bloc « Polices » en fin d'empreinte (après les pages et la mention de troncature), une ligne par police : alias, famille générique, type,
     présence de ToUnicode, nombre de glyphes distincts non résolus, nombre de leurs noms de glyphe (`noms : N`, **jamais écrits**), présence de glyphes sans nom (`sans nom : oui|non`). Alias « police N » par
     ordre de première utilisation ; seules les 14 polices standard PDF gardent leur famille (Helvetica, Times, Courier, Symbol, ZapfDingbats). Aucune séquence de glyphes : ni ordre, ni compte par
     glyphe, ni position. Les marqueurs `{police=…}` du corps portent le même alias : plus aucun nom de police non standard dans l'empreinte.
  5. **Fuites assumées** (amende la liste de D54) : le nom de police n'en est plus une ; s'y ajoutent le nombre de glyphes distincts non résolus, le nombre de leurs noms de glyphe et la présence de glyphes sans nom.
     Test : deux montants faits des mêmes chiffres donnent un bloc identique.
  6. **Plafonds** (message fixe `AnalyseImpossible`) : 500 polices décrites, programme de police décodé de 8 Mio ; table « post » tronquée ou index hors bornes : aucun nom. L'extraction ne
     convertit pas ces refus en « pas un PDF ».
- **Limites** : programmes CFF (CIDFontType0), CIDToGIDMap en flux et Type3 : noms non lus (refus) ; **risque résiduel** : un glyphe omis par une ToUnicode partielle dont le code brut tombe sur un caractère que la police traduit par ailleurs (un chiffre, par exemple) reste lu comme ce caractère ;
  police de pictogrammes au nom non reconnu : U+FFFD à la place du caractère brut (la marque D36 n'est alors plus lue, sans refus de la déclaration).

### D55 — Ajout daté (2026-12-09, J53 étape 1) : refus des glyphes non résolus restreint aux lignes effectivement lues d'une page déclarée « tolérante »
- **Constat** : sur l'avis de taxe foncière réel (empreinte anonymisée du 2026-12-09, format 5), la **page 1** porte un bloc de quatre lignes écrites avec une police sans ToUnicode (25 glyphes non résolus, sans nom), à droite d'une ligne « (C) : nombre ». Avec le refus d'origine (décision 3 : tout glyphe non résolu d'une **page retenue** fait refuser le document), retenir la page 1 pour y lire le millésime et le montant à payer aurait fait refuser un avis dont les lignes lues sont intactes.
- **Décision** : une page logique peut être déclarée `tolereGlyphesHorsLignesLues` (descripteur, propriété facultative, défaut faux : tout descripteur publié garde le refus d'origine). Sur une telle page, le refus `GlyphesIllisibles` (même message fixe) est décidé **après la lecture**, sur les seules **lignes effectivement lues** : lignes qui portent un repère d'identité de la page, le libellé du millésime (et les lignes sous lui dans sa fenêtre), le libellé d'un poste (et, pour « sous le libellé », les lignes situées dessous dans la fenêtre de lecture de 30 points) ; une page qui porte une grille est lue en entier. Un jeton contenant U+FFFD n'est **jamais** une valeur (inchangé : « illisible », D55 décision 2). Les glyphes non résolus d'une ligne non lue sont comptés et **signalés** par un rappel (« Des caractères illisibles figurent sur la page N, hors des lignes lues : ils ont été ignorés. »), sans refus.
- **Appliqué à** : la page 1 de l'avis de taxe foncière, version 2 (D57, ajout du 2026-12-09). La page 2 (grille) ne tolère rien : tout glyphe non résolu y fait refuser l'avis. Le refus de la déclaration (D32), de la liasse et du bilan est inchangé.
- **Limite** : « ligne lue » est approchée par la ligne du libellé et la fenêtre de lecture (la bande de 30 points sous « à payer » est comptée lue même si elle porte un autre libellé) : l'approximation ne peut que refuser davantage. Cas à vérifier : V235.

### D55 — Ajout daté (2026-12-09, J53 étape 3) : empreinte format 6 ; chiffres rejetés ne sont pas des glyphes non résolus
- **Empreinte format 6** : voir l'ajout daté de D54 (caractères rejetés par police, par catégorie et par bloc). Le repli de D55 ne s'applique pas à une police **avec** ToUnicode : ses traductions sont celles que la police sait produire, même hors zone admise ; un chiffre envoyé par la ToUnicode vers un autre caractère n'est donc **pas** un glyphe non résolu (0 glyphe non résolu, constat de la page 4) mais un caractère rejeté.
- **Reproduction sur PDF fictif** (généré en mémoire) : police Type3 à ToUnicode qui envoie les chiffres vers U+F730 à U+F739 et « - ( ) + » vers U+F02D, U+F028, U+F029, U+F02B (zone d'usage privé) ; l'empreinte format 5 rend « ?? » par chiffre ; le moteur de lecture ne lit aucun montant. **Cela montre la mécanique, pas la cause réelle** sur le PDF de Broly (points de code inconnus).
- **Rien n'est deviné** : aucune table de correspondance « zone d'usage privé vers chiffres » n'est appliquée en lecture. La normalisation Unicode NFKC ne donne rien pour la zone d'usage privé (aucune décomposition de compatibilité, test) et, appliquée à tout le texte, transformerait par exemple « ² » en « 2 » : elle n'est pas utilisée.
- **Limite** : tant qu'une empreinte format 6 du vrai bilan n'est pas produite, la cause (points de code réels) reste inconnue ; V242.

## D56 — Descripteur de la liasse 2033 (2033-B et 2033-C), extensions du modèle et du moteur de lecture, correspondance aux postes de G4 (jalon J37) — 2026-12-07
**Statut** : adoptée le 2026-12-07 (consigne J37 de Broly ; D53, arbitrage 2 (c)). Amende D53 et D55 sans les réécrire. Aucune règle fiscale ; aucun paramètre ni golden existant modifié ;
fichier du foyer inchangé.
- **Lettres** : 2033-B = compte de résultat simplifié, 2033-C = immobilisations et amortissements (lettres officielles ; la consigne J37 les avait inversées).
- **Source** : formulaire 2033-SD 2026 (cerfa 15948*08), p. 2 (2033-B) et p. 3 (2033-C), et notice 2033-NOT-SD 2026 (n° 50448#28), impots.gouv.fr, consultés par le verificateur-fiscal le
  2026-12-07. Libellés et codes de ligne repris du formulaire (référence cerfa et code par synonyme officiel) ; écarts constatés sur l'empreinte d'un bilan réel inscrits comme synonymes
  `ConstateSurEmpreinte` (« Bénéfice ou perte » pour 310, « Installations générales, aménagements divers » sans « agencements »). Repérage : la règle du code de ligne prime, le libellé repère la ligne.
  Le formulaire officiel vierge est la source des **libellés et codes de ligne** désignée par la consigne J37 de Broly (déjà citée par D53) ; il ne porte aucun paramètre fiscal (les sources
  admises de CLAUDE.md restent seules sources des règles et paramètres).
- **Constat sur l'empreinte** : la liasse est incluse dans un bilan de cabinet de 33 pages (2033-A p. 19, 2033-B p. 20, page de cabinet p. 21, 2033-C p. 22, 2033-D p. 23, 2031 p. 31,
  2031 bis p. 32) ; ses montants sont lisibles (les chiffres non résolus de D55 sont dans les pages propres au cabinet).
- **Descripteur** `liasse-2033-2026`, version 1, inscrit à la liste publiée figée : 57 postes (2033-B : 27 ; 2033-C : 30), 4 postes cibles, 53 postes de contrôle seul, 11 contrôles. Premier
  descripteur réel.
- **Pages logiques** : une page physique est retenue pour une page logique si tous ses repères y sont, exactement une fois (absente : `RepereIdentiteManquant` ; plusieurs : refus, jamais de
  choix au hasard) ; postes et millésime cherchés sur la seule page retenue ; les autres pages sont ignorées. Le refus `GlyphesIllisibles` (D55) ne porte que sur les pages retenues, quelles que soient les pages utiles passées par l'appelant.
- **Sections** : un poste peut être limité à une section de sa page (repère de début inclus, de fin exclu) ; repère introuvable ou ambigu : postes « non trouvé ».
- **Poste de contrôle seul** (tranche le point laissé ouvert par D53, J36) : `controleSeul` explicite, aucun champ cible ; montré en relecture, jamais applicable.
- **Règle « libellé + colonne, confirmée par le code »** : ligne trouvée par le libellé (entre plusieurs, celle qui porte le code ; sinon ambigu), montant = premier montant après le code de
  ligne, borné par le code de la case suivante ; code lisible et trouvé : confirmation (« lu » possible) ; code absent : repli par la colonne (D38), « à vérifier » ; autre code à la place :
  non trouvé ; un code « dont » ou un code du formulaire n'est jamais un montant (un montant d'un seul jeton égal à un code n'est pas retenu : aucune valeur plutôt
  qu'une valeur fausse) ; si le code de la case suivante apparaît plusieurs fois après le code de ligne, il peut terminer le montant (« 18 422 » puis le code 422) : poste ambigu, lectures
  possibles en candidats, aucune retenue ; code suivant déclaré mais absent alors que d'autres montants suivent : ambigu. Case vide de la 2033-B = 0 (lecture V155), « lu » seulement si
  aucune ligne voisine (± 12 points) sans code du formulaire ne porte un nombre lisible à droite du code, sinon « à vérifier ».
- **Millésime** : édition (« 2033-B-SD » et « 2033-C-SD » suivis de 2026) et année de la date de clôture lue sous « N clos le » = 2025, toutes deux obligatoires (date jj/mm/aaaa valide au calendrier), sinon `MillesimeDifferent`
  sans lecture partielle (lecture V152 : la notice ne fixe aucune date d'emploi des formulaires 2026).
- **Contrôles** : termes soustraits ; tolérance « liasse sans centimes » ⌊(n + 1) / 2⌋ euros, n = nombre de termes (lecture V154) : 232, 264, 270, 310 (2033-B), 570, 572, 576, 526 (2033-C) ;
  426 = 420 + 422 − 424 et 436 = 430 + 432 − 434 (cadre I, contrôles des postes 420 et 430) ; seules 270 et 310 sont imprimées par le formulaire ; contrôle informatif 572 = 254 (lecture V153 : le dérogatoire et l'exceptionnel peuvent l'écarter). Un écart met les lignes concernées
  « à vérifier », rien n'est corrigé.
- **Limites** (revue J37, étape 2a) : un montant dont le dernier groupe égale le code de la case suivante, alors que ce code n'a pas été extrait, est coupé (« 18 422 » lu 18) ; pour 420 et
  430, le contrôle 426 ou 436 le met alors « à vérifier ». Un montant égaré dont le dernier groupe est un code du formulaire échappe à la détection du zéro conditionnel ; les contrôles de
  somme le rattrapent au-delà de leur tolérance.
- **Amendement (J37, étape 2b, 2026-12-07) — correspondance aux postes de G4 et application au module Location meublée.** Le module Location meublée est la cible du descripteur
  `liasse-2033-2026` (adaptateur `CibleImportLmnp` placé hors de l'espace `Modules.Lmnp`, D40). Postes applicables : 420 (valeur d'origine du terrain), 430 (valeur d'origine de la construction),
  570 (« Cumul des amortissements du comptable au 31/12/N-1 » du logement, total du cadre II, lecture V162) et 522 (« Dotation d'une année pleine »), les 53 autres restant de contrôle seul.
  1. **Logement** : la liasse est établie par entreprise (notice 2033-NOT-SD 2026, p. 4), le module raisonne par logement : la relecture demande le logement visé (présélection : logement
     affiché, sinon le seul) et la confirmation « Cette liasse ne concerne que ce logement » (non cochée par défaut, retirée à chaque changement de logement) ; sans les deux, aucune ligne
     n'est cochable ; sans logement, « Créez d'abord le logement dans l'onglet Biens » ; rien n'est jamais réparti (V158).
  2. **Terrain et construction** : l'unique immobilisation de cette nature dans le logement, sinon ligne non cochable (rien n'est créé ni deviné) ; valeur brute (V161).
  3. **Cumul** : « à vérifier » si 510 ou 512 sont non nuls (V157) ou si 540 ou 560 sont non nuls alors que le logement n'a qu'un terrain et une construction (V162).
     Échec fermé : si l'un des postes 510, 512, 540 ou 560 n'est pas lu (ambigu, illisible ou non trouvé), le cumul est « à vérifier » (« amortissement d'une autre ligne illisible :
     vérifiez le cumul »), quelle que soit la composition du logement.
  4. **Dotation d'une année pleine (522)** : proposée seulement si 524 = 0, 434 = 0, construction en service au plus tard le 01/01/2025 et aucun des deux cumuls de « Je n'ai pas la durée »
     saisi ; toujours « à vérifier » (exercice de 12 mois, pas la dernière année du plan : BOI-BIC-AMT-20-10-20120912 § 220 à 250 ; V159). L'import n'écrit jamais la durée (D46).
  5. **Millésime** : seule la liasse de l'exercice du module (colonnes « début ») est acceptée (V156).
  6. **Jamais importés** : date de mise en service, durée, frais d'acquisition, stock d'amortissements différés (art. 39 C), déficits antérieurs ; ils sont rappelés sur l'écran de relecture
     avec : cumul = contrôle sans effet (écart d'arrondi attendu), liasse établie par entreprise.
  7. **Interface** : bouton « Importer une liasse 2033 (PDF)… » de l'onglet Biens du module, aucune entrée côté IR ; marque « importé, à vérifier » sur chaque champ écrit (vue experte et
     parcours), levée à la première modification, jamais enregistrée ; confirmation de chaque remplacement ; fichier du foyer identique à la saisie à la main ; postes de contrôle seul repliés.
- **Amendement J37b (2026-12-07) — écran de relecture, motifs de blocage.** Constat : la fenêtre « Relecture de l'import » était inutilisable (en-tête sans zone défilante qui consommait toute la hauteur, grille réduite à
  zéro, choix du logement et case de confirmation hors écran, « Appliquer » inactif sans explication). Décisions, sans aucun changement du moteur de lecture, du descripteur ni des règles d'import :
  1. **Structure** : fenêtre de 1060 × 620 au plus (minimum 380 de haut, redimensionnable ; tient en 1366 × 768) ; une barre du bas fixe (phrase de blocage puis « Appliquer » / « Annuler ») hors de toute zone
     défilante ; une seule zone défilante (verticale automatique) contenant, dans l'ordre, le document (titre, millésime, compteurs), le choix du logement, les valeurs, les rappels et la consigne, les contrôles.
     Plus de DataGrid (défilement imbriqué) : les lignes sont un `ItemsControl` aligné par taille partagée. Les colonnes « Repère lu » et « Page » ne sont plus affichées (les propriétés subsistent).
  2. **Phrase de blocage** (`RelectureImport.PhraseBlocage`, nulle si « Appliquer » est actif), dans l'ordre : aucun bien (liste du choix vide ; texte propre au module, il nomme les natures « Terrain (non amorti) » et
     « Construction » telles qu'écrites dans la liste de l'onglet Biens) ; aucun logement choisi ; case de confirmation non cochée ; aucune ligne applicable à ce logement (motifs distincts des champs
     indisponibles des postes applicables, séparés par « ; ») ; sinon aucune ligne cochée (seul cas d'un module sans choix, le module IR). Les motifs « aucune immobilisation » / « plusieurs immobilisations »
     nomment la nature comme la liste de l'onglet Biens.
  3. **Contrôles** : repliés par défaut, résumé d'une ligne en en-tête (« Contrôles de cohérence : 9 réussis, 1 non évaluable, 1 en écart » ; catégorie à zéro omise ; un contrôle informatif compte avec son résultat
     réel) ; une phrase par contrôle (intitulé du poste total sans le préfixe du formulaire, « réussi », « non vérifiable, n lignes non lues » = postes sans valeur, « en écart de n € », préfixe « Informatif : ») ; la formule
     complète et les termes ne sont que dans le détail replié de chaque contrôle. La case « Afficher les postes de contrôle seul » est dans le bloc des contrôles ; leur affichage et leur non-applicabilité sont inchangés.
  4. **Message préalable** : sans bien dans le module Location meublée, le clic sur « Importer une liasse 2033 (PDF)… » affiche le message (dialogue d'erreur) **avant** le sélecteur de PDF ; aucun bien n'est créé
     automatiquement. Le contrôle est un paramètre optionnel de `DocumentFoyer.ImporterDocumentAsync`, branché par la coquille.
  5. **Limite de vérification** : le rendu réel WPF n'est pas exécutable sous Linux ; la structure du XAML est contrôlée par des tests sur le document XML (zone défilante, barre du bas, ordre des blocs, contrôles repliés,
     taille, aucun texte en dur), l'aspect à l'écran reste à vérifier sous Windows.
- **Amendement J37b étape 2 (2026-12-07) — lignes 242, 244 et 262 de la 2033-B « non trouvé » sur le bilan réel de Broly.** Constat : sur le bilan de 33 pages de Broly, les lignes 244 « Impôts, taxes et versements
  assimilés » et 262 « Autres charges » sortent « non trouvé », le contrôle du total des charges (232/264) est « non évaluable ». Ni le PDF ni l'empreinte n'étaient disponibles : seules des causes reproduites sur
  PDF fictifs sont corrigées. Aucun descripteur, aucun synonyme, aucun golden modifié (le JSON `liasse-2033-2026` v1 et son empreinte sont inchangés).
  1. **Causes reproduites (test rouge avant correction)** :
     - **Libellé coupé sur deux lignes** (« Impôts, taxes et versements » / « assimilés » ; « Autres » / « charges » ; « Autres charges » / « externes »), code et montant sur la première ou sur la seconde ligne :
       le synonyme n'est cherché que dans une ligne, motif « libellé non trouvé dans le document ». Correction par une règle générale (`MoteurLecture.DeuxLignes.cs`) : pour un poste à code de ligne sans occurrence
       sur une seule ligne, un synonyme dont les premiers mots terminent une ligne et dont la suite commence la ligne immédiatement dessous (même page, écart d'au plus 12 points, dans la portée du poste) est une
       occurrence, si le code de ligne du poste figure sur l'une de ces deux lignes **seulement** (sans code ou sur les deux : rien n'est deviné). Un poste déjà trouvé sur une seule ligne n'est jamais concerné.
     - **Code collé au montant** (« 244700 », « 2441 234 ») : le code n'est pas un jeton de la ligne, le repli par la colonne lisait « 244700 » (valeur fausse, « à vérifier »). Désormais le poste est ambigu : les deux
       lectures (montant entier ; code suivi du reste) sont montrées en candidats, aucune n'est retenue.
  2. **Causes non reproduites (tests écrits verts, donc supprimés)** : l'hypothèse du préfixe est infirmée : « Autres charges » préfixe de « Autres charges externes » ne rend pas la ligne 262 ambiguë ni confondue
     avec la ligne 242 (le libellé le plus long l'emporte sur la même plage de jetons, et entre plusieurs lignes au même libellé celle qui porte le code est retenue) ; aucun cas voisin pour 244. Étaient aussi lus
     correctement : renvoi de note « (3) », « (1)(3) », « * », « : », « (dont …) » après le libellé 244 ou 262, « Autres charges de gestion courante », « Autres charges » présent ailleurs dans la page sans code 262,
     libellé décalé de 1,5 point, case 262 vide ou non, sous-détail « dont » sur la même ligne, absence de bornage par code suivant sur la 2033-B (aucune section ni code suivant déclarés pour les lignes 240 à 264).
  3. **Variantes de libellé sans source** : « Impôts et taxes » et « Impôts, taxes et versements » seul ne sont pas lus ; aucun synonyme n'est ajouté (aucune source officielle ne les attribue au formulaire, rien n'est
     deviné). Si l'empreinte les montre, ajout par synonyme versionné (descripteur v2, origine constatée) sur décision de Broly.
  4. **Cause réelle non établie** : sans l'empreinte, il n'est pas établi que le bilan de Broly présente l'une des causes reproduites. À relever, pages 20 et 21, formes seulement, sans aucun montant : texte exact des
     lignes autour des codes 242, 244, 250, 262 et 264 (libellé, renvois, parenthèses) ; si le libellé de 244 et de 262 tient sur une ou deux lignes et où sont le code et le montant (même ligne que le début ou la fin du
     libellé) ; les codes présents sur chacune de ces lignes (aucun, 244 / 262 seul, ou collé au montant, forme « 244 » suivi de chiffres) ; la différence d'ordonnée entre libellé et code (en points) ; si la ligne 262 existe
     telle quelle ou si « Autres charges » y porte un autre intitulé ; si la page de cabinet (p. 21) contient aussi ces libellés ; le motif exact affiché en relecture pour 244 et 262 (« libellé non trouvé », « ambigu »,
     « autre code de ligne à la place du code attendu », « aucun montant après le code de ligne »).
  5. **Ajout du 2026-12-07 (correctifs après revue)** : (a) chaque garde-fou de la règle des deux lignes a un test négatif sur PDF fictif, éprouvé par mutation (garde-fou retiré dans `src/`, test rouge, `src/` restauré à
     l'identique) : code sur les deux lignes, sur aucune (montant sur l'une ou l'autre), écart de 12 points retenu et 12,5 refusé, seconde ligne sur une autre page (poste sans page) ou hors section, poste déjà trouvé
     sur une ligne non modifié par une césure ailleurs ; (b) le début du libellé doit terminer la ligne haute (suivi d'un montant, d'un code ou d'une parenthèse, jamais d'un autre mot) ; (c) un jeton égal au code
     qui termine un montant (« 1 244 ») ou qui suit le code d'une autre ligne n'est pas le code ; limite : un montant seul égal au code, sans aucun jeton avant lui, ne se distingue pas d'une case vide ; (d) deux postes
     qui revendiquent les mêmes deux lignes sont tous deux écartés (rien n'est deviné) ; (e) le motif « ambigu : le code de ligne semble collé au montant » est asserti (chiffres seuls : toujours au moins un candidat
     lisible, le cas « zéro candidat » n'existe pas sur cette voie ; les autres motifs ambigus à zéro candidat sont déjà explicites).
  6. **Précision (2026-12-07, relecture)** : parmi les garde-fous du point 5(a), celui qui exige que la **ligne haute** soit dans la portée du poste n'a pas de test négatif propre (seule la ligne basse hors section est
     couverte) ; il reste à couvrir. Le filtre sur le type de règle `CodeDeLigne` n'a pas non plus de test (il n'évite aucune valeur fausse). L'écart d'ordonnée négatif n'est écarté que par la comparaison des pages ; les lignes sont triées par page puis par ordonnée décroissante.

### D56 — Ajout daté (2026-12-09, J53 étape 2a) : conditions du cumul 570 et de la dotation 522 étendues
Complète les points 3 et 4 de l'amendement J37 étape 2b, **sans modifier le descripteur** `liasse-2033-2026` v1 ni aucun golden ; constat de la recette de Broly (0.40.0, bilan de cabinet réel de 33 pages avec liasse) et fiche du verificateur-fiscal du 2026-12-09.
- **Cumul 570 (V239)** : le motif « à vérifier » regardait 510, 512, 540 et 560 ; il regarde aussi **495** (fonds commercial), **500** (autres immobilisations incorporelles), **530** (installations techniques) et **550** (matériel de transport), dans les deux règles : une de ces lignes **non nulle** alors que le logement n'a qu'un terrain et une construction, ou **non lue** (échec fermé, quelle que soit la composition du logement) met le cumul « à vérifier ». Défaut corrigé aussi pour un logement existant ; le cumul reste un champ de contrôle sans aucun effet de calcul, repris tel quel.
- **Dotation 522 (V238)** : `432 ≠ 0` (augmentations de la valeur brute des constructions) ou non lu empêche de proposer 522, dans les deux flux (liasse, sur un logement existant ou créé) ; auparavant seules 524 et 434 l'empêchaient. Message : « Dotation non proposée : la ligne 432 (augmentations de la valeur brute des constructions) n'est pas lue à 0 ; saisissez la durée à la main. »
- **Message « Saisie incomplète » du module** : les erreurs listées nomment déjà le logement et le champ ; elles nomment désormais **l'immobilisation par son libellé** quand il est saisi (« Bien « Studio du port » — Immobilisation 2 « Constructions » — Mise en service ») ; sans libellé, le rang seul comme avant.

### D56 — Ajout daté (2026-12-09, J53 étape 2b) : code de ligne sur une ligne voisine du libellé, contrôles qui nomment les lignes non lues
Complète l'amendement J37b étape 2 et clôt la question du point 5 de l'amendement J40 (lignes 244 et 262 de la 2033-B « non trouvées » sur le bilan réel) **sans modifier le descripteur** `liasse-2033-2026` v1 ni aucun golden ; cause établie par le debugger sur l'empreinte anonymisée de la page 20 (positions seules, aucun texte réel).
- **Cause pour 262** : « Autres charges » est seul sur sa ligne (y = 527) ; le code 262 est imprimé sur la sous-ligne « Dont provisions… » située 6 points au-dessus (avec le code « dont » 259), la sous-ligne basse porte le code « dont » 260 ; la tolérance de ligne est de 2 points : la ligne du libellé ne porte pas le code, le repli par la colonne ne trouve aucun montant (« aucun montant sous l'en-tête de colonne »), le contrôle du total des charges (264) est non évaluable.
- **Règle du code voisin** (moteur seul, `AssocierCodeSurLigneVoisine`) : active **uniquement** si la ligne du libellé ne porte aucun code (ni celui du poste ni un autre code de ligne, « dont » compris). Le code du poste est alors cherché sur les lignes voisines de la même page, dans la portée du poste, à **au plus 7 points** (sous le pas de ligne de 11 points), qui ne portent le libellé d'aucun poste. Exactement une ligne voisine : montant = premier montant après le code sur cette ligne ; sinon montant de la ligne du libellé à droite de l'abscisse du code ; sinon **0 de case vide**. Plusieurs lignes voisines ou plusieurs montants : **ambigu**, rien retenu. Un code « dont » n'est jamais pris pour un montant. Confiance **toujours « à vérifier »** (motif « code de ligne sur une ligne voisine du libellé »), jamais « lu » sans réserve ; pour le 0, tout nombre à droite du code sur une ligne du bloc à 12 points au plus (codes « dont » compris, contrairement à `ZeroDeCaseVide`) ajoute « un montant non rattaché figure à proximité ».
- **Contrôles qui nomment les lignes non lues** (diagnostic pour la contre-recette) : la phrase « non vérifiable, N lignes non lues » de la relecture est suivie de « : » et des lignes non lues, intitulé court et code de ligne (« Autres charges (262) »), séparées par « ; » ; aucun montant n'y figure. Elle est construite dans `RelectureImport.Decrire` (liasse, bilan et tout document à contrôles de totaux) ; la phrase des contrôles croisés du cabinet (« non vérifiable : l'une des deux valeurs n'a pas été lue ») est une autre phrase, déjà nominative par son intitulé, et la phrase de la taxe foncière garde son compte (une ligne sans code).
- **Question du point 5 de J40 : clôture** : **262** : cause établie et corrigée (ci-dessus). **244** : cause **non reproduite** sur fictif aux positions de l'empreinte (le montant qui suit le code est lu, même hors colonne) ; le motif exact affiché en relecture reste à relever par Broly à la contre-recette. Les deux lignes non lues du contrôle « Bénéfice ou perte » ne sont ni 244 ni 262 : elles seront identifiées grâce aux noms désormais affichés.
- **Fixture** : le code « dont » 259 était placé sur « Dotations aux dépréciations » dans `LiasseFictive` ; il ne l'est plus (sans effet sur les lectures ni les golden ; il se trouve sur la sous-ligne de « Autres charges » dans l'empreinte).
- **Limite** : rien n'est éprouvé sur le vrai PDF ; V241.

### D56 — Ajout daté (2026-12-09, J53 étape 2b, retouche après revue) : précision sur la clôture de la question du point 5 de J40
Précise la ligne « Question du point 5 de J40 : clôture » ci-dessus, sans la modifier : la clôture vaut **pour 262 seulement** ; **244 reste ouvert** (cause non reproduite, motif à relever par Broly). Complément de la règle du code voisin : la lecture du montant sur la sous-ligne voisine **s'arrête au prochain code du formulaire (« dont » compris)** après le code du poste ; un montant situé après un autre code n'est jamais retenu (« 262 260 1 234 » : 1 234 est la case 260). Un montant non rattaché sur la ligne du libellé, à gauche du code, ne donne jamais 0 : repli par la colonne. Un montant égal au code (262) sur la sous-ligne est indiscernable d'un code répété : ambigu, échec fermé (voir V241).

## D57 — Descripteur de l'avis de taxe foncière 2026 (propriétés bâties), lecture par colonnes, adaptateur de lecture (jalon J38, étape 1) — 2026-12-08
**Statut** : adoptée le 2026-12-08 (consigne J38 de Broly ; D53, ordre des documents). Amende D53, D55 et D56 sans les réécrire. Aucune règle fiscale ; aucun paramètre ni golden existant modifié ; descripteur `liasse-2033-2026` (version 1, SHA-256 D6C66181…4174) intact ; fichier du foyer inchangé ; aucun écran ni branchement au module (étape 2).
- **Réserve sur les libellés (D53 : aucune source admise ne décrit l'avis)** : il n'existe pas de notice officielle lisible de l'avis de taxe foncière (recherche du 2026-12-08 : pages de impots.gouv.fr introuvables ; la brochure impôts locaux 2026 n'est pas une source admise et son texte n'a pas pu être lu). Les intitulés lus (en-têtes de colonne, « Taux 2026 », « Base », « Cotisation », lignes du pied de page, « Montant à payer », « Montant de votre impôt ») sont ceux relevés par le propriétaire d'un avis réel, hors dépôt, intitulés seulement, le 2026-12-08. Ce sont des faits de mise en page, pas des paramètres fiscaux ni des données personnelles ; aucun montant, aucune adresse, aucun nom n'entre dans le dépôt. Nouvelle origine de synonyme `ReleveSurAvisReel` (référence obligatoire, jamais « officielle »). Date de vérification : 2026-12-08. Toute correction passe par la version 2 du descripteur. Cette provenance hors liste des sources admises ne vaut que pour des libellés d'interface ; elle est soumise à la confirmation de Broly.
- **Descripteur** `avis-taxe-fonciere-2026`, version 1, module Taxe foncière, millésime revenus 2025 / avis 2026, SHA-256 0CE0CC61…E8C8, inscrit à la liste publiée figée : 25 postes (20 cibles aux clés provisoires `tf.<collectivité>.base | tauxPourcent | cotisationAvis`, `tf.teom.*`, `tf.totalAvis`, `tf.montantAPayerAvis`, branchées à l'étape 2 ; 5 de contrôle seul), un tableau à sept colonnes.
- **Décisions** :
  1. **Identité et millésime** : document reconnu par une page « tableau » portant « Taxes foncières », « Propriétés bâties », « Total des cotisations » et « Montant de votre impôt » (une seule page ; plusieurs : refus) ; la page du « Montant à payer » est facultative (absente ou présente deux fois : montant « non trouvé », sans refus). Millésime lu dans « Taxes foncières AAAA » ; seul 2026 est accepté ; un autre est refusé par une phrase qui cite l'année lue et l'année attendue ; un document qui n'est pas un avis est refusé par une phrase claire, sans lecture de nombres.
  2. **Un seul bien (avis à plusieurs biens)** : si plus d'un bloc « Adresse » porte des valeurs (base ou cotisation), l'import s'arrête (motif `PlusieursBiens`) avec un renvoi à la saisie manuelle ; rien n'est lu ni réparti ; un second bloc sans valeur est ignoré. Justification : le module ne porte qu'un bien par avis, la totalisation des blocs dans « Cotisation 2026 » n'est pas établie par une source admise (fiche du verificateur-fiscal du 2026-12-08), et répartir d'office serait deviner. Ni le contenu de l'adresse ni celui du cadre des débiteurs ne sont lus ni conservés.
  3. **Correspondance** : Commune ; Syndicat de communes ; Intercommunalité (EpciFiscalitePropre) ; Taxes spéciales (TSE, toujours « à vérifier » : la colonne peut cumuler des TSE à frais différents ou la taxe additionnelle d'Île-de-France, non établi) ; Taxe ordures ménagères (TEOM : taux, base lue, cotisation lue) ; Taxe GEMAPI ; « Total des cotisations » et « Frais de gestion de la fiscalité directe locale » en contrôles seuls (les quatre frais du module ne sont pas ventilés) ; « Montant de votre impôt » lu « à vérifier » (nature après dégrèvements non établie) ; « Montant à payer » (page 1) lu. Le revenu net de l'art. 1388 n'est jamais importé (la base affichée par colonne peut différer), ni la taxe additionnelle d'Île-de-France, ni la part incitative de la TEOM, ni les champs du foyer ; rappel à l'écran.
  4. **Dégrèvement** : si l'une des trois lignes « Dégrèvement » porte un montant non nul ou n'est pas lisible, le montant de l'impôt et le montant à payer sont « à vérifier » avec motif et rappel ; aucun refus (écart assumé avec la recommandation de refuser du verificateur-fiscal : un refus bloquerait un avis valable).
  5. **Rien n'est deviné** : valeur douteuse « à vérifier », absente « non trouvé », colonne ou ligne vide « non trouvé » sans erreur (collectivité sans objet sur cet avis), nombre à 3 points ou moins de la frontière de deux colonnes « ambigu » ; en-tête introuvable ou en double, ligne « Taux 2025 » introuvable ou titre « Propriétés bâties » en double : tout le tableau « non trouvé ».
  6. **Contrôles internes** (affichés, jamais enregistrés ; ils ne rétrogradent que les lignes concernées) : (a) somme des cotisations des six colonnes égale au « Total des cotisations » (égalité stricte, colonne vide = 0 ; V164) ; (b) par colonne servie, |cotisation − base × taux / 100| ≤ 1 € (V163). Le comparatif avec le recalcul du module est l'étape 2.
  7. **Synonymes** : listes versionnées et testées (casse, accents, espaces insécables, ponctuation, apostrophe typographique ; « Taxe d'enlèvement des ordures ménagères » synonyme de « Taxe ordures ménagères »).
- **Modèle et moteur** (la liasse ne les utilise pas) : règles `CelluleDeTableau` et `SousLeLibelle`, `videAdmis`, `tableaux`, pages `facultative`, sections `finFacultative`, contrôle `videsVautZero`, origine `ReleveSurAvisReel` ; un repère de page peut libeller un poste de la même page ; attribution des nombres aux colonnes par position horizontale (jamais par rang) ; libellé de ligne entier ; partie « Propriétés non bâties » hors section. Adaptateur `Import/Avis/LectureAvisTaxeFonciere`.
- **Limites** (à confirmer sur un avis réel, formes seulement) : « Total des cotisations » et « Montant de votre impôt » supposés sur une seule ligne ; libellés de ligne à gauche de la première colonne ; montant à payer sur la ligne juste sous son libellé ; marge d'ambiguïté de 3 points non éprouvée sur un vrai PDF ; colonne vide supposée sans symbole imprimé.
- **Cas à vérifier** : V163 à V168 (`docs/fiscal/a-verifier-simulateur.md`).

### Ajouts datés du 2026-12-08 (J38)
- **D56, bouton « Reprendre dans le module IR » conservé (option A, décision de Broly du 2026-12-08)** : après la validation de la 0.35.1 sous Windows (l'import de la liasse 2033 fonctionne, la fenêtre de relecture est utilisable), Broly confirme le bouton tel quel. Aucun changement de code. Raison (J37 étape 3) : au régime réel aucune case de l'impôt n'est recopiée automatiquement ; le bouton est le seul chemin vers 5NA, 5NY, 5GA à 5GJ et porte la confirmation d'écrasement.
- **D57, étape 2 (branchement au module, 0.36.0)** : la cible `CibleImportTaxeFonciere` (hors de l'espace du module, D40) écrit 20 champs au plus (base, taux, cotisation lue de cinq collectivités ; taux, base, cotisation de la TEOM ; total lu ; montant à payer lu), avec la marque « importé, à vérifier » (non enregistrée) et une confirmation à chaque remplacement ; elle n'écrit jamais le revenu net, les frais, la part incitative, la taxe additionnelle d'Île-de-France ni la zone « Ma situation ». Le comparatif au recalcul se fait sur une copie du module ; faute de revenu net, il est « non évaluable » (le plus grand des montants de base lus n'est **pas** pris pour revenu net : lecture alternative V172). Il est calculé une fois à l'ouverture (V173). Une valeur déjà présente est comparée numériquement (« 0,8 » = « 0,80 », V174). Avis à plusieurs biens : la fenêtre ne s'ouvre pas ; justification dans D57 (décision 2).

### Ajouts datés du 2026-12-08 (J38b)
- **Contrôle « cotisation ≈ base × taux » : tolérance déduite de la précision du taux imprimé (amende la décision 6(b) ; V163 amendé par V175)** : la tolérance fixe de 1 € est abandonnée. Formule, en `decimal` :
  `tolérance (€) = 0,5 + base × 0,5 × 10^(−d) / 100`, où `d` est le nombre de décimales du **texte lu** du taux (« 23,45 » : 2 ; « 20,0 » : 1 ; « 20 » : 0), jamais déduit de la valeur (le texte du nombre est désormais conservé : `ValeurLue.TexteLu`, `ValeurAvis.TexteLu`). Le contrôle réussit si `|cotisation − base × taux / 100| ≤ tolérance`.
  Raisonnement vérifié : la cotisation imprimée C est l'arrondi à l'euro de base × T / 100 avec T le taux exact (|C − B × T / 100| ≤ 0,5) ; le taux imprimé T' est T arrondi à d décimales (|T − T'| ≤ 0,5 × 10^(−d), en points de pourcentage), d'où |B × T / 100 − B × T' / 100| ≤ B × 0,5 × 10^(−d) / 100 ; l'inégalité triangulaire donne la borne, **inchangée** par rapport à la formule proposée. Hypothèses : la base imprimée est celle sur laquelle la cotisation est calculée (la base imprimée est un entier) ; l'arrondi à l'euro de la cotisation n'est pas établi par une source admise (V163). **Borne incluse** (≤) : elle est atteignable (base 10 000, taux exact 20,005 imprimé 20,00 : cotisation exacte 2 000,50 arrondie à 2 001 ; écart 1,00 = borne). Texte du taux indisponible : contrôle non évaluable, rien n'est deviné.
  Effet : base 1 000 à 2 décimales : borne 0,55 € (V163 d'origine tolérait 1 € : la cotisation 201 est désormais signalée, car aucun taux à deux décimales n'explique 201 sur 1 000) ; base 100 000 : borne 50,50 € (un avis cohérent n'est plus signalé à tort). Cas de l'avis simple (1 250 × 23,45 ; 1 250 × 11,10 ; 1 250 × 0,80) : inchangés, tous réussis.
- **Nombre lu à droite de la dernière colonne** : jusqu'ici ignoré sans trace ; la valeur lue sur sa ligne reste lue, passe « à vérifier » avec le motif « Un nombre a été lu à droite de la dernière colonne du tableau : il n'a pas été attribué à une collectivité, à vérifier sur l'avis. ». Les valeurs sans valeur (colonne vide) ne portent pas ce motif.
- **État des points ouverts de D57 (2026-12-08)** : tolérance base × taux : **levée** (ci-dessus, V175) ; motif du nombre à droite de la dernière colonne : **levé** ; couverture D40 (cible d'import dans l'espace Modules, fenêtre de relecture sans terme propre à la taxe foncière) : **rétablie** en 3223ad5 ; test intermittent : **expliqué** en 68a03c5 (binaire antérieur à la retouche de l'aiguillage) ; réserve sur les libellés (aucune notice officielle de l'avis) : **maintenue** ; recette sous Windows : **reportée** (décision de Broly du 2026-12-08 : la version 0.36.0 n'a pas été testée sous Windows ; recette groupée à la fin de J40, avec en premier point les cinq lectures non éprouvées de la section « Limites »).
- **Hypothèse sur le taux imprimé (2026-12-08, J39 étape 0)** : la tolérance de 0,5 × 10^(−d) sur le taux suppose que le taux imprimé est un **arrondi** du taux exact, non une troncature (V175, hypothèse ajoutée). Une troncature donnerait la borne 0,5 + base × 10^(−d) / 100 ; lecture non retenue faute de source admise, l'arrondi étant la plus stricte. À confirmer sur un avis réel.
- **Motif du contrôle base × taux non évaluable (2026-12-08, J39 étape 0.2)** : deux motifs distincts : valeur manquante (taux, base ou cotisation non lu) ; texte imprimé du taux non conservé (précision inconnue), alors que les trois valeurs sont lues.
- **Correction (2026-12-08, J39 étape 0)** : « base 100 000 : borne 50,50 € » (effet, ci-dessus) est faux d'un facteur 10 : la borne vaut 5,50 € (0,5 + 100 000 × 0,5 × 0,01 / 100). Verdicts inchangés (23 455 réussi ; 23 520 échec) ; formule et code inchangés.

### Ajouts datés du 2026-12-09 (J53, étape 1 : avis réel illisible, lecture par positions, version 2 du descripteur)
- **Constat (recette Windows de Broly, version 0.40.0, PDF officiel réel de l'avis)** : refus immédiat « Ce document n'est pas un avis de taxe foncière 2026 (propriétés bâties) : aucun nombre n'a été lu. ». **Cause (reproduite sur PDF fictif à l'image de l'empreinte anonymisée du 2026-12-09)** : la version 1 reconnaît l'avis par une page qui porte, comme **texte**, « Taxes foncières », « Propriétés bâties », « Total des cotisations » et « Montant de votre impôt ». Sur l'avis réel, la page 2 ne porte **aucun intitulé de ligne ni de colonne** dans sa couche texte (fond de page en image ou en tracés) ; seul « taxes foncières » est lu, dans un paragraphe de la page 1 : repère partiel, donc refus d'identité, dont l'adaptateur rend le message fixe. La mention « aucun nombre n'a été lu » est une **phrase fixe** de l'adaptateur (rien n'est lu après un refus d'identité) ; ce n'est pas un constat sur le contenu du PDF.
- **Réserve « libellés non sourcés » (décision 1 de D57) mise à jour** : les intitulés de la version 1 (relevés par le propriétaire d'un avis réel le 2026-12-08, transcrits comme des textes) **ne sont pas du texte** dans la couche texte du PDF officiel réel. Les **positions** de la version 2 (intervalles de colonnes, ordre des rangées, abscisses) viennent de l'**empreinte anonymisée du 2026-12-09** (positions en points PDF, y vers le haut ; aucun montant, nom ni adresse) : ce sont des faits de mise en page, pas des paramètres fiscaux ; la correspondance colonne ↔ collectivité repose sur la mise en page transcrite par Broly le 2026-12-08 (ordre des sept colonnes) et sur le pas régulier de la grille ; elle reste **soumise à la confirmation sur un second avis** (V229 à V232). La version 1 est **figée** (liste publiée, SHA-256 0CE0CC61…E8C8) et reste lue à côté de la version 2.
- **Pistes de l'orchestrateur** : pas régulier d'environ 67 points (débuts de nombres vers 115, 182, 249, 316, 383, 450, 517) : **confirmé** sur l'empreinte (115, 180, 249, 382, 445 ; cotisations 118, 188, 254, 384, 453, 520) ; quatrième emplacement (vers 316) **vide** sur cet avis : **confirmé** (aucun nombre entre 249 et 382, soit deux pas) ; que ce quatrième emplacement soit « Taxes spéciales » découle de l'ordre des colonnes transcrit, non d'un intitulé lisible.
- **Descripteur** `avis-taxe-fonciere-2026`, **version 2** (nouveau fichier `avis-taxe-fonciere-2026-v2.json`, inscrit à la liste publiée, version 1 intacte) : 22 postes (les 20 cibles et les contrôles de la version 1, **sans** les trois lignes de dégrèvement, qui n'ont pas d'intitulé lisible), une grille de sept colonnes, deux pages logiques.
- **Décisions** :
  1. **Identité** : page 1 (« avis ») = « taxes foncières », « à payer », « montant de votre impôt » sur une même page, lus dans le texte réel de la page 1 ; page 2 (« grille ») = **structure** : deux rangées consécutives d'au moins deux nombres à virgule, dans les colonnes déclarées, sans lettre, suivies d'une ligne qui porte des lettres (l'adresse). Un mot masqué n'est jamais deviné (précédent : D59, V190). La phrase de compensation de la taxe d'habitation de la page 2 **n'est pas** un repère d'identité (non établie sur tous les avis : elle dépend de la commune) ; elle reste un piège (son montant n'est jamais lu). L'avis d'impôt sur le revenu, la liasse, tout PDF à grille de nombres sans page 1 d'avis sont refusés (tests).
  2. **Millésime** : année lue dans la **date** de la ligne « Date … : jj/mm/aaaa » de la page 1 (libellé « Date », même ligne) ; 2026 seulement ; une autre année est refusée par une phrase qui cite l'année lue ; année illisible : refus.
  3. **Colonnes par abscisse** : sept intervalles déclarés dans le descripteur (début du nombre ; [84 ; 150[, [150 ; 217[, [217 ; 284[, [284 ; 351[, [351 ; 418[, [418 ; 485[, total [485 ; 552[) ; un nombre à 3 points ou moins d'une frontière est **ambigu pour les deux colonnes** (aucune n'est choisie) ; un nombre hors des colonnes n'est attribué à aucune (valeur « à vérifier », motif). **Une colonne vide ne décale jamais les suivantes** (attribution par position, jamais par rang).
  4. **Rangées par ordre vertical** : deux premières rangées de nombres à virgule = taux de l'année précédente puis taux de l'année ; un bloc par bien = ligne d'adresse (lettres) puis rangée des bases puis rangée des cotisations (portant la colonne du total) ; comparatif = trois rangées (cotisations de l'année précédente et de l'année, variation) ; toute autre suite rend la grille illisible. **Plusieurs biens portant des valeurs : refus `PlusieursBiens`** (même message que la version 1) ; un bloc sans valeur est ignoré. Ni l'adresse ni le cadre des débiteurs ne sont lus.
  5. **Frais de gestion et « Montant de votre impôt »** : les **deux nombres isolés** de la colonne du total sous le comparatif (premier = frais, second = montant) ; « isolé » : aucun mot à moins de 15 points à sa gauche (la phrase piège, à gauche et dans du texte, n'en est jamais un) ; un nombre ou plus de deux : ni l'un ni l'autre n'est lu. **Montant à payer** : sous « à payer » (partie lisible du libellé, origine « constaté sur empreinte »), règle « sous le libellé » de D57.
  6. **Prudence (adaptateur)** : tout nombre lu par la position est « à vérifier » (motif « lu par sa position, sans intitulé dans le PDF »). Les contrôles décident de ce qui est **proposé** (coché par défaut) : base × taux = cotisation par colonne (tolérance de J38b inchangée), somme des cotisations = total des cotisations (égalité), **cotisations + frais de gestion = montant de votre impôt** (égalité stricte en euros, colonne vide = 0), montant à payer = montant de l'impôt. Un contrôle en échec **ou non évaluable** : la valeur concernée est montrée, **non cochée**, avec une phrase qui dit quoi faire (« Valeur non cochée : … Vérifiez … puis cochez la valeur ou saisissez-la à la main. »). La relecture ne cochait que selon le niveau de confiance (« lu » ou « à vérifier ») : `ValeurLue.MotifNonProposee` (facultatif) est ajouté, aucun effet pour la version 1.
  7. **Aiguillage des versions** : l'adaptateur lit chaque version publiée du descripteur (la plus récente d'abord) ; les versions d'un même identifiant ne sont jamais en concurrence (jamais le refus « plusieurs formats » entre deux versions) ; sans lecture, le refus le plus précis est rendu. Un PDF à intitulés en texte (version 1) reste lisible.
  8. **Modèle et validation** (rétrocompatibles, facultatifs) : `grilles` (colonnes en decimal, colonne du total, marge d'ambiguïté), page `grille` (identifiée par structure, sans repère obligatoire) et `tolereGlyphesHorsLignesLues` (D55, ajout du 2026-12-09), règle `CelluleDeGrille` (grille, colonne, rangée ; aucun synonyme). Règles de validation testées (intervalles non vides, disjoints, dans [0 ; 2000], colonne du total déclarée, marge strictement positive et inférieure à la moitié de la plus étroite colonne, frais et montant de l'impôt dans la colonne du total, grille et page se désignent).
- **Limites** (non vérifiables sans l'avis réel) : sur le PDF réel, la lecture n'a **pas** été éprouvée (seul un PDF fictif à l'image de l'empreinte l'a été) ; les lignes de dégrèvement ne sont pas lues (si l'avis en porte, le montant de l'impôt diffère de la somme des cotisations et des frais : valeur non cochée) ; le libellé « Date » est le premier libellé « Date » de la page 1 qui porte une date (si la page en porte d'autres, plus haut, la première date lue décide) ; plus de deux nombres isolés dans la colonne du total sous la grille rendent frais et montant illisibles ; la structure (deux rangées de taux, adresse, deux rangées, comparatif de trois rangées) est celle d'un seul avis. Cas à vérifier : V229 à V235.
- **Cas à vérifier** : V229 à V235 (`docs/fiscal/a-verifier-simulateur.md`).
- **Ajout daté (2026-12-09, J53 étape 1, après revue) — millésime ancré sous « à payer »** : la décision 2 et la limite « la première date lue décide » ci-dessus sont précisées par la retouche : le millésime (champ facultatif `apres` de la vérification du millésime, valeur « à payer » dans la version 2) est lu sur la **première ligne « Date » située sous la ligne la plus haute qui porte « à payer »** ; une ligne « Date » placée plus haut est ignorée ; une date située au-dessus de « à payer » ou sur la même ligne n'est pas lue (refus « année illisible », échec fermé). Risque résiduel : une ligne « Date » leurre placée entre « à payer » et la date limite déciderait du millésime (refus si son année n'est pas 2026 ; acceptation à tort d'un avis d'une autre année seulement si le leurre porte 2026). Le motif « nombre hors des colonnes » est porté par toutes les cellules de la rangée concernée (compte par rangée, pas par colonne) : prudent, sans effet sur les valeurs. Cas : V233, V234.

## D58 — Import de l'avis d'impôt sur le revenu (avis 2026, revenus 2025), traitement des millésimes, cases de location meublée de la déclaration, fenêtre de revue de J13 (jalon J39) — 2026-12-08
**Statut** : adoptée le 2026-12-08 (consigne J39 de Broly ; D53, choix 5 à 9, appliqués tels qu'écrits). Amende D53, D56, D57 et SPEC § 5 (ajout J39) sans les réécrire. Aucune règle fiscale ; aucun paramètre ni golden existant modifié ; descripteurs `liasse-2033-2026` et `avis-taxe-fonciere-2026` intacts ; Core non touché ; fichier du foyer inchangé ; version **0.37.0**.
- **Sources** (verificateur-fiscal, consultations du 2026-12-08) : FAQ impots.gouv.fr « A quoi correspondent le taux moyen et le taux marginal d'imposition affichés sur l'avis d'impôt sur le revenu ? » ; page impots.gouv.fr « Avis d'impôt sur le revenu » (modifiée le 07/04/2026 : l'avis comporte notamment les revenus déclarés, le nombre de parts, le RFR, l'impôt calculé) ; simulateur officiel 2026 (`simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm` : libellés des cases du cadre « Locations meublées non professionnelles », 5GA = 2015 … 5GJ = 2024, 6PS / 6PT « Plafond de déduction ») ; CGI art. 156 I 1° ter (report sur dix ans) ; CGI art. 163 quatervicies (LEGIARTI000053542827) et loi n° 2026-103 du 19 février 2026 de finances pour 2026, art. 10 I et art. 1er II 1° ; BOI-IR-BASE-20-50-30 (version du 10/08/2026) § 40, 50 et 80. Le texte de la brochure IR 2026 n'a pas pu être relu le 2026-12-08 (extraction impossible par l'outil) : la p. 232 reste citée d'après le relevé du 2026-12-03 (cadrage § 2.2).
- **Réserve sur les libellés de l'avis** : aucune source admise ne décrit la mise en page de l'avis IR (D53). Les repères du descripteur sont les mots **non masqués** de l'empreinte anonymisée de l'avis réel de Broly (revenus 2025, 3 pages, relue par lui), hors dépôt, relevés le 2026-12-08 ; origine `ReleveSurAvisReel`, jamais « officielle » ; aucun mot masqué n'est deviné : les libellés sont repérés par leurs parties lisibles (« de l'année », « pour les cotisations », « d'imposition »), les colonnes du plafond par les seuls chiffres « 1 » et « 2 » de leurs en-têtes (V181). La présence du taux moyen et du taux marginal sur l'avis est sourcée (FAQ), leur ordre (moyen puis marginal) est lu de l'explication imprimée (V179). Correction : version 2 du descripteur.
- **Décisions** :
  1. **Descripteur** `avis-impot-revenu-2026`, version 1, module IR, millésime revenus 2025, SHA-256 E15188E0…5C18, inscrit à la liste publiée figée. Identité : « Impôt sur les revenus de » et les pages « Détail des revenus », « Revenu fiscal de référence » + « PLAFOND EPARGNE RETRAITE ». Année des revenus lue dans « Impôt sur les revenus de AAAA ». Lecture libre d'une section (`MoteurLecture.LireSection`, générique, sans règle d'avis) pour les lignes en nombre variable ; colonnes par position horizontale (moteur de J38), jamais par rang.
  2. **Millésimes (aucun mélange silencieux)** — règle du verificateur-fiscal : un avis porte les reports destinés à la déclaration **suivante**.
     - **Avis des revenus 2025** : RFR proposé au champ « Revenu fiscal de référence (revenus 2025) » de « Ma situation » du module Taxe foncière (D49) et comparé au recalcul ; déficits restants et plafond (« cotisations versées en 2026 ») : lus, montrés, **jamais applicables** (motif « concerne la déclaration des revenus 2026, hors du millésime de l'application ») ; ils ne sont jamais décalés d'un an.
     - **Avis des revenus 2024** : seuls les reports sont applicables, toujours « à vérifier » : déficit de l'année Y → 5G(A + Y − 2015) pour Y de 2015 à 2024 (V177) ; plafond « pour les cotisations … en 2025 », colonne 1 → 6PS, colonne 2 → 6PT (V176). RFR, taux : non applicables (« revenus 2024 : ne sont pas ceux des revenus 2025 »). Échec fermé : année des cotisations lue ≠ 2025 ou absente → plafond non applicable ; en-tête des déficits (« … en AAAA à … ») ne donnant pas 2025 → aucune case 5G. Y < 2015 : « année antérieure à 2015 : hors des cases 5GA à 5GJ » ; Y > 2024 : hors millésime. Mise en page de l'avis 2024 supposée identique à celle de l'avis 2025 (V178 ; aucune empreinte d'un avis 2024) : relu par le même descripteur dont le millésime est décalé d'un an en mémoire, seulement après un refus de millésime du moteur pour l'année N − 1 (le refus de millésime des autres descripteurs est inchangé).
     - **Autre année** : refus par une phrase qui cite l'année lue et les années admises, sans lecture de nombres.
  3. **Plafonds d'épargne retraite** : contrôle par colonne, égalité stricte : trois « Plafond non … » + « Plafond … sur les revenus de … » = ligne « = » (V182 ; « Plafond total de AAAA » hors somme) ; un écart ou un terme manquant met la ligne « à vérifier » (reste applicable). Colonne 2 vide : non trouvé sans erreur ; seconde colonne non repérée alors que des montants y figurent : les deux plafonds non trouvés ; un montant seul sur la ligne « = » n'est pas retenu. **Loi de finances pour 2026** (report des plafonds non utilisés porté de trois à cinq ans) : applicable à compter de l'imposition des revenus 2026 (BOFiP § 40) ; premier solde reportable sur cinq ans constaté au titre de 2026 (§ 80) : **aucun effet sur le millésime 2025** ni sur un avis qui montre trois années ; aucune année absente de l'avis n'est inventée. À revoir pour le millésime 2026.
  4. **Comparaison au recalcul** (avis des revenus 2025 seulement, sur l'état courant, jamais enregistrée) : RFR lu = RFR calculé par le module IR, égalité stricte (V183) ; écart : ligne « à vérifier » avec les deux montants, la valeur proposée reste la valeur lue (V185) ; module IR sans résultat : non évaluable. **Écart à D53 choix 7** : l'impôt, les parts et les taux ne sont pas comparés et les parts ne sont pas proposées à la Taxe foncière : l'impôt net (ligne comparable à l'impôt net du simulateur non établie entre « IMPOT NET », « Total de l'impôt sur le revenu net » et « Impôt sur le revenu … dû ») et le nombre de parts (aucun libellé texte sur l'empreinte) attendent les réponses de Broly ; le taux moyen a deux définitions contradictoires (FAQ : impôt après réductions et crédits / revenu net imposable ; avis : hors réductions et crédits, revenus du foyer) et le taux marginal n'est pas sourcé à plusieurs parts : lus, montrés « à vérifier », jamais comparés. Le **taux de prélèvement à la source n'est pas imprimé** sur l'avis (constat de l'empreinte, aucune source contraire) : aucun poste.
  5. **Texte explicatif** : les nombres des explications (page 1, taux) ne sont jamais lus comme valeur (tests) ; un renvoi surélevé de 3 points est isolé par le regroupement en lignes (V180, aucune règle ajoutée).
  6. **Destination** (D53 choix 5, 6, 8) : cible composite `CibleImportAvisImpotRevenu` dans l'espace `Modules`, composée par la coquille (D40) : RFR → module Taxe foncière ; 5GA à 5GJ, 6PS, 6PT → module IR ; relecture de J37b réutilisée ; marque « importé, à vérifier » ; confirmation de chaque remplacement ; jamais d'écriture des parts, de l'impôt, des taux ni du module Location meublée ; fichier du foyer identique à la saisie manuelle (golden `golden-import-avis-impot-revenu-2024`, foyer fictif, double calcul).
  7. **Écran** : un seul bouton « Importer un avis d'impôt (PDF)… », dans la barre du cadre du module IR, toujours visible au-dessus de la vue experte et du parcours par questions (les deux vues n'ont pas le même contexte de données ; un second bouton dupliquerait la commande) ; inactif avec infobulle sans foyer. Le refus « avis d'impôt » de l'import de la déclaration renvoie à cette commande (le renvoi à D7 est remplacé).
  8. **Déclaration (D53 choix 9)** : les cases de la série 5 du catalogue (5NG à 5PL, 5NA/5OA/5PA, 5EY/5FY/5GY, 5NM/5OM/5PM, 5NY/5OY/5PY, 5WE/5XE/5YE, 5GA à 5GJ) sont lues sur le récapitulatif **depuis J15** (D42) : la consigne J39 supposait le contraire ; J39 éprouve leur forme réelle (« CODE libellé - Déclarant n : valeur », 5WE sans « Déclarant », année dans le libellé de 5GH à 5GJ) ; 5CD/5DD/5FD et 5CF/5CI/5CM (absents du catalogue, D42) restent « code non reconnu » ; destination : cases du module IR, jamais le module Location meublée. 6PS / 6PT : absents de la déclaration constatée, donc saisis à la main ; lus s'ils figurent au récapitulatif (cas V de l'étape 2).
  9. **Fenêtre de revue de J13** : conservée, avec la structure de la fenêtre de relecture de J37b (zone défilante unique, barre du bas fixe, taille initiale 1000 × 620, minimum 720 × 380, redimensionnable, aucun défilement imbriqué). Raison : l'import de la déclaration crée un nouveau foyer et a ses propres statuts (repris, à vérifier, ignoré, lettres de la page 2), validés sous Windows en 0.13.6 ; le remplacer par la relecture des descripteurs changerait sa portée (D53 choix 8) ; seul le défaut de mise en page est corrigé.
- **Limites** : un avis dont le RFR est illisible n'a aucune valeur reconnue par le moteur et est refusé, même s'il porte des reports (avis 2024) ; aucun vrai PDF éprouvé (PDF fictifs) ; rendu WPF non exécutable sous Linux.  Fenêtre de revue de J13 : l’en-tête des colonnes défile avec les lignes ; les lignes ne sont plus sélectionnables ni copiables ; le défilement se fait à la molette ou par la barre, sans accès au clavier à la liste ; la liste n’est plus exposée comme un tableau aux lecteurs d’écran.
- **Cas à vérifier** : V176 à V185 et le cas de l'étape 2 (`docs/fiscal/a-verifier-simulateur.md`, « Cas de D58 »).
- **Questions ouvertes à Broly (2026-12-08)** : intitulés près de la lettre de situation (page 2 : entier et nombre à virgule) ; mots masqués des lignes « IMPOT NET », « Total de l'impôt sur le revenu net », « Impôt sur le revenu … dû » et égalité de leurs montants ; mot masqué et explication complète des deux lignes « Taux … d'imposition » ; empreinte d'un avis des revenus 2024.

### Ajout du 2026-12-08 (D58, jalon J39b, version 0.37.1) : parts, impôt net, avis des revenus 2024, fenêtre de la déclaration
**Statut** : adopté le 2026-12-08 (consigne J39b de Broly). Complète D58 sans la réécrire ; aucun paramètre, golden ni descripteur publié modifié (la version 1 du descripteur de l'avis reste embarquée, intacte) ; Core non touché ; fichier du foyer inchangé.
- **Intitulés fournis par Broly (copie, non sourcés officiellement) — réserve** : cadre de la situation (page 2) : « situation du foyer | cas particulier | enfants majeurs célibataires | enfants mariés | personnes recueillies handicapées » ; « RÉSIDENCE EXCLUSIVE » et « RÉSIDENCE ALTERNÉE » (« enfants mineurs ou handicapés | dont enfants handicapés ») ; « NOMBRE DE PARTS » ; lignes « IMPOT NET » (titre sans montant), « Total de l'impôt sur le revenu net » (page 2), « Impôt sur le revenu AAAA dû » (page 3, égal au précédent chez Broly) ; « Taux moyen d'imposition » puis « Taux marginal d'imposition ». Ces intitulés sont dans une image ou une police non lue : l'empreinte ne montre que les positions horizontales des valeurs. Même statut que les libellés de D57 : copie de Broly, origine `ReleveSurAvisReel`, jamais « officielle ». Le verificateur-fiscal (2026-12-08) ne trouve **aucune source admise** décrivant ces lignes ni ce cadre.
- **Nombre de parts** : lu comme le nombre à virgule de la rangée de valeurs du cadre, rattaché à « NOMBRE DE PARTS » par sa position horizontale (zone centrée sur la seule position connue, 497 ± 20 : constante calibrée sur un seul avis). Une seule ligne à virgule et un seul nombre dans la zone, sinon « non trouvé » ; un entier sans virgule n'est jamais pris pour les parts ; la ligne de pagination n'est jamais lue. Toujours « à vérifier » (réserve de position). Un avis des revenus du millésime propose les parts au champ « Nombre de parts » de « Ma situation » du module Taxe foncière et les compare aux parts du recalcul du module Impôt sur le revenu (écart affiché, jamais enregistré) : **lève l'écart à D53 choix 7 consigné en D58 pour les parts**. Le nombre entier de la rangée est lu par position (153 ± 12 : « enfants mineurs ou handicapés » de la résidence exclusive ; ailleurs : « colonne non déterminée »), jamais écrit, jamais comparé (le module n'en calcule pas l'équivalent). Les autres colonnes ne sont pas devinées. Cas V188.
- **Impôt net** : « Total de l'impôt sur le revenu net » (colonne Total, repérée par l'en-tête) et « Impôt sur le revenu AAAA dû » lus en contrôle seul ; égalité stricte, sinon les deux « à vérifier » avec l'écart ; la ligne « IMPOT NET » n'est jamais lue. **Aucune comparaison au recalcul** : le périmètre de ces lignes (avant ou après retenue à la source, CEHR, CDHR, PFU, 2CK, prélèvements sociaux, seuil de 61 €, restitution) n'est établi par aucune source admise (seuls CGI 204 A 3, 1657 1 bis, 1663 B 1) ; candidat le plus proche `ImpotNet`, non retenu. Cas V187 ouvert. Les autres lignes du récapitulatif ne sont pas lues.
- **Avis des revenus 2024** : même mise en page que l'avis 2025 constatée sur un PDF fictif reconstitué d'après la copie de Broly ; **un seul écart** : la phrase d'explication du taux contient « prélèvement à la » et dupliquait le repère de fin de la section du plafond ; descripteur **version 3** (`finPremiere` : fin = première occurrence du repère sous le début), versions 1 et 2 intactes, `RegistreDescripteurs.Tous()` ne rend que la plus récente. Aucun mélange de millésimes : le décalage d'un an en mémoire de D58 est inchangé. V178 mis à jour.
- **Versions du descripteur** : la version 2 (sections « situation », « detail », « recapitulatif ») n'a jamais été livrée (0.37.0 ne portait que la version 1) ; elle est conservée, avec la version 1, pour la garde du registre (`ToutesLesVersions()`).
- **Taux** : les libellés « moyen » puis « marginal » remplacent le repère approximatif ; réserve : copie de Broly, définition du taux moyen contradictoire entre FAQ et avis ; lus « à vérifier », jamais comparés ni saisis. V179 mis à jour.
- **Fenêtre de revue de la déclaration** : la liste redevient sélectionnable (sélection étendue), copiable (Ctrl+C et menu « Copier » ; texte composé par une fonction pure de Presentation, tabulations, sans en-tête) et utilisable au clavier (Tab en une étape, flèches, Espace), dans la zone défilante unique de J39 (défilement interne désactivé, molette relayée). **Lève l'écart consigné dans les limites de D58** (lignes non sélectionnables ni copiables, pas d'accès clavier). Écarts : la fenêtre n'a aucune case à cocher, « espace pour cocher » devient « Espace sélectionne » ; la liste est annoncée « liste » et non « tableau » aux lecteurs d'écran. Rendu, focus, molette et presse-papiers non exécutés (Linux) : recette Windows après J40.
- **Limites** : aucun vrai PDF éprouvé ; zones horizontales calibrées sur un seul avis ; points de conduite « … » (U+2026) non gérés pour la ligne de l'impôt net ; comparaison des « déficits imputés » (page 2), taux de prélèvement à la source, bilans de cabinet : hors périmètre.
- **Questions restant à Broly** : voir le compte rendu de J39b (une seule liste).

### Ajout daté (2026-12-09, J53 étape 4) : phrase sur l'usage de l'avis des revenus du millésime (version 0.41.0)
**Statut** : adopté le 2026-12-09 (constat de la recette 0.40.0 : le revenu fiscal de référence et les parts proposés à la taxe foncière, rien dans le module impôt sur le revenu, pris pour une panne). Complète D58 sans la réécrire ; aucune règle fiscale, aucun paramètre, golden ni descripteur modifié ; fichier du foyer inchangé.
- **Phrase** (avis des revenus 2025 seulement, première ligne de la zone « À savoir avant d'appliquer » de la fenêtre de relecture, vocabulaire de D60) : « Cet avis sert à vérifier : le revenu fiscal de référence et le nombre de parts sont proposés au module Taxe foncière et comparés au calcul du module Impôt sur le revenu ; l'impôt de l'avis est lu sans être comparé, et la saisie de l'impôt sur le revenu se remplit depuis votre déclaration (import de la déclaration), pas depuis l'avis. »
- **Exactitude** : la phrase suit le code, pas la consigne type : l'impôt net et l'impôt dû ne sont **pas** comparés au calcul (D58, ajout J39b : périmètre non établi) ; elle le dit. Le revenu fiscal de référence et les parts sont bien comparés (`ComparerRfr`, `ComparerParts`).
- **Avis des revenus 2024** : phrase absente (reports seulement) ; ses rappels sont inchangés. Texte dans `TextesCibleImportAvisImpotRevenu` (il nomme la taxe foncière).
- **Pas de message de fin d'import** : l'import n'affiche aucune barre d'état ni boîte de dialogue après « Appliquer » ; rien n'a été créé. Le rappel passe par la liste existante (aucun TextBlock nouveau, donc aucun LiveSetting ajouté).
- **Réserve** : le rappel fixe de la lecture (« L'impôt, le nombre de parts et les taux ne sont jamais saisis ») date d'avant J39b et n'est plus exact pour les parts de l'avis de l'année ; non modifié ici (à reprendre).

### Ajout daté (2026-12-09, J53 étape 4, retouche du rappel fixe) : rappel fixe de la lecture de l'avis corrigé (réserve levée)
**Statut** : adopté le 2026-12-09. Lève la réserve de l'ajout précédent (rappel « L'impôt, le nombre de parts et les taux ne sont jamais saisis », contradictoire à l'écran avec la phrase qui dit que les parts sont proposées au module Taxe foncière). Aucune règle fiscale, aucun paramètre, golden ni descripteur modifié.
- **Rappel fixe** (avis des revenus 2025 et avis des revenus 2024, première ligne des rappels de la lecture) : « L'impôt et les taux ne sont jamais saisis ; le taux de prélèvement à la source n'est pas imprimé sur l'avis. » Vrai dans les deux cas : le nombre de parts (avis de l'année) est proposé à la taxe foncière, les reports 5GA à 5GJ et 6PS/6PT (avis 2024) sont proposés dans des cases de l'impôt sur le revenu ; le rappel ne nie ni l'un ni l'autre.
- **Recoupements** : rappels de l'avis de l'année laissés tels quels hors le rappel fixe (chacun porte une information propre : position des parts, impôt non comparé, reports montrés).
- Tests : rappel exact et absence de toute négation des parts ou des reports (avis 2025 et 2024), rouge puis vert.

## D59 — Import d'un bilan de cabinet comptable dans le module Location meublée : descripteur, priorité de la liasse, réserves, création du logement (jalon J40) — 2026-12-09
**Statut** : adoptée le 2026-12-09 (consigne J40 de Broly ; D53, arbitrage 2 (c), appliqué tel qu'écrit). Amende D53, D55, D56 (et son amendement J37b) sans les réécrire ; ce qui n'est pas cité ici reste en vigueur. Aucune règle fiscale ; aucun paramètre ni golden existant modifié ;
descripteurs publiés (`liasse-2033-2026` v1, avis TF, avis IR) intacts ; Core non touché ; fichier du foyer inchangé ; version **0.38.0**.
- **Réserve générale : mise en page d'un seul cabinet, non sourcée.** Aucune source admise ne décrit les pages rédigées par un cabinet (D53, cadrage § 2.5). Les repères du descripteur sont les mots **non masqués** de
  l'empreinte anonymisée (format 4, produite en 0.34.0) des pages 1 à 18 d'un seul bilan réel, relue par Broly, transmise dans le chat, jamais écrite sur disque ni dans le dépôt ; formes seulement, aucun montant, aucun
  nom. Aucun mot masqué n'est deviné : un libellé à mot masqué est repéré par sa partie lisible, restreinte à sa page (V190). Toute valeur lue sur ces pages est **au plus « à vérifier »**, jamais « lu », avec cette réserve
  en motif (descripteur, propriété `reserve`). Un autre cabinet (autres intitulés, autres colonnes) donnera « non trouvé » ou un refus, jamais une valeur devinée. Correction : nouvelle version du descripteur.
- **Sources des intitulés et des correspondances** (verificateur-fiscal, consultations du 2026-12-09) : liasse 2050 à 2059-G 2026 (cerfa 15949*08 : 2050-SD, 2051-SD, 2052-SD, 2053-SD, 2054-SD, 2058-C-SD), notice
  2032-NOT-SD 2026 (n° 50446#28), 2033-SD 2026 (cerfa 15948*08) et notice 2033-NOT-SD 2026 (n° 50448#28), impots.gouv.fr. Comme en D56, un formulaire officiel vierge n'est qu'une source d'**intitulés et de codes de
  ligne**, jamais d'un paramètre. Constats : les formulaires n'ont **aucune colonne N-1** (la colonne « Net N-1 » et la colonne « année N-1 » du cabinet n'ont aucun repère sourcé : jamais lues) ; « Impôts, taxes et
  versements assimilés » officiel **sans** virgule (le cabinet en imprime une : V191) ; la ligne « Sur immobilisations : dotations aux amortissements » (2052 GA) porte sur **toutes** les immobilisations ; la colonne
  « Amortissements, provisions » donne le cumul **à la clôture N**, jamais au 31/12/N-1 ; la ligne « Constructions » d'un bilan comprend, par la structure de la 2054, les installations générales, agencements et
  aménagements des constructions (KP) : **non tranché** pour un cabinet donné.
- **Décisions** :
  1. **Descripteur** `bilan-cabinet-2026`, version 1, module Location meublée, inscrit à la liste publiée figée. Pages logiques : `bilan-actif` (titre « Bilan actif » seul sur sa ligne : la page détaillée et
     le sommaire ne sont pas retenus), `compte-resultat` (titre seul + « Production vendue de services » : l'intercalaire n'est pas retenu), `compte-resultat-suite` (la page qui suit immédiatement, facultative),
     `garde` (facultative, période de l'exercice). Extensions du modèle, facultatives et rétrocompatibles : repère « ligne entière », page « suit de », `reserve`, `hauteurMax` (en `decimal`, garde d'architecture ;
     convertie en points par le moteur). Pages non lues : bilan passif (dates d'en-tête collées en un seul jeton : colonnes non identifiables), pages détaillées (glyphe Type3), soldes intermédiaires de gestion.
  2. **Millésime** : clôture au 31/12/2025 seulement (comme V156) : colonnes du bilan actif repérées par les dates imprimées 31/12/2025 et 31/12/2024 (la seconde borne la première, jamais lue ; V194), colonne
     « 2025 » du compte de résultat ; page de garde lue : sa date de fin doit être de 2025, sinon refus sans lecture partielle ; garde absente ou illisible : acceptée, période « non lue » (V196).
  3. **Postes lus** : bilan actif : Terrains (brut, net N), Constructions (brut, amortissements repérés par la partie lisible « & » de l'en-tête masqué (V189), net N ; contrôle informatif brut − amortissements =
     net, V195) ; compte de résultat (année N) : production vendue de services, total des produits d'exploitation, impôts et taxes, dotations aux amortissements sur immobilisations, autres charges, total des charges
     d'exploitation, total des charges financières ; page suivante : résultat de l'exercice.
  4. **Aiguillage** (adaptateur `Import/Bilan/LectureBilanLmnp`, chaque descripteur lu séparément : jamais le refus « plusieurs formats ») : liasse seule = J37 inchangé ; **liasse et cabinet** : la liasse reste
     la **seule source des valeurs applicables** (D56) ; les valeurs du cabinet sont ajoutées en lignes de contrôle seul (préfixe « Cabinet — ») ; cabinet seul : document du cabinet ; **ni l'un ni l'autre** : refus
     par une phrase fixe, sans fenêtre de relecture. Une liasse présente mais refusée (millésime, page en double, page manquante) est refusée telle quelle, **jamais remplacée par le cabinet** (V197) ; des pages du
     cabinet refusées à côté d'une liasse lue donnent la liasse seule et le rappel « Les pages du cabinet n'ont pas pu être lues (motif) : aucun contrôle croisé. ».
  5. **Contrôles croisés** (liasse et cabinet lus), affichés repliés comme en J37b, **jamais enregistrés**, sans effet sur les valeurs de la liasse : résultat de l'exercice ↔ 2033-B 310 (égalité attendue par
     construction) ; total des produits d'exploitation ↔ 232, total des charges d'exploitation ↔ 264, dotations aux amortissements ↔ 254 (égalité « en principe » : un écart peut venir d'un classement différent ;
     V193). Tolérance |écart| ≤ 1 € (liasse « sans mention des centimes », arrondi ou troncature non dit ; V192) ; terme absent : non vérifiable ; valeurs de signes contraires (forme imprimée d'une perte non établie) :
     non vérifiable, jamais un faux écart (V199).
  6. **Chiffres sans correspondance Unicode** (D55, étape 1.1) : la forme des pages du cabinet (montants dans une police sans ToUnicode, séparateur de milliers U+202F, colonnes en euros et en pourcentage) est
     couverte par le repli de D55, éprouvé sur PDF fictif ; seul ajout : le nom de glyphe standard `uni202F` (comparaison exacte ; « percent » et les autres noms restent non résolus). Échec fermé inchangé :
     un glyphe non résolu rend la valeur illisible et la page retenue est refusée (`GlyphesIllisibles`) ; les glyphes Type3 des pages détaillées sont hors des pages retenues. **Non établi sur le vrai PDF** :
     le bloc « Polices » de l'empreinte format 5 n'a pas été produit (recette).
  7. **Lecteur de tableaux** : un groupe de 1 à 3 chiffres contigu au premier mot de la zone des valeurs appartient aux valeurs (premier groupe d'un montant à milliers qui déborde à gauche) ; jamais un nombre
     de 4 chiffres ou plus (une année terminant un libellé reste au libellé) ; V198.
- **Limites** : un format n'est « présent » (refus plutôt qu'absence) que si l'une de ses pages obligatoires est reconnue en entier : des pages du cabinet dont aucun repère complet n'est lisible
  sont ignorées sans rappel à côté d'une liasse lue, et une liasse dont tous les repères sont altérés est traitée comme absente (le cabinet seul est alors lu, toujours « à vérifier ») ; un cabinet seul partiel
  reçoit la phrase fixe « ni liasse ni pages reconnues » ; positions et largeurs des PDF fictifs calquées sur les seules abscisses de l'empreinte ; agencements compris ou non dans « Constructions » non distingués ; pourcentages non résolus (« percent ») ;
  rendu WPF non exécutable sous Linux ; rien n'est éprouvé sur un vrai PDF.
- **Cas à vérifier** : V189 à V199 (`docs/fiscal/a-verifier-simulateur.md`, « Cas de D59 »).

- **Amendement J40, étape 2 (2026-12-09) — reprise dans le module Location meublée, création du logement, version 0.38.0.** Bouton de l'onglet Biens renommé « Importer une liasse ou un bilan (PDF)… ».
  1. **Avec une liasse** : rien ne change (D56) ; les valeurs du cabinet restent de contrôle seul.
  2. **Cabinet seul** (fenêtre « Logement concerné par le bilan », confirmation « Ce bilan ne concerne que ce logement », non cochée par défaut ; toutes les valeurs « à vérifier » avec la réserve) :
     terrain brut → valeur d'origine de l'unique « Terrain (non amorti) » ; constructions brut → valeur d'origine de l'unique « Construction », **seulement si le logement n'a aucune immobilisation
     « Agencements, installations, travaux »** (la ligne d'un bilan peut regrouper la construction et ses agencements, structure de la 2054-SD, non tranché ; V200) ; dotations aux amortissements sur
     immobilisations de l'année N → « Dotation d'une année pleine » de la Construction, seulement si la période de la garde est lue et civile (01/01/2025 au 31/12/2025), la mise en service au plus tard le
     01/01/2025, le logement n'a qu'une immobilisation amortissable et aucun cumul de « Je n'ai pas la durée » n'est saisi (la ligne GA porte sur toutes les immobilisations ; V201) ; le cumul au 31/12/2024
     n'est **jamais** tiré du bilan (colonne des amortissements au 31/12/2025 ; rappel affiché ; V202). Conditions vérifiées dans l'ordre et motivées ; l'import n'écrit jamais la durée (D46).
  3. **Création du logement** (amende D56, J37b point 4 : le message préalable « aucun bien » avant le sélecteur de PDF est retiré, le paramètre reste disponible) : si le module n'a **aucun** logement,
     le choix propose « Nouveau logement » (présélectionné, seul choix) et une zone « Nom du nouveau logement » : nom saisi par l'utilisateur, jamais tiré du PDF, rogné, validé comme le libellé d'un bien
     (refus : phrase de blocage). Le logement est fabriqué par la même fabrique que le bouton d'ajout de l'onglet Biens et n'entre dans le module qu'après les confirmations, au moment de l'écriture
     (`ICibleImport.AvantEcriture`), et seulement si au moins une valeur est écrite ; « Annuler » ne crée rien. **Aucune immobilisation n'est créée** : ni la liasse ni les pages du cabinet ne listent les
     immobilisations une à une avec leur nature (constat de l'empreinte et de la fiche du 2026-12-09) ; la nature est toujours choisie par l'utilisateur. Sur un nouveau logement, seul le cumul de la
     liasse (570) est applicable ; sinon « Appliquer » reste gris avec une phrase qui dit quoi créer à la main (aucun logement vide n'est créé). Ordre des phrases de blocage : choix, nom, confirmation,
     aucune ligne applicable.
  4. **Confirmations** de chaque remplacement inchangées (D53) ; rien n'est écrit dans le foyer avant « Appliquer » ; fichier du foyer identique à la même saisie faite à la main (golden
     `golden-import-bilan-cabinet-g4.json`, foyer fictif G4 : 3 240 en 5NA comme la saisie manuelle).
  5. **Lignes 244 et 262 de la 2033-B « non trouvées » sur le bilan réel (retour de Broly du 2026-12-07)** : cause **non établie** (la page 20 n'est pas disponible). Piste : les pages du cabinet du même PDF
     impriment « Impôts, taxes, et versements assimilés » avec une virgule après « taxes » ; la normalisation garde les virgules internes, donc une 2033-B imprimée ainsi donnerait « libellé non trouvé » pour 244
     (comportement caractérisé par un test). Aucune piste pour 262. **Descripteur de la liasse inchangé** ; question à Broly (intitulé exact des lignes 244 et 262 de la page 20).
  6. Bouton « Reprendre dans le module IR » inchangé (option A du 2026-12-08). Version **0.38.0**.
  - **Limites** : un bilan de cabinet seul n'a aucune ligne applicable à un nouveau logement (immobilisations à créer d'abord) ; une ligne « Agencements » saisie bloque la reprise des constructions même si
    le cabinet les séparait ; période de la garde non lue : dotation non proposée ; rendu WPF de la zone du nom et des phrases non exécutable sous Linux ; rien n'est éprouvé sur un vrai PDF.
  - **Cas à vérifier** : V200 à V204.

### D59 — Ajout daté (2026-12-09, J53 étape 2a) : création des immobilisations à l'import de la liasse (D60 point 5), remarque une seule fois
**Amende le point 3 de l'amendement J40 étape 2** (« Aucune immobilisation n'est créée ») pour la **liasse** ; le bilan d'un cabinet seul reste sans création (les valeurs viennent de la 2033-C). Arbitrage de Broly (D60 point 5, « Ok reco ») ; fiche du verificateur-fiscal du 2026-12-09 ; consigne de Broly plus stricte que la fiche pour la construction (V240). Core, Regles, descripteurs publiés et golden inchangés.
1. **Deux cases** « Créer le terrain » et « Créer la construction » (bloc « Immobilisations à créer dans le logement » de la relecture, entre le choix du logement et les valeurs), **jamais cochées par défaut**, montrées seulement une fois le logement choisi et confirmé quand il n'a pas d'immobilisation de cette nature (nouveau logement compris) ; décochées dès que la confirmation tombe (changer de logement la retire). L'utilisateur choisit donc toujours la nature. Rien n'est créé avant « Appliquer » : les immobilisations sont fabriquées à l'ouverture de la relecture (fabrique de l'onglet Biens, `ModuleLmnp.CreerImmobilisation`) et ajoutées au logement par `ICibleImport.AvantEcriture` (qui reçoit désormais les champs écrits), après les confirmations, **seulement si une valeur du brouillon va être écrite** (case cochée mais ligne décochée : rien n'est créé) ; terrain d'abord, construction ensuite. « Annuler » ne crée rien.
2. **Terrain proposé** si 420 est lu et > 0, 422 et 424 lus à 0, 510 et 512 lus à 0 (un terrain n'est jamais amorti) ; sinon la case est remplacée par la raison (ligne nommée). **Construction proposée** si 430 est lu et > 0, 432 et 434 lus à 0 **et** (V240, consigne de Broly) aucune **autre** ligne d'immobilisation renseignée sur la 2033-C : amortissements 495, 500, 530, 540, 550, 560 ou dotations 497, 502, 532, 542, 552, 562 non nuls ou non lus (échec fermé) ; le message nomme les lignes par leur intitulé du descripteur et dit de créer ces immobilisations dans l'onglet Biens avec leur nature puis de relancer l'import, ou de saisir à la main. **Limite** : les lignes 400 à 416 et 440 à 486 du cadre I (valeurs brutes des autres immobilisations) ne sont pas lues par le descripteur v1 (rappel affiché).
3. **Rien n'est inventé** : l'immobilisation créée a pour libellé « Terrain » ou « Constructions », la nature de la case et la valeur lue ; **ni date de mise en service, ni durée, ni composants, ni quote-part**. Elle est « à compléter » : la saisie du module reste incomplète (aucun résultat, aucun contrôle de cumul, aucune reprise vers l'impôt sur le revenu) tant que ces champs sont vides ; l'écran le dit, une phrase par immobilisation créée (terrain : « Date de mise en service à saisir. » ; construction : date, durée, « Je n'ai pas la durée », découpage en composants du tableau du comptable) et une phrase d'effet. Le message « Saisie incomplète » du module nomme le logement, l'immobilisation et le champ manquant.
4. **Dotation 522 d'une construction créée (V237)** : proposée **non cochée** et « à vérifier » seulement si 520 > 0 (amortissements au début de l'exercice : mise en service antérieure), 526 < 436, 432 = 434 = 524 = 0 (aucun cumul de « Je n'ai pas la durée » n'existe sur une construction créée) ; elle ouvre « Je n'ai pas la durée » sans jamais remplir la durée (D46 : seul « Utiliser cette durée » le fait ; la dotation n'est pas enregistrée dans le fichier). Sinon : « Dotation non proposée : la date de mise en service de la construction créée n'est pas connue. Après l'avoir saisie, ouvrez « Je n'ai pas la durée » et saisissez la dotation de la ligne 522 de la liasse. » Mécanisme : `IChampImport.NonCocheeParDefaut`.
5. **Remarque triplée (constat de la recette 0.40.0) — cause confirmée par test** : `TextesImportLmnp.MotifNouveauLogement` était le motif de **chacune** des trois lignes liées à une immobilisation (420, 430, 522 ; aussi les trois lignes du cabinet) et chaque motif est affiché : trois occurrences (test rouge : « Expected: 1 Actual: 3 »). Désormais : un **motif court par ligne** (« Aucune immobilisation de nature « … » dans ce nouveau logement. Cochez « … » pour la créer avec cette valeur. », ou, sur un logement existant, le motif d'origine suivi de « Vous pouvez aussi cocher « … » ») et la **remarque longue une seule fois** (`RelectureImport.Remarques`, dans le bloc des immobilisations à créer), **seulement tant qu'elle reste vraie** (nouveau logement prêt, une ligne lue dépend d'une immobilisation absente dont la case n'est pas cochée) ; son texte mentionne les deux cases. Le rappel des frais d'acquisition ajoute : 430 est une valeur brute, saisir en plus les frais déjà incorporés les compterait deux fois.
6. **Écran (charte C1, C5, C7, C11)** : fenêtre ouverte à 980 × 580 au plus et bornée à la zone de travail (`SystemParameters.WorkArea`) ; zone défilante unique et barre du bas fixe inchangées ; « Appliquer » gris accompagné de sa phrase **et** d'une infobulle visible bouton inactif (`ShowOnDisabled`) ; `AutomationProperties.LiveSetting` sur la phrase de blocage, les raisons, les phrases à compléter et les remarques ; nom accessible sur chaque case ; vocabulaire de D60.
7. **Équivalence** : le fichier du foyer après import avec création est identique à la même saisie faite à la main (test d'équivalence ; golden `golden-import-bilan-cabinet-g4.json` non modifié).
- **Limites** : bilan d'un cabinet seul sans case de création (ses lignes disent d'ajouter les immobilisations, la remarque n'apparaît qu'une fois) ; une construction créée est toujours sans date ni durée ; lignes 400 à 416 et 440 à 486 non lues ; rendu WPF du bloc et de l'infobulle non exécutable sous Linux (structure du XAML contrôlée par test) ; rien n'est éprouvé sur un vrai PDF.
- **Cas à vérifier** : V236 à V240 (`docs/fiscal/a-verifier-simulateur.md`).

### D59 — Ajout daté (2026-12-09, J53 étape 3) : pages du cabinet aux montants rejetés, message à la place de contrôles muets (point 6)
**Complète le point 6** (chiffres sans correspondance Unicode ; « non établi sur le vrai PDF ») par le constat de la recette de l'empreinte format 5 : sur la page 4 du bilan réel, les polices ont une ToUnicode, 0 glyphe non résolu, et pourtant tous les montants sortent « ? ». Descripteur `bilan-cabinet-2026` v1 et golden inchangés ; Core, Regles non touchés.
1. **Détection (échec fermé)** : l'extraction signale les pages portant des caractères rejetés (`ExtractionMots.PagesCaracteresRejetes`, distinctes des glyphes non résolus). Les montants d'une page retenue du cabinet sont **illisibles** si cette page, dotée de postes (pas la garde), porte des caractères rejetés **et** qu'aucune de ses valeurs n'a été lue ; ou si les pages du cabinet sont reconnues sans aucune valeur (« aucune valeur reconnue ») alors que le PDF porte des caractères rejetés. Un caractère rejeté isolé (par exemple « ® ») sur une page dont les montants sont lus ne compte pas.
2. **Avec une liasse lue** : les valeurs de la liasse sont inchangées ; aucun contrôle croisé n'est fait ; les valeurs du cabinet ne sont pas ajoutées ; un rappel fixe (zone « À savoir avant d'appliquer ») : « Montants des pages du cabinet non lisibles dans ce PDF : les contrôles croisés avec le cabinet ne sont pas faits. Pour nous aider, produisez une empreinte anonymisée (menu Aide) et transmettez-la. » (charte C7 : dit quoi faire ; vocabulaire de D60). Une seule page illisible suffit à écarter les contrôles croisés (la phrase reste vraie).
3. **Cabinet seul** : refus `GlyphesIllisibles` par la phrase fixe « Montants des pages du cabinet non lisibles dans ce PDF : rien ne peut être importé, saisissez les montants à la main. Pour nous aider, produisez une empreinte anonymisée (menu Aide) et transmettez-la. » ; si seules certaines pages sont illisibles, le cabinet est lu comme avant (valeurs « non lues » sur ces pages), sans phrase.
4. **Rien n'est deviné** : aucune correspondance « zone d'usage privé vers chiffres » (voir D55, ajout du 2026-12-09). **Cas à vérifier** : V242.
- **Limites** : cause réelle non établie (attente d'une empreinte format 6) ; un cabinet reconnu dont les montants sont illisibles pour une autre raison, avec un caractère rejeté quelconque dans le PDF, reçoit la même phrase (l'action demandée, produire l'empreinte, reste la bonne) ; rendu WPF non exécutable sous Linux ; rien n'est éprouvé sur le vrai PDF.

### D59 — Ajout daté (2026-12-09, J53 étape 3, retouche après revue) : déclencheur resserré, phrase qui dit quoi faire, signe rejeté
- **Déclencheur** : « montants non lisibles » exige désormais, sur la page retenue sans valeur lue, un **jeton de montant aux caractères rejetés** : mot sans aucune lettre, d'au moins deux caractères, dont un au moins est rejeté (hors U+FFFD). Un caractère rejeté isolé (« ® », « ☐ », jeton d'un seul caractère) ou collé à un libellé ne déclenche rien. Même test pour le refus d'un cabinet seul « aucune valeur reconnue ».
- **Limite** : un montant réduit à un seul chiffre rejeté, seul dans son jeton, n'est pas reconnu comme tel ; une page où tous les montants seraient de ce type ne déclenche pas la phrase. Aucune zone de valeurs n'est calculée (le descripteur n'en porte pas pour ces pages).
- **Phrase** (charte C7) : elle ajoute « contrôlez à la main les montants du bilan du cabinet » ; la demande d'empreinte est conservée.
- **Signe rejeté** : un nombre négatif dont le signe ou les parenthèses sont rejetés n'est jamais lu positif (le jeton rejeté rend le montant non lisible ; test sur le fictif, parenthèses et trait d'union).

## D60 — Arbitrages d'ergonomie du cadrage J41 (§ 4.3 de `docs/cadrage-ergonomie.md`) — 2026-12-09
**Statut** : adoptée le 2026-12-09 (réponse de Broly « Ok reco » du 2026-12-09, consignée au jalon J51, étape 0). Les dix recommandations du § 4.3 sont retenues **telles qu'écrites** ; leur texte n'est
pas recopié ici et fait foi dans le cadrage. Aucun code, aucun test, aucun XAML, aucune version : les effets viennent avec les jalons J42 à J50 (§ 4.1), après la recette Windows de l'import.
1. Taille d'écran : **(a)**, 1000 × 600 au moins.
2. Point d'entrée : **(a)**, page d'accueil par tâches (variante A).
3. Vue experte : **(a)**, un bouton par module, libellé par l'action.
4. Import d'un document : **(a)** d'abord, **(b)** à revoir après la recette.
5. Immobilisations pendant l'import du bilan : **(a)**, deux cases cochées par l'utilisateur ; l'amendement de D59 sera écrit au jalon qui l'applique (J46).
6. Captures pour l'ergonome : **(b)** et **(a)** ponctuellement, précisé par Broly et claude.ai : les captures produites par `tools\publier-exe.ps1` sur le poste de Broly sont la **source principale**,
   celles de la CI de clôture un **complément**.
7. Agents : **(a)**, l'agent « ergonome » seul ; sa fiche est créée en J42, pas avant.
8. Mots de référence : **(a)** ; « bien » peut rester dans les aides qui citent la liasse.
9. Moment de J42 : **(a)**, après la recette groupée.
10. Bandeaux du haut : **(a)**, une seule ligne, mention légale permanente et non masquable.
- **Reste ouvert** : la résolution et la mise à l'échelle de l'écran de Broly (question préalable de l'arbitrage 1, § 4.4), qu'il donnera plus tard.

## D61 — Rattachement d'un enfant majeur : modèle, périmètre, prélèvement à la source, comparaison dans l'optimiseur (jalon J51) — 2026-12-09
**Statut** : adoptée le 2026-12-09 (consigne J51 de Broly). Lève l'écart de J9 (D24, « Écarté en v1 : rattachement d'un enfant majeur ou pension alimentaire ») et la mention « Hors v1 » de SPEC § 2 « Optimiseur (D24) ».
Millésime revenus 2025 / imposition 2026 **complété, non modifié** : aucun paramètre ni golden existant touché ; paramètres nouveaux dans un fichier nouveau `Millesimes/2025/rattachement.json` ; golden nouveaux
`simulateur-j51-*.json` (19, foyers fictifs, simulateur officiel consulté le 2026-12-09, jeu `tools/simulateur/foyers/rattachement.json`). Aucun écran, aucun XAML, aucun ViewModel d'écran ; version **0.39.0**.
- **Sources** (fiches du verificateur-fiscal du 2026-12-09) : CGI art. 6-3 (LEGIARTI000046197457), 196, 196 B (LEGIARTI000053542632, LF n° 2026-103 art. 4), 156 II 2° (LEGIARTI000054373682), 194, 204 C, 204 G, 204 M
  (LEGIARTI000048806572) ; BOFiP BOI-IR-LIQ-10-10-10-20-20140502 (§ 160, 170, 180, 420), BOI-IR-LIQ-10-10-20-20160229 (§ 100), BOI-IR-BASE-20-30-20-20-20200529 (§ 170, 220-250, 270),
  BOI-IR-PAS-20-20-20-20250507 (§ 30, § 60 et remarques), BOI-IR-PAS-20-20-10-20260407 (§ 10, 30, 60), BOI-IR-PAS-10-10-20-20230706 (§ 80) ; brochure pratique IR 2026, chapitres « Situation du foyer »
  (p. 77-83), « Charges déductibles » (p. 227-229), « Traitements et salaires » (p. 88), « Calcul de l'impôt » (p. 369-380).
- **Décisions (moteur)** :
  1. **Modèle** : `EnfantRattache` (célibataire sans enfant, case J ; marié ou pacsé, ou célibataire chargé de famille, case N), année de naissance, poursuite d'études, infirmité, revenus propres ; pour un marié,
     le conjoint (mêmes champs) ; petits-enfants à charge. Paramètre facultatif de `Foyer` (défaut vide) ; `SituationFoyer.EnfantsMajeursRattaches` porte le nombre J, contrôlé égal aux rattachés célibataires fournis.
  2. **Conditions** (CGI 6-3 ; BOFiP LIQ-10-10-20 § 100 ; brochure SF p. 82) : moins de 21 ans au 1er janvier de l'année des revenus, moins de 25 ans s'il poursuit ses études ; lues sur l'année de naissance
     (revenus 2025 : nés de 2004 à 2006, de 2000 à 2006 si étudiant). Né en 2007 : mineur au 1er janvier, case F ; célibataire infirme : à charge au titre de l'art. 196 (case F/G) ; marié : il suffit qu'un des
     conjoints remplisse la condition d'âge ou d'infirmité. Tout rattachement hors conditions est **refusé avec un motif** (`ArgumentException`), jamais calculé en silence. Service militaire non modélisé.
  3. **Case J** : majoration du quotient familial **identique à un enfant mineur** (BOFiP § 160 ; brochure), rang commun après les enfants à charge exclusive et **avant** la résidence alternée ; plafonnement
     général ou parent isolé ; ouvre la case T et maintient le quotient conjugal du veuf ; case L refusée. **Lecture littérale de 196 B (une demi-part par personne, même au 3e rang) écartée** : le simulateur
     donne 4 parts pour F = 2 + J = 1 (R05) et 3,5 parts pour F = 1, J = 1, H = 1 (R06).
  4. **Case N** : aucune part ; abattement de **6 855 € par personne prise en charge** (enfant, conjoint, petits-enfants) sur le revenu net global, après les seuils et l'abattement de l'art. 157 bis, jamais
     au-delà du revenu (plancher existant ; V212 ouvert). Petit-enfant en résidence alternée (6 855 / 2, arrondi non établi) : refusé « non pris en charge » (V213).
  5. **Revenus des rattachés** : revenus de l'année entière, colonne des personnes à charge, déduction de 10 % et abattement des pensions existants. Exonérations des art. 81 36° (5 405 €) et 81 bis
     (21 622 €) non codées : on saisit la fraction imposable.
  6. **Prélèvement à la source, art. 204 M** : les revenus des personnes à charge **et** des rattachés sont des revenus communs retenus pour moitié dans le taux du conjoint aux revenus les plus faibles, avec la
     moitié de l'abattement 196 B, et ne comptent pas pour le désigner (BOFiP PAS-20-20-20 § 30 et § 60). **Défaut antérieur à J51** pour les mineurs à charge avec revenus (1CJ) chez un couple, non couvert
     par les golden existants (V217) : correction tracée au CHANGELOG fiscal ; aucun golden existant ne change.
  7. **Pension alimentaire perçue (1AO)** : champ distinct `RevenusPersonne.PensionsAlimentairesPercues` ; impôt : catégorie et abattement des pensions ; PAS : revenu soumis à **acompte** pour son montant
     net imposable (CGI 204 C, 204 G 2-5°), hors retenue, au dénominateur du taux pour ce net (R13 : 5,6 %, 29 € par mois). Lectures retenues non établies : revenu personnel du bénéficiaire chez un couple
     (V218) ; refus si le plafond de l'abattement de 10 % du foyer est atteint avec une pension perçue (V219) ; aucun prélèvement social (V220).
  8. **Ancien combattant (case W, art. 195-1 f)** : refusé avec un enfant rattaché en J ou en N, comme avec un enfant à charge (brochure SF p. 77 et 79 : « si vous avez des enfants à charge ou rattachés ») ; V221.
- **Décisions (optimiseur)** :
  9. **Comparaison** `ComparaisonRattachement.Comparer`, séparée du classement des variantes (D24 inchangé) : pour un même enfant, A rattachement, B pension saisie déduite (B' : hypothèse « forfait
     d'hébergement », 4 075 €, × 2 pour un enfant marié ou pacsé, année entière seulement, désactivée par défaut), C aucun des deux. Total = total payé des parents + total payé de l'enfant imposé
     seul (même définition que D24) ; écart avec C ; options au total le plus bas citées toutes en cas d'égalité, sans verbe de conseil ; mention légale inchangée ; liste fixe « non pris en compte ».
  10. **Pension chez l'enfant** : imposée pour le montant **déduit** par les parents, lu dans le résultat du moteur (`DeductionsPensionsEnfantsMajeurs`), jamais recalculé (BOFiP BASE-20-30-20-20
     § 170, 270-280 : imposable « à raison de l'ensemble des sommes admises […] en déduction », forfait compris). Plafond doublé si le parent participe seul à l'entretien d'un enfant en case N.
  11. **Foyer propre de l'enfant** : célibataire C ; marié ou pacsé M avec son conjoint, pension portée par le déclarant 1 (V222) ; chargé de famille C avec case T et ses enfants (V223).
     Option refusée par le moteur (enfant non rattachable, V219…) : « non calculable » avec le motif. Aucune pension saisie : B non calculable.
  12. **Forfait d'hébergement** : paramètres `forfaitHebergementEnfantMajeur` (4 075) et `coefficientForfaitHebergementEnfantMarie` (2) dans `rattachement.json` (brochure CHG p. 228 ; BOFiP § 220-250),
     appliqués par Core (`ParametresRattachement.ForfaitHebergement`) ; prorata mensuel et doublement pour l'enfant chargé de famille non établis (V224).
- **Golden et champs non comparés** : les 19 golden J51 sont égaux au simulateur sur tous les champs comparés. Les champs non comparés sont **exactement ceux de la campagne J8** (`GoldenCampagneJ8Tests.NonCompares`),
  aucun ajouté. Parmi eux, `PERPPLAFTP` (plafond d'épargne retraite **des revenus 2026** des personnes à charge, 4 710 dans R01, R02, R02b, R04, R04b, R07, R14) : sortie prospective que le moteur ne calcule
  pas depuis J8 (il reçoit le plafond saisi, 6PS) ; elle n'entre dans aucune grandeur de l'impôt 2025 — l'impôt, le revenu imposable, le RFR et les taux de ces sept golden sont égaux au simulateur. Ce n'est
  donc pas une divergence de calcul. Définitions de comparateurs propres à J51 (ABSRE = 157 bis + 196 B, etc.) : `docs/state.md`, section J51.
- **Limites** : âge lu à l'année de naissance seulement ; bornes d'âge, condition de besoin et non-cumul rattachement / pension pour un même enfant non vérifiables au simulateur (aucun champ) ; CDHR avec
  personnes rattachées (V214) et enfant né le 1.1.2004 (V215) ouverts ; effets sur la réduction pour frais de scolarité, le crédit pour emploi à domicile et la taxe foncière non traités (saisies inchangées).
- **Cas à vérifier** : V205 à V224 (`docs/fiscal/a-verifier-simulateur.md`, « Cas de J51 (D61) »).

### D61 — Amendement J52 (2026-12-09) : case W avec enfant ou rattaché
- **Décision** : le refus de la case W (ancien combattant, art. 195-1 f) avec un enfant à charge ou rattaché est supprimé (refus F et H présent depuis J1, refus J ajouté en J51). Le foyer est accepté ; **seule la demi-part est exclue** (CGI art. 195, 1 : « n'ayant pas d'enfant à leur charge » ; art. 195, 5 : réintroduction pour c, d, d bis seulement ; brochure IR 2026, « Situation du foyer » p. 79). W est alors sans effet : ni demi-part, ni réduction complémentaire ; une ligne de trace à 0 l'indique. Constaté au simulateur officiel (W1b, W2b, W4b : résultat du témoin sans W).
- **Enfant marié rattaché (N) seul** : demi-part W et réduction complémentaire accordées, par alignement sur le simulateur (W3b : 1,5 part, impôt 2 690). **Divergence avec le BOFiP BOI-IR-LIQ-10-10-10-20-20140502 § 420** (les personnes rattachées de la case N ont la qualité d'enfant à charge sans majoration du quotient) qui donnerait W sans effet (5 659). Toute divergence avec le simulateur étant bloquante, le moteur suit le simulateur ; la lecture doctrinale est consignée en V225.
- **Inchangé** : couples (art. 195-6), refus de la case L avec enfant ou rattaché, millésime 2025 (aucun golden existant modifié).
- **Cas** : V221 fermé, V225.

### D61 — Amendement J52 (2026-12-09) — référence des 6 855 € (millésime 2025 publié)
- **Périmètre** : seule la chaîne de référence de `abattementRattachementParPersonne` (`rattachement.json`) et de `plafondPensionEnfantMajeur` (`deductions.json`) change ; la valeur 6 855 est inchangée, aucun calcul ni golden n'est modifié.
- **Référence exacte** : CGI art. 196 B, second alinéa, 1re phrase (LEGIARTI000053542632, en vigueur depuis le 2026-02-21) ; montant fixé par la loi n° 2026-103 du 19 février 2026 de finances pour 2026, art. 4, I, A (JORFARTI000053508182), applicable à l'IR dû au titre de 2025 selon l'art. 4, II, A.
- **Corrections** : identifiant BOFiP « BOI-IR-LIQ-10-10-20-20160229 § 420 » remplacé par « BOI-IR-LIQ-10-10-10-20-20140502 § 420 » (abattement) ; version de l'art. 156 II 2° citée : en vigueur depuis le 2026-07-01, consultée le 2026-12-09 (plafond).
- **Date de vérification** : celle du plafond est conservée (2026-11-28, date de vérification de la valeur) ; celle de l'abattement est 2026-12-09. Détail : `docs/fiscal/CHANGELOG-FISCAL.md`, entrée « J52, étape 0 — référence des 6 855 € corrigée ».

## D62 — J52 : millésime des revenus 2024 (imposition 2025) — 2026-12-09
**Statut** : adoptée.
- **Périmètre** : paramètres de l'impôt sur le revenu et du prélèvement à la source (`Millesimes/2024/`, 17 fichiers sourcés, brochure pratique IR 2025, CGI dans ses versions applicables aux revenus 2024, loi n° 2025-127, décret n° 2025-547, loi n° 2024-1039), vérifiés le 2026-12-09. **Hors périmètre** : taxe foncière (`TaxeFonciere(2024)` lève « millésime sans paramètres ») et module LMNP au réel.
- **Règles propres à 2024, portées par le millésime (jamais par un test d'année)** : CDHR sans objet (loi n° 2025-127 art. 10 IV A ; `RevenuCdhr` nul) ; location meublée à deux groupes (chambres d'hôtes et tourisme classé : 71 %, seuil 188 700 ; cas général : 50 %, seuil 77 700, minimum 305 par groupe) ; case 7UQ inexistante ; CSG du patrimoine à taux unique de 9,2 % (17,2 % au total, une seule ligne CSG-CRDS au simulateur) ; seuil du taux nul 28 792 € par part ; grilles du taux par défaut des 2025-01-01 et 2025-05-01 ; âges (157 bis : nés en 1959 ou avant ; rattachement : nés en 2003 ou après) dérivés de l'année des revenus.
- **Cas refusés pour 2024** : cases 5NH, 5NI, 5NK, 5NL et leurs équivalents 5O* et 5P* (2042 C PRO des revenus 2025 ; remplacées par 5ND et 5NW), 7UQ, données CDHR.
- **Golden** : 174 golden `Golden/2024/simulateur-j52-*` (simulateur officiel des revenus 2024, 2026-12-09) ; `docs/fiscal/campagne-j52.md`.
- **Correctifs du moteur valant pour le millésime 2025 publié** (le simulateur officiel des revenus 2025 les confirme ; aucun paramètre 2025 existant ni golden 2025 existant modifié) :
  1. **Seuil de 12 €** (CGI art. 1657, 2 ; BOI-IR-LIQ-20-20-40 § 60 ; V228) : total net à payer strictement entre 0 et 12 € non recouvré, restitutions sans seuil ; sondes AS7a, AS12a à AS12g (2024) et BS7 (2025) ; paramètre `seuilRecouvrementSolde` dans le **nouveau** `recouvrement.json` de 2024 et de 2025, complément au millésime publié (précédent : `rattachement.json`, J51). D21 est complétée : « aucun seuil de 8 € » reste vrai pour les restitutions.
  2. **Taux individualisé (CGI art. 204 M)** : l'impôt du conjoint faible inférieur à 61 € est ramené à 0 avant le calcul de son taux ; règle constatée au simulateur 2024 et 2026, sans texte (V226) ; cas AT04, ATA à ATC, BTA25.
  3. **Plafonnement du quotient familial** : somme des plafonds arrondie à l'euro (0,50 compté pour 1) avant soustraction (BOI-IR-LIQ-20-20-20 § 20 et exemple § 40), pas d'arrondi plafond par plafond ; cas AV51, AQ0 à AQ2, BQ0 à BQ2.
  4. **Tests existants retouchés avec l'autorisation de Broly (2026-12-09)** : dans `QuotientFamilialTests`, `Arrondi_unique_en_fin_et_non_double_arrondi_NON_SOURCE` et `Quart_de_part_plafond_moitie_de_celui_de_la_demi_part` attendent 23 896,52 au lieu de 23 897,02 pour la valeur intermédiaire (plafond 903,5 arrondi à 904 ; `ImpotBrut` inchangé, 23 897) ; `Millesime2024ParametresTests` (test de J52, non publié) compte 17 fichiers.
- **Autres constats** : `RECOMP` du simulateur = `IDRS2 − impôt avant décote` (vérifié sur 5 golden 2025 et 5 golden 2024) ; V227 (cumul des seuils de location meublée 2024) ouvert.
- **À compléter en passe 2c** : optimiseur, non-exposition à l'écran, version 0.40.0.

### D62 — Ajout daté (2026-12-09) : seuil de 12 €, rédaction du BOFiP et du CGI
- Écart de rédaction : le BOFiP BOI-IR-LIQ-20-20-40 § 60 écrit « sous réserve qu'il excède … 12 € » (12 € exactement non recouvré), le CGI art. 1657, 2 « inférieur à 12 € » (12 € recouvré). Le simulateur des revenus 2024 arbitre (AS12g : reste net 12 €, `IINET` 12) : seuil strict, conforme au CGI ; fiche BOFiP conservée hors dépôt (`/home/impotsource/bofip/j52/ir/BOI-IR-LIQ-20-20-40.txt`).

### D62 — Ajout daté (2026-12-09, passe 2c) : optimiseur, tests d'architecture des millésimes, non-exposition à l'écran, version 0.40.0
- **Optimiseur : aucune règle propre au millésime.** Il lit les `ParametresFoyer` qu'on lui passe. Preuve par `Millesime2024Tests` (Optimiseur.Tests, `FabriqueParametres.Foyer(2024)`) : la comparaison rattachement / pension / aucun des deux donne, pour les parents de AR02, AR10, AR11a, AR11b, AR11c et l'enfant de AR12a, AR12b, AR12c, un impôt égal sans tolérance à `IRTOTAL` du golden 2024 correspondant (5 600, 5 231, 3 653, 4 031, 3 653 ; enfant 0) ; la pension déduite saisie à 6 855 ou 8 000 est plafonnée à 6 794 (plafond 2024 lu dans le millésime) ; un second cas (effet marginal des dons) est égal au moteur 2024 et différent de 2025. Rouge par mutation temporaire (l'optimiseur remplaçant ses paramètres par `Foyer(2025)` : 5 tests sur 6 rouges), restauration vérifiée par `git diff` vide.
- **Tests d'architecture (`MillesimesTests`, Architecture.Tests)** : (a) aucune année littérale dans le code de Core et d'Optimiseur, par un petit analyseur lexical (`AnalyseurCode`, commentaires et littéraux de chaîne exclus) ; seule exception déclarée, les bornes de vraisemblance 2000 et 2100 de l'année des revenus (`ParametresReductionsCredits`, validation d'entrée, aucun millésime codé) ; (b) Presentation : liste blanche explicite des années littérales (trois constructeurs par défaut figés sur 2025 ; `AnneeOrigine5Ga` et `PremiereAnneeCinqGa` = 2015, année d'origine des déficits 5GA de la déclaration des revenus 2025 ; `PlafondObservations` = 2000, un nombre et non une année) et des appels de `FabriqueParametres` ; aucun `2024` en code dans Presentation et App, ni en XAML hors commentaires ; (c) Regles : dossiers 2024 et 2025 de même contenu (exceptions : `taxe-fonciere.json` et `taxe-fonciere-dispositifs.json` absents de 2024), chaque paramètre avec valeur, millésime cohérent avec le dossier (les fichiers de taxe foncière ajoutent « (taxe foncière N+1) »), référence non vide et date AAAA-MM-JJ valide (exception : la règle d'arrondi `bareme.json/arrondi`, sourcée sans valeur), chaque ressource incorporée du csproj correspondant à un fichier et réciproquement. Rouge prouvé par injection temporaire de constantes `2025`, `2024m`, d'un appel `Foyer(2024)` en Presentation, d'un `2024` en App, d'un millésime erroné et d'un fichier en trop dans Regles.
- **Non-exposition à l'écran** : l'interface n'a pas de sélecteur de millésime alimenté par Regles ; `MainViewModel` se construit par défaut sur `FabriqueParametres.Foyer(2025)` (de même `ModuleLmnp` sur `Lmnp(2025)`, `ModuleTaxeFonciere` sur `TaxeFonciere(2025)`). Test `MillesimeExposeTests` : `new MainViewModel().Millesime` vaut « Revenus 2025 — imposition 2026 » alors que `Foyer(2024)` existe et que le modèle de vue reçoit « Revenus 2024 — imposition 2025 » s'il le construit explicitement. Preuve du rouge : l'attendu du test est muté (« 2024 »), le test échoue, puis est restauré ; `MainViewModel` n'est pas muté. **Pas de marque « non exposé » dans Regles** : sans sélecteur automatique elle n'aurait aucun lecteur ; elle viendra avec le sélecteur. L'exposition du millésime 2024 est renvoyée à un jalon d'écran.
- **Version 0.40.0** : `Directory.Build.props` ; seule retouche d'un test existant : `CoquilleTests.La_version_est_0_40_0` (nom et attendu, imposés par la demande de version). Les commentaires XML de `MainViewModel`, `Coquille` et `InformationsApplication` citent encore 0.39.0 (exemples de texte, non lus).
- **Limite connue : références de la trace de Core sur des sources 2026 dans un calcul 2024.** Les libellés de référence portés par Core (constantes de traces) citent encore la brochure pratique IR 2026, des fiches 2033-NOT-SD 2026, la fiche du taux du simulateur 2026 et des consultations du simulateur au 2026-11-28, y compris quand le calcul est celui du millésime 2024 (les valeurs viennent bien du millésime 2024, seule la référence de trace est celle de 2025). Fichiers concernés : `ImpotFoyer`, `ReductionsCredits`, `RevenuImposable`, `PensionsAlimentaires`, `EpargneRetraite`, `ControleRattachement`, `Parts`, `SituationFoyer`, `Foyer`, `FoyerCategories`, `TauxPas`, `RegularisationPas`, `DeductionSalaires`, `CalculResultatLmnp`, `CalculAmortissementsLmnp`, `ImmobilisationsLmnp`. **Proposition pour un jalon ultérieur** : faire porter ces références par le millésime (une source par règle dans `Millesimes/N/`), Core ne gardant que les articles du CGI stables ; sans objet tant que le millésime 2024 n'est pas exposé à l'écran.

### D62 — Précision datée (2026-12-09, passe 2c) : mutation de l'optimiseur
- Mutation d'`Optimiser` et de `Comparer` (paramètres remplacés par `Foyer(2025)`) : 5 tests sur 6 rouges ; `Comparer` seul : 4 sur 6 (le test des dons et la présence des golden restent verts). Complète la ligne « À compléter en passe 2c » ci-dessus.

### D62 — Ajout daté (2026-12-09, J53 étape 0) : réserve sur le meublé de tourisme non classé des revenus 2024 levée
- Fiche du verificateur-fiscal du 2026-12-09 : pour les revenus 2024, l'art. 50-0 du CGI s'applique **de droit** dans sa rédaction antérieure à la loi n° 2023-1322 (loi n° 2024-1039 art. 7 III ; BOI-BIC-CHAMP-40-20-20260819 § 55) : aucun seuil ni abattement propres au meublé de tourisme non classé, qui relève du cas général (77 700 €, 50 %, minimum 305 €, cases 5ND et 5NW ; brochure pratique IR 2025 p. 165, 170, 171). Aucune option du contribuable, aucune case propre. Les « deux groupes » de la passe 2a sont confirmés. Au simulateur des revenus 2024 (2026-12-09) : `AL02` établit le taux de 50 % (et non 30 %) sur un montant de non classé déclaré en 5ND, `AL04` l'absence de seuil propre (abattement conservé au-delà de 77 700 €), `AL20` et `AL21` le minimum de 305 € ; `AL03` et `AL24` sont cohérents (50 %, minimum non déclenché). Aucun changement de code, de paramètre ni de golden. Détail et sources : `docs/fiscal/CHANGELOG-FISCAL.md`, entrée « J53, étape 0 ».

## D63 — Correctifs de la recette Windows de l'import (version 0.40.0, recette du 2026-12-09) : avis de taxe foncière lu par positions, immobilisations créées à l'import, empreinte format 6 (jalon J53) — 2026-12-09
**Statut** : adoptée le 2026-12-09 (consigne J53 de Broly). Amende D54, D55, D56, D57, D58 et D59 par les ajouts datés du même jour, qui font foi pour le détail ; ce qui n'est pas cité reste en vigueur. Aucune règle ni aucun paramètre fiscal ajouté ou modifié ; aucun golden modifié ; descripteurs publiés intacts (version 2 de l'avis de taxe foncière ajoutée) ; Core non touché ; fichier du foyer inchangé ; version **0.41.0**.
- **Constats de la recette** (vrais PDF de Broly, aucun montant transmis) : avis de taxe foncière refusé ; liasse : 4 valeurs affichées, une seule applicable, remarque triplée, lignes 244 et 262 de la 2033-B non lues ; pages du cabinet : montants « ? » ; avis des revenus 2025 : rien dans le module impôt sur le revenu, pris pour une panne.
- **Décisions** :
  1. **Avis de taxe foncière** (D57, ajouts J53) : cause établie : les intitulés du tableau ne sont pas dans la couche texte de l'avis réel ; le refus « aucun nombre n'a été lu » est la phrase fixe d'un refus d'identification. Descripteur `avis-taxe-fonciere-2026` **version 2** : identité ancrée sur le texte réel de la page 1 et sur la structure de la grille de la page 2 ; colonnes par abscisse (une colonne vide ne décale rien), rangées par ordre vertical ; millésime lu dans la date sous « à payer » ; tout est « à vérifier » ; les contrôles (base × taux, somme, cotisations + frais = montant de l'impôt, montant à payer) décident de ce qui est coché ; avis à plusieurs biens refusé ; refus D55 restreint aux lignes lues pour la seule page 1 de la version 2. La version 1 reste lue. Cas V229 à V235.
  2. **Immobilisations créées à l'import de la liasse** (D59, D56, ajouts J53 ; arbitrage D60 point 5) : cases « Créer le terrain » / « Créer la construction », non cochées par défaut ; rien d'inventé (immobilisation « à compléter ») ; garde-fous de la 2033-C (422, 424, 432, 434, 510, 512 ; construction seule bloquée si une autre ligne d'immobilisation est renseignée) ; 570 étendu à 495, 500, 530, 550 ; 432 ≠ 0 bloque 522 ; 522 d'une construction créée proposée non cochée sous conditions ; remarque des immobilisations affichée une seule fois et seulement si elle reste vraie. Cas V236 à V240.
  3. **2033-B, ligne 262** (D56, ajout J53) : code de ligne cherché sur une ligne voisine (7 points au plus) quand la ligne du libellé n'en porte aucun ; montant borné au code suivant ; toujours « à vérifier ». Ligne 244 : cause non reproduite, reste ouverte. Les contrôles « non vérifiables » nomment les lignes non lues (5 au plus). Cas V241.
  4. **Empreinte format 6** (D54, D55, ajouts J53) : par police, nombre de caractères rejetés et classes (catégorie Unicode et bloc), jamais un point de code ni une séquence. Pages du cabinet aux montants rejetés : **rien n'est deviné**, la relecture le dit (« Montants des pages du cabinet non lisibles dans ce PDF… »), cabinet seul refusé. Cas V242.
  5. **Avis de l'année** (D58, ajout J53) : phrase « Cet avis sert à vérifier : … » dans la relecture ; rappel fixe corrigé (il ne nie plus la proposition des parts).
- **Limites** : rien n'est éprouvé sur les vrais PDF (PDF fictifs à l'image des empreintes) ; rendu WPF non exécutable sous Linux ; la contre-recette de Broly (`docs/state.md`, J53) en décide.

## D64 — J42 : outillage de l'ergonomie (agent ergonome, charte en tests, captures) — 2026-12-09
**Statut** : adoptée le 2026-12-09 (consigne J42 à J50 de Broly ; cadrage J41, D60). Aucun écran, aucune règle fiscale ; version **0.42.0**.
- **Agent ergonome** : `.claude/agents/ergonome.md` (opus, lecture seule), d'après la fiche du cadrage § 3.4. Dans la session de J42 à J50, le type d'agent n'étant chargé qu'au démarrage, son rôle est joué par un agent généraliste (opus) qui lit cette fiche.
- **Charte en tests** (`tests/ImpotSource.Architecture.Tests/Charte/`) : règles C1 à C8, C10 à C12 et C14 lues dans le XAML (et, pour C8, dans les textes de Presentation). L'existant est figé par une **liste d'exceptions nommée et datée** (`ExceptionsCharte.cs`), chaque exception attribuée au jalon qui la lève (J43 à J49). Garde-fous : comparaison dans les deux sens (une exception devenue inutile échoue), plafonds par jalon comparés à l'égalité, échéance par version (une exception du jalon Jnn échoue dès la version 0.nn.0), aucun test vide. La liste est vide en 0.50.0.
- **Choix faits sans Broly** : C6 (états vides) levé en J46, C11 (lecteur d'écran) en J48, aucun jalon du cadrage ne les citant ; « bien » admis dans les textes du module Taxe foncière (sens juridique, la propriété taxée n'est pas toujours un logement), interdit en Location meublée et dans les fenêtres communes.
- **Captures** : `tools/captures` (WPF, hors `ImpotSource.Linux.slnf`, dans `ImpotSource.sln`), plan figé `PlanCaptures` (Presentation, testé sous Linux), lancé par `tools/publier-exe.ps1` **après** la fabrication de l'exécutable, dans un bloc qui ne peut ni l'empêcher ni changer le code de sortie ; une ligne « Captures : … » ; images dans `artifacts/captures` (ignoré par git), foyers fictifs du catalogue seulement. CI : envoi du dossier en artefact, `continue-on-error`, sans aucun push.
- **Limites** : rien de WPF n'a été exécuté (VM Linux) ; relectures d'import 29 à 32 non capturées (aucun PDF fictif d'avis, de liasse ni de bilan dans le dépôt) ; la recette du soir en décide.

## D65 — J43 : la fenêtre tient dans l'écran (version 0.43.0) — 2026-12-09
**Statut** : adoptée le 2026-12-09 (consigne J42 à J50 ; D60 arbitrages 1 et 10). Aucune règle fiscale.
- Fenêtre principale sans taille en dur : ouverture centrée à 90 % de la zone de travail de l'écran principal, au moins 1000 × 600 et jamais plus grande que la zone (`TailleOuverture`, Presentation, testée).
- Un seul bandeau en haut (nom et version, millésime, mention légale « simulation indicative… »), mention jamais masquée ni tronquée, renvoyée à la ligne si besoin ; bandeau d'exemple fictif inchangé.
- Colonnes qui coupaient la saisie retirées (libellé IR sans minimum 320, vue experte Taxe foncière proportionnelle, liste LMNP ramenée) ; fenêtres secondaires ≤ 960 × 580 ; aide Taxe foncière sans défilement borné ; empreinte renvoyée à la ligne.
- Charte : 10 exceptions de J43 levées (liste 141 → 131). Limite : rendu non vu sous Linux (recette du soir).

## D66 — J44 : tout bouton gris dit pourquoi (version 0.44.0) — 2026-12-09
**Statut** : adoptée le 2026-12-09 (consigne J42 à J50 ; cadrage C5 et C7). Aucune règle fiscale.
- Six boutons à état lié (import de la liasse, reprise dans l'impôt sur le revenu dans les deux vues, « Utiliser cette durée » dans les deux vues, « Utiliser cette base ») : infobulle visible bouton gris, jamais vide (l'action quand il est actif, la raison quand il est gris), aide pour le lecteur d'écran ; pour la reprise, la raison est aussi écrite sous le bouton.
- Phrases d'état et de blocage annoncées au lecteur d'écran (Polite ; Assertive pour le mot de passe et la protection) ; annonce levée par l'application quand le texte change.
- Aucun texte existant testé modifié ; reformulations proposées dans `docs/state.md` (J44). Charte : 40 exceptions levées (liste 131 → 91).

## D67 — J45 : le résultat reste visible sans défiler (version 0.45.0) — 2026-12-09
**Statut** : adoptée le 2026-12-09 (consigne J42 à J50 ; cadrage C2, C13). Aucune règle fiscale, aucun calcul nouveau.
- Dans les six vues (trois parcours, trois vues expertes), un bloc « chiffres clés » hors défilement en tête de la colonne de droite, au plus trois lignes : impôt net, taux de prélèvement, reste à payer ou remboursement ; résultat de la location meublée par personne ; total et montant à payer de la taxe foncière. Valeurs lues dans les résultats existants (`LignesEnTete`, `ChiffresCles`, `TotalAffiche`), jamais recalculées.
- Un seul défilement dessous (phrases puis détail) ; plafond des phrases du parcours supprimé ; le message d'état de l'impôt passe dans le bloc.
- Charte : 1 exception levée (liste 91 → 90) ; C13 se vérifie sur les captures du soir.

## D68 — J46 : import guidé dans la location meublée, un bouton d'import par module (version 0.46.0) — 2026-12-09
**Statut** : adoptée le 2026-12-09 (consigne J42 à J50 ; D60 arbitrage 4 (a)). Aucune règle fiscale ; logique d'import inchangée (aucun test d'import modifié).
- Les trois boutons d'import (avis d'impôt, liasse ou bilan, avis de taxe foncière) sont dans la barre de leur module, après la bascule de vue, identiques dans le parcours et la vue experte ; ils ne sont plus dans les pages. L'import de la liasse est donc accessible sans la vue experte. Les cases « Créer le terrain » / « Créer la construction » de J53 (D63) sont reprises telles quelles.
- Parcours Location meublée sans logement : une phrase renvoie au bouton d'import. Six états vides de la Location meublée disent quoi faire (C6).
- Avis d'impôt des revenus 2025 : la relecture dit que les valeurs cochées iront dans la Taxe foncière ; après « Appliquer », un message sous la barre de l'impôt sur le revenu le confirme.
- Charte : 9 exceptions levées (7 de J46, 2 de J47 ; liste 90 → 81).

## D69 — J47 : page d'accueil par tâches, étapes conseillées, report d'une exception de la revue (version 0.47.0) — 2026-12-10
**Statut** : adoptée le 2026-12-10 (consigne J47 ; D60 arbitrage 2 (a) ; cadrage § 3.2 variante A). Aucune règle fiscale, aucun calcul nouveau.
- L'application s'ouvre sur l'Accueil (premier élément de la barre latérale, `Coquille.ElementsBarre` = accueil, IR, LMNP, taxe foncière) ; `Coquille.Modules` reste la liste des trois modules. Six tâches, quatre étapes conseillées dont l'état est lu sur des propriétés existantes (jamais de calcul, jamais d'écriture dans le foyer) ; actualisation à l'activation de l'accueil et quand le document, l'état ou le résultat changent.
- « Importer mes documents » n'ouvre aucun sélecteur de fichier (l'import de la déclaration crée un nouveau foyer) : liste « Où importer », la déclaration en texte seul (menu Fichier), trois boutons « Aller au module … ». L'emplacement peut changer avec la recette.
- Style `ActionPrincipale` (gras, bordure de la couleur du bandeau, sans fond) sur l'action principale de huit écrans ; touches d'accès par constantes dérivées (« _ » + libellé) pour les trois imports, sans changer les textes testés ni le nom accessible.
- Report : l'exception C10c « Appliquer » de la revue de la déclaration (texte littéral testé par trois tests) passe de J47 à J48 (datée 2026-12-10), avec C10b et C8 de la même fenêtre. Plafonds : J47 0, J48 35, total 68. Aucune exception ajoutée.

### Ajout du 2026-12-10 (J47, retouche après l'ergonome) : « Appliquer » des fenêtres d'import sans touche d'accès
- Dans WPF, une touche d'accès peut se déclencher SANS Alt quand le focus est sur un contrôle qui ne prend pas de texte (case à cocher) : un « _Appliquer » pourrait appliquer un import sur une simple lettre tapée. Choix prudent de l'orchestrateur : le bouton « Appliquer » de `FenetreRelectureImport` et de `FenetreRevueImport` ne porte AUCUNE touche d'accès (`TextesRelecture.Appliquer` = « Appliquer », valeur d'avant J47 ; `LibelleAppliquer` supprimée).
- La règle C10c exige une touche d'accès sur chaque action principale SAUF ces deux boutons, dont elle exige au contraire l'absence de « _ » (test `Appliquer_des_fenetres_d_import_a_le_style_et_aucune_touche_d_acces`).
- L'exception C10c « FenetreRevueImport|SurAppliquer », reportée en J48 par la section précédente, devient inutile et est retirée. Plafonds : J47 0, J48 34, total 67.

## D70 — J48 : vocabulaire unique (version 0.48.0) — 2026-12-10
**Statut** : adoptée le 2026-12-10 (consigne J42 à J50 ; D60 arbitrage 8 (a)). Aucune règle fiscale, aucune logique changée.
- « logement » au lieu de « bien » en location meublée (« achat » pour la tolérance des petits achats), onglet « Logements » ; « impôt sur le revenu » au lieu de « module IR » ; « Relecture de l'import » pour toutes les fenêtres d'import ; sigles supprimés des libellés (« Location meublée », « Prélèvement à la source », « Revenu fiscal de référence ») ou développés (« valeur nette comptable (VNC) »). « bien » reste admis en taxe foncière et dans les aides qui citent la liasse.
- Règle C8 étendue aux libellés d'un mot (onglets) ; noms accessibles et niveaux de titre (C11) ; « Annuler » de la fenêtre de la déclaration n'est plus le bouton par défaut (C10, C14).
- Libellés d'import inchangés ; tests d'import retouchés sur leurs seuls libellés (8 lignes). Guide de la location meublée : mots en gras mis à jour, un ajout daté.
- Charte : 34 exceptions levées (liste 67 → 33, toutes au jalon J49).

## D71 — J49 : aide unifiée, un bouton de vue par module (version 0.49.0) — 2026-12-10
**Statut** : adoptée le 2026-12-10 (consigne J42 à J50 ; D60 arbitrage 3 (a) ; cadrage C10, C12). Aucune règle fiscale, aucun texte fiscal nouveau.
- Un seul geste « ? » partout : bouton à bascule d'un style commun qui déplie le texte sous le champ (parcours, vues expertes ; plus aucune fenêtre ouverte par « ? » en taxe foncière) ; aide par case dans la vue experte de l'impôt sur le revenu, reprise du parcours.
- Bascule de vue libellée par l'action (« Afficher toutes les cases » / « Revenir aux questions »), touches d'accès T et Q ; Échap ferme les fenêtres d'aide.
- Bouton « Ouvrir le guide » (location meublée, taxe foncière) ou « Ouvrir le glossaire » (impôt sur le revenu) dans la barre de chaque module ; guide de la taxe foncière embarqué tel quel.
- Charte : 33 dernières exceptions levées ; la liste est vide en 0.49.0.

## D72 — J50 : renvois cliquables entre écrans (version 0.50.0) — 2026-12-10
**Statut** : adoptée le 2026-12-10 (consigne J42 à J50 ; cadrage § 2.1 problème 9, § 3.2). Aucune règle fiscale, aucun texte affiché modifié.
- Une seule commande de navigation (`Coquille.Naviguer` : module, vue, onglet), validée entièrement avant tout effet ; la tâche « Comparer des options » de l'accueil passe par elle.
- Les renvois textuels du parcours deviennent des liens sur des segments existants : cases non demandées par le parcours de l'impôt sur le revenu (vue experte, onglet nommé), renvoi vers la location meublée (module ou onglet), renvois des parcours Location meublée (onglet « Logements ») et Taxe foncière (vue experte), module Impôt sur le revenu après une reprise réussie. Onglet actif de la Location meublée piloté par le modèle de vue.
- Restent en texte (arbitrage de l'ergonome, choix fait sans Broly) : la raison d'un bouton inactif et l'item des revenus de source étrangère du renvoi de la Location meublée.
- Fin de la série J42 à J50 : la liste d'exceptions de la charte est vide ; le rendu et le comportement réels restent à éprouver à la recette Windows.

## D73 — J54 : un seul bouton d'import par module qui reconnaît le document (partie 1, étape 1, correctif de la recette 0.50.0) — 2026-12-10
**Statut** : adoptée le 2026-12-10 (consigne J54 étape 1). Aucune règle fiscale, aucun paramètre, aucun calcul. Les parties 2 et 3 de D73 seront ajoutées aux étapes suivantes (intitulés « D73 — partie 2 », « D73 — partie 3 »). Version inchangée (0.50.0) : 0.51.0 à la dernière étape.

### D73 — partie 1 : le bouton d'import du module Impôt sur le revenu reconnaît la déclaration comme l'avis
- **Constat de la recette 0.50.0** : le bouton « Importer un avis d'impôt (PDF)… » ne passait à `ImporterDocumentAsync` que les descripteurs d'avis (depuis J39) : un PDF de déclaration donnait « Ce document n'est pas un avis d'impôt sur le revenu : aucun nombre n'a été lu. ». L'import de la déclaration n'existait que par le menu Fichier, qui remplaçait tout le foyer.
- **Un seul bouton par module** (D68) : le bouton du module Impôt sur le revenu s'appelle « Importer une déclaration ou un avis d'impôt (PDF)… » (constante, version « _ » d'accès, nom accessible sans « _ », infobulle et message « aucun foyer » accordés, comme « Importer une liasse ou un bilan (PDF)… »). Les noms techniques (`LibelleImporterAvis`, `ModuleIr.ImporterAvisAsync`, `PeutImporterAvis`, `InfobulleImporterAvis`) sont **conservés** (choix prudent : aucun renommage, aucune retouche de liaison XAML ; seul le libellé change).
- **Reconnaissance après le choix du PDF, sur une seule extraction** : une déclaration de revenus (titre « déclaration [en ligne] des revenus » et formulaire 2042, sans titre d'avis ; `AnalyseDeclaration.EstDeclaration`) va à l'analyse de la déclaration (revenus du millésime ou de l'année précédente, comme avant ; autre millésime refusé) ; tout autre document va à la lecture des avis (avis du millésime, avis de l'année précédente), qui garde ses relectures et ses refus. Chaque type ouvre son écran existant : la revue de la déclaration (`AfficherRevueImport`) pour la déclaration, la relecture de l'import pour l'avis.
- **Choix arrêté (le plus prudent) : la déclaration importée par ce chemin COMPLÈTE le foyer comme tout import de document (D53)**, au lieu de le remplacer :
  - seules les cases de l'impôt sur le revenu reprises par la revue sont écrites, avec les marques « à vérifier » d'avant (« année précédente, à vérifier » pour le millésime précédent ; aucune marque pour une ligne « reprise ») ; les cases absentes de la déclaration sont laissées telles quelles ;
  - **confirmation de chaque remplacement** d'une valeur renseignée par une valeur différente (`ConfirmerRemplacement`, comme `ImporterDocumentAsync`) : les confirmations d'abord, les écritures ensuite, un refus n'écrit pas ce champ ; une valeur déjà identique n'est ni confirmée, ni écrite, ni marquée ;
  - **une valeur encore égale à la valeur initiale du champ n'est pas tenue pour renseignée** (seule la situation de famille a une valeur initiale, « C ») : son remplacement n'est pas confirmé (sinon chaque import sur un foyer neuf demanderait de confirmer « C » en « M ») ;
  - les sections Location meublée et Taxe foncière, le chemin et la protection ne sont **pas** touchés ; **aucune confirmation d'abandon** (il n'y a plus d'abandon) ; l'indicateur « modifié » n'est levé que si une valeur est écrite ; la marque d'exemple est levée comme dans les autres imports ;
  - **situation de famille non lue** (D36) : laissée telle quelle si elle est renseignée (différente de sa valeur initiale) ; sinon (vide ou encore à « C ») vidée et marquée « À saisir », comme avant, pour que le calcul reste « Incomplet » au lieu de calculer en silence en célibataire. Conséquence assumée : une situation « C » que l'utilisateur avait choisie, si la déclaration importée ne la lit pas, redevient « À saisir » (visible, à ressaisir) ; l'alternative (laisser « C » en silence) calculerait faux sans le dire ;
  - aucun message de l'enveloppe J46 (« ce que l'avis a écrit dans la taxe foncière ») après une déclaration, même si un avis a été importé avant (`DocumentFoyer.DernierImportEstDeclaration`).
- **Le menu Fichier** reste (« Importer une déclaration ou un avis d'impôt (PDF)… », touche _d) et mène au **même chemin** que le bouton (`DocumentFoyer.ImporterDeclarationAsync` délègue au chemin unique, branché par la coquille : même message d'import compris) ; il reconnaît donc aussi un avis. Le titre du sélecteur de fichier, partagé par les trois imports, devient « Choisir le PDF à importer ».
- **Refus nommés sur les trois boutons** (IR, Location meublée `ImporterLiasseAsync`, Taxe foncière `ImporterAvisAsync`) : quand la lecture du bouton ne reconnaît pas le document (aucun repère d'identité), la **même extraction** est essayée contre la reconnaissance de la déclaration (boutons Location meublée et Taxe foncière) puis contre toutes les versions publiées des descripteurs des autres modules (`RegistreDescripteurs`) ; si l'identité d'un autre type est reconnue (même si son millésime serait refusé), le refus dit ce que c'est, dans quel module et par quel bouton l'importer, par exemple « Ce document est un avis de taxe foncière : importez-le dans le module Taxe foncière, par « Importer un avis de taxe foncière (PDF)… ». ». Cinq textes : déclaration de revenus, avis d'impôt sur le revenu, avis de taxe foncière, liasse fiscale 2033, bilan de cabinet. Motif `AutreFormulaire`. Plus jamais « aucun nombre n'a été lu » pour un document reconnu par un autre descripteur ; **un PDF inconnu garde le message actuel de chaque bouton** (y compris, pour le bouton de l'impôt sur le revenu, « Ce document n'est pas un avis d'impôt sur le revenu : aucun nombre n'a été lu. », conservé tel quel par consigne même s'il ne dit plus que la déclaration est aussi acceptée). Un refus de glyphes illisibles avant identification n'est pas nommé (choix prudent : jamais un type deviné). Le refus « avis d'impôt » de `AnalyseDeclaration` est accordé au nouveau libellé (il n'est plus atteint par le bouton unique, mais reste celui de l'analyse appelée seule).
- **Accueil** : la liste « Où importer » passe de quatre à trois emplacements (« La déclaration de revenus ou l'avis d'impôt sur le revenu » vers le module Impôt sur le revenu, la liasse ou le bilan, l'avis de taxe foncière) ; la déclaration n'est plus « menu Fichier, crée un nouveau foyer ».
- **Tests existants amendés (aucun supprimé sans trace)** : `ImportDeclarationDocumentTests` (comportement remplaçant : confirmation d'abandon avant le choix du PDF, remise à zéro de tous les champs, foyer devenu « Sans titre » sans chemin ni protection, marques du premier import effacées, situation vidée même renseignée : réécrits au comportement complément ; `Abandon_refuse_aucun_choix_de_pdf_et_viewmodel_inchange` **supprimé** : il n'y a plus de confirmation d'abandon à refuser) ; `CoquilleLmnpFichierTests` et `CoquilleTaxeFonciereFichierTests` (la déclaration ne remet plus les modules à vide : inversés) ; `OuvrirExempleTests` (confirmations de remplacement) ; `PdfFictifsTests`, `AnalyseDeclarationTests` (nouveau libellé, motifs du bouton unique) ; `ImportAvisImpotRevenuTests`, `ImportAvisTaxeFonciereTests`, `AiguillageBilanLmnpTests` (un « autre document » connu est désormais nommé : ces tests utilisent un PDF inconnu, la liasse et la déclaration étant couvertes par la matrice `RefusNommesParBoutonTests`) ; `AccueilTests`, `CharteJ47Tests`, `ImportAvisImpotRevenuAppTests`, `ImportAppTests` (libellés) ; `AiguillageBilanLmnpTests` et `RefusEtAiguillageAvisImpotRevenuTests` (le lecteur reçoit l'extraction au lieu des octets : mécanique). Les crochets d'essai `DocumentFoyer.Analyseur` et `LecteurDocument` reçoivent l'extraction (faite une seule fois) au lieu des octets.
- **Correspondance des noms de tests renommés ou supprimés (ajout daté du 2026-12-10, sur demande du validateur)** :
  - `Import/ImportDeclarationDocumentTests.cs` : `Appliquer_remet_d_abord_tous_les_champs_a_leur_valeur_initiale` → `Appliquer_complete_le_foyer_sans_remettre_a_zero_les_champs_absents_de_la_declaration`.
  - `Import/ImportDeclarationDocumentTests.cs` : `Le_document_devient_un_foyer_nouveau_non_enregistre_et_modifie` → `Le_foyer_garde_son_chemin_et_sa_protection_et_devient_modifie`.
  - `Import/ImportDeclarationDocumentTests.cs` : `La_confirmation_d_abandon_precede_le_choix_du_pdf` → `Aucune_confirmation_d_abandon_meme_si_le_foyer_est_modifie`.
  - `Import/ImportDeclarationDocumentTests.cs` : `Abandon_refuse_aucun_choix_de_pdf_et_viewmodel_inchange` → supprimé (plus de confirmation d'abandon à refuser).
  - `Import/ImportDeclarationDocumentTests.cs` : `L_avis_renvoie_a_la_commande_d_import_d_avis` → `Un_titre_d_avis_sans_repere_n_est_ni_une_declaration_ni_un_avis_reconnu_et_ne_renvoie_a_aucun_second_bouton` (le renvoi n'est plus atteint par le bouton unique).
  - `Import/ImportDeclarationDocumentTests.cs` : `Une_situation_non_lue_est_videe_marquee_a_saisir_et_le_calcul_reste_incomplet` → scindé en `Une_situation_non_lue_deja_renseignee_est_laissee_telle_quelle_et_les_montants_sont_appliques` et `Une_situation_non_lue_sur_un_foyer_a_la_situation_initiale_est_videe_marquee_a_saisir_et_le_calcul_reste_incomplet`.
  - `Import/ImportDeclarationDocumentTests.cs` : `Un_second_import_efface_les_marques_precedentes_meme_sans_changement_de_texte` → `Un_second_import_complete_le_premier_sans_effacer_ses_marques`.
  - `Modules/CoquilleLmnpFichierTests.cs` : `Importer_une_declaration_remet_aussi_le_module_LMNP_a_vide_et_le_document_est_modifie` → `Importer_une_declaration_laisse_le_module_LMNP_intact_et_le_document_est_modifie`.
  - `Modules/CoquilleTaxeFonciereFichierTests.cs` : `Importer_une_declaration_remet_aussi_le_module_taxe_fonciere_a_vide` → `Importer_une_declaration_laisse_le_module_taxe_fonciere_intact`.
- **Reste à la recette Windows** : rendu du bouton renommé, sélecteur de fichier, revue de la déclaration appliquée à un foyer existant (confirmations de remplacement dans la fenêtre réelle).

### D68 — Ajout daté (2026-12-10, J54 étape 1, voir D73) : le bouton d'import de chaque module reconnaît le document
Le bouton d'import du module Impôt sur le revenu devient « Importer une déclaration ou un avis d'impôt (PDF)… » : il reconnaît lui-même le document après le choix du PDF (déclaration, avis du millésime, avis de l'année précédente) ; les trois boutons refusent par un message nommé un PDF d'un autre type connu (module et bouton à utiliser). La déclaration importée par ce bouton complète le foyer (D53) ; le menu Fichier mène au même chemin. Le reste de D68 (emplacement des boutons dans la barre du module) est inchangé.

### D32 — Ajout daté (2026-12-10, J54 étape 1, voir D73) : l'import de la déclaration complète désormais le foyer
Le comportement **remplaçant** décrit plus haut (confirmation d'abandon avant le choix du PDF, remise à zéro de tous les champs, foyer « Sans titre » sans chemin ni protection, sections des autres modules vidées) est **remplacé** : la déclaration importée, par le bouton du module Impôt sur le revenu ou par le menu Fichier (même chemin), complète le foyer ouvert comme tout import de document (D53). Inchangés : le document visé, les cases reprises, la revue, les marques « à vérifier » / « année précédente, à vérifier », la situation « À saisir » (D36 ; laissée telle quelle si elle est renseignée), le refus des autres formulaires et des millésimes non admis.

### D73 — Ajout daté (2026-12-10, J54 étape 1, retouches après la revue)
- **Valeurs périmées** : la revue de la déclaration porte une consigne fixe, sans montant (`RevueImport.Consigne`, liée par la vue, qui n'écrit aucun texte) : « Vérifiez la liste ci-dessous avant d'appliquer. Rien n'est enregistré : les cases lues complètent votre foyer ouvert, à enregistrer ensuite. Les cases que cette déclaration ne contient pas ne sont pas modifiées : relisez-les après l'import. ». Elle remplace la phrase en dur de la fenêtre (« le foyer importé devient un nouveau foyer… »), devenue fausse ; le test de structure de la fenêtre (liste de textes en dur autorisés) est amendé en conséquence et un test verrouille la liaison. Charte inchangée, aucune exception.
- **Refus total** : la situation de famille non lue n'est vidée et marquée « À saisir » que si au moins une valeur est écrite (évaluation après les confirmations). Si l'utilisateur refuse tous les remplacements, rien ne change (comme « Annuler »), « modifié » reste bas.
- **Code inconnu** : choix retenu, le plus prudent : une ligne appliquée dont le code n'est ni dans `Champs` ni dans `ChampsVariantes` **lève une exception de programmation** (message fixe affiché, rien n'est écrit, car la levée précède toute confirmation et toute écriture) au lieu d'être ignorée en silence. Un test vérifie que tous les codes du catalogue de l'analyse existent comme champs et que la levée a lieu sans écriture.
- **Marque** : une ligne reprise remplace la marque « à vérifier » antérieure du champ.

## D73 — partie 2 (J54, étape 2a, passe a) : l'avis d'impôt de l'année pré-remplit la saisie de l'impôt sur le revenu, cases non cochées — 2026-12-10
**Statut** : adoptée le 2026-12-10 (consigne J54 étape 2, passe a). Complète D73 partie 1 et D58 sans les réécrire. Aucun paramètre ni golden modifié, aucun descripteur publié modifié (la version 3 de `avis-impot-revenu-2026` reste embarquée, intacte : les sections « detail » et « situation » existent déjà), Core non touché, version inchangée (0.50.0). Cas ouverts V243 à V252.

- **Constat** : le verificateur-fiscal a établi qu'**aucune source admise ne décrit la mise en page de l'avis** ; la correspondance ligne de l'avis ↔ case de la déclaration est « non sourcée ». Aucune ligne n'est donc « sans ambiguïté ».
- **Règle retenue** : les lignes défendables sont **proposées non cochées** (`ValeurLue.MotifNonProposee` non nul : jamais cochée par défaut, l'utilisateur peut cocher) avec une **phrase fixe sans montant** ; les autres sont montrées en contrôle seul (champ cible nul) ou ne sont pas proposées. Rien n'est écrit sans « Appliquer » ; le remplacement d'une valeur saisie est confirmé (D53) ; la marque est « importé, à vérifier ». Un avis des revenus 2024 ne propose rien de ces cases (reports comme avant).
- **Paramètres du millésime, jamais en dur dans la présentation** : `ParametresLectureAvis` (forfait de 10 % : `DeductionSalaires` de Core avec taux, arrondi, minimum limité aux salaires et plafond ; abattement du micro-BIC : `CalculLmnp` de Core ; montants 61, 153 et 183 du forfait de scolarité : `reductions-credits.json` ; parts : `Parts.Calculer`). Sans ces paramètres (lecture sans millésime, tests de l'adaptateur nus) rien du détail n'est proposé. `DocumentFoyer.LecteurDocument` les prend sur le thread de l'interface (le formulaire n'est pas touché depuis le thread de lecture).
- **Lecture du détail** : colonnes repérées par la **position de l'en-tête** de la ligne « Détail des revenus » (« Décl. 1 », « Décl. 2 », « Total ») ; la colonne intermédiaire n'est jamais lue ; un montant négatif est le nombre précédé d'un « - » séparé ou collé. Libellés : mots à gauche des colonnes, sans points de conduite ni virgules ; les libellés des **locations meublées** (« abattement » + « meublé… », « imposables » + « meublé… », « déficits » + « antérieurs » / « imputés ») sont **inventés** dans le PDF fictif (aucune source) et à calibrer sur un avis réel hors dépôt. Libellé en double, cellule à deux nombres ou illisible, colonne absente : rien n'est proposé (ligne d'ambiguïté pour « Salaires » en double).
- **Table finale ligne → case / motif** (telle que codée) :
  | Ligne de l'avis | Case | Proposition | Motif |
  |---|---|---|---|
  | Salaires D1 / D2 | 1AJ / 1BJ | non cochée | « Ce montant peut regrouper plusieurs cases de salaires (1AJ, 1AP, 1AA, 1GB, 1GF, 1AG, 1AF) ; vérifiez la case 1AJ sur votre déclaration. » ; D2 : « … plusieurs cases de salaires du déclarant 2 ; vérifiez la case 1BJ … » (aucun code voisin de 1BJ n'est sourcé : choix prudent) |
  | Déduction 10 % ou frais réels D1 / D2 (négatif) | 1AK / 1BK si la valeur absolue diffère du forfait recalculé ; sinon rien | non cochée | « La déduction diffère du forfait de 10 % calculé sur les salaires lus : des frais réels ont été déclarés ; vérifiez la case 1AK sur votre déclaration. » ; égal au forfait : contrôle seul « Déduction égale au forfait de 10 % … aucune case à saisir. » |
  | Salaires, pensions, rentes nettes D1 / D2 / Total | aucune | contrôle seul + contrôles arithmétiques | « Contrôle : salaires moins déduction. Un écart signale d'autres revenus (pensions, abattement) à saisir vous-même. » |
  | Location meublée (abattement négatif + imposables) | 5NI / 5OI (50 %), 5NH / 5OH (30 %) | non cochée ; jamais proposée (ligne non cochable) si le module Location meublée a un logement | « La catégorie (meublé de tourisme classé, non classé, autres, soumis aux contributions sociales) n'apparaît pas sur l'avis ; vérifiez la case 5NI sur votre déclaration. » ; sans correspondance (minimum, taux mixte) : contrôle seul « recettes » + « aucune case n'est proposée » ; logements : « Vos logements sont suivis dans le module Location meublée : … » |
  | Déficits LMNP antérieurs / imputés | aucune (jamais 5GA à 5GJ) | contrôle seul | « L'avis donne le total des déficits antérieurs, pas leur année d'origine ; les cases 5GA à 5GJ se remplissent depuis l'avis de l'année précédente ou la déclaration. » |
  | Forfait scolarité : nombre + montant | 7EA / 7EC / 7EF (cases non nulles) | non cochée ; non cochable si 0CH est saisi | « Le niveau d'études se déduit du montant de la réduction ; vérifiez les cases 7EA, 7EC et 7EF sur votre déclaration. » ; 0CH : « Un enfant en résidence alternée est saisi (case 0CH) : … » |
  | Retenue à la source (foyer) | aucune (8HV / 8IV) | contrôle seul | « Montant du foyer, sans répartition par déclarant ; les cases 8HV et 8IV se remplissent depuis la déclaration. » |
  | Avance sur réductions et crédits | 8EA | non cochée | « Avance de janvier déduite par l'avis ; vérifiez la case 8EA sur votre déclaration. » |
  | Lettre de situation | Situation | non cochée | « La lettre de situation est lue seule dans le cadre de la situation, sans intitulé lisible ; vérifiez la situation de famille sur votre déclaration. » |
  | Entier de la résidence exclusive | 0CF si les parts recalculées égalent les parts lues, sinon contrôle seul | non cochée | « Le nombre d'enfants est lu dans la rangée de valeurs du cadre de la situation, sans intitulé lisible, et confirmé par le nombre de parts recalculé ; vérifiez la case 0CF sur votre déclaration. » ; sinon « … le nombre de parts recalculé avec la situation et cet entier ne retrouve pas celui de l'avis : la case 0CF n'est pas proposée » |
  | Années de naissance, 1AS | jamais | rappel fixe : « Les années de naissance ne figurent pas sur l'avis : saisissez-les dans l'onglet Foyer. » | |
- **Choix prudents** : (1) une valeur textuelle (la lettre de situation) passe par `ValeurLue.TexteProposee` (la ligne montre « M » et le champ la valide : C, M, O, D, V) plutôt que par un nombre ; (2) le forfait de scolarité n'est proposé que si la ligne « Montant de la réduction d'impôt » suit **immédiatement** la ligne du nombre, si « Total des réductions » est strictement inférieur à « Impôt avant réductions » (colonne Total) et si le nombre d'enfants est la somme des colonnes des déclarants (1 + 1 dans le PDF fictif : à documenter, un avis réel peut l'imprimer autrement ; une colonne Total qui annonce un autre nombre : rien) ; la décomposition de 61 a + 153 b + 183 c n'est unique que jusqu'à 60 enfants (au-delà : rien) ; (3) le contrôle de bouclage (revenu brut global, revenu imposable) est renvoyé à la passe b (V250) ; (4) la valeur absolue est retenue pour 8EA et la retenue à la source ; (5) la situation initiale « C » d'un foyer neuf n'est pas confirmée avant remplacement (`IChampImport.EstValeurInitiale`, comme l'import de la déclaration) ; (6) les cases de location meublée et de scolarité sont inapplicables selon l'état du foyer par `Indisponible` (la ligne dit pourquoi), pas par une règle de l'adaptateur (qui ne connaît pas l'état du foyer).
- **Textes de l'écran et message amendés** : phrase de destination (« Les valeurs cochées seront écrites : le revenu fiscal de référence et le nombre de parts dans le module Taxe foncière …, les cases du détail des revenus, de la situation et des réductions dans le module Impôt sur le revenu. »), phrase d'usage de l'avis de l'année (les cases sont proposées, jamais cochées d'office), rappel de placement (« l'impôt net, l'impôt dû et les taux ne sont jamais écrits ») ; le message après « Appliquer » dit « Cases de l'impôt sur le revenu écrites, à vérifier. » quand des cases ont été écrites (comparaison d'un instantané du formulaire) ; les anciennes phrases sont inchangées sinon.
- **Tests existants amendés (dits)** : `ImportAvisImpotRevenuTests` (deux tests : les lignes affichées d'un avis 2025 comptent désormais les salaires du détail, non cochés ; phrase d'usage), `ComparaisonRfrAvisImpotRevenuTests` (rappel de placement), `ImportGuideJ46Tests` (phrase de destination). Aucun golden touché.
- **Reste (passes suivantes de J54)** : passe b (bouclage, V250), parties 2 et 3 de l'étape 2, version 0.51.0 à la dernière étape. À éprouver sous Windows : rendu de la relecture avec ces lignes, relecture sur un avis réel (libellés des locations meublées).

### D58 — Ajout daté (2026-12-10, J54 étape 2a, voir D73 partie 2) : l'avis du millésime propose des cases, non cochées
Le principe « l'avis du millésime ne remplit pas l'impôt sur le revenu » (D58, J39b) est **amendé** : l'avis des revenus du millésime propose désormais, depuis son détail des revenus et son cadre de la situation, des cases du module Impôt sur le revenu (1AJ, 1BJ, 1AK, 1BK, 5NI, 5NH, 5OI, 5OH, 7EA, 7EC, 7EF, 8EA, 0CF, situation), **toujours non cochées** et accompagnées d'une phrase fixe ; l'impôt net, l'impôt dû, les taux, la retenue à la source, les déficits (5GA à 5GJ) et les années de naissance ne sont jamais écrits. Le revenu fiscal de référence et le nombre de parts restent proposés à la taxe foncière (cochés, comparés au recalcul). L'avis des revenus précédents garde ses seuls reports. Cas V243 à V252.

### D73 — partie 2 : Ajout daté (2026-12-10, J54 étape 2a, retouche d'après l'empreinte de l'avis réel)
- **Trois écarts du PDF fictif avec l'avis réel, corrigés (lecture et PDF fictif)** : (1) un libellé peut tenir sur **deux lignes** avec le montant sur la seconde : la lecture joint au libellé d'une ligne celui de la ligne précédente sans montant (un renvoi de note surélevé seul n'est pas une ligne) et repère les lignes de location meublée par les seuls mots visibles ; les libellés inventés sont supprimés ; (2) la **colonne intermédiaire** (x ≈ 413 à 430) est lue : par l'en-tête « réduction » du tableau des réductions, sinon par l'intervalle entre la dernière colonne de déclarant et Total ; les déficits de location meublée et le montant du forfait de scolarité y sont lus (`Foyer()` : Total, puis intermédiaire, puis l'unique colonne de déclarant) ; (3) un montant préfixé de « * » est lu.
- **Location meublée, règle sur le rapport des montants** : la première ligne (mot masqué, abattement ou résultat déficitaire) ne propose 5NI / 5NH que si l'imposable est positif et si sa valeur absolue égale l'abattement recalculé (Core) sur imposable + valeur absolue, au-delà du minimum ; sinon contrôle seul avec la phrase « La nature de cette ligne (abattement ou déficit) n'est pas lisible sur l'avis : aucune case n'est proposée ; saisissez vos locations meublées dans le module Location meublée. ». Le code ne dépend pas du mot masqué (test).
- **Zone des libellés** : un mot appartient au libellé s'il commence à plus de 5 points avant l'en-tête « Décl. 1 » (au lieu de 30), pour que « … du foyer » d'un libellé long reste visible ; constante calibrée sur un seul avis, réserve.
- Le tableau « ligne → case / motif » de D73 partie 2 reste celui de l'entrée précédente, sauf la ligne des locations meublées (motif de l'absence de case : la phrase ci-dessus) et la source des colonnes (intermédiaire pour déficits et montant de scolarité).

### D73 — partie 2 : Ajout daté (2026-12-10, J54 étape 2a, dernière retouche) — libellé = tous les mots non numériques
Remplace la « zone des libellés » de l'ajout précédent (5 points avant « Décl. 1 ») : le libellé d'une ligne du détail est l'ensemble de ses mots qui ne sont pas un montant, quel que soit leur x ; un montant est un mot numérique situé dans une colonne (déclarant 1, déclarant 2, intermédiaire, Total), avec son signe « - » séparé ; les points de conduite et les renvois ne sont pas du libellé. Raison : sur l'avis réel, « imposables du foyer » chevauche la colonne Décl. 1.

### D73 — partie 2 : Ajout daté (2026-12-10, J54 étape 2, passe b) — contrôle de bouclage, avis de l'année précédente, textes
- **Contrôle de bouclage** (aide, ne bloque rien) : après « Appliquer » d'un avis des revenus du millésime, le revenu imposable recalculé par le module avec la saisie telle qu'elle est après l'écriture et l'impôt après quotient familial et décote, avant réductions et crédits (`ImpotApresDecote`) sont comparés, en égalité stricte, au « Revenu imposable » et à l'« Impôt avant réductions d'impôt » lus (colonne Total, lus comme contrôle seul, jamais saisis). **« Total de l'impôt sur le revenu net » et « impôt dû » ne sont jamais comparés (V187 ouvert).** Affichage : phrase fixe sans montant ajoutée au message après import du module (`TextesCibleImportAvisImpotRevenu.MessageApresImport`, même mécanisme ; la vue n'écrit aucun texte) : égalité, écart, ou **non évaluable** (variante choisie quand une valeur de l'avis n'a pas été lue ou que le module n'a pas de résultat, p. ex. foyer incomplet).
- **Quand le contrôle est affiché (choix)** : chaque fois que le message après import l'est, c'est-à-dire si au moins une valeur a été écrite ou si l'utilisateur a appliqué des valeurs déjà identiques ; donc aussi quand seul le revenu fiscal de référence est appliqué (aucune case de l'impôt sur le revenu cochée). Si rien n'est retenu ou si l'utilisateur annule, aucun message : « Appliquer sans rien retenir » ne se distingue pas de « Annuler » dans l'état actuel du document.
- **Avis de l'année précédente** : phrase fixe en tête de la relecture, années tirées du millésime : « Cet avis porte sur les revenus 2024 : seuls les reports (déficits des locations meublées, plafond d'épargne retraite) sont repris. Pour remplir vos revenus 2025, importez la déclaration ou l'avis 2026. » ; remplace la phrase précédente, placée en fin de rappels.
- **Textes accordés** : infobulle du bouton, phrase de destination, phrase d'usage (« Cet avis propose des cases : … » remplace « Cet avis sert à vérifier : … »), rappel de comparaison (`RappelComparaison`) disent que l'avis du millésime propose des cases non cochées à vérifier et qu'un contrôle de bouclage s'affiche après « Appliquer ». Aucun guide du module Impôt sur le revenu ne décrit cet import (vérifié par recherche) : rien à y mettre à jour.
- **Constat** : le foyer fictif donne l'égalité (68 000 ; 3 652) seulement avec 5GJ 1 000 saisi ; sans lui, écart (revenu imposable recalculé 69 000), ce qui est attendu et sert de test.
- **Proposition, non codée** : « reprise comme point de départ, sur demande explicite » d'un avis des revenus précédents : seulement la situation de famille et 0CF (si les parts se recalculent), chaque champ marqué « à vérifier » avec le motif « revenus 2024 », jamais aucun montant de revenu.

### D58 — Ajout daté complété (2026-12-10, J54 étape 2 passe b, voir D73 partie 2)
L'avis du millésime propose des cases (non cochées) **et** affiche, après « Appliquer », un contrôle de bouclage du revenu imposable et de l'impôt avant réductions ; l'impôt net et l'impôt dû restent lus sans comparaison (V187). L'avis des revenus précédents annonce en tête de relecture que seuls ses reports sont repris.

### D73 — partie 2 : Ajout daté (2026-12-10, J54 étape 2, après validation) — scolarité sans borne écrite en dur
La borne « au plus 60 enfants » est supprimée : la décomposition énumère toutes les décompositions (collège, lycée, supérieur) de somme égale au nombre lu avec les montants du millésime et n'en propose une que si elle est unique. Bornes : le nombre lu (donnée) ; un nombre non entier ou supérieur à la capacité d'un entier : rien. V250 : bouclage codé, V187 toujours ouvert.

## D73 — partie 3 (J54, étape 3) : la base de l'avis de taxe foncière remplit la question du parcours (« Revenu net cadastral ») — 2026-12-10
**Statut** : adoptée le 2026-12-10 (consigne J54 étape 3, constat de Broly sous Windows 0.50.0 ; fiche du verificateur-fiscal du 2026-12-10). Complète D73 parties 1 et 2, amende D57 (décision 3) et D63 sans les réécrire. Aucun paramètre fiscal, aucun descripteur publié, aucun golden modifié ; Core et Regles non touchés. Pas de changement de version.
- **Constat (debugger)** : après l'import de son avis, la question T2 du parcours (« Quelle est la base de la taxe foncière de ce bien (revenu net cadastral) ? », case `revenu-net`, champ « Revenu net cadastral » de la vue experte) restait vide, « Champ obligatoire ». Cause : la cible de l'import n'écrivait jamais le revenu net, par décision (D57 décision 3, V172). Les bases par colonne étaient bien lues. C'était le seul champ obligatoire resté vide.
- **Règle (fiche du verificateur-fiscal, vérifiée le 2026-12-10 ; sources : CGI art. 1388 et 1522 I et II ; BOI-IF-AUT-90-10-20240703 § 80, 320, 330 ; BOI-IF-TFB-10-60-20211220 ; BOI-IF-AUT-70 § 80, 160, 170 ; BOI-IF-TFB-10-55-30 § 20 ; BOI-IF-TFB-20-30 § 20 ; Légifrance non relu ce jour (403) : art. 1388 et 1522 I d'après la lecture du 2026-12-02)** : un poste **dérivé** « Revenu net cadastral (déduit des bases de l'avis) » est ajouté **en tête** de la relecture (champ cible `tf.revenuNet`, donc la question T2). On ne considère que les colonnes servies (une valeur lue sur le taux, la base ou la cotisation) ; colonne entièrement vide ignorée.
  | Cas | Proposition | Motif (phrase fixe) |
  |---|---|---|
  | (i-a) bases toutes égales et > 0, base TEOM et au moins une autre colonne lues, contrôles base × taux de chaque colonne servie réussis | **cochée**, « importé, à vérifier » | « Revenu net proposé : toutes les bases lues sur l'avis sont égales, y compris celle de la taxe d'enlèvement des ordures ménagères, établie d'après le revenu net (CGI art. 1522). Vérifiez-le sur l'avis. » |
  | (i-a) mais un contrôle base × taux non réussi | non cochée | « Valeur non cochée : le contrôle base × taux d'au moins une colonne n'est pas réussi, une base est peut-être mal lue. … » (formulation du développeur, comme D63 décision 6) |
  | (i-b) bases égales et > 0, sans base TEOM (ou TEOM seule) | non cochée | « Valeur non cochée : les bases lues sont égales, mais aucune base de la taxe d'enlèvement des ordures ménagères ne permet de le confirmer ; un abattement ou une exonération partielle appliqué à toutes les colonnes donnerait aussi des bases égales. Vérifiez le revenu net cadastral puis cochez la valeur ou saisissez-la à la main. » |
  | (ii) bases différentes | rien (ligne montrée sans valeur) | « Revenu net non proposé : les bases de l'avis ne sont pas toutes égales. Une exonération ou un abattement propre à une collectivité (construction nouvelle, délibération) réduit la base de sa colonne, et la base des ordures ménagères peut être plafonnée : aucune base ne peut être retenue sans deviner. Le revenu net cadastral est la moitié de la valeur locative cadastrale du bien (CGI art. 1388) : saisissez-le, ou utilisez « J'ai la valeur locative cadastrale ». » (libellé de la zone vérifié dans le module) |
  | toutes les bases à 0 | rien | « Revenu net non proposé : toutes les bases lues valent 0 (bien exonéré pour toutes les collectivités) ; le revenu net du bien ne se lit pas sur cet avis. Saisissez-le à la main. » |
  | base illisible, ambiguë ou négative dans une colonne servie | rien | **choix du développeur** (doute = prudence, cas non couvert par la fiche mot pour mot) : « Revenu net non proposé : la base d'au moins une colonne de l'avis n'a pas pu être lue ; aucune base ne peut être retenue sans deviner. … » |
  | aucune colonne servie | aucune ligne | (rien à dire : aucune base n'a été lue) |
- **Avis à plusieurs biens** : détecté aujourd'hui par le moteur de lecture (motif `PlusieursBiens`, D57 décision 2 : plus d'un bloc « Adresse » portant des valeurs) et **refusé en bloc** avant toute relecture ; la règle ne voit donc jamais qu'un bien. Elle reste sûre en second rideau : des bases différentes entre biens ne proposeraient rien.
- **Où est le code** : `LectureAvisTaxeFonciere.DeduireRevenuNet` (valeurs et contrôles de l'avis adapté) ; la **lecture pure** (`Lire`, `Adapter`, `LireDocument`) **ne porte pas** le poste (les valeurs lues, figées par le golden de l'avis, restent celles du document) ; la cible `CibleImportTaxeFonciere` l'expose par le nouveau crochet `ICibleImport.LignesDerivees`, que `RelectureImport` place en tête de `Lignes`. Aucune règle fiscale dupliquée : la règle ne fait que comparer des nombres lus ; aucun taux, plafond ni abattement.
- **Recalcul de comparaison (`Recalculer`)** : le revenu net proposé **cochée** est écrit dans la copie de travail (il est retenu par défaut, comme à l'écriture) ; proposé non coché, il n'est pas utilisé (le recalcul reste « non évaluable, saisissez le revenu net » sans revenu net saisi). Le comparatif est calculé une fois à l'ouverture (V173) : décocher la ligne ensuite ne le recalcule pas.
- **Remplacement d'un revenu net déjà saisi** : confirmation par le mécanisme existant (D53) ; valeur identique : ni confirmée, ni écrite, ni marquée.
- **Reste à saisir** : (a) la relecture porte **en tête** le rappel « Le revenu net cadastral reste à saisir : l'avis n'en propose aucune valeur … » quand rien n'est proposé et que le champ du module est vide ; (b) après « Appliquer » (ou valeurs déjà identiques), si le champ « Revenu net cadastral » est resté vide, l'écran du module le dit par une phrase fixe (`ModuleTaxeFonciere.MessageImport`, sur le modèle de `ModuleIr.DefinirMessageImport` ; la vue `VueCadreTaxeFonciere` ne fait que lier le texte) ; effacé au nouvel import et au changement de foyer ; pas de message pour « Annuler » ni pour un refus. Cas (i-b) non coché : le message s'applique aussi (champ vide).
- **Rappel fixe reformulé** : « Le revenu net de l'article 1388 n'est pas lu tel quel sur l'avis : il est proposé d'après les bases par colonne quand elles sont toutes égales, jamais deviné sinon ; … ».
- **Parcours et aides** : la question T2 (libellé inchangé) gagne dans son aide « Sur l'avis de taxe foncière, à la deuxième page, ligne des bases : si toutes les bases sont égales, c'est en principe le revenu net cadastral. Vous pouvez aussi importer l'avis par « Importer un avis de taxe foncière (PDF)… », en haut. » ; **écart avec la formulation demandée (« page 2 »)** : le test de charte « aucun chiffre en dur dans les sources du parcours » (et celui des aides de questions sans chiffre) interdit un chiffre, sans exception ajoutée : « page 2 » devient « à la deuxième page » dans le parcours. L'aide « ? » du champ (`AideChampsTaxeFonciere.RevenuNet`, donc le guide de la fenêtre d'aide) porte la phrase demandée mot pour mot (« … page 2, la ligne des bases … »), raccourcie ailleurs pour rester sous les 800 caractères. **Écart assumé avec D48** (aides en termes génériques, sans intitulés de l'avis) : à la demande explicite de Broly, ces deux textes disent où lire le chiffre ; les aides des autres champs restent génériques. Aucun montant.
- **Tests existants amendés (nom d'origine → nouveau, ou assertions)** : `ImportAvisTaxeFonciereTests` : `L_import_ne_touche_jamais_le_revenu_net_les_frais_la_part_incitative_…` → `L_import_ne_touche_jamais_les_frais_la_part_incitative_…` (le revenu net saisi vaut déjà la valeur proposée : ni remplacé ni marqué) ; `Sans_revenu_net_le_recalcul_est_non_evaluable_…` (cité par V172) → `Sans_revenu_net_saisi_ni_propose_le_recalcul_est_non_evaluable_…` (avis à bases inégales) ; `Quand_le_module_refuse_le_recalcul_…` (bases inégales, sinon le revenu net proposé remplace le revenu net saisi dans la copie) ; `La_marque_est_visible_dans_le_parcours_par_questions_…` (assertion conservée, motif dit : bases inégales) ; `Les_rappels_disent_…` (texte du rappel reformulé) ; `La_relecture_porte_le_titre_…` (21 lignes affichées, 26 au total : la ligne dérivée). `ParcoursTfStructureTests` (T2, aide du rapport : texte amendé, dit ici) ; `ModuleTaxeFonciereAideTests` (l'aide du revenu net ne dit plus « ne sont pas reproduits » : assertion remplacée ; l'aide de la base de la commune garde la sienne). **Aucune exception ajoutée aux tests de charte D64–D72.**
- **Test de capture** (debugger, rouge puis vert) : `ImportAvisTaxeFonciereBaseDuBienTests` (+ 17 tests : cas A, B, C de la fiche, (i-b), bases à 0, contrôle en échec, comparatif, remplacement, message du module, aides). **Défaut secondaire corrigé** : le rappel « Des caractères illisibles figurent sur la page 1, hors des lignes lues : ils ont été ignorés. » s'affichait deux fois (une fois par la cible, une fois par l'écran qui ajoute les rappels du document) ; la cible ne reprend plus les rappels du document.
- **Cas à vérifier** : V253 (`docs/fiscal/a-verifier-simulateur.md`) ; V172 amendé.
- **Limites** : jamais éprouvé sur un avis réel (PDF fictifs à l'image de l'empreinte) ; point d'attention non vérifié, hors de cette étape : un abattement de maintien (D49) appliqué à une base imprimée **déjà** abattue serait compté deux fois par le recalcul si le revenu net proposé vient de bases déjà réduites.

### D57 — Ajout daté (2026-12-10, J54 étape 3, voir D73 partie 3) : décision 3 amendée
La décision d'origine « le revenu net de l'art. 1388 n'est jamais importé » est **amendée** : l'import propose désormais le revenu net cadastral **déduit des bases par colonne** (poste dérivé de la relecture, règle de D73 partie 3), coché seulement si toutes les bases sont égales, y compris celle des ordures ménagères, et si les contrôles base × taux réussissent ; jamais deviné autrement. Les autres éléments « jamais écrits » (frais de gestion par catégorie, part incitative, taxe additionnelle d'Île-de-France, situation) restent inchangés. Aucun descripteur publié modifié.

### D63 — Ajout daté (2026-12-10, J54 étape 3, voir D73 partie 3) : décision 1 complétée
La décision 6 de la lecture par positions (« valeur non cochée si un contrôle échoue ») s'applique au revenu net dérivé : proposé non coché si un contrôle base × taux est en échec ou si la base des ordures ménagères manque (cas (i-b)). La relecture de l'avis ne porte plus deux fois le rappel des caractères illisibles.

### D73 — partie 3 : Ajout daté (2026-12-10, J54 étape 3, retouches après la revue)
- **Message du module** : il disparaît dès que « Revenu net cadastral » n'est plus vide (saisie à la main après l'import), à la notification de modification du module.
- **Comparatif au recalcul** : choix **le plus simple** : le détail de chacun des trois comparatifs dit, en phrase fixe, « calculé avec le revenu net proposé, s'il est coché à l'ouverture » quand le revenu net proposé coché l'a utilisé. Le recalcul à la décoche (`LierLignesRetenues`) n'est **pas** fait : le comparatif reste calculé une fois à l'ouverture (V173).
- **Question T2 : indication visible** : constat : le texte d'aide d'une question (`Question.Aide`) n'est visible que derrière le « ? » (et en infobulle) dans les gabarits des parcours. Ajout du plus petit mécanisme : `DefinitionQuestion.Indication` / `Question.Indication` et `AIndication` (vide par défaut), un `TextBlock` sous le texte de la question dans `VueParcoursTaxeFonciere.xaml` ; seule T2 en porte une (« Sur l'avis de taxe foncière, à la deuxième page, ligne des bases : … en haut. »), reprise aussi dans son aide. Aucune exception aux tests de charte.
- **V172 / V253** : lignes « Statut » et « Test » de V172 restaurées à l'identique, nouvelles valeurs en ajout daté ; V253 précise que « page 2, ligne des bases » décrit la mise en page relevée par Broly, sans source admise.

## D73 — partie 4 (J54, étape 4) : relecture de la liasse, phrase de bilan près de « Appliquer », cases « Créer … » laissées décochées, niveaux de titre, finition du jalon (version 0.51.0) — 2026-12-10
**Statut** : adoptée le 2026-12-10 (consigne J54 étape 4 et finition). Complète D73 parties 1 à 3, D59 (ajout J53) et D68 sans les réécrire. Aucune règle fiscale, aucun paramètre, aucun golden modifié, Core non touché, fichier du foyer inchangé. Version **0.51.0**.

1. **Constat** : Broly n'a pas vu les cases « Créer le terrain » / « Créer la construction » de la relecture de la liasse. L'ergonome a établi que les cases sont **déjà** juste sous le choix du logement (`BlocCreations`, test `FenetreRelectureStructureTests`) ; la cause principale est que « Appliquer » devient actif dès qu'une ligne est retenue, sans que rien ne dise que des valeurs ne seront pas écrites.
2. **Changement unique retenu** : une **phrase de bilan** dans la barre du bas de `FenetreRelectureImport.xaml` (après la phrase de blocage, avant les boutons, hors de la zone défilante, toujours visible quand « Appliquer » est actif ; mêmes attributs d'accessibilité que la phrase de blocage, sans style d'erreur). `RelectureImport.PhraseBilan` (null si `!PeutAppliquer` ; la phrase de blocage garde seule la parole alors) et `APhraseBilan`, notifiées à chaque changement de ligne ou de case. Texte fixe, **sans montant**, produit par `TextesRelecture.PhraseBilan` : « À « Appliquer », 12 valeurs seront reprises. » ; avec des lignes non écrites, « … ; 4 ne le seront pas (lignes décochées, non trouvées ou non applicables à ce logement : voir la colonne « Remarque »). » (sans choix de logement : « lignes décochées ou non trouvées ») ; avec des cases proposées non cochées, elles sont nommées par leur libellé : « … ; 4 ne le seront pas. Cases « Créer le terrain » et « Créer la construction » non cochées (ci-dessus) : cochez-les pour reprendre les valeurs qui en dépendent. » (singulier si une seule). Accord singulier/pluriel testé.
3. **Cases : restent décochées par défaut** (l'ergonome est contre l'inverse ; D59 point 1 : rien n'est créé sans geste ; le verificateur-fiscal n'a **pas** été consulté sur l'inverse). Le bilan rend la décision visible sans la changer.
4. **Écart de charte C11 relevé par l'ergonome** : les trois titres de section de la fenêtre (titre du choix, `TitreCreations`, `TitreRappels`) portent `AutomationProperties.HeadingLevel="Level3"` ; test d'architecture. **Aucune exception ajoutée** à la charte D64–D72 (liste vide).
5. **Revue de la déclaration (`FenetreRevueImport`)** : même défaut ? **Non** : sa fenêtre est en lecture seule, sans case de création ni ligne cochable ; « Appliquer » y écrit tout ce qu'elle montre. Non touchée.
6. **Retouches de l'étape 3 (reviewer)** : (a) l'aide « ? » de la question T2 ne répète plus l'indication toujours visible : elle garde la définition (valeur locative cadastrale diminuée de la déduction légale) et le renvoi à la vue experte ; deux tests amendés (`ParcoursTfStructureTests` : texte de l'aide du rapport sans l'indication, qui reste testée dans `ImportAvisTaxeFonciereBaseDuBienTests`) ; (b) **test d'architecture** `IndicationsParcoursAppTests` : échoue si une question d'un parcours (impôt sur le revenu, location meublée, taxe foncière) porte une `Indication` sans que le gabarit de question de sa vue lie `Indication` (seul le gabarit de la taxe foncière le fait) ; rouge prouvé en ajoutant temporairement une indication à la question F2 du parcours de l'impôt sur le revenu (échec : « VueParcoursIr.xaml : le gabarit de question ne lie pas Indication (questions : F2) »), puis retrait.
7bis. **Tests existants amendés** : `tests/ImpotSource.Presentation.Tests/Import/Relecture/ImportAvisTaxeFonciereBaseDuBienTests.cs` : `La_question_du_revenu_net_dit_ou_lire_le_chiffre_et_qu_on_peut_importer_l_avis` → `La_question_du_revenu_net_dit_ou_lire_le_chiffre_et_qu_on_peut_importer_l_avis_par_son_indication_visible` ; raison : l'indication n'est plus reprise dans l'aide, le test lit désormais `Question.Indication` (et non `Question.Aide`). Même fichier, test ajouté : `L_aide_du_point_d_interrogation_de_la_question_ne_repete_pas_l_indication_toujours_visible_et_garde_la_definition_et_le_renvoi_a_la_vue_experte`. `ParcoursTfStructureTests.cs` : données du test `Le_texte_et_l_aide_de_chaque_question_sont_ceux_du_rapport_mot_pour_mot` (aide de T2 sans l'indication), nom inchangé.
7. **Finition** : version 0.51.0 (`Directory.Build.props`, test de version de `CoquilleTests`, commentaire de la garde des exceptions de charte) ; SPEC, guides (taxe foncière, location meublée), CHANGELOG-FISCAL (aucune règle nouvelle hors les lectures V243 à V253), `docs/state.md` (section J54 et recette de quatre gestes).
8. **À éprouver sous Windows** : rendu de la phrase de bilan (hauteur de la barre du bas à 580 de hauteur de fenêtre, retour à la ligne), annonce au lecteur d'écran, niveau de titre.

### D59 — Ajout daté (2026-12-10, J54 étape 4, voir D73 partie 4) : cases « Créer … » confirmées décochées
Les cases « Créer le terrain » et « Créer la construction » restent **décochées par défaut** (point 1 de D59 inchangé). Une phrase de bilan près de « Appliquer » dit combien de valeurs seront reprises et nomme les cases non cochées qui en retiennent.

### D68 — Ajout daté (2026-12-10, J54 étape 4, voir D73 partie 4)
Rien à changer à l'emplacement des boutons d'import (un par module, dans la barre du module) ; la relecture qui suit le choix du PDF affiche désormais la phrase de bilan près de « Appliquer ».

### D73 — partie 4 : Ajout daté (2026-12-10, J54 étape 4, retouches après la revue) — « reprises » et non « écrites »
- **Exactitude du verbe** : la phrase de bilan dit « seront reprises » / « sera reprise » (et non « écrites ») : une ligne cochée dont la valeur est identique à celle du foyer, ou dont le remplacement est refusé à la confirmation, n'est pas écrite. « Ne le seront pas » reste et renvoie à « reprises ». **Limite connue** : le décompte est celui des lignes cochées, calculé avant « Appliquer » ; il ne prévoit ni les valeurs identiques ni les refus de confirmation (le message qui suit « Appliquer » dit ce qui a été écrit).
- **Tests non tautologiques** : deux tests de `PhraseBilanRelectureTests` écrivent les comptes en dur, justifiés en commentaire (liasse fictive : 1 reprise et 3 non reprises, puis 3 et 1 après les deux cases ; avis fictif 2024 : 12 reprises, aucune non reprise) ; la formule du code n'est plus recopiée dans les assertions.

### D73 — partie 2 : Ajout daté (2026-12-10, J55 étape 1, voir D74) — en-tête repéré par un mot masqué deviné
La phrase de D73 partie 2 « colonnes repérées par la position de l'en-tête (« Décl. 1 », « Décl. 2 », « Total ») » est **amendée** : le mot de l'en-tête des déclarants (« Décl. ») est masqué dans l'empreinte de l'avis réel et avait été deviné ; sur l'avis réel il diffère, l'en-tête n'était pas repéré et le détail des revenus ne donnait rien, sans rien dire. Les colonnes sont désormais ancrées sans lire ce mot, les libellés exigent seulement des mots visibles et chaque ligne attendue est proposée ou dite (D74). Les règles de proposition du tableau de D73 partie 2 (non cochées, motif fixe) sont inchangées.

## D74 — J55 : lecture du détail des revenus de l'avis sur la disposition réelle, relecture jamais muette (partie 1, étape 1) — 2026-12-10
**Statut** : adoptée le 2026-12-10 (consigne J55 étape 1, correctif de la recette Windows 0.51.0). Aucune règle fiscale, aucun paramètre, aucun calcul ; Core, Regles et golden non touchés ; descripteurs publiés intacts. Version inchangée (0.51.0) : 0.52.0 à la fin du jalon. Cas V243 à V253 complétés, V254 ouvert.

- **Constat (recette 0.51.0)** : un avis réel des revenus 2025 importé par le bouton du module Impôt sur le revenu ne montrait en relecture que la situation de famille (et les lignes de la taxe foncière) : aucune ligne du détail des revenus, aucune phrase qui dise pourquoi.
- **Cause** : `EnteteDuDetail` cherchait l'en-tête « Décl. 1 », mot **masqué** dans l'empreinte de l'avis réel (donc deviné) ; sur l'avis réel le mot diffère, l'en-tête n'était pas trouvé et `DetailDesRevenus` retournait sans rien produire ni rien dire. D'autres libellés exigeaient aussi des mots masqués : « deduction » suivi de « 10 » « % » séparés (réel : « X 10% ou frais réels », « 10% » collé), « retenue a la source » (réel : « Retenue à la X prélevée en … »), « avance sur réductions … » (réel : « X X sur les réductions et crédits d'impôt : »), « salaires pensions rentes nettes » (réel : « Salaires, pensions, X X »).
- **Ce que le PDF fictif de J54 n'avait pas de la disposition réelle** (liste du debugger, 12 points) : (1) ordre du flux : tous les intitulés (x = 15) puis les montants rangés par colonne ; (2) points de conduite collés au libellé ; (3) signe et nombre dans un même segment avec espaces, « + » absent ; (4) en-tête « Décl. 1/2 » inventé ; (5) « 10% » collé ; (6) mots masqués écrits en clair (Déduction, rentes, source) ; (7) récapitulatif incomplet (avance absente, retenue simplifiée, lignes de solde) ; (8) un seul renvoi surélevé au lieu de cinq ; (9) positions (pas constant, montants à x fixes au lieu d'alignés à droite) ; (10) totaux sur Salaires et Déduction, absents du réel ; (11) location meublée micro positive au lieu de déficitaire, ligne « imposables du foyer » coupée ; (12) dates de naissance lisibles. Le nouveau PDF fictif (`AvisImpotRevenuDispositionReelleFictif`, tests) reproduit la disposition relevée ; tous les mots masqués y sont écrits « zorg » ; le PDF fictif de J54 est conservé (un avis où le mot de l'en-tête est lisible doit toujours être lu).
- **Règles retenues** :
  1. **Colonnes** : sur la ligne « Détail des revenus », la colonne d'un déclarant est ancrée sur le **jeton qui précède le « 1 »** (ou le « 2 ») placé après « revenus », quel que soit son texte ; jamais sur le « 1 » lui-même (imprimé à ≈ 278 alors que les montants du déclarant 1 commencent à ≈ 258 : la zone de 15 points avant l'abscisse d'ancrage les perdrait) ; « Total » reste un repère lisible. Un « 1 » en double ou sans jeton avant lui : aucune colonne ; un « 2 » en double ou sans jeton avant lui : colonne du déclarant 2 absente. Rien n'est deviné : un montant hors des zones donne une cellule vide.
  2. **Libellés sur les seuls mots visibles** (règle de D73 déjà appliquée à la location meublée) : déduction par « 10% » ou « 10 » « % » suivi de « ou frais réels » ; retenue par « Retenue à la » ; avance par « sur (les) réductions et crédits d'impôt » (distincte de « Total des réductions d'impôt » et de « Montant de la réduction d'impôt ») ; salaires nets par « Salaires » « pensions » … « nettes ». Chaque ligne doit rester unique : en double, rien n'est proposé et la relecture le dit.
  3. **Plus jamais de silence** : chaque ligne attendue qui peut donner une case est proposée (non cochée, règles de D73 inchangées) **ou** dite sur une ligne visible sans cocher « Afficher les postes de contrôle seul », non cochable, « non lue : <raison> » (la lecture a échoué) ou « non proposée : <raison> » (la lecture a réussi, la case n'est pas proposée) ; textes fixes, sans montant, vocabulaire D60. Lignes concernées : salaires (1AJ, 1BJ), déduction (1AK, 1BK), location meublée (5NI, 5OI), forfait de scolarité (7EA), avance (8EA), situation (Situation), enfants (0CF). Raisons : montant non trouvé (ou illisible, ou double) en face de l'intitulé ; intitulé absent de l'avis ; plusieurs lignes portent cet intitulé ; colonnes du détail des revenus non repérées ; déduction égale au forfait de 10 % (aucune case à saisir) ; déduction non négative ; salaires non lus (forfait non recalculable) ; nature de la location meublée illisible ; un logement existe déjà dans la Location meublée ; une résidence alternée est saisie ; scolarité : montant qui ne suit pas le nombre, contrôle des réductions non concordant, total annoncé différent, décomposition non unique ; situation : cadre ou lettre introuvable ; 0CF : entier introuvable ou nul, parts non lues, parts recalculées différentes. Les contrôles purs (nets, déficits, bouclage, retenue, et le montant de la déduction égale au forfait) restent derrière « Afficher les postes de contrôle seul ». Les lignes ont l'identifiant « detail-etat-<case> » et la clé de leur case, sans valeur.
  4. **Colonnes non repérées ou détail introuvable** : un rappel fixe en tête du détail (« Les colonnes du détail des revenus n'ont pas été repérées sur l'avis : … ») et deux lignes « non lue » (1AJ, 1AK, les deux lignes toujours imprimées) ; détail introuvable : un rappel fixe.
  5. **Textes du module** : « Vos logements sont suivis … » devient « non proposée : un logement existe déjà dans la Location meublée ; … » ; la résidence alternée devient « non proposée : un enfant en résidence alternée est saisi (case 0CH) ; … ».
  6. **L'absence d'année de naissance ne retire aucune proposition** (test par le chemin du bouton, foyer sans années de naissance et un logement en Location meublée) ; elle est signalée par le rappel existant « Les années de naissance ne figurent pas sur l'avis : saisissez-les dans l'onglet Foyer. », visible dans la zone « À savoir avant d'appliquer ».
  7. **Phrase de bilan** (J54 étape 4) : inchangée ; elle compte déjà toute ligne non de contrôle non cochée, donc les lignes non lues / non proposées (test : reprises + autres = lignes visibles).
- **Choix prudents (dits)** : (a) **ligne absente de l'avis** : les lignes toujours imprimées (salaires, déduction, par déclarant dont la colonne est repérée, situation) donnent une ligne « non lue : intitulé absent de l'avis » ; les lignes **facultatives** (location meublée, forfait de scolarité, avance) et la **colonne du déclarant 2** absente sont dites en **une seule phrase** (rappel « Non lus sur l'avis (intitulé absent, colonne non repérée ou sans montant), donc non proposés : … »), pas une ligne par case ; (b) un déclarant dont les deux lignes de location meublée n'ont aucun montant n'a ni ligne ni phrase propre (ligne légitimement vide) ; si aucun déclarant n'en a, la phrase unique la nomme ; (c) la retenue est reconnue par « Retenue à la » seul (unicité exigée, « prélevée » n'est pas exigé : le PDF fictif de J54 n'a pas ce mot) et l'avance accepte « sur les » ou « sur » (le PDF fictif de J54 n'a pas d'avance) ; (d) une ligne « non lue » / « non proposée » n'a pas de valeur : elle n'est pas cochable tant que l'utilisateur n'y saisit rien (comportement de toute ligne « non trouvé », D53) ; sa confiance s'affiche « non trouvé » même pour une ligne « non proposée » (la lecture a réussi) : le motif dit la différence ; (e) la ligne « non proposée » d'une location meublée sans case porte la clé 5NI (5OI pour le déclarant 2) pour être visible : le motif dit que la nature n'est pas lisible.
- **Tests existants amendés (dits)** : `DetailDesRevenusAvisImpotRevenuTests` (l'aide `Propositions` exclut les lignes « detail-etat-… », qui ne sont pas des propositions ; ajout de `Etats`), `ImportAvisImpotRevenuTests` (deux tests : les lignes affichées comptent désormais des lignes « non lue / non proposée » non cochables en plus des salaires), `ImportDetailRevenusAvisImpotRevenuTests` (la case 1AK a une ligne « non proposée » ; deux motifs d'indisponibilité commencent par « non proposée : »). Aucun golden touché ; Core non touché.
- **Preuves de garde** : rouge prouvé par mutation du code pour la garde « aucun mot masqué exigé » (mutation de la déduction, de l'ancrage sur « Décl » et sur le « 1 ») et pour la visibilité des lignes (lignes repliées derrière les contrôles) ; rouge prouvé par mutation du générateur pour la fidélité de l'empreinte (montants émis avec leur ligne) et pour « aucun mot masqué écrit en clair ».
- **Reste** : version 0.52.0 à la fin du jalon J55 ; recette Windows sur un avis réel (V254).

### D74 — Ajout daté (2026-12-10, J55 étape 1, retouches après la revue)
- **Zones des colonnes** : un en-tête du déclarant 2 à 55 points ou moins de celui du déclarant 1 (15 avant + 40 après) ferait chevaucher les deux zones : la colonne du déclarant 2 n'est pas repérée (comme un « 2 » sans jeton avant lui). Un nombre qui tombe dans deux zones existantes (déclarant 2 et colonne intermédiaire, intermédiaire et Total) n'est lu dans aucune (cellule « illisible ou double ») ; `Foyer()` ne lit rien si la colonne Total ou intermédiaire est illisible, pour qu'un montant de déclarant ne devienne jamais celui du foyer. Constantes inchangées (15 et 40, relevées sur un seul avis, réserve), bornes éprouvées au dixième de point.
- **Conséquence dite** : si la colonne d'un déclarant n'est pas repérée alors que des montants y sont imprimés, ces nombres retombent dans le libellé et la ligne « Salaires » n'est plus reconnue : rien n'est lu, la ligne d'état dit « intitulé absent de l'avis » (raison approximative, choix sûr : jamais un montant lu dans la mauvaise colonne).
- **Retenue à la source** (contrôle seul, aucune case) : absente, en double ou sans montant, elle est nommée dans la phrase unique « Non lus sur l'avis … » (choix prudent : une phrase plutôt qu'une ligne, puisqu'il n'y a pas de case).
- **Ligne d'état saisissable** : conformément à D53, la zone Valeur d'une ligne « non lue » / « non proposée » reste saisissable ; une valeur saisie la rend cochable et la case visée est alors écrite (test `Une_valeur_saisie_dans_une_ligne_non_proposee_la_rend_cochable_et_ecrit_la_case`). Ce comportement est voulu : l'utilisateur garde la main.
- **Textes** : les textes de lecture restent en constantes dans le fichier de lecture (convention de J54) ; leur regroupement dans une classe de textes est reporté.
- **V253** : « non concerné » confirmé (avis de taxe foncière, aucun changement de lecture).
- **Tests** : ancrage (1 et 2 en double ou sans jeton, jeton numérique), bornes de zone (X − 15, X − 15,1, X + 40, X + 40,1), chevauchements, collision de l'avance avec les lignes des réductions, retenue en double, invariants des lignes d'état, comptes de bilan en dur ; rouge prouvé par mutation (constantes 14, 16, 39, 41 ; « 1 » ou « 2 » accepté en double ou sans jeton, ce dernier avec la garde de chevauchement retirée car les deux protections se recouvrent ; chevauchement non gardé ; ligne d'état avec valeur).

### D74 — Ajout daté (2026-12-10, J55 étape 1, dernière retouche) — une colonne non repérée ne fait perdre que ses propres cases
- **Constat** : avec la colonne du déclarant 2 non repérée (« 2 » en double, sans jeton, ou annulée par la garde de chevauchement) alors que ses montants sont imprimés, ces nombres retombaient dans le libellé de la ligne : « Salaires » n'était plus reconnu et le déclarant 1 perdait 1AJ, avec la raison fausse « intitulé absent de l'avis » ; de plus l'intervalle entre le déclarant 1 et « Total » aurait pu absorber ces montants comme colonne intermédiaire.
- **Règle** : un nombre à droite de la zone du déclarant 1 (au-delà de X1 + 40) qui n'est dans aucune zone connue n'est pas du libellé et n'est lu nulle part ; sans colonne du déclarant 2 repérée, la colonne intermédiaire n'est lue que si l'en-tête « réduction » la désigne (**choix prudent** : l'intervalle de repli n'est plus utilisé, pour ne jamais lire un montant du déclarant 2 comme montant du foyer ou de la colonne intermédiaire). Les cases du déclarant 2 sont dites par la phrase « … colonne du déclarant 2 non repérée (1BJ, 1BK) ».
- **Limite dite** : un nombre juste à gauche de la zone du déclarant 1 (x < X1 − 15) reste du libellé (il peut être un mot du libellé, « 2025 ») : la ligne n'est alors pas reconnue, raison approximative mais sûre.
- **Tests** : `Une_colonne_2_non_reperee_avec_ses_montants_imprimes_ne_fait_perdre_aucune_ligne_au_declarant_1_…` (3 variantes, rouge d'abord : 3 en échec), borne 295,1 amendée (la ligne reste reconnue : « montant non trouvé »).


## D74 — partie 2 (J55, étape 2) : la durée est proposée après l'import de la liasse ou du bilan, la date de mise en service est expliquée — 2026-12-10
**Statut** : adoptée le 2026-12-10 (consigne J55 étape 2, dernière étape du jalon). Aucun paramètre, aucune règle de calcul du Core : une règle de **proposition** (aide à la saisie) dans Presentation, qui réutilise le calcul de D46 (valeur d'origine ÷ dotation d'une année pleine). Version **0.52.0**.

**Constat de la recette 0.51.0** : après l'import de la liasse, « Date de mise en service d'origine du logement, indiquée par votre comptable » et « Durée d'amortissement des constructions retenue par votre comptable, en années » restaient « Champ obligatoire ». Causes : (1) la zone « Je n'ai pas la durée » (D46) était toujours repliée, avec son message et son bouton ; (2) elle ne s'ouvrait que si la ligne 522 était appliquée, or cette ligne était refusée sans date de mise en service (construction existante) ou proposée non cochée (construction créée) ; (3) le seul renvoi vers la zone était derrière le « ? » ; le rappel de la relecture disait même que date et durée « se saisissent à la main » ; (4) le message « Champ obligatoire. » ne disait pas d'où vient la date.

**Sources** (fiche du verificateur-fiscal, consultées le 2026-12-10) : BOI-BIC-AMT-20-10 § 120, 140, 190, 210, 220, 230, 240, 250, 330 ; BOI-BIC-AMT-10-40-10 § 70, 80, 130 ; BOI-BIC-AMT-20-40-10-20 § 20, 80, 90 ; BOI-BIC-CHAMP-40-20 § 58 ; formulaire 2033-SD 2026 et notice 2033-NOT-SD 2026. La 2033-C porte les valeurs brutes (430 début, 432 augmentations, 434 diminutions, 436 fin) et les amortissements (520 début, 522 dotation, 524 diminutions et reprises, 526 fin) des constructions, les terrains en 420 à 426 et 510 à 516 ; **elle ne porte aucune date**.

### Décisions
1. **Règle de la durée proposable depuis une liasse, sans la date** (remplace l'exigence de la date de D56 pour la ligne 522 d'une construction existante, et aligne la construction créée de D59 point 4 / V237) : 520 lu > 0 (amortissement commencé avant l'exercice : la dotation est celle d'une année pleine) ; 522 lu > 0 ; 432, 434 et 524 lus à 0 ; 526 lu < 436 lu (pas la dernière année) ; terrain séparé et non amorti (420 > 0, 510 et 512 à 0) quand ces lignes sont lues. Sinon la ligne n'est pas proposée et **la phrase du cas** (mots de la fiche, sans montant) est écrite dans la relecture **et** sous le champ Durée après l'import.
2. **Choix prudents** : (a) une ligne de terrain (420, 510, 512) **non lue** est une **réserve écrite** dans la phrase de proposition (« Vérifiez que le terrain figure séparément … »), jamais un blocage ; aucun descripteur publié n'est modifié pour lire de nouvelles cases ; (b) la réévaluation n'est pas lue : une réserve générique est toujours écrite ; (c) 526 ou 436 **non lus** : refus (phrase ajoutée, non fournie par la fiche : « le cumul final (ligne 526) ou la valeur brute finale (ligne 436) n'est pas lu ; la dernière année du plan d'amortissement ne peut pas être écartée ») ; 432, 434 ou 524 non lus : refus avec la phrase des mouvements (échec fermé, comme avant) ; (d) un quotient entier ne prouve pas l'absence de composants : la réserve le dit, la phrase non entière garde le message de D46 / V160 ; (e) la 2033-A n'étant pas lue, la réserve rappelle que l'exercice doit compter douze mois.
3. **Case 522 non cochée d'office sans date** : pour une construction existante dont la date n'est pas saisie (ou postérieure au 01/01 de l'exercice), la ligne est proposée **non cochée** (comme une construction créée, D59 ajout du 2026-12-10) ; avec une date au plus tard le 01/01 de l'exercice elle reste **cochée d'office** (comportement de D56 conservé, goldens G4 inchangés). La relecture dit « Cochez-la pour que l'écran propose la durée ». **Choix à confirmer par Broly** : cocher aussi d'office sans date, au risque de modifier le test de V237 (« dotation proposée non cochée »).
4. **Bilan d'un cabinet** : inchangé quant aux conditions (période de l'exercice, **date de mise en service exigée**, une seule immobilisation amortissable, cumuls non saisis) ; le bilan ne donne pas l'amortissement du début d'exercice (pas de ligne 520), la date reste le seul moyen d'établir l'année pleine. Après l'import, la phrase de proposition cite ses rubriques (« Constructions » et « Dotations aux amortissements » du bilan).
5. **Proposition d'elle-même, hors du repli** : l'écriture de la valeur brute de la construction (ligne 430 / rubrique Constructions) pose sur la zone un contexte d'import (rubriques lues, exercice, réserves, phrase du cas). Tant que la valeur et la dotation importées ne sont pas modifiées (marque « importé, à vérifier »), le message est : « Durée proposée : N ans, valeur brute des constructions divisée par la dotation de l'exercice (lignes 430 et 522 de la liasse). À confirmer auprès de votre comptable. » suivi des réserves (aucun montant sauf N). Une durée non entière garde le message de D46 (composants, contrôle du cumul). Le message et le bouton « Utiliser cette durée » (libellé inchangé) sont **hors du repli, sous le champ Durée**, dans le parcours et dans la vue experte ; visibles tant que la durée est vide, qu'une durée est proposée ou que le repli est ouvert (`DeductionDuree.AfficherHorsZone`). Sans import ni saisie : « Votre comptable ne donne pas la durée ? Dépliez « Je n'ai pas la durée » ci-dessous : … ». La durée n'est remplie que par le bouton (D46 inchangé).
6. **Contradiction non tranchée** : date de mise en service saisie postérieure au 01/01 de l'exercice alors que 520 > 0 (ou, pour un bilan, tout simplement postérieure) : la proposition ajoute une phrase « Contradiction : … Rien n'est tranché ». La durée reste proposée.
7. **Date de mise en service expliquée** : le champ vide dit « Champ obligatoire : date de mise en service du logement, point de départ de l'amortissement ; elle peut différer de la date d'achat. Demandez-la à votre comptable. » (message propre au champ, `ChampLmnp` ; même source pour la vue experte et le parcours, aucun XAML) ; l'aide « ? » du champ et celle de la question I23 portent la même phrase et BOI-BIC-AMT-20-10 § 120 et 140 ; l'aide de I24 annonce la proposition. Non écrit (non sourcé) : « début de location », « tableau des immobilisations » comme document obligatoire. La date n'est jamais inventée ni déduite.
8. **Rappels de la relecture** corrigés (liasse et bilan) : la date se saisit à la main, la durée est proposée sous le champ. Libellé de l'onglet : « Logements » (les mentions « onglet Biens » restantes dans le code et le guide sont corrigées).
9. **Date approchée, NON codée** : l'ouverture de l'exercice moins 520 ÷ 522 années donnerait une date approximative de mise en service (exemple fictif : 01/01/2025 − 3 960 ÷ 1 440 = 2,75 ans, soit environ le 01/04/2022). Écartée : la dotation de la première année est réduite, les composants et les dotations différées (art. 39 C) faussent le quotient, l'exercice peut ne pas compter douze mois ; une date approchée serait prise pour une donnée. À reconsidérer seulement avec une source qui l'établit.

**Tests existants amendés** (comportement changé, aucun golden figé touché) : `ImportLiasseLmnpTests` (le test qui refusait la dotation sans date est remplacé par `ImportDureeProposeeLiasseTests` ; la phrase des diminutions), `ImportLiasseCreationImmobilisationsTests` (phrases du cas pour la construction créée ; 432), `ModuleLmnpJ23bTests` (message de la date), `TextesRapportLmnp` (aides I23 et I24, « mot pour mot du rapport » complétées par la fiche du 2026-12-10), `ParcoursLmnpVocabulaireTests` (exception nommée pour « demandez-la à votre comptable », indication d'où lire une donnée et non conseil sur un choix fiscal), `ParcoursLmnpAppTests` (libellé « Utiliser cette durée » cité par une aide), `CoquilleTests` (version 0.52.0).
**Tests ajoutés** : `ImportDureeProposeeLiasseTests`, `MessageDateMiseEnServiceTests`, tests de structure XAML des deux vues (`J55_…`). **Cas** : V255.

### D46 — Ajout daté (2026-12-10, J55 étape 2, voir D74 partie 2) : la durée est proposée hors du repli après l'import
Le calcul de D46 est inchangé. La zone « Je n'ai pas la durée » garde ses champs et ses consignes dans le repli ; son **message, sa marque « importé, à vérifier » et le bouton « Utiliser cette durée »** sont désormais sous le champ Durée, hors du repli (constat de la recette 0.51.0 : la zone repliée n'était pas vue). Après l'import d'une liasse ou d'un bilan, elle propose elle-même la durée avec réserves ; rien n'est rempli sans le bouton.

### D59 — Ajout daté (2026-12-10, J55 étape 2, voir D74 partie 2) : la dotation 522 d'une construction n'exige plus la date
Point 4 (construction créée, lecture V237) et dotation d'une construction existante (D56) : même règle, sans la date de mise en service, complétée par 522 > 0 et le terrain séparé (D74 partie 2, décisions 1 à 3). Les phrases « Dotation non proposée : la date … n'est pas connue » sont remplacées par les phrases du cas (« Aucune durée proposée : … »). Le bilan d'un cabinet garde l'exigence de la date. Les cases « Créer … » restent décochées par défaut ; la dotation d'une construction créée reste proposée non cochée.

### D74 — partie 2 : Ajout daté (2026-12-10, J55 étape 2, retouche sur décision du coordinateur) — la ligne 522 est cochée d'office, le bilan sans date le dit
1. **Amende la décision 3 de D74 partie 2** : l'écran doit proposer la durée **de lui-même** après l'import. La ligne 522 d'une construction, existante ou créée par l'import, est donc **cochée d'office** quand toutes les conditions de `MotifDureeNonProposable` tiennent (520 > 0, 522 > 0, 432 = 434 = 524 = 0, 526 < 436, terrain), **même sans date de mise en service**. Raison (verificateur-fiscal) : 520 > 0 établit l'année pleine aussi bien qu'une date au plus tard au 01/01. La ligne 522 n'alimente que la proposition ; la durée n'est remplie que par « Utiliser cette durée ». Elle reste **non cochée** en cas de **contradiction** (date saisie postérieure au 01/01 alors que 520 > 0 ; motif « Cochez-la pour que l'écran propose la durée ») et **refusée** dans les cas non défendables. La phrase « Cochez-la … » n'apparaît plus dans le cas coché d'office.
2. **Tests amendés** : `Cocher_les_cases_rend_les_lignes_420_430_et_522_cochables_et_cochees` (ex-« … la dotation proposée non cochée », V237 : dotation désormais cochée, 4 lignes retenues), `La_dotation_d_une_construction_a_creer_n_est_cochable_…` (cochée à nouveau après re-cochage de 430), le test de la dotation à 1 euro de 520 (cochée), `Appliquer_avec_les_deux_cases_…` (dotation 1440 écrite, durée et date vides), `PhraseBilanRelectureTests` (4 valeurs reprises, 0 non reprise après les deux cases), et mon test de défaut non coché (devenu : non coché seulement en contradiction ; coché d'office sans date).
3. **Bilan d'un cabinet sans date** : la zone affiche « Saisissez d'abord la date de mise en service : la durée pourra alors être proposée. » (texte de l'ergonome) à la place de la proposition ; la phrase se lève dès qu'une date est saisie (l'invitation habituelle revient). Test écrit rouge d'abord.
4. **Exception du test de vocabulaire** (`ParcoursLmnpVocabulaireTests`, regex `Exceptions`) : ce test protège la neutralité des textes du parcours (aucun mot de conseil sur un choix fiscal : « demandez », « devez », « optez »…). « demandez-la à votre comptable » indique seulement **où lire une donnée** (la date de mise en service, qui ne figure pas dans la liasse) et ne conseille aucun choix ; la liste d'exceptions à la charte (`GardeExceptionsCharteTests`) reste **vide** et n'est pas concernée.

### V237 — Ajout daté (2026-12-10, J55 étape 2, voir D74 partie 2 et son ajout)
La dotation 522 d'une construction créée n'est plus « proposée non cochée » : elle est **cochée d'office** quand les conditions de la règle commune tiennent (sans date ; 520 > 0 suffit). La lecture « non cochée tant que la date est inconnue » est abandonnée ; la durée exige toujours « Utiliser cette durée ».

### D59 — Ajout daté (2026-12-10, J55 étape 2, retouche) : dotation d'une construction créée cochée d'office
Voir D74 partie 2, ajout daté : amende l'ajout du même jour de D59 (« la dotation d'une construction créée reste proposée non cochée »). Les cases « Créer … » restent décochées par défaut.

### D74 — Ajout daté (2026-12-10, J55 étape 2, retouche après validation) — guide par ajout seulement, vocabulaire de l'onglet
- **Guide de la location meublée** (`docs/guide/guide-lmnp.md`) : les règles précédentes sont rétablies mot pour mot (ligne du tableau de la case 522 et sa condition ; ajout du 2026-12-09 (J53) ; paragraphe « L'immobilisation créée ne porte que sa valeur… » ; puce « date de mise en service d'origine et durée d'amortissement (premier piège) »), chacune suivie d'un « Ajout du 2026-12-10 (version 0.52.0) » qui dit ce qui change et remplace la règle précédente ; l'ajout déjà existant sur la durée proposée reste un seul bloc.
- **Deux corrections de vocabulaire seulement** (nom de l'onglet, « Biens » devenu « Logements », charte C8, D60) : l'étape 1 de la procédure pas à pas (ligne « Le mieux est de créer d'abord le logement… » : « onglet Biens » → « onglet Logements », reste de la phrase inchangé) et la définition de la VNC (« note de l'onglet Logements »). Ce sont les deux seules lignes supprimées du guide.
- **Code** : mêmes corrections de vocabulaire dans des commentaires seulement de `ModuleLmnp.cs` et `CreationImport.cs` (« onglet Biens » → « onglet Logements »), ainsi que de `TextesImportLmnp.cs` et `CibleImportLmnp.cs`.

### D74 — Ajout daté (2026-12-10, J55 étape 2, retouche après la revue)
- **Bilan sans date** : la dotation est indisponible quand la date manque (refus à l'ouverture de la relecture) ; saisir la date ne produit donc aucune durée sans nouvel import. La phrase de la zone devient « Saisissez d'abord la date de mise en service, puis importez de nouveau le bilan : la durée sera alors proposée. » et **n'est plus levée** par la saisie de la date. Elle n'est affichée que si l'absence de date est la **seule** cause du refus : l'ordre des causes du bilan est désormais période, plusieurs immobilisations amortissables, cumuls saisis, puis date ; toute autre cause garde sa propre phrase, avec ou sans date (tests rouges d'abord, mutations : phrase toujours affichée, date testée en premier). Une date postérieure au 01/01 garde la phrase de la date de la ligne. Amende l'ajout daté précédent (phrase de l'ergonome, levée à la saisie).
- **Ligne non lue** : une ligne 520, 522, 432, 434, 524, 526 ou 436 **non lue** (différente d'une ligne lue à une valeur qui refuse) donne la phrase fixe « Aucune durée proposée : la ligne n de la liasse n'a pas été lue. » (sans montant). Le refus est inchangé, seule la raison change ; la phrase propre à 526/436 est remplacée par cette forme. Ligne 436 : non éprouvée par un test (« n/a » en 436 est reconstitué à la lecture) ; le code partage celui des autres lignes. Tests amendés : 524 « n/a », 432 « n/a », 520/522 « n/a ».
- **Réserves** : la phrase de réserves d'une liasse passe de 313 à 236 caractères (la dernière phrase, redondante avec le bouton, est retirée ; les trois réserves sourcées sont conservées) ; celle du bilan est ramenée sous 300 ; test de longueur.
