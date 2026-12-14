using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace KeyGate.Tests.Architecture;

/// <summary>Finds methods whose name does not start with a verb.</summary>
internal static partial class NamingRules
{
    private const BindingFlags Declared = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static
        | BindingFlags.Public | BindingFlags.NonPublic;

    private static readonly HashSet<string> Verbs = new(StringComparer.Ordinal)
    {
        "Activate", "Add", "Apply", "Ask", "Assign", "Authorize", "Build", "Can", "Change", "Check", "Clear", "Compare",
        "Configure", "Count", "Create", "Deactivate", "Delete", "End", "Ensure", "Exchange", "Execute", "Fetch",
        "Find", "Get", "Grant", "Handle", "Has", "Is", "Issue", "List", "Map", "Materialize", "Parse", "Pin", "Read", "Record", "Register", "Reject",
        "Remove", "Rename", "Require", "Reset", "Resolve", "Restart", "Revoke", "Rotate", "Save", "Seed", "Select", "Send", "Set", "Show",
        "Sign", "Start", "Stop", "Throw", "Touch", "Translate", "Try", "Update", "Use", "Validate", "Verify", "Write"
    };

    public static IEnumerable<string> FindUnnamedByVerb(IEnumerable<Type> types) =>
        from type in types
        where !IsGenerated(type)
        from method in type.GetMethods(Declared)
        where !IsExempt(method) && !Verbs.Contains(FirstWord().Match(method.Name).Value)
        select $"{type.FullName}.{method.Name}";

    // Names the compiler, the framework or a generator chooses: accessors, operators, local functions,
    // overrides, Razor Page handlers, the entry point and EF migrations.
    private static bool IsExempt(MethodInfo method) =>
        method.IsSpecialName
        || method.Name.Contains('<')
        || method.GetBaseDefinition() != method
        || method.IsDefined(typeof(CompilerGeneratedAttribute))
        || method.Name.StartsWith("OnGet", StringComparison.Ordinal)
        || method.Name.StartsWith("OnPost", StringComparison.Ordinal)
        || method.Name is "Main" or "Deconstruct" or "PrintMembers";

    private static bool IsGenerated(Type type) =>
        type.Name.Contains('<')
        || type.IsDefined(typeof(CompilerGeneratedAttribute))
        || type.Namespace is null
        || type.Namespace.EndsWith(".Migrations", StringComparison.Ordinal)
        || type.Namespace.StartsWith("AspNetCoreGeneratedDocument", StringComparison.Ordinal);

    [GeneratedRegex("^[A-Z][a-z]*")]
    private static partial Regex FirstWord();
}
