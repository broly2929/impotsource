using System.Windows.Controls;

namespace ImpotSource.App;

/// <summary>Panneau de résultat de l'IR (SPEC § 5), partagé par la vue experte et le parcours par questions (J29, D50) ; DataContext : MainViewModel ; code-behind réduit à <c>InitializeComponent</c>.</summary>
public partial class PanneauResultatIr : UserControl
{
    public PanneauResultatIr() => InitializeComponent();
}
