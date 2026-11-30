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
