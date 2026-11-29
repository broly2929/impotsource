using System.Windows;
using System.Windows.Input;

namespace ImpotSource.App;

/// <summary>
/// Saisie du mot de passe d'ouverture (D28). Aucune liaison ni logique : le message d'erreur de l'essai précédent est affiché, et le mot de passe n'est lu
/// de <c>PasswordBox.Password</c> qu'à la validation (propriété <see cref="MotDePasse"/>, lue par l'appelant après un résultat positif).
/// </summary>
public partial class FenetreMotDePasse : Window
{
    public FenetreMotDePasse(string? messageErreur)
    {
        InitializeComponent();
        Message.Text = messageErreur;
        Message.Visibility = messageErreur is null ? Visibility.Collapsed : Visibility.Visible;
        FocusManager.SetFocusedElement(this, Mot);
    }

    /// <summary>Mot de passe saisi ; à ne lire qu'après validation.</summary>
    public string MotDePasse => Mot.Password;

    /// <summary>Vide la <c>PasswordBox</c> ; appelé par <c>DialoguesWindows</c> après la lecture de <see cref="MotDePasse"/>, validation ou annulation.</summary>
    public void Vider() => Mot.Clear();

    private void SurValider(object sender, RoutedEventArgs e) => DialogResult = true;
}
