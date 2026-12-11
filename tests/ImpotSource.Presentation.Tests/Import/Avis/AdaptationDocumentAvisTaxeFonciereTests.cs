using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Avis;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Pdf;
using ImpotSource.Presentation.Tests.Import.Lecture;
using ImpotSource.Presentation.Tests.Import.Relecture;

namespace ImpotSource.Presentation.Tests.Import.Avis;

/// <summary>
/// Passage de l'adaptateur de l'avis au document de la relecture (J38, étape 2, D57) : le document rendu porte les niveaux et motifs rétrogradés par l'adaptateur (taxes spéciales, dégrèvement, base × taux) et les phrases de
/// refus de l'avis ; adapter deux fois donne le même résultat. PDF fictifs générés en mémoire (montants inventés).
/// </summary>
public class AdaptationDocumentAvisTaxeFonciereTests
{
    private static ExtractionMots Mots(AvisTaxeFonciereFictif avis) => ExtracteurPdf.ExtraireMotsDiagnostiques(avis.Pdf());

    private static IReadOnlyList<ImpotSource.Regles.Documents.DescripteurDocument> Descripteurs() => [AvisTaxeFonciereFictif.Descripteur()];

    [Fact]
    public void Le_document_adapte_porte_les_niveaux_et_les_motifs_de_l_adaptateur_les_taxes_speciales_et_le_montant_de_l_impot_a_verifier()
    {
        var lecture = LectureAvisTaxeFonciere.LireDocument(Mots(RelectureDeReference()), Descripteurs());

        Assert.True(lecture.EstReconnu, lecture.Message);
        var document = lecture.Document!;
        var tse = document.Valeurs.Single(v => v.PosteId == "tse-cotisation");
        Assert.Equal(7m, tse.Valeur);
        Assert.Equal(NiveauConfiance.AVerifier, tse.Confiance);
        Assert.Contains("Taxes spéciales", tse.Motif, StringComparison.Ordinal);
        var commune = document.Valeurs.Single(v => v.PosteId == "commune-cotisation");
        Assert.Equal(NiveauConfiance.Lu, commune.Confiance);
        Assert.Equal(commune.LibelleSource, LectureBrute(RelectureDeReference()).Valeurs.Single(v => v.PosteId == "commune-cotisation").LibelleSource);
        Assert.Equal(25, document.Valeurs.Count);
        Assert.Equal(["tse-taux", "tse-base", "tse-cotisation"], document.Valeurs.Where(v => v.Confiance == NiveauConfiance.AVerifier && v.PosteId.StartsWith("tse", StringComparison.Ordinal)).Select(v => v.PosteId).ToArray());
    }

    private static AvisTaxeFonciereFictif RelectureDeReference() => ImportAvisTaxeFonciereTests.AvisCoherent();

    private static DocumentLu LectureBrute(AvisTaxeFonciereFictif avis) => MoteurLecture.Lire(Mots(avis), Descripteurs()).Document!;

    [Fact]
    public void Un_degrevement_et_un_echec_de_base_taux_sont_portes_par_le_document_adapte_et_les_valeurs_vides_restent_sans_valeur()
    {
        var avis = RelectureDeReference();
        avis.DegrevementEcf = "100";
        avis.Biens[0].Cotisation = ["999", "51", "268", "7", "196", "11", "1 525"];

        var document = LectureAvisTaxeFonciere.LireDocument(Mots(avis), Descripteurs()).Document!;

        var commune = document.Valeurs.Single(v => v.PosteId == "commune-cotisation");
        Assert.Equal(NiveauConfiance.AVerifier, commune.Confiance);
        Assert.Contains("base × taux ne retrouve pas la cotisation", commune.Motif, StringComparison.Ordinal);
        var aPayer = document.Valeurs.Single(v => v.PosteId == "montant-a-payer");
        Assert.Equal(NiveauConfiance.AVerifier, aPayer.Confiance);
        Assert.Contains("dégrèvement", aPayer.Motif, StringComparison.Ordinal);
        var sansColonne = LectureAvisTaxeFonciere.LireDocument(Mots(new AvisTaxeFonciereFictif()), Descripteurs()).Document!.Valeurs.Single(v => v.PosteId == "syndicat-base");
        Assert.Null(sansColonne.Valeur);
        Assert.Equal(NiveauConfiance.NonTrouveOuAmbigu, sansColonne.Confiance);
        Assert.True(sansColonne.Vide);
    }

    [Fact]
    public void Adapter_un_document_deja_adapte_donne_les_memes_valeurs_motifs_controles_et_rappels()
    {
        var avis = RelectureDeReference();
        avis.DegrevementEcf = "100";
        avis.Biens[0].Cotisation = ["999", "51", "268", "7", "196", "11", "1 525"];
        var premiere = LectureAvisTaxeFonciere.LireDocument(Mots(avis), Descripteurs()).Document!;
        var brute = LectureAvisTaxeFonciere.Adapter(LectureBrute(avis));

        var seconde = LectureAvisTaxeFonciere.Adapter(premiere);

        Assert.Equal(
            brute.Valeurs.Select(v => (v.PosteId, v.Valeur, v.Niveau, v.Motif)).ToArray(),
            seconde.Valeurs.Select(v => (v.PosteId, v.Valeur, v.Niveau, v.Motif)).ToArray());
        Assert.Equal(brute.Controles.Select(c => (c.Id, c.Libelle, c.Evaluable, c.Reussi, c.Detail)).ToArray(), seconde.Controles.Select(c => (c.Id, c.Libelle, c.Evaluable, c.Reussi, c.Detail)).ToArray());
        Assert.Equal(brute.Rappels, seconde.Rappels);
        Assert.NotEmpty(brute.Controles);
        Assert.Equal(25, brute.Valeurs.Count);
    }

    [Theory]
    [InlineData("2025", MotifImport.MillesimeDifferent, "Cet avis est de l'année 2025 : seul l'avis de taxe foncière 2026 est accepté, aucun nombre n'a été lu.")]
    public void Les_refus_du_document_adapte_portent_les_phrases_de_l_avis(string annee, MotifImport motif, string phrase)
    {
        var lecture = LectureAvisTaxeFonciere.LireDocument(Mots(new AvisTaxeFonciereFictif { Annee = annee }), Descripteurs());

        Assert.False(lecture.EstReconnu);
        Assert.Equal(motif, lecture.Motif);
        Assert.Equal(phrase, lecture.Message);
        Assert.Equal(2025, LectureAvisTaxeFonciere.Lire(Mots(new AvisTaxeFonciereFictif())).Millesime);
        Assert.Equal(2025, LectureAvisTaxeFonciere.LireDocument(Mots(new AvisTaxeFonciereFictif()), Descripteurs()).Document!.Millesime);
    }

    [Fact]
    public void Plusieurs_biens_donnent_la_phrase_de_renvoi_a_la_saisie_manuelle_et_aucun_document()
    {
        var avis = new AvisTaxeFonciereFictif();
        avis.Biens.Add(new AvisTaxeFonciereFictif.Bien());

        var lecture = LectureAvisTaxeFonciere.LireDocument(Mots(avis), Descripteurs());

        Assert.Equal(MotifImport.PlusieursBiens, lecture.Motif);
        Assert.Null(lecture.Document);
        Assert.Equal("Cet avis porte plusieurs biens : saisissez-les à la main dans le module Taxe foncière ; rien n'est réparti entre eux et aucun nombre n'a été importé.", lecture.Message);
    }
}
