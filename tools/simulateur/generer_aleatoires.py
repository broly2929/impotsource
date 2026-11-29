#!/usr/bin/env python3
"""Générateur des foyers aléatoires de la campagne J8 (graine fixe, consignée dans le fichier produit).

Usage : python3 -I tools/simulateur/generer_aleatoires.py [--graine 20261128] [--nombre 20] [--sortie tools/simulateur/foyers/aleatoires.json]

Les foyers sont fictifs, tirés dans des plages réalistes et limités aux cases que le moteur modélise (v1). Le générateur n'utilise que
random.Random(graine) (algorithme Mersenne Twister de la bibliothèque standard) : même graine, même jeu de foyers. Le fichier produit est
versionné : c'est lui, et non le générateur, qui fait foi pour les golden.
"""

import argparse
import json
import random
from pathlib import Path

GRAINE_DEFAUT = 20261128
SORTIE_DEFAUT = Path(__file__).resolve().parent / "foyers" / "aleatoires.json"


def arrondi(r, bas, haut, pas):
    return r.randrange(bas, haut + 1, pas)


def foyer(r, numero):
    saisie = {}
    situation = r.choice(["C", "C", "M", "M", "M", "O", "D", "V"])
    saisie["Situation"] = situation
    couple = situation in ("M", "O")
    saisie["0DA"] = r.randint(1945, 2002)
    if couple:
        saisie["0DB"] = min(2003, max(1945, saisie["0DA"] + r.randint(-5, 5)))
    jeune = saisie["0DA"] >= 1975
    enfants = r.choice([0, 0, 1, 2, 2, 3]) if jeune else r.choice([0, 0, 0, 1])
    alternes = 0
    if enfants and not couple and r.random() < 0.3:
        alternes, enfants = enfants, 0
    if enfants:
        saisie["0CF"] = enfants
    if alternes:
        saisie["0CH"] = alternes
    if situation in ("C", "D") and (enfants or alternes) and r.random() < 0.6:
        saisie["0BT"] = True

    declarants = ["A", "B"] if couple else ["A"]
    annees = {"A": saisie["0DA"], "B": saisie.get("0DB")}
    total_activite = 0
    for d in declarants:
        if annees[d] <= 1960:
            saisie[f"1{d}S"] = arrondi(r, 12000, 45000, 10)
            total_activite += saisie[f"1{d}S"]
        elif r.random() < 0.9:
            saisie[f"1{d}J"] = arrondi(r, 15000, 120000, 10)
            total_activite += saisie[f"1{d}J"]
            if r.random() < 0.15:
                saisie[f"1{d}K"] = int(saisie[f"1{d}J"] * r.uniform(0.11, 0.2))
    if r.random() < 0.3:
        saisie["2DC"] = arrondi(r, 200, 20000, 10)
        if r.random() < 0.3:
            saisie["2BH"] = saisie["2DC"]
            saisie["2OP"] = True
    if r.random() < 0.2:
        saisie["2TR"] = arrondi(r, 50, 3000, 1)
    if r.random() < 0.15:
        saisie["3VG"] = arrondi(r, 500, 30000, 1)
    tirage = r.random()
    if tirage < 0.2:
        saisie["4BE"] = arrondi(r, 1000, 15000, 1)
    elif tirage < 0.3:
        saisie["4BA"] = arrondi(r, 1000, 25000, 1)
    if r.random() < 0.2:
        saisie["6NS"] = arrondi(r, 500, 6000, 10)
        saisie["6PS"] = arrondi(r, 4000, 12000, 10)
    if r.random() < 0.35:
        saisie["7UF"] = arrondi(r, 50, 2000, 1)
    if r.random() < 0.15:
        saisie["7UD"] = arrondi(r, 20, 800, 1)
    if r.random() < 0.25:
        saisie["7DB"] = arrondi(r, 500, 10000, 10)
    if enfants and jeune and r.random() < 0.5:
        saisie["7GA"] = arrondi(r, 300, 3500, 10)
    if enfants >= 1 and r.random() < 0.4:
        saisie["7EC"] = 1
    if r.random() < 0.2:
        saisie["7AC"] = arrondi(r, 50, 300, 1)
    if total_activite and r.random() < 0.85:
        saisie["8HV"] = int(total_activite * r.uniform(0.0, 0.12))
    if ("4BE" in saisie or "4BA" in saisie) and r.random() < 0.6:
        saisie["8HW"] = arrondi(r, 0, 1500, 1)
    return {
        "FoyerFictif": True,
        "Cas": f"A{numero:02d}",
        "Categorie": "aleatoire",
        "Description": f"Foyer aléatoire n° {numero}",
        "Saisie": saisie,
    }


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--graine", type=int, default=GRAINE_DEFAUT)
    p.add_argument("--nombre", type=int, default=20)
    p.add_argument("--sortie", default=str(SORTIE_DEFAUT))
    a = p.parse_args()
    r = random.Random(a.graine)
    foyers = [foyer(r, i + 1) for i in range(a.nombre)]
    contenu = {
        "Jeu": f"Campagne J8 : foyers tirés au hasard (graine {a.graine}, générateur tools/simulateur/generer_aleatoires.py)",
        "Millesime": "revenus 2025 / imposition 2026",
        "Graine": a.graine,
        "Foyers": foyers,
    }
    with open(a.sortie, "w", encoding="utf-8", newline="\n") as f:
        f.write(json.dumps(contenu, ensure_ascii=False, indent=1) + "\n")
    print(f"{len(foyers)} foyers écrits dans {a.sortie} (graine {a.graine})")


if __name__ == "__main__":
    main()
