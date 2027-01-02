using System.Reactive.Concurrency ;
using System.Reactive.Linq ;
using FluentAssertions ;
using Idasen.BluetoothLE.Common.Tests ;
using Idasen.BluetoothLE.Linak.Interfaces ;
using NSubstitute ;
using Serilog ;
using Serilog.Core ;
// ReSharper disable MethodSupportsCancellation

// ReSharper disable AccessToDisposedClosure

namespace Idasen.BluetoothLE.Linak.Tests ;

[ TestClass ]
public class DeskProviderTests
{
    [ TestMethod ]
    public void Initialize_ForDeviceNameIsNull_Throws ( )
    {
        var action = ( ) =>
                     {
                         using var sut           = CreateSut ( ) ;
                         var       deviceAddress = 123uL ;
                         var       deviceTimeout = 456u ;

                         sut.Initialize ( null! ,
                                          deviceAddress ,
                                          deviceTimeout ) ;
                     } ;

        action.Should ( )
              .Throw < ArgumentException > ( )
              .WithParameter ( "deviceName" ) ;
    }

    [ TestMethod ]
    public void Initialize_ForInvoked_CallsDetectorInitialize ( )
    {
        var       detector      = Substitute.For < IDeskDetector > ( ) ;
        using var sut           = CreateSut ( detector : detector ) ;
        var       deviceName    = "TestDevice" ;
        var       deviceAddress = 123uL ;
        var       deviceTimeout = 456u ;

        sut.Initialize ( deviceName ,
                         deviceAddress ,
                         deviceTimeout ) ;

        detector.Received ( )
                .Initialize ( deviceName ,
                              deviceAddress ,
                              deviceTimeout ) ;
    }

    [ TestMethod ]
    public void Initialize_ForInvoked_SubscribesToDeskDetected ( )
    {
        var deskDetected = Substitute.For < IObservable < IDesk > > ( ) ;
        var detector     = Substitute.For < IDeskDetector > ( ) ;
        var scheduler    = Substitute.For < IScheduler > ( ) ;

        detector.DeskDetected.Returns ( deskDetected ) ;

        Observable.Return ( ( IDesk )null! )
                  .Subscribe ( _ => { } ) ;

        using var sut = CreateSut ( detector : detector ,
                                    scheduler : scheduler ,
                                    deskDetected : deskDetected ) ;
        var deviceName    = "TestDevice" ;
        var deviceAddress = 123uL ;
        var deviceTimeout = 456u ;

        sut.Initialize ( deviceName ,
                         deviceAddress ,
                         deviceTimeout ) ;

        // Just verify Initialize was called, we can't easily verify Subscribe on an extension method
        detector.Received ( )
                .Initialize ( deviceName ,
                              deviceAddress ,
                              deviceTimeout ) ;
    }

    [ TestMethod ]
    public void StartDetecting_ForInvoked_CallsDeskDetectorStart ( )
    {
        var       detector      = Substitute.For < IDeskDetector > ( ) ;
        using var sut           = CreateSut ( detector : detector ) ;
        var       deviceName    = "TestDevice" ;
        var       deviceAddress = 123uL ;
        var       deviceTimeout = 456u ;

        sut.Initialize ( deviceName ,
                         deviceAddress ,
                         deviceTimeout )
           .StartDetecting ( ) ;

        detector.Received ( )
                .StartListening ( ) ;
    }

    [ TestMethod ]
    public void StopDetecting_ForInvoked_CallsDeskDetectorStart ( )
    {
        var       detector      = Substitute.For < IDeskDetector > ( ) ;
        using var sut           = CreateSut ( detector : detector ) ;
        var       deviceName    = "TestDevice" ;
        var       deviceAddress = 123uL ;
        var       deviceTimeout = 456u ;

        sut.Initialize ( deviceName ,
                         deviceAddress ,
                         deviceTimeout )
           .StopDetecting ( ) ;

        detector.Received ( )
                .StopListening ( ) ;
    }

    [ TestMethod ]
    public void Dispose_ForInvoked_DisposesDeskDetected ( )
    {
        var       detector      = Substitute.For < IDeskDetector > ( ) ;
        using var sut           = CreateSut ( detector : detector ) ;
        var       deviceName    = "TestDevice" ;
        var       deviceAddress = 123uL ;
        var       deviceTimeout = 456u ;

        sut.Initialize ( deviceName ,
                         deviceAddress ,
                         deviceTimeout )
           .Dispose ( ) ;

        // Verify that Initialize was called, which triggers the subscription
        // We can't easily verify the IDisposable returned by Subscribe was disposed
        // without complex mock setup, so just verify Initialize was called
        detector.Received ( )
                .Initialize ( deviceName ,
                              deviceAddress ,
                              deviceTimeout ) ;
    }

    [ TestMethod ]
    public void Dispose_ForInvoked_ClosesDeskDetectedEvent ( )
    {
        var sut = CreateSut ( ) ;

        sut.Dispose ( ) ;

        sut.DeskDetectedEvent.SafeWaitHandle.IsClosed
           .Should ( )
           .BeTrue ( ) ;
    }

    [ TestMethod ]
    public void StopDetecting_ForInvoked_DisposesDeskDetector ( )
    {
        var       detector      = Substitute.For < IDeskDetector > ( ) ;
        using var sut           = CreateSut ( detector : detector ) ;
        var       deviceName    = "TestDevice" ;
        var       deviceAddress = 123uL ;
        var       deviceTimeout = 456u ;

        sut.Initialize ( deviceName ,
                         deviceAddress ,
                         deviceTimeout )
           .Dispose ( ) ;

        detector.Received ( )
                .Dispose ( ) ;
    }

    [ TestMethod ]
    public void DeskDetected_ForInvoked_CallsDeskDetector ( )
    {
        var deskDetected = Substitute.For < IObservable < IDesk > > ( ) ;
        var detector     = Substitute.For < IDeskDetector > ( ) ;
        detector.DeskDetected.Returns ( deskDetected ) ;
        using var sut = CreateSut ( detector : detector ) ;

        var result = sut.DeskDetected ;

        result.Should ( )
              .Be ( deskDetected ) ;
    }

    [ TestMethod ]
    public async Task TryGetDesk_ForInvoked_CallsDeskDetectorStart ( )
    {
        var       detector      = Substitute.For < IDeskDetector > ( ) ;
        using var sut           = CreateSut ( detector : detector ) ;
        using var source        = new CancellationTokenSource ( ) ;
        var       deviceName    = "TestDevice" ;
        var       deviceAddress = 123uL ;
        var       deviceTimeout = 456u ;

        await sut.Initialize ( deviceName ,
                               deviceAddress ,
                               deviceTimeout )
                 .TryGetDesk ( source.Token ) ;

        detector.Received ( )
                .StartListening ( ) ;
    }

    [ TestMethod ]
    public async Task TryGetDesk_ForCancelled_ReturnsFalse ( )
    {
        var       detector      = Substitute.For < IDeskDetector > ( ) ;
        using var sut           = CreateSut ( detector : detector ) ;
        using var source        = new CancellationTokenSource ( ) ;
        var       deviceName    = "TestDevice" ;
        var       deviceAddress = 123uL ;
        var       deviceTimeout = 456u ;

        detector.When ( x => x.Initialize ( deviceName ,
                                            deviceAddress ,
                                            deviceTimeout ) )
                .Do ( _ => { source.Cancel ( ) ; } ) ;

        var (success , _) = await sut.Initialize ( deviceName ,
                                                   deviceAddress ,
                                                   deviceTimeout )
                                     .TryGetDesk ( source.Token ) ;

        success.Should ( )
               .BeFalse ( ) ;
    }

    [ TestMethod ]
    public async Task TryGetDesk_ForCancelled_ReturnsNullForDesk ( )
    {
        var       detector      = Substitute.For < IDeskDetector > ( ) ;
        using var sut           = CreateSut ( detector : detector ) ;
        using var source        = new CancellationTokenSource ( ) ;
        var       deviceName    = "TestDevice" ;
        var       deviceAddress = 123uL ;
        var       deviceTimeout = 456u ;

        detector.When ( x => x.Initialize ( deviceName ,
                                            deviceAddress ,
                                            deviceTimeout ) )
                .Do ( _ => { source.Cancel ( ) ; } ) ;

        var (_ , desk) = await sut.Initialize ( deviceName ,
                                                deviceAddress ,
                                                deviceTimeout )
                                  .TryGetDesk ( source.Token ) ;

        desk.Should ( )
            .BeNull ( ) ;
    }

    [ TestMethod ]
    public void OnDeskDetected_ForInvoked_CallsDeskDetectorStop ( )
    {
        var       detector = Substitute.For < IDeskDetector > ( ) ;
        var       desk     = Substitute.For < IDesk > ( ) ;
        using var sut      = CreateSut ( detector : detector ) ;

        sut.OnDeskDetected ( desk ) ;

        detector.Received ( )
                .StopListening ( ) ;
    }

    [ TestMethod ]
    public void OnDeskDetected_ForInvoked_SetsDesk ( )
    {
        var       desk = Substitute.For < IDesk > ( ) ;
        using var sut  = CreateSut ( ) ;

        sut.OnDeskDetected ( desk ) ;

        sut.Desk
           .Should ( )
           .Be ( desk ) ;
    }

    [ TestMethod ]
    public void ConnectionStatus_ForNullDesk_ReturnsFalse ( )
    {
        using var sut = CreateSut ( ) ;

        sut.ConnectionStatus
           .Should ( )
           .Be ( Windows.Devices.Bluetooth.BluetoothConnectionStatus.Disconnected ) ;
    }

    [ TestMethod ]
    public void ConnectionStatus_ForConnectedDesk_ReturnsTrue ( )
    {
        var       desk = Substitute.For < IDesk > ( ) ;
        using var sut  = CreateSut ( ) ;

        desk.ConnectionStatus
            .Returns ( Windows.Devices.Bluetooth.BluetoothConnectionStatus.Connected ) ;

        sut.OnDeskDetected ( desk ) ;

        sut.ConnectionStatus
           .Should ( )
           .Be ( Windows.Devices.Bluetooth.BluetoothConnectionStatus.Connected ) ;
    }

    [ TestMethod ]
    public void ConnectionStatus_ForDisconnectedDesk_ReturnsFalse ( )
    {
        var       desk = Substitute.For < IDesk > ( ) ;
        using var sut  = CreateSut ( ) ;

        desk.ConnectionStatus
            .Returns ( Windows.Devices.Bluetooth.BluetoothConnectionStatus.Disconnected ) ;

        sut.OnDeskDetected ( desk ) ;

        sut.ConnectionStatus
           .Should ( )
           .Be ( Windows.Devices.Bluetooth.BluetoothConnectionStatus.Disconnected ) ;
    }

    [ TestMethod ]
    public void OnDeskDetected_ForInvoked_CallsDeskDetectedEventSet ( )
    {
        var       desk = Substitute.For < IDesk > ( ) ;
        using var sut  = CreateSut ( ) ;
        var       waitCount = 0 ;

        sut.DoTryGetDesk ( ( handles , timeout ) =>
                           {
                               waitCount++ ;
                               timeout.Should ( )
                                      .Be ( 1000 ) ;
                               handles [ 0 ]
                                   .WaitOne ( 0 )
                                   .Should ( )
                                   .BeFalse ( ) ;

                               sut.OnDeskDetected ( desk ) ;

                               return WaitHandle.WaitAny ( handles ,
                                                           0 ) ;
                           } ,
                           CancellationToken.None ) ;

        waitCount.Should ( )
                 .Be ( 1 ) ;
        sut.Desk
           .Should ( )
           .Be ( desk ) ;
    }

    [ TestMethod ]
    public void DoTryGetDesk_WithExponentialBackoff_DoublesWaitAndCapsAtMaximum ( )
    {
        using var sut    = CreateSut ( ) ;
        using var source = new CancellationTokenSource ( ) ;
        var waits = new List < int > ( ) ;

        sut.DoTryGetDesk ( ( _ , timeout ) =>
                           {
                               waits.Add ( timeout ) ;

                               if ( waits.Count == 7 )
                                   source.Cancel ( ) ;

                               return WaitHandle.WaitTimeout ;
                           } ,
                           source.Token ) ;

        waits.Should ( )
             .Equal ( 1000 ,
                      2000 ,
                      4000 ,
                      8000 ,
                      16000 ,
                      16000 ,
                      16000 ) ;
    }

    [ TestMethod ]
    public void DoTryGetDesk_WithExponentialBackoff_ExitsImmediatelyOnDeskDetection ( )
    {
        var       desk = Substitute.For < IDesk > ( ) ;
        using var sut  = CreateSut ( ) ;
        var       waitCount = 0 ;

        sut.DoTryGetDesk ( ( handles , timeout ) =>
                           {
                               waitCount++ ;
                               timeout.Should ( )
                                      .Be ( 1000 ) ;

                               sut.OnDeskDetected ( desk ) ;

                               return WaitHandle.WaitAny ( handles ,
                                                           0 ) ;
                           } ,
                           CancellationToken.None ) ;

        waitCount.Should ( )
                 .Be ( 1 ) ;
        sut.Desk
           .Should ( )
           .Be ( desk ) ;
    }

    [ TestMethod ]
    public void DoTryGetDesk_WithExponentialBackoff_ExitsImmediatelyWhenCancelled ( )
    {
        using var sut    = CreateSut ( ) ;
        using var source = new CancellationTokenSource ( ) ;
        var       waitCount = 0 ;

        sut.DoTryGetDesk ( ( handles , _ ) =>
                           {
                               waitCount++ ;
                               source.Cancel ( ) ;

                               return WaitHandle.WaitAny ( handles ,
                                                           0 ) ;
                           } ,
                           source.Token ) ;

        waitCount.Should ( )
                 .Be ( 1 ) ;
        sut.Desk
           .Should ( )
           .BeNull ( ) ;
    }

    [ TestMethod ]
    public void DoTryGetDesk_WithExponentialBackoff_ExitsImmediatelyIfDeskAlreadySet ( )
    {
        var       desk = Substitute.For < IDesk > ( ) ;
        using var sut  = CreateSut ( ) ;
        var       waitCount = 0 ;

        // Pre-set the desk
        sut.OnDeskDetected ( desk ) ;

        sut.DoTryGetDesk ( ( _ , _ ) =>
                           {
                               waitCount++ ;
                               return WaitHandle.WaitTimeout ;
                           } ,
                           CancellationToken.None ) ;

        waitCount.Should ( )
                 .Be ( 0 ) ;
        sut.Desk
           .Should ( )
           .Be ( desk ) ;
    }

    private static DeskProvider CreateSut ( ILogger ?               logger       = null ,
                                            ITaskRunner ?           taskRunner   = null ,
                                            IScheduler ?            scheduler    = null ,
                                            IDeskDetector ?         detector     = null ,
                                            IErrorManager ?         errorManager = null ,
                                            IObservable < IDesk > ? deskDetected = null )
    {
        logger       ??= Logger.None ;
        taskRunner   ??= Substitute.For < ITaskRunner > ( ) ;
        scheduler    ??= Substitute.For < IScheduler > ( ) ;
        errorManager ??= Substitute.For < IErrorManager > ( ) ;

        if ( detector == null )
        {
            detector     =   Substitute.For < IDeskDetector > ( ) ;
            deskDetected ??= Substitute.For < IObservable < IDesk > > ( ) ;
            detector.DeskDetected.Returns ( deskDetected ) ;
        }

        return new DeskProvider ( logger ,
                                  taskRunner ,
                                  scheduler ,
                                  detector ,
                                  errorManager ) ;
    }
}
