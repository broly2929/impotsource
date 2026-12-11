using System;
using System.Collections.Generic;
using System.Linq;

namespace ImpotSource.Presentation.Modules.TaxeFonciere;

public sealed partial class ModuleTaxeFonciere
{
    private IChampAvecAide? _entreeAideSelectionnee;

    /// <summary>Aide générale du module (fenêtre d'aide).</summary>
    public string AideGenerale => AideChampsTaxeFonciere.AideGenerale(_parametres);

    /// <summary>Guide d'utilisation en lecture seule (J49) : blocs du fichier <c>docs/guide/guide-taxe-fonciere.md</c> embarqué, affichés sous l'aide générale dans la fenêtre d'aide.</summary>
    public IReadOnlyList<BlocAide> Guide => GuideTaxeFonciere.Blocs;

    /// <summary>Tous les éléments qui portent une aide, dans l'ordre de l'écran : la fenêtre d'aide affiche l'aide de chacun.</summary>
    public IReadOnlyList<IChampAvecAide> EntreesAide { get; private set; } = [];

    /// <summary>Élément mis en évidence dans la fenêtre d'aide (celui dont le bouton « ? » a été cliqué) ; null si aucun.</summary>
    public IChampAvecAide? EntreeAideSelectionnee
    {
        get => _entreeAideSelectionnee;
        set
        {
            if (value is not null && !EntreesAide.Contains(value))
            {
                throw new ArgumentException("Cet élément n'appartient pas au module.", nameof(value));
            }

            if (!ReferenceEquals(_entreeAideSelectionnee, value))
            {
                _entreeAideSelectionnee = value;
                Notifier(nameof(EntreeAideSelectionnee));
            }
        }
    }

    /// <summary>Levé à chaque demande d'aide (bouton « ? »), même pour l'élément déjà sélectionné : la fenêtre d'aide le ramène alors à l'écran.</summary>
    public event EventHandler? AideDemandee;

    /// <summary>Sélectionne l'élément dans la fenêtre d'aide (bouton « ? » d'un champ) ; null désélectionne. <see cref="AideDemandee"/> est levé à chaque appel.</summary>
    public void SelectionnerAide(IChampAvecAide? entree)
    {
        EntreeAideSelectionnee = entree;
        AideDemandee?.Invoke(this, EventArgs.Empty);
    }

    private void InitialiserAide()
    {
        var entrees = new List<IChampAvecAide> { RevenuNet, ValeurLocative };
        foreach (var ligne in Lignes)
        {
            entrees.AddRange(ligne.Champs);
        }

        entrees.Add(Teom.Taux);
        entrees.Add(Teom.BaseAvis);
        entrees.Add(Teom.PartIncitative);
        entrees.Add(Teom.CinqPremieresAnnees);
        entrees.Add(Teom.CotisationAvis);
        entrees.AddRange([FraisTfpbEtGemapi, FraisSyndicatsEtTaxeIdf, FraisTse, FraisTeom, TotalAvis, MontantAPayerAvis]);
        // « Ma situation » (J27, D49) : rubrique sur la personne décrite, puis chaque champ, puis les rubriques sur les bases, les dispositifs et le fichier.
        entrees.Add(new RubriqueAideTaxeFonciere("situation.personne", "Ma situation : personne décrite", AideChampsTaxeFonciere.SituationPersonne));
        entrees.AddRange([Situation.DateNaissance, Situation.AspaOuAsi, Situation.Aah, Situation.Occupation, Situation.MaintienOrigine, Situation.MaintienAnnee, Situation.QuotePart, Situation.Rfr, Situation.Parts]);
        entrees.Add(new RubriqueAideTaxeFonciere("situation.bases", "Ma situation : bases et dispositifs", AideChampsTaxeFonciere.SituationBases(_dispositifs)));
        entrees.Add(new RubriqueAideTaxeFonciere("situation.fichier", "Ma situation : fichier et version", AideChampsTaxeFonciere.SituationFichier));
        EntreesAide = entrees;
    }
}
