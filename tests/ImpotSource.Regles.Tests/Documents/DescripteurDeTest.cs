namespace ImpotSource.Regles.Tests.Documents;

/// <summary>JSON de descripteur fictif des tests de validation (aucun vrai format de document).</summary>
internal static class DescripteurDeTest
{
    internal const string Valide = """
    {
      "id": "demo-test",
      "titre": "Relevé de démonstration (fictif)",
      "version": 1,
      "module": "Ir",
      "millesime": { "anneeRevenus": 2025, "anneeLue": 2025, "libelle": "Revenus de l'annee" },
      "reperesIdentite": [ "Releve de demonstration", "Foyer fictif" ],
      "postes": [
        {
          "id": "salaires", "champCible": "1AJ", "libellePoste": "Salaires",
          "synonymes": [
            { "libelle": "Salaires et traitements", "origine": "Officiel", "date": "2026-12-03", "reference": "cerfa 2042 case 1AJ" },
            { "libelle": "Total des salaires", "origine": "VarianteDeCabinet", "date": "2026-12-03" }
          ],
          "regle": { "type": "MemeLigne" }
        },
        {
          "id": "pensions", "champCible": "1AS", "libellePoste": "Pensions",
          "synonymes": [ { "libelle": "Pensions et retraites", "origine": "ConstateSurEmpreinte", "date": "2026-12-03" } ],
          "regle": { "type": "Colonne", "parametre": "Exercice N" },
          "facultatif": true
        },
        {
          "id": "total", "champCible": "1BJ", "libellePoste": "Total",
          "synonymes": [ { "libelle": "Total general", "origine": "ConstateSurEmpreinte", "date": "2026-12-03" } ],
          "regle": { "type": "CodeDeLigne", "parametre": "TT" }
        }
      ],
      "controles": [ { "id": "total-egal-somme", "total": "total", "termes": [ "salaires", "pensions" ] } ]
    }
    """;
}
