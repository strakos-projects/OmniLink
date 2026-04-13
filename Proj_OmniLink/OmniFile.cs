using System;

namespace Proj_OmniLink;

public class OmniFile
{
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public bool IsDirectory { get; set; }
    public long Size { get; set; }
    public DateTime LastModified { get; set; }

    // --- Pomocné vlastnosti pro XAML Binding ---
    public string IconGlyph => IsDirectory ? "\uE8B7" : "\uE8A5";

    public string FormattedSize => IsDirectory ? "" : $"{Size / 1024} KB";

    public string FormattedDate => LastModified > DateTime.MinValue ? LastModified.ToString("g") : "";
}