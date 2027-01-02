using Autofac ;
using Autofac.Extras.DynamicProxy ;
using Idasen.BluetoothLE.Core.Interfaces ;
using Idasen.BluetoothLE.Core.Interfaces.ServicesDiscovery ;
using Idasen.BluetoothLE.Core.Interfaces.ServicesDiscovery.Wrappers ;
using Device = Idasen.BluetoothLE.Core.ServicesDiscovery.Device ;
using DeviceFactory = Idasen.BluetoothLE.Core.ServicesDiscovery.DeviceFactory ;
using IDevice = Idasen.BluetoothLE.Core.Interfaces.ServicesDiscovery.IDevice ;
using IDeviceFactory = Idasen.BluetoothLE.Core.Interfaces.ServicesDiscovery.IDeviceFactory ;

namespace Idasen.BluetoothLE.Core.ServicesDiscovery ;

internal sealed class BluetoothLECoreServicesDiscoveryModule
    : Module
{
    protected override void Load ( ContainerBuilder builder )
    {
        builder.RegisterType < BluetoothLEDeviceProvider > ( )
               .As < IBluetoothLEDeviceProvider > ( )
               .EnableInterfaceInterceptors ( ) ;

        builder.RegisterType < MatchMaker > ( )
               .As < IMatchMaker > ( )
               .EnableInterfaceInterceptors ( ) ;

        builder.RegisterType < OfficialGattServicesCollection > ( )
               .As < IOfficialGattServicesCollection > ( )
               .EnableInterfaceInterceptors ( ) ;

        builder.RegisterType < GattServices > ( )
               .As < IGattServices > ( )
               .EnableInterfaceInterceptors ( ) ;

        builder.RegisterType < GattServicesProvider > ( )
               .As < IGattServicesProvider > ( )
               .EnableInterfaceInterceptors ( ) ;

        builder.RegisterType < GattServicesProviderFactory > ( )
               .As < IGattServicesProviderFactory > ( )
               .EnableInterfaceInterceptors ( ) ;

        builder.RegisterType < Device > ( )
               .As < IDevice > ( )
               .EnableInterfaceInterceptors ( ) ;

        builder.RegisterType < DeviceFactory > ( )
               .As < IDeviceFactory > ( )
               .EnableInterfaceInterceptors ( ) ;
    }
}
