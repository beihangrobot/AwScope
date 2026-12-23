using AwAUI.Svg;

namespace AwScope.Desktop;

/// <summary>Small 24×24 line icons for the big navigation rail (currentColor strokes, Lucide-like).</summary>
public static class NavIcons
{
    public static SvgDocument Scope { get; } = SvgDocument.Parse("""
<svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
<path d="M2 12h3.2l2.8-7 4.8 14 3-7H22" />
</svg>
""");

    public static SvgDocument Analysis { get; } = SvgDocument.Parse("""
<svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
<path d="M4 20v-8" />
<path d="M10 20V5" />
<path d="M16 20v-7" />
<path d="M22 20H2" />
</svg>
""");

    public static SvgDocument History { get; } = SvgDocument.Parse("""
<svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
<circle cx="12" cy="12" r="9" />
<path d="M12 7v5l3.2 2" />
</svg>
""");

    public static SvgDocument Settings { get; } = SvgDocument.Parse("""
<svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
<path d="M4 6h8" /><path d="M16 6h4" /><circle cx="14" cy="6" r="2" />
<path d="M4 12h4" /><path d="M12 12h8" /><circle cx="10" cy="12" r="2" />
<path d="M4 18h10" /><path d="M18 18h2" /><circle cx="16" cy="18" r="2" />
</svg>
""");
}
