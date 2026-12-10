using System.Reflection;
using System.Xml.Linq;

namespace Itinerar.ArchitectureTests;

/// <summary>
/// Regulile de dependență dintre straturi (design.md, decizia 2):
/// Api -> Application -> Domain, iar Infrastructure -> Application.
/// Verificăm două lucruri: referințele declarate în .csproj (prind și o referință
/// adăugată dar încă nefolosită) și asamblările efectiv folosite în cod compilat.
/// </summary>
public class DependencyRulesTests
{
    private const string Domain = "Itinerar.Domain";
    private const string Application = "Itinerar.Application";
    private const string Infrastructure = "Itinerar.Infrastructure";
    private const string Api = "Itinerar.Api";

    public static TheoryData<string, string[]> ForbiddenProjectReferences => new()
    {
        { Domain, [Application, Infrastructure, Api] },
        { Application, [Infrastructure, Api] },
        { Infrastructure, [Api] },
    };

    [Theory]
    [MemberData(nameof(ForbiddenProjectReferences))]
    public void Proiectul_nu_declara_referinte_interzise(string project, string[] forbidden)
    {
        var declared = DeclaredProjectReferences(project);

        Assert.Empty(declared.Intersect(forbidden));
    }

    [Theory]
    [MemberData(nameof(ForbiddenProjectReferences))]
    public void Asamblarea_nu_foloseste_straturi_interzise(string project, string[] forbidden)
    {
        var used = Assembly.Load(project).GetReferencedAssemblies().Select(a => a.Name);

        Assert.Empty(used.Intersect(forbidden));
    }

    [Fact]
    public void Domain_nu_depinde_de_alte_proiecte_sau_framework_web_ori_EF()
    {
        Assert.Empty(DeclaredProjectReferences(Domain));

        var used = Assembly.Load(Domain).GetReferencedAssemblies().Select(a => a.Name!);
        Assert.DoesNotContain(used, n =>
            n.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal) ||
            n.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal));
    }

    private static IEnumerable<string> DeclaredProjectReferences(string project)
    {
        var csproj = Path.Combine(BackendRoot(), "src", project, $"{project}.csproj");
        return XDocument.Load(csproj)
            .Descendants("ProjectReference")
            .Select(e => Path.GetFileNameWithoutExtension(e.Attribute("Include")!.Value))
            .ToList();
    }

    private static string BackendRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Itinerar.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("Nu am găsit Itinerar.sln.");
    }
}
