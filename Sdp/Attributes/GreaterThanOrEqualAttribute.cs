namespace Sdp.Attributes;

[AttributeUsage(AttributeTargets.Parameter)]
public class GreaterThanOrEqualAttribute(string otherColumnName) : Attribute
{
    public string OtherColumnName { get; } = otherColumnName;
}
