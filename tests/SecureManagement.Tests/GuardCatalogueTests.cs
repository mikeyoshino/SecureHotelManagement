using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using SecureManagement.Api.Controllers;
using SecureManagement.Identity.Controllers;
using SecureManagement.Rooms.Controllers;
using SecureManagement.Web.Authentication;

public class GuardCatalogueTests
{
    [Fact]
    public void Every_application_controller_action_has_a_documented_method_and_route()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(root.FullName, "SecureManagement.slnx"))) root = root.Parent!;
        var catalogue = File.ReadAllText(Path.Combine(root.FullName, "docs", "endpoint-guards.md"));
        var assemblies = new[] { typeof(BoardController), typeof(AccountController), typeof(RoomsController), typeof(StaffSessionController) }
            .Select(t => t.Assembly).Distinct();
        foreach (var type in assemblies.SelectMany(a => a.GetTypes()).Where(t => typeof(ControllerBase).IsAssignableFrom(t)))
        {
            var prefix = type.GetCustomAttribute<RouteAttribute>()?.Template;
            foreach (var method in type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
            foreach (var attribute in method.GetCustomAttributes<HttpMethodAttribute>())
            foreach (var verb in attribute.HttpMethods)
            {
                var path = (prefix + "/" + attribute.Template).TrimStart('/','~');
                Assert.Contains($"`{verb} /{path}`", catalogue);
            }
        }
    }
}
