using System.Globalization;
using ImpotSource.Presentation.Import.Avis;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Tests.Import.Lecture;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Tests.Import.Avis;

/// <summary>
/// Document de relecture d'un avis d'impôt sur le revenu (J39, passe B ; D58) : l'adaptateur rend, pour l'écran de relecture, un document dont chaque poste est une valeur typée de l'avis (champ cible = case de la
/// déclaration ou clé provisoire du module Taxe foncière ; nul pour un contrôle seul), avec le niveau et le motif de l'adaptateur et un titre lisible. PDF fictifs générés en mémoire.
/// </summary>
public class DocumentRelectureAvisImpotRevenuTests
{
    private static AvisImpotRevenuFictif Avis2024()
    {
        var avis = new AvisImpotRevenuFictif { Annee = 2024 };
        avis.Deficits.Clear();
        for (var an = 2015; an <= 2024; an++)
        {
            avis.Deficits.Add((an, (100 * (an - 2014)).ToString(CultureInfo.InvariantCulture)));
        }

        return avis;
    }

    private static DocumentLu Document(AvisImpotRevenuFictif avis)
    {
        var lecture = LectureAvisImpotRevenu.LireDocument(avis.Extraction(), [.. RegistreDescripteurs.Tous().Where(d => d.Id == AvisImpotRevenuFictif.IdDescripteur)]);
        Assert.True(lecture.EstReconnu, "Avis attendu reconnu : " + lecture.Message);
        return lecture.Document!;
    }

    private static ValeurLue Valeur(DocumentLu d, string poste) => Assert.Single(d.Valeurs, v => v.PosteId == poste);

    [Fact]
    public void Le_titre_d_un_avis_2025_nomme_la_declaration_2026_et_les_revenus_2025()
    {
        var d = Document(new AvisImpotRevenuFictif());

        Assert.Equal("Avis d'impôt sur le revenu 2026 (revenus 2025)", d.Descripteur.Titre);
        Assert.Equal(2025, d.Millesime);
        Assert.Contains(d.Descripteur.Postes, p => p.Id == "deficit-2022");
    }

    [Fact]
    public void Le_titre_d_un_avis_2024_nomme_la_declaration_2025_et_les_revenus_2024()
    {
        var d = Document(Avis2024());

        Assert.Equal("Avis d'impôt sur le revenu 2025 (revenus 2024)", d.Descripteur.Titre);
        Assert.Equal(2024, d.Millesime);
    }

    [Fact]
    public void Sur_un_avis_2024_les_deficits_et_les_plafonds_ont_pour_champ_cible_les_cases_de_la_declaration()
    {
        var d = Document(Avis2024());

        Assert.Equal("5GA", Valeur(d, "deficit-2015").ChampCible);
        Assert.Equal("5GD", Valeur(d, "deficit-2018").ChampCible);
        Assert.Equal("5GJ", Valeur(d, "deficit-2024").ChampCible);
        Assert.Equal("6PS", Valeur(d, "plafond-declarant-1").ChampCible);
        Assert.Equal("6PT", Valeur(d, "plafond-declarant-2").ChampCible);
        Assert.Equal(400m, Valeur(d, "deficit-2018").Valeur);
        Assert.Equal(10_000m, Valeur(d, "plafond-declarant-1").Valeur);
    }

    [Fact]
    public void Sur_un_avis_2024_le_revenu_fiscal_de_reference_les_taux_et_le_plafond_total_sont_des_controles_seuls()
    {
        var d = Document(Avis2024());

        foreach (var poste in new[] { "rfr", "taux-moyen", "taux-marginal", "plafond-total-declarant-1" })
        {
            Assert.Null(Valeur(d, poste).ChampCible);
        }

        Assert.Equal(45_678m, Valeur(d, "rfr").Valeur);
    }

    [Fact]
    public void Sur_un_avis_2025_seul_le_revenu_fiscal_de_reference_a_un_champ_cible_les_reports_sont_des_controles_seuls()
    {
        var d = Document(new AvisImpotRevenuFictif());

        Assert.Equal("tf.situation.rfr", Valeur(d, "rfr").ChampCible);
        Assert.Equal(45_678m, Valeur(d, "rfr").Valeur);
        Assert.Equal(NiveauConfiance.Lu, Valeur(d, "rfr").Confiance);
        Assert.Equal(["rfr"], d.Valeurs.Where(v => v.ChampCible is not null).Select(v => v.PosteId).ToArray());
        Assert.Contains(d.Valeurs, v => v.PosteId == "deficit-2022");
        Assert.Contains(d.Valeurs, v => v.PosteId == "plafond-declarant-1");
    }

    [Fact]
    public void Le_niveau_et_le_motif_de_l_adaptateur_sont_ceux_du_document_de_relecture()
    {
        var d = Document(Avis2024());

        var deficit = Valeur(d, "deficit-2018");
        Assert.Equal(NiveauConfiance.AVerifier, deficit.Confiance);
        Assert.Contains("mise en page constatée sur un avis des revenus 2025 seulement", deficit.Motif, StringComparison.Ordinal);
        Assert.Equal("Déficit de l'année 2018", d.Descripteur.Postes.Single(p => p.Id == "deficit-2018").LibellePoste);
        Assert.True(Valeur(d, "deficit-2018").Page > 0);
    }

    [Fact]
    public void Une_annee_en_double_donne_un_poste_ambigu_sans_valeur_avec_ses_candidats()
    {
        var avis = Avis2024();
        avis.Deficits.Add((2018, "999"));

        var v = Valeur(Document(avis), "deficit-2018");

        Assert.Null(v.Valeur);
        Assert.Equal(NiveauConfiance.NonTrouveOuAmbigu, v.Confiance);
        Assert.Equal([400m, 999m], v.Candidats.OrderBy(c => c).ToArray());
    }

    [Fact]
    public void Chaque_valeur_du_document_a_son_poste_dans_le_descripteur_de_relecture_et_le_descripteur_publie_n_est_pas_modifie()
    {
        var d = Document(Avis2024());
        var publie = RegistreDescripteurs.Tous().Single(p => p.Id == AvisImpotRevenuFictif.IdDescripteur);

        Assert.Contains(d.Valeurs, v => v.PosteId == "deficit-2018");
        Assert.Contains(d.Valeurs, v => v.PosteId == "plafond-declarant-2");
        Assert.All(d.Valeurs, v => Assert.Single(d.Descripteur.Postes, p => p.Id == v.PosteId));
        Assert.Equal(["rfr"], publie.Postes.Select(p => p.Id).ToArray());
        Assert.Equal("Avis d'impôt sur le revenu 2026 (revenus 2025)", publie.Titre);
    }

    [Fact]
    public void Le_resultat_de_l_adaptateur_est_retrouve_depuis_le_document_de_relecture()
    {
        var d = Document(Avis2024());

        var r = LectureAvisImpotRevenu.ResultatDe(d);

        Assert.NotNull(r);
        Assert.Equal(NatureAvisImpotRevenu.MillesimePrecedent, r.Nature);
        Assert.Contains(r.Controles, c => c.Id == "somme-plafond-declarant-1");
        Assert.Contains(r.Rappels, x => x.Contains("reports", StringComparison.Ordinal));
    }

    [Fact]
    public void Un_document_qui_ne_vient_pas_de_l_adaptateur_n_a_pas_de_resultat_d_avis()
    {
        var publie = RegistreDescripteurs.Tous().Single(p => p.Id == AvisImpotRevenuFictif.IdDescripteur);

        Assert.NotNull(LectureAvisImpotRevenu.ResultatDe(Document(new AvisImpotRevenuFictif())));
        Assert.Null(LectureAvisImpotRevenu.ResultatDe(new DocumentLu(publie, 2025, [], [])));
    }
}
