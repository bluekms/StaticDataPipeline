namespace Sdp.Attributes;

[AttributeUsage(AttributeTargets.Parameter)]
public class LessThanOrEqualAttribute(string otherColumnName) : Attribute
{
    public string OtherColumnName { get; } = otherColumnName;
}
