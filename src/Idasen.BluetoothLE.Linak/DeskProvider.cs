using System.Reactive.Concurrency ;
using System.Reactive.Linq ;
using Autofac.Extras.DynamicProxy ;
using Idasen.Aop ;
using Idasen.Aop.Aspects ;
using Idasen.BluetoothLE.Characteristics.Common ;
using Idasen.BluetoothLE.Linak.Interfaces ;
using Serilog ;

namespace Idasen.BluetoothLE.Linak ;

/// <inheritdoc />
[ Intercept ( typeof ( LogAspect ) ) ]
public class DeskProvider
    : IDeskProvider
{
    private readonly IDeskDetector _detector ;
    private readonly IErrorManager _errorManager ;
    private readonly ILogger       _logger ;
    private readonly IScheduler    _scheduler ;
    private readonly ITaskRunner   _taskRunner ;

    internal readonly AutoResetEvent DeskDetectedEvent = new(false) ;

    private IDisposable ? _deskDetected ;
    private bool          _disposed ;

    public DeskProvider ( ILogger       logger ,
                          ITaskRunner   taskRunner ,
                          IScheduler    scheduler ,
                          IDeskDetector detector ,
                          IErrorManager errorManager )
    {
        ArgumentNullException.ThrowIfNull ( logger ) ;
        ArgumentNullException.ThrowIfNull ( taskRunner ) ;
        ArgumentNullException.ThrowIfNull ( scheduler ) ;
        ArgumentNullException.ThrowIfNull ( detector ) ;
        ArgumentNullException.ThrowIfNull ( errorManager ) ;

        _logger       = logger ;
        _taskRunner   = taskRunner ;
        _scheduler    = scheduler ;
        _detector     = detector ;
        _errorManager = errorManager ;
    }

    /// <inheritdoc />
    public async Task < (bool , IDesk ?) > TryGetDesk ( CancellationToken token )
    {
        Desk?.Dispose ( ) ;
        Desk = null ;

        try
        {
            _detector.StartListening ( ) ;

            await _taskRunner.Run ( ( ) => DoTryGetDesk ( token ) ,
                                    token )
                             .ConfigureAwait ( false ) ;

            return token.IsCancellationRequested || Desk == null
                       ? ( false , null )
                       : ( true , Desk ) ;
        }
        catch ( Exception e )
        {
            if ( e.IsBluetoothDisabledException ( ) )
                e.LogBluetoothStatusException ( _logger ,
                                                string.Empty ) ;
            else
                _logger.Error ( e ,
                                "Failed to detect desk" ) ;

            return ( false , null ) ;
        }
        finally
        {
            _detector.StopListening ( ) ;
            DeskDetectedEvent.Reset ( ) ;
        }
    }

    public Windows.Devices.Bluetooth.BluetoothConnectionStatus ConnectionStatus => Desk?.ConnectionStatus ?? Windows.Devices.Bluetooth.BluetoothConnectionStatus.Disconnected ;

    /// <inheritdoc />
    public IObservable < IDesk > DeskDetected => _detector.DeskDetected ;

    /// <inheritdoc />
    public IDeskProvider Initialize ( string deviceName ,
                                      ulong  deviceAddress ,
                                      uint   deviceTimeout )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace ( deviceName ) ;

        _detector.Initialize ( deviceName ,
                               deviceAddress ,
                               deviceTimeout ) ;

        _deskDetected?.Dispose ( ) ;
        _deskDetected = _detector.DeskDetected
                                 .ObserveOn ( _scheduler )
                                 .Subscribe ( OnDeskDetected ,
                                              ex => _logger.Error ( ex ,
                                                                    "Error while handling detected desk" ) ) ;

        return this ;
    }

    /// <inheritdoc />
    public IDeskProvider StartDetecting ( )
    {
        _logger.Information ( "StartListening trying to detect desk" ) ;

        try
        {
            _detector.StartListening ( ) ;
        }
        catch ( Exception e )
        {
            _logger.Error ( e ,
                            "Failed StartListening Detecting" ) ;

            _errorManager.PublishForMessage ( "Failed StartListening Detecting" ) ;
        }

        return this ;
    }

    /// <inheritdoc />
    public IDeskProvider StopDetecting ( )
    {
        _logger.Information ( "StopListening trying to detect desk" ) ;

        try
        {
            _detector.StopListening ( ) ;
        }
        catch ( Exception e )
        {
            _logger.Error ( e ,
                            "Failed StopListening Detecting" ) ;

            _errorManager.PublishForMessage ( "Failed StopListening Detecting" ) ;
        }

        return this ;
    }

    /// <inheritdoc />
    public void Dispose ( )
    {
        Dispose ( true ) ;

        GC.SuppressFinalize ( this ) ;
    }

    /// <summary>
    ///     Gets the last detected desk instance.
    /// </summary>
    public IDesk ? Desk
    {
        get => Volatile.Read ( ref field ) ;
        private set =>
            Volatile.Write ( ref field ,
                             value ) ;
    }

    protected virtual void Dispose ( bool disposing )
    {
        if ( _disposed )
            return ;

        if ( disposing )
        {
            Desk?.Dispose ( ) ;
            _deskDetected?.Dispose ( ) ;
            _deskDetected = null ;
            _detector.Dispose ( ) ;
            DeskDetectedEvent.Dispose ( ) ;
        }

        _disposed = true ;
    }

    internal void DoTryGetDesk ( CancellationToken token )
    {
        DoTryGetDesk ( static ( handles , timeout ) => WaitHandle.WaitAny ( handles ,
                                                                            timeout ) ,
                       token ) ;
    }

    internal void DoTryGetDesk ( Func < WaitHandle [ ] , int , int > waitAny ,
                                 CancellationToken                    token )
    {
        // Fast-path exit if already detected or canceled
        if ( Desk != null ||
             token.IsCancellationRequested )
            return ;

        var handles = new [ ]
                      {
                          DeskDetectedEvent ,
                          token.WaitHandle
                      } ;

        const int initialWaitMs = 1000 ;
        const int maxWaitMs     = 16000 ; // Cap at 16 seconds
        var       currentWaitMs = initialWaitMs ;

#pragma warning disable S2589
        while ( Desk == null &&
                ! token.IsCancellationRequested )
#pragma warning restore S2589
        {
            _logger.Information ( "Trying to find desk" ) ;

            // Wait for either the desk-detected event or cancellation
            var index = waitAny ( handles ,
                                  currentWaitMs ) ;

            // If cancellation was signaled, leave immediately
            if ( index == 1 )
                break ;

            // If desk-detected event (index == 0), loop will re-check Desk and exit if set.
            // If timed out (index == WaitHandle.WaitTimeout), apply exponential backoff
            if ( index == WaitHandle.WaitTimeout )
                currentWaitMs = Math.Min ( currentWaitMs * 2 ,
                                           maxWaitMs ) ;
        }
    }

    internal void OnDeskDetected ( IDesk desk )
    {
        // Ensure Desk is visible immediately to other threads waiting on it
        Desk = desk ;
        DeskDetectedEvent.Set ( ) ;

        try
        {
            _detector.StopListening ( ) ;
        }
        catch ( Exception e )
        {
            _logger.Error ( e ,
                            "Failed stopping detector after detection" ) ;
            _errorManager.PublishForMessage ( "Failed StopListening Detecting" ) ;
        }

        try
        {
            _logger.Information ( "Detected desk {Name} with Bluetooth address {Address}" ,
                                  desk.Name ,
                                  desk.BluetoothAddress.MaskAddress ( ) ) ;
        }
        catch
        {
            // Swallow logging issues to not impact state used in tests
        }
    }
}
