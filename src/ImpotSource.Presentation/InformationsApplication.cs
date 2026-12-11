using System;
using System.Reflection;

namespace ImpotSource.Presentation;

/// <summary>
/// Identité de l'application (D30) : nom, version lue de l'attribut <c>AssemblyInformationalVersion</c> de cet assembly (source unique : <c>Version</c> de
/// <c>Directory.Build.props</c> ; pas de suffixe de révision, <c>IncludeSourceRevisionInInformationalVersion=false</c>), texte de la licence et composants tiers. Aucune E/S.
/// </summary>
public static class InformationsApplication
{
    public const string Nom = "ImpotSource";

    /// <summary>Version SemVer (« 0.39.0 »), lue par réflexion ; un éventuel suffixe « +révision » est ignoré.</summary>
    public static string Version { get; } = LireVersion();

    private static string LireVersion()
    {
        var attribut = typeof(InformationsApplication).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>();
        var valeur = attribut?.InformationalVersion ?? "0.0.0";
        var plus = valeur.IndexOf('+', StringComparison.Ordinal);
        return plus < 0 ? valeur : valeur[..plus];
    }

    /// <summary>Composants tiers embarqués dans l'exécutable autonome (D30).</summary>
    public const string ComposantsTiers =
        "Composants tiers embarqués dans l'exécutable :\n"
        + "- Runtime .NET (Microsoft.NETCore.App.Runtime) : licence MIT, © .NET Foundation and Contributors ;\n"
        + "- Runtime .NET Windows Desktop, dont WPF (Microsoft.WindowsDesktop.App.Runtime) : licence MIT, © .NET Foundation and Contributors ;\n"
        + "- PdfPig 0.1.16 (lecture du PDF de la déclaration) : licence Apache-2.0, avec une section sous licence BSD (Adobe Systems), © UglyToad et contributeurs.\n"
        + "Les avis et licences complets, avec les versions embarquées, sont dans le fichier THIRD-PARTY-NOTICES.txt distribué avec l'exécutable.";

    /// <summary>Remplace toute fin de ligne (CRLF, CR, LF) par « \n ».</summary>
    public static string NormaliserFinsDeLigne(string texte) => texte.ReplaceLineEndings("\n");

    /// <summary>
    /// Texte de la licence MIT du projet ; identique au fichier <c>LICENSE</c> de la racine (contrôlé par un test).
    /// Les fins de ligne sont normalisées en « \n » : une chaîne brute reprend sinon celles du fichier source (J23a, 0.22.1).
    /// </summary>
    public static readonly string TexteLicenceMit = NormaliserFinsDeLigne(TexteLicenceMitBrut);

    private const string TexteLicenceMitBrut = """
MIT License

Copyright (c) 2026 Broly

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
""";
}
