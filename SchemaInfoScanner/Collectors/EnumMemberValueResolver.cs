using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using SchemaInfoScanner.Resources;

namespace SchemaInfoScanner.Collectors;

public static class EnumMemberValueResolver
{
    public static Int128 Resolve(INamedTypeSymbol enumType, string memberName, string attributeName)
    {
        var members = enumType.GetMembers()
            .OfType<IFieldSymbol>()
            .Where(x => x.IsConst)
            .ToList();

        Int128? nextValue = 0;
        IFieldSymbol? nonLiteralMember = null;
        foreach (var member in members)
        {
            var initializer = FindInitializer(member);
            var value = ResolveMemberValue(member, initializer, nextValue);
            if (value is null && initializer is not null)
            {
                nonLiteralMember = member;
            }

            var isTarget = string.Equals(member.Name, memberName, StringComparison.Ordinal);
            if (value is null)
            {
                if (isTarget)
                {
                    throw new InvalidOperationException(string.Format(
                        CultureInfo.CurrentCulture,
                        Messages.Composite.EnumMemberValueNotConstant,
                        nonLiteralMember?.Name ?? member.Name,
                        enumType.Name,
                        attributeName));
                }

                nextValue = null;
                continue;
            }

            if (isTarget)
            {
                return value.Value;
            }

            nextValue = value + 1;
        }

        throw new InvalidOperationException(string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.EnumMemberNotFound,
            memberName,
            enumType.Name));
    }

    private static ExpressionSyntax? FindInitializer(IFieldSymbol member)
    {
        var declaration = member.DeclaringSyntaxReferences
            .Select(reference => reference.GetSyntax())
            .OfType<EnumMemberDeclarationSyntax>()
            .FirstOrDefault();

        return declaration?.EqualsValue?.Value;
    }

    private static Int128? ResolveMemberValue(IFieldSymbol member, ExpressionSyntax? initializer, Int128? nextValue)
    {
        if (member.HasConstantValue)
        {
            return ToInt128(member.ConstantValue);
        }

        if (initializer is null)
        {
            return nextValue;
        }

        return FoldLiteral(initializer);
    }

    private static Int128? FoldLiteral(ExpressionSyntax expression)
    {
        switch (expression)
        {
            case ParenthesizedExpressionSyntax parenthesized:
                return FoldLiteral(parenthesized.Expression);
            case LiteralExpressionSyntax literal:
                return ToInt128(literal.Token.Value);
            case PrefixUnaryExpressionSyntax { Operand: LiteralExpressionSyntax operand } unary:
            {
                var value = ToInt128(operand.Token.Value);
                if (value is null)
                {
                    return null;
                }

                if (unary.IsKind(SyntaxKind.UnaryPlusExpression))
                {
                    return value;
                }

                if (unary.IsKind(SyntaxKind.UnaryMinusExpression))
                {
                    return -value;
                }

                return null;
            }

            default:
                return null;
        }
    }

    private static Int128? ToInt128(object? value)
    {
        return value switch
        {
            sbyte signedByteValue => signedByteValue,
            byte byteValue => byteValue,
            short shortValue => shortValue,
            ushort unsignedShortValue => unsignedShortValue,
            int intValue => intValue,
            uint unsignedIntValue => unsignedIntValue,
            long longValue => longValue,
            ulong unsignedLongValue => unsignedLongValue,
            _ => null,
        };
    }
}
