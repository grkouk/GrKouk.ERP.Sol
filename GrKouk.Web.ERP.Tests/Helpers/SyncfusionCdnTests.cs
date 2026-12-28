using System.Reflection;
using GrKouk.Web.ERP.Helpers;

namespace GrKouk.Web.ERP.Tests.Helpers;

/// <summary>The CDN files must be the version of the Syncfusion package the tag helpers come from.</summary>
public class SyncfusionCdnTests
{
    [Fact]
    public void Cdn_version_matches_the_Syncfusion_package_version()
    {
        var assembly = typeof(Syncfusion.EJ2.Grids.Grid).Assembly;
        var packageVersion = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                             ?? assembly.GetName().Version!.ToString();

        Assert.StartsWith(SyncfusionCdn.Version, packageVersion);
    }

    [Fact]
    public void Urls_carry_the_version()
    {
        Assert.Equal($"https://cdn.syncfusion.com/ej2/{SyncfusionCdn.Version}/dist/ej2.min.js", SyncfusionCdn.Script);
        Assert.Equal($"https://cdn.syncfusion.com/ej2/{SyncfusionCdn.Version}/bootstrap5-dark.css",
            SyncfusionCdn.Theme("bootstrap5-dark"));
    }
}
