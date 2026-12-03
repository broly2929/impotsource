using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace ImpotSource.Presentation.Parcours;

/// <summary>
/// Recherche dans le glossaire d'un parcours (J33, D50) : simple filtre local, sans effet sur le foyer ni sur aucun calcul. Une entrée est retenue si son terme, son mot simple ou son explication contient le texte saisi
/// (espaces de début et de fin ignorés), sans tenir compte de la casse (comparaison ordinale, indépendante de la culture) ; texte vide : toutes les entrées. L'ordre du glossaire est conservé.
/// </summary>
public sealed class RechercheGlossaire : INotifyPropertyChanged
{
    /// <summary>Libellé de la zone de saisie (et son nom accessible).</summary>
    public const string LibelleZone = "Rechercher un mot";

    private readonly Glossaire _glossaire;
    private string _texte = string.Empty;
    private IReadOnlyList<EntreeGlossaire> _entreesFiltrees;

    public RechercheGlossaire(Glossaire glossaire)
    {
        _glossaire = glossaire ?? throw new ArgumentNullException(nameof(glossaire));
        _entreesFiltrees = glossaire.Entrees;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Texte saisi ; nul est lu comme vide.</summary>
    public string Texte
    {
        get => _texte;
        set
        {
            var nouveau = value ?? string.Empty;
            if (string.Equals(nouveau, _texte, StringComparison.Ordinal))
            {
                return;
            }

            _texte = nouveau;
            _entreesFiltrees = Filtrer(nouveau.Trim());
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Texte)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(EntreesFiltrees)));
        }
    }

    /// <summary>Entrées retenues, dans l'ordre du glossaire.</summary>
    public IReadOnlyList<EntreeGlossaire> EntreesFiltrees => _entreesFiltrees;

    private IReadOnlyList<EntreeGlossaire> Filtrer(string mot) =>
        mot.Length == 0
            ? _glossaire.Entrees
            : _glossaire.Entrees.Where(e => Contient(e.Terme, mot) || Contient(e.MotSimple, mot) || Contient(e.Explication, mot)).ToList();

    private static bool Contient(string texte, string mot) => texte.Contains(mot, StringComparison.OrdinalIgnoreCase);
}
