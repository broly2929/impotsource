using System;

namespace ImpotSource.Core;

/// <summary>
/// Taux des frais de gestion de la fiscalité directe locale d'une catégorie de taxes (CGI art. 1641) : frais de dégrèvement et de non-valeurs (I), frais d'assiette et de recouvrement (II)
/// et total (somme des deux). Chaque taux est une fraction (0,03 pour 3 %), strictement comprise entre 0 et 1.
/// </summary>
public sealed record TauxFraisTaxeFonciere
{
    public TauxFraisTaxeFonciere(ParametreFiscal degrevement, ParametreFiscal assiette, ParametreFiscal total)
    {
        Degrevement = ValidationParametres.TauxOuvert(degrevement, nameof(degrevement));
        Assiette = ValidationParametres.TauxOuvert(assiette, nameof(assiette));
        Total = ValidationParametres.TauxOuvert(total, nameof(total));
        if (Degrevement.Valeur + Assiette.Valeur != Total.Valeur)
        {
            throw new ArgumentException("Le taux total des frais doit être la somme des taux de dégrèvement et d'assiette.", nameof(total));
        }
    }

    /// <summary>Frais de dégrèvement et de non-valeurs (CGI art. 1641, I).</summary>
    public ParametreFiscal Degrevement { get; }

    /// <summary>Frais d'assiette et de recouvrement (CGI art. 1641, II).</summary>
    public ParametreFiscal Assiette { get; }

    /// <summary>Total des frais, appliqué à la somme des cotisations arrondies de la catégorie (V132).</summary>
    public ParametreFiscal Total { get; }
}

/// <summary>
/// Paramètres de la taxe foncière sur les propriétés bâties 2026 (jalon J25, D47) : taux des frais de l'art. 1641 par catégorie de taxes, seuil de mise en recouvrement (art. 1657, 2) et
/// abattement de l'art. 1388. Aucun taux communal : les taux de chaque collectivité sont saisis depuis l'avis.
/// </summary>
public sealed record ParametresTaxeFonciere
{
    public ParametresTaxeFonciere(
        int anneeRevenus, TauxFraisTaxeFonciere tfpb, TauxFraisTaxeFonciere gemapi, TauxFraisTaxeFonciere tse, TauxFraisTaxeFonciere taxeIdf, TauxFraisTaxeFonciere syndicats,
        TauxFraisTaxeFonciere teom, TauxFraisTaxeFonciere teomPartIncitative, ParametreFiscal seuilMiseEnRecouvrement, ParametreFiscal tauxAbattementArt1388)
    {
        if (anneeRevenus < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(anneeRevenus), anneeRevenus, "L'année des revenus doit être strictement positive.");
        }

        ArgumentNullException.ThrowIfNull(tfpb);
        ArgumentNullException.ThrowIfNull(gemapi);
        ArgumentNullException.ThrowIfNull(tse);
        ArgumentNullException.ThrowIfNull(taxeIdf);
        ArgumentNullException.ThrowIfNull(syndicats);
        ArgumentNullException.ThrowIfNull(teom);
        ArgumentNullException.ThrowIfNull(teomPartIncitative);
        if (gemapi.Total.Valeur != tfpb.Total.Valeur)
        {
            throw new ArgumentException("La GEMAPI est regroupée avec la TFPB (commune, EPCI) : même taux total de frais requis.", nameof(gemapi));
        }

        if (taxeIdf.Total.Valeur != syndicats.Total.Valeur)
        {
            throw new ArgumentException("La taxe additionnelle d'Île-de-France est regroupée avec les syndicats : même taux total de frais requis.", nameof(taxeIdf));
        }

        AnneeRevenus = anneeRevenus;
        Tfpb = tfpb;
        Gemapi = gemapi;
        Tse = tse;
        TaxeIdf = taxeIdf;
        Syndicats = syndicats;
        Teom = teom;
        TeomPartIncitative = teomPartIncitative;
        SeuilMiseEnRecouvrement = ValidationParametres.StrictementPositif(seuilMiseEnRecouvrement, nameof(seuilMiseEnRecouvrement));
        TauxAbattementArt1388 = ValidationParametres.TauxOuvert(tauxAbattementArt1388, nameof(tauxAbattementArt1388));
    }

    /// <summary>Année des revenus du millésime (2025 pour revenus 2025 / imposition 2026, taxe foncière 2026).</summary>
    public int AnneeRevenus { get; }

    /// <summary>TFPB de la commune et de l'EPCI à fiscalité propre : 2 % + 1 % = 3 %.</summary>
    public TauxFraisTaxeFonciere Tfpb { get; }

    /// <summary>Taxe GEMAPI : 2 % + 1 % = 3 %.</summary>
    public TauxFraisTaxeFonciere Gemapi { get; }

    /// <summary>Taxe spéciale d'équipement : 3,6 % + 5,4 % = 9 %.</summary>
    public TauxFraisTaxeFonciere Tse { get; }

    /// <summary>Taxe additionnelle spéciale annuelle d'Île-de-France : 3,6 % + 4,4 % = 8 %.</summary>
    public TauxFraisTaxeFonciere TaxeIdf { get; }

    /// <summary>Syndicats de communes : 3,6 % + 4,4 % = 8 %.</summary>
    public TauxFraisTaxeFonciere Syndicats { get; }

    /// <summary>TEOM, cas général : 3,6 % + 4,4 % = 8 %.</summary>
    public TauxFraisTaxeFonciere Teom { get; }

    /// <summary>TEOM entière (part fixe comprise) pendant les cinq premières années de la part incitative : 2 % + 1 % = 3 % (CGI art. 1641, I-A, h).</summary>
    public TauxFraisTaxeFonciere TeomPartIncitative { get; }

    /// <summary>Seuil de mise en recouvrement : 12 € (CGI art. 1657, 2) ; un total strictement inférieur n'est pas mis en recouvrement.</summary>
    public ParametreFiscal SeuilMiseEnRecouvrement { get; }

    /// <summary>
    /// Abattement de 50 % de la valeur locative cadastrale (CGI art. 1388) ; la base nette est saisie depuis l'avis : ce taux n'entre dans aucun calcul du jalon J25. Conservé pour l'écran du jalon J26 (aide « valeur locative cadastrale
    /// vers base nette »).
    /// </summary>
    public ParametreFiscal TauxAbattementArt1388 { get; }
}
