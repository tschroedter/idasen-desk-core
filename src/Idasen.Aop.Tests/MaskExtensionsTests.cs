using FluentAssertions ;

namespace Idasen.Aop.Tests ;

[ TestClass ]
public class MaskExtensionsTests
{
    [ TestMethod ]
    public void MaskMacAddress_ForShortString_ReturnsOriginal ( )
    {
        // Arrange
        var input = "1234" ;

        // Act
        var result = input.MaskMacAddress ( ) ;

        // Assert
        result.Should ( ).Be ( "1234" ) ;
    }

    [ TestMethod ]
    public void MaskMacAddress_ForNull_ReturnsNull ( )
    {
        string ? input = null ;

        var result = input.MaskMacAddress ( ) ;

        result.Should ( ).BeNull ( ) ;
    }

    [ TestMethod ]
    public void MaskMacAddress_ForWhitespace_ReturnsOriginal ( )
    {
        const string input = "   " ;

        var result = input.MaskMacAddress ( ) ;

        result.Should ( ).Be ( input ) ;
    }

    [ TestMethod ]
    public void MaskMacAddress_ForValidMacAddress_MasksCorrectly ( )
    {
        // Arrange
        var input = "AA:BB:CC:DD:EE:FF" ;

        // Act
        var result = input.MaskMacAddress ( ) ;

        // Assert
        result.Should ( ).Be ( "***-EE:FF" ) ;
    }

    [ TestMethod ]
    public void IsSensitiveData_ForNull_ReturnsFalse ( )
    {
        string ? input = null ;

        input.IsSensitiveData ( ).Should ( ).BeFalse ( ) ;
    }

    [ TestMethod ]
    public void IsSensitiveData_ForSensitiveKeyword_IgnoresCase ( )
    {
        "User-PASSWORD".IsSensitiveData ( ).Should ( ).BeTrue ( ) ;
    }

    [ TestMethod ]
    public void IsSensitiveData_ForExcludedValue_ReturnsFalse ( )
    {
        "exclude:password".IsSensitiveData ( ).Should ( ).BeFalse ( ) ;
    }

    [ TestMethod ]
    public void IsSensitiveData_ForIncidentalKeySubstring_ReturnsFalse ( )
    {
        "monkey".IsSensitiveData ( ).Should ( ).BeFalse ( ) ;
    }

    [ TestMethod ]
    public void IsSensitiveData_ForCamelCaseKeyName_ReturnsTrue ( )
    {
        "apiKey".IsSensitiveData ( ).Should ( ).BeTrue ( ) ;
    }

    [ TestMethod ]
    public void MaskAddress_ForShortAddress_ReturnsOriginal ( )
    {
        // Arrange
        const ulong input = 1234 ;

        // Act
        var result = input.MaskAddress ( ) ;

        // Assert
        result.Should ( ).Be ( "***01234" ) ; // Hexadecimal representation of 1234
    }

    [ TestMethod ]
    public void MaskAddress_ForValidAddress_MasksCorrectly ( )
    {
        // Arrange
        const ulong input = 0x123456789ABC ;

        // Act
        var result = input.MaskAddress ( ) ;

        // Assert
        result.Should ( ).Be ( "***43868" ) ;
    }

    [ TestMethod ]
    public void MaskAddress_ForZeroAddress_ReturnsMasked ( )
    {
        // Arrange
        const ulong input = 0 ;

        // Act
        var result = input.MaskAddress ( ) ;

        // Assert
        result.Should ( ).Be ( "***00000" ) ;
    }
}
