using System.Text.Json;

namespace ImpotSource.Core.Tests;

public class SaisieCasesTests
{
    [Fact]
    public void Construire_CaseInconnue_LeveUneExceptionNommantLaCase()
    {
        using var doc = JsonDocument.Parse("""{ "Situation": "C", "1AJ": 30000, "9ZZ": 1 }""");

        var ex = Assert.Throws<InvalidOperationException>(() => SaisieCases.Construire(doc.RootElement));

        Assert.Contains("9ZZ", ex.Message, StringComparison.Ordinal);
    }
}
