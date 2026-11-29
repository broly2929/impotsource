using ImpotSource.Presentation;

namespace ImpotSource.Presentation.Tests;

/// <summary>Message du filet global d'exceptions (D29) : texte fixe et nom du type seulement, jamais le message, la pile ni les données de l'exception.</summary>
public class MessageErreurInattendueTests
{
    private sealed class ErreurDuMoteur : Exception
    {
        public ErreurDuMoteur(string message, Exception? interne = null) : base(message, interne)
        {
            Data["montant"] = "98765";
        }
    }

    [Fact]
    public void Le_message_contient_le_nom_du_type_et_pas_le_message_de_l_exception()
    {
        var e = new ErreurDuMoteur("Le revenu 12345 euros du foyer Dupont est incohérent");
        var message = MessageErreurInattendue.Construire(e, fatale: false);
        Assert.Contains(nameof(ErreurDuMoteur), message, StringComparison.Ordinal);
        Assert.DoesNotContain("12345", message, StringComparison.Ordinal);
        Assert.DoesNotContain("Dupont", message, StringComparison.Ordinal);
        Assert.DoesNotContain("98765", message, StringComparison.Ordinal);
        Assert.DoesNotContain("incohérent", message, StringComparison.Ordinal);
    }

    [Fact]
    public void Ni_la_pile_ni_l_exception_interne_n_apparaissent()
    {
        Exception e;
        try
        {
            throw new ErreurDuMoteur("externe 11111", new InvalidOperationException("interne 22222"));
        }
        catch (Exception attrapee)
        {
            e = attrapee;
        }

        var message = MessageErreurInattendue.Construire(e, fatale: true);
        Assert.DoesNotContain("11111", message, StringComparison.Ordinal);
        Assert.DoesNotContain("22222", message, StringComparison.Ordinal);
        Assert.DoesNotContain(nameof(Ni_la_pile_ni_l_exception_interne_n_apparaissent), message, StringComparison.Ordinal);
        Assert.DoesNotContain(" at ", message, StringComparison.Ordinal);
        Assert.DoesNotContain(nameof(InvalidOperationException), message, StringComparison.Ordinal);
    }

    [Fact]
    public void Une_exception_nulle_donne_un_message_sans_nom_de_type()
    {
        var message = MessageErreurInattendue.Construire(null, fatale: false);
        Assert.False(string.IsNullOrWhiteSpace(message));
        Assert.DoesNotContain("()", message, StringComparison.Ordinal);
    }

    [Fact]
    public void Une_AggregateException_a_une_seule_cause_donne_le_type_de_la_cause_sans_son_message()
    {
        var e = new AggregateException("agrégat 33333", new ErreurDuMoteur("cause 44444"));
        var message = MessageErreurInattendue.Construire(e, fatale: false);
        Assert.Contains(nameof(ErreurDuMoteur), message, StringComparison.Ordinal);
        Assert.DoesNotContain("33333", message, StringComparison.Ordinal);
        Assert.DoesNotContain("44444", message, StringComparison.Ordinal);
    }

    [Fact]
    public void Une_AggregateException_a_plusieurs_causes_donne_son_propre_type_sans_message()
    {
        var e = new AggregateException("agrégat 55555", new ErreurDuMoteur("a 66666"), new InvalidOperationException("b 77777"));
        var message = MessageErreurInattendue.Construire(e, fatale: false);
        Assert.Contains(nameof(AggregateException), message, StringComparison.Ordinal);
        foreach (var interdit in new[] { "55555", "66666", "77777" })
        {
            Assert.DoesNotContain(interdit, message, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Une_AggregateException_vide_ou_imbriquee_est_geree()
    {
        Assert.Contains(nameof(AggregateException), MessageErreurInattendue.Construire(new AggregateException(), fatale: false), StringComparison.Ordinal);
        var imbriquee = new AggregateException(new AggregateException(new ErreurDuMoteur("x 88888")));
        var message = MessageErreurInattendue.Construire(imbriquee, fatale: false);
        Assert.Contains(nameof(ErreurDuMoteur), message, StringComparison.Ordinal);
        Assert.DoesNotContain("88888", message, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_message_fatal_annonce_la_fermeture_et_le_non_fatal_la_poursuite()
    {
        var e = new InvalidOperationException("x");
        var fatal = MessageErreurInattendue.Construire(e, fatale: true);
        var continu = MessageErreurInattendue.Construire(e, fatale: false);
        Assert.NotEqual(fatal, continu);
        Assert.Contains("fermer", fatal, StringComparison.Ordinal);
        Assert.Contains("enregistr", continu, StringComparison.Ordinal);
        Assert.Contains(nameof(InvalidOperationException), fatal, StringComparison.Ordinal);
        Assert.Contains(nameof(InvalidOperationException), continu, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_titre_est_fixe()
    {
        Assert.False(string.IsNullOrWhiteSpace(MessageErreurInattendue.Titre));
    }
}
