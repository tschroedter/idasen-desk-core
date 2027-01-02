using Autofac ;
using Autofac.Extras.DynamicProxy ;
using Idasen.BluetoothLE.Core.Interfaces.DevicesDiscovery ;

namespace Idasen.BluetoothLE.Core.DevicesDiscovery ;

internal sealed class BluetoothLECoreDevicesDiscoveryModule
    : Module
{
    protected override void Load ( ContainerBuilder builder )
    {
        builder.RegisterType < DeviceComparer > ( )
               .As < IDeviceComparer > ( )
               .EnableInterfaceInterceptors ( ) ;

        builder.RegisterType < Device > ( )
               .As < IDevice > ( )
               .EnableInterfaceInterceptors ( ) ;

        builder.RegisterType < DeviceMonitor > ( )
               .As < IDeviceMonitor > ( )
               .EnableInterfaceInterceptors ( ) ;

        builder.RegisterType < DeviceMonitorWithExpiry > ( )
               .As < IDeviceMonitorWithExpiry > ( )
               .EnableInterfaceInterceptors ( ) ;

        builder.RegisterType < Devices > ( )
               .As < IDevices > ( )
               .EnableInterfaceInterceptors ( ) ;

        builder.RegisterType < Watcher > ( )
               .As < IWatcher > ( )
               .EnableInterfaceInterceptors ( ) ;

        builder.RegisterType < Wrapper > ( )
               .As < IWrapper > ( )
               .EnableInterfaceInterceptors ( ) ;

        builder.RegisterType < DeviceFactory > ( )
               .As < IDeviceFactory > ( )
               .EnableInterfaceInterceptors ( ) ;

        builder.RegisterType < StatusMapper > ( )
               .As < IStatusMapper > ( )
               .EnableInterfaceInterceptors ( ) ;
    }
}
