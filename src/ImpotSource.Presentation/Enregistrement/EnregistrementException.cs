using System;
using System.Globalization;

namespace ImpotSource.Presentation.Enregistrement;

/// <summary>Échec d'ouverture ou d'enregistrement : un <see cref="MotifErreur"/> et un message en français destiné à l'utilisateur.</summary>
public sealed class EnregistrementException : Exception
{
    public EnregistrementException(MotifErreur motif, string message)
        : base(message)
    {
        Motif = motif;
    }

    public MotifErreur Motif { get; }

    internal static EnregistrementException FichierIllisible(string detail) =>
        new(MotifErreur.FichierIntrouvableOuIllisible, "Fichier introuvable ou illisible : " + detail);

    internal static EnregistrementException FormatNonReconnu(string detail) =>
        new(MotifErreur.FormatNonReconnu, "Format non reconnu : " + detail);

    internal static EnregistrementException VersionInconnue(int version) =>
        new(MotifErreur.VersionFormatInconnue, string.Create(CultureInfo.InvariantCulture, $"Version de format inconnue : version {version} non prise en charge, version maximale {FormatFichier.VersionMax}."));

    internal static EnregistrementException ModeInconnu(int mode) =>
        new(MotifErreur.ModeProtectionInconnu, string.Create(CultureInfo.InvariantCulture, $"Mode de protection inconnu ({mode}) : attendu 1 (compte) ou 2 (mot de passe)."));

    internal static EnregistrementException MotDePasseIncorrect() =>
        new(MotifErreur.MotDePasseIncorrect, "Mot de passe incorrect.");

    internal static EnregistrementException ProtectionIndisponible(string detail) =>
        new(MotifErreur.ProtectionCompteIndisponible, "Protection du compte indisponible : " + detail);

    internal static EnregistrementException Corrompu(string detail) =>
        new(MotifErreur.FichierCorrompu, "Fichier corrompu ou falsifié : " + detail);

    internal static EnregistrementException ContenuInvalide(string detail) =>
        new(MotifErreur.ContenuInvalide, "Contenu invalide : " + detail);

    internal static EnregistrementException MotDePasseTropCourt() =>
        new(MotifErreur.MotDePasseTropCourt, "Le mot de passe doit comporter au moins 8 caractères.");

    internal static EnregistrementException MotDePasseCaractereInvalide() =>
        new(MotifErreur.MotDePasseCaractereInvalide, "Le mot de passe contient un caractère non valide.");

    internal static EnregistrementException EmplacementRefuse(string detail) =>
        new(MotifErreur.EmplacementRefuse, "Emplacement refusé : " + detail);

    internal static EnregistrementException ChiffrementIndisponible(string detail) =>
        new(MotifErreur.ChiffrementIndisponible, "Chiffrement AES-GCM indisponible sur cet ordinateur : " + detail);

    internal static EnregistrementException EcritureImpossible(string detail) =>
        new(MotifErreur.EcritureImpossible, "Écriture impossible : " + detail);
}
