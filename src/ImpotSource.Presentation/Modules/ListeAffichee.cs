using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace ImpotSource.Presentation.Modules;

/// <summary>Liste immuable à égalité par valeur (éléments dans l'ordre) : les enregistrements d'affichage restent comparables malgré leurs listes.</summary>
public sealed class ListeAffichee<T>(IEnumerable<T> elements) : IReadOnlyList<T>, IEquatable<ListeAffichee<T>>
{
    private readonly T[] _elements = elements.ToArray();

    public int Count => _elements.Length;

    public T this[int index] => _elements[index];

    public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)_elements).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => _elements.GetEnumerator();

    public bool Equals(ListeAffichee<T>? other) => other is not null && _elements.SequenceEqual(other._elements);

    public override bool Equals(object? obj) => obj is ListeAffichee<T> autre && Equals(autre);

    public override int GetHashCode()
    {
        var h = new HashCode();
        foreach (var e in _elements)
        {
            h.Add(e);
        }

        return h.ToHashCode();
    }
}
