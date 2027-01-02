using System.Collections ;

namespace Idasen.Aop ;

internal static class InvocationValueFormatter
{
    private const int MaximumItemsToProcess = 1000 ;

    internal static string Format ( object ? value , bool redactSensitiveData = false )
    {
        if ( value is null )
            return "null" ;

        if ( redactSensitiveData )
            return "[REDACTED]" ;

        if ( value is Array array )
            return FormatArray ( array ) ;

        if ( value is IDictionary dictionary )
            return FormatDictionary ( dictionary.Count ) ;

        if ( TryGetGenericDictionaryCount ( value , out var genericDictionaryCount ) )
            return FormatDictionary ( genericDictionaryCount ) ;

        if ( value is not IEnumerable enumerable || value is string )
            return value.ToString ( ) ?? value.GetType ( ).Name ;

        return FormatEnumerable ( enumerable ) ;
    }

    private static string FormatArray ( Array array )
        => array.Length > MaximumItemsToProcess
               ? "[Array too large to process]"
               : $"[{array.Length}]" ;

    private static string FormatDictionary ( int count )
        => count > MaximumItemsToProcess
               ? "[Dictionary too large to process]"
               : $"[{count}]" ;

    private static string FormatEnumerable ( IEnumerable enumerable )
    {
        try
        {
            var count = enumerable.Cast < object > ( ).Take ( MaximumItemsToProcess ).Count ( ) ;
            return $"enumerable[{count}]" ;
        }
#pragma warning disable CA1031
        catch ( Exception )
#pragma warning restore CA1031
        {
            return "[Enumerable could not be processed]" ;
        }
    }

    private static bool TryGetGenericDictionaryCount ( object value , out int count )
    {
        count = 0 ;

        foreach ( var interfaceType in value.GetType ( ).GetInterfaces ( ) )
        {
            if ( ! interfaceType.IsGenericType )
                continue ;

            var genericTypeDefinition = interfaceType.GetGenericTypeDefinition ( ) ;

            if ( genericTypeDefinition != typeof ( IDictionary < , > ) &&
                 genericTypeDefinition != typeof ( IReadOnlyDictionary < , > ) )
                continue ;

            var countProperty = interfaceType.GetProperty ( "Count" ) ;

            if ( countProperty is null )
            {
                foreach ( var collectionInterface in interfaceType.GetInterfaces ( ) )
                {
                    if ( ! collectionInterface.IsGenericType )
                        continue ;

                    var collectionTypeDefinition = collectionInterface.GetGenericTypeDefinition ( ) ;

                    if ( collectionTypeDefinition != typeof ( ICollection < > ) &&
                         collectionTypeDefinition != typeof ( IReadOnlyCollection < > ) )
                        continue ;

                    countProperty = collectionInterface.GetProperty ( "Count" ) ;

                    if ( countProperty != null )
                        break ;
                }
            }

            if ( countProperty?.PropertyType != typeof ( int ) )
                continue ;

            if ( countProperty.GetValue ( value ) is int dictionaryCount )
            {
                count = dictionaryCount ;
                return true ;
            }
        }

        return false ;
    }
}
