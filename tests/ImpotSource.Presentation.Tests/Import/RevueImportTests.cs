using ImpotSource.Presentation.Import;

namespace ImpotSource.Presentation.Tests.Import;

/// <summary>ViewModel de revue de l'import (D32) : mise en forme en lecture seule des lignes, des statuts et des compteurs.</summary>
public class RevueImportTests
{
    private static ImportDeclaration Import(int millesime, bool precedente, params LigneImport[] lignes) => new(millesime, precedente, lignes);

    private static readonly LigneImport[] Lignes =
    [
        new("Situation", "Situation de famille", "M", StatutImport.Repris, null),
        new("0DA", "Année de naissance — déclarant 1", "1952", StatutImport.Repris, null),
        new("0AL", "Case L — personne seule ayant élevé un enfant", "oui", StatutImport.Repris, null),
        new("1AJ", "Salaires — déclarant 1", "52580", StatutImport.AVerifier, null),
        new("2OP", "Option pour le barème progressif (2OP)", "oui", StatutImport.AVerifier, null),
        new("7EA", "Scolarité — collège, enfants à charge exclusive", "2", StatutImport.AVerifier, null),
        new("1CJ", "Case non gérée", "500", StatutImport.Ignore, "case non gérée par ImpotSource"),
    ];

    [Fact]
    public void Les_lignes_sont_mises_en_forme_dans_l_ordre()
    {
        var revue = new RevueImport(Import(2025, false, Lignes));

        Assert.Equal(["Situation", "0DA", "0AL", "1AJ", "2OP", "7EA", "1CJ"], revue.Lignes.Select(l => l.Code).ToArray());
        Assert.Equal(["repris", "repris", "repris", "à vérifier", "à vérifier", "à vérifier", "ignoré"], revue.Lignes.Select(l => l.Statut).ToArray());
        Assert.Equal(["Marié(e)", "1952", "coché", Formats.Euros(52580m), "coché", "2", "500"], revue.Lignes.Select(l => l.Valeur).ToArray());
        Assert.Equal(["", "", "", "", "", "", "case non gérée par ImpotSource"], revue.Lignes.Select(l => l.Motif).ToArray());
        Assert.Equal("Salaires — déclarant 1", revue.Lignes[3].Libelle);
        Assert.Equal(StatutImport.Ignore, revue.Lignes[6].StatutBrut);
    }

    [Fact]
    public void Les_compteurs_et_le_titre()
    {
        var revue = new RevueImport(Import(2025, false, Lignes));

        Assert.Equal(2025, revue.Millesime);
        Assert.False(revue.AnneePrecedente);
        Assert.Equal(3, revue.NombreRepris);
        Assert.Equal(3, revue.NombreAVerifier);
        Assert.Equal(1, revue.NombreIgnores);
        Assert.Equal("Repris : 3 — À vérifier : 3 — Ignorés : 1", revue.Compteurs);
        Assert.Equal("Déclaration des revenus 2025", revue.Titre);
        Assert.Null(revue.Avertissement);
    }

    [Fact]
    public void La_consigne_fixe_dit_que_le_foyer_est_complete_et_que_les_cases_absentes_ne_sont_pas_modifiees()
    {
        // J54 (D73) : la phrase d'avant (« le foyer importé devient un nouveau foyer ») est devenue fausse ; la vue n'écrit aucun texte.
        var revue = new RevueImport(Import(2025, false, Lignes));

        Assert.Equal("Vérifiez la liste ci-dessous avant d'appliquer. Rien n'est enregistré : les cases lues complètent votre foyer ouvert, à enregistrer ensuite. Les cases que cette déclaration ne contient pas ne sont pas modifiées : relisez-les après l'import.", revue.Consigne);
        Assert.DoesNotContain("nouveau foyer", revue.Consigne, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_pdf_du_millesime_precedent_porte_le_libelle_annee_precedente_a_verifier()
    {
        var revue = new RevueImport(Import(2024, true, Lignes));

        Assert.Equal(["repris", "repris", "repris", "année précédente, à vérifier", "année précédente, à vérifier", "année précédente, à vérifier", "ignoré"], revue.Lignes.Select(l => l.Statut).ToArray());
        Assert.Equal("Déclaration des revenus 2024 (année précédente)", revue.Titre);
        Assert.Contains("2024", revue.Avertissement, StringComparison.Ordinal);
        Assert.Contains("vérifiez", revue.Avertissement, StringComparison.Ordinal);
    }

    [Fact]
    public void Une_valeur_ignoree_est_affichee_telle_que_lue()
    {
        var revue = new RevueImport(Import(2025, false, new LigneImport("1AJ", "Salaires — déclarant 1", "Salaires", StatutImport.Ignore, "valeur illisible")));

        Assert.Equal("Salaires", revue.Lignes[0].Valeur);
    }
}
