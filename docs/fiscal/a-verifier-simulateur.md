# Cas à vérifier au simulateur officiel — ImpotSource

Liste unique et numérotée des cas que les sources écrites (CGI, lois de finances, BOFiP, brochure pratique IR) ne tranchent
pas, à soumettre au **simulateur officiel** du millésime (revenus N : `simulateur-ir-ifi.impots.gouv.fr/calcul_impot/<N+1>/complet/index.htm`).
Document incrémental : on ajoute des cas ou on amende un statut, on ne réécrit pas un cas. Les numéros Vxx ne sont jamais réutilisés.

## Conventions

- **Millésime** : revenus 2025 / imposition 2026, simulateur « modèle complet »
  (`simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/`).
- **Foyers fictifs** uniquement. Les revenus sont saisis en **cases de la déclaration** (1AJ, 1BJ, 1AK…), jamais en revenu
  imposable. Quand le revenu net doit être exact sans dépendre de l'arrondi de la déduction de 10 % (jalon J4), soit 1AJ est
  un multiple de 10 (déduction de 10 % entière), soit des frais réels sont saisis en 1AK.
- **Cases de situation** (déclaration 2042) : situation M (marié), O (pacsé), C (célibataire), D (divorcé), V (veuf) ; T (parent
  isolé), L (vit seul, a élevé un enfant), P (titulaire d'une carte d'invalidité ou CMI-invalidité). Personnes à charge :
  F (enfants à charge), G (dont titulaires d'une carte d'invalidité), H (enfants en résidence alternée), I (dont invalides).
- **Résultats** : « droits simples » = impôt après plafonnement du quotient familial, avant réduction complémentaire et décote ;
  « impôt » = impôt sur le revenu net avant crédits. Les résultats « lecture retenue » sont ceux du moteur (calculés le
  2026-11-28) ; « lecture alternative » est l'autre lecture plausible du texte.
- **Statut** : ouvert / confirmé / infirmé. Un cas confirmé ou infirmé renvoie à la décision qui le clôt ; un cas infirmé est un
  bug bloquant (correction par une décision et une entrée du CHANGELOG fiscal, le millésime publié restant figé).

## Cas

### V01 — Barème : tranche à 11 % et franchissement du seuil de 30 %
- **Décision d'origine** : D11 (cas aux seuils et dans la tranche à 11 % sans exemple officiel d'impôt brut).
- **Foyer** : situation C, aucune case cochée, aucune personne à charge ; 1AJ = 32 870.
- **Lecture retenue** : revenu net imposable 29 583 (déduction 10 % = 3 287) ; 1 part ; droits simples 1 979
  (0,11 × 17 979 + 0,30 × 4 = 1 978,89) ; décote 1,50 ; impôt 1 977.
- **Lecture alternative** : aucune (contrôle de cohérence du barème sourcé).
- **Statut** : ouvert.
- **Statut (2026-11-28)** : **confirmé** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28) : impôt 1 977.

### V02 — Quart de part : plafond de 903,50 € et arrondi unique en fin de calcul
- **Décision d'origine** : D13 (arrondi unique ; quarts de part non sourcés ; doute (4)).
- **Foyer** : situation C, aucune case cochée, 1 enfant en résidence alternée (H = 1) ; 1AJ = 110 000, 1AK = 10 000.
- **Lecture retenue** : revenu net imposable 100 000 ; 1,25 part ; impôt de référence 24 800,52, plafond 903,50, impôt plafonné
  23 897,02 ; droits simples 23 897 ; impôt 23 897.
- **Lecture alternative** : arrondi de l'impôt de référence avant déduction du plafond (24 801 − 903,50) : droits simples 23 898.
- **Statut** : ouvert.
- **Statut (2026-11-28)** : **confirmé** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28), en saisie sans 1AK avec 1AJ = 111 111 : droits simples 23 897.

### V03 — Quart de part d'invalidité : réduction complémentaire de 900,50 €
- **Décision d'origine** : D13 (réduction 900,50 € par quart de part, non sourcée ; doute (4)).
- **Foyer** : situation M, aucune case cochée, 1 enfant en résidence alternée titulaire d'une carte d'invalidité (H = 1, I = 1) ;
  1AJ = 110 000, 1AK = 10 000.
- **Lecture retenue** : revenu net imposable 100 000 ; 2,5 parts ; impôt de référence 16 207,98, plafond 1 807 ; droits simples
  14 401 ; réduction complémentaire 900,50 ; impôt 13 500 (13 500,48).
- **Lecture alternative** : pas de réduction pour un quart de part (le texte dit « pour chacune de ces demi-parts ») : impôt 14 401.
- **Statut** : ouvert.
- **Statut (2026-11-28)** : **confirmé** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28), en saisie sans 1AK avec 1AJ = 111 111 : réduction 901, impôt 13 500.

### V04 — Réduction complémentaire de 1 801 € quand le plafond parent isolé (case T) joue
- **Décision d'origine** : D13 (doute (2)) puis D14.
- **Foyer** : situation C, case T, 1 enfant à charge titulaire d'une carte d'invalidité (F = 1, G = 1) ; 1AJ = 111 111.
- **Lecture retenue** : 2,5 parts ; revenu net imposable 100 000 ; droits simples 18 732 ; réduction complémentaire 1 801 ;
  impôt 16 931.
- **Lecture alternative** : pas de réduction complémentaire (plafond « Toutefois » du 2e alinéa) : impôt 18 732.
- **Statut** : ouvert.
- **Statut (2026-11-28)** : **confirmé** au simulateur officiel, voir D16 ; golden
  `simulateur-qf-01-parent-isole-T-1enfant-invalide-100000.json`.

### V05 — Case L et invalidité du déclarant réunies
- **Décision d'origine** : D13 (doute (1) : une seule demi-part de l'art. 195-1, de nature invalidité).
- **Foyer** : situation C, cases L et P, aucune personne à charge ; 1AJ = 66 000, 1AK = 6 000.
- **Lecture retenue** : revenu net imposable 60 000 ; 1,5 part ; plafond 1 807 (invalidité) ; droits simples 9 297 (11 103,99 − 1 807) ;
  réduction complémentaire 1 641 (limitée à l'augmentation due au plafonnement, 1 641,005) ; impôt 7 656.
- **Lecture alternative** : demi-part de nature case L (plafond 1 079, sans réduction complémentaire) : impôt 10 025.
  (Une troisième lecture, deux demi-parts cumulées, est écartée par le texte de l'art. 195-1.)
- **Statut** : ouvert.
- **Statut (2026-11-28)** : **confirmé** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28), en saisie sans 1AK avec 1AJ = 66 667 : impôt 7 656.

### V06 — Veuf dont les seuls enfants sont en résidence alternée
- **Décision d'origine** : D13 (doute (3) : part supplémentaire du veuf, CGI art. 194 I).
- **Foyer** : situation V (décès du conjoint avant 2025), aucune case cochée, 1 enfant en résidence alternée (H = 1) ;
  1AJ = 66 000, 1AK = 6 000.
- **Lecture retenue** : revenu net imposable 60 000 ; 2,25 parts ; plafond 4 517,50 ; réduction complémentaire veuf 2 011 ;
  impôt 4 575 (4 575,49).
- **Lecture alternative** : pas de part supplémentaire du veuf (1,25 part, comme un célibataire) : impôt 10 200.
- **Statut** : ouvert.
- **Statut (2026-11-28)** : **confirmé** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28), en saisie sans 1AK avec 1AJ = 66 667 (2,25 parts) : impôt 4 575.

### V07 — Case L pour un veuf sans enfant à charge
- **Décision d'origine** : D13 (case L admise pour un veuf sans enfant, art. 195-1 ; choix non sourcé).
- **Foyer** : situation V (décès du conjoint avant 2025), case L, aucune personne à charge ; 1AJ = 44 000, 1AK = 4 000.
- **Lecture retenue** : revenu net imposable 40 000 ; 1,5 part ; plafond 1 079 ; impôt 4 025.
- **Lecture alternative** : case L refusée au veuf : 1 part, impôt 5 104.
- **Statut** : ouvert.
- **Statut (2026-11-28)** : **confirmé** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28), en saisie sans 1AK avec 1AJ = 44 444 : impôt 4 025.

### V08 — Décote : un seul arrondi, de l'impôt après décote
- **Décision d'origine** : D15 (arrondi après décote non sourcé ; test `Un_seul_arrondi_apres_decote_cas_1000_seul_NON_SOURCE`).
- **Foyer** : situation C, aucune case cochée, aucune personne à charge ; 1AJ = 22 990.
- **Lecture retenue** : revenu net imposable 20 691 (déduction 10 % = 2 299) ; droits simples 1 000 (1 000,01) ; décote 444,50 ;
  impôt 556 (555,50 arrondi à l'euro le plus proche).
- **Lecture alternative** : décote arrondie séparément (445) : impôt 555.
- **Statut** : ouvert.
- **Statut (2026-11-28)** : **INFIRMÉ** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28) : situation C ; 1AJ = 22 990 : droits simples 1 000, décote 445, impôt 555. La décote est arrondie à l'euro avant soustraction (lecture alternative). Bug bloquant jusqu'à correction.
- **Statut (2026-11-28)** : **corrigé** (D19) : décote arrondie à l'euro avant soustraction ; le test `Un_seul_arrondi_apres_decote_cas_1000_seul_NON_SOURCE` est remplacé par `Decote_arrondie_avant_soustraction_cas_1000_seul_V08` ; golden `simulateur-verdicts-V08-decote-arrondie.json`. Cas discriminants non sourcés : V56.

### V09 — Décote l'année du décès du conjoint
- **Décision d'origine** : D15 (forfait 1 483 € pour le veuf imposé comme marié l'année du décès : inférence).
- **Foyer** : décès du conjoint en 2025 (situation et date de décès à saisir comme le propose le simulateur pour une imposition
  commune l'année du décès), aucune personne à charge ; 1AJ = 20 000, 1BJ = 20 000.
- **Lecture retenue** : revenu net imposable 36 000 ; 2 parts ; droits simples 1 408 ; décote 845,88 (forfait 1 483) ; impôt 562.
- **Lecture alternative** : forfait de personne seule (897) : décote 259,88 ; impôt 1 148.
- **Statut** : ouvert.
- **Statut (2026-11-28)** : **confirmé** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28), en saisie M (pas de date de décès dans le modèle complet ; V avec 1BJ refusé) : décote 846, impôt 562.

### V10 — CEHR : arrondi à l'euro de la contribution
- **Décision d'origine** : D15 (arrondi final de la CEHR par inférence de l'art. 1657, 1 ; aucun exemple officiel).
- **Foyer** : situation C, aucune case cochée, aucune personne à charge ; 1AJ = 320 050, 1AK = 20 000 (aucun autre revenu :
  revenu fiscal de référence = revenu net imposable).
- **Lecture retenue** : revenu net imposable 300 050 ; impôt 111 546 ; CEHR 3 % × 50 050 = 1 501,50, arrondie à 1 502.
- **Lecture alternative** : troncature à l'euro inférieur : CEHR 1 501.
- **Statut** : ouvert.
- **Statut (2026-11-28)** : **confirmé** au simulateur officiel, voir D18 : revenu fiscal de référence 300 050 ; droits simples
  111 546 ; contribution exceptionnelle sur les hauts revenus nette 1 502 ; impôt avant crédits 113 048. Également V38.

### V11 — CEHR : lissage (223 sexies II-1)
- **Décision d'origine** : D15 (lissage : aucun exemple officiel).
- **Foyer** : situation C, aucune personne à charge ; 1AJ = 420 000, 1AK = 20 000 ; revenus fiscaux de référence 2024 et 2023 de
  200 000 chacun, passible de l'IR en France les deux années (à saisir seulement si le simulateur propose ces rubriques).
- **Lecture retenue** : revenu net imposable 400 000 ; impôt 156 524 ; CEHR sans lissage 4 500 ; CEHR lissée 3 000
  (2 × 3 % × (300 000 − 250 000)).
- **Lecture alternative** : aucune lecture concurrente identifiée ; contrôle de la formule. Si le simulateur ne propose pas le
  lissage, le cas reste ouvert et devra être sourcé autrement (BOFiP).
- **Statut** : ouvert.
- **Statut (2026-11-28)** : **non vérifiable** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28) : aucune rubrique de lissage de la CEHR. Reste ouvert.

### V12 — CDHR : arrondi final et personnes à charge en résidence alternée
- **Décision d'origine** : D15 (arrondi final par inférence ; majoration de 1 500 € par personne à charge : traitement de la
  résidence alternée non sourcé ; liste du IV A non codée).
- **Foyer** : à établir en J5. Un foyer de seuls salaires n'est jamais redevable de la CDHR (l'impôt dépasse 20 % du revenu) ;
  le cas exige des revenus à faible taux (revenus de capitaux au prélèvement forfaitaire), calculés au jalon J5. Gabarit :
  situation C, 1 enfant en résidence alternée (H = 1), revenus de capitaux mobiliers portant le revenu de référence entre
  250 000 et 330 000.
- **Lecture retenue** : CDHR arrondie à l'euro le plus proche. Pour la résidence alternée, aucune lecture n'est codée (le moteur
  reçoit un nombre entier de personnes à charge fourni par l'appelant) : lectures à départager, majoration de 750 € (moitié de
  1 500 €) ou de 1 500 €. Montants à calculer en J5.
- **Lecture alternative** : troncature de la CDHR ; majoration de l'autre montant.
- **Statut** : ouvert (foyer à compléter en J5).
- **Foyer complété (J5, 2026-11-28)** : situation C, H = 1 ; 2DC = 300 000 ; 2BH = 300 000 ; 2CK = 38 400 (cas V40a). Lecture
  « 750 € » : A = 41 250 (20 % × 300 000 = 60 000, décote CDHR 0,825 × 50 000 = 41 250), B = 38 400 + 1 500 + 750 = 40 650,
  CDHR 600. Lecture « 1 500 € » : B = 41 400, CDHR 0.
- **Statut (2026-11-28)** : passé au simulateur officiel, voir D18. **Résidence alternée : lecture « 750 € » infirmée** : le
  simulateur ne réclame aucune CDHR pour ce foyer (V40a) et donne la même CDHR, 6 520, pour un enfant en résidence alternée ou
  à charge exclusive (V40b, V40c) : majoration de 1 500 € par enfant. **Arrondi : lecture « arrondi final unique » infirmée** :
  les composantes sont arrondies avant la différence (V41b : A = 66 223, B = 46 317, CDHR 19 906 ; un arrondi final donnerait
  19 907). Aucun code publié n'est concerné (millésime non publié) ; correction dans `Cdhr.Calculer` au jalon J5.

## Cas ajoutés au jalon J4 (abattements et déductions, D17)

Résultats exprimés en revenu net imposable (affiché par le simulateur), sauf mention contraire. Personnes nées avant le
1.1.1961 : plus de 65 ans au 31.12.2025.

### V13 — Déduction de 10 % : minimum et plafond par personne
- **Décision d'origine** : D17 (A3).
- **Foyer** : situation M, aucune case cochée, aucune personne à charge ; 1AJ = 3 000, 1BJ = 200 000.
- **Lecture retenue** : déductions 509 et 14 555 ; revenu net imposable 187 936 (2 491 + 185 445).
- **Lecture alternative** : aucune lecture concurrente ; contrôle des montants indexés.
- **Statut** : ouvert.
- **Statut (2026-11-28)** : **confirmé** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28).

### V14 — Déduction de 10 % : arrondi de la déduction (0,50)
- **Décision d'origine** : D17 (A2).
- **Foyer** : situation C, aucune case cochée ; 1AJ = 5 105.
- **Lecture retenue** : déduction 510,50 arrondie à 511 ; revenu net imposable 4 594.
- **Lecture alternative** : arrondi du seul net (4 594,50 → 4 595) : 4 595.
- **Statut** : ouvert.
- **Statut (2026-11-28)** : **confirmé** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28).

### V15 — Frais réels supérieurs au salaire
- **Décision d'origine** : D17 (A3, inférence).
- **Foyer** : situation M, aucune case cochée ; 1AJ = 10 000, 1AK = 15 000, 1BJ = 30 000.
- **Lecture retenue** : net salarial du déclarant 1 de −5 000 imputé sur le revenu du foyer : revenu net imposable 22 000.
- **Lecture alternative** : net du déclarant 1 ramené à 0 : 27 000.
- **Statut** : ouvert.
- **Statut (2026-11-28)** : **confirmé** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28).

### V16 — Abattement des pensions : plafond du foyer à deux pensionnés
- **Décision d'origine** : D17 (A4).
- **Foyer** : situation M, aucune case cochée ; 1AS = 30 000, 1BS = 30 000.
- **Lecture retenue** : abattements 3 000 + 3 000 ramenés à 4 439 pour le foyer : revenu net imposable 55 561.
- **Lecture alternative** : plafond par pensionné (ou aucun plafond) : 54 000.
- **Statut** : ouvert.
- **Statut (2026-11-28)** : **confirmé** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28).

### V17 — Abattement des pensions : arrondi de l'abattement (0,50)
- **Décision d'origine** : D17 (A2, A4).
- **Foyer** : situation C, aucune case cochée ; 1AS = 4 545.
- **Lecture retenue** : abattement 454,50 arrondi à 455 : revenu net imposable 4 090.
- **Lecture alternative** : arrondi du seul net : 4 091.
- **Statut** : ouvert.
- **Statut (2026-11-28)** : **confirmé** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28).

### V18 — Abattement des pensions : minimum de 454 € limité à la pension
- **Décision d'origine** : D17 (A4).
- **Foyer** : situation M, aucune case cochée ; 1AJ = 20 000, 1BS = 300.
- **Lecture retenue** : abattement 300 (pension nette 0) : revenu net imposable 18 000.
- **Lecture alternative** : minimum de 454 non limité (pension nette −154) : 17 846.
- **Statut** : ouvert.
- **Statut (2026-11-28)** : **confirmé** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28).

### V19 — Art. 157 bis : seuil apprécié après les charges
- **Décision d'origine** : D17 (A5).
- **Foyer** : situation C, déclarant né avant le 1.1.1961 ; 1AS = 20 000 ; 6GU = 500.
- **Lecture retenue** : revenu net global 17 500 (≤ 17 670) : abattement 2 822 ; revenu net imposable 14 678.
- **Lecture alternative** : seuil apprécié avant les charges (18 000) : abattement 1 411 ; 16 089.
- **Statut** : ouvert.
- **Statut (2026-11-28)** : **confirmé** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28).

### V20 — Art. 157 bis : doublement pour un couple
- **Décision d'origine** : D17 (A5).
- **Foyer** : situation M, les deux déclarants nés avant le 1.1.1961 ; 1AS = 20 000, 1BS = 10 000.
- **Lecture retenue** : revenu net global 27 000 : abattement 2 × 1 411 = 2 822 ; revenu net imposable 24 178.
- **Lecture alternative** : pas de doublement : 25 589.
- **Statut** : ouvert.
- **Statut (2026-11-28)** : **confirmé** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28).

### V21 — Art. 157 bis : invalidité du seul conjoint
- **Décision d'origine** : D17 (A5).
- **Foyer** : situation M, case F (conjoint titulaire d'une carte d'invalidité), déclarants nés après 1960 ; 1AJ = 20 000.
- **Lecture retenue** : revenu net global 18 000 : abattement 1 411 (un seul bénéficiaire) ; revenu net imposable 16 589.
  (Le nombre de parts passe à 2,5 par la demi-part d'invalidité, sans effet sur le revenu imposable.)
- **Lecture alternative** : l'abattement exige l'invalidité ou l'âge du titulaire des revenus : 18 000.
- **Statut** : ouvert.
- **Statut (2026-11-28)** : **confirmé** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28).

### V22 — Pension alimentaire à un enfant majeur marié : plafond doublé
- **Décision d'origine** : D17 (A6).
- **Foyer** : situation C, aucune case cochée ; 1AJ = 60 000 ; 6EL = 14 000 (enfant majeur marié dont le déclarant assure seul
  l'entretien du ménage).
- **Lecture retenue** : déduction 13 710 : revenu net imposable 40 290.
- **Lecture alternative** : plafond simple 6 855 : 47 145. (Le simulateur ne connaissant pas la situation de l'enfant, il peut
  n'appliquer que le plafond qu'il retient pour la case ; noter le comportement observé.)
- **Statut** : ouvert.
- **Statut (2026-11-28)** : **non concluant** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28) : le simulateur plafonne 6EL à 6 855 (revenu net imposable 47 145) mais n'a aucune case pour indiquer l'enfant marié. Reste ouvert.

### V23 — PER : déduction limitée au plafond disponible, excédent perdu
- **Décision d'origine** : D17 (A6).
- **Foyer** : situation C, aucune case cochée ; 1AJ = 50 000 ; 6NS = 2 500 ; 6PS = 1 900 (plafond disponible imprimé sur
  l'avis : 1 000 de plafond de l'année et 900 de non-utilisés des années 2022 à 2024).
- **Lecture retenue** : déduction 1 900 : revenu net imposable 43 100.
- **Lecture alternative** : 6PS ne comprendrait que le plafond de l'année (déduction 1 000) : 44 000.
  La correspondance entre 6PS et le plafond disponible est elle-même à confirmer sur la déclaration (en ligne ou papier).
- **Statut** : ouvert.
- **Statut (2026-11-28)** : **confirmé** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28).

### V24 — Charges supérieures au revenu brut global
- **Décision d'origine** : D17 (A6).
- **Foyer** : situation C, aucune case cochée ; 1AJ = 20 000 ; 6DE = 1 000 ; 6GU = 20 000.
- **Lecture retenue** : charges limitées à 18 000 : revenu net imposable 0, aucun déficit reportable.
- **Lecture alternative** : déficit global de 3 000 reportable (affiché par le simulateur) ; revenu net imposable 0 dans les deux cas.
- **Statut** : ouvert.
- **Statut (2026-11-28)** : **confirmé** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28) (aucun déficit affiché).

## Cas ajoutés au jalon J5 (revenus catégoriels, PFU, RFR, prélèvements sociaux, D18)

La brochure pratique IR 2026 ne contient aucun exemple chiffré pour les mécanismes de J5 (fiche de calcul p. 379-382 sans
données). Chaque cas ci-dessous a été inscrit au moment de son codage et **passé au simulateur officiel le 2026-11-28** ; le
résultat du simulateur est devenu un golden `tests/ImpotSource.Core.Tests/Golden/2025/simulateur-j5-*.json`. Tous les foyers :
situation C, aucune case cochée, aucune personne à charge, sauf mention. « PS » = prélèvements sociaux mis en recouvrement avec
l'impôt (CSG-CRDS 11,10 % = CSG 10,6 % + CRDS 0,5 % ; CSG-CRDS 9,70 % = CSG 9,2 % + CRDS 0,5 % ; solidarité 7,5 %).

### V25 — PFU sur dividendes, crédit 2CK
- **Décision d'origine** : D18. **Foyer** : 1AJ = 30 000 ; 2DC = 10 000 ; 2BH = 10 000 ; 2CK = 1 280.
- **Lecture retenue** : revenu net imposable 27 000 ; droits simples 1 694 ; décote 130 ; PFU 1 280 (non réduit par la décote) ;
  impôt avant crédits 2 844 ; après 2CK 1 564 ; RFR 37 000 (revenus au PFU retenus pour leur montant brut) ; PS 0 (déjà prélevés).
- **Lecture alternative** : RFR sans les revenus au PFU : 27 000.
- **Statut** : **confirmé** (D18).

### V26 — Option 2OP : abattement de 40 % et CSG déductible
- **Décision d'origine** : D18. **Foyer** : V25 + case 2OP.
- **Lecture retenue** : revenu brut global 33 000 ; CSG déductible 680 ; revenu net imposable 32 320 ; impôt 2 800 ; après 2CK
  1 520 ; RFR 36 320 (abattement de 40 % réintégré, CSG déductible non réintégrée).
- **Lecture alternative** : CSG déductible réintégrée : RFR 37 000.
- **Statut** : **confirmé** (D18).

### V27 — Plus-value mobilière au PFU ; 3SG sans option
- **Décision d'origine** : D18. **Foyer** : 1AJ = 30 000 ; 3VG = 20 000.
- **Lecture retenue** : droits simples 1 694 ; décote 130 ; PFU 2 560 ; impôt 4 124 ; PS sur 20 000 : 2 220 + 1 500 = 3 720
  (CSG à 10,6 %, LFSS 2026 art. 12) ; RFR 47 000. Avec 3SG = 10 000 sans 2OP : saisie refusée.
- **Lecture alternative** : PS à 17,2 % : 3 440 ; 3SG ignorée sans option.
- **Statut** : **confirmé** (D18) ; le simulateur refuse 3SG sans 2OP (« PRESENCE DE 3 SG […] EN L ABSENCE DE 2 OP COCHEE »).

### V28 — Plus-value au barème avec abattement pour durée de détention
- **Décision d'origine** : D18. **Foyer** : 1AJ = 30 000 ; 3VG = 20 000 ; 3SG = 10 000 ; 2OP.
- **Lecture retenue** : revenu net imposable 37 000 ; impôt 4 204 ; PS sur 20 000 (avant abattement) 3 720 ; RFR 47 000.
- **Lecture alternative** : abattement non réintégré au RFR : 37 000 ; PS sur 10 000.
- **Statut** : **confirmé** (D18).

### V29 — Micro-foncier au seuil ; arrondi des PS
- **Décision d'origine** : D18. **Foyer** : 1AJ = 30 000 ; 4BE = 15 000.
- **Lecture retenue** : foncier net 10 500 ; revenu net imposable 37 500 ; impôt 4 354 ; PS au taux de 17,2 % (CSG 9,2 %
  maintenue pour les revenus fonciers) : CSG-CRDS 9,70 % 1 018,50 arrondi à 1 019 et solidarité 787,50 arrondi à 788 : 1 807.
- **Lecture alternative** : arrondi unique des PS (1 806) ; taux de 18,6 % (1 953).
- **Statut** : **confirmé** pour l'arrondi par groupe (D18) ; la lecture « 1 806 » de la fiche de vérification est infirmée.

### V30 — Déficit foncier imputable sur le revenu global (4BC) et déficits antérieurs (4BD)
- **Décision d'origine** : D18. **Foyer** : 1AJ = 50 000 ; 4BC = 10 700 ; 4BD = 5 000.
- **Lecture retenue** : revenu net imposable 34 300 ; impôt 3 394 ; 4BD sans effet l'année d'un 4BC ; RFR 34 300 ; PS 0.
- **Lecture alternative** : 4BD imputé : 29 300.
- **Statut** : **confirmé** (D18).

### V31 — Régime réel : bénéfice 4BA diminué des déficits antérieurs 4BD
- **Décision d'origine** : D18. **Foyer** : 1AJ = 30 000 ; 4BA = 8 000 ; 4BD = 3 000.
- **Lecture retenue** : foncier net 5 000 ; revenu net imposable 32 000 ; impôt 2 704 ; PS sur 5 000 : 485 + 375 = 860.
- **Lecture alternative** : base des PS avant 4BD (8 000) : 1 376.
- **Statut** : **confirmé** (D18).

### V32 — 2CK : imputation et restitution
- **Décision d'origine** : D18. **Foyer** : 2TR = 1 000 ; 2BH = 1 000 ; 2CK = 128 ; (b) même foyer + 2OP.
- **Lecture retenue** : (a) PFU 128, crédit 128, impôt net 0, RFR 1 000 ; (b) CSG déductible 68, revenu net imposable 932,
  impôt 0, impôt net −128 (restitution), RFR 932.
- **Lecture alternative** : 2CK non restituable : impôt net 0 en (b).
- **Statut** : **confirmé** (D18).

### V33 — RFR : réintégration des cotisations PER
- **Décision d'origine** : D18. **Foyer** : 1AJ = 50 000 ; 6NS = 1 000 ; plafond de déduction de l'année du déclarant 1 = 5 000.
- **Lecture retenue** : revenu net imposable 44 000 ; impôt 6 304 ; RFR 45 000.
- **Lecture alternative** : PER non réintégré : RFR 44 000.
- **Statut** : **confirmé** (D18).

### V34 — Arrondi du PFU
- **Décision d'origine** : D18. **Foyer** : 2TR = 1 234 ; 2BH = 1 234.
- **Lecture retenue** : PFU 12,8 % × 1 234 = 157,952 arrondi à 158 ; impôt 158 ; RFR 1 234. L'impôt au barème étant entier,
  arrondir le PFU ou l'impôt total donne le même résultat.
- **Lecture alternative** : troncature : 157.
- **Statut** : **confirmé** (D18) ; aussi V43 (38,40 → 38).

### V35 — Dividendes 2FU : PS mis en recouvrement par voie de rôle
- **Décision d'origine** : D18. **Foyer** : 1AJ = 30 000 ; 2FU = 10 000.
- **Lecture retenue** : PFU 1 280 ; impôt 2 844 ; PS sur 10 000 : 1 110 + 750 = 1 860 ; RFR 37 000.
- **Lecture alternative** : PS à 17,2 % : 1 720.
- **Statut** : **confirmé** (D18).

### V36 — Frais 2CA déduits après l'abattement de 40 %
- **Décision d'origine** : D18. **Foyer** : 1AJ = 30 000 ; 2DC = 10 000 ; 2BH = 10 000 ; 2CA = 500 ; 2OP.
- **Lecture retenue** : revenus de capitaux 6 000 − 500 = 5 500 ; revenu brut global 32 500 ; CSG déductible 680 ; revenu net
  imposable 31 820 ; impôt 2 650 ; RFR 35 820.
- **Lecture alternative** : frais avant abattement : 0,6 × 9 500 = 5 700.
- **Statut** : **confirmé** (D18).

### V37 — Micro-foncier au-delà du seuil
- **Décision d'origine** : D18. **Foyer** : 1AJ = 30 000 ; 4BE = 15 001.
- **Lecture retenue** : saisie refusée (le régime réel s'impose).
- **Lecture alternative** : micro-foncier appliqué malgré tout, avec avertissement.
- **Statut** : **confirmé** (D18) : « LE MONTANT PORTE LIGNE 4BE NE PEUT DEPASSER 15000 E ».

### V38 — CEHR : arrondi de 2 063,55
- **Décision d'origine** : D15, D18. **Foyer** : 1AJ = 333 340.
- **Lecture retenue** : revenu net imposable 318 785 (déduction plafonnée à 14 555) ; droits simples 119 977 ; CEHR 3 % × 68 785
  = 2 063,55 arrondie à 2 064 ; impôt avant crédits 122 041 ; pas de CDHR.
- **Lecture alternative** : troncature : 2 063.
- **Statut** : **confirmé** (D18).

### V39 — CDHR sans personne à charge ; position du crédit 2CK
- **Décision d'origine** : D15, D18. **Foyers** : (a) 2DC = 310 000 ; 2BH = 310 000. (b) 2DC = 300 000 ; 2BH = 300 000 ; 2CK = 38 400.
- **Lecture retenue** : (a) A = 49 500 (20 % = 62 000, décote CDHR 12 500), B = PFU 39 680 + CEHR 1 800 = 41 480, CDHR 8 020,
  impôt 49 500. (b) A = 41 250, B = 38 400 + 1 500, CDHR 1 350, impôt avant crédits 41 250, après 2CK 2 850.
- **Lecture alternative** : (b) B calculé après imputation du 2CK : CDHR 39 750.
- **Statut** : **confirmé** (D18).

### V40 — CDHR : enfant en résidence alternée
- **Décision d'origine** : D15 (V12), D18. **Foyers** : (a) foyer V12 ; (b) H = 1 ; 2DC = 310 000 ; 2BH = 310 000 ; (c) F = 1, mêmes
  revenus que (b).
- **Lecture retenue (après simulateur)** : majoration de 1 500 € par enfant, en résidence alternée comme à charge exclusive :
  (a) CDHR 0 ; (b) et (c) CDHR 6 520.
- **Lecture alternative** : 750 € par enfant en résidence alternée : (a) 600 ; (b) 7 270.
- **Statut** : **confirmé** (D18) pour 1 500 € ; « 750 € » infirmée.

### V41 — CDHR : arrondi des composantes
- **Décision d'origine** : D15, D18. **Foyers** : H = 1 ; (a) 2DC = 2BH = 310 007 ; (b) 2DC = 2BH = 331 117.
- **Lecture retenue (après simulateur)** : A, PFU et CEHR arrondis avant la différence : (a) A = 49 506 (49 505,775),
  B = 39 681 + 1 800 + 1 500 = 42 981, CDHR 6 525 ; (b) A = 66 223 (66 223,40), B = 42 383 + 2 434 + 1 500 = 46 317, CDHR 19 906.
- **Lecture alternative** : arrondi final unique (D15) : (b) 19 906,914 arrondi à 19 907.
- **Statut** : **confirmé** (D18) ; la lecture D15 (arrondi final seul) est infirmée.

### V42 — PS sur bases mixtes ; arrondi de l'abattement du micro-foncier
- **Décision d'origine** : D18. **Foyer** : 1AJ = 30 000 ; 4BE = 10 005 ; 3VG = 1 005.
- **Lecture retenue (après simulateur)** : abattement 30 % = 3 001,50 arrondi à 3 002, foncier net 7 003 ; revenu net imposable
  34 003 ; PFU 129 ; RFR 35 008 ; PS : 9,70 % × 7 003 = 679 ; 11,10 % × 1 005 = 112 ; solidarité 7,5 % × 8 008 = 601 ; total 1 392.
- **Lecture alternative** : arrondi du revenu net (7 004) ; solidarité arrondie par base.
- **Statut** : **confirmé** (D18).

### V43 — PS inférieurs à 61 €
- **Décision d'origine** : D18. **Foyer** : 1AJ = 30 000 ; 3VG = 300.
- **Lecture retenue** : PFU 38 ; PS 33 + 23 = 56, affichés et non annulés (le seuil de recouvrement de 61 € n'est pas modélisé).
- **Lecture alternative** : PS annulés sous 61 €.
- **Statut** : **confirmé** (D18) pour le montant affiché par le simulateur.

### V44 — CSG déductible : arrondi de 0,50
- **Décision d'origine** : D18. **Foyer** : 1AJ = 30 000 ; 2DC = 10 125 ; 2BH = 10 125 ; 2OP.
- **Lecture retenue** : abattement 4 050 ; revenu brut global 33 075 ; CSG déductible 6,8 % × 10 125 = 688,50 arrondie à 689 ;
  revenu net imposable 32 386 ; impôt 2 820 ; RFR 36 436.
- **Lecture alternative** : troncature (688).
- **Statut** : **confirmé** (D18).

### V45 — Foyer mixte avec option 2OP
- **Décision d'origine** : D18. **Foyer** : 1AJ = 30 000 ; 2DC = 8 000 ; 2TR = 2 000 ; 2BH = 10 000 ; 3VG = 5 000 ; 3SG = 2 500 ;
  4BA = 3 000 ; 2OP.
- **Lecture retenue** : revenu brut global 39 300 ; CSG déductible 680 ; revenu net imposable 38 620 ; impôt 4 690 ; RFR 44 320 ;
  PS 291 + 555 + 600 = 1 446.
- **Lecture alternative** : aucune (contrôle d'ensemble).
- **Statut** : **confirmé** (D18).

### V46 — Option 2OP : abattement de 40 % sur 2FU
- **Décision d'origine** : D18. **Foyer** : 1AJ = 30 000 ; 2DC = 1 000 ; 2FU = 1 000 ; 2BH = 1 000 ; 2OP.
- **Lecture retenue (après simulateur)** : abattement 40 % × 2 000 = 800 ; revenu brut global 28 200 ; CSG déductible 68 ; revenu
  net imposable 28 132 ; impôt 1 745 ; RFR 28 932 ; PS sur 2FU : 111 + 75 = 186.
- **Lecture alternative** (première version du code) : 2FU sans abattement : revenu brut global 28 600.
- **Statut** : **confirmé** (D18) ; lecture alternative infirmée et corrigée.

### V47 — CSG déductible sur 2DF
- **Décision d'origine** : D18. **Foyers** : (a) 1AJ = 30 000 ; 2TR = 1 000 ; 2DF = 1 000 ; (b) même foyer + 2OP.
- **Lecture retenue (après simulateur)** : CSG déductible seulement avec l'option : (a) aucune, impôt 1 692 (PFU 128), RFR 28 000 ;
  (b) 68, revenu net imposable 27 932, impôt 1 713.
- **Lecture alternative** (fiche de vérification, brochure p. 133) : 68 déductibles même sans option en (a).
- **Statut** : **confirmé** (D18) ; lecture alternative infirmée.

### V48 — 3SG supérieure à 3VG
- **Décision d'origine** : D18. **Foyer** : 1AJ = 30 000 ; 3VG = 2 000 ; 3SG = 3 000 ; 2OP.
- **Lecture retenue** : saisie refusée. **Lecture alternative** : plus-value au barème ramenée à 0.
- **Statut** : **confirmé** (D18) : « LE MONTANT DE 3SG NE PEUT EXCEDER LE MONTANT DE 3VG ».

### V49 — Frais 2CA supérieurs aux revenus ; 2CA sans option
- **Décision d'origine** : D18. **Foyers** : (a) 1AJ = 30 000 ; 2TR = 1 000 ; 2BH = 1 000 ; 2CA = 1 500 ; 2OP ; (b) 2CA = 500 sans 2OP.
- **Lecture retenue** : (a) revenus de capitaux ramenés à 0, revenu brut global 27 000, CSG déductible 68, revenu net imposable
  26 932, impôt 1 553 (excédent de frais non imputé sur les autres revenus) ; (b) 2CA ignoré : PFU 128, impôt 1 692.
- **Lecture alternative** : (a) excédent imputé sur le revenu global (26 500).
- **Statut** : **confirmé** (D18).

### V50 — PS : RCM et plus-values dans un même groupe CSG-CRDS
- **Décision d'origine** : D18. **Foyer** : 1AJ = 30 000 ; 2DC = 1 000 ; 2TR = 1 000 ; 3VG = 1 000.
- **Lecture retenue** : une base CSG-CRDS 11,10 % de 3 000 (333) et une base de solidarité de 3 000 (225) : PS 558 ; PFU 384 ;
  impôt 1 948 ; RFR 30 000.
- **Lecture alternative** : un arrondi par catégorie (RCM 222 et PV 111 : même total ici).
- **Statut** : **confirmé** (D18).

### V51 — CDHR après option 2OP : revenu de référence R
- **Décision d'origine** : D18 (art. 224 II 1°). **Foyer** : H = 1 ; 2DC = 400 000 ; 2BH = 400 000 ; 2OP.
- **Lecture retenue** : RFR 372 800 ; R = 372 800 − 160 000 = 212 800 ≤ 250 000 : pas de CDHR ; revenu net imposable 212 800 ;
  droits simples 71 380 ; CEHR 3 684 ; impôt avant crédits 75 064.
- **Lecture alternative** : R = RFR = 372 800 : A = 74 560 < B = 76 564, pas de CDHR non plus.
- **Statut** : **ouvert** : le simulateur confirme les montants mais ne départage pas les lectures (un foyer au barème est
  toujours imposé au-delà de 20 % de R dans ces ordres de grandeur). Lecture retenue = texte de l'art. 224 II 1°.

### V52 — RFR : PER limité au revenu brut global
- **Décision d'origine** : D18. **Foyers** : (a) 1AJ = 10 000 ; 6NS = 10 000 ; plafond de l'année 20 000 ; (b) même foyer + 4BC = 5 000.
- **Lecture retenue (après simulateur)** : déduction PER effective réintégrée : (a) charges 9 000, RFR 9 000 ; (b) revenu brut
  global 4 000, charges 4 000, RFR 4 000.
- **Lecture alternative** (première version du code) : cotisations réintégrées avant limitation : RFR 10 000.
- **Statut** : **confirmé** (D18) ; lecture alternative infirmée et corrigée.

### V53 — Ordre d'imputation : CSG déductible avant PER
- **Décision d'origine** : D18. **Foyers** : (a) 1AJ = 1 000 ; 2DC = 10 000 ; 2BH = 10 000 ; 2OP ; 6NS = 10 000 ; plafond 20 000 ;
  (b) même foyer + 6DE = 3 000.
- **Lecture retenue (après simulateur)** : revenu brut global 6 491 ; (a) CSG déductible 680 puis PER 5 811, RFR 9 811 ;
  (b) CSG déductible 3 680 puis PER 2 811, RFR 6 811.
- **Lecture alternative** : PER imputé en premier : RFR 10 491 (a).
- **Statut** : **confirmé** (D18). Position des pensions alimentaires dans cet ordre : non testée.

### V54 — PFU : arrondi unique sur la somme RCM + plus-values
- **Décision d'origine** : D18. **Foyer** : 2TR = 1 003 ; 2BH = 1 003 ; 3VG = 1 003.
- **Lecture retenue** : PFU 12,8 % × 2 006 = 256,768 arrondi à 257 ; impôt 257 ; RFR 2 006 ; PS sur 3VG : 111 + 75 = 186.
- **Lecture alternative** : un arrondi par catégorie (128,384 → 128, deux fois) : 256.
- **Statut** : **confirmé** (D18).

## Cas ajoutés après le jalon J5 (D19)

### V55 — Frais réels inférieurs à la déduction forfaitaire de 10 %
- **Décision d'origine** : D17 (A3 : « les frais réels remplacent la déduction forfaitaire, même à 0 ») ; corrigé par D19.
- **Foyer** : situation C, aucune case cochée, aucune personne à charge ; 1AJ = 50 000, 1AK = 4 000. Contrôle : 1AK = 8 000.
- **Lecture retenue (moteur avant correction)** : frais réels 4 000 retenus : revenu net imposable 46 000.
- **Lecture alternative** : déduction forfaitaire de 10 % (5 000) conservée quand 1AK lui est inférieur : 45 000 ; contrôle
  1AK = 8 000 : 42 000.
- **Statut (2026-11-28)** : **INFIRMÉ** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm,
  consulté le 2026-11-28) : 1AK = 4 000 donne 45 000 ; 1AK = 8 000 donne 42 000. Bug bloquant jusqu'à correction.
- **Statut (2026-11-28)** : **corrigé** (D19) : frais réels retenus seulement s'ils dépassent la déduction forfaitaire ; golden `simulateur-verdicts-V55-*` et `V55b-*` ; rejeux V02, V03, V05, V06, V07 avec 1AK (`FraisReelsV55Tests`). Points restants : V57.

### V56 — Décote arrondie : cas où la décote tombe sur 0,50 (inscrit au codage, D19)
- **Décision d'origine** : D19 (correctif V08 : décote arrondie à l'euro avant soustraction).
- **Foyers** (calculés au barème 2025, saisie 1AJ seule) : (a) C, 1AJ = 27 031 (revenu net imposable 24 328, impôt 1 400) ;
  (b) C, 1AJ = 31 071 (27 964, impôt 1 800) ; (c) M, 1AJ = 39 919 (35 927, impôt 1 400) ; (d) M, 1AJ = 43 960 (39 564, impôt 1 800).
- **Lecture retenue** (décote arrondie, 0,50 compté pour 1) : (a) décote 264, impôt 1 136 ; (b) 83, 1 717 ; (c) 850, 550 ;
  (d) 669, 1 131.
- **Lecture alternative** (un seul arrondi sur I − d, ancienne lecture) : (a) 1 137 ; (b) 1 718 ; (c) 551 ; (d) 1 132.
- **Statut** : ouvert (tests unitaires `NON_SOURCE` sur droits simples 1 400 et 1 800 ; seul V08 est confirmé au simulateur).

### V57 — Frais réels : référence de comparaison et 1AK = 0 (inscrit au codage, D19)
- **Décision d'origine** : D19 (correctif V55 : déduction retenue = max(forfait, frais réels), par personne).
- **Foyers** : (a) C, 1AJ = 3 000, 1AK = 400 (forfait après minimum 509 ou frais réels bruts ?) ; (b) C, 1AJ = 200 000, 1AK = 15 000
  (forfait plafonné à 14 555 : frais réels 15 000 retenus) ; (c) M, 1AJ = 50 000, 1AK = 4 000, 1BJ = 30 000, 1BK = 6 000
  (comparaison par personne) ; (d) C, 1AJ = 20 000, 1AK = 0.
- **Lecture retenue** : (a) déduction 509, revenu net imposable 2 491 ; (b) 15 000 retenus, 185 000 ; (c) 45 000 + 24 000 = 69 000 ;
  (d) forfait 2 000, revenu net imposable 18 000.
- **Lecture alternative** : (a) frais réels 400 non comparés au minimum : 2 600 ; (b) forfait plafonné conservé : 185 445 ;
  (c) comparaison sur le foyer entier ; (d) frais réels nuls : 20 000.
- **Statut** : ouvert (tests unitaires `NON_SOURCE`).
