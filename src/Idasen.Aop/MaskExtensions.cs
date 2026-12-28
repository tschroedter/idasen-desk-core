namespace Idasen.Aop ;

public static class MaskExtensions
{
    private static readonly string [ ] SensitiveKeywords =
    {
        "password" ,
        "token" ,
        "secret" ,
        "address" ,
        "mac" ,
        "deviceAddress"
    } ;

    public static string ? MaskMacAddress ( this string ? macAddress )
    {
        if ( string.IsNullOrWhiteSpace ( macAddress ) ||
             macAddress.Length < 5 )
            return macAddress ;

        return $"***-{macAddress [ ^5.. ]}" ;
    }

    public static string MaskAddress ( this ulong address )
    {
        var text = address.ToString ( ).PadLeft ( 20 ,
                                                  '0' ) ;

        if ( text.Length < 5 ||
             string.IsNullOrWhiteSpace ( text ) )
            return text ;

        return $"***{text [ ^5.. ]}" ;
    }

    public static bool IsSensitiveData ( this string ? value )
    {
        if ( value is null )
            return false ;

        if ( value.StartsWith ( "exclude:" ,
                                StringComparison.OrdinalIgnoreCase ) )
            return false ;

        return SensitiveKeywords.Any ( keyword => value.Contains ( keyword ,
                                                                   StringComparison
                                                                      .OrdinalIgnoreCase ) ) ||
               ContainsKeyToken ( value ) ;
    }

    private static bool ContainsKeyToken ( string value )
    {
        var keyIndex = value.IndexOf ( "key" ,
                                       StringComparison.OrdinalIgnoreCase ) ;

        while ( keyIndex >= 0 )
        {
            var previousCharacterIsBoundary = keyIndex == 0 ||
                                              ! char.IsLetterOrDigit ( value [ keyIndex - 1 ] ) ||
                                              ( char.IsUpper ( value [ keyIndex ] ) &&
                                                char.IsLower ( value [ keyIndex - 1 ] ) ) ;
            var keyEnd = keyIndex + "key".Length ;
            var nextCharacterIsBoundary = keyEnd == value.Length ||
                                          ! char.IsLetterOrDigit ( value [ keyEnd ] ) ;

            if ( previousCharacterIsBoundary && nextCharacterIsBoundary )
                return true ;

            keyIndex = value.IndexOf ( "key" ,
                                       keyEnd ,
                                       StringComparison.OrdinalIgnoreCase ) ;
        }

        return false ;
    }
}
