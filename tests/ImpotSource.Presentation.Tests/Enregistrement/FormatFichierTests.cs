using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using ImpotSource.Presentation.Enregistrement;

namespace ImpotSource.Presentation.Tests.Enregistrement;

public class FormatFichierTests
{
    private const string MotDePasse = "correct cheval pile";
    private static readonly byte[] Contenu = "{\"contenu\":1,\"millesime\":2025,\"champs\":{\"1AJ\":\"30000\"}}"u8.ToArray();

    internal static FichierOuvert Ouvrir(byte[] fichier, IProtectionCompte compte, string? motDePasse = null)
    {
        var entete = FormatFichier.Analyser(fichier);
        return entete.Mode == ModeProtection.CompteWindows
            ? FormatFichier.Ouvrir(entete, compte)
            : FormatFichier.Ouvrir(entete, motDePasse ?? throw new InvalidOperationException("mot de passe attendu"));
    }

    private static EnregistrementException Echec(Action action) => Assert.Throws<EnregistrementException>(action);

    // --- Mode 1 : compte ---------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Mode_1_disposition_octet_par_octet_et_dechiffrement_independant()
    {
        var compte = new CompteSimule("alice");
        var fichier = FormatFichier.Ecrire(Contenu, ProtectionDocument.Compte(), compte);

        Assert.Equal("IMPOTSRC"u8.ToArray(), fichier[..8]);
        Assert.Equal(1, BinaryPrimitives.ReadUInt16LittleEndian(fichier.AsSpan(8, 2)));
        Assert.Equal(1, fichier[10]);
        var longueur = (int)BinaryPrimitives.ReadUInt32LittleEndian(fichier.AsSpan(11, 4));
        Assert.InRange(longueur, 1, 4096);
        var blob = fichier[15..(15 + longueur)];
        var finEntete = 15 + longueur;
        Assert.Equal(finEntete + 12 + 16 + Contenu.Length, fichier.Length);

        // Déchiffrement indépendant : clé = Deproteger(blob), donnée associée = en-tête entier (octets 0 à finEntete).
        var cle = compte.Deproteger(blob);
        Assert.Equal(32, cle.Length);
        var clair = new byte[Contenu.Length];
        using var aes = new AesGcm(cle, 16);
        aes.Decrypt(fichier.AsSpan(finEntete, 12), fichier.AsSpan(finEntete + 28), fichier.AsSpan(finEntete + 12, 16), clair, fichier.AsSpan(0, finEntete));
        Assert.Equal(Contenu, clair);
    }

    [Fact]
    public void Mode_1_aller_retour_et_nouvelle_cle_a_chaque_enregistrement()
    {
        var compte = new CompteSimule("alice");
        var a = FormatFichier.Ecrire(Contenu, ProtectionDocument.Compte(), compte);
        var b = FormatFichier.Ecrire(Contenu, ProtectionDocument.Compte(), compte);

        var ouvert = Ouvrir(a, compte);
        Assert.Equal(Contenu, ouvert.Contenu);
        Assert.Equal(ModeProtection.CompteWindows, ouvert.Protection.Mode);
        Assert.Equal(Contenu, Ouvrir(b, compte).Contenu);
        Assert.NotEqual(a, b);
        Assert.NotEqual(a[15..], b[15..]);
    }

    [Fact]
    public void Contenu_vide_et_volumineux_font_l_aller_retour()
    {
        var compte = new CompteSimule("alice");
        Assert.Empty(Ouvrir(FormatFichier.Ecrire([], ProtectionDocument.Compte(), compte), compte).Contenu);
        var gros = new byte[1_000_000];
        RandomNumberGenerator.Fill(gros);
        Assert.Equal(gros, Ouvrir(FormatFichier.Ecrire(gros, ProtectionDocument.Compte(), compte), compte).Contenu);
    }

    [Fact]
    public void Fichier_d_un_autre_compte_donne_protection_du_compte_indisponible()
    {
        var fichier = FormatFichier.Ecrire(Contenu, ProtectionDocument.Compte(), new CompteSimule("alice"));
        var e = Echec(() => Ouvrir(fichier, new CompteSimule("bob")));
        Assert.Equal(MotifErreur.ProtectionCompteIndisponible, e.Motif);
        Assert.Contains("compte", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Ecriture_refusee_si_la_protection_du_compte_echoue_ou_rend_un_blob_hors_bornes()
    {
        var e = Echec(() => FormatFichier.Ecrire(Contenu, ProtectionDocument.Compte(), new ProtectionQuiEchoue()));
        Assert.Equal(MotifErreur.ProtectionCompteIndisponible, e.Motif);
        Assert.Equal(MotifErreur.ProtectionCompteIndisponible, Echec(() => FormatFichier.Ecrire(Contenu, ProtectionDocument.Compte(), new ProtectionBlob(0))).Motif);
        Assert.Equal(MotifErreur.ProtectionCompteIndisponible, Echec(() => FormatFichier.Ecrire(Contenu, ProtectionDocument.Compte(), new ProtectionBlob(4097))).Motif);
        // 4096 est la borne admise.
        var compte = new ProtectionBlob(4096);
        Assert.Equal(Contenu, Ouvrir(FormatFichier.Ecrire(Contenu, ProtectionDocument.Compte(), compte), compte).Contenu);
    }

    private sealed class ProtectionQuiEchoue : IProtectionCompte
    {
        public byte[] Proteger(byte[] donnees) => throw new CryptographicException("indisponible");

        public byte[] Deproteger(byte[] donnees) => throw new CryptographicException("indisponible");
    }

    /// <summary>Blob de taille imposée : la clé est placée en tête, le reste est du remplissage.</summary>
    private sealed class ProtectionBlob(int taille) : IProtectionCompte
    {
        public byte[] Proteger(byte[] donnees) => taille == 0 ? [] : donnees.Concat(new byte[Math.Max(0, taille - donnees.Length)]).Take(taille).ToArray();

        public byte[] Deproteger(byte[] donnees) => donnees[..32];
    }

    [Theory]
    [InlineData(typeof(PlatformNotSupportedException))]
    [InlineData(typeof(NotSupportedException))]
    public void Ecriture_mode_1_traduit_les_exceptions_de_plateforme_de_la_protection_du_compte(Type type)
    {
        var e = Echec(() => FormatFichier.Ecrire(Contenu, ProtectionDocument.Compte(), new ProtectionQuiLeve(type)));
        Assert.Equal(MotifErreur.ProtectionCompteIndisponible, e.Motif);
        Assert.Contains("compte", e.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(typeof(PlatformNotSupportedException))]
    [InlineData(typeof(NotSupportedException))]
    public void Ouverture_mode_1_traduit_les_exceptions_de_plateforme_de_la_protection_du_compte(Type type)
    {
        var fichier = FormatFichier.Ecrire(Contenu, ProtectionDocument.Compte(), new CompteSimule("alice"));
        var e = Echec(() => Ouvrir(fichier, new ProtectionQuiLeve(type)));
        Assert.Equal(MotifErreur.ProtectionCompteIndisponible, e.Motif);
    }

    [Fact]
    public void Ecriture_mode_1_efface_la_cle_de_contenu_si_la_protection_echoue_ou_si_le_blob_est_refuse()
    {
        var echec = new ProtectionQuiCapture(() => throw new CryptographicException("indisponible"));
        Echec(() => FormatFichier.Ecrire(Contenu, ProtectionDocument.Compte(), echec));
        Assert.Equal(32, echec.Cle!.Length);
        Assert.All(echec.Cle, o => Assert.Equal(0, o));

        var plateforme = new ProtectionQuiCapture(() => throw new PlatformNotSupportedException("indisponible"));
        Echec(() => FormatFichier.Ecrire(Contenu, ProtectionDocument.Compte(), plateforme));
        Assert.All(plateforme.Cle!, o => Assert.Equal(0, o));

        var vide = new ProtectionQuiCapture(() => []);
        Echec(() => FormatFichier.Ecrire(Contenu, ProtectionDocument.Compte(), vide));
        Assert.All(vide.Cle!, o => Assert.Equal(0, o));

        var trop = new ProtectionQuiCapture(() => new byte[4097]);
        Echec(() => FormatFichier.Ecrire(Contenu, ProtectionDocument.Compte(), trop));
        Assert.All(trop.Cle!, o => Assert.Equal(0, o));
    }

    [Fact]
    public void Effacer_met_a_zero_la_cle_la_protection_en_mode_mot_de_passe()
    {
        var protection = ProtectionDocument.DepuisMotDePasse(MotDePasse);
        var champ = typeof(ProtectionDocument).GetField("_cle", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        var cle = (byte[])champ.GetValue(protection)!;
        Assert.Contains(cle, o => o != 0);

        protection.Effacer();

        Assert.All(cle, o => Assert.Equal(0, o));

        // Mode compte : aucune clé, effacer ne fait rien et ne lève rien.
        var compte = ProtectionDocument.Compte();
        var exception = Record.Exception(compte.Effacer);
        Assert.Null(exception);
        Assert.Equal(ModeProtection.CompteWindows, compte.Mode);
    }

    private sealed class ProtectionQuiLeve(Type type) : IProtectionCompte
    {
        public byte[] Proteger(byte[] donnees) => throw (Exception)Activator.CreateInstance(type, "indisponible")!;

        public byte[] Deproteger(byte[] donnees) => throw (Exception)Activator.CreateInstance(type, "indisponible")!;
    }

    /// <summary>Conserve la référence de la clé reçue pour vérifier qu'elle est effacée ; la réponse de Proteger est scriptée.</summary>
    private sealed class ProtectionQuiCapture(Func<byte[]> reponse) : IProtectionCompte
    {
        public byte[]? Cle { get; private set; }

        public byte[] Proteger(byte[] donnees)
        {
            Cle = donnees;
            return reponse();
        }

        public byte[] Deproteger(byte[] donnees) => throw new CryptographicException("non utilisé");
    }

    // --- Mode 2 : mot de passe ---------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Mode_2_disposition_PBKDF2_HKDF_et_dechiffrement_independant()
    {
        var protection = ProtectionDocument.DepuisMotDePasse(MotDePasse);
        var fichier = FormatFichier.Ecrire(Contenu, protection, new CompteSimule("alice"));

        Assert.Equal("IMPOTSRC"u8.ToArray(), fichier[..8]);
        Assert.Equal(1, BinaryPrimitives.ReadUInt16LittleEndian(fichier.AsSpan(8, 2)));
        Assert.Equal(2, fichier[10]);
        Assert.Equal(59 + 12 + 16 + Contenu.Length, fichier.Length);
        var sel = fichier[11..27];
        var verificateur = fichier[27..59];

        // Dérivation indépendante, 600 000 itérations fixées par la version 1.
        var maitresse = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(MotDePasse), sel, 600_000, HashAlgorithmName.SHA256, 32);
        Assert.Equal(HKDF.Expand(HashAlgorithmName.SHA256, maitresse, 32, "ImpotSource v1 verificateur"u8.ToArray()), verificateur);
        var cle = HKDF.Expand(HashAlgorithmName.SHA256, maitresse, 32, "ImpotSource v1 cle"u8.ToArray());
        var clair = new byte[Contenu.Length];
        using var aes = new AesGcm(cle, 16);
        aes.Decrypt(fichier.AsSpan(59, 12), fichier.AsSpan(59 + 28), fichier.AsSpan(59 + 12, 16), clair, fichier.AsSpan(0, 59));
        Assert.Equal(Contenu, clair);
    }

    [Fact]
    public void Mode_2_aller_retour_reutilisation_de_la_protection_sans_mot_de_passe_et_nonce_neuf()
    {
        var compte = new CompteSimule("alice");
        var protection = ProtectionDocument.DepuisMotDePasse(MotDePasse);
        var a = FormatFichier.Ecrire(Contenu, protection, compte);
        var b = FormatFichier.Ecrire(Contenu, protection, compte);

        // Même sel, même vérificateur, nonce différent.
        Assert.Equal(a[..59], b[..59]);
        Assert.NotEqual(a[59..71], b[59..71]);
        Assert.Equal(0, compte.Appels);

        var ouvert = Ouvrir(a, new CompteSimule("bob"), MotDePasse);
        Assert.Equal(Contenu, ouvert.Contenu);
        Assert.Equal(ModeProtection.MotDePasse, ouvert.Protection.Mode);
        // La protection rendue par l'ouverture permet d'enregistrer sans redemander le mot de passe, et le résultat s'ouvre avec le mot de passe d'origine.
        var c = FormatFichier.Ecrire(Contenu, ouvert.Protection, compte);
        Assert.Equal(a[..59], c[..59]);
        Assert.Equal(Contenu, Ouvrir(c, compte, MotDePasse).Contenu);
    }

    [Fact]
    public void Mode_2_le_mot_de_passe_est_normalise_NFC()
    {
        var compose = "caf\u00E9-secret";
        var decompose = "cafe\u0301-secret";
        Assert.NotEqual(compose, decompose);
        Assert.Equal(compose.Normalize(System.Text.NormalizationForm.FormC), decompose.Normalize(System.Text.NormalizationForm.FormC));
        var fichier = FormatFichier.Ecrire(Contenu, ProtectionDocument.DepuisMotDePasse(compose), new CompteSimule("alice"));
        Assert.Equal(Contenu, Ouvrir(fichier, new CompteSimule("alice"), decompose).Contenu);
    }

    [Fact]
    public void Mode_2_mauvais_mot_de_passe_donne_mot_de_passe_incorrect()
    {
        var fichier = FormatFichier.Ecrire(Contenu, ProtectionDocument.DepuisMotDePasse(MotDePasse), new CompteSimule("alice"));
        var e = Echec(() => Ouvrir(fichier, new CompteSimule("alice"), "mauvais mot de passe"));
        Assert.Equal(MotifErreur.MotDePasseIncorrect, e.Motif);
        Assert.StartsWith("Mot de passe incorrect", e.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("1234567")]
    public void Mot_de_passe_de_moins_de_8_caracteres_refuse_a_l_enregistrement(string motDePasse)
    {
        Assert.Equal(MotifErreur.MotDePasseTropCourt, Echec(() => ProtectionDocument.DepuisMotDePasse(motDePasse)).Motif);
    }

    private const string SubstitutIsole = "\uD800abcdefg";

    [Fact]
    public void Mot_de_passe_avec_un_substitut_Unicode_isole_est_refuse_a_l_enregistrement_avec_un_motif_dedie()
    {
        var e = Echec(() => ProtectionDocument.DepuisMotDePasse(SubstitutIsole));
        Assert.Equal(MotifErreur.MotDePasseCaractereInvalide, e.Motif);
        Assert.Equal("Le mot de passe contient un caractère non valide.", e.Message);
    }

    [Fact]
    public void Mot_de_passe_avec_un_substitut_Unicode_isole_a_l_ouverture_donne_mot_de_passe_incorrect()
    {
        var fichier = FormatFichier.Ecrire(Contenu, ProtectionDocument.DepuisMotDePasse(MotDePasse), new CompteSimule("alice"));
        var e = Echec(() => Ouvrir(fichier, new CompteSimule("alice"), SubstitutIsole));
        Assert.Equal(MotifErreur.MotDePasseIncorrect, e.Motif);
    }

    [Fact]
    public void Mot_de_passe_de_8_caracteres_est_admis_et_compte_en_caracteres_non_en_octets()
    {
        // « é » vaut deux octets UTF-8 mais un caractère : 7 caractères restent refusés.
        Assert.Equal(MotifErreur.MotDePasseTropCourt, Echec(() => ProtectionDocument.DepuisMotDePasse("ééééééé")).Motif);
        Assert.Equal(ModeProtection.MotDePasse, ProtectionDocument.DepuisMotDePasse("12345678").Mode);
    }

    // --- Version, mode, format ---------------------------------------------------------------------------------------------------------------------------------

    private static byte[] FichierMode1() => FormatFichier.Ecrire(Contenu, ProtectionDocument.Compte(), new CompteSimule("alice"));

    private static byte[] FichierMode2() => FormatFichier.Ecrire(Contenu, ProtectionDocument.DepuisMotDePasse(MotDePasse), new CompteSimule("alice"));

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(65535)]
    public void Version_de_format_inconnue(int version)
    {
        var fichier = FichierMode1();
        BinaryPrimitives.WriteUInt16LittleEndian(fichier.AsSpan(8, 2), (ushort)version);
        var e = Echec(() => Ouvrir(fichier, new CompteSimule("alice")));
        Assert.Equal(MotifErreur.VersionFormatInconnue, e.Motif);
        Assert.Contains($"version {version} non prise en charge, version maximale 1", e.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(255)]
    public void Mode_de_protection_inconnu(int mode)
    {
        var fichier = FichierMode1();
        fichier[10] = (byte)mode;
        Assert.Equal(MotifErreur.ModeProtectionInconnu, Echec(() => FormatFichier.Analyser(fichier)).Motif);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(10)]
    public void Fichier_trop_court_pour_l_en_tete_donne_format_non_reconnu(int taille)
    {
        Assert.Equal(MotifErreur.FormatNonReconnu, Echec(() => FormatFichier.Analyser(FichierMode1()[..taille])).Motif);
    }

    [Fact]
    public void Fichier_sans_la_magie_donne_format_non_reconnu()
    {
        Assert.Equal(MotifErreur.FormatNonReconnu, Echec(() => FormatFichier.Analyser(Encoding.ASCII.GetBytes("Ceci n'est pas un dossier ImpotSource, mais un texte assez long."))).Motif);
    }

    // --- Falsification : chaque zone, troncature, ajout ---------------------------------------------------------------------------------------------------------

    public static TheoryData<int, int, string, string> ZonesMode1 => new()
    {
        // zone, décalage, nom, motif attendu (nom de MotifErreur)
        { 0, 0, "magie (premier octet)", nameof(MotifErreur.FormatNonReconnu) },
        { 0, 7, "magie (dernier octet)", nameof(MotifErreur.FormatNonReconnu) },
        { 8, 0, "version (octet bas)", nameof(MotifErreur.VersionFormatInconnue) },
        { 9, 0, "version (octet haut)", nameof(MotifErreur.VersionFormatInconnue) },
        { 10, 0, "mode", nameof(MotifErreur.ModeProtectionInconnu) },
        { 13, 0, "longueur du blob (octet haut : hors bornes)", nameof(MotifErreur.FichierCorrompu) },
        { 15, 0, "blob (premier octet)", nameof(MotifErreur.ProtectionCompteIndisponible) },
        { 20, 0, "blob (milieu)", nameof(MotifErreur.ProtectionCompteIndisponible) },
        { -1, 0, "nonce (premier octet)", nameof(MotifErreur.FichierCorrompu) },
        { -1, 11, "nonce (dernier octet)", nameof(MotifErreur.FichierCorrompu) },
        { -2, 0, "étiquette (premier octet)", nameof(MotifErreur.FichierCorrompu) },
        { -2, 15, "étiquette (dernier octet)", nameof(MotifErreur.FichierCorrompu) },
        { -3, 0, "chiffré (premier octet)", nameof(MotifErreur.FichierCorrompu) },
        { -3, 5, "chiffré (milieu)", nameof(MotifErreur.FichierCorrompu) },
    };

    /// <summary>Convertit une zone relative (négative : -1 nonce, -2 étiquette, -3 chiffré ; positive : décalage absolu) en indice d'octet pour un fichier de mode 1.</summary>
    private static int Indice(byte[] fichier, int zone, int decalage)
    {
        var finEntete = fichier[10] == 1 ? 15 + (int)BinaryPrimitives.ReadUInt32LittleEndian(fichier.AsSpan(11, 4)) : 59;
        return zone switch
        {
            -1 => finEntete + decalage,
            -2 => finEntete + 12 + decalage,
            -3 => finEntete + 28 + decalage,
            _ => zone + decalage,
        };
    }

    [Theory]
    [MemberData(nameof(ZonesMode1))]
    public void Mode_1_un_octet_modifie_dans_chaque_zone_est_detecte(int zone, int decalage, string nom, string motifAttendu)
    {
        var fichier = FichierMode1();
        fichier[Indice(fichier, zone, decalage)] ^= 0x01;
        var e = Echec(() => Ouvrir(fichier, new CompteSimule("alice")));
        Assert.True(motifAttendu == e.Motif.ToString(), $"{nom} : attendu {motifAttendu}, obtenu {e.Motif}");
    }

    [Fact]
    public void Mode_1_octet_bas_de_la_longueur_du_blob_est_detecte()
    {
        // La longueur décalée fait lire un blob tronqué ou allongé : le compte le refuse, ou les longueurs sont incohérentes.
        var fichier = FichierMode1();
        fichier[11] ^= 0x01;
        var e = Echec(() => Ouvrir(fichier, new CompteSimule("alice")));
        Assert.Contains(e.Motif, new[] { MotifErreur.ProtectionCompteIndisponible, MotifErreur.FichierCorrompu });
    }

    public static TheoryData<int, int, string, string> ZonesMode2 => new()
    {
        { 0, 3, "magie", nameof(MotifErreur.FormatNonReconnu) },
        { 8, 0, "version", nameof(MotifErreur.VersionFormatInconnue) },
        { 10, 0, "mode", nameof(MotifErreur.ModeProtectionInconnu) },
        { 11, 0, "sel (premier octet) : signalé comme mot de passe incorrect (limite admise D28)", nameof(MotifErreur.MotDePasseIncorrect) },
        { 26, 0, "sel (dernier octet)", nameof(MotifErreur.MotDePasseIncorrect) },
        { 27, 0, "vérificateur (premier octet)", nameof(MotifErreur.MotDePasseIncorrect) },
        { 58, 0, "vérificateur (dernier octet)", nameof(MotifErreur.MotDePasseIncorrect) },
        { -1, 0, "nonce", nameof(MotifErreur.FichierCorrompu) },
        { -2, 7, "étiquette", nameof(MotifErreur.FichierCorrompu) },
        { -3, 0, "chiffré", nameof(MotifErreur.FichierCorrompu) },
        { -3, 9, "chiffré (milieu)", nameof(MotifErreur.FichierCorrompu) },
    };

    [Theory]
    [MemberData(nameof(ZonesMode2))]
    public void Mode_2_un_octet_modifie_dans_chaque_zone_est_detecte(int zone, int decalage, string nom, string motifAttendu)
    {
        var fichier = FichierMode2Partage;
        var copie = (byte[])fichier.Clone();
        copie[Indice(copie, zone, decalage)] ^= 0x01;
        var e = Echec(() => Ouvrir(copie, new CompteSimule("alice"), MotDePasse));
        Assert.True(motifAttendu == e.Motif.ToString(), $"{nom} : attendu {motifAttendu}, obtenu {e.Motif}");
    }

    /// <summary>Un seul fichier de mode 2 pour toutes les falsifications (PBKDF2 est lent).</summary>
    private static readonly byte[] FichierMode2Partage = FichierMode2();

    [Fact]
    public void Troncature_a_toute_longueur_est_detectee_mode_1()
    {
        var compte = new CompteSimule("alice");
        var fichier = FichierMode1();
        for (var taille = 0; taille < fichier.Length; taille++)
        {
            var e = Echec(() => Ouvrir(fichier[..taille], compte));
            var attendus = taille < 11 ? new[] { MotifErreur.FormatNonReconnu } : new[] { MotifErreur.FichierCorrompu, MotifErreur.ProtectionCompteIndisponible };
            Assert.True(attendus.Contains(e.Motif), $"taille {taille} : {e.Motif}");
        }
    }

    [Fact]
    public void Troncature_et_ajout_mode_2_sont_detectes()
    {
        var fichier = FichierMode2Partage;
        // Avant 87 octets (en-tête 59 + nonce 12 + étiquette 16) les longueurs sont incohérentes : refus avant toute dérivation PBKDF2 (lente).
        for (var taille = 0; taille < 87; taille++)
        {
            var e = Echec(() => Ouvrir(fichier[..taille], new CompteSimule("alice"), MotDePasse));
            Assert.Equal(taille < 11 ? MotifErreur.FormatNonReconnu : MotifErreur.FichierCorrompu, e.Motif);
        }

        Assert.Equal(MotifErreur.FichierCorrompu, Echec(() => Ouvrir(fichier[..87], new CompteSimule("alice"), MotDePasse)).Motif);
        Assert.Equal(MotifErreur.FichierCorrompu, Echec(() => Ouvrir(fichier[..^1], new CompteSimule("alice"), MotDePasse)).Motif);
        Assert.Equal(MotifErreur.FichierCorrompu, Echec(() => Ouvrir([.. fichier, 0], new CompteSimule("alice"), MotDePasse)).Motif);
        Assert.Equal(MotifErreur.FichierCorrompu, Echec(() => Ouvrir([.. fichier, .. new byte[100]], new CompteSimule("alice"), MotDePasse)).Motif);
    }

    [Fact]
    public void Ajout_d_octets_mode_1_est_detecte()
    {
        var compte = new CompteSimule("alice");
        var fichier = FichierMode1();
        Assert.Equal(MotifErreur.FichierCorrompu, Echec(() => Ouvrir([.. fichier, 0], compte)).Motif);
        Assert.Equal(MotifErreur.FichierCorrompu, Echec(() => Ouvrir([.. fichier, .. new byte[100]], compte)).Motif);
    }

    [Theory]
    [InlineData(0u)]
    [InlineData(4097u)]
    [InlineData(uint.MaxValue)]
    public void Longueur_du_blob_hors_de_1_a_4096_donne_fichier_corrompu(uint longueur)
    {
        var fichier = FichierMode1();
        BinaryPrimitives.WriteUInt32LittleEndian(fichier.AsSpan(11, 4), longueur);
        Assert.Equal(MotifErreur.FichierCorrompu, Echec(() => FormatFichier.Analyser(fichier)).Motif);
    }
}
