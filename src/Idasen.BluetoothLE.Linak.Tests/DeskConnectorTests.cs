using System.Reactive.Concurrency ;
using System.Reactive.Subjects ;
using System.Reflection ;
using Windows.Devices.Bluetooth.GenericAttributeProfile ;
using FluentAssertions ;
using Idasen.BluetoothLE.Characteristics.Interfaces.Characteristics ;
using Idasen.BluetoothLE.Common.Tests ;
using Idasen.BluetoothLE.Core.Interfaces.ServicesDiscovery ;
using Idasen.BluetoothLE.Linak.Interfaces ;
using Idasen.TestLogger ;
using NSubstitute ;

namespace Idasen.BluetoothLE.Linak.Tests ;

[ TestClass ]
public sealed class DeskConnectorTests : IDisposable
{
    private IDeskCommandExecutorFactory _commandExecutorFactory = null! ;
    private IControl                    _control                = null! ;

    private IDeskCharacteristics _deskCharacteristics = null! ;
    private IDeskLocker          _deskLocker          = null! ;

    private IDeskLockerFactory _deskLockerFactory = null! ;

    private IDevice _device = null! ;

    private bool _disposed ;

    private IErrorManager                       _errorManager                   = null! ;
    private IDeskCommandExecutor                _executor                       = null! ;
    private Subject < GattCommunicationStatus > _gattRefreshed                  = null! ;
    private IGenericAccess                      _genericAccess                  = null! ;
    private Subject < IEnumerable < byte > >    _genericAccessDeviceNameChanged = null! ;
    private IDeskHeightAndSpeed                 _heightAndSpeed                 = null! ;
    private Subject < HeightSpeedDetails >      _heightAndSpeedChanged          = null! ;

    private IDeskHeightAndSpeedFactory     _heightAndSpeedFactory = null! ;
    private Subject < uint >               _heightChanged         = null! ;
    private Subject < HeightSpeedDetails > _heightSpeedSubject    = null! ;
    private Subject < uint >               _heightSubject         = null! ;
    private InMemoryLogger                 _logger                = null! ;
    private IDeskMover                     _mover                 = null! ;

    private IDeskMoverFactory _moverFactory     = null! ;
    private Subject < uint >  _moverFinished    = null! ;
    private IReferenceOutput  _referenceOutput  = null! ;
    private Subject < bool >  _refreshedSubject = null! ;
    private IScheduler        _scheduler        = null! ;
    private Subject < int >   _speedChanged     = null! ;
    private Subject < int >   _speedSubject     = null! ;

    public void Dispose ( )
    {
        if ( _disposed )
            return ;
        _disposed = true ;

        _gattRefreshed.Dispose ( ) ;
        _genericAccessDeviceNameChanged.Dispose ( ) ;
        _heightAndSpeedChanged.Dispose ( ) ;
        _heightChanged.Dispose ( ) ;
        _heightSpeedSubject.Dispose ( ) ;
        _heightSubject.Dispose ( ) ;
        _moverFinished.Dispose ( ) ;
        _refreshedSubject.Dispose ( ) ;
        _speedChanged.Dispose ( ) ;
        _speedSubject.Dispose ( ) ;
    }

    private DeskConnector CreateSut ( )
    {
        _logger = new InMemoryLogger ( ) ;
        // Use a real scheduler to ensure Rx SubscribeOn executes subscriptions.
        _scheduler = CurrentThreadScheduler.Instance ;

        _heightSubject      = new Subject < uint > ( ) ;
        _speedSubject       = new Subject < int > ( ) ;
        _refreshedSubject   = new Subject < bool > ( ) ;
        _heightSpeedSubject = new Subject < HeightSpeedDetails > ( ) ;

        _device        = Substitute.For < IDevice > ( ) ;
        _gattRefreshed = new Subject < GattCommunicationStatus > ( ) ;
        _device.GattServicesRefreshed.Returns ( _gattRefreshed ) ;

        _deskCharacteristics            = Substitute.For < IDeskCharacteristics > ( ) ;
        _genericAccess                  = Substitute.For < IGenericAccess > ( ) ;
        _genericAccessDeviceNameChanged = new Subject < IEnumerable < byte > > ( ) ;
        _genericAccess.DeviceNameChanged.Returns ( _genericAccessDeviceNameChanged ) ;
        _referenceOutput = Substitute.For < IReferenceOutput > ( ) ;
        _control         = Substitute.For < IControl > ( ) ;
        _deskCharacteristics.GenericAccess.Returns ( _genericAccess ) ;
        _deskCharacteristics.ReferenceOutput.Returns ( _referenceOutput ) ;
        _deskCharacteristics.Control.Returns ( _control ) ;
        _deskCharacteristics.Initialize ( _device ).Returns ( _deskCharacteristics ) ;

        _heightAndSpeedFactory = Substitute.For < IDeskHeightAndSpeedFactory > ( ) ;
        _heightAndSpeed        = Substitute.For < IDeskHeightAndSpeed > ( ) ;
        _heightChanged         = new Subject < uint > ( ) ;
        _speedChanged          = new Subject < int > ( ) ;
        _heightAndSpeedChanged = new Subject < HeightSpeedDetails > ( ) ;
        _heightAndSpeed.HeightChanged.Returns ( _heightChanged ) ;
        _heightAndSpeed.SpeedChanged.Returns ( _speedChanged ) ;
        _heightAndSpeed.HeightAndSpeedChanged.Returns ( _heightAndSpeedChanged ) ;
        _heightAndSpeed.Initialize ( ).Returns ( _heightAndSpeed ) ;
        _heightAndSpeedFactory.Create ( _referenceOutput ).Returns ( _heightAndSpeed ) ;

        _commandExecutorFactory = Substitute.For < IDeskCommandExecutorFactory > ( ) ;
        _executor               = Substitute.For < IDeskCommandExecutor > ( ) ;
        _commandExecutorFactory.Create ( _control ).Returns ( _executor ) ;

        _moverFactory  = Substitute.For < IDeskMoverFactory > ( ) ;
        _mover         = Substitute.For < IDeskMover > ( ) ;
        _moverFinished = new Subject < uint > ( ) ;
        _mover.Finished.Returns ( _moverFinished ) ;
        _moverFactory.Create ( _executor ,
                               _heightAndSpeed ).Returns ( _mover ) ;

        _deskLockerFactory = Substitute.For < IDeskLockerFactory > ( ) ;
        _deskLocker        = Substitute.For < IDeskLocker > ( ) ;
        _deskLockerFactory.Create ( _mover ,
                                    _executor ,
                                    _heightAndSpeed ).Returns ( _deskLocker ) ;

        _errorManager = Substitute.For < IErrorManager > ( ) ;

        var subjects = new DeskConnectorSubjects ( ( ) => new Subject < IEnumerable < byte > > ( ) ,
                                                   _heightSubject ,
                                                   _speedSubject ,
                                                   _refreshedSubject ,
                                                   _heightSpeedSubject ) ;

        var factories = Substitute.For < IDeskConnectorFactories > ( ) ;
        factories.HeightAndSpeedFactory.Returns ( _heightAndSpeedFactory ) ;
        factories.CommandExecutorFactory.Returns ( _commandExecutorFactory ) ;
        factories.MoverFactory.Returns ( _moverFactory ) ;
        factories.LockerFactory.Returns ( _deskLockerFactory ) ;

        return new DeskConnector ( _logger ,
                                   _scheduler ,
                                   subjects ,
                                   _device ,
                                   _deskCharacteristics ,
                                   factories ,
                                   _errorManager ) ;
    }

    private static async Task InvokeOnGattServicesRefreshedAsync ( DeskConnector           sut ,
                                                                   GattCommunicationStatus status )
    {
        var method = typeof ( DeskConnector ).GetMethod ( "OnGattServicesRefreshed" ,
                                                          BindingFlags.NonPublic | BindingFlags.Instance ) ;

        method.Should ( ).NotBeNull ( ) ;

        var task = ( Task )method.Invoke ( sut ,
                                           [status] )! ;

        await task.ConfigureAwait ( false ) ;
    }

    [ TestMethod ]
    public async Task MoveUp_BeforeRefresh_ReturnsFalseAndLogs ( )
    {
        using var sut = CreateSut ( ) ;

        var result = await sut.MoveUpAsync ( ) ;

        result.Should ( ).BeFalse ( ) ;
        _logger.Lines.Any ( x => x.Contains ( "Error" ) )
               .Should ( )
               .BeTrue ( ) ;
    }

    [ TestMethod ]
    public async Task MoveUp_AfterRefresh_CallsMoverUp ( )
    {
        using var sut = CreateSut ( ) ;

        _mover.Up ( ).Returns ( Task.FromResult ( true ) ) ;

        await InvokeOnGattServicesRefreshedAsync ( sut ,
                                                   GattCommunicationStatus.Success ) ;

        var result = await sut.MoveUpAsync ( ) ;

        result.Should ( ).BeTrue ( ) ;
        await _mover.Received ( ).Up ( ) ;
    }

    [ TestMethod ]
    public async Task MoveDown_Stop_AfterRefresh_CallMover ( )
    {
        using var sut = CreateSut ( ) ;

        _mover.Down ( ).Returns ( Task.FromResult ( true ) ) ;
        _mover.StopMovement ( ).Returns ( Task.FromResult ( true ) ) ;

        await InvokeOnGattServicesRefreshedAsync ( sut ,
                                                   GattCommunicationStatus.Success ) ;

        ( await sut.MoveDownAsync ( ) ).Should ( ).BeTrue ( ) ;
        await _mover.Received ( ).Down ( ) ;

        ( await sut.MoveStopAsync ( ) ).Should ( ).BeTrue ( ) ;
        await _mover.Received ( ).StopMovement ( ) ;
    }

    [ TestMethod ]
    public async Task MoveLockUnlock_BeforeAndAfterRefresh ( )
    {
        using var sut = CreateSut ( ) ;

        ( await sut.MoveLockAsync ( ) ).Should ( ).BeFalse ( ) ;
        ( await sut.MoveUnlockAsync ( ) ).Should ( ).BeFalse ( ) ;

        await InvokeOnGattServicesRefreshedAsync ( sut ,
                                                   GattCommunicationStatus.Success ) ;

        ( await sut.MoveLockAsync ( ) ).Should ( ).BeTrue ( ) ;
        _deskLocker.Received ( ).Lock ( ) ;

        ( await sut.MoveUnlockAsync ( ) ).Should ( ).BeTrue ( ) ;
        _deskLocker.Received ( ).Unlock ( ) ;
    }

    [ TestMethod ]
    public async Task MoveTo_Zero_ThrowsAfterRefresh ( )
    {
        using var sut = CreateSut ( ) ;

        await InvokeOnGattServicesRefreshedAsync ( sut ,
                                                   GattCommunicationStatus.Success ) ;

        // ReSharper disable once AccessToDisposedClosure
        var act        = ( ) => Task.Run ( ( ) => sut.MoveTo ( 0 ) ) ;
        var assertions = await act.Should ( ).ThrowAsync < ArgumentException > ( ) ;
        assertions.WithParameter ( "targetHeight" ) ;
    }

    [ TestMethod ]
    public async Task Streams_Forwarded_From_HeightSpeed_And_Mover_Finished ( )
    {
        using var sut = CreateSut ( ) ;

        uint ?               receivedHeight   = null ;
        int ?                receivedSpeed    = null ;
        HeightSpeedDetails ? receivedDetails  = null ;
        uint ?               receivedFinished = null ;

        using var h  = sut.HeightChanged.Subscribe ( v => receivedHeight = v ) ;
        using var s  = sut.SpeedChanged.Subscribe ( v => receivedSpeed = v ) ;
        using var hs = sut.HeightAndSpeedChanged.Subscribe ( v => receivedDetails = v ) ;
        using var f  = sut.FinishedChanged.Subscribe ( v => receivedFinished = v ) ;

        await InvokeOnGattServicesRefreshedAsync ( sut ,
                                                   GattCommunicationStatus.Success ) ;

        _heightChanged.OnNext ( 100u ) ;
        _speedChanged.OnNext ( 5 ) ;
        var details = new HeightSpeedDetails ( DateTimeOffset.Now ,
                                               100u ,
                                               5 ) ;

        _heightAndSpeedChanged.OnNext ( details ) ;
        _moverFinished.OnNext ( 123u ) ;

        receivedHeight.Should ( ).Be ( 100u ) ;
        receivedSpeed.Should ( ).Be ( 5 ) ;
        receivedDetails.Should ( ).NotBeNull ( ) ;
        receivedDetails!.Height.Should ( ).Be ( 100u ) ;
        receivedDetails.Speed.Should ( ).Be ( 5 ) ;
        receivedFinished.Should ( ).Be ( 123u ) ;
    }

    [ TestMethod ]
    public async Task DeviceNameChanged_Forwarded ( )
    {
        using var sut = CreateSut ( ) ;

        IEnumerable < byte > ? received = null ;
        using var              sub      = sut.DeviceNameChanged.Subscribe ( v => received = v ) ;

        await InvokeOnGattServicesRefreshedAsync ( sut ,
                                                   GattCommunicationStatus.Success ) ;

        var name = "ABC"u8.ToArray ( ) ;
        _genericAccessDeviceNameChanged.OnNext ( name ) ;

        // ReSharper disable PossibleMultipleEnumeration
        received.Should ( ).NotBeNull ( ) ;
        received.Should ( ).BeEquivalentTo ( name ) ;
        // ReSharper restore PossibleMultipleEnumeration
    }

    [ TestMethod ]
    public async Task Dispose_Disposes_And_Completes_Subjects ( )
    {
        var sut = CreateSut ( ) ;
        await InvokeOnGattServicesRefreshedAsync ( sut ,
                                                   GattCommunicationStatus.Success ) ;

        var finishedCompleted   = false ;
        var deviceNameCompleted = false ;

        using var f = sut.FinishedChanged.Subscribe ( _ => { } ,
                                                      ( ) => finishedCompleted = true ) ;

        using var d = sut.DeviceNameChanged.Subscribe ( _ => { } ,
                                                        ( ) => deviceNameCompleted = true ) ;

        sut.Dispose ( ) ;
        sut.Dispose ( ) ;
        await InvokeOnGattServicesRefreshedAsync ( sut ,
                                                   GattCommunicationStatus.Success ) ;

        _deskLocker.Received ( 1 ).Dispose ( ) ;
        _mover.Received ( 1 ).Dispose ( ) ;
        _heightAndSpeed.Received ( 1 ).Dispose ( ) ;
        _device.Received ( 1 ).Dispose ( ) ;
        await _deskCharacteristics.Received ( 1 ).Refresh ( ) ;
        var connectAfterDispose = ( ) => sut.Connect ( ) ;
        connectAfterDispose.Should ( ).Throw < ObjectDisposedException > ( ) ;
        _device.DidNotReceive ( ).Connect ( ) ;

        finishedCompleted.Should ( ).BeTrue ( ) ;
        deviceNameCompleted.Should ( ).BeTrue ( ) ;
    }

    [ TestMethod ]
    public async Task ConcurrentRefreshes_AreSerialized ( )
    {
        using var sut = CreateSut ( ) ;
        var       firstRefreshCompletion = new TaskCompletionSource ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        var       secondRefreshCompletion = new TaskCompletionSource ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        var       firstRefreshStarted = new TaskCompletionSource ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        var       secondRefreshStarted = new TaskCompletionSource ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        var       refreshCount = 0 ;
        _deskCharacteristics.Refresh ( ).Returns ( _ =>
        {
            if ( Interlocked.Increment ( ref refreshCount ) == 1 )
            {
                firstRefreshStarted.TrySetResult ( ) ;
                return firstRefreshCompletion.Task ;
            }

            secondRefreshStarted.TrySetResult ( ) ;
            return secondRefreshCompletion.Task ;
        } ) ;

        var firstRefresh = InvokeOnGattServicesRefreshedAsync ( sut ,
                                                                GattCommunicationStatus.Success ) ;
        await firstRefreshStarted.Task.WaitAsync ( TimeSpan.FromSeconds ( 5 ) ) ;

        var secondRefresh = InvokeOnGattServicesRefreshedAsync ( sut ,
                                                                 GattCommunicationStatus.Success ) ;
        refreshCount.Should ( ).Be ( 1 ) ;
        _heightAndSpeedFactory.DidNotReceive ( ).Create ( _referenceOutput ) ;

        firstRefreshCompletion.SetResult ( ) ;
        await firstRefresh ;
        await secondRefreshStarted.Task.WaitAsync ( TimeSpan.FromSeconds ( 5 ) ) ;
        refreshCount.Should ( ).Be ( 2 ) ;

        secondRefreshCompletion.SetResult ( ) ;
        await secondRefresh ;

        _heightAndSpeed.Received ( 2 ).Initialize ( ) ;
    }

    [ TestMethod ]
    public async Task MoveStopAsync_CanRunWhileMovementCommandIsInFlight ( )
    {
        using var sut = CreateSut ( ) ;
        var       movementStarted = new TaskCompletionSource ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        var       movementCompletion = new TaskCompletionSource < bool > ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        _mover.Up ( ).Returns ( _ =>
        {
            movementStarted.TrySetResult ( ) ;
            return movementCompletion.Task ;
        } ) ;
        _mover.StopMovement ( ).Returns ( Task.FromResult ( true ) ) ;
        await InvokeOnGattServicesRefreshedAsync ( sut ,
                                                   GattCommunicationStatus.Success ) ;

        var movement = sut.MoveUpAsync ( ) ;
        await movementStarted.Task.WaitAsync ( TimeSpan.FromSeconds ( 5 ) ) ;

        ( await sut.MoveStopAsync ( ).WaitAsync ( TimeSpan.FromSeconds ( 5 ) ) ).Should ( ).BeTrue ( ) ;
        await _mover.Received ( ).StopMovement ( ) ;

        movementCompletion.SetResult ( true ) ;
        ( await movement ).Should ( ).BeTrue ( ) ;
    }

    [ TestMethod ]
    public async Task Refresh_WaitsForMovementAndQueuedCommandUsesReplacementMover ( )
    {
        using var sut = CreateSut ( ) ;
        var       movementStarted = new TaskCompletionSource ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        var       movementCompletion = new TaskCompletionSource < bool > ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        var       refreshStarted = new TaskCompletionSource ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        var       refreshCompletion = new TaskCompletionSource ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        var       replacementCreated = new TaskCompletionSource ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        using var allowReplacementFactoryToReturn = new ManualResetEventSlim ( ) ;
        var       replacementMover = Substitute.For < IDeskMover > ( ) ;
        using var replacementFinished = new Subject < uint > ( ) ;
        var       replacementLocker = Substitute.For < IDeskLocker > ( ) ;
        replacementMover.Finished.Returns ( replacementFinished ) ;

        await InvokeOnGattServicesRefreshedAsync ( sut ,
                                                   GattCommunicationStatus.Success ) ;

        _mover.Up ( ).Returns ( _ =>
        {
            movementStarted.TrySetResult ( ) ;
            return movementCompletion.Task ;
        } ) ;
        replacementMover.Down ( ).Returns ( Task.FromResult ( true ) ) ;
        _deskCharacteristics.Refresh ( ).Returns ( _ =>
        {
            refreshStarted.TrySetResult ( ) ;
            return refreshCompletion.Task ;
        } ) ;
        _moverFactory.Create ( _executor ,
                               _heightAndSpeed ).Returns ( _ =>
        {
            replacementCreated.TrySetResult ( ) ;
            allowReplacementFactoryToReturn.Wait ( TimeSpan.FromSeconds ( 5 ) )
                                           .Should ( )
                                           .BeTrue ( ) ;

            return replacementMover ;
        } ) ;
        _deskLockerFactory.Create ( Arg.Any < IDeskMover > ( ) ,
                                    _executor ,
                                    _heightAndSpeed ).Returns ( replacementLocker ) ;

        var movement = sut.MoveUpAsync ( ) ;
        await movementStarted.Task.WaitAsync ( TimeSpan.FromSeconds ( 5 ) ) ;

        var refresh = InvokeOnGattServicesRefreshedAsync ( sut ,
                                                          GattCommunicationStatus.Success ) ;
        await refreshStarted.Task.WaitAsync ( TimeSpan.FromSeconds ( 5 ) ) ;
        movementCompletion.SetResult ( true ) ;
        ( await movement ).Should ( ).BeTrue ( ) ;

        refreshCompletion.SetResult ( ) ;
        await replacementCreated.Task.WaitAsync ( TimeSpan.FromSeconds ( 5 ) ) ;
        var queuedMovementStarted = new TaskCompletionSource ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        var queuedMovement = Task.Run ( async ( ) =>
        {
            queuedMovementStarted.TrySetResult ( ) ;
            return await sut.MoveDownAsync ( ) ;
        } ) ;
        await queuedMovementStarted.Task.WaitAsync ( TimeSpan.FromSeconds ( 5 ) ) ;
        queuedMovement.IsCompleted.Should ( ).BeFalse ( ) ;

        allowReplacementFactoryToReturn.Set ( ) ;
        await refresh ;
        ( await queuedMovement.WaitAsync ( TimeSpan.FromSeconds ( 5 ) ) ).Should ( ).BeTrue ( ) ;

        await replacementMover.Received ( ).Down ( ) ;
        await _mover.DidNotReceive ( ).Down ( ) ;
    }

    [ TestMethod ]
    public async Task Dispose_WaitsForInFlightMovementCommand ( )
    {
        using var sut = CreateSut ( ) ;
        var       movementStarted = new TaskCompletionSource ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        var       movementCompletion = new TaskCompletionSource < bool > ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        var       disposeStarted = new TaskCompletionSource ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        _mover.Up ( ).Returns ( _ =>
        {
            movementStarted.TrySetResult ( ) ;
            return movementCompletion.Task ;
        } ) ;
        await InvokeOnGattServicesRefreshedAsync ( sut ,
                                                   GattCommunicationStatus.Success ) ;

        var movement = sut.MoveUpAsync ( ) ;
        await movementStarted.Task.WaitAsync ( TimeSpan.FromSeconds ( 5 ) ) ;

        var dispose = Task.Run ( ( ) =>
        {
            disposeStarted.TrySetResult ( ) ;
            sut.Dispose ( ) ;
        } ) ;
        await disposeStarted.Task.WaitAsync ( TimeSpan.FromSeconds ( 5 ) ) ;
        _mover.DidNotReceive ( ).Dispose ( ) ;

        movementCompletion.SetResult ( true ) ;
        ( await movement ).Should ( ).BeTrue ( ) ;
        await dispose.WaitAsync ( TimeSpan.FromSeconds ( 5 ) ) ;

        _mover.Received ( 1 ).Dispose ( ) ;
    }

    [ TestMethod ]
    public async Task Dispose_DuringRefresh_DoesNotRecreateComponentsAfterRefreshCompletes ( )
    {
        using var sut = CreateSut ( ) ;
        var       refreshCompletion = new TaskCompletionSource ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        var       refreshStarted = new TaskCompletionSource ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        var       refreshedValues = new List < bool > ( ) ;
        _deskCharacteristics.Refresh ( ).Returns ( _ =>
        {
            refreshStarted.TrySetResult ( ) ;
            return refreshCompletion.Task ;
        } ) ;
        using var refreshedSubscription = sut.RefreshedChanged.Subscribe ( refreshedValues.Add ) ;

        var refresh = InvokeOnGattServicesRefreshedAsync ( sut ,
                                                          GattCommunicationStatus.Success ) ;
        await refreshStarted.Task.WaitAsync ( TimeSpan.FromSeconds ( 5 ) ) ;

        sut.Dispose ( ) ;
        refreshCompletion.SetResult ( ) ;
        await refresh ;

        _heightAndSpeedFactory.DidNotReceive ( ).Create ( _referenceOutput ) ;
        _moverFactory.DidNotReceive ( ).Create ( Arg.Any < IDeskCommandExecutor > ( ) ,
                                                  Arg.Any < IDeskHeightAndSpeed > ( ) ) ;
        _deskLockerFactory.DidNotReceive ( ).Create ( Arg.Any < IDeskMover > ( ) ,
                                                       Arg.Any < IDeskCommandExecutor > ( ) ,
                                                       Arg.Any < IDeskHeightAndSpeed > ( ) ) ;
        refreshedValues.Should ( ).BeEmpty ( ) ;
    }

    [ TestMethod ]
    public async Task HeightChanged_Forwarded ( )
    {
        using var sut = CreateSut ( ) ;

        uint ?    receivedHeight = null ;
        using var subscription   = sut.HeightChanged.Subscribe ( v => receivedHeight = v ) ;

        await InvokeOnGattServicesRefreshedAsync ( sut ,
                                                   GattCommunicationStatus.Success ) ;

        _heightChanged.OnNext ( 150u ) ;

        receivedHeight.Should ( ).Be ( 150u ) ;
    }

    [ TestMethod ]
    public async Task SpeedChanged_Forwarded ( )
    {
        using var sut = CreateSut ( ) ;
        var       receivedSpeed = new TaskCompletionSource < int > ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        using var subscription  = sut.SpeedChanged.Subscribe ( v => receivedSpeed.TrySetResult ( v ) ) ;

        await InvokeOnGattServicesRefreshedAsync ( sut ,
                                                   GattCommunicationStatus.Success ) ;

        _speedChanged.OnNext ( 10 ) ;

        var speed = await receivedSpeed.Task.WaitAsync ( TimeSpan.FromSeconds ( 5 ) ) ;
        speed.Should ( ).Be ( 10 ) ;
    }

    [ TestMethod ]
    public async Task HeightAndSpeedChanged_Forwarded ( )
    {
        using var sut = CreateSut ( ) ;
        var       receivedDetails = new TaskCompletionSource < HeightSpeedDetails > ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        using var subscription = sut.HeightAndSpeedChanged.Subscribe ( v => receivedDetails.TrySetResult ( v ) ) ;

        await InvokeOnGattServicesRefreshedAsync ( sut ,
                                                   GattCommunicationStatus.Success ) ;

        var details = new HeightSpeedDetails ( DateTimeOffset.Now ,
                                               100u ,
                                               5 ) ;
        _heightAndSpeedChanged.OnNext ( details ) ;

        var received = await receivedDetails.Task.WaitAsync ( TimeSpan.FromSeconds ( 5 ) ) ;
        received.Height.Should ( ).Be ( 100u ) ;
        received.Speed.Should ( ).Be ( 5 ) ;
    }

    [ TestMethod ]
    public async Task FinishedChanged_Forwarded ( )
    {
        using var sut = CreateSut ( ) ;
        var       receivedFinished = new TaskCompletionSource < uint > ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        using var subscription = sut.FinishedChanged.Subscribe ( v => receivedFinished.TrySetResult ( v ) ) ;

        await InvokeOnGattServicesRefreshedAsync ( sut ,
                                                   GattCommunicationStatus.Success ) ;

        _moverFinished.OnNext ( 123u ) ;

        var finished = await receivedFinished.Task.WaitAsync ( TimeSpan.FromSeconds ( 5 ) ) ;
        finished.Should ( ).Be ( 123u ) ;
    }

    [ TestMethod ]
    public async Task RefreshedChanged_Forwarded ( )
    {
        using var sut = CreateSut ( ) ;
        var       receivedRefreshed = new TaskCompletionSource < bool > ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        using var subscription = sut.RefreshedChanged.Subscribe ( v => receivedRefreshed.TrySetResult ( v ) ) ;

        _refreshedSubject.OnNext ( true ) ;

        var refreshed = await receivedRefreshed.Task.WaitAsync ( TimeSpan.FromSeconds ( 5 ) ) ;
        refreshed.Should ( ).BeTrue ( ) ;
    }

    [ TestMethod ]
    public void Connect_CallsDeviceConnect ( )
    {
        using var sut = CreateSut ( ) ;

        sut.Connect ( ) ;

        _device.Received ( 1 ).Connect ( ) ;
    }

    [ TestMethod ]
    public async Task MoveUpAsync_CallsMoverUp ( )
    {
        using var sut = CreateSut ( ) ;

        _mover.Up ( ).Returns ( Task.FromResult ( true ) ) ;

        await InvokeOnGattServicesRefreshedAsync ( sut ,
                                                   GattCommunicationStatus.Success ) ;

        var result = await sut.MoveUpAsync ( ) ;

        result.Should ( ).BeTrue ( ) ;
        await _mover.Received ( 1 ).Up ( ) ;
    }

    [ TestMethod ]
    public async Task MoveDownAsync_CallsMoverDown ( )
    {
        using var sut = CreateSut ( ) ;

        _mover.Down ( ).Returns ( Task.FromResult ( true ) ) ;

        await InvokeOnGattServicesRefreshedAsync ( sut ,
                                                   GattCommunicationStatus.Success ) ;

        var result = await sut.MoveDownAsync ( ) ;

        result.Should ( ).BeTrue ( ) ;
        await _mover.Received ( 1 ).Down ( ) ;
    }

    [ TestMethod ]
    public async Task MoveTo_SetsTargetHeightAndStarts ( )
    {
        using var sut = CreateSut ( ) ;

        await InvokeOnGattServicesRefreshedAsync ( sut ,
                                                   GattCommunicationStatus.Success ) ;

        sut.MoveTo ( 100u ) ;

        _mover.Received ( 1 ).TargetHeight = 100u ;
        _mover.Received ( 1 ).Start ( ) ;
    }

    [ TestMethod ]
    public async Task MoveTo_ZeroHeight_ThrowsException ( )
    {
        using var sut = CreateSut ( ) ;

        await InvokeOnGattServicesRefreshedAsync ( sut ,
                                                   GattCommunicationStatus.Success ) ;

        // ReSharper disable once AccessToDisposedClosure
        var act = ( ) => sut.MoveTo ( 0u ) ;

        act.Should ( ).Throw < ArgumentException > ( )
           .WithMessage ( "TargetHeight can't be zero (Parameter 'targetHeight')" ) ;
    }

    [ TestMethod ]
    public async Task MoveStopAsync_CallsMoverStopMovement ( )
    {
        using var sut = CreateSut ( ) ;

        _mover.StopMovement ( ).Returns ( Task.FromResult ( true ) ) ;

        await InvokeOnGattServicesRefreshedAsync ( sut ,
                                                   GattCommunicationStatus.Success ) ;

        var result = await sut.MoveStopAsync ( ) ;

        result.Should ( ).BeTrue ( ) ;
        await _mover.Received ( 1 ).StopMovement ( ) ;
    }

    [ TestMethod ]
    public async Task MoveLockAsync_CallsLockerLock ( )
    {
        using var sut = CreateSut ( ) ;

        await InvokeOnGattServicesRefreshedAsync ( sut ,
                                                   GattCommunicationStatus.Success ) ;

        var result = await sut.MoveLockAsync ( ) ;

        result.Should ( ).BeTrue ( ) ;
        _deskLocker.Received ( 1 ).Lock ( ) ;
    }

    [ TestMethod ]
    public async Task MoveUnlockAsync_CallsLockerUnlock ( )
    {
        using var sut = CreateSut ( ) ;

        await InvokeOnGattServicesRefreshedAsync ( sut ,
                                                   GattCommunicationStatus.Success ) ;

        var result = await sut.MoveUnlockAsync ( ) ;

        result.Should ( ).BeTrue ( ) ;
        _deskLocker.Received ( 1 ).Unlock ( ) ;
    }

    [ TestMethod ]
    public async Task OnGattServicesRefreshed_StatusNotSuccess_SetsRefreshedChangedToFalse ( )
    {
        using var sut = CreateSut ( ) ;

        bool ?    refreshedChanged = null ;
        using var subscription     = sut.RefreshedChanged.Subscribe ( v => refreshedChanged = v ) ;

        await InvokeOnGattServicesRefreshedAsync ( sut ,
                                                   GattCommunicationStatus.Unreachable ) ;

        refreshedChanged.Should ( ).BeFalse ( ) ;
    }

    [ TestMethod ]
    public async Task OnGattServicesRefreshed_StatusSuccess_CallsDoRefresh ( )
    {
        using var sut = CreateSut ( ) ;

        bool ?    refreshedChanged = null ;
        using var subscription     = sut.RefreshedChanged.Subscribe ( v => refreshedChanged = v ) ;

        await InvokeOnGattServicesRefreshedAsync ( sut ,
                                                   GattCommunicationStatus.Success ) ;

        refreshedChanged.Should ( ).BeTrue ( ) ;
    }

    [ TestMethod ]
    public async Task OnGattServicesRefreshed_ExceptionThrown_LogsErrorAndSetsRefreshedChangedToFalse ( )
    {
        using var sut = CreateSut ( ) ;

        _deskCharacteristics.Refresh ( )
                            .Returns ( Task.FromException ( new InvalidOperationException ( "Test exception" ) ) ) ;

        bool ?    refreshedChanged = null ;
        using var subscription     = sut.RefreshedChanged.Subscribe ( v => refreshedChanged = v ) ;

        await InvokeOnGattServicesRefreshedAsync ( sut ,
                                                   GattCommunicationStatus.Success ) ;

        _logger.Contains ( "Failed to refresh Gatt services" )
               .Should ( )
               .BeTrue ( ) ;

        refreshedChanged.Should ( ).BeFalse ( ) ;
    }

    // New tests to improve coverage

    [ TestMethod ]
    public void Properties_Forwarded_From_Device ( )
    {
        using var sut = CreateSut ( ) ;

        _device.BluetoothAddress.Returns ( 123UL ) ;
        _device.BluetoothAddressType.Returns ( "Public" ) ;
        _device.Name.Returns ( "MyDesk" ) ;

        sut.BluetoothAddress.Should ( ).Be ( 123UL ) ;
        sut.BluetoothAddressType.Should ( ).Be ( "Public" ) ;
        sut.DeviceName.Should ( ).Be ( "MyDesk" ) ;
    }

    [ TestMethod ]
    public void MoveTo_BeforeRefresh_DoesNothingAndLogs ( )
    {
        using var sut = CreateSut ( ) ;

        sut.MoveTo ( 100u ) ;

        _mover.DidNotReceive ( ).Start ( ) ;
        _logger.Contains ( "Error" )
               .Should ( )
               .BeTrue ( ) ;
    }

    [ TestMethod ]
    public async Task MultipleRefresh_DisposesPreviousComponentsAndForwardsOnlyCurrentFinishedEvent ( )
    {
        using var sut = CreateSut ( ) ;
        var       secondMover = Substitute.For < IDeskMover > ( ) ;
        using var secondFinished = new Subject < uint > ( ) ;
        var       secondLocker = Substitute.For < IDeskLocker > ( ) ;
        var       finishedValues = new List < uint > ( ) ;
        secondMover.Finished.Returns ( secondFinished ) ;
        _moverFactory.Create ( _executor ,
                               _heightAndSpeed ).Returns ( _mover ,
                                                           secondMover ) ;
        _deskLockerFactory.Create ( _mover ,
                                    _executor ,
                                    _heightAndSpeed ).Returns ( _deskLocker ,
                                                                secondLocker ) ;
        using var finishedSubscription = sut.FinishedChanged.Subscribe ( finishedValues.Add ) ;

        await InvokeOnGattServicesRefreshedAsync ( sut ,
                                                   GattCommunicationStatus.Success ) ;
        await InvokeOnGattServicesRefreshedAsync ( sut ,
                                                   GattCommunicationStatus.Success ) ;

        _mover.Received ( 1 ).Dispose ( ) ;
        _deskLocker.Received ( 1 ).Dispose ( ) ;
        _heightAndSpeed.Received ( 2 ).Initialize ( ) ;
        _heightAndSpeed.Received ( 1 ).Dispose ( ) ;
        _deskCharacteristics.Received ( 2 ).Initialize ( _device ) ;
        await _deskCharacteristics.Received ( 2 ).Refresh ( ) ;

        var heights = new List < uint > ( ) ;
        var speeds = new List < int > ( ) ;
        var details = new List < HeightSpeedDetails > ( ) ;
        using var heightSubscription = sut.HeightChanged.Subscribe ( heights.Add ) ;
        using var speedSubscription = sut.SpeedChanged.Subscribe ( speeds.Add ) ;
        using var detailsSubscription = sut.HeightAndSpeedChanged.Subscribe ( details.Add ) ;

        _heightChanged.OnNext ( 150u ) ;
        _speedChanged.OnNext ( 10 ) ;
        _heightAndSpeedChanged.OnNext ( new HeightSpeedDetails ( DateTimeOffset.Now ,
                                                                 150u ,
                                                                 10 ) ) ;

        heights.Should ( ).Equal ( 150u ) ;
        speeds.Should ( ).Equal ( 10 ) ;
        details.Should ( ).ContainSingle ( )
                .Which.Should ( )
                .Match < HeightSpeedDetails > ( value => value.Height == 150u && value.Speed == 10 ) ;

        _moverFinished.OnNext ( 111u ) ;
        secondFinished.OnNext ( 222u ) ;
        finishedValues.Should ( ).Equal ( 222u ) ;
    }

    [ TestMethod ]
    public async Task DeviceNameChanged_OnError_Logs ( )
    {
        using var sut = CreateSut ( ) ;

        await InvokeOnGattServicesRefreshedAsync ( sut ,
                                                   GattCommunicationStatus.Success ) ;

        var ex = new InvalidOperationException ( "boom" ) ;
        _genericAccessDeviceNameChanged.OnError ( ex ) ;

        _logger.Contains ( "Error handling DeviceNameChanged" )
               .Should ( )
               .BeTrue ( ) ;
    }

    [ TestMethod ]
    public async Task MoverFactory_ReturnsNull_PublishesError_And_SetsRefreshedFalse ( )
    {
        using var sut = CreateSut ( ) ;

        // Force factory to return null to trigger exception path
        _moverFactory.Create ( _executor ,
                               _heightAndSpeed ).Returns ( ( IDeskMover )null! ) ;

        bool ?    refreshed = null ;
        using var sub       = sut.RefreshedChanged.Subscribe ( v => refreshed = v ) ;

        await InvokeOnGattServicesRefreshedAsync ( sut ,
                                                   GattCommunicationStatus.Success ) ;

        refreshed.Should ( ).BeFalse ( ) ;
        _errorManager.Received ( 1 ).PublishForMessage ( "Failed to refresh Gatt services" ,
                                                         Arg.Any < string > ( ) ) ;
    }
}
