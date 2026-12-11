# Cadrage de l'import PDF des avis et des bilans — jalon J35

Note de cadrage du 2026-12-03. **Aucun code.** Décision proposée : **D53** (en attente de Broly). Aucun amendement de SPEC dans ce jalon : il suivra les arbitrages (§ 9) et une
décision d'adoption. Base : `archive/travail` en `daf6b9c` (version 0.33.0, clôture publiée en `a5c9179` sur `origin/main`). Notes modèles : `docs/fiscal/lmnp-reel-cadrage.md` (J16),
`docs/fiscal/taxe-fonciere-cadrage.md` (J24), `docs/cadrage-parcours-questions.md` (J28).

> **ImpotSource simule, il ne conseille pas.** Simulation indicative, sans valeur de conseil ; seul l'avis d'imposition fait foi (SPEC § 1).
> L'import aide à **remplir** les champs ; il ne dit ni quelle option choisir, ni quelle démarche engager.

**Orientation de Broly du 2026-12-03** (à l'origine du jalon) : importer un PDF et que l'application en sorte les informations utiles, pour remplir le parcours par questions sans recopier à la main.
Elle prolonge la décision de principe consignée dans D50 et dans `docs/cadrage-parcours-questions.md` § 11 (2026-12-03).

**Contraintes fermes** (rappel de la demande ; non soumises à arbitrage) :
- **100 % local** : aucune API d'intelligence artificielle, aucun service en ligne ; aucune donnée ne quitte le poste (SPEC § 7, « Aucune communication réseau »).
- **Lecture de la couche texte du PDF** (comme l'import de la déclaration, J13 : PdfPig, mots positionnés, refus d'un PDF scanné « PDF sans texte ») : libellés repères, puis montant sur la même ligne
  ou à une position relative.
- **Écran de relecture obligatoire avant tout calcul** : chaque valeur trouvée est montrée avec son libellé source, modifiable ; rien n'est retenu sans confirmation.
- **OCR local libre** (licence compatible MIT, sans GPL ni AGPL) pour les PDF scannés : étudié ici (§ 5), réalisé en second temps seulement.
- **Aucun PDF réel dans le dépôt** : tests sur des PDF fictifs générés ou reconstitués ; aucune donnée de Broly. Aucune mention de produit tiers ; aucun code d'outil tiers lu.

Tous les exemples de cette note sont **fictifs**.

## 1. Documents visés et ce qu'on veut en tirer

Les colonnes « Où va la valeur » renvoient aux champs existants des modules (aucun champ nouveau n'est proposé, sauf mention). Le statut « sourcé » est celui du § 2.

### 1.1 Avis d'impôt sur le revenu (module IR, module Taxe foncière)

| Donnée demandée | Figure sur l'avis d'après les sources admises ? | Où va la valeur | Usage proposé |
|---|---|---|---|
| Revenu fiscal de référence | Oui, implicitement (consigne de la 2042 K) ; libellé non décrit | Module Taxe foncière, « Ma situation », RFR (D49) | Proposé au module TF (même rôle que le bouton « Reprendre de l'impôt sur le revenu ») ; **comparaison** avec le RFR recalculé du module IR |
| Nombre de parts | **Non sourcé** | Module TF, nombre de parts (D49) | Comme le RFR, si le repère est établi sur un avis réel (§ 2.6) |
| Impôt (net, à payer ou à restituer) | Non sourcé par une source admise (seul le LPF, hors liste, prévoit le total à acquitter) | Aucun champ : c'est un **résultat** du moteur | **Comparaison seulement** (mode vérification, SPEC § 6), jamais une saisie |
| Taux de prélèvement à la source | **Non sourcé** sur l'avis (présenté par la 2042 K AUTO et l'écran de fin de la déclaration en ligne) | Aucun champ : ligne du résultat (D50, J29) | Comparaison seulement, si le repère est établi |
| Acomptes | **Non sourcé** sur l'avis ; préremplis sur la 2042 K (8HW/8IW, 8HX/8IX) | Cases 8HW… (catalogue IR) | Par la déclaration (§ 1.2), pas par l'avis |
| Plafonds d'épargne retraite (6PS/6PT) | **Non sourcé** sur l'avis ; **imprimés sur la 2042 K** (« Plafond de déduction pour information », page 4) | Cases 6PS/6PT | Par la déclaration (§ 1.2), pas par l'avis : **écart avec la demande** (§ 2.1, § 8) |
| Reports « indiqués sur votre avis d'impôt » : excédent de dons (7XS à 7XY), déficits de RCM (2AA à 2AR), 6HP à 6HR, 7WP, 7CT à 7DP, 7BS à 7BW, 8TO, réduction outre-mer | **Oui** (brochure, voir § 2.1) ; libellés non décrits | Cases correspondantes **gérées par le moteur** (catalogue de Presentation) ; les autres listées « ignorées » avec leur motif, comme en J13 | Saisie, statut « à vérifier » |
| Déficits globaux (6FA à 6FL), fonciers (4BD), LMNP (5GA à 5GJ) | **Non sourcé** sur l'avis | Cases correspondantes | Rien tant qu'un repère n'est pas établi ; jamais deviné |

L'avis IR est un document de **contrôle** plus qu'un document de saisie : la plupart des montants qu'il porte sont des résultats que le moteur recalcule. Son apport à la saisie se limite aux reports
et à la situation du module Taxe foncière.

### 1.2 Déclaration préremplie (déjà couverte en J13)

- **Couvert** (D32 à D39, `docs/import-declaration-pdf.md`) : le PDF de la déclaration en ligne (rubrique « Documents » de l'espace particulier) ; récapitulatif des pages 3 et suivantes (source des
  montants) ; situation, personnes à charge, cases T, L, P, F ; années de naissance 0DA et 0DB ; validé par Broly sous Windows sur sa déclaration réelle en 0.13.6 (clôture du 2026-11-29 (6)).
- **Limites connues** (state.md, J13 et correctifs) : années de naissance des enfants, lettres N, W, S, G (cadre A) et J, N (cadre D) non gérées (aucun champ) ; une situation ambiguë garde
  « C » et est signalée ; l'application de l'import crée un **nouveau foyer** (tous les champs remis à leur valeur initiale) ; remarques non bloquantes reportées (limite du cadre C, signalements d'années).
- **Nouveau, d'après le § 2.2** : le plafond d'épargne retraite et la CSG déductible sont **imprimés sur la 2042 K** (page 4). La 2042 papier n'est plus envoyée à qui a déclaré en ligne l'année
  précédente (brochure p. 67) ; **aucune source ne dit si le PDF de la déclaration en ligne porte ce plafond** : à établir sur l'empreinte d'un PDF réel (méthode D34), hors dépôt. C'est le seul
  chemin sourcé pour 6PS/6PT ; il reste soumis à D51 (calcul refusé si 6NS > 0 et 6PS non saisie).

### 1.3 Avis de taxe foncière (module Taxe foncière)

Lignes de saisie de D48, supposées lisibles sur l'avis (usage du module) et **à constater sur empreinte**, hors le contenu sourcé au § 2.3 (TEOM, frais, taxes annexes, mention du 1391 B) : revenu net cadastral ; par collectivité (commune, intercommunalité, syndicat, TSE, GEMAPI, taxe additionnelle
d'Île-de-France) base nette, taux et cotisation ; TEOM (taux, base, part incitative, cotisation) ; frais par catégorie ; total ; montant à payer. Usage : remplir la vue experte du module (donc les
réponses du parcours « Lire votre avis », qui se déduisent des champs, D50) et laisser le **mode vérification** (D48) comparer le recalcul à l'avis. La section « Ma situation » ne vient pas de l'avis.

### 1.4 Liasse ou bilan LMNP du comptable (module Location meublée)

Postes du jeu G4 et de la partie B du guide : immobilisations par composant (terrain, construction, agencements, mobilier) en valeur brute ; amortissements cumulés ; dotations de l'exercice ;
loyers ; charges (impôts et taxes, charges financières, autres charges externes) ; résultat comptable et fiscal ; amortissements différés (art. 39 C) ; déficits. Deux familles de documents :
- la **liasse fiscale** (2031-SD, 2031 bis-SD, 2033-A à 2033-G) : formulaires officiels, libellés et **codes de ligne numériques** imprimés (§ 2.4) ;
- le **bilan « de cabinet »** (présentation propre au cabinet, souvent simplifiée : « Terrains », « Constructions », « Amortissement constructions », sans durée ; D46, G4) : aucune forme décrite,
  **grande variété** de libellés, de colonnes (exercice N et N-1), de signes et de regroupements selon les cabinets.

Les montants de la liasse décrivent un exercice **passé** (en général N-1) : ils servent à la **reprise** (bascule de la partie B du guide : valeur d'origine et date de mise en service de chaque
composant, cumul de contrôle, durée déduite de D46) et au **contrôle**, pas à la saisie de l'exercice calculé (loyers et charges de l'année des revenus).

## 2. Ce que les sources admises disent de la forme de chaque document

Rapport du verificateur-fiscal du 2026-12-03 (toutes consultations de ce jour). « Brochure » : brochure pratique IR 2026 (impots.gouv.fr, `brochure/ir_2026/pdf_integral/Brochure-IR-2026.pdf`),
folios imprimés. Les fiches BOFiP lues sont conservées hors dépôt (`~/bofip`, D43) ; seules les références entrent ici.

### 2.1 Avis d'impôt sur le revenu : **aucune description de la mise en page**

- Aucune source admise ne décrit les rubriques, les libellés exacts ni l'emplacement d'une donnée sur l'avis IR.
- **Présence sourcée** de certaines données : RFR (consigne imprimée sur la 2042 K : « revenu fiscal de référence : reportez-vous à votre dernier avis d'impôt sur le revenu », spécimen reproduit
  dans la brochure) ; reports « indiqués sur votre avis d'impôt » : dons 7XS à 7XY (p. 244), déficits de RCM 2AA à 2AR (p. 134), 6HP à 6HR (p. 235), 7WP (p. 251-252), 7CT à 7DP (p. 288),
  7BS à 7BW (p. 291), 8TO (p. 301), réduction outre-mer (« dernier avis », p. 314) ; CSG déductible « en principe » (p. 329) ; situation de parent isolé (p. 78).
- **Non sourcé** sur l'avis : nombre de parts ; taux de PAS (CGI art. 204 H, I-4 : taux « communiqué au contribuable », support non précisé ; art. 204 M et BOI-IR-PAS-20-20-10 (version du
  2026-04-07), BOI-IR-PAS-20-20-30 (version du 2022-05-16) muets) ; acomptes ; plafonds d'épargne retraite (BOI-IR-BASE-20-50-20, version du 2026-08-10, muet sur le support) ; stocks de
  déficits 6FA à 6FL, 4BD, 5GA à 5GJ.
- Le CGI art. 1417 définit le RFR sans citer de document. Le **LPF art. L253** (contenu minimal de l'avis : total à acquitter, dates) **n'est pas une source admise** (CLAUDE.md) ; il n'est pas
  nécessaire ici : le repère d'un montant se constate sur le document, il ne se déduit pas d'un texte.

### 2.2 Déclaration préremplie (2042 K) : **forme décrite** (spécimen reproduit par la brochure)

- Contenu préimprimé (brochure p. 67) : salaires, pensions, RCM, emploi à domicile, avance, PAS de l'année ; page 4 : plafonds de déduction de l'épargne retraite, CSG déductible, plus-values en report.
  La 2042 K AUTO présente en plus l'impôt calculé et le taux de PAS.
- Plafond d'épargne retraite : « calculé lors de l'imposition des revenus de 2024, est imprimé sur la déclaration des revenus 2025 » (p. 232), libellé « Plafond de déduction pour information » ;
  6PS/6PT/6PU servent à le **corriger**. Lecture du verificateur-fiscal : le montant imprimé est le plafond global, fractions reportées comprises (aucune ventilation décrite) ; à inscrire en cas V
  au moment où son import sera codé.
- Le PDF de la déclaration en ligne (seul document importé en J13) reste régi par D32 à D39 ; sa structure réelle a été établie par empreinte (D34, D35), pas par une source.

### 2.3 Avis de taxe foncière : **aucune description de la mise en page** (cadrage TF § 6 confirmé)

Aucun libellé ni aucune rubrique décrits. Le **contenu** est en revanche mieux sourcé que ne le dit le cadrage TF § 6 : TEOM sur le même avis que la taxe foncière, seuil de 12 € « par avis »
(BOI-IF-AUT-90-10, version du 2024-07-03, § 410 ; § 80 : avis portant la seule TEOM pendant une exonération temporaire) ; montant total des frais de gestion indiqué sur l'avis (brochure p. 350) ;
taxes annexes sur le même avis (BOI-IF-AUT-70, version du 2024-06-19, § 520) ; avis portant la mention du dégrèvement de l'art. 1391 B (BOI-IF-TFB-10-55-40, version du 2023-06-27, § 90).
**Erreur relevée dans le cadrage TF § 6** : la ligne « RFR N-1, nombre de parts → avis d'impôt sur le revenu » cite les art. 1417 IV et 194, qui ne disent pas où se trouvent ces données ; à corriger
par un ajout daté à ce cadrage (proposé à l'étape 0 du jalon de l'avis TF, § 8).

### 2.4 Liasse 2031 / 2033 : **forme décrite par les formulaires officiels** (cerfa et notice 2026)

Sources : 2033-SD 2026 (cerfa 15948*08, `formulaires/2033-sd/2026/2033-sd_5394.pdf`), notice 2033-NOT-SD 2026 (`2033-sd_5395.pdf`), 2031-SD et 2031 bis-SD 2026 (cerfa 11085*28,
`formulaires/2031-sd/2026/2031-sd_5396.pdf`) ; codes et libellés vérifiés sur l'image des formulaires.

| Poste | Tableau | Libellé imprimé et code |
|---|---|---|
| Immobilisations corporelles | 2033-A | « Immobilisations corporelles » 028 (brut), 030 (amortissements), net sans code ; **terrains et constructions non séparés** |
| Terrains | 2033-C I | « Terrains » 420 / 422 / 424 / 426 (brut début, augmentations, diminutions, brut fin) ; amortissements 510 à 516 |
| Constructions | 2033-C | « Constructions » 430 à 436 ; amortissements 520 / 522 / 524 / 526 |
| Agencements | 2033-C | « Installations générales, agencements, aménagements divers » 450 à 456 ; amortissements 540 à 546 |
| Mobilier | 2033-C | aucune ligne « mobilier » ; candidat « Autres immobilisations corporelles » 470 à 476, amortissements 560 à 566 (rattachement non dit par la notice : lecture à inscrire en cas V) |
| Amortissements cumulés | 2033-C II | colonne « Montant des amortissements à la fin de l'exercice » (5x6, total 576) |
| Dotations de l'exercice | 2033-C II, 2033-B | 2033-C : « Augmentations : dotations de l'exercice » (5x2, total 572) ; 2033-B : « Dotations aux amortissements » 254 |
| Loyers | 2033-B | aucune ligne « loyers » ; candidats « Production vendue — Services » 218 (notice : « locations diverses ») ou « Autres produits » 230 ; total 232 (rattachement non tranché, déjà noté au cadrage LMNP § 3) |
| Impôts et taxes | 2033-B | « Impôts, taxes et versements assimilés » 244 |
| Charges financières | 2033-B | « Charges financières (V) » 294 |
| Autres charges externes | 2033-B | « Autres charges externes » 242 |
| Résultat comptable | 2033-B, 2033-A | 310 ; 312 / 314 ; 2033-A « Résultat de l'exercice » 136 |
| Résultat fiscal | 2033-B, 2031 | 352 / 354 (avant imputation des déficits) ; 370 / 372 (après) ; 2031-SD cadre C, 2031 bis-SD cadre I (locations meublées non professionnelles) |
| Déficits reportables | 2033-B, 2033-D II | 360 ; cadre II de la 2033-D « normalement servi par les seules entreprises relevant de l'IS » (notice p. 14) : à l'IR, le report se suit sur la 2042 (5GA à 5GJ) |
| Amortissements différés (art. 39 C) | aucune ligne dédiée | 318 et 350 : candidats génériques, non sourcés pour l'art. 39 C (V112) |

**Suivi de l'art. 39 C** : modèle facultatif **BOI-FORM-000038-20130826** (BOI-BIC-AMT-20-40-10-40-20130826 § 1), un état **par bien**, lignes A à H (B : non déduits antérieurs ; C : non déduits de
l'exercice ; G : imputation des différés antérieurs ; H : restant à reporter) ; **sans ventilation par année d'origine**, alors que l'écran de reprise du module (et la partie B du guide) attend le stock
par année d'origine. Les codes de ligne sont millésimés : à revérifier chaque année.

### 2.5 Bilan « de cabinet » : **aucune description**

Confirmé : aucune source admise ne décrit la présentation d'un bilan propre au cabinet. Les lignes séparées « Terrains » et « Constructions » n'existent officiellement que sur la 2033-C ; le
document de G4 est donc soit une 2033-C, soit un bilan de cabinet sans forme sourcée.

### 2.6 Conséquence : d'où viennent les libellés repères

| Document | Forme | Source des repères |
|---|---|---|
| Liasse 2033 / 2031 | formulaire officiel | **codes de ligne et libellés imprimés** du cerfa du millésime (source citée, vérifiable) |
| État de suivi 39 C | modèle BOFiP facultatif | lignes A à H du modèle ; un état de cabinet peut s'en écarter |
| PDF de la déclaration en ligne | constaté (D35) | déjà établi ; le plafond d'épargne retraite reste à constater |
| Avis IR, avis TF, bilan de cabinet | **aucune description** | **à constater sur des documents réels de Broly, hors dépôt**, par empreinte anonymisée relue par lui (méthode D34/D35), puis décrits dans le dépôt sans aucun montant et reproduits par des PDF fictifs reconstitués (arbitrage 4) |

Un repère constaté sur un seul document réel reste une **hypothèse** (comme D32) : il est inscrit comme tel, et l'écran de relecture ne présente jamais une valeur comme sûre sur ce seul fondement (§ 3.5).

## 3. Méthode d'extraction

Même chaîne que l'import de la déclaration (D32 à D39), généralisée : **un descripteur par document**, des règles communes, aucune règle fiscale dans la lecture (D27 : la présentation ne
calcule rien de fiscal ; le moteur recalcule après application).

### 3.1 Chaîne

1. **Lecture** : fichier lu en mémoire par le stockage (16 Mio, D28/D32) ; extraction des **mots positionnés** (page, texte, x, y, police) par `ExtracteurPdf`, seul point de contact avec PdfPig ;
   refus inchangés : pas un PDF, PDF chiffré, **PDF sans texte**.
2. **Reconnaissance du document** : chaque descripteur déclare des **repères d'identité obligatoires** (titre, intitulé de tableau, code de formulaire, millésime). Aucun descripteur reconnu, ou
   plusieurs : refus « document non reconnu » (jamais de choix au hasard). L'utilisateur choisit le module (menu « Importer un document PDF… » du module actif) : un avis TF importé depuis le module
   IR est refusé avec un message qui nomme le bon module.
3. **Millésime** : lu sur le document et comparé à celui du foyer (règle propre à chaque document : un avis TF 2026 va avec les revenus 2025 ; une liasse de l'exercice 2024 sert à la reprise de 2025) ;
   tout autre millésime est refusé.
4. **Repérage des postes** : pour chaque poste, une **liste de synonymes** versionnée (§ 3.2) ; les libellés et le texte lu sont **normalisés** de la même façon (casse, accents, espaces multiples et
   spéciales U+00A0 / U+202F, apostrophes et tirets typographiques, ponctuation finale, astérisques de renvoi).
5. **Association du montant**, règle déclarée par poste : (a) **même ligne**, premier montant à droite du libellé ; (b) **colonne** : montant aligné sous l'en-tête de colonne désigné (« Brut »,
   « Exercice N », « Montant des amortissements à la fin de l'exercice »), par la distance pondérée de D38 ; (c) **code de ligne** (liasse) : montant de la zone qui suit le code. Les colonnes
   « exercice N-1 » sont ignorées sauf poste qui les demande.
6. **Lecture du nombre** : chiffres groupés par espaces ou points, virgule décimale, signe moins, parenthèses comptables (« (1 234) » = −1 234), « € » final ; tout autre texte dans la zone rend la
   valeur **illisible** (jamais de nombre recollé). Montants en `decimal`, `NumberFormatInfo` construit explicitement (D27), jamais `CultureInfo("fr-FR")` ni la culture courante.
7. **Contrôles de cohérence** (arithmétique pure, aucune règle fiscale) : total = somme des lignes quand le document porte les deux ; brut − amortissements = net (2033-A, 2033-C) ; brut début +
   augmentations − diminutions = brut fin (2033-C) ; somme des cotisations lues + frais = total (avis TF, comparaison seulement : le recalcul fiscal reste celui du moteur en mode vérification).
   Un contrôle en échec ne corrige rien : il abaisse la confiance des valeurs concernées et s'affiche avec ses termes.
8. **Résultat** : pour chaque poste, une ligne de relecture (§ 4) ; aucune valeur n'est écrite avant confirmation.

### 3.2 Synonymes par poste : liste versionnée et testée

- Un fichier de repères par document et par millésime (données de Presentation, comme les catalogues), chaque entrée portant : poste, champ cible, libellés admis, règle d'association,
  **origine du libellé** (cerfa et code de ligne ; ou « constaté sur empreinte du AAAA-MM-JJ » ; ou « variante de cabinet constatée »), date.
- Tests : chaque synonyme est reconnu sur un PDF fictif ; deux postes ne partagent aucun synonyme normalisé ; chaque champ cible existe dans le module ; aucun libellé orphelin ; toute modification
  de la liste fait échouer un test de version (comme les golden figés) tant que la version de la liste n'est pas incrémentée.
- Une liste millésimée publiée est figée comme un millésime fiscal (CLAUDE.md, « Principes ») ; un nouveau libellé constaté ajoute une version.

### 3.3 Position relative

Les règles de D35 à D39 sont reprises et non réécrites : tri par page, y décroissant, x croissant ; regroupement en lignes à tolérance verticale fixe ; appariement par colonnes et distance pondérée ;
police distincte pour les saisies quand le document en a une. Ce qui est propre à un document (fenêtre de recherche, colonne désignée) est déclaré dans son descripteur, jamais codé en dur dans
la lecture commune.

### 3.4 Refus explicite

- **Repère manquant** : poste « non trouvé », valeur vide, jamais déduite d'un autre poste.
- **Repère ambigu** (deux occurrences aux montants différents, deux montants candidats à distance égale) : poste « ambigu », les deux candidats sont montrés, aucun n'est retenu.
- **Repère obligatoire d'identité manquant** : tout le document est refusé.
- **Aucun poste trouvé** : refus « aucune valeur reconnue » (équivalent de `AucuneCaseReconnue`).
- Plafond d'observations et texte hostile : comme J13 (`TropDeCases`, `AnalyseImpossible` à message fixe).

### 3.5 Niveau de confiance affiché

Trois niveaux, **déterministes** (aucun score probabiliste) :
- **Lu** : repère d'origine officielle (code de ligne du cerfa) ou libellé exact de la liste, montant à la place attendue, contrôle de cohérence réussi quand il existe ;
- **À vérifier** : synonyme de cabinet, association par colonne seule, contrôle de cohérence absent ou en échec, ou repère constaté sur un seul document réel ;
- **Non trouvé / ambigu / illisible** : aucune valeur proposée.
Même « lu », une valeur reste soumise à confirmation ; le niveau guide l'œil, il ne dispense de rien.

## 4. Écran de relecture

- **Contenu**, une ligne par poste : poste en mots simples (vocabulaire du parcours, D50) et champ cible (nom de la vue experte) ; **valeur trouvée, modifiable** ; **libellé source tel que lu**
  (le repère seulement, tronqué à 40 caractères comme en J13, jamais la ligne entière) et page ; niveau de confiance ; **ancienne valeur du champ** si le champ est déjà rempli ; case « retenir ».
  En tête : document reconnu, millésime, compteurs, contrôles de cohérence et leur résultat. Les postes non trouvés ou ambigus sont listés avec leur motif.
- **Rien n'est retenu sans confirmation** : « Appliquer » n'écrit que les lignes cochées ; les lignes « non trouvé » ou « ambigu » ne sont pas cochables tant que l'utilisateur n'a pas saisi une
  valeur ; « Annuler » ne change rien (foyer, chemin, indicateur « modifié » inchangés, comme J13). Une valeur qui en remplace une autre est signalée avant l'application (ancienne → nouvelle valeur,
  comme la confirmation du parcours, D50).
- **Lien avec le parcours par questions et la vue experte** : l'application écrit dans les **champs de la vue experte** (une seule saisie partagée, D50) ; les réponses du parcours se déduisent des
  champs, rien de propre au parcours n'est créé. Les champs importés portent la marque « importé, à vérifier » (comme « à vérifier » de J13), visible **dans les deux vues**, levée à la première
  modification. Le bouton d'import est proposé aussi depuis le parcours (« Remplir depuis mon document PDF ») : il ouvre le même écran.
- **Portée de l'application** : seuls les champs du module visé sont touchés ; contrairement à l'import de la déclaration (nouveau foyer), l'import d'un avis ou d'un bilan **complète le foyer
  ouvert** (arbitrage 8). Pour le module Location meublée, l'utilisateur choisit le logement visé (logement affiché ou nouveau logement), jamais déduit du document.
- **Fichier du foyer inchangé** (D50, choix 7) : aucune section ni propriété nouvelle ; la marque « importé, à vérifier » n'est pas enregistrée (comme D32) ; contenus 1 à 3 écrits octet pour
  octet comme avant (arbitrage 6).

## 5. PDF scannés : OCR local

**Constat** : PdfPig lit la couche texte ; il ne rend pas une page en image et ne reconnaît pas de caractères. Un scan est aujourd'hui refusé (« PDF sans texte »). Un OCR demanderait : extraire
l'image de chaque page (images incorporées lues par PdfPig ; décodage par le système côté App, Windows), reconnaître les mots avec leurs positions, puis entrer dans la même chaîne (§ 3). Ce traitement
ne serait testable sous Linux que par sa partie pure (mots positionnés fictifs) ; la reconnaissance elle-même ne le serait que sous Windows (CI).

Options étudiées (aucun produit nommé, règle 4 de CLAUDE.md ; métadonnées des paquets lues le 2026-12-03, sans lecture de code) :

| Option | Licence | Taille ajoutée à l'exe (D30 : 65 Mo compressé) | Fiabilité attendue | Obstacles |
|---|---|---|---|---|
| **O1** Moteur d'OCR libre à composants natifs, enveloppe .NET et modèle de langue française | Apache-2.0 (enveloppe et modèles, expression SPDX) ; bibliothèque d'images native sous licence de type BSD, à vérifier à la main (section 2 de `licences-autorisees.txt`) | paquet de 5,7 Mo (x86 et x64) ; modèle français de 1,1 Mo (rapide) à 14 Mo (complet) ; estimation 4 à 8 Mo pour win-x64, **à mesurer** | bonne sur un scan net à 300 ppp ; confusions de chiffres (3/8, 1/7) et de séparateurs sur un scan médiocre | dernière version de l'enveloppe ancienne (maintenance) ; dépendance éventuelle à une bibliothèque d'exécution C++ du système, contraire à D30 (« rien à installer ») : **à vérifier** ; composants natifs (premiers de l'exe hors runtime) |
| **O2** OCR intégré à Windows (API du système) | composant du système ; la projection .NET de l'API est sous la licence du SDK Windows (sans expression SPDX, non libre) : **refusée par `licences-autorisees.txt`** sans décision contraire | quelques Mo (projection), moteur dans le système | bonne ; dépend du pack de langue installé | licence ; cible de compilation d'App changée ; comportement variable d'un poste à l'autre |
| **O3** Moteur générique de réseaux de neurones (licence MIT) et modèles d'OCR libres | MIT et Apache-2.0 | paquet de 184 Mo toutes plateformes ; plusieurs dizaines de Mo pour win-x64 | bonne, mais tout le pré et post-traitement est à écrire | disproportionné pour le besoin |
| **O4** Pas d'OCR | — | 0 | — | un scan reste refusé, avec un message qui invite à télécharger le PDF d'origine depuis l'espace particulier ou à demander au comptable le PDF produit par son logiciel |

Contraintes communes si un OCR est retenu : tout en mémoire (aucun fichier temporaire, ni image ni texte), aucun réseau, valeurs **toujours « à vérifier »** (jamais « lu »), contrôles de
cohérence obligatoires, test de fumée de la CI étendu.

**Recommandation : reporter** (O4 maintenant), et décider O1 ou rien après les jalons sur PDF natifs : les avis de l'espace particulier et les liasses produites par un logiciel comptable ont en
principe une couche texte (à constater sur les empreintes de Broly) ; avec une tolérance de 0 € (SPEC § 6), un chiffre mal reconnu coûte plus qu'une saisie à la main. Si le besoin est constaté,
O1 est la seule option compatible avec la liste des licences, sous réserve des deux vérifications nommées (licence native, bibliothèque d'exécution).

## 6. Tests

- **PDF fictifs générés** par `tools/pdf-fictif` (écrivain déterministe de J13, octet pour octet reproductible), étendu par document : avis IR fictif, avis TF fictif, 2033-A/B/C fictives, état 39 C
  fictif, et **plusieurs présentations de bilan de cabinet** (libellés variants, colonnes N et N-1, parenthèses, montants en colonne ou sur la ligne). Mention « FOYER FICTIF » et marqueur
  `ImpotSource-FoyerFictif` sur chacun. Les mises en page d'avis et de bilans de cabinet sont **reconstituées** d'après les empreintes relues (structure seulement, aucun montant ni nom réel).
- **Golden « PDF → valeurs attendues »** : à côté de chaque PDF fictif, un JSON (`"FoyerFictif": true`) des postes attendus (valeur, statut, confiance) ; figés comme les golden ; aller-retour à
  partir des golden existants (TF `tf-A1`, `tf-A2` ; LMNP G1 à G4 ; foyers J8 pour les reports) : golden → PDF fictif → import → champs égaux à la saisie du golden, puis même résultat du moteur.
- **Cas d'erreur** par document : repère d'identité manquant, millésime différent, poste ambigu, contrôle de cohérence en échec, PDF sans texte, PDF chiffré, document d'un autre module.
- **Robustesse** : tests de J13 étendus (texte hostile, plafond d'observations, temps borné).
- **Garde des données** : `tools/garde-donnees.sh` refuse déjà tout PDF hors `tests/ImpotSource.Presentation.Tests/Import/PdfFictifs/`, tout `avis*.pdf` et tout PDF sans marqueur. Extension
  nécessaire : admettre des **sous-dossiers** par document dans ce dossier (règle actuelle : « directement dans ce dossier seulement »), toujours avec marqueur ; nommer les fixtures sans le préfixe
  `avis` (ex. `fictif-ir-…`, `fictif-tf-…`) pour garder le refus de `avis*.pdf` ; exiger `"FoyerFictif": true` dans chaque JSON attendu ; test shell de la garde complété.
- **Jamais de PDF réel**, ni empreinte réelle, ni libellé accompagné d'un montant réel dans le dépôt.

## 7. Confidentialité

Reprend D32 et D34 sans les réécrire : PDF lu en mémoire (16 Mio), **jamais copié, écrit ni conservé** ; octets effacés après extraction ; texte extrait non conservé après l'analyse ; seuls
les couples (poste, valeur) et le repère lu (40 caractères au plus) restent en mémoire jusqu'à « Appliquer » ou « Annuler » ; aucun réseau, aucun journal, aucun fichier temporaire (OCR compris) ;
**rien en clair sur le disque hors le fichier chiffré du foyer** (D28), qui ne reçoit que des valeurs de champs. Le message d'une exception ne cite jamais le contenu du PDF (D29). L'empreinte
(D34) n'est écrite que sur action de l'utilisateur, après relecture, selon la règle d'emplacement de D31.

## 8. Risques, limites, découpage

### 8.1 Risques et limites

- **Aucune forme sourcée pour les avis et les bilans de cabinet** : les repères dépendent des documents de Broly ; un autre avis (autre situation, autre année, autre présentation) peut différer.
  Parade : repères en liste versionnée, refus explicite, relecture obligatoire, empreinte disponible pour tout utilisateur.
- **Données demandées absentes de l'avis** : plafonds d'épargne retraite, taux de PAS, nombre de parts, acomptes ne sont pas sourcés sur l'avis (§ 2.1) ; les plafonds se lisent sur la déclaration.
- **Variété des cabinets** : la liste de synonymes ne couvrira jamais tout ; un poste non reconnu reste à saisir. Parade : la liasse 2033, quand le comptable la fournit, a des codes stables.
- **Rattachements non sourcés de la liasse** : loyers en 218 ou 230, mobilier en « autres immobilisations corporelles », stock 39 C sans année d'origine, déficits non suivis sur la 2033-D à l'IR : chaque
  lecture est inscrite en cas V au moment où elle est codée ; le stock différé et les déficits restent à saisir.
- **Glissement vers le calcul** : aucun contrôle de cohérence ne doit refaire une règle fiscale (D27) ; le contrôle fiscal reste le mode vérification du moteur.
- **Fausse assurance** : une valeur « lue » peut être fausse (repère mal placé) ; tout reste confirmé et marqué « importé, à vérifier ».
- **Charge de maintenance** : codes de la liasse et libellés des avis millésimés ; revérification annuelle, comme les paramètres.
- **Dépendance aux retours de Broly** : les jalons des avis et des bilans de cabinet attendent ses empreintes relues.

### 8.2 Découpage en jalons (J36 et suivants)

Estimation en journées de la chaîne d'agents (ordre de grandeur de J29 à J33). Écrit pour les recommandations du § 9.

| Jalon | Contenu | Estimation | Ce que Broly peut tester sous Windows |
|---|---|---|---|
| **J36** | Socle : descripteur de document, liste de repères versionnée, lecture des nombres, contrôles, confiance, écran de relecture générique, application qui complète le foyer avec confirmation des remplacements, marque « importé, à vérifier » dans les deux vues ; **empreinte étendue à tout PDF** (listes blanches par document, D34) ; garde et générateur fictif étendus ; adoption de D53 et amendement de SPEC (§ 5, § 7) à l'étape 0 | 1,5 jour | Produire l'empreinte de son avis TF, de son avis IR et de son bilan, les relire, les transmettre (sans montant) |
| **J37** | **Liasse 2033** : 2033-C (composants : brut, cumul, dotation) et 2033-B (loyers, charges par nature) vers le module Location meublée (logement choisi) ; durée proposée par D46 depuis la dotation d'une année pleine ; cas V des rattachements | 1,5 jour | Une liasse fictive reconstituée à partir de G3 importée : mêmes composants, même résultat que le guide |
| **J38** | **Avis de taxe foncière** : lignes de D48 d'après l'empreinte relue ; mode vérification sur l'avis importé ; ajout daté au cadrage TF § 6 (attribution des sources du RFR et des parts) | 1 jour | Un avis fictif reconstitué (A1, A2) importé : mêmes écarts que la saisie à la main |
| **J39** | **Avis IR et déclaration** : reports gérés par le moteur ; RFR et parts proposés au module TF ; comparaison impôt, RFR, parts et taux avec le recalcul ; plafond d'épargne retraite depuis le PDF de la déclaration si l'empreinte le montre (cas V) | 1,5 jour | Un avis fictif importé : reports dans les cases, RFR et parts dans le module TF, écarts affichés |
| **J40** | **Bilans de cabinet** : synonymes constatés, présentations variées, état de suivi 39 C (modèle BOFiP), contrôles de cohérence ; piste à évaluer : désignation par l'utilisateur de la ligne qui porte une valeur non reconnue (arbitrage 4 (d)) | 1,5 jour | Le document G4 (Terrains, Constructions, cumul) reconstitué sous trois présentations |
| J41 (conditionnel) | OCR (option O1), si l'arbitrage 3 le retient après J40 | 2 jours | Un scan fictif importé, toutes valeurs « à vérifier » |

Total : environ **7 jours** hors OCR. Ordre conseillé (par document) : liasse 2033 (seule forme sourcée, testable sans attendre un document réel), avis TF (le plus de champs à recopier), avis IR
et déclaration (contrôle et reports), bilans de cabinet (le plus variable, après les empreintes). Les empreintes de Broly se font dès la fin de J36, pendant J37.

**Ajout daté du 2026-12-09 (J41)** : aucun besoin d'OCR n'a été constaté en J40 (constat de la consigne J41 de Broly). Le numéro **J41** est repris pour le cadrage de la refonte d'ergonomie
(`docs/cadrage-ergonomie.md`) ; l'OCR (option O1) reste conditionnel et prendra un autre numéro s'il est retenu. Rien d'autre de cette note n'est modifié.

## 9. Arbitrages pour Broly

Chaque question est fermée ; 2 à 4 options ; conséquence en une ligne ; une recommandation.

1. **Ordre des documents** :
   (a) liasse 2033, avis TF, avis IR et déclaration, bilans de cabinet : commence par la seule forme sourcée, pendant que les empreintes se font ;
   (b) avis TF d'abord : gain de saisie immédiat, mais repères à constater avant tout code ;
   (c) avis IR d'abord : document le plus courant, mais apport faible à la saisie (§ 1.1) ;
   (d) bilans de cabinet d'abord : le besoin exprimé en LMNP, mais la forme la plus variable.
   **Recommandation : (a).**
2. **Périmètre du bilan LMNP** :
   (a) 2033-C seule (composants : brut, cumul, dotation) : reprise de la bascule, rien d'autre ;
   (b) 2033-C et 2033-B (loyers, impôts et taxes, charges financières, autres charges externes, résultat) : reprise et contrôle de l'exercice passé ;
   (c) (b) et bilans de cabinet aux postes de G4 (Terrains, Constructions, cumul d'amortissement, dotation) par synonymes ;
   (d) (c) et état de suivi 39 C et déficits : stock global par bien seulement, sans année d'origine (§ 2.4).
   **Recommandation : (c)**, en deux jalons (J37 puis J40) ; le stock différé et les déficits restent saisis à la main.
3. **OCR** :
   (a) maintenant (dans le socle) : couvre les scans tout de suite, mais licence native et bibliothèque d'exécution non vérifiées, valeurs toujours « à vérifier » ;
   (b) plus tard, décidé après J40 selon les documents réellement scannés : option O1 seulement si le besoin est constaté ;
   (c) jamais : un scan reste refusé avec un message.
   **Recommandation : (b).**
4. **Source des libellés repères sans description officielle** :
   (a) empreinte anonymisée étendue (D34) de documents réels de Broly, relue par lui, puis repères décrits sans montant et PDF fictifs reconstitués ;
   (b) libellés recopiés à la main par Broly, sans empreinte : plus rapide, mais positions et colonnes inconnues ;
   (c) formulaires officiels seulement : les avis et les bilans de cabinet ne sont pas importés ;
   (d) désignation par l'utilisateur : il clique sur la ligne du document qui porte la valeur, sans repère préalable.
   **Recommandation : (a)** : seule option qui donne des positions et des colonnes vérifiables sans faire entrer de donnée réelle dans le dépôt (la désignation (d) reste une piste de J40, § 8.2).
5. **Ce qu'on fait des valeurs trouvées** :
   (a) écran de relecture, puis écriture des valeurs cochées dans les champs (les réponses du parcours s'en déduisent), marque « importé, à vérifier » ;
   (b) propositions question par question dans le parcours (« Trouvé dans votre document : … — Utiliser ») : plus guidé, mais un second chemin à maintenir ;
   (c) écriture directe sans écran de relecture : contraire aux contraintes fermes, cité pour mémoire.
   **Recommandation : (a)** ; (b) pourra suivre par une décision propre.
6. **Format du fichier du foyer** :
   (a) inchangé (D50, choix 7) : rien du PDF, marques non enregistrées ; contenus 1 à 3 identiques ;
   (b) contenu 4 avec l'origine « importé » de chaque champ : la marque survit à la fermeture, mais fichier illisible par 0.33.0.
   **Recommandation : (a).**
7. **Usage de l'avis IR** :
   (a) reports gérés par le moteur en saisie, RFR et parts proposés au module TF, impôt, RFR, parts et taux en comparaison avec le recalcul ;
   (b) reports seulement ;
   (c) comparaison seulement (mode vérification), aucune saisie.
   **Recommandation : (a).**
8. **Portée de l'application** :
   (a) compléter le foyer ouvert, champs du module visé seulement, remplacements confirmés un à un (ancienne → nouvelle valeur) ;
   (b) nouveau foyer non enregistré, comme l'import de la déclaration (J13) : un avis TF effacerait la saisie IR.
   **Recommandation : (a).**
9. **Plafonds d'épargne retraite (6PS/6PT)** :
   (a) lus sur le PDF de la déclaration (extension de l'import J13) si l'empreinte montre le plafond, lecture inscrite en cas V ; sinon saisie à la main avec l'aide existante (D51) ;
   (b) jamais importés : saisie à la main ;
   (c) lus sur l'avis IR comme demandé : non sourcé (§ 2.1).
   **Recommandation : (a).**
