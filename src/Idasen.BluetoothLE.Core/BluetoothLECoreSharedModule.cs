using System.Reactive.Concurrency ;
using System.Reactive.Subjects ;
using Autofac ;
using Autofac.Extras.DynamicProxy ;
using Idasen.BluetoothLE.Core.Interfaces ;
using Idasen.BluetoothLE.Core.Interfaces.DevicesDiscovery ;

namespace Idasen.BluetoothLE.Core ;

internal sealed class BluetoothLECoreSharedModule
    : Module
{
    protected override void Load ( ContainerBuilder builder )
    {
        builder.RegisterGeneric ( typeof ( Subject <> ) )
               .As ( typeof ( ISubject <> ) ) ;

        builder.RegisterInstance ( TaskPoolScheduler.Default )
               .As < IScheduler > ( ) ;

        builder.RegisterType < ObservableTimerFactory > ( )
               .As < IObservableTimerFactory > ( )
               .EnableInterfaceInterceptors ( ) ;

        builder.RegisterType < DateTimeOffsetWrapper > ( )
               .As < IDateTimeOffset > ( ) ;
    }
}
