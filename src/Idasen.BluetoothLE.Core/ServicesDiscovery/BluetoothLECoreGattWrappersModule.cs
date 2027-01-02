using Autofac ;
using Autofac.Extras.DynamicProxy ;
using Idasen.BluetoothLE.Core.Interfaces.ServicesDiscovery.Wrappers ;
using Idasen.BluetoothLE.Core.ServicesDiscovery.Wrappers ;
using BluetoothLeDeviceWrapper = Idasen.BluetoothLE.Core.ServicesDiscovery.Wrappers.BluetoothLeDeviceWrapper ;
using BluetoothLeDeviceWrapperFactory = Idasen.BluetoothLE.Core.ServicesDiscovery.Wrappers.BluetoothLeDeviceWrapperFactory ;

namespace Idasen.BluetoothLE.Core.ServicesDiscovery ;

internal sealed class BluetoothLECoreGattWrappersModule
    : Module
{
    protected override void Load ( ContainerBuilder builder )
    {
        builder.RegisterType < GattCharacteristicValueChangedObservables > ( )
               .As < IGattCharacteristicValueChangedObservables > ( )
               .EnableInterfaceInterceptors ( ) ;

        builder.RegisterType < GattCharacteristicWrapper > ( )
               .As < IGattCharacteristicWrapper > ( )
               .EnableInterfaceInterceptors ( ) ;

        builder.RegisterType < GattCharacteristicWrapperFactory > ( )
               .As < IGattCharacteristicWrapperFactory > ( )
               .EnableInterfaceInterceptors ( ) ;

        builder.RegisterType < BluetoothLeDeviceWrapper > ( )
               .As < IBluetoothLeDeviceWrapper > ( )
               .EnableInterfaceInterceptors ( ) ;

        builder.RegisterType < BluetoothLeDeviceWrapperFactory > ( )
               .As < IBluetoothLeDeviceWrapperFactory > ( )
               .EnableInterfaceInterceptors ( ) ;

        builder.RegisterType < GattDeviceServiceWrapper > ( )
               .As < IGattDeviceServiceWrapper > ( )
               .EnableInterfaceInterceptors ( ) ;

        builder.RegisterType < GattDeviceServicesResultWrapper > ( )
               .As < IGattDeviceServicesResultWrapper > ( ) ;

        builder.RegisterType < GattDeviceServicesResultWrapperFactory > ( )
               .As < IGattDeviceServicesResultWrapperFactory > ( )
               .EnableInterfaceInterceptors ( ) ;

        builder.RegisterType < GattCharacteristicsResultWrapper > ( )
               .As < IGattCharacteristicsResultWrapper > ( )
               .EnableInterfaceInterceptors ( ) ;

        builder.RegisterType < GattCharacteristicsResultWrapperFactory > ( )
               .As < IGattCharacteristicsResultWrapperFactory > ( )
               .EnableInterfaceInterceptors ( ) ;

        builder.RegisterType < GattReadResultWrapper > ( )
               .As < IGattReadResultWrapper > ( ) ;

        builder.RegisterType < GattReadResultWrapperFactory > ( )
               .As < IGattReadResultWrapperFactory > ( )
               .EnableInterfaceInterceptors ( ) ;

        builder.RegisterType < GattWriteResultWrapper > ( )
               .As < IGattWriteResultWrapper > ( ) ;

        builder.RegisterType < GattWriteResultWrapperFactory > ( )
               .As < IGattWriteResultWrapperFactory > ( )
               .EnableInterfaceInterceptors ( ) ;
    }
}
