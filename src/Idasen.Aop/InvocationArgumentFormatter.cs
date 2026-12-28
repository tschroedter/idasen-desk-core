using System.Reflection ;
using System.Text ;
using Castle.DynamicProxy ;

namespace Idasen.Aop ;

internal sealed class InvocationArgumentFormatter
{
    internal static string Format ( IInvocation invocation )
    {
        ArgumentNullException.ThrowIfNull ( invocation ) ;

        var arguments  = invocation.Arguments ;
        var parameters = invocation.Method.GetParameters ( ) ;

        return Format ( arguments , parameters ) ;
    }

    internal static string Format ( object ? [ ] arguments , ParameterInfo [ ] ? parameters = null )
    {
        ArgumentNullException.ThrowIfNull ( arguments ) ;

        if ( arguments.Length == 0 )
            return string.Empty ;

        var builder = new StringBuilder ( ) ;

        for ( var i = 0 ; i < arguments.Length ; i ++ )
        {
            var parameter = parameters != null && i < parameters.Length
                                ? parameters [ i ]
                                : null ;
            var name = parameter?.Name ?? $"arg{i}" ;

            _ = builder.Append ( GetParameterModifier ( parameter ) ) ;
            _ = builder.Append ( name ) ;
            _ = builder.Append ( '=' ) ;
            _ = builder.Append ( InvocationValueFormatter.Format ( arguments [ i ] ,
                                                                    IsSensitive ( parameter ,
                                                                                 arguments [ i ] ) ) ) ;

            if ( i < arguments.Length - 1 )
                _ = builder.Append ( ',' ) ;
        }

        return builder.ToString ( ) ;
    }

    private static bool IsSensitive ( ParameterInfo ? parameter , object ? value )
    {
        if ( parameter?.Name?.IsSensitiveData ( ) == true )
            return true ;

        return value is string text && text.IsSensitiveData ( ) ;
    }

    private static string GetParameterModifier ( ParameterInfo ? parameter )
    {
        if ( parameter == null )
            return string.Empty ;

        if ( parameter.IsOut )
            return "out " ;

        if ( parameter.ParameterType.IsByRef )
            return "ref " ;

        return parameter.IsDefined ( typeof ( ParamArrayAttribute ) ,
                                     false )
                   ? "params "
                   : string.Empty ;
    }
}
