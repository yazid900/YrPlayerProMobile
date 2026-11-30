namespace YrPlayerProMobile.Services;

/// <summary>
/// رموز FontAwesome المستخدمة في التطبيق. الخط مسجّل باسم "FA" في MauiProgram.cs.
/// الملف المرفق: Resources/Fonts/FontAwesome.ttf (الإصدار 4.7 المجاني، رخصة SIL OFL).
/// للترقية إلى FontAwesome 6 Free Solid: استبدل الملف نفسه (بنفس الاسم) وراجع الرموز هنا.
/// </summary>
public static class Fa
{
    public const string Font = "FA";

    public const string Bars = "\uf0c9";
    public const string Search = "\uf002";
    public const string Home = "\uf015";
    public const string Tv = "\uf26c";
    public const string Star = "\uf005";
    public const string User = "\uf007";
    public const string UserPlus = "\uf234";
    public const string Laptop = "\uf109";
    public const string Info = "\uf05a";
    public const string Refresh = "\uf021";
    public const string SignOut = "\uf08b";
    public const string Plus = "\uf067";
    public const string PlusCircle = "\uf055";
    public const string Globe = "\uf0ac";
    public const string Copy = "\uf0c5";
    public const string Link = "\uf0c1";
    public const string Key = "\uf084";
    public const string Lock = "\uf023";
    public const string Ticket = "\uf145";
    public const string Bolt = "\uf0e7";
    public const string ChevronLeft = "\uf053";
    public const string ChevronRight = "\uf054";
    public const string Close = "\uf00d";
    public const string Check = "\uf00c";
    public const string Exclamation = "\uf12a";
    public const string Question = "\uf128";
    public const string InfoI = "\uf129";
    public const string Play = "\uf04b";
    public const string Pause = "\uf04c";
    public const string Eye = "\uf06e";
    public const string EyeSlash = "\uf070";
    public const string Paste = "\uf0ea";
    public const string Desktop = "\uf108";
    public const string StepBackward = "\uf048";
    public const string StepForward = "\uf051";
    public const string Expand = "\uf065";
    public const string Compress = "\uf066";
    public const string ExternalLink = "\uf08e";
    public const string Cog = "\uf013";
    public const string Signal = "\uf012";
    public const string Fire = "\uf06d";
    public const string Th = "\uf00a";
    public const string Mobile = "\uf10b";
    public const string Heart = "\uf004";

    // أيقونات العلامات التجارية (متوفرة في نسخة 4.7 داخل نفس الخط)
    public const string WhatsApp = "\uf232";
    public const string GitHub = "\uf09b";
    public const string Facebook = "\uf09a";
    public const string Instagram = "\uf16d";

    /// <summary>FontImageSource جاهز لعناصر الشريط العلوي (ToolbarItem).</summary>
    public static FontImageSource Icon(string glyph, string color = "#FFFFFF", double size = 22)
        => new() { FontFamily = Font, Glyph = glyph, Color = Color.FromArgb(color), Size = size };
}
