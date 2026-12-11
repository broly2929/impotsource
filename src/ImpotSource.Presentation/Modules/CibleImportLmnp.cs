using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ImpotSource.Core;
using ImpotSource.Presentation.Import.Bilan;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Modules;

/// <summary>
/// Le module Location meublée vu comme cible de l'import de la liasse 2033 (J37, étape 2b, D56) et, sans liasse, du bilan d'un cabinet comptable (J40, étape 2, D59). Placé hors de l'espace du module (D40 : un module ne connaît pas l'import), comme l'adaptateur de la coquille.
/// La liasse est établie par entreprise et regroupe tous les logements ; le module travaille par logement : la relecture demande le logement visé et la confirmation « Cette liasse ne concerne que ce logement »,
/// rien n'est jamais réparti. Quatre postes sont applicables (valeur brute du terrain 420 et des constructions 430, cumul du comptable 570, dotation d'une année pleine 522), chacun sous ses conditions ; les
/// autres postes de la liasse sont des contrôles seuls. Sans liasse, trois postes du cabinet sont applicables, toujours « à vérifier » (Terrains et Constructions bruts, dotation aux amortissements), jamais le cumul. Sans logement dans le module,
/// la relecture propose « Nouveau logement » : le logement n'est créé qu'à « Appliquer » (<see cref="AvantEcriture"/>), sans aucune immobilisation. Jamais écrits : la durée, la date de mise en service, les frais d'acquisition, le stock différé, les déficits. Aucune règle fiscale du calcul : seulement
/// l'aiguillage des valeurs lues vers les champs de la saisie.
/// </summary>
internal sealed class CibleImportLmnp(ModuleLmnp module) : ICibleImport
{
    internal const string CodeTerrain = "lmnp.terrain.valeurOrigine";
    internal const string CodeConstruction = "lmnp.construction.valeurOrigine";
    internal const string CodeCumul = "lmnp.bien.cumulComptable";
    internal const string CodeDotation = "lmnp.construction.dotationAnneePleine";

    // Postes du bilan d'un cabinet sans liasse (J40, D59) : champs cibles du descripteur bilan-cabinet-2026.
    internal const string CodeCabinetTerrain = "lmnp.cabinet.terrainBrut";
    internal const string CodeCabinetConstructions = "lmnp.cabinet.constructionsBrut";
    internal const string CodeCabinetDotation = "lmnp.cabinet.dotationAmortissements";

    private ChoixCibleImport? _choix;
    private IReadOnlyDictionary<string, ValeurLue> _valeurs = new Dictionary<string, ValeurLue>();
    private bool _bilan;
    private PeriodeExercice _periode = PeriodeExercice.NonLue;
    private BienSaisie? _nouveau;
    private IReadOnlyDictionary<string, string> _libelles = new Dictionary<string, string>();

    // Création des immobilisations depuis la liasse (J53, étape 2a ; D60 point 5) : brouillons fabriqués à l'ouverture de la relecture, ajoutés au logement seulement à « Appliquer » (AvantEcriture).
    private ImmobilisationSaisie? _brouillonTerrain;
    private ImmobilisationSaisie? _brouillonConstruction;
    private CreationImport? _creationTerrain;
    private CreationImport? _creationConstruction;
    private Func<string, bool> _champRetenu = _ => false;

    public ModuleCible Module => ModuleCible.LocationMeublee;

    public ChoixCibleImport? Choix => _choix;

    public IReadOnlyList<CreationImport> Creations => _creationTerrain is { } t && _creationConstruction is { } k ? [t, k] : [];

    /// <summary>Remarques dépendant de l'état de la relecture, chacune une seule fois et seulement si elle est vraie.</summary>
    public IReadOnlyList<string> Remarques
    {
        get
        {
            var remarques = new List<string>();
            if (RemarqueImmobilisationsVraie())
            {
                remarques.Add(_bilan ? TextesImportLmnp.MotifNouveauLogementBilan : TextesImportLmnp.MotifNouveauLogement);
            }

            if (_creationTerrain?.SeraCreee == true || _creationConstruction?.SeraCreee == true)
            {
                remarques.Add(TextesImportLmnp.EffetImmobilisationsCreees);
            }

            return remarques;
        }
    }

    public IReadOnlyList<string> Rappels => _bilan ? TextesImportLmnp.RappelsBilan(module.Exercice) : TextesImportLmnp.Rappels;

    public IDisposable GrouperModifications() => module.GrouperModifications();

    public void Preparer(DocumentLu document)
    {
        _valeurs = document.Valeurs.ToDictionary(v => v.PosteId, StringComparer.Ordinal);
        _bilan = LectureBilanLmnp.EstDocumentCabinet(document);
        _periode = document.PeriodeCabinet;
        _libelles = document.Descripteur.Postes.ToDictionary(p => p.Id, p => p.LibellePoste, StringComparer.Ordinal);
        var options = module.Biens.Select((b, i) => new OptionCible(LibelleLogement(b, i + 1), b)).ToList();
        NouvelleCibleImport? nouvelle = null;
        _nouveau = null;
        if (options.Count == 0)
        {
            // Aucun logement : « Nouveau logement » (J40, D59). Le bien est fabriqué ici mais n'entre dans le module qu'à « Appliquer » (AvantEcriture) ; le nom est celui de l'utilisateur.
            _nouveau = module.CreerBien();
            var option = new OptionCible(TextesImportLmnp.LibelleNouveauLogement, _nouveau);
            options.Add(option);
            var brouillon = _nouveau;
            nouvelle = new NouvelleCibleImport(option, TextesImportLmnp.LibelleNomNouveauLogement, TextesImportLmnp.PhraseNomNouveauLogement, TextesImportLmnp.PhraseNouveauLogementSansLigne, nom => brouillon.Libelle.Verifier(nom));
        }

        // Présélection : le logement affiché par le module, sinon le seul logement (ou le nouveau logement) ; jamais une confirmation.
        var affiche = module.Parcours is { } parcours ? parcours.LogementAffiche : null;
        var preselection = affiche is not null ? options.FirstOrDefault(o => ReferenceEquals(o.Cle, affiche)) : options.Count == 1 ? options[0] : null;
        _choix = _bilan
            ? new ChoixCibleImport(TextesImportLmnp.TitreChoixLogementBilan, TextesImportLmnp.LibelleConfirmationBilan, TextesImportLmnp.MessageAucunLogement, TextesImportLmnp.MotifChoixAttenduBilan, options, preselection, nouvelle: nouvelle)
            : new ChoixCibleImport(TextesImportLmnp.TitreChoixLogement, TextesImportLmnp.LibelleConfirmation, TextesImportLmnp.MessageAucunLogement, TextesImportLmnp.MotifChoixAttendu, options, preselection, nouvelle: nouvelle);

        // Cases « Créer le terrain » / « Créer la construction » : liasse seulement ; leur état suit le choix du logement (ce gestionnaire est abonné avant celui de la relecture, qui réévalue les lignes ensuite).
        _creationTerrain = _creationConstruction = null;
        _brouillonTerrain = _brouillonConstruction = null;
        if (!_bilan)
        {
            _brouillonTerrain = Brouillon(NatureImmobilisation.Terrain, TextesImportLmnp.LibelleImmobilisationTerrain);
            _brouillonConstruction = Brouillon(NatureImmobilisation.Construction, TextesImportLmnp.LibelleImmobilisationConstructions);
            _creationTerrain = new CreationImport(CreationImport.CodeTerrain, TextesImportLmnp.LibelleCreerTerrain, TextesImportLmnp.PhraseTerrainACompleter, () => _champRetenu(CodeTerrain));
            _creationConstruction = new CreationImport(CreationImport.CodeConstruction, TextesImportLmnp.LibelleCreerConstruction, TextesImportLmnp.PhraseConstructionACompleter, () => _champRetenu(CodeConstruction));
            _choix.Change += ActualiserCreations;
            ActualiserCreations();
        }
    }

    public void LierLignesRetenues(Func<string, bool> champRetenu) => _champRetenu = champRetenu;

    private ImmobilisationSaisie Brouillon(NatureImmobilisation nature, string libelle)
    {
        var immobilisation = module.CreerImmobilisation();
        immobilisation.Libelle.Texte = libelle;
        immobilisation.Nature = nature;
        return immobilisation;
    }

    private BienSaisie? LogementPret()
    {
        var bien = _choix is { Pret: true } choix ? choix.Selection?.Cle as BienSaisie : null;
        return bien is not null && (module.Biens.Contains(bien) || ReferenceEquals(bien, _nouveau)) ? bien : null;
    }

    private bool SansImmobilisation(BienSaisie bien, NatureImmobilisation nature) => ReferenceEquals(bien, _nouveau) || !bien.Immobilisations.Any(i => i.Nature == nature);

    /// <summary>Recalcule les cases : montrées si le logement est prêt et n'a pas cette immobilisation, proposées selon les lignes lues ; décochées dès qu'elles ne sont plus proposées.</summary>
    private void ActualiserCreations()
    {
        if (_creationTerrain is null || _creationConstruction is null)
        {
            return;
        }

        var bien = LogementPret();
        var motifTerrain = MotifTerrainNonCree();
        var motifConstruction = MotifConstructionNonCree();
        _creationTerrain.Definir(bien is not null && SansImmobilisation(bien, NatureImmobilisation.Terrain), motifTerrain is null, motifTerrain ?? string.Empty);
        _creationConstruction.Definir(bien is not null && SansImmobilisation(bien, NatureImmobilisation.Construction), motifConstruction is null, motifConstruction ?? string.Empty);
    }

    private decimal? Lu(string poste) => _valeurs.TryGetValue(poste, out var v) ? v.Valeur : null;

    /// <summary>Terrain créable (fiche du verificateur-fiscal du 2026-12-09, V236) : 420 lu et supérieur à 0, 422 et 424 lus à 0, 510 et 512 lus à 0 (un terrain n'est jamais amorti) ; sinon la raison.</summary>
    private string? MotifTerrainNonCree()
    {
        if (Lu("c-420") is not > 0m)
        {
            return TextesImportLmnp.MotifTerrainValeur;
        }

        var pasNuls = new[] { "422", "424", "510", "512" }.Where(code => !Nul("c-" + code)).ToList();
        return pasNuls.Count > 0 ? TextesImportLmnp.MotifTerrainLignes(pasNuls) : null;
    }

    /// <summary>
    /// Construction créable : 430 lu et supérieur à 0, 432 et 434 lus à 0 (fiche) et, consigne de Broly plus stricte que la fiche (V240), aucune autre ligne d'immobilisation renseignée (amortissements 495, 500, 530, 540, 550, 560 ;
    /// dotations 497, 502, 532, 542, 552, 562 : non nul ou non lu, échec fermé) ; sinon la raison.
    /// </summary>
    private string? MotifConstructionNonCree()
    {
        if (Lu("c-430") is not > 0m)
        {
            return TextesImportLmnp.MotifConstructionValeur;
        }

        var mouvements = new[] { "432", "434" }.Where(code => !Nul("c-" + code)).ToList();
        if (mouvements.Count > 0)
        {
            return TextesImportLmnp.MotifConstructionLignes(mouvements);
        }

        var autres = new[] { "495", "497", "500", "502", "530", "532", "540", "542", "550", "552", "560", "562" }
            .Where(code => !Nul("c-" + code))
            .Select(code => $"{Intitule("c-" + code)} (ligne {code}) {(Lu("c-" + code) is null ? "non lue" : "non nulle")}")
            .ToList();
        return autres.Count > 0 ? TextesImportLmnp.MotifConstructionAutresLignes(autres) : null;
    }

    /// <summary>Intitulé d'une ligne de la 2033-C sans le préfixe du formulaire (« fonds commercial, amortissements au début d'exercice »).</summary>
    private string Intitule(string poste)
    {
        if (!_libelles.TryGetValue(poste, out var libelle))
        {
            return poste;
        }

        var coupure = libelle.IndexOf(" : ", StringComparison.Ordinal);
        return coupure >= 0 ? libelle[(coupure + 3)..] : libelle;
    }

    private CreationImport? CreationPour(NatureImmobilisation nature) => nature == NatureImmobilisation.Terrain ? _creationTerrain : _creationConstruction;

    /// <summary>Vrai tant que la remarque « ajoutez vos immobilisations » reste vraie : nouveau logement prêt, une ligne lue dépend d'une immobilisation absente dont la case n'est pas cochée.</summary>
    private bool RemarqueImmobilisationsVraie()
    {
        if (_choix is not { Pret: true, NouveauChoisi: true })
        {
            return false;
        }

        bool Depend(string code, NatureImmobilisation nature) => _valeurs.Values.Any(v => v.ChampCible == code) && CreationPour(nature) is not { SeraCreee: true };
        return _bilan
            ? Depend(CodeCabinetTerrain, NatureImmobilisation.Terrain) || Depend(CodeCabinetConstructions, NatureImmobilisation.Construction) || Depend(CodeCabinetDotation, NatureImmobilisation.Construction)
            : Depend(CodeTerrain, NatureImmobilisation.Terrain) || Depend(CodeConstruction, NatureImmobilisation.Construction) || Depend(CodeDotation, NatureImmobilisation.Construction);
    }

    /// <summary>
    /// Crée le logement nouveau choisi (J40, D59) puis, depuis J53, les immobilisations dont la case est cochée et dont une valeur va être écrite : appelée par le document du foyer après les confirmations, juste avant l'écriture ;
    /// nom saisi par l'utilisateur, fabriques du bouton « Ajouter un bien » et de l'onglet Logements. Terrain d'abord, construction ensuite. Sans date ni durée : la liasse ne les donne pas.
    /// </summary>
    public void AvantEcriture(IReadOnlyCollection<IChampImport> champsEcrits)
    {
        if (_choix is not { } choix || choix.Selection?.Cle is not BienSaisie bien)
        {
            return;
        }

        if (choix.NouveauChoisi && _nouveau is { } nouveau && !module.Biens.Contains(nouveau))
        {
            nouveau.Libelle.Texte = choix.NomNouveauNettoye;
            module.AjouterBienCree(nouveau);
        }

        if (!module.Biens.Contains(bien))
        {
            return;
        }

        Creer(_creationTerrain, _brouillonTerrain, champsEcrits, bien);
        Creer(_creationConstruction, _brouillonConstruction, champsEcrits, bien);
    }

    private static void Creer(CreationImport? creation, ImmobilisationSaisie? brouillon, IReadOnlyCollection<IChampImport> champsEcrits, BienSaisie bien)
    {
        if (creation is not { Cochee: true } || brouillon is null || bien.Immobilisations.Contains(brouillon))
        {
            return;
        }

        // Créée seulement si sa valeur brute est écrite : la dotation seule ne crée rien (D60 point 5).
        if (champsEcrits.OfType<ChampImportLmnp>().Any(e => ReferenceEquals(e.Champ, brouillon.Valeur)))
        {
            bien.AjouterImmobilisationCreee(brouillon);
        }
    }

    public IChampImport? Resoudre(string code)
    {
        if (_choix is not { } choix)
        {
            return null;
        }

        var (libelle, nature) = code switch
        {
            CodeTerrain or CodeCabinetTerrain => ("Terrain — valeur d'origine", NatureImmobilisation.Terrain),
            CodeConstruction or CodeCabinetConstructions => ("Constructions — valeur d'origine", NatureImmobilisation.Construction),
            CodeCumul => ("Cumul des amortissements du comptable", NatureImmobilisation.Construction),
            CodeDotation or CodeCabinetDotation => ("Constructions — dotation d'une année pleine", NatureImmobilisation.Construction),
            _ => (string.Empty, NatureImmobilisation.Construction),
        };
        if (libelle.Length == 0)
        {
            return null;
        }

        if (choix.MotifNonPret is { } attente)
        {
            return new ChampImportIndisponible(code, libelle, attente);
        }

        if (choix.Selection?.Cle is not BienSaisie bien || !(module.Biens.Contains(bien) || ReferenceEquals(bien, _nouveau)))
        {
            return new ChampImportIndisponible(code, libelle, TextesImportLmnp.MessageAucunLogement);
        }

        var nouveau = ReferenceEquals(bien, _nouveau);
        var suffixe = nouveau ? " (" + TextesImportLmnp.LibelleNouveauLogement.ToLowerInvariant() + ")" : " (" + LibelleLogement(bien, module.Biens.IndexOf(bien) + 1) + ")";
        if (code == CodeCumul)
        {
            return new ChampImportLmnp(code, bien.CumulComptable.Libelle + suffixe, bien.CumulComptable, MotifCumul(bien));
        }

        var candidates = nouveau ? [] : bien.Immobilisations.Where(i => i.Nature == nature).ToList();
        if (candidates.Count == 0)
        {
            return ResoudreImmobilisationAbsente(code, libelle + suffixe, libelle, nature, nouveau);
        }

        if (candidates.Count > 1)
        {
            return new ChampImportIndisponible(code, libelle, TextesImportLmnp.MotifPlusieursImmobilisations(nature));
        }

        var immobilisation = candidates[0];
        if (code == CodeCabinetConstructions)
        {
            return bien.Immobilisations.Any(i => i.Nature == NatureImmobilisation.AgencementsTravaux)
                ? new ChampImportIndisponible(code, libelle, TextesImportLmnp.MotifConstructionsRegroupees)
                : new ChampImportLmnp(code, libelle + suffixe, immobilisation.Valeur, TextesImportLmnp.MotifConstructionsAVerifier, () => immobilisation.DeductionDuree.DefinirImport(ContexteBilan(MotifDotationBilanRefusee(bien, immobilisation), immobilisation)));
        }

        if (code == CodeConstruction)
        {
            // J55 (D74 partie 2) : la valeur brute écrite pose le contexte de la proposition de durée (ou la phrase du cas si la dotation n'est pas proposable).
            return new ChampImportLmnp(code, libelle + suffixe, immobilisation.Valeur, apresEcriture: () => immobilisation.DeductionDuree.DefinirImport(ContexteLiasse(MotifDotationRefusee(immobilisation))));
        }

        if (code is not (CodeDotation or CodeCabinetDotation))
        {
            return new ChampImportLmnp(code, libelle + suffixe, immobilisation.Valeur);
        }

        var refus = code == CodeCabinetDotation ? MotifDotationBilanRefusee(bien, immobilisation) : MotifDotationRefusee(immobilisation);
        if (refus is not null)
        {
            return new ChampImportIndisponible(code, libelle, refus);
        }

        var zone = immobilisation.DeductionDuree;
        if (code == CodeCabinetDotation)
        {
            return new ChampImportLmnp(code, libelle + suffixe, zone.Dotation, TextesImportLmnp.MotifDotationBilan, () => zone.Ouverte = true);
        }

        // 520 > 0 établit l'année pleine aussi bien qu'une date au plus tard au 01/01 : la ligne est cochée d'office, même sans date (D74 partie 2). Seule une contradiction (date postérieure au 01/01 alors que 520 > 0) la laisse non cochée.
        var contradiction = immobilisation.MiseEnService.Date is { } miseEnService && miseEnService > new DateOnly(module.Exercice, 1, 1);
        var motif = contradiction ? TextesImportLmnp.MotifDotationContradiction : immobilisation.MiseEnService.Date is null ? TextesImportLmnp.MotifDotationSansDate : TextesImportLmnp.MotifDotationAnneePleine;
        return new ChampImportLmnp(code, libelle + suffixe, zone.Dotation, motif, () => zone.Ouverte = true, nonCocheeParDefaut: contradiction);
    }

    /// <summary>
    /// Ligne dont l'immobilisation n'existe pas dans le logement (J53, étape 2a) : si la case de création est cochée, le champ est celui du brouillon (créé à « Appliquer ») ; sinon la ligne est non cochable avec un motif court
    /// (la remarque longue n'est affichée qu'une fois, voir <see cref="Remarques"/>). Une nature n'est jamais devinée : aucune création sans la case.
    /// </summary>
    private IChampImport ResoudreImmobilisationAbsente(string code, string libelleChamp, string libelle, NatureImmobilisation nature, bool nouveau)
    {
        var creation = CreationPour(nature);
        if (creation is not { Cochee: true })
        {
            return new ChampImportIndisponible(code, libelle, TextesImportLmnp.MotifImmobilisationAbsente(nature, nouveau, creation is { Proposee: true } ? creation.Libelle : null));
        }

        var brouillon = nature == NatureImmobilisation.Terrain ? _brouillonTerrain! : _brouillonConstruction!;
        if (code is not CodeDotation)
        {
            return code == CodeConstruction
                ? new ChampImportLmnp(code, libelleChamp + TextesImportLmnp.SuffixeACreer, brouillon.Valeur, apresEcriture: () => brouillon.DeductionDuree.DefinirImport(ContexteLiasse(MotifDotationCreeeRefusee())))
                : new ChampImportLmnp(code, libelleChamp + TextesImportLmnp.SuffixeACreer, brouillon.Valeur);
        }

        if (!_champRetenu(CodeConstruction))
        {
            return new ChampImportIndisponible(code, libelle, TextesImportLmnp.MotifDotationSansValeurBrute);
        }

        if (MotifDotationCreeeRefusee() is { } refus)
        {
            return new ChampImportIndisponible(code, libelle, refus);
        }

        var zone = brouillon.DeductionDuree;
        return new ChampImportLmnp(code, libelleChamp + TextesImportLmnp.SuffixeACreer, zone.Dotation, TextesImportLmnp.MotifDotationCreee, () => zone.Ouverte = true);
    }

    /// <summary>
    /// Dotation 522 d'une construction créée : même règle que pour une construction existante, la date de mise en service n'étant connue ni de l'une ni de l'autre pour décider (D74 partie 2, fiche du verificateur-fiscal du 2026-12-10) ;
    /// aucun cumul de « Je n'ai pas la durée » n'existe sur une construction créée. Null si elle peut être proposée.
    /// </summary>
    private string? MotifDotationCreeeRefusee() => MotifDureeNonProposable();

    /// <summary>
    /// Règle de la durée proposable depuis la 2033-C sans la date de mise en service (BOI-BIC-AMT-20-10 § 220 à 250 ; fiche du 2026-12-10), selon des lignes lues : 520 &gt; 0 (amortissement commencé avant l'exercice : dotation d'année pleine) ;
    /// 522 &gt; 0 ; 432, 434 et 524 lus à 0 ; 526 &lt; 436 (pas la dernière année) ; terrain séparé et non amorti (420 &gt; 0, 510 et 512 nuls). Une ligne de terrain non lue n'est jamais un blocage : c'est une réserve
    /// (<see cref="ReservesLiasse"/>). Aucune date n'est exigée. Retourne la phrase du cas, ou null si la durée peut être proposée.
    /// </summary>
    private string? MotifDureeNonProposable()
    {
        // Une ligne NON LUE (différente d'une ligne lue à une valeur qui refuse) a sa phrase propre : le refus est le même, seule la raison change.
        if (NonLue("520") is { } nonLue520)
        {
            return nonLue520;
        }

        if (Lu("c-520") is not > 0m)
        {
            return TextesImportLmnp.RefusDureeSansAmortissementInitial;
        }

        if (NonLue("522") is { } nonLue522)
        {
            return nonLue522;
        }

        if (Lu("c-522") is not > 0m)
        {
            return TextesImportLmnp.RefusDureeDotationNulle;
        }

        if (new[] { "432", "434", "524", "526", "436" }.Select(NonLue).FirstOrDefault(m => m is not null) is { } nonLue)
        {
            return nonLue;
        }

        if (!Nul("c-432") || !Nul("c-434") || !Nul("c-524"))
        {
            return TextesImportLmnp.RefusDureeMouvement;
        }

        if (Lu("c-526")!.Value >= Lu("c-436")!.Value)
        {
            return TextesImportLmnp.RefusDureeEntierementAmortie;
        }

        var terrainNonSepare = Lu("c-420") is <= 0m || new[] { "c-510", "c-512" }.Any(poste => Lu(poste) is { } amorti && amorti != 0m);
        return terrainNonSepare ? TextesImportLmnp.RefusDureeTerrain : null;
    }

    /// <summary>Phrase fixe, sans montant, d'une ligne de la liasse qui n'a pas été lue ; null si elle est lue.</summary>
    private string? NonLue(string ligne) => Lu("c-" + ligne) is null ? TextesImportLmnp.RefusDureeLigneNonLue(ligne) : null;

    /// <summary>Contexte de la proposition de durée après l'import d'une liasse : réserves sur les composants, la durée de l'exercice, la réévaluation et, si une ligne de terrain n'est pas lue, le terrain.</summary>
    private ImportDuree ContexteLiasse(string? refus)
    {
        var reserves = new List<string> { TextesImportLmnp.ReserveDureeLiasse };
        if (new[] { "c-420", "c-510", "c-512" }.Any(poste => Lu(poste) is null))
        {
            reserves.Add(TextesImportLmnp.ReserveDureeTerrain);
        }

        return new ImportDuree(TextesImportLmnp.RubriquesDureeLiasse, module.Exercice, Lu("c-520") is > 0m, reserves, refus);
    }

    /// <summary>Contexte de la proposition de durée après l'import d'un bilan de cabinet (la date de mise en service reste exigée : le bilan ne donne pas l'amortissement du début d'exercice).</summary>
    private ImportDuree ContexteBilan(string? refus, ImmobilisationSaisie construction)
    {
        // La phrase « saisissez d'abord la date… » ne vaut que si l'absence de date est la SEULE cause du refus (la dotation, indisponible, ne se rend disponible qu'à un nouvel import).
        var dateSeuleCause = refus is not null && construction.MiseEnService.Date is null && refus == MotifMiseEnService(construction);
        return new(TextesImportLmnp.RubriquesDureeBilan, module.Exercice, false, [TextesImportLmnp.ReserveDureeBilan], dateSeuleCause ? TextesImportLmnp.PhraseBilanSansDate : refus);
    }

    private static string LibelleLogement(BienSaisie bien, int rang)
    {
        var nom = bien.Libelle.Texte.Trim();
        return rang.ToString(CultureInfo.InvariantCulture) + " — " + (nom.Length == 0 ? "Logement sans nom" : nom);
    }

    private bool NonNul(string poste) => _valeurs.TryGetValue(poste, out var v) && v.Valeur is { } valeur && valeur != 0m;

    private bool Nul(string poste) => _valeurs.TryGetValue(poste, out var v) && v.Valeur is 0m;

    /// <summary>Réserve sur le cumul (570, total du cadre II, lecture V-J) : amortissement de terrain lu (V-C) ou d'autres immobilisations lues alors que le logement n'a qu'un terrain et une construction.</summary>
    private string? MotifCumul(BienSaisie bien)
    {
        var motifs = new List<string>();
        var terrain = new[] { ("510", "c-510"), ("512", "c-512") }.Where(c => NonNul(c.Item2)).Select(c => c.Item1).ToList();
        if (terrain.Count > 0)
        {
            motifs.Add($"Le total comprend un amortissement de terrain (ligne {string.Join(" et ", terrain)} non nulle) : le module n'amortit jamais un terrain, le cumul comparé est à examiner.");
        }

        if (bien.Immobilisations.All(i => i.Nature is NatureImmobilisation.Terrain or NatureImmobilisation.Construction))
        {
            var autres = new[] { ("495", "c-495"), ("500", "c-500"), ("530", "c-530"), ("540", "c-540"), ("550", "c-550"), ("560", "c-560") }.Where(c => NonNul(c.Item2)).Select(c => c.Item1).ToList();
            if (autres.Count > 0)
            {
                motifs.Add($"Ligne {string.Join(" et ", autres)} non nulle alors que le logement n'a qu'un terrain et une construction : le total comprend d'autres immobilisations, le cumul comparé est à examiner.");
            }
        }

        // Échec fermé : une ligne d'amortissement qui n'a pas pu être lue (ambiguë, illisible, non trouvée) peut être non nulle ; le total n'est alors pas garanti.
        var illisibles = new[] { "495", "500", "510", "512", "530", "540", "550", "560" }.Where(c => !_valeurs.TryGetValue("c-" + c, out var v) || v.Valeur is null).ToList();
        if (illisibles.Count > 0)
        {
            motifs.Add($"Cumul à vérifier : amortissement d'une autre ligne illisible : vérifiez le cumul (ligne {string.Join(", ", illisibles)} non lue).");
        }

        return motifs.Count == 0 ? null : string.Join(" ", motifs);
    }

    /// <summary>
    /// Conditions de la dotation d'une année pleine (522) d'une construction existante : la règle commune de la 2033-C (<see cref="MotifDureeNonProposable"/>, J55, D74 partie 2) sans exiger la date de mise en service,
    /// puis aucun des deux cumuls de « Je n'ai pas la durée » saisi ; null si elle peut être proposée.
    /// </summary>
    private string? MotifDotationRefusee(ImmobilisationSaisie construction) => MotifDureeNonProposable() ?? MotifCumulsSaisis(construction);

    /// <summary>
    /// Conditions de la dotation du bilan d'un cabinet (J40, D59) : exercice civil de douze mois lu sur la page de garde, mise en service au plus tard le 1er janvier, une seule immobilisation amortissable (la ligne du bilan porte sur
    /// toutes), aucun des deux cumuls saisi ; null si elle peut être proposée.
    /// </summary>
    private string? MotifDotationBilanRefusee(BienSaisie bien, ImmobilisationSaisie construction)
    {
        if (_periode != PeriodeExercice.CivileDouzeMois)
        {
            return TextesImportLmnp.MotifDotationPeriode(module.Exercice);
        }

        // La date vient en dernier : toute autre cause garde sa propre phrase, avec ou sans date (D74 partie 2, retouche après la revue).
        if (bien.Immobilisations.Count(i => i.Nature != NatureImmobilisation.Terrain) != 1)
        {
            return TextesImportLmnp.MotifDotationPlusieursAmortissables;
        }

        return MotifCumulsSaisis(construction) ?? MotifMiseEnService(construction);
    }

    private string? MotifMiseEnService(ImmobilisationSaisie construction)
    {
        var debut = new DateOnly(module.Exercice, 1, 1);
        if (construction.MiseEnService.Date is not { } miseEnService || miseEnService > debut)
        {
            return "Dotation non proposée : la mise en service de la construction n'est pas saisie ou est postérieure au " + debut.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)
                + ", la dotation de l'exercice n'est pas celle d'une année pleine.";
        }

        return null;
    }

    private static string? MotifCumulsSaisis(ImmobilisationSaisie construction)
    {
        if (!construction.DeductionDuree.CumulPremiereAnnee.EstVide || !construction.DeductionDuree.CumulAnneeSuivante.EstVide)
        {
            return "Dotation non proposée : les deux cumuls de « Je n'ai pas la durée » sont saisis (une seule méthode à la fois).";
        }

        return null;
    }
}
