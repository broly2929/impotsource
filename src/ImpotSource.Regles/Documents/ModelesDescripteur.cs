using System.Collections.Generic;

namespace ImpotSource.Regles.Documents;

/// <summary>Module de l'application qui reçoit les valeurs lues dans un document (J36, D53).</summary>
public enum ModuleCible
{
    Ir,
    TaxeFonciere,
    LocationMeublee,
}

/// <summary>Origine d'un libellé repère (cadrage J35, § 3.2) : elle détermine le niveau de confiance de la valeur lue.</summary>
public enum OrigineSynonyme
{
    /// <summary>Libellé ou code d'un formulaire officiel (cerfa et code de ligne, renseignés dans <see cref="Synonyme.Reference"/>).</summary>
    Officiel,

    /// <summary>Libellé constaté sur l'empreinte anonymisée d'un document (D34), à la date <see cref="Synonyme.Date"/>.</summary>
    ConstateSurEmpreinte,

    /// <summary>Variante de présentation d'un cabinet comptable, constatée.</summary>
    VarianteDeCabinet,

    /// <summary>
    /// Libellé relevé (J38, D57) par le propriétaire d'un document réel, hors dépôt, faute de notice officielle lisible : la <see cref="Synonyme.Reference"/> en dit la provenance. N'abaisse pas à lui seul le
    /// niveau de confiance (les contrôles de cohérence et les règles du document le font).
    /// </summary>
    ReleveSurAvisReel,
}

/// <summary>Règle d'association du montant au libellé d'un poste (cadrage J35, § 3.1 point 5).</summary>
public enum TypeRegle
{
    /// <summary>Premier montant à droite du libellé, sur la même ligne.</summary>
    MemeLigne,

    /// <summary>Montant aligné sous l'en-tête de colonne désigné (<see cref="RegleAssociation.Parametre"/>), par la distance pondérée de D38.</summary>
    Colonne,

    /// <summary>
    /// Montant qui suit le code de ligne désigné (<see cref="RegleAssociation.Parametre"/>). Avec une colonne de repli (<see cref="RegleAssociation.Colonne"/>, J37) : « libellé + colonne, confirmée par le code » :
    /// la ligne est trouvée par le libellé, le montant est celui du code ; code absent de la ligne : lecture par la colonne, à vérifier.
    /// </summary>
    CodeDeLigne,

    /// <summary>
    /// Cellule d'un tableau déclaré (<see cref="RegleAssociation.Tableau"/>, J38) : la ligne est désignée par le libellé du poste (zone des libellés du tableau, libellé entier), la colonne par
    /// <see cref="RegleAssociation.Parametre"/> (identifiant d'une colonne du tableau), attribuée à chaque nombre par sa <b>position horizontale</b> comparée à l'en-tête, jamais par son rang.
    /// </summary>
    CelluleDeTableau,

    /// <summary>Montant lu sur la ligne située immédiatement sous le libellé (J38), dans la fenêtre horizontale de D38.</summary>
    SousLeLibelle,

    /// <summary>
    /// Cellule d'une grille de nombres <b>sans intitulé</b> (J53, D57 : ajout du 2026-12-09) : la colonne est désignée par &lt;see cref="RegleAssociation.Parametre"/&gt; (identifiant d'une colonne de la grille, attribuée au nombre par son
    /// abscisse), la rangée par &lt;see cref="RegleAssociation.Rangee"/&gt; (rang dans la structure verticale de la grille, jamais par un libellé). Aucun libellé : le poste n'a pas de synonyme.
    /// </summary>
    CelluleDeGrille,
}

/// <summary>Rangée d'une grille lue par positions (J53) : taux de l'année, base et cotisation du bien, nombres isolés sous la grille (frais de gestion, montant de l'impôt), dans la colonne du total.</summary>
public enum RangeeDeGrille
{
    /// <summary>Seconde des deux premières rangées de nombres à virgule (la première est le taux de l'année précédente).</summary>
    Taux,

    /// <summary>Rangée des bases du bien (première rangée de nombres sous la ligne d'adresse).</summary>
    Base,

    /// <summary>Rangée des cotisations du bien (seconde rangée sous la ligne d'adresse), qui porte la colonne du total.</summary>
    Cotisation,

    /// <summary>Premier des deux nombres isolés de la colonne du total sous le comparatif (frais de gestion).</summary>
    Frais,

    /// <summary>Second des deux nombres isolés de la colonne du total sous le comparatif (montant de l'impôt).</summary>
    MontantImpot,
}

/// <summary>Forme de l'année lue derrière le libellé du millésime (J37).</summary>
public enum FormeAnnee
{
    /// <summary>Quatre chiffres (« 2026 »).</summary>
    Annee,

    /// <summary>Date « jj/mm/aaaa » : l'année est celle de la date (clôture de l'exercice).</summary>
    DateJjMmAaaa,
}

/// <summary>Emplacement de l'année par rapport à son libellé (J37).</summary>
public enum EmplacementAnnee
{
    /// <summary>Sur la ligne du libellé, à sa droite.</summary>
    MemeLigne,

    /// <summary>Sur la ligne qui suit le libellé, sous lui (tolérance documentée dans le moteur : libellé et date ne sont pas sur la même ligne du PDF).</summary>
    SousLeLibelle,
}

/// <summary>Libellé repère d'un poste : texte, origine, date de constat ou de vérification (AAAA-MM-JJ) et, pour l'origine officielle, la référence (cerfa et code).</summary>
public sealed record Synonyme(string Libelle, OrigineSynonyme Origine, string Date, string? Reference = null);

/// <summary>
/// Règle d'association d'un poste ; <see cref="Parametre"/> : en-tête désigné (colonne) ou code de ligne, absent pour la même ligne. <see cref="Colonne"/> (J37, code de ligne seulement) : en-tête de repli quand le code est
/// absent de la ligne. <see cref="VideVautZero"/> (J37, avec <see cref="Colonne"/>) : un code lu sans aucun montant après lui, sur sa ligne, vaut 0 (case vide d'un tableau). <see cref="CodeSuivant"/> (J37, avec
/// <see cref="Colonne"/>) : code de la case suivante de la ligne ; le montant s'arrête avant lui (dans un tableau serré, le code de la case voisine touche le dernier groupe du montant).
/// J38 : <see cref="Tableau"/> (règle <see cref="TypeRegle.CelluleDeTableau"/> : identifiant du tableau) ; <see cref="VideAdmis"/> (règle « même ligne » : un libellé trouvé sans aucun montant à sa droite est
/// une ligne <b>vide</b>, non une erreur : la ligne n'imprime rien quand elle n'a pas de valeur).
/// J53 : <see cref="Grille"/> et <see cref="Rangee"/> (règle <see cref="TypeRegle.CelluleDeGrille"/> : identifiant de la grille, rangée lue ; la colonne est <see cref="Parametre"/>).
/// </summary>
public sealed record RegleAssociation(
    TypeRegle Type,
    string? Parametre = null,
    string? Colonne = null,
    bool VideVautZero = false,
    string? CodeSuivant = null,
    string? Tableau = null,
    bool VideAdmis = false,
    string? Grille = null,
    RangeeDeGrille? Rangee = null);

/// <summary>
/// Poste attendu dans un document : champ cible du module (code du champ), libellé en mots simples, synonymes et règle d'association.
/// <paramref name="Facultatif"/> est <b>réservé</b> (aucun effet en J36) : un poste dont le libellé est absent du document est toujours rapporté « non trouvé », qu'il soit facultatif ou non.
/// <paramref name="ChampCible"/> nul (J37, D53 point tranché par D56) : poste de <b>contrôle seul</b>, lu pour les contrôles de cohérence et montré en relecture, jamais applicable. <paramref name="Page"/> (J37) :
/// page logique où le poste est cherché (obligatoire si le descripteur déclare des pages) ; <paramref name="Section"/> : section de cette page qui le borne.
/// </summary>
public sealed record PosteAttendu(
    string Id,
    string? ChampCible,
    string LibellePoste,
    IReadOnlyList<Synonyme> Synonymes,
    RegleAssociation Regle,
    bool Facultatif = false,
    string? Page = null,
    string? Section = null);

/// <summary>
/// Contrôle de cohérence arithmétique : le poste <see cref="Total"/> est égal à la somme des <see cref="Termes"/> moins la somme des <see cref="TermesSoustraits"/> (J37). <see cref="ToleranceArrondi"/> :
/// les montants d'une liasse sont arrondis à l'euro, l'écart toléré est ⌊(n + 1) / 2⌋ euros, n étant le nombre de termes (chaque terme et le total sont à ± 0,5 €). <see cref="Informatif"/> : l'échec met les postes
/// concernés « à vérifier » sans autre effet, et un contrôle non évaluable est ignoré ; seul un contrôle informatif peut n'avoir qu'un terme (égalité de deux lectures).
/// <see cref="VidesVautZero"/> (J38) : un terme que le document laisse <b>vide</b> (colonne sans valeur d'un tableau) vaut 0 dans la somme.
/// </summary>
public sealed record ControleCoherence(
    string Id,
    string Total,
    IReadOnlyList<string> Termes,
    IReadOnlyList<string> TermesSoustraits,
    bool Informatif,
    bool ToleranceArrondi,
    bool VidesVautZero = false)
{
    public ControleCoherence(string id, string total, IReadOnlyList<string> termes)
        : this(id, total, termes, [], false, false)
    {
    }
}

/// <summary>
/// Forme et emplacement d'une vérification de millésime (J37) : libellé qui la porte, année lue attendue, sur quelle page logique (nul : tout le document, comme en J36).
/// <paramref name="Apres"/> (J53, retouche du 2026-12-09) : libellé d'ancrage ; seules les lignes situées plus bas que la ligne la plus haute qui le porte (même page) sont cherchées pour le libellé de l'année, la première ligne qui porte ce libellé décide (une ligne leurre placée plus haut est ignorée) ; nul : toute la page.
/// <paramref name="HauteurMax"/> (J40, emplacement « sous le libellé » seulement) : hauteur maximale en points (décimal : les types publics des descripteurs n'exposent aucun double) entre le libellé et la ligne qui porte l'année ; nul : la valeur par défaut du moteur (12 points).
/// </summary>
public sealed record VerificationMillesime(
    string? Page,
    string Libelle,
    int AnneeLue,
    FormeAnnee Forme = FormeAnnee.Annee,
    EmplacementAnnee Emplacement = EmplacementAnnee.MemeLigne,
    decimal? HauteurMax = null,
    string? Apres = null);

/// <summary>
/// Millésime attendu : année des revenus, et année lue sur le document derrière le libellé qui la porte (un avis de 2026 va avec les revenus 2025). J37 : la vérification principale peut être rattachée à une page
/// logique, lue sous forme de date et placée sous son libellé ; <see cref="Complements"/> : vérifications supplémentaires, <b>toutes obligatoires</b> (édition du formulaire et année de clôture d'une liasse).
/// </summary>
public sealed record MillesimeAttendu(
    int AnneeRevenus,
    int AnneeLue,
    string Libelle,
    string? Page = null,
    FormeAnnee Forme = FormeAnnee.Annee,
    EmplacementAnnee Emplacement = EmplacementAnnee.MemeLigne,
    IReadOnlyList<VerificationMillesime>? Complements = null,
    decimal? HauteurMax = null,
    string? Apres = null)
{
    /// <summary>Toutes les vérifications à passer : la principale puis les compléments.</summary>
    public IReadOnlyList<VerificationMillesime> Verifications =>
        [new VerificationMillesime(Page, Libelle, AnneeLue, Forme, Emplacement, HauteurMax, Apres), .. Complements ?? []];
}

/// <summary>Page logique d'un document (J37), par exemple « 2033-B » dans une liasse : retenue parmi les pages du PDF si <b>tous</b> ses repères y sont ; les autres pages sont ignorées.</summary>
/// <remarks>
/// <paramref name="Facultative"/> (J38) : page dont l'absence ne fait pas refuser le document (ses postes sont alors « non trouvés ») ; présente en plusieurs exemplaires, elle est inutilisable (postes « non trouvés »),
/// sans refus. Une page facultative n'est jamais un repère d'identité du document.
/// <paramref name="SuitDe"/> (J40) : la page physique retenue est celle qui <b>suit immédiatement</b> la page retenue de la page logique désignée (déclarée avant elle) ; celle-ci absente ou ambiguë, la page n'est pas retenue.
/// <see cref="ReperesLigneEntiere"/> (J40) : repères, requis comme les repères d'identité, dont le libellé normalisé est <b>toute la ligne</b> (un titre seul sur sa ligne : ni le sommaire qui le suit d'un numéro de page,
/// ni la version détaillée qui le suit d'un autre mot ne le portent).
/// </remarks>
public sealed record PageLogique(string Id, IReadOnlyList<string> ReperesIdentite, bool Facultative = false, string? SuitDe = null)
{
    public IReadOnlyList<string> ReperesLigneEntiere { get; init; } = [];

    /// <summary>
    /// Identifiant de la grille (J53) qui identifie cette page par sa <b>structure</b> (nombres alignés en colonnes, sans intitulé dans la couche texte) : la page est retenue si elle porte tous ses repères (éventuellement aucun)
    /// et si la grille y est reconnue. Nul : page identifiée par ses repères seulement.
    /// </summary>
    public string? Grille { get; init; }

    /// <summary>
    /// Page dont les glyphes sans correspondance Unicode (D55) ne font refuser le document que s'ils touchent une <b>ligne effectivement lue</b> (J53, D55 : ajout du 2026-12-09) ; sinon ils sont comptés et signalés, sans refus.
    /// Faux (défaut) : refus dès qu'un glyphe de la page est non résolu.
    /// </summary>
    public bool TolereGlyphesHorsLignesLues { get; init; }
}

/// <summary>Section d'une page logique (J37), du repère de début (inclus) au repère de fin (exclu, facultatif ; sinon fin de page) : borne la recherche des postes qui la désignent (cadre I et cadre II d'un tableau).</summary>
/// <remarks>
/// <paramref name="FinFacultative"/> (J38) : repère de fin absent de la page = la section va jusqu'au bas de la page ; présent plusieurs fois, la section reste ambiguë.
/// <paramref name="FinPremiere"/> (J39b) : le repère de fin est la <b>première</b> ligne sous le début qui le porte ; les suivantes (par exemple une phrase d'explication qui reprend les mêmes mots) sont ignorées au lieu de rendre la section ambiguë.
/// </remarks>
public sealed record SectionDePage(string Id, string Page, string Debut, string? Fin = null, bool FinFacultative = false, bool FinPremiere = false);

/// <summary>Colonne d'un tableau (J38) : identifiant et libellés de son en-tête (un en-tête peut être coupé sur deux lignes : un libellé court suffit à le situer, ses lettres les plus distinctives).</summary>
public sealed record ColonneDeTableau(string Id, IReadOnlyList<string> EnTetes);

/// <summary>
/// Tableau lu par colonnes (J38) : page logique et section qui le bornent, <see cref="PremiereLigne"/> (libellé de la première ligne de valeurs : les lignes au-dessus portent les en-têtes), colonnes de gauche à droite
/// ou dans un ordre quelconque (l'ordre vient de la position des en-têtes). <see cref="MarqueurDeBloc"/> (libellé qui ouvre un bloc, par bien) et <see cref="LignesDeBloc"/> (libellés des lignes à valeurs d'un bloc) :
/// plus d'un bloc portant des valeurs fait refuser le document (un seul bien par import).
/// </summary>
public sealed record TableauDePage(
    string Id,
    string Page,
    string Section,
    string PremiereLigne,
    IReadOnlyList<ColonneDeTableau> Colonnes,
    string? MarqueurDeBloc = null,
    IReadOnlyList<string>? LignesDeBloc = null);

/// <summary>Colonne d'une grille (J53) : identifiant et intervalle horizontal [<paramref name="De"/> ; <paramref name="A"/>[ (points PDF) dans lequel doit tomber l'abscisse de début d'un nombre pour lui être attribué.</summary>
public sealed record ColonneDeGrille(string Id, decimal De, decimal A);

/// <summary>
/// Grille de nombres sans intitulé (J53, D57 : ajout du 2026-12-09), lue <b>par positions</b> : colonnes par abscisse (intervalles déclarés, issus de la mise en page relevée), rangées par ordre vertical (structure fixe : deux rangées de
/// taux, un bloc par bien — adresse, bases, cotisations —, un comparatif de trois rangées, deux nombres isolés de la colonne du total). <paramref name="MargeAmbiguite"/> : un nombre dont l'abscisse est à cette distance (points) ou moins
/// d'une frontière de deux colonnes voisines est ambigu. Valeurs en decimal (aucun double dans les types publics).
/// </summary>
public sealed record GrilleDePage(string Id, string Page, IReadOnlyList<ColonneDeGrille> Colonnes, string ColonneTotal, decimal MargeAmbiguite = 3m);

/// <summary>
/// Descripteur d'un document importable (J36, D53) : données seulement, aucune règle fiscale. <see cref="ReperesIdentite"/> : libellés obligatoires, tous requis pour reconnaître le document.
/// <see cref="Titre"/> : nom du document en mots simples, affiché dans l'écran de relecture. <see cref="Version"/> est incrémentée à chaque modification (registre figé).
/// J37 : <see cref="Pages"/> (pages logiques, chacune avec ses repères) et <see cref="Sections"/> ; <see cref="ReperesIdentite"/> peut alors être vide.
/// </summary>
public sealed record DescripteurDocument(
    string Id,
    string Titre,
    int Version,
    ModuleCible Module,
    MillesimeAttendu Millesime,
    IReadOnlyList<string> ReperesIdentite,
    IReadOnlyList<PosteAttendu> Postes,
    IReadOnlyList<ControleCoherence> Controles,
    IReadOnlyList<PageLogique> Pages,
    IReadOnlyList<SectionDePage> Sections)
{
    /// <summary>
    /// Codes de ligne imprimés par le formulaire (J37), y compris ceux des cases non lues : le moteur ne prend jamais l'un d'eux pour un montant (une case vide suivie du code de la colonne voisine) et reconnaît un autre code
    /// à la place du code attendu. Les codes des postes à règle « code de ligne » y sont toujours ajoutés par le moteur.
    /// </summary>
    public IReadOnlyList<string> CodesDeLigne { get; init; } = [];

    /// <summary>Codes « dont » du formulaire (J37) : jamais le code d'une ligne lue, jamais un montant ; disjoints de <see cref="CodesDeLigne"/> et des codes des postes.</summary>
    public IReadOnlyList<string> CodesDont { get; init; } = [];

    /// <summary>Tableaux lus par colonnes (J38), vide pour les descripteurs de J36 et J37.</summary>
    public IReadOnlyList<TableauDePage> Tableaux { get; init; } = [];

    /// <summary>Grilles de nombres sans intitulé, lues par positions (J53) ; vide pour tout descripteur publié avant J53.</summary>
    public IReadOnlyList<GrilleDePage> Grilles { get; init; } = [];

    /// <summary>
    /// Réserve générale du document (J40, D59) : si elle est présente, <b>aucune</b> valeur lue n'est « lue », quelle que soit l'origine de son synonyme : au plus « à vérifier », la réserve en motif. Pour un document dont la
    /// mise en page n'est connue que d'un seul exemplaire (bilan d'un cabinet) ; nulle pour les descripteurs publiés avant J40.
    /// </summary>
    public string? Reserve { get; init; }

    public DescripteurDocument(
        string id,
        string titre,
        int version,
        ModuleCible module,
        MillesimeAttendu millesime,
        IReadOnlyList<string> reperesIdentite,
        IReadOnlyList<PosteAttendu> postes,
        IReadOnlyList<ControleCoherence> controles)
        : this(id, titre, version, module, millesime, reperesIdentite, postes, controles, [], [])
    {
    }
}
