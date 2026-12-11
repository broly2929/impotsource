# Import du PDF de la déclaration de revenus : structure textuelle attendue (D32, J13)

Ce document décrit ce que l'import (`ImpotSource.Presentation.Import`) attend dans le **texte extrait** du PDF de la déclaration de revenus. Il ne contient aucun PDF ni aucune donnée de
contribuable.

## Sources et limite
- Formulaire **2042** des revenus 2025 (impots.gouv.fr, `https://www.impots.gouv.fr/sites/default/files/formulaires/2042/2026/2042_5535.pdf`, texte lu le 2026-11-29) : titre, rubriques,
  codes de cases et lettres cités ci-dessous.
- Notice **2041-NOT** 2026 (`…/formulaires/2042/2026/2042_5477.pdf`, lue le 2026-11-29) : p. 1, accusé de réception après signature en ligne ; p. 3, avis de situation déclarative (ASDIR).
- impots.gouv.fr, « Quels documents puis-je consulter ? » (consultée le 2026-11-29) : rubrique « Documents » de l'espace particulier (déclarations de revenus et avis d'impôt).
- Simulateur officiel, revenus 2024 et 2025 (`simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2025|2026/complet/index.htm`, consultés le 2026-11-29) : libellés des lettres de situation,
  cases dont le sens change d'un millésime à l'autre ; montants « en euros sans les centimes ».
- **Limite** : aucune source publique ne décrit la mise en page du PDF de la déclaration **en ligne**. La structure ci-dessous est celle du formulaire 2042 officiel, supposée reprise par le
  PDF en ligne avec les valeurs saisies. **À confirmer** avec un vrai PDF, en local, par Broly (`docs/state.md`, J13) ; un écart se corrige par une nouvelle décision, jamais en devinant.

## Normalisation du texte
Texte extrait page par page, ligne par ligne. Avant analyse : espaces insécables (U+00A0, U+202F) et tabulations → espace ; « Ø » (zéro barré du formulaire) → « 0 » dans un code de case ;
comparaison des mots-clés sans accents et sans casse.

## Reconnaissance du document
- **Déclaration** : le texte contient « 2042 » et « DÉCLARATION DES REVENUS N » (N sur 4 chiffres). Sinon : « autre formulaire ».
- **Avis d'impôt** (« AVIS D'IMPÔT ») : refusé, renvoi à D7. Avis de situation déclarative, accusé de réception, 2044 : refusés (« autre formulaire »).
- **Amendement (J39, 2026-12-08)** : le refus d'un avis d'impôt renvoie désormais, dans son message, à la commande « Importer un avis d'impôt (PDF)… » du module Impôt sur le revenu (D58) et non plus à D7.
- **Millésime** : N de « DÉCLARATION DES REVENUS N » ; admis si N = millésime du ViewModel ou N = millésime − 1 (D32).
- **Sans texte** : aucun caractère imprimable sur aucune page (PDF scanné) → refus « PDF sans texte ».

## Cases à code (revenus, charges, réductions, crédits, PAS)
- Code : un chiffre suivi de deux lettres majuscules (`1AJ`, `7UD`, `8HV`…), isolé (ni précédé ni suivi d'une lettre ou d'un chiffre).
- Plusieurs codes par ligne, séparés par des points de conduite (« Traitements et salaires ..... 1AJ 52 580 ........ 1BJ 112 390 »).
- **Valeur** : le texte qui suit immédiatement le code, jusqu'aux points de conduite suivants, au code suivant ou à la fin de la ligne :
  - montant : euros entiers, chiffres groupés par trois avec une espace (« 1 000 »), « € » final facultatif ; un groupe qui n'a pas exactement trois chiffres termine le montant ;
  - case à cocher (ex. `2OP`) : « X » ;
  - vide, ou mot du formulaire vierge (« cochez ») : case absente.
- Code connu du catalogue → **à vérifier** ; code inconnu ou non géré → **ignoré** (listé). Valeur illisible → **ignoré**.

## Rubriques à lettres (page 2 du formulaire)
Les lettres sont ambiguës d'une rubrique à l'autre (F, G, N) : elles ne sont lues que dans leur rubrique, repérée par son titre.

| Rubrique (titre) | Lettre | Ligne attendue | Champ | Statut |
|---|---|---|---|---|
| a « situation du foyer fiscal » | M, O, D, C, V | lettre suivie de « X » | `Situation` | repris |
| a | L | « … L X » | 0AL | repris |
| a | P | « … P X » | 0AP | repris |
| a | F | « … F X » | 0AF | repris |
| a | B, Y, Z, W, S, G | — | — | ignoré |
| b « parent isolé » | T | « … T X » | 0BT | repris |
| c « personnes à charge » | F | « … F 2 » (nombre) | 0CF | repris |
| c | G | nombre | 0CG | repris |
| c | H | nombre | 0CH | repris |
| c | I | nombre | 0CI | repris |
| c | R | nombre | — | ignoré |
| d « rattachement » | J, N | nombre | — | ignoré |

Deux lettres de situation cochées → situation **ignorée** (contradiction).

## Années de naissance (rubrique « état civil », page 1)
Ligne « Date de naissance » suivie d'une ou deux dates `jj mm aaaa` (ou `jj/mm/aaaa`) : la première donne l'année de **0DA** (déclarant 1), la seconde celle de **0DB** (déclarant 2) ;
statut **repris**. Le jour et le mois ne sont pas conservés. 0DA et 0DB ne sont pas imprimés sur le formulaire (codes du projet, D20).

## Changements de sens entre millésimes (PDF du millésime précédent)
Ignorés avec motif « sens différent d'un millésime à l'autre » : 7UD, 7UQ, 7XS, 7XT, 7XU, 7XW, 7XY, 3VH (D32) ; 5GA à 5GJ, déficits de location meublée dont l'année d'origine est décalée d'un an (J15, D42).

## Fixtures fictives
Générées par `tools/pdf-fictif` selon cette structure (texte sans accents : police standard Helvetica de PdfPig), mention « FOYER FICTIF » sur chaque page, marqueur
`ImpotSource-FoyerFictif` dans les métadonnées ; dossier `tests/ImpotSource.Presentation.Tests/Import/PdfFictifs/`.

## Précisions de lecture retenues par l'implémentation (J13, 2026-11-29 ; ajout, sans modifier ce qui précède)
Ces points complètent la structure ci-dessus là où elle laissait un choix ; ils sont couverts par `AnalyseDeclarationTests` et restent des **hypothèses à confirmer** sur un vrai PDF.
- **Lignes** : texte extrait par PdfPig (`ContentOrderTextExtractor`), lignes vides omises, suites d'espaces réduites à une. Les points de conduite sont `..` ou plus (aussi « . . . », « … »).
- **Valeur d'un code** : elle s'arrête au premier point de conduite, ou au code suivant. Un montant est lu **en entier ou pas du tout** : tout reste non vide après le montant (hors « € »)
  rend la valeur **illisible** (ignorée), par exemple « 52 580 12 », « 1 0000 », « 52,58 », « 1AJ Salaires ». Les chiffres non groupés (« 52580 ») sont admis. « 2OP ..... X » : la valeur
  est vide (les points de conduite terminent la valeur), la case est absente.
- **Codes inconnus** : listés (« ignoré : case non gérée ») seulement si leur valeur est « X » ou un nombre ; sans valeur, ou suivis d'un mot (« 1ER ENFANT »), ils ne sont pas listés.
  Un code de la rubrique foyer (0DA, 0DB, 0CF, 0CG, 0CH, 0CI, 0BT, 0AL, 0AP, 0AF) lu dans une ligne à code est ignoré (« case lue dans sa rubrique ») : ces cases ne se lisent que par
  leurs lettres et leurs dates. Le code listé est le code normalisé (« ØIF » devient « 0IF »).
- **Rubriques** : titres reconnus sans accents ni casse : « état civil », « situation du foyer fiscal » (a), « parent isolé » (b), « personnes à charge » (c), « rattachement » (d). La rubrique
  active se termine au titre suivant ou à la première ligne qui porte un code de case. Une lettre n'est lue que si le jeton qui la suit immédiatement est « X » ou un nombre ; « X » n'est
  jamais une lettre ; les lettres hors tableau (autres que B, Y, Z, W, S, G en a ; R en c ; J, N en d) sont passées sous silence, celles du tableau sont listées si elles portent une valeur
  (code « a/G », « c/R », « d/J »…).
- **Années de naissance** : lues sur la **première** ligne « Date de naissance » de la rubrique état civil qui porte au moins une date valide (jour 1 à 31, mois 1 à 12) ; 3e date et suivantes
  ignorées (« Naissance », « date supplémentaire ») ; année hors de 1900 à l'année des revenus : ignorée (« valeur illisible »).
- **Reconnaissance** : « avis d'impôt » = une ligne qui **commence** par « AVIS D'IMPÔT » (ou « AVIS D'IMPOSITION ») en majuscules ; la déclaration exige « 2042 » et « DÉCLARATION DES
  REVENUS » suivi de l'année (ou terminant une ligne) ; le millésime est celui du **premier** titre ; une année qui n'a pas 4 chiffres ou un titre sans année : « millésime différent ».
- **Doublons** : même case plusieurs fois avec la même valeur : une ligne ; valeurs différentes, ou une valeur lisible et une illisible : une ligne ignorée (« présente plusieurs fois… », ou
  « plusieurs situations cochées » pour la situation). Une occurrence vide (« cochez ») ne contredit pas.
- **Aucune case reconnue** : aucune ligne reprise ni à vérifier (les lignes ignorées seules ne suffisent pas).
- **Écran de revue** : statut « repris », « à vérifier », « année précédente, à vérifier » (PDF du millésime précédent, cases à vérifier seulement) ou « ignoré » ; valeurs ignorées tronquées à 40 caractères.
- **Fixtures** : l'outil écrit lui-même un PDF minimal (flux non compressés, `/ID` dérivé du nom du cas), et non par `PdfDocumentBuilder` : celui-ci tire un `/ID` aléatoire et compresse avec
  l'implémentation de zlib de la plateforme (octets non garantis identiques d'une machine à l'autre). La mention est tracée en rectangles sur la page sans texte.

### Précisions de la revue de J13 (2026-11-29 ; ajout)
- **Titre lu ligne à ligne** : « DÉCLARATION DES REVENUS » est cherché sur une seule ligne, suivi d'un nombre **sur la même ligne** ou terminant la ligne. Un titre seul en fin de ligne n'emprunte jamais
  le nombre de la ligne suivante (« 2042 », « 2025 … ») : millésime « non lisible ».
- **Messages** : le millésime n'est cité que s'il a exactement 4 chiffres ; sinon « Le millésime du PDF est non lisible. » ; aucun autre texte du PDF n'est repris dans un message.
- **Bornes de l'année de naissance** : 1900 à l'année des revenus **du ViewModel** (2025), y compris pour un PDF du millésime précédent ; 1899 et 2026 sont ignorées (« valeur illisible »).
- **Texte aberrant** : une observation identique à une existante n'est pas ajoutée ; au-delà de 2000 observations distinctes, l'import est refusé (`TropDeCases`, « nombre aberrant de cases »).
  Une exception imprévue de l'extraction ou de l'analyse donne `AnalyseImpossible` (message fixe) ; `OutOfMemoryException` n'est pas traduite et remonte au filet global (D29).
- **Texte conservé** : une ligne ignorée porte le texte lu, tronqué à 40 caractères, affiché dans la revue seulement et gardé en mémoire jusqu'à « Appliquer » ou « Annuler ».


## Empreinte anonymisée d'un PDF (correctif de J13, D34, version 0.13.1 ; ajout, sans modifier ce qui précède)
La structure réelle du PDF en ligne étant inconnue (la 0.13.0 ne reconnaît aucune case sur le PDF réel de Broly), l'application sait produire une **empreinte anonymisée** de ce PDF, à relire
puis à transmettre à la place du PDF. Menu **Aide > « Empreinte d'un PDF de déclaration… »** : choix du PDF (dossier initial de D31), aperçu en lecture seule, boutons Copier et Enregistrer…
(fichier `.txt`, règle d'emplacement de D31). Le foyer en cours n'est pas touché ; rien n'est écrit ni copié sans action de l'utilisateur ; aucun réseau, aucun journal.
- **Anonymisation par liste blanche (D34)** : chiffres → `9` ; mot conservé tel qu'écrit seulement s'il est un code de case du référentiel (catalogue), un mot des libellés du catalogue ou un mot
  de la liste fixe de D34 (sans tenir compte de la casse ni des accents), sinon `X` ; espaces spéciales visibles (`{U+00A0}`, `{U+202F}`…) ; caractère non admis → `?`.
- **Format 1** : en-tête (`# Empreinte anonymisée ImpotSource <version> (format 1)` et légende), puis `=== page N ===` et une ligne par ligne extraite, dans l'ordre du contenu :
  `[y=NNN] [x=NNN] segment [x=NNN] segment…` (positions en points PDF arrondis). Aucun nom de fichier, aucune métadonnée, aucune date. Plafond de 20 000 lignes (mention de troncature).
- **Fixture** : `empreinte-foyer-fictif.pdf` (outil `tools/pdf-fictif`), données personnelles fictives, U+00A0 et U+202F passés par une police à `/Encoding` avec `/Differences` (glyphes `nbspace` et `uni202F`) ;
  PdfPig les extrait fidèlement.
- Le lecteur de D32 n'est **pas** modifié par ce correctif ; il sera réécrit plus tard à partir de l'empreinte du PDF réel, par une décision distincte.

## Structure réelle (D35, correctif de J13, version 0.13.2 ; ajout, sans modifier ce qui précède)
Cette section **remplace**, pour la lecture du texte, les sections « Normalisation du texte » à « Années de naissance » et « Précisions de lecture… » ci-dessus (structure inventée d'un cerfa linéarisé, jamais
confirmée) ; la reconnaissance du document, les millésimes admis, les statuts, l'application, la confidentialité, les erreurs et les « Précisions de la revue » restent valables. Source : empreinte 0.13.1
du PDF réel « Déclaration en ligne des revenus 2025 », relue par Broly (elle n'entre pas dans le dépôt). Décision : `docs/decisions.md` D35.

### Mots positionnés
`ExtracteurPdf.ExtraireMots` rend, pour chaque mot (suite de lettres du flux sur la même ligne de base, sans espace ni écart horizontal supérieur à 0,15 fois la taille de la police) : page, texte,
abscisses de début et de fin, ordonnée de la ligne de base. Tri par **page, y décroissant, x croissant** (l'ordre du flux n'est pas monotone en y). L'analyse trie de nouveau (elle ne suppose rien de
l'extracteur), puis regroupe les mots en lignes de texte (même page, ordonnée à 2 points près du premier mot de la ligne, mots par abscisse, séparés par une espace ; « Ø » → « 0 », espaces
insécables → espace). `ExtrairePositions` (empreinte, D34) est inchangé.

### Reconnaissance
« 2042 » et « DÉCLARATION DES REVENUS N » **ou « Déclaration en ligne des revenus N »** (sans tenir compte des accents ni de la casse), même règle de millésime (D32) ; « AVIS D'IMPÔT » refusé (D7).

### Pages 3 et suivantes : le récapitulatif, source des montants
Une ligne par case, marge gauche commune : « 1AJ Salaires - Déclarant 1 : 12345 », « 7EA Enfant X - Collège - X  : 1 » (deux espaces avant « : » possibles), « 8HV … - Déclarant 1 : 1234 ».
- **Une ligne est une case** si et seulement si elle **commence** par un code (un chiffre, deux majuscules) **suivi d'une espace** (« 1AJ) » n'est jamais un code) et contient « : » ; la valeur est ce qui suit
  le **dernier** « : ». Un entier (chiffres seuls, ou groupes de trois séparés par une espace ; 40 caractères au plus) est la valeur ; sinon : code connu → ignoré « valeur illisible » (ex. « : OUI »,
  « : 12345 euros »), code inconnu → « code non reconnu ». Le type du catalogue valide l'entier (montant, entier ; une **case à cocher n'est pas reprise** : le format de sa valeur n'est pas connu).
- **Code connu** (catalogue) : **à vérifier** ; PDF du millésime précédent : mêmes cases au sens changeant ignorées (D32). Code de la rubrique foyer (0DA, 0CF…) : ignoré (lu par la page 2).
- **Code inconnu ou non géré** (série 5, non-résidents…) : listé **par son code seulement** (motif « code non reconnu (valeur ni affichée ni conservée) », valeur vide) ; la valeur n'est ni affichée ni conservée.
- *Amendement (2026-12-08, J39 étape 2)* : les cases de la série 5 du catalogue (5NG à 5PL, 5NA/5OA/5PA, 5EY/5FY/5GY, 5NM/5OM/5PM, 5NY/5OY/5PY, 5WE/5XE/5YE, 5GA à 5GJ) sont reconnues depuis J15 (D42), lues « à vérifier » dans la case du module Impôt sur le revenu, jamais dans le module Location meublée (au réel). Restent « code non reconnu » : 5CD, 5DD, 5FD (durée de l'exercice en mois) et 5CF, 5CI, 5CM (cession ou cessation), non codées (D42). Forme réelle des lignes lue : « 5NA … - Déclarant 1 : N », « 5WE … - <mot quelconque> : N » (colonne déduite du code : 5WE déclarant 1, 5XE déclarant 2, 5YE personnes à charge), « 5GH … - Déficit de AAAA : N » (l'année du libellé n'est jamais la valeur : la valeur suit le dernier « : »). La ligne d'identification (« X X / N … ») et le bloc de détail (« 1AJ) … ») ne sont jamais des cases. 5GA à 5GJ sont ignorées pour un PDF de l'année précédente (sens changeant).
- *Fenêtre de revue (J39 étape 2)* : une seule zone défilante verticale contient l'en-tête et les lignes (liste d'éléments à colonnes alignées, plus de grille de données) ; la barre des boutons « Appliquer » et « Annuler » est fixe en bas ; taille initiale 1000 × 620, minimum 720 × 380, redimensionnable.
- **Jamais une case** (silencieux) : (a) blocs de détail « 1AJ) Salaires - Déclarant 1 » et leurs lignes « <SIRET 14 chiffres> - <employeur> : 12345 euros », « Retenue à la source déjà … : 1234 euros »,
  « Total : 12345 euros » (double compte) ; (b) « Déclarant 1 : 123 / Déclarant 2 : 123 » (avance de 60 %) ; (d) « Cadre … : NON » ; les intertitres (« Réductions et crédits d'impôt », « Prélèvement à la source »).
- Doublons : même valeur → une ligne ; valeurs différentes → ignorée « présente plusieurs fois… » (D32).

### Page 2 : le cerfa 2042, saisies placées par coordonnées
- **Lettre** : mot d'une seule majuscule (autre que « X ») dont le mot précédent sur la même ligne de base (0,5 point) est un **point de conduite** (« Marié(e)s ........ M »). Un titre (« A Situation… ») n'est pas une lettre.
- **Valeur** : « X » (case cochée) ou entier de 1 à 2 chiffres, **isolée** (aucun mot de libellé à moins de 12 points ; un chiffre de libellé comme « déclarant 1 » ne l'est pas), à **± 2 points** de l'ordonnée de la lettre
  (le « X » est à x ≈ 147, légèrement au-dessus de la ligne : 780 contre 778 ; il peut précéder la lettre dans le flux). Un nombre de 4 chiffres (années de naissance) n'est jamais une valeur.
- **Type de la valeur → cadre** : lettre + « X » → cadres A et B : situation (M, C, D, V, O) ; cases L, P, F → 0AL, 0AP, 0AF ; T → 0BT ; W, S, G, N, B, Y, Z non gérées, listées (« a/W »…). Lettre + entier → cadre C :
  F, G, H, I → 0CF, 0CG, 0CH, 0CI ; R, J, N non gérées, listées (« c/R », « d/J »…). Lettre sans valeur : case vide, rien.
- **Jamais deviner** : deux valeurs sur la ligne d'une lettre, une valeur qui convient à deux lettres (à mi-chemin), la même lettre deux fois avec le même type de valeur → ambigu : **rien d'importé** pour la lettre et une
  ligne « signalé » dans la revue (situation : aussi si plusieurs situations sont cochées ou aucune). Le « X » coché est supposé être la lettre X (l'empreinte masque tout mot en X : non confirmé).
- Page 2 de plus de 5000 mots : non lue (garde-fou).
- Cases reprises : situation (statut **repris**), 0AL, 0AP, 0AF, 0BT, 0CF, 0CG, 0CH, 0CI (**repris**).

### Signalements (lignes ignorées avec le motif « signalé » ou « à saisir »)
Années de naissance des déclarants (0DA, 0DB : page 1, placées par coordonnées) et des enfants (ligne sous le cadre C, signalée seulement s'il y a des personnes à charge) : **non importées** en v1, « à saisir »
(reporté) ; l'année de naissance est obligatoire pour le calcul (D27) : le calcul reste « incomplet » tant qu'elle n'est pas saisie. Situation absente, ambiguë ou multiple : « signalé ». Lettre ambiguë : « signalé ».
Pour la revue (`RevueImport`), le motif porte la distinction : « code non reconnu… » (série 5, etc.), « signalé : … » (champ attendu non importé), « lettre non gérée », « sens différent… ».

### Fixtures (D35)
`tools/pdf-fictif`, sortie déterministe, mention « FOYER FICTIF » sur chaque page, marqueur `ImpotSource-FoyerFictif`, texte avec accents (WinAnsi), flux de contenu mélangé (lignes dans un ordre non monotone en y ; saisies de la page 2
après les lignes imprimées) : `declaration-2025-principale.pdf` (situation M, F = 2 avec années en dessous, 1AJ, 1BJ, 7EA, 8HV, 8IV, code inconnu 5XY, pièges (a), (b), (d), deux espaces avant « : » pour 7EA, identité fictive),
`declaration-2025-sans-enfant.pdf` (situation C), `declaration-2025-situation-ambigue.pdf` (M et D cochées), `declaration-2024-principale.pdf` (millésime précédent, 7UD), cinq fixtures d'erreur
(chiffré, sans texte, formulaire 2044, avis d'impôt, millésime 2023) et `empreinte-foyer-fictif.pdf` (D34, inchangée). Les 123 golden J8 sont rejoués **en mémoire** par le même générateur (aller-retour), sans fichier versionné.

### Précisions de la revue de D35 (ajout)
- **« X » non isolé** : un « X » dans la fenêtre de ± 2 points d'une lettre mais à moins de 12 points d'un mot de libellé rend la lettre **ambiguë et signalée** (rien d'importé pour ce champ) ; il n'est jamais écarté en silence. L'isolement n'écarte que les **entiers** (le « 1 » de « déclarant 1 »).
- **Ligne à code sans « : »** (pages ≥ 3) : listée « code non lu », par son code seulement, sans valeur.
- **Conception** : une valeur à plus de 2 points en y d'une lettre vaut « case vide » ; deux lettres sur un même y rendent les valeurs de ce y ambiguës, donc signalées ; le cadre (A/B ou C) est déduit du **seul type** de la valeur (X ou entier).
- **À confirmer au test manuel (PDF réel)** : lettres du cadre C sur une même ligne (F et G, H et I), auquel cas 0CF à 0CI seraient seulement signalés ; position réelle du « X » ; un même code répété pour plusieurs enfants (7EA…), dont les valeurs égales sont fusionnées par la règle de doublon de D32.

## Marque de case, empreinte format 2 et situation non lue (D36, 0.13.3)
Amende la section « Structure réelle (D35) » (page 2) ; ce qui n'est pas cité ici reste en vigueur. Spécification : `docs/decisions.md` D36.

- **Marque de case** (remplace « X ») : un mot de la page 2 est une marque s'il est (1) **un seul caractère visible** (un point de code), (2) **hors lettres de case** M C D V O L N P F W S G T et hors mot déjà reconnu comme lettre,
  (3) **hors points de conduite** « . … · _ », (4) **hors chiffre**, sauf en **police de pictogrammes** (nom PDF, sans préfixe `ABCDEF+`, contenant ZapfDingbats, Dingbats, Wingdings ou Webdings : tout caractère isolé y est une marque),
  (5) **isolé** (aucun mot de libellé à moins de 12 points ; un « X » non isolé reste ambigu et signalé, tout autre caractère non isolé est du texte), (6) dans la **zone des cadres A et B** (strictement au-dessus de la ligne de
  l'intitulé « Personnes à charge », sans accents ni casse ; à défaut, au-dessus de la lettre la plus haute appariée à un entier isolé ; à défaut, toute la page), (7) au **même y (± 2 points)** qu'une lettre.
  Zéro ou plusieurs marques, ou appariement ambigu : situation **signalée**, rien d'importé.
- **Mise en œuvre** : `MotPositionne.Police` (nom de police de la première lettre du mot, lu par PdfPig dans `Import.Pdf`) ; plusieurs intitulés « Personnes à charge » : le plus bas fait la limite (choix de mise en œuvre,
  la zone la plus large) ; un caractère de la zone d'usage privé (PUA, cas de polices symbole) est une marque.
- **Cadre C** : l'analyse trie les mots (page, y décroissant, x) ; la valeur de F, G, H, I est donc lue quel que soit son ordre dans le flux (fixture `declaration-2025-cadre-c-hors-ordre.pdf` : F = 3 à x = 557, y = 709, écrite avant la lettre).
- **Empreinte, format 2** : un segment d'un seul caractère visible non chiffre est une lettre ASCII (règle de D34) ou `{U+XXXX}`, suivi de ` {police=Nom}` (préfixe de sous-ensemble retiré, `A-Za-z0-9-,_`, autre → `?`, 40 au plus,
  `{police=?}` si inconnue). Un chiffre isolé reste `9`, sans police. L'en-tête annonce « format 2 » et décrit ces formes.
- **Situation non lue** : après « Appliquer », le champ Situation est vidé (jamais « C ») et marqué « À saisir » (même mise en évidence que « à vérifier ») ; « Situation de famille obligatoire. » tient le calcul « Incomplet ».
- **Ce que PdfPig 0.1.16 extrait** (fixtures, texte puis `FontName`) : « X » / « x » en Helvetica WinAnsi → `X` / `x`, `Helvetica` ; glyphe nommé `/uni2713` (Differences) → `✓` U+2713, `Helvetica` ; `/filledbox` → `■` U+25A0, `Helvetica` ;
  ZapfDingbats (code 0x34, glyphe a20) → `✔` **U+2714** (non « 4 »), `ZapfDingbats` ; Wingdings (TrueType non incorporée avec descripteur, code 0xFC) → `ü` U+00FC, `Wingdings`.
- **Fixtures ajoutées** (`tools/pdf-fictif`, FOYER FICTIF) : `declaration-2025-marque-{x-minuscule, coche, carre, zapf, wingdings}.pdf` (situation M), `-sans-marque.pdf`, `-deux-marques.pdf`, `-cadre-c-hors-ordre.pdf` ; le « X » majuscule
  est celui de `declaration-2025-principale.pdf`. Les fixtures existantes sont identiques octet pour octet.
- **Lettres dans l'empreinte (amendement D36)** : une lettre isolée (Unicode lettre, ASCII ou non) hors police de pictogrammes suit la règle de D34 (lettre admise conservée, sinon `X`) avec sa police ; elle n'est jamais écrite en point de code. `{U+XXXX}` est réservé aux caractères ni lettre ni nombre et à tout caractère en police de pictogrammes.

## Appariement par la position de la lettre, police de saisie, empreinte format 3 (D37, 0.13.4)
Amende les sections « Structure réelle (D35) » et « Marque de case (D36) » ; ce qui n'est pas cité ici reste en vigueur. Spécification : `docs/decisions.md` D37.

- **Conduite** : en plus d'un mot finissant par « .. » ou « … », une suite d'au moins deux mots d'un seul caractère de conduite (« . », « · », « _ », « … ») consécutifs, à moins de 6 points l'un de l'autre, précède une lettre ;
  les points espacés du PDF réel (« Marié(e)s . . . M ») sont ainsi reconnus. Un point de conduite isolé ne compte jamais comme mot de libellé dans le calcul d'isolement.
- **Appariement** (remplace le critère 7 de D36) : la position d'une lettre est celle de son propre glyphe. Une marque ou une valeur est rattachée à la **ligne de lettres la plus proche en y** (écart strictement inférieur à la
  moitié de l'interligne de la zone, cadres A et B au-dessus de la limite du cadre C, cadres C et D au-dessous ; 4 points sans interligne mesurable), puis à la **lettre la plus proche en x** sur cette ligne. À égale distance de deux
  lignes (0,1 point près) ou de deux lettres (1 point près) : ambigu, signalé. Deux marques sur une même lettre : ambigu. Même règle pour les cadres A, B, C et D.
- **Police de saisie** : la police du cerfa est la plus fréquente de la page 2 (sans préfixe de sous-ensemble ; égalité ou aucune police connue : pas d'indice). Un mot d'un seul caractère visible dans une police connue et différente
  est une **saisie** : jamais lettre de case ni mot de libellé, marque ou entier **même non isolé**. Sans indice, D36 s'applique.
- **Limite du cadre C sans intitulé** (choix de mise en œuvre) : la plus haute lettre dont l'ordonnée est à moins de 4 points d'un entier isolé.
- **Empreinte, format 3** : pages 1 et 2, pour une lettre de case (A-Z) terminant un segment après des points de conduite et pour un segment d'un seul caractère visible, ` {x=157.0 y=777.6}` (position du glyphe au dixième de point,
  culture invariante) ; aucun mot de plusieurs caractères n'en reçoit. L'en-tête annonce « format 3 » et la légende décrit cette forme.
- **Fixture** `declaration-2025-pdf-reel.pdf` (FOYER FICTIF) : cerfa en Times-Roman, saisie en Helvetica écrite après tout le texte (« X » à x = 147, y = 780,4 ; « 3 » à x = 557, y = 709,4), points espacés, M et C sur la
  ligne y = 777,6, F à y = 708,3 → situation M et 0CF = 3. Les 18 fixtures précédentes sont identiques octet pour octet.

## Colonnes, distance pondérée, famille de police (D38, 0.13.5)
Amende la section D37 ; ce qui n'est pas cité ici reste en vigueur. Spécification : `docs/decisions.md` D38.

- **Famille de police** : nom sans préfixe de sous-ensemble, coupé au premier « - ». Un mot de la famille du cerfa ou d'une police commençant par « DaxPro » n'est jamais une saisie ni une marque ; une lettre de case précédée d'une
  conduite reste une lettre quelle que soit sa police.
- **Colonnes** : gauche (x < 300, cadres A et D), droite (x ≥ 300, cadres B et C) ; une marque ou une valeur n'est appariée qu'aux lettres de sa colonne.
- **Appariement** : lettres de la colonne dans la fenêtre Δy ≤ 4 et Δx ≤ 60, Δy strictement inférieur à la moitié de l'interligne (par colonne et par zone) ; plus petite distance Δx + 4·Δy ; égalité à 1 point près : ambigu.
- **Fixtures** : le cadre C des fixtures est désormais dans la colonne de droite (lettre à x = 526, libellé à x = 330) ; voir `docs/state.md`.

## Années de naissance et dernières cases (D39, 0.13.6)
Amende les sections D35 (« non importé en v1 ») et D38 ; ce qui n'est pas cité ici reste en vigueur. Spécification : `docs/decisions.md` D39.

- **Correction de description (D38)** : le cadre D (cases J et N, nombres de personnes) est dans la colonne **de droite**, sous le cadre C ; les colonnes de D38 (x = 300) sont inchangées : gauche = cadre A, droite = cadres B, C et D.
- **Page 1, dates de naissance** : libellé « Date de naissance » (sans accents ni casse, une seule ligne de la page 1) ; saisies = mots de chiffres et de séparateurs « / », « . », « - » à ± 4 points de l'ordonnée du libellé, colonne de
  gauche (x < 300) = déclarant 1, colonne de droite = déclarant 2 ; forme exacte « JJ MM AAAA » (jour 1 à 31, mois 1 à 12, année admise par la validation, 1900 à l'année des revenus) ; seule l'**année** est retenue, jamais le jour ni le mois ;
  aucun texte de date n'est affiché dans les motifs ni dans les valeurs ignorées.
- **Page 2, années des enfants** : jamais importées (aucun champ dans ImpotSource), seulement contrôlées. Libellé « année de naissance » de la colonne de droite, rattaché à la lettre F, G, H, I ou R la plus proche au-dessus ; saisies de
  4 chiffres entre le libellé et la lettre suivante de la colonne ; nombre = valeur de la case reprise → ligne `NaissanceEnfants/<lettre>` « signalé : n années lues, conformes à la case ; à saisir (pas de champ dans ImpotSource) »,
  sinon « signalé : nombre d'années différent de la case, non importées » (la valeur affichée est le nombre, jamais les années).

### Liste exhaustive des champs importés ou signalés
| Champ | Source | Comportement si ambigu ou absent |
|---|---|---|
| Situation (M, C, D, V, O) | page 2, cadre A : marque de case à la lettre (D36 à D38) | zéro ou plusieurs marques, appariement ambigu : **signalée**, rien importé ; après « Appliquer », champ vidé et marqué « À saisir » |
| 0DA | page 1, colonne de gauche, ligne « Date de naissance » (année seule) | libellé absent ou multiple, date absente ou illisible : **signalé « à saisir »**, rien importé |
| 0DB | page 1, colonne de droite, même ligne (année seule) ; repris seulement si la situation reprise est M ou O | M ou O et date absente ou illisible : signalé « à saisir » ; C, D ou V avec une date (lisible ou non) en colonne 2 : signalé « déclarant 2 hors situation M ou O », rien importé, sans date aucune ligne ; situation non reprise : signalé, rien importé |
| 0CF, 0CG, 0CH, 0CI | page 2, cadre C : entier isolé rattaché à F, G, H, I | ambigu (deux valeurs, lettre en double) : signalé sous le nom de la lettre, rien importé ; lettre sans valeur : case vide, aucune ligne |
| 0AL, 0AP, 0AF | page 2, cadre A : marque à L, P, F | ambigu : signalé sous le nom de la lettre ; sans marque : aucune ligne |
| 0BT | page 2, cadre B : marque à T | ambigu : signalé ; sans marque : aucune ligne |
| Montants du récapitulatif (revenus, charges, réductions, crédits, PAS) | pages 3 et suivantes, ligne « code libellé : entier » | valeur illisible : ignoré, motif ; code inconnu : listé par son code seulement ; doublon à valeurs différentes : ignoré |
| Années des enfants | page 2, libellé « année de naissance » colonne de droite et mots de 4 chiffres | jamais importées ; nombre conforme à la case : signalé « à saisir » ; différent, case non reprise, lettre R, libellé en double : signalé « non importées » ; libellé introuvable avec personnes à charge reprises : signalement générique « à saisir » |
| a/N, a/W, a/S, a/G | page 2, cadre A : marque à N, W, S, G | listées « lettre non gérée » (aucun champ 0AN, 0AW, 0AS, 0AG), jamais importées |
| a/B, a/Y, a/Z | page 2, cadre A : marque à B, Y, Z | listées « lettre non gérée », jamais importées |
| c/R | page 2, cadre C : entier à R | listée « lettre non gérée » (aucun champ), jamais importée |
| d/J, d/N | page 2, cadre D (colonne de droite) : entier à J, N | listées « lettre non gérée » (aucun champ 0DJ, 0DN), jamais importées |

- **Limite du cadre C** (précision de mise en œuvre) : la limite du cadre C (ordonnée de l'intitulé « Personnes à charge ») ne s'applique plus qu'à la colonne de droite (cadre B au-dessus, cadres C et D au-dessous) ; la colonne de gauche porte
  tout le cadre A, y compris les cases L, N, P, F, W, S, G situées sous l'intitulé du cadre C.
- **Remarque reportée de D38** : la famille de police du cerfa n'écarte une marque que si la page 2 porte **au moins deux familles de polices connues** (avec une seule famille, par exemple des fixtures entièrement en Helvetica, la
  police ne distingue rien : pas d'indice, comme en D37) ; le préfixe « DaxPro » écarte toujours.
- **Fixtures** : `declaration-2025-pdf-reel.pdf` étendue (page 1 : « DÉCLARANT 1 » x = 90 et « DÉCLARANT 2 » x = 323 à y = 614, libellé x = 31, y = 564 en police du cerfa, dates Helvetica x = 96/117/138 et 334/355/377 à y = 566 écrites après
  le reste ; page 2 : libellé « Année de naissance » x = 307, y = 698, trois années x = 418/446/472, y = 687) → situation M, 0CF = 3, 0DA et 0DB repris, 3 années conformes signalées. Les fixtures à cadre C de `Page2` portent désormais le libellé
  sous la ligne de F et une année par enfant de F.

**Ajout J36 (D54)** : l'empreinte accepte désormais tout PDF à couche texte (avis, liasse, bilan) ; la commande s'appelle « Empreinte anonymisée d'un PDF (déclaration, avis, liasse, bilan)… » ; chiffres et
nombres sont remplacés par `{N}` (et non plus par `9`) ; voir `docs/state.md`, section « J36 — étape 1 ».

- **Amendement (J54, 2026-12-10, D73)** : le bouton « Importer une déclaration ou un avis d'impôt (PDF)… » du module Impôt sur le revenu (et l'entrée du menu Fichier, même chemin) reconnaît le document ; la déclaration complète le foyer au lieu de le remplacer. Le refus d'un avis par l'analyse de la déclaration cite le nouveau libellé (il n'est plus atteint par ce bouton, qui lit l'avis).
