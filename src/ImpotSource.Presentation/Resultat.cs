using System;
using System.Collections.Generic;
using System.Linq;
using ImpotSource.Core;

namespace ImpotSource.Presentation;

/// <summary>Ligne du résultat détaillé : libellé, valeur brute (decimal du moteur) et valeur formatée en fr-FR.</summary>
/// <param name="Cle">Clé stable (<see cref="ClesResultat"/>).</param>
/// <param name="Libelle">Libellé français.</param>
/// <param name="Valeur">Valeur brute du moteur (euros, parts, ou pourcentage pour le taux de PAS).</param>
/// <param name="Affichage">Valeur formatée.</param>
public sealed record LigneResultat(string Cle, string Libelle, decimal Valeur, string Affichage);

/// <summary>Partie du calcul d'où provient une ligne de trace.</summary>
public enum SectionTrace
{
    Impot,
    PrelevementSource,

    /// <summary>Trace du module « Location meublée » (J19).</summary>
    LocationMeublee,

    /// <summary>Trace du module « Taxe foncière » (J26).</summary>
    TaxeFonciere,
}

/// <summary>Ligne de trace formatée : libellé, base, taux, montant, référence et code du moteur, avec les valeurs brutes.</summary>
public sealed record LigneTraceAffichee(
    SectionTrace Section, string Libelle, string Base, string Taux, string Montant, string Reference, string Code, decimal BaseBrute, decimal TauxBrut, decimal MontantBrut);

/// <summary>Résultat détaillé d'un calcul : lignes, trace (impôt puis prélèvement à la source) et résultat brut du moteur.</summary>
public sealed class ResultatDetaille
{
    internal ResultatDetaille(ResultatImpotFoyer moteur, IReadOnlyList<LigneResultat> lignes, IReadOnlyList<LigneTraceAffichee> trace, LmnpAffiche? lmnp = null)
    {
        Moteur = moteur;
        Lignes = lignes;
        Trace = trace;
        Lmnp = lmnp;
    }

    /// <summary>Résultat du moteur dont les lignes sont tirées (aucun recalcul).</summary>
    public ResultatImpotFoyer Moteur { get; }

    public IReadOnlyList<LigneResultat> Lignes { get; }

    public IReadOnlyList<LigneTraceAffichee> Trace { get; }

    /// <summary>Résultat de la location meublée (J15, D42) ; null si aucune case de location meublée n'est saisie.</summary>
    public LmnpAffiche? Lmnp { get; }

    /// <summary>Ligne par clé.</summary>
    public LigneResultat Ligne(string cle) => Lignes.FirstOrDefault(l => l.Cle == cle) ?? throw new ArgumentException("Ligne inconnue : " + cle, nameof(cle));

    /// <summary>Construit les lignes et la trace à partir du résultat du moteur (PAS compris) ; <paramref name="lmnp"/> : paramètres de la location meublée du millésime (seuils des alertes).</summary>
    internal static ResultatDetaille Construire(ResultatImpotFoyer r, ParametresLmnp? lmnp = null)
    {
        var pas = r.PrelevementSource ?? throw new ArgumentException("Le résultat du moteur doit comporter le prélèvement à la source.", nameof(r));
        var reg = pas.Regularisation;
        var lignes = new List<LigneResultat>
        {
            Euros(ClesResultat.RevenuBrutGlobal, "Revenu brut global", r.RevenuImposable.RevenuBrutGlobal),
            Euros(ClesResultat.RevenuNetImposable, "Revenu net imposable", r.RevenuImposable.RevenuImposable),
            new(ClesResultat.NombreParts, "Nombre de parts", r.Impot.QuotientFamilial.NombreParts, Formats.Parts(r.Impot.QuotientFamilial.NombreParts)),
            Euros(ClesResultat.DroitsSimples, "Droits simples (barème après quotient familial et plafonnement, avant décote)", r.Impot.ImpotAvantDecote),
            Euros(ClesResultat.Decote, "Décote", r.Impot.Decote.Decote),
            Euros(ClesResultat.Reductions, "Réductions d'impôt", r.Reductions),
            Euros(ClesResultat.Credits, "Crédits d'impôt", r.Credit2Ck + r.ReductionsCredits.TotalCredits),
            Euros(ClesResultat.Pfu, "Prélèvement forfaitaire unique (PFU)", r.Pfu.Montant),
            Euros(ClesResultat.Cehr, "Contribution exceptionnelle sur les hauts revenus (CEHR)", r.Cehr.Contribution),
            Euros(ClesResultat.Cdhr, "Contribution différentielle sur les hauts revenus (CDHR)", r.Cdhr.Contribution),
            Euros(ClesResultat.PrelevementsSociaux, "Prélèvements sociaux", r.PrelevementsSociaux.Total),
            Euros(ClesResultat.ImpotNet, "Impôt net (négatif : restitution)", r.ImpotNet),
            Euros(ClesResultat.Rfr, "Revenu fiscal de référence", r.RfrRetenu),
            new(ClesResultat.TauxPas, "Taux de prélèvement à la source du foyer", pas.TauxFoyer.Taux, Formats.Pourcentage(pas.TauxFoyer.Taux)),
            Euros(ClesResultat.MontantMisEnRecouvrement, "Impôt mis en recouvrement", r.MontantMisEnRecouvrement),
            Euros(ClesResultat.Restitution, "Restitution", r.Restitution),
            Euros(ClesResultat.PasPreleve, "Prélèvement à la source déjà prélevé", reg.PasPreleve),
            Euros(ClesResultat.AcomptesVerses, "Acomptes déjà versés", reg.AcomptesVerses),
            Euros(ClesResultat.SoldeImpot, "Solde de l'impôt après prélèvement à la source et acomptes (négatif : remboursé)", reg.Solde),
            Euros(ClesResultat.MontantAPayer, "Montant à payer", reg.MontantAPayer),
            Euros(ClesResultat.MontantRembourse, "Montant remboursé", reg.MontantRembourse),
        };
        LmnpAffiche? affichage = null;
        if (r.RevenuImposable.Lmnp is { } resultatLmnp)
        {
            affichage = LmnpAffiche.Construire(resultatLmnp, lmnp ?? throw new ArgumentException("Les paramètres de la location meublée sont requis pour afficher son résultat.", nameof(lmnp)));
            lignes.Insert(2, affichage.Resultat);
            lignes.Insert(3, affichage.AssiettePs);
        }

        var trace = r.Trace.Select(l => LigneDeTrace(SectionTrace.Impot, l)).Concat(pas.Trace.Select(l => LigneDeTrace(SectionTrace.PrelevementSource, l))).ToList();
        return new ResultatDetaille(r, lignes, trace, affichage);
    }

    private static LigneResultat Euros(string cle, string libelle, decimal valeur) => new(cle, libelle, valeur, Formats.Euros(valeur));

    // Colonne « Taux » vide si le taux de la ligne vaut 0 : par convention du moteur, une ligne de trace sans taux porte 0 (« sans objet », cf. AbattementSpecial,
    // colonne Taux à 0) ; un vrai taux nul n'a pas de ligne à afficher. La valeur brute (Taux) reste disponible dans la ligne.
    internal static LigneTraceAffichee LigneDeTrace(SectionTrace section, LigneTrace l) => new(
        section, l.Libelle, Formats.Euros(l.Base), l.Taux == 0m ? string.Empty : Formats.Pourcentage(l.Taux * 100m), Formats.Euros(l.Montant), l.Reference, l.Code,
        l.Base, l.Taux, l.Montant);
}
