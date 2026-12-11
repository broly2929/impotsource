#!/usr/bin/env python3
"""Interrogation du simulateur officiel impots.gouv.fr et écriture de golden (campagne J8).

Outil de développement, hors de la solution livrée et exclu de la CI (voir README.md). Bibliothèque standard Python 3 uniquement.

Usage :
    python3 -I tools/simulateur/simulateur.py interroger tools/simulateur/foyers/types.json [--cas T01 ...] [--sortie DOSSIER] [--remplacer]
    python3 -I tools/simulateur/simulateur.py interroger tools/simulateur/foyers/millesime-2024.json --millesime 2024 --prefixe simulateur-j52- --campagne "campagne J52, …"
    python3 -I tools/simulateur/simulateur.py requete tools/simulateur/foyers/types.json --cas T01   (affiche la requête, sans réseau)

Politesse réseau : une requête à la fois, au moins 2 s entre deux requêtes, arrêt au premier code HTTP différent de 200.
"""

import argparse
import datetime
import html
import json
import re
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
from decimal import Decimal, InvalidOperation
from pathlib import Path

# Paramètres par millésime des revenus (clé : année des revenus). 2025 est le comportement historique, inchangé.
MILLESIMES = {
    2025: {
        "url_calcul": "https://simulateur-ir-ifi.impots.gouv.fr/cgi-bin/calc-2026.cgi",
        "url_formulaire": "https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm",
        "url_fiche_taux": "https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/taux/taux_pas.php",
        "millesime": "revenus 2025 / imposition 2026",
        "titre": "Calcul de l'impôt 2026 sur les revenus 2025, modèle complet",
        "sortie": "2025",
    },
    2024: {
        "url_calcul": "https://simulateur-ir-ifi.impots.gouv.fr/cgi-bin/calc-2025.cgi",
        "url_formulaire": "https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2025/complet/index.htm",
        "url_fiche_taux": "https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2025/taux/taux_pas.php",
        "millesime": "revenus 2024 / imposition 2025",
        "titre": "Calcul de l'impôt 2025 sur les revenus 2024",
        "sortie": "2024",
    },
}
URL_CALCUL = MILLESIMES[2025]["url_calcul"]
URL_FORMULAIRE = MILLESIMES[2025]["url_formulaire"]
URL_FICHE_TAUX = MILLESIMES[2025]["url_fiche_taux"]
MILLESIME = MILLESIMES[2025]["millesime"]
INTERVALLE_MINIMAL_S = 2.0
VERSION = "1.0"
AGENT = f"ImpotSource-simulateur-golden/{VERSION} (outil de test, foyers fictifs)"

RACINE = Path(__file__).resolve().parents[2]
SORTIE_DEFAUT = RACINE / "tests" / "ImpotSource.Core.Tests" / "Golden" / "2025"
PREFIXE_DEFAUT = "simulateur-j8-"
CAMPAGNE_DEFAUT = "campagne J8, docs/fiscal/campagne-j8.md"

# Situation de famille du formulaire (radio pre_situation_famille).
SITUATIONS = {"M", "O", "C", "D", "V"}

# Cases à cocher du simulateur (valeur 1 envoyée si cochée).
CASES_A_COCHER = {"0BT", "0AP", "0AF", "0AS", "0AW", "0AL", "0AN", "0AG", "2OP", "6QR", "7DQ", "7DG"}

# Plafonds d'épargne retraite : le formulaire envoie quatre champs par case (A, B, C, D) ; seul B porte le montant (calc_complet.js, check16).
PLAFONDS_PER = {"6PS": "PS", "6PT": "PT", "6PU": "PU"}

# Codes de case admis dans une saisie (lettres et chiffres du formulaire). Toute autre clé est refusée.
MOTIF_CASE = re.compile(r"^[0-9][A-Z0-9]{2}$")

# Champs cachés de la page de résultat qui ne sont pas des résultats (formulaire de téléchargement PDF).
CHAMPS_IGNORES = {"Annee", "Type"}


class ErreurOutil(Exception):
    pass


def lire_foyers(fichier):
    with open(fichier, encoding="utf-8") as f:
        donnees = json.load(f)
    foyers = donnees["Foyers"]
    vus = set()
    for foyer in foyers:
        if foyer.get("FoyerFictif") is not True:
            raise ErreurOutil(f"{fichier} : foyer {foyer.get('Cas')} sans \"FoyerFictif\": true")
        cas = foyer["Cas"]
        if not re.fullmatch(r"[A-Za-z0-9]+", cas):
            raise ErreurOutil(f"{fichier} : identifiant de cas invalide « {cas} »")
        if cas in vus:
            raise ErreurOutil(f"{fichier} : cas en double « {cas} »")
        vus.add(cas)
        corps(foyer["Saisie"])  # contrôle de la saisie avant tout envoi
    return donnees, foyers


def corps(saisie):
    """Construit le corps de la requête POST (ordre : situation, résidence, cases dans l'ordre de la saisie)."""
    situation = saisie.get("Situation")
    if situation not in SITUATIONS:
        raise ErreurOutil(f"situation de famille invalide : {situation!r}")
    champs = [("pre_situation_famille", situation), ("pre_situation_residence", "M")]
    for cle, valeur in saisie.items():
        if cle == "Situation":
            continue
        if not MOTIF_CASE.fullmatch(cle):
            raise ErreurOutil(f"case inconnue : {cle!r}")
        if cle in CASES_A_COCHER:
            if valeur is not True:
                raise ErreurOutil(f"case à cocher {cle} : seule la valeur true est admise")
            champs.append((cle, "1"))
            continue
        if isinstance(valeur, bool) or not isinstance(valeur, int) or valeur < 0:
            raise ErreurOutil(f"case {cle} : entier positif ou nul attendu, reçu {valeur!r}")
        if cle in PLAFONDS_PER:
            suffixe = PLAFONDS_PER[cle]
            champs += [("A" + suffixe, "0"), ("B" + suffixe, str(valeur)), ("C" + suffixe, "0"), ("D" + suffixe, "0")]
        else:
            champs.append((cle, str(valeur)))
    return urllib.parse.urlencode(champs)


def saisie_lisible(saisie):
    morceaux = [f"situation {saisie['Situation']}"]
    for cle, valeur in saisie.items():
        if cle == "Situation":
            continue
        morceaux.append(f"{cle} cochée" if valeur is True else f"{cle} {valeur}")
    return ", ".join(morceaux)


class Client:
    def __init__(self, url_calcul=URL_CALCUL):
        self.url_calcul = url_calcul
        self.derniere = None

    def poster(self, donnees):
        if self.derniere is not None:
            attente = INTERVALLE_MINIMAL_S - (time.monotonic() - self.derniere)
            if attente > 0:
                time.sleep(attente)
        requete = urllib.request.Request(self.url_calcul, data=donnees.encode("ascii"), method="POST", headers={"User-Agent": AGENT})
        try:
            with urllib.request.urlopen(requete, timeout=60) as reponse:
                statut = reponse.status
                contenu = reponse.read()
        except urllib.error.HTTPError as e:
            raise ErreurOutil(f"code HTTP anormal {e.code} : arrêt de la campagne") from e
        finally:
            self.derniere = time.monotonic()
        if statut != 200:
            raise ErreurOutil(f"code HTTP anormal {statut} : arrêt de la campagne")
        return contenu.decode("latin-1")


def nombre(texte):
    t = texte.strip().replace("\xa0", "").replace(" ", "")
    if t == "":
        return None
    try:
        return Decimal(t)
    except InvalidOperation:
        return None


def texte_brut(fragment):
    t = re.sub(r"(?is)<script.*?</script>", " ", fragment)
    t = html.unescape(re.sub(r"<[^>]*>", " ", t))
    return re.sub(r"\s+", " ", t).strip()


def extraire(page):
    """Résultat complet : tous les champs cachés nommés de la page (valeur numérique) et leur libellé (texte de la ligne du tableau)."""
    refus = None
    m = re.search(r"Calcul impossible(.*?)(?:Simulation r|$)", page, re.S)
    if m:
        refus = [texte_brut(x) for x in re.split(r"&bull;|•", m.group(1))[1:]]
        refus = [r for r in refus if r]
    libelles = {}
    for ligne in re.finditer(r"<tr>(.*?)</tr>", page, re.S | re.I):
        for champ in re.finditer(r"name=['\"]([A-Za-z0-9_]+)['\"] value=['\"]([^'\"]*)", ligne.group(1)):
            libelles.setdefault(champ.group(1), texte_brut(ligne.group(1))[:200])
    valeurs = {}
    marques = set()
    for champ in re.finditer(r"name=['\"]([A-Za-z0-9_]+)['\"] value=['\"]([^'\"]*)['\"]", page):
        nom, brut = champ.group(1), champ.group(2)
        if nom in CHAMPS_IGNORES:
            continue
        if brut.strip().startswith("*"):
            # Renvoi de note du simulateur (astérisque devant le montant) : conservé dans « Marques ».
            marques.add(nom)
            brut = brut.strip()[1:]
        valeur = nombre(brut)
        if valeur is None:
            raise ErreurOutil(f"champ {nom} : valeur non numérique {brut!r}")
        if nom in valeurs and valeurs[nom] != valeur:
            raise ErreurOutil(f"champ {nom} : deux valeurs différentes ({valeurs[nom]} et {valeur})")
        valeurs[nom] = valeur
    messages = []
    for motif in (r"(Compte tenu des [^<]*?contribution diff[^<]*?\.)", r"(vous n'[^<]*?redevable[^<]*?\.)"):
        for x in re.finditer(motif, html.unescape(page), re.S | re.I):
            messages.append(re.sub(r"\s+", " ", x.group(1)).strip())
    return valeurs, {k: v for k, v in libelles.items() if k in valeurs}, refus, sorted(set(messages)), sorted(marques)


def json_nombre(d):
    return int(d) if d == d.to_integral_value() else float(str(d))


def golden(foyer, origine, valeurs, libelles, refus, messages, marques, date, campagne=CAMPAGNE_DEFAUT, millesime=2025):
    cfg = MILLESIMES[millesime]
    saisie = foyer["Saisie"]
    cas = foyer["Cas"]
    if refus:
        resultats = "refus « Calcul impossible » : " + " ; ".join(refus)
    else:
        cles = ["NBPT", "RNICOL", "IDRS2", "IAVIM", "IINETIR", "REVKIRE", "RASTXFOYER"]
        resultats = ", ".join(f"{k} {json_nombre(valeurs[k])}" for k in cles if k in valeurs)
    source = (
        f"Simulateur officiel « {cfg['titre']} », {cfg['url_formulaire']} "
        f"(requête {cfg['url_calcul']} ; fiche de calcul du taux : {cfg['url_fiche_taux']}), consulté le {date} : saisie : {saisie_lisible(saisie)} ; "
        f"résultats : {resultats} (cas {cas}, {campagne})"
    )
    sortie = {
        "FoyerFictif": True,
        "Millesime": cfg["millesime"],
        "Cas": cas,
        "Campagne": identifiant_campagne(campagne),
        "Categorie": foyer["Categorie"],
        "Description": foyer["Description"],
        "JeuDeFoyers": origine,
        "Saisie": saisie,
        "Requete": corps(saisie),
    }
    # Champs facultatifs des jeux de foyers de l'optimiseur (J9) : situation de départ, variante et alternatives saisies.
    for cle in ("Base", "Variante", "Alternatives"):
        if cle in foyer:
            sortie[cle] = foyer[cle]
    if refus:
        sortie["Refus"] = refus
    else:
        sortie["Resultat"] = {k: json_nombre(v) for k, v in sorted(valeurs.items())}
        sortie["Libelles"] = dict(sorted(libelles.items()))
        sortie["Messages"] = messages
        sortie["Marques"] = marques
    sortie["Source"] = source
    return sortie


def identifiant_campagne(campagne):
    """Identifiant court de la campagne (« J8 » pour « campagne J8, docs/fiscal/campagne-j8.md »)."""
    trouve = re.match(r"campagne (\S+?)(?:,|\s|$)", campagne)
    if not trouve:
        raise ErreurOutil(f"mention de campagne invalide (attendu « campagne Jn, … ») : {campagne!r}")
    return trouve.group(1)


def nom_fichier(cas, prefixe=PREFIXE_DEFAUT):
    return f"{prefixe}{cas}.json"


def interroger(args):
    date = args.date or datetime.date.today().isoformat()
    if not re.fullmatch(r"\d{4}-\d{2}-\d{2}", date):
        raise ErreurOutil("date de consultation attendue au format AAAA-MM-JJ")
    identifiant_campagne(args.campagne)
    if not re.fullmatch(r"simulateur-[a-z0-9]+-", args.prefixe):
        raise ErreurOutil(f"préfixe invalide (attendu « simulateur-<campagne>- ») : {args.prefixe!r}")
    cfg = MILLESIMES[args.millesime]
    sortie = Path(args.sortie) if args.sortie else RACINE / "tests" / "ImpotSource.Core.Tests" / "Golden" / cfg["sortie"]
    if not sortie.is_dir():
        raise ErreurOutil(f"dossier de sortie introuvable : {sortie}")
    client = Client(cfg["url_calcul"])
    total = 0
    for fichier in args.fichiers:
        _, foyers = lire_foyers(fichier)
        origine = Path(fichier).resolve().relative_to(RACINE).as_posix()
        for foyer in foyers:
            if args.cas and foyer["Cas"] not in args.cas:
                continue
            cible = sortie / nom_fichier(foyer["Cas"], args.prefixe)
            if cible.exists() and not args.remplacer:
                print(f"{foyer['Cas']} : golden déjà présent, ignoré ({cible.name})")
                continue
            page = client.poster(corps(foyer["Saisie"]))
            valeurs, libelles, refus, messages, marques = extraire(page)
            if refus and not foyer.get("RefusAdmis"):
                raise ErreurOutil(f"{foyer['Cas']} : refus inattendu du simulateur : {refus}")
            if not refus and "NBPT" not in valeurs:
                raise ErreurOutil(f"{foyer['Cas']} : page de résultat sans nombre de parts (NBPT)")
            contenu = golden(foyer, origine, valeurs, libelles, refus, messages, marques, date, args.campagne, args.millesime)
            with open(cible, "w", encoding="utf-8", newline="\n") as f:
                json.dump(contenu, f, ensure_ascii=False, indent=2)
                f.write("\n")
            total += 1
            etat = "REFUS " + "; ".join(refus) if refus else contenu["Source"].split("résultats : ")[1][:120]
            print(f"{foyer['Cas']} : {etat}", flush=True)
    print(f"{total} golden écrit(s)")


def requete(args):
    for fichier in args.fichiers:
        _, foyers = lire_foyers(fichier)
        for foyer in foyers:
            if not args.cas or foyer["Cas"] in args.cas:
                print(f"{foyer['Cas']}\t{corps(foyer['Saisie'])}")


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sp = p.add_subparsers(dest="commande", required=True)
    i = sp.add_parser("interroger", help="interroge le simulateur et écrit les golden")
    i.add_argument("fichiers", nargs="+")
    i.add_argument("--cas", nargs="*")
    i.add_argument("--millesime", type=int, choices=sorted(MILLESIMES), default=2025, help="année des revenus (2025 par défaut ; 2024 : simulateur calc-2025)")
    i.add_argument("--sortie", default=None, help="dossier de sortie (défaut : Golden/<millésime> des tests du Core)")
    i.add_argument("--date", help="date de consultation (AAAA-MM-JJ), par défaut la date du jour")
    i.add_argument("--prefixe", default=PREFIXE_DEFAUT, help=f"préfixe des fichiers golden (défaut {PREFIXE_DEFAUT})")
    i.add_argument("--campagne", default=CAMPAGNE_DEFAUT, help=f"mention de campagne portée par la source du golden (défaut « {CAMPAGNE_DEFAUT} »)")
    i.add_argument("--remplacer", action="store_true", help="réécrit un golden existant (interdit pour un millésime publié)")
    i.set_defaults(fonction=interroger)
    r = sp.add_parser("requete", help="affiche la requête de chaque foyer, sans réseau")
    r.add_argument("fichiers", nargs="+")
    r.add_argument("--cas", nargs="*")
    r.set_defaults(fonction=requete)
    args = p.parse_args()
    try:
        args.fonction(args)
    except ErreurOutil as e:
        print(f"simulateur : ERREUR — {e}", file=sys.stderr)
        sys.exit(3)


if __name__ == "__main__":
    main()
