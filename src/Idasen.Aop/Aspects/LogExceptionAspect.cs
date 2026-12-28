// ReSharper disable UnusedMember.Global

using System.Diagnostics.CodeAnalysis ;
using Castle.DynamicProxy ;
using Idasen.Aop.Interfaces ;
using JetBrains.Annotations ;
using Serilog ;

namespace Idasen.Aop.Aspects ;

/// <summary>
///     Interceptor that executes the invocation and logs any thrown exception along with a formatted
///     invocation description.
/// </summary>
/// <param name="logger">Logger used to write error messages.</param>
/// <param name="converter">Converter that formats the intercepted invocation.</param>
[ ExcludeFromCodeCoverage ]
[ UsedImplicitly ]
public sealed class LogExceptionAspect ( ILogger                    logger ,
                                         IInvocationToTextConverter converter )
    : IInterceptor
{
    private readonly ILogger _logger = logger ?? throw new ArgumentNullException ( nameof ( logger ) ) ;

    private readonly IInvocationToTextConverter _converter =
        converter ?? throw new ArgumentNullException ( nameof ( converter ) ) ;

    /// <summary>
    ///     Proceeds with the invocation and logs any exception. Exceptions are intentionally not rethrown.
    /// </summary>
    /// <param name="invocation">The intercepted method invocation.</param>
    public void Intercept ( IInvocation invocation )
    {
        ArgumentNullException.ThrowIfNull ( invocation ) ;

        try
        {
            invocation.Proceed ( ) ;
        }
#pragma warning disable CA1031
        catch ( Exception exception )
#pragma warning restore CA1031
        {
            _logger.Error ( exception ,
                            "{Invocation}" ,
                            _converter.Convert ( invocation ) ) ;
        }
    }
}
