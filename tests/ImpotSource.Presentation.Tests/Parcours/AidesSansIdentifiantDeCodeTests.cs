using System.Text.RegularExpressions;
using ImpotSource.Presentation.Modules.Ir.Parcours;
using ImpotSource.Presentation.Modules.Lmnp.Parcours;
using ImpotSource.Presentation.Modules.TaxeFonciere.Parcours;
using ImpotSource.Presentation.Parcours;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>Aucune source, aide ou explication de glossaire ne cite un identifiant de code (J33) : seules les sources admises (CGI, BOFiP, brochure, décisions) y figurent.</summary>
public class AidesSansIdentifiantDeCodeTests
{
    // Accent grave, nameof, ou « NomDeType.Membre » : un mot PascalCase composé suivi d'un point collé au membre.
    private static readonly Regex Identifiant = new(@"`|\bnameof\b|\b[A-Z][A-Za-z0-9]*[a-z][A-Za-z0-9]*[A-Z][A-Za-z0-9]*\.[A-Za-z_][A-Za-z0-9_]*|\b[A-Z][a-z]+[A-Za-z0-9]*\.[A-Z][A-Za-z0-9]+\b", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    internal static bool CiteUnIdentifiant(string? texte) => !string.IsNullOrEmpty(texte) && Identifiant.IsMatch(texte);

    [Fact]
    public void Le_detecteur_voit_un_identifiant_de_code_et_laisse_passer_une_source_admise()
    {
        Assert.True(CiteUnIdentifiant("reprend `Liste` ; lecture V119"));
        Assert.True(CiteUnIdentifiant("AideChampsLmnp.LibelleCharge"));
        Assert.True(CiteUnIdentifiant("D46 ; Parcours.Question.Aide"));
        Assert.True(CiteUnIdentifiant("voir nameof(Truc)"));
        Assert.False(CiteUnIdentifiant("CGI art. 39, 1, 2° ; BOI-BIC-AMT-20-10-20120912 § 190 et 240 ; lectures V123 et V127"));
        Assert.False(CiteUnIdentifiant("Le terrain ne s'amortit pas. Brochure pratique IR 2026, p. 173. Code de la sécurité sociale, art. L136-6, I"));
        Assert.False(CiteUnIdentifiant(null));
        // Source admise qui cite une décision (D46), une lecture (V119) et des paragraphes du BOFiP : jamais signalée (retouche du reviewer de J33, étape 0).
        Assert.False(CiteUnIdentifiant("D46 ; lecture V119 ; BOI-BIC-AMT-20-10-20120912 § 210 et 220"));
    }

    [Fact]
    public void Aucune_aide_ni_entree_de_glossaire_ne_cite_un_identifiant_de_code()
    {
        var fautes = new List<string>();
        // Non-vacuité (retouche du reviewer de J33, étape 0) : nombre de textes non vides examinés, par parcours et par glossaire.
        var examines = new Dictionary<string, int>(StringComparer.Ordinal);

        void Verifier(string origine, string id, string? aide, string? source, string? explication = null)
        {
            foreach (var (champ, texte) in new[] { ("Aide", aide), ("Source", source), ("Explication", explication) })
            {
                if (!string.IsNullOrWhiteSpace(texte))
                {
                    examines[origine] = examines.GetValueOrDefault(origine) + 1;
                }

                if (CiteUnIdentifiant(texte))
                {
                    fautes.Add($"{origine} {id} ({champ}) : {texte}");
                }
            }
        }

        foreach (var s in DefinitionsParcoursIr.Sections())
        {
            foreach (var q in s.Questions)
            {
                Verifier("IR", q.Id, q.Aide, q.Source);
            }
        }

        foreach (var s in DefinitionsParcoursTaxeFonciere.Sections())
        {
            foreach (var q in s.Questions)
            {
                Verifier("TF", q.Id, q.Aide, q.Source);
            }
        }

        foreach (var q in TextesParcoursLmnp.Questions.Concat(TextesParcoursLmnp.Groupes))
        {
            Verifier("LMNP", q.Id, q.Aide, q.Source);
        }

        foreach (var (nom, g) in new[] { ("glossaire IR", GlossaireIr.Construire("10 %")), ("glossaire TF", GlossaireTaxeFonciere.Construire()), ("glossaire LMNP", GlossaireLmnp.Construire()) })
        {
            foreach (var e in g.Entrees)
            {
                Verifier(nom, e.Terme, null, e.Source, e.Explication);
            }
        }

        Assert.True(fautes.Count == 0, string.Join(Environment.NewLine, fautes));
        foreach (var origine in new[] { "IR", "TF", "LMNP", "glossaire IR", "glossaire TF", "glossaire LMNP" })
        {
            Assert.True(examines.GetValueOrDefault(origine) > 0, "aucun texte examiné : " + origine);
        }
    }
}
