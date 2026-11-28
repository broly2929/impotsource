using System;
using System.Globalization;

namespace ImpotSource.Core;

/// <summary>
/// Montant en euros, porté par un <see cref="decimal"/>.
/// Aucune logique fiscale (pas d'arrondi métier) : ce type sert d'ancre aux tests d'architecture (J0).
/// </summary>
public readonly struct Montant : IEquatable<Montant>
{
    public Montant(decimal valeur)
    {
        Valeur = valeur;
    }

    public static Montant Zero => default;

    public decimal Valeur { get; }

    public bool Equals(Montant other) => Valeur == other.Valeur;

    public override bool Equals(object? obj) => obj is Montant autre && Equals(autre);

    public override int GetHashCode() => Valeur.GetHashCode();

    public override string ToString() => Valeur.ToString(CultureInfo.InvariantCulture);

    public static bool operator ==(Montant gauche, Montant droite) => gauche.Equals(droite);

    public static bool operator !=(Montant gauche, Montant droite) => !gauche.Equals(droite);
}
