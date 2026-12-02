using ImpotSource.Core;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Regles;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>Aides de test du module « Location meublée » : saisie comme le ferait l'utilisateur (textes). Foyers fictifs seulement.</summary>
internal static class OutilsLmnp
{
    internal static ParametresLmnp Parametres { get; } = FabriqueParametres.Lmnp(2025);

    internal static ModuleLmnp Nouveau() => new(Parametres);

    /// <summary>Bien de titulaire <paramref name="t"/> avec une construction (20 000 € sur 20 ans, soit 1 000 € de dotation par an) mise en service le 01/01/2025.</summary>
    internal static BienSaisie Bien(ModuleLmnp m, string loyers, TitulaireLmnp t = TitulaireLmnp.Declarant1, string valeur = "20 000", string duree = "20", string mes = "01/01/2025")
    {
        using (m.GrouperModifications())
        {
            var b = m.AjouterBien();
            b.Libelle.Texte = "Studio";
            b.Titulaire = t;
            b.Loyers.Texte = loyers;
            var i = b.AjouterImmobilisation();
            i.Libelle.Texte = "Murs";
            i.Nature = NatureImmobilisation.Construction;
            i.Valeur.Texte = valeur;
            i.DureeAnnees.Texte = duree;
            i.MiseEnService.Texte = mes;
            return b;
        }
    }

    /// <summary>Exemple officiel transposé (BOI-BIC-AMT-20-40-10-20 § 90) : loyers 2 500, charges financières 1 000, mobilier 15 250 sur 5 ans au 01/01/2025 : déduit 1 500, différé 1 550.</summary>
    internal static BienSaisie BienE3(ModuleLmnp m)
    {
        using (m.GrouperModifications())
        {
            var b = m.AjouterBien();
            b.Libelle.Texte = "Meublé E3";
            b.Loyers.Texte = "2 500";
            var c = b.AjouterCharge();
            c.Libelle.Texte = "Intérêts";
            c.Nature = NatureChargeLmnp.ChargesFinancieres;
            c.Montant.Texte = "1000";
            var i = b.AjouterImmobilisation();
            i.Libelle.Texte = "Mobilier";
            i.Nature = NatureImmobilisation.Mobilier;
            i.Valeur.Texte = "15 250";
            i.DureeAnnees.Texte = "5";
            i.MiseEnService.Texte = "01/01/2025";
            return b;
        }
    }
}
