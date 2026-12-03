using ImpotSource.Presentation.Exemples;
using ImpotSource.Presentation.Parcours;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>
/// Couverture du glossaire (J33, étape 2, D50) : pour chaque parcours, une liste de référence de couples (forme cherchée, terme exact de l'entrée attendue) issue du rapport du verificateur-fiscal du 2026-12-03.
/// Toute forme présente dans un texte affiché du parcours exige l'entrée de ce terme dans le glossaire du parcours (entrée propre ou commune). Les formes sont comparées sans tenir compte de la casse, culture invariante.
/// Textes balayés : questions, aides, choix, titres, renvois, phrases du résultat sur les golden exprimables, et, pour l'IR, les textes des foyers types.
/// </summary>
public class GlossaireCouvertureTests
{
    // IR : forme cherchée -> terme exact de l'entrée attendue (« {taux} » = taux de la déduction forfaitaire mis en forme par Formats).
    private static readonly (string Forme, string Terme)[] FormesIr =
    [
        // Entrées existantes.
        ("pacte civil de solidarité", "Pacte civil de solidarité (Pacs)"), ("Pacs", "Pacte civil de solidarité (Pacs)"), ("séparé", "Séparé(e)"), ("situation de famille", "Situation de famille"),
        ("enfants à charge", "Enfant à charge"), ("charge exclusive ou principale", "Enfant à charge"), ("résidence alternée", "Résidence alternée"), ("parent isolé", "Parent isolé (case T)"),
        ("salaire net imposable", "Salaire net imposable"), ("frais réels", "Frais réels"), ("déduction forfaitaire", "Déduction forfaitaire de {taux}"), ("pensions", "Pensions et retraites"), ("dividendes", "Dividendes"),
        ("produits de placement à revenu fixe", "Produits de placement à revenu fixe"), ("option pour le barème", "Option pour le barème progressif"), ("prélèvement forfaitaire unique", "Prélèvement forfaitaire unique"),
        ("prélèvements sociaux", "Prélèvements sociaux"), ("revenus déjà soumis aux prélèvements sociaux", "Revenus déjà soumis aux prélèvements sociaux"),
        ("CSG déductible", "Contribution sociale généralisée déductible (CSG déductible)"), ("prélèvement forfaitaire non libératoire", "Prélèvement forfaitaire non libératoire"),
        ("crédit d'impôt", "Crédit d'impôt"), ("crédits d'impôt", "Crédit d'impôt"), ("revenus fonciers", "Revenus fonciers"), ("micro-foncier", "Micro-foncier"),
        ("(régime réel)", "Régime réel des revenus fonciers"), ("abattement", "Abattement"), ("déficits fonciers", "Déficit foncier"),
        ("location meublée", "Location meublée"), ("plan d'épargne retraite", "Plan d'épargne retraite (PER)"), ("cotisations déductibles", "Plan d'épargne retraite (PER)"),
        ("plafond de déduction", "Plafond de déduction de l'épargne retraite"), ("plafonds de déduction", "Plafond de déduction de l'épargne retraite"), ("mise en commun des plafonds", "Mutualisation des plafonds d'épargne retraite"),
        ("dons aux œuvres", "Dons aux œuvres"), ("services à la personne", "Services à la personne"), ("emploi à domicile", "Services à la personne"), ("frais de garde", "Frais de garde des jeunes enfants"),
        ("enfants scolarisés", "Réduction d'impôt pour enfants scolarisés"), ("réductions d'impôt", "Réduction d'impôt"), ("retenue à la source", "Retenue à la source"),
        ("acompte", "Acompte (de prélèvement à la source)"), ("prélèvement à la source", "Prélèvement à la source"), ("revenu net imposable", "Revenu net imposable"), ("quotient familial", "Quotient familial"),
        ("nombre de parts", "Nombre de parts"), ("droits simples", "Droits simples"), ("décote", "Décote"),
        ("contribution exceptionnelle sur les hauts revenus", "Contribution exceptionnelle sur les hauts revenus (CEHR)"), ("contribution différentielle sur les hauts revenus", "Contribution différentielle sur les hauts revenus (CDHR)"),
        ("impôt sur le revenu net", "Impôt sur le revenu net"), ("seuil de mise en recouvrement", "Seuil de mise en recouvrement"), ("montant restant à payer", "Montant restant à payer"), ("restitution", "Restitution"),
        ("revenu fiscal de référence", "Revenu fiscal de référence"),
        // Entrées ajoutées par J33.
        ("(LMNP)", "Loueur en meublé non professionnel (LMNP)"), ("cotisations sociales", "Revenus soumis aux cotisations sociales"), ("habitation principale", "Habitation principale"),
        ("micro-BIC", "Micro-BIC (régime des micro-entreprises)"), ("au régime réel", "Régime réel (bénéfice réel)"), ("résultat négatif (déficit)", "Déficit (location meublée non professionnelle)"),
        ("plan d'épargne en actions", "Plan d'épargne en actions (PEA)"), ("(PEA)", "Plan d'épargne en actions (PEA)"), ("plus-value", "Plus-value"), ("valeurs mobilières", "Valeurs mobilières"),
        ("revenus distribués", "Revenus distribués"), ("revenu global", "Revenu global"), ("recettes brutes", "Recettes brutes (revenus fonciers)"), ("(CESU)", "Chèque emploi service universel (CESU)"),
        ("Pajemploi", "Pajemploi"), ("allocation personnalisée d'autonomie", "Allocation personnalisée d'autonomie (APA)"), ("(APA)", "Allocation personnalisée d'autonomie (APA)"),
        ("(PCH)", "Prestation de compensation du handicap (PCH)"), ("prestation de compensation", "Prestation de compensation du handicap (PCH)"), ("avance immédiate", "Avance immédiate du crédit d'impôt"),
        ("carte d'invalidité", "Carte d'invalidité (carte « mobilité inclusion » portant la mention « invalidité »)"),
    ];

    private static readonly (string Forme, string Terme)[] FormesTf =
    [
        ("revenu net cadastral", "Revenu net cadastral (revenu cadastral)"), ("valeur locative cadastrale", "Valeur locative cadastrale"), ("base nette d'imposition", "Base nette d'imposition"),
        ("taux d'imposition", "Taux d'imposition"), ("intercommunalité", "Établissement public de coopération intercommunale à fiscalité propre"),
        ("établissement public de coopération intercommunale", "Établissement public de coopération intercommunale à fiscalité propre"), ("ordures ménagères", "Taxe d'enlèvement des ordures ménagères (TEOM)"),
        ("(TEOM)", "Taxe d'enlèvement des ordures ménagères (TEOM)"), ("part incitative", "Part incitative"), ("syndicat de communes", "Syndicat de communes"), ("taxe spéciale d'équipement", "Taxe spéciale d'équipement"),
        ("milieux aquatiques", "Taxe pour la gestion des milieux aquatiques et la prévention des inondations (GEMAPI)"), ("taxe additionnelle spéciale annuelle", "Taxe additionnelle spéciale annuelle d'Île-de-France"),
        ("frais de gestion", "Frais de gestion de la fiscalité directe locale"), ("exonération", "Exonération"), ("dégrèvement", "Dégrèvement"), ("minimum vieillesse", "Allocation de solidarité aux personnes âgées (ASPA)"),
        ("allocation de solidarité aux personnes âgées", "Allocation de solidarité aux personnes âgées (ASPA)"), ("allocation supplémentaire d'invalidité", "Allocation supplémentaire d'invalidité (ASI)"),
        ("allocation aux adultes handicapés", "Allocation aux adultes handicapés (AAH)"), ("habitation principale", "Habitation principale"), ("domicile fiscal", "Habitation principale"), ("quote-part", "Quote-part"),
        ("revenu fiscal de référence", "Revenu fiscal de référence"), ("nombre de parts", "Nombre de parts"), ("mis en recouvrement", "Seuil de mise en recouvrement"),
        ("plafonnement en fonction du revenu", "Plafonnement en fonction du revenu"),
        // Entrées ajoutées par J33.
        ("cotisation", "Cotisation (taxe foncière)"), ("bâties", "Propriétés bâties"), ("résidences secondaires", "Taxe d'habitation sur les résidences secondaires"), ("usufruitier", "Usufruitier"),
        ("indivision", "Indivision"), ("bien commun", "Bien commun (bien de communauté)"), ("bien propre", "Bien commun (bien de communauté)"), ("régime de communauté", "Bien commun (bien de communauté)"),
        ("pacte civil de solidarité", "Pacte civil de solidarité (Pacs)"), ("(BOFiP)", "Bulletin officiel des finances publiques-Impôts (BOFiP)"), ("maintien", "Maintien d'une exonération"),
        ("abattement", "Maintien d'une exonération"),
    ];

    private static readonly (string Forme, string Terme)[] FormesLmnp =
    [
        ("régime simplifié", "Micro-BIC (régime des micro-entreprises)"), ("(micro-BIC)", "Micro-BIC (régime des micro-entreprises)"), ("régime réel", "Régime réel (bénéfice réel)"), ("recettes", "Recettes"),
        ("loyers acquis", "Recettes"), ("abattement forfaitaire", "Abattement forfaitaire (micro-BIC)"), ("de tourisme classé", "Meublé de tourisme classé"), ("de tourisme non classé", "Meublé de tourisme non classé"),
        ("d'hôtes", "Chambre d'hôtes"), ("autres locations meublées", "Autres locations meublées"), ("cotisations sociales", "Revenus soumis aux cotisations sociales"), ("bénéfice", "Bénéfice"),
        ("déficit", "Déficit (location meublée non professionnelle)"), ("pas encore déduits", "Déficits des années antérieures non encore déduits"),
        ("amortissement", "Amortissement"), ("dotation", "Dotation aux amortissements"), ("durée d'amortissement", "Durée d'amortissement"), ("composant", "Composant"), ("immobilisation", "Immobilisation"),
        ("valeur brute", "Valeur d'origine (valeur brute)"), ("valeur d'origine", "Valeur d'origine (valeur brute)"), ("prix de revient", "Valeur d'origine (valeur brute)"), ("terrain", "Terrain"),
        ("mise en service", "Mise en service"), ("mis en service", "Mise en service"), ("amortissements différés", "Amortissement différé"), ("limite de l'amortissement", "Limite de déduction de l'amortissement"),
        ("charges non afférentes", "Charges non afférentes"), ("dépenses d'entretien et de réparation", "Dépenses d'entretien et de réparation"), ("frais d'acquisition", "Frais d'acquisition"),
        ("droits d'enregistrement", "Frais d'acquisition"), ("bilan", "Bilan"), ("cumul des amortissements", "Cumul des amortissements"), ("résultat fiscal", "Résultat fiscal"),
        ("occupation privée", "Occupation privée"), ("comptabilité super simplifiée", "Comptabilité super simplifiée"), ("location meublée non professionnelle", "Loueur en meublé non professionnel (LMNP)"),
        ("loueur en meublé professionnel", "Loueur en meublé professionnel"), ("impôt sur le revenu net", "Impôt sur le revenu net"), ("prélèvements sociaux", "Prélèvements sociaux"),
        // Entrées ajoutées par J33.
        ("Pacs", "Pacte civil de solidarité (Pacs)"), ("habitation principale", "Habitation principale"), ("crédit d'impôt", "Crédit d'impôt"), ("plus-value", "Plus-value"), ("BOFiP", "Bulletin officiel des finances publiques-Impôts (BOFiP)"),
        ("compte de résultat", "Compte de résultat"), ("charges financières", "Charges financières"), ("valeur nette", "Valeur nette comptable"),
        ("autres charges externes", "Compte de résultat"), ("gros œuvre", "Composant"), ("agencements", "Immobilisation"),
    ];

    private static string Injecter(string t) => t.Replace("{taux}", Formats.Pourcentage(OutilsParcours.TauxPourcent), StringComparison.Ordinal);

    private static IReadOnlyList<string> TextesIr()
    {
        var (_, p) = OutilsParcours.Nouveau();
        var textes = ParcoursIrVocabulaireTests.TextesAffiches(p).Concat(ParcoursIrVocabulaireTests.TextesDeCouple(p)).Concat(ParcoursIrVocabulaireTests.TextesDesPhrases()).ToList();

        // Foyers types fictifs : titres et phrases du catalogue, textes de la fonction.
        foreach (var e in CatalogueExemples.Exemples)
        {
            textes.Add(e.Titre);
            textes.Add(e.Phrase);
        }

        textes.AddRange([TextesExemples.LibelleBouton, TextesExemples.LibelleMenu, TextesExemples.TitreFenetre, TextesExemples.Introduction, TextesExemples.Bandeau]);
        return textes;
    }

    private static IReadOnlyList<string> TextesTf()
    {
        var (_, p) = OutilsParcoursTf.Nouveau();
        return ParcoursTfVocabulaireTests.TextesAffiches(p).Concat(ParcoursTfVocabulaireTests.TextesDesPhrases()).ToList();
    }

    private static IReadOnlyList<string> TextesLmnp() => ParcoursLmnpVocabulaireTests.Textes(avecGlossaire: false).ToList();

    private static IEnumerable<(string Parcours, IReadOnlyList<string> Textes, Glossaire Glossaire, (string Forme, string Terme)[] Formes)> Parcours()
    {
        yield return ("IR", TextesIr(), OutilsParcours.Nouveau().Parcours.Glossaire, FormesIr);
        yield return ("taxe foncière", TextesTf(), OutilsParcoursTf.Nouveau().Parcours.Glossaire, FormesTf);
        yield return ("location meublée", TextesLmnp(), OutilsParcoursLmnp.Nouveau().Parcours.Glossaire, FormesLmnp);
    }

    private static bool Contient(string texte, string forme) => texte.Contains(forme, StringComparison.OrdinalIgnoreCase);

    [Fact]
    public void Tout_terme_technique_de_la_liste_de_reference_present_dans_un_texte_affiche_a_son_entree_de_glossaire()
    {
        var fautes = new List<string>();
        foreach (var (parcours, textes, glossaire, formes) in Parcours())
        {
            foreach (var (forme, terme) in formes)
            {
                var attendu = Injecter(terme);
                if (glossaire.Entrees.Any(e => e.Terme == attendu))
                {
                    continue;
                }

                var texte = textes.FirstOrDefault(t => Contient(t, forme));
                if (texte is not null)
                {
                    fautes.Add($"terme technique sans entrée : {attendu} ({parcours}) — forme « {forme} » dans « {texte} »");
                }
            }
        }

        Assert.True(fautes.Count == 0, string.Join(Environment.NewLine, fautes));
    }

    [Fact]
    public void Chaque_collecte_de_textes_est_non_vide_et_chaque_forme_de_la_liste_apparait_dans_au_moins_un_texte()
    {
        var fautes = new List<string>();
        foreach (var (parcours, textes, _, formes) in Parcours())
        {
            Assert.True(textes.Count > 100, $"collecte de textes trop courte ({parcours}) : {textes.Count}");
            Assert.All(textes, t => Assert.NotNull(t));
            Assert.Contains(textes, t => t.Length > 0);
            foreach (var (forme, _) in formes)
            {
                if (!textes.Any(t => Contient(t, forme)))
                {
                    fautes.Add($"forme absente de tous les textes affichés : « {forme} » ({parcours})");
                }
            }

            Assert.Equal(formes.Length, formes.Distinct().Count());
        }

        Assert.True(fautes.Count == 0, string.Join(Environment.NewLine, fautes));
    }

    [Fact]
    public void Les_entrees_du_catalogue_des_exemples_sont_balayees_par_la_collecte_de_l_IR()
    {
        var textes = TextesIr();
        foreach (var e in CatalogueExemples.Exemples)
        {
            Assert.Contains(e.Titre, textes);
            Assert.Contains(e.Phrase, textes);
        }
    }
}
