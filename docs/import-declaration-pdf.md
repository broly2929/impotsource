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
Ignorés avec motif « sens différent d'un millésime à l'autre » : 7UD, 7UQ, 7XS, 7XT, 7XU, 7XW, 7XY, 3VH (D32).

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

