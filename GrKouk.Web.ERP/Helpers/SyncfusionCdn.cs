namespace GrKouk.Web.ERP.Helpers;

/// <summary>
/// The Syncfusion script and theme files on the CDN, pinned to the version of the
/// Syncfusion.EJ2.AspNet.Core package: the tag helpers write setup code for that version,
/// so the browser must load the same one. The unversioned CDN url follows Syncfusion's newest
/// release and drifts from the package.
/// <para>When upgrading the Syncfusion packages, change <see cref="Version"/> to the new package
/// version (a test checks that they match).</para>
/// </summary>
public static class SyncfusionCdn
{
    public const string Version = "35.1.46";

    private const string BaseUrl = "https://cdn.syncfusion.com/ej2/" + Version + "/";

    /// <summary>The full EJ2 script bundle.</summary>
    public const string Script = BaseUrl + "dist/ej2.min.js";

    /// <summary>A theme stylesheet by name, e.g. "bootstrap5" or "bootstrap5-dark".</summary>
    public static string Theme(string name) => BaseUrl + name + ".css";
}
