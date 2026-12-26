using System.Net;

namespace Forebears.Generator.Site;

/// <summary>
/// A piece of finished HTML. Building one from an interpolated string makes every inserted value safe,
/// unless it is already HTML, so names and notes can never be read as markup.
/// </summary>
public sealed class Html
{
    public static readonly Html Empty = new("");

    private readonly string markup;

    private Html(string markup) => this.markup = markup;

    public static Html Of(FormattableString template) =>
        new(string.Format(null, template.Format, template.GetArguments().Select(MakeSafe).ToArray()));

    public static Html Join(IEnumerable<Html> parts, string separator = "") =>
        new(string.Join(WebUtility.HtmlEncode(separator), parts));

    /// <summary>Repeats a template for each item.</summary>
    public static Html Each<TItem>(IEnumerable<TItem> items, Func<TItem, Html> template) => Join(items.Select(template));

    /// <summary>Uses a template only if there is a value to put in it.</summary>
    public static Html IfAny<TValue>(TValue? value, Func<TValue, Html> template)
        where TValue : class => value is null ? Empty : template(value);

    public bool IsEmpty => string.IsNullOrWhiteSpace(markup);

    public override string ToString() => markup;

    private static object MakeSafe(object? value) => value as Html ?? (object)WebUtility.HtmlEncode(value?.ToString() ?? "");
}
