namespace Forebears.Generator;

/// <summary>A problem the site's owner can fix. The message is shown as it is, without a stack trace.</summary>
public sealed class UserFacingException(string message) : Exception(message);
