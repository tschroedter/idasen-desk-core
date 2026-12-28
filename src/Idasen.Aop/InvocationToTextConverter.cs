using Castle.DynamicProxy ;
using Idasen.Aop.Interfaces ;
using JetBrains.Annotations ;

namespace Idasen.Aop ;

/// <summary>
///     Default implementation of <see cref="IInvocationToTextConverter" /> that renders
///     target type, method name and a list of parameter names (with modifiers and values using ToString).
/// </summary>
public sealed class InvocationToTextConverter : IInvocationToTextConverter
{
    /// <summary>
    ///     Converts the specified invocation to a formatted string.
    /// </summary>
    /// <param name="invocation">The intercepted method invocation.</param>
    /// <returns>A string describing the invocation.</returns>
    public string Convert ( IInvocation invocation )
    {
        ArgumentNullException.ThrowIfNull ( invocation ) ;

        var type = invocation.Method.DeclaringType ??
                   invocation.TargetType ??
                   invocation.Proxy.GetType ( ).BaseType ;

        var typeName = type?.FullName ?? "UnknownType" ;
        var arguments = InvocationArgumentFormatter.Format ( invocation ) ;

        return $"{typeName}.{invocation.Method.Name}({arguments})" ;
    }

    /// <summary>
    ///     Converts an array of arguments to a comma-separated string.
    ///     Kept for backward compatibility and test usage. Since names are unknown, uses arg0=value0,arg1=value1,...
    /// </summary>
    /// <param name="arguments">The method arguments.</param>
    /// <returns>Formatted argument list.</returns>
    [ UsedImplicitly ]
    internal static string ConvertArgumentsToString ( object [ ] arguments )
        => InvocationArgumentFormatter.Format ( arguments ) ;
}
