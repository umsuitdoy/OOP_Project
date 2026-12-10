namespace Game.Tests.Architecture;

public class LayerDependencyTests
{
    [Fact] // T25
    public void DomainLayer_SourceFiles_DoNotReferenceRaylibOrSystemIO()
    {
        string domainDir = Path.Combine(TestHelpers.FindRepoRoot(), "src", "Game", "Domain");
        var csFiles = Directory.GetFiles(domainDir, "*.cs", SearchOption.AllDirectories);

        Assert.NotEmpty(csFiles);
        foreach (var file in csFiles)
        {
            string content = File.ReadAllText(file);
            Assert.DoesNotContain("using Raylib_cs", content);
            Assert.DoesNotContain("using System.IO", content);
            Assert.DoesNotContain("Game.Presentation", content);
            Assert.DoesNotContain("Game.Infrastructure", content);
        }
    }
}
