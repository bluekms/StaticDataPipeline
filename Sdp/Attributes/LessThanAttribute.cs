namespace Sdp.Attributes;

[AttributeUsage(AttributeTargets.Parameter)]
public class LessThanAttribute(string otherColumnName) : Attribute
{
    public string OtherColumnName { get; } = otherColumnName;
}
