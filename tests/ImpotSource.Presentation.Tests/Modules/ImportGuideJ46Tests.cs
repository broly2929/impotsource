using System.ComponentModel;
using ImpotSource.Presentation.Exemples;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Ir;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Modules.Lmnp.Parcours;
using ImpotSource.Presentation.Parcours;
using ImpotSource.Presentation.Tests.Enregistrement;
using ImpotSource.Presentation.Tests.Import.Lecture;
using ImpotSource.Presentation.Tests.Import.Relecture;
using ImpotSource.Presentation.Tests.Parcours;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>
/// J46, « Import guidé dans la location meublée » : phrase de destination de l'avis d'impôt des revenus 2025 (relecture), message après « Appliquer » dans le module Impôt sur le revenu, états vides des listes
/// de la location meublée et phrase du parcours sans logement. Aucune règle fiscale ; PDF fictifs en mémoire, foyers fictifs.
/// </summary>
public class ImportGuideJ46Tests
{
    private const string PhraseDestination =
        "Les valeurs cochées seront écrites : le revenu fiscal de référence et le nombre de parts dans le module Taxe foncière (zone « Ma situation »), les cases du détail des revenus, de la situation et des réductions dans le module Impôt sur le revenu. Un contrôle de bouclage s'affiche après « Appliquer ».";

    private const string MessageRfr =
        "Avis appliqué : revenu fiscal de référence écrit dans Taxe foncière, zone « Ma situation », à vérifier. Impôt sur le revenu inchangé.";

    private const string MessageRfrEtParts =
        "Avis appliqué : revenu fiscal de référence et nombre de parts écrits dans Taxe foncière, zone « Ma situation », à vérifier. Impôt sur le revenu inchangé.";

    private const string MessageIdentique = "Avis appliqué : valeurs déjà identiques dans Taxe foncière. Impôt sur le revenu inchangé.";

    private static List<string> Ecouter(INotifyPropertyChanged o)
    {
        var noms = new List<string>();
        o.PropertyChanged += (_, e) => noms.Add(e.PropertyName ?? string.Empty);
        return noms;
    }

    // ---- Phrase de destination de la relecture ----

    [Fact]
    public async Task La_relecture_d_un_avis_2025_dit_ou_vont_les_valeurs_sans_toucher_aux_rappels()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Preparer(new AvisImpotRevenuFictif().Pdf());

        await b.Importer();

        Assert.Equal(PhraseDestination, b.Relecture.PhraseDestination);
        Assert.True(b.Relecture.APhraseDestination);
        Assert.StartsWith("Cet avis propose des cases", b.Relecture.Rappels[0], StringComparison.Ordinal);
        Assert.DoesNotContain(b.Relecture.Rappels, r => r == PhraseDestination);
    }

    [Fact]
    public async Task La_relecture_d_un_avis_2024_n_a_pas_de_phrase_de_destination()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Preparer(ImportAvisImpotRevenuBanc.Avis2024().Pdf());

        await b.Importer();

        Assert.Null(b.Relecture.PhraseDestination);
        Assert.False(b.Relecture.APhraseDestination);
    }

    [Fact]
    public void Les_cibles_de_la_taxe_fonciere_et_de_la_location_meublee_n_ont_pas_de_phrase_de_destination()
    {
        var b = new ImportAvisImpotRevenuBanc();

        Assert.Null(((ICibleImport)new CibleImportLmnp(b.Lmnp)).PhraseDestination);
        Assert.Null(((ICibleImport)new CibleImportTaxeFonciere(b.Tf)).PhraseDestination);
    }

    // ---- Message après « Appliquer » ----

    [Fact]
    public async Task Apres_Appliquer_un_avis_2025_le_module_Impot_sur_le_revenu_dit_ce_qui_est_ecrit_dans_la_taxe_fonciere()
    {
        var b = new ImportAvisImpotRevenuBanc();
        var noms = Ecouter(b.Ir);
        Assert.Equal(string.Empty, b.Ir.MessageImport);
        Assert.False(b.Ir.AMessageImport);
        b.Preparer(new AvisImpotRevenuFictif().Pdf());

        Assert.True(await b.Importer());

        // J54 (passe b, amendé) : le contrôle de bouclage est ajouté à la fin du message (non évaluable sur ce foyer incomplet).
        Assert.StartsWith(MessageRfr + " ", b.Ir.MessageImport, StringComparison.Ordinal);
        Assert.EndsWith(TextesCibleImportAvisImpotRevenu.BouclageNonEvaluable, b.Ir.MessageImport, StringComparison.Ordinal);
        Assert.True(b.Ir.AMessageImport);
        Assert.Contains(nameof(ModuleIr.MessageImport), noms);
        Assert.Contains(nameof(ModuleIr.AMessageImport), noms);
    }

    [Fact]
    public async Task Le_message_nomme_aussi_le_nombre_de_parts_quand_il_est_ecrit()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Preparer(new AvisImpotRevenuFictif { AvecSituation = true, Parts = "2,50" }.Pdf());

        Assert.True(await b.Importer());

        // J54 (passe b, amendé) : le contrôle de bouclage est ajouté à la fin du message (non évaluable sur ce foyer incomplet).
        Assert.StartsWith(MessageRfrEtParts + " ", b.Ir.MessageImport, StringComparison.Ordinal);
        Assert.EndsWith(TextesCibleImportAvisImpotRevenu.BouclageNonEvaluable, b.Ir.MessageImport, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Un_avis_2025_qui_ne_change_aucune_valeur_de_la_taxe_fonciere_le_dit()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Preparer(new AvisImpotRevenuFictif().Pdf());
        Assert.True(await b.Importer());
        // J54 (passe b, amendé) : le contrôle de bouclage est ajouté à la fin du message (non évaluable sur ce foyer incomplet).
        Assert.StartsWith(MessageRfr + " ", b.Ir.MessageImport, StringComparison.Ordinal);
        Assert.EndsWith(TextesCibleImportAvisImpotRevenu.BouclageNonEvaluable, b.Ir.MessageImport, StringComparison.Ordinal);

        b.Preparer(new AvisImpotRevenuFictif().Pdf());
        Assert.False(await b.Importer());

        // J54 (passe b, amendé) : le contrôle de bouclage est ajouté à la fin du message (non évaluable sur ce foyer incomplet).
        Assert.StartsWith(MessageIdentique + " ", b.Ir.MessageImport, StringComparison.Ordinal);
        Assert.EndsWith(TextesCibleImportAvisImpotRevenu.BouclageNonEvaluable, b.Ir.MessageImport, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Sans_aucune_ligne_retenue_rien_n_est_dit_identique()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Preparer(new AvisImpotRevenuFictif().Pdf(), geste: r =>
        {
            foreach (var ligne in r.Lignes)
            {
                ligne.Retenir = false;
            }
        });

        Assert.False(await b.Importer());

        Assert.False(b.Document.DernierImportSansChangement);
        Assert.Equal(string.Empty, b.Ir.MessageImport);
    }

    [Fact]
    public void Les_textes_vides_des_immobilisations_et_des_logements_nomment_leur_bouton_du_haut()
    {
        Assert.Contains("importez la liasse (bouton en haut de la page) en cochant", TextesEtatsVidesLmnp.AucuneImmobilisation, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Apres_Annuler_ou_pour_un_avis_2024_il_n_y_a_aucun_message()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Preparer(new AvisImpotRevenuFictif().Pdf(), appliquer: false);
        await b.Importer();
        Assert.Equal(string.Empty, b.Ir.MessageImport);

        var c = new ImportAvisImpotRevenuBanc();
        c.Preparer(ImportAvisImpotRevenuBanc.Avis2024().Pdf());
        Assert.True(await c.Importer());
        Assert.Equal(string.Empty, c.Ir.MessageImport);
        Assert.False(c.Ir.AMessageImport);
    }

    [Fact]
    public async Task Le_message_est_efface_au_nouvel_import()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Preparer(new AvisImpotRevenuFictif().Pdf());
        await b.Importer();
        Assert.NotEqual(string.Empty, b.Ir.MessageImport);

        b.Preparer(ImportAvisImpotRevenuBanc.Avis2024().Pdf());
        await b.Importer();

        Assert.Equal(string.Empty, b.Ir.MessageImport);
    }

    [Fact]
    public async Task Le_message_est_efface_au_changement_de_foyer()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Preparer(new AvisImpotRevenuFictif().Pdf());
        await b.Importer();
        Assert.NotEqual(string.Empty, b.Ir.MessageImport);
        b.Dialogues.Confirmations.Enqueue(true);

        Assert.True(b.Coquille.OuvrirExemple(CatalogueExemples.Exemples[0]));

        Assert.Equal(string.Empty, b.Ir.MessageImport);
        Assert.False(b.Ir.AMessageImport);
    }

    // ---- États vides des listes de la location meublée ----

    [Fact]
    public void La_liste_des_logements_vide_porte_son_texte_et_le_perd_a_l_ajout()
    {
        var m = new ModuleLmnp();
        var noms = Ecouter(m);
        Assert.True(m.AucunLogement);
        Assert.Equal(TextesEtatsVidesLmnp.AucunLogement, m.TexteAucunLogement);

        m.AjouterBien();

        Assert.False(m.AucunLogement);
        Assert.Contains(nameof(ModuleLmnp.AucunLogement), noms);
        m.SupprimerBien(m.Biens[0]);
        Assert.True(m.AucunLogement);
    }

    [Fact]
    public void Les_listes_d_un_logement_et_des_charges_non_afferentes_ont_chacune_un_indicateur_notifie()
    {
        var m = new ModuleLmnp();
        var bien = m.AjouterBien();
        var titulaire = m.Titulaires[0];
        var noms = Ecouter(bien);
        var nomsTitulaire = Ecouter(titulaire);
        Assert.True(bien.AucuneImmobilisation && bien.AucuneCharge && bien.AucunDiffere && titulaire.AucuneChargeNonAfferente);

        bien.AjouterImmobilisation();
        bien.AjouterCharge();
        bien.AjouterDiffere();
        titulaire.AjouterCharge();

        Assert.False(bien.AucuneImmobilisation);
        Assert.False(bien.AucuneCharge);
        Assert.False(bien.AucunDiffere);
        Assert.False(titulaire.AucuneChargeNonAfferente);
        Assert.Contains(nameof(BienSaisie.AucuneImmobilisation), noms);
        Assert.Contains(nameof(BienSaisie.AucuneCharge), noms);
        Assert.Contains(nameof(BienSaisie.AucunDiffere), noms);
        Assert.Contains(nameof(TitulaireSaisie.AucuneChargeNonAfferente), nomsTitulaire);
        bien.SupprimerImmobilisation(bien.Immobilisations[0]);
        Assert.True(bien.AucuneImmobilisation);
    }

    [Fact]
    public void Les_textes_des_etats_vides_sont_ceux_de_l_ergonome_sans_le_mot_bien_ni_sigle()
    {
        var m = new ModuleLmnp();
        var bien = m.AjouterBien();
        var textes = new[] { m.TexteAucunLogement, bien.TexteAucuneImmobilisation, bien.TexteAucuneCharge, bien.TexteAucunDiffere, m.Titulaires[0].TexteAucuneChargeNonAfferente };

        Assert.Equal("Aucun logement : bouton ci-dessous pour le saisir, ou « Importer une liasse ou un bilan (PDF)… » en haut de la page pour le créer depuis le document de votre comptable.", textes[0]);
        Assert.Equal("Aucune immobilisation : « Ajouter une immobilisation » (choisissez sa nature), ou importez la liasse (bouton en haut de la page) en cochant « Créer le terrain » et « Créer la construction » dans la relecture.", textes[1]);
        Assert.Equal("Aucune charge saisie pour ce logement : « Ajouter une charge » pour chacune.", textes[2]);
        Assert.Equal("Aucun stock d'amortissements différés : « Ajouter un stock différé » seulement s'il en existe un d'une année précédente ; il n'est jamais importé.", textes[3]);
        Assert.Equal("Aucune charge sans lien avec un logement : « Ajouter une charge non afférente » pour en saisir une.", textes[4]);
        foreach (var t in textes)
        {
            Assert.DoesNotContain("bien", t, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("LMNP", t, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Les_lignes_d_un_groupe_du_parcours_ont_un_indicateur_et_un_texte_qui_nomme_le_bouton_d_ajout()
    {
        var (_, _, p) = OutilsParcoursLmnp.Nouveau();
        p["A1N"].Reponse = "reel";
        OutilsParcoursLmnp.Logement(p, "Studio");
        var essayes = 0;
        foreach (var g in p.Groupes)
        {
            Assert.Equal(g.Lignes.Count == 0, g.AucuneLigne);
            Assert.Equal("Rien de saisi ici : « " + g.LibelleAjouter + " » pour ajouter une ligne.", g.TexteAucuneLigne);
            if (g.AucuneLigne)
            {
                var noms = Ecouter(g);
                if (g.Ajouter())
                {
                    essayes++;
                    Assert.False(g.AucuneLigne);
                    Assert.Contains(nameof(GroupeRepetable.AucuneLigne), noms);
                }
            }
        }

        Assert.True(essayes > 0);
    }

    // ---- Parcours sans logement ----

    [Fact]
    public void La_phrase_d_import_sans_logement_suit_la_visibilite_du_message_sans_logement()
    {
        var (_, _, p) = OutilsParcoursLmnp.Nouveau();
        var noms = Ecouter(p);
        Assert.Equal(string.Empty, p.PhraseImportSansLogement);

        p["A1N"].Reponse = "reel";

        Assert.Equal(
            "Vous avez la liasse ou le bilan de votre comptable ? Bouton « Importer une liasse ou un bilan (PDF)… » en haut de la page : la relecture propose « Nouveau logement » et les cases « Créer le terrain » et « Créer la construction ».",
            p.PhraseImportSansLogement);
        Assert.Contains(nameof(ParcoursLmnp.PhraseImportSansLogement), noms);
        OutilsParcoursLmnp.Logement(p, "Studio");
        Assert.Equal(string.Empty, p.PhraseImportSansLogement);
        Assert.DoesNotContain("bien", p.PhraseImportSansLogement, StringComparison.OrdinalIgnoreCase);
    }
}
