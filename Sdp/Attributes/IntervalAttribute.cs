namespace Sdp.Attributes;

[AttributeUsage(AttributeTargets.Class)]
public class IntervalAttribute(string startColumnName, string endColumnName) : Attribute
{
    public string StartColumnName { get; } = startColumnName;

    public string EndColumnName { get; } = endColumnName;

    public string? GroupBy { get; set; }

    public bool EndInclusive { get; set; }

    public bool AllowGap { get; set; } = true;
}
