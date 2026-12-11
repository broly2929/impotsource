using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace ImpotSource.Architecture.Tests.Charte;

/// <summary>
/// Extracteur des littéraux de chaîne d'un source C# (J42 étape 2, C8) : texte DÉCODÉ (échappements usuels et \uXXXX) et numéro de ligne, hors commentaires. Chaînes ordinaires, verbatim, interpolées (chaque trou
/// <c>{ … }</c> est remplacé par une espace ; un littéral imbriqué dans un trou est extrait à part) et brutes. Complémentaire de <see cref="AnalyseurCode"/>, qui fait l'inverse (le code sans les littéraux) ;
/// ce n'est pas un compilateur (pas de directives <c>#if</c>). <c>nameof(x)</c> ne contient aucun littéral : il n'est donc jamais extrait.
/// </summary>
internal sealed class ExtracteurLitteraux
{
    private readonly string _s;
    private readonly List<int> _debutsDeLigne = new() { 0 };
    private readonly List<(string Texte, int Ligne)> _resultat = new();
    private int _i;

    private ExtracteurLitteraux(string source)
    {
        _s = source;
        for (var k = 0; k < source.Length; k++)
        {
            if (source[k] == '\n')
            {
                _debutsDeLigne.Add(k + 1);
            }
        }
    }

    internal static IReadOnlyList<(string Texte, int Ligne)> Extraire(string source)
    {
        var e = new ExtracteurLitteraux(source);
        e.Code(false);
        return e._resultat.OrderBy(r => r.Ligne).ToList();
    }

    private int LigneDe(int index)
    {
        var p = _debutsDeLigne.BinarySearch(index);
        return (p >= 0 ? p : ~p - 1) + 1;
    }

    private char Suivant(int i) => i + 1 < _s.Length ? _s[i + 1] : '\0';

    private void Code(bool trou)
    {
        var profondeur = 0;
        while (_i < _s.Length)
        {
            var c = _s[_i];
            if (c == '/' && Suivant(_i) == '/')
            {
                while (_i < _s.Length && _s[_i] != '\n')
                {
                    _i++;
                }
            }
            else if (c == '/' && Suivant(_i) == '*')
            {
                _i += 2;
                while (_i < _s.Length && !(_s[_i] == '*' && Suivant(_i) == '/'))
                {
                    _i++;
                }

                _i += 2;
            }
            else if (c == '"' || ((c == '$' || c == '@') && EstDebutDeChaine(_i)))
            {
                Chaine();
            }
            else if (c == '\'')
            {
                _i++;
                while (_i < _s.Length && _s[_i] != '\'' && _s[_i] != '\n')
                {
                    _i += _s[_i] == '\\' ? 2 : 1;
                }

                _i++;
            }
            else
            {
                if (trou && c == '{')
                {
                    profondeur++;
                }
                else if (trou && c == '}')
                {
                    if (profondeur == 0)
                    {
                        _i++;
                        return;
                    }

                    profondeur--;
                }

                _i++;
            }
        }
    }

    private bool EstDebutDeChaine(int i)
    {
        var j = i;
        while (j < _s.Length && (_s[j] == '$' || _s[j] == '@'))
        {
            j++;
        }

        return j < _s.Length && _s[j] == '"' && j - i <= 3;
    }

    private void Chaine()
    {
        var debut = _i;
        var dollars = 0;
        var verbatim = false;
        while (_s[_i] != '"')
        {
            if (_s[_i] == '$')
            {
                dollars++;
            }
            else
            {
                verbatim = true;
            }

            _i++;
        }

        var guillemets = 0;
        while (_i + guillemets < _s.Length && _s[_i + guillemets] == '"')
        {
            guillemets++;
        }

        var sb = new StringBuilder();
        if (guillemets >= 3)
        {
            Brute(guillemets, dollars, sb);
        }
        else
        {
            _i++;
            Ordinaire(verbatim, dollars > 0, sb);
        }

        _resultat.Add((sb.ToString(), LigneDe(debut)));
    }

    private void Brute(int guillemets, int dollars, StringBuilder sb)
    {
        _i += guillemets;
        while (_i < _s.Length)
        {
            var n = 0;
            if (_s[_i] == '"')
            {
                while (_i + n < _s.Length && _s[_i + n] == '"')
                {
                    n++;
                }

                if (n >= guillemets)
                {
                    _i += n;
                    return;
                }

                sb.Append('"', n);
                _i += n;
            }
            else if (dollars > 0 && _s[_i] == '{')
            {
                while (_i + n < _s.Length && _s[_i + n] == '{')
                {
                    n++;
                }

                if (n >= dollars)
                {
                    _i += dollars;
                    sb.Append(' ');
                    Code(true);
                    for (var k = 1; k < dollars && _i < _s.Length && _s[_i] == '}'; k++)
                    {
                        _i++;
                    }
                }
                else
                {
                    sb.Append('{', n);
                    _i += n;
                }
            }
            else
            {
                sb.Append(_s[_i]);
                _i++;
            }
        }
    }

    private void Ordinaire(bool verbatim, bool interpolee, StringBuilder sb)
    {
        while (_i < _s.Length)
        {
            var c = _s[_i];
            if (c == '"')
            {
                if (verbatim && Suivant(_i) == '"')
                {
                    sb.Append('"');
                    _i += 2;
                    continue;
                }

                _i++;
                return;
            }

            if (c == '\\' && !verbatim)
            {
                Echappement(sb);
            }
            else if (interpolee && c == '{')
            {
                if (Suivant(_i) == '{')
                {
                    sb.Append('{');
                    _i += 2;
                    continue;
                }

                _i++;
                sb.Append(' ');
                Code(true);
            }
            else if (interpolee && c == '}' && Suivant(_i) == '}')
            {
                sb.Append('}');
                _i += 2;
            }
            else
            {
                sb.Append(c);
                _i++;
            }
        }
    }

    private void Echappement(StringBuilder sb)
    {
        var n = Suivant(_i);
        _i += 2;
        switch (n)
        {
            case 'n': sb.Append('\n'); break;
            case 'r': sb.Append('\r'); break;
            case 't': sb.Append('\t'); break;
            case '0': sb.Append('\0'); break;
            case 'u' when _i + 4 <= _s.Length && int.TryParse(_s.AsSpan(_i, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var u):
                sb.Append((char)u);
                _i += 4;
                break;
            default: sb.Append(n); break;
        }
    }
}

/// <summary>
/// Détecteur du vocabulaire proscrit (C8, docs/cadrage-ergonomie.md § 1.3 et § 3.1) : fonction pure sur un texte affiché. Termes : « bien(s) » au sens du logement, « module IR », « Revue de l'import », sigles
/// seuls PAS, VNC, LMNP, RFR, IR, TF (sensibles à la casse, sans tiret ni lettre accolés) sauf entre parenthèses juste après leur forme développée.
/// </summary>
internal static class VocabulaireC8
{
    /// <summary>Forme développée qui autorise « (SIGLE) » juste après elle.</summary>
    internal static readonly IReadOnlyDictionary<string, string> FormesDeveloppees = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["PAS"] = "prélèvement à la source",
        ["VNC"] = "valeur nette comptable",
        ["LMNP"] = "loueur en meublé non professionnel",
        ["RFR"] = "revenu fiscal de référence",
        ["IR"] = "impôt sur le revenu",
        ["TF"] = "taxe foncière",
    };

    private static readonly Regex Bien = new(
        @"(?<![\w-])(?<!(?i:\bou|\beh)\s)[Bb]iens?(?![\w-])(?!\s+(?:que\b|qu['’]|sûr\b|entendu\b))", RegexOptions.CultureInvariant);

    private static readonly Regex OngletBiens = new(@"\bonglet\s+Biens\b", RegexOptions.CultureInvariant);

    private static readonly Regex ModuleIr = new(@"\bmodule IR\b", RegexOptions.CultureInvariant);
    private static readonly Regex RevueImport = new(@"\b[Rr]evue de l['’]import\b", RegexOptions.CultureInvariant);
    private static readonly Regex Sigle = new(@"(?<![\w-])(PAS|VNC|LMNP|RFR|IR|TF)(?![\w-])", RegexOptions.CultureInvariant);
    /// <summary>Jeton de gabarit « {Bien} » : un nom de champ à remplacer, pas un texte affiché.</summary>
    private static readonly Regex Jeton = new(@"\{\w+\}", RegexOptions.CultureInvariant);

    private static readonly Regex CiteLaLiasse = new(@"liasse|2033|bilan", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    /// <summary>Un terme proscrit par occurrence, nommé par son libellé (« bien », « module IR », « Revue de l'import », ou le sigle).</summary>
    /// <param name="texte">Texte affiché.</param>
    /// <param name="biensAdmis">Vrai pour un texte du module Taxe foncière : « bien » y a un sens juridique (bien commun, bien propre).</param>
    internal static IReadOnlyList<string> Termes(string texte, bool biensAdmis)
    {
        texte = Jeton.Replace(texte, " ");
        var termes = new List<string>();
        if (!biensAdmis && !CiteLaLiasse.IsMatch(texte))
        {
            termes.AddRange(Bien.Matches(texte).Select(_ => "bien"));
        }
        else if (!biensAdmis)
        {
            // Le texte cite la liasse (« bien » y est toléré) : le nom de l'ancien onglet reste proscrit, l'onglet s'appelle « Logements ».
            termes.AddRange(OngletBiens.Matches(texte).Select(_ => "onglet Biens"));
        }

        termes.AddRange(ModuleIr.Matches(texte).Select(_ => "module IR"));
        termes.AddRange(RevueImport.Matches(texte).Select(_ => "Revue de l'import"));
        foreach (Match m in Sigle.Matches(texte))
        {
            var sigle = m.Groups[1].Value;
            // « module IR » est déjà compté comme terme ; « brochure IR 2026 » cite le titre de la brochure officielle (référence, pas un libellé).
            if (sigle == "IR" && (texte[..m.Index].EndsWith("module ", StringComparison.Ordinal) || texte[..m.Index].EndsWith("brochure ", StringComparison.OrdinalIgnoreCase) || texte[..m.Index].EndsWith("brochure pratique ", StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            if (!EstDeveloppeJusteAvant(texte, m, sigle))
            {
                termes.Add(sigle);
            }
        }

        return termes;
    }

    private static bool EstDeveloppeJusteAvant(string texte, Match m, string sigle)
    {
        if (m.Index + m.Length >= texte.Length || texte[m.Index + m.Length] != ')')
        {
            return false;
        }

        var avant = texte[..m.Index].TrimEnd();
        if (!avant.EndsWith('('))
        {
            return false;
        }

        avant = avant[..^1].TrimEnd().Replace('’', '\'');
        return avant.EndsWith(FormesDeveloppees[sigle], StringComparison.OrdinalIgnoreCase);
    }
}

/// <summary>
/// C8 — vocabulaire de référence (docs/cadrage-ergonomie.md § 3.1, § 1.3, arbitrage 8) : aucun terme proscrit dans les textes affichés. Champ : attributs XAML Text, Content, Header, Title, ToolTip,
/// AutomationProperties.Name et HelpText dont la valeur ne commence pas par « { » ; littéraux C# de src/ImpotSource.Presentation contenant au moins une espace, hors commentaires, hors fichiers Glossaire*.cs
/// et dossiers Import/Lecture, Import/Pdf, Import/Empreinte (vocabulaire de reconnaissance des PDF, non affiché comme libellé). « bien » reste admis dans les textes du module Taxe foncière (fichiers dont le nom
/// contient TaxeFonciere : sens juridique) et dans tout texte qui cite la liasse, le bilan ou 2033. Une exception = un couple (fichier, terme) dont le repère donne le nombre d'occurrences.
/// </summary>
public class CharteC8Tests
{
    private static readonly string[] AttributsAffiches =
    {
        "Text", "Content", "Header", "Title", "ToolTip", "AutomationProperties.Name", "AutomationProperties.HelpText",
    };

    private static readonly string[] DossiersExclus = { "Import/Lecture/", "Import/Pdf/", "Import/Empreinte/", "bin/", "obj/" };

    private static bool BiensAdmis(string nomDeFichier) => nomDeFichier.Contains("TaxeFonciere", StringComparison.Ordinal);

    /// <summary>Textes affichés des XAML : (fichier, ligne, texte).</summary>
    private static IEnumerable<(string Fichier, int Ligne, string Texte)> TextesXaml() =>
        CharteXaml.Elements().SelectMany(x => x.E.Attributes()
            .Where(a => AttributsAffiches.Contains(a.Name.LocalName, StringComparer.Ordinal) && !a.Value.StartsWith('{'))
            .Select(a => (x.Fichier, x.E.Ligne(), a.Value)));

    private static readonly Regex MotCapitalise = new(@"^\p{Lu}[\p{L}'’-]+$", RegexOptions.CultureInvariant);
    private static readonly Regex JetonDeGabarit = new(@"\{(\w+)\}", RegexOptions.CultureInvariant);

    /// <summary>
    /// Sélection des littéraux C# contrôlés (J48) : au moins une espace, OU un seul mot commençant par une majuscule (« Biens », « PAS » : en-têtes et libellés d'un mot), sauf si ce mot est la clé d'un jeton
    /// de gabarit « {Mot} » cité par un littéral de Presentation (nom de champ, pas un texte affiché). Les clés en minuscules (« biens », « lmnp.bien.x ») ne sont pas retenues.
    /// </summary>
    internal static bool LitteralControle(string texte, IReadOnlySet<string> jetonsDeGabarit) =>
        texte.Contains(' ', StringComparison.Ordinal) || (MotCapitalise.IsMatch(texte) && !jetonsDeGabarit.Contains(texte));

    /// <summary>Littéraux C# de Presentation : (fichier, ligne, texte) retenus par <see cref="LitteralControle"/>.</summary>
    private static IEnumerable<(string Fichier, int Ligne, string Texte)> TextesPresentation()
    {
        var tous = new List<(string Fichier, int Ligne, string Texte)>();
        var racine = Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.Presentation");
        foreach (var chemin in Directory.EnumerateFiles(racine, "*.cs", SearchOption.AllDirectories).OrderBy(c => c, StringComparer.Ordinal))
        {
            var relatif = Path.GetRelativePath(racine, chemin).Replace('\\', '/');
            var nom = Path.GetFileName(chemin);
            if (nom.StartsWith("Glossaire", StringComparison.Ordinal) || DossiersExclus.Any(d => relatif.StartsWith(d, StringComparison.Ordinal) || relatif.Contains("/" + d, StringComparison.Ordinal)))
            {
                continue;
            }

            foreach (var (texte, ligne) in ExtracteurLitteraux.Extraire(File.ReadAllText(chemin)))
            {
                tous.Add((nom, ligne, texte));
            }
        }

        var jetons = tous.SelectMany(t => JetonDeGabarit.Matches(t.Texte).Select(m => m.Groups[1].Value)).ToHashSet(StringComparer.Ordinal);
        foreach (var t in tous.Where(t => LitteralControle(t.Texte, jetons)))
        {
            yield return t;
        }
    }

    [Fact]
    public void C8_aucun_terme_proscrit_dans_les_textes_affiches_hors_exceptions()
    {
        var controles = 0;
        var occurrences = new List<(string Fichier, string Terme, int Ligne, string Texte)>();
        foreach (var (fichier, ligne, texte) in TextesXaml().Concat(TextesPresentation()))
        {
            controles++;
            foreach (var terme in VocabulaireC8.Termes(texte, BiensAdmis(fichier)))
            {
                occurrences.Add((fichier, terme, ligne, texte.Length > 80 ? texte[..80] : texte));
            }
        }

        // Un écart par (fichier, terme) : le repère est le nombre d'occurrences dans le fichier (liste d'exceptions lisible).
        var ecarts = occurrences
            .GroupBy(o => (o.Fichier, o.Terme))
            .OrderBy(g => g.Key.Fichier, StringComparer.Ordinal).ThenBy(g => g.Key.Terme, StringComparer.Ordinal)
            .Select(g => new Ecart(g.Key.Fichier, g.Key.Terme, "×" + g.Count().ToString(CultureInfo.InvariantCulture), g.Min(o => o.Ligne),
                "lignes " + string.Join(", ", g.Select(o => o.Ligne.ToString(CultureInfo.InvariantCulture)).Distinct().Take(8)) + " ; ex. « " + g.First().Texte.Replace('\n', ' ') + " »"))
            .ToList();
        Assert.True(controles > 1000, "C8 : textes contrôlés " + controles.ToString(CultureInfo.InvariantCulture) + " (plus de 1000 attendus : XAML et Presentation).");
        CharteXaml.Verifier("C8", ecarts, controles);
    }

    [Theory]
    [InlineData("Biens", true)]
    [InlineData("PAS", true)]
    [InlineData("Logements", true)]
    [InlineData("Un bien loué", true)]
    [InlineData("biens", false)]
    [InlineData("lmnp.bien.cumulComptable", false)]
    [InlineData("Level2", false)]
    [InlineData("Bien", false)]
    public void Selection_des_litteraux_controles(string texte, bool retenu)
    {
        var jetons = new HashSet<string>(StringComparer.Ordinal) { "Bien" };
        Assert.Equal(retenu, LitteralControle(texte, jetons));
    }

    [Fact]
    public void Les_en_tetes_des_onglets_du_module_Location_meublee_n_ont_aucun_terme_proscrit()
    {
        var enTetes = ImpotSource.Presentation.Modules.Lmnp.OngletsLmnp.EnTetesDansLOrdre();
        Assert.NotEmpty(enTetes);
        foreach (var e in enTetes)
        {
            Assert.True(VocabulaireC8.Termes(e, false).Count == 0, "En-tête d'onglet à terme proscrit : " + e);
        }
    }

    [Theory]
    [InlineData("Le bien loué", "bien")]
    [InlineData("Biens et titulaires", "bien")]
    [InlineData("Votre bien et ses achats", "bien")]
    [InlineData("Revue de l'import", "Revue de l'import")]
    [InlineData("Revue de l’import", "Revue de l'import")]
    [InlineData("Retour au module IR", "module IR")]
    [InlineData("Onglet PAS", "PAS")]
    [InlineData("Valeur VNC du jour", "VNC")]
    [InlineData("Régime LMNP", "LMNP")]
    [InlineData("Votre RFR", "RFR")]
    [InlineData("Votre IR", "IR")]
    [InlineData("Votre TF", "TF")]
    [InlineData("La liasse ne donne pas la date. Saisissez-la dans l'onglet Biens, sur cette construction", "onglet Biens")]
    public void Termes_proscrits_detectes(string texte, string attendu)
    {
        Assert.Equal(new[] { attendu }, VocabulaireC8.Termes(texte, false));
    }

    [Theory]
    [InlineData("Il est bien que vous soyez là", false)]
    [InlineData("Il le sait bien qu'il part", false)]
    [InlineData("Oui ou bien non", false)]
    [InlineData("Bien sûr", false)]
    [InlineData("Bien entendu", false)]
    [InlineData("Eh bien voilà", false)]
    [InlineData("Un bien propre ou un bien commun", true)]
    [InlineData("Le bien porté à l'actif de la liasse", false)]
    [InlineData("Les biens du bilan", false)]
    [InlineData("Ligne 2033-B pour le bien", false)]
    [InlineData("Ne le faites pas", false)]
    [InlineData("Un pas de côté", false)]
    [InlineData("prélèvement à la source (PAS)", false)]
    [InlineData("Prélèvement à la source (PAS) du foyer", false)]
    [InlineData("valeur nette comptable (VNC)", false)]
    [InlineData("loueur en meublé non professionnel (LMNP)", false)]
    [InlineData("revenu fiscal de référence (RFR)", false)]
    [InlineData("impôt sur le revenu (IR)", false)]
    [InlineData("taxe foncière (TF)", false)]
    [InlineData("micro-BIC et BOI-IR-LIQ-10", false)]
    [InlineData("Ir et Pas et Tf en minuscules", false)]
    [InlineData("Vue détaillée du résultat", false)]
    [InlineData("Contrôle du cumul pour « {Bien} » : {Nom}", false)]
    [InlineData("brochure IR 2026, p. 173", false)]
    [InlineData("la brochure pratique IR 2026", false)]
    public void Termes_admis_non_detectes(string texte, bool biensAdmis)
    {
        Assert.Empty(VocabulaireC8.Termes(texte, biensAdmis));
    }

    [Theory]
    [InlineData("revenu (PAS)")]
    [InlineData("le (PAS) seul")]
    [InlineData("valeur nette comptable PAS")]
    [InlineData("impôt sur le revenu (PAS)")]
    public void Sigle_entre_parentheses_sans_sa_forme_developpee_est_detecte(string texte)
    {
        Assert.NotEmpty(VocabulaireC8.Termes(texte, false));
    }

    [Fact]
    public void L_extracteur_lit_les_litteraux_ordinaires_verbatim_interpoles_et_bruts_hors_commentaires()
    {
        var source = "// \"commentaire un\"\n"
            + "var a = \"un bien\\u00e9 ici\"; /* \"bloc deux\" */\n"
            + "var b = @\"deux \"\"biens\"\" ici\";\n"
            + "var c = $\"trois {x + \"quatre mots\"} fin {{lit}} \";\n"
            + "var d = \"\"\"\n  cinq mots\n  \"\"\";\n"
            + "var e = '\"'; var f = nameof(Autre);\n";
        var l = ExtracteurLitteraux.Extraire(source);
        Assert.Contains(l, x => x.Texte == "un biené ici" && x.Ligne == 2);
        Assert.Contains(l, x => x.Texte == "deux \"biens\" ici" && x.Ligne == 3);
        Assert.Contains(l, x => x.Texte == "quatre mots" && x.Ligne == 4);
        Assert.Contains(l, x => x.Texte == "trois   fin {lit} " && x.Ligne == 4);
        Assert.Contains(l, x => x.Texte.Contains("cinq mots", StringComparison.Ordinal) && x.Ligne == 5);
        Assert.DoesNotContain(l, x => x.Texte.Contains("commentaire", StringComparison.Ordinal) || x.Texte.Contains("bloc", StringComparison.Ordinal) || x.Texte.Contains("Autre", StringComparison.Ordinal));
        Assert.Equal(5, l.Count);
    }
}
