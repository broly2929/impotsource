using System.Globalization;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Tests.Import.Lecture;

namespace ImpotSource.Presentation.Tests.Import.Relecture;

/// <summary>
/// Comparaison du revenu fiscal de référence lu sur un avis des revenus 2025 au recalcul du module Impôt sur le revenu (J39, passe B ; D58), affichée en contrôle de la relecture, jamais enregistrée, calculée sur l'état courant
/// du foyer sans le modifier. Rien d'autre n'est comparé (l'impôt net et les parts ne sont pas lus, les taux ne sont jamais comparés). PDF fictifs générés en mémoire.
/// </summary>
public class ComparaisonRfrAvisImpotRevenuTests
{
    private const string IntituleRfr = "Revenu fiscal de référence comparé au recalcul du module Impôt sur le revenu";
    private const string Marque = "importé, à vérifier";

    private static ImportAvisImpotRevenuBanc AvecResultat()
    {
        var b = new ImportAvisImpotRevenuBanc();
        Outils.Remplir(b.Vm, ("0DA", "1980"), ("1AJ", "50 000"));
        Assert.NotNull(b.Vm.Resultat);
        return b;
    }

    private static decimal RfrCalcule(ImportAvisImpotRevenuBanc b) => b.Vm.Resultat!.Ligne(ClesResultat.Rfr).Valeur;

    private static AvisImpotRevenuFictif Avis(decimal rfr) => new() { Rfr = rfr.ToString("0", CultureInfo.InvariantCulture) };

    private static LigneControle Controle(RelectureImport r, string intitule) => Assert.Single(r.Controles, c => c.Intitule == intitule);

    private static LigneRelecture Ligne(RelectureImport r, string poste) => r.Lignes.Single(l => l.PosteId == poste);

    [Fact]
    public async Task Sans_resultat_du_module_IR_le_controle_est_non_evaluable_et_la_ligne_reste_lue()
    {
        var b = new ImportAvisImpotRevenuBanc();
        Assert.Null(b.Vm.Resultat);
        b.Preparer(new AvisImpotRevenuFictif().Pdf());

        await b.Importer();

        var c = Controle(b.Relecture, IntituleRfr);
        Assert.Equal(EtatControle.NonEvaluable, c.Etat);
        Assert.Equal(IntituleRfr + " : non évaluable : le module Impôt sur le revenu n'a pas de résultat", c.Phrase);
        Assert.Equal(NiveauConfiance.Lu, Ligne(b.Relecture, "rfr").Confiance);
    }

    [Fact]
    public async Task Un_revenu_fiscal_de_reference_egal_au_recalcul_reussit_et_la_ligne_reste_lue()
    {
        var b = AvecResultat();
        b.Preparer(Avis(RfrCalcule(b)).Pdf());

        await b.Importer();

        var c = Controle(b.Relecture, IntituleRfr);
        Assert.Equal(EtatControle.Reussi, c.Etat);
        Assert.Equal(IntituleRfr + " : réussi", c.Phrase);
        Assert.Equal(NiveauConfiance.Lu, Ligne(b.Relecture, "rfr").Confiance);
        Assert.Equal(string.Empty, Ligne(b.Relecture, "rfr").Motif);
    }

    [Fact]
    public async Task Un_ecart_met_la_ligne_a_verifier_avec_le_motif_du_recalcul_et_la_valeur_lue_reste_celle_qui_est_ecrite()
    {
        var b = AvecResultat();
        var calcule = RfrCalcule(b);
        var lu = calcule + 100m;
        b.Preparer(Avis(lu).Pdf());

        Assert.True(await b.Importer());

        var c = Controle(b.Relecture, IntituleRfr);
        Assert.Equal(EtatControle.Ecart, c.Etat);
        Assert.Equal(IntituleRfr + " : en écart de 100 €", c.Phrase);
        Assert.Contains(Formats.Euros(calcule), c.Resultat, StringComparison.Ordinal);
        Assert.Contains(Formats.Euros(lu), c.Resultat, StringComparison.Ordinal);
        var ligne = Ligne(b.Relecture, "rfr");
        Assert.Equal(NiveauConfiance.AVerifier, ligne.Confiance);
        Assert.Contains($"Revenu fiscal de référence différent du recalcul du module Impôt sur le revenu (calculé {Formats.Euros(calcule)}, lu {Formats.Euros(lu)})", ligne.Motif, StringComparison.Ordinal);
        Assert.True(ligne.Retenir);
        Assert.Equal(lu.ToString("0", CultureInfo.InvariantCulture), b.Tf.Situation.Rfr.Texte);
        Assert.Equal(Marque, b.Tf.Situation.Rfr.LibelleAVerifier);
    }

    [Fact]
    public async Task La_comparaison_est_calculee_sur_l_etat_courant_du_foyer()
    {
        var b = AvecResultat();
        var premier = RfrCalcule(b);
        b.Preparer(Avis(premier).Pdf(), appliquer: false);
        await b.Importer();
        Assert.Equal(EtatControle.Reussi, Controle(b.Relecture, IntituleRfr).Etat);

        b.Vm.Formulaire["1AJ"].Texte = "60000";
        var second = RfrCalcule(b);
        Assert.NotEqual(premier, second);
        b.Dialogues.RelecturesRecues.Clear();
        b.Preparer(Avis(premier).Pdf(), appliquer: false);
        await b.Importer();

        var c = Controle(b.Relecture, IntituleRfr);
        Assert.Equal(EtatControle.Ecart, c.Etat);
        Assert.Contains(Formats.Euros(second), c.Resultat, StringComparison.Ordinal);
    }

    [Fact]
    public async Task La_comparaison_ne_modifie_pas_le_foyer_et_n_est_jamais_enregistree()
    {
        var b = AvecResultat();
        var avant = b.Serialise();
        var resultat = b.Vm.Resultat;
        var modifie = b.Document.Modifie;
        b.Preparer(Avis(RfrCalcule(b) + 100m).Pdf(), appliquer: false);

        Assert.False(await b.Importer());

        Assert.Equal(EtatControle.Ecart, Controle(b.Relecture, IntituleRfr).Etat);
        Assert.Equal(avant, b.Serialise());
        Assert.Same(resultat, b.Vm.Resultat);
        Assert.Equal(modifie, b.Document.Modifie);

        var importe = AvecResultat();
        var lu = RfrCalcule(importe) + 100m;
        importe.Preparer(Avis(lu).Pdf());
        Assert.True(await importe.Importer());
        var manuel = AvecResultat();
        manuel.Tf.Situation.Rfr.Texte = lu.ToString("0", CultureInfo.InvariantCulture);
        Assert.Equal(manuel.Serialise(), importe.Serialise());
        Assert.DoesNotContain("différent", importe.Texte(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Un_revenu_fiscal_de_reference_non_lu_rend_la_comparaison_non_evaluable()
    {
        var b = AvecResultat();
        // Deux montants sur la ligne du revenu fiscal de référence : le poste est ambigu, aucune valeur n'est retenue (un poste ni lu ni ambigu ferait refuser tout l'avis).
        var avis = new AvisImpotRevenuFictif();
        avis.Parasites.Add((555, 675, "50 000"));
        b.Preparer(avis.Pdf());

        await b.Importer();

        Assert.Empty(b.Dialogues.Erreurs);
        Assert.Equal(string.Empty, Ligne(b.Relecture, "rfr").Valeur);
        Assert.Equal("ambigu", Ligne(b.Relecture, "rfr").ConfianceAffichee);
        var c = Controle(b.Relecture, IntituleRfr);
        Assert.Equal(EtatControle.NonEvaluable, c.Etat);
        Assert.Equal(IntituleRfr + " : non évaluable : le revenu fiscal de référence n'a pas été lu sur l'avis", c.Phrase);
    }

    [Fact]
    public async Task Un_avis_2024_n_a_aucune_comparaison_au_recalcul()
    {
        var b = AvecResultat();
        b.Preparer(ImportAvisImpotRevenuBanc.Avis2024().Pdf());

        await b.Importer();

        // Les contrôles de l'avis sont montrés (contrôle positif), mais aucun n'est une comparaison au recalcul.
        Assert.Contains(b.Relecture.Controles, c => c.Intitule.StartsWith("Plafonds non utilisés", StringComparison.Ordinal));
        Assert.DoesNotContain(b.Relecture.Controles, c => c.Intitule.Contains("comparé au recalcul", StringComparison.Ordinal));
        Assert.DoesNotContain(b.Relecture.Rappels, x => x.Contains("comparé au recalcul", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Seuls_le_revenu_fiscal_de_reference_et_le_nombre_de_parts_sont_compares_et_les_rappels_le_disent()
    {
        var b = AvecResultat();
        b.Preparer(Avis(RfrCalcule(b)).Pdf());

        await b.Importer();

        // J39b : le nombre de parts rejoint le RFR (D53 choix 7) ; l'impôt net et l'impôt dû ne sont pas comparés (périmètre non établi), les taux jamais.
        Assert.Equal(2, b.Relecture.Controles.Count(c => c.Intitule.Contains("comparé au recalcul", StringComparison.Ordinal)));
        Assert.Contains(
            "Le revenu fiscal de référence et le nombre de parts sont comparés au recalcul du module Impôt sur le revenu ; l'impôt net et l'impôt dû sont lus sans comparaison (périmètre non établi par une source admise), le nombre d'enfants est confirmé par les parts recalculées avant d'être proposé et les taux imprimés ne sont jamais comparés. Après « Appliquer », le revenu imposable et l'impôt avant réductions recalculés avec votre saisie sont comparés à ceux de l'avis (contrôle de bouclage, qui ne bloque rien).",
            b.Relecture.Rappels);
        Assert.Contains(
            "Le revenu fiscal de référence est proposé au champ de la zone « Ma situation » du module Taxe foncière ; le nombre de parts l'est au champ « Nombre de parts » de la même zone ; l'impôt net, l'impôt dû et les taux ne sont jamais écrits.",
            b.Relecture.Rappels);
    }

    [Fact]
    public async Task Les_rappels_et_les_controles_de_l_avis_sont_montres_en_relecture()
    {
        var b = AvecResultat();
        b.Preparer(Avis(RfrCalcule(b)).Pdf());

        await b.Importer();

        Assert.Contains(b.Relecture.Rappels, x => x.StartsWith("L'impôt et les taux ne sont jamais saisis", StringComparison.Ordinal));
        var somme = Controle(b.Relecture, "Plafonds non utilisés + plafond sur les revenus = plafond pour les cotisations (déclarant 1)");
        Assert.Equal(EtatControle.Reussi, somme.Etat);
        Assert.Equal("Plafonds non utilisés + plafond sur les revenus = plafond pour les cotisations (déclarant 1) : réussi", somme.Phrase);
    }

    [Fact]
    public async Task Un_controle_de_l_avis_en_echec_est_montre_en_ecart_avec_son_detail()
    {
        var b = AvecResultat();
        var avis = Avis(RfrCalcule(b));
        avis.Plafond.Cotisations = ["9 000", "7 000"];
        b.Preparer(avis.Pdf());

        await b.Importer();

        var somme = Controle(b.Relecture, "Plafonds non utilisés + plafond sur les revenus = plafond pour les cotisations (déclarant 1)");
        Assert.Equal(EtatControle.Ecart, somme.Etat);
        Assert.StartsWith("en échec : ", somme.Resultat, StringComparison.Ordinal);
        Assert.Contains("somme lue 10000", somme.Resultat, StringComparison.Ordinal);
    }
}
