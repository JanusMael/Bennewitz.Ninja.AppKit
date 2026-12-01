namespace Bennewitz.Ninja;

/// <summary>
/// Marks a parameter whose argument must be one of <see cref="Keys"/>' <c>const string</c> fields.
/// AssemblyQuality's <c>BNAQ1011</c> reads the mark: every key such a parameter is given is one of those
/// fields, and every field is given to one (<c>plans/00007</c>, decision 8).
/// </summary>
/// <remarks>
/// Declared once, in the lowest project that needs it, under the full name the rule finds it by: a second
/// declaration in a project that references this one fails the build with CS0436, and the friend grants
/// make this one visible to the rest of the solution.
/// </remarks>
/// <param name="keys">The class whose <c>const string</c> fields are the keys.</param>
[AttributeUsage(AttributeTargets.Parameter)]
internal sealed class ResourceKeyAttribute(Type keys) : Attribute
{
    /// <summary>Gets the class whose <c>const string</c> fields are the keys.</summary>
    public Type Keys { get; } = keys;
}
