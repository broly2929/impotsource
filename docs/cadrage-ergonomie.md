# Cadrage de la refonte d'ergonomie et du parcours utilisateur — jalon J41

Note de cadrage du 2026-12-09. **Aucun code, aucun test, aucun XAML modifié, aucune version.** Aucune décision : elle viendra après les arbitrages du § 4.3. Base : `archive/travail` en `57b1242`
(J40, version 0.38.0). Notes modèles : `docs/cadrage-parcours-questions.md` (J28, D50), `docs/cadrage-import-avis-bilans.md` (J35, D53).

> **ImpotSource simule, il ne conseille pas.** Simulation indicative, sans valeur de conseil ; seul l'avis d'imposition fait foi (SPEC § 1).

**Constats de Broly à l'origine du jalon** (point de départ, pas liste complète) :
- 2026-12-03 : outil trop technique ; le parcours par questions a été ajouté (D50), la vue experte conservée.
- 2026-12-07 : « l'affichage général est compliqué ; hors plein écran on ne comprend rien, et même en plein écran ce n'est pas simple ». Fenêtre de relecture de l'import coupée en bas, sans ascenseur,
  bouton gris sans explication (corrigé en J37b, 0.35.1, non encore éprouvé sous Windows) : défaut invisible aux tests, vu seulement sous Windows ; agrandir la fenêtre ne changeait rien.
- Il a dû créer un logement et des immobilisations à la main sans que l'application le guide.

**Méthode et limite.** Tout ce qui suit est établi **par lecture** du XAML de `src/ImpotSource.App`, des ViewModels de `src/ImpotSource.Presentation` et des tests de `tests/ImpotSource.Architecture.Tests`.
Aucun écran WPF n'est affiché dans la VM : les tailles « coupées » sont des **calculs sur les largeurs et hauteurs déclarées**, pas des observations. Chaque constat dit s'il est à confirmer à l'écran.
Unité : le pixel indépendant de l'écran de WPF (« px » ci-dessous) ; à 150 % de mise à l'échelle de Windows, un écran de 1920 × 1080 offre 1280 × 720 px, barre des tâches comprise.

**Ce qui fonctionne et est gardé** : une seule saisie par module partagée entre parcours et vue experte, sans perte à la bascule (D50) ; questions qui apparaissent au fil des réponses, dans un ordre fixe ;
résultat en phrases avec « D'où vient ce montant ? » ; glossaire avec recherche ; foyers types fictifs ; marque « importé, à vérifier » jamais par la couleur seule ; relecture obligatoire avant toute
écriture d'un import, barre du bas fixe et phrase de blocage (J37b) ; noms accessibles posés sur presque tous les contrôles ; aucun texte en dur dans les vues du parcours (tests `ParcoursAppTests`,
`ParcoursTfAppTests`, `ParcoursLmnpAppTests`) ; confirmation avant tout effacement ou remplacement.

---

## Étape 1 — Inventaire

### 1.1 Écrans, fenêtres et dialogues

« Champs » : contrôles de saisie (zone de texte, liste, case) ; « questions » : nombre de questions définies (`IdQuestion*`), dont une partie seulement est visible selon les réponses.
« Action principale » : un bouton qui fait avancer la tâche, distingué des autres.

| # | Écran (fichier) | Rôle | Par où on y arrive | Taille déclarée (min.) | Défilement | Champs / boutons visibles | Action principale |
|---|---|---|---|---|---|---|---|
| 1 | Fenêtre principale (`MainWindow.xaml`) | coquille : menu, en-tête, mention légale, bandeau d'exemple, barre latérale des modules | lancement | 1280 × 820 (1000 × 600) | non (délégué au module) | menu Fichier (5 entrées), Aide (2) ; 3 modules | non : l'utilisateur doit choisir un module, rien ne le lui dit |
| 2 | Barre du module IR (`VueCadreIr.xaml`) | bascule de vue, import de l'avis d'impôt | module « Impôt sur le revenu » | — | — | 2 boutons | non |
| 3 | Parcours IR (`VueParcoursIr.xaml`) | questions de la vie courante, résultat en phrases et chiffré | ouverture de l'application (module IR, vue d'ouverture) | colonne de questions ≤ 450 ; colonne de droite 320 fixe | vertical (questions) ; vertical borné à 320 (phrases) ; vertical (panneau chiffré) | 64 questions, 8 sections (zone des acomptes repliée) ; « Ouvrir un exemple » ; un « ? » par question | non (saisie continue ; le résultat se met à jour seul) |
| 4 | Vue experte IR (`VueModuleIr.xaml`) | toutes les cases de la 2042, récapitulatif, trace, variantes | bouton « Vue experte » | libellé ≥ 320 + saisie 190 par ligne ; panneau 320 fixe | vertical par onglet | 8 onglets ; Foyer 11, Revenus 24, Location meublée 40 et plus (cadrage J28 § 1.1), Charges 9, Réductions et crédits 28, PAS 6, Variantes 7 ; aucun bouton | non |
| 5 | Panneau de résultat IR (`PanneauResultatIr.xaml`) | lignes clés (impôt net, prélèvements sociaux, RFR, taux PAS, à payer, remboursé), location meublée, erreurs | partagé par 3 et 4 | 320 fixe | vertical | 0 / 0 | — |
| 6 | Barre du module Location meublée (`VueCadreLmnp.xaml`) | bascule | module « Location meublée (LMNP) » | — | — | 1 bouton | non |
| 7 | Parcours Location meublée (`VueParcoursLmnp.xaml`) | régime par personne, logements au réel, charges, frais, cas particuliers | ouverture du module | ≤ 450 ; droite 320 fixe | vertical | 97 questions, plus 14 dans les groupes répétables ; Ajouter / Supprimer un logement, Ajouter / Retirer une ligne, « Reprendre dans l'impôt sur le revenu », « ? » ; **aucun bouton d'import** | non |
| 8 | Vue experte Location meublée (`VueModuleLmnp.xaml`) | biens, immobilisations, charges, titulaires, résultats, 2033-C, trace, guide | bouton « Vue experte » | champs 230 à 280 en ligne repliable ; panneau droit 320 fixe | vertical par onglet | 12 en-têtes d'onglet (dont 2 repères de groupe) ; par bien environ 9 champs, 5 par immobilisation, 3 par charge ; 15 boutons déclarés (répétés par bien, immobilisation, charge) | non ; « Importer une liasse ou un bilan (PDF)… » est **sous la liste des biens** |
| 9 | Barre du module Taxe foncière (`VueCadreTaxeFonciere.xaml`) | bascule | module « Taxe foncière » | — | — | 1 bouton | non |
| 10 | Parcours Taxe foncière (`VueParcoursTaxeFonciere.xaml`) | lire l'avis, situation facultative | ouverture du module | ≤ 450 ; droite 320 fixe | vertical | 44 questions ; Importer un avis, Reprendre de l'impôt sur le revenu, « ? » | en partie : l'import est le premier bouton de la page |
| 11 | Vue experte Taxe foncière (`VueModuleTaxeFonciere.xaml`) | saisie de l'avis, contrôle ligne par ligne, dispositifs, trace | bouton « Vue experte » | deux colonnes de **520 et 360 minimum** (+ séparateur 5) | vertical par colonne | 28 champs fixes, plus 3 par ligne de « Cas particuliers » (4 zones repliables dans la saisie, « Trace du calcul » dans le contrôle) ; Ouvrir l'aide, Importer, Utiliser cette base, Reprendre, un « ? » par champ | non |
| 12 | Relecture de l'import (`FenetreRelectureImport.xaml`) | relire et appliquer un avis TF, un avis IR, une liasse ou un bilan | boutons d'import des modules | 1060 × 620 (760 × 380) | une zone verticale ; barre du bas fixe | choix du logement, nom, confirmation, une ligne par valeur (case, valeur modifiable) ; Appliquer, Annuler | oui (Appliquer), avec phrase de blocage |
| 13 | Revue de l'import (`FenetreRevueImport.xaml`) | revue de la déclaration (D32) | menu Fichier, « Importer une déclaration PDF… » | 1000 × 620 (720 × 380) | une zone verticale ; barre du bas fixe | liste en lecture seule ; Appliquer, Annuler (**Annuler par défaut**) | oui (Appliquer) |
| 14 | Empreinte anonymisée (`FenetreEmpreinte.xaml`) | texte anonymisé d'un PDF pour le diagnostic | menu **Aide** | 1000 × 680 (720 × 420) | texte : vertical et horizontal | Copier, Enregistrer…, Fermer | non (trois boutons égaux) |
| 15 | Exemples fictifs (`FenetreExemples.xaml`) | ouvrir un foyer type | menu Fichier ou bouton du parcours IR | 640 × 520 (420 × 320) | liste | 6 exemples ; Ouvrir, Annuler | oui (Ouvrir, bouton par défaut) |
| 16 | Aide Location meublée (`FenetreAide.xaml`) | guide embarqué, non modal | « Ouvrir l'aide dans une fenêtre » (deux boutons de la vue experte) | 720 × **760** (360 × 300) | vertical | Fermer | — |
| 17 | Aide Taxe foncière (`FenetreAideTaxeFonciere.xaml`) | aide générale et aide par champ, non modale | « ? » d'un champ ou « Ouvrir l'aide dans une fenêtre » | 720 × **760** (360 × 300) | aide générale bornée à 230 ; liste | Fermer | — |
| 18 | À propos (`FenetreAPropos.xaml`) | version, licences | menu Aide | 640 × 520 (420 × 320) | vertical | Fermer | — |
| 19 | Mot de passe (`FenetreMotDePasse.xaml`) | ouvrir un fichier protégé | menu Ouvrir | 420 × auto, non redimensionnable | non | 1 champ ; Ouvrir, Annuler | oui |
| 20 | Protection (`FenetreProtection.xaml`) | choisir la protection à l'enregistrement | Enregistrer sous | 460 × auto, non redimensionnable | non | 2 choix, 2 champs ; Enregistrer, Annuler | oui |
| 21 | Boîtes de message (`DialoguesWindows.cs`) | confirmations (remplacement, abandon, effacement, suppression), erreurs | depuis les modules | système | — | Oui / Non ou OK | oui |
| 22 | Sélecteurs de fichier (`DialoguesWindows.cs`) | Ouvrir, Enregistrer sous, choisir un PDF, enregistrer l'empreinte | menus et boutons d'import | système | — | — | oui |

Il n'existe **aucun écran d'accueil** : l'application s'ouvre sur le parcours IR d'un foyer « Sans titre » (`Coquille`, module actif au démarrage : IR, SPEC § 5).

### 1.2 Chemins réels par tâche

**T1 — « Je veux connaître mon impôt et mon taux. »** Lancer → module IR, parcours (rien à cliquer) → répondre aux questions de « Votre famille », « Vos revenus »… (une liste déroulante oui / non ouvre
la suite) → lire le résultat à droite. Le **taux de prélèvement** est une ligne du panneau chiffré (`MainViewModel.LignesClesAffichees` : `TauxPas`).
- Impasse : à la hauteur minimale, le bloc des phrases peut occuper jusqu'à 320 de haut (plafond, `VueParcoursIr.xaml`, `ScrollViewer MaxHeight="320"`) occupe la colonne de droite et le panneau chiffré n'a plus que
  la place de son titre : **l'impôt net et le taux sont sous le pli** de ce panneau (calcul au § 1.4 ; à confirmer à l'écran).
- À savoir sans que l'écran le dise : le résultat se met à jour seul (aucun bouton « Calculer ») ; ce que le parcours ne demande pas se saisit en vue experte (liste « Ce que ce parcours ne demande
  pas encore », texte seul, sans lien vers l'onglet) ; l'import de l'avis IR des revenus 2025 ne modifie **rien** dans le module IR (il complète la Taxe foncière, SPEC § 5, ajout J39).

**T2 — « Je veux vérifier ma taxe foncière. »** Barre latérale → « Taxe foncière » (parcours) → « Importer un avis de taxe foncière (PDF)… » → sélecteur → Relecture → Appliquer → les questions
sont remplies, résultat en phrases à droite. Pour le contrôle **ligne par ligne** (recalcul, avis, écart), il faut passer en **vue experte** : le parcours n'a pas ce tableau.
- Retour obligé : le **revenu net cadastral** et les **frais de gestion** ne sont jamais importés (D57) : il faut les saisir puis **relancer l'import** pour que le montant soit comparé (recette, point 16).
- Pour reprendre le revenu fiscal de référence et les parts au lieu de les saisir (dispositifs personnels) : il faut d'abord remplir l'impôt sur le revenu, revenir en Taxe foncière et cliquer « Reprendre de l'impôt sur le revenu » ; l'ordre n'est dit nulle part.
- Vue experte à 1000 px : la colonne « Contrôle de l'avis » est coupée à droite (§ 1.4).

**T3 — « Je déclare un meublé au réel. »** Barre latérale → « Location meublée (LMNP) » (parcours) → régime de chaque personne « réel calculé par ImpotSource » → « Ajouter un logement » → loyers,
charges, achats… → « Reprendre dans l'impôt sur le revenu » → module IR pour voir l'effet. Avec les documents du comptable :
1. le parcours n'a **pas de bouton d'import** : passer en **vue experte**, onglet **Biens**, faire défiler **sous la liste des biens** jusqu'à « Importer une liasse ou un bilan (PDF)… » ;
2. foyer sans logement : la relecture propose « Nouveau logement » ; avec une **liasse**, seule la ligne du cumul (570) est applicable ; avec un **bilan de cabinet seul**, **aucune** ligne ne l'est (« Rien de ce document ne peut être repris… », `PhraseNouveauLogementSansLigne`) ; terrain, construction et dotation sont non cochables avec la phrase « Après l'import,
   ajoutez dans l'onglet Biens vos immobilisations… puis relancez l'import » (D59, amendement J40, point 3) ;
3. Appliquer → onglet Biens → « Ajouter une immobilisation » deux fois, en choisissant « Terrain (non amorti) » puis « Construction » (pas « Agencements… », sinon la construction n'est pas reprise) ;
4. **relancer** l'import, rechoisir le logement, recocher la confirmation, Appliquer ;
5. remplir à la main la date de mise en service, puis la durée par « Je n'ai pas la durée » → « Utiliser cette durée » (rappels de la relecture) ;
6. panneau de droite → « Reprendre dans le module IR » → module IR pour voir l'impôt.
- Environ vingt actions, deux modules, deux vues, deux imports. Ce que l'utilisateur doit savoir sans que l'écran le dise à temps : quelles immobilisations créer et de quelle nature **avant** l'import ;
  que la reprise dans l'IR n'est pas automatique ; que les cases de location meublée existent aussi dans l'onglet « Location meublée (LMNP) » de la vue experte IR (D41, option A), où une saisie à la main
  serait écrasée par la reprise.

**T4 — « J'importe mes documents. »** Quatre emplacements, quatre libellés :
| Document | Où | Libellé | Fenêtre | Effet |
|---|---|---|---|---|
| Déclaration | menu **Fichier** | « Importer une _déclaration PDF… » | Revue de l'import | **crée un nouveau foyer** (abandon du foyer ouvert, confirmation s'il est modifié) |
| Avis d'impôt | barre du module IR | « Importer un avis d'impôt (PDF)… » | Relecture de l'import | revenus 2025 : écrit dans **Taxe foncière** ; revenus 2024 : reports de l'IR |
| Avis de taxe foncière | parcours **et** vue experte TF, dans la page | « Importer un avis de taxe foncière (PDF)… » | Relecture de l'import | module TF |
| Liasse, bilan | vue experte LMNP, onglet Biens, sous la liste | « Importer une liasse ou un bilan (PDF)… » | Relecture de l'import | module LMNP |
- Impasse d'ordre : la déclaration doit être importée **en premier**, sinon elle efface ce qui a été importé avant (la recette 0.38.0 a dû le préciser, point 25).
- L'empreinte anonymisée est rangée dans le menu **Aide**.

**T5 — « Je compare deux options. »** Vue experte IR → onglet « Variantes » → déplier « Données pour les variantes » (frais réels alternatifs, micro-foncier, 2044) → lire le tableau classé (10 colonnes,
largeurs fixes 50 à 110) et « Effet d'un montant supplémentaire ». Le parcours n'en parle que par un renvoi texte (« Données saisies pour comparer des variantes », `RenvoisParcoursIr`). Aucune comparaison
en Location meublée ni en Taxe foncière. Il faut savoir que l'onglet existe et lire un tableau de dix colonnes.

### 1.3 Incohérences

**Vocabulaire** (même notion, deux noms) :
- « bien » (vue experte LMNP : onglet « Biens », « Ajouter un bien », « Supprimer le bien ») / « logement » (parcours : « Ajouter un logement » ; relecture : « Nouveau logement », « Logement concerné… »).
- « module IR » (« Reprendre dans le module IR », vue experte LMNP) / « impôt sur le revenu » (« Reprendre dans l'impôt sur le revenu », parcours LMNP, `TextesParcoursLmnp.LibelleReprise`) ; la barre latérale dit « Impôt sur le revenu ».
- « Revue de l'import » (déclaration, `FenetreRevueImport.xaml`, titre en dur) / « Relecture de l'import » (tous les autres, `TextesRelecture.TitreFenetre`).
- « Résultat » (panneau IR) / « État du calcul » (vue experte LMNP) / « Contrôle de l'avis » (vue experte TF) / titre des phrases (parcours).
- Sigles seuls dans la vue experte : onglet « PAS », « VNC » (texte de cession, `VueModuleLmnp.xaml`), « LMNP » entre parenthèses dans le nom du module.
- Libellés d'import : « déclaration PDF… » (sans parenthèses) / « avis d'impôt (PDF)… ».

**Boutons et emplacement des actions** : l'import est dans le menu (déclaration), dans la barre du module (IR), dans la page (TF, deux fois), sous une liste (LMNP) ; « Ouvrir un exemple » est dans le menu
et en haut du seul parcours IR ; « Ouvrir l'aide dans une fenêtre » est deux fois dans la vue experte LMNP (onglet Aide et panneau droit) ; la bascule affiche la **destination** (« Vue experte »
quand on est dans le parcours) sans dire où l'on est.

**Bouton par défaut** (Entrée) : Revue de l'import → **Annuler** ; Relecture de l'import → aucun ; Exemples → Ouvrir ; Mot de passe → Ouvrir ; Protection → Enregistrer ; Empreinte, À propos → Fermer.

**Marques « à vérifier »** : même texte partout, mais placée à droite du libellé (vue experte IR, `App.xaml` `ChampSaisieGabarit`), à droite de la réponse (parcours IR), sous la réponse
(parcours TF et LMNP), au-dessus de la zone (vue experte TF et LMNP).

**Messages de blocage et boutons inactifs** : la relecture dit pourquoi « Appliquer » est gris (phrase de blocage) ; les imports IR et TF ont une infobulle visible bouton inactif
(`ToolTipService.ShowOnDisabled`) ; **sans explication** : « Importer une liasse ou un bilan (PDF)… » (`PeutImporterLiasse`, aucune infobulle), « Reprendre dans le module IR » et « Reprendre dans
l'impôt sur le revenu » (`PeutReprendreDansIr`, un message s'affiche seulement après clic), « Utiliser cette base », « Utiliser cette durée ». Aucune phrase n'est annoncée au lecteur d'écran
(aucun `AutomationProperties.LiveSetting` dans le XAML ; backlog J37b).

**Aide** : quatre gestes pour le même « ? » : parcours → déplie un texte sous la question ; vue experte LMNP → bouton bascule qui déplie un texte (`ToggleButton`) ; vue experte TF → ouvre une fenêtre
non modale ; vue experte IR → **aucune aide** par champ. Guide embarqué : Location meublée seulement (`docs/guide/guide-lmnp.md`, écrit pour la vue experte) ; `guide-taxe-fonciere.md` (27 lignes) n'est pas
embarqué ; aucun guide pour l'IR.

**Raccourcis clavier** : Ctrl+O, Ctrl+S, Ctrl+Maj+S ; touches d'accès du menu seulement (`_Fichier`, `_Aide`…) ; aucun raccourci pour changer de module, basculer de vue, importer, ouvrir l'aide.
Titres de section sans niveau de titre pour le lecteur d'écran (`AutomationProperties.HeadingLevel` : vue experte TF et guide seulement).

**Fermeture** : fenêtre principale → confirmation si modifications non enregistrées (`DocumentFoyer.PeutFermer`) ; fenêtres d'aide → Fermer et Échap, fermées avec la principale ; relecture et revue →
Échap = Annuler ; boîtes de message → « Non » par défaut. Cohérent.

### 1.4 Ce qui casse quand la fenêtre est réduite (par lecture du XAML, à confirmer à l'écran)

Budget horizontal à la largeur minimale (1000) : bord de fenêtre ≈ 16, barre latérale **210 fixe** (`MainWindow.xaml`, `ListBox Width="210"`) : il reste ≈ 774 pour le module.
- **Vue experte TF** : colonnes `MinWidth="520"` + 5 + `MinWidth="360"` = 885 > 774 : la grille dépasse d'environ **110** et la colonne « Contrôle de l'avis » est **coupée à droite**, sans ascenseur horizontal.
- **Vue experte IR** : panneau de résultat 320 fixe ⇒ ≈ 454 pour les onglets ; chaque ligne de saisie exige 320 (libellé, `MinWidth`) + 190 (saisie) + marges 32 (gabarit `GroupeGabarit`) ≈ 542 :
  la colonne de **saisie est coupée** d'environ 100 (marges de l'onglet comprises), défilement horizontal désactivé (`HorizontalScrollBarVisibility="Disabled"`). À 1280 (taille d'ouverture) : ≈ 734, sans coupure.
- **Vue experte IR, Variantes** : 7 colonnes fixes (650) + 3 proportionnelles dans ≈ 430 : ascenseur horizontal interne de la grille. « Effet d'un montant supplémentaire » : 3 colonnes fixes (400).
- **Vue experte LMNP** : 12 en-têtes d'onglet dans ≈ 454 : passage sur 3 ou 4 rangées (comportement standard du contrôle d'onglets : la rangée de l'onglet choisi peut se déplacer) ; liste « Option pour
  les frais d'acquisition » `MinWidth="420"` + marges ≈ 452, dépasse d'environ 18 ; tableau 2033-C : 8 colonnes fixes (810) en ascenseur interne.
- **Parcours (les trois)** : questions ≤ 450 à gauche, 320 fixe à droite ; à 1000 tout tient ; **en plein écran** (par exemple 1920) la colonne des questions reste à 450 et un vide d'environ 900 la sépare
  du résultat : « même en plein écran ce n'est pas simple » trouve là une cause probable.

Budget vertical à la hauteur minimale (600) : barre de titre ≈ 31, menu ≈ 22, en-tête ≈ 35, mention légale ≈ 34, bandeau d'exemple ≈ 32 (si exemple), barre du module ≈ 39 : il reste ≈ 400 à 440.
- **Parcours IR** : phrases jusqu'à 320 + panneau chiffré dessous : le panneau garde ≈ 100, soit son titre, le millésime et l'état ; **les lignes clés passent sous le pli** du panneau (défilement interne).
- **Taille d'ouverture** : 1280 × 820, aucune position ni adaptation à l'écran (`MainWindow.xaml`, pas de `WindowStartupLocation`, pas de lecture de la zone de travail). Sur un écran de 1920 × 1080
  à 150 %, la zone de travail fait ≈ 1280 × 680 : **la fenêtre s'ouvre plus haute que l'écran**, le bas est hors champ tant qu'on ne l'agrandit pas. C'est une explication possible de « hors plein écran
  on ne comprend rien » ; la résolution et la mise à l'échelle de l'écran de Broly ne sont pas connues (arbitrage 1).
- **Fenêtres d'aide** : 760 de haut, même risque sur un écran de 720.
- **Relecture et revue** : 620 de haut, minimum 380, défilement unique et barre fixe : conformes **par leur structure déclarée** (tests `FenetreRelectureStructureTests`, `FenetreRevueImportStructureTests` : « tient dans 1366 × 768 », qui contrôlent des plafonds de taille, une zone défilante unique et la barre fixe) ; le rendu reste à voir sous Windows.

Textes non renvoyés à la ligne : en-têtes de colonnes « Valeur », « Confiance », « Ancienne valeur » de la relecture (renvoi borné à 150 et 110), colonnes de la vue experte IR (« Récapitulatif », montants 170
fixes). Les tests actuels bornent les largeurs **des seules vues du parcours** (par exemple `ParcoursAppTests.La_vue_du_parcours_defile_verticalement…` pour l'IR, règle analogue dans `ParcoursTfAppTests` et `ParcoursLmnpAppTests` : aucune largeur fixe au-delà de 450) et des deux fenêtres d'import ;
aucune règle ne couvre la vue experte ni la somme des largeurs fixes d'un écran.

---

## Étape 2 — Diagnostic

### 2.1 Les dix problèmes qui gênent le plus (classés)

| Rang | Problème | Cause dans le code | Tâches gênées | Nature |
|---|---|---|---|---|
| 1 | La fenêtre ne s'adapte pas à l'écran : ouverture en 1280 × 820 quel que soit l'écran, colonnes fixes qui coupent la saisie (vue experte IR) et le contrôle (vue experte TF) sous 1100 | `MainWindow.xaml` (taille fixe, aucune lecture de la zone de travail), `ListBox Width="210"`, panneaux `Width="320"`, `App.xaml` `ChampSaisieGabarit` (320 + 190), `VueModuleTaxeFonciere.xaml` (520 + 360) | toutes | mise en page |
| 2 | Import de la liasse ou du bilan introuvable et en deux passes : bouton seulement en vue experte, sous la liste des biens, sans infobulle ; sur un nouveau logement, rien d'applicable sauf le cumul, immobilisations à créer à la main puis import à relancer | `VueModuleLmnp.xaml` (bouton après `ItemsControl Biens`, pas de `ToolTip`), `VueParcoursLmnp.xaml` (aucun import), D59 amendement J40 point 3 (« aucune immobilisation n'est créée ») | T3, T4 | parcours |
| 3 | Aucun accueil ni ordre entre modules : on ouvre sur l'IR, l'ordre utile (déclaration d'abord, location meublée avant l'IR, IR avant la taxe foncière) n'est écrit nulle part | `Coquille` (module actif au démarrage : IR, SPEC § 5) ; import de la déclaration qui crée un nouveau foyer (`DocumentFoyer`) ; reprises au clic (`ReprendreDansIr`, `ReprendreDeLIr`) | T1 à T4 | parcours |
| 4 | Imports dispersés : quatre emplacements, deux fenêtres de conventions opposées, un avis IR qui écrit dans un autre module sans le dire | § 1.2 T4 ; `FenetreRevueImport.xaml` (Annuler par défaut, textes en dur) contre `FenetreRelectureImport.xaml` | T4, T2 | parcours, vocabulaire |
| 5 | Le résultat est à trois endroits et sous le pli : IR parcours (phrases puis chiffres, chiffres repoussés), LMNP et TF parcours (phrases seulement), vues expertes (« État du calcul », « Contrôle de l'avis », onglet « Résultat ») | `VueParcoursIr.xaml` (`MaxHeight="320"` au-dessus de `PanneauResultatIr`), `VueModuleLmnp.xaml` (panneau droit sans montant), `VueModuleTaxeFonciere.xaml` | T1, T2, T3 | mise en page |
| 6 | Boutons gris ou sans effet sans explication | `PeutImporterLiasse`, `PeutReprendreDansIr`, `PeutUtiliserBase`, `PeutUtiliser` sans infobulle ; aucun `LiveSetting` | T3, T2 | messages |
| 7 | Trois vues expertes, trois façons de faire : onglets à gabarit (IR), 12 onglets à champs en ligne (LMNP), page à deux colonnes et zones repliées (TF) ; quatre gestes pour « ? » | `VueModuleIr.xaml`, `VueModuleLmnp.xaml`, `VueModuleTaxeFonciere.xaml` | T2, T3, T5 | mise en page, cohérence |
| 8 | Vocabulaire double (bien / logement, module IR / impôt sur le revenu, revue / relecture) et sigles seuls en vue experte | § 1.3 | toutes | vocabulaire |
| 9 | Le parcours renvoie à la vue experte par du texte, sans chemin : liste des cases non demandées, renvoi de la location meublée vers l'autre module | `RenvoisParcoursIr`, `TextesParcoursLmnp.Renvoi`, `ParcoursTaxeFonciere.Renvoi` (texte seul) | T1, T3, T5 | parcours |
| 10 | Cinq bandeaux empilés en haut (menu, en-tête, mention légale, bandeau d'exemple, barre du module) et barre latérale permanente : environ 160 de hauteur et 210 de largeur pris avant le contenu | `MainWindow.xaml`, `VueCadre*.xaml` | toutes, surtout fenêtre réduite | mise en page |

### 2.2 Par nature
- **Mise en page** : 1, 5, 7 (en partie), 10 ; colonne de questions bornée à 450 en plein écran.
- **Parcours** (ordre, enchaînement entre modules) : 2, 3, 4, 9 ; reprises au clic entre modules (LMNP → IR, IR → TF) sans rappel de l'ordre ; vue experte nécessaire pour l'import LMNP et le contrôle TF.
- **Vocabulaire** : 8, 4 (en partie) ; libellés de boutons de bascule qui nomment la destination.
- **Messages** : 6.

### 2.3 Ce que le parcours par questions a réglé, et ce qu'il n'a pas réglé
**Réglé** : vocabulaire des questions (mot simple d'abord, sigle jamais seul), questions qui n'apparaissent qu'utiles, glossaire avec source, résultat expliqué en phrases avec son origine, exemples
fictifs à ouvrir d'un clic, aide par question. Pour T1 sur un foyer simple, le chemin est court et sans vue experte.

**Non réglé** : la **mise en page** (même coquille, mêmes colonnes fixes ; la vue experte est restée inchangée par principe, D50) ; l'**enchaînement entre modules** (chaque parcours est un îlot ;
les reprises restent des boutons à connaître) ; les **imports** (ajoutés après D50 et rangés là où chaque jalon les a mis : aucun dans le parcours LMNP) ; la **vue experte reste obligatoire** pour les
cas renvoyés, pour le contrôle ligne par ligne de la taxe foncière, pour les variantes et pour l'import LMNP ; le **résultat chiffré** n'est complet qu'en IR.

---

## Étape 3 — Propositions

### 3.1 Charte d'interface (règles vérifiables)

Chaque règle porte son mode de vérification : **[S]** test de structure du XAML (Architecture.Tests, sous Linux), **[C]** capture (§ 3.3), **[Œ]** à l'œil seulement (recette ou ergonome).

| N° | Règle | Vérification |
|---|---|---|
| C1 | **Taille prise en charge** : tout écran est utilisable, sans rien de coupé, de **1000 × 600** (taille minimale actuelle, à confirmer par l'arbitrage 1) au plein écran. La fenêtre s'ouvre dans la zone de travail de l'écran (jamais plus grande), centrée. | [S] somme des largeurs fixes et minimales d'une chaîne horizontale ≤ budget (774 pour un module, 1000 − bords pour une fenêtre) ; aucune `Width` de fenêtre sans lecture de la zone de travail ; [C] 1000 × 600 et plein écran |
| C2 | **Défilement** : tout contenu de hauteur variable est dans **un seul** défilement vertical par zone ; pas de défilement horizontal hors tableau ; les actions sont hors du défilement. | [S] |
| C3 | **Une action principale par écran**, de style distinct, à un emplacement fixe : en bas à droite d'une fenêtre ; en tête de page d'un module. | [S] un seul bouton de style « ActionPrincipale » par vue ou fenêtre ; [Œ] pertinence |
| C4 | **Actions secondaires** : style neutre, regroupées après l'action principale ou dans un menu ; au plus 4 boutons visibles par zone. | [S] compte ; [C] |
| C5 | **Bouton inactif ⇒ raison visible** : infobulle visible bouton inactif **et**, pour une action principale, phrase à côté. | [S] tout bouton à `IsEnabled` lié porte `ToolTip` lié et `ToolTipService.ShowOnDisabled="True"` |
| C6 | **États vides** : une liste ou une zone vide dit quoi faire, avec le bouton pour le faire à côté. | [S] présence du texte lié ; [C] |
| C7 | **Messages de blocage** : une phrase, près de l'action bloquée, annoncée au lecteur d'écran, qui dit quoi faire (pas seulement ce qui manque). | [S] `AutomationProperties.LiveSetting` sur chaque phrase de blocage ou d'état ; [Œ] clarté |
| C8 | **Vocabulaire de référence** : une liste unique (logement, impôt sur le revenu, relecture de l'import, vue détaillée…) ; termes proscrits listés. | [S] aucun terme proscrit dans le XAML ni dans les textes de Presentation affichés |
| C9 | **Densité** : au plus une dizaine de champs visibles sans repli dans le parcours ; zones rares repliées. | [C] [Œ] |
| C10 | **Clavier** : tout est atteignable par Tab dans l'ordre de lecture ; touche d'accès sur chaque action principale et sur la bascule ; Échap = Annuler dans toute fenêtre ; Entrée n'applique jamais un import. | [S] touches d'accès, `IsCancel`, absence de `IsDefault` sur Appliquer ; [Œ] ordre réel |
| C11 | **Lecteur d'écran** : nom accessible sur tout contrôle (déjà testé pour les parcours), niveau de titre sur chaque titre de section, état annoncé. | [S] |
| C12 | **Aide** : un seul geste « ? » partout (déplier un texte sous le champ) ; le guide du module ouvrable depuis le module. | [S] |
| C13 | **Résultat visible** : l'impôt net (ou le total de la taxe foncière, ou le résultat fiscal) et le taux sont visibles **sans défilement** à 1000 × 600 dans chaque module. | [C] seulement |
| C14 | **Fenêtres** : titre = ce que fait la fenêtre ; Appliquer / Annuler en bas à droite ; aucun bouton par défaut dans une fenêtre où l'on modifie des valeurs. | [S] |

### 3.2 Parcours cible

Principes communs : la **vue experte reste** (D50), accessible par module ; les modules ne changent pas de calcul ; l'ordre utile est **dit**, jamais imposé.

**Variante A — accueil par tâches (recommandée).** Un élément « Accueil » en tête de la barre latérale, ouvert au démarrage, avec six tâches en gros boutons (« Connaître mon impôt et mon taux »,
« Vérifier ma taxe foncière », « Déclarer une location meublée », « Importer mes documents », « Comparer des options », « Ouvrir un exemple ») et une **liste d'étapes conseillées** avec leur état
(1. Importer la déclaration ou partir de zéro ; 2. Location meublée, puis « Reprendre dans l'impôt sur le revenu » ; 3. Impôt sur le revenu ; 4. Taxe foncière, puis « Reprendre de l'impôt sur le revenu »).
Chaque tâche mène au module, sur son parcours. Les imports restent dans leurs modules mais ont un même emplacement (barre du module, à côté de la bascule) et un même libellé ; l'accueil les rappelle.
- **Coûte** : une vue et un ViewModel d'accueil (état des étapes lu dans les modules, sans calcul), déplacement des boutons d'import, amendement de SPEC § 5 (« IR actif au démarrage » → accueil),
  mise à jour des tests `ModulesAppTests`, `ParcoursAppTests`. Environ 2 jalons.
- **Casse** : l'habitude « l'application s'ouvre sur l'IR » ; les pas-à-pas de recette qui citent l'emplacement des boutons d'import.

**Variante B — assistant pas à pas.** Un enchaînement linéaire (documents → foyer et revenus → location meublée → résultat → taxe foncière) avec « Suivant » / « Précédent », qui réutilise les vues de
parcours comme étapes ; la barre latérale devient l'accès expert.
- **Coûte** : navigation nouvelle, état de l'avancement enregistré ou non (arbitrage), reprises automatiques entre étapes (changement de conception : les reprises sont au clic, D49, option A du
  2026-12-08), refonte des tests de coquille ; 4 jalons ou plus.
- **Casse** : le principe « chaque parcours est autonome » ; les reprises au clic ; la navigation libre actuelle.

Place de la vue experte dans les deux : un bouton par module, libellé qui dit l'action et l'état (« Afficher toutes les cases » / « Revenir aux questions »), touche d'accès ; les renvois du parcours
deviennent des liens qui ouvrent la vue experte sur le bon onglet.

### 3.3 Outil de captures

**Faisable, sans commande en plus pour Broly**, avec des limites.

**Comment.** Un petit projet `tools/captures` (WPF, `net10.0-windows`, références à `ImpotSource.App` et `ImpotSource.Presentation`), lancé par `tools/publier-exe.ps1` **après** la publication de
l'exécutable (`dotnet run --project tools/captures -- --sortie artifacts/captures`), sans toucher à l'exécutable publié. Dans un seul processus :
1. pour chacun des six foyers fictifs du catalogue (`CatalogueExemples`, jamais un fichier de l'utilisateur) et pour un foyer vide, ouvrir la fenêtre principale **hors de l'écran visible**, la dimensionner à
   **1000 × 600** puis à **1920 × 1040** ;
2. pour chaque module et chaque vue (parcours, vue experte, chaque onglet), forcer la mise en page puis rendre le contenu en image (`RenderTargetBitmap` à 96 points par pouce, `PngBitmapEncoder`) ;
3. ouvrir de même les fenêtres secondaires (relecture et revue sur les PDF fictifs fabriqués par `tools/pdf-fictif` et par les fabriques des tests, exemples, aides, à propos) sans `ShowDialog` ;
4. écrire `artifacts/captures/<nn>-<écran>-<taille>.png` et un index texte (écran, taille, foyer fictif), puis vider le dossier à chaque publication.

**Limites** : pas de barre de titre ni de cadre de Windows ; pas de listes déroulantes ouvertes, d'infobulles, de boîtes de message ni de sélecteurs de fichier (fenêtres du système) ; rendu à 100 % (une
mise à l'échelle de 150 % se simule par la taille en px, pas par le lissage) ; police Segoe UI présente sous Windows seulement ; quelques secondes à quelques dizaines de secondes de plus à chaque
publication ; une capture montre la **disposition**, pas le comportement (ordre de tabulation, lecteur d'écran). L'outil n'ouvre ni le dossier Documents ni aucun fichier hors du dépôt ; un test de
structure le garantit (aucun `Environment.SpecialFolder`, aucun sélecteur de fichier dans `tools/captures`). `artifacts/` est déjà ignoré par git : rien n'entre dans le dépôt.

**CI Windows** : oui. La CI de clôture appelle déjà `tools/publier-exe.ps1` et lance l'exécutable (`tools/fumee-exe.ps1`) : les captures seraient produites au même pas et jointes à l'artefact du run
(une ligne de plus dans `actions/upload-artifact`). Elles deviennent lisibles depuis la VM par `gh run download`, sans Broly.

**Acheminement vers la relecture** : sur le poste de Broly, les captures restent dans `artifacts\captures` (hors dépôt) ; il les joint au chat quand on les lui demande, ou bien l'ergonome lit celles
de la CI de clôture (arbitrage 6).

### 3.4 Agents

**Agent « ergonome » (opus), proposé ; la fiche ne sera créée dans `.claude/agents/` qu'après accord de Broly.**
- **Rôle** : relire un écran ou un parcours contre la charte (§ 3.1) et les captures ; dire, règle par règle, conforme ou écart, avec le fichier, l'élément et la capture en cause ; classer les écarts
  (bloquant si la règle est marquée [S] ou C13, sinon à arbitrer) ; proposer la correction la plus petite.
- **Entrées** : le diff ou la liste des fichiers XAML touchés, la charte, la tâche utilisateur concernée (§ 1.2), les captures (`artifacts/captures` de la CI ou fournies par Broly), le vocabulaire de référence.
- **Sortie** : une liste « règle — constat — fichier:élément — capture — correction proposée », puis un verdict conforme / écarts ; ce qui n'a pas pu être vu (pas de capture, comportement dynamique) est dit.
- **Ne fait pas** : il n'édite rien, ne code pas, n'écrit aucun test, ne juge ni le calcul ni les règles fiscales (verificateur-fiscal), ne relit pas le C# hors XAML et textes affichés (reviewer).
- **Place dans le cycle** : (1) **avant dev** pour tout jalon qui touche un écran : il relit la proposition (disposition décrite en texte) ; (2) **après validateur et reviewer**, sur les captures de la
  publication suivante : ses écarts [S] deviennent un KO, les autres entrent au backlog ou en arbitrage. Il ne remplace ni le validateur ni le reviewer.

**Second agent : non, pour l'instant.**
- *Graphisme* : il n'y a ni charte graphique ni ressource visuelle à produire ; les écarts de couleur et d'espacement sont couverts par C1 à C4 et par l'ergonome.
- *Rédaction des libellés* : utile si le vocabulaire grossit ; aujourd'hui la liste de référence (C8) et le test des termes proscrits suffisent, et l'ergonome relit les libellés. Le verificateur-fiscal
  reste seul juge du sens fiscal d'un mot.
- *Accessibilité* : ce qui se vérifie sans lecteur d'écran réel est mis en tests (C10, C11, C7) ; ce qui demande un lecteur d'écran ne peut être fait que sous Windows par Broly ; un agent de plus
  n'y verrait rien de plus que l'ergonome.
À reconsidérer si les relectures de l'ergonome montrent un volume de libellés à reprendre qui dépasse un jalon.

### 3.5 Tests
- **Deviennent des tests d'architecture** (lecture du XAML comme document XML, sous Linux) : C1 (budget de largeurs fixes par chaîne horizontale, pas de taille de fenêtre en dur sans adaptation),
  C2, C3 (style d'action principale unique), C4 (compte), C5, C6 (texte d'état vide lié), C7 (`LiveSetting`), C8 (termes proscrits dans XAML et textes de Presentation), C10 (touches d'accès,
  `IsCancel`, pas de `IsDefault` sur Appliquer), C11 (nom accessible, niveau de titre), C12, C14. Ils partent d'une **liste d'exceptions connues** (l'état actuel), qui ne peut que décroître : un test
  échoue si une exception disparaît sans être retirée de la liste, ou si un écart nouveau apparaît.
- **Restent à la recette ou aux captures** : C1 (rendu réel), C9, C13, ordre réel de tabulation, annonce effective par le lecteur d'écran, lisibilité des phrases.

---

## Étape 4 — Découpage

### 4.1 Jalons proposés (du plus rentable au moins rentable)

Chaque jalon est livré seul, avec sa version et un pas-à-pas court ; Broly vérifie avec la procédure habituelle (`git pull`, `tools\publier-exe.ps1`, lancer l'exe), rien de plus.

| Jalon | Ce qui change | Vérifié par test | Ce que Broly regarde (quelques minutes) |
|---|---|---|---|
| **J42** — Captures et charte en tests | `tools/captures` appelé par `publier-exe.ps1` ; tests de la charte avec liste d'exceptions ; fiche de l'ergonome (si accord) ; CI : captures dans l'artefact | outil sans accès aux fichiers de l'utilisateur ; tests de charte verts sur l'état actuel | le dossier `artifacts\captures` existe après la publication, les images montrent des foyers fictifs |
| **J43** — La fenêtre tient dans l'écran | taille d'ouverture lue dans la zone de travail, fenêtre centrée ; vue experte TF en une colonne sous un seuil ; ligne de saisie IR sans minimum de 320 ; fenêtres d'aide ≤ zone de travail | C1, C2 ; exceptions retirées de la liste | réduire la fenêtre au minimum dans chaque module et chaque vue : rien de coupé, un seul ascenseur vertical |
| **J44** — Boutons gris expliqués | infobulles sur import LMNP, reprises, « Utiliser cette base / durée » ; phrases annoncées | C5, C7 | survoler chaque bouton gris : une phrase dit pourquoi |
| **J45** — Résultat toujours visible | dans les parcours, chiffres clés en tête de la colonne de droite, phrases dessous ; même bloc en LMNP et TF | C13 par capture | à 1000 × 600, l'impôt net et le taux (ou le total TF, le résultat LMNP) visibles sans défiler |
| **J46** — Import de la location meublée guidé | bouton d'import dans le parcours LMNP et en tête de l'onglet Biens ; selon l'arbitrage 5, création des immobilisations choisies dans la relecture | tests de Presentation (création à « Appliquer » seulement, rien sur « Annuler »), golden du fichier | importer le bilan sur un foyer vide : tout est repris en une seule passe |
| **J47** — Accueil et ordre conseillé (variante retenue) | vue d'accueil, étapes et leur état, emplacement unique des imports | tests de coquille ; C3 | ouvrir l'application : l'accueil dit par où commencer ; chaque tâche mène au bon écran |
| **J48** — Vocabulaire unifié | liste de référence ; « logement », « impôt sur le revenu », « Relecture de l'import » partout ; bascule libellée par l'action | C8 | relire les boutons et titres : un seul mot par notion |
| **J49** — Aide unifiée | un seul geste « ? » ; aide par champ dans la vue experte IR ; guide TF embarqué | C12 | cliquer « ? » dans chaque module : même comportement |
| **J50** — Renvois cliquables | les renvois du parcours ouvrent la vue experte sur l'onglet nommé | tests de Presentation | cliquer un renvoi : le bon onglet s'ouvre |

### 4.2 Ce qui attend la recette de l'import, et ce qui n'en dépend pas
- **Attend la recette** (elle cite les emplacements, libellés et fenêtres actuels, et ses retours peuvent modifier les imports) : J44 (boutons d'import), J46, J47 (emplacement des imports), J48
  (libellés), toute retouche des fenêtres de relecture et de revue.
- **N'en dépend pas** et ne modifie aucun écran : J42 (captures, tests de charte en liste d'exceptions, fiche de l'ergonome). Il touche `tools/publier-exe.ps1`, que la recette utilise : le faire
  **après** la recette évite tout risque sur elle (arbitrage 9).
- Ne dépendent que de la mise en page, mais modifient des écrans : J43, J45 : après la recette (consigne de J41).

### 4.3 Arbitrages à soumettre à Broly

1. **Taille d'écran à prendre en charge.** Question préalable : quelle est la résolution de votre écran et sa « mise à l'échelle » (Paramètres de Windows, Affichage) ?
   (a) 1000 × 600 au moins (le minimum actuel) : tout écran courant, même un portable à 150 % ; un peu plus de travail de mise en page. (b) 1280 × 720 : plus simple, mais un portable à 150 % sur un
   écran de 1366 × 768 ne serait pas couvert. (c) plein écran seulement : le moins cher, contraire à votre constat. **Recommandation : (a).**
2. **Point d'entrée de l'application.** (a) Page d'accueil par tâches avec les étapes conseillées (variante A) : on sait par où commencer, les modules ne changent pas. (b) Assistant pas à pas
   (variante B) : plus guidé, mais plus long à faire et change les reprises entre modules. (c) Rien : on garde l'ouverture sur l'impôt sur le revenu. **Recommandation : (a).**
3. **Vue experte** (l'écran qui montre toutes les cases). (a) Un bouton par module, comme aujourd'hui, mais libellé par ce qu'il fait (« Afficher toutes les cases » / « Revenir aux questions »).
   (b) Un réglage unique « mode expert » pour toute l'application : plus simple à expliquer, mais un clic de plus pour un cas isolé. (c) Inchangé. **Recommandation : (a).**
4. **Où importer un document.** (a) Le bouton d'import reste dans chaque module, toujours au même endroit (en haut, à côté du bouton de vue), et l'accueil les rappelle. (b) Un seul bouton
   « Importer un document » qui reconnaît le document et l'envoie au bon module : plus simple pour vous, mais l'application doit essayer chaque format (refus plus longs à expliquer).
   **Recommandation : (a) d'abord, (b) à revoir après la recette.**
5. **Créer les immobilisations pendant l'import du bilan.** Aujourd'hui, sur un logement neuf, l'import ne reprend que le cumul ; il faut créer « Terrain » et « Construction » à la main puis relancer.
   (a) La fenêtre de relecture propose deux cases « Créer un terrain » et « Créer une construction », que vous cochez vous-même (vous choisissez donc toujours la nature) ; tout est repris en une passe ;
   demande d'amender D59. (b) Pas de création, mais la fenêtre explique pas à pas quoi créer et revient seule après. (c) Inchangé. **Recommandation : (a).**
6. **Comment l'ergonome voit les captures.** (a) Vous joignez les images du dossier `artifacts\captures` au chat quand on vous le demande. (b) La CI de la clôture les produit ; l'ergonome les lit
   sans vous, mais seulement à chaque clôture. (c) Une exécution à la demande sur le dépôt d'archive, lancée depuis la VM : sans vous et à tout moment, mais consomme des minutes de calcul GitHub et
   change la règle « la CI tourne à la clôture ». **Recommandation : (b), et (a) ponctuellement.**
7. **Agents.** (a) Créer l'agent « ergonome » seul. (b) Ergonome et un agent de rédaction des libellés. (c) Aucun. **Recommandation : (a).**
8. **Mots de référence.** (a) « logement » partout (au lieu de « bien »), « impôt sur le revenu » en toutes lettres (au lieu de « module IR »), « Relecture de l'import » pour toutes les fenêtres d'import.
   (b) Garder « bien », plus proche du vocabulaire du comptable. **Recommandation : (a)** ; « bien » peut rester dans les aides qui citent la liasse.
9. **Quand faire J42 (captures).** (a) Après la recette groupée (aucun risque sur elle). (b) Avant (les captures serviraient déjà à la recette, mais le script de publication change juste avant).
   **Recommandation : (a).**
10. **Bandeaux du haut.** (a) Réunir le nom, la version, le millésime et la mention légale sur une seule ligne, toujours visible : on gagne une bande de hauteur. (b) Inchangé (deux bandes).
   **Recommandation : (a)** ; la mention reste permanente et non masquable (SPEC § 1).

### 4.4 Ce qui n'a pas pu être établi par lecture du code
- Le **rendu réel** : chaque coupure du § 1.4 est un calcul sur les tailles déclarées ; la mise en rangées des onglets de la vue experte LMNP et la place exacte des listes déroulantes ne se voient qu'à l'écran.
- La **résolution et la mise à l'échelle** de l'écran de Broly, donc si la fenêtre de 820 de haut dépasse sa zone de travail.
- Si la fenêtre de relecture corrigée en J37b (0.35.1) règle le constat du 2026-12-07 : aucune version de 0.35.0 à 0.38.0 n'a été éprouvée sous Windows.
- Le comportement du lecteur d'écran (annonces, ordre), l'ordre réel de tabulation, la lisibilité des infobulles.
- La faisabilité exacte des captures sur le poste de Broly et sur la CI : `RenderTargetBitmap` hors écran est un usage courant de WPF, mais rien n'a été exécuté ; la durée ajoutée à la publication
  n'est pas mesurée ; la visibilité (privée ou non) du dépôt d'archive et le quota de minutes GitHub ne sont pas connus.
- Si les fabriques de PDF fictifs de liasse, d'avis et de bilan des tests peuvent être appelées par un outil hors du projet de tests sans duplication.

---

### Ajout du 2026-12-09 (jalon J51, étape 0) — arbitrages rendus
Broly a répondu « Ok reco » le 2026-12-09 : les dix recommandations du § 4.3 sont retenues telles qu'écrites, consignées en **D60** (`docs/decisions.md`). Précision sur l'arbitrage 6 : les captures
produites par `tools\publier-exe.ps1` sur le poste de Broly sont la source principale, celles de la clôture un complément. Reste ouvert : la résolution et la mise à l'échelle de son écran (§ 4.4), à venir.
La fiche de l'agent ergonome sera créée en J42 ; aucun autre effet avant les jalons J42 à J50.

### Ajout daté (2026-12-10, J54 étape 1, D73) : libellés d'import
Le bouton d'import du module Impôt sur le revenu s'appelle « Importer une déclaration ou un avis d'impôt (PDF)… » (le menu Fichier porte le même libellé et mène au même chemin) ; la déclaration n'est plus « menu Fichier seul, crée un nouveau foyer » : elle complète le foyer ouvert. Les lignes « Déclaration » et « Avis d'impôt » du tableau des imports (§ « Libellés d'import » ci-dessus) se lisent donc comme une seule ligne, « Déclaration ou avis d'impôt », barre du module Impôt sur le revenu ; l'ancien libellé « déclaration PDF… » n'existe plus.
