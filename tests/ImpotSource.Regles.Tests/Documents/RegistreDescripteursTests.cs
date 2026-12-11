using ImpotSource.Regles.Documents;

namespace ImpotSource.Regles.Tests.Documents;

/// <summary>
/// Registre des descripteurs embarqués (J36), premier descripteur réel en J37 (liasse 2033) ; la liste publiée (id, version, empreinte SHA-256) est figée comme un golden : toute modification d'une version publiée
/// fait échouer le test tant que la version n'est pas incrémentée (nouveau fichier, nouvelle ligne de la liste publiée).
/// </summary>
public class RegistreDescripteursTests
{
    /// <summary>Descripteurs publiés. Une ligne par version ; ne jamais modifier une ligne existante (incrémenter la version du descripteur et ajouter une ligne).</summary>
    private static readonly EmpreinteDescripteur[] Publie =
    [
        // J37, étape 2a : liasse fiscale 2033 (tableaux 2033-B et 2033-C), exercice clos en 2025, formulaire 2033-SD 2026 (cerfa 15948*08).
        new("liasse-2033-2026", 1, "D6C66181A2352F5715FEEE44B965EF6AE8ED3E3232A601500E977E5DED754174"),

        // J38, étape 1 : avis de taxe foncière 2026 (propriétés bâties), libellés relevés par le propriétaire d'un avis réel (hors dépôt, aucune notice officielle lisible ; D57).
        new("avis-taxe-fonciere-2026", 1, "0CE0CC6154FBE27A4C5DCC48BB181A91F89303734296A9B5F0666431727FE8C8"),

        // J39, étape 1 (passe A) : avis d'impôt sur le revenu 2026 (revenus 2025), libellés relevés sur l'empreinte d'un avis réel (hors dépôt ; D58).
        new("avis-impot-revenu-2026", 1, "E15188E04B0839C41F078E281EB0A42BB40D86E2B6E6AF8EAAA1723447965C18"),

        // J39b : version 2 de l'avis d'impôt sur le revenu 2026 : sections « situation » (nombre de parts), « detail » (impôt net) et « recapitulatif » (impôt dû) ajoutées, version 1 intacte ; libellés non sourcés officiellement (relevé de Broly ; D58).
        new("avis-impot-revenu-2026", 2, "927D1DD5D4CF52B99C4A801DF40709223B60355615CF6F52F747F03D393CFAEE"),

        // J39b, partie 2 : version 3 : la section « plafond » s'arrête à la première ligne « PRELEVEMENT A LA » sous son début (la phrase d'explication d'un taux reprend ces mots plus bas) ; versions 1 et 2 intactes.
        new("avis-impot-revenu-2026", 3, "4B1C35E675857D49FC3B58273E02F066D895BAD52780599FBF0327914ED88C92"),

        // J40, étape 1 : pages de bilan et de compte de résultat d'un cabinet comptable (exercice clos en 2025), mise en page constatée sur l'empreinte d'un seul document ; réserve générale, tout est de contrôle seul à cette étape (D59).
        new("bilan-cabinet-2026", 1, "A025373FA005B9562D38602ED5AA9D287BC27961FC1083EFF1C1E34F85FBFE66"),

        // J53, étape 1 : version 2 de l'avis de taxe foncière 2026 : l'avis officiel réel n'imprime aucun intitulé de ligne ni de colonne dans sa couche texte ; lecture de la grille de la page 2 par positions (colonnes par abscisse,
        // rangées par ordre vertical), identité ancrée sur le texte de la page 1, millésime lu dans la date de la page 1 ; version 1 intacte (D57, ajout du 2026-12-09).
        new("avis-taxe-fonciere-2026", 2, "BFAB7EC8D86AB5DA662E00C90653A8AAE5983CC20E168C775EDD0F3047EF5C9A"),
    ];

    [Fact]
    public void Le_registre_embarque_est_identique_a_la_liste_publiee()
    {
        var ecarts = RegistreDescripteurs.Ecarts(Publie, RegistreDescripteurs.Empreintes());

        Assert.True(ecarts.Count == 0, string.Join(" ; ", ecarts));
    }

    [Fact]
    public void L_empreinte_est_un_SHA_256_hexadecimal_en_majuscules_du_json_en_UTF_8()
    {
        // SHA-256 de « abc » (vecteur de test FIPS 180-4).
        Assert.Equal("BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD", RegistreDescripteurs.Empreinte("abc"));
    }

    [Fact]
    public void L_empreinte_ne_depend_pas_des_fins_de_ligne()
    {
        Assert.NotEmpty(RegistreDescripteurs.Empreinte("a\nb\n"));
        Assert.Equal(RegistreDescripteurs.Empreinte("a\nb\n"), RegistreDescripteurs.Empreinte("a\r\nb\r\n"));
    }

    [Fact]
    public void Les_empreintes_des_ressources_sont_triees_par_id_puis_version()
    {
        var v2 = DescripteurDeTest.Valide.Replace("\"version\": 1", "\"version\": 2", StringComparison.Ordinal);
        var autre = DescripteurDeTest.Valide.Replace("\"id\": \"demo-test\"", "\"id\": \"autre\"", StringComparison.Ordinal);

        var liste = RegistreDescripteurs.EmpreintesDe([("b.json", v2), ("a.json", DescripteurDeTest.Valide), ("c.json", autre)]);

        Assert.Equal([("autre", 1), ("demo-test", 1), ("demo-test", 2)], liste.Select(e => (e.Id, e.Version)).ToArray());
        Assert.Equal(RegistreDescripteurs.Empreinte(DescripteurDeTest.Valide), liste[1].Sha256);
    }

    [Fact]
    public void La_lecture_ne_voit_qu_une_version_par_identifiant_la_plus_recente()
    {
        var v2 = DescripteurDeTest.Valide.Replace("\"version\": 1", "\"version\": 2", StringComparison.Ordinal);
        var autre = DescripteurDeTest.Valide.Replace("\"id\": \"demo-test\"", "\"id\": \"autre\"", StringComparison.Ordinal);

        var liste = RegistreDescripteurs.LesPlusRecentes([("a.json", DescripteurDeTest.Valide), ("b.json", v2), ("c.json", autre)]);

        Assert.Equal([("autre", 1), ("demo-test", 2)], liste.Select(d => (d.Id, d.Version)).ToArray());
    }

    [Fact]
    public void Le_registre_embarque_n_expose_qu_un_descripteur_par_identifiant_mais_garde_toutes_les_versions_publiees()
    {
        Assert.Equal(RegistreDescripteurs.Tous().Count, RegistreDescripteurs.Tous().Select(d => d.Id).Distinct().Count());
        Assert.Equal(RegistreDescripteurs.Empreintes().Select(e => (e.Id, e.Version)).ToArray(), RegistreDescripteurs.ToutesLesVersions().Select(d => (d.Id, d.Version)).ToArray());
        Assert.All(RegistreDescripteurs.Tous(), d => Assert.Equal(RegistreDescripteurs.ToutesLesVersions().Where(x => x.Id == d.Id).Max(x => x.Version), d.Version));
    }

    [Fact]
    public void Une_ressource_invalide_fait_echouer_le_chargement()
    {
        Assert.Throws<System.IO.InvalidDataException>(() => RegistreDescripteurs.EmpreintesDe([("x.json", "{}")]));
    }

    [Fact]
    public void Deux_ressources_de_meme_id_et_version_sont_refusees()
    {
        Assert.Throws<System.IO.InvalidDataException>(() => RegistreDescripteurs.EmpreintesDe([("a.json", DescripteurDeTest.Valide), ("b.json", DescripteurDeTest.Valide)]));
    }

    [Fact]
    public void Une_modification_sans_incrementer_la_version_est_detectee()
    {
        var publie = RegistreDescripteurs.EmpreintesDe([("a.json", DescripteurDeTest.Valide)]);
        var modifie = RegistreDescripteurs.EmpreintesDe([("a.json", DescripteurDeTest.Valide.Replace("Salaires\"", "Salaire\"", StringComparison.Ordinal))]);

        var ecarts = RegistreDescripteurs.Ecarts(publie, modifie);

        var ecart = Assert.Single(ecarts);
        Assert.Contains("demo-test", ecart, StringComparison.Ordinal);
        Assert.Contains("version 1", ecart, StringComparison.Ordinal);
    }

    [Fact]
    public void Une_version_publiee_supprimee_est_detectee()
    {
        var publie = RegistreDescripteurs.EmpreintesDe([("a.json", DescripteurDeTest.Valide)]);

        Assert.Single(RegistreDescripteurs.Ecarts(publie, []));
    }

    [Fact]
    public void Une_version_ajoutee_sans_etre_inscrite_a_la_liste_publiee_est_detectee()
    {
        var v2 = DescripteurDeTest.Valide.Replace("\"version\": 1", "\"version\": 2", StringComparison.Ordinal);
        var publie = RegistreDescripteurs.EmpreintesDe([("a.json", DescripteurDeTest.Valide)]);
        var actuel = RegistreDescripteurs.EmpreintesDe([("a.json", DescripteurDeTest.Valide), ("b.json", v2)]);

        Assert.Single(RegistreDescripteurs.Ecarts(publie, actuel));
    }

    [Fact]
    public void Une_liste_identique_ne_donne_aucun_ecart()
    {
        var liste = RegistreDescripteurs.EmpreintesDe([("a.json", DescripteurDeTest.Valide)]);

        Assert.Single(liste);
        Assert.Empty(RegistreDescripteurs.Ecarts(liste, liste));
    }
}
