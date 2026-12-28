using Idasen.BluetoothLE.Characteristics.Interfaces.Characteristics.Customs ;
using Idasen.BluetoothLE.Core.Interfaces.ServicesDiscovery ;
using Serilog ;

namespace Idasen.BluetoothLE.Characteristics.Characteristics.Customs ;

internal sealed class GattServiceProviderResolver
{
    private readonly ILogger                             _logger ;
    private readonly IGattCharacteristicsProviderFactory _providerFactory ;

    internal GattServiceProviderResolver ( ILogger                             logger ,
                                           IGattCharacteristicsProviderFactory providerFactory )
    {
        _logger          = logger ;
        _providerFactory = providerFactory ;
    }

    internal IGattCharacteristicProvider Resolve ( IDevice device ,
                                                    Guid     serviceUuid )
    {
        var (service , characteristicsResultWrapper) = device.GattServices
                                                             .FirstOrDefault ( x => x.Key.Uuid ==
                                                                                    serviceUuid ) ;

        if ( service == null )
        {
            foreach ( var service1 in device.GattServices )
            {
                _logger.Debug ( "Service: DeviceId = {DeviceId}, Uuid = {Uuid}" ,
                                service1.Key.DeviceId ,
                                service1.Key.Uuid ) ;

                foreach ( var characteristic in service1.Value.Characteristics )
                    _logger.Debug ( "Characteristic: {ServiceUuid} {Uuid} {UserDescription}" ,
                                    characteristic.ServiceUuid ,
                                    characteristic.Uuid ,
                                    characteristic.UserDescription ) ;
            }

            throw new InvalidOperationException ( "Failed, can't find GattDeviceService for " +
                                                  $"UUID {serviceUuid}" ) ;
        }

        _logger.Debug ( "Found GattDeviceService with UUID {Uuid}" ,
                        serviceUuid ) ;

        return _providerFactory.Create ( characteristicsResultWrapper ) ;
    }
}
