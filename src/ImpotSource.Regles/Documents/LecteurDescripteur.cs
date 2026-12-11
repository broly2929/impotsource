using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ImpotSource.Regles.Documents;

/// <summary>
/// Lecteur JSON strict des descripteurs (J36 ; extensions de J37 : pages logiques, sections, contrôle seul, code de ligne confirmé par la colonne, vérifications de millésime, contrôles signés) : noms de propriétés en casse exacte (camelCase), propriétés inconnues et doublons refusés, champs obligatoires, énumérations par nom seulement, tailles bornées, puis validation
/// (<see cref="ValidationDescripteur"/>). Les messages d'erreur ne reprennent jamais le texte lu (fixes ou limités aux données validées). J53 : grilles de nombres sans intitulé lues par positions, page identifiée par sa
/// structure, page qui tolère les glyphes non résolus hors des lignes lues, règle « cellule de grille » : propriétés facultatives, aucun descripteur publié n'est modifié.
/// </summary>
public static class LecteurDescripteur
{
    /// <summary>Nombre maximal de postes d'un descripteur.</summary>
    public const int MaxPostes = 60;

    /// <summary>Taille maximale du JSON d'un descripteur (caractères).</summary>
    public const int MaxCaracteres = 200_000;

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = false,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false,
        RespectNullableAnnotations = true,
        Converters = { new JsonStringEnumConverter(null, false) },
    };

    /// <exception cref="InvalidDataException">JSON invalide, incomplet, inconnu ou incohérent.</exception>
    public static DescripteurDocument Lire(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        if (json.Length > MaxCaracteres)
        {
            throw new InvalidDataException("Descripteur trop volumineux.");
        }

        DescripteurJson? brut;
        try
        {
            brut = JsonSerializer.Deserialize<DescripteurJson>(json, Options);
        }
        catch (JsonException)
        {
            throw new InvalidDataException("Descripteur illisible : JSON invalide, propriété inconnue ou champ obligatoire manquant.");
        }

        if (brut is null)
        {
            throw new InvalidDataException("Descripteur vide.");
        }

        if (brut.Postes.Any(p => (p.ChampCible is null) != p.ControleSeul))
        {
            throw new InvalidDataException("Descripteur invalide : un poste porte un champ cible, ou est déclaré « contrôle seul » sans champ cible (jamais les deux, jamais aucun).");
        }

        var descripteur = Convertir(brut);
        var erreurs = ValidationDescripteur.Valider(descripteur);
        if (erreurs.Count > 0)
        {
            throw new InvalidDataException("Descripteur invalide : " + erreurs[0]);
        }

        return descripteur;
    }

    private static DescripteurDocument Convertir(DescripteurJson j) => new(
        j.Id,
        j.Titre,
        j.Version,
        j.Module,
        new MillesimeAttendu(
            j.Millesime.AnneeRevenus,
            j.Millesime.AnneeLue,
            j.Millesime.Libelle,
            j.Millesime.Page,
            j.Millesime.Forme,
            j.Millesime.Emplacement,
            j.Millesime.Complements?.Select(c => new VerificationMillesime(c.Page, c.Libelle, c.AnneeLue, c.Forme, c.Emplacement, c.HauteurMax, c.Apres)).ToList(),
            j.Millesime.HauteurMax,
            j.Millesime.Apres),
        j.ReperesIdentite.ToList(),
        j.Postes.Select(p => new PosteAttendu(
            p.Id,
            p.ChampCible,
            p.LibellePoste,
            p.Synonymes.Select(s => new Synonyme(s.Libelle, s.Origine, s.Date, s.Reference)).ToList(),
            new RegleAssociation(p.Regle.Type, p.Regle.Parametre, p.Regle.Colonne, p.Regle.VideVautZero, p.Regle.CodeSuivant, p.Regle.Tableau, p.Regle.VideAdmis, p.Regle.Grille, p.Regle.Rangee),
            p.Facultatif,
            p.Page,
            p.Section)).ToList(),
        (j.Controles ?? []).Select(c => new ControleCoherence(c.Id, c.Total, c.Termes.ToList(), (c.TermesSoustraits ?? []).ToList(), c.Informatif, c.ToleranceArrondi, c.VidesVautZero)).ToList(),
        (j.Pages ?? []).Select(p => new PageLogique(p.Id, p.ReperesIdentite.ToList(), p.Facultative, p.SuitDe) { ReperesLigneEntiere = (p.ReperesLigneEntiere ?? []).ToList(), Grille = p.Grille, TolereGlyphesHorsLignesLues = p.TolereGlyphesHorsLignesLues }).ToList(),
        (j.Sections ?? []).Select(x => new SectionDePage(x.Id, x.Page, x.Debut, x.Fin, x.FinFacultative, x.FinPremiere)).ToList())
    {
        CodesDeLigne = (j.CodesDeLigne ?? []).ToList(),
        CodesDont = (j.CodesDont ?? []).ToList(),
        Reserve = j.Reserve,
        Grilles = (j.Grilles ?? []).Select(g => new GrilleDePage(g.Id, g.Page, g.Colonnes.Select(c => new ColonneDeGrille(c.Id, c.De, c.A)).ToList(), g.ColonneTotal, g.MargeAmbiguite ?? 3m)).ToList(),
        Tableaux = (j.Tableaux ?? []).Select(t => new TableauDePage(
            t.Id,
            t.Page,
            t.Section,
            t.PremiereLigne,
            t.Colonnes.Select(c => new ColonneDeTableau(c.Id, c.EnTetes.ToList())).ToList(),
            t.MarqueurDeBloc,
            t.LignesDeBloc?.ToList())).ToList(),
    };

    private sealed class DescripteurJson
    {
        public required string Id { get; init; }

        public required string Titre { get; init; }

        public required int Version { get; init; }

        public required ModuleCible Module { get; init; }

        public required MillesimeJson Millesime { get; init; }

        public required List<string> ReperesIdentite { get; init; }

        public required List<PosteJson> Postes { get; init; }

        public List<ControleJson>? Controles { get; init; }

        public List<PageJson>? Pages { get; init; }

        public List<SectionJson>? Sections { get; init; }

        public List<string>? CodesDeLigne { get; init; }

        public List<string>? CodesDont { get; init; }

        public List<TableauJson>? Tableaux { get; init; }

        public List<GrilleJson>? Grilles { get; init; }

        public string? Reserve { get; init; }
    }

    private sealed class GrilleJson
    {
        public required string Id { get; init; }

        public required string Page { get; init; }

        public required List<ColonneGrilleJson> Colonnes { get; init; }

        public required string ColonneTotal { get; init; }

        public decimal? MargeAmbiguite { get; init; }
    }

    private sealed class ColonneGrilleJson
    {
        public required string Id { get; init; }

        public required decimal De { get; init; }

        public required decimal A { get; init; }
    }

    private sealed class TableauJson
    {
        public required string Id { get; init; }

        public required string Page { get; init; }

        public required string Section { get; init; }

        public required string PremiereLigne { get; init; }

        public required List<ColonneJson> Colonnes { get; init; }

        public string? MarqueurDeBloc { get; init; }

        public List<string>? LignesDeBloc { get; init; }
    }

    private sealed class ColonneJson
    {
        public required string Id { get; init; }

        public required List<string> EnTetes { get; init; }
    }

    private sealed class PageJson
    {
        public required string Id { get; init; }

        public required List<string> ReperesIdentite { get; init; }

        public bool Facultative { get; init; }

        public List<string>? ReperesLigneEntiere { get; init; }

        public string? SuitDe { get; init; }

        public string? Grille { get; init; }

        public bool TolereGlyphesHorsLignesLues { get; init; }
    }

    private sealed class SectionJson
    {
        public required string Id { get; init; }

        public required string Page { get; init; }

        public required string Debut { get; init; }

        public string? Fin { get; init; }

        public bool FinFacultative { get; init; }

        public bool FinPremiere { get; init; }
    }

    private sealed class VerificationJson
    {
        public string? Page { get; init; }

        public required string Libelle { get; init; }

        public required int AnneeLue { get; init; }

        public FormeAnnee Forme { get; init; }

        public EmplacementAnnee Emplacement { get; init; }

        public decimal? HauteurMax { get; init; }

        public string? Apres { get; init; }
    }

    private sealed class MillesimeJson
    {
        public required int AnneeRevenus { get; init; }

        public required int AnneeLue { get; init; }

        public required string Libelle { get; init; }

        public string? Page { get; init; }

        public FormeAnnee Forme { get; init; }

        public EmplacementAnnee Emplacement { get; init; }

        public List<VerificationJson>? Complements { get; init; }

        public decimal? HauteurMax { get; init; }

        public string? Apres { get; init; }
    }

    private sealed class PosteJson
    {
        public required string Id { get; init; }

        public string? ChampCible { get; init; }

        public bool ControleSeul { get; init; }

        public required string LibellePoste { get; init; }

        public required List<SynonymeJson> Synonymes { get; init; }

        public required RegleJson Regle { get; init; }

        public bool Facultatif { get; init; }

        public string? Page { get; init; }

        public string? Section { get; init; }
    }

    private sealed class SynonymeJson
    {
        public required string Libelle { get; init; }

        public required OrigineSynonyme Origine { get; init; }

        public required string Date { get; init; }

        public string? Reference { get; init; }
    }

    private sealed class RegleJson
    {
        public required TypeRegle Type { get; init; }

        public string? Parametre { get; init; }

        public string? Colonne { get; init; }

        public bool VideVautZero { get; init; }

        public string? CodeSuivant { get; init; }

        public string? Tableau { get; init; }

        public bool VideAdmis { get; init; }

        public string? Grille { get; init; }

        public RangeeDeGrille? Rangee { get; init; }
    }

    private sealed class ControleJson
    {
        public required string Id { get; init; }

        public required string Total { get; init; }

        public required List<string> Termes { get; init; }

        public List<string>? TermesSoustraits { get; init; }

        public bool Informatif { get; init; }

        public bool ToleranceArrondi { get; init; }

        public bool VidesVautZero { get; init; }
    }
}
