namespace YrPlayerProMobile.Models;

public sealed class Channel
{
    public string Name { get; set; } = "";
    public string Url { get; set; } = "";
    public string Category { get; set; } = "غير مصنف";
    public string LogoUrl { get; set; } = "";
    public string Kind { get; set; } = "Live";
    public string MediaId { get; set; } = "";
    public string Container { get; set; } = "";
    public string ParentSeries { get; set; } = "";
}
