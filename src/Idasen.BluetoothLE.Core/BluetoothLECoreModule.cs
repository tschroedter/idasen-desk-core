using System.Diagnostics.CodeAnalysis ;
using Autofac ;
using Idasen.Aop ;
using Idasen.BluetoothLE.Core.DevicesDiscovery ;
using Idasen.BluetoothLE.Core.ServicesDiscovery ;

namespace Idasen.BluetoothLE.Core ;

// ReSharper disable once InconsistentNaming
/// <summary>
///     Autofac module wiring up core Bluetooth LE services, discovery wrappers, and AOP.
/// </summary>
[ ExcludeFromCodeCoverage ]
public sealed class BluetoothLECoreModule
    : Module
{
    /// <summary>
    ///     Registers all services and factories into the Autofac container.
    /// </summary>
    /// <param name="builder">The container builder.</param>
    protected override void Load ( ContainerBuilder builder )
    {
        Guard.ArgumentNotNull ( builder ,
                                nameof ( builder ) ) ;

        builder.RegisterModule < BluetoothLEAop > ( ) ;
        builder.RegisterModule < BluetoothLECoreSharedModule > ( ) ;
        builder.RegisterModule < BluetoothLECoreDevicesDiscoveryModule > ( ) ;
        builder.RegisterModule < BluetoothLECoreServicesDiscoveryModule > ( ) ;
        builder.RegisterModule < BluetoothLECoreGattWrappersModule > ( ) ;
    }
}
