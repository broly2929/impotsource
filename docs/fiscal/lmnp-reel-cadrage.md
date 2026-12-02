# Cadrage du résultat LMNP au réel (étape 2 de D41, option B) — jalon J16

Note de cadrage du 2026-11-30. **Aucun code.** Décision proposée : **D43** (en attente de Broly). Millésime visé : **revenus 2025 / imposition 2026**.
Note précédente : `docs/fiscal/lmnp-cadrage.md` (options A, B, C ; § 6 : données d'entrée).

> **ImpotSource simule, il ne conseille pas.** Simulation indicative, sans valeur de conseil ; seul l'avis d'imposition fait foi (SPEC § 1).
> Le module « Location meublée » calcule un résultat à partir des données saisies ; il ne choisit ni une durée d'amortissement, ni une
> ventilation, ni une option fiscale à la place du contribuable, et ne remplace ni un expert-comptable ni un organisme de gestion agréé.

## 1. Objet

Le module « Location meublée » (D40, D41) calcule à partir des **totaux annuels** (pas de saisie quittance par quittance) ce que produit
l'expert-comptable : le résultat à porter en **5NA / 5NY** (ou **5NM / 5WE** si les recettes sont soumises aux cotisations sociales), le
**stock d'amortissements différés** (art. 39 C II) et le **report des déficits** (5GA à 5GJ). Ces valeurs alimentent les cases du module IR
codées en J15 (D42), par un contrat neutre (D40 : aucun module ne dépend d'un autre).

## 2. Règles vérifiées (verificateur-fiscal, 2026-11-30)

**Accès aux sources.** BOFiP **inaccessible** (HTTP 403 sur toutes les formes d'URL essayées) : **aucune règle n'est sourcée par le BOFiP**
et aucun cas chiffré BOFiP n'a été lu. Légifrance lu par extraits (relecture visuelle conseillée avant de figer un paramètre). Formulaires
et notices impots.gouv.fr lus en entier.

| Réf. | URL |
|---|---|
| U1 | CGI art. 39 C : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000029355753 (en vigueur depuis le 2015-01-01) |
| U2 | CGI art. 39 : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000053542680 (version depuis le 2026-02-21 ; **version applicable à 2025 non relue**) |
| U3 | CGI art. 38 : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000051203585 (depuis le 2025-02-16) |
| U4 | CGI art. 39 B : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000006302321 |
| U5 | CGI ann. III art. 38 quinquies : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000006296549 |
| U6 | CGI ann. II art. 15 bis : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000006293673 |
| U7 | CGI art. 302 septies A ter A : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000025842170 ; art. 302 septies A bis : …/LEGIARTI000054374027 |
| U8 | CGI art. 150 VB (version du 2025-02-16 au 2026-02-21) : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000051202577/2025-12-31 ; LF 2025 art. 84 : https://www.legifrance.gouv.fr/jorf/article_jo/JORFARTI000051168884 |
| U9 | CGI art. 199 quater B (abrogé) : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000033805582 ; LF 2025 art. 11 : https://www.legifrance.gouv.fr/jorf/article_jo/JORFARTI000051168072 ; art. 1er : https://www.legifrance.gouv.fr/jorf/id/JORFTEXT000051168007 |
| U10 | CGI art. 156 : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000051765216 (version depuis le 2026-07-01 ; **version 2025 non relue**, 1° ter cohérent avec la brochure p. 174) |
| U11 | 2033-SD 2026 (cerfa 15948*08) : https://www.impots.gouv.fr/sites/default/files/formulaires/2033-sd/2026/2033-sd_5394.pdf ; 2033-NOT-SD 2026 : …/2033-sd/2026/2033-sd_5395.pdf ; 2031-SD et notice 2026 (11085*28) : …/2031-sd/2026/2031-sd_5396.pdf ; brochure IR 2026 p. 161-182 et 297-304, 2042 C PRO 2026 |

Toutes les fiches ci-dessous : **millésime revenus 2025 / imposition 2026 ; vérifié le 2026-11-30**. Elles n'entrent au CHANGELOG fiscal
qu'au jalon qui les code.

### 2.1 Recettes et charges

- **Bénéfice net** : résultat d'ensemble des opérations (CGI art. 38, 1, al. 1, U3) ; variation d'actif net (38, 2, al. 1).
- **Rattachement des loyers** : « au fur et à mesure de l'exécution » des prestations continues rémunérées par des loyers (CGI art. 38, 2 bis,
  U3) : **créances acquises**. Exception : **comptabilité super-simplifiée** (CGI art. 302 septies A ter A, 1, U7) ouverte aux exploitants du
  régime simplifié (302 septies A bis) : encaissements et paiements, créances et dettes constatées à la clôture ; case d'option sur la 2031-SD.
  Avec des totaux annuels, l'écart entre les deux comptabilités se limite aux loyers et charges à cheval sur deux exercices.
- **Charges** : « sous déduction de toutes charges » (CGI art. 39, 1, al. 1, U2) : frais généraux de toute nature (1°) ; impôts à la charge
  de l'entreprise **mis en recouvrement au cours de l'exercice** (4°) : taxe foncière et CFE rattachées à l'année de mise en recouvrement.
- **Classement par ligne de la 2033-B** (2033-NOT-SD 2026 p. 8) : ligne 242 « autres charges externes » (locations, entretien et réparations,
  primes d'assurance, honoraires, services bancaires) ; 243/244 impôts et taxes (dont CFE) ; 294 charges financières (intérêts).
- **Liste nominative des charges déductibles** (intérêts et assurance d'emprunt, copropriété non récupérable, PNO, gestion, comptabilité) :
  aucun texte lu ne l'énumère ; **non sourcée** au-delà du principe de l'art. 39, 1 (V114). Non-déductibilité du capital remboursé : principe
  comptable (il ne s'agit pas d'une charge), **non sourcé** par un texte lu (V114).
- **Frais d'acquisition** (droits de mutation, honoraires ou commissions, frais d'acte) : **option** entre incorporation au coût d'acquisition et
  déduction immédiate en charges (CGI ann. III art. 38 quinquies, 1, a, U5) ; option exercée distinctement pour les titres d'une part, pour
  les autres immobilisations d'autre part, donc une fois pour tous les biens ; **« Il est irrévocable. »** Incorporés, leur répartition entre
  terrain et construction est **non sourcée** (V113). Déduits en charges, ils ne sont pas un amortissement et échappent à la limite de
  l'art. 39 C (lecture du texte ; inclusion dans les « autres charges » de 39 C II.2 : V110).
- **Arrondi** (2033-NOT-SD 2026 p. 6) : montants « sans mention des centimes », bases arrondies « à l'euro le plus proche. La fraction d'euro
  égale 0,50 est comptée pour 1 » ; durées d'exercice en mois entiers arrondis à l'unité la plus proche.

### 2.2 Amortissements

- **Base** : amortissements « réellement effectués par l'entreprise » « d'après les usages » (CGI art. 39, 1, 2°, U2). **Aucune durée chiffrée
  dans le CGI** pour l'immeuble, le mobilier ou les travaux : durées **non sourcées** (V101).
- **Amortissement minimal** (CGI art. 39 B, U4) : le cumul pratiqué à chaque clôture ne peut être inférieur au linéaire cumulé sur la durée
  normale d'utilisation, faute de quoi la fraction différée est **définitivement perdue**. À ne pas confondre avec 39 C : le module comptabilise
  au moins le linéaire ; l'éventuelle part non déductible relève de 39 C (différé conservé).
- **Composants** (CGI ann. II art. 15 bis, U6) : éléments principaux d'une immobilisation corporelle à durée d'utilisation différente,
  comptabilisés séparément, **plan d'amortissement distinct par composant** ; au remplacement, la valeur nette du composant remplacé passe en
  charges. Le texte ne donne ni liste, ni durée, ni quote-part, ni n'impose la méthode au LMNP (V102).
- **Non sourcés** : terrain non amortissable et sa quote-part (V100) ; immobilisations de faible valeur (500 € HT) (V103) ; point de départ
  (acquisition, mise en service, mise en location) (V104) ; prorata temporis (jours exacts ou base 360, arrondi de la dotation) (V105) ;
  dégressif exclu ou non pour un logement (V106).

### 2.3 Art. 39 C II : limitation et report de l'amortissement

- **II.2** (U1) : pour un bien loué par une personne physique, l'amortissement est déductible « au titre d'un même exercice, dans la limite du
  montant du **loyer acquis** […] diminué du montant des **autres charges afférentes à ces biens** ». L'amortissement ne peut donc **ni créer
  ni augmenter un déficit**. Appréciation **par bien** suggérée par le texte (« afférentes à ces biens ») : V109.
- **II.3, report** : l'amortissement « régulièrement comptabilisé » et non déductible est déduit « du résultat des exercices suivants » dans les
  mêmes limites ; **aucun terme** n'est fixé (report sans limite de durée).
- **II.3, cessation de la location** : l'exercice où le bien cesse d'être loué, le stock non déduit est déduit **du bénéfice** de cet exercice
  (la borne n'est plus le loyer net), l'excédent restant reportable sur les bénéfices suivants.
- **II.3, cession** : l'amortissement non déduit majore la valeur nette comptable retenue pour la plus-value **professionnelle** ; pour un LMNP
  (plus-value des particuliers), sort du stock **non sourcé** (V111).
- **Ordre d'imputation** (charges, puis amortissements de l'année, puis différés ; ou différés d'abord) : **non sourcé** (V108). Le total déduit
  d'un exercice est identique dans les deux ordres ; seul le suivi du stock par bien et par origine en dépend.
- **Lignes de la 2033-B** : 318 « amortissements excédentaires (art. 39-4) et autres amortissements non déductibles » et 350 « divers à
  déduire » sont les candidates à la réintégration et à la déduction ; la notice ne le dit pas : **non sourcé** (V112, sans effet sur le résultat).

### 2.4 Déficits LMNP

- **CGI art. 156 I 1° ter** (U10) : les déficits « s'imputent exclusivement sur les revenus provenant d'une telle activité au cours de celles
  des **dix années suivantes** pendant lesquelles l'activité n'est pas exercée à titre professionnel » (déjà dans D42).
- Le déficit de l'année va en **5NY / 5WE** ; le stock est déclaré en **5GA à 5GJ** à l'échelle du foyer (brochure p. 174) ; l'imputation est
  faite par le module IR (R3 de D42), **pas dans la liasse** : « le report des déficits ne s'effectue pas sur les BIC des années suivantes mais au
  niveau de la déclaration d'impôt sur le revenu » (2033-NOT-SD 2026 p. 14 ; cadre II de la 2033-D « en principe » non servi).
- **L'amortissement différé n'est jamais un déficit** : il est suivi à part, sans limite de durée, hors 5GA à 5GJ.

### 2.5 Loi de finances 2025, art. 84 : plus-value de cession (CGI art. 150 VB III)

- Texte (U8) : « Le prix d'acquisition est minoré du montant des amortissements **admis en déduction** en application de l'article 39 C »,
  sauf ceux constitutifs de dépenses de construction, reconstruction, agrandissement ou amélioration déjà prises en compte (II, 4°).
- **N'affecte pas le calcul annuel** : il ne joue qu'à la cession, qui reste **hors périmètre** (SPEC § 10). Les amortissements **différés** ne
  sont pas « admis en déduction » : non visés (lecture du texte, sans confirmation BOFiP).
- **Date d'effet : 2025-02-15** (LF art. 84, II, « lendemain de la promulgation » ; confirmée par la 2033-NOT-SD 2026 p. 1). Point 7 du § 5 de
  `lmnp-cadrage.md` levé pour la date.
- Proposition : le module **affiche** le cumul des amortissements admis en déduction (information utile à une future cession), sans calcul de
  plus-value.

### 2.6 Réduction d'impôt pour frais de comptabilité et d'adhésion à un OGA (CGI art. 199 quater B)

**N'existe plus pour les revenus 2025.** Abrogée par la loi n° 2025-127 art. 11, 4° (« L'article 199 quater B est abrogé »), applicable à
l'impôt sur le revenu dû au titre de 2025 (art. 1er, II, 1°) ; Légifrance : en vigueur jusqu'au 2025-02-16. La 2042 C PRO 2026 (n° 11222*28,
p. 8) ne comporte plus 7FF ni 7FG. Rien à coder ; les frais de comptabilité restent une charge déductible (art. 39, 1).

## 3. Formulaires : ce que le calcul B produit

Ce tableau prépare l'option C ; **aucun formulaire n'est rempli** à l'étape B. « Oui » : la valeur sort directement du calcul B ; « partiel » :
dérivable avec une donnée supplémentaire ; « non » : exige une comptabilité complète (trésorerie, capitaux, dettes) ou est hors périmètre.

### 2031-SD (11085*28) et 2031 bis

| Ligne | Intitulé abrégé | Calcul B |
|---|---|---|
| Régime, option super-simplifiée | cases à cocher | partiel (option saisie) |
| C1 | résultat fiscal (370/372 de la 2033-B) | oui |
| C4 | bénéfice imposable ou déficit déductible | oui |
| C5 | plus-values (régime des particuliers…) | non (cession hors périmètre) |
| C7a / C7b | dont BIC non professionnels : bénéfice / déficit | oui |
| Cadre I (2031 bis) | LMNP soumises aux cotisations : bénéfice / déficit (→ 5NM / 5WE) | oui |
| Cadre I (2031 bis) | autres LMNP : bénéfice / déficit (→ 5NA / 5NY) | oui |
| Cadre I | résultat avant imputation des déficits antérieurs | oui |
| C2, C4bis, C4ter, C6, C8, C9, D, cadres E à H | RCM, brevets, exonérations, sociétés, CTS… | non (sans objet) |

### 2033-A (bilan simplifié)

| Ligne | Intitulé abrégé | Calcul B |
|---|---|---|
| 028 / 030 | immobilisations corporelles brut / amortissements | oui (tableau des immobilisations) |
| 044 / 048 | total I actif immobilisé | oui |
| 136 | résultat de l'exercice | oui |
| 156 | emprunts et dettes assimilées | partiel (capital restant dû à saisir) |
| 084 / 086 | disponibilités | non |
| 120, 134 | capital individuel, report à nouveau | non (comptes de l'exploitant) |
| 068 à 074, 092, 166 à 176 | créances, charges et produits constatés d'avance, dettes | non |
| 110 / 180 | totaux généraux (équilibre actif / passif) | non |
| 182 / 184 | renvois : immobilisations acquises / cédées | partiel (acquisitions oui, cessions hors périmètre) |

Dispense de bilan (notice p. 4 : chiffre d'affaires N-1 ≤ 176 000 € ou 61 000 € HT) : seuil applicable au LMNP **non sourcé** (V115).

### 2033-B (compte de résultat simplifié)

| Ligne | Intitulé abrégé | Calcul B |
|---|---|---|
| 218 (ou 230) | production vendue de services (loyers) / autres produits | oui (recettes ; ligne exacte à confirmer en C) |
| 242 | autres charges externes (entretien, assurances, honoraires, gestion, copropriété) | oui |
| 243 / 244 | impôts et taxes, dont CFE | oui |
| 254 / 255 | dotations aux amortissements | oui |
| 264, 270 | total des charges, résultat d'exploitation | oui |
| 294 | charges financières (intérêts) | oui |
| 310 | bénéfice ou perte comptable | oui |
| 318 | amortissements non déductibles (réintégration 39 C ?) | oui en montant, ligne non sourcée (V112) |
| 350 | divers à déduire (différés imputés ?) | oui en montant, ligne non sourcée (V112) |
| 352 / 354 | résultat fiscal avant imputation des déficits | oui |
| 360, 370 / 372 | déficits, résultat fiscal après déficits | oui (déficits imputés au niveau IR : 370/372 = 352/354) |
| 209 à 240, 250 à 262, 280 à 306 hors ci-dessus | ventes, achats, stocks, salaires, produits financiers | non (sans objet) |

### 2033-C (immobilisations et amortissements)

| Ligne | Intitulé abrégé | Calcul B |
|---|---|---|
| 420-426 | terrains (début / augmentations / diminutions / fin) | oui (quote-part saisie, V100) |
| 430-436 | constructions | oui |
| 450-456 | agencements et aménagements (travaux) | oui |
| 470-476 | autres immobilisations corporelles (mobilier) | oui |
| 490-496 | total | oui |
| 520-526, 540-546, 560-566, 570-576 | amortissements correspondants (début / dotations / diminutions / fin) | oui |
| Cadre III (578 à 599) | plus et moins-values | non (cession hors périmètre) |

### 2033-D (provisions, amortissements dérogatoires, déficits)

| Ligne | Intitulé abrégé | Calcul B |
|---|---|---|
| Cadre I A, I B, I C | provisions, amortissements dérogatoires | non (sans objet) |
| Cadre II (982 à 870) | déficits ; amortissements réputés différés au 2004-01-01 | non (report au niveau IR ; stock 2004 distinct de 39 C) |
| 374 / 378 | TVA collectée / déductible | non (TVA hors périmètre) |
| 399 | prélèvements de l'exploitant | non |
| 690 à 693 | revenu brut social (nouveauté 2026) | non (à examiner en C) |

**2033-E** : exigée au-delà de 152 500 € HT de chiffre d'affaires, non produite ; **2033-F, 2033-G** : non servies par une entreprise individuelle.

**Conclusion** : B produit le compte de résultat fiscal, le tableau des immobilisations et des amortissements et les lignes de résultat de la
2031 ; il ne produit pas le bilan équilibré, qui exige trésorerie, capitaux et dettes (charge principale de l'option C).

## 4. Vérifiabilité et golden

Le simulateur officiel part du résultat (D42) et **aucun cas chiffré officiel** n'a été trouvé (BOFiP fermé ; brochure et notices sans
exemple d'amortissement, de prorata ni de 39 C). Proposition, par ordre de force probante :

1. **Exemples BOFiP** (BOI-BIC-AMT-20-40-60 et voisins pour 39 C, BOI-BIC-AMT-20-20 pour les composants, BOI-BIC-CHAMP-40-20 pour le
   meublé), s'ils deviennent lisibles : golden « exemple officiel », source = identifiant BOFiP + § + date. Moyen d'accès : voir question Q3.
2. **Cas construits à la main sur foyer fictif**, règle par règle : entrées saisissables (recettes, charges, composants avec valeur, durée et date
   de saisis), calcul détaillé écrit dans le fichier du golden (opérations et arrondis), règle appliquée citée (article + alinéa), et numéro Vxx
   quand la règle n'est pas sourcée. Le calcul est refait indépendamment par le verificateur-fiscal (deuxième calcul) avant de figer le golden.
   Source citée : « cas construit, CGI art. … » ; `"FoyerFictif": true`. Ce ne sont **pas** des vérifications externes : ils figent une lecture.
3. **Chaîne résultat → IR au simulateur** : le résultat d'un cas construit est saisi en 5NA / 5NY (et 5GA à 5GJ) au simulateur officiel ; le
   golden de bout en bout cite l'URL du simulateur et la date de consultation. Vérifie l'articulation module → cases → impôt, pas le résultat.
4. **Invariants** (tests de propriété, sans source externe) : résultat = recettes − charges − amortissement déduit ; amortissement déduit ≤
   max(0, recettes − autres charges) ; dotation comptabilisée = déduite + différé de l'année ; stock différé(N) = stock(N−1) + différé(N) −
   différés imputés(N) ; cumul d'amortissement ≤ base amortissable ; terrain jamais amorti ; somme des dotations sur la durée = base
   (au dernier exercice près, arrondi).
5. **Invariance de la saisie** : un même exercice saisi en un bien ou réparti (si plusieurs biens) donne le même total quand la limite 39 C ne
   joue pas.

Aucun golden ne provient du dossier réel de Broly ; Broly peut comparer son dossier **hors dépôt**, sous Windows, comme pour les jalons
précédents ; un écart observé y devient un cas construit fictif équivalent, jamais une copie.

## 5. Découpage proposé

Hypothèses communes : totaux annuels, exercice = année civile (prorata de la première et de la dernière année, case 5CD), un ou plusieurs biens
par déclarant (Q4), TVA hors périmètre, LMP hors périmètre, cession hors périmètre (affichage du cumul admis seulement), intérêts de l'année
saisis (pas de calcul de tableau d'emprunt). Chaque règle non sourcée codée reçoit son Vxx au moment où elle est codée.

### Option D1 (recommandée) — trois jalons

| Jalon | Entrées | Sorties | Tests | Risque |
|---|---|---|---|---|
| **J17 — Immobilisations et amortissements** (Core pur + paramètres) | par bien : prix, frais d'acquisition et option (charge / immobilisation), quote-part terrain saisie, composants (valeur, durée, date de départ saisies), mobilier, travaux | plan d'amortissement par composant, dotation de l'exercice, cumul, valeur nette ; lignes 2033-C ; trace | invariants § 4.4, cas construits (prorata, composant renouvelé, mobilier < 1 an), 39 B | moyen : prorata et point de départ non sourcés (V104, V105) ; mitigé par saisie explicite des dates et durées |
| **J18 — Compte de résultat et art. 39 C II** | recettes de l'exercice, charges par nature, dotations de J17, stock différé N−1 saisi | résultat comptable, réintégration 39 C, différés imputés, résultat fiscal (5NA / 5NY ou 5NM / 5WE), stock différé N ; lignes 2033-B et 2031 ; trace | cas construits (bénéfice, déficit par charges, limite atteinte, différés imputés), chaîne au simulateur (§ 4.3), invariants | élevé : ordre d'imputation et périmètre de la limite (V108, V109, V110) ; seul jalon où un écart change l'impôt sans être détectable |
| **J19 — Reports pluriannuels, fichier, lien IR, écran** | fichier N−1 (stocks par bien, plans, déficits par année d'origine) | reprise N−1 → N, section `"locationMeublee"` du fichier (contenu version 2, D40), valeurs reprises par le module IR (5NA… et 5GA à 5GJ), écran du module, fiche de report | ouverture d'un fichier 0.15.0 (contenu 1), aller-retour v2, golden de bout en bout sur deux exercices, cessation de la location (II.3) | moyen : format de fichier et contrat entre modules (D40) ; fichier rétrocompatible obligatoire |

### Option D2 — deux jalons

J17 = immobilisations + compte de résultat + 39 C (Core) ; J18 = reports, fichier, lien IR et écran. Moins de cycles, mais un premier jalon
plus gros et plus risqué (les deux points non sourcés majeurs dans le même diff).

### Option D3 — quatre jalons

D1 avec J19 scindé : J19 = reports pluriannuels et fichier ; J20 = écran du module et lien avec le module IR. Revue plus fine de l'interface
(vérifiée par Broly sous Windows) au prix d'un jalon de plus.

## 6. Règles non sourcées proposées en cas Vxx

Numérotation proposée ; chaque cas n'entre dans `docs/fiscal/a-verifier-simulateur.md` qu'**au moment où il est codé** (CLAUDE.md), avec foyer
fictif, lecture retenue et lecture alternative. Aucune n'est vérifiable au simulateur (il part du résultat) : statut attendu « non vérifiable au
simulateur, source BOFiP à lire ».

| Vxx | Règle | Lecture proposée | Alternative |
|---|---|---|---|
| V100 | terrain non amortissable, quote-part | quote-part **saisie**, aucune valeur par défaut | valeur par défaut indicative (Q2) |
| V101 | durées d'amortissement (structure, composants, mobilier, travaux) | durées **saisies** | durées par défaut indicatives (Q2) |
| V102 | liste des composants, méthode obligatoire pour un LMNP | composants libres saisis (au moins un) | liste imposée |
| V103 | immobilisations de faible valeur (500 € HT) | non modélisée : tout bien saisi est amorti ou passé en charges selon la saisie | seuil automatique |
| V104 | point de départ de l'amortissement | date saisie par composant (mise en service) | date d'acquisition |
| V105 | prorata temporis | jours exacts / 365 (366 en année bissextile), dotation arrondie à l'euro (0,5 vers le haut) | base 360 jours (mois de 30 jours) |
| V106 | amortissement dégressif d'un logement | linéaire seul | dégressif admis pour certains composants |
| V107 | rattachement des recettes (créances acquises / encaissements) | total annuel saisi, comptabilité choisie par le contribuable (option super-simplifiée) | créances acquises imposées |
| V108 | ordre d'imputation 39 C | charges, puis dotations de l'année, puis différés du plus ancien au plus récent | différés d'abord |
| V109 | limite 39 C par bien ou globale | par bien | globale pour l'activité LMNP du contribuable |
| V110 | « autres charges » de 39 C II.2 | toutes les charges du bien, intérêts et frais d'acquisition passés en charges compris | hors frais d'acquisition |
| V111 | stock différé à la cession ou à la cessation | cessation de la location : II.3 (déduction sur le bénéfice) ; cession : hors périmètre, stock affiché | stock perdu |
| V112 | lignes 2033-B de la réintégration et de la déduction 39 C | 318 et 350 (sans effet sur le résultat) | autres lignes |
| V113 | frais d'acquisition activés : ventilation terrain / construction | au prorata de la quote-part du terrain | totalement sur la construction |
| V114 | liste nominative des charges déductibles, capital remboursé | natures du § 6, point 3, de `lmnp-cadrage.md` déductibles ; capital non déductible | — |
| V115 | dispense de bilan applicable au LMNP | sans effet en B (aucun bilan produit) ; à trancher en C | — |
| V116 | versions 2025 des art. 39 (avant LF 2026) et 156 (avant décret 2026-562) | relecture par date avant de coder J17 | — |

## 7. Questions que seul Broly peut trancher

- **Q1 — Découpage** : D1 (trois jalons, recommandé), D2 (deux) ou D3 (quatre) ? Conséquence : nombre de cycles validateur / reviewer et taille
  des diffs ; D2 concentre le risque 39 C dans un premier jalon déjà chargé.
- **Q2 — Règles non sourcées de l'amortissement (V100, V101)** :
  (a) **tout saisi, aucune valeur par défaut** (recommandé : pas de conseil, rien de deviné ; l'utilisateur reprend son plan d'amortissement ou
  celui de son comptable) ; (b) valeurs par défaut affichées comme « indicatives, non sourcées » (plus simple à l'usage, mais l'application
  propose alors une durée, ce qui approche le conseil et risque un montant faux déclaré tel quel) ; (c) suspendre J17 jusqu'à la lecture du
  BOFiP (sûr, mais bloque l'étape 2).
- **Q3 — Accès au BOFiP** : le site refuse les requêtes automatiques (403). (a) Broly télécharge depuis son navigateur les fiches BOFiP utiles
  (BOI-BIC-AMT-20-40-60, BOI-BIC-AMT-20-20, BOI-BIC-AMT-10-20, BOI-BIC-CHAMP-40-20) en PDF, hors dépôt, et le verificateur-fiscal les lit :
  ouvre des golden « exemple officiel » et peut lever V100 à V111 ; (b) on avance sans BOFiP, sur cas construits seulement.
- **Q4 — Un ou plusieurs biens** : (a) plusieurs biens par déclarant dès J17 (limite 39 C par bien, V109 ; modèle de données définitif) ;
  (b) un bien unique par déclarant d'abord (plus simple, mais migration du fichier si l'on passe ensuite à plusieurs biens).
- **Q5 — Lien avec le module IR** : (a) le module Location meublée **écrit** ses résultats dans les cases du module IR (5NA…, 5GA à 5GJ) par un
  contrat neutre, cases IR alors en lecture seule avec mention de l'origine ; (b) il **affiche** une fiche de report et l'utilisateur recopie
  (aucune dépendance, mais double saisie et risque d'oubli) ; (c) au choix de l'utilisateur, avec un bouton « reprendre dans le module IR ».
- **Q6 — Recettes** : (a) un total annuel avec l'option super-simplifiée en case à cocher (V107, recommandé) ; (b) créances acquises seulement.
- **Q7 — Cas construits comme golden** : accepter des golden « cas construit » (source : article + Vxx, double calcul indépendant) pour la
  partie sans exemple officiel, en sachant qu'ils figent une lecture et ne vérifient rien d'externe ? Sinon, aucun golden sur le résultat
  réel, seulement des tests unitaires et la chaîne au simulateur.
- **Q8 — Affichage du cumul des amortissements admis en déduction** (utile à une cession, LF 2025 art. 84) : l'afficher dès J18 (information,
  sans calcul de plus-value) ou attendre un jalon « cession » ?

## 8. Lecture des fiches BOFiP (jalon J17, 2026-11-30)

Ajout du 2026-11-30 (D43 validée). Fiches téléchargées par Broly, **conservées hors dépôt** ; seules leurs références figurent ici, règles
reformulées. Lues en entier par le verificateur-fiscal ; vérifiées le **2026-11-30** ; exportées le 2026-11-30 (version en vigueur à cette date).
Une fiche antérieure à 2025 non modifiée depuis est tenue pour applicable aux revenus 2025, sous réserve d'un texte légal postérieur.

| Fiche | Publiée le | Utile pour |
|---|---|---|
| BOI-BIC-CHAMP-40-20-20260819 (annexe BOI-BAREME-000044-20260819) | 2026-08-19 | V100, V102, V109, V115, V116 ; § 55, 60 et bloc jurisprudentiel du § 58 ajoutés en 2026 |
| BOI-BIC-AMT-10-30-20-20130923 | 2013-09-23 | V102, V113 ; exemple § 30 |
| BOI-BIC-AMT-10-40-20170104 | 2017-01-04 | V101 (sommaire) |
| BOI-BIC-AMT-20-20-20-30-20120912 | 2012-09-12 | V106 |
| BOI-BIC-CHG-20-30-10-20170301 | 2017-03-01 | V103 |
| BOI-BIC-DEF-20-20-20120912 | 2012-09-12 | V116 (art. 156) |
| BOI-BIC-PVMV-40-50-10-20131216 | 2013-12-16 | hors sujet (crédit-bail) |
| BOI-RFPI-SPEC-20-20-30-20120912 | 2012-09-12 | régime « Robien » (revenus fonciers) : **non transposable** au BIC |

### 8.1 Statut des cas V100 à V116

| Vxx | Statut | Règle reformulée et référence | Effet sur la lecture du § 6 |
|---|---|---|---|
| V100 | **levé** (principe) | Terrain non amortissable ; ventilation terrain / construction faite par le loueur sous sa responsabilité, en principe d'après l'acte, sinon par une méthode d'évaluation ; aucune quote-part forfaitaire (CHAMP-40-20 § 58) | confirmée ; terrain **saisi en valeur** (montant) |
| V101 | partiellement levé | Durée réelle d'utilisation, dans la limite des usages ; aucun chiffre (AMT-10-40 § 1) | confirmée (durées saisies) |
| V102 | partiellement levé | Structure et composants amortis sur leur prix de revient ; droit commun applicable au loueur en meublé ; l'amortissement couvre l'immeuble et les meubles qui le garnissent (AMT-10-30-20 § 70, 80 ; CHAMP-40-20 § 56, 57) | confirmée (composants libres) |
| V103 | partiellement levé | Tolérance facultative : biens de valeur unitaire ≤ 500 € HT en charges ; mobilier : renouvellement courant seulement, équipement initial exclu (CHG-20-30-10 § 1, 20, 30, 40) ; meublé et HT / TTC non traités | lecture retenue (non modélisée, classement saisi) ; seuil automatique non soutenu |
| V104 | toujours non sourcé | — (règle Robien non transposable) | lecture retenue : date de mise en service saisie |
| V105 | toujours non sourcé | — | lecture retenue : jours exacts / jours de l'année ; dotation non arrondie en J17 (voir § 8.3) |
| V106 | partiellement levé | Dégressif exclu pour les biens usagés à l'acquisition et ceux de durée < 3 ans (AMT-20-20-20-30 § 1, 10, 60) ; logement neuf non tranché | linéaire seul, non infirmé |
| V107 | toujours non sourcé | — (CHAMP-40-20 § 56 : le réel suppose une comptabilité) | inchangée |
| V108 | toujours non sourcé | renvoi de CHAMP-40-20 § 57 à BOI-BIC-AMT-20-40-10 (non fourni) | inchangée |
| V109 | partiellement levé | Limite appréciée par bien loué, le bien étant le logement **et ses meubles** sous une limite commune (CHAMP-40-20 § 57) | « par bien » renforcée : chaque immobilisation, mobilier compris, est rattachée à un logement |
| V110 | toujours non sourcé | — | inchangée |
| V111 | toujours non sourcé | — (CHAMP-40-20 § 320-340 : art. 39 G seulement) | inchangée |
| V112 | toujours non sourcé | — | inchangée |
| V113 | toujours non sourcé (ventilation) | base = prix de revient, sans valeur résiduelle (AMT-10-30-20 § 20) | inchangée |
| V114 | toujours non sourcé | — ; règle nouvelle : occupation privée du bien par le loueur (CHAMP-40-20 § 59), voir V117 proposé | inchangée |
| V115 | partiellement levé | Les locations meublées relèvent du seuil de 61 000 € (et non 176 000 €) pour la dispense de bilan (BAREME-000044 § 60) ; sens de l'inégalité à relire (art. 302 septies A bis VI) | **corrige le § 3** : seul 61 000 € concerne le LMNP ; rien à coder |
| V116 | partiellement levé | Art. 156 I 1° ter : report sur les 10 années suivantes, règle stable (CHAMP-40-20 § 240, 250 ; DEF-20-20 § 110, 120) ; art. 39 version 2025 : aucune fiche | art. 39 au 2025-12-31 à relire sur Légifrance |

### 8.2 Exemples chiffrés retenus comme golden « exemple officiel »

- **BOI-BIC-AMT-10-30-20-20130923 § 30** : dotation linéaire d'une année pleine = prix de revient / durée, sans valeur résiduelle (base 160 000 €,
  4 ans, dotation 40 000 €). Exemple BIC hors meublé : il fige la formule linéaire, pas une règle propre au LMNP.
- **BOI-BIC-CHAMP-40-20-20260819 § 340** : immeuble de 350 000 € amorti à 2 % par an, soit 7 000 € (année pleine). Seule la dotation est reprise ;
  la réduction 199 sexvicies, l'art. 39 G et la plus-value sont hors périmètre.
- Aucun exemple sur le prorata temporis, le point de départ, le terrain, le seuil de 500 € ni la limite 39 C : ces cas restent en golden
  **« construit »** (D43, arbitrage 7).
- Exemples écartés : Robien (RFPI-SPEC-20-20-30 § 70, 290 ; non transposables), crédit-bail, déficits LMP ; DEF-20-20 § 30 contient une erreur
  de calcul interne (non utilisé).

### 8.3 Lectures retenues pour J17 (non sourcées, inscrites en Vxx au moment du codage)

- Point de départ : **date de mise en service saisie** par immobilisation (V104) ; aucune dotation avant cette date.
- Prorata : dotation annuelle = base / durée ; première année au prorata des **jours exacts** de détention à compter de la mise en service, rapportés
  au nombre de jours de l'année (365 ou 366) ; **dernière année = valeur nette résiduelle**, de sorte que la somme des dotations égale la base (V105).
- Arrondi : **aucun en J17** (dotations en `decimal` exact) ; l'arrondi à l'euro sourcé par la 2033-NOT-SD 2026 (p. 6) s'appliquera aux lignes déclarées en J18.
- Frais d'acquisition : option saisie une fois pour toutes les immobilisations (ann. III art. 38 quinquies, 1, a) ; incorporés, ventilés au
  prorata terrain / construction (V113) ; déduits, ils sont une charge (J18), pas une immobilisation.
- Faible valeur : aucun seuil automatique ; l'utilisateur classe chaque bien (V103).

### 8.4 Fiches à demander (pour J18 et pour lever V104, V105)

BOI-BIC-AMT-20-10 (linéaire : point de départ, prorata) ; BOI-BIC-AMT-20-40-10 (art. 39 C, biens loués ; **et non** AMT-20-40-60, qui traite des
navires) ; BOI-BIC-AMT-10-40-10 et -30 (durées, taux) ; BOI-BIC-AMT-10-10 (terrains, III § 180) ; fiche des composants (série BOI-BIC-AMT-10-20) ;
BOI-BIC-AMT-20-20-20-10 et -20 (dégressif) ; BOI-BIC-AMT-10-30-10 et fiche de l'ann. III art. 38 quinquies (frais d'acquisition) ;
BOI-BIC-DECLA-30-20-10 (dispense de bilan) et fiche de la comptabilité super-simplifiée. Légifrance : CGI art. 39 au 2025-12-31,
art. 302 septies A bis VI, ann. II art. 22, ann. III art. 38 sexies.

## 8.5 Lecture des fiches BOI-BIC-AMT-20-10 et BOI-BIC-AMT-20-40-10 (jalon J18, 2026-11-30)

Ajout du 2026-11-30 (D43, ajout du 2026-11-30). Fiches hors dépôt, lues en entier par le verificateur-fiscal ; vérifiées le **2026-11-30**.

| Fiche | Publiée le | Contenu utile |
|---|---|---|
| BOI-BIC-AMT-20-10-20120912 | 2012-09-12 | amortissement linéaire : point de départ (§ 110 à 160), annuité et prorata (§ 190 à 250) ; **aucun exemple chiffré** |
| BOI-BIC-AMT-20-40-10-20120912 | 2012-09-12 | **sommaire seulement** (art. 39 C, biens loués) : renvoie à BOI-BIC-AMT-20-40-10-10 (principes), -20 (calcul de l'amortissement déductible), -30 (associés, copropriétaires), -40 (obligations déclaratives), **non fournies** |

| Vxx | Statut | Règle reformulée et référence | Effet |
|---|---|---|---|
| V104 | **levé (principe)** | Départ au jour de la mise en service effective (bien en état de fonctionner selon l'usage prévu) ; exception : date d'acquisition si dépréciation antérieure prouvée (AMT-20-10 § 110, 120, 140, 160) | lecture J17 confirmée ; exception couverte par la saisie |
| V105 | **partiellement levé** | Annuité = prix de revient / durée (§ 190) ; première annuité réduite au prorata du temps écoulé depuis la mise en service, **décompté en jours** (§ 240) ; sortie en cours d'exercice : dotation pour la période d'utilisation (§ 250) ; cumul plafonné au prix de revient (§ 210) | jours exacts confirmés, base 360 jours sans appui ; dénominateur, dernière année, jour de sortie et arrondi non écrits : lecture J17 maintenue, **aucune contradiction** |
| V108 | non sourcé | relève de BOI-BIC-AMT-20-40-10-20 (non fournie) | lecture du § 6 codée en J18 |
| V109 | partiellement levé (inchangé) | seule source : CHAMP-40-20 § 57 | « par bien » codée en J18 |
| V110 | non sourcé | — | lecture du § 6 codée en J18 |
| V111 | non sourcé | AMT-20-10 § 340 (réévaluations, ancien art. 32 ann. III) **non transposable** au différé 39 C | cessation et cession : J19 ou hors périmètre |
| V117 | **levé pour les recettes** ; non sourcé pour le « loyer acquis » | Le loueur non professionnel qui occupe le bien ajoute à ses produits la valeur locative réelle de la période occupée (CHAMP-40-20 § 59, al. 1 et 2 ; CGI art. 38) | ajoutée aux recettes ; inclusion dans le « loyer acquis » de 39 C II.2 : lecture retenue, alternative en V117 |
| V118 | non sourcé | Tolérance formulée en valeur unitaire **hors taxes** ≤ 500 € (CHG-20-30-10 § 20, 30, 40) ; loueur non redevable de la TVA non traité | seuil affiché pour information seulement (D43, ajout 4) |

Également non sourcés : arrondi des dotations ; limite 39 C pour un bien loué une partie de l'année ; lignes 2033-B (V112) ; indivision. Aucun exemple chiffré
de l'art. 39 C : les golden J18 sont **« construits »**. **Fiches à demander** : BOI-BIC-AMT-20-40-10-20 (priorité), -10, -40, -30 ; fiche du prix de revient
des immobilisations et de la TVA non récupérable (V118, identifiant à confirmer).

## 8.6 Lecture des sous-fiches de l'art. 39 C et de BOI-BIC-CHG-40-30 (jalon J19, 2026-11-30)

Ajout du 2026-11-30 (D43, ajout du 2026-11-30 sur les points J18). Fiches hors dépôt, lues en entier par le verificateur-fiscal ; vérifiées le **2026-11-30**.

| Fiche | Publiée le | Contenu utile |
|---|---|---|
| BOI-BIC-AMT-20-40-10-10-20120912 | 2012-09-12 | personnes et opérations visées ; location meublée incluse (§ 70) ; prêt gratuit et louage de services (résidences services) exclus (§ 90) |
| BOI-BIC-AMT-20-40-10-20-20170301 | 2017-03-01 | calcul : loyer acquis (§ 50), charges afférentes (§ 60) et non afférentes (§ 70), période de location (§ 1, al. 2), exemple (§ 90), **plusieurs biens : limite globale** (§ 100) |
| BOI-BIC-AMT-20-40-10-30-20120912 | 2012-09-12 | report des différés en sus de l'annuité (§ 1, 10, 40), exemples (§ 70, 150, 190, 200), **cessation de la location** (§ 130 à 150), cession (§ 160, 170) |
| BOI-BIC-AMT-20-40-10-40-20130826 | 2013-08-26 | suivi des différés par bien (§ 1 ; modèle BOI-FORM-000038-20130826) ; 2084-SD réservée aux sociétés de personnes |
| BOI-BIC-CHG-40-30-20181003 | 2018-10-03 | droits d'enregistrement déductibles l'exercice de la dette certaine (§ 40) ; TVA non récupérable comprise dans le prix de revient (§ 70, 110, 120) |

**Fiche manquante** : la fiche du prix de revient des immobilisations (probablement BOI-BIC-AMT-10-30-10, identifiant à confirmer) ; BOI-BIC-AMT-10-30-20 (deux copies, texte identique) n'est pas cette fiche.
Le code de la sécurité sociale (art. L. 611-1, 5° et 6°, LEGIARTI000042683852, version en vigueur au 2025-12-31) et la brochure IR 2026 (p. 173-174) ont été lus pour 5NM / 5WE.

| Vxx | Statut | Règle reformulée et référence | Effet sur J18 |
|---|---|---|---|
| V105 | partiellement levé (inchangé) | rien de transposable (base 360 jours de -20 § 250 propre aux sociétés de personnes) | lecture maintenue |
| V107 | partiellement levé | loyer de la limite = loyer **acquis** (couru), quelle que soit la date de perception, augmenté des dépenses du propriétaire mises à la charge du locataire (-20 § 50) | aucun chiffre contredit ; total saisi = loyer couru |
| V108 | **levé** (dotation d'abord) | différé déduit **en sus de l'annuité normale** dans la limite (-30 § 10, 40) ; ordre entre années d'origine non fixé, sans effet fiscal | confirmée |
| V109 | **levé : limite globale** | plusieurs biens : limite appréciée **globalement** sur l'ensemble des loyers et charges du titulaire, fraction exclue répartie entre les biens dont l'amortissement excède leur loyer net (-20 § 100) ; location sur une partie de l'année : seule la fraction de dotation des périodes de location est limitée (-20 § 1, al. 2) | **contredite** : golden `lmnp-res-C5` faux (titulaire 2 000 et non 4 000), remplacé |
| V110 | partiellement levé | charges afférentes : gestion, entretien, assurance, intérêts, taxe foncière, charges de montage (-20 § 60) ; **exclues** de la limite : charges de l'activité non afférentes aux biens (comptabilité, honoraires juridiques, domiciliation, -20 § 70) ; droits d'enregistrement : exercice de la dette certaine (CHG-40-30 § 40) | intérêts et frais d'acquisition confirmés ; catégorie hors limite à ajouter |
| V111 | cessation **levée** ; cession partiellement (analogie) | premier exercice **entier** sans location : stock du bien imputé sur le bénéfice du titulaire sans créer de déficit, reste reportable (-30 § 130 à 150, § 200) ; cession : différé majorant la VNC pour l'activité professionnelle (-30 § 160) ; immeuble LMNP : plus-value des particuliers (CHAMP-40-20 § 270, CGI art. 150 VB III) | à coder en J19 |
| V112 | partiellement levé | suivi des différés par bien (-40 § 1, FORM-000038) ; lignes 318 / 350 non traitées | lecture maintenue ; état de suivi par bien affiché |
| V117 | partiellement levé (2ᵉ volet) | loyer acquis = loyers courus et charges refacturées (-20 § 50) ; la période d'occupation privée n'est pas une période de location (-20 § 1, al. 2) | **contredite** : valeur locative exclue du loyer acquis ; golden `lmnp-res-C6` remplacé |
| V118 | partiellement levé | TVA non récupérable comprise dans le prix de revient (CHG-40-30 § 70, 110), charges TTC (§ 120) ; tolérance de 500 € formulée hors taxes (CHG-20-30-10) | inchangé (affichage) |
| V119 | non sourcé | — (exemple -30 § 70 sans écart entre les deux lectures) | lecture maintenue |

**Exemples officiels transposés** (golden « exemple officiel transposé » : contexte société de personnes ou location, arithmétique de l'art. 39 C II) : E1 (-30 § 200), E2 (-30 § 70 et § 190),
E3 (-20 § 90, étape 39 C seule, art. 39-4 non modélisé), E4 (-30 § 150, cessation ; stock d'entrée repris tel quel, incohérence interne de l'exemple signalée).

**Lectures retenues pour J19 (non sourcées, inscrites en Vxx au moment du codage)** : répartition de la fraction exclue au prorata des **excédents** de dotation sur le loyer net ; différés antérieurs
imputés du plus ancien au plus récent tous biens confondus ; cessation : imputation de la limite 39 C d'abord, puis stock des biens en cessation sur le bénéfice restant ; cession du bien : stock
éteint (affiché, non déductible), plus-value hors périmètre ; 5NM / 5WE : **choix saisi par titulaire**, alerte d'information au-delà de 23 000 € de recettes (CSS art. L. 611-1, 6°) ;
part du loyer afférente au terrain (-20 § 50, al. 3) : non modélisée. Déficits : inchangé (niveau du foyer, R3, R5 de D42).

## 8.7 Lecture de BOI-BIC-AMT-10-30-10 et relecture pour J20 (2026-12-01)

Ajout du 2026-12-01 (D43, ajout du 2026-12-01). Fiches hors dépôt, lues en entier par le verificateur-fiscal ; vérifiées le **2026-12-01**.

| Fiche | Publiée le | Contenu utile |
|---|---|---|
| BOI-BIC-AMT-10-30-10-20170104 | 2017-01-04 | base de l'amortissement : prix de revient (§ 1, 10), cumul plafonné au prix de revient (§ 20), biens réévalués (§ 30), renvoi à BOI-BIC-AMT-10-30-30-10 (§ 40) ; **rien** sur les frais accessoires, la TVA non récupérable, le seuil de 500 € ni les loueurs non redevables de la TVA |
| BOI-BIC-AMT-20-40-10-20-20170301 | 2017-03-01 | § 100, al. 2 : fraction exclue répartie entre les biens dont l'amortissement excède le loyer net, au prorata du **loyer net** de chaque bien concerné |
| BOI-BIC-AMT-20-10-20120912 | 2012-09-12 | § 250, al. 1 : cession en cours d'exercice : amortissement de la période d'utilisation, au taux habituel ; al. 2 : dispense possible (sauf biens du 4 de l'art. 39) |
| BOI-BIC-CHAMP-40-20-20260819 | 2026-08-19 | § 270 : locaux d'habitation : plus-value des particuliers ; § 280 : meubles et autres éléments de l'actif : art. 39 duodecies et suivants (BIC) |

| Vxx | Statut | Règle reformulée et référence | Effet |
|---|---|---|---|
| V118 | **inchangé** (partiellement levé) | AMT-10-30-10 muette ; indice indirect : TVA récupérable → prix de revient HT (AMT-20-40-10-20 § 90, note), concordant avec CHG-40-30 § 70 ; seuil de 500 € formulé HT seulement (CHG-20-30-10) | seuil toujours affiché pour information ; fiche suivante : BOI-BIC-AMT-10-30-30-10 (aussi pour V113) |
| V120 | **partiellement levé** | prorata des loyers nets (-20 § 100, al. 2) ; cas limites (poids nul, part plafonnée, reliquat) non sourcés | **contredit** la lecture J19 : golden `lmnp-res-C14` remplacé par `C16` |
| V123 | **partiellement levé** | dotation de l'exercice de cession au prorata de la période d'utilisation (AMT-20-10 § 250, al. 1) ; décompte et jour de cession non écrits ; dispense (al. 2) non modélisée (V127) ; meubles cédés : résultat BIC (CHAMP-40-20 § 280) non modélisé (V128) | **contredit** la lecture J19 (dotation entière) : golden `lmnp-res-C15` remplacé par `C17` |

## 8.8 Lecture de BOI-BIC-AMT-10-30-30-10 (jalon J21, 2026-12-01)

Ajout du 2026-12-01 (D43, ajout du 2026-12-01 (2), point 5 : fiche téléchargée par Claude Code depuis bofip.impots.gouv.fr, version en vigueur, conservée hors dépôt). Lue en entier par le
verificateur-fiscal ; vérifiée le **2026-12-01**.

| Fiche | Publiée le | Contenu utile |
|---|---|---|
| BOI-BIC-AMT-10-30-30-10-20140908 | 2014-09-08 (en vigueur depuis) | valeur d'origine des biens acquis à titre onéreux : prix d'achat net des remises, coûts directs de mise en état (§ 10) ; taxes et impôts indirects compris dans le prix de revient, TVA récupérable déduite (§ 20, 60, 90) ; frais d'acquisition (droits de mutation, honoraires, commissions, frais d'actes) incorporés à l'immobilisation à laquelle ils se rapportent ou passés en charge, option globale (hors titres) et irrévocable (§ 50, CGI ann. III art. 38 quinquies) ; primes à la construction sans effet (§ 30) ; prix de l'acte authentique (§ 140, 150) ; viager (§ 230, 330) ; première inscription : valeur d'origine (§ 470), immeuble de l'exploitant inscrit en cours d'exploitation : valeur réelle (§ 480) |

| Vxx | Statut | Règle reformulée et référence | Effet |
|---|---|---|---|
| V118 | **partiellement levé** | loueur sans droit à déduction : prix de revient **TTC** (§ 20, 60, 90 ; concorde avec CHG-40-30 § 70, 110) ; seuil de 500 € formulé HT seulement (CHG-20-30-10), cas du loueur non redevable non traité | seuil toujours affiché pour information ; saisir le prix TTC si la TVA n'est pas récupérable |
| V113 | **partiellement levé** | option globale et irrévocable, frais rattachés à l'immobilisation qu'ils concernent (§ 50) ; **clé de ventilation entre terrain et construction non sourcée** (ni confirmée ni contredite) ; mobilier acquis par le même acte non traité | lecture J17 maintenue (prorata des valeurs d'origine, reste au dernier élément) |

Non codé, à arbitrer : valeur d'inscription d'un bien privé affecté ensuite à la location meublée (valeur d'origine, § 470, ou valeur réelle, § 480 : la fiche ne tranche pas pour le LMNP) ;
coûts d'emprunt incorporables (§ 10, ann. III art. 38 undecies) : non modélisé, intérêts en charge (V110). Comportements de la cession sans source (sortie de composant le jour de la cession,
mise en service à partir de la cession) : lectures retenues inscrites en V129 et V130 au moment du codage (J21).

## 8.9 Sources du guide utilisateur (jalon J22, 2026-12-01)

Ajout du 2026-12-01 (D44). Relecture par le verificateur-fiscal des références citées dans `docs/guide/guide-lmnp.md` ; fiches hors dépôt (`~/bofip`), articles sur Légifrance ; vérifié le **2026-12-01**.
Aucune règle ni aucun paramètre nouveau n'est codé : le guide décrit les lectures déjà retenues (§ 8.1 à 8.8, cas V).

| Référence | Lecture retenue pour le guide |
|---|---|
| BOI-BIC-CHAMP-40-20-20260819 § 58 (et CGI ann. III art. 38 sexies) | terrain non amortissable ; ventilation terrain / construction par le loueur, en principe d'après l'acte, sinon par une méthode d'évaluation ; la fiche ne donne aucun pourcentage forfaitaire |
| BOI-BIC-AMT-10-40-20170104 § 1 | durée réelle d'utilisation, dans la limite des usages ; aucun chiffre (fiche-sommaire) |
| BOI-BIC-AMT-10-30-20-20130923 § 70 ; CHAMP-40-20 § 57 ; CGI ann. II art. 15 bis | amortissement par composants ; immeuble et meubles le garnissant (le § 80 traite de la dépréciation : non cité) |
| BOI-BIC-AMT-20-10-20120912 § 120, 140, 160, 240 | départ à la mise en service effective (exception : dépréciation antérieure prouvée) ; première annuité décomptée en jours (dénominateur non écrit : V105) |
| BOI-BIC-AMT-10-30-30-10-20140908 § 50 ; CGI ann. III art. 38 quinquies | frais d'acquisition incorporés ou en charges, option globale et irrévocable (clé de ventilation : V113) |
| BOI-BIC-AMT-20-40-10-20-20170301 § 50, 60, 70, 100 | loyer acquis (couru, charges refacturées) ; charges afférentes (dont charges des emprunts d'acquisition, assurance, taxes foncières, gestion, avec un « notamment ») ; comptabilité hors limite ; limite globale par titulaire. Frais de dossier, de garantie, assurance emprunteur et copropriété non nommés : rangés dans les charges du bien **comme lecture de l'exemple** |
| BOI-BIC-AMT-20-40-10-30-20120912 § 1, 10 ; CGI art. 39 C, II | différés déduits en sus de l'annuité, dans la limite ; aucun délai de report fixé par le texte (le « indéfiniment reportables » du § 200 vise l'ancien art. 31 A : non cité) |
| CGI art. 1400 (LEGIARTI000034110958) et art. 1415 (LEGIARTI000051219169) | taxe foncière établie au nom du propriétaire actuel, pour l'année entière d'après les faits au 1er janvier ; remboursement d'un prorata au vendeur : aucune source lue, non traité par le guide |
| CGI art. 156, I, 1° ter ; CHAMP-40-20 § 240, 250 | déficit LMNP imputable sur les seuls revenus de cette activité des dix années suivantes |
| CSS art. L. 611-1, 6° (LEGIARTI000042683852) ; CGI art. 155, IV, 2 (LEGIARTI000053544949) | le seuil de 23 000 € figure à l'art. 155 IV 2, auquel renvoie le CSS ; formulation neutre (cases 5NM / 5WE au choix de l'utilisateur, V124, V125) |
| BOI-BIC-CHG-20-30-10-20170301 § 20, 30 | tolérance facultative ≤ 500 € HT ; mobilier : renouvellement courant seulement, pas l'équipement initial ; logements meublés non traités (V103, V118) |

Exemples chiffrés du guide (G1 à G3) : jeux « construits, guide » (`tests/ImpotSource.Core.Tests/Golden/Guide/`), second calcul indépendant du verificateur-fiscal identique au centime. Réserve : l'exercice 2026 (G2) et le glissement des cases 5GA à 5GJ pour les revenus 2026 et 2027 sont extrapolés (formulaires non publiés).
