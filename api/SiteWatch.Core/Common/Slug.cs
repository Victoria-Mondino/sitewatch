using System.Text;
using System.Text.RegularExpressions;

namespace SiteWatch.Core.Common;

public static partial class Slug
{
    // Explicit map instead of Unicode normalization: works in invariant-globalization mode (Docker image)
    private const string From1 = "áàäâãåéèëêíìïîóòöôõúùüûñçÁÀÄÂÃÅÉÈËÊÍÌÏÎÓÒÖÔÕÚÙÜÛÑÇ";
    private const string To1   = "aaaaaaeeeeiiiiooooouuuuncAAAAAAEEEEIIIIOOOOOUUUUNC";

    /// <summary>"Estudio Pampa &amp; Co." -> "estudio-pampa-co"</summary>
    public static string From(string value)
    {
        var sb = new StringBuilder(value.Length);
        foreach (var c in value.Trim())
        {
            var i = From1.IndexOf(c);
            sb.Append(i >= 0 ? To1[i] : c);
        }
        var slug = NonAlphanumeric().Replace(sb.ToString().ToLowerInvariant(), "-").Trim('-');
        return string.IsNullOrEmpty(slug) ? "client" : slug;
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonAlphanumeric();
}
