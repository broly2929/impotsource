namespace ImpotSource.Presentation;

/// <summary>Contenu de la fenêtre « À propos » (D30) : nom, version, millésime, mention légale (SPEC § 1), licence MIT, composants tiers. Lecture seule, sans E/S.</summary>
public sealed class APropos
{
    internal APropos(string millesime)
    {
        Millesime = millesime;
    }

    public string Nom => InformationsApplication.Nom;

    public string Version => InformationsApplication.Version;

    /// <summary>« Revenus 2025 — imposition 2026 ».</summary>
    public string Millesime { get; }

    public string MentionLegale => ImpotSource.Optimiseur.Optimiseur.MentionLegale;

    public string LicenceMit => InformationsApplication.TexteLicenceMit;

    public string ComposantsTiers => InformationsApplication.ComposantsTiers;

    /// <summary>Texte affiché dans la zone en lecture seule de la fenêtre.</summary>
    public string TexteComplet =>
        Nom + " " + Version + "\n" + Millesime + "\n\n" + MentionLegale + "\n\nLicence du projet (MIT)\n\n" + LicenceMit + "\n\n" + ComposantsTiers + "\n";
}
