using System.Reflection;
using Hotel.Application.UseCases.Reservations;
using Hotel.Domain.Models.Reservations;
using Hotel.Infrastructure.Composition;
using Xunit;

/// <summary>
/// The dependency rule, checked by the compiler's own output instead of by good intentions:
/// arrows point inward. If someone adds a forbidden reference, one of these tests fails.
///
///   Domain  <-  Application  <-  Infrastructure  <-  Web / Wpf (composition roots)
/// </summary>
public class ArchitectureTests
{
    private static readonly Assembly Domain = typeof(Reservation).Assembly;
    private static readonly Assembly Application = typeof(BookRoom).Assembly;
    private static readonly Assembly Infrastructure = typeof(DependencyInjection).Assembly;

    // The names of the assemblies this assembly depends on.
    private static string[] References(Assembly a) =>
        a.GetReferencedAssemblies().Select(r => r.Name!).ToArray();

    [Fact] public void Domain_depends_on_no_other_project_and_no_framework_library()
    {
        var refs = References(Domain);
        Assert.DoesNotContain(refs, n => n.StartsWith("Hotel."));
        Assert.DoesNotContain(refs, n => n.StartsWith("Microsoft.EntityFrameworkCore"));
        Assert.DoesNotContain(refs, n => n.StartsWith("Microsoft.AspNetCore"));
    }

    [Fact] public void Application_depends_only_on_the_domain()
    {
        var hotelRefs = References(Application).Where(n => n.StartsWith("Hotel."));
        Assert.Equal(new[] { "Hotel.Domain" }, hotelRefs);
        Assert.DoesNotContain(References(Application), n => n.StartsWith("Microsoft.EntityFrameworkCore"));
    }

    [Fact] public void Infrastructure_never_depends_on_a_screen()
    {
        var refs = References(Infrastructure);
        Assert.DoesNotContain("Hotel.Web", refs);
        Assert.DoesNotContain("Hotel.Wpf", refs);
    }

    [Fact] public void Every_port_has_an_adapter_in_infrastructure()
    {
        var ports = Domain.GetTypes().Where(t => t.IsInterface && t.Namespace?.StartsWith("Hotel.Domain.Ports") == true);
        var adapters = Infrastructure.GetTypes().Where(t => t.IsClass && !t.IsAbstract);
        foreach (var port in ports)
            Assert.True(adapters.Any(a => port.IsAssignableFrom(a)), $"No adapter implements {port.Name}");
    }
}
