using FluentAssertions ;
using Idasen.BluetoothLE.Characteristics.Common ;

namespace Idasen.BluetoothLE.Characteristics.Tests.Common ;

[ TestClass ]
public class AllGattCharacteristicsProviderTests
{
    private const string UnknownDescription = "Unknown" ;
    private const string KnownDescription   = "Device Name" ;

    private Guid _knownGuid ;
    private Guid _unknownGuid ;

    [ TestInitialize ]
    public void Initialize ( )
    {
        _unknownGuid = Guid.Empty ;
        _knownGuid   = Guid.Parse ( "00002a00-0000-1000-8000-00805f9b34fb" ) ;
    }

    [ TestMethod ]
    public void TryGetDescription_ForUnknownGuid_False ( )
    {
        CreateSut ( ).TryGetDescription ( _unknownGuid ,
                                          out _ )
                     .Should ( )
                     .BeFalse ( ) ;
    }

    [ TestMethod ]
    public void TryGetDescription_ForUnknownGuid_Empty ( )
    {
        CreateSut ( ).TryGetDescription ( _unknownGuid ,
                                          out var description ) ;

        description.Should ( )
                   .BeEmpty ( ) ;
    }

    [ TestMethod ]
    public void TryGetDescription_ForKnownGuid_True ( )
    {
        CreateSut ( ).TryGetDescription ( _knownGuid ,
                                          out _ )
                     .Should ( )
                     .BeTrue ( ) ;
    }

    [ TestMethod ]
    public void TryGetDescription_ForKnownGuid_Description ( )
    {
        CreateSut ( ).TryGetDescription ( _knownGuid ,
                                          out var description ) ;

        description.Should ( )
                   .Be ( KnownDescription ) ;
    }

    [ TestMethod ]
    public void TryGetUuid_ForUnknownDescription_False ( )
    {
        CreateSut ( ).TryGetUuid ( UnknownDescription ,
                                   out _ )
                     .Should ( )
                     .BeFalse ( ) ;
    }

    [ TestMethod ]
    public void TryGetUuid_ForUnknownDescription_Empty ( )
    {
        CreateSut ( ).TryGetUuid ( UnknownDescription ,
                                   out var uuid ) ;

        uuid.Should ( )
            .BeEmpty ( ) ;
    }

    [ TestMethod ]
    public void TryGetUuid_ForKnownDescription_True ( )
    {
        CreateSut ( ).TryGetUuid ( KnownDescription ,
                                   out _ )
                     .Should ( )
                     .BeTrue ( ) ;
    }

    [ TestMethod ]
    public void TryGetUuid_ForKnownDescription_Guid ( )
    {
        CreateSut ( ).TryGetUuid ( KnownDescription ,
                                   out var uuid ) ;

        uuid.Should ( )
            .Be ( _knownGuid ) ;
    }

    [ TestMethod ]
    public void Constructor_ForDuplicateUuid_ThrowsInvalidDataException ( )
    {
        var uuid = Guid.NewGuid ( ).ToString ( ) ;
        var records = new [ ]
                      {
                          new CsvGattCharacteristic { Uuid = uuid , Name = "First" } ,
                          new CsvGattCharacteristic { Uuid = uuid , Name = "Second" }
                      } ;

        FluentActions.Invoking ( ( ) => new AllGattCharacteristicsProvider ( records ) )
                     .Should ( ).Throw < InvalidDataException > ( )
                     .WithMessage ( $"*Duplicate GATT characteristic UUID '{uuid}'*" ) ;
    }

    [ TestMethod ]
    public void Constructor_ForDuplicateDescription_ThrowsInvalidDataException ( )
    {
        var records = new [ ]
                      {
                          new CsvGattCharacteristic { Uuid = Guid.NewGuid ( ).ToString ( ) , Name = "Duplicate" } ,
                          new CsvGattCharacteristic { Uuid = Guid.NewGuid ( ).ToString ( ) , Name = "Duplicate" }
                      } ;

        FluentActions.Invoking ( ( ) => new AllGattCharacteristicsProvider ( records ) )
                     .Should ( ).Throw < InvalidDataException > ( )
                     .WithMessage ( "*Duplicate GATT characteristic name 'Duplicate'*" ) ;
    }

    [ TestMethod ]
    public void Constructor_ForNullRecords_ThrowsArgumentNullException ( )
    {
        FluentActions.Invoking ( ( ) => new AllGattCharacteristicsProvider ( null! ) )
                     .Should ( ).Throw < ArgumentNullException > ( )
                     .WithParameterName ( "records" ) ;
    }

    [ TestMethod ]
    public void OfficialGattCharacteristics_ForInvoked_ResourceFilename ( )
    {
        CreateSut ( ).OfficialGattCharacteristics
                     .Should ( )
                     .Be ( "Idasen.BluetoothLE.Characteristics.Common." +
                           AllGattCharacteristicsProvider.Filename ) ;
    }

    private static AllGattCharacteristicsProvider CreateSut ( )
    {
        return new AllGattCharacteristicsProvider ( ) ;
    }
}
