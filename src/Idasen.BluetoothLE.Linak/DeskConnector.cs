using System.Reactive.Concurrency ;
using System.Reactive.Linq ;
using System.Reactive.Subjects ;
using System.Runtime.CompilerServices ;
using Windows.Devices.Bluetooth.GenericAttributeProfile ;
using Autofac.Extras.DynamicProxy ;
using Idasen.Aop.Aspects ;
using Idasen.BluetoothLE.Core.Interfaces.ServicesDiscovery ;
using Idasen.BluetoothLE.Linak.Interfaces ;
using Serilog ;
using Serilog.Events ;

[assembly : InternalsVisibleTo ( "Idasen.BluetoothLE.Linak.Tests" )]

namespace Idasen.BluetoothLE.Linak ;

/// <inheritdoc />
[ Intercept ( typeof ( LogAspect ) ) ]
public class DeskConnector
    : IDeskConnector
{
    private readonly IDeskCommandExecutorFactory       _commandExecutorFactory ;
    private readonly IDeskCharacteristics              _deskCharacteristics ;
    private readonly IDeskLockerFactory                _deskLockerFactory ;
    private readonly IDevice                           _device ;
    private readonly ISubject < IEnumerable < byte > > _deviceNameChanged ;
    private readonly IErrorManager                     _errorManager ;
    private readonly Subject < uint >                  _finishedSubject = new( ) ;
    private readonly IDeskHeightAndSpeedFactory        _heightAndSpeedFactory ;
    private readonly ILogger                           _logger ;
    private readonly IDeskMoverFactory                 _moverFactory ;
    private readonly IDisposable ?                     _refreshedSubscription ;
    private readonly IScheduler                        _scheduler ;
    private readonly IDeskConnectorSubjects            _subjects ;
    private readonly object                            _lifecycleGate = new ( ) ;
    private readonly SemaphoreSlim                     _refreshGate = new ( 1 ,
                                                                              1 ) ;
    private          IDeskLocker ?                     _deskLocker ;

    private IDeskMover ?          _deskMover ;
    private IDisposable ?         _disposableHeight ;
    private IDisposable ?         _disposableHeightAndSpeed ;
    private IDisposable ?         _disposableSpeed ;
    private IDisposable ?         _finishedSubscription ;
    private IDeskHeightAndSpeed ? _heightAndSpeed ;
    private IDisposable ?         _subscriber ;
    private TaskCompletionSource  _movementOperationsResumed = CreateCompletedSignal ( ) ;
    private TaskCompletionSource ? _movementOperationsDrained ;
    private int                    _activeMovementOperations ;
    private int                    _disposed ;
    private bool                   _movementOperationsBlocked ;

    /// <summary>
    ///     Initializes a new instance of the <see cref="DeskConnector" /> class.
    /// </summary>
    public DeskConnector ( ILogger                 logger ,
                           IScheduler              scheduler ,
                           IDeskConnectorSubjects  subjects ,
                           IDevice                 device ,
                           IDeskCharacteristics    deskCharacteristics ,
                           IDeskConnectorFactories factories ,
                           IErrorManager           errorManager )
    {
        ArgumentNullException.ThrowIfNull ( logger ) ;
        ArgumentNullException.ThrowIfNull ( scheduler ) ;
        ArgumentNullException.ThrowIfNull ( subjects ) ;
        ArgumentNullException.ThrowIfNull ( device ) ;
        ArgumentNullException.ThrowIfNull ( deskCharacteristics ) ;
        ArgumentNullException.ThrowIfNull ( factories ) ;
        ArgumentNullException.ThrowIfNull ( errorManager ) ;

        _logger                 = logger ;
        _scheduler              = scheduler ;
        _device                 = device ;
        _deskCharacteristics    = deskCharacteristics ;
        _heightAndSpeedFactory  = factories.HeightAndSpeedFactory ;
        _commandExecutorFactory = factories.CommandExecutorFactory ;
        _moverFactory           = factories.MoverFactory ;
        _deskLockerFactory      = factories.LockerFactory ;
        _errorManager           = errorManager ;
        _subjects               = subjects ;

        _refreshedSubscription = _device.GattServicesRefreshed
                                        .Throttle ( TimeSpan.FromSeconds ( 1 ) )
                                        .SubscribeOn ( scheduler )
                                        .SubscribeAsync ( OnGattServicesRefreshed ,
                                                          ex => _logger.Error ( ex ,
                                                                                "Error handling GattServicesRefreshed" ) ) ;

        _deviceNameChanged = subjects.SubjectFactory ( ) ;
    }

    /// <inheritdoc />
    public IObservable < uint > HeightChanged => _subjects.HeightChanged ;

    /// <inheritdoc />
    public IObservable < int > SpeedChanged => _subjects.SpeedChanged ;

    /// <inheritdoc />
    public IObservable < HeightSpeedDetails > HeightAndSpeedChanged => _subjects.HeightAndSpeedChanged ;

    /// <inheritdoc />
    public IObservable < uint > FinishedChanged => _finishedSubject ;

    /// <inheritdoc />
    public IObservable < bool > RefreshedChanged => _subjects.RefreshedChanged ;

    /// <inheritdoc />
    public void Dispose ( )
    {
        lock ( _lifecycleGate )
        {
            if ( Interlocked.Exchange ( ref _disposed ,
                                        1 ) != 0 )
                return ;

            _movementOperationsBlocked = true ;
            _movementOperationsResumed.TrySetResult ( ) ;

            while ( _activeMovementOperations > 0 )
                _ = Monitor.Wait ( _lifecycleGate ) ;

            _refreshedSubscription?.Dispose ( ) ;
            DisposeMovementComponents ( ) ;
            DisposeHeightAndSpeedSubscriptions ( ) ;
            _heightAndSpeed?.Dispose ( ) ;
            _subscriber?.Dispose ( ) ;
            _subscriber = null ;
            _device.Dispose ( ) ;

            _finishedSubject.OnCompleted ( ) ;
            _deviceNameChanged.OnCompleted ( ) ;
        }

        GC.SuppressFinalize ( this ) ;
    }

    /// <inheritdoc />
    public ulong BluetoothAddress => _device.BluetoothAddress ;

    /// <inheritdoc />
    public string BluetoothAddressType => _device.BluetoothAddressType ;

    /// <inheritdoc />
    public string DeviceName => _device.Name ;

    /// <inheritdoc />
    public Windows.Devices.Bluetooth.BluetoothConnectionStatus ConnectionStatus => _device.ConnectionStatus ;

    /// <inheritdoc />
    public void Connect ( )
    {
        ObjectDisposedException.ThrowIf ( Volatile.Read ( ref _disposed ) != 0 ,
                                          this ) ;

        _device.Connect ( ) ;
    }

    /// <inheritdoc />
    public async Task < bool > MoveUpAsync ( )
    {
        if ( ! await EnterMovementOperationAsync ( ).ConfigureAwait ( false ) )
            return false ;

        try
        {
            if ( ! TryGetDeskMover ( out var deskMover ) )
                return false ;

            return await deskMover!.Up ( ).ConfigureAwait ( false ) ;
        }
        finally
        {
            ExitMovementOperation ( ) ;
        }
    }

    /// <inheritdoc />
    public async Task < bool > MoveDownAsync ( )
    {
        if ( ! await EnterMovementOperationAsync ( ).ConfigureAwait ( false ) )
            return false ;

        try
        {
            if ( ! TryGetDeskMover ( out var deskMover ) )
                return false ;

            return await deskMover!.Down ( ).ConfigureAwait ( false ) ;
        }
        finally
        {
            ExitMovementOperation ( ) ;
        }
    }

    /// <inheritdoc />
    public IObservable < IEnumerable < byte > > DeviceNameChanged => _deviceNameChanged ;

    /// <inheritdoc />
    public void MoveTo ( uint targetHeight )
    {
        if ( ! EnterMovementOperation ( ) )
            return ;

        try
        {
            if ( ! TryGetDeskMover ( out var deskMover ) )
                return ;

            deskMover!.TargetHeight = targetHeight ;

            if ( targetHeight == 0u )
                throw new ArgumentException ( "TargetHeight can't be zero" ,
                                              nameof ( targetHeight ) ) ;

            deskMover.Start ( ) ;
        }
        finally
        {
            ExitMovementOperation ( ) ;
        }
    }

    /// <inheritdoc />
    public async Task < bool > MoveStopAsync ( )
    {
        if ( ! await EnterMovementOperationAsync ( ).ConfigureAwait ( false ) )
            return false ;

        try
        {
            if ( ! TryGetDeskMover ( out var deskMover ) )
                return false ;

            return await deskMover!.StopMovement ( ).ConfigureAwait ( false ) ;
        }
        finally
        {
            ExitMovementOperation ( ) ;
        }
    }

    /// <inheritdoc />
    public Task < bool > MoveLockAsync ( )
    {
        if ( ! EnterMovementOperation ( ) )
            return Task.FromResult ( false ) ;

        try
        {
            if ( ! TryGetDeskLocker ( out var deskLocker ) )
                return Task.FromResult ( false ) ;

            deskLocker!.Lock ( ) ;

            return Task.FromResult ( true ) ;
        }
        finally
        {
            ExitMovementOperation ( ) ;
        }
    }

    /// <inheritdoc />
    public Task < bool > MoveUnlockAsync ( )
    {
        if ( ! EnterMovementOperation ( ) )
            return Task.FromResult ( false ) ;

        try
        {
            if ( ! TryGetDeskLocker ( out var deskLocker ) )
                return Task.FromResult ( false ) ;

            deskLocker!.Unlock ( ) ;

            return Task.FromResult ( true ) ;
        }
        finally
        {
            ExitMovementOperation ( ) ;
        }
    }

    private async Task < bool > EnterMovementOperationAsync ( )
    {
        while ( true )
        {
            Task resumed ;

            lock ( _lifecycleGate )
            {
                if ( Volatile.Read ( ref _disposed ) != 0 )
                    return false ;

                if ( ! _movementOperationsBlocked )
                {
                    _activeMovementOperations++ ;
                    return true ;
                }

                resumed = _movementOperationsResumed.Task ;
            }

            await resumed.ConfigureAwait ( false ) ;
        }
    }

    private bool EnterMovementOperation ( )
    {
        return EnterMovementOperationAsync ( ).GetAwaiter ( ).GetResult ( ) ;
    }

    private void ExitMovementOperation ( )
    {
        lock ( _lifecycleGate )
        {
            _activeMovementOperations-- ;

            if ( _activeMovementOperations == 0 )
            {
                _movementOperationsDrained?.TrySetResult ( ) ;
                Monitor.PulseAll ( _lifecycleGate ) ;
            }
        }
    }

    private Task BlockMovementOperationsAsync ( )
    {
        lock ( _lifecycleGate )
        {
            _movementOperationsBlocked = true ;
            _movementOperationsResumed = new TaskCompletionSource ( TaskCreationOptions.RunContinuationsAsynchronously ) ;

            if ( _activeMovementOperations == 0 )
                return Task.CompletedTask ;

            _movementOperationsDrained = new TaskCompletionSource ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
            return _movementOperationsDrained.Task ;
        }
    }

    private void ResumeMovementOperations ( )
    {
        lock ( _lifecycleGate )
        {
            _movementOperationsBlocked = false ;
            _movementOperationsDrained = null ;
            _movementOperationsResumed.TrySetResult ( ) ;
        }
    }

    private static TaskCompletionSource CreateCompletedSignal ( )
    {
        var signal = new TaskCompletionSource ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        signal.SetResult ( ) ;

        return signal ;
    }

    private bool TryGetDeskMover ( out IDeskMover ? deskMover )
    {
        if ( Volatile.Read ( ref _disposed ) != 0 ||
             _deskMover == null )
        {
            _logger.Error ( "Desk needs to be refreshed first" ) ;

            deskMover = null ;

            return false ;
        }

        deskMover = _deskMover ;

        return true ;
    }

    private bool TryGetDeskLocker ( out IDeskLocker ? deskLocker )
    {
        if ( Volatile.Read ( ref _disposed ) != 0 ||
             _deskLocker == null )
        {
            _logger.Error ( "Desk needs to be refreshed first" ) ;

            deskLocker = null ;

            return false ;
        }

        deskLocker = _deskLocker ;

        return true ;
    }

    internal async Task OnGattServicesRefreshed ( GattCommunicationStatus status )
    {
        try
        {
            if ( status != GattCommunicationStatus.Success )
            {
                lock ( _lifecycleGate )
                {
                    if ( Volatile.Read ( ref _disposed ) == 0 )
                        _subjects.RefreshedChanged
                                 .OnNext ( false ) ;
                }
            }
            else
                await DoRefresh ( status ).ConfigureAwait ( false ) ;
        }
        catch ( Exception e )
        {
            lock ( _lifecycleGate )
            {
                if ( Volatile.Read ( ref _disposed ) != 0 )
                    return ;

                const string message = "Failed to refresh Gatt services" ;

                if ( _logger.IsEnabled ( LogEventLevel.Debug ) )
                    _logger.Debug ( e ,
                                    message ) ;
                else
                    _logger.Warning ( message ) ;

                _errorManager.PublishForMessage ( message ) ;

                _subjects.RefreshedChanged
                         .OnNext ( false ) ;
            }
        }
    }

    private async Task DoRefresh ( GattCommunicationStatus status )
    {
        await _refreshGate.WaitAsync ( ).ConfigureAwait ( false ) ;

        try
        {
            Task refreshTask ;

            lock ( _lifecycleGate )
            {
                if ( Volatile.Read ( ref _disposed ) != 0 )
                    return ;

                _logger.Information ( "[{Id}] ConnectionStatus={ConnectionStatus} GattCommunicationStatus={Status} DeviceGattStatus={DeviceGattStatus}" ,
                                      _device.Id ,
                                      _device.ConnectionStatus ,
                                      status ,
                                      _device.GattCommunicationStatus ) ;

                InitializeDeskCharacteristics ( ) ;
                refreshTask = _deskCharacteristics.Refresh ( ) ;
            }

            await refreshTask.ConfigureAwait ( false ) ;

            await BlockMovementOperationsAsync ( ).ConfigureAwait ( false ) ;

            try
            {
                lock ( _lifecycleGate )
                {
                    if ( Volatile.Read ( ref _disposed ) != 0 )
                        return ;

                    var heightAndSpeed = InitializeHeightAndSpeed ( ) ;
                    InitializeMovementComponents ( heightAndSpeed ) ;

                    _subjects.RefreshedChanged
                             .OnNext ( true ) ;
                }
            }
            finally
            {
                ResumeMovementOperations ( ) ;
            }
        }
        finally
        {
            _ = _refreshGate.Release ( ) ;
        }
    }

    private void InitializeDeskCharacteristics ( )
    {
        _deskCharacteristics.Initialize ( _device ) ;

        _subscriber?.Dispose ( ) ;
        _subscriber = _deskCharacteristics.GenericAccess
                                          .DeviceNameChanged
                                          .SubscribeOn ( _scheduler )
                                          .Subscribe ( OnDeviceNameChanged ,
                                                       ex => _logger.Error ( ex ,
                                                                             "Error handling DeviceNameChanged" ) ) ;
    }

    private IDeskHeightAndSpeed InitializeHeightAndSpeed ( )
    {
        DisposeHeightAndSpeedSubscriptions ( ) ;
        _heightAndSpeed?.Dispose ( ) ;
        var heightAndSpeed = _heightAndSpeedFactory.Create ( _deskCharacteristics.ReferenceOutput ) ;
        heightAndSpeed.Initialize ( ) ;
        _heightAndSpeed = heightAndSpeed ;

        _disposableHeight = heightAndSpeed.HeightChanged
                                           .SubscribeOn ( _scheduler )
                                           .Subscribe ( height => _subjects.HeightChanged
                                                                           .OnNext ( height ) ) ;
        _disposableSpeed = heightAndSpeed.SpeedChanged
                                          .SubscribeOn ( _scheduler )
                                          .Subscribe ( speed => _subjects.SpeedChanged
                                                                         .OnNext ( speed ) ) ;
        _disposableHeightAndSpeed = heightAndSpeed.HeightAndSpeedChanged
                                                   .SubscribeOn ( _scheduler )
                                                   .Subscribe ( details => _subjects.HeightAndSpeedChanged
                                                                                    .OnNext ( details ) ) ;

        return heightAndSpeed ;
    }

    private void DisposeHeightAndSpeedSubscriptions ( )
    {
        _disposableHeightAndSpeed?.Dispose ( ) ;
        _disposableSpeed?.Dispose ( ) ;
        _disposableHeight?.Dispose ( ) ;

        _disposableHeightAndSpeed = null ;
        _disposableSpeed          = null ;
        _disposableHeight         = null ;
    }

    private void InitializeMovementComponents ( IDeskHeightAndSpeed heightAndSpeed )
    {
        DisposeMovementComponents ( ) ;

        var executor = _commandExecutorFactory.Create ( _deskCharacteristics.Control ) ;
        _deskMover = _moverFactory.Create ( executor ,
                                            heightAndSpeed ) ??
                     throw new ArgumentException ( "Failed to create desk mover instance" ) ;

        _deskMover.Initialize ( ) ;

        _finishedSubscription?.Dispose ( ) ;
        _finishedSubscription = _deskMover.Finished
                                          .SubscribeOn ( _scheduler )
                                          .Subscribe ( value => _finishedSubject.OnNext ( value ) ) ;

        _deskLocker = _deskLockerFactory.Create ( _deskMover ,
                                                  executor ,
                                                  heightAndSpeed ) ;

        _deskLocker.Initialize ( ) ;
    }

    private void DisposeMovementComponents ( )
    {
        _finishedSubscription?.Dispose ( ) ;
        _deskLocker?.Dispose ( ) ;
        _deskMover?.Dispose ( ) ;

        _finishedSubscription = null ;
        _deskLocker          = null ;
        _deskMover            = null ;
    }

    private void OnDeviceNameChanged ( IEnumerable < byte > value )
    {
        _deviceNameChanged.OnNext ( value ) ;
    }
}
