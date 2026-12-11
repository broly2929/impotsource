using System.IO;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Regles.Tests.Documents;

/// <summary>Lecteur JSON strict et validation des descripteurs de documents (J36).</summary>
public class LecteurDescripteurTests
{
    private static InvalidDataException Refus(string json) => Assert.Throws<InvalidDataException>(() => LecteurDescripteur.Lire(json));

    private static string Modifie(string ancien, string nouveau)
    {
        Assert.Contains(ancien, DescripteurDeTest.Valide, StringComparison.Ordinal);
        return DescripteurDeTest.Valide.Replace(ancien, nouveau, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_descripteur_valide_est_lu_en_entier()
    {
        var d = LecteurDescripteur.Lire(DescripteurDeTest.Valide);

        Assert.Equal("demo-test", d.Id);
        Assert.Equal("Relevé de démonstration (fictif)", d.Titre);
        Assert.Equal(1, d.Version);
        Assert.Equal(ModuleCible.Ir, d.Module);
        Assert.Equal(new MillesimeAttendu(2025, 2025, "Revenus de l'annee"), d.Millesime);
        Assert.Equal(["Releve de demonstration", "Foyer fictif"], d.ReperesIdentite);
        Assert.Equal(["salaires", "pensions", "total"], d.Postes.Select(p => p.Id).ToArray());
        var salaires = d.Postes[0];
        Assert.Equal("1AJ", salaires.ChampCible);
        Assert.Equal(new RegleAssociation(TypeRegle.MemeLigne, null), salaires.Regle);
        Assert.Equal(new Synonyme("Salaires et traitements", OrigineSynonyme.Officiel, "2026-12-03", "cerfa 2042 case 1AJ"), salaires.Synonymes[0]);
        Assert.Equal(OrigineSynonyme.VarianteDeCabinet, salaires.Synonymes[1].Origine);
        Assert.False(salaires.Facultatif);
        Assert.True(d.Postes[1].Facultatif);
        Assert.Equal(new RegleAssociation(TypeRegle.Colonne, "Exercice N"), d.Postes[1].Regle);
        var controle = Assert.Single(d.Controles);
        Assert.Equal("total-egal-somme", controle.Id);
        Assert.Equal("total", controle.Total);
        Assert.Equal(["salaires", "pensions"], controle.Termes);
    }

    [Theory]
    [InlineData("\"version\": 1,", "\"version\": 1, \"inconnue\": 3,")]
    [InlineData("\"champCible\": \"1AJ\",", "\"champCible\": \"1AJ\", \"extra\": true,")]
    [InlineData("\"regle\": { \"type\": \"MemeLigne\" }", "\"regle\": { \"type\": \"MemeLigne\", \"fenetre\": 12 }")]
    [InlineData("\"anneeLue\": 2025,", "\"anneeLue\": 2025, \"x\": 1,")]
    public void Une_propriete_inconnue_est_refusee(string ancien, string nouveau)
    {
        Refus(Modifie(ancien, nouveau));
    }

    [Theory]
    [InlineData("\"champCible\": \"1AJ\",")]
    [InlineData("\"version\": 1,")]
    [InlineData("\"titre\": \"Relevé de démonstration (fictif)\",")]
    [InlineData("\"reperesIdentite\": [ \"Releve de demonstration\", \"Foyer fictif\" ],")]
    [InlineData("\"libellePoste\": \"Salaires\",")]
    public void Un_champ_obligatoire_manquant_est_refuse(string champ)
    {
        Refus(Modifie(champ, string.Empty));
    }

    [Theory]
    [InlineData("\"module\": \"Ir\"", "\"module\": \"Inconnu\"")]
    [InlineData("\"module\": \"Ir\"", "\"module\": 0")]
    [InlineData("\"origine\": \"Officiel\"", "\"origine\": \"Autre\"")]
    [InlineData("\"type\": \"MemeLigne\"", "\"type\": \"Diagonale\"")]
    public void Une_valeur_d_enumeration_inconnue_est_refusee(string ancien, string nouveau)
    {
        Refus(Modifie(ancien, nouveau));
    }

    [Theory]
    [InlineData("")]
    [InlineData("pas du json")]
    [InlineData("[]")]
    [InlineData("null")]
    public void Un_json_invalide_est_refuse_sans_citer_son_contenu(string json)
    {
        var e = Refus(json);

        Assert.DoesNotContain("pas du json", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_synonyme_partage_entre_deux_postes_est_refuse_apres_normalisation()
    {
        var json = Modifie("\"libelle\": \"Total general\"", "\"libelle\": \"TOTAL des salaires :\"");

        var e = Refus(json);

        Assert.Contains("total des salaires", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_synonyme_repete_dans_un_meme_poste_est_refuse()
    {
        Refus(Modifie("\"libelle\": \"Total des salaires\"", "\"libelle\": \"Salaires   et traitements*\""));
    }

    [Fact]
    public void Un_repere_d_identite_ne_peut_pas_etre_un_synonyme()
    {
        var e = Refus(Modifie("\"libelle\": \"Pensions et retraites\"", "\"libelle\": \"Foyer fictif :\""));

        Assert.Contains("foyer fictif", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Les_identifiants_de_postes_sont_uniques()
    {
        Refus(Modifie("\"id\": \"pensions\"", "\"id\": \"salaires\""));
    }

    [Fact]
    public void Les_identifiants_de_controles_sont_uniques()
    {
        var json = Modifie(
            "\"controles\": [ { \"id\": \"total-egal-somme\", \"total\": \"total\", \"termes\": [ \"salaires\", \"pensions\" ] } ]",
            "\"controles\": [ { \"id\": \"c\", \"total\": \"total\", \"termes\": [ \"salaires\", \"pensions\" ] }, { \"id\": \"c\", \"total\": \"total\", \"termes\": [ \"salaires\", \"pensions\" ] } ]");

        Refus(json);
    }

    [Theory]
    [InlineData("03/12/2026")]
    [InlineData("2026-13-45")]
    [InlineData("2026-1-3")]
    [InlineData("")]
    public void Une_date_qui_n_est_pas_AAAA_MM_JJ_est_refusee(string date)
    {
        Refus(Modifie(
            "\"libelle\": \"Pensions et retraites\", \"origine\": \"ConstateSurEmpreinte\", \"date\": \"2026-12-03\"",
            $"\"libelle\": \"Pensions et retraites\", \"origine\": \"ConstateSurEmpreinte\", \"date\": \"{date}\""));
    }

    [Fact]
    public void Un_synonyme_officiel_sans_reference_est_refuse()
    {
        Refus(Modifie(", \"reference\": \"cerfa 2042 case 1AJ\"", string.Empty));
    }

    [Theory]
    [InlineData("\"regle\": { \"type\": \"Colonne\", \"parametre\": \"Exercice N\" }", "\"regle\": { \"type\": \"Colonne\" }")]
    [InlineData("\"regle\": { \"type\": \"CodeDeLigne\", \"parametre\": \"TT\" }", "\"regle\": { \"type\": \"CodeDeLigne\" }")]
    [InlineData("\"regle\": { \"type\": \"MemeLigne\" }", "\"regle\": { \"type\": \"MemeLigne\", \"parametre\": \"X\" }")]
    public void Le_parametre_de_la_regle_est_obligatoire_pour_colonne_et_code_et_interdit_pour_meme_ligne(string ancien, string nouveau)
    {
        Refus(Modifie(ancien, nouveau));
    }

    [Theory]
    [InlineData("T T")]
    [InlineData(" TT")]
    [InlineData("TT ")]
    [InlineData("T\u00A0T")]
    public void Un_code_de_ligne_contenant_une_espace_est_refuse(string code)
    {
        Refus(Modifie("\"parametre\": \"TT\"", "\"parametre\": \"" + code + "\""));
    }

    [Theory]
    [InlineData("\"champCible\": \"1AJ\"", "\"ChampCible\": \"1AJ\"")]
    [InlineData("\"reperesIdentite\"", "\"ReperesIdentite\"")]
    [InlineData("\"module\": \"Ir\"", "\"MODULE\": \"Ir\"")]
    public void Une_propriete_dans_une_autre_casse_est_refusee(string ancien, string nouveau)
    {
        Refus(Modifie(ancien, nouveau));
    }

    [Theory]
    [InlineData("\"termes\": [ \"salaires\", \"pensions\" ]", "\"termes\": [ \"salaires\", \"inconnu\" ]")]
    [InlineData("\"total\": \"total\"", "\"total\": \"inconnu\"")]
    [InlineData("\"termes\": [ \"salaires\", \"pensions\" ]", "\"termes\": [ \"salaires\", \"total\" ]")]
    [InlineData("\"termes\": [ \"salaires\", \"pensions\" ]", "\"termes\": [ \"salaires\" ]")]
    public void Un_controle_ne_reference_que_des_postes_existants_distincts_du_total(string ancien, string nouveau)
    {
        Refus(Modifie(ancien, nouveau));
    }

    [Theory]
    [InlineData("\"version\": 1", "\"version\": 0")]
    [InlineData("\"anneeRevenus\": 2025", "\"anneeRevenus\": 1800")]
    [InlineData("\"libelle\": \"Revenus de l'annee\"", "\"libelle\": \" \"")]
    [InlineData("\"champCible\": \"1AJ\"", "\"champCible\": \"\"")]
    [InlineData("\"id\": \"demo-test\"", "\"id\": \"\"")]
    [InlineData("\"titre\": \"Relevé de démonstration (fictif)\"", "\"titre\": \"  \"")]
    public void Les_valeurs_hors_domaine_sont_refusees(string ancien, string nouveau)
    {
        Refus(Modifie(ancien, nouveau));
    }

    [Fact]
    public void Au_plus_le_nombre_maximal_de_postes_est_admis()
    {
        var postes = string.Join(",", Enumerable.Range(0, LecteurDescripteur.MaxPostes + 1).Select(i =>
            $"{{ \"id\": \"p{i}\", \"champCible\": \"1AJ\", \"libellePoste\": \"P\", \"synonymes\": [ {{ \"libelle\": \"libelle {i}\", \"origine\": \"VarianteDeCabinet\", \"date\": \"2026-12-03\" }} ], \"regle\": {{ \"type\": \"MemeLigne\" }} }}"));
        var json = "{ \"id\": \"d\", \"titre\": \"Titre\", \"version\": 1, \"module\": \"Ir\", \"millesime\": { \"anneeRevenus\": 2025, \"anneeLue\": 2025, \"libelle\": \"annee\" }, \"reperesIdentite\": [ \"titre\" ], \"postes\": [ " + postes + " ], \"controles\": [] }";

        var e = Refus(json);

        Assert.Contains("postes", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_json_trop_volumineux_est_refuse()
    {
        Refus(new string(' ', LecteurDescripteur.MaxCaracteres + 1) + DescripteurDeTest.Valide);
    }

    [Fact]
    public void Un_descripteur_sans_controle_est_admis()
    {
        var json = Modifie("\"controles\": [ { \"id\": \"total-egal-somme\", \"total\": \"total\", \"termes\": [ \"salaires\", \"pensions\" ] } ]", "\"controles\": []");

        var d = LecteurDescripteur.Lire(json);

        Assert.Equal("demo-test", d.Id);
        Assert.Empty(d.Controles);
    }
}
