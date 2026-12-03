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
