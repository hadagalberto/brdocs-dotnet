using System.ComponentModel;
using System.Globalization;

namespace BrDocs;

/// <summary>
/// The <see cref="TypeConverter"/> attached to every BrDocs value object, so that
/// <c>Microsoft.Extensions.Configuration</c> binding, the WinForms/WPF property grid and other
/// <see cref="TypeDescriptor"/> consumers convert them from and to text without reflection over
/// their members.
/// </summary>
/// <remarks>
/// Text is parsed with <c>T.Parse(string, CultureInfo.InvariantCulture)</c>, so every format
/// <c>Parse</c> accepts works (formatted or digits only); conversion to text uses the default
/// formatted form (<c>ToString()</c>). Invalid text throws the <see cref="FormatException"/> that
/// <c>Parse</c> throws.
/// </remarks>
/// <typeparam name="T">The value object type.</typeparam>
public sealed class DocumentTypeConverter<T> : TypeConverter
    where T : struct, ISpanParsable<T>, IFormattable
{
    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
        => sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
        => destinationType == typeof(string) || base.CanConvertTo(context, destinationType);

    /// <inheritdoc/>
    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        => value is string text
            ? T.Parse(text, CultureInfo.InvariantCulture)
            : base.ConvertFrom(context, culture, value);

    /// <inheritdoc/>
    public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
        => destinationType == typeof(string) && value is T document
            ? document.ToString(null, CultureInfo.InvariantCulture)
            : base.ConvertTo(context, culture, value, destinationType);
}
