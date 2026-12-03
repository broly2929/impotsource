using ImpotSource.Presentation.Modules.TaxeFonciere;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>
/// Module Taxe foncière (J26, D48), résultat et contrôle de l'avis : recalcul par le moteur de Core (aucune règle dans Presentation), tableau ligne par ligne, écarts neutres, rappel de V132, seuil de V133,
/// refus du moteur affiché sans exception, trace et mentions. Cas construits fictifs.
/// </summary>
public class ModuleTaxeFonciereCalculTests
{
    private static readonly string[] MotsInterdits = ["réclam", "contest", "conseill", "devez", "recommand", "il faut", "demandez", "dégrèv"];

    private static void SansConseil(string texte)
    {
        foreach (var mot in MotsInterdits)
        {
            Assert.DoesNotContain(mot, texte, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void Le_resultat_est_celui_du_moteur_et_le_tableau_reprend_les_lignes_avec_des_libelles_generiques()
    {
        var m = OutilsTaxeFonciere.Simple();
        Assert.Equal(EtatCalcul.Calcule, m.EtatCalcul);
        Assert.Equal(Libelles.CalculAJour, m.MessageEtat);
        var r = m.Resultat!;
        Assert.Equal(1000m, r.Ligne("tf.cotisation.commune").Recalcul);
        Assert.Equal(30m, r.Ligne("tf.frais.tfpb-gemapi").Recalcul);
        Assert.Equal(1030m, r.Total);
        Assert.Equal(1030m, r.MontantAPayer);
        Assert.Equal(["tf.cotisation.commune", "tf.frais.tfpb-gemapi", "tf.total", "tf.a-payer"], m.LignesControle.Select(l => l.Code).ToArray());
        Assert.Equal(["Commune", "Frais de gestion (commune, EPCI et GEMAPI)", "Total", "Montant à payer"], m.LignesControle.Select(l => l.Libelle).ToArray());
        var commune = m.LignesControle[0];
        Assert.Equal(Formats.Euros(1000m), commune.Recalcul);
        Assert.Equal(string.Empty, commune.Avis);
        Assert.Equal(string.Empty, commune.Ecart);
        Assert.False(commune.EnEcart);
        Assert.Equal(Formats.Euros(1030m), m.TotalAffiche);
        Assert.Equal(Formats.Euros(1030m), m.MontantAPayerAffiche);
        Assert.False(m.AEcart);
        Assert.Empty(m.MessagesEcart);
        Assert.Equal(string.Empty, m.MessageArrondi);
        Assert.Equal(string.Empty, m.MessageNonMisEnRecouvrement);
    }

    [Fact]
    public void Chaque_ligne_du_moteur_a_un_libelle_generique_non_vide_et_sans_jargon_de_trace()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        m.RevenuNet.Texte = "3500";
        foreach (var l in new[] { m.Commune, m.Epci, m.Syndicat, m.Tse, m.Gemapi, m.TaxeIdf })
        {
            l.Base.Texte = "3500";
            l.Taux.Texte = "1";
        }

        m.Teom.Taux.Texte = "5";
        Assert.Equal(EtatCalcul.Calcule, m.EtatCalcul);
        Assert.Equal(14, m.LignesControle.Count);
        Assert.All(m.LignesControle, l => Assert.DoesNotContain("Taxe foncière —", l.Libelle, StringComparison.Ordinal));
        Assert.Equal(14, m.LignesControle.Select(l => l.Libelle).Distinct().Count());
    }

    [Fact]
    public void Un_ecart_est_affiche_par_ligne_en_valeur_absolue_et_le_rappel_de_V132_donne_l_autre_lecture()
    {
        // 4 000 × 25,5 % = 1 020 ; frais 31 ; total 1 051 ; autre lecture de V132 : frais 30, total 1 050 (différent du total).
        var m = OutilsTaxeFonciere.Simple();
        m.Commune.Taux.Texte = "25,5";
        m.Commune.Cotisation.Texte = "1021";
        m.TotalAvis.Texte = "1052";
        Assert.NotEqual(m.Resultat!.Total, m.Resultat.TotalAlternatif);
        Assert.True(m.AEcart);
        Assert.Equal(
            ["Écart de 1 € sur la ligne Commune", "Écart de 1 € sur la ligne Total"],
            m.MessagesEcart.ToArray());
        var commune = m.LignesControle.Single(l => l.Code == "tf.cotisation.commune");
        Assert.True(commune.EnEcart);
        Assert.Equal(Formats.Euros(1021m), commune.Avis);
        Assert.Equal(Formats.EcartEuros(-1m), commune.Ecart);
        Assert.Contains("V132", m.MessageArrondi, StringComparison.Ordinal);
        Assert.Contains("n'est pas sourcé", m.MessageArrondi, StringComparison.Ordinal);
        Assert.Contains(Formats.Euros(m.Resultat!.TotalAlternatif), m.MessageArrondi, StringComparison.Ordinal);
        Assert.Contains("à titre d'information", m.MessageArrondi, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_rappel_de_V132_est_absent_quand_l_autre_lecture_donne_le_meme_total()
    {
        var m = OutilsTaxeFonciere.Simple();
        m.Commune.Cotisation.Texte = "1001";
        Assert.True(m.AEcart);
        Assert.Equal(m.Resultat!.Total, m.Resultat.TotalAlternatif);
        Assert.Single(m.MessagesEcart);
        Assert.Equal(string.Empty, m.MessageArrondi);
    }

    [Fact]
    public void Un_ecart_dans_l_autre_sens_est_aussi_affiche_en_valeur_absolue()
    {
        var m = OutilsTaxeFonciere.Simple();
        m.Commune.Cotisation.Texte = "998";
        Assert.Equal(["Écart de 2 € sur la ligne Commune"], m.MessagesEcart.ToArray());
        Assert.Equal(Formats.EcartEuros(2m), m.LignesControle[0].Ecart);
    }

    [Fact]
    public void Un_avis_conforme_n_affiche_aucun_message_d_ecart()
    {
        var m = OutilsTaxeFonciere.Simple();
        m.Commune.Cotisation.Texte = "1000";
        m.TotalAvis.Texte = "1030";
        m.MontantAPayerAvis.Texte = "1030";
        Assert.False(m.AEcart);
        Assert.Empty(m.MessagesEcart);
        Assert.Equal(string.Empty, m.MessageArrondi);
        Assert.True(m.Resultat!.Conforme);
        Assert.Equal(0m, m.Resultat.EcartGlobal);
        Assert.Equal(Formats.EcartEuros(0m), m.LignesControle[0].Ecart);
        Assert.All(m.LignesControle.Where(l => l.Avis.Length > 0), l => Assert.False(l.EnEcart));
    }

    [Fact]
    public void Les_messages_de_resultat_ne_contiennent_aucun_verbe_de_conseil_ni_invitation_a_reclamer()
    {
        var m = OutilsTaxeFonciere.Simple();
        m.Commune.Cotisation.Texte = "1001";
        m.TotalAvis.Texte = "1031";
        foreach (var message in m.MessagesEcart.Append(m.MessageArrondi).Append(m.MessageEtat))
        {
            SansConseil(message);
        }

        var petit = OutilsTaxeFonciere.Nouveau();
        petit.RevenuNet.Texte = "100";
        petit.Commune.Base.Texte = "100";
        petit.Commune.Taux.Texte = "10";
        SansConseil(petit.MessageNonMisEnRecouvrement);
    }

    [Fact]
    public void Un_total_inferieur_a_12_euros_est_signale_non_mis_en_recouvrement()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        m.RevenuNet.Texte = "100";
        m.Commune.Base.Texte = "100";
        m.Commune.Taux.Texte = "10";
        Assert.True(m.Resultat!.NonMisEnRecouvrement);
        Assert.Equal(10m, m.Resultat.Total);
        Assert.Equal(0m, m.Resultat.MontantAPayer);
        Assert.Equal("Montant inférieur à 12 € : non mis en recouvrement", m.MessageNonMisEnRecouvrement);
        Assert.Equal(Formats.Euros(0m), m.MontantAPayerAffiche);
        Assert.Equal(Formats.Euros(10m), m.TotalAffiche);
    }

    [Fact]
    public void Un_refus_du_moteur_est_affiche_au_niveau_du_module_sans_exception_et_sans_resultat_perime()
    {
        var m = OutilsTaxeFonciere.Simple();
        Assert.NotNull(m.Resultat);
        m.Commune.Base.Texte = "4001";
        Assert.Equal(EtatCalcul.Refuse, m.EtatCalcul);
        Assert.True(m.EstRefuse);
        Assert.Null(m.Resultat);
        Assert.Empty(m.LignesControle);
        Assert.Equal("La base de la commune ne peut pas dépasser le revenu net de l'article 1388.", m.MessageRefus);
        Assert.Equal("Calcul refusé : La base de la commune ne peut pas dépasser le revenu net de l'article 1388.", m.MessageEtat);
        Assert.All(m.Champs, c => Assert.Null(c.Erreur));
        m.Commune.Base.Texte = "4000";
        Assert.Equal(EtatCalcul.Calcule, m.EtatCalcul);
        Assert.Null(m.MessageRefus);
    }

    [Fact]
    public void La_trace_est_consultable_avec_libelle_montant_et_reference()
    {
        var m = OutilsTaxeFonciere.Simple();
        Assert.NotEmpty(m.Trace);
        Assert.All(m.Trace, l =>
        {
            Assert.Equal(SectionTrace.TaxeFonciere, l.Section);
            Assert.False(string.IsNullOrWhiteSpace(l.Libelle));
            Assert.False(string.IsNullOrWhiteSpace(l.Reference));
            Assert.False(string.IsNullOrWhiteSpace(l.Montant));
        });
        Assert.Contains(m.Trace, l => l.Code == "tf.cotisation.commune" && l.MontantBrut == 1000m);
        Assert.Contains(m.Trace, l => l.Code == "tf.total" && l.MontantBrut == 1030m);
        m.RevenuNet.Texte = string.Empty;
        Assert.Empty(m.Trace);
    }

    [Fact]
    public void Les_mentions_sont_exposees()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        Assert.Contains("ImpotSource simule, il ne conseille pas", m.MentionNeConseillePas, StringComparison.Ordinal);
        Assert.Contains("Propriétés non bâties et taxe d'habitation sur les résidences secondaires : non prises en compte", m.MentionHorsPerimetre, StringComparison.Ordinal);
    }

    [Fact]
    public void Aucun_texte_du_module_n_est_calcule_avec_la_culture_courante()
    {
        // Les montants affichés viennent de Formats (fr-FR construit explicitement) : le résultat est le même quelle que soit la culture du fil.
        var avant = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            var m = OutilsTaxeFonciere.Nouveau();
            m.RevenuNet.Texte = "3 500";
            m.Commune.Base.Texte = "3 500";
            m.Commune.Taux.Texte = "28,34";
            Assert.Equal(992m, m.Resultat!.Ligne("tf.cotisation.commune").Recalcul);
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = avant;
        }
    }
}
