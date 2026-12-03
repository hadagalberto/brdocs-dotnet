using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace BrDocs.DataAnnotations;

/// <summary>
/// Validates that the value is an Inscrição Estadual of a given UF. The UF is either fixed
/// (<c>[InscricaoEstadual(Uf.SP)]</c>) or read from another property of the validated object
/// (<c>[InscricaoEstadual(UfProperty = nameof(Uf))]</c>).
/// </summary>
/// <remarks>
/// <para>
/// The UF property may be typed <see cref="BrDocs.Uf"/> (nullable or not) or <see cref="string"/>
/// holding the two-letter abbreviation (<c>"SP"</c>, case-insensitive). When the UF property is
/// <see langword="null"/> or holds no recognizable UF, a non-null IE is invalid: it cannot be
/// checked without its UF. A <see langword="null"/> IE is valid, as with every BrDocs attribute.
/// </para>
/// <para>
/// The literal <c>ISENTO</c> is rejected unless <see cref="AllowIsento"/> is <see langword="true"/>.
/// A property typed <see cref="InscricaoEstadual"/> is valid when its <see cref="InscricaoEstadual.Uf"/>
/// equals the resolved UF.
/// </para>
/// <para>
/// <see cref="UfProperty"/> needs a <see cref="ValidationContext"/> (as supplied by
/// <see cref="Validator"/>, ASP.NET Core model validation or
/// <see cref="ValidationAttribute.GetValidationResult(object?, ValidationContext)"/>); calling
/// <see cref="ValidationAttribute.IsValid(object?)"/> on such an attribute throws
/// <see cref="InvalidOperationException"/>. Like <see cref="CompareAttribute"/>, the UF property is
/// found by name through reflection, so its setter is annotated
/// <see cref="RequiresUnreferencedCodeAttribute"/>: in trimmed or Native AOT applications the
/// referenced property must be preserved. The fixed-UF form uses no reflection.
/// </para>
/// </remarks>
public sealed class InscricaoEstadualAttribute : BrDocsValidationAttribute
{
    private const string UfPropertyTrimMessage =
        "The property referenced by UfProperty is read through reflection and may be trimmed. Ensure it is preserved.";

    private readonly Uf? _fixedUf;

    private string? _ufProperty;

    /// <summary>
    /// Creates the attribute with the default pt-BR message. Set <see cref="UfProperty"/> to name
    /// the property that holds the UF.
    /// </summary>
    public InscricaoEstadualAttribute() : base(nameof(ValidationMessages.InscricaoEstadualInvalid))
    {
    }

    /// <summary>Creates the attribute for a fixed UF, with the default pt-BR message.</summary>
    /// <param name="uf">The federative unit whose rule applies.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="uf"/> is not a defined member.</exception>
    public InscricaoEstadualAttribute(Uf uf) : base(nameof(ValidationMessages.InscricaoEstadualInvalid))
    {
        if (!uf.IsDefined())
        {
            throw new ArgumentOutOfRangeException(nameof(uf), uf, "Not a Brazilian federative unit.");
        }
        _fixedUf = uf;
    }

    /// <summary>The fixed UF given to the constructor, or <see langword="null"/> when the UF comes from <see cref="UfProperty"/>.</summary>
    public Uf? Uf => _fixedUf;

    /// <summary>
    /// The name of the public instance property of the validated object that holds the UF (a
    /// <see cref="BrDocs.Uf"/> value or its two-letter abbreviation). Takes precedence over a fixed UF.
    /// </summary>
    public string? UfProperty
    {
        get => _ufProperty;
        [RequiresUnreferencedCode(UfPropertyTrimMessage)]
        set => _ufProperty = value;
    }

    /// <summary>Whether the literal <c>ISENTO</c> is accepted. Defaults to <see langword="false"/>.</summary>
    public bool AllowIsento { get; set; }

    /// <inheritdoc />
    public override bool RequiresValidationContext => _ufProperty is not null;

    /// <inheritdoc />
    protected override bool IsValidText(ReadOnlySpan<char> value)
    {
        if (_ufProperty is not null || _fixedUf is not { } uf)
        {
            throw new InvalidOperationException(
                "[InscricaoEstadual(UfProperty = ...)] needs a ValidationContext; use Validator or GetValidationResult, or construct the attribute with a fixed Uf.");
        }
        return InscricaoEstadual.IsValid(value, uf, AllowIsento);
    }

    /// <inheritdoc />
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        ArgumentNullException.ThrowIfNull(validationContext);
        if (value is null)
        {
            return ValidationResult.Success;
        }
        bool valid = TryResolveUf(validationContext, out Uf uf) && value switch
        {
            string text => InscricaoEstadual.IsValid(text, uf, AllowIsento),
            InscricaoEstadual ie => ie.Uf == uf && (!ie.IsIsento || AllowIsento),
            _ => value.ToString() is { } rendered && InscricaoEstadual.IsValid(rendered, uf, AllowIsento),
        };
        if (valid)
        {
            return ValidationResult.Success;
        }
        string[]? members = validationContext.MemberName is { } member ? [member] : null;
        return new ValidationResult(FormatErrorMessage(validationContext.DisplayName), members);
    }

    [UnconditionalSuppressMessage("ReflectionAnalysis", "IL2075:UnrecognizedReflectionPattern",
        Justification = "The UfProperty setter is marked with RequiresUnreferencedCode informing the caller to preserve the referenced property, as CompareAttribute does.")]
    private bool TryResolveUf(ValidationContext validationContext, out Uf uf)
    {
        uf = default;
        if (_ufProperty is null)
        {
            if (_fixedUf is not { } fixedUf)
            {
                throw new InvalidOperationException("[InscricaoEstadual] needs either a fixed Uf or UfProperty.");
            }
            uf = fixedUf;
            return true;
        }
        PropertyInfo property = validationContext.ObjectType.GetProperty(_ufProperty, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"{validationContext.ObjectType.Name} has no public instance property named '{_ufProperty}' (InscricaoEstadualAttribute.UfProperty).");
        object? ufValue = property.GetValue(validationContext.ObjectInstance);
        if (ufValue is BrDocs.Uf typed)
        {
            uf = typed;
            return typed.IsDefined();
        }
        return ufValue is string text && UfExtensions.TryParseAbbreviation(text, out uf);
    }
}
