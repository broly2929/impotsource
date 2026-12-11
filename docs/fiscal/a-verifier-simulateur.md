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
- **Statut (2026-11-28, campagne J8)** : **toujours non vérifiable** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28), campagne J8 (docs/fiscal/campagne-j8.md, D22) : le formulaire n'a aucune rubrique de lissage de la CEHR (ni revenus fiscaux de référence antérieurs). Reste ouvert ; tests `NON_SOURCE` conservés.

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
- **Statut (2026-11-28, campagne J8)** : **toujours non vérifiable** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28), campagne J8 (docs/fiscal/campagne-j8.md, D22) : aucune case ne qualifie l'enfant majeur marié ou chargé de famille pour 6EL / 6EM (la case J du cadre de situation vise les enfants rattachés). Reste ouvert.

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
- **Statut (2026-11-28, campagne J8)** : **précisé** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28), campagne J8 (docs/fiscal/campagne-j8.md, D22) : les prélèvements sociaux sont affichés même sous 61 €, mais **ne sont pas mis en recouvrement** si leur total est strictement inférieur à 61 € (A03 : 15 € ; bornes D6a 60 € non dus, D6b 61 € dus ; D6c : PFU 26 et PS 37 chacun sous le seuil) ; seuil apprécié sur les seuls PS. Corrigé (D22, divergence D6).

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
- **Statut (2026-11-28, campagne J8)** : **confirmé** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28), campagne J8 (docs/fiscal/campagne-j8.md, D22) : le simulateur affiche le revenu de référence de la CDHR (RFRCDHR) = 212 800 = RFR 372 800 − abattement de 40 % (lecture retenue, art. 224 II 1°) ; golden `simulateur-j8-V51.json`.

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
- **Statut (2026-11-28, campagne J8)** : **confirmé** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28), campagne J8 (docs/fiscal/campagne-j8.md, D22) : (a) décote 264, impôt 1 136 ; (b) 83, 1 717 ; (c) 850, 550 ; (d) 669, 1 131 (lecture retenue : décote arrondie, 0,50 compté pour 1) ; golden `simulateur-j8-V56a` à `V56d`.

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
- **Statut (2026-11-28, campagne J8)** : **confirmé** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28), campagne J8 (docs/fiscal/campagne-j8.md, D22) : (a) revenu net imposable 2 491 ; (b) 185 000 ; (c) 69 000 (comparaison par personne) ; (d) 18 000 (lecture retenue sur les quatre points) ; golden `simulateur-j8-V57a` à `V57d`.

## Cas du jalon J6 (D20) : réductions et crédits d'impôt

Source des verdicts : simulateur officiel « Calcul de l'impôt 2026 sur les revenus 2025, modèle complet »
(https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm), consulté le 2026-11-28, situation C par défaut.
Sans année de naissance (0DA), le simulateur considère le déclarant comme âgé de plus de 65 ans (majoration salarié à domicile) :
les cas 7DB portent 0DA explicite. Chaque cas confirmé est un golden `simulateur-j6-*.json` (44 fichiers) ; les saisies exactes y figurent.

### V58 — Dons 7UD et 7UQ : bascule de l'excédent à 66 %
- **Foyer** : C, 1AJ = 55 556, 7UD = 1 500, 7UQ = 800.
- **Lecture retenue** : base 75 % = 1 000 + 800 = 1 800 (1 350) ; excédent de 7UD (500) basculé à 66 % (330) : réductions 1 680, impôt net 6 424.
- **Lecture alternative** : excédent perdu : 1 350.
- **Statut** : **confirmé** (1 680), golden V58.

### V59 — Dons : reports 7XS et 7XY avec 7UF, limite de 20 %
- **Foyer** : C, 1AJ = 55 556, 7XS = 3 000, 7XY = 2 000, 7UF = 7 000.
- **Lecture retenue** : base 66 % = 12 000 limitée à 20 % × 50 000 = 10 000 : réductions 6 600, impôt net 1 504.
- **Lecture alternative** : reports imputés hors limite : 3 300 + 4 620 = 7 920.
- **Statut** : **confirmé** pour le résultat (6 600), golden V59. L'ordre d'imputation des reports et le report généré ne sont pas affichés : V70.

### V60 — Arrondi par dispositif
- **Foyers** : (a) C, 1AJ = 55 556, 7UF = 25 ; (b) C, 0DA = 1985, 1AJ = 55 556, 7DB = 1 001 ; (c) C, H = 1, 1AJ = 55 556, 7EB = 1, 7UF = 25.
- **Lecture retenue** : un arrondi par dispositif, 0,50 compté pour 1 : (a) 16,50 → 17 ; (b) 500,50 → 501 ; (c) scolarité 30,50 → 31 et dons 16,50 → 17, soit 48.
- **Lecture alternative** : arrondi sur le total des réductions : (c) 47.
- **Statut** : **confirmé** (V60a : 17 ; V60b : 501 ; V60c : 48), golden V60a, V60b, V60c.

### V61 — Seuil de 61 € et restitution
- **Foyers** : (a) C, 0DA = 1985, 1AJ = 19 444, 7DB = 1 000 ; (b) C, 1AJ = 19 444 ; (c) C, 1AJ = 15 000, 7AC = 10.
- **Lecture retenue (fiche)** : (a) impôt avant crédits 46 inférieur à 61 : mis à 0, restitution du crédit entier 500 ; (b) impôt 46 non mis en recouvrement ;
  (c) restitution inférieure à 8 € non effectuée.
- **Lecture alternative** : (a) restitution 454 (impôt net négatif) ; (c) restitution de 7.
- **Statut** : lecture retenue **INFIRMÉE** sur (a) (restitution 454 et non 500) et sur (c) (aucun seuil de 8 € : restitution 7) ; **confirmée** sur (b) (impôt net 46, montant restant à payer 0). Règle adoptée : D20 ; golden V61a, V61b, V61c et S61b, S61c, S61d, S61e, S61f, S61-pfu-a, S61-pfu-b.

### V62 — CDHR : B après réductions et après crédits J6
- **Foyers** : (a) C, 1AJ = 111 111, 3VG = 1 000 000, 7UF = 10 000 ; (b) C, 0DA = 1985, 1AJ = 111 111, 3VG = 1 000 000, 7DB = 10 000.
- **Lecture retenue (1)** : B calculé après réductions (a : CDHR 42 299) et après crédits J6 (b : 40 699) ; le 2CK reste hors de B (V39).
- **Lecture alternative (2)** : B avant réductions et crédits (J5) : CDHR 35 699 dans les deux cas.
- **Statut** : lecture 1 **confirmée** (V62a : 42 299 ; V62b : 40 699), golden V62a, V62b ; corrige D18 A7.

### V63 — Plafonnement global des avantages fiscaux
- **Foyer** : M, 0DA = 0DB = 1980, F = 3, 1AJ = 1BJ = 100 000, 7DQ cochée, 7DB = 20 000, 7GA = 7GB = 7GC = 4 000.
- **Lecture retenue** : garde 5 250 + salarié à domicile 9 000 = 14 250 ; excédent 4 250 ajouté à l'impôt avant crédits (38 423) ; impôt net 24 173.
- **Lecture alternative** : crédits non plafonnés (net 19 923).
- **Statut** : **confirmé** (« Plafonnement des avantages fiscaux » 4 250), golden V63.

### V64 — Réductions limitées à l'impôt après décote
- **Foyer** : C, 1AJ = 22 222, 2DC = 10 000, 7UF = 1 000.
- **Lecture retenue** : impôt après décote 445, réduction 660 limitée à 445, excédent perdu ; PFU 1 280 ; impôt net 1 280.
- **Lecture alternative** : excédent imputé sur le PFU (net 1 065).
- **Statut** : **confirmé** (réductions 445), golden V64.

### V65 — Salarié à domicile : majoration en résidence alternée
- **Foyer** : C, 0DA = 1950, H = 1, 1AJ = 55 556, 7DB = 15 000.
- **Lecture retenue** : plafond 12 000 + 1 500 (65 ans) + 750 = 14 250 : crédit 7 125 ; impôt net 75.
- **Lecture alternative** : majoration de 1 500 pour l'enfant en résidence alternée : 7 500.
- **Statut** : **confirmé** (7 125), golden V65.

### V66 — Cotisations syndicales et frais réels
- **Foyers** : C, 1AJ = 50 000, 7AC = 300 ; (a) 1AK = 4 000 ; (b) 1AK = 8 000.
- **Lecture retenue** : crédit dû si 1AK est inférieur au forfait (a : 198, revenu 45 000) ; nul si les frais réels sont retenus (b : 0, revenu 42 000).
- **Lecture alternative** : crédit nul dès que 1AK est saisi.
- **Statut** : **confirmé** (V66 : 198 ; V66b : 0), golden V66, V66b.

### V67 — Avance de janvier 8EA
- **Foyer** : C, 0DA = 1985, 1AJ = 55 556, 7DB = 4 000, 8EA = 1 200.
- **Lecture retenue** : crédit 2 000, impôt net 6 104, solde = 6 104 + 1 200 = 7 304.
- **Lecture alternative** : 8EA déduit du solde : 4 904.
- **Statut** : **confirmé** (7 304), golden V67.

### V68 — Dons : arrondi global ou par taux (inscrit au codage)
- **Décision d'origine** : D20 (un arrondi par dispositif). **Foyer** : C, 1AJ = 55 556, 7UD = 1, 7UF = 1.
- **Lecture retenue** : arrondi de la somme 0,75 + 0,66 = 1,41 : réduction 1 (test `Dons_arrondi_global_NON_SOURCE`).
- **Lecture alternative** : un arrondi par taux, 1 + 1 : réduction 2.
- **Statut** : ouvert (V58 et D20 ne discriminent pas).
- **Statut (2026-11-28, campagne J8)** : **INFIRMÉ** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28), campagne J8 (docs/fiscal/campagne-j8.md, D22) : réductions 2 (RREPA 1 + RDONS 1) : un arrondi par taux (lecture alternative). Corrigé (D22, divergence D4) ; golden `simulateur-j8-V68.json` ; test `Dons_V68_un_arrondi_par_taux_simulateur_1_plus_1_egale_2`.

### V69 — Dons : assiette de la limite de 20 % avec l'abattement 157 bis (inscrit au codage)
- **Décision d'origine** : D20. **Foyer** : C, 0DA = 1950 (plus de 65 ans), 1AS = 25 000, 7UF = 5 000.
- **Lecture retenue** : revenu net imposable 21 089 (pensions nettes 22 500 − 157 bis 1 411) ; limite 4 217,80 ; réduction avant limitation à l'impôt 2 784.
- **Lecture alternative** (fiche : revenu net global avant 157 bis, ligne 7 p. 382) : limite 4 500 ; réduction 2 970.
- **Statut** : ouvert, probablement non discriminant au simulateur : la limite étant atteinte, la réduction (≥ 0,132 × revenu imposable) dépasse l'impôt après décote (619 ici), si bien que les deux lectures donnent la même réduction imputée et le même impôt net. La limite n'est pas arrondie (non sourcé).
- **Statut (2026-11-28, campagne J8)** : **non discriminant** pour la limite de 20 % au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28), campagne J8 (docs/fiscal/campagne-j8.md, D22) (réduction imputée 619 = impôt après décote dans les deux lectures) ; le cas a en revanche révélé la divergence D3 (A du taux de prélèvement conservé à 619 alors que l'impôt net est nul), corrigée (D22). La limite reste NON SOURCÉE.

### V70 — Dons : report de l'excédent et ordre d'imputation des reports (inscrit au codage)
- **Décision d'origine** : D20. **Foyer** : C, 1AJ = 55 556, 7XS = 12 000, 7XT = 1 000.
- **Lecture retenue** : reports imputés du plus ancien au plus récent ; 7XS (12 000) retenu à hauteur de 10 000, 2 000 perdus ; 7XT (1 000) reportable ; réduction 6 600 (trace seulement).
- **Lecture alternative** : 7UF et dons de l'année imputés avant les reports, ou report non perdu.
- **Statut** : ouvert (le simulateur n'affiche pas le report généré, cas V59 et D-report ; sans effet sur l'impôt de l'année).
- **Statut (2026-11-28, campagne J8)** : **toujours non vérifiable** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28), campagne J8 (docs/fiscal/campagne-j8.md, D22) : le report de dons généré n'est pas affiché. Reste ouvert.

### V71 — CDHR : B négatif et plafonnement global dans B (inscrit au codage)
- **Décision d'origine** : D20. **Foyer** : C, 0DA = 1985, 1AJ = 20 000, 3VG = 1 000 000, 7DB = 20 000.
- **Lecture retenue** : impôt après décote 126 ; crédit salarié à domicile 6 000 supérieur : part « impôt » de B plafonnée à 0 ; B = 128 000 + 28 220 = 156 220, CDHR 47 380 ;
  l'excédent du plafonnement global n'entre pas dans B.
- **Lecture alternative** : B = 126 − 6 000 + 128 000 + 28 220 = 150 346, CDHR 53 254 ; ou excédent du plafonnement global compté dans B.
- **Statut** : ouvert (test `ImpotFoyer_B_de_la_CDHR_ne_devient_pas_negatif_NON_SOURCE`).
- **Statut (2026-11-28, campagne J8)** : **INFIRMÉ** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28), campagne J8 (docs/fiscal/campagne-j8.md, D22) : B de la CDHR 150 346, CDHR 53 254 : la part « impôt − réductions − crédits » de B n'est pas plafonnée à 0 (lecture alternative). Corrigé (D22, divergence D5) ; golden `simulateur-j8-V71.json`. Restent NON SOURCÉS : B total négatif, excédent du plafonnement global dans B.
- **Statut (2026-11-28, campagne J8, divergence J8-D8)** : excédent du plafonnement global dans B : **confirmé inclus** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28), cas D8a (excédent 250 : IMPCDHR 147 720, CDHR 55 880) et B33 (hors champ, excédent 1 : IMPCDHR 4 397 = B hors excédent 4 396 + 1) ; **corrigé** (D23, divergence J8-D8) ; golden `simulateur-j8-D8a.json`, `simulateur-j8-B33.json`. Reste NON SOURCÉ : B total négatif.

### V72 — Cotisations syndicales : arrondi du foyer ou par déclarant (inscrit au codage)
- **Décision d'origine** : D20. **Foyer** : M, 1AJ = 1 000, 1BJ = 1 000, 7AC = 1, 7AE = 1.
- **Lecture retenue** : somme 0,66 + 0,66 = 1,32 arrondie à 1 (Synd : 132 + 198 = 330 ne discrimine pas).
- **Lecture alternative** : un arrondi par déclarant : 1 + 1 = 2.
- **Statut** : ouvert (test `Syndicats_arrondi_de_la_somme_du_foyer_NON_SOURCE`).
- **Statut (2026-11-28, campagne J8)** : **confirmé** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28), campagne J8 (docs/fiscal/campagne-j8.md, D22) : crédit de cotisations syndicales 1 (arrondi de la somme du foyer, lecture retenue) ; golden `simulateur-j8-V72.json`.

### V73 — Avance 8EA avec restitution ou impôt sous le seuil (inscrit au codage)
- **Décision d'origine** : D20 (seul V67 est sourcé). **Foyers** : (a) C, 0DA = 1985, 1AJ = 19 444, 7DB = 1 000, 8EA = 100 ; (b) C, 1AJ = 19 444, 8EA = 100.
- **Lecture retenue** : solde = impôt net (négatif) ou montant mis en recouvrement + 8EA : (a) −454 + 100 = −354 ; (b) 0 + 100 = 100.
- **Lecture alternative** : (a) restitution intégrale 454 et avance due à part ; (b) impôt net 46 + 100 = 146 soumis au seuil de 61 €.
- **Statut** : ouvert (tests `ImpotFoyer_8EA_avec_restitution_NON_SOURCE`, `ImpotFoyer_8EA_avec_impot_sous_le_seuil_NON_SOURCE`).
- **Statut (2026-11-28, campagne J8)** : **confirmé** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28), campagne J8 (docs/fiscal/campagne-j8.md, D22) : (a) remboursement 354 ; (b) impôt net 46 affiché (NAPTIR) mais non mis en recouvrement, montant restant à payer 100 = 8EA (lecture retenue ; la lecture « seuil apprécié sur 46 + 100 » est infirmée) ; D7a : PAS remboursé en totalité avec 8EA ; golden `simulateur-j8-V73a`, `V73b`, `D7a`.

### V74 — Année de naissance absente (0DA) : écart de modèle avec le simulateur
- **Décision d'origine** : D20. **Foyer** : C, 1AJ = 55 556, 7DB = 14 000, sans 0DA.
- **Lecture retenue (moteur)** : année de naissance absente = moins de 65 ans : crédit 6 000 (test `SalarieDomicile_sans_annee_de_naissance_pas_de_majoration_NON_SOURCE`).
- **Lecture alternative (simulateur)** : sans 0DA, déclarant compté de plus de 65 ans : crédit 6 750.
- **Statut** : écart connu et volontaire, expliqué en D20 ; l'application devra exiger 0DA lorsque 7DB est saisi. Distinct de `RevenusPersonne.PlusDe65Ans` (art. 157 bis), non relié à 0DA.

### V75 — Nombre de cases de garde et de scolarité supérieur au nombre d'enfants (inscrit au codage)
- **Décision d'origine** : D20. **Foyers** : (a) C sans enfant, 1AJ = 55 556, 7GA = 1 000 ; (b) C sans enfant, 1AJ = 55 556, 7EA = 1 ; (c) C, F = 1, 7DL = 2.
- **Lecture retenue** : (a) et (b) rejetés par le modèle (un enfant par case, charge exclusive ou résidence alternée) ; 7DL = nombre d'ascendants APA, sans plafond autre que celui du dispositif.
- **Lecture alternative** : le simulateur accepte la saisie sans contrôle ou la refuse.
- **Statut** : ouvert (tests de `ModeleReductionsCreditsTests` ; contrôles non vérifiés au simulateur).
- **Statut (2026-11-28, campagne J8)** : **confirmé** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28), campagne J8 (docs/fiscal/campagne-j8.md, D22) : (a) refus « ENFANTS BENEFICIANT DE FRAIS DE GARDE > AU NOMBRE D'ENFANTS » ; (b) refus « TOTAL LIGNES 7 EA + 7 EC + 7 EF > TOTAL PAC (CODES F, J, N) » ; (c) 7DL = 2 accepté (crédit 2 500) ; golden de refus et `simulateur-j8-V75c.json`.

### V76 — Borne du seuil de mise en recouvrement : « strictement inférieur à 61 € »
- **Décision d'origine** : D20 (relecture après revue). **Foyers** : C, 0DA = 1985, 1AJ absent ; 2DC = 469, 477, 485.
- **Lecture retenue** : impôt avant crédits (PFU compris) strictement inférieur à 61 € : montant mis en recouvrement 0 ; égal ou supérieur à 61 € : dû.
- **Lecture alternative** : seuil inclusif (« inférieur ou égal à 61 € » non mis en recouvrement).
- **Statut** : **CONFIRMÉ** au simulateur officiel (consulté le 2026-11-28) : 2DC 469 : PFU 60, impôt avant crédits 60, PS 52 + 35 = 87, montant restant à payer 87 (IR mis en recouvrement 0) ;
  2DC 477 : PFU 61, PS 53 + 36 = 89, à payer 150 (IR dû 61 = 150 − 89) ; 2DC 485 : PFU 62, PS 54 + 36 = 90, à payer 152 (IR dû 62). Golden S61-borne-469, S61-borne-477, S61-borne-485.

## Cas du jalon J7 (D21) : prélèvement à la source

Résultats du simulateur officiel « Calcul de l'impôt 2026 sur les revenus 2025, modèle complet », consulté le 2026-11-28 (page de résultat et fiche de calcul du taux
https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/taux/taux_pas.php). Foyers fictifs saisis en cases de la déclaration ; 0DA = 1985 sauf mention. Golden `simulateur-j7-*.json` (38 cas : 35 + V87, V87b, V87c).

### V77 — Dénominateur F du taux : montants déclarés
- **Décision d'origine** : D21. **Foyer** : C, 0DA = 1985, 1AJ = 40 000 (puis variante FR : 1AK = 6 000).
- **Lecture retenue** : F = salaires et pensions pour leur montant déclaré (1AJ, 1AS… avant déduction de 10 % ou abattement, frais réels sans effet) : taux = 3 904 / 40 000 = 9,8 % ; variante FR : E = 3 304, F = 40 000, taux 8,3 %.
- **Lecture alternative** : F = revenus nets après déduction (36 000) : 10,8 % (V77) ; F = salaires nets après frais réels (34 000) : 9,7 % (FR).
- **Statut** : **CONFIRMÉ** au simulateur (golden V77 et FR : F = 40 000 dans les deux cas).

### V78 — Rapport B / C : RCM au barème, CSG déductible, PFU
- **Décision d'origine** : D21. **Foyers** : C, 1AJ = 40 000, 2DC = 10 000, 2OP (V78) ; + 2BH = 10 000 (V78b) ; 2DC = 10 000 sans 2OP (PFU) ; M, 0DB = 1955, 1AJ = 60 000, 1BS = 25 000, 2TR = 5 000, 2OP (MIX).
- **Lecture retenue** : E = arrondi(A × B / C) avec B = revenus du champ du PAS (36 000) et C = revenus avant CSG déductible, charges et 157 bis (42 000, RCM au barème compris) ; V78 : A = 5 704, E = 4 889, taux 12,2 % ; V78b : A = 5 500 (CSG déductible 680 hors de C), E = 4 714, taux 11,8 % ; le PFU (1 280) n'entre ni dans A ni dans C (taux 9,8 %) ; MIX : A = 10 658, C = 81 500, taux 11,8 %.
- **Lecture alternative** : pas de rapport B / C (E = A) : V78 14,3 % (5 704 / 40 000), V78b 13,8 % (5 500 / 40 000).
- **Statut** : **CONFIRMÉ** au simulateur (golden V78, V78b, PFU, MIX).

### V79 — Impôt inférieur à 61 € : numérateur nul
- **Décision d'origine** : D21. **Foyers** : C, 1AJ = 19 400 (impôt 40), 19 550 (impôt 60), 19 560 (impôt 62).
- **Lecture retenue** : si l'impôt avant crédits n'est pas mis en recouvrement (< 61 €), A = 0 : taux 0,0 % pour 40 et 60 ; 62 : E = 62, taux 0,3 %.
- **Lecture alternative** : A conservé (40) : E = 40, taux 0,2 %.
- **Statut** : **CONFIRMÉ** au simulateur (golden V79, B60, B62).

### V80 — Taux individualisé : conjoint faible, décote de 897 €, revenus communs
- **Décision d'origine** : D21. **Foyers** : M, 0DB = 1985, 1AJ = 80 000, 1BJ = 45 000 (V80) ; 1AJ = 80 000, 1BJ = 20 000 (V80b) ; 0CF = 2, 1AJ = 50 000, 1BJ = 30 000 (ENF) ; 1AJ = 50 000, 1BJ = 0 (I3) ; 1AJ = 50 000, 1BJ = 30 000, 4BE = 10 000 (I4) ; 1AJ = 1BJ = 40 000 (I5) ; MIX.
- **Lecture retenue** : conjoint aux revenus personnels les plus faibles : impôt sur ses revenus propres + moitié des revenus communs, moitié des parts, décote de la personne seule (forfait 897 €), même formule E / F ; autre conjoint = (E du foyer − taux non arrondi du conjoint faible × F propre − taux non arrondi du foyer × revenus communs soumis au PAS) / F propre. V80 : 16,0 % / 18,4 % / 11,7 % ; V80b : 13,2 % / 16,4 % / 0,6 % ; ENF : 5,2 % / 7,1 % / 2,1 % ; I3 : 4,0 % / 4,0 % / 0,0 % ; I4 : 11,4 % / 14,2 % / 6,7 % ; I5 : 9,8 % / 9,8 % / 9,8 % ; MIX : 11,8 % / 14,8 % / 4,5 %.
- **Lecture alternative** : (a) taux arrondis dans la déduction : I5 donne 9,7 % pour le déclarant 1 (infirmée) ; (b) sans décote pour le conjoint faible : V80b 15,6 % / 3,5 % (infirmée).
- **Statut** : **CONFIRMÉ** au simulateur (golden V80, V80b, ENF, I3, I4, I5, MIX). **NON SOURCÉ** (aucun golden) : conjoint 2 = déclarant 2 en cas d'égalité des revenus propres (le résultat est symétrique) ; moitié des charges déductibles et de l'abattement 157 bis imputée au conjoint faible ; plafond de l'abattement des pensions réparti au prorata ; revenus des personnes à charge traités comme revenus communs au taux de foyer ; taux individualisés nuls si l'impôt du foyer n'est pas recouvré ou si le taux nul s'applique ; le seuil de mise en recouvrement de 61 € n'est pas appliqué à l'impôt du conjoint faible (seul celui du foyer l'est) ; (tests `*_NON_SOURCE` de `TauxIndividualisePasTests`).
- **Statut (2026-11-28, campagne J8)** : **lecture partiellement INFIRMÉE** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28), campagne J8 (docs/fiscal/campagne-j8.md, D22) : dans la formule de l'autre conjoint, le simulateur utilise le taux **arrondi** du conjoint faible et le taux de foyer **arrondi** (T02 7,8, T10 19,6, A08 18,5, V57c 11,7 ; D2d, D2e départagent) ; à revenus propres égaux, les deux conjoints reçoivent le taux de foyer (I5, T29, D2a, D2c, D2f : 5,6 / 5,6), ce qui explique I5 (et non l'usage de taux non arrondis, D21). Corrigé (D22, divergence D2). Reste NON SOURCÉ : égalité appréciée sur les revenus nets (nets et déclarés égaux dans tous les golden) ; voir V88.

### V81 — Date d'effet des grilles de la loi de finances 2026 : 1er mai 2026 (non sourcé)
- **Décision d'origine** : D21. **Foyer** : salarié sans taux transmis, base mensuelle de 1 630 € en mars 2026 puis en juin 2026.
- **Lecture retenue** : grilles LF 2026 (art. 4 I.C) applicables aux revenus perçus à compter du 2026-05-01 (inférence de l'art. 4 II.B : premier jour du troisième mois suivant la promulgation du 2026-02-19) ; grilles 2025 du 2026-01-01 au 2026-04-30 : mars 2026, 1 630 € → 0,5 % ; juin 2026, 1 630 € → 0 %.
- **Lecture alternative** : grilles LF 2026 dès le 2026-01-01 : mars 2026, 1 630 € → 0 %.
- **Statut** : ouvert (non simulable : le simulateur n'affiche pas le taux par défaut) ; test `Base_de_1630_en_mars_2026_grille_2025_et_en_juin_2026_grille_LF_2026`.
- **Statut (2026-11-28, campagne J8)** : **toujours non vérifiable** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28), campagne J8 (docs/fiscal/campagne-j8.md, D22) : le taux par défaut n'est pas affiché. Reste ouvert.

### V82 — Acomptes : arrondi mensuel par ligne IR et PS
- **Décision d'origine** : D21. **Foyers** : C, 1AJ = 40 000, 4BE = 10 000 (V82, assiette 7 000, taux 12,8 %) ; 1AJ = 15 000, 4BE = 10 000 (AC1) ; 4BE = 10 050 (AC2) ; 4BA = 12 345 (AC3) ; 4BE = 10 014, 10 021, 10 112 (AR10014, AR10021, AR10112).
- **Lecture retenue** : acompte mensuel = arrondi(assiette × taux / 12) pour l'IR + arrondi(assiette × 17,2 % / 12) pour les prélèvements sociaux, chaque ligne arrondie séparément : V82 75 + 100 = 175 ; AC1 14 + 100 = 114 ; AC2 75 + 101 = 176 ; AC3 149 + 177 = 326 ; AR10014 175 ; AR10021 176 ; AR10112 176. Les acomptes utilisent le taux du foyer, non le taux individualisé (I4 : 167).
- **Lecture alternative** : (a) arrondi du total (AR10021 : 175,38 → 175) ; (b) arrondi annuel de chaque ligne (898 + 1 207) puis division par 12 (AR10021 : 175,4 → 175) ; la première est infirmée par AR10021 (176), la seconde aussi.
- **Statut** : **CONFIRMÉ** au simulateur (golden V82, AC1, AC2, AC3, AR10014, AR10021, AR10112, I4).

### V83 — Modulation à la baisse : seuil de 5 % et pondération 2/3 – 1/3 (non vérifiable)
- **Décision d'origine** : D21. **Foyer** : C, 0DA = 1985, 1AJ = 40 000 en 2025 (taux 9,8 % toute l'année), 1AJ estimé = 38 000 en 2026.
- **Lecture retenue** : taux modulé = taux de foyer du foyer estimé (3 364 / 38 000 = 8,9 %) ; prélèvement estimé 8,9 % × 38 000 = 3 382 ; prélèvement sans modulation 38 000 × (2/3 × 9,8 % + 1/3 × 9,8 %) = 3 724 ; écart 9,2 % supérieur à 5 % : baisse admise (art. 204 J III-1, III-4 : la pondération 2/3 – 1/3 vient d'une paraphrase, le texte exact n'a pas été relu — Légifrance inaccessible en lecture intégrale — et reste à confirmer) ; écart de 5 % exactement : refusé ; hausse toujours admise ; aucun arrondi des prélèvements.
- **Lecture alternative** : ancienne règle (baisse de plus de 10 % et de plus de 200 €, supprimée depuis 2023) : écart de 342 € mais de 9,2 % seulement : refus.
- **Statut** : ouvert, non vérifiable au simulateur (service authentifié « Gérer mon prélèvement à la source ») ; tests `ModulationPasTests` (`*_NON_SOURCE`).
- **Statut (2026-11-28, campagne J8)** : **toujours non vérifiable** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28), campagne J8 (docs/fiscal/campagne-j8.md, D22) : la modulation relève du service authentifié. Reste ouvert.

### V84 — Régularisation : 8HV / 8HW, aucun seuil de 8 €, PAS restitué en totalité sous 61 €
- **Décision d'origine** : D21. **Foyers** : C, 0DA = 1985, 1AJ = 40 000 avec 8HV = 3 600 (R1), 4 000 (R2), 3 909 (R4) ; 1AJ = 19 400, 8HV = 50 (R3) ; 1AJ = 40 000, 4BE = 10 000, 8HV = 3 000, 8HW = 800 (R5) ; 1AJ = 40 000, 7UF = 1 000, 8HV = 3 000 (R6) ; 1AJ = 19 444, 7DB = 1 000, 8HV = 100 (R7).
- **Lecture retenue** : solde = impôt sur le revenu dû (impôt net, 0 si non mis en recouvrement, négatif si restitution de crédits) − (8HV + 8IV) − (8HW + 8IW) : R1 304 à payer ; R2 96 remboursés ; R3 50 remboursés (impôt 40 non recouvré) ; R4 5 remboursés ; R5 2 204 + prélèvements sociaux 1 204 = 3 408 restant à payer ; R6 3 244 − 3 000 = 244 ; R7 −454 − 100 = −554.
- **Lecture alternative** : seuil de restitution de 8 € (R4 : 5 € non remboursés) ; PAS conservé sous le seuil de 61 € (R3).
- **Statut** : **CONFIRMÉ** au simulateur (golden R1 à R7). **NON SOURCÉ** : 8EA conservé dans le solde comme en J6 ; prélèvements sociaux non compensés avec un remboursement d'impôt ; 8HX et 8IX déduits des prélèvements sociaux (tests `RegularisationPasTests` `*_NON_SOURCE`).
- **Statut (2026-11-28, campagne J8)** : **lecture NON SOURCÉE INFIRMÉE** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28), campagne J8 (docs/fiscal/campagne-j8.md, D22) : les prélèvements sociaux SONT compensés avec le solde d'impôt : montant global = solde d'IR (8EA compris) + (PS dus − 8HX − 8IX), à payer s'il est positif, remboursé s'il est négatif (T04 : −2 469 + 558 → 1 911 remboursés ; T27 : excédent d'acomptes 8HX de 152 remboursé avec l'impôt → 2 768). Corrigé (D22, divergence D1).

### V85 — Taux nul de l'art. 204 H II (non vérifiable : deux années)
- **Décision d'origine** : D21. **Foyers** : C, 0DA = 1985, 1AJ = 19 400 avec l'indicateur « impôt nul les deux dernières années » (non discriminant) ; C, 1AJ = 32 000 avec le même indicateur (discriminant).
- **Lecture retenue** : taux 0 % si l'indicateur est coché et si le revenu fiscal de référence est strictement inférieur à 29 310 € × nombre de parts (RFR de l'année des revenus calculé par le moteur, faute de RFR de l'année précédente) ; 1AJ = 19 400 : 0 % ; 1AJ = 32 000 (RFR 28 800) : 0 %.
- **Lecture alternative** : sans cette règle : 1AJ = 19 400 donne aussi 0 % (impôt de 40 non recouvré, V79 : le cas n'est pas discriminant) ; 1AJ = 32 000 : 1 851 / 32 000 = 5,8 %.
- **Statut** : ouvert, non vérifiable au simulateur (une seule année) ; l'indicateur est saisi (`PrelevementSourceFoyer.ImpotNulDeuxDernieresAnnees`) ; tests `Taux_nul_204_H_II_*_NON_SOURCE` et `Cas_V85_*`. Limites : le RFR utilisé est celui des revenus 2025, non celui de la « dernière année » ; les taux individualisés sont aussi nuls.
- **Statut (2026-11-28, campagne J8)** : **toujours non vérifiable** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28), campagne J8 (docs/fiscal/campagne-j8.md, D22) : une seule année saisissable. Reste ouvert.

### V86 — Acompte trimestriel (inscrit au codage)
- **Décision d'origine** : D21. **Foyer** : C, 0DA = 1985, 1AJ = 40 000, 4BE = 10 021 (assiette 7 015, taux 12,8 %).
- **Lecture retenue** : trimestriel = arrondi(assiette × taux / 4) + arrondi(assiette × 17,2 % / 4) = 224 + 302 = 526 (mensuel : 75 + 101 = 176).
- **Lecture alternative** : trois mensualités arrondies (3 × 176 = 528).
- **Statut** : ouvert (option non simulable) ; tests `Acompte_trimestriel_NON_SOURCE`, `Cas_V86_acompte_trimestriel_distinct_de_trois_mensualites_NON_SOURCE`.
- **Statut (2026-11-28, campagne J8)** : **toujours non vérifiable** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28), campagne J8 (docs/fiscal/campagne-j8.md, D22) : aucune option trimestrielle (seul l'acompte mensuel est affiché). Reste ouvert.

### V87 — Seuil de 5 € par versement d'acompte : non appliqué par le simulateur
- **Décision d'origine** : D21. **Foyers** (C, 0DA = 1985) : V87 : 1AJ = 40 000, 4BE = 400 ; V87b : 1AJ = 15 000, 4BE = 300 ; V87c : 1AJ = 40 000, 4BE = 200.
- **Résultats du simulateur** (consulté le 2026-11-28) : V87 : taux 9,9 %, E 3 988, F 40 280, PS 48, acompte mensuel 6 € ; V87b : impôt 0, taux 0, PS 36, acompte mensuel affiché 3 € ; V87c : taux 9,8 %, E 3 946, F 40 140, PS 25, acompte mensuel affiché 3 €.
- **Lecture initialement retenue (INFIRMÉE)** : seuil de 5 € (art. 1663 C) appliqué au total IR + PS de l'échéance : V87b et V87c non dus.
- **Règle adoptée** : aucun seuil de 5 € dans l'acompte calculé (aligné sur le simulateur, comme le seuil de 8 € en D20) ; le paramètre `seuilVersementAcompte` reste dans `pas.json`, documenté « non appliqué (V87, simulateur) ». Lecture alternative écartée : seuil par ligne ou sur le total.
- **Statut** : **CONFIRMÉ** au simulateur (golden V87, V87b, V87c) ; l'acompte trimestriel (V86) reste non sourcé et suit la même absence de seuil.

## Cas ajoutés au jalon J8 (D22)

### V88 — Taux individualisés à revenus propres égaux : revenus nets ou déclarés (inscrit au codage)
- **Décision d'origine** : D22 (divergence D2). **Foyer discriminant à construire** : M, deux déclarants aux salaires déclarés égaux mais frais réels différents (ex. 1AJ = 1BJ = 40 000, 1AK = 6 000), ou salaire et pension de même montant déclaré.
- **Lecture retenue** : égalité appréciée sur les revenus propres **nets** : taux de foyer pour les deux conjoints.
- **Lecture alternative** : égalité appréciée sur les montants déclarés.
- **Statut** : ouvert (tous les golden ont des revenus nets et déclarés égaux ; test `D2_*` de `DivergenceJ8D2Tests`).

### V89 — Prélèvements sociaux sous 61 € avec des acomptes 8HX supérieurs (inscrit au codage)
- **Décision d'origine** : D22 (divergence D6). **Foyer** : C, 0DA = 1985, 1AJ = 30 000, 2TR = 200 (PS 37), 8HX = 50.
- **Lecture retenue** : PS dus 0 (sous le seuil), acomptes 8HX imputés en entier : 50 remboursés avec le solde.
- **Lecture alternative** : PS sous le seuil ramenés à 0 mais acomptes 8HX limités, ou PS dus maintenus quand des acomptes ont été versés.
- **Statut** : ouvert (D6d a des acomptes 50 inférieurs aux PS 56 ; non discriminant).


## Cas du jalon J9 (D24) : optimiseur

### V90 — Dons 7UF jusqu'au plafond de 20 % du revenu imposable : limite lue dans le moteur
- **Décision d'origine** : D24 (effet marginal des dons). **Foyer** : C, 0DA = 1985, 1AJ = 60 000 ; 7UF = 0, puis 5 400, puis 10 800 (plafond lu : 20 % × 54 000).
- **Lecture retenue** : limite = 20 % du revenu imposable ; au plafond, réduction de 66 % de 10 800 imputée.
- **Lecture alternative** : assiette ou limite différente (le simulateur plafonnerait 7UF avant 10 800).
- **Statut (2026-11-28)** : **confirmé** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28) : impôt net 9 304, 5 740, 2 176 ; golden simulateur-j9-OPT4a, OPT4b, OPT4c.

### V91 — PER 6NS jusqu'au plafond 6PS, sans reliquats
- **Décision d'origine** : D24 (effet marginal du PER). **Foyer** : C, 0DA = 1985, 1AJ = 60 000, 6PS = 5 000 ; 6NS = 1 000, puis 3 000, puis 5 000.
- **Lecture retenue** : déduction = min(6NS ; plafond disponible) ; au plafond, 6NS = 6PS est entièrement déduit.
- **Lecture alternative** : déduction limitée en dessous du plafond saisi.
- **Statut (2026-11-28)** : **confirmé** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28) : impôt net 9 004, 8 404, 7 804 ; golden simulateur-j9-OPT5a, OPT5b, OPT5c.

### V92 — Cas combiné : frais réels, 2OP et régime réel foncier sur un couple
- **Décision d'origine** : D24 (variantes cartésiennes). **Foyer** : M, 0DA = 1985, 0DB = 1987, 0CF = 2, 1AJ = 52 000, 1BJ = 34 000, 2DC = 6 000, 2TR = 1 500, 4BE = 9 000 (variantes : 1AK 7 000, 1BK 4 500, 2OP, 4BA 3 000 à la place de 4BE).
- **Lecture retenue** : chaque levier s'applique indépendamment, RFR et taux de foyer recalculés.
- **Lecture alternative** : interaction non modélisée entre 2OP et le régime réel (RFR ou taux de foyer différents).
- **Statut (2026-11-28)** : **confirmé** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28) : impôt net 8 664, 8 694, 6 804, 7 374 ; RFR, taux de foyer et prélèvements sociaux égaux ; golden simulateur-j9-OPT6a à OPT6d.

### V93 — 2OP contre PFU à revenu élevé et à revenu faible ; frais réels et micro-foncier au réel
- **Décision d'origine** : D24. **Foyers** : C, 0DA = 1985 : 1AJ = 40 000 ou 12 000, 2DC = 8 000, 2TR = 2 000 ou 1 000, avec et sans 2OP ; 1AJ = 40 000 avec 1AK 6 000 ou 3 000 ; 4BE 10 000 ou 4BA 2 000 ; 4BA 3 000 contre 4BE 16 000.
- **Lecture retenue** : le moteur reproduit le simulateur dans les deux sens de 2OP, le forfait reste appliqué si les frais réels lui sont inférieurs (V55), 4BE > 15 000 est refusé (V37).
- **Lecture alternative** : sens de l'écart inversé selon le niveau de revenu.
- **Statut (2026-11-28)** : **confirmé** au simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28) ; golden simulateur-j9-OPT1a à OPT3d (OPT3d : refus « LE MONTANT PORTE LIGNE 4BE NE PEUT DEPASSER 15000 E », refusé aussi par le moteur).

### V94 — Plafond des dons avec excédent de 7UD / 7UQ basculé à 66 %
- **Décision d'origine** : D24. **Foyer fictif** : C, 0DA = 1985, 1AJ = 60 000, 7UD = 1 500, 7UF = 2 000 (excédent de 500 de 7UD à 66 %).
- **Lecture retenue** : l'excédent entre dans la base à 66 % avant la limite de 20 % ; plafond disponible de 7UF = limite − (7UF + excédent).
- **Lecture alternative** : l'excédent n'est pas compté dans la limite restant disponible pour 7UF.
- **Statut** : ouvert (foyer à soumettre ; non couvert par le jeu J9).

### V95 — PER avec reliquats (6PS : champs A, C, D) et mutualisation 6QR
- **Décision d'origine** : D24. **Foyer fictif** : M, 0DA = 1985, 0DB = 1987, 1AJ = 50 000, 1BJ = 40 000, 6QR cochée, 6NS = 1 000, 6PS = 5 000, 6NT = 500, 6PT = 4 000 (+ reliquat de 200 sur le plafond de 6PT).
- **Lecture retenue** : plafond disponible additionné des deux déclarants (reliquats N-1 à N-3 compris), moins les cotisations des deux.
- **Lecture alternative** : plafonds restant propres à chaque déclarant malgré 6QR, ou reliquats non cumulés.
- **Statut** : ouvert (foyer à soumettre). Champ manquant à l'outil : `simulateur.py` n'envoie que le champ B de 6PS / 6PT (`APS=0&BPS=<montant>&CPS=0&DPS=0`) ; les reliquats se saisissent dans les champs A, C et D de 6PS (et 6PT) : à ajouter à l'outil avant de soumettre ce foyer.

## Cas de D25 : périmètre du seuil de 61 € des prélèvements sociaux

### V96 — PS sur un RCM (2TR) sous le seuil de 61 € : PS prélevés à la source inclus ou non (E6)
- **Décision d'origine** : D25 (CSS art. L136-6 III ; périmètre exact). **Foyer fictif** : C, 0DA = 1985, 1AJ = 30 000, 2TR = 320 (PS par composante : 11,1 % × 320 = 35,52 → 36 ; 7,5 % × 320 = 24 ; total 60).
- **Lecture retenue** (moteur, cohérente avec V89 : 2TR = 200 → 22 + 15 = 37) : PS de 2TR calculés par le rôle et inclus dans le total comparé à 61 € ; PS 60 affichés, 60 < 61 : 0 dû.
- **Lecture alternative** : PS des produits de placement déjà prélevés à la source (CSS art. L136-7) exclus de l'assiette et du seuil ; PS affichés 0 et 0 dû (alternative 1) ; ou PS de 2TR traités à part du seuil : 60 dus (alternative 2).
- **Statut (2026-11-28)** : ouvert (à soumettre au simulateur officiel ; foyer non couvert par les golden J8 ni J9).


## Cas de D42 : location meublée non professionnelle (jalon J15, partie 1)

### V97 — Ordre d'imputation des déficits antérieurs 5GA à 5GJ et solde de 5GA perdu
- **Décision d'origine** : D42 R5 (CGI art. 156 I 1° ter : l'ordre d'imputation n'est pas fixé par le texte). **Foyer fictif** : C, 0DA = 1980, 1AJ = 30 000, 5NA = 1 000, 5GA = 3 000, 5GB = 500.
- **Lecture retenue** (moteur) : imputation du plus ancien (5GA) au plus récent (5GJ) ; 1 000 imputés sur 5GA ; restent 2 000 sur 5GA, **perdus après 2025** (dix ans), et 500 sur 5GB reportables ; le déficit de l'année s'ajoute aux reports restants (exemple : 5NY au lieu de 5NA).
- **Lecture alternative** : imputation du plus récent au plus ancien (1 000 imputés sur 5GB : restent 3 000 sur 5GA, perdus, et 0 sur 5GB), ou imputation proportionnelle.
- **Statut (2026-11-29)** : **non discriminant au simulateur** : l'impôt, la base des prélèvements sociaux et le résultat ne dépendent que du total des déficits imputé (golden simulateur-j15-L08, L09, L10) ; les reports restants sont un affichage d'ImpotSource, que le simulateur ne calcule pas. À confirmer par un texte (BOFiP, non accessible) ; le calcul fiscal de l'année n'est pas affecté.

### V98 — Comparaison des conditions du loueur en meublé professionnel (LMP)
- **Décision d'origine** : D42 R7 (CGI art. 155 IV 2). **Foyer fictif** : C, 0DA = 1980, 1AJ = 10 000, 5NA = 30 000 (golden L14 : calcul inchangé au simulateur) ; variantes : 1AJ = 20 000 avec 1AS = 5 000 (pensions) ; 5NI = 25 000 avec 1AJ = 25 000.
- **Lecture retenue** (moteur) : recettes du foyer (micro, plus 5NA et 5NM comme minorant des recettes) > 23 000 € et > revenus d'activité du foyer pris **nets catégoriels** (salaires après déduction de 10 % ou frais réels, pensions après abattement ; art. 79) ; pensions incluses ; autres BIC, BA, BNC et art. 62 hors périmètre, donc nuls. Alerte seulement, aucun effet de calcul.
- **Lecture alternative** : comparaison aux revenus d'activité **bruts** (montants déclarés 1AJ, 1AS) ; ou pensions exclues des revenus d'activité (un retraité n'exerce pas d'activité).
- **Statut (2026-11-29)** : **ouvert** : le simulateur ne produit aucune alerte (L14 : aucun message, aucun effet) ; la lecture dépend d'un texte ou du BOFiP (inaccessible). Les lectures nette et brute ne diffèrent que dans une bande étroite (recettes entre le net et le brut des revenus d'activité).

### V99 — Base du prélèvement à la source des BIC : plancher par personne, déficits imputés, taux individualisés
- **Décision d'origine** : D42 R8 ; non sourcé hors golden. **Foyer fictif** : M, 0DA = 1980, 0DB = 1982, 1AJ = 30 000, 1BJ = 20 000, 5NA = 10 000, 5OY = 4 000, 5OM = 3 000, 5XE = 1 000, 5OK = 2 000 (golden L07).
- **Lecture retenue** (moteur) : la base du PAS (LOCNPROTAUX, B, C, F) est la somme des résultats **positifs par personne** (D1 : 10 000 ; D2 : −600 compté 0 ; base 10 000, alors que le résultat imposable du foyer est 9 400), moins les déficits antérieurs imputés (L08, L10) ; taux individualisés : résultat de chaque déclarant dans ses revenus propres (L04 : 18,9 % et 6,7 % ; L07 : 8,3 % et 0,6 %), celui des personnes à charge commun par moitié.
- **Lecture alternative** : base du PAS = résultat du foyer après compensation (9 400, taux de foyer 5,8 % au lieu de 5,7 %, infirmée par L07) ; comparaison des revenus propres des conjoints avec ou sans BIC pour désigner le conjoint aux revenus les plus faibles.
- **Statut (2026-11-29)** : **confirmé par les golden** L04, L07, L10, L19 pour le plancher par personne et les taux individualisés ; **ouverts** (aucun golden) : couple avec déficit antérieur imputé réparti entre les personnes (moteur : au prorata des résultats positifs, non arrondi), personnes à charge avec BIC dans un couple (commun par moitié), résultat du foyer ≤ 0 avec une personne bénéficiaire (moteur : base de cette personne conservée), désignation du conjoint le plus faible sur les revenus hors BIC.


## Cas de D43 : location meublée au réel, immobilisations (jalon J17)

Ces cas portent sur des **biens fictifs saisis dans le module** (immobilisations, durées, dates), **pas sur des cases de la déclaration** : aucun n'est saisissable au simulateur officiel, qui part du
**résultat** (5NA / 5NY) et ne connaît ni les immobilisations ni les amortissements. Statut commun : **non vérifiable au simulateur** ; les golden `lmnp-amort-*.json` sont des cas construits
(double calcul du verificateur-fiscal, 2026-11-30) ou des exemples officiels BOFiP (O1, O2) ; fiches BOFiP lues hors dépôt (`docs/fiscal/lmnp-reel-cadrage.md` § 8).

### V101 — Durées d'amortissement (structure, composants, mobilier, travaux)
- **Décision d'origine** : D43 (arbitrage 2). **Bien fictif** : C1 (terrain 50 000 ; structure 200 000 sur 40 ans) ; C3 (mobilier 10 000 sur 5 ans).
- **Lecture retenue** (moteur) : durée **saisie** par l'utilisateur, en années entières ≥ 1, obligatoire sauf terrain, **aucune valeur par défaut** ni plage contrôlée.
- **Lecture alternative** : durées par défaut indicatives par nature (ou plages d'usage contrôlées).
- **Statut (2026-11-30)** : non vérifiable au simulateur (il part du résultat) ; **partiellement levé** par le BOFiP : durée réelle d'utilisation dans la limite des usages, aucun chiffre (BOI-BIC-AMT-10-40-20170104 § 1) ; fiche à lire pour les durées usuelles : BOI-BIC-AMT-10-40-10 et -30.

### V102 — Liste des composants et méthode applicable au loueur en meublé
- **Décision d'origine** : D43. **Bien fictif** : C5 (toiture de 20 000 sur 20 ans remplacée par un composant de 25 000 sur 25 ans le 2025-05-27).
- **Lecture retenue** : composants **libres** saisis (structure, composants, travaux, mobilier), amortis chacun sur son prix de revient ; un bien = le logement et ses meubles ; sortie d'un composant remplacé (VNC de sortie exposée pour J18).
- **Lecture alternative** : liste de composants imposée, ou amortissement du seul immeuble en bloc.
- **Statut (2026-11-30)** : non vérifiable au simulateur ; **partiellement levé** : droit commun applicable au loueur en meublé, l'amortissement couvre l'immeuble et les meubles (BOI-BIC-AMT-10-30-20-20130923 § 70, 80 ; BOI-BIC-CHAMP-40-20-20260819 § 56, 57) ; liste des composants non fournie (série BOI-BIC-AMT-10-20, à lire).

### V103 — Immobilisations de faible valeur (500 € HT)
- **Décision d'origine** : D43. **Bien fictif** : mobilier de 400 € saisi en immobilisation (amorti) ou en charge (classement par l'utilisateur).
- **Lecture retenue** : **non modélisée** : aucun seuil automatique ; l'utilisateur classe chaque bien (immobilisation ou charge).
- **Lecture alternative** : bascule automatique en charge sous 500 € HT.
- **Statut (2026-11-30)** : non vérifiable au simulateur ; **partiellement levé** : tolérance **facultative** (BOI-BIC-CHG-20-30-10-20170301 § 1, 20, 30, 40), mobilier : renouvellement courant seulement, équipement initial exclu ; meublé et HT / TTC non traités par la fiche ; seuil automatique non soutenu.

### V104 — Point de départ de l'amortissement
- **Décision d'origine** : D43 (§ 8.3 de la note). **Bien fictif** : C3 (mobilier mis en service le 2020-07-02 ; fin du plan le 2025-07-02) ; mise en service le 2024-02-29 sur 3 ans : fin du plan le 2027-02-28.
- **Lecture retenue** : date de **mise en service saisie** par immobilisation, obligatoire ; aucune dotation avant ; fin du plan = mise en service + durée en années (`DateOnly.AddYears` : 29 février devient 28 février d'une année non bissextile) ; immobilisation mise en service après le 31/12/N exclue de l'exercice N.
- **Lecture alternative** : date d'acquisition, ou début de la location ; fin de plan au 1er mars pour un 29 février.
- **Statut (2026-11-30)** : non vérifiable au simulateur ; **non sourcé par le BOFiP** (règle Robien, RFPI-SPEC-20-20-30, non transposable au BIC) ; fiche à lire : BOI-BIC-AMT-20-10.
- **Statut (2026-11-30, J18)** : **levé en principe** : départ au jour de la mise en service effective, exception de la date d'acquisition si dépréciation antérieure prouvée (BOI-BIC-AMT-20-10-20120912 § 110, 120, 140, 160) ; lecture J17 confirmée, exception couverte par la saisie ; voir § 8.5 de `docs/fiscal/lmnp-reel-cadrage.md`.

### V105 — Prorata temporis et dernière année
- **Décision d'origine** : D43 (§ 8.3). **Bien fictif** : C1 (mise en service le 2025-10-20 : 73 jours, dotation 1 000) ; C3 (2020 bissextile : 183 jours / 366 ; dernière année 1 000 résiduel au lieu de 997,26…) ; C5 (sortie le 2025-05-27 : 146 jours ; remplacement : 219 jours).
- **Lecture retenue** : jours de l'exercice dans [max(mise en service, 1er janvier), min(fin du plan, sortie, 1er janvier suivant)) (jour de mise en service compté, jour de sortie non compté) ; dotation = base × jours / (durée × jours de l'année) en **une division** ; l'année qui contient le jour précédant la fin du plan reçoit le **résiduel** (base − cumul antérieur, la somme des dotations égale la base) ; **aucun arrondi en J17** (l'arrondi à l'euro de la 2033-NOT-SD p. 6 s'appliquera en J18).
- **Lecture alternative** : base de 360 jours (mois de 30 jours), prorata au mois, dernière année calculée par la formule (écart de 2,74 sur C3) ou dotation arrondie à chaque année.
- **Statut (2026-11-30)** : non vérifiable au simulateur ; **non sourcé par le BOFiP** ; fiche à lire : BOI-BIC-AMT-20-10 (linéaire : point de départ, prorata). Seul le cas à année pleine (O1, O2) est officiel.
- **Statut (2026-11-30, J18)** : **partiellement levé** : annuité = prix de revient / durée (§ 190), première annuité au prorata du temps écoulé **décompté en jours** (§ 240), sortie en cours d'exercice : dotation pour la période d'utilisation (§ 250), cumul plafonné au prix de revient (§ 210) (BOI-BIC-AMT-20-10-20120912, § 190 à 250) ; jours exacts confirmés (base 360 jours sans appui) ; dénominateur, dernière année, jour de sortie et arrondi non écrits : lecture maintenue, aucune contradiction ; voir § 8.5 du cadrage.
- **Statut (2026-11-30, J19)** : **inchangé** : la base de 360 jours de BOI-BIC-AMT-20-40-10-20-20170301 § 250 est propre aux sociétés de personnes (rien de transposable) ; lecture en jours exacts maintenue ; la période de location d'un bien (prorata en jours de la fraction limitée) est un cas distinct : V122.

### V106 — Amortissement linéaire seul
- **Décision d'origine** : D43. **Bien fictif** : O1 (160 000 sur 4 ans : 40 000 par an).
- **Lecture retenue** : **linéaire seul**, aucun dégressif ni mode dérogatoire.
- **Lecture alternative** : dégressif admis pour certains composants (logement neuf, mobilier).
- **Statut (2026-11-30)** : non vérifiable au simulateur ; **partiellement levé** : dégressif exclu pour les biens usagés à l'acquisition et ceux de durée < 3 ans (BOI-BIC-AMT-20-20-20-30-20120912 § 1, 10, 60) ; logement neuf non tranché ; lecture retenue non infirmée.

### V113 — Frais d'acquisition incorporés : ventilation entre terrain et construction
- **Décision d'origine** : D43 (option globale irrévocable, CGI ann. III art. 38 quinquies, 1, a). **Bien fictif** : C2 (frais 12 500 ; terrain 50 000, structure 200 000).
- **Lecture retenue** : frais incorporés répartis entre les immobilisations **Terrain et Construction** du bien **au prorata de leurs valeurs d'origine**, dans l'ordre de saisie, le reste de la division au **dernier** élément Terrain ou Construction ; mobilier et travaux n'en reçoivent pas ; base = valeur + frais, sans valeur résiduelle ; frais d'un bien sans terrain ni construction : refus avec message ; frais en charge : montant exposé pour J18, rien dans les immobilisations. C2 : terrain 2 500, structure 10 000, dotation 1 050.
- **Lecture alternative** : frais entièrement sur la construction (base de la structure 212 500, dotation 212 500 × 73 / 14 600 = 1 062,50 au lieu de 1 050), ou ventilation selon une quote-part forfaitaire.
- **Statut (2026-11-30)** : non vérifiable au simulateur ; **non sourcé par le BOFiP** : base = prix de revient sans valeur résiduelle (BOI-BIC-AMT-10-30-20-20130923 § 20), mais aucune règle de ventilation ; fiches à lire : BOI-BIC-AMT-10-30-10 et fiche de l'annexe III art. 38 quinquies.

## Cas de D43 : compte de résultat et art. 39 C II (jalon J18)

Ajout du 2026-11-30 (jalon J18, passe 2). Comme les cas du jalon J17, ces cas portent sur des **biens fictifs saisis dans le module** (totaux annuels, immobilisations), **pas sur des cases de la déclaration** :
aucun n'est saisissable au simulateur officiel, qui part du **résultat** (5NA / 5NY) et ne connaît ni les recettes, ni les charges, ni les amortissements. Statut commun : **non vérifiable au simulateur**.
Les golden `lmnp-res-C1.json` à `lmnp-res-C8.json` (exercice 2025, `"Nature": "construit"`, `"FoyerFictif": true`) sont des cas construits : **aucun exemple chiffré de l'art. 39 C n'est publié** dans les fiches lues
(BOI-BIC-AMT-20-40-10-20120912 n'est qu'un sommaire, voir § 8.5 de `docs/fiscal/lmnp-reel-cadrage.md`). Les valeurs citées ci-dessous sont celles des golden. Fiche à lire pour lever V108, V110, V112, V119 : BOI-BIC-AMT-20-40-10-20.

### V107 — Rattachement des recettes et comptabilité super-simplifiée
- **Décision d'origine** : D43 (arbitrage 6). **Bien fictif** : C1 (loyers 12 000, charges 3 000, dotation 5 000).
- **Lecture retenue** : les recettes et charges sont des **totaux annuels saisis** par l'utilisateur ; la case « comptabilité super-simplifiée » (CGI art. 302 septies A ter A) est **recopiée dans le résultat et tracée, sans effet de calcul**. Résultat C1 : **4 000** que la case soit cochée ou non.
- **Lecture alternative** : le moteur distingue créances acquises et encaissements (loyers de décembre encaissés en janvier : si 1 000 de loyers sont encaissés après la clôture, la lecture « encaissements » donne des recettes de 11 000 et un résultat de 3 000 ; la lecture « créances acquises » 12 000 et 4 000).
- **Statut (2026-11-30)** : non vérifiable au simulateur ; **non sourcé** (CHAMP-40-20 § 56 : le réel suppose une comptabilité, rien sur le rattachement des loyers).
- **Statut (2026-11-30, J19)** : **partiellement levé** : le loyer de la limite est le loyer **acquis** (couru), quelle que soit la date de perception, augmenté des dépenses du propriétaire mises à la charge du locataire (BOI-BIC-AMT-20-40-10-20-20170301 § 50) ; la lecture « encaissements » est contredite pour la limite ; les totaux annuels saisis sont à entendre comme des loyers courus ; aucun chiffre de C1 contredit ; comptabilité super-simplifiée : toujours sans effet de calcul.

### V108 — Ordre d'imputation de l'art. 39 C II
- **Décision d'origine** : D43 (§ 6 de la note). **Bien fictif** : C4 (stock {2023 : 1 000 ; 2024 : 3 000}, loyers 10 000, charges 2 000, dotation 5 000).
- **Lecture retenue** : plafond P = loyers − autres charges = 8 000 ; **dotation de l'exercice d'abord** (5 000), puis les différés antérieurs **du plus ancien au plus récent** dans le reste de 3 000 : 2023 : 1 000, 2024 : 2 000. Résultat fiscal **0** ; stock de fin **{2024 : 1 000}**.
- **Lecture alternative** : différés antérieurs d'abord (1 000 + 3 000 = 4 000), puis dotation de l'exercice dans le reste (4 000) : résultat fiscal **0** (même total déduit, 8 000) ; stock de fin **{2025 : 1 000}**.
- **Statut (2026-11-30)** : non vérifiable au simulateur ; **non sourcé** (seul le texte de l'art. 39 C II, 3 : « déduit des exercices suivants dans les mêmes limites », sans ordre) ; fiche à lire : BOI-BIC-AMT-20-40-10-20. Le total déduit de l'exercice est identique dans les deux ordres : seul le suivi du stock par origine diffère.
- **Statut (2026-11-30, J19)** : **levé pour la dotation d'abord** : les amortissements différés se déduisent **en sus de l'annuité normale** de l'exercice, dans le reste de la limite (BOI-BIC-AMT-20-40-10-30-20120912 § 10, 40) ; lecture J18 confirmée (golden C4 inchangé). L'ordre entre années d'origine (et, en J19, entre biens) n'est pas fixé : nouveau cas **V121**.

### V109 — Limite de l'art. 39 C II appréciée par bien
- **Décision d'origine** : D43 (arbitrage 4). **Bien fictif** : C5 (deux biens du même titulaire : A loyers 9 000, charges 2 000, dotation 3 000 ; B loyers 4 000, charges 1 000, dotation 5 000).
- **Lecture retenue** : limite **par bien** (le logement et ses meubles) : A déduit 3 000 (fiscal 4 000) ; B plafonné à 3 000, différé 2 000 (fiscal 0) ; les résultats des biens d'un titulaire se compensent : résultat du titulaire **4 000**.
- **Lecture alternative** : limite **globale** pour l'activité du titulaire (plafond 13 000 − 3 000 = 10 000 ≥ 8 000) : tout est déduit, résultat du titulaire **2 000**, aucun différé.
- **Statut (2026-11-30)** : non vérifiable au simulateur ; **partiellement levé** : limite appréciée par bien loué, le bien étant le logement et ses meubles sous une limite commune (BOI-BIC-CHAMP-40-20-20260819 § 57) ; bien loué une partie de l'année, indivision : non traités.
- **Statut (2026-11-30, J19)** : **levé : limite globale par titulaire** (BOI-BIC-AMT-20-40-10-20-20170301 § 100) : plafond = somme des loyers acquis − somme des autres charges afférentes de tous les biens loués du titulaire ; fraction exclue répartie entre les biens dont l'amortissement excède leur loyer net (répartition : nouveau cas **V120**). La **lecture retenue de J18 (limite par bien) est contredite** : C5 donnait un résultat de titulaire de 4 000 ; la lecture alternative ci-dessus (2 000) est la bonne. Le golden figé `lmnp-res-C5.json` n'est pas modifié ; il est marqué **remplacé** par `lmnp-res-C9.json` (titulaire 2 000) dans `GoldenResultatLmnpTests.Remplaces`. Bien loué une partie de l'année : nouveau cas **V122**.

### V110 — « Autres charges afférentes à ces biens » de l'art. 39 C II, 2
- **Décision d'origine** : D43. **Bien fictif** : C8 (bien acquis le 2025-01-01, option Charge, frais d'acquisition 4 000, loyers 9 000, entretien 1 000, dotation 5 000) ; C2 (intérêts 1 200).
- **Lecture retenue** : **toutes** les charges du bien, intérêts d'emprunt (ligne 294) et frais d'acquisition passés en charge (déduits l'exercice d'acquisition) compris, ainsi que la VNC des immobilisations sorties (CGI ann. II art. 15 bis) : C8 : autres charges 5 000, plafond 4 000, déduit 4 000, différé 1 000, résultat fiscal **0** ; C2 : plafond 5 000, résultat **0**, différé 2 000.
- **Lecture alternative** : les frais d'acquisition (ou les intérêts) sont des charges déductibles mais **hors** des « autres charges » du plafond : C8 : plafond 8 000, déduit 5 000, résultat fiscal **−1 000** (déficit créé en partie par le plafond de l'amortissement : contradictoire avec le principe de l'art. 39 C II).
- **Statut (2026-11-30)** : non vérifiable au simulateur ; **non sourcé** (le texte de 39 C II.2 dit « autres charges afférentes à ces biens » sans les énumérer) ; fiche à lire : BOI-BIC-AMT-20-40-10-20. Exercice de déduction des frais passés en charge : l'exercice de l'acquisition (date saisie obligatoire), non sourcé.
- **Statut (2026-11-30, J19)** : **partiellement levé** : autres charges afférentes = gestion, entretien, assurance, intérêts, taxe foncière, charges de montage (BOI-BIC-AMT-20-40-10-20-20170301 § 60) : intérêts et frais d'acquisition confirmés ; charges de l'activité **non afférentes** aux biens (comptabilité, honoraires juridiques, domiciliation) **exclues** de la limite et déductibles (§ 70) : catégorie ajoutée au niveau du titulaire (`ExerciceTitulaireLmnp`). Exemple de la fiche : loyers 12 000, charges 3 000 dont 600 de comptabilité, dotation 10 000 : plafond 9 600, différé 400, résultat −600 (golden C13). Ligne de la 2033-B des charges non afférentes : celle de leur nature (242 pour la comptabilité, les honoraires et la domiciliation : lecture tracée, non sourcée). Droits d'enregistrement : exercice de la dette certaine (BOI-BIC-CHG-40-30-20181003 § 40). Les frais d'acquisition passés en charge restent déduits l'exercice d'acquisition : lecture non infirmée.

### V112 — Lignes de la 2033-B de la réintégration et de la déduction
- **Décision d'origine** : D43 (§ 3 de la note). **Bien fictif** : C2 (réintégration 2 000) ; C4 (déduction 3 000).
- **Lecture retenue** : réintégration (dotation non déduite, art. 39 C II.2) en **ligne 318**, différés imputés (II.3) en **ligne 350** ; invariant fiscal = comptable (310) + 318 − 350. C2 : 310 = −2 000, 318 = 2 000, fiscal **0** ; C4 : 310 = 3 000, 350 = 3 000, fiscal **0**.
- **Lecture alternative** : autres lignes de la 2033-B (ligne 318 réservée aux amortissements excédentaires de l'art. 39-4) : **aucun effet sur le résultat fiscal** (C2 : 0 ; C4 : 0), seule la ligne d'affichage change.
- **Statut (2026-11-30)** : non vérifiable au simulateur ; **non sourcé** (2033-NOT-SD 2026 : intitulés des lignes 318 et 350 sans mention de l'art. 39 C).
- **Statut (2026-11-30, J19)** : **partiellement levé** : suivi **par bien** des amortissements différés (BOI-BIC-AMT-20-40-10-40-20130826 § 1 ; modèle BOI-FORM-000038-20130826) : stock de début, différé de l'année, imputé, stock de fin par année d'origine, affiché (`SuiviDifferesBien`) ; les lignes 318 et 350 de la 2033-B restent non sourcées (lecture maintenue) ; les imputations de la cessation de la location (V111) figurent en ligne 350.

### V117 — Valeur locative de l'occupation privée et loyer acquis
- **Décision d'origine** : D43 (ajout du 2026-11-30, point 2). **Bien fictif** : C6 (loyers 6 000, valeur locative de l'occupation privée 1 000, entretien 2 000, dotation 6 000).
- **Lecture retenue** : la valeur locative s'ajoute aux **recettes** (7 000) et fait partie du « loyer acquis » du plafond : plafond 5 000, déduit 5 000, différé 1 000, résultat fiscal **0**.
- **Lecture alternative** : valeur locative dans les recettes mais **exclue** du loyer acquis du plafond : plafond 4 000, déduit 4 000, différé 2 000, résultat fiscal **1 000**.
- **Statut (2026-11-30)** : non vérifiable au simulateur ; **levé pour les recettes** (BOI-BIC-CHAMP-40-20-20260819 § 59, al. 1 et 2 ; CGI art. 38) ; **non sourcé pour le loyer acquis** de 39 C II.2.
- **Statut (2026-11-30, J19)** : **levé pour le loyer acquis** : le loyer acquis est le loyer couru et les charges refacturées (BOI-BIC-AMT-20-40-10-20-20170301 § 50) ; la période d'occupation privée n'est pas une période de location (§ 1, al. 2) : la valeur locative reste dans les **recettes** (CHAMP-40-20 § 59) mais est **exclue du loyer acquis** de la limite. La **lecture retenue de J18 est contredite** : C6 donnait un résultat fiscal de 0 ; la lecture alternative (1 000, différé 2 000) est la bonne. Le golden figé `lmnp-res-C6.json` n'est pas modifié ; il est marqué **remplacé** par `lmnp-res-C10.json` (fiscal 1 000, différé 2 000, cumul admis 34 000).

### V118 — Biens de faible valeur : hors taxes ou toutes taxes comprises
- **Décision d'origine** : D43 (ajout du 2026-11-30, point 4). **Bien fictif** : C1 avec un mobilier de 450 € hors taxes (540 € TTC à 20 %), amortissable sur 5 ans à compter du 2025-01-01.
- **Lecture retenue** : **seuil de 500 € affiché à titre d'information seulement**, aucun classement automatique ; l'utilisateur saisit le bien en immobilisation (dotation 450 × 365 / (5 × 365) = 90, résultat 12 000 − 3 000 − 5 090 = **3 910**) ou en charge (résultat 12 000 − 3 450 − 5 000 = **3 550**).
- **Lecture alternative** : bascule automatique en charge du bien sous 500 € : hors taxes (450 € : charge, **3 550**) ou toutes taxes comprises pour un loueur non redevable de la TVA (540 € : immobilisation, **3 910**).
- **Statut (2026-11-30)** : non vérifiable au simulateur ; **non sourcé** : tolérance facultative formulée en valeur unitaire hors taxes (BOI-BIC-CHG-20-30-10-20170301 § 20, 30, 40), loueur non redevable de la TVA non traité par la fiche ; mention de présentation dans `ModuleLmnp.MentionFaibleValeur`.
- **Statut (2026-11-30, J19)** : **inchangé** : TVA non récupérable comprise dans le prix de revient (BOI-BIC-CHG-40-30-20181003 § 70, 110) et charges TTC (§ 120) ; tolérance de 500 € formulée hors taxes (CHG-20-30-10) ; la fiche du prix de revient (probablement BOI-BIC-AMT-10-30-10) n'est pas encore lue ; seuil toujours affiché à titre d'information, aucune hypothèse codée.

### V119 — Arrondi des lignes de la liasse du titulaire
- **Décision d'origine** : D43 (arrondi de la 2033-NOT-SD 2026 p. 6). **Bien fictif** : C7 (loyers 1 000,40 ; charges 200,60 + 100,60 + 50,60 ; dotation 92,50).
- **Lecture retenue** : **chaque ligne de la liasse du titulaire** est arrondie à l'euro le plus proche (0,50 compté pour 1, `MidpointRounding.AwayFromZero` sur la valeur absolue) ; le résultat comptable et le résultat fiscal déclarés sont **recalculés à partir des lignes arrondies** pour que la liasse s'additionne : 1 000 − 201 − 101 − 51 − 93 = **554**. Les stocks différés restent exacts ; les cumuls affichés sont arrondis pour l'affichage seulement.
- **Lecture alternative** : arrondi du résultat exact (556,10) : **556**, la liasse arrondie ne s'additionnant plus (écart de 2).
- **Statut (2026-11-30)** : non vérifiable au simulateur ; **non sourcé** : la notice fixe l'arrondi à l'euro le plus proche mais pas la façon d'obtenir les totaux (somme des lignes arrondies ou arrondi de la somme).
- **Statut (2026-11-30, J19)** : **non sourcé** : l'exemple de BOI-BIC-AMT-20-40-10-30-20120912 § 70 ne distingue pas les deux lectures ; lecture maintenue (chaque ligne arrondie, résultat recalculé). La case de la déclaration (affectation par titulaire, V124) reçoit le montant de la liasse arrondie.

## Cas de D43 : compte de résultat, jalon J19 (passe A)

Ajout du 2026-11-30 (jalon J19, passe A, Core). Comme les cas de J17 et J18, ces cas portent sur des **biens fictifs saisis dans le module** (totaux annuels, immobilisations, dates), **pas sur des
cases de la déclaration** : aucun n'est saisissable au simulateur officiel, qui part du **résultat** (5NA / 5NM / 5NY / 5WE) et ne connaît ni les recettes, ni les charges, ni les amortissements.
Statut commun : **non vérifiable au simulateur**. Les golden `lmnp-res-C9` à `C15` (construits) et `E1` à `E4` (exemples officiels transposés, BOFiP de l'art. 39 C, vérifiés le 2026-11-30)
portent `"FoyerFictif": true`. Pour chaque cas : lecture retenue, lecture alternative, résultats chiffrés selon chacune.

### V111 — Cessation de la location et ordre d'imputation du stock des biens non loués
- **Décision d'origine** : D43 (V111 ouvert en J17, codé en J19). **Bien fictif** : C12 (exemple fictif de la fiche : A non loué toute l'année 2025, stock {2023 : 2 000 ; 2024 : 1 000}, taxe foncière 500, dotation 1 000 ; B loyers 9 000, charges 2 000, dotation 4 000) ; E4 (exemple officiel transposé, BOI-BIC-AMT-20-40-10-30-20120912 § 150).
- **Lecture retenue** : un bien **sans aucun jour de location sur l'exercice entier** (case « non loué ») est en cessation de la location (§ 130 à 150) : il sort de la limite globale, sa dotation est déduite sans limite, son stock n'est plus imputable dans la limite 39 C ; **après** l'imputation 39 C des biens loués, les stocks des biens en cessation s'imputent sur le **bénéfice restant du titulaire**, **sans créer de déficit**, du plus ancien au plus récent tous biens confondus. C12 : bénéfice avant cessation 3 000 − 1 500 = 1 500, **1 500 imputés** (origine 2023), résultat du titulaire **0**, stock A {2023 : 500 ; 2024 : 1 000}. E4 : 30 000 imputés, stock A {2021 : 2 250 ; 2022 : 20 759 ; 2023 : 13 013}.
- **Lecture alternative** : (a) stock **perdu** à la cessation : 0 imputé, résultat du titulaire **1 500**, stock A 0 ; (b) stock du bien en cessation imputé dans le **reste de la limite 39 C** (A resté dans la limite avec ses charges) : même résultat sur C12 (reste 6 500 − 5 000 = 1 500) mais, avec 600 de comptabilité non afférente hors limite, **1 500 imputés et résultat −600** (déficit créé par l'imputation) contre **900 imputés et résultat 0** pour la lecture retenue (stock A {2023 : 1 100 ; 2024 : 1 000}).
- **Statut (2026-11-30, J19)** : non vérifiable au simulateur ; **cessation levée** par le BOFiP (premier exercice entier sans location : stock imputé sur le bénéfice sans créer de déficit, reste reportable : -30 § 130 à 150, § 200) ; **ordre d'imputation entre origines et entre biens, et priorité de la limite 39 C : non sourcés**. L'exemple officiel E4 omet un différé intermédiaire (incohérence interne signalée par le verificateur-fiscal) : stock d'entrée repris tel quel.
- **Statut (2026-12-01, J20)** : **lecture codée conservée par Broly le 2026-12-01** (limite 39 C d'abord, puis stocks des biens non loués sur le bénéfice restant, sans créer de déficit) ; résultats chiffrés inchangés (C12, E4). Ordre d'imputation toujours non sourcé.

### V120 — Répartition de la fraction exclue de la limite entre les biens d'un titulaire
- **Décision d'origine** : D43 (J19). **Bien fictif** : C14 (A : loyers 10 000, charges 3 000, loyer net 7 000, dotation 8 000 ; B : loyers 4 000, charges 1 000, loyer net 3 000, dotation 5 000 ; même titulaire).
- **Lecture retenue** : fraction exclue (limite globale 10 000, dotations 13 000 : **3 000**) répartie **au prorata des excédents** (dotation − max(0 ; loyer net)) entre les biens dont l'amortissement excède le loyer net : A 1 000, B 2 000 ; stocks par bien A {2025 : 1 000}, B {2025 : 2 000} ; résultat du titulaire **0**. Si la fraction dépasse la somme des excédents (un bien dont les charges excèdent le loyer absorbe une part de la limite des autres : A loyers 1 000, charges 2 000, dotation 500 ; B loyer net 3 000, dotation 5 000), le solde est réparti au prorata de la dotation restant déductible : A 500, B 3 000.
- **Lecture alternative** : répartition au prorata des **loyers nets** (lettre de -20 § 100) : A 2 100, B 900 ; titulaire **0** dans les deux lectures (seul le suivi du stock par bien diffère).
- **Statut (2026-11-30, J19)** : non vérifiable au simulateur ; **répartition entre les biens non chiffrée par le BOFiP** (-20 § 100 : « répartie entre les biens dont l'amortissement excède le loyer net ») ; lecture au prorata des excédents **non sourcée**.
- **Statut (2026-11-30, J19, correctif de relecture)** : les stocks par bien issus de la répartition (et du prorata de V122) ont des **décimales longues** (calcul exact) ; l'écran affiche la reprise N+1 à **2 décimales**. La **reprise manuelle** des stocks à l'exercice suivant se fait **au centime** : un écart de quelques centimes avec le stock exact est possible. Calcul inchangé.
- **Statut (2026-12-01, J20)** : **partiellement levé** par BOI-BIC-AMT-20-40-10-20-20170301 § 100, al. 2 (vérifié le 2026-12-01) : la fraction exclue est répartie entre les biens concernés **au prorata de leur loyer net**. **Lecture retenue (codée en J20, golden `C16`, `C18`)** : (i) biens concernés = biens loués du titulaire dont la dotation soumise à la limite excède **strictement** le loyer net (le loyer net peut être négatif) ; (ii) poids = max(0 ; loyer net) ; (iii) une part ne dépasse jamais la dotation limitée du bien, l'excédent est redistribué avec les mêmes poids entre les biens non plafonnés, jusqu'à épuisement ; (iv) reliquat (poids nuls ou tous plafonnés) réparti au prorata de la dotation limitée restante, entre les biens concernés puis entre les autres biens loués ; (v) calcul exact, reliquat d'arrondi au dernier bien ayant une part sans dépasser sa dotation. **Les cas limites (i) à (v) ne sont pas écrits par le BOFiP.** Chiffres : C16 (entrées de C14) : A **2 100**, B **900** (lecture J19 : 1 000 / 2 000) ; C18 (A construction 180 000, loyers 10 000, charges 2 000 ; B construction 400 000, loyers 3 000, charges 1 000 ; fraction exclue 19 000) : A **9 000** (plafonnée, prorata brut 15 200), B **10 000** ; E1 (A loyers 7 000, charges 2 000, dotation 3 000 ; B loyers 1 000, charges 2 000, dotation 4 000) : A 0, B 3 000 (fiscal A 2 000, B −2 000) ; E2 (A loyers 7 000, charges 2 000, dotation 5 000 ; B loyers 1 000, charges 4 000, dotation 1 000) : B 1 000, A 3 000 (fiscal A 3 000, B −3 000). **Lecture alternative** : prorata des excédents de dotation (J19) : C16 A 1 000, B 2 000 ; C18 A différé 1 000, B 18 000 ; résultat du titulaire **identique** (seul le suivi du stock par bien diffère). Non vérifiable au simulateur (il part des cases 5NA / 5NM / 5NY / 5WE).

### V121 — Ordre d'imputation des différés antérieurs entre années d'origine et entre biens
- **Décision d'origine** : D43 (J19). **Bien fictif** : A (loyers 10 000, charges 2 000, dotation 3 000, stock {2024 : 3 000}) et B (loyers 3 000, charges 1 000, dotation 1 000, stock {2023 : 4 000}), même titulaire ; limite 10 000, dotations 4 000, reste **6 000**.
- **Lecture retenue** : du plus ancien au plus récent **tous biens confondus**, à origine égale dans l'ordre de saisie des biens : B 2023 : 4 000, A 2024 : 2 000 ; stock A {2024 : 1 000}, B {} ; résultat du titulaire **0**.
- **Lecture alternative** : ordre de saisie des biens puis ancienneté : A 2024 : 3 000, B 2023 : 3 000 ; stock A {}, B {2023 : 1 000} ; résultat du titulaire **0** (total imputé identique, 6 000 : seul le suivi par bien diffère).
- **Statut (2026-11-30, J19)** : non vérifiable au simulateur ; **non sourcé** (-30 § 10, 40 : différés déduits dans le reste de la limite, sans ordre) ; effet fiscal nul pour le titulaire, effet sur le stock par bien seulement (cession d'un bien : V123).

### V122 — Période de location : une seule période par bien, prorata en jours
- **Décision d'origine** : D43 (J19). **Bien fictif** : exemple de la fiche (100 000 sur 20 ans mis en service le 2025-01-01, dotation 5 000 ; loué à partir du 2025-07-01 : 184 jours ; loyers 3 000, charges 2 000) ; C11 (loué du 2025-10-20 au 2025-12-31 : 73 jours, fraction exacte 1/5).
- **Lecture retenue** : une **seule période** de location par bien (la vacance entre deux locations compte comme location) ; fraction de la dotation soumise à la limite = dotation × jours loués / jours de l'année (2 520,55) ; le reste (2 479,45) est déduit **sans limite** (-20 § 1, al. 2) ; limite 1 000, différé **1 520,55**, résultat fiscal **−2 479,45**. C11 : fraction limitée 1 000, hors limite 4 000, loyers 500, différé 500, fiscal **−4 000**.
- **Lecture alternative** : (a) prorata **mensuel** (6/12) : fraction limitée 2 500, hors limite 2 500, différé 1 500, fiscal **−2 500** ; (b) **plusieurs périodes** (vacance non comptée) : loué 2025-01-01 au 2025-03-31 puis 2025-07-01 au 2025-12-31 (274 jours) : fraction limitée 3 753,42, différé 2 753,42, fiscal **−1 246,58** contre **0** (365 jours) pour la lecture retenue sur les mêmes loyers 3 000 et charges 2 000.
- **Statut (2026-11-30, J19)** : non vérifiable au simulateur ; **principe levé** (seule la fraction de l'amortissement correspondant aux périodes de location est limitée : -20 § 1, al. 2) ; **prorata en jours et période unique non sourcés**.

- **Statut (2026-11-30, J19, correctif de relecture) — V122 bis : dénominateur de la fraction limitée = jours amortis de l'exercice** : la fraction limitée se calcule **par immobilisation** = dotation × (jours loués ∩ jours amortis de l'exercice) / jours amortis de l'exercice (jours amortis : intersection de [mise en service, fin du plan ou sortie[ et de l'exercice). Bien fictif : 100 000 sur 20 ans, mise en service le 2025-07-01 (dotation 5 000 × 184/365 = 2 520,55). **Lecture retenue** : loué dès le 2025-07-01 : fraction limitée **2 520,55** (toute la dotation), hors limite **0** ; loué dès le 2025-10-01 : 92 jours sur 184, fraction limitée **1 260,27**, hors limite **1 260,27** (2 520,5479 / 2). **Lecture alternative** (dénominateur = jours de l'année, J19 avant correction, double prorata) : loué dès le 2025-07-01 : fraction limitée 2 520,55 × 184/365 = **1 270,63**, hors limite **1 249,92** ; loué dès le 2025-10-01 : 2 520,55 × 92/365 = **635,32**, hors limite **1 885,23**. Cas d'année pleine inchangés (C11 et golden existants). Non vérifiable au simulateur ; **dénominateur non sourcé** (le BOFiP ne traite pas l'année de mise en service).
- **Statut (2026-12-01, J20)** : **conservé par Broly le 2026-12-01** : une seule période de location par bien, la vacance intercalaire comptée comme location ; résultats chiffrés inchangés. En J20, la période de location d'un bien cédé s'arrête à la veille de la cession (V123) ; une fin de période antérieure au début est **refusée** avec un message explicite (fin = début : un jour loué).

### V123 — Cession du bien : stock différé éteint, plus-value hors périmètre
- **Décision d'origine** : D43 (J19). **Bien fictif** : C15 (A cédé le 2025-09-30 : loyers 10 000, charges 2 000, dotation 3 000, stock {2023 : 1 000}).
- **Lecture retenue** : le stock différé du bien cédé (reports de l'année compris) est **éteint**, affiché et **non déductible** (immeuble LMNP : plus-value des particuliers, seul l'amortissement admis réduit le prix d'acquisition : CGI art. 150 VB III ; CHAMP-40-20 § 270) ; résultat fiscal **5 000**, cumul admis **17 000** (18 000 − 1 000 éteint) ; plus-value hors périmètre (message de trace) ; le bien cédé n'est pas repris à l'exercice suivant.
- **Lecture alternative** : stock imputable sur le résultat de l'exercice de cession (reste 5 000 ≥ 1 000) : fiscal **4 000**, cumul admis **18 000**.
- **Statut (2026-11-30, J19)** : non vérifiable au simulateur ; **non sourcé pour le LMNP** (-30 § 160 : le différé majore la VNC pour l'activité professionnelle, par analogie seulement). Limite connue : la dotation de l'exercice de cession n'est pas réduite à la date de cession (elle suit les dates de sortie saisies des immobilisations).
- **Statut (2026-12-01, J20)** : **prorata temporis levé en principe** par BOI-BIC-AMT-20-10-20120912 § 250, al. 1 (amortissement de la période d'utilisation jusqu'à la date de cession ; vérifié le 2026-12-01) ; **décompte et jour de cession non écrits**. **Lecture retenue (golden `C17`)** : jour de cession **non compté** (comme une sortie, V105), dénominateur 365 / 366 ; chaque immobilisation sans sortie antérieure ou égale à la cession est amortie jusqu'à la veille de la cession ; la VNC à la cession **n'est pas une charge** du résultat (plus-value hors périmètre) ; période de location retenue pour la limite arrêtée à la veille de la cession ; stock du bien cédé toujours éteint. C17 (entrées de C15, cession le 2025-03-15) : 73 jours, dotation **600**, résultat fiscal **7 400** (5NA 7 400), cumul admis 14 600. **Lecture alternative** : (a) dotation de l'exercice non réduite (J19, C15) : dotation 3 000, résultat **5 000** (C17 : 5 000 contre 7 400) ; (b) **jour de cession compté** : 74 jours, dotation **608,22**, résultat **7 391,78**. La limite connue de J19 (dotation non réduite à la date de cession) est **levée**. Non vérifiable au simulateur. Voir V127 (dispense) et V128 (cession des meubles).

### V124 — Affectation du résultat : 5NM / 5WE selon le choix saisi par titulaire
- **Décision d'origine** : D43 (ajout du 2026-11-30, point 4). **Bien fictif** : C1 (bénéfice de 12 000 sur un meublé de longue durée, déclarant 1).
- **Lecture retenue** : l'utilisateur **saisit par titulaire** si les recettes sont soumises aux cotisations sociales : bénéfice en **5NM / 5OM / 5PM**, déficit en **5WE / 5XE / 5YE** ; sinon **5NA / 5OA / 5PA** et **5NY / 5OY / 5PY** ; aucun critère automatique. Bénéfice 12 000 : 5NM : assiette des prélèvements sociaux **0** ; 5NA : **12 000** (2 232 à 18,6 %). Déficit : 5WE ou 5NY.
- **Lecture alternative** : critère automatique (courte durée et recettes au-delà de 23 000 € : 5NM d'office, sauf option pour le régime général) : pour 30 000 de recettes et un bénéfice de 12 000, choix non coché : lecture retenue 5NA (PS **2 232**), lecture alternative 5NM (PS **0**).
- **Statut (2026-11-30, J19)** : **non vérifiable au simulateur** (il part des cases) ; **non sourcé comme critère automatique** : CSS art. L. 611-1, 6° (LEGIARTI000042683852, version en vigueur au 2025-12-31) et brochure IR 2026 p. 173-174 conditionnent l'affiliation à des critères de durée, de recettes et d'option que le module ne connaît pas.

### V125 — Alerte d'information au-delà de 23 000 € de recettes
- **Décision d'origine** : D43 (J19). **Bien fictif** : recettes d'un titulaire de 23 000 (aucune alerte) puis de 23 000,01 (alerte).
- **Lecture retenue** : information **sans effet de calcul** si les recettes **du titulaire** (ligne 218 exacte) dépassent strictement 23 000 € (CSS art. L. 611-1, 6°), libellé neutre ; le seuil est lu dans `ParametresLmnp.SeuilLmp` (23 000 €, art. 155 IV 2 du CGI, de même montant) : **résultat identique** avec ou sans alerte (bénéfice 12 000 : 5NA ou 5NM selon le seul choix saisi).
- **Lecture alternative** : seuil comparé aux recettes de **tout le foyer** et aux revenus d'activité (comparaison LMP de V98) : titulaires A 15 000 et B 10 000 : aucune alerte (retenue) contre une alerte (foyer 25 000) ; résultat identique.
- **Statut (2026-11-30, J19)** : non vérifiable au simulateur ; seuil de 23 000 € **sourcé** (CSS art. L. 611-1, 6°) mais **paramètre dédié non créé** (réutilisation de `SeuilLmp` : à séparer en passe B si la fiche du millésime l'exige).
- **Mise à jour (2026-11-30, J19 passe B)** : paramètre dédié `ParametresLmnp.SeuilCotisationsSociales` (clé `seuilCotisationsSocialesLoueursMeubles`, CSS art. L. 611-1, 6°, LEGIARTI000042683852, vérifié le 2026-11-30) lu par le Core à la place de `SeuilLmp` ; l'alerte est affichée par le module (texte « Information … choix saisi … aucun effet sur le calcul ») ; résultats chiffrés inchangés.

### V126 — Part du loyer afférente au terrain (non modélisée)
- **Décision d'origine** : D43 (J19). **Bien fictif** : C1 (loyers 12 000, charges 3 000, dotation 5 000 ; variante dotation 7 000).
- **Lecture retenue** : loyer acquis = loyers saisis, **sans** retrait d'une part afférente au terrain (BOI-BIC-AMT-20-40-10-20-20170301 § 50, al. 3 **non modélisé**) : C1 plafond 9 000 ; variante : dotation 7 000 déduite, fiscal 2 000.
- **Lecture alternative** : part du loyer afférente au terrain exclue du loyer acquis ; avec une part de 20 % retirée (hypothèse d'illustration, non sourcée) : loyer acquis 9 600, plafond 6 600, variante : déduit 6 600, différé 400, fiscal **2 400** contre **2 000**.
- **Statut (2026-11-30, J19)** : non vérifiable au simulateur ; règle **lue mais non transposée** (modalités de détermination de la part non précisées dans le module) ; aucun chiffre des golden existants n'est modifié.
- **Statut (2026-12-01, J20)** : **non modélisée, confirmée par Broly le 2026-12-01** (-20 § 50, al. 3 lu mais non transposé) ; résultats chiffrés inchangés.

## Cas de D43 : jalon J20

Ajout du 2026-12-01 (jalon J20, Core). Comme ceux de J17 à J19, ces cas portent sur des **biens fictifs saisis dans le module** (totaux annuels, immobilisations, dates), **pas sur des cases de la
déclaration** : aucun n'est saisissable au simulateur officiel, qui part du **résultat** (5NA / 5NM / 5NY / 5WE). Statut commun : **non vérifiable au simulateur**. Fiches lues hors dépôt le 2026-12-01.

### V127 — Dispense de dotation l'exercice de cession (non modélisée)
- **Décision d'origine** : D43 (ajout du 2026-12-01, point 2). **Bien fictif** : C17 (construction 60 000 sur 20 ans mise en service le 2020-01-01, cédée le 2025-03-15 ; loyers 10 000, charges 2 000, stock {2023 : 1 000}).
- **Lecture retenue** : dotation de la période d'utilisation **toujours comptabilisée** (BOI-BIC-AMT-20-10-20120912 § 250, al. 1) : 73 jours, dotation **600**, résultat fiscal **7 400** (5NA 7 400).
- **Lecture alternative** : dispense de dotation l'exercice de cession (§ 250, al. 2, hors biens du 4 de l'art. 39) : dotation **0**, résultat **8 000** (contre 7 400) ; le cumul pratiqué reste 15 000.
- **Statut (2026-12-01, J20)** : non vérifiable au simulateur ; **règle lue, non modélisée** (conditions de la dispense à préciser : option, biens exclus) ; golden `C17` inchangé.

### V128 — Cession de meubles et autres éléments de l'actif : résultat de cession dans le BIC (non modélisé)
- **Décision d'origine** : D43 (ajout du 2026-12-01, point 2). **Bien fictif** : C17 avec un mobilier de VNC 1 000 à la cession (cédé le 2025-03-15 au prix de 0 ; le prix de cession n'est **pas saisi**).
- **Lecture retenue** : la VNC à la cession n'est **pas** une charge ; le résultat de cession (prix − VNC) est **hors périmètre** du module (BOI-BIC-CHAMP-40-20-20260819 § 280 : meubles et autres éléments de l'actif relèvent des art. 39 duodecies et suivants du BIC, non modélisés) : moins-value de **1 000 non déduite**, résultat de C17 **7 400** (5NA 7 400).
- **Lecture alternative** : résultat de cession des meubles porté dans le BIC : moins-value de 1 000 déduite, résultat **6 400** (5NA 6 400) ; avec un prix de cession de 1 500 : plus-value de 500, résultat **7 900**.
- **Statut (2026-12-01, J20)** : non vérifiable au simulateur ; **règle lue, non modélisée** (prix de cession non saisi ; régime court ou long terme à définir).

## Cas de D43 : jalon J21

Ajout du 2026-12-01 (jalon J21, D43 « Ajout du 2026-12-01 (2) »). Statuts J21 des cas ouverts ou partiellement levés (aucune ligne antérieure modifiée) et deux cas nouveaux, V129 et V130. Comme les
précédents, ces cas portent sur des **biens fictifs saisis dans le module**, pas sur des cases de la déclaration : aucun n'est saisissable au simulateur officiel. Fiches lues hors dépôt le 2026-12-01.

### Statuts J21 des cas existants
- **V118 — statut (2026-12-01, J21)** : **partiellement levé** par BOI-BIC-AMT-10-30-30-10-20140908 § 20, 60, 90 : pour un loueur **sans droit à déduction de la TVA**, le prix de revient est **toutes taxes comprises** ;
  le **seuil de 500 € reste formulé hors taxes seulement** (BOI-BIC-CHG-20-30-10-20170301 § 20, 30, 40), le cas du loueur non redevable n'y est pas traité. **Chiffres corrigés pour un loueur non redevable**, sur C1
  avec un mobilier de **540 € TTC** (amortissable sur 5 ans à compter du 2025-01-01) : en **immobilisation**, dotation 540 × 365 / (5 × 365) = **108**, résultat 12 000 − 3 000 − 5 000 − 108 = **3 892** ; en **charge**,
  résultat 12 000 − 3 000 − 540 − 5 000 = **3 460**. Les chiffres 3 910 (immobilisation 450) et 3 550 (charge 450) ne valent que pour un loueur qui **récupère** la TVA (prix de revient HT). Mention et seuil inchangés.
- **V113 — statut (2026-12-01, J21)** : **partiellement levé** (BOI-BIC-AMT-10-30-30-10-20140908 § 50) : option **globale** (hors titres) et **irrévocable**, frais **rattachés à l'immobilisation qu'ils concernent** ;
  la **clé de ventilation entre terrain et construction reste non sourcée** (ni confirmée ni contredite : lecture J17 conservée, prorata des valeurs d'origine) ; **mobilier acquis par le même acte non traité**. C2 inchangé.
- **V120 — statut (2026-12-01, J21)** : **lettre du BOFiP (prorata des loyers nets, § 100, al. 2) validée par Broly sur le cas C18** (part plafonnée à la dotation limitée, excédent redistribué) ; la trace de la
  répartition explique désormais **bien par bien** : concerné ou non, loyer net, poids, part proportionnelle, plafonnement, part de reliquat, part retenue. Cas limites (poids nul, plafond, reliquat) toujours non sourcés. Résultats inchangés.
- **V127 — statut (2026-12-01, J21)** : **option non proposée** (Broly, 2026-12-01) ; le prorata jusqu'à la veille de la cession reste la règle codée ; le cas **reste ouvert** (C17 : 7 400 contre 8 000).
- **V128 — statut (2026-12-01, J21)** : **hors périmètre confirmé** (Broly, 2026-12-01) ; le module affiche un **message à l'écran** dès qu'un bien a une date de cession (`ModuleLmnp.MentionCessionHorsPerimetre`) :
  résultat de cession des meubles (BIC, BOI-BIC-CHAMP-40-20-20260819 § 280) et plus-value immobilière non calculés, dotation arrêtée à la date de cession. Résultats inchangés.

### V129 — Sortie de composant le jour de la cession
- **Décision d'origine** : D43 (J21, remarque 3 du reviewer sur J20). **Bien fictif** : construction 60 000 sur 20 ans et cuisine 5 000 sur 10 ans, mises en service le 2020-01-01 ; cession du bien le 2025-03-15 ;
  loyers 10 000, charges 2 000, aucun stock différé.
- **Lecture retenue** : une sortie de composant saisie **le jour de la cession ou après** est **absorbée par la cession** (VNC hors résultat, `SortieParCession`) ; seule une sortie **strictement antérieure** à la
  cession reste une sortie de composant (VNC en charge, CGI ann. II art. 15 bis). Sortie de la cuisine le **2025-03-15** : dotations 600 + 100 = 700, VNC de la cuisine 5 000 − (2 500 + 100) = 2 400 **hors résultat**,
  résultat fiscal 10 000 − 2 000 − 700 = **7 300**. Une ligne de trace le dit.
- **Lecture alternative** : sortie de composant dès le jour de la cession (VNC en charge) : la cuisine, sortie le 2025-03-15, ne serait amortie que jusqu'à la veille (73 jours, 100) et sa VNC 2 400 serait en charge :
  résultat 10 000 − 2 000 − 700 − 2 400 = **4 900** ; pour une sortie le **2025-03-14** (retenue : sortie de composant), 72 jours, dotation 500 × 72 / 365 ≈ 98,63, VNC en charge ≈ 2 401,37, résultat **4 900** (exact :
  10 000 − 2 000 − 600 − 500 × 72 / 365 − (5 000 − 2 500 − 500 × 72 / 365) = 4 900).
- **Statut (2026-12-01, J21)** : **non vérifiable au simulateur, non sourcé** (aucune fiche ne traite la sortie d'un composant le jour même de la cession) ; chiffres **7 300** (retenue) contre **4 900** (alternative).

### V130 — Immobilisation mise en service à partir de la cession
- **Décision d'origine** : D43 (J21, remarque 4 du reviewer sur J20). **Bien fictif** : le bien de V129 (sortie de la cuisine le 2025-03-15) avec un mobilier de 1 000 sur 10 ans mis en service le 2025-03-15.
- **Lecture retenue** : une immobilisation mise en service **le jour de la cession ou après** est **exclue de l'exercice**, comme une mise en service après l'exercice : aucune ligne de la 2033-C (ni augmentation ni
  diminution), dotation 0, aucune VNC, 0 jour ; une ligne de trace le dit. Résultat fiscal **7 300** (inchangé par rapport à V129).
- **Lecture alternative** : l'immobilisation figure à la 2033-C avec une **augmentation et une diminution de 1 000** (affichage seulement) : **résultat 7 300 dans les deux lectures** (dotation 0, VNC de sortie hors résultat par la cession).
- **Option non retenue** : refus de saisie pour une mise en service **strictement postérieure** à la cession.
- **Statut (2026-12-01, J21)** : **non vérifiable au simulateur, non sourcé** ; seul l'affichage de la 2033-C diffère entre les deux lectures.

### Précisions J21 (relecture, 2026-12-01)
- **V123 précisé par V129** : la formule de V123 « chaque immobilisation sans sortie antérieure ou égale à la cession est amortie jusqu'à la veille » est précisée par V129 : une sortie saisie **le jour de la cession ou après** est
  absorbée par la cession (traitée comme elle) ; seule une sortie strictement antérieure reste une sortie de composant. La ligne de V123 n'est pas modifiée.
- **V130 et frais incorporés** : la part de frais d'acquisition incorporés (ventilation de V113, `Ventiler`) affectée à une immobilisation exclue n'est **pas amortie dans l'exercice** (comme pour une mise en service
  postérieure à l'exercice) ; lecture non sourcée, sans effet sur les cas chiffrés ci-dessus (aucun frais).

## Cas de D44 : guide utilisateur LMNP (jalon J22)

Ajout du 2026-12-01. Aucun cas nouveau ni aucune règle nouvelle : le guide `docs/guide/guide-lmnp.md` illustre des lectures déjà inscrites. Précisions chiffrées des exemples (jeux « construits, guide » G1 à G3, `tests/ImpotSource.Core.Tests/Golden/Guide/`) :

- **V105 (statut du 2026-12-01, J22)** : illustration du guide, partie B (G3, immobilisations mises en service le 2019-07-01 : construction 84 000 sur 50 ans, agencements 35 000 sur 15 ans, mobilier 5 000 sur 10 ans). Cumul au 31/12/2024 selon la **lecture retenue** (jours exacts, 184 / 365 en 2019) : 9 246,90 + 12 842,92 + 2 752,05 = **24 841,88** (total exact 24 841,881279) ; selon la **lecture alternative** (six mois de 30 jours, 180 / 360) : 9 240,00 + 12 833,33 + 2 750,00 = **24 823,33**, soit 18,55 de moins. Dotations des années pleines, limite 39 C et stock différé repris : identiques dans les deux lectures. Statut : ouvert (non vérifiable au simulateur).
- **V110 (statut du 2026-12-01, J22)** : dans les exemples du guide, les frais de dossier et de garantie du prêt et l'assurance emprunteur sont rangés parmi les charges afférentes au bien (lecture de l'exemple ; BOI-BIC-AMT-20-40-10-20-20170301 § 60 vise les charges des emprunts sans les détailler ; cadrage § 8.9). Statut inchangé.

## Cas de D43 : jalon J23b

Ajout du 2026-12-02 (jalon J23b, version 0.22.2). Statuts de cas existants (aucune ligne antérieure modifiée) et un cas nouveau, V131. Comme les précédents, ces cas portent sur des **biens fictifs saisis dans le module**, pas sur des cases de la déclaration : aucun n'est saisissable au simulateur officiel.

- **V130 — statut (2026-12-02, J23b)** : **refus de saisie adopté** : l'« option non retenue » de J21 devient la règle de l'écran. Une immobilisation dont la date de mise en service est **le jour de la cession du bien ou postérieure** est refusée sous le champ « Date de mise en service » (« La mise en service doit être antérieure à la date de cession du bien (jj/mm/aaaa). ») et la saisie passe à « Saisie incomplète » (résultat masqué) ; la validation se refait quand la date de cession ou la date de mise en service change. Mise en service la **veille** de la cession : acceptée. L'**exclusion du moteur** (`CalculAmortissementsLmnp.Exclue`) est **conservée comme filet** (fichier altéré, autre appelant du moteur). Résultat **7 300** inchangé. Non vérifiable au simulateur.
- **V129 — statut (2026-12-02, J23b)** : **non contredit** : la VNC en charge vise le composant **remplacé** (CGI ann. II art. 15 bis, II, 1°, al. 2 ; ann. III art. 38 quinquies, 2) ; l'immeuble cédé, composants compris, relève des plus-values privées (BOI-BIC-CHAMP-40-20-20260819 § 57, 270 ; CGI art. 150 VB, III : prix d'acquisition minoré des amortissements admis au titre de l'art. 39 C) ; amortissement jusqu'à la date de cession (BOI-BIC-AMT-20-10-20120912 § 250, al. 1) ; art. 39 B sans objet. La sortie le **jour même** de la cession n'est écrite nulle part : lecture retenue maintenue, chiffres inchangés (**7 300** contre **4 900**). Non vérifiable au simulateur. Vérifié le 2026-12-02 (Légifrance : LEGIARTI000006293673, LEGIARTI000006296549, LEGIARTI000053544785 ; fiches BOFiP hors dépôt).
- **V118 — statut (2026-12-02, J23b)** : base d'amortissement : la valeur d'origine comprend la TVA sauf la part que le loueur a le **droit** de déduire (BOI-BIC-AMT-10-30-30-10-20140908 § 20, 60 et remarque 2, 70, 90) ; phrase affichée dans la note du bloc Immobilisations : « La valeur d'origine comprend la TVA, sauf la part que vous avez le droit de déduire (BOI-BIC-AMT-10-30-30-10 § 20, 60, 90). » Le **seuil de 500 € reste formulé hors taxes** (BOI-BIC-CHG-20-30-10-20170301 § 20, 30, 40 ; lecture J19 et J21, non relue ce jour), affiché pour information, sans classement automatique ; le cas du loueur non redevable n'est toujours pas traité pour le seuil. Chiffres J21 inchangés (non redevable, 540 TTC : 3 892 en immobilisation, 3 460 en charge). Non vérifiable au simulateur.

### V131 — Bien personnel mis en location meublée : valeur d'inscription à l'actif
- **Décision d'origine** : D43 (J23b, 2026-12-02). **Bien fictif** : studio acheté 120 000 € en 2015 (terrain 20 000), occupé puis loué meublé au réel à compter du 2025-01-01 ; valeur réelle au 2025-01-01 : 150 000 dont terrain 25 000 ; construction sur 40 ans mise en service le 2025-01-01 ; loyers 9 000, charges 2 000 ; aucun mobilier, frais ni stock.
- **Lecture retenue** (aucun calcul codé ; seuls le libellé et la note changent) : valeur réelle à la date d'inscription à l'actif, ventilée entre terrain et construction à cette date (BOI-BIC-AMT-10-30-30-10-20140908 § 480, 490, 500 ; BOI-BIC-CHAMP-40-20-20260819 § 56, 58 ; CGI ann. III art. 38 quinquies, 1) ; départ à la mise en location saisie en mise en service (BOI-BIC-AMT-20-10-20120912 § 120, 240) ; aucun amortissement de la période privée. Base 125 000, dotation **3 125**, limite 7 000, résultat fiscal **3 875**.
- **Lecture alternative** : (a) prix d'acquisition historique : base 100 000, dotation **2 500**, résultat **4 500** ; (b) prix historique avec amortissements théoriques depuis 2015, non déductibles (logique du § 470) : dotation 2 500, résultat **4 500**, VNC de départ 75 000.
- **Statut (2026-12-02, J23b)** : non vérifiable au simulateur (il part du résultat) ; **levé par analogie** (doctrine de l'exploitant au réel, non écrite pour le loueur en meublé ; § 480 : « peut ») ; durée d'un immeuble usagé, frais de notaire historiques, bien reçu avec l'activité du défunt (CGI art. 41) et effet sur la plus-value (CGI art. 150 VB III) **non traités**. Libellé de saisie : « Valeur d'origine (ou valeur d'inscription à l'actif) » ; le verificateur-fiscal suggérait « Valeur d'origine (prix de revient, ou valeur réelle à la date d'inscription à l'actif) » pour éviter la confusion avec une valeur restante : la note du bloc Immobilisations le précise.

## Cas de D47 : module Taxe foncière (jalon J25)

Ajout du 2026-12-02 (jalon J25, version 0.25.0). Deux cas nouveaux, V132 et V133, codés dans `CalculTaxeFonciere` (Core). **Aucun simulateur officiel de la taxe foncière n'existe** (D47 ; cadrage § 2.8) :
ces cas ne se saisissent pas au simulateur de l'IR. Chaque cas est un **avis fictif** (aucune commune réelle) saisissable dans le module (revenu net de l'art. 1388, base et taux de chaque ligne, TEOM) ;
les montants sont ceux d'un calcul écrit (golden `tf-*.json`, second calcul indépendant du verificateur-fiscal à venir). **V134** (frais de la GEMAPI et de la taxe additionnelle d'Île-de-France) et **V136**
(version 2025 de l'art. 1641) ne sont **pas ouverts** : fermés par la lecture mot à mot de l'art. 1641 (3 % et 8 % ; version du 2025-02-16 au 2026-02-21 applicable à la TF 2026, taux identiques à ceux en vigueur depuis le 2026-02-21).

### V132 — Niveau d'arrondi des cotisations et des frais (CGI art. 1657, 1)
- **Décision d'origine** : D47 (J25). **Avis fictif** : revenu net de l'art. 1388 : 4 000 ; commune : base 3 000 (base nette après abattement (fictif) saisie depuis l'avis), taux 24,50 % ; TEOM (cas général) : taux 4,25 %, base 4 000 ; aucun montant d'avis saisi
  (golden `tf-C4-avec-teom-et-abattement`).
- **Lecture retenue** (art. 1657, 1, al. 1, 2, 4 et 5, lus mot à mot : bases, cotisations, majorations, réductions et dégrèvements arrondis à l'euro le plus proche, 0,50 compté pour 1) : cotisation de chaque collectivité
  arrondie (commune 3 000 × 24,50 % = **735** ; TEOM 4 000 × 4,25 % = **170**, plus la part incitative saisie, sans arrondi) ; **frais de chaque catégorie de l'art. 1641 = taux total × somme des cotisations arrondies
  de la catégorie, arrondi** (commune 735 × 3 % = 22,05 -> **22** ; TEOM 170 × 8 % = 13,60 -> **14**) ; total = somme des cotisations et des frais arrondis : 735 + 170 + 22 + 14 = **941**.
- **Lecture alternative** : (a) frais de **chaque composante** (dégrèvement, assiette et recouvrement) **arrondis séparément** : TEOM 170 × 3,6 % = 6,12 -> 6 et 170 × 4,4 % = 7,48 -> 7, soit **13** ; commune 735 × 2 % = 14,70 -> 15
  et 735 × 1 % = 7,35 -> 7, soit **22** ; total **940** (frais 35 au lieu de 36) ; (b) frais sur la cotisation **non arrondie** ; (c) cotisations arrondies **ensemble** par catégorie (ex. commune 1 002 × 20 % = 200,4 et EPCI 502 × 20 % = 100,4 :
  300 en arrondissant chaque ligne, 301 en arrondissant la somme exacte 300,8) ; (d) arrondi du **seul total**. Le module expose la valeur de la lecture (a) (`TotalFraisAlternatif`, `TotalAlternatif`, lignes de trace `tf.frais-alternatif`),
  sans qu'elle serve au total. Frais d'une catégorie regroupant plusieurs taxes : somme des cotisations arrondies de la catégorie (commune, EPCI et GEMAPI à 3 % ; syndicats et taxe d'Île-de-France à 8 %), non frais par taxe.
- **Statut (2026-12-02, J25)** : **aucun simulateur officiel de la taxe foncière (D47) : non vérifiable au simulateur ; vérification ouverte**, par un exemple officiel ou un avis réel comparé **hors dépôt** selon la règle de D47 (un écart devient
  alors un cas construit fictif équivalent). Chiffres **941** (retenue) contre **940** (alternative a).
- **Ajout du 2026-12-03 (J31, D52)** : en présence d'un dispositif personnel (exonération, maintien, dégrèvement de l'art. 1391 B), la valeur de la lecture (a) est calculée entièrement selon cette lecture, y compris les frais exonérés et la limite du dégrèvement à la cotisation restante frais compris (V139). Foyer fictif A2-75 : lecture retenue **212** ; lecture (a) **212** (frais exonérés 38 + 6 + 0 ; le module donnait 211 avant correction). Quote-part de 50 % : 911 et 911. Statut de V132 inchangé : ouvert, aucun simulateur officiel (D47).

### V133 — Seuil de mise en recouvrement de 12 € : par article de rôle ou par avis, frais compris ou non (CGI art. 1657, 2)
- **Décision d'origine** : D47 (J25). **Avis fictif** : revenu net 36 ; commune : base 36, taux 30,6 % (cotisation 36 × 30,6 % = 11,016 -> 11 ; frais 3 % × 11 = 0,33 -> 0 ; total 11) ; variante : revenu net 40, taux 30 % (cotisation 12, frais 0, total 12)
  (golden `tf-C5-total-11-sous-le-seuil`, `tf-C6-total-12-au-seuil`).
- **Lecture retenue** (art. 1657, 2, lu mot à mot : « Les cotisations d'impôts directs dont le montant total par article de rôle est inférieur à 12 € ne sont pas mises en recouvrement [...] ; elles sont allouées en non-valeurs si elles sont
  perçues au profit d'un autre budget » ; BOI-IF-AUT-90-10-20240703 § 410 : « par avis d'imposition ») : seuil **strict** appliqué au **total de l'avis, frais compris** (un article de rôle par avis) : total 11 -> montant à payer **0 €**,
  trace « non mis en recouvrement (art. 1657, 2) » ; total 12 -> **12 €**.
- **Lecture alternative** : seuil appliqué **hors frais** (cotisations seules) ; ou **par taxe** (chaque collectivité ou chaque taxe séparément, ex. une TEOM de 11 € non recouvrée même si le total de l'avis dépasse 12 €). Exemple : commune 11 + syndicat 1
  (total 12 ; test unitaire `Le_seuil_s_apprecie_sur_le_total_de_l_avis_frais_compris`) : lecture retenue **12 € à payer** ; lecture « par taxe » : 0 € (commune 11 < 12, syndicat 1 < 12).
- **Statut (2026-12-02, J25)** : **aucun simulateur officiel de la taxe foncière (D47) : non vérifiable au simulateur ; vérification ouverte**, par un exemple officiel ou un avis réel comparé **hors dépôt** selon la règle de D47.
  Chiffres : total 11 -> **0** ; total 12 -> **12** (retenue).

### Ajouts du 2026-12-02 (J25, après revue) à la section « Cas de D47 »
- **Second calcul indépendant** : la phrase « second calcul indépendant du verificateur-fiscal à venir » est périmée. Le verificateur-fiscal a fait le second calcul indépendant le 2026-12-02 : **identique** pour les golden `tf-C1` à `tf-C10`, `tf-A1` et `tf-A2` ; `tf-C11` (les frais font franchir le seuil de V133 : TSE 1 000 × 1,1 % = 11, frais 9 % -> 1, total 12, à payer 12 ; la lecture « seuil hors frais » donnerait 0) est à compléter de même.
- **Forme de la saisie** : un cas de ce module est saisissable comme **avis** (revenu net de l'art. 1388, base et taux par collectivité, TEOM). La forme « en cases de la déclaration » de CLAUDE.md est sans objet pour ce module (D47 : ni déclaration ni simulateur ; les champs seront exposés à l'écran en J26).
- **Ajout du 2026-12-02 (J25, golden C11)** : le second calcul indépendant du verificateur-fiscal de `tf-C11` est fait : **identique** (total 12 €, à payer 12 €, alternative V132 12 €, lecture « seuil hors frais » 0 €). Les 13 golden `tf-*` portent donc un second calcul identique.

### V137 — Base nette proposée à partir de la valeur locative cadastrale : arrondi (CGI art. 1388 ; art. 1657, 1, al. 1)
- **Décision d'origine** : D48 (J26). **Foyer fictif** : valeur locative cadastrale 7 001 € saisie dans la zone « J'ai la valeur locative cadastrale » du module Taxe foncière (aucune commune réelle ; aide de saisie, pas un avis).
- **Lecture retenue** : base proposée = valeur locative × (1 − abattement de 50 % de l'art. 1388, paramètre `tauxAbattementArt1388`) = 3 500,5, **arrondie à l'euro le plus proche, 0,50 compté pour 1** (art. 1657, 1, al. 1 : bases de cotisation arrondies à l'euro le plus proche ; al. 2 pour la fraction de 0,50 ; BOI-IF-TFB-30-20121210 § 1) : **3 501 €**.
- **Lecture alternative** : troncature à l'euro : **3 500 €**.
- **Statut (2026-12-02, J26)** : **ouvert** ; aucun exemple officiel de passage de la valeur locative à la base nette, aucun simulateur de la taxe foncière. **Aide de saisie sans effet de calcul** : la base n'est remplie qu'au clic sur « Utiliser cette base », seulement dans « Revenu net cadastral », et reste modifiable ; le calcul de l'avis part toujours du revenu net saisi (la base de l'avis fait foi).
- **Test** : `ModuleTaxeFonciereValeurLocativeTests` (7 001 -> 3 501).

## Cas de D49 : module Taxe foncière, dispositifs personnels (jalon J27)

Cas ouverts le 2026-12-03 (J27), au moment où ils sont codés. Aucun simulateur officiel de la taxe foncière (D47) : chaque cas porte une lecture retenue et une lecture alternative, un avis et une personne fictifs saisissables champ par champ dans le module
(avis de base X : revenu net 2 000 ; commune base 2 000, taux 40 % ; EPCI base 2 000, taux 5 % ; TEOM taux 10 % ; total de l'avis 1 143 € ; part TFPB frais compris 927 € ; TEOM et frais 216 €). Les chiffres sont ceux de deux calculs indépendants (Core et second modèle
du générateur des golden) ; second calcul indépendant du verificateur-fiscal du 2026-12-03 : identique (31 golden `tfp-*`, M3B après correction de l'origine du maintien ; `tfp-B65`, ajouté ensuite, en attente).

### V138 — Âge : « plus de 75 ans » et « plus de 65 ans » au 1er janvier 2026 (CGI art. 1391, I ; 1391 B)
- **Décision d'origine** : D49 (J27). **Foyer fictif** : avis X ; personne née le 15/06/1950, 1 part, RFR 12 000, habitation principale (module Taxe foncière, « Ma situation »). Variantes : née le 01/01/1951 (75 ans exactement), le 31/12/1950, le 31/12/1960 et le 01/01/1961.
- **Lecture retenue** : âge exact au 2026-01-01 ; « plus de 75 ans » = né au plus tard le 1950-12-31 (art. 1391 : exonération, total **216 €**) ; « plus de 65 ans et 75 ans au plus » = né du 1951-01-01 au 1960-12-31 (art. 1391 B : dégrèvement de 100 €, total 1 043 € pour 75 ans exactement). Né le 1950-06-15 : 75 ans et 6 mois, art. 1391.
- **Lecture alternative** : âge compté en années civiles au 31 décembre 2025 (2025 − 1950 = 75, donc pas « plus de 75 ans ») : né le 1950-06-15, art. 1391 B, total **1 043 €** au lieu de 216 €.
- **Statut (2026-12-03, J27)** : **ouvert ; aucun simulateur officiel de la taxe foncière (D47)** ; les textes (CGI art. 1391, I et 1391 B ; BOI-IF-TFB-10-30-20160706 § 10) disent « au 1er janvier » sans convertir l'âge en date de naissance.
- **Test** : `TaxeFonciereDispositifsTests.Age_exact_au_1er_janvier_2026_V138`, `A75_75_ans_exactement_*` ; golden `tfp-V138-*`, `tfp-A75-*`.

### V139 — Dégrèvement de 100 € de l'art. 1391 B limité à la cotisation restante : frais compris ou non (BOI-IF-TFB-10-55-40 § 80)
- **Décision d'origine** : D49 (J27). **Foyer fictif** : avis de revenu net 200 (commune 40 % = 80 ; EPCI 5 % = 10 ; frais 3 % × 90 = 2,70 -> 3 ; TEOM 10 % = 20, frais 8 % = 1,60 -> 2 ; total 115 ; part TFPB frais compris 93), personne née le 01/06/1959, habitation principale, 1 part, RFR 5 000.
- **Lecture retenue** : « dans le cas où cette cotisation est inférieure à 100 €, le montant du dégrèvement est limité au montant de la cotisation » : cotisation restante **frais de gestion compris** (la taxe payée) = 93 ; dégrèvement 93 ; total **22 €**.
- **Lecture alternative** : cotisation hors frais = 90 ; dégrèvement 90 ; total **25 €**.
- **Statut (2026-12-03, J27)** : **ouvert ; aucun simulateur officiel de la taxe foncière (D47)**.
- **Test** : `TaxeFonciereDispositifsTests.B3_cotisation_inferieure_a_100_euros_*` ; golden `tfp-B3-*`.

### V140 — Seuil de mise en recouvrement de 12 € apprécié avant ou après les dispositifs (CGI art. 1657, 2)
- **Décision d'origine** : D49 (J27). **Foyer fictif** : avis de revenu net 100 (commune 40 = 40 ; EPCI 5 ; frais 3 % × 45 = 1,35 -> 1 ; TEOM 10, frais 0,80 -> 1 ; total 57 ; part TFPB frais compris 46), personne née le 02/02/1955, habitation principale, 1 part, RFR 5 000.
- **Lecture retenue** : le dégrèvement (46) laisse un total de 11 € ; le seuil s'apprécie **après** les dispositifs (le montant mis en recouvrement est le montant dû) : 11 < 12, non mis en recouvrement, montant à payer **0 €**.
- **Lecture alternative** : seuil apprécié sur l'avis avant dégrèvement (57 ≥ 12) : montant à payer **11 €**.
- **Statut (2026-12-03, J27)** : **ouvert ; aucun simulateur officiel de la taxe foncière (D47)** ; prolonge V133.
- **Test** : `TaxeFonciereDispositifsTests.V140_*` ; golden `tfp-V140-*`.

### V141 — Quote-part sur une exonération : cotisation de chaque ligne puis frais recalculés, ou quote-part sur le total (BOI-IF-TFB-10-55-10 § 130 ; 10-55-30 § 30)
- **Décision d'origine** : D49 (J27). **Foyer fictif** : avis X ; ASPA (art. 1390) ou née le 10/05/1949 avec RFR 12 000 et 1 part (art. 1391), habitation principale ; quote-part 50 %.
- **Lecture retenue** : cotisation restante de chaque ligne exonérée = arrondi(cotisation × (1 − 50 %)) : commune 400, EPCI 50 ; frais recalculés 3 % × 450 = 13,5 -> 14 ; TEOM 216 ; total **680 €** (exonération 463 €).
- **Lecture alternative** : exonération = quote-part de la part TFPB frais compris (927 × 50 % = 463,5 -> 464) : total **679 €**.
- **Statut (2026-12-03, J27)** : **ouvert ; aucun simulateur officiel de la taxe foncière (D47)**. **Application à l'art. 1391 : analogie** (BOI-IF-TFB-10-55-10 § 130 et BOI-IF-TFB-10-55-30 § 30 ne visent que l'art. 1390 et le maintien ; aucun paragraphe de BOI-IF-TFB-10-55-20 sur l'indivision).
- **Test** : `TaxeFonciereDispositifsTests.V141_*` ; golden `tfp-V141a-*`, `tfp-V141b-*`.

### V142 — Quote-part et dégrèvement de 100 € de l'art. 1391 B (BOI-IF-TFB-10-55-40 § 50)
- **Décision d'origine** : D49 (J27). **Foyer fictif** : avis X ; personne née le 01/06/1959, habitation principale, 1 part, RFR 5 000, quote-part 10 %.
- **Lecture retenue** : « un seul dégrèvement de 100 € peut être accordé par logement » : 100 € entiers, aucune quote-part ; total **1 043 €**.
- **Lecture alternative** : quote-part appliquée comme à une exonération (10 % de 927 = 92,7 -> 93) : total **1 050 €**.
- **Statut (2026-12-03, J27)** : **ouvert ; aucun simulateur officiel de la taxe foncière (D47)**.
- **Test** : `TaxeFonciereDispositifsTests.V142_*` ; golden `tfp-V142-*`.

### V143 — Maintien (abattement de 2/3 ou 1/3) : base arrondie avant la cotisation (CGI art. 1390, II, 2° ; 1391, II, 2°)
- **Décision d'origine** : D49 (J27). **Foyer fictif** : avis de revenu net 1 001, commune seule (base 1 001, taux 40 %), maintien de l'art. 1390 avec dernière exonération en 2023 (année 3 : abattement de 2/3), habitation principale. Variantes : avis X avec dernière exonération en 2023 (année 3) et en 2022 (année 4).
- **Lecture retenue** : base retenue = arrondi à l'euro de base × (1 − quote-part × fraction) = 1 001 × 1/3 = 333,67 -> **334** ; cotisation 334 × 40 % = 133,6 -> 134 ; frais 3 % × 134 = 4,02 -> 4 ; total **138 €**. Avis X : année 3 : base 667, commune 267, EPCI 33, frais 9, TEOM 216, total **525 €** ; année 4 : base 1 333, commune 533, EPCI 67, frais 18, total **834 €**.
- **Lecture alternative** : cotisation calculée sur la base non arrondie (1 001/3 × 40 % = 133,47 -> 133) : total **137 €**.
- **Statut (2026-12-03, J27)** : **ouvert ; aucun simulateur officiel de la taxe foncière (D47)** ; la loi dit « abattement sur la valeur locative » (art. 1390, II, 2°), le BOFiP « sur le revenu cadastral de l'art. 1388 » (10-55-30 § 20) : application à la base de chaque ligne.
- **Test** : `TaxeFonciereDispositifsTests.V143_*`, `Maintien_*`, `M3_*` ; golden `tfp-V143-*`, `tfp-M3-*`, `tfp-M4-*`, `tfp-M3B-*`.

### V144 — Seuil de l'art. 1417, II (art. 1391 B ter) : un quart de part combiné à des demi-parts
- **Décision d'origine** : D49 (J27). **Foyer fictif** : avis X ; 1,75 part, RFR 39 500 (mention du plafonnement non calculé).
- **Lecture retenue** : demi-parts d'abord, le quart ensuite : 30 083 + 7 029 (première demi-part) + 2 767 (quart suivant) = **39 879 €** ; RFR 39 500 ≤ 39 879 : mention « un plafonnement en fonction du revenu peut s'appliquer ; il n'est pas calculé » ; RFR 39 880 : pas de mention.
- **Lecture alternative** : quart d'abord : 30 083 + 3 515 (premier quart) + 5 533 (demi-part suivante) = **39 131 €** ; RFR 39 500 > 39 131 : pas de mention. Seuil de l'art. 1417, I : sans effet (3 416 par demi-part, 1 708 par quart, linéaire).
- **Statut (2026-12-03, J27)** : **ouvert ; aucun simulateur officiel de la taxe foncière (D47)** ; le plafonnement lui-même n'est pas calculé (mention seulement).
- **Test** : `TaxeFonciereDispositifsTests.Seuil_de_l_art_1417_II_V144`, `Mention_1391_B_ter_*` ; golden `tfp-V144a-*`, `tfp-V144b-*`.

### Ajout du 2026-12-03 (J27, après le second calcul) à la section « Cas de D49 »
- `tfp-B65` (65 ans exactement) a reçu son second calcul indépendant du verificateur-fiscal du 2026-12-03 : identique (1 143 €, à payer 1 143 €). Les 31 golden `tfp-*` ont désormais leur second calcul ; V141 : « aucun paragraphe relevé dans BOI-IF-TFB-10-55-20-20230627 sur l'indivision (lecture du 2026-12-03) ».

## Cas de D50 (J29) : parcours par questions

Deux cas de lecture de la surcouche (parcours par questions, `ImpotSource.Presentation.Modules.Ir.Parcours`). Aucune règle de calcul n'est ajoutée : le parcours écrit des cases existantes ; ces cas fixent seulement ce que dit l'aide d'une question. Résultats **calculés par le moteur** (millésime 2025, 2026-12-03), foyers fictifs saisissables en cases de la déclaration.

### V145 — « Vivre seul » (case T, question F5) avec un adulte qui n'est pas un partenaire (parent, colocataire)
- **Décision d'origine** : D50 (J29). **Foyer fictif** : célibataire (C), 0DA 1985, 0CF 1, 1AJ 30000 ; la personne vit avec un adulte qui n'est ni son conjoint ni son partenaire de Pacs (un parent, un colocataire).
- **Lecture A (0BT cochée)** : 2 parts ; revenu net imposable 27 000 ; impôt net **0 €** ; RFR 27 000 ; taux de PAS 0 %.
- **Lecture B (0BT non cochée)** : 1,5 part ; revenu net imposable 27 000 ; impôt net **637 €** ; RFR 27 000 ; taux de PAS 2,1 %.
- **Décision retenue** : l'aide de F5 dit seulement que vivre en couple, même en union libre, n'est pas vivre seul(e) ; elle ne dit rien d'un autre adulte (parent, colocataire). La réponse de l'utilisateur fait foi : le parcours recopie « oui » dans 0BT ou laisse la case vide, sans interpréter.
- **Statut (2026-12-03, J29)** : **ouvert** ; à confirmer au simulateur officiel (notice de la case T) avant d'ajouter une précision à l'aide.
- **Test** : `ParcoursIrSaisieTests.F5_ecrit_une_case_cochee_oui_ou_vide` (mécanique) ; golden de la liste figée de `ParcoursIrGoldenTests` (B13, B14 portent 0BT).
- **Ajout du 2026-12-03 (J30)** : simulateur officiel 2026 (revenus 2025), https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm (calcul : cgi-bin/calc-2026.cgi), consulté le 2026-12-03. V145A (C, 0DA 1985, 0CF 1, 0BT, 1AJ 30000) : NBPT 2, RNICOL 27 000, IDRS2 418, IDEC 418, IINETIR 0, REVKIRE 27 000, taux 0,0 %. V145B (même foyer sans 0BT) : NBPT 1,5, IDRS2 1 056, IDEC 419, IINETIR 637, REVKIRE 27 000, taux 2,1 %. Identiques au moteur (lectures A et B). Libellé de la case T : rien sur un autre adulte. Brochure pratique IR 2026, p. 77 (note 3) et p. 79 (note 4) : « vivre seul » = ne pas vivre en concubinage ; « Vous êtes considéré comme vivant seul même si vous cohabitez avec un descendant, un ascendant ou un collatéral. » ; p. 76 et p. 79 : l'année d'un mariage, d'un Pacs, d'un divorce, d'une séparation ou d'une rupture de Pacs, la condition s'apprécie au 31 décembre.
- **Verdict (2026-12-03, J30)** : lecture A confirmée pour la cohabitation avec un ascendant, un descendant ou un collatéral (0BT cochée : 2 parts, 0 €). Colocataire sans lien de famille ni concubinage : non traité explicitement par les sources admises consultées (BOFiP BOI-IR-LIQ-10-20-20-10 inaccessible le 2026-12-03, HTTP 403) ; la réponse de l'utilisateur fait foi. Aide de F5 complétée : parenté par le sang ; année d'un divorce ou d'une séparation appréciée au 31 décembre (défaut de J29 corrigé).
- **Statut (2026-12-03, J30)** : **confirmé** (chiffres et cohabitation familiale) ; **ouvert** pour le seul cas du colocataire (non sourcé).

### V146 — Changement de situation dans l'année saisi à la situation du 31 décembre (CGI art. 196 bis ; art. 6, 5 et 6)
- **Décision d'origine** : D50 (J29). **Foyer fictif** : mariage en 2025 ; marié (M), 0DA 1990, 0DB 1991, 1AJ 30000, 1BJ 20000.
- **Lecture retenue** : l'aide de F1 demande la situation du 31 décembre pour une année de mariage, de Pacs, de séparation ou de divorce ; la saisie est donc celle de M sans date, même résultat que le foyer marié toute l'année : 2 parts ; revenu net imposable 45 000 ; impôt net **2 000 €** ; RFR 45 000 ; taux de PAS 4,0 %.
- **Lecture alternative** : situation du 1er janvier (deux célibataires, deux déclarations séparées) : déclarant 1 (C, 0DA 1990, 1AJ 30000) impôt net 1 564 € ; déclarant 2 (C, 0DA 1991, 1AJ 20000) impôt net 126 € ; total **1 690 €**, différent de 2 000 € ; dans ce cas l'aide de F1 revient au renvoi vers la notice (la date du changement n'est pas modélisée, comme dans la vue experte).
- **Statut (2026-12-03, J29)** : **ouvert** ; à confirmer au simulateur officiel (année d'un mariage).
- **Test** : `ParcoursIrStructureTests.Le_texte_et_l_aide_de_chaque_question_sont_ceux_de_la_specification` (F1).
- **Ajout du 2026-12-03 (J30)** : simulateur officiel 2026 (revenus 2025), même URL, consulté le 2026-12-03. V146M (M sans date, 0DA 1990, 0DB 1991, 1AJ 30000, 1BJ 20000) : NBPT 2, RNICOL 45 000, IDRS2 2 398, IDEC 398, IINETIR 2 000, REVKIRE 45 000, identique au moteur. V146C1 (C, 0DA 1990, 1AJ 30000) : IINETIR 1 564 ; V146C2 (C, 0DA 1991, 1AJ 20000) : IINETIR 126 ; total 1 690. Brochure pratique IR 2026, p. 75 : « en cas de mariage, conclusion de Pacs, divorce, séparation ou rupture de Pacs en cours d'année, c'est la situation au 31 décembre qui est retenue » ; une seule déclaration commune pour l'année entière (p. 75) ; option irrévocable pour l'imposition distincte l'année du mariage ou du Pacs (p. 75-76), non modélisée : la lecture alternative (1 690 €) en est le résultat.
- **Verdict (2026-12-03, J30)** : lecture retenue **confirmée** (situation au 31 décembre, CGI art. 6, 5 et 196 bis). L'aide de F1 signale que l'option pour deux impositions séparées n'est pas prise en charge.
- **Statut (2026-12-03, J30)** : **clos, confirmé par le simulateur officiel et la brochure**.

### V147 — Versements d'épargne retraite (6NS) sans plafond de déduction (6PS) (CGI art. 163 quatervicies)
- **Décision d'origine** : D50 (J30, question C1). **Foyer fictif** : célibataire (C), 0DA 1990, 1AJ 30000, 6NS 2000.
- **Moteur** (constaté, `ParcoursIrCasOuvertsTests`) : sans 6PS, plafond nul, **aucune déduction** (lecture V91 : déduction = min(6NS ; 6PS)). V147A (6NS 2000, 6PS vide) : revenu net imposable 27 000 ; impôt net 1 564 €. V147B (6NS 2000, 6PS 4710) : revenu net imposable 25 000 ; impôt net 1 244 €.
- **Simulateur officiel 2026** (POST `cgi-bin/calc-2026.cgi`, consulté le 2026-12-03, formulaire https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm) : **V147A : calcul refusé**, message « COTISATIONS 6RS, 6RT, 6RU, 6NS, 6NT OU 6NU SANS PLAFOND CORRESPONDANT ». V147R (sans 6NS) : RNICOL 27 000, IINETIR 1 564. V147B (6NS 2000, 6PS 4710) : RNICOL 25 000, IINETIR 1 244.
- **Écart** : V147R et V147B sont identiques au moteur ; sur V147A le simulateur **refuse** le calcul alors que le moteur calcule sans déduction. Écart constaté et soumis à Broly ; **aucune règle modifiée en J30**. L'aide de C1c dit : « Sans ce montant, ImpotSource ne déduit pas vos versements, sauf mise en commun des plafonds d'un couple (vue experte). ».
- **Lecture retenue** : plafond vide = aucune déduction (comportement actuel du moteur). **Lecture alternative** : refuser le calcul comme le simulateur (message équivalent), à arbitrer.
- **Statut (2026-12-03, J30)** : **ouvert ; écart avec le simulateur officiel (refus) constaté, soumis à Broly ; aucune règle modifiée en J30**.
- **Ajout du 2026-12-03 (J30, après le validateur)** : écart expliqué dans **D51** (même résultat que le simulateur sur tout foyer qu'il calcule ; refus contre calcul à plafond nul sur la saisie incomplète) ; choix (a) alerte ou (b) refus en attente de Broly.
- **Test** : `ParcoursIrCasOuvertsTests.V147*` (constat du moteur) ; `ParcoursIrJ30Tests.Les_versements_et_les_plafonds_sont_recopies_dans_6NS_6NT_6PS_6PT` (écriture des cases).
- **Ajout du 2026-12-03 (J31)** : cas complémentaires joués au simulateur officiel 2026 (même URL, consulté le 2026-12-03) : V147C à V147Q, résultats recopiés sous D51. Règle constatée : refus si 6NS > 0 sans 6PS, si 6NT > 0 sans 6PT, si 6QR est cochée sans 6PS ou sans 6PT (même sans versement) ; plafond saisi à 0 : calcul sans déduction ; versement saisi à 0 sans plafond : calcul.
- **Verdict (2026-12-03, J31)** : Broly a retenu l'option (b) de D51 (« Ok reco ») ; la lecture alternative (refus) devient la lecture retenue ; messages M1, M2 et M3 de D51 ; aides de C1c et C1d corrigées (la phrase « Sans ce montant, ImpotSource ne déduit pas vos versements… » était devenue fausse).
- **Statut (2026-12-03, J31)** : **clos, confirmé par le simulateur officiel** (V147A à V147Q).
- **Test (J31)** : `ParcoursIrCasOuvertsTests.V147*` (refus M1, M2, M3 et calculs aux valeurs du simulateur) ; `RefusPlafondsEpargneRetraiteTests` (Core).
- **Ajout du 2026-12-03 (J31, relevé complémentaire)** : V147B (célibataire C, 0DA 1990, 1AJ 30000, 6NS 2000, 6PS 4710), joué au simulateur officiel 2026 (même URL, consulté le 2026-12-03) : NBPT 1, RNICOL 25 000, IDRS2 1 474, IINETIR 1 244, REVKIRE 27 000 ; identique au moteur (`ParcoursIrCasOuvertsTests.V147B` contrôle désormais IDRS2 1 474 et le revenu fiscal de référence 27 000).

### V148 — Intérêts (2TR) saisis sans 2BH ni 2CK (CGI art. 200 A ; art. 235 ter ; brochure pratique IR 2026, p. 123 et p. 132)
- **Décision d'origine** : D50 (J30, question R4). **Foyer fictif** : célibataire (C), 0DA 1990, 1AJ 30000, 2TR 1000 ; variante : 2BH 1000 et 2CK 128.
- **Lecture retenue** : R4 remplit 2TR (et 2DC, 2OP) seulement ; 2BH et 2CK (préremplis sur la déclaration, brochure p. 132 et p. 123) se saisissent dans la vue experte (l'aide de R4 le dit : « Les montants déjà soumis aux prélèvements sociaux et l'impôt déjà retenu par votre banque se saisissent dans la vue experte. »). **Lecture alternative** : deux questions de plus (2BH, 2CK) dans le parcours (R4d et R4e proposées par le verificateur-fiscal, non retenues en J30).
- **Simulateur officiel 2026** (POST `cgi-bin/calc-2026.cgi`, consulté le 2026-12-03) : **V148A** (2TR 1000) : IINETIR 1 692, NAPCRP 186, IINET 1 878, REVKIRE 28 000. **V148B** (2TR 1000, 2BH 1000, 2CK 128) : IINETIR 1 564, NAPCRP 0, IINET 1 564.
- **Moteur** (constaté, `ParcoursIrCasOuvertsTests`) : V148A impôt net 1 692, prélèvements sociaux 186, RFR 28 000 ; V148B impôt net 1 564, prélèvements sociaux 0. **Identique au simulateur** (aucun écart de calcul).
- **Enjeu** : un foyer à intérêts bancaires ordinaires qui ne saisit pas 2BH ni 2CK dans la vue experte voit ses prélèvements sociaux calculés une seconde fois et ne récupère pas l'impôt déjà retenu (1 878 € au lieu de 1 564 € dans l'exemple). Le résultat n'est pas faux au sens du moteur, mais s'écarte de la déclaration préremplie.
- **Statut (2026-12-03, J30)** : **ouvert ; arbitrage de périmètre soumis à Broly** (2BH et 2CK dans le parcours ou dans la vue experte).
- **Test** : `ParcoursIrCasOuvertsTests.V148*` (constat du moteur) ; `ParcoursIrStructureTests.Les_cases_non_couvertes_2BH_et_2CK_restent_renvoyees_a_la_vue_experte_R4d_et_R4e_n_existent_pas`.
- **Verdict (2026-12-03, J31)** : Broly a retenu la lecture alternative (« Ok reco ») : questions R4d (2BH) et R4e (2CK) ajoutées au parcours après R4c, sous la condition R4 = oui ; renvoi réduit à 2CG, 2DF et 2CA ; chiffres V148A et V148B inchangés (moteur identique au simulateur). **Statut** : **clos**.
- **Test (J31)** : `ParcoursIrStructureTests.Les_cases_2BH_et_2CK_sont_couvertes_par_R4d_et_R4e_et_le_renvoi_se_limite_a_2CG_2DF_2CA` (remplace le test cité ci-dessus) ; `ParcoursIrJ30Tests.R4d_et_R4e_recopient_2BH_et_2CK_*` ; `ParcoursIrGoldenTests` (4 golden J8 de plus : A05, A07, T24, V51).

### V149 — Quote-part : bien commun d'époux en communauté (hors indivision) ; part dans le bien retenue comme quote-part d'impôt (J31, parcours « Taxe foncière », questions S5 et S5a)
- **Décision d'origine** : D50 (J31) ; D49 (quote-part de l'exonération, V141). **Foyer fictif** (saisissable dans le module, jamais un revenu imposable) : avis du golden `tf-A2` sans total lu ni montant à payer lu ; personne née le 10/05/1949, habitation principale, revenu fiscal de référence 11 000, 1 part.
- **Lecture retenue** : un bien commun d'époux mariés sous un régime de communauté n'est pas une indivision : la quote-part reste vide (100 %), l'exonération de l'art. 1391 porte sur toute la part de taxe : **exonération 1 395 €, total 212 €**.
- **Lecture alternative** : l'époux saisit 50 % comme quote-part (la question S5a dit « Quelle est votre part dans ce logement (quote-part, en %) ? ») : cotisations restantes commune 496, intercommunalité 134, taxe pour les milieux aquatiques 6, frais 19 ; syndicat 26, taxe de la région Île-de-France 11, frais 3 ; taxe spéciale d'équipement 4, frais 0 ; soit 699 ; **exonération 696 €, total 911 €**.
- **Source de l'écart de lecture** : l'aide de S5 écarte le bien commun d'époux en communauté du champ de l'indivision (BOI-IF-TFB-10-55-10-20230627 § 130) ; le BOFiP pose aussi la condition « disposition privative d'un logement dans l'immeuble indivis » (non modélisée). Aucun simulateur officiel de la taxe foncière n'existe (D47) : aucun résultat officiel.
- **Statut (2026-12-03, J31)** : **ouvert** ; l'utilisateur qui saisit une quote-part voit le total correspondant ; l'aide de S5 l'informe, sans le conseiller.
- **Test** : `ParcoursTfCasOuvertsTests.V149*` (constat du moteur, valeurs du second calcul à la main du verificateur-fiscal du 2026-12-03).
- **Ajout du 2026-12-03 (J31, passe B) — source de l'écart de lecture de V149 (remplace la ligne « Source de l'écart de lecture » ci-dessus, sans la réécrire)** : la doctrine traite le bien de communauté (BOI-IF-TFB-10-55-10-20230627 § 50 ; BOI-IF-TFB-10-55-20-20230627 § 10 ; BOI-IF-TFB-10-55-40-20230627 § 30) à part de l'indivision, seule visée par la limite de la quote-part d'impôt (BOI-IF-TFB-10-55-10-20230627 § 130), qui pose aussi la condition « disposition privative d'un logement dans l'immeuble indivis » (non modélisée). Retouche du verificateur-fiscal sur la passe A.

### V150 — Indivision successorale du conjoint ou partenaire survivant : exonération totale ou limitée à la quote-part (J31, parcours « Taxe foncière », question S5)
- **Décision d'origine** : D50 (J31, passe B) ; D49 (quote-part de l'exonération, V141) ; retouche du verificateur-fiscal du 2026-12-03 sur l'aide de S5 (« ImpotSource ne traite pas le cas particulier de l'indivision successorale entre le conjoint ou partenaire lié par un pacte civil de solidarité survivant et les autres héritiers »).
- **Doute** : indivision successorale du conjoint ou partenaire survivant (BOI-IF-TFB-10-55-10-20230627 § 140 : exonération totale de l'art. 1390, I ; BOI-IF-TFB-10-55-40-20230627 § 50 : dégrèvement de l'art. 1391 B accordé ; pour l'art. 1391, I, le § 60 de BOI-IF-TFB-10-55-20 renvoie au § 130 et suivants, le § 140 ne visant que l'art. 1390 : doute).
- **Foyer fictif** (saisissable dans le module, jamais un revenu imposable) : avis du golden `tf-A2` sans total lu ni montant à payer lu ; titulaire de l'allocation de solidarité aux personnes âgées (S2 « oui »), habitation principale, indivision (S5 « oui »), quote-part 50 % ; ni date de naissance, ni revenu fiscal de référence, ni nombre de parts (A2 est le foyer fictif du golden, sans total ni montant à payer lus).
- **Lecture retenue** : quote-part saisie (50) : l'exonération est limitée à la quote-part ; montants lus dans le résultat du module : **exonération 696 €, total 911 €**.
- **Lecture alternative** : quote-part vide : exonération totale de l'art. 1390, I : **exonération 1 395 €, total 212 €**.
- **Statut (2026-12-03, J31)** : **ouvert** ; aucun simulateur officiel de la taxe foncière n'existe (D47) : aucun résultat officiel ; l'aide de S5 dit que le cas n'est pas traité, sans le conseiller.
- **Test** : `ParcoursTfCasOuvertsTests.V150*` (constat du moteur sur les deux lectures ; vert dès l'écriture, aucun code de règle modifié).

### V151 — Taxe foncière déductible au réel : montant total de l'avis (taxe foncière, taxe d'enlèvement des ordures ménagères et frais) ou taxe foncière seule (J32, parcours « Location meublée », question C2)
- **Décision d'origine** : D50 (J32, passe A) ; D43 et D44 (module Location meublée, réel) ; rapport du verificateur-fiscal du 2026-12-03 (§ E, point 10) ; CGI art. 39, 1, 4° ; BOI-BIC-CHG-40-30-20181003 § 40 ; CGI art. 1400, I et art. 1415.
- **Doute** : BOI-BIC-AMT-20-40-10-20-20170301 § 60 cite « des taxes foncières et des taxes annexes à ces impôts » sans définir les taxes annexes ; le § 50 range dans les loyers les dépenses du propriétaire mises à la charge du locataire. Le montant de l'avis comprend la taxe d'enlèvement des ordures ménagères et les frais : sont-ils déductibles comme taxe foncière ?
- **Foyer fictif** (saisissable dans le module, jamais un revenu imposable) : golden G4 du guide (`lmnp-guide-G4`, loyers 7 200, intérêts d'emprunt 900, charges de copropriété 800, assurance propriétaire non occupant 120, construction 72 000 sur 50 ans, dotation 1 440), avis de taxe foncière de 700 dont 100 de taxe d'ordures ménagères ; déclarant 1, célibataire, 0DA 1980, 1AJ 30 000, puis reprise vers l'IR.
- **Lecture retenue** (aide de C2 : montant de l'avis) : charge 700 ; charges 900 + 700 + 800 + 120 = 2 520 ; résultat 7 200 − 2 520 − 1 440 = **3 240** → 5NA 3 240.
- **Lecture alternative** (taxe foncière seule, 600) : charges 900 + 600 + 800 + 120 = 2 420 ; limite 7 200 − 2 420 = 4 780, la dotation de 1 440 est déduite en entier ; résultat 7 200 − 2 420 − 1 440 = **3 340** → 5NA 3 340. Second calcul à la main du verificateur-fiscal.
- **Statut (2026-12-03, J32)** : **ouvert** ; la partie module n'a pas de simulateur officiel ; seule la chaîne 5NA → IR peut être jouée au simulateur officiel. L'aide de C2 dit « montant de l'avis » sans conseiller.
- **Test** : `ParcoursLmnpCasOuvertsTests.V151*` (constat du module sur les deux lectures, valeurs du second calcul à la main ; vert dès l'écriture, aucun code de règle modifié).
- **Ajout daté 2026-12-03 (J33), rapport du verificateur-fiscal** : statut **toujours ouvert** ; aucune source admise ne tranche, aucun code modifié, aide de C2 inchangée. Recherches faites : CGI art. 39, 1, 4° (ne cite ni la taxe d'enlèvement des ordures ménagères ni les frais de gestion) ; BOI-BIC-CHG-40-30-20181003 § 1, 10, 40 (ne tranche pas) ; brochure IR 2026 p. 173 à 175 (rien) ; CGI art. 1523 al. 1 (taxe établie au nom du propriétaire : cohérent avec la lecture (a) sans la trancher) ; brochure p. 350 et BOI-RFPI-BASE-20-50-20200506 § 100 (TEOM non déductible pour les revenus fonciers seulement, condition de l'art. 31, I, 1°, c absente de l'art. 39, 1, 4°). Les deux lectures restent : **3 240** (avis, 700) et **3 340** (avis sans TEOM, 600, frais de gestion gardés). Variante refacturée au locataire (100 inclus dans les loyers, 7 300) : recette et charge **3 340** ; neutralisée **3 340** ; recette sans charge **3 440** (incohérente).
- **Ajout daté 2026-12-03 (J34, étape 0)** : statut **clos (tranché par Broly le 2026-12-03, « Ok reco »)**. Lecture retenue : la taxe foncière déductible au réel est le **montant total de l'avis**, TEOM et frais compris : **3 240** (5NA 3 240) sur le foyer fictif. Lecture alternative écartée : taxe foncière seule (600), **3 340**. Motif : l'exclusion de la TEOM (brochure pratique IR 2026, p. 350 ; BOI-RFPI-BASE-20-50-20200506 § 100) vise la location nue au titre d'une condition de l'art. 31, I, 1°, c, absente de l'art. 39, 1, 4° ; BOI-BIC-CHG-40-30-20181003 § 1, 30 et 40 ; BOI-ANNX-000121-20210526. Variante refacturée au locataire : loyers 7 300 et charge 700 (recette et charge), résultat **3 340**. L'aide et la source de C2 sont remplacées ; le test V151 existant reste tel quel ; décision consignée sous D50 (docs/decisions.md, ajout du 2026-12-03, J34).

## Cas de D56 (adoptée le 2026-12-07) : descripteur de la liasse 2033 (J37, étape 2a)

Lectures retenues par le moteur de lecture des documents, sans règle fiscale ni paramètre : elles décident de la confiance accordée à une valeur lue et du refus d'un PDF, jamais d'un montant d'impôt. Aucun simulateur officiel ne les tranche : le résultat d'impôt est le même dans les deux lectures ; ce qui change est l'acceptation du document et le niveau de confiance (« lu » ou « à vérifier »). Foyer fictif de base : celui du guide G4 (`lmnp-guide-G4`), saisissable dans les champs du module Location meublée (loyers 7 200, intérêts d'emprunt 900, charges de copropriété 800, assurance 120, taxe foncière 700, terrain 18 000, construction 72 000 amortie sur 50 ans, cumul d'amortissement de début d'exercice 3 960, dotation de l'année 1 440) ; jamais un revenu imposable.

### V152 — Millésime d'une liasse 2033 : édition du formulaire (« 2033-B-SD 2026 ») et année de clôture (« N clos le 31/12/2025 »), toutes deux obligatoires, ou édition seule (J37, descripteur `liasse-2033-2026`)
- **Décision d'origine** : D56 (adoptée le 2026-12-07) ; D53 (millésime différent : refus) ; formulaire 2033-SD 2026, cerfa 15948*08, p. 2 et 3 (en-tête « N° 2033-B-SD 2026 » et « Exercice N clos le ») ; notice 2033-NOT-SD 2026.
- **Doute** : le formulaire de l'édition 2026 s'applique aux exercices clos en 2025, mais rien dans les sources admises ne dit qu'un logiciel de cabinet n'imprime pas l'édition 2026 sur un exercice décalé ou d'une autre année. Faut-il exiger l'année de clôture en plus de l'édition ?
- **Foyer fictif** : G4, liasse 2033-SD édition 2026 dont l'exercice est clos le 31/12/2025 (cas nominal) ; puis la même liasse dont la date de clôture lue est 30/06/2026 (exercice décalé, cas d'un document qui n'est pas celui des revenus 2025).
- **Lecture retenue** : édition 2026 **et** année de clôture 2025 (revenus 2025) exigées ; toute autre édition ou année : refus `MillesimeDifferent`, aucune lecture partielle. Cas nominal : dotation 1 440 lue, résultat du module **3 240** (5NA 3 240) ; exercice clos le 30/06/2026 : refus, saisie à la main.
- **Lecture alternative** : édition seule exigée (l'année de clôture n'est pas vérifiée) : le document décalé est accepté, la dotation 1 440 d'un autre exercice est proposée à la relecture (aucun effet automatique : l'écran de relecture la montre « lu »), résultat du module **3 240** si elle est retenue.
- **Statut (2026-12-07, J37 2a)** : **ouvert** ; aucun simulateur ni source admise ne tranche ; la lecture retenue est la plus prudente (refus plutôt que lecture d'un autre exercice).
- **Test** : `LiasseLectureTests.Une_autre_edition_ou_une_autre_annee_de_cloture_est_refusee_sans_lecture_partielle`, `Une_date_de_cloture_qui_n_est_pas_jj_mm_aaaa_est_refusee`, `La_date_de_cloture_est_cherchee_sous_le_libelle_dans_une_tolerance_documentee`.

### V153 — Contrôle informatif : dotations du cadre II de la 2033-C (572) égales à la dotation aux amortissements de la 2033-B (254) (J37, descripteur `liasse-2033-2026`)
- **Décision d'origine** : D56 (adoptée le 2026-12-07) ; formulaire 2033-SD 2026 (2033-B ligne 254 ; 2033-C cadre II case 572) ; le formulaire n'imprime aucune égalité entre ces deux cases.
- **Doute** : la dotation de la 2033-B comprend en principe celles du cadre II de la 2033-C, mais elles peuvent légitimement différer (par exemple une dotation étalée sur des frais hors immobilisation, un amortissement dérogatoire). Un écart est-il une erreur de lecture ?
- **Foyer fictif** : G4, liasse dont la 2033-B porte 254 = 1 500 (dotation comptable de 1 440 sur la construction et 60 d'étalement de frais d'acquisition) et la 2033-C 572 = 1 440 ; saisie dans le module : dotation de l'année 1 440, frais d'acquisition hors champ.
- **Lecture retenue** : contrôle **informatif** : son échec met les postes 254 et 572 « à vérifier » (motif « contrôle informatif en échec »), sans autre effet ; un contrôle informatif non évaluable est ignoré ; le poste cible 522 (dotation 1 440, `lmnp.construction.dotationAnneePleine`) reste « lu ». Résultat du module avec la dotation 1 440 : **3 240**.
- **Lecture alternative** : aucun contrôle entre 572 et 254 : tous les postes restent « lu », l'écart de 60 n'est pas signalé ; résultat du module **3 240**.
- **Statut (2026-12-07, J37 2a)** : **ouvert** ; aucune source admise ne fixe l'égalité ; l'écart est signalé sans bloquer.
- **Test** : `LiasseLectureTests.Le_controle_informatif_en_echec_met_les_deux_postes_a_verifier_sans_autre_effet`, `Le_controle_informatif_non_evaluable_est_ignore`.

### V154 — Contrôles d'égalité de la liasse non imprimés par le formulaire, avec tolérance d'arrondi ⌊(n + 1) / 2⌋ euros (J37, descripteur `liasse-2033-2026`)
- **Décision d'origine** : D56 (adoptée le 2026-12-07) ; formulaire 2033-SD 2026 : seules les égalités « 1 - Résultat d'exploitation (I - II) » (270) et « 2 - Bénéfice ou perte : produits (I + III + IV) - charges (II + V + VI + VII) » (310) sont imprimées ; les autres (232, 264, 570, 572, 576, 526) sont des lectures retenues.
- **Doute** : les montants d'une liasse sont arrondis à l'euro ; une somme de n termes arrondis peut différer du total arrondi d'au plus (n + 1) / 2 euros (chaque terme et le total sont à ± 0,5 €). Faut-il tolérer cet écart, et ces égalités valent-elles pour tous les cabinets ?
- **Foyer fictif** : G4, compte de résultat 218 = 7 200, 242 = 920, 244 = 700, 254 = 1 440, 294 = 900 ; total des charges 264 imprimé 3 061 (somme des onze termes : 3 060, écart 1) ; saisie dans le module : mêmes charges, résultat **3 240**.
- **Lecture retenue** : écart toléré ⌊(n + 1) / 2⌋ euros, n étant le nombre de termes (264 : onze termes, 6 € ; 270 : deux termes, 1 € ; 576 et 526 : trois termes, 2 €) ; écart de 1 sur 264 : contrôle réussi, postes « lu » ; écart de 7 : échec, les lignes du contrôle passent « à vérifier ».
- **Lecture alternative** : égalité stricte : écart de 1 = échec, les onze termes et le total passent « à vérifier ».
- **Statut (2026-12-07, J37 2a)** : **ouvert** ; aucune source admise ne fixe cette tolérance ; aucun effet sur un montant d'impôt (résultat **3 240** dans les deux lectures), seulement sur le niveau de confiance.
- **Test** : `LiasseLectureTests.L_ecart_d_arrondi_est_tolere_jusqu_a_la_moitie_du_nombre_de_termes_plus_un_arrondi_a_l_entier_inferieur`, `Le_controle_de_difference_a_deux_termes_tolere_un_euro`, `Tous_les_controles_de_la_liasse_sont_evaluables_et_reussis_avec_leur_tolerance_d_arrondi`.

### V155 — Case vide d'une ligne de la 2033-B (code de ligne sans montant) : valeur 0 ou valeur absente (J37, descripteur `liasse-2033-2026`)
- **Décision d'origine** : D56 (adoptée le 2026-12-07) ; formulaire 2033-SD 2026, 2033-B : une ligne sans montant ne porte que son code ; notice 2033-NOT-SD 2026 (une case non servie est laissée vide).
- **Doute** : une case vide de la 2033-B vaut-elle 0 (convention de la liasse) ou une valeur inconnue ? La lecture en dépend pour tous les contrôles de somme (232, 264, 310), dont les termes sont en grande partie des cases vides.
- **Foyer fictif** : G4, compte de résultat dont seules les lignes 218, 242, 244, 254, 294 et les totaux 232, 264, 270, 310 sont servies (7 200, 920, 700, 1 440, 900 ; totaux 7 200, 3 060, 4 140, 3 240) ; les 18 autres lignes (210, 214, 222…) portent seulement leur code ; résultat du module **3 240**.
- **Lecture retenue** : un code lu, sans aucun montant après lui sur sa ligne, vaut 0 (« lu ») pour les postes qui le prévoient (2033-B seulement) ; les contrôles de somme sont évaluables. Un code lu suivi d'un jeton illisible reste illisible, jamais 0 ; dans la 2033-C (cases vides imprimées « 0 »), une case sans montant est non trouvée (jamais comblée par le code de la case voisine).
- **Lecture alternative** : case vide = valeur absente : 18 postes de la 2033-B sans valeur, tous les contrôles « non évaluables », tous les postes de la 2033-B « à vérifier » ; résultat du module **3 240** (les postes cibles viennent de la 2033-C).
- **Statut (2026-12-07, J37 2a)** : **ouvert** ; la convention « vide = 0 » est celle de la liasse mais aucune source admise ne l'écrit pour la lecture automatique.
- **Test** : `LiasseLectureTests.Les_postes_de_controle_seul_sont_lus_sans_champ_cible_et_les_cases_vides_de_la_2033_B_valent_zero`, `Une_case_vide_de_la_2033_C_n_est_pas_comblee_par_le_code_de_la_colonne_suivante`.

## Cas de D56, suite : import de la liasse 2033 dans le module Location meublée (J37, étape 2b)

### V156 — Seule la liasse de l'exercice du module est acceptée, colonnes « début » : liasse N-1 avec colonnes « fin » non prise en charge (J37, import de la liasse dans le module)
- **Décision d'origine** : D56 (adoptée le 2026-12-07) et complément de l'étape 2b ; formulaire 2033-SD 2026 (cadre II de la 2033-C : colonnes « début » et « fin » d'exercice).
- **Doute** : le cumul des amortissements au 31/12/2024 se lit en colonne « début » de la liasse de l'exercice 2025 ou en colonne « fin » de la liasse de l'exercice 2024. Les deux donnent le même nombre ; quelle liasse accepter ?
- **Foyer fictif** : G4, cumul du comptable 3 960 au 31/12/2024 (liasse 2025 : case 520 ou 570 en début = 3 960 ; liasse 2024 : case de fin = 3 960) ; saisi dans les champs « Cumul des amortissements du comptable au 31/12/2024 » du bien ; résultat **3 240** en 5NA.
- **Lecture retenue** : seule la liasse du formulaire 2026 (exercice clos en 2025, descripteur `liasse-2033-2026`) est acceptée ; les colonnes « début » sont lues ; tout autre millésime est refusé (`MillesimeDifferent`, V152).
- **Lecture alternative** : accepter aussi la liasse de l'exercice 2024 (formulaire 2025), colonnes « fin », par un second descripteur : même cumul 3 960, même résultat **3 240** ; **non faite** (codes de ligne et libellés du formulaire 2025 non vérifiés ; descripteur à rédiger).
- **Statut (2026-12-07, J37 2b)** : **ouvert** ; aucun effet sur un montant d'impôt (le cumul est un contrôle).
- **Test** : `ImportLiasseLmnpTests.La_liasse_d_un_autre_millesime_est_refusee`.

### V157 — Amortissement de terrain lu dans la liasse (cases 510 ou 512 non nulles) : cumul « à vérifier », rien d'autre n'est écrit (J37, import de la liasse dans le module)
- **Décision d'origine** : D56 et complément de l'étape 2b ; formulaire 2033-SD 2026 (2033-C, cadre II, ligne « Terrains »).
- **Doute** : un terrain n'est pas amortissable (le module ne l'amortit jamais) ; une liasse qui en porte l'amortissement reflète une pratique du cabinet (provision, composant). Faut-il importer le cumul malgré tout ?
- **Foyer fictif** : G4 avec 510 = 600, 520 = 3 360, 570 = 3 960 (somme cohérente), 522 = 1 440, 526 = 4 800 ; saisie dans le module : terrain 18 000, construction 72 000, cumul 3 960, durée 50.
- **Lecture retenue** : le cumul 570 est proposé « à vérifier » avec un motif (« amortissement de terrain, ligne 510 ») ; seule la valeur d'origine du terrain est écrite pour le terrain ; écart de contrôle 4,93 € inchangé ; résultat **3 240**.
- **Lecture alternative** : refuser tout l'import quand 510 ou 512 est non nul (message, saisie à la main) : rien n'est écrit ; une fois saisi à la main, résultat **3 240** (aucune différence de montant).
- **Statut (2026-12-07, J37 2b)** : **ouvert** ; aucune source admise ne traite la liasse d'un terrain amorti ; effet limité au niveau de confiance.
- **Test** : `ImportLiasseLmnpTests.Un_amortissement_de_terrain_lu_met_le_cumul_a_verifier_avec_son_motif`.

### V158 — Liasse établie par entreprise, module par logement : un seul logement visé, confirmé par l'utilisateur, rien n'est réparti (J37, import de la liasse dans le module)
- **Décision d'origine** : D56 et complément de l'étape 2b ; notice 2033-NOT-SD 2026, p. 4 (la liasse est établie par entreprise).
- **Doute** : la liasse agrège tous les logements loués meublés de l'entreprise ; le module raisonne par logement. Comment reprendre une liasse à deux logements ?
- **Foyer fictif** : G4 (« Studio rue des Acacias » : terrain 18 000, construction 72 000, cumul 3 960, dotation 1 440) et « Studio du port » (terrain 13 000, construction 52 000, durée 50, dotation 1 040, cumul 2 860 selon neuf mois de 30 jours en 2022) ; liasse agrégée : 420 = 31 000, 430 = 124 000, 522 = 2 480, 570 = 6 820.
- **Lecture retenue** : la relecture demande le logement visé et la case « Cette liasse ne concerne que ce logement » (non cochée par défaut, retirée à chaque changement de logement) ; sans les deux, aucune ligne n'est cochable ; aucun logement : « Créez d'abord le logement dans l'onglet Biens ». Avec la liasse agrégée ci-dessus, la saisie manuelle de chaque logement donne **3 240** pour G4 ; confirmer à tort le Studio des Acacias y écrirait 31 000, 124 000 et 6 820 (dotation 2 480, résultat **2 200** au lieu de 3 240) : la confirmation est la seule garantie, l'application ne peut pas la déduire.
- **Lecture alternative** : répartir les montants entre logements au prorata des valeurs brutes saisies : **rejetée** (aucune clé de répartition sourcée ; les valeurs de chaque logement sont déjà connues de l'utilisateur, l'import n'apporterait rien, une clé erronée donnerait un résultat faux sans alerte).
- **Statut (2026-12-07, J37 2b)** : **ouvert** ; aucun simulateur ne tranche (le simulateur officiel ne reprend pas de liasse) ; lecture la plus prudente.
- **Test** : `ImportLiasseLmnpTests.Sans_confirmation_du_logement_aucune_ligne_n_est_cochable_et_le_motif_le_dit`, `Appliquer_sans_logement_confirme_n_ecrit_rien_meme_si_l_ecran_repond_oui`, `Sans_aucun_logement_le_message_demande_de_le_creer_d_abord_et_rien_n_est_applicable`, `Avec_deux_logements_la_valeur_n_est_ecrite_que_dans_le_logement_choisi_et_confirme`, `Avec_deux_logements_la_preselection_est_le_logement_affiche_du_module_et_changer_de_logement_retire_la_confirmation`.

### V159 — Dotation d'une année pleine tirée de la case 522 : conditions (524 = 0, 434 = 0, mise en service au plus tard le 01/01/2025), toujours « à vérifier » ; méthode des deux cumuls 520 / 526 écartée (J37, import de la liasse dans le module)
- **Décision d'origine** : D46 (« Je n'ai pas la durée ») et D56 ; BOI-BIC-AMT-20-10-20120912 § 220 à 250 (dotation d'un exercice de 12 mois, première et dernière années) ; formulaire 2033-SD 2026 (2033-C, cadre II, ligne « Constructions », cases 520 à 526).
- **Doute** : la dotation de l'exercice lue en case 522 n'est celle d'une année pleine que si l'exercice a 12 mois, n'est pas la dernière année du plan, et si la construction est en service depuis le début de l'exercice sans sortie ni diminution.
- **Foyer fictif** : G4, liasse 2025 : 520 = 3 960, 522 = 1 440, 524 = 0, 526 = 5 400, 434 = 0 ; construction 72 000 mise en service le 01/04/2022 ; durée proposée 72 000 / 1 440 = **50** ans (bouton « Utiliser cette durée »), résultat **3 240**.
- **Lecture retenue** : 522 est proposée seulement si 524 = 0, 434 = 0 et mise en service au plus tard le 01/01/2025 (sinon ligne non cochable, motif) ; toujours « à vérifier », jamais « lu », avec le rappel de l'exercice de 12 mois et de la dernière année du plan ; l'import n'écrit jamais la durée (le bouton existant reste le seul moyen).
- **Lecture alternative** : méthode des deux cumuls (526 − 520 = 5 400 − 3 960 = 1 440) : même dotation 1 440, même durée 50, même résultat **3 240** ; **écartée** (elle repose sur les mêmes conditions et ne les dispense pas).
- **Statut (2026-12-07, J37 2b)** : **ouvert** ; recoupement avec D46 : aucun écart de montant.
- **Test** : `ImportLiasseLmnpTests.La_dotation_d_une_annee_pleine_est_toujours_a_verifier_jamais_lue_avec_le_rappel_de_l_exercice_de_12_mois`, `La_dotation_n_est_pas_proposee_si_une_diminution_est_lue`, `La_dotation_n_est_pas_proposee_si_la_construction_n_est_pas_en_service_depuis_le_debut_de_l_exercice`, `L_import_n_ecrit_jamais_la_duree_et_utiliser_cette_duree_reste_le_seul_moyen_de_la_remplir`, `GoldenImportLiasseG4Tests`.

### V160 — Plusieurs composants sur la ligne Constructions : durée déduite non entière, message D46 existant ; cumul contrôlé sur le TOTAL du cadre II (J37, import de la liasse dans le module)
- **Décision d'origine** : D46 et D56 ; BOI-BIC-AMT-10-30-20-20130923 § 70 (composants).
- **Doute** : la ligne « Constructions » de la liasse cumule les composants (gros œuvre, toiture, agencements) amortis sur des durées différentes ; la durée déduite par « valeur brute / dotation » n'est alors pas entière.
- **Foyer fictif** : construction 100 000 (case 430), dotation 2 380 (case 522) ; durée exacte 42,02 ; saisie dans le module : construction 100 000, durée 42 (entier le plus proche).
- **Lecture retenue** : aucune règle nouvelle : la zone « Je n'ai pas la durée » affiche la durée exacte (42,02), propose l'entier le plus proche (42) et le message D46 (composants probables, écart lisible dans le contrôle du cumul) ; l'import n'écrit pas la durée ; le contrôle du cumul compare le total du logement (V162).
- **Lecture alternative** : refuser la dotation quand la durée n'est pas entière : aucune durée proposée, saisie à la main d'un plan par composants ; **non retenue** (le message D46 existe déjà et la durée reste un choix de l'utilisateur).
- **Statut (2026-12-07, J37 2b)** : **ouvert** ; résultat chiffré **à établir** par le verificateur-fiscal (il dépend de l'arrondi de la dotation par le moteur) ; aucun effet automatique.
- **Résultat chiffré (ajout du 2026-12-07, orchestrateur)** : lecture retenue, durée 42 retenue par l'utilisateur : dotation d'une année pleine du module 100 000 / 42 = 2 380,95 € (avant
  l'arrondi du résultat fiscal à l'euro), contre 2 380 € pour le comptable, soit 0,95 € de dotation en plus par an ; lecture alternative : aucune durée proposée par l'import, résultat
  identique si l'utilisateur saisit 42 à la main, inconnu sinon (dépend de la durée saisie).
- **Test** : couvert par les tests de D46 (`ModuleLmnpDureeDeduiteTests`) ; l'import n'ajoute aucun comportement propre.

### V161 — Colonne de réévaluation du cadre I de la 2033-C : la valeur brute 420 / 430 est la base, la colonne « valeur d'origine » n'est pas lue (J37, import de la liasse dans le module)
- **Décision d'origine** : D56 et complément de l'étape 2b ; formulaire 2033-SD 2026 (2033-C, cadre I : valeur brute en début d'exercice et colonne propre aux immobilisations réévaluées) ; BOI-BIC-AMT-20-10-20120912 § 190 (valeur d'origine brute).
- **Doute** : pour une immobilisation réévaluée, la valeur d'origine saisie dans le module est-elle la valeur brute au bilan ou la valeur avant réévaluation ?
- **Foyer fictif** : G4 avec un terrain réévalué : valeur brute 20 000 (case 420), valeur d'origine avant réévaluation 18 000 ; terrain non amorti : résultat **3 240** dans les deux lectures.
- **Lecture retenue** : la valeur brute en début d'exercice (420, 430) est la base ; la colonne de réévaluation n'est pas lue ; une valeur brute 20 000 est importée (modifiable à la relecture).
- **Lecture alternative** : lire la colonne « valeur d'origine » de réévaluation (18 000) : sans effet pour un terrain ; pour une construction réévaluée la base d'amortissement diffère (**non chiffré**, source à fournir).
- **Statut (2026-12-07, J37 2b)** : **ouvert** ; cas hors G4, peu probable en location meublée de particulier.
- **Test** : `ImportLiasseLmnpTests.La_liasse_seule_ecrit_terrain_construction_cumul_et_dotation_avec_la_marque` (420 et 430 lus en valeur brute).

### V162 — Cumul du comptable contrôlé sur le TOTAL du cadre II (570), non sur la ligne Constructions (520) (J37, import de la liasse dans le module)
- **Décision d'origine** : J23b (champ de contrôle « Cumul des amortissements du comptable au 31/12/N-1 », par bien, comparé à la somme des « Amort. début »), D56.
- **Doute** : le champ de contrôle compare tout le logement, alors qu'un document ne montrant que Terrains et Constructions n'a qu'une ligne d'amortissement ; quelle case de la liasse l'alimente ?
- **Foyer fictif** : G4 avec 520 = 3 560 et 540 (installations générales, aménagements divers) = 400 ; 570 = 3 960 ; le logement n'a qu'un terrain et une construction ; cumul calculé par le module 3 964,93 ; résultat **3 240**.
- **Lecture retenue** : 570 (total) alimente le champ ; si 540 ou 560 est lu non nul alors que le logement n'a qu'un terrain et une construction, le cumul est « à vérifier » avec un motif ; écart de contrôle 4,93 € sur le total. Échec fermé : si l'un des postes 510, 512, 540 ou 560 n'est pas lu, le cumul est aussi « à vérifier » (`Un_amortissement_d_une_autre_ligne_non_lu_met_le_cumul_a_verifier_echec_ferme`).
- **Lecture alternative** : ligne Constructions (520 = 3 560) : écart 404,93 € (important, note du module), résultat **3 240** (le cumul n'entre dans aucun calcul).
- **Statut (2026-12-07, J37 2b)** : **ouvert** ; aucun effet sur un montant d'impôt.
- **Test** : `ImportLiasseLmnpTests.Un_amortissement_d_autres_immobilisations_lu_met_le_cumul_a_verifier_si_le_logement_n_a_que_terrain_et_construction`, `Le_meme_amortissement_n_alerte_pas_quand_le_logement_a_aussi_des_agencements`, `Le_cumul_est_lu_sans_reserve_quand_le_logement_n_a_que_terrain_et_construction_et_qu_aucun_amortissement_de_terrain_n_est_lu`.

## Cas de D57 : lecture de l'avis de taxe foncière (J38, étape 1)

Foyer fictif commun (champs du module Taxe foncière, aucun simulateur officiel pour la taxe foncière : D47) : un seul bien, revenu net 1 250 ; commune 23,45 %, intercommunalité 11,10 %, GEMAPI 0,80 % ; cotisations imprimées 293, 139, 10 (total 442) ; frais de gestion imprimés 36 ; montant de votre impôt 478. Ces cas portent sur le **niveau de confiance** des valeurs lues, jamais sur un montant de taxe : l'import ne modifie pas le calcul du module.

### V163 — Contrôle « cotisation ≈ base × taux » : tolérance de 1 euro (J38, descripteur `avis-taxe-fonciere-2026`)
- **Décision d'origine** : D57 ; aucune source admise ne décrit l'arrondi de la cotisation imprimée ni la précision du taux affiché.
- **Doute** : la cotisation est-elle l'arrondi à l'euro de base × taux, et le taux imprimé (deux décimales) est-il exact ? Quel écart tolérer entre la cotisation lue et base × taux ?
- **Foyer fictif** : commune base 1 000, taux 20,00 : base × taux = 200 ; cotisation imprimée 201 (écart 1 €) ; autre cas : 202 (écart 2 €) ; avis simple : 1 250 × 23,45 % = 293,125 pour 293 imprimé.
- **Lecture retenue** : écart toléré 1 € (cotisation arrondie à l'euro, ± 0,5 €, et taux à deux décimales, ± 0,005 point, soit au plus 0,5 € jusqu'à une base de 10 000 €) ; écart de 1 € : contrôle réussi, valeurs « lu » ; écart de 2 € : échec, taux, base et cotisation de cette colonne passent « à vérifier » ; colonne servie dont une des trois valeurs manque : non évaluable, valeurs lues « à vérifier » ; colonne vide : aucun contrôle.
- **Lecture alternative** : égalité stricte à l'arrondi à l'euro près (écart d'au plus 0,5 €) : le cas 201 passe « à vérifier ».
- **Statut (2026-12-08, J38 1)** : **ouvert** ; aucun effet sur un montant de taxe.
- **Test** : `LectureAvisTaxeFonciereTests.Base_fois_taux_retrouve_la_cotisation_a_un_euro_pres_et_l_ecart_d_un_euro_est_tolere`, `Un_ecart_de_plus_d_un_euro_met_a_verifier_le_taux_la_base_et_la_cotisation_de_cette_colonne_seulement`, `Une_colonne_servie_sans_base_rend_son_controle_non_evaluable_et_met_ses_valeurs_a_verifier`.

### V164 — Somme des cotisations des six colonnes égale au « Total des cotisations », colonnes vides pour zéro (J38, descripteur `avis-taxe-fonciere-2026`)
- **Décision d'origine** : D57 ; aucune source admise ne dit si le total imprimé est la somme des cotisations imprimées (arrondies) ou l'arrondi de la somme exacte.
- **Doute** : le total est-il exactement la somme des cotisations affichées par colonne ? Une colonne vide est-elle une cotisation nulle ?
- **Foyer fictif** : avis simple, cotisations 293 + 139 + 10 = 442, total imprimé 442 ; cas d'échec : total imprimé 450.
- **Lecture retenue** : égalité stricte, une colonne laissée vide compte pour 0 ; total différent : les cotisations lues et le total passent « à vérifier » (taux et bases inchangés) ; total non lu : contrôle non évaluable, cotisations « à vérifier ».
- **Lecture alternative** : tolérance d'arrondi d'un euro par colonne (⌊(n + 1) / 2⌋ comme V154) : un total imprimé 443 passerait.
- **Statut (2026-12-08, J38 1)** : **ouvert** ; aucun effet sur un montant de taxe.
- **Test** : `AvisTaxeFonciereLectureTests.La_somme_des_cotisations_est_egale_au_total_les_colonnes_vides_comptent_pour_zero`, `Un_total_different_de_la_somme_met_les_cotisations_et_le_total_a_verifier_et_rien_d_autre`, `Un_total_non_lu_rend_le_controle_non_evaluable_et_met_les_cotisations_lues_a_verifier`, `LectureAvisTaxeFonciereTests.Un_avis_incoherent_dont_le_total_n_est_pas_la_somme_met_a_verifier_les_cotisations_et_le_total`.

### V165 — Colonne « Taxes spéciales » toujours « à vérifier » (J38, descripteur `avis-taxe-fonciere-2026`)
- **Décision d'origine** : D57 ; le module distingue les taxes spéciales d'équipement (TSE), la colonne de l'avis peut cumuler plusieurs TSE à frais de gestion différents ou la taxe additionnelle d'Île-de-France : non établi.
- **Doute** : la colonne « Taxes spéciales » est-elle une seule TSE, au sens du module ?
- **Foyer fictif** : avis simple plus une colonne « Taxes spéciales » : taux 0,60, base 1 250, cotisation 8 (total 450).
- **Lecture retenue** : taux, base et cotisation de la colonne passent « à vérifier » avec un motif (cumul possible, taxe additionnelle d'Île-de-France) ; les autres colonnes restent « lu » ; une colonne vide reste « non trouvé » sans erreur.
- **Lecture alternative** : lecture comme une TSE unique : valeurs « lu » si les contrôles réussissent.
- **Statut (2026-12-08, J38 1)** : **ouvert** ; aucun effet sur un montant de taxe (rien n'est écrit sans relecture à l'étape 2).
- **Test** : `LectureAvisTaxeFonciereTests.La_colonne_taxes_speciales_est_toujours_a_verifier_avec_son_motif_et_les_autres_colonnes_restent_lues`, `Une_colonne_taxes_speciales_vide_reste_non_trouvee_et_non_a_verifier`.

### V166 — « Montant de votre impôt » toujours « à vérifier » ; une ligne de dégrèvement servie met aussi le montant à payer « à vérifier » (J38, descripteur `avis-taxe-fonciere-2026`)
- **Décision d'origine** : D57 ; aucune source admise ne dit si le « Montant de votre impôt » est avant ou après les dégrèvements (ECF, jeunes agriculteurs État et collectivité), ni quel est son lien avec le « Montant à payer » de la page 1.
- **Doute** : la nature du montant lu (total avant dégrèvement ou impôt dû) et la manière dont les dégrèvements s'y rapportent.
- **Foyer fictif** : avis simple, montant de votre impôt 478 (frais 36 compris), montant à payer 478,00 ; cas : ligne « Dégrèvement ECF » portant 120.
- **Lecture retenue** : « Montant de votre impôt » toujours « à vérifier » ; si l'une des trois lignes de dégrèvement porte un montant non nul, ou n'est pas lisible, le montant de l'impôt et le montant à payer sont « à vérifier » avec un rappel ; une ligne vide ou à zéro n'est pas un dégrèvement ; aucun refus.
- **Lecture alternative** : montant de votre impôt « lu » (total des cotisations et des frais) tant qu'aucun dégrèvement n'est servi.
- **Statut (2026-12-08, J38 1)** : **ouvert** ; le rapprochement avec le recalcul du module est l'étape 2.
- **Test** : `LectureAvisTaxeFonciereTests.Le_montant_de_votre_impot_est_toujours_a_verifier_et_le_montant_a_payer_est_lu_sans_degrevement`, `Une_ligne_de_degrevement_servie_met_le_montant_de_l_impot_et_le_montant_a_payer_a_verifier_avec_un_rappel`, `Une_ligne_de_degrevement_illisible_met_le_montant_a_payer_a_verifier`, `Une_ligne_de_degrevement_a_zero_n_est_pas_un_degrevement`.

### V167 — Un seul bien par import ; le total des frais de gestion n'est pas réparti (J38, descripteur `avis-taxe-fonciere-2026`)
- **Décision d'origine** : D57 ; le module raisonne par avis d'un bien et possède quatre frais par catégorie, l'avis un seul total.
- **Doute** : peut-on répartir les bases et cotisations d'un avis à plusieurs biens, ou le total des frais entre les quatre catégories ?
- **Foyer fictif** : l'avis simple avec un second bloc « Adresse / Base / Cotisation » servi (base 800, cotisations 188, 89, 6).
- **Lecture retenue** : plus d'un bloc servi : import refusé, renvoi à la saisie manuelle, rien n'est lu ni réparti ; un second bloc sans aucune valeur est ignoré ; le total des frais est un poste de contrôle seul et les quatre champs de frais restent à la saisie.
- **Lecture alternative** : addition des biens en une seule ligne par collectivité (bases et cotisations sommées).
- **Statut (2026-12-08, J38 1)** : **ouvert** ; aucun effet sur un montant de taxe.
- **Test** : `AvisTaxeFonciereLectureTests.Deux_blocs_adresse_portant_des_valeurs_font_refuser_l_avis_sans_rien_lire`, `Un_second_bloc_adresse_sans_aucune_valeur_n_empeche_pas_la_lecture_du_premier`, `LectureAvisTaxeFonciereTests.Un_avis_de_plusieurs_biens_est_refuse_avec_un_renvoi_a_la_saisie_manuelle_et_sans_valeur`, `Le_total_des_cotisations_et_les_frais_sont_des_valeurs_de_controle_seul_jamais_applicables`.

### V168 — Libellés de l'avis relevés hors dépôt et attribution des nombres aux colonnes par leur position (J38, descripteur `avis-taxe-fonciere-2026`)
- **Décision d'origine** : D57 ; aucune notice officielle lisible (D53 : aucune source admise ne décrit la mise en page de l'avis) ; intitulés relevés par le propriétaire d'un avis réel, hors dépôt, le 2026-12-08.
- **Doute** : les intitulés (en-têtes de colonne, « Taux 2026 », « Base », « Cotisation », lignes du pied de page) et leur disposition sont-ils ceux de tous les avis ? Les en-têtes sont-ils coupés sur deux lignes ? Une colonne vide laisse-t-elle un blanc ?
- **Foyer fictif** : commune, ordures ménagères et GEMAPI servies, intercommunalité vide (trois nombres sur la ligne au lieu de six).
- **Lecture retenue** : chaque nombre est attribué à la colonne dont la zone (frontières à mi-chemin des centres des en-têtes) contient son centre ; à moins de 3 points d'une frontière : ambigu pour les deux colonnes ; un en-tête introuvable ou présent deux fois rend tout le tableau « non trouvé » ; la ligne « Base » ou « Cotisation » doit porter ce libellé **entier** (« Cotisation 2026 » n'est jamais lue pour « Cotisation ») ; la partie « Propriétés non bâties », le paragraphe de la page 1 et les montants de compensation à gauche du pied de page ne sont jamais lus.
- **Lecture alternative** : attribution des nombres par leur rang (le deuxième nombre à la deuxième colonne) : l'ordures ménagères serait lue dans l'intercommunalité.
- **Statut (2026-12-08, J38 1)** : **ouvert** ; à confirmer sur un avis réel de Broly (relevé de formes sans aucun montant : en-têtes sur une ou deux lignes, position du libellé « Base », ligne « Montant à payer »).
- **Test** : `AvisTaxeFonciereLectureTests.Une_colonne_vide_au_milieu_n_est_pas_comblee_par_la_suivante_car_les_nombres_sont_attribues_par_leur_position`, `Un_nombre_entre_deux_colonnes_est_ambigu_pour_les_deux_et_aucun_n_est_retenu`, `Seule_la_ligne_dont_le_libelle_est_exactement_Cotisation_est_lue_jamais_Cotisation_2026`, `La_partie_non_batie_est_ignoree_et_ses_valeurs_pieges_ne_sont_jamais_lues`, `Un_en_tete_introuvable_rend_tout_le_tableau_illisible_rien_n_est_devine`.

## Cas de D57, suite : import de l'avis dans le module Taxe foncière (J38, étape 2)

### V169 — « Montant de votre impôt » comparé au total du module avec la situation saisie ; « Montant à payer » comparé au montant à payer du module (J38 2)
- **Décision d'origine** : D57 (le comparatif avec le recalcul du module est l'étape 2) ; aucune source admise ne dit si le « Montant de votre impôt » est avant ou après les dégrèvements et exonérations personnels (V166).
- **Doute** : le total du module (après les dispositifs de la zone « Ma situation » saisie) est-il celui que l'avis imprime ?
- **Foyer fictif** : avis du golden `golden-import-avis-taxe-fonciere-2026.json` (revenu net 3 500, total 1 584, montant à payer 1 584,00), situation vide ; cas : montant de votre impôt imprimé 1 600.
- **Lecture retenue** : copie du module avec la saisie courante (situation comprise) et les valeurs lues ; comparaison du total et du montant à payer du module aux montants lus, égalité stricte ; écart : contrôle « en écart de n € », lignes « montant de votre impôt » et « montant à payer » « à vérifier » (motif « montant différent du recalcul du module »), écart jamais enregistré ; montant non lu : « non vérifiable, 1 ligne non lue ».
- **Lecture alternative** : comparer au total avant dispositifs personnels (`TotalAvantDispositifs`) : un avis d'un foyer à situation saisie aurait un écart de la valeur des dispositifs.
- **Statut (2026-12-08, J38 2)** : **ouvert** ; aucun effet sur un montant de taxe (rien n'est corrigé ni enregistré).
- **Test** : `ImportAvisTaxeFonciereTests.Un_ecart_est_affiche_met_le_total_et_le_montant_a_payer_a_verifier_et_n_est_jamais_enregistre`, `Avec_le_revenu_net_saisi_le_recalcul_est_evalue_et_confirme_le_total_le_montant_a_payer_et_les_frais`.

### V170 — Écart d'un euro : lecture alternative des frais (V132) affichée, sans trancher (J38 2)
- **Décision d'origine** : D52 et V132 (niveau d'arrondi des frais non sourcé) ; consigne J38 : afficher la lecture alternative si le module la donne.
- **Doute** : un total imprimé inférieur d'un euro au recalcul provient-il de l'autre niveau d'arrondi des frais ?
- **Foyer fictif** : avis du golden (total recalculé 1 584) avec montant de votre impôt imprimé 1 583 et montant à payer 1 583,00 (total de la lecture alternative : 1 583).
- **Lecture retenue** : le contrôle est « en écart de 1 € » (lecture principale de V132, tolérance 0) et son détail reprend la phrase du module : « selon l'autre lecture, le total serait de 1 583 €, à titre d'information » ; aucune des deux lectures n'est choisie, aucun montant n'est modifié.
- **Lecture alternative** : tolérer 1 € sur le total (écart « réussi ») dès que l'autre lecture le retrouve.
- **Statut (2026-12-08, J38 2)** : **ouvert** ; en attente du simulateur officiel (V132).
- **Test** : `ImportAvisTaxeFonciereTests.L_ecart_d_un_euro_affiche_la_lecture_alternative_de_V132_a_titre_d_information_sans_trancher`.

### V171 — Total des frais de gestion lu comparé au total des frais recalculé, en contrôle seul (J38 2)
- **Décision d'origine** : D57 (le total des frais n'est pas réparti entre les quatre catégories du module).
- **Doute** : le « Frais de gestion de la fiscalité directe locale » imprimé est-il la somme des quatre catégories du module, ou comprend-il aussi des frais d'une colonne non importée (taxe additionnelle d'Île-de-France) ?
- **Foyer fictif** : avis du golden (frais 59 imprimés, recalculés 38 + 4 + 1 + 16 = 59) ; cas : frais imprimés 40 (écart de 19 €).
- **Lecture retenue** : contrôle informatif seul : « Informatif : Total des frais de gestion comparé au recalcul du module : en écart de 19 € » ; aucune ligne n'est rétrogradée ; les quatre champs de frais ne sont jamais écrits.
- **Lecture alternative** : écrire le total des frais dans la catégorie unique d'un avis à une seule catégorie.
- **Statut (2026-12-08, J38 2)** : **ouvert** ; aucun effet sur un montant de taxe.
- **Test** : `ImportAvisTaxeFonciereTests.Le_total_des_frais_lu_est_compare_en_controle_seul_un_ecart_n_abaisse_aucune_ligne`.

### V172 — Revenu net non importé : recalcul « non évaluable » tant qu'il est absent (J38 2)
- **Décision d'origine** : D57 (le revenu net de l'art. 1388 n'est jamais importé : la base affichée par colonne peut en différer) ; le moteur l'exige (validation « base ≤ revenu net », base de la TEOM).
- **Doute** : sans TEOM, le revenu net ne sert que de borne aux bases : le recalcul des cotisations pourrait se faire sans lui.
- **Foyer fictif** : avis du golden, module sans revenu net, puis avec revenu net 3 500.
- **Lecture retenue** : revenu net absent : les trois contrôles de recalcul sont « non évaluables, saisissez le revenu net », aucune valeur n'est déduite (ni la plus grande base, ni la base de la TEOM), aucune ligne n'est rétrogradée ; revenu net saisi (avant l'ouverture de la relecture) : évalués.
- **Lecture alternative** : recalculer sans revenu net quand l'avis n'a pas de TEOM, en posant le revenu net égal à la plus grande base lue (le résultat ne dépend alors pas de lui).
- **Statut (2026-12-08, J38 2)** : **ouvert** ; aucun effet sur un montant de taxe.
- **Test** : `ImportAvisTaxeFonciereTests.Sans_revenu_net_le_recalcul_est_non_evaluable_avec_la_consigne_de_le_saisir_et_aucune_valeur_n_est_devinee`, `Quand_le_module_refuse_le_recalcul_le_controle_est_non_evaluable_avec_le_message_du_module`.
- **Ajout daté (2026-12-10, J54 étape 3, voir V253)** : statut **ouvert, amendé par V253** : le revenu net est désormais proposé d'après les bases quand elles sont toutes égales ; la lecture retenue ci-dessus ne vaut plus que lorsqu'il n'est ni saisi ni proposé. Tests renommés : `Sans_revenu_net_le_recalcul_…` devient `Sans_revenu_net_saisi_ni_propose_le_recalcul_est_non_evaluable_avec_la_consigne_de_le_saisir_et_aucune_valeur_n_est_devinee` ; `Quand_le_module_refuse_le_recalcul_…` utilise un avis à bases inégales.

### V173 — Le comparatif porte sur les valeurs lues à l'ouverture de la relecture et sur le foyer ouvert pour le reste (J38 2)
- **Décision d'origine** : D53 (l'import complète le foyer ouvert) ; D57.
- **Doute** : le comparatif doit-il suivre les modifications faites dans la fenêtre (valeur corrigée, ligne décochée) et ignorer les champs déjà saisis ?
- **Foyer fictif** : foyer avec une base de commune saisie 1 000, avis du golden (base 3 500 pour la commune).
- **Lecture retenue** : copie du module = saisie courante, puis écriture de toutes les valeurs lues non vides (niveau « lu » ou « à vérifier ») ; une valeur absente de l'avis (colonne vide) laisse le champ du foyer tel quel dans la copie ; le comparatif est calculé une fois, à l'ouverture, et n'est pas recalculé quand l'utilisateur modifie une valeur ou décoche une ligne.
- **Lecture alternative** : recalcul à chaque modification de la fenêtre, sur les seules lignes cochées.
- **Statut (2026-12-08, J38 2)** : **ouvert** ; aucun effet sur un montant de taxe.
- **Test** : `ImportAvisTaxeFonciereTests.Le_recalcul_se_fait_sur_une_copie_le_module_et_son_resultat_ne_changent_pas_pendant_la_relecture`, `ModuleTaxeFonciereImportTests.La_copie_de_travail_reproduit_la_saisie_sans_les_marques_et_n_a_aucun_lien_avec_le_module`.

### V174 — Valeur déjà présente : comparaison numérique, ni confirmée ni réécrite (J38 2)
- **Décision d'origine** : D53, arbitrage 8 (confirmation de chaque remplacement) ; une valeur identique n'est ni confirmée ni écrite.
- **Doute** : « 0,8 » (saisi) et « 0,80 » (lu) sont-ils la même valeur ?
- **Foyer fictif** : taux GEMAPI saisi « 0,8 », base de commune saisie « 1 250 », avis simple (GEMAPI 0,80 ; commune base 1 250).
- **Lecture retenue** : même nombre (virgule ou point décimal, espaces ignorés) : aucune demande, aucune écriture, aucune marque ; le texte du foyer reste tel que saisi ; nombre différent : confirmation « Remplacer <ancienne> par <nouvelle> pour <champ> ? ».
- **Lecture alternative** : comparer les textes : « 0,8 » remplacé par « 0,80 » après confirmation.
- **Statut (2026-12-08, J38 2)** : **ouvert** ; aucun effet sur un montant de taxe.
- **Test** : `ImportAvisTaxeFonciereTests.Une_valeur_deja_presente_est_ni_confirmee_ni_marquee_meme_ecrite_autrement_0_8_et_0_80`.


### V175 — Contrôle « cotisation ≈ base × taux » : tolérance proportionnelle à la base, déduite de la précision du taux imprimé (J38b ; amende V163)
- **Décision d'origine** : D57, ajouts du 2026-12-08 (J38b) ; aucune source admise ne décrit l'arrondi de la cotisation imprimée ni la précision du taux affiché.
- **Doute** : la tolérance fixe de 1 € de V163 est trop étroite pour une grosse base (le taux imprimé est arrondi) et trop large pour une petite. La cotisation est-elle bien l'arrondi à l'euro de base × taux exact ?
- **Foyer fictif** : commune, taux imprimé « 23,45 », base 100 000, cotisation 23 455 (taux exact 23,4549) ; autre cas : cotisation 23 520 ; base 1 000, taux « 20,00 », cotisation 201 ; base 10 000, taux « 20,00 » et « 20,0 », cotisation 2 004.
- **Lecture retenue** : tolérance = 0,5 + base × 0,5 × 10^(−d) / 100 (d = décimales du texte lu du taux), borne incluse. 23 455 : écart 5 € ≤ 50,50 € : réussi ; 23 520 : écart 70 € > 50,50 € : échec ; base 1 000 à 2 décimales : borne 0,55 € : 200 réussi, 201 (écart 1 €) **échec** (verdict changé par rapport à V163 : « 201 toléré »), 202 échec ; base 10 000 : 2 001 (écart 1,00 = borne) réussi, 2 002 échec ; 2 004 réussi avec « 20,0 » (borne 5,50 €), échec avec « 20,00 » (borne 1,00 €).
- **Lecture alternative** : tolérance fixe de 1 € (V163) : 201 sur 1 000 toléré, 23 455 sur 100 000 signalé à tort ; ou égalité stricte à l'arrondi à l'euro (écart d'au plus 0,5 €) : 23 455 signalé.
- **Statut (2026-12-08, J38b 3)** : **ouvert** ; aucun effet sur un montant de taxe (contrôle affiché seulement).
- **Test** : `ToleranceEtMotifsAvisTaxeFonciereTests` (`Une_grosse_base_coherente_n_est_pas_signalee_a_tort_l_ecart_vient_de_l_arrondi_du_taux_affiche`, `Un_vrai_ecart_reste_signale_aussi_sur_une_grosse_base`, `Un_ecart_egal_a_la_tolerance_reussit_et_un_ecart_superieur_echoue`, `La_precision_est_celle_du_texte_lu_du_taux_20_0_tolere_plus_que_20_00`, `Sur_une_base_de_1000_a_deux_decimales_la_borne_est_de_0_55_euro_V163_amende`, `L_avis_simple_a_1250_et_23_45_reste_coherent_sur_toutes_ses_colonnes`).
- **Hypothèse ajoutée (2026-12-08, J39 étape 0)** : le taux imprimé est un **arrondi** du taux exact, et non une **troncature**. Si c'était une troncature à d décimales, l'écart entre taux exact et taux imprimé irait jusqu'à 10^(−d) (et non 0,5 × 10^(−d)) et la borne deviendrait 0,5 + base × 10^(−d) / 100 (base 100 000, taux « 23,45 » : 10,50 € au lieu de 5,50 €). Cette lecture alternative n'est **pas retenue** : aucune source admise ne décrit la façon dont le taux est affiché (ni arrondi ni troncature), et l'arrondi est la lecture la plus stricte, donc la plus prudente pour un contrôle de cohérence (elle signale davantage qu'elle ne tait). Reste à confirmer sur un avis réel (recette de Broly) ; aucun effet sur un montant de taxe.
- **Correction (2026-12-08, J39 étape 0)** : la borne de la lecture retenue pour base 100 000 à deux décimales vaut 0,5 + 100 000 × 0,5 × 0,01 / 100 = **5,50 €** (et non 50,50 € comme écrit plus haut, erreur d'un facteur 10). Verdicts inchangés : 23 455 (écart 5 € ≤ 5,50 €) réussi ; 23 520 (écart 70 € > 5,50 €) échec. Les tests assertaient déjà ces verdicts.

## Cas de D58 : lecture de l'avis d'impôt sur le revenu (J39, étape 1, passe A)

Aucune source admise ne décrit la mise en page de l'avis d'impôt sur le revenu : les libellés et positions viennent de l'empreinte anonymisée d'un avis des revenus 2025, relevée le 2026-12-08 (hors dépôt, mots masqués non reproduits). Ces cas portent sur le **niveau de confiance** et la **case visée** des valeurs lues, jamais sur un montant d'impôt : la passe A ne branche aucun module. Les foyers fictifs ci-dessous sont saisissables en cases de la déclaration ; les montants sont inventés.

### V176 — Plafond « pour les cotisations versées en 2025 » de l'avis des revenus 2024 = plafond de déduction 6PS / 6PT (J39 1A)
- **Décision d'origine** : D58 (règle du verificateur-fiscal du 2026-12-08 : l'avis des revenus 2024 porte le plafond des cotisations versées en 2025, report applicable à la déclaration des revenus 2025).
- **Doute** : la ligne « = Plafond pour les cotisations … en 2025 » de l'avis est-elle bien le montant que la déclaration des revenus 2025 attend en 6PS (déclarant 1) et 6PT (déclarant 2) ? Ou est-ce « Plafond total de 2025 » (avant déduction des plafonds non utilisés) ?
- **Foyer fictif** : déclarant 1 : 1AJ 50 000, 6NS 2 000 ; déclarant 2 : 1BJ 30 000 ; plafonds imprimés sur l'avis des revenus 2024 : colonne 1 « Plafond total » 12 000, « = Plafond pour les cotisations … en 2025 » 10 000 ; colonne 2 : 11 000 et 7 000.
- **Lecture retenue** : la ligne « = Plafond pour les cotisations … en 2025 » est 6PS (colonne 1) et 6PT (colonne 2), toujours « à vérifier » ; le « Plafond total » est montré en contrôle seul. Pour l'avis des revenus 2025, les mêmes lignes concernent la déclaration des revenus 2026 : montrées, jamais applicables.
- **Lecture alternative** : 6PS / 6PT = « Plafond total de 2025 » (12 000 / 11 000), ou le plafond est celui de la déclaration préremplie 2042 K et non celui de l'avis.
- **Statut (2026-12-08, J39 1A)** : **ouvert** ; aucun effet sur un montant d'impôt (aucun module branché).
- **Test** : `LectureAvisImpotRevenuTests.Le_plafond_des_cotisations_versees_en_2025_d_un_avis_2024_vise_6PS_et_6PT_toujours_a_verifier`, `Les_plafonds_d_un_avis_2025_sont_lus_par_declarant_sans_jamais_etre_applicables`.

### V177 — Déficits « de l'année Y » → case 5G(A + Y − 2015) et en-tête « en AAAA à … en AAAA » (J39 1A)
- **Décision d'origine** : D58 ; `Catalogue` : 5GA = année d'origine 2015 … 5GJ = 2024 pour les revenus 2025 (D42 R5).
- **Doute** : sur l'avis des revenus 2024, la ligne « déficits … de l'année Y » est-elle bien le report de l'année d'origine Y, à porter en 5G(A + Y − 2015) de la déclaration des revenus 2025 ? La première année de l'en-tête « en AAAA à … en AAAA » est-elle l'année des revenus de la déclaration visée (année de l'avis + 1), la seconde l'année de dépôt ?
- **Foyer fictif** : 5NA 12 000 ; 5GA 100 (année d'origine 2015), 5GD 400 (2018), 5GJ 1 000 (2024) ; avis des revenus 2024 : lignes « de l'année 2015 » 100, « de l'année 2018 » 400, « de l'année 2024 » 1 000, en-tête « en 2025 à … en 2026 ».
- **Lecture retenue** : année d'origine 2015 à 2024 → 5GA à 5GJ, toujours « à vérifier » ; année antérieure à 2015 : ignorée (délai de dix ans expiré) ; postérieure à 2024 : ignorée (hors millésime) ; une année en double : les deux lignes « ambigu » ; en-tête dont la première année n'est pas l'année de l'avis + 1, absent ou en double : tous les déficits « à vérifier » avec motif ; aucun déficit n'est réparti ni deviné.
- **Lecture alternative** : les lignes sont rangées par ancienneté depuis la plus récente (5GJ = année la plus ancienne), ou le report est l'année de dépôt et non l'année d'origine.
- **Statut (2026-12-08, J39 1A)** : **ouvert** ; aucun effet sur un montant d'impôt.
- **Test** : `LectureAvisImpotRevenuTests.Les_deficits_d_un_avis_2024_de_2015_a_2024_visent_les_cases_5GA_a_5GJ_toujours_a_verifier`, `Une_annee_d_origine_anterieure_a_2015_est_ignoree_pour_delai_de_dix_ans_expire`, `Une_annee_d_origine_posterieure_a_2024_est_ignoree_comme_hors_millesime`, `ReglesAvisImpotRevenuTests.Un_en_tete_dont_la_premiere_annee_n_est_pas_l_annee_de_l_avis_plus_un_met_tous_les_deficits_a_verifier`, `Une_annee_d_origine_en_double_rend_les_deux_lignes_ambigues_sans_valeur`.

### V178 — Mise en page de l'avis des revenus 2024 supposée identique à celle des revenus 2025 (J39 1A)
- **Décision d'origine** : D58 ; l'empreinte ne porte que sur un avis des revenus 2025.
- **Doute** : les libellés, positions, blocs et colonnes de l'avis des revenus 2024 sont-ils ceux de l'avis des revenus 2025 ?
- **Foyer fictif** : celui de V177 et V176 (avis des revenus 2024 : titre « Impôt sur les revenus de 2024 »).
- **Lecture retenue** : même descripteur, millésime décalé d'un an en mémoire ; toute valeur applicable est « à vérifier » (motif « mise en page constatée sur un avis des revenus 2025 seulement ») ; le revenu fiscal de référence, l'impôt et les taux de cet avis ne sont pas ceux des revenus 2025 (non applicables).
- **Lecture alternative** : un descripteur propre à l'avis des revenus 2024, établi sur une empreinte de cet avis.
- **Statut (2026-12-08, J39 1A)** : **ouvert** ; à lever sur une empreinte d'un avis des revenus 2024.
- **Test** : `LectureAvisImpotRevenuTests.Un_avis_2024_est_reconnu_comme_celui_des_revenus_precedents`, `Le_revenu_fiscal_de_reference_et_les_taux_d_un_avis_2024_ne_sont_pas_applicables`, `RefusEtAiguillageAvisImpotRevenuTests.L_import_de_document_lit_un_avis_2025_et_un_avis_2024_par_l_aiguillage`.

### V179 — Ordre des deux taux imprimés : moyen puis marginal (J39 1A)
- **Décision d'origine** : D58 ; la FAQ de impots.gouv.fr « À quoi correspondent le taux moyen et le taux marginal d'imposition affichés sur l'avis d'impôt sur le revenu ? » (https://www.impots.gouv.fr/particulier/questions/quoi-correspondent-le-taux-moyen-et-le-taux-marginal-dimposition-affiches-sur, consultée le 2026-12-08) contredit l'explication imprimée sur l'avis ; le mot qui distingue les deux lignes est masqué dans l'empreinte.
- **Doute** : la première ligne « Taux … d'imposition » de la section « AUTRES » est-elle le taux moyen et la seconde le taux marginal ?
- **Foyer fictif** : 1AJ 40 000, 1BJ 25 000 (couple, 2 parts) ; taux imprimés « 12,5% » puis « 30% » (inventés).
- **Lecture retenue** : première ligne = taux moyen (imprimé), seconde = taux marginal (imprimé), lus en contrôle seul, toujours « à vérifier » ; jamais comparés entre eux ni au recalcul, jamais saisis ; un nombre de lignes de taux différent de deux : les deux « ambigu » ; le taux de prélèvement à la source n'est pas imprimé sur l'avis : aucun poste.
- **Lecture alternative** : ordre inverse (marginal puis moyen), ou la définition de l'avis diffère de celle de la FAQ.
- **Statut (2026-12-08, J39 1A)** : **ouvert** ; à lever sur le simulateur officiel (taux affichés pour le foyer fictif).
- **Test** : `LectureAvisImpotRevenuTests.Les_deux_taux_imprimes_sont_lus_dans_l_ordre_en_controle_seul_toujours_a_verifier`, `ReglesAvisImpotRevenuTests.Une_troisieme_ligne_de_taux_rend_les_deux_valeurs_ambigues_car_l_ordre_n_est_plus_etabli`, `Les_taux_ne_sont_jamais_compares_aucun_controle_ne_les_porte`.

### V180 — Renvoi surélevé (petit entier à 3 points au-dessus de la ligne de base d'un libellé) jamais lu comme un montant (J39 1A)
- **Décision d'origine** : D58 ; l'empreinte montre des renvois surélevés de 3 points (page 2 : « 1 » au-dessus d'« Impôt sur les revenus soumis au barème » ; page 3 : « N » au-dessus de « Revenu fiscal de référence »).
- **Doute** : le regroupement en lignes du moteur (tolérance de 2 points) suffit-il à écarter un renvoi à 3 points ? Une règle générale (« entier d'au plus deux chiffres dont la ligne de base est 2 à 4 points au-dessus de celle du libellé n'est jamais un montant ») est-elle nécessaire ?
- **Foyer fictif** : 1AJ 40 000 ; avis des revenus 2025, revenu fiscal de référence 45 678 avec un renvoi « 1 » à 3 points au-dessus de sa ligne.
- **Lecture retenue** : aucune règle ajoutée : à 3 points, le renvoi forme sa propre ligne (tolérance de 2 points) et n'est pas sur la ligne du libellé ; test de garde (rouge par mutation de la tolérance à 4 points). Un renvoi à 2 points ou moins serait sur la même ligne : le revenu fiscal de référence serait alors « ambigu » (jamais deviné).
- **Lecture alternative** : règle générale du verificateur-fiscal (entier d'au plus deux chiffres, 2 à 4 points au-dessus) ; non ajoutée, car sans objet à 3 points.
- **Statut (2026-12-08, J39 1A)** : **ouvert** ; à lever sur un avis réel (hauteur réelle des renvois).
- **Test** : `LectureAvisImpotRevenuTests.Le_renvoi_surelevee_de_trois_points_au_dessus_de_la_ligne_du_revenu_fiscal_de_reference_n_est_pas_un_montant`.

### V181 — Foyer d'un seul déclarant : en-tête de la seconde colonne du plafond (J39 1A)
- **Décision d'origine** : D58 (colonne 2 vide : « non trouvé », sans erreur).
- **Doute** : sur l'avis d'un célibataire, l'en-tête de la seconde colonne du bloc plafond est-il imprimé (cases vides) ou absent ?
- **Foyer fictif** : célibataire, 1AJ 50 000, 6NS 2 000 ; bloc plafond à une seule colonne.
- **Lecture retenue** : en-tête présent et cases vides : seconde valeur « non trouvé » (vide) ; en-tête absent : tableau de repli à une colonne, première colonne lue, seconde « non trouvé » ; tout autre défaut d'en-tête (ambigu, première colonne absente) : plafond non lu, rien n'est deviné.
- **Lecture alternative** : un seul tableau à deux colonnes, bloc plafond non lu dès qu'un en-tête manque.
- **Statut (2026-12-08, J39 1A)** : **ouvert** ; à lever sur l'avis d'un célibataire.
- **Test** : `ReglesAvisImpotRevenuTests.Un_foyer_d_un_declarant_sans_en_tete_de_seconde_colonne_lit_la_premiere_et_laisse_la_seconde_non_trouvee`, `Une_seconde_colonne_vide_donne_non_trouve_sans_erreur_et_sans_controle`, `LectureLibreSectionTests.Le_tableau_a_une_seule_colonne_lit_un_foyer_d_un_declarant`.

### V182 — Contrôle arithmétique du plafond par colonne : trois plafonds non utilisés + plafond sur les revenus = plafond pour les cotisations (J39 1A)
- **Décision d'origine** : D58.
- **Doute** : la ligne « = Plafond pour les cotisations … » est-elle exactement la somme des trois lignes « Plafond non … pour les revenus de … » et de la ligne « Plafond … sur les revenus de … » (les montants imprimés étant entiers) ? « Plafond total de AAAA » entre-t-il dans la somme ?
- **Foyer fictif** : 6PS : 1 000 + 2 000 + 3 000 + 4 000 = 10 000 imprimé ; cas d'échec : 10 001 ; cas de terme manquant : une des trois lignes non utilisées sans montant.
- **Lecture retenue** : égalité stricte par colonne ; « Plafond total de AAAA » hors du contrôle (montré en contrôle seul) ; écart ou terme manquant : la ligne « = » passe « à vérifier » (l'autre colonne n'est pas touchée) ; colonne sans aucun montant : aucun contrôle.
- **Lecture alternative** : tolérance d'arrondi d'un euro par terme (comme V154), ou « Plafond total » = somme des quatre lignes.
- **Statut (2026-12-08, J39 1A)** : **ouvert** ; aucun effet sur un montant d'impôt.
- **Test** : `ReglesAvisImpotRevenuTests.Une_somme_qui_ne_retrouve_pas_le_plafond_met_la_ligne_a_verifier_avec_la_somme_lue_dans_le_motif`, `Un_terme_manquant_met_la_ligne_a_verifier_et_le_controle_non_evaluable`, `Le_plafond_total_est_montre_en_controle_seul_et_n_entre_pas_dans_la_somme`.

#### Compléments datés du 2026-12-08 (J39 1A, retour du reviewer)
- **V176** : sur un avis des revenus 2024, si l'année « Plafond pour les cotisations … en AAAA » lue n'est pas 2025 (ou est introuvable), le plafond ne vise ni 6PS ni 6PT (contrôle seul, motif « non applicable ») ; l'échec du contrôle de somme reste « à vérifier » applicable. Un montant isolé sur la ligne « = » sans autre montant de la colonne n'est jamais retenu (chiffre parasite). Tests : `ReglesAvisImpotRevenuTests.Sur_un_avis_2024_une_annee_de_cotisations_*`, `Un_chiffre_isole_sur_la_ligne_du_plafond_*`.
- **V177** : sur un avis des revenus 2024, un en-tête « en AAAA à … en AAAA » dont la première année n'est pas 2025 (différente, absente ou en double) : aucune case 5G visée (contrôle seul). Motif des années antérieures à 2015 : « année antérieure à 2015 : hors des cases 5GA à 5GJ ». Tests : `Sur_un_avis_2024_un_en_tete_*`.
- **V181** : repli à une colonne refusé si des montants figurent à droite de la colonne 1 (« seconde colonne non repérée alors que des montants y figurent » : les deux plafonds « non trouvé »). Un « 2 » parasite dans la zone des en-têtes ne propose aucune valeur en 6PT (constaté). Tests : `Des_montants_en_seconde_colonne_sans_en_tete_reperable_*`, `Un_deux_parasite_*`.

#### Cas de D58, passe B (J39, 2026-12-08)

### V183 — Revenu fiscal de référence de l'avis = revenu fiscal de référence calculé par le module Impôt sur le revenu, comparé à l'euro (J39 1B)
- **Décision d'origine** : D58 (comparaison au recalcul du foyer ouvert, avis des revenus 2025 seulement) ; D49 (RFR du module IR, contrat `ValeursIrPourTaxeFonciere`).
- **Doute** : le « Revenu fiscal de référence » imprimé sur l'avis est-il la grandeur que calcule le module (ligne « Rfr », REVKIRE du simulateur officiel), au même arrondi ? L'égalité exacte en euros entiers est-elle la bonne règle de comparaison, sans tolérance ?
- **Foyer fictif** : 0DA 1980, 1AJ 50 000 (célibataire) : RFR calculé 45 000 (50 000 − 10 % de déduction) ; avis fictif des revenus 2025 portant 45 100 : écart de 100 ; avis portant 45 000 : réussi.
- **Lecture retenue** : égalité stricte du RFR lu et du RFR calculé (montants entiers) ; un écart met la ligne « à vérifier » (motif « RFR différent du recalcul du module Impôt sur le revenu (calculé … €, lu … €) ») et le contrôle « en écart » ; module sans résultat ou RFR non lu : « non évaluable » ; calcul sur l'état courant du foyer, jamais enregistré ; rien d'autre n'est comparé (impôt net et parts non lus, taux imprimés jamais comparés).
- **Lecture alternative** : tolérance de 1 € (RFR imprimé arrondi autrement que le calcul), ou RFR de l'avis calculé sur des revenus que le foyer saisi n'a pas encore (déclaration différente de l'avis).
- **Statut (2026-12-08, J39 1B)** : **ouvert** ; aucun effet sur un montant d'impôt (la comparaison est un contrôle affiché).
- **Test** : `ComparaisonRfrAvisImpotRevenuTests.Un_revenu_fiscal_de_reference_egal_au_recalcul_reussit_et_la_ligne_reste_lue`, `Un_ecart_met_la_ligne_a_verifier_avec_le_motif_du_recalcul_et_la_valeur_lue_reste_celle_qui_est_ecrite`.

### V184 — Revenu fiscal de référence d'un avis des revenus 2025 proposé au champ « Revenu fiscal de référence (revenus 2025) » de la zone « Ma situation » (J39 1B)
- **Décision d'origine** : D58 (clé provisoire `tf.situation.rfr`), D49 (zone « Ma situation » du module Taxe foncière).
- **Doute** : le RFR de l'avis des revenus 2025 est-il bien celui que le champ « Revenu fiscal de référence (revenus 2025) » du module attend ? La taxe foncière d'une année N s'apprécie sur le RFR de l'année N − 1 ou N − 2 selon le dispositif : l'année du RFR à saisir est-elle celle du millésime de l'application ?
- **Foyer fictif** : avis des revenus 2025 portant 45 678 : proposé au champ, marque « importé, à vérifier », confirmation si une valeur différente est déjà saisie ; le nombre de parts n'est jamais écrit (non lu).
- **Lecture retenue** : le champ du module porte le millésime de l'application (revenus 2025) et reçoit le RFR de l'avis des mêmes revenus ; la ligne est cochable et écrite seulement sur « Appliquer ». L'avis des revenus 2024 n'écrit jamais ce champ (son RFR est un contrôle seul).
- **Lecture alternative** : pour une taxe foncière 2026, le dispositif appliqué se fonde sur le RFR des revenus 2024 (avis de l'année précédente) : l'avis des revenus 2024 devrait alors le proposer.
- **Statut (2026-12-08, J39 1B)** : **ouvert** ; aucun effet sur le calcul de l'impôt sur le revenu, effet possible sur un dispositif de la taxe foncière selon la valeur saisie (toujours « à vérifier »).
- **Test** : `ImportAvisImpotRevenuTests.Un_avis_2025_propose_le_revenu_fiscal_de_reference_au_champ_de_la_zone_Ma_situation_de_la_taxe_fonciere_avec_la_marque`, `Un_avis_2024_ecrit_les_deficits_dans_5GA_a_5GJ_et_les_plafonds_dans_6PS_et_6PT_avec_la_marque` (aucune écriture du RFR).

### V185 — En cas d'écart de comparaison, la valeur proposée reste celle de l'avis, jamais le calcul du module (J39 1B)
- **Décision d'origine** : D58 (l'import complète le foyer avec ce que le document porte ; rien n'est corrigé).
- **Doute** : quand le RFR lu diffère du RFR calculé, faut-il proposer la valeur lue (avis) ou la valeur calculée ?
- **Foyer fictif** : celui de V183 (calculé 45 000, lu 45 100).
- **Lecture retenue** : la ligne propose 45 100 (lu), « à vérifier » avec le motif de l'écart ; le RFR calculé n'est jamais écrit par cet import (le bouton « Reprendre de l'impôt sur le revenu » de D49 reste le seul chemin du RFR calculé).
- **Lecture alternative** : proposer le RFR calculé, l'avis pouvant être périmé.
- **Statut (2026-12-08, J39 1B)** : **ouvert** ; aucun effet sur un montant d'impôt.
- **Test** : `ComparaisonRfrAvisImpotRevenuTests.Un_ecart_met_la_ligne_a_verifier_avec_le_motif_du_recalcul_et_la_valeur_lue_reste_celle_qui_est_ecrite`.

### V186 — Montant lu au récapitulatif de la déclaration sous le code 6PS (ou 6PT) = plafond de la case (J39, étape 2)
- **Décision d'origine** : D53 choix 9 (l'import de la déclaration lit les cases du catalogue au récapitulatif) ; D42 (cases 5G, 6PS et 6PT au catalogue).
- **Doute** : la déclaration constatée ne porte pas 6PS ni 6PT ; si le récapitulatif en imprime une ligne « 6PS … : N », le nombre N est-il le plafond d'épargne retraite de la case (lecture retenue) ou une autre grandeur (montant déjà déduit, montant versé) ?
- **Foyer fictif** : 0DA 1980, 1AJ 30 000, 6NS 2 000, 6PS 12 345, situation C (PDF fictif de l'outil `tools/pdf-fictif`, ligne « 6PS … : 12345 ») ; saisissable en cases de la déclaration.
- **Lecture retenue** : 12 345 est écrit dans la case 6PS du module Impôt sur le revenu, marque « à vérifier » ; jamais « repris » ; aucune écriture dans un autre module.
- **Lecture alternative** : ne pas lire 6PS et 6PT à la déclaration (case laissée vide) tant que la forme réelle de la ligne n'est pas constatée.
- **Statut (2026-12-08, J39 étape 2)** : **ouvert** ; effet possible sur la déduction d'épargne retraite (toujours « à vérifier »). À confirmer sur une déclaration portant ces cases.
- **Test** : `ImportDeclarationLocationMeubleeTests.Les_cases_6PS_et_6PT_d_un_pdf_fictif_sont_lues_dans_leur_case_a_verifier_sans_rien_ecrire_ailleurs`, `AnalyseDeclarationFormeReelleTests.Les_cases_6PS_et_6PT_du_recapitulatif_sont_lues_a_verifier_par_le_mecanisme_commun`.

## Cas de D58, J39b (parties 1 et 2) — nombre de parts, impôt net, impôt dû de l'avis (2026-12-08)

### V187 — « Total de l'impôt sur le revenu net » et « Impôt sur le revenu AAAA dû » de l'avis : valeurs affichées seules, jamais comparées au recalcul (J39b)
- **Décision d'origine** : D58 (décision 4 : ligne comparable non établie), D53 choix 7 ; fiche du verificateur-fiscal du 2026-12-08 : composition des deux lignes (avant ou après retenue à la source, contribution exceptionnelle sur les hauts revenus, contribution différentielle, prélèvement forfaitaire unique, 2CK, prélèvements sociaux), traitement sous 61 € ou négatif, égalité par construction : **non établis par une source admise** ; seuls établis : CGI art. 204 A 3 (le prélèvement s'impute sur l'impôt dû), 1657 1 bis, 1663 B 1.
- **Doute** : l'impôt net imprimé (colonne « Total » du détail des revenus) et l'impôt « dû » (récapitulatif de la page 3) sont-ils comparables à `ImpotNet` (ou à `MontantMisEnRecouvrement`) du module Impôt sur le revenu ? Broly constate (copie, non sourcée officiellement) que les deux lignes sont égales sur son avis ; la ligne « IMPOT NET » est un titre sans montant.
- **Foyer fictif** : 0DA 1980, 1AJ 50 000 (célibataire sans autre case ; saisissable en cases de la déclaration) ; avis fictif portant la même valeur sur les deux lignes (valeurs inventées des tests).
- **Lecture retenue** : les deux lignes sont lues par position (colonne « Total » repérée par l'en-tête de la ligne « Détail des revenus » ; montant à droite de « dû »), affichées « à vérifier » en contrôle seul avec la réserve « périmètre non établi par une source admise ; non comparé au recalcul » ; seule leur égalité stricte est contrôlée (écart : les deux lignes montrent l'écart) ; **aucune comparaison au recalcul**, jamais écrites.
- **Lecture alternative** : comparer l'impôt net de l'avis à `ImpotNet` (ou à `MontantMisEnRecouvrement`) du module, à l'euro près, une fois le périmètre de l'avis établi par une source admise.
- **Statut (2026-12-08, J39b)** : **ouvert** ; aucun effet sur un montant d'impôt calculé.
- **Test** : `PartsEtImpotNetAvisImpotRevenuTests` (impôt net, impôt dû, cohérence), `ImportPartsAvisImpotRevenuTests.Le_nombre_d_enfants_et_l_impot_ne_sont_jamais_compares_au_recalcul`.

### V188 — Nombre de parts de l'avis : nombre à virgule de la rangée de valeurs sous « NOMBRE DE PARTS », colonne reconnue par sa seule position (J39b)
- **Décision d'origine** : D53 choix 7 (parts proposées au module Taxe foncière et comparées au recalcul), D58 (décision 4, écart à D53 choix 7 levé pour les parts) ; page impots.gouv.fr « Avis d'impôt sur le revenu » (l'avis comporte le nombre de parts) ; **format décimal et sens des colonnes du cadre : non établis par une source admise** (fiche du verificateur-fiscal du 2026-12-08).
- **Doute** : aucun intitulé du cadre de la situation n'est lisible dans le PDF ; seules deux positions horizontales (copie de Broly sur un seul avis : un entier à x ≈ 153, un nombre à virgule à x ≈ 497) sont connues. Le nombre à virgule à x ≈ 497 est-il toujours le nombre de parts, et l'entier à x ≈ 153 le nombre d'enfants mineurs ou handicapés en résidence exclusive ? Une part entière s'imprime-t-elle toujours « 2,00 » ?
- **Foyer fictif** : 0DA 1980, 1AJ 50 000 (parts calculées par le module : 1 ; saisissable en cases de la déclaration) ; avis fictif portant « 2,50 » sous « NOMBRE DE PARTS » (valeur inventée).
- **Lecture retenue** : le seul nombre à virgule de la seule ligne à décimales du cadre, dans la zone centrée sur x ≈ 497 (±20 points, constante `AbscisseDesParts`, calibrée sur un seul avis, réserve), est proposé au champ « Nombre de parts » de « Ma situation » de la Taxe foncière (clé `tf.situation.parts`), « à vérifier », comparé aux parts calculées (égalité stricte ; écart affiché, valeur proposée = valeur lue, jamais enregistrée) ; plusieurs lignes ou plusieurs nombres dans la zone, ou nombre hors zone : « non trouvé » ; un entier sans virgule n'est jamais pris pour les parts ; l'entier à x ≈ 153 (±12) est « enfants mineurs ou handicapés (résidence exclusive) », tout autre entier « colonne non déterminée » ; ni écrits ni comparés (le module Impôt sur le revenu ne calcule pas le nombre d'enfants) ; avis des revenus précédents : non applicable.
- **Lecture alternative** : ne pas lire les parts tant que les intitulés du cadre ne sont pas établis par une source admise ; ou lire l'entier de la rangée et le comparer au nombre d'enfants une fois la colonne établie.
- **Statut (2026-12-08, J39b)** : **ouvert** ; aucun effet sur un montant d'impôt (le champ « Nombre de parts » de la Taxe foncière est proposé, jamais enregistré comme importé).
- **Test** : `PartsEtImpotNetAvisImpotRevenuTests`, `ImportPartsAvisImpotRevenuTests`.

### Ajouts datés du 2026-12-08 (J39b, partie 2)

#### V178 — ajout du 2026-12-08 : mise en page de l'avis des revenus 2024 reconstituée d'après les positions relevées par Broly
- **Constat** (PDF fictif `AvisImpotRevenu2024Fictif`, montants et mots inventés, positions relevées par Broly sur son avis des revenus 2024, copie non sourcée officiellement) : même descripteur, mêmes sections et mêmes valeurs que la mise en page des revenus 2025 : déficits (trois années, points collés à l'année, en-tête « en 2025 à … en 2026 ») → 5GH, 5GI, 5GJ à vérifier ; plafonds des deux déclarants à signe collé au montant dans un même segment → 6PS et 6PT à vérifier, sommes concordantes ; RFR, taux, parts, impôt net et impôt dû de contrôle seul avec le motif « revenus 2024 : ne sont pas ceux des revenus 2025 ». **Un seul écart** : la phrase d'explication d'un taux (« … du taux de prélèvement à la … ») reprend les mots du repère de fin du bloc du plafond : version 2 du descripteur, plafonds illisibles ; corrigé par la version 3 (`finPremiere`).
- **Statut** : constaté sur fictif d'après la copie de Broly ; **pas officiel** ; reste **ouvert** (aucune empreinte d'un avis des revenus 2024 : les positions relevées ne couvrent que quelques lignes ; texte exact, marges et hauteur des lignes inventés).
- **Test** : `AvisImpotRevenu2024Tests` (13), `LectureLibreSectionTests.Avec_fin_premiere_…`.

#### V179 — ajout du 2026-12-08 : ordre des taux confirmé par Broly
- **Constat** : Broly confirme l'ordre « Taux moyen d'imposition » puis « Taux marginal d'imposition » (copie non sourcée officiellement ; le mot du milieu est masqué dans le PDF, le repère de la lecture reste « Taux … d'imposition », sans mot deviné) ; le repère « supposé d'après les explications » est remplacé par cette confirmation. Les lignes d'explication (« Il correspond au taux auquel l'ensemble des revenus de votre foyer fiscal déclarés pour … est taxé… », « Le taux marginal correspond au taux de la tranche la plus élevée du barème… ») sont ignorées, y compris leurs nombres ; une phrase qui contient « d'imposition » sans commencer par « Taux » n'est pas une ligne de taux.
- **Réserve** (écrite dans le motif de chaque valeur) : « libellés copiés par Broly, non sourcés officiellement ; définition du taux moyen contradictoire entre FAQ et avis : jamais comparé ni saisi : à vérifier ». Niveau « à vérifier », contrôle seul.
- **Statut** : **ouvert** (non officiel) ; la contradiction de définition du taux moyen entre la FAQ et l'avis n'est pas levée.
- **Test** : `LectureAvisImpotRevenuTests.Les_deux_taux_imprimes_sont_lus_dans_l_ordre_…`, `Les_explications_des_taux_a_nombres_sont_ignorees_…`, `AvisImpotRevenu2024Tests.Une_phrase_d_explication_qui_cite_le_taux_d_imposition_…`.

## Cas de D59 : bilan de cabinet (J40)

Aucune source admise ne décrit la mise en page d'un bilan « de cabinet » : les libellés et positions viennent de l'empreinte anonymisée d'un bilan réel de 33 pages (formes seulement, hors dépôt, mots masqués non reproduits) et de la fiche du verificateur-fiscal du 2026-12-09 (formulaires 2050-SD à 2053-SD 2026, cerfa 15949*08, 2033-SD 2026). Ces cas portent sur le **niveau de confiance** et la **colonne** des valeurs lues, jamais sur un montant d'impôt : l'étape 1 de J40 n'applique rien au module Location meublée (toute valeur du cabinet est de contrôle seul). Foyer fictif commun, saisissable en cases de la déclaration (location meublée au régime réel : 5NA, 5NY… ; montants inventés du foyer fictif G4) : terrain 18 000, construction 72 000, amortissements de la construction 7 920, loyers 7 200, dotation 1 440, résultat **3 240**.

### V189 — Colonne des amortissements du bilan actif repérée par le seul signe « & » de son en-tête (J40, descripteur `bilan-cabinet-2026`)
- **Décision d'origine** : D59 ; fiche du verificateur-fiscal du 2026-12-09 (colonnes officielles « Brut / Amortissements, provisions / Net » ; la colonne des amortissements donne le cumul à la clôture N, non au 31/12/N-1).
- **Doute** : sur l'empreinte, l'en-tête de la colonne des amortissements est masqué sur deux lignes et seule la partie « & » est lisible ; ce signe désigne-t-il toujours la colonne des amortissements, et le cumul qu'elle porte est-il celui de la clôture N ?
- **Foyer fictif** : bilan actif fictif ; « Constructions » : brut 72 000, colonne « & » 7 920, net 64 080 ; en-tête « X. & » (mot masqué remplacé par « X. »).
- **Lecture retenue** : la colonne de l'en-tête « & » est la colonne des amortissements (position horizontale de l'en-tête, jamais le rang) ; valeur « à vérifier », de contrôle seul, réserve générale du descripteur (« mise en page d'un seul cabinet, non sourcée … colonne des amortissements repérée par le seul signe « & » ») ; non lue si « & » est absent ou ambigu.
- **Lecture alternative** : ne pas lire les amortissements tant que l'en-tête complet n'est pas lisible ; ou les lire par rang (deuxième nombre de la ligne), ce qui donne le net quand l'amortissement est vide.
- **Statut (2026-12-09, J40 1)** : **ouvert** ; aucun effet sur un montant d'impôt.
- **Test** : `BilanCabinetLectureTests.Chaque_poste_est_lu_a_verifier_…`, `Une_cellule_d_amortissement_vide_n_est_jamais_remplacee_par_le_nombre_suivant_de_la_ligne`, `DescripteurBilanCabinetTests.Le_tableau_du_bilan_actif_a_quatre_colonnes_…`.

### V190 — Libellés à mot masqué repérés par leur partie lisible, restreinte à leur page (J40)
- **Décision d'origine** : D59, D53 (aucun mot masqué n'est deviné) ; fiche du verificateur-fiscal du 2026-12-09.
- **Doute** : « TOTAL DES PRODUITS … (I) », « TOTAL DES CHARGES … (II) » (page du compte de résultat) et « RÉSULTAT DE … » (page de suite) sont-ils les seuls libellés de leur page qui commencent par ces mots lisibles, et le mot masqué est-il celui de la fiche (« d'exploitation » ; « de l'exercice ») ?
- **Foyer fictif** : compte de résultat fictif : total des produits d'exploitation 7 200, total des charges d'exploitation 3 060 ; suite : résultat de l'exercice 3 240.
- **Lecture retenue** : « Total des produits », « Total des charges » (page du compte de résultat) et « Résultat de » (page de suite) repèrent la ligne ; la même suite de mots sur une autre page (« TOTAL DES PRODUITS (I + … ) » de la suite) n'est jamais lue pour le poste de l'autre page ; partie lisible absente : « libellé non trouvé », rien n'est deviné ; valeur « à vérifier ».
- **Lecture alternative** : exiger le libellé complet (aucun poste lu tant que le mot masqué n'est pas connu) ; ou repérer ces lignes par leur rang dans la page.
- **Statut (2026-12-09, J40 1)** : **ouvert** ; aucun effet sur un montant d'impôt.
- **Test** : `BilanCabinetLectureTests.Un_libelle_dont_un_mot_est_remplace_est_repere_par_sa_partie_lisible`, `Un_libelle_dont_la_partie_lisible_manque_n_est_pas_trouve_et_rien_n_est_devine`, `Le_libelle_sans_ses_mots_lisibles_n_est_pas_cherche_sur_une_autre_page`.

### V191 — « Impôts, taxes, et versements assimilés » : forme constatée avec virgule après « taxes », forme officielle sans virgule (J40)
- **Décision d'origine** : D59 ; fiche du verificateur-fiscal du 2026-12-09 (libellé officiel du cerfa 2052-SD sans virgule après « taxes »).
- **Doute** : la virgule après « taxes » est-elle propre à ce cabinet ? Un autre cabinet imprime-t-il la forme officielle, ou une troisième forme (« Impôts et taxes ») ?
- **Foyer fictif** : charges du foyer fictif : impôts et taxes 700.
- **Lecture retenue** : les deux formes (avec et sans virgule après « taxes ») sont des synonymes du poste ; toute autre variante n'est pas lue (rien n'est deviné) ; valeur « à vérifier ».
- **Lecture alternative** : ne lire que la forme officielle sans virgule ; ou ajouter « Impôts et taxes » par une version 2 du descripteur si une empreinte le montre.
- **Statut (2026-12-09, J40 1)** : **ouvert** ; aucun effet sur un montant d'impôt.
- **Test** : `BilanCabinetLectureTests.Les_deux_formes_du_libelle_des_impots_et_taxes_sont_lues`, `DescripteurBilanCabinetTests.Les_libelles_a_mot_masque_sont_reperes_par_leur_partie_lisible_et_les_impots_ont_les_deux_formes`.

### V192 — Tolérance de 1 € des contrôles croisés entre le cabinet et la liasse (J40)
- **Décision d'origine** : D59 ; fiche du verificateur-fiscal du 2026-12-09 (montants de la liasse sans centimes, arrondi ou troncature non dit).
- **Doute** : la liasse arrondit-elle ou tronque-t-elle à l'euro ? Un cabinet qui imprime des centimes peut donc différer de la liasse de moins de 1 € sans écart réel ; la tolérance de 1 € est-elle suffisante pour un total de plusieurs lignes arrondies une à une ?
- **Foyer fictif** : résultat du cabinet 3 240 ; ligne 310 de la liasse 3 240 ; variantes du cabinet : 3 239, 3 241 (écart 1 : réussi), 3 241,01 et 3 238,99 (écart 1,01 : en écart).
- **Lecture retenue** : |écart| ≤ 1 € : « réussi » ; au-delà : « en écart de n € » ; terme absent : « non vérifiable » ; jamais enregistré, ne rétrograde aucune valeur de la liasse.
- **Lecture alternative** : tolérance de 0,5 € (arrondi à l'euro d'un seul terme), ou ⌊(n + 1) / 2⌋ € comme les contrôles de somme de la liasse (V154).
- **Statut (2026-12-09, J40 1)** : **ouvert** ; aucun effet sur un montant d'impôt.
- **Test** : `LectureBilanLmnpTests.La_tolerance_est_d_un_euro_bornes_incluses`, `Le_resultat_du_cabinet_en_ecart_de_la_ligne_310_est_dit_en_ecart_de_n_euros_sans_toucher_la_liasse`, `Un_terme_absent_rend_le_controle_non_verifiable`.

### V193 — Correspondances cabinet / liasse : résultat = ligne 310 (égalité attendue) ; produits, charges, dotations = lignes 232, 264, 254 (égalité « en principe ») (J40)
- **Décision d'origine** : D59 ; fiche du verificateur-fiscal du 2026-12-09 (résultat du compte de résultat, ligne HN du 2053 = 2033-B 310 par construction ; total des produits d'exploitation FR ↔ 232, total des charges d'exploitation GF ↔ 264, dotations aux amortissements GA ↔ 254 : égalité « en principe » seulement, classements possibles différents).
- **Doute** : un écart sur 232, 264 ou 254 vient-il d'un classement différent des comptes (produits financiers ou exceptionnels dans l'exploitation, dotations aux provisions) ou d'une erreur de lecture ?
- **Foyer fictif** : cabinet 7 200 / 3 060 / 1 440 / 3 240 ; liasse 232 = 7 200, 264 = 3 060, 254 = 1 440, 310 = 3 240.
- **Lecture retenue** : quatre contrôles croisés affichés dans le bloc replié des contrôles de la relecture ; un écart sur 232, 264 ou 254 dit qu'« un classement différent des comptes peut l'expliquer » (préfixe « Informatif ») ; un écart sur 310 est dit simplement ; aucun n'est enregistré.
- **Lecture alternative** : ne contrôler que le résultat (310) ; ou considérer tout écart sur 232, 264, 254 comme une erreur de lecture.
- **Statut (2026-12-09, J40 1)** : **ouvert** ; aucun effet sur un montant d'impôt.
- **Test** : `LectureBilanLmnpTests.Les_quatre_controles_croises_reussissent_quand_le_cabinet_et_la_liasse_concordent`, `Un_ecart_sur_un_controle_en_principe_dit_qu_un_classement_different_peut_l_expliquer`, `Le_controle_d_egalite_du_resultat_ne_parle_pas_de_classement`.

### V194 — Colonnes de l'exercice N lues par position ; exercice précédent jamais lu ; bilan actif lu seulement pour une clôture au 31/12/2025 (J40)
- **Décision d'origine** : D59, D56 (millésime) ; fiche du verificateur-fiscal du 2026-12-09 (aucune colonne N-1 sur les formulaires officiels : aucun repère officiel pour la lire).
- **Doute** : la colonne « Net » de l'exercice précédent n'a aucun repère officiel ; les en-têtes de colonnes du bilan actif sont repérés par la date de clôture imprimée dessous (« 31/12/2025 », « 31/12/2024 »), les colonnes du compte de résultat par l'année (« 2025 », « 2024 »). Un exercice clos à une autre date, ou un premier exercice sans colonne N-1, rend-il le bilan actif illisible ?
- **Foyer fictif** : bilan actif : terrains net 18 000 (N) et 17 500 (N-1) ; compte de résultat : production 7 200 (2025) et 6 900 (2024).
- **Lecture retenue** : les nombres sont attribués à la colonne par leur position horizontale (jamais par leur rang) ; seules les colonnes de l'exercice N sont lues ; une clôture autre que le 31/12/2025 ou un bilan sans colonne N-1 rend les postes du tableau « non trouvés » (jamais une valeur fausse) ; seule l'année 2025 de clôture est acceptée (comme V156 pour la liasse).
- **Lecture alternative** : repérer la colonne N par le premier « Net » (les deux « Net » identiques ne se distinguent pas par le libellé) ; ou lire aussi N-1 pour contrôler le report.
- **Statut (2026-12-09, J40 1)** : **ouvert** ; aucun effet sur un montant d'impôt.
- **Test** : `BilanCabinetLectureTests.L_exercice_precedent_et_les_pages_detaillees_ne_sont_jamais_lus`, `Un_bilan_clos_en_2024_est_refuse_sans_lecture_partielle`, `Une_date_de_cloture_illisible_sous_le_Net_fait_refuser_le_millesime`.

### V195 — Contrôle informatif « brut − amortissements = net » de la ligne Constructions, égalité stricte (J40)
- **Décision d'origine** : D59 ; fiche du verificateur-fiscal du 2026-12-09 (la ligne « Constructions » d'un bilan peut comprendre les agencements des constructions : non tranché).
- **Doute** : un cabinet qui arrondit chaque colonne à l'euro peut imprimer un net qui diffère d'un euro de brut − amortissements ; l'égalité stricte est-elle trop sévère ?
- **Foyer fictif** : brut 72 000, amortissements 7 920, net 64 080 (égalité) ; variante : net 64 000.
- **Lecture retenue** : égalité stricte, contrôle informatif : un échec met les trois valeurs « à vérifier » avec le motif du contrôle, sans autre effet ; contrôle non évaluable ignoré.
- **Lecture alternative** : tolérance d'arrondi comme la liasse (⌊(n + 1) / 2⌋ = 2 €).
- **Statut (2026-12-09, J40 1)** : **ouvert** ; aucun effet sur un montant d'impôt.
- **Test** : `BilanCabinetLectureTests.Le_controle_brut_moins_amortissements_egale_net_reussit_sur_les_valeurs_du_bilan`, `Un_net_qui_n_est_pas_brut_moins_amortissements_met_les_trois_valeurs_a_verifier_avec_le_motif_du_controle`.

### V196 — Page de garde du cabinet : période de l'exercice, date de fin = année de clôture, garde facultative (J40)
- **Décision d'origine** : D59 ; D56 (millésime) ; consigne J40 de Broly (période exposée pour la dotation d'une année pleine de l'étape 2).
- **Doute** : « Exercice du jj/mm/aaaa au jj/mm/aaaa » est-il imprimé ainsi par tous les cabinets ; une période autre que l'exercice civil de 12 mois (premier exercice, exercice décalé) change-t-elle la dotation proposée à l'étape 2 ?
- **Foyer fictif** : exercice du 01/01/2025 au 31/12/2025 (civil, 12 mois) ; variantes : 01/03/2025 au 31/12/2025 (autre), garde absente, deux périodes sur la même page, dates illisibles ou inversées.
- **Lecture retenue** : une seule occurrence lisible : période « civile de 12 mois » (du 1er janvier au 31 décembre de la même année) ou « autre » ; absente, ambiguë, illisible, inversée : « non lue », sans refus ; si la date de fin est lue et d'une autre année que la clôture 2025 : refus « millésime » sans lecture partielle ; la période est exposée au résultat de la lecture, jamais enregistrée.
- **Lecture alternative** : refuser tout cabinet dont la garde est illisible ; ou comparer la date de fin à la date de clôture complète lue sous « Net ».
- **Statut (2026-12-09, J40 1)** : **ouvert** ; aucun effet sur un montant d'impôt à l'étape 1.
- **Test** : `LectureBilanLmnpTests.La_periode_de_la_garde_dit_si_l_exercice_est_civil_de_douze_mois`, `Une_garde_dont_la_date_de_fin_est_d_une_autre_annee_fait_refuser_le_cabinet_sans_lecture_partielle`, `Une_garde_absente_est_acceptee_et_la_periode_n_est_pas_lue`, `Une_garde_aux_dates_illisibles_ou_inversees_…`, `Deux_periodes_sur_la_meme_page_de_garde_…`.

### V197 — Liasse et pages du cabinet dans le même PDF : le document reste la liasse ; une liasse présente mais refusée n'est pas remplacée par le cabinet (J40)
- **Décision d'origine** : D56 (la liasse est la seule source des valeurs applicables) ; D59 ; consigne J40 de Broly (quatre issues). Le second point est une décision de l'étape 1 hors consigne.
- **Doute** : pour un PDF dont la liasse est reconnue mais refusée (édition d'un autre millésime, chiffres illisibles) alors que les pages du cabinet sont lisibles, faut-il lire le cabinet seul ? Une liasse et un bilan de millésimes différents dans un même PDF sont improbables.
- **Foyer fictif** : liasse du foyer fictif G4 et bilan du cabinet de mêmes montants ; variante : édition 2025 du formulaire 2033-B avec un bilan 2025.
- **Lecture retenue** : liasse reconnue et cabinet reconnu : document de la liasse, valeurs du cabinet en lignes de contrôle seul (identifiants préfixés « cabinet- »), quatre contrôles croisés ; liasse reconnue et cabinet refusé : liasse seule et rappel « Les pages du cabinet n'ont pas pu être lues (motif) : aucun contrôle croisé. » ; liasse présente mais refusée : refus de la liasse (comportement de J37) même si le cabinet est lisible.
- **Lecture alternative** : lire le cabinet seul quand la liasse est refusée.
- **Statut (2026-12-09, J40 1)** : **ouvert** ; aucun effet sur un montant d'impôt.
- **Test** : `LectureBilanLmnpTests.Liasse_et_cabinet_reconnus_le_document_est_la_liasse_…`, `Liasse_reconnue_et_chiffres_du_cabinet_illisibles_la_liasse_est_lue_avec_un_rappel_…`, `Une_liasse_presente_mais_refusee_est_refusee_meme_si_le_cabinet_est_lisible`, `AiguillageBilanLmnpTests`.

### V198 — Montant dont le premier groupe de chiffres déborde à gauche de la zone des valeurs d'un tableau (J40, moteur de lecture)
- **Décision d'origine** : D59 (positions constatées sur l'empreinte : « Constructions » brut à x = 371, « Terrains » brut à x = 376 ; frontière de la première colonne calculée à mi-chemin des centres des en-têtes).
- **Doute** : avec un séparateur de milliers qui coupe les montants en mots (« 172 » puis « 000 »), le premier groupe d'un montant de six chiffres est centré avant la frontière de la colonne « Brut » ; il serait alors pris pour un mot du libellé (« Constructions 172 ») et la ligne ne serait pas reconnue.
- **Foyer fictif** : construction brute 172 000 (puis 123 456, 972 000), amortissements 7 920, net 164 080.
- **Lecture retenue** : un groupe de **1 à 3 chiffres** seuls immédiatement contigu (écart ≤ 5 points) au premier mot de la zone des valeurs (premier groupe d'un nombre à milliers) appartient aux valeurs, jamais au libellé ; un groupe de quatre chiffres ou plus (une année : « Taux 2026 » collé à un montant) reste dans le libellé ; aucun autre changement de la lecture des tableaux (correction du 2026-12-09 après relecture : la première forme, tout groupe de chiffres, retirait l'année du libellé de l'avis de taxe foncière).
- **Lecture alternative** : ne pas étendre la zone des valeurs (la ligne est « introuvable dans le tableau », poste non lu).
- **Statut (2026-12-09, J40 1)** : **ouvert** ; aucun effet sur un montant d'impôt ; les tests de l'avis de taxe foncière (même moteur) sont inchangés.
- **Test** : `BilanCabinetLectureTests.Un_montant_dont_le_premier_groupe_deborde_a_gauche_de_la_zone_des_valeurs_n_entre_pas_dans_le_libelle`, `GroupeDebordantTableauTests` (année collée au montant, « 172 000 », « 1 072 000 »).

### V199 — Résultat du cabinet et ligne 310 : perte imprimée avec un signe d'un côté seulement (J40)
- **Décision d'origine** : D59 ; fiche du verificateur-fiscal du 2026-12-09 (égalité résultat du compte de résultat = 2033-B 310 par construction ; forme imprimée d'une perte sur la 2033-B non établie).
- **Doute** : une perte est-elle imprimée « -3 240 », « (3 240) » ou en valeur absolue sous l'intitulé « Bénéfice ou perte » ? Le cabinet et la liasse suivent-ils la même convention ?
- **Foyer fictif** : exercice déficitaire de 3 240 ; liasse « -3 240 », cabinet « -3 240 » ou « 3 240 ».
- **Lecture retenue** : deux valeurs de même signe : comparées normalement (tolérance 1 €) ; signes différents : **non vérifiable** (échec fermé), jamais un faux écart.
- **Lecture alternative** : comparer les valeurs absolues.
- **Statut (2026-12-09, J40 1)** : **ouvert** ; aucun effet sur un montant d'impôt.
- **Test** : `LectureBilanLmnpTests.Une_perte_au_signe_different_des_deux_cotes_est_non_verifiable_jamais_un_faux_ecart`, `Une_perte_imprimee_avec_le_meme_signe_des_deux_cotes_est_comparee_normalement`.

### V200 — Ligne « Constructions » du bilan de cabinet reprise comme valeur d'origine de la seule Construction, seulement sans agencements (J40, étape 2)
- **Décision d'origine** : D59 (structure de la 2054-SD : la ligne « Constructions » comprend, par la structure du formulaire, les installations générales, agencements et aménagements des constructions, ligne KP ; **non tranché** pour un cabinet donné) ; consigne J40 étape 2 de Broly.
- **Doute** : la valeur brute de la ligne « Constructions » d'un bilan est-elle celle de la seule construction, ou la somme de la construction et de ses agencements ? Le bilan ne les sépare pas.
- **Foyer fictif** : studio du guide G4, saisissable en cases de la déclaration (loyers 7 200 en 5ND, charges au réel) ; bilan fictif avec Constructions 72 000 ; logement A : une ligne Terrain, une ligne Construction ; logement B : les mêmes plus une ligne « Agencements, installations, travaux ».
- **Lecture retenue** : logement A : la valeur 72 000 est proposée en valeur d'origine de la Construction, **toujours « à vérifier »** avec le rappel du regroupement possible (jamais « lu ») ; logement B : la ligne n'est **pas cochable** (« La ligne Constructions d'un bilan peut regrouper la construction et ses agencements : le bilan ne les sépare pas ; saisissez les valeurs d'après le tableau des immobilisations. ») ; une valeur déjà saisie n'est remplacée qu'après confirmation.
- **Lecture alternative** : reprendre la valeur dans tous les cas (risque : valeur de la Construction majorée des agencements, donc dotation et durée faussées) ; ou ne jamais la reprendre sans le tableau des immobilisations.
- **Résultat** : sans effet sur un montant d'impôt tant que l'utilisateur relit la valeur ; la valeur d'origine pilote la dotation (valeur / durée) et donc le résultat en 5NA.
- **Statut (2026-12-09, J40 2)** : **ouvert** ; à confronter à un bilan de cabinet réel avec agencements (hors dépôt).
- **Test** : `ImportBilanCabinetLmnpTests.Sans_agencement_la_ligne_Constructions_est_cochable_…`, `Avec_un_agencement_la_ligne_Constructions_n_est_pas_cochable_…`.

### V201 — Dotation aux amortissements du compte de résultat du cabinet reprise comme « Dotation d'une année pleine » sous conditions (J40, étape 2)
- **Décision d'origine** : D59 (2052-SD, ligne GA « Sur immobilisations : dotations aux amortissements », porte sur **toutes** les immobilisations amorties) ; BOI-BIC-AMT-20-10-20120912 § 220 à 250 (même réserve que la case 522 de la liasse, V-E) ; consigne J40 étape 2 de Broly.
- **Doute** : la ligne est-elle la dotation de la construction ? Seulement si c'est la seule immobilisation amortie, si l'exercice dure 12 mois, s'il n'est ni la dernière année du plan ni marqué par une cession.
- **Foyer fictif** : studio du guide G4 (construction 72 000 en service le 01/04/2022) ; bilan fictif : dotation 1 440, exercice du 01/01/2025 au 31/12/2025 ; variantes : période non lue, du 01/04/2025 au 31/12/2025, mise en service le 02/01/2025, logement avec agencements ou mobilier, un cumul de la zone saisi.
- **Lecture retenue** : proposée **seulement si** la période de la page de garde est lue et civile de 12 mois, la construction est en service au plus tard le 01/01/2025, le logement n'a qu'**une** immobilisation amortissable (la Construction, ni agencements ni mobilier) et aucun des deux cumuls de la zone « Je n'ai pas la durée » n'est saisi ; toujours « à vérifier » avec le motif de la ligne GA ; sinon non cochable avec le motif. L'import n'écrit jamais la durée (D46) : « Utiliser cette durée » reste le seul moyen (72 000 / 1 440 = 50 ans).
- **Lecture alternative** : ne jamais reprendre la dotation d'un bilan (seule la liasse, case 522, la propose) ; ou la proposer sans condition de période.
- **Résultat** : foyer G4 : dotation 1 440, limite 4 680, résultat 3 240 en 5NA (golden `golden-import-bilan-cabinet-g4.json`, identique à la saisie à la main) ; avec une dotation de cabinet qui porterait sur plusieurs immobilisations, la durée proposée serait trop courte.
- **Statut (2026-12-09, J40 2)** : **ouvert** ; la page de garde d'un autre cabinet peut ne pas être lue (période « non lue » : dotation non proposée, échec fermé).
- **Test** : `ImportBilanCabinetLmnpTests.La_dotation_du_cabinet_porte_le_motif_…`, `La_periode_non_lue_ou_autre_…`, `La_dotation_n_est_pas_proposee_…`, `La_dotation_est_proposee_…`, `GoldenImportBilanCabinetG4Tests`.

### V202 — Cumul des amortissements : jamais tiré du bilan de l'exercice (J40, étape 2)
- **Décision d'origine** : D59 (la colonne « Amortissements, provisions » du bilan donne le cumul à la **clôture N**, jamais au 31/12/N-1 ; les formulaires n'ont aucune colonne N-1 sourcée) ; consigne J40 étape 2 de Broly.
- **Doute** : le cumul du bilan 2025 (au 31/12/2025) pourrait être converti en cumul au 31/12/2024 en retranchant la dotation de l'exercice ; mais la dotation de la ligne GA porte sur toutes les immobilisations (V201) et la conversion mêlerait deux lectures non établies.
- **Foyer fictif** : studio du guide G4 ; bilan fictif : amortissements des constructions 7 920 à fin 2025 (valeur inventée, sans cohérence recherchée avec 3 960 : le test vérifie que **rien** n'est repris) ; cumul 3 960 saisi à la main.
- **Lecture retenue** : le champ « Cumul des amortissements du comptable au 31/12/2024 » n'est **jamais** un champ cible d'un bilan de cabinet ; un rappel dit : « Le bilan donne le cumul au 31/12/2025 ; le champ attend celui du 31/12/2024 : saisissez-le d'après le bilan de l'exercice précédent ou la liasse. » ; la liasse (case 570) reste la seule source importable du cumul.
- **Lecture alternative** : proposer cumul du bilan − dotation, toujours « à vérifier ».
- **Statut (2026-12-09, J40 2)** : **ouvert** ; aucun effet sur un montant d'impôt (le cumul est un contrôle sans effet sur le calcul).
- **Test** : `ImportBilanCabinetLmnpTests.Le_cumul_du_logement_n_est_jamais_tire_du_bilan_…`, `Les_rappels_du_bilan_disent_ce_qui_n_est_jamais_importe`.

### V203 — Ligne « Terrains » du bilan de cabinet reprise comme valeur d'origine du seul Terrain (J40, étape 2)
- **Décision d'origine** : D59 ; BOI-BIC-AMT-20-10-20120912 § 190 (valeur d'origine = montant brut) ; consigne J40 étape 2 de Broly.
- **Doute** : la valeur brute de la ligne « Terrains » à la clôture 2025 est-elle la valeur d'origine du terrain du logement (une acquisition en 2025, ou un terrain de plusieurs logements, la ferait différer) ?
- **Foyer fictif** : studio du guide G4, terrain 18 000 ; bilan fictif : Terrains brut 18 000 ; variante : terrain déjà saisi à 10 000 (confirmation « Remplacer 10000 par 18000 », Non par défaut).
- **Lecture retenue** : valeur proposée dans la seule immobilisation « Terrain (non amorti) » du logement choisi et confirmé (sinon ligne non cochable avec le motif), toujours « à vérifier » avec la réserve du descripteur ; remplacement confirmé champ par champ.
- **Lecture alternative** : ne pas reprendre les valeurs d'un bilan (seule la liasse, case 420).
- **Statut (2026-12-09, J40 2)** : **ouvert** ; aucun effet sur un montant d'impôt (un terrain n'est pas amorti ; il n'intervient que dans la ventilation de la valeur).
- **Test** : `ImportBilanCabinetLmnpTests.Le_bilan_seul_ecrit_terrain_construction_et_dotation_…`, `Une_valeur_deja_saisie_est_remplacee_…`.

### V204 — Création du logement depuis l'import : nom saisi par l'utilisateur, aucune immobilisation créée, seul le cumul de la liasse applicable (J40, étape 2)
- **Décision d'origine** : D59 (ni la liasse ni les pages du cabinet ne listent les immobilisations une à une avec leur nature : la nature n'est jamais devinée) ; D56 (une liasse par entreprise : la confirmation « ne concerne que ce logement » reste exigée) ; consigne J40 étape 2 de Broly.
- **Doute** : un logement créé sans immobilisation est-il un état utile ? La saisie du cumul est possible sans immobilisation ; le calcul du module n'a toutefois rien à amortir tant que les immobilisations manquent.
- **Foyer fictif** : foyer sans logement ; liasse fictive G4 (cumul 3 960) ; « Nouveau logement » nommé « Studio du port ».
- **Lecture retenue** : le logement n'est créé qu'au clic sur « Appliquer » (jamais en « Annuler »), avec la fabrique du bouton « Ajouter un bien » ; seul le cumul (case 570) est écrit, marqué « importé, à vérifier » ; les lignes Terrain, Construction et dotation sont non cochables (« Après l'import, ajoutez dans l'onglet Biens vos immobilisations en choisissant leur nature (…), puis relancez l'import pour reprendre leurs valeurs. ») ; un bilan de cabinet seul n'a aucune ligne applicable à un nouveau logement : « Appliquer » reste gris, aucun logement vide n'est créé.
- **Lecture alternative** : créer un terrain et une construction d'office (nature supposée) pour y écrire les valeurs ; ou créer le logement sans condition.
- **Statut (2026-12-09, J40 2)** : **ouvert** ; aucun effet sur un montant d'impôt.
- **Test** : `CreationLogementImportTests` (14 tests), `GoldenImportBilanCabinetG4Tests.Une_liasse_fictive_dans_un_foyer_sans_logement_…`.

## Cas de J51 (D61) : rattachement d'un enfant majeur, cases J et N (2026-12-09)

Sources : brochure IR 2026 (SF = « Situation du foyer » p. 75-84, CI = « Calcul de l'impôt » p. 369-382), CGI art. 6-3, 194, 196, 196 B, BOFiP BOI-IR-LIQ-10-10-10-20-20140502 § 160 et BOI-IR-LIQ-10-10-20-20160229 § 100 et 420 ; simulateur officiel, consulté le 2026-12-09 (golden `simulateur-j51-*.json`). Foyers fictifs saisissables en cases de la déclaration. Dans la saisie du simulateur, un enfant J n'a pas d'âge (cases 0DJ et 0DN) : le golden porte sur les parts, l'abattement, l'impôt et le revenu fiscal de référence.

### V205 — Rang de l'enfant rattaché (J) après les enfants à charge exclusive
- **Foyer fictif** : couple (0DA 1975, 0DB 1977), 1AJ 50 000, 1BJ 40 000, 0CF 2, 0DJ 1 (R05).
- **Lecture retenue** : l'enfant J est de rang 3 comme un enfant à charge (une part entière) : 4 parts, impôt 3 806 (simulateur : NBPT 4).
- **Lecture alternative** : lecture littérale de l'art. 196 B (demi-part seulement) : 3,5 parts, écartée par le simulateur.
- **Statut (2026-12-09, J51)** : **fermé** (R05).

### V206 — Ordre des enfants J et en résidence alternée
- **Foyer fictif** : couple, 1AJ 50 000, 1BJ 40 000, 0CF 1, 0DJ 1, 0CH 1 (R06).
- **Lecture retenue** : à charge exclusive, puis J, puis résidence alternée (SF p. 81) : 0,5 + 0,5 + 0,25 × 2 = 3,5 parts, impôt 5 087 (simulateur : NBPT 3,5).
- **Lecture alternative** : résidence alternée avant J : 2 + 0,5 + 0,25 + 1 = 3,75 parts.
- **Statut (2026-12-09, J51)** : **fermé** (R06).

### V207 — Abattement de 6 855 € par personne rattachée en case N, conjoint et petit-enfant compris
- **Foyer fictif** : couple, 1AJ 40 000, 1BJ 30 000, 0DN 2 puis 0DN 3, 1CJ 6 000, 1DJ 3 000 (R03, R03b).
- **Lecture retenue** : 6 855 € par personne (enfant, conjoint, petit-enfant), aucune part : N = 2 : abattement 13 710, revenu net imposable 57 181, impôt 3 738 ; N = 3 : 20 565, 50 326, impôt 2 851 (simulateur égal, ABSRE 13 710 et 20 565).
- **Lecture alternative** : abattement du seul enfant (6 855) : revenu imposable 64 036 pour N = 2.
- **Statut (2026-12-09, J51)** : **fermé** (R03, R03b) pour l'impôt et le RFR (RFR = revenu imposable après abattement).

### V208 — Case T ouverte par un enfant J, pas par un enfant N
- **Foyer fictif** : célibataire 0DA 1975, 1AJ 35 000, 0BT cochée, 0DJ 1 (R04) ; sans case T (R04b).
- **Lecture retenue** : T + J : 2 parts, impôt avant décote 913 (impôt 429) ; sans T : 1,5 part (impôt 1 356). Un enfant N seul ne l'ouvre pas : saisie refusée (« la case T suppose au moins un enfant »).
- **Lecture alternative** : case T ouverte par N.
- **Statut (2026-12-09, J51)** : **fermé** pour J (R04, R04b) ; N non éprouvé au simulateur (même lecture que SF p. 79).

### V209 — Veuf avec un enfant J : quotient conjugal maintenu
- **Foyer fictif** : veuf (V), 0DA 1975, 1AJ 35 000, 0DJ 1 (R07).
- **Lecture retenue** : 2,5 parts (1 + 0,5 + 1), impôt avant décote 275 (simulateur : NBPT 2,5).
- **Lecture alternative** : 1,5 part.
- **Statut (2026-12-09, J51)** : **fermé** (R07).

### V210 — Pension alimentaire perçue (1AO) par un enfant imposé seul
- **Foyer fictif** : célibataire 0DA 2004, 1AJ 8 000, 1AO 6 855 (R12b) ; 1AO 4 000 (R12c) ; 1AJ 24 000 et 1AO 6 855 (R13).
- **Lecture retenue** : catégorie pensions, abattement de 10 % comme 1AS (BOI-IR-BASE-20-30-20-20-20200529 § 270) : R12b : revenu net global 13 369, impôt avant décote 195, RFR 13 369 ; le moteur égale le simulateur sur ces montants.
- **Lecture alternative** : 1AO sans abattement : 7 200 + 6 855 = 14 055.
- **Prélèvement à la source (corrigé le 2026-12-09, fiche du verificateur-fiscal : CGI 204 C, 204 G 2-5°, BOI-IR-PAS-10-10-20-20230706 § 80, BOI-IR-PAS-20-20-10-20260407 § 10, 30, 60)** : champ distinct `RevenusPersonne.PensionsAlimentairesPercues` ; pour l'impôt, comme une pension (abattement de 10 %) ; dans le PAS, hors retenue (hors TSRASF et TSTAUXRAS), acompte d'impôt sur le net après abattement (R13 : 6 169 × 5,6 % / 12 = 29 € par mois, RASTSPEFM1), dénominateur F = retenue déclarée + net (R13 : 24 000 + 6 169 = 30 169, taux 5,6 %), aucun prélèvement social.
- **Statut (2026-12-09, J51)** : **fermé** (R12a, R12b, R12c, R13 égaux sur tous les champs). Cas dérivés ouverts : V218, V219, V220.

### V211 — Bornes d'âge du rattachement
- **Foyer fictif** : couple (0DA 1975, 0DB 1977), 1AJ 40 000, 1BJ 30 000, un enfant J né en 2003 ou 2004 ; étudiant né en 1999 ou 2000 ; né en 2007.
- **Lecture retenue** (brochure SF p. 82 ; CGI art. 6-3) : sans études nés de 2004 à 2006 (21 ans au plus au 1er janvier 2025 ; né en 2003 refusé) ; avec études nés de 2000 à 2006 (1999 refusé) ; né en 2007 : mineur, case F ; infirmité : célibataire refusé en J (case F ou G), marié ou chargé de famille rattachable à tout âge ; pour un couple, l'âge de l'un des deux suffit. Les golden J51 reposent sur un enfant né en 2004 (borne la plus ancienne).
- **Lecture alternative** : âge au 31 décembre de l'année des revenus.
- **Statut (2026-12-09, J51)** : **ouvert** : le simulateur n'a pas de champ d'âge en J et N, la borne ne peut pas être éprouvée ; lecture de la brochure seule.

### V212 — Abattement des personnes rattachées supérieur au revenu
- **Foyer fictif** : célibataire 0DA 1975, 1AJ 8 000, 0DN 4 (enfant marié, conjoint, deux petits-enfants), 1CJ 0.
- **Lecture retenue** : abattement 27 420 ramené au revenu net global restant (7 200) : revenu imposable 0, jamais négatif (plancher existant ; trace « ramené au revenu net global restant »).
- **Lecture alternative** : revenu déficitaire non reporté, ou abattement non limité (RFR négatif ramené à 0).
- **Statut (2026-12-09, J51)** : **ouvert** ; foyer fictif proposé au simulateur ; sans effet sur l'impôt (0 dans les deux lectures), possible effet sur le RFR.

### V213 — Petit-enfant en résidence alternée d'un enfant rattaché en case N
- **Foyer fictif** : couple, 1AJ 40 000, 1BJ 30 000, un enfant marié rattaché (0DN) dont un enfant en résidence alternée.
- **Lecture retenue** : refusé avec le motif « non pris en charge » (demi-abattement 6 855 / 2 : arrondi non établi).
- **Lecture alternative** : demi-abattement de 3 427,50 ou 3 428.
- **Statut (2026-12-09, J51)** : **hors périmètre** ; refus explicite du moteur.

### V214 — CDHR et personnes rattachées
- **Foyer fictif** : couple (0DA 1975, 0DB 1977), 1AJ 400 000, 1BJ 300 000, 0DJ 1.
- **Lecture retenue** : chaque personne rattachée (J : l'enfant ; N : l'enfant, son conjoint, leurs enfants) compte pour une personne à charge de la majoration de 1 500 € de la CDHR : le montant intermédiaire B (IMPCDHR) du simulateur égale le moteur en R01, R03, R03b (14 000 ; 15 500 ; 17 000 hors impôt).
- **Lecture alternative** : aucune majoration pour les rattachés.
- **Statut (2026-12-09, J51)** : **ouvert** : B est vérifié sous le seuil de la contribution, la contribution elle-même ne l'est pas (revenus de référence élevés non soumis).

### V215 — Enfant né le 1er janvier de l'année limite (21 ans pile)
- **Lecture retenue** : l'âge est lu à l'année de naissance près ; né en 2004 est rattachable (la brochure inclut « nés du 1.1.2004 »).
- **Lecture alternative** : exclure celui qui a 21 ans révolus au 1er janvier.
- **Statut (2026-12-09, J51)** : **ouvert** (même raison que V211).

### V216 — Taux individualisés du prélèvement à la source d'un couple avec revenus de personnes à charge ou rattachées
- **Foyer fictif** : couple (0DA 1975, 0DB 1977), 1AJ 40 000, 1BJ 30 000, 0DJ 1, 1CJ 8 000 (R02) ; R02b, R03, R03b, R14.
- **Règle (fiche du verificateur-fiscal du 2026-12-09 : CGI 204 M, 2 et 3, LEGIARTI000048806572 ; BOI-IR-PAS-20-20-20-20250507 § 30, § 60 et ses deux remarques, exemple 3 § 140)** : « les revenus des personnes à charge ou rattachées au sens de l'article 196, de l'article 196 A bis et de l'article 196 B sont considérés comme des revenus communs et retenus pour la moitié de leur montant ». Conjoint faible : base = revenus propres + ½ des revenus nets des personnes à charge et rattachées − ½ (charges + abattement 157 bis + abattement 196 B) ; B et C + ½ des mêmes revenus nets ; F + ½ des montants déclarés ; désignation du conjoint faible inchangée (personnes à charge exclues) ; autre conjoint inchangé.
- **Résultat** : R02 : 8,6 % et 4,9 % ; R14 : 11,9 % et 8,4 % ; R03 : 5,9 % et 3,2 % ; R03b : 5,1 % et 1,6 % (simulateur égal).
- **Statut (2026-12-09, J51)** : **fermé** (R02, R02b, R03, R03b, R14).

### V217 — Enfant mineur à charge avec revenus (1CJ) chez un couple : même règle des revenus communs retenus pour moitié (défaut antérieur à J51)
- **Foyer fictif** : couple, 1AJ 40 000, 1BJ 30 000, 0CF 1, 1CJ 8 000 (mêmes montants que R02, enfant mineur au lieu d'un rattaché J).
- **Lecture retenue** : la règle de V216 vaut pour les personnes à charge au sens de l'art. 196 : taux 8,6 % et 4,9 % (test `TauxIndividualiseRevenusCommunsTests`) ; avant correction, le moteur excluait ces revenus du calcul du conjoint faible (9,5 % et 3,7 %).
- **Lecture alternative** : revenus des personnes à charge exclus du conjoint faible (comportement antérieur).
- **Statut (2026-12-09, J51)** : **fermé par R02 et R03** (équivalents pour un rattaché) ; défaut antérieur, millésime publié : correction tracée au CHANGELOG fiscal, D61. Aucun golden existant n'en est modifié (suite complète verte).

### V218 — 1AO chez un couple : revenu personnel du bénéficiaire dans les taux individualisés
- **Foyer fictif** : couple, 1AJ 15 000, 1BJ 5 000, pension perçue 12 000 par le déclarant 2 (colonne 1BO).
- **Lecture retenue** : revenu personnel du bénéficiaire, net après abattement, dans ses revenus propres (désignation du conjoint faible : le déclarant 1 passe faible) et dans F propre pour son montant net.
- **Lecture alternative** : revenu commun, retenu pour moitié.
- **Statut (2026-12-09, J51)** : **ouvert** (aucun golden de couple avec 1AO).

### V219 — Plafond de l'abattement de 10 % du foyer atteint avec une pension alimentaire perçue
- **Foyer fictif** : célibataire, 1AS 20 000, 1AO 30 000 (abattement individuel 5 000 > plafond 4 439).
- **Lecture retenue** : refus avec le motif « cas non pris en charge » (ventilation du plafond entre 1AO et pensions non établie) ; avec 1AS et 1AO chez une même personne sous le plafond, l'abattement individuel est réparti au prorata des montants (non sourcé).
- **Lecture alternative** : ventilation proportionnelle du plafond.
- **Statut (2026-12-09, J51)** : **ouvert**, refus explicite.

### V220 — Prélèvements sociaux sur une pension alimentaire perçue
- **Lecture retenue** : aucun (golden R13 : prélèvements sociaux 0) ; non sourcé par le code de la sécurité sociale.
- **Lecture alternative** : prélèvements sociaux comme un revenu du patrimoine.
- **Statut (2026-12-09, J51)** : **ouvert** ; arrondi d'une moitié impaire des revenus communs (V216) laissé en decimal sans arrondi intermédiaire, non établi.

### V221 — Ancien combattant (case W) avec un enfant rattaché J ou N : refusé
- **Source** : brochure IR 2026, « Situation du foyer » p. 77 et 79 (cases W et G exclues « si vous avez des enfants à charge ou rattachés ») ; fiche du verificateur-fiscal du 2026-12-09, règle R10 ; CGI art. 195-1 f.
- **Foyer fictif** : célibataire, 0DA 1940, 1AS 20 000, case W cochée, 0DJ 1 (ou 0DN 2).
- **Lecture retenue** : saisie refusée avec motif (ancien combattant exclu avec un enfant à charge ou rattaché) : J dans `SituationFoyer`, N dans `Foyer`.
- **Lecture alternative** : si le simulateur accepte la saisie W avec 0DJ, la demi-part de l'ancien combattant s'ajouterait à celle de l'enfant J.
- **Statut (2026-12-09, J51)** : **sourcé, non soumis au simulateur**.
- **Test** : `RattachementTests.Ancien_combattant_celibataire_avec_un_enfant_J_est_refuse`, `…_N_est_refuse`.

### V222 — Enfant marié ou pacsé imposé seul : pension perçue portée par le déclarant 1 (optimiseur, J51 passe B)
- **Foyer fictif** : couple d'enfants (enfant né en 2004 et conjoint né en 2003), 1AJ 8 000 (enfant), 1BJ 3 000 (conjoint), pension perçue 13 710 saisie en 1AO du déclarant 1 ; parents : couple, 1AJ 40 000, 1BJ 30 000, 6EL 13 710 avec plafond doublé.
- **Lecture retenue** : la pension perçue est portée par le déclarant 1 de l'enfant (l'impôt du couple est le même quelle que soit la personne qui la perçoit ; seuls les taux individualisés du prélèvement à la source, hors total payé, peuvent différer : voir V218).
- **Lecture alternative** : pension portée par le conjoint, ou répartie par moitié.
- **Statut (2026-12-09, J51 passe B)** : **ouvert** ; sans effet sur le total payé comparé (impôt du couple identique).
- **Test** : `ComparaisonRattachementTests.Enfant_marie__foyer_propre_en_couple_pension_percue_portee_par_le_declarant_1_…`.

### V223 — Enfant célibataire chargé de famille imposé seul : case T et enfants à charge exclusive (optimiseur, J51 passe B)
- **Foyer fictif** : enfant né en 2004, célibataire, 2 enfants à charge exclusive, 1AJ 30 000, pension perçue 13 710 (1AO) ; situation C.
- **Lecture retenue** : case T cochée (parent isolé), 2 enfants à charge exclusive : total payé 754 (calcul du moteur, pas un résultat officiel).
- **Lecture alternative** : sans case T : total payé 1 681.
- **Statut (2026-12-09, J51 passe B)** : **ouvert**, non soumis au simulateur ; les conditions de la case T (vivre seul, enfants à sa charge exclusive) sont supposées remplies par l'enfant.
- **Test** : `ComparaisonRattachementTests.Enfant_charge_de_famille__foyer_propre_celibataire_case_T_…`.

### V224 — Forfait d'hébergement d'un enfant majeur : année entière, sans prorata mensuel (optimiseur, J51 passe B)
- **Source** : brochure IR 2026, « Charges déductibles » p. 228 ; BOFiP BOI-IR-BASE-20-30-20-20-20200529 § 220-250 (forfait de 4 075 €, doublé si l'enfant est marié ou pacsé) ; le prorata au nombre de mois n'est pas modélisé (hypothèse année entière).
- **Foyer fictif** : parents 1AJ 40 000 et 1BJ 30 000 ; enfant né en 2004, 1AJ 30 000.
- **Lecture retenue** : forfait de 4 075 pour l'année entière : parents 3 930, enfant 2 290, total 6 220 (calcul du moteur, pas un résultat officiel).
- **Lecture alternative** : enfant hébergé 6 mois, forfait proratisé (2 037,50 arrondi à 2 038 ; règle d'arrondi non établie) : parents 4 497, enfant 1 816, total 6 313.
- **Statut (2026-12-09, J51 passe B)** : **ouvert** ; hypothèse facultative de l'optimiseur, nommée « hypothèse : forfait d'hébergement ». Le doublement du forfait pour un enfant marié ou pacsé est borné par le plafond de pension du moteur (13 710 seulement si le parent participe seul à l'entretien du ménage).
- **Doublement pour un enfant célibataire chargé de famille : non établi.** Lecture retenue : forfait non doublé (la brochure p. 228 ne vise que « marié ou pacsé » ; `ParametresRattachement.ForfaitHebergement`). Lecture alternative : doublé par analogie avec le plafond de pension (BOFiP BOI-IR-BASE-20-30-20-20-20200529 § 170).
- **Test** : `ComparaisonRattachementTests.Hypothese_forfait_d_hebergement__…`, `Le_forfait_est_double_pour_un_enfant_marie_ou_pacse_…`.

### V221 — Ajout daté (2026-12-09, J52) : requalification
- **Statut** : **fermé (2026-12-09, J52) : soumis au simulateur, le refus est remplacé par le calcul.** Jeu `tools/simulateur/foyers/reprise-j52-casew.json` (10 foyers fictifs, personne seule née en 1940, 1AS 60 000), golden `simulateur-j52w-*`.
- **Lecture retenue (nouvelle)** : le foyer est accepté ; la case W est sans effet (ni demi-part, ni réduction complémentaire) avec un enfant F, H ou J (W1b, W2b, W4b : même résultat que le témoin sans W) ; W seul : 1,5 part, RECOMP 1 641, impôt 6 324 (W0b). La lecture initiale (« saisie refusée ») est abandonnée : le simulateur ne refuse pas, la brochure p. 79 exclut la demi-part, non le foyer.
- **Test** : `RattachementTests.Ancien_combattant_celibataire_avec_un_enfant_F_H_ou_J_est_accepte_sans_demi_part_ni_reduction`, `SituationFoyerTests.Ancien_combattant_seul_avec_enfant_a_charge_accepte_sans_effet_sur_la_demi_part`, `GoldenCampagneJ52CaseWTests`.

### V225 — Case W avec un enfant marié rattaché (N) seul : demi-part accordée (simulateur) contre BOFiP § 420
- **Source** : simulateur officiel 2026, cas W3b, consulté le 2026-12-09 ; BOFiP BOI-IR-LIQ-10-10-10-20-20140502 § 420 (les personnes rattachées de la case N « ont la qualité d'enfant à charge mais n'ouvrent pas droit à une majoration du quotient familial »).
- **Foyer fictif W3b** : célibataire, 0DA 1940, 1AS 60 000, 0AW cochée, 0DN 2.
- **Lecture retenue** : le simulateur : demi-part W et réduction complémentaire accordées (1,5 part, RECOMP 1 162), impôt 2 690.
- **Lecture alternative** : BOFiP § 420 : l'enfant marié rattaché est un enfant à charge, W sans effet (1 part) : impôt 5 659 (témoin sans W).
- **Statut (2026-12-09, J52)** : **vérifié au simulateur, divergence doctrinale consignée D61** (le moteur suit le simulateur).
- **Test** : `RattachementTests.Ancien_combattant_celibataire_avec_un_enfant_marie_N_seul_a_la_demi_part_et_la_reduction_complementaire`, golden `simulateur-j52w-W3b.json`.

### V226 — Taux individualisé du prélèvement à la source : impôt du conjoint inférieur au seuil de 61 € ramené à 0 avant le calcul du taux (J52, passe 2b)
- **Source** : aucun texte ; simulateur officiel des revenus 2024 (cas ATA 1BJ 19 166 : impôt calculé du conjoint faible 30 €, taux 0,0 ; ATB 1BJ 19 443 : impôt 70 €, taux 0,4 ; ATC) et des revenus 2025 (cas BTA25 1BJ 19 336 : taux 0,0), consultés le 2026-12-09 ; golden `simulateur-j52-ATA`, `ATB`, `ATC`, `AT04`, `simulateur-j52d-BTA25`. Constat de passe 2b sur `AT04` (moteur 0,1 contre 0,0).
- **Foyers fictifs** : ATA M, 1AJ 40 000, 1BJ 19 166 ; ATB 1BJ 19 443 ; BTA25 (2025) 1AJ 40 000, 1BJ 19 336.
- **Lecture retenue** : l'impôt (après décote) du conjoint faible, inférieur au seuil de mise en recouvrement de 61 € (`seuilMiseEnRecouvrement`, même seuil que pour le taux de foyer, D22), est ramené à 0 avant le calcul de son taux ; le taux de l'autre conjoint s'en déduit.
- **Lecture alternative** : aucun seuil sur l'impôt du conjoint (lecture antérieure : taux 0,1 pour 26 € dans `AT04`).
- **Statut (2026-12-09, J52)** : **constaté au simulateur 2024 et 2026, sans texte** ; moteur aligné pour les deux millésimes.
- **Test** : `GoldenMillesime2024Tests` (ATA, ATB, ATC, AT04), `GoldenCampagneJ52DivergencesTests` (BTA25).

### V227 — Location meublée, revenus 2024 : cumul des seuils de 188 700 € (chambres d'hôtes et tourisme classé) et de 77 700 € (cas général) non modélisé (J52, passe 2a)
- **Source** : CGI art. 50-0 dans sa rédaction antérieure à la loi n° 2023-1322 (LEGIARTI000047622490) ; loi n° 2024-1039 art. 7 III ; BOI-BIC-CHAMP-40-20 § 55.
- **Lecture retenue** : deux alertes indépendantes, par personne (recettes classées au-delà de 188 700 € ; recettes hors classées au-delà de 77 700 €), sans effet de calcul ; le cumul des deux seuils (recettes totales plafonnées) n'est pas modélisé.
- **Lecture alternative** : alerte sur un seuil combiné.
- **Statut (2026-12-09, J52)** : **ouvert** (alerte seule, aucun effet sur l'impôt ; aucun golden ne dépasse un seuil en 2024).
- **Test** : `Millesime2024Tests` (alertes de la location meublée).
- **Ajout daté (2026-12-09, J53 étape 0)** : la mention « aucun golden ne dépasse un seuil en 2024 » du statut est inexacte : `AL04` (5ND 80 000, 5OD 16 000) dépasse le seuil de 77 700 € du cas général ; le simulateur des revenus 2024 conserve l'abattement (alerte seule, conforme à la lecture retenue). Aucun golden ne dépasse le seuil de 188 700 € ni les deux seuils à la fois : le cumul reste non vérifié ; statut inchangé (**ouvert**).

### V228 — Seuil de 12 € du solde à payer : assiette = total net impôt + prélèvements sociaux après PAS, acomptes, crédits et avance 8EA (J52, passe 2b)
- **Source** : seuil : CGI art. 1657, 2 (LEGIARTI000051219510) ; BOFiP BOI-IR-LIQ-20-20-40 § 60 (version du 04/07/2018), citation reçue du verificateur-fiscal (fiche non conservée dans `~/bofip/j52`) : « Si le montant des cotisations d'impôts directs perçues au profit du budget de l'État est supérieur ou égal au seuil de recouvrement, avant imputation des crédits d'impôt, mais devient inférieur à ce seuil après cette imputation, ce montant est mis en recouvrement sous réserve qu'il excède le montant indiqué au 2 de l'article 1657 du CGI, soit 12 € ». Assiette : simulateur officiel des revenus 2024 (consulté le 2026-12-09) et 2025.
- **Foyers fictifs** (cases ; C, 0DA 1980, 1AJ 30 000, impôt 1 588 en 2024) : AS7a 8HV 1 582 (reste 6) ; AS12a 7DB 3 164 (crédit, reste 6) ; AS12b 4BE 1 000, 8HV 1 693 (IR net 6 + PS 121 = 127) ; AS12c 8HV 1 709 (IR net −10 + PS 121 = 111) ; AS12d 8HV 1 588, 8EA 6 ; AS12e 4BE 1 000, 8HV 1 699, 8HW 115 (IR net 0, PS net 6) ; AS12f 8HV 1 577 (reste 11) ; AS12g 8HV 1 576 (reste 12) ; BS7 (2025) 1AJ 30 000, 8HV 1 558 (impôt 1 564, reste 6).
- **Lecture retenue** : le seuil porte sur le total net (impôt + prélèvements sociaux, après PAS, acomptes, crédits et avance 8EA, après compensation) strictement compris entre 0 et 12 € : non recouvré (`IINET` 0, solde de l'impôt `NAPTIRNET` inchangé) ; 11 € → 0, 12 € → 12 ; restitutions sans seuil (S7b : 6 € remboursés).
- **Lectures alternatives** : seuil sur l'impôt seul, sans les prélèvements sociaux (infirmée : AS12b donne 127 pour un IR net de 6) ; seuil par article de rôle (cf. V133).
- **Statut (2026-12-09, J52)** : **seuil sourcé (CGI art. 1657, 2 ; BOI-IR-LIQ-20-20-40 § 60), assiette constatée au simulateur 2024 et 2026.**
- **Test** : `SeuilRecouvrementSoldeTests`, `RecouvrementParametresTests`, golden `simulateur-j52-AS7a`, `AS12a` à `AS12g`, `simulateur-j52d-BS7`.

### V228 — Ajout daté (2026-12-09, J52, passe 2b) : lecture alternative et source conservée
- **Lecture alternative écartée** : 12 € exactement non recouvré (BOFiP § 60 : « sous réserve qu'il excède … 12 € »). **Infirmée par AS12g** (simulateur des revenus 2024 : reste net 12 €, `IINET` 12) ; la lecture retenue est conforme au CGI art. 1657, 2 (« inférieur à 12 € ») et au simulateur.
- **Source** : la mention « fiche non conservée dans `~/bofip/j52` » est corrigée : la fiche est conservée hors dépôt, BOI-IR-LIQ-20-20-40-20180704 (`/home/impotsource/bofip/j52/ir/BOI-IR-LIQ-20-20-40.txt`).

### V229 — Colonnes de la grille de l'avis de taxe foncière lues par l'abscisse de début du nombre : intervalles [84 ; 150[, [150 ; 217[, [217 ; 284[, [284 ; 351[, [351 ; 418[, [418 ; 485[, total [485 ; 552[ (J53, étape 1)
- **Décision d'origine** : D57 (ajout du 2026-12-09), D53 ; empreinte anonymisée du PDF officiel réel de l'avis (2026-12-09), mise en page seulement.
- **Doute** : les nombres du PDF réel commencent vers 115, 182, 249, 316, 383, 450 et 517 (pas régulier d'environ 67 points) ; les intervalles sont-ils les mêmes sur tout avis (autre commune, nombre à plus de chiffres, nombres alignés à droite) ? L'abscisse de **début** du nombre est-elle stable quand le nombre est plus long ?
- **Foyer fictif** : avis fictif, une seule collectivité servie par colonne ; base 1 250 en commune (115 ; début du nombre 118), syndicat (183), intercommunalité (249), ordures ménagères (382), GEMAPI (448) ; taux 23,45 ; 0,64 ; 11,10 ; 5,30 ; 0,80 ; cotisations 293, 8, 139, 66, 10 (total 516), frais 36, impôt 552.
- **Lecture retenue** : début du nombre dans l'intervalle de la colonne ; à 3 points ou moins d'une frontière : ambigu pour les deux colonnes, aucune n'est choisie ; hors des colonnes : jamais attribué (valeur « à vérifier »).
- **Lecture alternative** : attribution par le centre du nombre (comme la version 1, D38) ; intervalles à déduire des en-têtes (absents du PDF réel).
- **Statut (2026-12-09, J53)** : **ouvert** (à confirmer sur un second avis réel, nombres à six chiffres compris) ; aucun effet sur un montant d'impôt (valeurs « à vérifier » proposées à l'écran).
- **Test** : `LectureAvisTaxeFonciereSansIntituleTests.Un_nombre_a_moins_de_trois_points_d_une_frontiere_est_ambigu_et_un_nombre_au_dela_est_attribue`, `DescripteurAvisTaxeFonciereVersion2Tests.La_grille_declare_sept_colonnes_contigues_en_decimal_avec_le_total_en_dernier_et_une_marge_de_3_points`.

### V230 — Quatrième emplacement de la grille (vers 316) vide sur l'avis réel : lu comme « Taxes spéciales » sans valeur ; une colonne vide ne décale jamais les suivantes (J53, étape 1)
- **Décision d'origine** : D57 (ajout du 2026-12-09), ordre des colonnes transcrit par Broly le 2026-12-08 (commune, syndicat de communes, intercommunalité, taxes spéciales, ordures ménagères, GEMAPI, total).
- **Doute** : le quatrième emplacement est-il toujours « Taxes spéciales » (jamais un autre) ? Une colonne servie ailleurs (syndicat vide) laisse-t-elle les autres à leur abscisse ?
- **Foyer fictif** : celui de V229 ; variante : syndicat vide (aucun nombre à 180-188) : intercommunalité reste à 249, ordures ménagères à 382.
- **Lecture retenue** : attribution par position ; emplacement vide : « sans valeur, sans erreur » ; jamais de décalage.
- **Lecture alternative** : attribution par rang (infirmée par principe : un décalage ferait lire une collectivité pour une autre).
- **Statut (2026-12-09, J53)** : **ouvert** (la correspondance emplacement ↔ collectivité repose sur l'ordre transcrit, pas sur un intitulé lisible).
- **Test** : `Une_colonne_vide_ne_decale_jamais_les_suivantes`, `Le_quatrieme_emplacement_est_lu_s_il_est_servi`, `La_colonne_vide_est_sans_valeur_et_sans_erreur`.

### V231 — Ordre vertical des rangées de la grille : taux de l'année précédente, taux de l'année, adresse, bases, cotisations, comparatif de trois rangées (J53, étape 1)
- **Décision d'origine** : D57 (ajout du 2026-12-09) ; empreinte (taux 2025 puis 2026 à 14 points d'écart, adresse, base, cotisation, puis cotisation 2025, 2026, variation).
- **Doute** : l'ordre est-il le même sur tous les avis ? Un avis à plusieurs biens répète-t-il bien (adresse, bases, cotisations) avant le comparatif ? Le comparatif compte-t-il toujours trois rangées ? Les rangées de taux sont-elles toujours les deux seules rangées de nombres à virgule consécutives suivies de l'adresse ?
- **Foyer fictif** : celui de V229 ; variante à deux biens (second bien : base 800, cotisation 188).
- **Lecture retenue** : deux rangées de taux (nombres à virgule, sans lettre) puis une ligne à lettres ; blocs (adresse, bases, cotisations) ; trois rangées de comparatif ; toute autre suite : grille illisible, rien n'est deviné ; plusieurs biens avec valeurs : refus ; bien sans valeur : ignoré.
- **Lecture alternative** : repérer les rangées par un intitulé (absent du PDF réel) ; lire les rangées par leur rang dans la page.
- **Statut (2026-12-09, J53)** : **ouvert**.
- **Test** : `Un_avis_a_plusieurs_biens_est_refuse_avec_le_motif_exact`, `Un_second_bien_sans_valeur_est_ignore`, `Une_page_1_d_avis_sans_grille_n_est_pas_un_avis_lisible`.

### V232 — Frais de gestion et « Montant de votre impôt » : les deux nombres isolés de la colonne du total sous le comparatif (J53, étape 1)
- **Décision d'origine** : D57 (ajout du 2026-12-09) ; empreinte (nombres seuls vers 524, puis 521, sous une phrase de gauche).
- **Doute** : y a-t-il toujours exactement deux nombres isolés dans cette colonne sous le comparatif (premier = frais, second = montant de l'impôt) ? Les lignes de dégrèvement, si elles existent, y impriment-elles un nombre (alors l'un et l'autre ne seraient plus lus) ?
- **Foyer fictif** : frais 36, impôt 552 (cotisations 516) ; phrase piège « … transfert de taxe foncière de 2 345 € … » à gauche.
- **Lecture retenue** : deux nombres exactement, sans mot à moins de 15 points à leur gauche ; sinon aucun des deux n'est lu (valeur absente) ; jamais le montant de la phrase.
- **Lecture alternative** : lire le dernier nombre de la colonne comme montant de l'impôt quel que soit leur nombre.
- **Statut (2026-12-09, J53)** : **ouvert**.
- **Test** : `Faute_de_deux_nombres_isoles_sous_la_grille_les_frais_et_le_montant_de_l_impot_ne_sont_pas_lus`, `Les_pieges_de_la_page_1_et_de_la_phrase_de_la_page_2_ne_sont_jamais_lus`.

### V233 — Identité de l'avis lue dans le texte de la page 1 (« taxes foncières », « à payer », « montant de votre impôt »), millésime lu dans la date « Date … : jj/mm/aaaa » (J53, étape 1)
- **Décision d'origine** : D57 (ajout du 2026-12-09), D59 / V190 (partie lisible d'un libellé à mot masqué).
- **Doute** : les trois repères sont-ils présents sur toute page 1 d'avis 2026 ? La première ligne « Date … : jj/mm/aaaa » de la page est-elle bien la date limite de paiement (année 2026) ? Un avis d'une autre année porte-t-il une autre année dans cette date ?
- **Foyer fictif** : date limite de paiement 15/10/2026 ; variante 15/10/2025 (refus qui cite 2025).
- **Lecture retenue** : voir D57 ; la phrase de compensation de la taxe d'habitation de la page 2 n'est pas un repère (présence non établie sur tous les avis).
- **Lecture alternative** : année lue dans un intitulé « Taxes foncières AAAA » (absent du PDF réel) ; repère « taxe d'habitation » en page 2.
- **Statut (2026-12-09, J53)** : **ouvert**.
- **Test** : `Avis_sans_intitule_dans_la_couche_texte_est_reconnu`, `Une_autre_annee_est_refusee_par_une_phrase_qui_cite_l_annee_lue`, `Une_annee_illisible_est_refusee`.
- **Ajout daté (2026-12-09, J53 étape 1, après revue)** : avec l'ancrage sous « à payer » (D57, ajout du même jour), une date sur la même ligne que « à payer » ou au-dessus n'est pas lue (refus « année illisible », échec fermé) ; une ligne « Date » leurre placée **entre** « à payer » et la date limite décide du millésime : refus si son année diffère de 2026, acceptation à tort d'un avis d'une autre année seulement si le leurre porte 2026 (non testé : aucun avis réel connu ne porte une telle ligne).

### V234 — Proposition par défaut d'un avis lu par positions : cotisations + frais de gestion = montant de votre impôt (égalité stricte), montant à payer = montant de l'impôt ; sinon non cochée (J53, étape 1)
- **Décision d'origine** : D57 (ajout du 2026-12-09), charte C5 / C7 (une phrase qui dit quoi faire).
- **Doute** : le montant de votre impôt est-il toujours la somme des cotisations et des frais de gestion (avant tout dégrèvement) ? Le montant à payer est-il toujours égal au montant de l'impôt (sinon la valeur n'est jamais cochée) ?
- **Foyer fictif** : cotisations 293 + 8 + 139 + 66 + 10 = 516, frais 36, impôt 552, à payer 552 ; variantes : impôt 560 (non coché), à payer 500 (non coché).
- **Lecture retenue** : contrôle en échec ou non évaluable : valeur montrée, non cochée, raison et geste (« vérifiez sur l'avis, puis cochez la valeur ou saisissez-la à la main ») ; égalité stricte en euros.
- **Lecture alternative** : proposer les valeurs « à vérifier » cochées (comportement de la version 1) ; tolérer un écart d'arrondi.
- **Statut (2026-12-09, J53)** : **ouvert** ; aucun effet sur un montant d'impôt.
- **Test** : `Un_montant_de_l_impot_different_des_cotisations_et_des_frais_est_montre_sans_etre_propose`, `Un_montant_a_payer_different_du_montant_de_l_impot_n_est_pas_propose`, `La_relecture_coche_ce_qui_est_propose_et_laisse_decoche_ce_qui_ne_l_est_pas`.

### V235 — Glyphes sans correspondance Unicode d'un bloc de la page 1 : comptés et signalés sans refus s'ils ne touchent aucune ligne lue (J53, étape 1)
- **Décision d'origine** : D55 (ajout du 2026-12-09), D57 (ajout du 2026-12-09).
- **Doute** : le bloc de quatre lignes de la page 1 réelle (police sans ToUnicode, 25 glyphes non résolus) est-il toujours à l'écart des lignes « à payer », de son montant et de la date ? La bande de 30 points sous « à payer » (comptée lue) ne touche-t-elle jamais ce bloc ?
- **Foyer fictif** : bloc de quatre lignes à droite de la ligne « (C) : nombre », y 646 à 622 ; variantes : glyphe sur la ligne de la date (refus), montant à payer aux glyphes non résolus (refus), glyphe sur la page 2 (refus).
- **Lecture retenue** : voir D55 (ajout du 2026-12-09).
- **Lecture alternative** : refuser tout avis dont une page porte un glyphe non résolu (comportement de D55 d'origine : l'avis réel serait refusé).
- **Statut (2026-12-09, J53)** : **ouvert**.
- **Test** : `Les_glyphes_non_resolus_hors_des_lignes_lues_sont_comptes_et_signales_sans_refus`, `Un_glyphe_non_resolu_sur_la_ligne_de_la_date_fait_refuser_l_avis`, `Un_montant_a_payer_aux_glyphes_non_resolus_fait_refuser_l_avis_et_n_est_jamais_une_valeur`, `Un_glyphe_non_resolu_sur_la_grille_fait_refuser_l_avis`.

#### Ajout du 2026-12-09 (J53, étape 1, retouche après revue) : V233 et V235
- **V233, lecture de la page de l'avis non vérifiée contre le bâti seul** : la version 2 ne vérifie plus « Propriétés bâties » (absent du texte réel). **Doute** : un avis de propriétés non bâties 2026 de même mise en page (mêmes repères « taxes foncières », « à payer », « montant de votre impôt », grille de sept emplacements) serait lu comme du bâti. **Lecture retenue** : acceptée, chaque valeur reste « à vérifier » et non cochée si un contrôle de cohérence échoue ; **lecture alternative** : exiger un repère propre au bâti (aucun n'est présent dans la couche texte réelle). **Statut** : ouvert. Aucune contrainte d'ordre ni de proximité entre la page de l'avis et la page de la grille (les deux sont retenues séparément par leurs repères) : un PDF dont les pages seraient permutées serait lu de même ; **statut** : ouvert.
- **V233, millésime** : la date est désormais ancrée par « apres » = « à payer » : seules les lignes situées plus bas que la ligne la plus haute portant « à payer » sont cherchées, la première ligne « Date » de cette zone décide. Une ligne « Date … : jj/mm/aaaa » d'une autre année placée plus haut est ignorée ; limite : un leurre placé entre « à payer » et la vraie date l'emporterait (refus du millésime, échec fermé). Foyer fictif : ligne leurre « Date de référence : 01/01/2025 » au-dessus de « à payer ». Test : `Une_ligne_date_leurre_d_une_autre_annee_placee_plus_haut_ne_fait_pas_refuser_l_avis`.
- **V235, état exact du mot devant « à payer »** : sur l'empreinte du vrai avis, le mot qui précède « à payer » est un **X, mot lisible masqué par l'anonymisation** (non admis au vocabulaire, non deviné), et **non** un glyphe non résolu ; seules quatre lignes vers x = 286, y = 646 à 622 sortent en « ? ». Lecture retenue : le synonyme « à payer » ne dépend d'aucun mot précédent ; si la ligne du libellé portait un glyphe non résolu, l'avis est refusé (GlyphesIllisibles, échec fermé). Tests : `Le_mot_qui_precede_a_payer_est_quelconque_et_le_montant_est_lu`, `Un_glyphe_non_resolu_sur_la_ligne_du_libelle_a_payer_fait_refuser_l_avis`. Statut : ouvert.
- **V232, nombres isolés** : un nombre parasite isolé dans la colonne du total (sans mot à moins de 15 points à gauche) porte à trois les nombres isolés : frais de gestion et montant de l'impôt ne sont pas lus (motif « plus de deux nombres isolés… »), le montant à payer l'est. Un nombre collé à un mot à gauche (moins de 15 points) n'est pas isolé. Tests : `Un_nombre_parasite_isole_dans_la_colonne_du_total_fait_que_les_frais_et_l_impot_ne_sont_pas_lus`, `Un_nombre_colle_a_un_mot_a_gauche_dans_la_colonne_du_total_n_est_pas_isole`. Statut : ouvert.
- **V230/V231, frontières et hors grille** : frontière inclusive à exactement 3 points (ambigu), attribué à 3,01 points ; nombre de six chiffres lu par son début : reste dans sa colonne ; un nombre hors des colonnes sur une rangée dont la cellule est vide porte aussi le motif « nombre hors grille ». Statut : ouvert.
- **Ajout daté (2026-12-09, J53 étape 1, après revue)** : le motif « nombre hors des colonnes » est compté par rangée : un nombre hors des colonnes met le motif sur toutes les cellules de sa rangée (vides ou lues) ; prudent, sans effet sur les valeurs, peut-être bruyant sur un avis réel (à observer à la contre-recette).

### Cas de J53 étape 2a (création des immobilisations à l'import de la liasse, 2026-12-09)

### V236 — Création du terrain et de la construction sur un logement neuf depuis la 2033-C, sans date ni durée (J53, étape 2a)
- **Décision d'origine** : D59 (ajout du 2026-12-09), D60 point 5 (arbitrage de Broly), fiche du verificateur-fiscal du 2026-12-09.
- **Doute** : sur un logement sans immobilisation, une valeur de la 2033-C (420 terrain, 430 construction) peut-elle devenir une immobilisation créée sans date de mise en service ni durée, que l'utilisateur complète ensuite, sans changer le résultat par rapport à la même saisie faite à la main ?
- **Foyer fictif G4** (case « Créer le terrain » et case « Créer la construction » cochées) : 420 = 18 000, 430 = 72 000, 432 = 434 = 0, 520 = 3 960, 522 = 1 440, 524 = 0, 526 = 5 400, 510 = 540 = 560 = 0, 570 = 3 960 ; une fois saisis la mise en service du 01/04/2022 et la durée de 50 ans : résultat 3 240 (5NA), écart de contrôle du cumul 4,93 € (liasse sans centimes).
- **Lecture retenue** : immobilisations créées au clic sur « Appliquer » seulement (cases jamais cochées par défaut), libellés « Terrain » et « Constructions », valeur lue, **rien d'autre** (ni date, ni durée, ni composants) ; la saisie du module est incomplète tant que date et durée sont vides, et l'écran le dit.
- **Lecture alternative** : aucune création ; l'utilisateur crée les immobilisations à la main puis relance l'import : même résultat après saisie manuelle (le fichier du foyer est identique, test d'équivalence).
- **Statut (2026-12-09, J53)** : ouvert ; aucun effet sur un montant d'impôt (aucun calcul nouveau).
- **Test** : `Appliquer_avec_les_deux_cases_cree_le_logement_le_terrain_et_la_construction_sans_date_ni_duree_et_le_module_dit_ce_qui_manque`, `Le_fichier_du_foyer_apres_import_avec_creation_est_identique_a_la_meme_saisie_faite_a_la_main` (`ImportLiasseCreationImmobilisationsTests`).
- **Ajout daté (2026-12-09, J53 étape 2a, retouche après revue)** : (a) la reprise du cumul 570 (V239 : motif « à vérifier » sur 495, 500, 530, 550, 510, 512) est évaluée sur les immobilisations **existantes** du logement ; les brouillons à créer ne comptent pas (le motif « terrain et construction seulement » ne voit pas un terrain ou une construction qui ne sera créé qu'à « Appliquer ») ; (b) « sera créée » = case cochée **et** ligne de valeur retenue (420 pour le terrain, 430 pour la construction) : une case cochée dont la ligne est décochée ne crée rien et n'affiche ni phrase « à compléter » ni effet « Tant que ces champs sont vides » ; la dotation 522 d'une construction à créer n'est cochable que si la case est cochée et la ligne 430 retenue ; (c) chiffres de V236 et V237 vérifiés contre la fixture `LiasseFictive` (420 = 18 000, 430 = 72 000, 436 = 72 000, 520 = 3 960, 522 = 1 440, 526 = 5 400, 570 = 3 960) : concordants, aucune correction.

### V237 — Dotation 522 d'une construction créée dont la date de mise en service est inconnue (J53, étape 2a)
- **Décision d'origine** : D59 (ajout du 2026-12-09, point 4) ; D46 (la durée n'est jamais écrite par l'import).
- **Doute** : sans date de mise en service, la dotation 522 d'une construction créée peut-elle être proposée comme « dotation d'une année pleine » ?
- **Foyer fictif G4** : construction créée ; 520 = 3 960 > 0, 526 = 5 400 < 436 = 72 000, 432 = 434 = 524 = 0 : 522 = 1 440 proposée ; variantes : 520 = 0, 526 = 80 000, 524 = 700 : non proposée.
- **Lecture retenue** : proposée **non cochée**, « à vérifier », seulement si 520 > 0 (amortissements au début de l'exercice : mise en service antérieure), 526 < 436, 432 = 434 = 524 = 0 ; elle ouvre « Je n'ai pas la durée » (jamais la durée) et n'est pas enregistrée tant que « Utiliser cette durée » n'est pas cliqué ; sinon non proposée avec le motif « la date de mise en service de la construction créée n'est pas connue… ».
- **Lecture alternative** : ne jamais proposer 522 sur une construction créée.
- **Statut (2026-12-09, J53)** : ouvert ; aucun effet sur un montant d'impôt.
- **Test** : `La_dotation_d_une_construction_creee_ecrite_sur_demande_ouvre_Je_n_ai_pas_la_duree_sans_inventer_la_duree`, `La_dotation_d_une_construction_creee_n_est_pas_proposee_et_dit_que_la_date_est_inconnue`, `Cocher_les_cases_rend_les_lignes_420_et_430_cochables_et_cochees_et_la_dotation_proposee_non_cochee`.

### V238 — Augmentations 432 non nulles : dotation 522 non proposée (J53, étape 2a)
- **Décision d'origine** : D56 (ajout du 2026-12-09) ; fiche du verificateur-fiscal du 2026-12-09.
- **Doute** : si la valeur brute des constructions a augmenté en cours d'exercice (432 ≠ 0), la dotation 522 est-elle encore une dotation d'année pleine reliée à une seule durée ?
- **Foyer fictif** : G4 avec 430 = 72 000, 432 = 10 120 (augmentation en cours d'exercice, amortie sur 20 ans : 506 de dotation), 434 = 0, 436 = 82 120, 520 = 3 960, 522 = 1 440 + 506 = 1 946.
- **Lecture retenue** : rien n'est proposé (432 non nul ou non lu : « Dotation non proposée : la ligne 432… ») ; la durée se saisit à la main.
- **Lecture alternative** : 522 proposée « à vérifier » ; une durée de 37 ans (72 000 / 1 946 ≈ 37,0) serait déduite au lieu des 50 ans de la construction d'origine (72 000 / 1 440), la dotation mêlant deux durées.
- **Statut (2026-12-09, J53)** : ouvert ; défaut de J37 corrigé (432 n'était pas contrôlé), aucun effet sur un montant d'impôt.
- **Test** : `La_dotation_n_est_pas_proposee_si_les_augmentations_de_la_valeur_brute_des_constructions_ne_sont_pas_lues_a_zero`.

### V239 — Cumul 570 : amortissements 495, 500, 530, 550 pris en compte dans le motif « à vérifier » (J53, étape 2a)
- **Décision d'origine** : D56 (ajout du 2026-12-09) ; fiche du verificateur-fiscal du 2026-12-09 (défaut constaté aussi pour un logement existant).
- **Doute** : le total 570 comprend le fonds commercial (495), les autres immobilisations incorporelles (500), les installations techniques (530) et le matériel de transport (550) ; le cumul d'un logement qui n'a qu'un terrain et une construction est-il alors comparable ?
- **Foyer fictif** : G4 avec 495 (ou 500, 530, 550) = 400, 520 = 3 560, 526 = 5 000, 570 = 3 960.
- **Lecture retenue** : non nul → cumul « à vérifier » (« Ligne 495 non nulle alors que le logement n'a qu'un terrain et une construction… ») ; non lu → « à vérifier » (échec fermé) ; comme 540 et 560.
- **Lecture alternative** : ne regarder que 510, 512, 540 et 560 (comportement de J37).
- **Statut (2026-12-09, J53)** : ouvert ; le cumul reste un champ de contrôle seul : **aucun effet sur l'impôt**.
- **Test** : `Un_amortissement_de_fonds_commercial_incorporel_installations_ou_transport_lu_met_le_cumul_a_verifier`, `Un_amortissement_de_ces_lignes_non_lu_met_le_cumul_a_verifier_echec_ferme`.

### V240 — Une autre ligne d'immobilisation renseignée empêche la création de la construction seule (J53, étape 2a)
- **Décision d'origine** : D59 (ajout du 2026-12-09, point 2) ; **consigne de Broly**, plus stricte que la fiche du verificateur-fiscal.
- **Doute** : quand la 2033-C porte aussi des installations, du matériel ou un fonds commercial, la ligne « Constructions » (430) peut-elle être créée seule sans faire croire que le logement n'a qu'une construction ?
- **Foyer fictif** : G4 avec 540 (ou 495, 497, 500, 502, 530, 532, 542, 550, 552, 560, 562) = 400.
- **Lecture retenue** : la case « Créer la construction » n'est pas proposée ; le message nomme la ligne par son intitulé, dit de créer ces immobilisations dans l'onglet Biens avec leur nature puis de relancer l'import (ou de saisir à la main) ; limite écrite : les lignes 400 à 416 et 440 à 486 du cadre I ne sont pas lues par le descripteur v1.
- **Lecture alternative (fiche)** : pas de blocage, le formulaire sépare déjà les lignes de la 2033-C.
- **Statut (2026-12-09, J53)** : ouvert ; aucun effet sur un montant d'impôt.
- **Test** : `Une_autre_ligne_d_immobilisation_renseignee_empeche_la_creation_de_la_construction_seule_et_nomme_la_ligne`, `Une_autre_ligne_d_immobilisation_non_lue_empeche_aussi_la_creation_de_la_construction_echec_ferme`.

### V241 — Code de ligne sur une ligne voisine du libellé : 0 « à vérifier » (J53, étape 2b)
- **Décision d'origine** : D56 (ajout du 2026-12-09, J53 étape 2b) ; cause établie par le debugger sur l'empreinte anonymisée de la page 20 d'un bilan de cabinet.
- **Doute** : quand le libellé « Autres charges » est seul sur sa ligne et que le code 262 figure sur la sous-ligne « Dont » à 6 points au-dessus, sans aucun montant, la case 262 est-elle vide (0) ou non lue ?
- **Foyer fictif** : 2033-B avec 232 = 7 200, 254 = 1 440, 242 = 920, 244 = 700, 262 imprimé sans montant sur la sous-ligne haute, 264 = 3 060, 270 = 4 140 (cases 1AJ… sans objet : liasse, régime réel).
- **Lecture retenue** : 262 = 0, confiance « à vérifier » (motif « code de ligne sur une ligne voisine du libellé ») ; un montant imprimé sur cette sous-ligne est lu « à vérifier » ; plusieurs lignes voisines ou plusieurs montants : ambigu.
- **Lecture alternative** : 262 non trouvé (contrôle du total des charges non évaluable).
- **Statut (2026-12-09, J53)** : ouvert, à confirmer par Broly sur son bilan réel ; aucun effet sur un montant d'impôt (la ligne ne sert qu'au contrôle 264).
- **Test** : `La_ligne_262_dont_le_code_est_sur_la_sous_ligne_Dont_au_dessus_du_libelle_et_sans_montant_est_une_case_vide_lue_0`, `Le_zero_de_case_vide_lu_sur_une_ligne_voisine_est_toujours_a_verifier_avec_son_motif`, `Un_code_a_exactement_sept_points_du_libelle_est_encore_voisin`.
- **Ajout (2026-12-09, retouche après revue)** : la lecture sur la sous-ligne voisine s'arrête au prochain code du formulaire (« 262 260 1 234 » : 1 234 est la case 260, jamais 262 ; « 77 260 1 234 » : 262 = 77 à vérifier). Un montant égal au code (262) sur la sous-ligne est indiscernable d'un code répété : ambigu, échec fermé (limite connue, test `Un_montant_egal_au_code_262_sur_la_sous_ligne_sans_libelle_n_est_jamais_lu_0_sans_reserve_ni_pris_pour_le_montant`). Un montant non rattaché sur la ligne du libellé à gauche du code : pas de 0, repli par la colonne. Le test du 0 porte désormais le nom `Le_zero_de_case_vide_de_la_voie_voisine_porte_toujours_la_reserve_a_verifier_et_son_motif`.
- **Ajout daté (2026-12-09, J53 étape 2b, après revue)** : le test cité plus haut sous le nom `Le_zero_de_case_vide_lu_sur_une_ligne_voisine_est_toujours_a_verifier_avec_son_motif` s'appelle désormais `Le_zero_de_case_vide_de_la_voie_voisine_porte_toujours_la_reserve_a_verifier_et_son_motif` (`LiasseCodeSurLigneVoisineTests`).

### V242 — Pages du cabinet aux chiffres rejetés (« ? » à la place des montants) : rien n'est deviné, message fixe (J53, étape 3)
- **Décision d'origine** : D59 (ajout du 2026-12-09, J53 étape 3) ; D54 et D55 (empreinte format 6). Constat de la recette : pages 4 à 17 du bilan réel, polices Type3 avec ToUnicode, 0 glyphe non résolu, chiffres, parenthèses, « + » et trait d'union rendus « ? ».
- **Doute** : quels points de code la ToUnicode de ces polices renvoie-t-elle pour les chiffres ? Si c'est une zone d'usage privé, une correspondance « zone privée vers chiffres » serait-elle sûre ?
- **Foyer fictif** : bilan de cabinet fictif (montants inventés, voir `BilanCabinetFictif`) dont les montants des pages 4, 7 et 8 sont écrits avec une police Type3 envoyant les chiffres vers U+F730 à U+F739 ; liasse fictive du foyer G4 (revenus 1AJ… sans objet : liasse, régime réel) à côté ou sans elle.
- **Lecture retenue** : aucun montant du cabinet n'est lu ; avec la liasse, ses valeurs sont inchangées, aucun contrôle croisé n'est fait et la phrase « Montants des pages du cabinet non lisibles dans ce PDF : les contrôles croisés avec le cabinet ne sont pas faits. Pour nous aider, produisez une empreinte anonymisée (menu Aide) et transmettez-la. » est affichée ; cabinet seul : refus par une phrase fixe équivalente.
- **Lecture alternative** : appliquer une correspondance « zone d'usage privé vers chiffres » (U+F730 + n pour n de 0 à 9, par exemple) et lire les montants « à vérifier » ; contrôles croisés faits normalement. Non retenue : points de code réels inconnus, aucune source ne la fonde.
- **Statut (2026-12-09, J53)** : **ouvert**, en attente d'une empreinte format 6 du vrai bilan (bloc « Polices » : catégories et blocs des caractères rejetés) ; aucun effet sur un montant d'impôt.
- **Test** : `CabinetChiffresRejetesTests` (reproduction, cabinet seul, liasse et cabinet, caractère isolé, une seule page), `EmpreinteRejetsTests` (format 6, plafonds, NFKC).
- **Ajout du 2026-12-09 (J53 étape 3, retouche après revue)** : (a) la phrase affichée dit désormais quoi faire : « … ne sont pas faits ; contrôlez à la main les montants du bilan du cabinet. Pour nous aider, produisez une empreinte anonymisée (menu Aide) et transmettez-la. » ; (b) le déclencheur exige un jeton de montant aux caractères rejetés (mot sans lettre, au moins deux caractères, dont un rejeté) : un « ® » ou « ☐ » isolé sur une page sans valeur lue ne déclenche plus rien ; limite : un montant d'un seul chiffre rejeté, seul dans son jeton, n'est pas reconnu ; (c) un résultat négatif dont les parenthèses ou le « - » sont rejetés (zone privée) n'est jamais lu positif (test, deux signes ; aucune valeur positive lue).

### V243 — Ligne « Salaires » du détail des revenus de l'avis → cases 1AJ / 1BJ, proposées non cochées (J54, étape 2a)
- **Décision d'origine** : D58 (ajout daté du 2026-12-10) et D73 partie 2 ; consigne de Broly (l'avis du millésime pré-remplit la saisie de l'impôt sur le revenu). **Aucune source admise ne décrit la mise en page de l'avis** : la correspondance ligne de l'avis ↔ case est **non sourcée**.
- **Sources consultées pour l'ensemble de V243 à V252 (fiche du verificateur-fiscal, consultées le 2026-12-10)** : BOFiP BOI-RSA-BASE-30-50-10 § 170, 200, 210 ; BOI-RSA-BASE-30-50-20 § 40, 80, 90, 210 ; BOI-BAREME-000035 § 70 ; BOI-BIC-CHAMP-40-20 § 240 à 250 ; simulateur officiel 2026 (libellés des cases) ; elles fondent les règles de calcul (forfait de 10 %, micro-BIC, quotient familial), jamais la lecture de l'avis. Les attributions paragraphe par règle sont celles de la fiche ; le développeur ne les a pas revérifiées.
- **Doute** : la ligne « Salaires » de la page 2 (colonnes Décl. 1 et Décl. 2) est-elle la case 1AJ (1BJ), ou le total de plusieurs cases de salaires (1AJ, 1AP, 1AA, 1GB, 1GF, 1AG, 1AF) ?
- **Foyer fictif** (saisissable en cases) : situation M, 0DA 1980, 0DB 1982, 0CF 2 ; 1AJ 45 000 ; 1BJ 30 000 ; 1BK 4 000 ; 5NI 5 000 ; 5GJ 1 000 ; 7EA 1 ; 7EC 1 ; 8HV 1 800 ; 8IV 1 200.
- **Lecture retenue** : 1AJ = 45 000 et 1BJ = 30 000, **proposées non cochées** (motif fixe : « Ce montant peut regrouper plusieurs cases de salaires (…) ; vérifiez la case 1AJ sur votre déclaration. » ; pour le déclarant 2, la phrase ne cite que 1BJ, aucun code de case voisine n'étant sourcé). Colonne lue par la position de son en-tête (« Décl. 1 », « Décl. 2 »), jamais par le rang ; libellé en double, cellule à deux nombres ou illisible : rien n'est proposé (ligne d'ambiguïté montrée).
- **Lecture alternative** : ne rien proposer pour les salaires (l'avis ne dit pas quelles cases il totalise). Non retenue : le cas simple (une seule case de salaires) est le plus fréquent, l'utilisateur coche après vérification.
- **Statut (2026-12-10, J54)** : ouvert ; aucun effet sur un montant d'impôt tant que la case n'est pas cochée.
- **Test** : `DetailDesRevenusAvisImpotRevenuTests` (`Le_foyer_fictif_propose_exactement_ces_cases_…`, `Les_phrases_de_motif_sont_fixes_et_sans_montant`, `Un_libelle_de_salaires_en_double_est_ambigu_…`, `Une_colonne_declarant_2_absente_…`), `ImportDetailRevenusAvisImpotRevenuTests`.
- **Ajout daté (2026-12-10, J55 étape 1, D74)** : colonnes **ancrées sur le jeton qui précède le « 1 » (ou le « 2 »)** de la ligne « Détail des revenus », quel que soit son texte (le mot de l'en-tête est masqué dans l'empreinte de l'avis réel : il n'est plus jamais lu ; « Total » reste lu) ; la lecture de la case 1AJ / 1BJ est inchangée. Un montant absent ou illisible, un intitulé absent ou double donnent une ligne visible « non lue : … » (jamais de silence) ; une colonne du déclarant 2 absente est dite par une seule phrase.

### V244 — Déduction « 10 % ou frais réels » différente du forfait recalculé → cases 1AK / 1BK, proposées non cochées (J54, étape 2a)
- **Décision d'origine** : D73 partie 2. Sources : voir V243 (BOI-RSA-BASE-30-50-10 et 30-50-20 pour le forfait et les frais réels).
- **Doute** : une déduction imprimée différente du forfait de 10 % des salaires lus est-elle toujours le montant des frais réels (1AK) ?
- **Foyer fictif** : 1AJ 45 000 (forfait 4 500 = déduction lue : rien à saisir) ; 1BJ 30 000 et 1BK 4 000 (forfait 3 000, déduction lue 4 000).
- **Lecture retenue** : forfait recalculé par `DeductionSalaires` de Core avec les paramètres du millésime (taux, arrondi, minimum limité aux salaires, plafond) ; égal : contrôle seul « forfait de 10 % », aucune case ; différent : 1AK / 1BK = valeur absolue de la déduction, non cochée. Un montant imprimé positif, une cellule illisible ou des salaires non lus : rien.
- **Lecture alternative** : proposer 1AK dès que la déduction n'est pas arrondie à 10 % exact (sans recalcul du minimum et du plafond). Non retenue : fausse pour les salaires faibles ou très élevés.
- **Statut (2026-12-10, J54)** : ouvert ; le module ignore de toute façon des frais réels inférieurs au forfait (D19, V55).
- **Test** : `Une_deduction_egale_au_forfait_…`, `Une_deduction_superieure_au_forfait_propose_1AK_…`, `Le_minimum_et_le_plafond_du_forfait_viennent_des_parametres_du_millesime`, `Une_deduction_imprimee_positive_…`.
- **Ajout daté (2026-12-10, J55 étape 1, D74)** : la ligne est reconnue par ses seuls mots visibles, « 10% » (collé) ou « 10 » « % » (séparés) suivi de « ou frais réels » ; « Déduction » n'est plus exigé. Une déduction égale au forfait donne une ligne visible, sans montant : « non proposée : déduction égale au forfait de 10 %, aucune case à saisir » (le contrôle avec montant reste derrière « Afficher les postes de contrôle seul »). Les autres cas sans case (déduction non négative, salaires non lus) sont dits de la même façon.

### V245 — « Salaires, pensions, rentes nettes » : contrôle seul, aucune case (J54, étape 2a)
- **Décision d'origine** : D73 partie 2. Sources : voir V243.
- **Doute** : la ligne nette est-elle exactement salaires moins déduction, ou inclut-elle des pensions et rentes que l'avis ne détaille pas à cet endroit ?
- **Foyer fictif** : salaires 45 000 / 30 000, déductions 4 500 / 4 000, nets 40 500 / 26 000, total 66 500 (1AS et 1BS vides).
- **Lecture retenue** : trois valeurs de contrôle seul (déclarant 1, déclarant 2, total) et trois contrôles (salaires − déduction = net, par déclarant ; somme des colonnes = total) ; un écart signale d'autres revenus à saisir soi-même (motif fixe) ; jamais 1AS ni 1BS.
- **Lecture alternative** : proposer l'écart comme pensions (1AS). Non retenue : l'écart peut aussi être un abattement ou des rentes d'une autre nature.
- **Statut (2026-12-10, J54)** : ouvert.
- **Test** : `Les_salaires_nets_sont_un_controle_seul_…`, `Un_ecart_sur_les_salaires_nets_met_le_controle_en_echec_…`.
- **Ajout daté (2026-12-10, J55 étape 1, D74)** : la ligne est reconnue par « Salaires » « pensions » … « nettes » ; « rentes » (masqué) n'est plus exigé. Elle reste un contrôle seul derrière « Afficher les postes de contrôle seul » (contrôles purs : aucune ligne visible supplémentaire).

### V246 — Locations meublées du détail des revenus → cases 5NI / 5NH (5OI / 5OH), proposées non cochées (J54, étape 2a)
- **Décision d'origine** : D73 partie 2. Sources : voir V243 (BOI-BIC-CHAMP-40-20 § 240 à 250 pour l'abattement du micro-BIC) ; **les libellés des lignes de location meublée de l'avis sont inventés dans le fichier fictif** (aucune source), les mots de repère codés sont « abattement » + « meublé… » et « imposables » + « meublé… » ; à calibrer sur un avis réel hors dépôt.
- **Doute** : recettes = revenu imposable + valeur absolue de l'abattement ; 50 % ou 30 % de ces recettes désigne-t-il la catégorie (autres, non classé) alors que l'avis ne la nomme pas (et que 5NG, classé, a aussi 50 %) ?
- **Foyer fictif** : 5NI 5 000 (abattement lu 2 500, imposable 2 500) ; variante 5NH 5 000 (abattement 1 500, imposable 3 500).
- **Lecture retenue** : abattement recalculé par `CalculLmnp` de Core (taux, arrondi et minimum du millésime) ; égal à la valeur absolue lue et supérieur au minimum : 5NI (50 %) ou 5NH (30 %), 5OI / 5OH pour le déclarant 2, non coché ; minimum, taux mixte ou autre : contrôle seul « recettes » avec motif, aucune case. **Jamais proposée si le module Location meublée contient au moins un logement** (la ligne est non cochable, motif « Vos logements sont suivis dans le module Location meublée : … »).
- **Lecture alternative** : proposer 5NG (classé, 50 %) à la place de 5NI. Non retenue : « autres locations meublées » est le cas général ; le motif fixe demande de vérifier.
- **Statut (2026-12-10, J54)** : ouvert ; à confirmer sur un avis réel (libellés).
- **Test** : `Un_abattement_de_30_pour_cent_propose_5NH_…`, `Le_taux_mixte_le_minimum_ou_l_absence_de_ligne_d_abattement_…`, `Un_logement_dans_le_module_Location_meublee_empeche_de_proposer_5NI`.
- **Ajout daté (2026-12-10, J55 étape 1, D74)** : un résultat déficitaire du réel (le cas relevé sur l'avis réel) ou un rapport de montants sans correspondance donne désormais une ligne visible « non proposée : la nature de cette ligne (abattement ou déficit) n'est pas lisible… » (en plus du contrôle seul) ; un logement déjà suivi dans la Location meublée donne « non proposée : un logement existe déjà dans la Location meublée ». Des intitulés de location meublée absents ou sans montant sont dits dans une seule phrase.

### V247 — Déficits de location meublée de l'avis : contrôle seul, jamais 5GA à 5GJ (J54, étape 2a)
- **Décision d'origine** : D73 partie 2 ; D58 (déficits par année d'origine : avis 2024 seulement). Sources : voir V243.
- **Doute** : les lignes « déficits antérieurs » et « déficits imputés » du détail peuvent-elles servir à remplir 5GA à 5GJ ?
- **Foyer fictif** : 5GJ 1 000 ; l'avis porte « déficits antérieurs 1 000 » et « déficits imputés 1 000 ».
- **Lecture retenue** : valeurs de contrôle seul avec le motif fixe (l'avis donne le total, pas l'année d'origine) ; jamais écrites, jamais 5GA à 5GJ.
- **Lecture alternative** : répartir le total sur l'année la plus ancienne. Non retenue : l'imputation se fait de la plus ancienne à la plus récente, le reste ne se déduit pas du total.
- **Statut (2026-12-10, J54)** : ouvert.
- **Test** : `Les_deficits_de_location_meublee_sont_un_controle_seul_et_ne_visent_jamais_5GA_a_5GJ`.
- **Ajout daté (2026-12-10, J55 étape 1, D74)** : inchangé (contrôle seul) ; colonnes ancrées comme V243. Les déficits restent derrière « Afficher les postes de contrôle seul ».

### V248 — Forfait de scolarité : nombre d'enfants et montant → cases 7EA / 7EC / 7EF, proposées non cochées (J54, étape 2a)
- **Décision d'origine** : D73 partie 2. Sources : voir V243 ; montants du forfait : fichier `reductions-credits.json` du millésime (61, 153, 183).
- **Doute** : le niveau d'études (collège, lycée, supérieur) se déduit-il du seul montant de la réduction, sachant que l'avis ne le nomme pas ?
- **Foyer fictif** : 7EA 1, 7EC 1 ; avis : nombre d'enfants 1 + 1 (une cellule par déclarant, additionnées), montant 214, impôt avant réductions 3 652, total des réductions 214.
- **Lecture retenue** : décomposition **unique** de 61 a + 153 b + 183 c avec a + b + c = nombre lu (somme des colonnes ; au plus 60 enfants) ; conditions : la ligne « Montant de la réduction d'impôt » suit immédiatement la ligne du nombre, « Total des réductions » strictement inférieur à « Impôt avant réductions » (sinon la réduction a pu être plafonnée), aucun enfant en résidence alternée saisi (0CH vide ou 0 : sinon les cases sont non cochables avec un motif). Seules les cases non nulles sont proposées, non cochées.
- **Lecture alternative** : proposer tous les enfants au collège (7EA). Non retenue : fausse dès qu'un enfant est au lycée.
- **Statut (2026-12-10, J54)** : ouvert.
- **Test** : `Le_forfait_de_scolarite_se_decompose_par_les_montants_du_millesime`, `Un_montant_sans_decomposition_ou_une_reduction_plafonnee_…`, `Le_forfait_de_scolarite_n_est_propose_que_si_le_montant_suit_immediatement_le_nombre`, `Une_residence_alternee_saisie_empeche_de_proposer_la_scolarite`.
- **Ajout daté (2026-12-10, J55 étape 1, D74)** : chaque raison pour laquelle aucune case de scolarité n'est proposée est dite sur une ligne visible : montant ou nombre d'enfants non trouvé (« non lue »), montant qui ne suit pas le nombre, contrôle des réductions non concordant, total annoncé différent, décomposition non unique, résidence alternée saisie (« non proposée »). Un forfait de scolarité absent de l'avis est dit dans la phrase unique des lignes absentes.

### V249 — Situation de famille et nombre d'enfants (0CF) proposés par les parts recalculées (J54, étape 2a)
- **Décision d'origine** : D73 partie 2 ; D58 (parts et entier de la résidence exclusive, lus par position, V188). Sources : voir V243 (BOI-BAREME-000035 § 70 pour les parts).
- **Doute** : la lettre seule du cadre de la situation est-elle la situation de famille (C, M, O, D, V) ? L'entier lu à la position de la résidence exclusive est-il le nombre d'enfants à charge exclusive (0CF) ?
- **Foyer fictif** : situation M, 0CF 2, parts 3,00 (2 + 0,5 + 0,5).
- **Lecture retenue** : la lettre est proposée à « Situation », non cochée ; l'entier devient 0CF, non coché, **seulement si** les parts recalculées par `Parts.Calculer` de Core (situation lue, enfants lus, aucun autre élément) égalent les parts lues ; sinon l'entier reste un contrôle seul et le motif dit que les parts ne se retrouvent pas. Les années de naissance (0DA, 0DB) ne figurent pas sur l'avis : rappel fixe, jamais proposées. Un foyer neuf à la situation initiale « C » n'est pas confirmé avant remplacement.
- **Lecture alternative** : proposer 0CF sans le contrôle des parts. Non retenue : l'entier est lu par position sur un seul avis (V188).
- **Statut (2026-12-10, J54)** : ouvert. Limite : parent isolé (0BT), invalidités ou résidence alternée dans la saisie ne sont pas prises en compte par le recalcul : les parts ne se retrouvent pas, 0CF n'est alors pas proposée.
- **Test** : `Les_enfants_ne_sont_proposes_que_si_les_parts_recalculees_egalent_les_parts_lues`, `Un_celibataire_avec_deux_enfants_…`, `Cochees_et_appliquees_les_cases_sont_ecrites_avec_la_marque_importe_a_verifier`.
- **Ajout daté (2026-12-10, J55 étape 1, D74)** : la situation et la case 0CF donnent toujours une ligne visible : proposition non cochée, ou « non lue » (cadre ou lettre introuvable, entier introuvable ou ambigu), ou « non proposée » (parts recalculées différentes, parts non lues, aucun enfant).

### V250 — Contrôle de bouclage du détail des revenus (revenu brut global, revenu imposable, impôt avant réductions) : passe b (J54)
- **Décision d'origine** : D73 partie 2. Sources : voir V243.
- **Doute** : peut-on boucler les lignes du détail (salaires nets + location meublée imposable = revenu brut global, puis revenu imposable, impôt avant réductions) sans source de l'enchaînement exact des lignes de l'avis ?
- **Foyer fictif** : 66 500 + 1 500 = 68 000 (revenu brut global et revenu imposable), impôt au barème 3 652, impôt avant réductions 3 652, impôt net 3 438.
- **Lecture retenue** : **non codé à l'étape 2a** (lignes lues seulement pour les conditions de la scolarité : « Impôt avant réductions » et « Total des réductions » en colonne Total) ; le bouclage est la passe b de J54.
- **Lecture alternative** : comparer le revenu brut global lu au recalcul du module. Non retenue en 2a : périmètre non établi (D58).
- **Statut (2026-12-10, J54)** : ouvert, à traiter en passe b.
- **Test** : aucun à ce stade.
- **Ajout daté (2026-12-10, J55 étape 1, D74)** : inchangé ; les deux lectures du bouclage (revenu imposable, impôt avant réductions) utilisent la colonne Total, repérée par « Total » comme avant.

### V251 — Avance sur réductions et crédits → 8EA ; retenue à la source du foyer : contrôle seul (J54, étape 2a)
- **Décision d'origine** : D73 partie 2. Sources : voir V243.
- **Doute** : la ligne d'avance de l'avis est-elle exactement la case 8EA ? La retenue à la source du foyer peut-elle se répartir en 8HV / 8IV ?
- **Foyer fictif** : 8HV 1 800 et 8IV 1 200 (retenue du foyer 3 000) ; variante : avance 300.
- **Lecture retenue** : 8EA = valeur absolue de l'avance (colonne Total), non cochée, motif fixe ; la retenue à la source est un contrôle seul (« montant du foyer, sans répartition par déclarant »), jamais 8HV ni 8IV.
- **Lecture alternative** : répartir la retenue au prorata des salaires. Non retenue : le prélèvement individualisé n'est pas proportionnel aux salaires.
- **Statut (2026-12-10, J54)** : ouvert.
- **Test** : `L_avance_sur_reductions_et_credits_propose_8EA_non_cochee`, `La_retenue_a_la_source_du_foyer_est_un_controle_seul_jamais_8HV_ni_8IV`.
- **Ajout daté (2026-12-10, J55 étape 1, D74)** : la retenue à la source est reconnue par « Retenue à la » (le mot « source » masqué n'est plus exigé) ; l'avance par « sur (les) réductions et crédits d'impôt » (ses deux premiers mots, masqués, ne sont plus exigés), distincte de « Total des réductions d'impôt » et de « Montant de la réduction d'impôt ». L'avance donne une ligne « non lue » (montant introuvable) ou « non proposée » (montant nul) ; absente de l'avis, elle est dite dans la phrase unique. La retenue reste un contrôle seul.

### V252 — Foyer fictif de J54 à passer au simulateur officiel avant tout gel de golden (J54, étape 2a)
- **Décision d'origine** : D73 partie 2 ; règle « simulateur officiel = source d'un golden fictif » (CLAUDE.md).
- **Doute** : l'impôt de l'avis fictif (3 652 avant réductions, 214 de réduction, 3 438 net, retenue 3 000) est-il celui du simulateur officiel pour la saisie du foyer fictif de V243 ?
- **Foyer fictif** : celui de V243 (saisissable en cases : Situation M, 0DA 1980, 0DB 1982, 0CF 2, 1AJ 45 000, 1BJ 30 000, 1BK 4 000, 5NI 5 000, 5GJ 1 000, 7EA 1, 7EC 1, 8HV 1 800, 8IV 1 200).
- **Lecture retenue** : les montants de l'avis fictif ne sont **pas** des résultats officiels : aucun golden n'est créé ni gelé à partir d'eux ; ils servent seulement aux tests de lecture.
- **Lecture alternative** : geler un golden de lecture sur ces valeurs. Non retenue tant que le simulateur officiel (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm) n'a pas été interrogé sur ce foyer.
- **Statut (2026-12-10, J54)** : ouvert.
- **Test** : aucun (pas de golden).

- **Ajout daté (2026-12-10, J54 étape 2a, retouche d'après l'empreinte de l'avis réel) — V246** : les libellés inventés (« Locations meublées : abattement », etc.) sont **supprimés** ; le PDF fictif reprend les libellés de l'empreinte, sur deux lignes (le montant est sur la seconde) : « Revenus des locations meublées / non professionnelles X », « Déficits des locations meublées non / professionnelles antérieurs X par le foyer » (montant en colonne intermédiaire), « … / non professionnelles imposables », « … / professionnelles antérieurs imputés en 2025 » (colonne intermédiaire), « Revenus des locations meublées non X imposables du foyer » (Total). La lecture joint au libellé d'une ligne celui de la ligne précédente **sans montant** et ne s'appuie que sur les mots visibles (« locations », « meublées », « imposables », « déficits », « antérieurs », « imputés », « du foyer ») : un test remplace le mot masqué par un autre. **Le mot de la première ligne est masqué dans l'empreinte** : elle peut être un abattement (micro) ou un résultat déficitaire (réel). La règle repose donc sur le **rapport des montants** : 5NI (50 %) ou 5NH (30 %) seulement si l'imposable est positif et si la valeur absolue de la première ligne égale l'abattement recalculé sur (imposable + valeur absolue) au-delà du minimum ; sinon contrôle seul « recettes » avec le motif « La nature de cette ligne (abattement ou déficit) n'est pas lisible sur l'avis : aucune case n'est proposée ; saisissez vos locations meublées dans le module Location meublée. » (test : première ligne négative et imposable négatif, rien proposé).
- **Ajout daté (2026-12-10, J54 étape 2a, retouche d'après l'empreinte de l'avis réel) — V248** : sur l'avis réel le tableau des réductions a deux lignes d'en-têtes de colonnes (« Montant » / « X » au-dessus de Décl. 1 et Décl. 2, « Montant » / « réduction » au-dessus de la colonne intermédiaire) ; « Montant de la réduction d'impôt » est dans la colonne **intermédiaire** (x ≈ 413 à 430, repérée par l'en-tête « réduction », sinon par l'intervalle entre Décl. 2 et Total), « Total des réductions d'impôt » (« -  N ») dans Total. Le PDF fictif suit cette disposition (214 en colonne intermédiaire). Un montant préfixé « * » (« Impôt sur les revenus soumis au barème », « *     3652 ») est lu (test).
- **Ajout daté (2026-12-10, J54 étape 2a, dernière retouche) — V246** : la ligne « Revenus des locations meublées non X. imposables du foyer » tient sur une seule ligne dont les derniers mots (« imposables du foyer ») tombent vers x ≈ 250 à 300, au-delà du début de la colonne Décl. 1 ; le libellé d'une ligne est donc **tous ses mots non numériques, quel que soit leur x** (un montant est un mot numérique d'une colonne, éventuellement précédé de « - » ou « * ») ; une ligne dont le libellé contient « foyer » n'est jamais la ligne des imposables du déclarant (le fictif place « imposables du foyer » à x = 262, test `Le_foyer_fictif_propose_exactement_ces_cases_…`).

- **Ajout daté (2026-12-10, J54 étape 2, passe b) — V250 : contrôle de bouclage codé** : après « Appliquer » d'un avis du millésime, le module compare (égalité stricte, en euros) le **revenu imposable** recalculé avec la saisie (`ResultatImpotFoyer.RevenuImposable`) au « Revenu imposable » lu (colonne Total), et l'**impôt après quotient familial et décote, avant réductions et crédits** (`ResultatImpotBrut.ImpotApresDecote`, trace du moteur) à « Impôt avant réductions d'impôt » lu. **« Total de l'impôt sur le revenu net » et « impôt dû » ne sont jamais comparés : V187 reste ouvert (périmètre non établi par une source admise).** Trois phrases fixes sans montant (égal, écart, non évaluable). Le contrôle est une aide : il ne bloque rien. Foyer fictif de V243 : avec Situation M, 0DA 1980, 0DB 1982, les cases importées **et 5GJ 1 000 saisi** (le report des déficits n'est jamais proposé par l'avis), le recalcul donne revenu imposable 68 000 et impôt avant réductions 3 652 : égalité. **Sans 5GJ, le revenu imposable recalculé est 69 000 : écart** (test dédié) ; la grandeur de l'avis tient donc compte des déficits imputés (V247).

- **Ajout daté (2026-12-10, J54 étape 2, passe b, après validation) — V250 : statut** : le contrôle de bouclage est **codé** (revenu imposable et impôt après quotient familial et décote, avant réductions et crédits) ; « Total de l'impôt net » et « impôt dû » ne sont jamais comparés : **V187 reste ouvert** ; V250 reste ouvert tant que l'enchaînement exact des lignes de l'avis n'est pas sourcé.
- **Ajout daté (2026-12-10, J54 étape 2, après validation) — V248** : la borne de 60 enfants du forfait de scolarité (dérivée des montants, écrite en dur) est supprimée : toutes les décompositions de somme égale au nombre lu sont énumérées avec les montants du millésime, et rien n'est proposé s'il n'y en a pas exactement une (tests : 70 collégiens proposés ; 61 enfants et le montant de 15 collégiens + 46 étudiants = 61 lycéens : aucune case).
- **Ajout daté (2026-12-10, J55 étape 1, D74)** : inchangé ; constat : le PDF fictif de J54 ne reproduisait pas la disposition réelle (voir V254), ses résultats chiffrés restent ceux du foyer fictif de V243.

### V253 — Revenu net cadastral proposé d'après les bases par colonne de l'avis de taxe foncière (J54, étape 3)
- **Décision d'origine** : D73 partie 3 ; amende D57 (décision 3) et V172. Fiche du verificateur-fiscal du 2026-12-10 (sources : CGI art. 1388 et 1522 I et II ; BOI-IF-AUT-90-10-20240703 § 80, 320, 330 ; BOI-IF-TFB-10-60-20211220 ; BOI-IF-AUT-70 § 80, 160, 170 ; BOI-IF-TFB-10-55-30 § 20 ; BOI-IF-TFB-20-30 § 20 ; Légifrance non relu ce jour, 403). Aucun simulateur officiel pour la taxe foncière (D47) : deux calculs indépendants établis par le verificateur-fiscal (taux des frais 3 % commune / EPCI / GEMAPI, 8 % syndicat / TEOM, 9 % TSE ; ordre commune, syndicat, EPCI, TSE, TEOM, GEMAPI).
- **Doute** : l'avis réel n'imprime pas le revenu net cadastral ; seule la base de chaque colonne est imprimée. Elle peut être réduite colonne par colonne (exonération, abattement, plafonnement de la base de la TEOM).
  - **Ajout (2026-12-10, retouche après revue)** : « page 2, ligne des bases » (textes d'aide de la question et du champ) décrit la mise en page relevée par Broly sur son avis ; elle n'est décrite par aucune source admise.
- **Foyers fictifs (saisie de l'avis, aucune donnée réelle)** :
  - **A** (bases égales, TEOM lue, coché) : valeur locative 2 000, revenu net 1 000 ; bases 1 000 partout, taxes spéciales vides ; taux 20 / 1 / 10 / — / 5 / 0,50 % (commune, syndicat, intercommunalité, taxes spéciales, ordures ménagères, GEMAPI) ; cotisations 200, 10, 100, 50, 5 = 365 ; frais 9 + 1 + 4 = 14 ; montant 379. **Lecture retenue** : revenu net 1 000 proposé, coché, « importé, à vérifier » ; le recalcul donne 379 (test). **Lecture alternative** : ne rien proposer (D57 d'origine).
  - **B** (bases différentes) : valeur locative 3 000, revenu net 1 500 ; bases commune 900, intercommunalité 1 500, taxes spéciales 900, ordures ménagères 1 500 ; taux 20 %, 10 %, 0,40 %, 6 % ; cotisations 180, 150, 4, 90 = 424 ; frais 10 + 0 + 7 = 17 ; montant 441. **Lecture retenue** : rien proposé (la plus grande base, 1 500, est le bon revenu net mais rien ne le garantit : une base réduite et une base pleine sont indiscernables d'une base pleine). **Lecture alternative** : proposer la plus grande base, non cochée.
  - **C** (ordures ménagères plafonnée) : commune 5 000, intercommunalité 5 000, ordures ménagères 2 000. **Lecture retenue** : rien proposé (bases différentes). **Lecture alternative** : proposer 5 000 en ignorant la TEOM.
  - **(i-b)** : A sans colonne des ordures ménagères : 1 000 proposé **non coché**. **Bases toutes à 0** : rien. **Contrôle base × taux en échec** (A, cotisation de la commune 250) : proposé non coché.
- **Lecture retenue** : règle du tableau de D73 partie 3 ; jamais cochée sans la base des ordures ménagères (établie d'après le revenu net, art. 1522) ni sans réussite des contrôles base × taux.
- **Point d'attention (non vérifié, hors étape)** : un abattement de maintien (D49) appliqué à une base **imprimée déjà abattue** serait compté deux fois par le recalcul du module si le revenu net proposé vient de bases déjà réduites ; le comparatif au recalcul le révélerait par un écart, sans qu'il soit tranché ici.
- **Statut (2026-12-10, J54 étape 3)** : **ouvert** ; aucun effet sur un montant de taxe (la valeur proposée est relue par l'utilisateur et remplit seulement la saisie).
- **Test** : `ImportAvisTaxeFonciereBaseDuBienTests` (cas A, B, C, (i-b), bases à 0, contrôle en échec, comparatif, remplacement, message du module, aides), `ImportAvisTaxeFonciereTests` (amendés).
- **Ajout daté (2026-12-10, J55 étape 1, D74)** : non concerné par J55 étape 1 (avis de taxe foncière).

### V254 — Lecture du détail des revenus sur la disposition réelle de l'avis ; relecture jamais muette (J55, étape 1)
- **Décision d'origine** : D74 (J55 étape 1), qui amende D73 partie 2. Sources : voir V243 (aucune source admise ne décrit la mise en page de l'avis ; la lecture reste non sourcée, relevée sur un seul avis hors dépôt).
- **Doute** : sur l'avis réel, le mot de l'en-tête des colonnes (« Décl. 1 » du PDF fictif de J54), « Déduction », « rentes », « source » et les deux premiers mots de l'avance sont **masqués** dans l'empreinte ; la lecture ne doit dépendre d'aucun. Les colonnes, les libellés et les raisons d'absence de proposition sont-ils bien ceux retenus ci-dessous ?
- **Foyer fictif** (saisissable en cases, identique à V243 pour les montants) : situation M, 0DA 1980, 0DB 1982, 0CF 2 ; 1AJ 45 000 ; 1BJ 30 000 ; 1BK 4 000 ; 7EA 1 ; 7EC 1 ; 8EA 128 ; location meublée du déclarant 1 au résultat déficitaire (aucune case proposée) ; retenue à la source 3 000. PDF fictif de J55 : `AvisImpotRevenuDispositionReelleFictif` (mots masqués écrits « zorg »).
- **Lecture retenue** : (1) colonne d'un déclarant ancrée sur le jeton qui précède le « 1 » (ou le « 2 ») après « revenus », zone de 15 points avant et 40 après ; (2) libellés reconnus par leurs mots visibles seulement : « 10% » / « 10 % » + « ou frais réels » ; « Retenue à la » ; « sur (les) réductions et crédits d'impôt » ; « Salaires » « pensions » … « nettes » ; (3) chaque ligne attendue qui peut donner une case est proposée (non cochée) ou dite sur une ligne visible « non lue : … » ou « non proposée : … », sans montant ; une ligne facultative absente (location meublée, scolarité, avance) ou la colonne du déclarant 2 absente est dite en **une seule phrase** ; (4) colonnes non repérées : un rappel fixe et deux lignes « non lue » (1AJ, 1AK).
- **Lecture alternative** : ancrer la colonne sur le « 1 » lui-même (écartée : le « 1 » est imprimé 20 points à droite du début des montants, les montants seraient hors zone) ; ou exiger « prélevée » pour la retenue (écartée : tolérance plus étroite, aucun gain, l'unicité de la ligne suffit).
- **Statut (2026-12-10, J55 étape 1)** : ouvert ; aucun effet sur un montant d'impôt tant que la case n'est pas cochée ; à confirmer sur un avis réel à la recette Windows (version 0.52.0).
- **Test** : `DispositionReelleAvisImpotRevenuTests` (27 tests), `DetailDesRevenusAvisImpotRevenuTests`, `ImportDetailRevenusAvisImpotRevenuTests`, `ImportAvisImpotRevenuTests`.

### V255 — Durée d'amortissement proposée sans la date de mise en service, d'après la liasse (J55, étape 2)
- **Décision d'origine** : D74 partie 2 ; amende la lecture « V-E » de D56 (date exigée) et V237 (construction créée). Fiche du verificateur-fiscal du 2026-12-10 (sources : BOI-BIC-AMT-20-10 § 120, 140, 190, 210, 220 à 250, 330 ; BOI-BIC-AMT-10-40-10 § 70, 80, 130 ; BOI-BIC-AMT-20-40-10-20 § 20, 80, 90 ; BOI-BIC-CHAMP-40-20 § 58 ; 2033-SD et notice 2033-NOT-SD 2026). Aucun exemple chiffré officiel n'établit la durée d'après une liasse : le quotient est celui de D46 appliqué à des lignes lues.
- **Doute** : sans date, une dotation lue (522) est-elle celle d'une année pleine ? Elle l'est si des amortissements existaient au début de l'exercice (520 > 0), si rien n'a modifié la ligne (432, 434, 524 à 0), si ce n'est pas la dernière année (526 < 436), pour un exercice de douze mois (2033-A non lue) et sans composants ni réévaluation (non lus : réserves écrites).
- **Foyer fictif** (saisissable en cases de la 2033-C ; exercice 2025, aucune donnée réelle) : 420 = 18 000 ; 426 = 18 000 ; 430 = 72 000 ; 436 = 72 000 ; 432 = 434 = 0 ; 510 = 512 = 0 ; 520 = 3 960 ; 522 = 1 440 ; 524 = 0 ; 526 = 5 400 ; logement sans date de mise en service saisie.
- **Lecture retenue** : la ligne 522 est proposée (non cochée d'office sans date) ; cochée, la durée proposée est **50 ans** (72 000 ÷ 1 440), avec réserves (composants, douze mois, réévaluation) et la marque « importé, à vérifier ». Variantes du même foyer : 520 = 0 : rien (« aucun amortissement n'existait au début de l'exercice ») ; 526 = 72 000 : rien (« entièrement amortie ») ; 432 = 1 000 : rien (« une entrée, une sortie ou une reprise ») ; 420 = 0 : rien (terrain non séparé) ; 510 non lue : 50 ans avec la réserve du terrain ; date saisie 01/04/2025 : 50 ans avec la phrase de contradiction.
- **Lecture alternative** : exiger la date de mise en service au plus tard le 01/01/2025 pour proposer la ligne (comportement de la version 0.51.0) : sur le même foyer, aucune durée proposée sans date ; avec la date 01/04/2022, 50 ans comme ci-dessus.
- **Date approchée (non codée)** : 01/01/2025 − 3 960 ÷ 1 440 ans ≈ 01/04/2022 ; écartée (D74 partie 2, décision 9).
- **Statut (2026-12-10, J55 étape 2)** : **ouvert** ; aucun effet sur un montant d'impôt (la durée n'est remplie que par « Utiliser cette durée ») ; à confirmer sur une liasse réelle à la recette Windows (0.52.0).
- **Test** : `ImportDureeProposeeLiasseTests`, `ImportLiasseLmnpTests`, `ImportLiasseCreationImmobilisationsTests`, `MessageDateMiseEnServiceTests`.

- **Ajout daté (2026-12-10, J55 étape 2, retouche, voir V237 et D74)** : sur le foyer fictif ci-dessus, la ligne 522 est **cochée d'office** sans date (la durée 50 ans est proposée sans geste, « Utiliser cette durée » reste le seul moyen de la remplir) ; non cochée seulement avec une date postérieure au 01/01/2025 (contradiction). Lecture alternative inchangée (date exigée). Bilan sans date : phrase « Saisissez d'abord la date de mise en service … ».
- **Ajout daté (2026-12-10, J55 étape 2, retouche après la revue, voir D74)** : une ligne 520, 522, 432, 434, 524 ou 526 non lue donne « Aucune durée proposée : la ligne n de la liasse n'a pas été lue. » (même refus qu'avant, autre raison). Bilan sans date, seule cause : « Saisissez d'abord la date de mise en service, puis importez de nouveau le bilan : la durée sera alors proposée. »
