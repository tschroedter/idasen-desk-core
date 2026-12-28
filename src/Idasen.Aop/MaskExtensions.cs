namespace Idasen.Aop ;

public static class MaskExtensions
{
    private static readonly string [ ] SensitiveKeywords =
    {
        "password" ,
        "token" ,
        "secret" ,
        "key" ,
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
                                                                      .OrdinalIgnoreCase ) ) ;
    }
}
