using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Tests.Import.Lecture;

namespace ImpotSource.Presentation.Tests.Import.Relecture;

/// <summary>
/// Nombre de parts d'un avis d'impôt sur le revenu des revenus du millésime (J39b, partie 1 ; D53 choix 7, D58) : proposé au champ « Nombre de parts » de « Ma situation » du module Taxe foncière (clé <c>tf.situation.parts</c>),
/// comparé aux parts du recalcul du module Impôt sur le revenu (état courant, jamais enregistré), avec la marque « importé, à vérifier » ; avis des revenus précédents : non applicable. Le nombre d'enfants est montré sans
/// comparaison ni écriture ; l'impôt net et l'impôt dû ne sont jamais comparés (périmètre non établi). Emplacements calibrés sur un seul avis (réserve) ; PDF fictifs en mémoire, valeurs inventées.
/// </summary>
public class ImportPartsAvisImpotRevenuTests
{
    private const string IntituleParts = "Nombre de parts comparé au recalcul du module Impôt sur le revenu";
    private const string Marque = "importé, à vérifier";

    private static ImportAvisImpotRevenuBanc AvecResultat()
    {
        var b = new ImportAvisImpotRevenuBanc();
        Outils.Remplir(b.Vm, ("0DA", "1980"), ("1AJ", "50 000"));
        Assert.NotNull(b.Vm.Resultat);
        return b;
    }

    private static decimal PartsCalculees(ImportAvisImpotRevenuBanc b) => b.Vm.Resultat!.Ligne(ClesResultat.NombreParts).Valeur;

    private static AvisImpotRevenuFictif Avis(string parts) => new() { AvecSituation = true, Parts = parts };

    private static LigneControle Controle(RelectureImport r, string intitule) => Assert.Single(r.Controles, c => c.Intitule == intitule);

    private static LigneRelecture Ligne(RelectureImport r, string poste) => r.Lignes.Single(l => l.PosteId == poste);

    [Fact]
    public async Task Un_avis_2025_propose_les_parts_au_champ_de_la_zone_Ma_situation_de_la_taxe_fonciere_avec_la_marque_et_la_cle_provisoire()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Preparer(Avis("2,50").Pdf());

        Assert.True(await b.Importer());

        var parts = Ligne(b.Relecture, "parts");
        Assert.Equal("tf.situation.parts", parts.Code);
        Assert.False(parts.EstControleSeul);
        Assert.Equal(NiveauConfiance.AVerifier, parts.Confiance);
        Assert.True(parts.Retenir);
        Assert.Equal("2,50", b.Tf.Situation.Parts.Texte);
        Assert.True(b.Tf.Situation.Parts.AVerifier);
        Assert.Equal(Marque, b.Tf.Situation.Parts.LibelleAVerifier);
        Assert.Equal("45678", b.Tf.Situation.Rfr.Texte);
        Assert.True(b.Document.Modifie);
    }

    [Fact]
    public async Task L_import_des_parts_n_ecrit_aucune_case_de_l_IR_ni_le_module_Location_meublee_et_le_nombre_d_enfants_n_est_jamais_ecrit()
    {
        var b = new ImportAvisImpotRevenuBanc();
        var avis = Avis("2,50");
        avis.EnfantsResidenceExclusive = "2";
        avis.AutresNombresDeLaRangee.Add((340, "1"));
        b.Preparer(avis.Pdf());

        Assert.True(await b.Importer());

        Assert.All(b.Vm.Formulaire.Champs.Where(c => c.Code != "Situation"), c => Assert.True(c.EstVide, c.Code));
        Assert.Empty(b.Lmnp.Biens);
        Assert.True(Ligne(b.Relecture, "enfants-residence-exclusive").EstControleSeul);
        Assert.True(Ligne(b.Relecture, "entier-colonne-non-determinee-1").EstControleSeul);
        Assert.Equal(NiveauConfiance.AVerifier, Ligne(b.Relecture, "enfants-residence-exclusive").Confiance);
        Assert.DoesNotContain(b.Relecture.LignesAffichees, l => l.PosteId.StartsWith("enfants", StringComparison.Ordinal) || l.PosteId.StartsWith("entier", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Le_nombre_d_enfants_et_l_impot_ne_sont_jamais_compares_au_recalcul()
    {
        var b = AvecResultat();
        var avis = Avis("2,50");
        avis.EnfantsResidenceExclusive = "2";
        avis.AvecRecapitulatif = true;
        b.Preparer(avis.Pdf());

        await b.Importer();

        Assert.Equal(2, b.Relecture.Controles.Count(c => c.Intitule.Contains("comparé au recalcul", StringComparison.Ordinal)));
        Assert.DoesNotContain(b.Relecture.Controles, c => c.Intitule.Contains("enfants", StringComparison.OrdinalIgnoreCase) && c.Intitule.Contains("recalcul", StringComparison.Ordinal));
        Assert.DoesNotContain(b.Relecture.Controles, c => (c.Intitule.Contains("impôt net", StringComparison.OrdinalIgnoreCase) || c.Intitule.Contains("dû", StringComparison.Ordinal)) && c.Intitule.Contains("recalcul", StringComparison.Ordinal));
        // L'égalité des deux lignes d'impôt est un contrôle interne de l'avis, pas une comparaison au recalcul.
        Assert.Single(b.Relecture.Controles, c => c.Intitule.Contains("égal à « Impôt sur le revenu dû »", StringComparison.Ordinal) && c.Etat == EtatControle.Reussi);
        Assert.Equal(4100m, Ligne(b.Relecture, "impot-net").Valeur is { } v ? decimal.Parse(v, System.Globalization.CultureInfo.GetCultureInfo("fr-FR")) : -1m);
        Assert.True(Ligne(b.Relecture, "impot-net").EstControleSeul);
        Assert.True(Ligne(b.Relecture, "impot-du").EstControleSeul);
    }

    [Fact]
    public async Task Des_parts_egales_au_recalcul_reussissent_et_la_ligne_reste_a_verifier_avec_la_reserve_de_position()
    {
        var b = AvecResultat();
        var calcule = PartsCalculees(b);
        b.Preparer(Avis(calcule.ToString("0.00", System.Globalization.CultureInfo.GetCultureInfo("fr-FR"))).Pdf());

        await b.Importer();

        var c = Controle(b.Relecture, IntituleParts);
        Assert.Equal(EtatControle.Reussi, c.Etat);
        Assert.Equal(IntituleParts + " : réussi", c.Phrase);
        Assert.Equal(NiveauConfiance.AVerifier, Ligne(b.Relecture, "parts").Confiance);
    }

    [Fact]
    public async Task Un_ecart_avec_le_recalcul_est_affiche_la_ligne_est_a_verifier_la_valeur_lue_est_proposee_et_rien_n_est_enregistre()
    {
        var b = AvecResultat();
        var calcule = PartsCalculees(b);
        var lu = calcule + 1.5m;
        var texte = lu.ToString("0.00", System.Globalization.CultureInfo.GetCultureInfo("fr-FR"));
        b.Preparer(Avis(texte).Pdf());

        Assert.True(await b.Importer());

        var c = Controle(b.Relecture, IntituleParts);
        Assert.Equal(EtatControle.Ecart, c.Etat);
        Assert.Equal(IntituleParts + " : en écart de 1,5 part(s)", c.Phrase);
        Assert.Contains(Formats.Parts(calcule), c.Resultat, StringComparison.Ordinal);
        Assert.Contains(Formats.Parts(lu), c.Resultat, StringComparison.Ordinal);
        var ligne = Ligne(b.Relecture, "parts");
        Assert.Equal(NiveauConfiance.AVerifier, ligne.Confiance);
        Assert.Contains($"Nombre de parts différent du recalcul du module Impôt sur le revenu (calculé {Formats.Parts(calcule)}, lu {Formats.Parts(lu)})", ligne.Motif, StringComparison.Ordinal);
        Assert.True(ligne.Retenir);
        Assert.Equal(texte, b.Tf.Situation.Parts.Texte);

        // Fichier identique à la saisie manuelle des mêmes valeurs : ni écart, ni marque, ni contrôle enregistrés.
        var manuel = AvecResultat();
        manuel.Tf.Situation.Rfr.Texte = "45678";
        manuel.Tf.Situation.Parts.Texte = texte;
        Assert.Equal(manuel.Serialise(), b.Serialise());
        Assert.DoesNotContain("différent", b.Texte(), StringComparison.Ordinal);
        Assert.DoesNotContain("importé", b.Texte(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Sans_resultat_du_module_IR_la_comparaison_des_parts_est_non_evaluable_et_la_valeur_est_tout_de_meme_proposee()
    {
        var b = new ImportAvisImpotRevenuBanc();
        Assert.Null(b.Vm.Resultat);
        b.Preparer(Avis("2,00").Pdf());

        Assert.True(await b.Importer());

        var c = Controle(b.Relecture, IntituleParts);
        Assert.Equal(EtatControle.NonEvaluable, c.Etat);
        Assert.Equal(IntituleParts + " : non évaluable : le module Impôt sur le revenu n'a pas de résultat", c.Phrase);
        Assert.Equal("2", b.Tf.Situation.Parts.Texte);
    }

    [Fact]
    public async Task Des_parts_non_lues_rendent_la_comparaison_non_evaluable_et_ne_proposent_rien()
    {
        var b = AvecResultat();
        b.Preparer(new AvisImpotRevenuFictif().Pdf());

        await b.Importer();

        var c = Controle(b.Relecture, IntituleParts);
        Assert.Equal(EtatControle.NonEvaluable, c.Etat);
        Assert.Equal(IntituleParts + " : non évaluable : le nombre de parts n'a pas été lu sur l'avis", c.Phrase);
        Assert.True(Ligne(b.Relecture, "parts").EstControleSeul);
        Assert.True(b.Tf.Situation.Parts.EstVide);
    }

    [Fact]
    public async Task Des_parts_ambigues_ne_sont_pas_proposees_et_la_comparaison_est_non_evaluable()
    {
        var b = AvecResultat();
        var avis = Avis("2,00");
        avis.SecondeLigneADecimaux = (497, 650, "1,50");
        b.Preparer(avis.Pdf());

        await b.Importer();

        Assert.Equal(EtatControle.NonEvaluable, Controle(b.Relecture, IntituleParts).Etat);
        Assert.Equal("ambigu", Ligne(b.Relecture, "parts").ConfianceAffichee);
        Assert.True(b.Tf.Situation.Parts.EstVide);
    }

    [Fact]
    public async Task Des_parts_que_le_champ_refuse_ne_sont_pas_retenables_et_rien_n_est_ecrit()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Preparer(Avis("0,75").Pdf());

        await b.Importer();

        Assert.False(Ligne(b.Relecture, "parts").Retenir);
        Assert.True(b.Tf.Situation.Parts.EstVide);
    }

    [Fact]
    public async Task Des_parts_differentes_deja_saisies_sont_confirmees_avant_d_etre_remplacees_et_un_refus_laisse_le_champ()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Tf.Situation.Parts.Texte = "1";
        b.Dialogues.ConfirmationsRemplacement.Enqueue(false);
        b.Preparer(Avis("2,50").Pdf());

        await b.Importer();

        var remplacement = Assert.Single(b.Dialogues.RemplacementsPresentes, r => r.Champ == b.Tf.Situation.Parts.Libelle);
        Assert.Equal("1", remplacement.Ancienne);
        Assert.Equal("2,50", remplacement.Nouvelle);
        Assert.Equal("1", b.Tf.Situation.Parts.Texte);
        Assert.False(b.Tf.Situation.Parts.AVerifier);
    }

    [Fact]
    public async Task Des_parts_identiques_a_la_valeur_deja_saisie_ne_sont_ni_confirmees_ni_marquees()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Tf.Situation.Parts.Texte = "2,5";
        b.Preparer(Avis("2,50").Pdf());

        await b.Importer();

        Assert.DoesNotContain(b.Dialogues.RemplacementsPresentes, r => r.Champ == b.Tf.Situation.Parts.Libelle);
        Assert.False(b.Tf.Situation.Parts.AVerifier);
        Assert.Equal("2,5", b.Tf.Situation.Parts.Texte);
    }

    [Fact]
    public async Task Un_avis_des_revenus_precedents_ne_propose_pas_les_parts_et_n_ouvre_aucune_comparaison()
    {
        var b = AvecResultat();
        var avis = Avis("2,50");
        avis.Annee = 2024;
        b.Preparer(avis.Pdf());

        await b.Importer();

        var parts = Ligne(b.Relecture, "parts");
        Assert.True(parts.EstControleSeul);
        Assert.Contains("revenus 2024 : ne sont pas ceux des revenus 2025", parts.Motif, StringComparison.Ordinal);
        Assert.True(b.Tf.Situation.Parts.EstVide);
        Assert.DoesNotContain(b.Relecture.Controles, c => c.Intitule == IntituleParts);
    }
}
