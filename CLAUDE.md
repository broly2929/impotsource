# CLAUDE.md — ImpotSource

## Rôle de Claude Code
Claude Code orchestre le développement d'ImpotSource, simulateur et optimiseur de l'impôt sur le revenu
français (IR) avec prélèvement à la source : client lourd Windows, C# / .NET 10 LTS, WPF, 100 % local,
licence MIT. La référence fonctionnelle unique est **SPEC.md** ; l'état courant est dans **docs/state.md** ;
les décisions sont dans **docs/decisions.md**.

Claude Code découpe le travail jalon par jalon, délègue aux agents de `.claude/agents/`, vérifie leurs
comptes rendus et ne déclare une étape terminée qu'avec les preuves (sorties de commandes).

## Règles absolues
1. **Push uniquement vers `archive`, branche `travail`.** Jamais de push vers `origin`, jamais de branche `main`
   (la publication sur `origin/main` relève de la clôture de journée, voir plus bas).
2. **Aucune donnée fiscale réelle**, même anonymisée, dans le dépôt. Simulateur générique ; golden sur foyers
   fictifs ou exemples officiels uniquement, marqués `"FoyerFictif": true`.
3. **Aucun code ni dépendance GPL, AGPL, LGPL ou CeCILL.** Licences NuGet admises : `tools/licences-autorisees.txt`.
4. **Aucune mention de produit ou de simulateur tiers** dans le dépôt (seul le simulateur officiel impots.gouv.fr est cité).
5. **Tests** : xUnit avec `Assert` natif. **Pas de FluentAssertions** (licence commerciale). Architecture : NetArchTest.Rules (MIT).
6. **Français** pour la documentation, les commits et les messages.
7. **Commits uniquement avec l'adresse noreply GitHub ; garde-donnees refuse tout auteur hors noreply.**
8. **Core est pur** : aucune référence vers les autres projets, pas d'I/O, pas de `DateTime.Now`, pas de culture
   implicite, montants en `decimal` (jamais `double`/`float`). Contrôlé par les tests d'architecture et l'analyseur
   d'API bannies (`src/ImpotSource.Core/BannedSymbols.txt`).

## Cycle des agents
```
verificateur-fiscal → dev (rouge, vert, refactor) → validateur → reviewer → commit + push archive
                         ↑                              │            │
                         └──────────── KO ──────────────┴────────────┘
                         (ou debugger si la cause n'est pas évidente, puis dev)
```
- **verificateur-fiscal** (opus) : fiche sourcée de chaque paramètre ou règle + cas chiffré officiel. Lecture seule.
- **dev** (sonnet) : test → rouge montré → code minimal → vert montré → refactor ; met à jour
  `docs/fiscal/CHANGELOG-FISCAL.md` et `docs/state.md`. Ne pousse jamais.
- **validateur** (haiku) : `dotnet test`, `tools/garde-donnees.sh`, rouge puis vert montrés, sources présentes,
  golden figés inchangés. Verdict OK/KO. N'édite rien.
- **reviewer** (sonnet) : relecture du diff (SPEC, arrondis, decimal, pureté de Core, tests utiles) ; bloquant / non bloquant.
- **debugger** (opus) : sur rouge inattendu, écart golden ou CI KO ; reproduit, isole via la trace, écrit le test de
  capture (édition limitée à `tests/`). Le correctif passe par dev.

Commit (atomique, en français) puis `git push archive travail` uniquement après validateur OK et reviewer sans bloquant.
Après toute retouche consécutive à un KO, le validateur ET le reviewer sont relancés ; aucun commit sans leurs deux derniers verdicts OK.

## Commandes
| Action | Commande |
|---|---|
| Activer le hook (une fois par clone) | `git config core.hooksPath .githooks` |
| Construire (VM Linux) | `dotnet build ImpotSource.Linux.slnf` |
| Tester (VM Linux) | `dotnet test ImpotSource.Linux.slnf` |
| Garde des données | `bash tools/garde-donnees.sh` |
| Licences NuGet | `bash tools/verif-licences.sh` (après restauration ; paquets runtime compris après une publication) |
| Compiler l'App (VM Linux, sans l'exécuter) | `dotnet build src/ImpotSource.App/ImpotSource.App.csproj -p:EnableWindowsTargeting=true` (0 avertissement) |
| Publier l'exe (VM Linux) | `bash tools/publier-exe.sh` |
| Régénérer les PDF fictifs de l'import (D32) | `dotnet run --project tools/pdf-fictif` (depuis la racine du dépôt ; contrôle sans écriture : `dotnet run --project tools/pdf-fictif -- --verifier`) |
| Pousser | `git push archive travail` |

`ImpotSource.Linux.slnf` exclut l'application WPF ; la solution complète `ImpotSource.sln` n'est construite
que sous Windows, par la CI.

## Sources fiscales admises
- Code général des impôts (CGI) sur **Légifrance** ;
- **code de la sécurité sociale** (Légifrance) (D25) ;
- **ordonnance n° 96-50** du 24 janvier 1996 (JO / Légifrance) (D25) ;
- **lois de finances** publiées au Journal officiel ;
- **BOFiP-Impôts** ;
- **brochure pratique IR** (impots.gouv.fr) ;
- **simulateur officiel** de l'impôt sur impots.gouv.fr.

Toute autre source est refusée.

Le simulateur officiel du millésime revenus N est à l'URL
`simulateur-ir-ifi.impots.gouv.fr/calcul_impot/<N+1>/complet/index.htm`. Un résultat de ce simulateur, cité avec son URL
et sa date de consultation, est une source admise pour un golden (foyer fictif, `"FoyerFictif": true`).

## Cas non sourcés
Tout nouveau cas non sourcé par un exemple officiel est inscrit dans `docs/fiscal/a-verifier-simulateur.md` **au moment
où il est codé**, sous un nouveau numéro Vxx, avec un foyer fictif saisissable en cases de la déclaration (revenus en
1AJ, 1AK…, jamais en revenu imposable), le résultat selon la lecture retenue et selon la lecture alternative, et un statut.

## Format d'un paramètre fiscal
Chaque paramètre porte obligatoirement :
- **valeur** ;
- **millésime** (revenus N / imposition N+1) ;
- **référence** : article du CGI (avec alinéa) ou identifiant BOFiP ;
- **date de vérification** (AAAA-MM-JJ).

Forme attendue (gabarit, sans valeur réelle) : `Valeur = … ; Millésime = revenus N / imposition N+1 ;
Référence = CGI art. … | BOFiP BOI-… ; Vérifié le = AAAA-MM-JJ`.

## Principes
- **Un millésime publié est figé** : on n'en modifie jamais les paramètres ni les golden ; une correction passe
  par une entrée dans `docs/decisions.md` et `docs/fiscal/CHANGELOG-FISCAL.md`.
- **Toute divergence avec le simulateur officiel est un bug bloquant** jusqu'à son explication dans `docs/decisions.md`.
- **Module Taxe foncière (D47)** : sans simulateur officiel, toute divergence entre le calcul du module et un exemple officiel, ou entre deux calculs indépendants d'un cas construit,
  est un bug bloquant jusqu'à son explication dans `docs/decisions.md` ; un écart constaté par Broly sur son propre avis, hors dépôt, devient un cas construit fictif équivalent (jamais une copie).
- **Documents modifiés de façon incrémentale** : ajouter ou amender des sections, ne jamais réécrire un document entier.
- Chaque calcul produit une **trace** (libellé, montant, référence).

## Clôture de journée
**Jamais sans demande explicite de Broly.** Sur demande uniquement : fusion vers `main` et publication sur
`origin`, ce qui déclenche la CI (`.github/workflows/ci.yml`).

### Procédure (étapes 2 et 3)
**Étape 2 : contrôles avant publication (arrêt au moindre échec)**
- `git status` propre ; `travail` identique à `archive/travail`.
- `dotnet build` et `dotnet test ImpotSource.Linux.slnf` verts ; `bash tools/garde-donnees.sh` et `bash tools/verif-licences.sh` verts.
- Aucune adresse e-mail autre que la noreply : `git log --format='%ae%n%ce' | sort -u`.
- Aucune donnée personnelle ni secret dans l'arbre : `grep -rniE 'hotmail|password|token|secret|api[_-]?key'` hors `bin`/`obj`, chaque résultat justifié.
- Aucune mention de produit ou simulateur tiers : `grep -rniE 'openfisca|waves|cecill'` ; seules les mentions de licences interdites (CLAUDE.md, decisions.md, tools/, consignes des agents) sont admises.
- Tous les golden portent `"FoyerFictif": true`.

**Étape 3 : un seul commit par jour sur `main`** (voir l'amendement D26 ci-dessous)
- Première clôture (2026-11-28) : `git checkout --orphan main`, index identique à `travail`, commit unique, `git push -u origin main`.
- Clôtures suivantes : `git switch main` ; `git merge --squash travail` ; `git commit` (message « Clôture du AAAA-MM-JJ : … », jalons et hash de `travail` en corps) ; `git push origin main` ; `git switch travail`. Aucune autre branche n'est poussée vers `origin`.
- **Amendement (D26, 2026-11-29) — clôtures suivantes, procédure en vigueur** : `main` est une branche orpheline (première clôture), sans base commune avec `travail`, donc
  `git merge --squash travail` échoue (« unrelated histories ») ; la séquence ci-dessus est remplacée par : le commit de clôture a pour **arbre** celui de `travail` et pour
  **parent** `origin/main` (`git config user.email` = noreply ; `git fetch origin` ; `C=$(git commit-tree "travail^{tree}" -p origin/main -m "Clôture du AAAA-MM-JJ : …" -m "<jalons et hash de travail>")`),
  contrôle de l'adresse **du commit créé** (`git log -1 --format='%ae%n%ce' "$C"` : noreply seulement ; `commit-tree` ne déclenche pas les hooks), `git switch main` puis `git reset --hard "$C"`
  (`main` seule, jamais depuis `travail`), `git diff main travail` vide, `git rev-list --count origin/main..main` = 1, puis `git push origin main` **en fast-forward**, puis `git switch travail`. **Jamais de `--force`.** « Un seul commit » signifie « un commit de plus par jour » sur `main`
  (pas un seul commit au total) ; contrôle avant publication : `origin/main` + 1 commit. CLAUDE.md est modifié sur `travail` et poussé vers `archive` avant la publication.
- **Garde-fous de la séquence D26 (2026-11-29)** : la séquence s'exécute sous `set -e` (shell ou script dédié) ; aucun `git reset --hard "$C"` sans `[ -n "$C" ]`
  vérifié juste avant (un `C` vide ramènerait `main` sur `HEAD`). Forme attendue :
  `set -e ; git fetch origin ; C=$(git commit-tree "travail^{tree}" -p origin/main -m "…" -m "…") ; [ -n "$C" ] ; git log -1 --format='%ae%n%ce' "$C" ; git switch main ; [ -n "$C" ] && git reset --hard "$C"`.
- Ensuite : `gh run watch` sur la CI ; en cas d'échec, diagnostic par le debugger consigné dans `docs/state.md`, sans correction dans la foulée.
