using System.Windows;
using System.Windows.Input;
using ImpotSource.Presentation.Enregistrement;

namespace ImpotSource.App;

/// <summary>
/// Choix du mode de protection (D28) : compte Windows ou mot de passe saisi deux fois. Aucune liaison ni logique de validation (la comparaison des deux saisies et la
/// longueur sont contrôlées par Presentation, qui rappelle la fenêtre avec un message). Les mots de passe ne sont lus de <c>PasswordBox.Password</c> qu'à la validation
/// (propriété <see cref="Choix"/>, lue par l'appelant après un résultat positif).
/// </summary>
public partial class FenetreProtection : Window
{
    public FenetreProtection(ModeProtection modePropose, string? messageErreur)
    {
        InitializeComponent();
        Message.Text = messageErreur;
        Message.Visibility = messageErreur is null ? Visibility.Collapsed : Visibility.Visible;
        ChoixMotDePasse.IsChecked = modePropose == ModeProtection.MotDePasse;
        ChoixCompte.IsChecked = modePropose != ModeProtection.MotDePasse;
        FocusManager.SetFocusedElement(this, modePropose == ModeProtection.MotDePasse ? Mot : ChoixCompte);
    }

    /// <summary>Choix validé ; à ne lire qu'après validation. Mot de passe et confirmation ne sont lus qu'en mode mot de passe.</summary>
    public ChoixProtection Choix => ChoixMotDePasse.IsChecked == true
        ? new ChoixProtection(ModeProtection.MotDePasse, Mot.Password, Confirmation.Password)
        : new ChoixProtection(ModeProtection.CompteWindows, null, null);

    /// <summary>Vide les deux <c>PasswordBox</c> ; appelé par <c>DialoguesWindows</c> après la lecture de <see cref="Choix"/>, validation ou annulation.</summary>
    public void Vider()
    {
        Mot.Clear();
        Confirmation.Clear();
    }

    private void SurChoix(object sender, RoutedEventArgs e) => ZoneMotDePasse.IsEnabled = ChoixMotDePasse.IsChecked == true;

    private void SurValider(object sender, RoutedEventArgs e) => DialogResult = true;
}
