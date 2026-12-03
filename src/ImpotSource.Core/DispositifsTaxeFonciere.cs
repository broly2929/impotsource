using System;
using System.Collections.Generic;
using System.Globalization;

namespace ImpotSource.Core;

/// <summary>Occupation du logement par la personne décrite (jalon J27, D49).</summary>
public enum OccupationTaxeFonciere
{
    NonRenseignee = 0,
    HabitationPrincipale = 1,
    AutreLogementHabite = 2,
    NonHabite = 3,
}

/// <summary>Dispositif d'origine du maintien : exonération du I de l'art. 1390 (ASPA, ASI ; AAH comprise) ou de l'art. 1391.</summary>
public enum OrigineMaintienTaxeFonciere
{
    Art1390 = 1,
    Art1391 = 2,
}

/// <summary>Maintien (art. 1390, II ; 1391, II) : dispositif d'origine et dernière année au titre de laquelle la personne a bénéficié de l'exonération du I.</summary>
public sealed record MaintienTaxeFonciere(OrigineMaintienTaxeFonciere Origine, int DerniereAnneeExoneration);

/// <summary>
/// Situation de la personne décrite (facultative, jalon J27, D49) : date de naissance, titulaire de l'ASPA ou de l'ASI, titulaire de l'AAH, occupation du logement, maintien, quote-part (en %, nulle : 100 %),
/// revenu fiscal de référence des revenus 2025 et nombre de parts de l'impôt sur le revenu. Tout champ est facultatif ; RFR et parts ne servent qu'aux dispositifs soumis à condition de revenu.
/// </summary>
public sealed record SituationTaxeFonciere(
    DateOnly? DateNaissance = null,
    bool TitulaireAspaOuAsi = false,
    bool TitulaireAah = false,
    OccupationTaxeFonciere Occupation = OccupationTaxeFonciere.NonRenseignee,
    MaintienTaxeFonciere? Maintien = null,
    decimal? QuotePartPourcent = null,
    decimal? Rfr = null,
    decimal? Parts = null);

/// <summary>
/// Statut d'un dispositif : appliqué, ou non appliqué avec son motif (valeur en cause comprise). <see cref="Detail"/> : « conditions remplies d'après la saisie » ou « conditions non remplies d'après la saisie : … ».
/// <see cref="Montant"/> : effet du dispositif sur le total (positif ; 0 si non appliqué).
/// </summary>
public sealed record StatutDispositifTaxeFonciere(string Code, string Libelle, bool Applique, string Detail, string Reference, decimal Montant);

/// <summary>Mention neutre affichée avec le résultat (art. 1391 B ter non calculé, dégrèvement non accordé d'office après un abattement de maintien).</summary>
public sealed record MentionTaxeFonciere(string Code, string Texte);

/// <summary>
/// Seuils de revenu de l'art. 1417 (métropole) selon le nombre de parts (CGI art. 1417, I, II et III ; BOI-BAREME-000006-20260630 § 30 et 50). Nombre de parts : multiple de 0,25, au moins 1. Un quart de part combiné à
/// des demi-parts est compté après elles (lecture retenue de V144, non sourcée ; lecture alternative : quart d'abord).
/// </summary>
public static class SeuilsRevenuTaxeFonciere
{
    private static (decimal DemiParts, bool Quart) Decomposer(decimal parts)
    {
        if (parts < 1m || parts * 4m != decimal.Truncate(parts * 4m))
        {
            throw new ArgumentException("Le nombre de parts doit être un multiple de 0,25, au moins égal à 1.");
        }

        var quarts = (parts - 1m) * 4m;
        var demiParts = decimal.Truncate(quarts / 2m);
        return (demiParts, quarts - (demiParts * 2m) == 1m);
    }

    /// <summary>Seuil de l'art. 1417, I : première part + demi-parts + quart éventuel (limite incluse : « n'excède pas »).</summary>
    public static decimal PremierSeuil(decimal parts, ParametresDispositifsTaxeFonciere parametres)
    {
        ArgumentNullException.ThrowIfNull(parametres);
        var (demiParts, quart) = Decomposer(parts);
        return parametres.Seuil1417PremierePart.Valeur + (demiParts * parametres.Seuil1417DemiPart.Valeur) + (quart ? parametres.Seuil1417QuartDePart.Valeur : 0m);
    }

    /// <summary>Seuil de l'art. 1417, II (art. 1391 B ter) : demi-parts d'abord (première demi-part, puis suivantes), le quart ensuite (V144).</summary>
    public static decimal DeuxiemeSeuil(decimal parts, ParametresDispositifsTaxeFonciere parametres)
    {
        ArgumentNullException.ThrowIfNull(parametres);
        var (demiParts, quart) = Decomposer(parts);
        var seuil = parametres.Seuil1417IIBase.Valeur;
        if (demiParts >= 1m)
        {
            seuil += parametres.Seuil1417IIPremiereDemiPart.Valeur + ((demiParts - 1m) * parametres.Seuil1417IIDemiPartSuivante.Valeur);
        }

        if (quart)
        {
            seuil += demiParts >= 1m ? parametres.Seuil1417IIQuartSuivant.Valeur : parametres.Seuil1417IIPremierQuart.Valeur;
        }

        return seuil;
    }
}

/// <summary>Exonération retenue (ligne « Exonération (art. …) ») : code du statut, libellé de la ligne, référence.</summary>
internal sealed record ExonerationRetenueTaxeFonciere(string CodeStatut, string Libelle, string Reference);

/// <summary>Abattement de maintien retenu : fraction abattue (numérateur / dénominateur), rang de l'année, statut.</summary>
internal sealed record AbattementRetenuTaxeFonciere(string CodeStatut, decimal Numerateur, decimal Denominateur, int Annee);

/// <summary>Résultat de l'évaluation des conditions : statuts, exonération ou abattement retenu, éligibilité du dégrèvement, quote-part (fraction), seuil de l'art. 1417 I.</summary>
internal sealed record PlanDispositifsTaxeFonciere(
    IReadOnlyList<StatutDispositifTaxeFonciere> Statuts, ExonerationRetenueTaxeFonciere? Exoneration, AbattementRetenuTaxeFonciere? Abattement, bool Degrevement1391B, decimal QuotePart, DateOnly Date);

/// <summary>Évaluation des conditions des dispositifs personnels (jalon J27, D49) : fonction pure, sans montant de taxe.</summary>
internal static class EvaluationDispositifsTaxeFonciere
{
    internal const string Remplies = "conditions remplies d'après la saisie";
    internal const string NonRemplies = "conditions non remplies d'après la saisie : ";

    internal const string Ref1390 = "CGI art. 1390, I (ASPA : CSS art. L. 815-1 ; ASI : CSS art. L. 815-24) ; BOI-IF-TFB-10-55-20230627 § 10 et 20 ; aucune condition de revenu ni d'âge ; habitation principale ; TEOM exclue";
    internal const string RefAah = "BOFiP BOI-IF-TFB-10-55-10-20230627 § 10 et 40 (extension aux titulaires de l'AAH : seul fondement, aucune base légale trouvée sur Légifrance, D49) ; CGI art. 1417, I (seuil) ; habitation principale ; TEOM exclue";
    internal const string Ref1391 = "CGI art. 1391, I ; CGI art. 1417, I et III ; BOI-IF-TFB-10-55-20-20230627 ; BOI-IF-TFB-10-30-20160706 § 10 (1er janvier) ; V138 (âge exact) ; TEOM exclue";
    internal const string RefMaintien = "CGI art. 1390, II ; CGI art. 1391, II ; BOI-IF-TFB-10-55-30-20230627 § 20, 40, 50 et 60 ; V143 (base arrondie avant la cotisation) ; TEOM exclue";
    internal const string Ref1391B = "CGI art. 1391 B ; CGI art. 1417, I et III ; BOI-IF-TFB-10-55-40-20230627 § 30, 50, 80 et 90 ; V139 (limité à la cotisation restante, frais compris) ; V142 (aucune quote-part) ; TEOM exclue";
    internal const string RefAge = "CGI art. 1391, I et 1391 B (âge au 1er janvier de l'année d'imposition) ; BOI-IF-TFB-10-30-20160706 § 10 ; V138";

    private static readonly NumberFormatInfo Fr = new()
    {
        NumberGroupSeparator = " ",
        NumberDecimalSeparator = ",",
        NumberGroupSizes = [3],
    };

    internal static string Montant(decimal m) => m.ToString("#,##0.##", Fr);

    internal static string Nombre(decimal n) => n.ToString("0.##", Fr);

    private static string Jour(DateOnly d)
    {
        string[] mois = ["janvier", "février", "mars", "avril", "mai", "juin", "juillet", "août", "septembre", "octobre", "novembre", "décembre"];
        return string.Create(CultureInfo.InvariantCulture, $"{(d.Day == 1 ? "1er" : d.Day.ToString(CultureInfo.InvariantCulture))} {mois[d.Month - 1]} {d.Year}");
    }

    private static StatutDispositifTaxeFonciere Statut(string code, string libelle, string? motif, string reference, string? complement = null)
        => new(code, libelle, motif is null, motif is null ? Remplies + (complement is null ? string.Empty : " ; " + complement) : NonRemplies + motif, reference, 0m);

    internal static void Valider(SituationTaxeFonciere s, ParametresDispositifsTaxeFonciere p)
    {
        var date = p.DateAppreciation;
        if (s.DateNaissance is { } n && n > date)
        {
            throw new ArgumentException($"La date de naissance ne peut pas être postérieure au {Jour(date)}.");
        }

        if (!Enum.IsDefined(s.Occupation))
        {
            throw new ArgumentException("L'occupation du logement est inconnue.");
        }

        if (s.QuotePartPourcent is { } q && (q <= 0m || q > 100m))
        {
            throw new ArgumentException("La quote-part doit être comprise entre 0 (exclu) et 100 % (inclus).");
        }

        if (s.Rfr is < 0m)
        {
            throw new ArgumentException("Le revenu fiscal de référence doit être positif ou nul.");
        }

        if (s.Parts is { } parts && (parts < 1m || parts * 4m != decimal.Truncate(parts * 4m)))
        {
            throw new ArgumentException("Le nombre de parts doit être un multiple de 0,25, au moins égal à 1.");
        }

        if (s.Maintien is { } m)
        {
            if (!Enum.IsDefined(m.Origine))
            {
                throw new ArgumentException("Le dispositif d'origine du maintien est inconnu.");
            }

            if (m.DerniereAnneeExoneration >= date.Year)
            {
                throw new ArgumentException(string.Create(CultureInfo.InvariantCulture, $"L'année de dernière exonération ne peut pas être postérieure à {date.Year - 1}."));
            }

            if (m.DerniereAnneeExoneration < 1900)
            {
                throw new ArgumentException("L'année de dernière exonération doit être postérieure à 1899.");
            }
        }
    }

    internal static PlanDispositifsTaxeFonciere Evaluer(SituationTaxeFonciere s, ParametresDispositifsTaxeFonciere p)
    {
        Valider(s, p);
        var date = p.DateAppreciation;
        var statuts = new List<StatutDispositifTaxeFonciere>();
        decimal? seuil = s.Rfr.HasValue && s.Parts.HasValue ? SeuilsRevenuTaxeFonciere.PremierSeuil(s.Parts.Value, p) : null;

        string? MotifRevenu()
        {
            if (s.Rfr is null)
            {
                return "revenu fiscal de référence non saisi";
            }

            if (s.Parts is null)
            {
                return "nombre de parts non saisi";
            }

            return s.Rfr.Value > seuil!.Value
                ? $"revenu fiscal de référence de {Montant(s.Rfr.Value)} € supérieur au seuil de {Montant(seuil.Value)} € pour {Nombre(s.Parts.Value)} {(s.Parts.Value < 2m ? "part" : "parts")}"
                : null;
        }

        string? MotifHabitationPrincipale() => s.Occupation switch
        {
            OccupationTaxeFonciere.HabitationPrincipale => null,
            OccupationTaxeFonciere.NonRenseignee => "occupation du logement non renseignée",
            OccupationTaxeFonciere.AutreLogementHabite => "le logement n'est pas l'habitation principale",
            _ => "le logement n'est pas l'habitation principale de la personne",
        };

        string? MotifHabite() => s.Occupation switch
        {
            OccupationTaxeFonciere.HabitationPrincipale or OccupationTaxeFonciere.AutreLogementHabite => null,
            OccupationTaxeFonciere.NonRenseignee => "occupation du logement non renseignée",
            _ => "l'immeuble n'est pas habité par la personne",
        };

        ExonerationRetenueTaxeFonciere? exoneration = null;
        void Retenir(StatutDispositifTaxeFonciere st, string libelleLigne, string reference)
        {
            statuts.Add(st);
            if (st.Applique && exoneration is null)
            {
                exoneration = new ExonerationRetenueTaxeFonciere(st.Code, libelleLigne, reference);
            }
        }

        if (s.TitulaireAspaOuAsi)
        {
            Retenir(Statut(CodesTrace.TfDispositif1390, "Exonération art. 1390, I (titulaire de l'ASPA ou de l'ASI)", MotifHabitationPrincipale(), Ref1390), "Exonération (art. 1390, I)", Ref1390);
        }

        if (s.TitulaireAah)
        {
            Retenir(
                Statut(CodesTrace.TfDispositifAah, "Exonération des titulaires de l'AAH (BOFiP)", MotifHabitationPrincipale() ?? MotifRevenu(), RefAah),
                "Exonération (titulaires de l'AAH, BOFiP)", RefAah);
        }

        var degrevementEligible = false;
        if (s.DateNaissance is { } ne)
        {
            var ageExo = (int)p.AgeExoneration1391.Valeur;
            var ageDeg = (int)p.AgeDegrevement1391B.Valeur;
            if (ne < date.AddYears(-ageExo))
            {
                Retenir(Statut(CodesTrace.TfDispositif1391, $"Exonération art. 1391, I (plus de {ageExo} ans)", MotifHabite() ?? MotifRevenu(), Ref1391), "Exonération (art. 1391, I)", Ref1391);
            }
            else if (ne < date.AddYears(-ageDeg))
            {
                var motif = MotifHabitationPrincipale() ?? MotifRevenu();
                degrevementEligible = motif is null;
                statuts.Add(Statut(CodesTrace.TfDispositif1391B, $"Dégrèvement art. 1391 B (plus de {ageDeg} ans)", motif, Ref1391B));
            }
            else
            {
                var age = date.Year - ne.Year - (ne.AddYears(date.Year - ne.Year) > date ? 1 : 0);
                statuts.Add(Statut(CodesTrace.TfDispositifAge, "Art. 1391 et 1391 B (âge)", $"âge de {age} ans au {Jour(date)} (plus de {ageDeg} ans requis)", RefAge));
            }
        }

        AbattementRetenuTaxeFonciere? abattement = null;
        if (s.Maintien is { } m)
        {
            var article = m.Origine == OrigineMaintienTaxeFonciere.Art1390 ? "art. 1390, II" : "art. 1391, II";
            var libelle = "Maintien " + article;
            var n = date.Year - m.DerniereAnneeExoneration;
            string? motif;
            if (exoneration is not null)
            {
                motif = "une exonération du I s'applique (BOI-IF-TFB-10-55-30 § 50)";
            }
            else
            {
                motif = m.Origine == OrigineMaintienTaxeFonciere.Art1390 ? MotifHabitationPrincipale() : MotifHabite();
                if (motif is null && n >= 5)
                {
                    motif = string.Create(CultureInfo.InvariantCulture, $"dernière exonération en {m.DerniereAnneeExoneration} : au-delà de la quatrième année du maintien");
                }
            }

            if (motif is not null)
            {
                statuts.Add(Statut(CodesTrace.TfDispositifMaintien, libelle, motif, RefMaintien));
            }
            else if (n <= 2)
            {
                var ligne = m.Origine == OrigineMaintienTaxeFonciere.Art1390 ? "Exonération (art. 1390, II, 1°)" : "Exonération (art. 1391, II, 1°)";
                statuts.Add(Statut(CodesTrace.TfDispositifMaintien, libelle, null, RefMaintien, $"année {n} du maintien : exonération"));
                exoneration = new ExonerationRetenueTaxeFonciere(CodesTrace.TfDispositifMaintien, ligne, RefMaintien);
            }
            else
            {
                var num = n == 3 ? p.MaintienAbattementAnnee3.Valeur : p.MaintienAbattementAnnee4.Valeur;
                var den = p.MaintienDenominateur.Valeur;
                abattement = new AbattementRetenuTaxeFonciere(CodesTrace.TfDispositifMaintien, num, den, n);
                statuts.Add(Statut(
                    CodesTrace.TfDispositifMaintien, libelle, null, RefMaintien,
                    string.Create(CultureInfo.InvariantCulture, $"année {n} du maintien : abattement de {num}/{den} de la base")));
            }
        }

        return new PlanDispositifsTaxeFonciere(statuts, exoneration, abattement, degrevementEligible, (s.QuotePartPourcent ?? 100m) / 100m, date);
    }
}
