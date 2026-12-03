using ImpotSource.Presentation.Modules.TaxeFonciere;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>
/// Module Taxe foncière (J27, D49), zone « Ma situation » : saisie facultative (date de naissance, ASPA ou ASI, AAH, occupation, maintien, quote-part, RFR, parts), validation fr-FR, module vide si tout est vide,
/// calcul par Core (aucune règle dans Presentation), affichage des dispositifs (appliqué, non appliqué avec motif), cotisation avant et après, mentions neutres. Avis et personnes fictifs.
/// </summary>
public class ModuleTaxeFonciereSituationTests
{
    private static readonly string[] MotsInterdits = ["réclam", "contest", "conseill", "devez", "recommand"];

    /// <summary>Avis de base X : revenu net 2 000, commune 40 %, EPCI 5 %, TEOM 10 % (total 1 143).</summary>
    internal static ModuleTaxeFonciere AvisX()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        m.RevenuNet.Texte = "2000";
        m.Commune.Base.Texte = "2000";
        m.Commune.Taux.Texte = "40";
        m.Epci.Base.Texte = "2000";
        m.Epci.Taux.Texte = "5";
        m.Teom.Taux.Texte = "10";
        return m;
    }

    private static ModuleTaxeFonciere E1()
    {
        var m = AvisX();
        m.Situation.DateNaissance.Texte = "10/05/1949";
        m.Situation.Occupation.Valeur = "autreLogementHabite";
        m.Situation.Rfr.Texte = "12000";
        m.Situation.Parts.Texte = "1";
        return m;
    }

    // ---- module vide, zone repliable, facultatif ----

    [Fact]
    public void La_situation_vide_laisse_le_module_vide_et_n_affiche_aucune_erreur()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        Assert.True(m.Situation.EstVide);
        Assert.True(m.EstVide);
        Assert.Empty(m.Erreurs);
        Assert.Empty(m.Dispositifs);
        Assert.Null(m.EcrireSection());
        Assert.False(m.SituationOuverte);
        Assert.Equal("Ma situation", m.EnTeteSituation);
    }

    [Fact]
    public void Un_champ_de_la_situation_rend_le_module_non_vide_deplie_la_zone_et_est_compte_dans_l_en_tete()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        m.Situation.AspaOuAsi.Coche = true;
        Assert.False(m.Situation.EstVide);
        Assert.False(m.EstVide);
        Assert.True(m.SituationOuverte);
        Assert.Equal("Ma situation (1 renseigné)", m.EnTeteSituation);
        m.Situation.Rfr.Texte = "12000";
        m.Situation.Occupation.Valeur = "habitationPrincipale";
        Assert.Equal("Ma situation (3 renseignés)", m.EnTeteSituation);
        m.SituationOuverte = false;
        Assert.False(m.SituationOuverte);
    }

    [Fact]
    public void Tous_les_champs_de_la_situation_sont_facultatifs_et_portent_une_aide()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        var s = m.Situation;
        foreach (var champ in new[] { s.DateNaissance, s.MaintienAnnee, s.QuotePart, s.Rfr, s.Parts })
        {
            Assert.False(champ.Obligatoire);
            Assert.EndsWith("(facultatif)", champ.LibelleAffiche, StringComparison.Ordinal);
            Assert.Contains(champ, m.EntreesAide);
            Assert.False(string.IsNullOrWhiteSpace(champ.Aide));
        }

        foreach (var c in new[] { s.AspaOuAsi, s.Aah })
        {
            Assert.EndsWith("(facultatif)", c.LibelleAffiche, StringComparison.Ordinal);
            Assert.Contains(c, m.EntreesAide);
        }

        foreach (var l in new[] { s.Occupation, s.MaintienOrigine })
        {
            Assert.EndsWith("(facultatif)", l.LibelleAffiche, StringComparison.Ordinal);
            Assert.Contains(l, m.EntreesAide);
            Assert.Equal("Aide : " + l.Libelle, l.NomAide);
        }

        Assert.Contains(m.EntreesAide, e => e.Cle == "situation.personne");
        Assert.Contains(m.EntreesAide, e => e.Cle == "situation.bases");
        Assert.Contains(m.EntreesAide, e => e.Cle == "situation.fichier");
        Assert.Equal(m.EntreesAide.Count, m.EntreesAide.Select(e => e.Cle).Distinct(StringComparer.Ordinal).Count());
    }

    // ---- validation fr-FR ----

    [Theory]
    [InlineData("10/05/1949", true)]
    [InlineData("1/1/1951", true)]
    [InlineData("1949-05-10", false)]
    [InlineData("10.05.1949", false)]
    [InlineData("31/02/1950", false)]
    [InlineData("10/13/1949", false)]
    [InlineData("10/05/49", false)]
    [InlineData("10/05/1899", false)]
    [InlineData("abc", false)]
    public void La_date_de_naissance_est_au_format_jj_mm_aaaa(string texte, bool valide)
    {
        var m = OutilsTaxeFonciere.Nouveau();
        m.Situation.DateNaissance.Texte = texte;
        Assert.Equal(valide, m.Situation.DateNaissance.Erreur is null);
        Assert.Equal(valide, m.Situation.DateNaissance.Date is not null);
        if (!valide)
        {
            Assert.Contains("jj/mm/aaaa", m.Situation.DateNaissance.Erreur! + " jj/mm/aaaa", StringComparison.Ordinal);
        }
    }

    [Fact]
    public void La_date_de_naissance_valide_est_celle_saisie()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        m.Situation.DateNaissance.Texte = "10/05/1949";
        Assert.Equal(new DateOnly(1949, 5, 10), m.Situation.DateNaissance.Date);
        Assert.Equal("Date au format jj/mm/aaaa (exemple : 10/05/1949).", Erreur(m.Situation.DateNaissance, "1949-05-10"));
        Assert.Equal("Cette date n'existe pas.", Erreur(m.Situation.DateNaissance, "31/02/1950"));
    }

    private static string? Erreur(ChampTaxeFonciere champ, string texte)
    {
        champ.Texte = texte;
        return champ.Erreur;
    }

    [Theory]
    [InlineData("1", true)]
    [InlineData("1,25", true)]
    [InlineData("2,5", true)]
    [InlineData("2,50", true)]
    [InlineData("0,75", false)]
    [InlineData("1,1", false)]
    [InlineData("2.5", false)]
    [InlineData("-1", false)]
    [InlineData("x", false)]
    public void Le_nombre_de_parts_est_un_multiple_de_0_25_au_moins_1(string texte, bool valide)
    {
        var m = OutilsTaxeFonciere.Nouveau();
        m.Situation.Parts.Texte = texte;
        Assert.Equal(valide, m.Situation.Parts.Erreur is null);
        Assert.Equal(valide, m.Situation.Parts.Valeur is not null);
    }

    [Fact]
    public void Le_nombre_de_parts_est_lu_avec_la_virgule_decimale()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        m.Situation.Parts.Texte = "2,5";
        Assert.Equal(2.5m, m.Situation.Parts.Valeur);
    }

    [Theory]
    [InlineData("50", true)]
    [InlineData("100", true)]
    [InlineData("33,3333", true)]
    [InlineData("0", false)]
    [InlineData("101", false)]
    [InlineData("-5", false)]
    [InlineData("12.5", false)]
    public void La_quote_part_est_comprise_entre_0_exclu_et_100_inclus(string texte, bool valide)
    {
        var m = OutilsTaxeFonciere.Nouveau();
        m.Situation.QuotePart.Texte = texte;
        Assert.Equal(valide, m.Situation.QuotePart.Erreur is null);
    }

    [Theory]
    [InlineData("2023", true)]
    [InlineData("202", false)]
    [InlineData("20233", false)]
    [InlineData("deux mille", false)]
    public void L_annee_de_derniere_exoneration_a_quatre_chiffres(string texte, bool valide)
    {
        var m = OutilsTaxeFonciere.Nouveau();
        m.Situation.MaintienAnnee.Texte = texte;
        Assert.Equal(valide, m.Situation.MaintienAnnee.Erreur is null || m.Situation.MaintienAnnee.Erreur == "Champ obligatoire.");
    }

    [Fact]
    public void Le_revenu_fiscal_de_reference_est_en_euros_entiers()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        m.Situation.Rfr.Texte = "12 000";
        Assert.Equal(12000m, m.Situation.Rfr.Valeur);
        m.Situation.Rfr.Texte = "12000,5";
        Assert.NotNull(m.Situation.Rfr.Erreur);
        m.Situation.Rfr.Texte = "-5";
        Assert.NotNull(m.Situation.Rfr.Erreur);
    }

    [Fact]
    public void Le_maintien_exige_l_origine_et_l_annee_ensemble()
    {
        var m = AvisX();
        m.Situation.MaintienAnnee.Texte = "2023";
        Assert.NotNull(m.Situation.MaintienOrigine.Erreur);
        Assert.Equal(EtatCalcul.Incomplet, m.EtatCalcul);
        m.Situation.MaintienOrigine.Valeur = "art1390";
        Assert.Null(m.Situation.MaintienOrigine.Erreur);
        Assert.Null(m.Situation.MaintienAnnee.Erreur);
        m.Situation.MaintienAnnee.Texte = string.Empty;
        Assert.Equal("Champ obligatoire.", m.Situation.MaintienAnnee.Erreur);
        Assert.True(m.Situation.MaintienAnnee.Obligatoire);
        Assert.Throws<ArgumentException>(() => m.Situation.MaintienOrigine.Valeur = "inconnu");
    }

    [Fact]
    public void Les_listes_proposent_les_choix_attendus_et_un_choix_vide()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        Assert.Equal(["", "habitationPrincipale", "autreLogementHabite", "nonHabite"], m.Situation.Occupation.Options.Select(o => o.Cle).ToArray());
        Assert.Equal(["", "art1390", "art1391"], m.Situation.MaintienOrigine.Options.Select(o => o.Cle).ToArray());
        Assert.Equal(string.Empty, m.Situation.Occupation.Valeur);
        Assert.All(m.Situation.Occupation.Options.Concat(m.Situation.MaintienOrigine.Options), o => Assert.False(string.IsNullOrWhiteSpace(o.Libelle)));
    }

    // ---- calcul (Core) et affichage ----

    [Fact]
    public void E1_l_ecran_affiche_le_total_apres_dispositifs_et_le_dispositif_applique()
    {
        var m = E1();
        Assert.Equal(EtatCalcul.Calcule, m.EtatCalcul);
        Assert.Equal(216m, m.Resultat!.Total);
        Assert.Equal(Formats.Euros(216m), m.TotalAffiche);
        Assert.Equal(Formats.Euros(216m), m.MontantAPayerAffiche);
        Assert.Equal(Formats.Euros(1143m), m.TotalAvantDispositifsAffiche);
        Assert.Equal("Total avant dispositifs : " + Formats.Euros(1143m) + " ; après dispositifs : " + Formats.Euros(216m) + ".", m.MessageAvantApres);
        var d = Assert.Single(m.Dispositifs);
        Assert.True(d.Applique);
        Assert.Equal("Appliqué", d.Statut);
        Assert.Equal("conditions remplies d'après la saisie", d.Detail);
        Assert.Equal(Formats.Euros(927m), d.Montant);
        Assert.Contains(m.LignesControle, l => l.Code == ImpotSource.Core.CodesTrace.TfExoneration && l.Libelle == "Exonération (art. 1391, I)" && l.Recalcul == Formats.Euros(-927m) && l.Avis.Length == 0 && l.Ecart.Length == 0);
        Assert.Contains(m.Trace, t => t.Code == ImpotSource.Core.CodesTrace.TfExoneration);
        Assert.Contains(m.Trace, t => t.Code == ImpotSource.Core.CodesTrace.TfDispositif1391);
    }

    [Fact]
    public void Un_dispositif_non_applique_affiche_son_motif_avec_la_valeur_en_cause()
    {
        var m = E1();
        m.Situation.Rfr.Texte = "13000";
        var d = Assert.Single(m.Dispositifs);
        Assert.False(d.Applique);
        Assert.Equal("Non appliqué", d.Statut);
        Assert.Equal("conditions non remplies d'après la saisie : revenu fiscal de référence de 13 000 € supérieur au seuil de 12 793 € pour 1 part", d.Detail);
        Assert.Equal(Formats.Euros(1143m), m.TotalAffiche);
        Assert.Equal(string.Empty, m.MessageAvantApres);
        Assert.DoesNotContain(m.LignesControle, l => l.Code == ImpotSource.Core.CodesTrace.TfExoneration);
    }

    [Fact]
    public void Sans_situation_l_ecran_ne_montre_aucun_dispositif_et_le_resultat_est_celui_de_J26()
    {
        var m = AvisX();
        Assert.Equal(Formats.Euros(1143m), m.TotalAffiche);
        Assert.Empty(m.Dispositifs);
        Assert.Empty(m.MentionsDispositifs);
        Assert.Equal(string.Empty, m.MessageAvantApres);
        Assert.False(m.ADesDispositifs);
    }

    [Fact]
    public void Le_degrevement_de_1391_B_et_la_mention_du_plafonnement_sont_affiches_sans_conseil()
    {
        var m = AvisX();
        m.Situation.DateNaissance.Texte = "01/06/1959";
        m.Situation.Occupation.Valeur = "habitationPrincipale";
        m.Situation.Rfr.Texte = "5000";
        m.Situation.Parts.Texte = "1";
        Assert.Equal(Formats.Euros(1043m), m.TotalAffiche);
        Assert.Contains(m.LignesControle, l => l.Code == ImpotSource.Core.CodesTrace.TfDegrevement && l.Libelle == "Dégrèvement (art. 1391 B)");
        var mention = Assert.Single(m.MentionsDispositifs);
        Assert.Equal("un plafonnement en fonction du revenu peut s'appliquer ; il n'est pas calculé", mention);
        Assert.True(m.ADesDispositifs);
        SansConseil(mention);
        foreach (var d in m.Dispositifs)
        {
            SansConseil(d.Detail);
            SansConseil(d.Libelle);
        }
    }

    [Fact]
    public void La_mention_du_paragraphe_70_apparait_apres_un_maintien_suivi_du_1391_B()
    {
        var m = AvisX();
        m.Situation.DateNaissance.Texte = "01/06/1959";
        m.Situation.Occupation.Valeur = "habitationPrincipale";
        m.Situation.MaintienOrigine.Valeur = "art1390";
        m.Situation.MaintienAnnee.Texte = "2023";
        m.Situation.Rfr.Texte = "12000";
        m.Situation.Parts.Texte = "1";
        Assert.Equal(Formats.Euros(425m), m.TotalAffiche);
        Assert.Contains("dans ce cas, ce dégrèvement n'est pas accordé d'office (BOI-IF-TFB-10-55-30 § 70) : l'avis peut ne pas le comporter", m.MentionsDispositifs);
        foreach (var t in m.MentionsDispositifs)
        {
            SansConseil(t);
        }
    }

    [Fact]
    public void Le_refus_du_moteur_sur_la_situation_est_repris_tel_quel_sans_resultat_perime()
    {
        var m = E1();
        Assert.True(m.EstCalcule);
        m.Situation.DateNaissance.Texte = "02/01/2026";
        Assert.Equal(EtatCalcul.Refuse, m.EtatCalcul);
        Assert.Equal("Calcul refusé : La date de naissance ne peut pas être postérieure au 1er janvier 2026.", m.MessageEtat);
        Assert.Null(m.Resultat);
        Assert.Empty(m.Dispositifs);
        m.Situation.DateNaissance.Texte = "10/05/1949";
        Assert.True(m.EstCalcule);
        m.Situation.MaintienOrigine.Valeur = "art1390";
        m.Situation.MaintienAnnee.Texte = "2026";
        Assert.Equal("Calcul refusé : L'année de dernière exonération ne peut pas être postérieure à 2025.", m.MessageEtat);
    }

    [Fact]
    public void Les_textes_de_dispositifs_n_ont_ni_verbe_de_conseil_ni_invitation_a_reclamer()
    {
        var m = E1();
        m.Situation.AspaOuAsi.Coche = true;
        m.Situation.Aah.Coche = true;
        m.Situation.Occupation.Valeur = "habitationPrincipale";
        m.Situation.MaintienOrigine.Valeur = "art1391";
        m.Situation.MaintienAnnee.Texte = "2023";
        m.Situation.QuotePart.Texte = "50";
        foreach (var d in m.Dispositifs)
        {
            SansConseil(d.Libelle + " " + d.Statut + " " + d.Detail + " " + d.Reference);
        }

        SansConseil(m.MessageAvantApres + " " + m.InfobulleReprise + " " + m.EnTeteSituation);
        Assert.All(m.Trace, t => SansConseil(t.Libelle));
        Assert.All(m.Situation.Occupation.Options.Concat(m.Situation.MaintienOrigine.Options), o => SansConseil(o.Libelle));
    }

    private static void SansConseil(string texte)
    {
        foreach (var mot in MotsInterdits)
        {
            Assert.DoesNotContain(mot, texte, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void Un_ecart_d_avis_sur_le_total_est_celui_apres_dispositifs()
    {
        var m = E1();
        m.TotalAvis.Texte = "216";
        m.MontantAPayerAvis.Texte = "216";
        Assert.False(m.AEcart);
        Assert.False(m.LignesControle.Single(l => l.Code == ImpotSource.Core.CodesTrace.TfTotal).EnEcart);
        m.TotalAvis.Texte = "1143";
        Assert.True(m.AEcart);
        Assert.Contains("Écart de " + Formats.Euros(927m) + " sur la ligne Total", m.MessagesEcart);
    }

    // ---- aide ----

    [Fact]
    public void L_aide_de_la_situation_dit_la_cohabitation_l_extension_AAH_la_personne_les_bases_les_seuils_et_le_fichier()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        string Aide(string cle) => m.EntreesAide.Single(e => e.Cle == cle).Aide;
        Assert.Contains("loi de finances pour 2023", Aide("situation.personne") + Aide("situation.bases"), StringComparison.Ordinal);
        Assert.Contains("cohabitation", Aide("situation.personne") + Aide("situation.bases"), StringComparison.Ordinal);
        Assert.Contains("propriétaire", Aide("situation.personne"), StringComparison.Ordinal);
        Assert.Contains("usufruitier", Aide("situation.personne"), StringComparison.Ordinal);
        Assert.Contains("bien propre", Aide("situation.personne"), StringComparison.Ordinal);
        Assert.Contains("avant tout dispositif", Aide("situation.bases"), StringComparison.Ordinal);
        Assert.Contains("TEOM", Aide("situation.bases"), StringComparison.Ordinal);
        Assert.Contains("métropole", Aide("situation.bases") + m.Situation.Rfr.Aide, StringComparison.Ordinal);
        Assert.Contains("outre-mer", m.Situation.Rfr.Aide, StringComparison.Ordinal);
        Assert.Contains(Formats.Euros(12793m), m.Situation.Rfr.Aide, StringComparison.Ordinal);
        Assert.Contains("BOFiP", m.Situation.Aah.Aide, StringComparison.Ordinal);
        Assert.Contains("aucune base légale", m.Situation.Aah.Aide, StringComparison.Ordinal);
        Assert.Contains("0.26.0", Aide("situation.fichier"), StringComparison.Ordinal);
        Assert.Contains("situation", Aide("situation.fichier"), StringComparison.Ordinal);
        Assert.Contains("1er janvier 2026", m.Situation.DateNaissance.Aide, StringComparison.Ordinal);
        Assert.Contains("V138", m.Situation.DateNaissance.Aide, StringComparison.Ordinal);
        Assert.Contains("vide", m.Situation.QuotePart.Aide, StringComparison.Ordinal);
        Assert.Contains("V141", m.Situation.QuotePart.Aide, StringComparison.Ordinal);
        Assert.Contains("V142", m.Situation.QuotePart.Aide, StringComparison.Ordinal);
        Assert.Contains("Reprendre de l'impôt sur le revenu", m.Situation.Rfr.Aide, StringComparison.Ordinal);
    }

    [Fact]
    public void Les_aides_de_la_situation_ne_conseillent_rien_et_restent_courtes()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        foreach (var e in m.EntreesAide.Where(e => e.Cle.StartsWith("situation", StringComparison.Ordinal)))
        {
            SansConseil(e.Aide);
            Assert.True(e.Aide.Length <= 800, e.Cle + " : " + e.Aide.Length);
        }

        SansConseil(m.AideGenerale);
    }
}
