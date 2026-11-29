# Campagne J9 — variantes de l'optimiseur contre le simulateur officiel (revenus 2025 / imposition 2026)

_Campagne du 2026-11-28. Décision : D24 (`docs/decisions.md`). Document incrémental._

## 1. Méthode

- **Source** : simulateur officiel « Calcul de l'impôt 2026 sur les revenus 2025, modèle complet »
  (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm), consulté le 2026-11-28, mêmes politesse réseau et outil que J8 (`tools/simulateur/simulateur.py interroger … --prefixe simulateur-j9- --campagne "campagne J9, docs/fiscal/campagne-j9.md"`).
- **Jeu de foyers écrit avant interrogation** : `tools/simulateur/foyers/optimiseur.json`, 21 foyers fictifs, chacun étant exactement la saisie en cases d'une variante
  (ou d'un point d'effet marginal) de l'optimiseur ; champs `Base`, `Variante`, `Alternatives`. `JeuFoyersSimulateurTests` vérifie cette exactitude.
- **Golden** : `tests/ImpotSource.Core.Tests/Golden/2025/simulateur-j9-OPT*.json` (21, dont un refus), non modifiés.
- **Deux niveaux de comparaison, sans tolérance** :
  1. moteur : `GoldenCampagneJ8Tests` rejoue aussi les golden J9 (tous les champs, champs absents, refus) ;
  2. optimiseur : `GoldenOptimiseurTests` lance l'optimiseur sur la situation saisie (« Base ») et compare la variante ou le point marginal à IINETIR (impôt net),
     NAPCRP / PSNET (prélèvements sociaux dus, seuil de mise en recouvrement), REVKIRE, RASTXFOYER, IINET − IREST (total payé) et à l'écart avec la situation saisie.

## 2. Foyers

| Foyers | Levier | Cas Vxx |
|---|---|---|
| OPT1a à OPT1c | frais réels (6 000 changent le résultat, 3 000 non) | V93 |
| OPT2a à OPT2d | 2OP contre PFU, revenu élevé et faible | V93 |
| OPT3a à OPT3d | micro-foncier contre réel ; micro à 16 000 refusé | V93 |
| OPT4a à OPT4c | dons 7UF jusqu'au plafond de 10 800 | V90 |
| OPT5a à OPT5c | PER 6NS jusqu'à 6PS | V91 |
| OPT6a à OPT6d | quatre leviers sur un couple | V92 |

## 3. Résultats

- **Aucune divergence** : les 21 golden sont égaux au moteur sur tous les champs et à l'optimiseur sur impôt net, prélèvements sociaux, RFR, taux de foyer, total et écart.
- Les tests sont rouges sous une altération temporaire du moteur (impôt net + 1 €)  : golden en écart au niveau moteur (IINETIR simulateur 3 904, moteur 3 905), attendu 9 004 / obtenu 9 005 au niveau optimiseur ; l'altération est annulée.
- Les décomptes J8 (123 golden) sont inchangés.

## 4. Refus

OPT3d : « LE MONTANT PORTE LIGNE 4BE NE PEUT DEPASSER 15000 E » ; le moteur refuse la saisie et l'optimiseur marque la variante `FONC:micro` non calculable (`Calculable = false`, message du moteur).

## 5. Cas restés ouverts

V94 (plafond des dons avec excédent de 7UD / 7UQ) et V95 (PER avec reliquats et 6QR) : foyers à soumettre ultérieurement (`a-verifier-simulateur.md`).
