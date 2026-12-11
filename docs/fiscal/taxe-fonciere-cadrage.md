# Cadrage du module « Taxe foncière » — jalon J24

Note de cadrage du 2026-12-02. **Aucun code.** Décision proposée : **D47** (en attente de Broly). Aucun amendement de SPEC dans ce jalon : il suivra les arbitrages (§ 9).
Demande d'origine (Broly, backlog du 2026-11-29, point 4) : « taxe foncière, avec les mêmes fonctionnalités que l'IR ». Statut actuel : module « à venir », hors du périmètre
fonctionnel (D40 ; SPEC § 2 « Modules » et § 10). Notes modèles : `lmnp-cadrage.md`, `lmnp-reel-cadrage.md`.

> **ImpotSource simule, il ne conseille pas.** Simulation indicative, sans valeur de conseil ; seul l'avis d'imposition fait foi (SPEC § 1).
> Un module « Taxe foncière » recalculerait un avis à partir de données saisies ; il ne dirait ni s'il faut réclamer, ni quelle démarche engager,
> et ne remplacerait ni le service des impôts fonciers ni l'avis lui-même.

## 1. Objet et périmètre de la vérification

Le cadrage porte sur la **taxe foncière sur les propriétés bâties (TFPB)** due au titre de **2026** (comparaison : 2025), et sur les taxes portées
sur le même avis (taxes additionnelles, taxe d'enlèvement des ordures ménagères). Les propriétés non bâties (TFPNB) et la taxe d'habitation sur les
résidences secondaires ne sont qu'inventoriées (arbitrage 5).

## 2. Règles vérifiées (verificateur-fiscal, 2026-12-02)

**Accès aux sources.** **BOFiP lu** : 31 fiches de la série BOI-IF-TFB, des séries BOI-IF-AUT (TEOM, frais, TSE), BOI-IF-COLOC, BOI-BAREME-000006 et
BOI-RFPI-BASE-20-50, téléchargées par Claude Code depuis bofip.impots.gouv.fr (texte extrait du HTML officiel), conservées **hors dépôt** (`~/bofip/tf`) ;
seules les références entrent dans le dépôt. **Légifrance lu par extraits** (WebFetch : citations de 125 caractères au plus, le reste en résumé) ;
curl est refusé par Légifrance (403). Ce qui a été lu mot à mot et ce qui ne l'a pas été : § 2.9. Toutes les fiches : **vérifiées le 2026-12-02** ;
elles n'entrent au CHANGELOG fiscal qu'au jalon qui les code.

| Réf. | URL (version datée) |
|---|---|
| U1 | BOI-IF-TFB-20 : https://bofip.impots.gouv.fr/doctrine/BOI-IF-TFB-20 (BOI-IF-TFB-20-20121210) |
| U2 | BOI-IF-TFB-20-10 : https://bofip.impots.gouv.fr/doctrine/BOI-IF-TFB-20-10 (-20141223) |
| U3 | BOI-IF-TFB-20-20 : https://bofip.impots.gouv.fr/doctrine/BOI-IF-TFB-20-20 (-20260610) |
| U4 | BOI-IF-TFB-20-20-20 : https://bofip.impots.gouv.fr/doctrine/BOI-IF-TFB-20-20-20 (-20260610) |
| U5 | BOI-IF-TFB-30 : https://bofip.impots.gouv.fr/doctrine/BOI-IF-TFB-30 (-20121210) |
| U6 | CGI art. 1518 bis : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000053544746 (depuis le 2026-02-21, LF 2026 art. 45) |
| U7 | BOI-IF-COLOC et BOI-IF-COLOC-20 : https://bofip.impots.gouv.fr/doctrine/BOI-IF-COLOC-20 (-20220421 ; BOI-IF-COLOC-20210707) |
| U8 | BOI-IF-AUT-70 (TSE) : https://bofip.impots.gouv.fr/doctrine/BOI-IF-AUT-70 (-20240619) |
| U9 | BOI-IF-TFB-10-55 : https://bofip.impots.gouv.fr/doctrine/BOI-IF-TFB-10-55 (-20230627) |
| U10 | CGI art. 1522 : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000041465041 (depuis le 2023-01-01) |
| U11 | BOI-IF-AUT-90-10 (TEOM) : https://bofip.impots.gouv.fr/doctrine/BOI-IF-AUT-90-10 (-20240703) |
| U12 | BOI-IF-AUT-90 : https://bofip.impots.gouv.fr/doctrine/BOI-IF-AUT-90 (-20140527) |
| U13 | CGI art. 1641 : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000053546093 (depuis le 2026-02-21 ; **version 2025 non lue**) |
| U14 | BOI-IF-AUT-40 (frais) : https://bofip.impots.gouv.fr/doctrine/BOI-IF-AUT-40 (-20211220) |
| U15 | CGI art. 1657 : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000051219510 (depuis le 2025-02-16) |
| U16 | CGI art. 1390 : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000046873229 (depuis le 2023-01-01) |
| U17 | BOI-IF-TFB-10-55-10 : https://bofip.impots.gouv.fr/doctrine/BOI-IF-TFB-10-55-10 (-20230627) |
| U18 | CGI art. 1391 : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000046873220 (depuis le 2023-01-01) |
| U19 | BOI-IF-TFB-10-55-20 et -10-55-30 : https://bofip.impots.gouv.fr/doctrine/BOI-IF-TFB-10-55-20 (-20230627) |
| U20 | CGI art. 1391 B : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000046873209 (depuis le 2023-01-01) |
| U21 | BOI-IF-TFB-10-55-40 : https://bofip.impots.gouv.fr/doctrine/BOI-IF-TFB-10-55-40 (-20230627) |
| U22 | CGI art. 1391 B ter : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000044989320 (depuis le 2022-01-01) |
| U23 | BOI-IF-TFB-50-40 (et -50, -50-20, -50-30) : https://bofip.impots.gouv.fr/doctrine/BOI-IF-TFB-50-40 (-20120912 ; -50-20-20201222 ; -50-30-20190109) |
| U24 | BOI-BAREME-000006 : https://bofip.impots.gouv.fr/doctrine/BOI-BAREME-000006 (-20260630) |
| U25 | BOI-IF-TFB-10-60 : https://bofip.impots.gouv.fr/doctrine/BOI-IF-TFB-10-60 (-20211220) |
| U26 | BOI-IF-TFB-40 : https://bofip.impots.gouv.fr/doctrine/BOI-IF-TFB-40 (-20121210) |
| U27 | BOI-IF-TFB-10 et BOI-IF-TFB : https://bofip.impots.gouv.fr/doctrine/BOI-IF-TFB-10 (-20250604 ; BOI-IF-TFB-20120912) |
| U28 | BOI-IF-TFB-20-30 : https://bofip.impots.gouv.fr/doctrine/BOI-IF-TFB-20-30 (-20240619) |
| U29 | BOI-RFPI-BASE-20-50 : https://bofip.impots.gouv.fr/doctrine/BOI-RFPI-BASE-20-50 (-20200506) |
| U30 | CGI art. 39 : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000053542680 (du 2026-02-21 au 2027-01-01) |
| U31 | impots.gouv.fr, page « Simulateurs » : https://www.impots.gouv.fr/simulateurs (consultée le 2026-12-02 ; constat seulement) |
| U32 | impots.gouv.fr, question « Puis-je effectuer une simulation de ma taxe d'habitation ou de ma taxe foncière ? » : https://www.impots.gouv.fr/particulier/questions/puis-je-effectuer-une-simulation-de-ma-taxe-dhabitation-ou-de-ma-taxe-fonciere (modifiée le 2026-07-10 ; constat seulement) |
| U33 | CGI art. 1415 : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000051219169 (depuis le 2025-02-16) |
| U34 | CGI art. 1388 : https://www.legifrance.gouv.fr/codes/article_lc/LEGIARTI000006311555 (depuis le 1980-01-11) |
| U35 | BOI-IF-TFB-10-20 et BOI-IF-TFB-10-30 : https://bofip.impots.gouv.fr/doctrine/BOI-IF-TFB-10-20 (-20190110 ; -10-30-20160706) |

U31 et U32 relèvent d'impots.gouv.fr hors brochure IR et hors simulateur IR : **pas des sources admises** au sens de CLAUDE.md ; elles ne servent qu'au
constat du § 2.8. Deux autres pages d'impots.gouv.fr (explication de la taxe foncière) ont répondu 404 ; elles ne sont pas citées.

### 2.1 Base d'imposition

- **Valeur locative cadastrale (VLC)** : la TFPB est établie d'après la valeur locative cadastrale, déterminée selon les art. 1494 à 1508 (évaluation)
  et 1516 à 1518 B (mise à jour : constatation annuelle art. 1517, actualisation art. 1518, revalorisation forfaitaire art. 1518 bis ; locaux
  professionnels : art. 1518 ter) (CGI art. 1388, U34 ; BOI-IF-TFB-20-20121210 § 1, U1 ; BOI-IF-TFB-20-10-20141223 § 1, U2 ; BOI-IF-TFB-20-20-20260610, U3).
  La VLC d'un bien n'est publiée dans **aucune source admise** : elle est établie par l'administration (option E, § 4).
- **Abattement de 50 %** : base nette (revenu cadastral) = VLC × 50 % ; CGI art. 1388, lu mot à mot : « sous déduction […] de 50 % de son montant en
  considération des frais de gestion, d'assurances, d'amortissement, d'entretien et de réparation » (U34) ; BOI-IF-TFB-30-20121210 § 10 (U5).
  L'abattement s'applique à la VLC actualisée et revalorisée (BOI-IF-TFB-10-55-30-20230627 § 20). Millésime : permanent (TF 2025 et 2026).
- **Coefficient de revalorisation forfaitaire (art. 1518 bis)** : depuis 2018, coefficient = 1 + quotient (différence entre l'IPCH de novembre N-1 et
  celui de novembre N-2, rapportée à celui de novembre N-2), **le quotient n'étant retenu que s'il est positif** (CGI art. 1518 bis, U6, fragments lus mot à
  mot ; BOI-IF-TFB-20-20-20-20260610 § 70, U4). **Valeurs 2025 et 2026 : NON COUVERTES** par une source admise (le texte ne chiffre les coefficients que
  jusqu'en 2017 ; l'IPCH n'est publié sur aucun domaine admis). La LF 2026 (loi n° 2026-103 du 2026-02-19, art. 45 et 106) ne modifie le régime qu'à compter
  de 2027 et pour les locaux industriels et professionnels (U4 § 10, 20 et 70).

### 2.2 Taux et collectivités bénéficiaires

- **Bénéficiaires** : communes et EPCI à fiscalité propre (vote annuel du taux, BOI-IF-COLOC-20-20220421 § 1, U7) ; EPCI sans fiscalité propre
  (syndicats) ; taxes spéciales d'équipement (TSE : produit voté par l'établissement, taux déduit par l'administration, BOI-IF-AUT-70-20240619 § 10 à 60,
  200, 460, U8) ; taxe GEMAPI (CGI art. 1530 bis) ; taxe additionnelle spéciale annuelle d'Île-de-France (CGI art. 1599 quater D)
  (BOI-IF-TFB-10-55-20230627 § 10, U9). Base de la TSE : base communale, arrondie à l'euro (AUT-70 § 160 et 500).
- **Part départementale** : transférée aux communes depuis 2021 (BOI-IF-TFB-10-20250604, U27 ; AUT-70 § 420).
- **Taux d'une commune ou d'un EPCI donné** : publiés dans aucune source admise lue ; ce sont des **données d'entrée**. Taux et base de la GEMAPI et de la
  taxe additionnelle d'Île-de-France, majorations éventuelles : **NON COUVERTS** (BOI-IF-AUT-130 et fiche GEMAPI non lus).
- **TEOM** (art. 1520 et suivants) : base = revenu net servant de base à la TFPB (art. 1388), arrondi à l'euro, 0,50 compté pour 1 ; CGI art. 1522 I, lu
  mot à mot : « La taxe est établie d'après le revenu net servant de base à la taxe foncière, défini par l'article 1388. » (U10). Les abattements des
  art. 1388 bis à 1388 nonies ne s'appliquent pas (BOI-IF-AUT-90-10-20240703 § 320, U11 ; non vu dans l'extrait Légifrance) ; plafonnement facultatif des VL
  d'habitation sur délibération (art. 1522 II ; § 330) ; part incitative possible (§ 340 à 356). Les propriétés temporairement exonérées de TFPB restent
  soumises à la TEOM (§ 80). L'abattement dégressif du maintien (1390 II, 1391 II) ne s'applique pas à la TEOM (BOI-IF-TFB-10-55-30 § 20).

### 2.3 Frais de gestion de la fiscalité directe locale (CGI art. 1641)

| Taxe | Dégrèvement et non-valeurs | Assiette et recouvrement | Total | Source |
|---|---|---|---|---|
| TFPB (commune, EPCI à fiscalité propre) | 2 % | 1 % | 3 % | BOI-IF-AUT-40-20211220 § 210 (U14) ; art. 1641 I-A a et II (U13) |
| GEMAPI | 2 % | 1 % | 3 % | art. 1641 I-A g (résumé de l'outil, U13) ; absent du tableau AUT-40 |
| TSE | 3,6 % | 5,4 % | 9 % | AUT-40 § 20, 190, 210 ; AUT-70 § 530 (U8) |
| Taxe additionnelle spéciale d'Île-de-France | 3,6 % | 4,4 % | 8 % | AUT-40 § 20, 190, 210 (non nommée dans le 1641 lu) |
| Syndicats de communes | 3,6 % | 4,4 % | 8 % | AUT-40 § 210 |
| TEOM | 3,6 % | 4,4 % | 8 % | AUT-90-10 § 410 (U11) ; art. 1641 I-B-1 d |
| TEOM, cinq premières années de la part incitative | 2 % | 1 % | 3 % | AUT-90-10 § 410 ; art. 1641 I-A h |

Millésime : TF 2026 (version de l'art. 1641 en vigueur depuis le 2026-02-21, modifiée par la LF 2026 art. 108, qui viserait la vacance pour les
impositions 2027 d'après le résumé de l'outil). **La version applicable à la TF 2025 n'a pas été lue** ; l'art. 1641 n'a été lu qu'en résumé : à relire
mot à mot avant codage.

**Ajout du 2026-12-02 (J25, relecture mot à mot de l'art. 1641 par le verificateur-fiscal).** Le texte ci-dessus n'est pas réécrit ; il est précisé comme suit.
- **Correction de la ligne « TEOM, cinq premières années de la part incitative »** : le taux réduit de 3 % (2 % + 1 %) porte sur **toute la TEOM, part fixe comprise**, et non sur la seule part incitative
  (art. 1641, I-A, h : « la taxe d'enlèvement des ordures ménagères au titre des cinq premières années au cours desquelles est mise en œuvre la part incitative mentionnée au I de l'article 1522 bis »).
- **Version 2025 de l'art. 1641 lue mot à mot** (version du 2025-02-16 au 2026-02-21, LF 2025 art. 110) : **applicable à la TF 2026** ; la version en vigueur depuis le 2026-02-21 (LF 2026 n° 2026-103 art. 108) ne s'applique
  qu'à compter des impositions établies au titre de 2027 ; **taux identiques** (2 % et 1 %, 3,6 %, 5,4 % réduit à 4,4 % pour les collectivités locales).
- **V134 fermé** (frais de la GEMAPI : 1641, I-A, g, soit 3 % ; taxe additionnelle d'Île-de-France : I-B, 2 et art. 1599 quater D, soit 8 %) et **V136 fermé** (version 2025 lue, identique) : aucun Vxx ouvert pour eux ;
  seuls V132 et V133 sont ouverts (`a-verifier-simulateur.md`, « Cas de D47 »).

### 2.4 Arrondis et seuil de mise en recouvrement

- **Arrondis** : CGI art. 1657, 1 (U15), lu mot à mot : « Les bases de cotisation des impôts directs sont arrondies à l'euro le plus proche » ; « la fraction
  d'euro égale à 0,50 est comptée pour 1 » ; « Les cotisations d'impôts directs de toute nature sont arrondies selon les modalités définies au premier
  alinéa ». BOI-IF-TFB-30-20121210 § 1 (bases) ; AUT-90-10 § 410 ; AUT-70 § 500. **Niveau d'application de l'arrondi** (par collectivité, par ligne de
  l'avis, sur les frais) : **NON COUVERT**, aucun exemple officiel.
- **Seuil de mise en recouvrement : 12 €**, strict (« inférieur à 12 € »), « par article de rôle » ; une cotisation perçue au profit d'un budget autre que celui
  de l'État est « allouée en non-valeurs » (CGI art. **1657, 2**, lu mot à mot, U15). Le 1657, 1 bis (61 €) ne vise que l'impôt sur le revenu. Le BOFiP de la
  TEOM parle d'un seuil « par avis d'imposition » (AUT-90-10 § 410) : **écart de formulation non résolu** (§ 10, point 4).

### 2.5 Exonérations et dégrèvements liés à la personne

**Portée commune** (BOI-IF-TFB-10-55-20230627 § 10 et 20, U9) : s'appliquent à la TFPB des communes et EPCI, à la TSE, à la GEMAPI, à la taxe additionnelle
d'Île-de-France et aux frais de l'art. 1641 afférents ; **ne s'appliquent pas à la TEOM** ni à ses frais. Conditions appréciées au 1er janvier
(BOI-IF-TFB-10-30-20160706 § 10). La condition de cohabitation a été supprimée par la LF 2023 art. 102 (versions du CGI au 2023-01-01).

| Dispositif | Effet | Conditions | Référence |
|---|---|---|---|
| Art. 1390 I | exonération totale, habitation principale | titulaires de l'ASPA ou de l'ASI ; AAH si RFR N-1 ≤ limite 1417 I | CGI 1390 (U16, lu en résumé) ; extension AAH : BOI-IF-TFB-10-55-10-20230627 § 10 et 40 (U17) seulement |
| Art. 1391 I | exonération totale, « immeuble habité par eux » | plus de 75 ans au 1er janvier N (75 ans exactement : non) ; RFR N-1 ≤ limite 1417 I | CGI 1391 (U18, fragments mot à mot) ; BOI-IF-TFB-10-55-20-20230627 (U19) |
| Maintien (1390 II, 1391 II) | exonération les années 1 et 2 ; abattement de 2/3 de la base l'année 3, de 1/3 l'année 4 | perte de l'exonération ; appliqué avant tout autre allègement | CGI 1391 II (mot à mot) ; BOI-IF-TFB-10-55-30-20230627 § 20 à 70 |
| Art. 1391 B | dégrèvement de 100 €, au plus la cotisation ; un par logement | plus de 65 ans et au plus 75 ans au 1er janvier, habitation principale, RFR N-1 ≤ limite 1417 I | CGI 1391 B (U20, fragments) ; BOI-IF-TFB-10-55-40-20230627 § 30, 50, 80, 90 (U21) |
| Art. 1391 B ter | dégrèvement de la cotisation (habitation principale, taxes additionnelles et frais compris, **TEOM exclue**) excédant 50 % du revenu corrigé, réduit de base nette × (taux global N − taux global 2011), réduction non appliquée si inférieure à 15 € ; **sur réclamation** | RFR N-1 ≤ limite 1417 II ; non passible de l'IFI au titre de N-1 | CGI 1391 B ter (U22, fragments) ; BOI-IF-TFB-50-40-20120912 (U23, **obsolète** sur l'ISF, le PERP et la part départementale) |

Points d'attention : 1391 B appliqué d'office en pratique sur le RFR N-2, régularisé ensuite sur le RFR N-1 (BOI-IF-TFB-10-55-40 § 90) ; 1391 B ter : nombre
de parts = somme des parts des redevables et des cohabitants (BOI-IF-TFB-50-40 § 90), cotisation retenue après le 1391 B (§ 110), quote-part de l'occupant
en indivision ; liste des corrections du revenu lue en résumé seulement ; « taux global » après le transfert de la part départementale : **NON COUVERT**.

**Seuils de l'art. 1417** (BOI-BAREME-000006-20260630 § 30, 35, 50, U24 ; métropole, en euros ; « n'excède pas » : limite incluse) :

| Seuil | TF 2025 (revenus 2024) | TF 2026 (revenus 2025) |
|---|---|---|
| 1417 I (1390 AAH, 1391, 1391 B) : 1re part | 12 679 | 12 793 |
| 1417 I : chaque demi-part | 3 386 | 3 416 |
| 1417 I : chaque quart de part | 1 693 | 1 708 |
| 1417 I bis (anciens bénéficiaires, LFR 2014 art. 28) : 1re part | 16 064 | 16 209 |
| 1417 II (1391 B ter) : 1re part | 29 815 | 30 083 |
| 1417 II : 1re demi-part | 6 966 | 7 029 |
| 1417 II : demi-parts suivantes | 5 484 | 5 533 |
| 1417 II : 1er quart | 3 483 | 3 515 |
| 1417 II : quarts suivants | 2 742 | 2 767 |

Outre-mer (Martinique, Guadeloupe, La Réunion ; Guyane, Mayotte) : mêmes fiches, valeurs propres (U24). **Emprunts à l'IR** : RFR de N-1 au sens de
l'art. 1417 IV et nombre de parts (art. 194) ; ni 1417 ni 194 relus sur Légifrance pour ce jalon.

### 2.6 Exonérations liées au bien (inventaire)

- **Constructions nouvelles (art. 1383)** : habitation : exonération des deux années suivant l'achèvement ; la commune peut la limiter (40 à 90 % de la base
  pour sa part), l'EPCI la supprimer pour sa part ; non-habitation : 40 % de la part communale ; condition : déclaration dans les 90 jours
  (BOI-IF-TFB-10-60-20211220, U25 ; BOI-IF-TFB-40-20121210 § 40 et 50, U26). CGI 1383 non lu sur Légifrance.
- **Autres** (BOI-IF-TFB-10-20250604 § 10, U27), une ligne chacune : exonérations permanentes (10-50) ; logements sociaux (10-70, 10-120, 10-125) ; logements
  intermédiaires (10-75) ; prêts aidés ou réglementés (10-80, 10-90) ; association foncière logement (10-95) ; location-accession (10-100) ; bail à
  réhabilitation (10-110) ; établissement public du Nord-Pas-de-Calais (10-130) ; hébergement d'urgence (10-140) ; copropriétés dégradées (10-145) ; zones
  délimitées (10-160) ; entreprises (10-170) ; logements durables (10-180) ; bureaux transformés en logements (10-200) ; maisons de santé (10-210) ;
  renouvellement urbain (10-220) ; abattements spéciaux 1388 bis et suivants (BOI-IF-TFB-20-30-20240619 § 20, U28) ; ancien domicile des personnes
  hébergées en établissement (1391 B bis, BOI-IF-TFB-10-55-50, non lu).

### 2.7 Lien avec l'IR

- **Revenus fonciers** : TFPB, TSE et taxe additionnelle d'Île-de-France déductibles (« impôts payés au cours de l'année ») ; avis non encore payé : montant
  exact si l'avis est reçu, sinon dans la limite de l'année précédente, régularisation l'année suivante ; **TEOM non déductible** (impôt incombant
  normalement à l'occupant) (CGI art. 31, I, 1°, c, non lu ; BOI-RFPI-BASE-20-50-20200506 § 1, 20, 60, 100, U29). **Ligne de la 2044 : NON COUVERTE**
  (et la 2044 reste hors périmètre, SPEC § 10).
- **Location meublée (BIC)** : impôts déductibles s'ils sont « mis en recouvrement au cours de l'exercice » (CGI art. 39, 1, 4°, U30) ; déjà saisis comme
  charge dans le module Location meublée. Doctrine BIC propre à la taxe foncière et à la TEOM : **NON COUVERTE**.

### 2.8 Cas chiffrés officiels et simulateur

Cas chiffrés trouvés (aucun ne couvre une cotisation complète) :
1. BOI-IF-AUT-70-20240619 § 470 : taux de TSE déduit d'un produit voté (5 M€ ; part TFPB 2,4 M€ ; bases 2 000 M€ → 0,120 %) ;
2. BOI-IF-AUT-90-10-20240703 § 350 : part incitative de la TEOM (850 kg × 0,2 €/kg = 170 €) ;
3. BOI-IF-TFB-10-55-30-20230627 § 40 et 60 : chronologies du maintien (années, sans montant) ;
4. BOI-IF-TFB-40-20121210 § 50 : construction achevée en février N, vendue en août N, déclaration dans les 90 jours : exonération N+1 et N+2 ;
5. BOI-IF-TFB-50-40-20120912 § 90 : seuils historiques du plafonnement (revenus 2011), inutilisables.

**Aucun exemple chiffré complet** (VLC → base → taux → frais → arrondi), ni du 1391 B, ni du 1391 B ter.

**Simulateur officiel : il n'en existe pas.** La page « Simulateurs » d'impots.gouv.fr (U31) n'en propose aucun pour la taxe foncière ; la question U32
indique : « Il n'est pas possible de simuler votre taxe foncière ou d'habitation secondaire par vous-même » (renvoi au service des impôts fonciers).

### 2.9 Lecture de Légifrance

- **Lu mot à mot** (extraits) : art. 1388 (intégral), 1657 (1, 1 bis et 2), 1518 bis (alinéa de 2018, fragments), 1391 (I et II, fragments), 1391 B
  (fragments), 1391 B ter (fragments), 1415 (annualité), 1522 (I, 1re phrase ; II, dernière phrase), 39, 1, 4° (fragments).
- **Lu en résumé seulement** (à relire avant codage) : art. 1641, 1390, corrections du revenu du 1391 B ter, reste du 1518 bis.
- **Non lu** : art. 1383, 1400, 1403, 1417, 194, 31, 1520, 1521, 1523, 1530 bis, 1599 quater D, 1607 bis et suivants, 1639 A bis ; la loi n° 2026-103 ; les
  versions 2025 des articles modifiés en 2026 (1518 bis, 1641, 39).

### 2.10 Personnes imposables

Propriétaire (ou usufruitier) au 1er janvier, imposé pour l'année entière : CGI art. 1415, lu mot à mot : « sont établies pour l'année entière d'après les
faits existants au 1er janvier de l'année de l'imposition » (U33) ; art. 1400 ; BOI-IF-TFB-10-20-20190110 § 1, BOI-IF-TFB-10-30-20160706 § 1 à 20 (U35).
Cession en cours d'année : le propriétaire au 1er janvier reste redevable. Locataire jamais inscrit au rôle. **Indivision** : « l'imposition à la TFPB est
établie au nom des indivisaires » (BOI-IF-TFB-10-55-40 § 50) ; un seul avis ou non : **NON COUVERT** ; exonérations personnelles limitées à la quote-part
du bénéficiaire (BOI-IF-TFB-10-55-10 § 130).

## 3. Ce que « les mêmes fonctionnalités que l'IR » peut recouvrir

| Fonctionnalité de l'IR | Pour la taxe foncière | Source ou limite |
|---|---|---|
| **Saisie** par écrans | **Faisable** : lignes de l'avis (base nette, taux et cotisation par collectivité, TEOM, frais, total) ; situation personnelle (âge, RFR, parts, IFI, habitation principale) | la VLC et les taux viennent de l'avis de l'utilisateur, aucune source admise ne les publie |
| **Calcul avec trace** | **Faisable** : base × taux par collectivité, frais de l'art. 1641, arrondis de l'art. 1657, 1, seuil de 12 € (1657, 2), exonérations et dégrèvements personnels ; chaque ligne avec sa référence | niveau d'arrondi non sourcé (Vxx) ; art. 1641 à relire mot à mot |
| **Mode vérification** (SPEC § 6) | **Faisable et central** : comparaison du recalcul à l'avis saisi, ligne par ligne, écart affiché | tolérance à arbitrer (arbitrage 8) tant que le niveau d'arrondi n'est pas sourcé |
| **Variantes et optimiseur** (D24) | **Pas d'équivalent.** La taxe foncière ne comporte **aucune option** du contribuable : ni régime, ni case à cocher, ni levier dont le choix change la cotisation. Rien n'est « optimisable » au sens de l'IR. Seules des **comparaisons d'information** sont possibles : année N et projection N+1 (option C), effet affiché d'un dispositif personnel (avec et sans 1391 B), sans classement ni recommandation | une variante « réclamer le plafonnement » approcherait le conseil : exclue |
| **Import du PDF de l'avis** (D7, D32) | **Faisable sous réserve** : même démarche que D32 (lecture locale, écran de revue, rien sans confirmation) ; la structure du PDF de l'avis de taxe foncière n'est décrite par aucune source admise et devra être établie sur un vrai avis, **hors dépôt**, par empreinte anonymisée (D34) | aucun PDF réel dans le dépôt (garde-donnees) ; PDF fictifs générés (`tools/pdf-fictif`) |
| **Enregistrement chiffré** (D28) | **Faisable** : section propre dans le fichier `.impotsource` du foyer (§ 7) | aucun changement de chiffrement |
| **Golden** | **Faisable, sans référence externe** : pas de simulateur officiel ni d'exemple complet ; golden « cas construits » et « avis fictif reconstitué » (§ 5) | force probante inférieure à l'IR : à arbitrer (arbitrage 3) |
| **Fiche de report** | **Partielle** : le montant de taxe foncière (hors TEOM) pourrait alimenter une charge du module Location meublée ; la 2044 reste hors périmètre. **Portée par aucune des options A à C** : à décider ultérieurement | il faudrait un contrat neutre (D40) dans le sens Taxe foncière → Location meublée, non décrit au § 7 |

## 4. Options de périmètre

Hypothèses communes : TFPB seule (TFPNB et taxe d'habitation sur les résidences secondaires : arbitrage 5) ; aucune commune réelle dans le dépôt ; taux
**saisis** depuis l'avis (rien n'est téléchargé, 100 % local) sauf arbitrage 2 contraire ; chaque règle non sourcée reçoit un Vxx au moment où elle est codée.

### Option A — Recalcul et contrôle de l'avis

- **Données saisies** : par bien (un avis) : base nette (ou VLC et abattement), taux par collectivité (commune, EPCI, syndicat, TSE, GEMAPI, taxe additionnelle
  d'Île-de-France), base et taux de TEOM (ou cotisation de TEOM), cotisations, frais et total lus sur l'avis.
- **Calcul** : cotisation par collectivité = base × taux, arrondie (1657, 1) ; frais par taxe (1641, § 2.3) ; total ; seuil de 12 € (1657, 2) ; trace.
- **Sorties** : recalcul ligne par ligne, écart par ligne et sur le total, trace avec références.
- **Sources** : art. 1388, 1522, 1641, 1657 ; BOI-IF-TFB-30, AUT-40, AUT-90-10, AUT-70.
- **Tests possibles** : cas construits (double calcul), avis fictifs reconstitués, invariants (total = somme des lignes ; frais = taux × cotisation ;
  base TEOM = base TFPB hors abattements propres).
- **Effort** : **2 jalons** (Core et Regles + golden ; écran, fichier, mode vérification).
- **Risques** : niveau d'arrondi non sourcé (écart de 1 € possible entre recalcul et avis) ; art. 1641 lu en résumé ; valeur ajoutée limitée à un contrôle
  arithmétique de l'avis.

### Option B — A + exonérations et dégrèvements personnels

- **Données saisies en plus** : âge au 1er janvier, allocation (ASPA, ASI, AAH), habitation principale ou immeuble habité, années du maintien, IFI N-1 ;
  **RFR N-1 et nombre de parts repris du module IR** par la coquille (contrat neutre, D40), modifiables.
- **Calcul en plus** : 1390, 1391, maintien (2/3, 1/3), 1391 B (100 €), seuils 1417 I et II ; portée (TEOM exclue) ; 1391 B ter **seulement si** le taux
  global 2011 est saisi (non publié, calcul actuel non sourcé).
- **Sorties en plus** : éligibilité affichée (« conditions remplies / non remplies d'après la saisie »), montant de l'exonération ou du dégrèvement, trace.
- **Sources** : art. 1390, 1391, 1391 B, 1391 B ter, 1417 ; BOI-IF-TFB-10-55-*, BOI-BAREME-000006, BOI-IF-TFB-50-40 (obsolète en partie).
- **Tests possibles** : bornes de seuil (limite incluse), âge à 75 ans exactement, chronologies du maintien (exemple officiel BOI-IF-TFB-10-55-30 § 40 et 60),
  portée hors TEOM.
- **Effort** : A + **1 jalon** (1 + 1 si le 1391 B ter est retenu complet).
- **Risques** : 1391 B ter sur réclamation et à corrections du revenu lues en résumé ; décalage RFR N-2 / N-1 du 1391 B (§ 2.5) ; affichage d'éligibilité
  proche d'une incitation à réclamer. **Critère d'acceptation du jalon** : libellés neutres (« conditions remplies d'après la saisie »), aucune invitation à une
  démarche, mention « ImpotSource simule, il ne conseille pas » dans la zone ; contrôlés par le reviewer.

### Option C — B + projection, plusieurs biens, import du PDF

- **En plus** : projection N+1 (base × coefficient 1518 bis **saisi**, taux N+1 **saisis** : aucune valeur ne peut être proposée, § 2.1) ; plusieurs biens
  (plusieurs avis, total du foyer) ; import local du PDF de l'avis de taxe foncière.
- **Sources** : celles de B ; aucune source admise pour la structure de l'avis ni pour le coefficient.
- **Tests possibles** : ceux de B ; PDF fictifs générés ; aller-retour du fichier avec plusieurs biens.
- **Effort** : B + **2 à 3 jalons** (plusieurs biens et projection ; import PDF, qui a demandé sept correctifs pour la déclaration en J13).
- **Risques** : projection fondée sur des saisies que l'utilisateur ne connaît pas (coefficient, taux votés l'année suivante) : un chiffre d'apparence
  précise et sans fondement ; format de l'avis inconnu.

### Option D — Pas de module de calcul

- **Contenu** : le module affiche une aide (lecture de l'avis, dispositifs personnels existants avec leurs références, lien avec l'IR et la Location meublée),
  sans saisie ni calcul ; la taxe foncière reste une charge saisie dans les modules existants.
- **Effort** : **moins d'un jalon** (texte embarqué, comme le guide de D44).
- **Risques** : ne répond pas à la demande « mêmes fonctionnalités que l'IR » ; textes sans source admise pour la lecture de l'avis.

### Option E — Calcul de la valeur locative cadastrale

- **Instruction** : la VLC des locaux d'habitation dépend de la catégorie du local, de la surface pondérée, du tarif communal de référence et des
  coefficients d'entretien et de situation fixés par l'administration (art. 1494 à 1508, principe seulement), puis de la mise à jour (1516 à 1518 bis).
- **Pourquoi elle est hors de portée** : les éléments propres au local et à la commune (classement, tarifs, local de référence) **ne sont publiés dans aucune
  source admise** ; le coefficient 1518 bis lui-même n'est pas chiffré dans une source admise (§ 2.1). Un calcul ne pourrait ni être vérifié ni être sourcé.
- **Effort** : non chiffrable ; **non proposée**.

### Recommandation (à arbitrer par Broly)

**Option A, puis B sans le 1391 B ter**, en trois jalons (arbitrages 1 a, 1 b et 7). Raisons : A est entièrement sourcée sauf le niveau d'arrondi, et donne au mode
vérification son équivalent (contrôle de l'avis) ; B ajoute les dispositifs dont les conditions sont fermées et sourcées (âge, allocation, RFR, parts) et
réutilise le RFR et les parts du module IR ; le 1391 B ter dépend d'un taux global 2011 et de corrections du revenu non sourcés mot à mot. C ajoute surtout
des saisies que l'utilisateur ne peut pas renseigner (projection) et un import dont le format est inconnu ; D ne répond pas à la demande ; E est hors de
portée. Limite assumée : sans simulateur officiel, les golden figent une lecture et ne vérifient rien d'externe (§ 5).

## 5. Validation sans simulateur officiel

Le § 2.8 constate qu'impots.gouv.fr ne propose aucun simulateur de la taxe foncière (U31, U32 : constat seulement, pages non admises comme sources fiscales).
Les règles du projet fondées sur le simulateur doivent donc être remplacées pour ce module :

- **Références des golden**, par ordre de force probante :
  1. **exemple officiel BOFiP** (identifiant daté + §) quand il existe (§ 2.8 : TSE, part incitative, chronologies du maintien) ;
  2. **cas construit** (comme D43, Q7) : foyer et bien fictifs, entrées saisissables, calcul détaillé écrit dans le golden (opérations et arrondis), règle citée
     (article + alinéa, BOI + §), Vxx si non sourcée, **double calcul indépendant** par le verificateur-fiscal avant de figer ;
  3. **avis fictif reconstitué** : un avis inventé, cohérent ligne à ligne, dont les montants sont calculés par la règle sourcée (forme d'un cas construit,
     présenté comme un avis pour tester le mode vérification) ; jamais copié d'un avis réel, aucune commune réelle.
  Tous marqués `"FoyerFictif": true` et `"Source"` explicite ; un golden construit est remplacé dès qu'un exemple officiel existe.
- **Règle remplaçant « toute divergence avec le simulateur officiel est un bug bloquant »** (proposée, arbitrage 3) : *toute divergence entre le calcul du
  module et un exemple officiel, ou entre deux calculs indépendants d'un cas construit, est un bug bloquant jusqu'à son explication dans `docs/decisions.md` ;
  un écart constaté par Broly entre le module et son propre avis, **hors dépôt**, devient un cas construit fictif équivalent (jamais une copie), puis suit la
  même règle.*
- **Invariants** : total = somme des lignes ; cotisation exonérée = 0 pour les taxes visées et TEOM inchangée ; dégrèvement 1391 B ≤ min(100 €, cotisation) ;
  seuil de 12 € strict ; base TEOM = base nette TFPB hors abattements 1388 bis à nonies.

## 6. Données d'entrée : où le contribuable les lit

**Aucune source admise ne décrit l'avis de taxe foncière** (libellés des lignes, place des taux, présentation des frais) : la page explicative recherchée sur
impots.gouv.fr n'a pas été trouvée (404) et ne serait pas admise en l'état (arbitrage 2). Le seul élément sourcé : le verso de l'avis rappelle que la TEOM peut
être mise à la charge du locataire (BOI-IF-AUT-90-10 § 270).

| Donnée | Lecture sur l'avis | Source |
|---|---|---|
| Base nette (revenu cadastral), par collectivité | NON COUVERT | — |
| Taux par collectivité (commune, EPCI, syndicat, TSE, GEMAPI, taxe additionnelle d'Île-de-France) | NON COUVERT | — |
| Base et taux de TEOM | NON COUVERT | — |
| Frais de gestion | NON COUVERT (taux : § 2.3) | art. 1641 pour les taux |
| Total à payer | NON COUVERT | — |
| RFR N-1, nombre de parts | avis d'impôt sur le revenu (déjà dans le module IR) | art. 1417 IV, 194 |
| Âge, allocation, habitation principale, IFI N-1 | situation de l'utilisateur, hors avis | art. 1390, 1391, 1391 B, 1391 B ter |

Conséquence : les libellés de saisie seront **génériques** (« base », « taux de la commune », etc.), sans prétendre reproduire l'avis, tant qu'aucune source
n'est ajoutée ; la correspondance avec l'avis sera établie sur un avis réel de Broly **hors dépôt**, puis décrite sans montant ni commune réelle.

## 7. Fichier du foyer et architecture

- **Section du fichier** : section `"taxeFonciere"` (saisie seulement, textes tels que saisis, jamais un résultat), sur le modèle de `"locationMeublee"`
  (SPEC § 7, amendement J19). Proposition : **contenu 3** dès que la section est non vide ; contenus 1 et 2 écrits comme aujourd'hui sinon (octets
  identiques à 0.24.0) ; lecture des contenus 1 à 3 ; toute section inconnue, répétée ou invalide refusée sans rien modifier. Un fichier contenu 3 n'est pas
  lisible par 0.24 (comme le contenu 2 par 0.18, D43, ajout du 2026-12-01, point 10).
- **Projets** : `ImpotSource.Core` : calcul pur (fichier propre, sans dépendance vers le calcul de l'IR), montants `decimal`, trace ; `ImpotSource.Regles` :
  paramètres sourcés (taux de l'art. 1641, seuils de l'art. 1417, 100 €, 12 €, 15 €, fractions du maintien) au format de CLAUDE.md ; `ImpotSource.Presentation` :
  `Modules.TaxeFonciere` (ViewModel, validation, textes) ; App : vue XAML ; aucune dépendance de module à module (D40, tests d'architecture existants).
- **Contrat avec le module IR** (option B) : la coquille lit dans le module IR le RFR et le nombre de parts calculés et les transmet au module Taxe foncière
  par un type neutre de `ImpotSource.Presentation.Modules` (sens inverse de `ReprisePourIr`) ; le module Taxe foncière ne connaît pas `MainViewModel`.
  Valeurs reprises modifiables, avec mention de leur origine.
- **Millésime** : la taxe foncière de l'année **N** s'apprécie au 1er janvier N et emprunte le **RFR des revenus N-1** (§ 2.5). Le foyer « revenus 2025 /
  imposition 2026 » porte donc naturellement la **taxe foncière 2026** : son RFR 2025 est celui que calcule le module IR, et les seuils sont ceux de la colonne
  TF 2026 de BOI-BAREME-000006. Les paramètres de la TF 2026 se rangent dans le millésime existant (`Millesimes/2025`, revenus 2025 / imposition 2026) ;
  l'en-tête du module affiche « Taxe foncière 2026 ». Réserve : le 1391 B est appliqué d'office sur le RFR N-2 puis régularisé (§ 2.5), à signaler dans la trace.
  La TF 2025 (arbitrage 4) relèverait du millésime revenus 2024 / imposition 2025, non encore ouvert (backlog, point 5).

## 8. Cas non sourcés proposés (Vxx)

Numérotation indicative à partir de V132 ; chaque cas n'entre dans `a-verifier-simulateur.md` qu'au moment où il est codé, avec un avis fictif saisissable,
lecture retenue et alternative. Aucun n'est vérifiable au simulateur (il n'existe pas).

| Vxx | Règle | Lecture proposée | Alternative |
|---|---|---|---|
| V132 | niveau d'arrondi des cotisations (1657, 1) | arrondi par collectivité et par taxe, frais arrondis par taxe | arrondi du seul total |
| V133 | seuil de 12 € : « par article de rôle » (CGI) ou « par avis » (BOFiP TEOM) | total de l'avis (un article par avis) | par taxe |
| V134 | frais de la GEMAPI et de la taxe additionnelle d'Île-de-France | 3 % et 8 % (§ 2.3) | autres taux après relecture de l'art. 1641 |
| V135 | taux global du 1391 B ter après 2021 | non modélisé (option B sans 1391 B ter) | taux global 2011 saisi |
| V136 | version 2025 de l'art. 1641 | identique à 2026 pour la TF 2025 | à relire si la TF 2025 est retenue |

## 9. Arbitrages pour Broly

Chaque question est fermée ; la recommandation figure seulement dans la phrase « Recommandation ». L'arbitrage 1 est scindé en 1 a et 1 b pour rester à quatre
options au plus par question.

1 a. **Module de calcul ou aide seule** : (a) un module qui calcule (options A à C, précisées en 1 b) ; (b) pas de module de calcul, aide seule (option D).
   E n'est pas proposée (hors de portée, § 4). Conséquences : (a) 2 à 6 jalons selon 1 b ; (b) moins d'un jalon, sans saisie ni calcul, ne répond pas à la
   demande « mêmes fonctionnalités que l'IR ». **Recommandation : (a).**
1 b. **Étendue du calcul** (si (a) en 1 a) : (a) A seule ; (b) A puis B sans le 1391 B ter ; (c) B complète, 1391 B ter compris ; (d) C. Conséquences : (a) 2 jalons,
   contrôle arithmétique de l'avis ; (b) 3 jalons, dispositifs sourcés seulement ; (c) 4 jalons, 1391 B ter dépendant d'un taux 2011 saisi et de corrections
   du revenu à relire ; (d) 5 à 6 jalons, projection sans fondement sourcé et import d'un format inconnu. **Recommandation : (b).**
2. **Sources** : (a) s'en tenir aux sources admises ; taux et bases saisis par l'utilisateur depuis son avis (rien de téléchargé, 100 % local) ; (b) ajouter
   la page explicative de l'avis de taxe foncière d'impots.gouv.fr comme source admise pour les libellés (page à retrouver, 404 au 2026-12-02) ; (c) ajouter
   les fichiers de taux publiés par l'administration et les embarquer (taux préremplis par commune). Conséquences : (a) libellés génériques, aucune
   donnée de commune dans le dépôt ; (b) libellés fidèles à l'avis, décision du type D25 et mise à jour de CLAUDE.md, SPEC § 9 et de l'agent ;
   (c) données volumineuses à mettre à jour chaque année, communes réelles dans le dépôt, risque de taux périmé. **Recommandation : (a)** ; un ajout de
   source ultérieur relèverait d'une décision propre.
3. **Référence de validation des golden** : (a) exemples BOFiP, cas construits à double calcul et avis fictifs reconstitués, avec la règle de remplacement du § 5 ;
   (b) exemples BOFiP seuls (presque aucun golden de cotisation) ; (c) cas construits sans double calcul. Conséquences : (a) couverture complète, golden qui
   figent une lecture ; (b) module presque sans golden ; (c) moins de travail, aucune contre-épreuve. **Recommandation : (a).**
4. **Millésime visé** : (a) TF 2026 seule, dans le millésime revenus 2025 / imposition 2026 ; (b) TF 2025 et 2026. Conséquences : (a) un seul jeu de
   paramètres, cohérent avec le foyer actuel ; (b) suppose le millésime revenus 2024 (backlog, point 5) et la relecture de la version 2025 de l'art. 1641 (V136).
   **Recommandation : (a).**
5. **TFPNB et taxe d'habitation sur les résidences secondaires** : (a) hors du module (mention seulement) ; (b) TFPNB dans le module, taxe d'habitation hors ;
   (c) les deux dans le module. Conséquences : (a) aucune nouvelle source ; (b) et (c) nouvelles séries BOFiP (BOI-IF-TFNB, BOI-IF-TH) à vérifier, un jalon de
   plus chacune. **Recommandation : (a).**
6. **Biens en indivision ou détenus par un seul déclarant** : (a) avis saisi tel quel, sans répartition ; quote-part saisie seulement pour les dispositifs
   personnels (option B) ; (b) bien rattaché à un déclarant ou à l'indivision, quote-part saisie et cotisation répartie ; (c) un seul déclarant, indivision
   hors périmètre. Conséquences : (a) fidèle à l'avis (établi au nom des indivisaires), sans règle de répartition non sourcée ; (b) répartition non sourcée
   (« un seul avis ? » non couvert) ; (c) exclut des cas courants. **Recommandation : (a).**
7. **Place dans le backlog et découpage** : (a) tous les jalons de l'option retenue en 1 b à la suite, à partir de J25 (pour 1 b (b) : J25 Core et Regles,
   calcul de A, paramètres, golden ; J26 écran, fichier (contenu 3), mode vérification ; J27 dispositifs personnels et contrat RFR / parts avec le module IR) ;
   (b) les deux jalons de A d'abord (J25, J26), puis les points 4 à 7 du backlog, puis le reste de l'option retenue ; (c) report du module après le millésime
   revenus 2024. Conséquences : (a) module complet sans interruption ; (b) contrôle de l'avis livré plus tôt, le reste plus tard (sans objet si 1 b (a)) ;
   (c) TF 2025 possible dans la foulée, module retardé. Si 1 a (b) : une seule passe, question sans objet. **Recommandation : (a).**
8. **Tolérance du mode vérification** : (a) 0 € par ligne et sur le total, avec la lecture V132 de l'arrondi ; tout écart affiché avec sa ligne de trace ;
   (b) 1 € par ligne tant que V132 n'est pas sourcé ; (c) comparaison du total seul. Conséquences : (a) cohérent avec SPEC § 6, risque d'écarts de 1 € dus
   à la lecture de l'arrondi ; (b) masque ces écarts ; (c) masque les écarts compensés. **Recommandation : (a).**

## 10. Questions restées sans source admise

1. Valeur numérique du coefficient de l'art. 1518 bis pour 2025 et 2026 (et valeurs de l'IPCH).
2. VLC d'un bien donné ; taux votés par une commune donnée ; taux et base de la GEMAPI et de la taxe additionnelle d'Île-de-France ; majorations éventuelles.
3. Libellés et lignes de l'avis de taxe foncière.
4. Niveau d'application de l'arrondi (V132) ; seuil de 12 € « par article de rôle » ou « par avis » (V133).
5. Version 2025 de l'art. 1641 et portée de la LF 2026 art. 108 ; art. 1641 à relire mot à mot.
6. Extension AAH de l'art. 1390 sur Légifrance ; art. 1383, 1400, 1417, 194, 31, 1530 bis, 1599 quater D non lus.
7. Taux global du 1391 B ter après le transfert de la part départementale (BOFiP de 2012 obsolète) ; corrections du revenu lues en résumé.
8. Ligne de la 2044 pour la taxe foncière ; doctrine BIC sur la taxe foncière et la TEOM en location meublée.
9. Indivision : un seul avis ou non ; détail de l'usufruit (BOI-IF-TFB-10-20-10 et -10-20-20 non lus).
10. Exemple officiel chiffré complet d'une cotisation de TFPB.

## 11. Ajout du 2026-12-03 (J27, étape 0) : lecture des sources des dispositifs personnels

verificateur-fiscal, 2026-12-03. Légifrance lu par WebFetch (curl refusé), texte recomposé de citations consécutives ; BOFiP lu intégralement (fiches hors dépôt, `~/bofip/tf`).
Ce paragraphe complète les § 2.5, 2.9 et 2.10 sans les modifier ; il remplace, pour ces articles, les mentions « lu en résumé » ou « non lu ».

### 11.1 Textes lus mot à mot (version en vigueur pour la TF 2026)
- **CGI art. 1390** (en vigueur depuis le 2023-01-01, LF 2023 art. 102 ; LEGIARTI000046873229), intégral : « I. – Les titulaires de l'allocation de solidarité aux personnes âgées mentionnée à l'article L. 815-1 du code de la sécurité sociale ou de
  l'allocation supplémentaire d'invalidité mentionnée à l'article L. 815-24 du même code sont exonérés de la taxe foncière sur les propriétés bâties dont ils sont passibles à raison de leur habitation principale. II. – Les contribuables qui ne bénéficient plus de
  l'exonération prévue au I : 1° Sont exonérés de la taxe foncière sur les propriétés bâties afférente à leur habitation principale la première et la deuxième années suivant celle au titre de laquelle ils ont bénéficié de l'exonération prévue au I pour la dernière fois ;
  2° Bénéficient, pour le calcul de la taxe foncière sur les propriétés bâties afférente à leur habitation principale, d'un abattement sur la valeur locative de deux tiers la troisième année et d'un tiers la quatrième année suivant celle au titre de laquelle ils ont
  bénéficié de l'exonération prévue au I pour la dernière fois. » **Aucune condition de revenu ni d'âge** pour l'ASPA et l'ASI.
- **CGI art. 1391** (depuis le 2023-01-01 ; LEGIARTI000046873220), intégral : « I. – Les redevables âgés de plus de soixante-quinze ans au 1er janvier de l'année de l'imposition sont exonérés de la taxe foncière sur les propriétés bâties pour l'immeuble habité par eux,
  lorsque le montant des revenus de l'année précédente n'excède pas la limite prévue à l'article 1417. » ; le II reprend le maintien du 1390 II pour « l'immeuble habité par eux ». Le texte dit « immeuble habité par eux », non « habitation principale ».
- **CGI art. 1391 B** (depuis le 2023-01-01 ; LEGIARTI000046873209), intégral : « Les redevables âgés de plus de soixante-cinq ans au 1er janvier de l'année d'imposition autres que ceux visés à l'article 1391 bénéficient d'un dégrèvement d'office de 100 € de la taxe
  foncière sur les propriétés bâties afférente à leur habitation principale lorsque le montant des revenus de l'année précédente n'excède pas la limite prévue à l'article 1417. »
- **Cohabitation** : supprimée. Les versions 2016-2022 (« Le bénéfice de cette disposition est subordonné à la condition qu'ils occupent cette habitation : […] » ; « habité exclusivement par eux ») ont été modifiées par la loi n° 2022-1726 art. 102 ;
  BOI-IF-TFB-10-55-20-20230627 § 50 : « L'article 102 de la loi n° 2022-1726 du 30 décembre 2022 de finances pour 2023 a supprimé la condition d'occupation de l'immeuble à titre exclusif. » (texte de l'art. 102 lui-même : 403 sur Légifrance, non lu).
- **CGI art. 1417**, **version en vigueur depuis le 2026-07-01** (décret n° 2026-562 du 29 juin 2026, art. 2, en conséquence de la loi n° 2026-103 art. 4) : I : « Les dispositions des articles 1391 et 1391 B sont applicables aux contribuables dont le montant des revenus
  de l'année précédant celle au titre de laquelle l'imposition est établie n'excède pas la somme de 12 793 €, pour la première part de quotient familial, majorée de 3 416 € pour chaque demi-part supplémentaire, retenues pour le calcul de l'impôt sur le revenu
  afférent auxdits revenus. » (suivent les montants d'outre-mer) ; I bis (anciens bénéficiaires de la LFR 2014 art. 28 : 16 209 €) ; II (art. 1391 B ter : 30 083 €, 7 029 € pour la première demi-part, 5 533 € à compter de la deuxième) ; III : « Les majorations
  mentionnées aux I, et II sont divisées par deux pour les quarts de part. » et arrondi à l'euro le plus proche ; IV, 1° : définition du revenu (revenu fiscal de référence). **La version au 2026-01-01** (LEGIARTI000053544248) portait encore 12 679 € et 3 386 €
  (valeurs de la TF 2025) : les seuils de la TF 2026 sont ceux de la version du 2026-07-01, confirmés par BOI-BAREME-000006-20260630 § 30 (« TFPB 2026 (revenus perçus en 2025) »).
- Inventaire (lecture partielle) : art. 1400, I (intégral : imposition « au nom du propriétaire actuel ») ; 1383, I, 1er alinéa ; 194, I, 1er alinéa ; 31, I, 1°, c (version du 2024-06-02 au 2026-02-21) ; 1389, I (dégrèvements sur réclamation : hors périmètre).

### 11.2 BOFiP (passages déterminants)
- BOI-IF-TFB-10-55-20230627 § 10 et 20 : portée (TFPB des communes et EPCI, TSE, GEMAPI, taxe additionnelle d'Île-de-France et frais de l'art. 1641 afférents ; **ni la TEOM ni ses frais**).
- BOI-IF-TFB-10-55-10-20230627 § 10 et 40 : **extension à l'AAH** (« Cette exonération est étendue, pour leur habitation principale, aux titulaires de l'allocation aux adultes handicapés (AAH) dont le revenu fiscal de référence n'excède pas la limite fixée au I de
  l'article 1417 du CGI. ») ; § 50 (bien commun ou bien propre de l'allocataire) ; § 60 (habitation principale) ; § 130 (indivision : exonération « dans la limite de la quote-part d'impôt lui incombant »).
  **Aucune base légale de l'extension AAH trouvée sur Légifrance** (ni 1390, ni 1391, ni 1417 I ne visent l'AAH) ; la version 20201222 de la fiche, téléchargée le 2026-12-03, porte le même texte, sans renvoi législatif. Le BOFiP étant une source admise, l'extension est codée sur ce seul fondement (D49).
- BOI-IF-TFB-10-55-20-20230627 § 10 (bien commun ou propre du conjoint « âgé de plus de 75 ans » ; non applicable au conjoint « âgé de 75 ans ou moins ») ; § 20 (RFR de l'année précédente, art. 1417 IV) ; § 30 (veuvage : reporté) ; § 50 (résidence secondaire admise).
- BOI-IF-TFB-10-55-30-20230627 (maintien) : § 20 (abattement sur le revenu cadastral de l'art. 1388, pour la TFPB et les taxes additionnelles de même base, **pas pour la TEOM**) ; § 30 (indivision : seulement la part de l'indivisaire) ; § 40 (chronologie) ;
  § 50 (« ni suspension ni interruption ») ; § 60 (« Le dispositif s'applique avant tout autre allègement de TFPB. ») ; § 70 (le 1391 B s'applique « sur la cotisation restant à sa charge après application de l'abattement » et n'est alors pas accordé d'office).
- BOI-IF-TFB-10-55-40-20230627 : § 30 (« plus de 65 ans et de 75 ans au plus ») ; § 50 (« un seul dégrèvement de 100 € peut être accordé par logement ») ; § 80 (« dans le cas où cette cotisation est inférieure à 100 €, le montant du dégrèvement est limité au montant de
  la cotisation ») ; § 90 (en pratique, appréciation d'après les revenus N-2 puis régularisation d'après les revenus N-1).
- BOI-IF-TFB-10-30-20160706 § 10 : conditions appréciées au 1er janvier de l'année d'imposition.
- BOI-BAREME-000006-20260630 § 30 et 50 : seuils de la TF 2026 (1417 I : 12 793 / 3 416 / 1 708 ; 1417 II : 30 083 / 7 029 / 5 533 / 3 515 / 2 767).

### 11.3 Écarts avec le cadrage (aucun ne remet en cause D47)
1. L'extension AAH n'a qu'un fondement BOFiP (le § 2.5 le disait déjà : « BOI-IF-TFB-10-55-10 § 10 et 40 seulement »).
2. Les seuils 2026 de l'art. 1417 figurent dans la version du 2026-07-01, non dans celle du 1er janvier.
3. 1417 I bis : la loi dit « à compter de la deuxième » demi-part, le barème BOFiP ne le dit pas ; reporté.
4. Maintien (années 3 et 4) suivi du 1391 B : dégrèvement sur la cotisation restante, non accordé d'office (BOI-IF-TFB-10-55-30 § 70) ; point absent du cadrage.
5. « Plus de 75 ans », « plus de 65 ans » : conversion en dates de naissance non sourcée (V138).

### 11.4 Dispositifs
- **Codés en J27** : 1390 I (ASPA, ASI) ; extension AAH (BOFiP) ; 1391 I ; maintien 1390 II et 1391 II ; 1391 B ; seuils 1417 I métropole ; seuils 1417 II métropole pour une **mention** seulement.
- **Reportés** : 1391 B ter (calcul) ; 1417 I bis ; seuils d'outre-mer ; veuvage (10-55-20 § 30) ; indivision successorale (10-55-10 § 140) ; 1391 B bis ; 1389 ; 1383.
- Cas non sourcés ouverts : V138 à V144 (`a-verifier-simulateur.md`).

## 12. Ajout du 2026-12-08 (J38) : correction de l'attribution des sources du § 6
Le § 6 ci-dessus (écrit le 2026-12-02) reste en place ; il est complété sans être réécrit.
- **Lignes « NON COUVERT » (base, taux, TEOM, frais, total à payer)** : la correspondance avec l'avis, annoncée comme « à établir sur un avis réel de Broly hors dépôt », a été établie en J38 sur le relevé des intitulés de l'avis 2026 par son propriétaire (aucun chiffre ; D57). Elle n'est toujours **pas sourcée** par une source admise (notice officielle introuvable le 2026-12-08) : ces lignes sont des faits de mise en page, pas des règles fiscales.
- **RFR N-1 et nombre de parts** : le tableau les attribue à « art. 1417 IV, 194 » comme **source de lecture** ; ces articles fondent la règle (seuils, quotient familial), pas l'endroit où le contribuable lit la donnée. Ces deux données ne figurent **pas** sur l'avis de taxe foncière : elles se lisent sur l'**avis d'impôt sur le revenu** (import prévu en J39) ou se reprennent du module Impôt sur le revenu ; l'import de l'avis de taxe foncière (J38) ne les écrit jamais.
- **Revenu net (article 1388)** : il n'a pas de ligne propre sur l'avis ; la base affichée par colonne peut différer du revenu net (exonération partielle, abattements, maintien). Il reste à la saisie (verificateur-fiscal, 2026-12-08).
