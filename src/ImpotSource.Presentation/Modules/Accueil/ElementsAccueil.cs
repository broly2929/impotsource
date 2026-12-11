namespace ImpotSource.Presentation.Modules.Accueil;

/// <summary>Les six tâches de la page d'accueil, dans l'ordre du cadrage § 3.2.</summary>
public enum IdTache
{
    ConnaitreImpot,
    VerifierTaxeFonciere,
    DeclarerLocationMeublee,
    ImporterDocuments,
    ComparerOptions,
    OuvrirExemple,
}

/// <summary>Ce que l'application doit faire après une tâche : rien, ou proposer la fenêtre des exemples (c'est elle, pas la coquille, qui l'ouvre).</summary>
public enum SuiteTache
{
    Aucune,
    ProposerExemples,
}

/// <summary>État d'une étape conseillée, toujours dit en toutes lettres (jamais par la seule couleur).</summary>
public enum EtatEtape
{
    AFaire,
    Fait,
    SansObjet,
}

/// <summary>Une tâche : libellé annoncé, libellé avec touche d'accès (« _ » devant la lettre), touche, une seule tâche est l'action principale de l'écran.</summary>
public sealed record TacheAccueil(IdTache Id, string Libelle, string LibelleAvecTouche, char Touche, bool EstPrincipale);

/// <summary>Une étape conseillée : état lu sur l'existant (jamais calculé ici), phrase qui le dit, module où se rend le bouton « Aller ».</summary>
public sealed record EtapeAccueil(int Numero, string Titre, EtatEtape Etat, string EtatAffiche, string Phrase, IModule Module)
{
    /// <summary>Nom accessible du bouton « Aller » de l'étape : le bouton dit où il mène (quatre boutons « Aller » seraient indiscernables).</summary>
    public string NomBouton => TextesAccueil.LibelleAller + " : " + Titre;
}

/// <summary>Un emplacement d'import : le document, où l'importer, et (sauf pour la déclaration, texte seul) le module où se rend le bouton.</summary>
public sealed record EmplacementImport(string Document, string Emplacement, IModule? Module, string LibelleAller)
{
    /// <summary>Vrai si l'emplacement a un bouton « Aller au module … ».</summary>
    public bool ABouton => Module is not null;
}
