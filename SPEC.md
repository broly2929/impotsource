# SPEC — ImpotSource

Référence fonctionnelle unique du projet. Toute évolution de périmètre passe par une entrée datée dans
`docs/decisions.md`, puis par une modification incrémentale de ce document.

## 1. Objet et mention légale

ImpotSource est un simulateur et optimiseur de l'impôt sur le revenu français (IR), prélèvement à la source
compris. C'est un client lourd Windows (C# / .NET 10 LTS, WPF), 100 % local, sous licence MIT.

> **Simulation indicative, sans valeur de conseil ; seul l'avis d'imposition fait foi.**

Cette mention figure dans l'application (écran d'accueil, récapitulatif, exports PDF) et dans la documentation.

## 2. Périmètre

### Millésimes (D1)
- **v1 — millésime pivot : revenus 2025 / imposition 2026.**
- Revenus 2024 / imposition 2025 ajoutés ensuite.
- Un millésime publié est figé (paramètres et golden).

### Revenus couverts en v1 (D3)
- Traitements et salaires ;
- pensions et retraites ;
- revenus de capitaux mobiliers ;
- plus-values mobilières ;
- revenus fonciers en micro-foncier ;
- revenus fonciers au régime réel : **saisie du résultat de la déclaration 2044** (pas de calcul de la 2044).
- Revenus des indépendants : **hors v1**.

### Micro-BIC / BNC et LMNP (D4)
- Prévus en **v2** ; cadrage en cours (**D10 ouverte**).

### Cases de la déclaration 2042
Les numéros de cases ne figurent pas encore dans ce document : ils y entreront jalon par jalon, après
vérification sur les formulaires et notices officiels du millésime.

## 3. Architecture

| Projet | Rôle | Références autorisées |
|---|---|---|
| `ImpotSource.Core` | Moteur de calcul pur | aucune |
| `ImpotSource.Regles` | Paramètres fiscaux par millésime, sourcés | Core |
| `ImpotSource.Optimiseur` | Recherche de variantes ; appelle le moteur, aucune règle propre | Core, Regles |
| `ImpotSource.App` | Interface WPF (net10.0-windows) | Core, Regles, Optimiseur |

Contraintes vérifiées par `tests/ImpotSource.Architecture.Tests` et par l'analyseur d'API bannies :
- Core : aucune dépendance vers Regles, Optimiseur, App, `System.Windows`, `System.Net`, `System.IO` ;
  pas de `DateTime.Now`, pas de culture implicite ; montants en `decimal` (D12), jamais `double`/`float`.
- Regles : aucune dépendance vers Optimiseur ni App.
- Aucun projet hors App ne dépend de `System.Net` (application 100 % locale).

**Trace** : chaque calcul produit une trace ordonnée de lignes (libellé, montant, référence CGI/BOFiP).

## 4. Jalons (D2)

| Jalon | Contenu | Références |
|---|---|---|
| J0 | Socle : solution, tests d'architecture, garde des données, CI, agents, documentation | — |
| J1 | Barème progressif | CGI art. 197 I-1 |
| J2 | Quotient familial et plafonnement | CGI art. 194, 195, 197 I-2 |
| J3 | Décote, contribution exceptionnelle et contribution différentielle sur les hauts revenus (D15) | CGI art. 197 I-4, 223 sexies, 224 |
| J4 | Abattements et déductions | CGI art. 83 3°, 158 5 a, 154 quinquies, 156 II, 163 quatervicies |
| J5 | Revenus catégoriels, PFU, revenu fiscal de référence, prélèvements sociaux | CGI art. 79, 158, 200 A, 32, 1417 IV |
| J6 | Réductions et crédits d'impôt | CGI art. 200, 199 sexdecies, 200 quater B, 199 quater F, 200-0 A |
| J7 | Prélèvement à la source | CGI art. 204 A à 204 N |
| J8 | Golden contre le simulateur officiel impots.gouv.fr | — |
| J9 | Optimiseur : moteur appelé sur des variantes, aucune règle propre | — |
| J10 | Interface WPF | — |

- **Golden dès J1** : chaque jalon fiscal ajoute des cas golden (foyers fictifs ou exemples officiels).
- Chaque paramètre : valeur, millésime, article CGI ou référence BOFiP, date de vérification.

## 5. Saisie (D8)

- Saisie par écrans : **foyer**, **revenus**, **charges**, **réductions et crédits**, **PAS**, **récapitulatif**.
- **Panneau de résultat permanent**, recalculé à chaque modification de champ.
- **Préremplissage depuis l'avis N-1** (saisie manuelle en v1, voir D7).
- **Fiche de report case par case** pour la déclaration en ligne.
- **Export PDF local** (aucun envoi réseau), portant la mention légale.

### Import de l'avis (D7)
- v1 : saisie manuelle des éléments de l'avis.
- v1.x : import local d'un PDF d'avis (traitement en local uniquement, aucun envoi).

## 6. Mode vérification (D8)

Comparaison de trois sources pour un même foyer : **déclaration préremplie**, **récapitulatif de la déclaration**,
**avis d'imposition**. Tolérance : **0 €**. Tout écart est signalé avec la ligne de trace concernée.

Pendant le développement : toute divergence avec le simulateur officiel est un bug bloquant jusqu'à son
explication dans `docs/decisions.md`.

## 7. Données et sécurité (D5, D6)

- **Aucune donnée utilisateur dans git.** Golden uniquement sur foyers fictifs ou exemples officiels, marqués
  `"FoyerFictif": true` ; contrôle par `tools/garde-donnees.sh` (hook pre-commit et CI).
- Dossiers utilisateur stockés dans `%LOCALAPPDATA%\ImpotSource` (extension `.impotsource`).
- **Chiffrement local DPAPI par défaut** (compte Windows) ; **mot de passe en option**.
- Aucune communication réseau, aucune télémétrie.

## 8. Distribution (D9)

- Exécutable autonome (self-contained), **signé**, publié sur **GitHub Releases**.
- **Pas de mise à jour automatique.**

## 9. Agents et CI

- Agents Claude Code (`.claude/agents/`) : verificateur-fiscal → dev → validateur → reviewer → commit + push
  vers le dépôt d'archive ; debugger sur anomalie. Détails dans `CLAUDE.md`.
- **CI** (`.github/workflows/ci.yml`) : **uniquement sur push vers `main` du dépôt impotsource** (clôture de
  journée), Windows : build et tests de la solution complète en Release, garde des données, contrôle des
  licences NuGet. **Rien sur le dépôt d'archive.**

## 10. Hors périmètre

- Revenus des indépendants en v1 ; micro-BIC/BNC et LMNP avant v2 (D4, D10).
- Calcul de la déclaration 2044 (seul son résultat est saisi).
- Télédéclaration, envoi de données à l'administration ou à un tiers.
- Conseil fiscal personnalisé.
- Mise à jour automatique, télémétrie, synchronisation en ligne.
- Applications mobiles ou web, autres systèmes d'exploitation que Windows pour l'application.
