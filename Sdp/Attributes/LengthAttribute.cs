namespace Sdp.Attributes;

[AttributeUsage(AttributeTargets.Parameter)]
public class LengthAttribute : Attribute
{
    public LengthAttribute(int length)
    {
        MinimumLength = length;
        MaximumLength = length;
    }

    public LengthAttribute(int minimumLength, int maximumLength)
    {
        MinimumLength = minimumLength;
        MaximumLength = maximumLength;
    }

    public int MinimumLength { get; }

    public int MaximumLength { get; }
}
