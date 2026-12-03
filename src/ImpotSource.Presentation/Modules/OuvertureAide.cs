using System;

namespace ImpotSource.Presentation.Modules;

/// <summary>Fenêtre d'aide non modale (J23c, D45 ; déplacée dans l'espace commun des modules en J26, D48, sans changement de comportement) vue par Presentation : l'application WPF fournit l'implémentation.</summary>
public interface IFenetreAide
{
    /// <summary>Affiche la fenêtre (non modale).</summary>
    void Afficher();

    /// <summary>Ramène la fenêtre au premier plan.</summary>
    void Activer();

    /// <summary>Levé quand la fenêtre est fermée.</summary>
    event Action Fermee;
}

/// <summary>
/// Ouverture à instance unique de la fenêtre d'aide (J23c, D45) : le premier appel crée et affiche ; tant qu'elle est ouverte, les appels suivants l'activent seulement ; après sa fermeture, un nouvel appel
/// la recrée. Logique pure (sans WPF) : la fenêtre est créée par une fabrique.
/// </summary>
public sealed class OuvertureAide
{
    private readonly Func<IFenetreAide> _fabrique;
    private IFenetreAide? _courante;

    public OuvertureAide(Func<IFenetreAide> fabrique)
    {
        ArgumentNullException.ThrowIfNull(fabrique);
        _fabrique = fabrique;
    }

    /// <summary>Vrai si une fenêtre d'aide est ouverte.</summary>
    public bool EstOuverte => _courante is not null;

    /// <summary>Ouvre la fenêtre d'aide, ou la ramène au premier plan si elle est déjà ouverte.</summary>
    public void Ouvrir()
    {
        if (_courante is { } ouverte)
        {
            ouverte.Activer();
            return;
        }

        var fenetre = _fabrique();
        _courante = fenetre;
        fenetre.Fermee += () =>
        {
            if (ReferenceEquals(_courante, fenetre))
            {
                _courante = null;
            }
        };
        fenetre.Afficher();
    }
}
