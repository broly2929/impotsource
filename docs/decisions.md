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
