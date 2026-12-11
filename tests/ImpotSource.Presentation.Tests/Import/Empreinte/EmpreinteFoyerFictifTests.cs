using System.Text.RegularExpressions;
using ImpotSource.OutilPdfFictif;
using ImpotSource.Presentation.Import.Empreinte;
using ImpotSource.Presentation.Import.Pdf;
using ImpotSource.Presentation.Tests.Enregistrement;

namespace ImpotSource.Presentation.Tests.Import.Empreinte;

/// <summary>
/// Anonymisation de bout en bout sur le PDF fictif de l'empreinte (D34) : aucune donnée personnelle fictive, aucun montant, aucun nombre de deux chiffres ou plus hors « 9 » dans la sortie ;
/// codes de case, mots de structure, pages et positions présents. U+00A0 est lu par PdfPig à travers le PDF ; U+202F est couvert au niveau ligne (voir ci-dessous).
/// </summary>
public class EmpreinteFoyerFictifTests
{
    private static string Chemin => Path.Combine(DossierTemporaire.RacineDuDepot(), "tests", "ImpotSource.Presentation.Tests", "Import", "PdfFictifs", GenerateurPdf.NomEmpreinte);

    private static string Empreinte() => GenerateurEmpreinte.Produire(File.ReadAllBytes(Chemin), "0.0.0");

    /// <summary>Corps sans l'en-tête et sans le bloc « Polices » (D55 : alias, types et décomptes y portent des chiffres ; testé dans <c>EmpreintePolicesTests</c>).</summary>
    private static string Corps(string empreinte)
    {
        var sansBloc = empreinte.Contains("=== polices ===", StringComparison.Ordinal) ? empreinte[..empreinte.IndexOf("=== polices ===", StringComparison.Ordinal)] : empreinte;
        return string.Join("\n", sansBloc.Split('\n').Where(l => !l.StartsWith('#')));
    }

    /// <summary>Texte des segments seulement (sans « [y=…] », « [x=…] », « {x=… y=…} » ni titres de page), espaces répétées réduites ; <paramref name="sansEspacesVisibles"/> retire aussi les « {U+XXXX} ».</summary>
    private static string Textes(string empreinte, bool sansEspacesVisibles = false)
    {
        var lignes = string.Join("\n", Corps(empreinte).Split('\n').Where(l => !l.StartsWith("===", StringComparison.Ordinal)));
        // Positions de mise en page : « [y=NNN] », « [x=NNN] » et, depuis le format 3 (D37), « {x=NNN.N y=NNN.N} » (position d'un glyphe isolé).
        // et, depuis le format 5 (D55), « {police=Alias} » (alias « police N » : numéro d'ordre, jamais une valeur lue).
        var texte = Regex.Replace(lignes, @"\[[xy]=-?\d+\]|\{x=-?\d+\.\d y=-?\d+\.\d\}|\{police=[^}]*\}", string.Empty);
        if (sansEspacesVisibles)
        {
            texte = Regex.Replace(texte, @"\{U\+[0-9A-F]{4,6}\}", " ");
        }

        return Regex.Replace(texte, " {2,}", " ");
    }

    [Fact]
    public void Le_pdf_fictif_est_present_et_porte_la_mention()
    {
        Assert.True(File.Exists(Chemin));
        Assert.Contains("FOYER FICTIF", System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(Chemin)), StringComparison.Ordinal);
    }

    [Fact]
    public void Aucune_donnee_personnelle_fictive_n_apparait_dans_la_sortie()
    {
        var empreinte = Corps(Empreinte());

        foreach (var element in GenerateurPdf.DonneesPersonnellesFictives.Concat(GenerateurPdf.MontantsFictifs))
        {
            Assert.False(empreinte.Contains(element, StringComparison.OrdinalIgnoreCase), "présent dans la sortie : " + element);
            Assert.DoesNotContain(element.Replace(GenerateurPdf.EspaceInsecable, ' ').Replace(GenerateurPdf.EspaceFineInsecable, ' '), empreinte, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void Aucun_chiffre_ne_subsiste_hors_des_codes_de_case()
    {
        var textes = Textes(Empreinte(), sansEspacesVisibles: true);

        // On retire les jetons « {N} » et les codes de case admis (« 1AJ », « 8HV »…) : plus aucun chiffre ne doit rester (format 5, D54, D55).
        var sansCodes = Regex.Replace(textes.Replace("{N}", " ", StringComparison.Ordinal), @"(?<![A-Za-z0-9])[0-9][A-Za-z]{2}(?![A-Za-z0-9])", string.Empty);
        Assert.DoesNotMatch("[0-9]", sansCodes);
    }

    [Fact]
    public void La_sortie_respecte_le_contrat_de_la_liste_blanche()
    {
        var violations = ControleSortie.Violations(Textes(Empreinte()));

        Assert.True(violations.Count == 0, string.Join(" ; ", violations));
    }

    [Fact]
    public void Les_codes_de_case_et_les_mots_de_structure_sont_presents()
    {
        var textes = Textes(Empreinte());

        foreach (var attendu in new[] { "1AJ", "1BJ", "1AS", "2DC", "7UF", "8HV", "Déclarant {N}", "Situation", "Personnes", "charge", "naissance", "Numéro fiscal", "Référence de l'avis", "Salaires", "Pensions", "Dividendes" })
        {
            Assert.Contains(attendu, textes, StringComparison.Ordinal);
        }

        Assert.Contains("Date de naissance {N}", textes, StringComparison.Ordinal);
        Assert.Contains("Numéro fiscal", textes, StringComparison.Ordinal);
        Assert.DoesNotMatch(@"Numéro fiscal.*[0-9]", textes);
        Assert.Matches(@"Numéro fiscal.*\{N\}", textes);
    }

    [Fact]
    public void Les_pages_et_les_positions_sont_presentes()
    {
        var empreinte = Empreinte();

        foreach (var page in new[] { "=== page 1 ===", "=== page 2 ===", "=== page 3 ===" })
        {
            Assert.Contains(page, empreinte, StringComparison.Ordinal);
        }

        Assert.Contains("[y=780] [x=040] ", empreinte, StringComparison.Ordinal);
        Assert.Matches(@"\[y=726\] \[x=040\] Déclarant \{N\} \[x=200\] X \[x=350\] X", empreinte);
        Assert.Matches(@"\[y=738\] \[x=040\] 1AS Pensions et retraites - Déclarant \{N\} \[x=300\] \{N\}", empreinte);
    }

    [Fact]
    public void U_00A0_traverse_le_pdf_et_le_nombre_qui_la_contient_devient_un_seul_jeton()
    {
        var textes = Textes(Empreinte());

        Assert.Contains("1AJ Salaires - Déclarant {N} : {N}", textes, StringComparison.Ordinal);
        Assert.DoesNotContain(GenerateurPdf.EspaceInsecable.ToString(), textes, StringComparison.Ordinal);
    }

    [Fact]
    public void U_202F_traverse_le_pdf_et_le_nombre_qui_la_contient_devient_un_seul_jeton()
    {
        var textes = Textes(Empreinte());

        Assert.Contains("1BJ Salaires - Déclarant {N} : {N}", textes, StringComparison.Ordinal);
        Assert.DoesNotContain(GenerateurPdf.EspaceFineInsecable.ToString(), textes, StringComparison.Ordinal);
    }

    [Fact]
    public void L_empreinte_ne_contient_que_du_texte_attendu_sans_metadonnee()
    {
        var empreinte = Empreinte();

        Assert.DoesNotContain("FoyerFictif", empreinte, StringComparison.Ordinal);
        Assert.DoesNotContain("Empreinte fictive", empreinte, StringComparison.Ordinal);
        Assert.DoesNotContain("empreinte-foyer-fictif", empreinte, StringComparison.Ordinal);
    }

    [Fact]
    public void La_sortie_est_deterministe()
    {
        Assert.Equal(Empreinte(), Empreinte());
    }
}
