using System.Reflection;
using System.Xml.Linq;

public class ArchitectureTests
{
    [Fact]
    public void Room_domain_signatures_stay_independent_of_http_and_entity_framework()
    {
        var types = typeof(SecureManagement.Rooms.Domain.Room).Assembly.GetTypes()
            .Where(t => t.Namespace == "SecureManagement.Rooms.Domain").ToArray();
        Assert.NotEmpty(types);
        foreach (var type in types)
        {
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
            var dependencies = type.GetFields(flags).Select(f => f.FieldType)
                .Concat(type.GetMethods(flags).Select(m => m.ReturnType))
                .Concat(type.GetMethods(flags).Cast<MethodBase>().Concat(type.GetConstructors(flags))
                    .SelectMany(m => m.GetParameters()).Select(p => p.ParameterType))
                .Concat(type.GetInterfaces()).Append(type.BaseType ?? typeof(object));
            foreach (var dependency in dependencies)
            {
                Assert.DoesNotContain("Microsoft.EntityFrameworkCore", dependency.ToString());
                Assert.DoesNotContain("Microsoft.AspNetCore", dependency.ToString());
            }
        }
    }

    [Fact]
    public void Client_and_modules_only_reference_allowed_projects()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(root.FullName, "SecureManagement.slnx"))) root = root.Parent!;
        foreach (var (project, allowed) in new Dictionary<string, string[]> {
            ["Web"] = ["Contracts"], ["Rooms"] = ["SharedKernel", "Contracts"],
            ["Housekeeping"] = ["SharedKernel", "Contracts"],
            ["Maintenance"] = ["SharedKernel", "Contracts"],
            ["Guests"] = ["SharedKernel", "Contracts"],
            ["Reservations"] = ["SharedKernel", "Contracts"],
            ["Identity"] = ["SharedKernel","Contracts"], ["Infrastructure"] = ["SharedKernel"],
            ["Contracts"] = [], ["SharedKernel"] = [] })
        {
            var file = Directory.GetFiles(Path.Combine(root.FullName,"src"), $"SecureManagement.{project}.csproj", SearchOption.AllDirectories).Single();
            var refs = XDocument.Load(file).Descendants("ProjectReference")
                .Select(e => Path.GetFileNameWithoutExtension(e.Attribute("Include")!.Value));
            Assert.Equal(allowed.Select(n => $"SecureManagement.{n}").Order(), refs.Order());
        }
    }
}
