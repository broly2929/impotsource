using System;
using System.Collections.Generic;
using System.Linq;

namespace ImpotSource.Core;

/// <summary>Zone géographique de la grille de taux par défaut (CGI art. 204 H III).</summary>
public enum ZoneGrille
{
    Metropole,
    GuadeloupeMartiniqueReunion,
    GuyaneMayotte,
}

/// <summary>Ligne d'une grille : borne inférieure de la base mensuelle (incluse) et taux applicable (fraction, 0,005 = 0,5 %).</summary>
public sealed record LigneGrille(decimal Borne, decimal Taux);

/// <summary>
/// Grille de taux par défaut d'une zone, applicable à compter d'une date (CGI art. 204 H III). Première ligne : borne 0 et taux 0 ;
/// bornes et taux strictement croissants ; taux dans [0 ; 1[.
/// </summary>
public sealed record GrilleTauxNeutre
{
    public GrilleTauxNeutre(ZoneGrille zone, DateOnly applicableDepuis, IReadOnlyList<LigneGrille> lignes, SourceFiscale source)
    {
        ArgumentNullException.ThrowIfNull(lignes);
        ArgumentNullException.ThrowIfNull(source);
        if (!Enum.IsDefined(zone))
        {
            throw new ArgumentException("Zone de grille inconnue.", nameof(zone));
        }

        var copie = lignes.ToArray();
        if (copie.Length < 2)
        {
            throw new ArgumentException("Une grille comporte au moins deux lignes (0 % puis un premier taux).", nameof(lignes));
        }

        if (copie.Any(l => l is null))
        {
            throw new ArgumentException("Une ligne de grille est null.", nameof(lignes));
        }

        if (copie[0].Borne != 0m || copie[0].Taux != 0m)
        {
            throw new ArgumentException("La première ligne d'une grille est la borne 0 au taux de 0 %.", nameof(lignes));
        }

        for (var i = 0; i < copie.Length; i++)
        {
            if (copie[i].Taux < 0m || copie[i].Taux >= 1m)
            {
                throw new ArgumentException("Chaque taux d'une grille doit être dans [0 ; 1[.", nameof(lignes));
            }

            if (i > 0 && (copie[i].Borne <= copie[i - 1].Borne || copie[i].Taux <= copie[i - 1].Taux))
            {
                throw new ArgumentException("Les bornes et les taux d'une grille doivent être strictement croissants.", nameof(lignes));
            }
        }

        Zone = zone;
        ApplicableDepuis = applicableDepuis;
        Lignes = Array.AsReadOnly(copie);
        Source = source;
    }

    public ZoneGrille Zone { get; }

    /// <summary>Premier jour d'application de la grille (revenus versés à compter de cette date).</summary>
    public DateOnly ApplicableDepuis { get; }

    public IReadOnlyList<LigneGrille> Lignes { get; }

    public SourceFiscale Source { get; }
}

/// <summary>
/// Paramètres du prélèvement à la source (jalon J7) : arrondis (taux à une décimale, numérateur et acomptes à l'euro), seuil du taux nul (204 H II),
/// grilles de taux par défaut (204 H III), seuil de modulation et pondération (204 J), périodicité et seuil des acomptes (204 C, 1663 C).
/// Les décimales d'arrondi sont des paramètres (nombre de décimales conservées, arrondi au plus proche, 0,5 compté pour 1).
/// </summary>
public sealed record ParametresPas
{
    public ParametresPas(
        ParametreFiscal arrondiTauxDecimales, ParametreFiscal arrondiNumerateurDecimales, ParametreFiscal seuilTauxNulParPart,
        ParametreFiscal seuilModulationBaisse, ParametreFiscal ponderationNumerateurJanvierAout, ParametreFiscal ponderationDenominateur,
        ParametreFiscal acomptesParAnMensuel, ParametreFiscal acomptesParAnTrimestriel, ParametreFiscal arrondiAcomptesDecimales,
        ParametreFiscal seuilVersementAcompte, IReadOnlyList<GrilleTauxNeutre> grilles)
    {
        ArrondiTauxDecimales = Decimales(arrondiTauxDecimales, nameof(arrondiTauxDecimales));
        ArrondiNumerateurDecimales = Decimales(arrondiNumerateurDecimales, nameof(arrondiNumerateurDecimales));
        SeuilTauxNulParPart = ValidationParametres.StrictementPositif(seuilTauxNulParPart, nameof(seuilTauxNulParPart));
        SeuilModulationBaisse = ValidationParametres.TauxOuvert(seuilModulationBaisse, nameof(seuilModulationBaisse));
        PonderationNumerateurJanvierAout = ValidationParametres.StrictementPositif(ponderationNumerateurJanvierAout, nameof(ponderationNumerateurJanvierAout));
        PonderationDenominateur = ValidationParametres.StrictementPositif(ponderationDenominateur, nameof(ponderationDenominateur));
        if (ponderationNumerateurJanvierAout.Valeur != decimal.Truncate(ponderationNumerateurJanvierAout.Valeur)
            || ponderationDenominateur.Valeur != decimal.Truncate(ponderationDenominateur.Valeur)
            || ponderationNumerateurJanvierAout.Valeur >= ponderationDenominateur.Valeur)
        {
            throw new ArgumentException("La pondération est une fraction d'entiers strictement comprise entre 0 et 1 (2/3 pour janvier à août).", nameof(ponderationNumerateurJanvierAout));
        }

        AcomptesParAnMensuel = EntierPositif(acomptesParAnMensuel, nameof(acomptesParAnMensuel));
        AcomptesParAnTrimestriel = EntierPositif(acomptesParAnTrimestriel, nameof(acomptesParAnTrimestriel));
        ArrondiAcomptesDecimales = Decimales(arrondiAcomptesDecimales, nameof(arrondiAcomptesDecimales));
        SeuilVersementAcompte = ValidationParametres.StrictementPositif(seuilVersementAcompte, nameof(seuilVersementAcompte));
        ArgumentNullException.ThrowIfNull(grilles);
        var copie = grilles.ToArray();
        if (copie.Any(g => g is null))
        {
            throw new ArgumentException("Une grille est null.", nameof(grilles));
        }

        foreach (var zone in Enum.GetValues<ZoneGrille>())
        {
            if (!copie.Any(g => g.Zone == zone))
            {
                throw new ArgumentException(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Aucune grille pour la zone {zone}."), nameof(grilles));
            }
        }

        if (copie.GroupBy(g => (g.Zone, g.ApplicableDepuis)).Any(g => g.Count() > 1))
        {
            throw new ArgumentException("Plusieurs grilles pour une même zone et une même date d'application.", nameof(grilles));
        }

        Grilles = Array.AsReadOnly(copie);
    }

    private static ParametreFiscal EntierPositif(ParametreFiscal p, string nom)
    {
        ValidationParametres.StrictementPositif(p, nom);
        if (p.Valeur != decimal.Truncate(p.Valeur))
        {
            throw new ArgumentOutOfRangeException(nom, p.Valeur, "La valeur doit être un nombre entier.");
        }

        return p;
    }

    private static ParametreFiscal Decimales(ParametreFiscal p, string nom)
    {
        ArgumentNullException.ThrowIfNull(p, nom);
        if (p.Valeur < 0m || p.Valeur > 4m || p.Valeur != decimal.Truncate(p.Valeur))
        {
            throw new ArgumentOutOfRangeException(nom, p.Valeur, "Le nombre de décimales est un entier de 0 à 4.");
        }

        return p;
    }

    /// <summary>Taux : nombre de décimales de l'arrondi (1), 0,50 compté pour un (CGI art. 204 H I-3).</summary>
    public ParametreFiscal ArrondiTauxDecimales { get; }

    /// <summary>Numérateur E du taux : nombre de décimales de l'arrondi (0 = euro le plus proche, fiche de calcul du simulateur officiel).</summary>
    public ParametreFiscal ArrondiNumerateurDecimales { get; }

    /// <summary>Taux nul (204 H II) : revenu fiscal de référence strictement inférieur à ce montant par part (29 310 €).</summary>
    public ParametreFiscal SeuilTauxNulParPart { get; }

    /// <summary>Modulation à la baisse (204 J III-1) : écart strictement supérieur à 5 % entre le prélèvement estimé et celui sans modulation.</summary>
    public ParametreFiscal SeuilModulationBaisse { get; }

    /// <summary>Pondération du taux de janvier à août (204 J III-4) : numérateur (2).</summary>
    public ParametreFiscal PonderationNumerateurJanvierAout { get; }

    /// <summary>Pondération (204 J III-4) : dénominateur commun (3) ; septembre à décembre pèse (3 − 2)/3.</summary>
    public ParametreFiscal PonderationDenominateur { get; }

    /// <summary>Acomptes mensuels : nombre d'échéances par an (12).</summary>
    public ParametreFiscal AcomptesParAnMensuel { get; }

    /// <summary>Acomptes trimestriels : nombre d'échéances par an (4).</summary>
    public ParametreFiscal AcomptesParAnTrimestriel { get; }

    /// <summary>Acomptes : nombre de décimales de l'arrondi (0 = euro le plus proche, 0,50 compté pour 1).</summary>
    public ParametreFiscal ArrondiAcomptesDecimales { get; }

    /// <summary>Seuil de 5 € de l'art. 1663 C : paramètre conservé mais NON APPLIQUÉ par <see cref="Acomptes"/> (le simulateur officiel affiche 3 € et 6 € : V87).</summary>
    public ParametreFiscal SeuilVersementAcompte { get; }

    /// <summary>Grilles de taux par défaut : une par zone et par date d'application.</summary>
    public IReadOnlyList<GrilleTauxNeutre> Grilles { get; }
}
