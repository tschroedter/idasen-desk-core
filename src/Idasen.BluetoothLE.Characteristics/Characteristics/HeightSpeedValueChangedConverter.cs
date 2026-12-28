using Idasen.BluetoothLE.Core.ServicesDiscovery.Wrappers ;

namespace Idasen.BluetoothLE.Characteristics.Characteristics ;

internal static class HeightSpeedValueChangedConverter
{
    private const int ExpectedValueLength = 4 ;

    internal static (byte [ ] RawValue , RawValueChangedDetails ? Details) Convert (
        GattCharacteristicValueChangedDetails valueChangedDetails )
    {
        var rawValue = valueChangedDetails.Value.ToArray ( ) ;
        var details = rawValue.Length == ExpectedValueLength
                          ? new RawValueChangedDetails ( ReferenceOutput.HeightSpeed ,
                                                         rawValue ,
                                                         valueChangedDetails.Timestamp ,
                                                         valueChangedDetails.Uuid )
                          : null ;

        return ( rawValue , details ) ;
    }
}
