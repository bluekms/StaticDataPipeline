namespace Sdp.Attributes;

[AttributeUsage(AttributeTargets.Parameter)]
public class GreaterThanAttribute(string otherColumnName) : Attribute
{
    public string OtherColumnName { get; } = otherColumnName;
}
