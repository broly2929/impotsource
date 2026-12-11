using ImpotSource.Presentation.Import;

namespace ImpotSource.Presentation.Tests.Import;

/// <summary>Texte copié depuis la revue de l'import (J39b) : fonction pure, une ligne par ligne sélectionnée, cinq colonnes séparées par des tabulations, sans en-tête.</summary>
public class TexteCopieRevueImportTests
{
    private static LigneRevue Ligne(string code, string libelle, string valeur, string statut, string motif, StatutImport brut = StatutImport.Repris) => new(code, libelle, valeur, statut, motif, brut);

    [Fact]
    public void Une_ligne_donne_cinq_colonnes_separees_par_des_tabulations_sans_fin_de_ligne()
    {
        var texte = RevueImport.TexteCopie([Ligne("1AJ", "Salaires — déclarant 1", "52 580 €", "à vérifier", "m")]);

        Assert.Equal("1AJ\tSalaires — déclarant 1\t52 580 €\tà vérifier\tm", texte);
    }

    [Fact]
    public void Plusieurs_lignes_gardent_l_ordre_de_la_liste_separees_par_un_retour_chariot_et_saut_de_ligne()
    {
        var texte = RevueImport.TexteCopie([Ligne("B", "l2", "2", "repris", ""), Ligne("A", "l1", "1", "repris", ""), Ligne("C", "l3", "3", "ignoré", "x")]);

        Assert.Equal("B\tl2\t2\trepris\t\r\nA\tl1\t1\trepris\t\r\nC\tl3\t3\tignoré\tx", texte);
    }

    [Fact]
    public void Aucune_ligne_donne_un_texte_vide()
    {
        Assert.Equal(string.Empty, RevueImport.TexteCopie([]));
    }

    [Fact]
    public void Un_motif_vide_laisse_la_cinquieme_colonne_vide_apres_la_derniere_tabulation()
    {
        var texte = RevueImport.TexteCopie([Ligne("0DA", "Année", "1952", "repris", "")]);

        Assert.EndsWith("\trepris\t", texte, StringComparison.Ordinal);
        Assert.Equal(4, texte.Count(c => c == '\t'));
    }

    [Fact]
    public void Tabulations_et_retours_a_la_ligne_dans_un_champ_sont_neutralises_en_espaces()
    {
        var texte = RevueImport.TexteCopie([Ligne("1CJ", "a\tb\r\nc\nd\re", "x\ty", "ignoré", "m\r\nn", StatutImport.Ignore), Ligne("2", "l", "v", "s", "m")]);

        var lignes = texte.Split("\r\n");
        Assert.Equal(2, lignes.Length);
        foreach (var l in lignes)
        {
            Assert.Equal(4, l.Count(c => c == '\t'));
        }

        Assert.Equal("1CJ\ta b  c d e\tx y\tignoré\tm  n", lignes[0]);
    }

    [Fact]
    public void Une_ligne_de_la_revue_reelle_est_copiee_comme_elle_est_affichee()
    {
        var revue = new RevueImport(new ImportDeclaration(2025, false, [new LigneImport("1AJ", "Salaires — déclarant 1", "52580", StatutImport.AVerifier, null)]));

        Assert.Equal("1AJ\tSalaires — déclarant 1\t" + Formats.Euros(52580m) + "\tà vérifier\t", RevueImport.TexteCopie(revue.Lignes));
    }

    [Fact]
    public void Le_message_d_echec_du_presse_papiers_est_porte_par_Presentation_et_ne_contient_aucune_tabulation()
    {
        Assert.Contains("presse-papiers", RevueImport.MessageCopieImpossible, StringComparison.Ordinal);
        Assert.DoesNotContain('\t', RevueImport.MessageCopieImpossible);
    }

    [Theory]
    [InlineData("=SOMME(A1:A2)", "'=SOMME(A1:A2)")]
    [InlineData("+33 1 23", "'+33 1 23")]
    [InlineData("-500", "'-500")]
    [InlineData("@cmd", "'@cmd")]
    [InlineData("", "")]
    [InlineData("Salaires", "Salaires")]
    [InlineData("52 580 €", "52 580 €")]
    [InlineData(" =A1", " =A1")]
    [InlineData("a=b", "a=b")]
    public void Un_champ_commencant_par_un_caractere_de_formule_est_prefixe_d_une_apostrophe_seul_le_premier_caractere_compte(string champ, string attendu)
    {
        var texte = RevueImport.TexteCopie([Ligne(champ, champ, champ, champ, champ)]);

        Assert.Equal(string.Join('\t', attendu, attendu, attendu, attendu, attendu), texte);
    }
}
