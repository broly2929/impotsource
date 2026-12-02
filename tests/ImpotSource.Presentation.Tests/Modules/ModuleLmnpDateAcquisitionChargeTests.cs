using ImpotSource.Core;
using ImpotSource.Presentation.Modules.Lmnp;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>
/// J23d, point 2 (capture du debugger) : option « frais déduits en charges », frais d'acquisition saisis, date d'acquisition vide ou d'une année antérieure.
/// Lecture conservée : V110 (frais passés en charge déduits l'exercice d'acquisition ; la date est nécessaire pour ce cas ; le champ reste facultatif, sans étoile).
/// Bien fictif : loyers 9 000, construction 20 000 sur 20 ans au 01/01/2025 (dotation 1 000), frais d'acquisition 4 000, exercice 2025. Foyer fictif.
/// </summary>
public class ModuleLmnpDateAcquisitionChargeTests
{
    private static string E(decimal v) => Formats.Euros(v);

    private static ModuleLmnp Module(string date)
    {
        var m = new ModuleLmnp(OutilsLmnp.Parametres) { OptionFrais = OptionFraisAcquisition.Charge };
        var b = OutilsLmnp.Bien(m, "9 000");
        b.FraisAcquisition.Texte = "4 000";
        b.DateAcquisition.Texte = date;
        return m;
    }

    // ---- reproduction du comportement réel de l'écran (verts : ils décrivent le code actuel) ----

    [Fact]
    public void Date_vide_le_calcul_est_refuse_avec_un_message_demandant_la_date_et_aucun_resultat()
    {
        var m = Module(string.Empty);
        Assert.True(m.EstRefuse, m.MessageEtat);
        Assert.StartsWith("Calcul refusé : ", m.MessageEtat, StringComparison.Ordinal);
        Assert.Contains("date d'acquisition", m.MessageRefus!, StringComparison.Ordinal);
        Assert.Empty(m.ResultatsBiens);
        Assert.Empty(m.ResultatsTitulaires);
        Assert.Empty(m.Immobilisations2033C);
        Assert.Empty(m.Trace);
        Assert.False(m.Biens[0].DateAcquisition.Obligatoire);
    }

    [Fact]
    public void Date_dans_l_exercice_les_frais_sont_deduits_et_traces()
    {
        var m = Module("01/06/2025");
        Assert.True(m.EstCalcule, m.MessageEtat);
        var t = Assert.Single(m.ResultatsTitulaires);
        Assert.Equal(E(4000m), t.Charges);
        Assert.Equal(E(4000m), t.ResultatFiscal);
        Assert.Contains(m.Trace, l => l.Code == CodesTrace.LmnpAmortFraisCharge);
        Assert.Contains(m.Trace, l => l.Code == CodesTrace.LmnpResFraisAcquisition && l.MontantBrut == 4000m);
    }

    [Fact]
    public void Date_d_une_annee_anterieure_l_ecran_ne_deduit_ni_ne_trace_les_frais()
    {
        var m = Module("01/06/2024");
        Assert.True(m.EstCalcule, m.MessageEtat);
        var t = Assert.Single(m.ResultatsTitulaires);
        Assert.Equal(E(0m), t.Charges);
        Assert.Equal(E(8000m), t.ResultatFiscal);
        Assert.DoesNotContain(m.Trace, l => l.Code == CodesTrace.LmnpAmortFraisCharge);
        Assert.DoesNotContain(m.Trace, l => l.Code == CodesTrace.LmnpResFraisAcquisition);
        Assert.DoesNotContain(m.Trace, l => l.Libelle.Contains("passés en charge", StringComparison.Ordinal));
        // 2033-C : les frais passés en charge n'y figurent jamais (brut = 20 000, quelle que soit la date).
        Assert.Equal(E(20000m), m.Immobilisations2033C.Single(l => l.Libelle == "Total").BrutFin);
    }

    // ---- capture (rouge) : l'aide doit décrire le comportement réel quand la date est vide ----

    [Fact]
    public void L_aide_de_la_date_d_acquisition_dit_que_le_calcul_est_refuse_si_la_date_est_vide_avec_frais_en_charges()
    {
        var a = AideChampsLmnp.DateAcquisition;
        // Faux aujourd'hui : avec une date vide, les frais ne sont pas déduits, le calcul est refusé (CalculResultatLmnp.FraisImputables, V110).
        Assert.DoesNotContain("date vide ou dans l'exercice", a, StringComparison.Ordinal);
        Assert.Contains("refusé", a, StringComparison.Ordinal);
        Assert.Contains("dans l'exercice, les frais sont déduits", a, StringComparison.Ordinal);
        Assert.Contains("année antérieure", a, StringComparison.Ordinal);
        Assert.Contains("facultative", a, StringComparison.OrdinalIgnoreCase);
        Assert.False(OutilsLmnp.Nouveau().AjouterBien().DateAcquisition.Obligatoire);

        // L'aide et le refus parlent du même champ : le message de refus nomme la date d'acquisition.
        var m = Module(string.Empty);
        Assert.True(m.EstRefuse, m.MessageEtat);
        Assert.Contains("date d'acquisition", m.MessageRefus!, StringComparison.OrdinalIgnoreCase);
    }
}
