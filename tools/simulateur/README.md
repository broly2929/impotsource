# tools/simulateur — campagne différentielle contre le simulateur officiel

Outil de développement du jalon J8 : il interroge le simulateur officiel de l'impôt sur le revenu (millésime revenus 2025 / imposition 2026,
« modèle complet ») pour des **foyers fictifs** décrits en cases de la déclaration 2042 et écrit un golden par foyer
(`tests/ImpotSource.Core.Tests/Golden/2025/simulateur-j8-<Cas>.json`), rejoué par `GoldenCampagneJ8Tests`.

- **Hors de la solution livrée** : aucun projet .NET, aucune référence depuis `ImpotSource.sln` ni `ImpotSource.Linux.slnf`.
- **Exclu de la CI** : la CI ne construit que la solution ; elle ne lance jamais cet outil (aucun accès réseau pendant les tests).
- **Python 3, bibliothèque standard uniquement** (aucune dépendance à installer). À lancer avec `python3 -I` (mode isolé).

## Fichiers

| Fichier | Rôle |
|---|---|
| `simulateur.py` | Interrogation du simulateur (`interroger`) et affichage des requêtes sans réseau (`requete`). |
| `generer_aleatoires.py` | Générateur des foyers aléatoires (graine fixe 20261128, consignée dans le fichier produit). |
| `foyers/types.json` | 30 foyers types réalistes combinant plusieurs jalons. |
| `foyers/bornes.json` | Foyers aux bornes (tranches, décote, plafonnement du QF, 157 bis, micro-foncier, 4BC, seuil de 61 €, CEHR, CDHR, plafonnement global…). |
| `foyers/aleatoires.json` | 20 foyers tirés au hasard (produit par `generer_aleatoires.py`, versionné : c'est lui qui fait foi). |
| `foyers/verifications.json` | Cas ouverts de `docs/fiscal/a-verifier-simulateur.md` soumis au simulateur. |

Les jeux de foyers sont écrits **avant** toute interrogation ; `GoldenCampagneJ8Tests` vérifie que chaque golden reprend exactement la saisie d'un foyer du jeu.

## Format d'un foyer

```json
{ "FoyerFictif": true, "Cas": "T01", "Categorie": "type", "Description": "…",
  "Saisie": { "Situation": "C", "0DA": 1990, "1AJ": 32000, "8HV": 2100 } }
```

- `Situation` : M, O, C, D ou V. Les autres clés sont des codes de case (`0DA`, `1AJ`, `6NS`, `7UF`, `8HV`…) : entiers positifs ou nuls, ou `true`
  pour une case à cocher (`0BT`, `0AL`, `0AP`, `0AF`, `2OP`, `6QR`, `7DQ`, `7DG`).
- `6PS`, `6PT`, `6PU` (plafonds d'épargne retraite) sont envoyés comme le formulaire : `APS=0&BPS=<montant>&CPS=0&DPS=0`.
- L'année de naissance (`0DA`, `0DB`) est toujours saisie (le simulateur compte un déclarant sans année de naissance comme âgé de plus de 65 ans, V74).
- `RefusAdmis: true` : le simulateur peut refuser la saisie (« Calcul impossible ») ; le golden porte alors `Refus` et le moteur doit refuser aussi.

## Usage

```bash
python3 -I tools/simulateur/simulateur.py requete tools/simulateur/foyers/types.json --cas T01      # requête, sans réseau
python3 -I tools/simulateur/simulateur.py interroger tools/simulateur/foyers/*.json --date 2026-11-28
python3 -I tools/simulateur/generer_aleatoires.py --graine 20261128 --nombre 20
```

Un golden existant n'est jamais réécrit (millésime figé) ; `--remplacer` n'est admis que pour un golden non encore commité.

## Politesse réseau

- une requête à la fois (aucun parallélisme), **au moins 2 s** entre deux requêtes ;
- arrêt au **premier code HTTP différent de 200** (code de sortie 3) ;
- agent utilisateur explicite et générique, `ImpotSource-simulateur-golden/1.0 (outil de test, foyers fictifs)` (nom de l'outil et version, constantes `AGENT` et `VERSION` de `simulateur.py`) ; aucune donnée personnelle envoyée ni dans l'en-tête ni dans la requête (foyers fictifs uniquement).

## Golden produit

Le golden reprend la saisie, la requête POST exacte (`Requete`), **tous les champs nommés** de la page de résultat (`Resultat`, valeurs numériques),
leur libellé quand la page en affiche un (`Libelles`), les messages sur la CDHR (`Messages`), les champs marqués d'un astérisque par le simulateur
(`Marques`) et la source (URL, date de consultation, saisie, principaux résultats). Les champs sans libellé proviennent du formulaire caché de la fiche
de calcul du taux de prélèvement (`taux_pas.php`) ou du bloc de régularisation ; leur correspondance avec le moteur est documentée dans
`GoldenCampagneJ8Tests` et `docs/fiscal/campagne-j8.md`.

## Campagne J9 (optimiseur)

- `foyers/optimiseur.json` : 21 foyers fictifs, chacun étant la saisie en cases d'une variante de l'optimiseur (situation saisie, variante de levier, point d'effet
  marginal). Champs supplémentaires : `Base` (cas de la situation saisie), `Variante` (identifiant de l'optimiseur ou `marginal:DONS:+N`, `marginal:PER1:+N`),
  `Alternatives` (données fournies à l'optimiseur pour ses leviers). `JeuFoyersSimulateurTests` vérifie que chaque foyer est exactement la sortie de l'optimiseur.
- `interroger` accepte `--prefixe` (défaut `simulateur-j8-`) et `--campagne` (défaut `campagne J8, docs/fiscal/campagne-j8.md`) ; le comportement par défaut est inchangé.

```bash
python3 -I tools/simulateur/simulateur.py interroger tools/simulateur/foyers/optimiseur.json --prefixe simulateur-j9- --campagne "campagne J9, docs/fiscal/campagne-j9.md" --date 2026-11-28
```
