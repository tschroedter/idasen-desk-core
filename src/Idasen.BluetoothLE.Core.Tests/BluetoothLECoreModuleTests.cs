using System.Reactive.Concurrency ;
using System.Reactive.Subjects ;
using Autofac ;
using FluentAssertions ;
using Idasen.BluetoothLE.Core.Interfaces ;
using Idasen.BluetoothLE.Core.Interfaces.DevicesDiscovery ;
using Idasen.BluetoothLE.Core.Interfaces.ServicesDiscovery ;
using Idasen.BluetoothLE.Core.Interfaces.ServicesDiscovery.Wrappers ;

namespace Idasen.BluetoothLE.Core.Tests ;

[ TestClass ]
public class BluetoothLECoreModuleTests
{
    [ TestMethod ]
    public void Load_RegistersCoreServices ( )
    {
        var builder = new ContainerBuilder ( ) ;
        builder.RegisterModule < BluetoothLECoreModule > ( ) ;

        using var container = builder.Build ( ) ;

        var registeredServices = new [ ]
                                 {
                                     typeof ( ISubject < byte > ) ,
                                     typeof ( IScheduler ) ,
                                     typeof ( IObservableTimerFactory ) ,
                                     typeof ( IDateTimeOffset ) ,
                                     typeof ( IDeviceComparer ) ,
                                     typeof ( Idasen.BluetoothLE.Core.Interfaces.DevicesDiscovery.IDevice ) ,
                                     typeof ( IDeviceMonitor ) ,
                                     typeof ( IDeviceMonitorWithExpiry ) ,
                                     typeof ( IDevices ) ,
                                     typeof ( IWatcher ) ,
                                     typeof ( IWrapper ) ,
                                     typeof ( Idasen.BluetoothLE.Core.Interfaces.DevicesDiscovery.IDeviceFactory ) ,
                                     typeof ( IBluetoothLEDeviceProvider ) ,
                                     typeof ( IStatusMapper ) ,
                                     typeof ( IGattCharacteristicValueChangedObservables ) ,
                                     typeof ( IGattCharacteristicWrapper ) ,
                                     typeof ( IGattCharacteristicWrapperFactory ) ,
                                     typeof ( IMatchMaker ) ,
                                     typeof ( IOfficialGattServicesCollection ) ,
                                     typeof ( IGattServices ) ,
                                     typeof ( IGattServicesProvider ) ,
                                     typeof ( IGattServicesProviderFactory ) ,
                                     typeof ( Idasen.BluetoothLE.Core.Interfaces.ServicesDiscovery.IDevice ) ,
                                     typeof ( Idasen.BluetoothLE.Core.Interfaces.ServicesDiscovery.IDeviceFactory ) ,
                                     typeof ( IBluetoothLeDeviceWrapper ) ,
                                     typeof ( IBluetoothLeDeviceWrapperFactory ) ,
                                     typeof ( IGattDeviceServiceWrapper ) ,
                                     typeof ( IGattDeviceServicesResultWrapper ) ,
                                     typeof ( IGattDeviceServicesResultWrapperFactory ) ,
                                     typeof ( IGattCharacteristicsResultWrapper ) ,
                                     typeof ( IGattCharacteristicsResultWrapperFactory ) ,
                                     typeof ( IGattReadResultWrapper ) ,
                                     typeof ( IGattReadResultWrapperFactory ) ,
                                     typeof ( IGattWriteResultWrapper ) ,
                                     typeof ( IGattWriteResultWrapperFactory )
                                 } ;

        registeredServices.Should ( )
                         .OnlyContain ( service => container.IsRegistered ( service ) ) ;
    }
}
