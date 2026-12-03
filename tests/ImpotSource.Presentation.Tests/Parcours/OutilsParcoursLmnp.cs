using System.Globalization;
using System.Text.Json;
using ImpotSource.Core;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Modules.Lmnp.Parcours;
using ImpotSource.Presentation.Parcours;
using ImpotSource.Presentation.Tests.Modules;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>Aides de test du parcours « Location meublée » (J32, passe A) : parcours neuf, état à plat du module, réponses lues dans le JSON d'un golden (sans passer par le parcours), rejeu expert, rejeu par questions.</summary>
internal static class OutilsParcoursLmnp
{
    /// <summary>Questions qui portent sur le logement affiché (sélecteur).</summary>
    internal static readonly HashSet<string> ParLogement = new(StringComparer.Ordinal)
    {
        "B1", "B2", "B3", "B4", "B5", "C1", "C2", "C3", "C4", "C5", "C6", "I1", "I2", "I3", "I4", "I5", "I6", "I20", "I21", "I22", "I23", "I24", "I25", "I7", "I8", "I9", "I10", "I11", "I12", "I13", "I13a", "I13b", "I13c", "P1", "P1a", "P2",
    };

    internal static (ModuleLmnp Module, MainViewModel Vm, ParcoursLmnp Parcours) Nouveau(bool couple = false)
    {
        var vm = new MainViewModel(Outils.Parametres);
        if (couple)
        {
            vm.Formulaire["Situation"].Texte = "M";
        }

        var module = OutilsLmnp.Nouveau();
        var parcours = new ParcoursLmnp(module, vm.Formulaire);
        parcours.Confirmation = _ => true;
        parcours.ConfirmationSuppression = _ => true;
        return (module, vm, parcours);
    }

    internal static string Q(this ParcoursLmnp p, string id, string valeur)
    {
        p[id].Reponse = valeur;
        return p[id].Reponse;
    }

    /// <summary>Ajoute un logement et le nomme ; le logement ajouté est le logement affiché.</summary>
    internal static BienSaisie Logement(ParcoursLmnp p, string nom)
    {
        var bien = p.AjouterLogement()!;
        p["B1"].Reponse = nom;
        return bien;
    }

    internal static string Texte(JsonElement e) => e.ValueKind == JsonValueKind.Number ? e.GetRawText().Replace('.', ',') : e.GetString()!;

    /// <summary>Date « AAAA-MM-JJ » du JSON → « JJ/MM/AAAA » comme l'utilisateur la saisit.</summary>
    internal static string Date(JsonElement e) => e.ValueKind == JsonValueKind.Null ? string.Empty : DateOnly.ParseExact(e.GetString()!, "yyyy-MM-dd", CultureInfo.InvariantCulture).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    internal static string Montant(JsonElement e) => e.ValueKind == JsonValueKind.Null || (e.ValueKind == JsonValueKind.Number && e.GetDecimal() == 0m) ? string.Empty : Texte(e);

    /// <summary>État à plat du module et des cases de location meublée de l'IR : une ligne par donnée, charges et immobilisations triées (l'ordre n'est pas significatif), libellés d'immobilisation écartés si demandé.</summary>
    internal static List<string> Etat(ModuleLmnp m, FormulaireSaisie ir, bool avecLibellesImmobilisations)
    {
        var l = new List<string> { "option=" + m.OptionFrais, "supersimplifiee=" + m.ComptabiliteSuperSimplifiee };
        foreach (var t in m.Titulaires)
        {
            l.Add($"tit {t.Titulaire} cotisations={t.RecettesSoumisesCotisations}");
            l.AddRange(t.ChargesNonAfferentes.Select(c => $"tit {t.Titulaire} charge {c.Libelle.Texte}|{c.Nature}|{c.Montant.Texte}").OrderBy(x => x, StringComparer.Ordinal));
        }

        foreach (var b in m.Biens.Select((b, i) => (b, i)))
        {
            var p = $"bien {b.i + 1}";
            l.Add($"{p} {b.b.Libelle.Texte}|{b.b.Titulaire}|loyers={b.b.Loyers.Texte}|acq={b.b.DateAcquisition.Texte}|frais={b.b.FraisAcquisition.Texte}|debut={b.b.DebutLocation.Texte}|fin={b.b.FinLocation.Texte}|cession={b.b.DateCession.Texte}|vl={b.b.ValeurLocative.Texte}|cumul={b.b.CumulComptable.Texte}|nonloue={b.b.NonLoueSurExercice}");
            l.AddRange(b.b.Charges.Select(c => $"{p} charge {c.Libelle.Texte}|{c.Nature}|{c.Montant.Texte}").OrderBy(x => x, StringComparer.Ordinal));
            l.AddRange(b.b.Immobilisations.Select(i => $"{p} immo {(avecLibellesImmobilisations ? i.Libelle.Texte : string.Empty)}|{i.Nature}|{i.Valeur.Texte}|{i.DureeAnnees.Texte}|{i.MiseEnService.Texte}|{i.Sortie.Texte}").OrderBy(x => x, StringComparer.Ordinal));
            l.AddRange(b.b.Differes.Select(d => $"{p} differe {d.AnneeOrigine.Texte}|{d.Montant.Texte}"));
        }

        l.AddRange(m.Deficits.Select(d => $"deficit {d.Code}={d.Montant.Texte}"));
        foreach (var code in new[] { "N", "O", "P" }.SelectMany(x => new[] { "5" + x + "I", "5" + x + "G", "5" + x + "H", "5" + x + "J", "5" + x + "K", "5" + x + "L", "5" + x + "A", "5" + x + "M", "5" + x + "Y" })
            .Concat(["5WE", "5XE", "5YE", "5GA", "5GB", "5GC", "5GD", "5GE", "5GF", "5GG", "5GH", "5GI", "5GJ"]))
        {
            l.Add($"ir {code}={ir[code].Texte}");
        }

        return l;
    }

    /// <summary>Résultats affichés du module (hors trace) : égalité par valeur.</summary>
    internal static object[] Resultats(ModuleLmnp m) => [m.EtatCalcul, m.MessageEtat, m.ResultatsBiens, m.ResultatsTitulaires, m.Immobilisations2033C, m.Reprise!, m.ControleCumulComptable, m.AlertesCotisations];

    // --- Réponses d'un golden du module (modèle « Biens / Exercices / Titulaires »), lues dans le JSON ---------------------------------------------------

    internal sealed record Charge(string Libelle, string Nature, string Montant);

    /// <summary>Applique le golden par l'API du module (rejeu expert).</summary>
    internal static ModuleLmnp RejouerExpert(JsonElement g)
    {
        var m = OutilsLmnp.Nouveau();
        using (m.GrouperModifications())
        {
            m.OptionFrais = Enum.Parse<OptionFraisAcquisition>(g.GetProperty("OptionFraisAcquisition").GetString()!);
            foreach (var b in g.GetProperty("Biens").EnumerateArray())
            {
                var bien = m.AjouterBien();
                bien.Libelle.Texte = b.GetProperty("Libelle").GetString()!;
                bien.Titulaire = Enum.Parse<TitulaireLmnp>(b.GetProperty("Titulaire").GetString()!);
                bien.FraisAcquisition.Texte = Montant(b.GetProperty("FraisAcquisition"));
                bien.DateAcquisition.Texte = b.TryGetProperty("DateAcquisition", out var acq) ? Date(acq) : string.Empty;
                foreach (var i in b.GetProperty("Immobilisations").EnumerateArray())
                {
                    var imm = bien.AjouterImmobilisation();
                    imm.Libelle.Texte = i.GetProperty("Libelle").GetString()!;
                    imm.Nature = Enum.Parse<NatureImmobilisation>(i.GetProperty("Nature").GetString()!);
                    imm.Valeur.Texte = Montant(i.GetProperty("ValeurOrigine"));
                    imm.DureeAnnees.Texte = i.GetProperty("DureeAnnees").ValueKind == JsonValueKind.Null ? string.Empty : Texte(i.GetProperty("DureeAnnees"));
                    imm.MiseEnService.Texte = Date(i.GetProperty("MiseEnService"));
                }

                if (g.TryGetProperty("Exercices", out var exercices))
                {
                    foreach (var e in exercices.EnumerateArray().Where(e => e.GetProperty("Bien").GetString() == b.GetProperty("Identifiant").GetString()))
                    {
                        bien.Loyers.Texte = Montant(e.GetProperty("Loyers"));
                        foreach (var c in e.GetProperty("Charges").EnumerateArray())
                        {
                            var charge = bien.AjouterCharge();
                            charge.Libelle.Texte = c.GetProperty("Libelle").GetString()!;
                            charge.Nature = Enum.Parse<NatureChargeLmnp>(c.GetProperty("Nature").GetString()!);
                            charge.Montant.Texte = Montant(c.GetProperty("Montant"));
                        }

                        foreach (var d in e.GetProperty("DifferesAnterieurs").EnumerateArray())
                        {
                            var differe = bien.AjouterDiffere();
                            differe.AnneeOrigine.Texte = Texte(d.GetProperty("Annee"));
                            differe.Montant.Texte = Montant(d.GetProperty("Montant"));
                        }

                        bien.DebutLocation.Texte = e.TryGetProperty("DebutLocation", out var debut) ? Date(debut) : string.Empty;
                        bien.FinLocation.Texte = e.TryGetProperty("FinLocation", out var fin) ? Date(fin) : string.Empty;
                        bien.DateCession.Texte = e.TryGetProperty("Cession", out var cession) ? Date(cession) : string.Empty;
                    }
                }
            }

            if (g.TryGetProperty("Titulaires", out var titulaires))
            {
                foreach (var t in titulaires.EnumerateArray())
                {
                    var saisie = m.Titulaires.Single(x => x.Titulaire == Enum.Parse<TitulaireLmnp>(t.GetProperty("Titulaire").GetString()!));
                    saisie.RecettesSoumisesCotisations = t.GetProperty("RecettesCotisationsSociales").GetBoolean();
                    foreach (var c in t.GetProperty("ChargesNonAfferentes").EnumerateArray())
                    {
                        var charge = saisie.AjouterCharge();
                        charge.Libelle.Texte = c.GetProperty("Libelle").GetString()!;
                        charge.Nature = Enum.Parse<NatureChargeLmnp>(c.GetProperty("Nature").GetString()!);
                        charge.Montant.Texte = Montant(c.GetProperty("Montant"));
                    }
                }
            }
        }

        return m;
    }

    private static readonly (string Id, string Libelle, string Nature)[] ChargesNommees =
    [
        ("C1", "Intérêts d'emprunt", "ChargesFinancieres"), ("C2", "Taxe foncière", "ImpotsTaxes"), ("C3", "Charges de copropriété", "AutresChargesExternes"),
        ("C4", "Assurance propriétaire non occupant", "AutresChargesExternes"), ("C5", "Entretien et réparations", "AutresChargesExternes"),
    ];

    /// <summary>Vrai si le golden s'exprime par les questions du parcours (sinon : motif).</summary>
    internal static string? Inexprimable(JsonElement g)
    {
        if (g.GetProperty("Exercice").GetInt32() != 2025)
        {
            return "exercice autre que 2025 (non saisissable)";
        }

        foreach (var b in g.GetProperty("Biens").EnumerateArray())
        {
            var immo = b.GetProperty("Immobilisations").EnumerateArray().ToList();
            if (immo.Any(i => i.GetProperty("Sortie").ValueKind != JsonValueKind.Null))
            {
                return "date de sortie d'une immobilisation (vue experte)";
            }

            foreach (var nature in new[] { "Terrain", "Construction", "Mobilier" })
            {
                if (immo.Count(i => i.GetProperty("Nature").GetString() == nature) > 1)
                {
                    return "plusieurs immobilisations de nature " + nature;
                }
            }

            if (immo.Count(i => i.GetProperty("Nature").GetString() == "AgencementsTravaux") > 2)
            {
                return "plus de deux immobilisations d'agencements";
            }

            var dates = immo.Where(i => i.GetProperty("Nature").GetString() != "Mobilier").Select(i => i.GetProperty("MiseEnService").GetString()).Distinct().ToList();
            var agencements = immo.Where(i => i.GetProperty("Nature").GetString() == "AgencementsTravaux").ToList();
            if (agencements.Count == 2)
            {
                dates = immo.Where(i => i.GetProperty("Nature").GetString() is "Terrain" or "Construction" || i.Equals(agencements[0])).Select(i => i.GetProperty("MiseEnService").GetString()).Distinct().ToList();
            }

            if (dates.Count > 1)
            {
                return "dates de mise en service différentes (terrain, construction, agencements)";
            }
        }

        if (g.TryGetProperty("Exercices", out var exercices))
        {
            foreach (var e in exercices.EnumerateArray())
            {
                if (e.TryGetProperty("NonLoue", out var n) && n.GetBoolean())
                {
                    return "bien non loué de l'année (vue experte)";
                }

                if (e.TryGetProperty("ValeurLocativeOccupationPrivee", out var v) && v.GetDecimal() != 0m)
                {
                    return "valeur locative de l'occupation privée (vue experte)";
                }
            }
        }

        return null;
    }

    /// <summary>Réponses du golden aux questions du parcours : (id de question, réponse) pour le foyer, puis pour chaque logement ; la branche « bilan » vaut pour tous les logements (G4).</summary>
    internal static (List<KeyValuePair<string, string>> Foyer, List<List<KeyValuePair<string, string>>> Logements, List<List<Charge>> AutresCharges) Reponses(JsonElement g, bool bilan)
    {
        var foyer = new List<KeyValuePair<string, string>>();
        var logements = new List<List<KeyValuePair<string, string>>>();
        var autres = new List<List<Charge>>();
        var colonnes = new[] { "Declarant1", "Declarant2", "PersonnesACharge" };
        foreach (var (titulaire, x) in colonnes.Zip(new[] { "N", "O", "P" }))
        {
            if (g.GetProperty("Biens").EnumerateArray().Any(b => b.GetProperty("Titulaire").GetString() == titulaire))
            {
                foyer.Add(new("A1" + x, "reel"));
            }
        }

        foyer.Add(new("A4", g.GetProperty("OptionFraisAcquisition").GetString()!));
        foreach (var (titulaire, x) in colonnes.Zip(new[] { "N", "O", "P" }))
        {
            if (!g.TryGetProperty("Titulaires", out var tits))
            {
                continue;
            }

            foreach (var t in tits.EnumerateArray().Where(t => t.GetProperty("Titulaire").GetString() == titulaire))
            {
                if (t.GetProperty("RecettesCotisationsSociales").GetBoolean())
                {
                    foyer.Add(new("A3" + x, "oui"));
                }

                var charges = t.GetProperty("ChargesNonAfferentes").EnumerateArray().ToList();
                if (charges.Count > 0)
                {
                    foyer.Add(new("A5" + x, "oui"));
                    var comptabilite = charges.FirstOrDefault(c => c.GetProperty("Libelle").GetString() == "Comptabilité" && c.GetProperty("Nature").GetString() == "AutresChargesExternes");
                    if (comptabilite.ValueKind != JsonValueKind.Undefined)
                    {
                        foyer.Add(new("A5" + x + "a", Montant(comptabilite.GetProperty("Montant"))));
                    }
                }
            }
        }

        foreach (var b in g.GetProperty("Biens").EnumerateArray())
        {
            var r = new List<KeyValuePair<string, string>>();
            var a = new List<Charge>();
            var immo = b.GetProperty("Immobilisations").EnumerateArray().ToList();
            JsonElement? Premiere(string nature, int rang = 0) => immo.Where(i => i.GetProperty("Nature").GetString() == nature).Skip(rang).Select(i => (JsonElement?)i).FirstOrDefault();
            r.Add(new("B1", b.GetProperty("Libelle").GetString()!));
            r.Add(new("B3", b.GetProperty("Titulaire").GetString()!));
            JsonElement? exercice = g.TryGetProperty("Exercices", out var ex) ? ex.EnumerateArray().Select(e => (JsonElement?)e).FirstOrDefault(e => e!.Value.GetProperty("Bien").GetString() == b.GetProperty("Identifiant").GetString()) : null;
            if (exercice is { } e0)
            {
                r.Add(new("B2", Montant(e0.GetProperty("Loyers"))));
                r.Add(new("B4", e0.TryGetProperty("DebutLocation", out var d) ? Date(d) : string.Empty));
                r.Add(new("B5", e0.TryGetProperty("FinLocation", out var f) ? Date(f) : string.Empty));
                var restantes = new List<JsonElement>();
                var prises = new HashSet<string>(StringComparer.Ordinal);
                foreach (var c in e0.GetProperty("Charges").EnumerateArray())
                {
                    var nommee = ChargesNommees.FirstOrDefault(n => n.Libelle == c.GetProperty("Libelle").GetString() && n.Nature == c.GetProperty("Nature").GetString() && !prises.Contains(n.Id));
                    if (nommee.Id is not null)
                    {
                        prises.Add(nommee.Id);
                        r.Add(new(nommee.Id, Montant(c.GetProperty("Montant"))));
                    }
                    else
                    {
                        a.Add(new(c.GetProperty("Libelle").GetString()!, c.GetProperty("Nature").GetString()!, Montant(c.GetProperty("Montant"))));
                    }
                }

                if (a.Count > 0)
                {
                    r.Add(new("C6", "oui"));
                }

                if (e0.TryGetProperty("Cession", out var cession))
                {
                    r.Add(new("P0", "oui"));
                    r.Add(new("P1", "oui"));
                    r.Add(new("P1a", Date(cession)));
                }
            }

            r.Add(new("I1", bilan ? "oui" : "non"));
            r.Add(new("I2", b.TryGetProperty("DateAcquisition", out var acq) ? Date(acq) : string.Empty));
            r.Add(new("I3", Montant(b.GetProperty("FraisAcquisition"))));
            var terrain = Premiere("Terrain");
            var construction = Premiere("Construction");
            var agencements = Premiere("AgencementsTravaux");
            var travaux = Premiere("AgencementsTravaux", 1);
            var mobilier = Premiere("Mobilier");
            var origine = terrain ?? construction ?? agencements;
            if (bilan)
            {
                if (terrain is { } t) { r.Add(new("I20", Montant(t.GetProperty("ValeurOrigine")))); }
                if (construction is { } c) { r.Add(new("I21", Montant(c.GetProperty("ValeurOrigine")))); r.Add(new("I24", Texte(c.GetProperty("DureeAnnees")))); }
                if (origine is { } o) { r.Add(new("I23", Date(o.GetProperty("MiseEnService")))); }
                if (agencements is not null || mobilier is not null) { r.Add(new("I25", "oui")); }
            }
            else
            {
                if (terrain is { } t) { r.Add(new("I4", Montant(t.GetProperty("ValeurOrigine")))); }
                if (construction is { } c) { r.Add(new("I5", Montant(c.GetProperty("ValeurOrigine")))); r.Add(new("I6", Texte(c.GetProperty("DureeAnnees")))); }
            }

            if (agencements is { } ag) { r.Add(new("I7", Montant(ag.GetProperty("ValeurOrigine")))); r.Add(new("I8", Texte(ag.GetProperty("DureeAnnees")))); }
            if (!bilan && origine is { } o2) { r.Add(new("I9", Date(o2.GetProperty("MiseEnService")))); }
            if (mobilier is { } mo) { r.Add(new("I10", Montant(mo.GetProperty("ValeurOrigine")))); r.Add(new("I11", Texte(mo.GetProperty("DureeAnnees")))); r.Add(new("I12", Date(mo.GetProperty("MiseEnService")))); }
            if (travaux is { } tr) { r.Add(new("I13", "oui")); r.Add(new("I13a", Montant(tr.GetProperty("ValeurOrigine")))); r.Add(new("I13b", Texte(tr.GetProperty("DureeAnnees")))); r.Add(new("I13c", Date(tr.GetProperty("MiseEnService")))); }
            if (exercice is { } e1 && e1.GetProperty("DifferesAnterieurs").GetArrayLength() > 0)
            {
                r.Add(new("P0", "oui"));
                r.Add(new("P2", "oui"));
            }

            logements.Add(r);
            autres.Add(a);
        }

        return (foyer, logements, autres);
    }

    /// <summary>Applique les réponses d'un golden du module par les questions du parcours (colonnes, option, logements dans l'ordre, groupes, frais de l'activité).</summary>
    internal static void Appliquer(ParcoursLmnp p, JsonElement g, bool bilan)
    {
        var (foyer, logements, autres) = Reponses(g, bilan);
        foreach (var (id, reponse) in foyer.Where(r => r.Key.StartsWith("A1", StringComparison.Ordinal) || r.Key == "A4" || r.Key.StartsWith("A3", StringComparison.Ordinal)))
        {
            p[id].Reponse = reponse;
        }

        var biens = g.GetProperty("Biens").EnumerateArray().ToList();
        for (var n = 0; n < biens.Count; n++)
        {
            p.AjouterLogement();
            foreach (var (id, reponse) in logements[n].Where(r => r.Value.Length > 0))
            {
                p[id].Reponse = reponse;
            }

            foreach (var c in autres[n])
            {
                p.AutresCharges.Ajouter();
                var ligne = p.AutresCharges.Lignes[^1];
                ligne.Questions[0].Reponse = c.Libelle;
                ligne.Questions[1].Reponse = c.Nature;
                ligne.Questions[2].Reponse = c.Montant;
            }

            var exercices = g.TryGetProperty("Exercices", out var ex) ? ex.EnumerateArray().Where(e => e.GetProperty("Bien").GetString() == biens[n].GetProperty("Identifiant").GetString()).ToList() : [];
            foreach (var d in exercices.SelectMany(e => e.GetProperty("DifferesAnterieurs").EnumerateArray()))
            {
                p.Differes.Ajouter();
                var ligne = p.Differes.Lignes[^1];
                ligne.Questions[0].Reponse = Texte(d.GetProperty("Annee"));
                ligne.Questions[1].Reponse = Montant(d.GetProperty("Montant"));
            }
        }

        foreach (var (id, reponse) in foyer.Where(r => r.Key.StartsWith("A5", StringComparison.Ordinal)))
        {
            p[id].Reponse = reponse;
        }

        if (g.TryGetProperty("Titulaires", out var tits))
        {
            foreach (var t in tits.EnumerateArray())
            {
                var x = t.GetProperty("Titulaire").GetString() switch { "Declarant1" => "N", "Declarant2" => "O", _ => "P" };
                var groupe = p.FraisActivite(x);
                foreach (var c in t.GetProperty("ChargesNonAfferentes").EnumerateArray().Where(c => !(c.GetProperty("Libelle").GetString() == "Comptabilité" && c.GetProperty("Nature").GetString() == "AutresChargesExternes")))
                {
                    groupe.Ajouter();
                    var ligne = groupe.Lignes[^1];
                    ligne.Questions[0].Reponse = c.GetProperty("Libelle").GetString()!;
                    ligne.Questions[1].Reponse = c.GetProperty("Nature").GetString()!;
                    ligne.Questions[2].Reponse = Montant(c.GetProperty("Montant"));
                }
            }
        }
    }
}
