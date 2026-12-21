using Idasen.BluetoothLE.Linak.Interfaces ;
using Serilog ;

namespace Idasen.BluetoothLE.Linak.Control ;

/// <summary>
///     Issues repeated move commands every DelayInterval until stopped.
/// </summary>
internal class DeskMoveEngine
    : IDeskMoveEngine
{
    private const int MaxConsecutiveFailures = 3 ;

    private readonly IDeskCommandExecutor _executor ;
    private readonly ILogger              _logger ;
    private readonly Lock                 _moveLock = new( ) ;
    private Task                          _lastOperation = Task.CompletedTask ;
    private long                          _moveGeneration ;

    public DeskMoveEngine ( ILogger              logger ,
                            IDeskCommandExecutor executor )
    {
        ArgumentNullException.ThrowIfNull ( logger ) ;
        ArgumentNullException.ThrowIfNull ( executor ) ;

        _logger   = logger ;
        _executor = executor ;
    }

    /// <summary>
    ///     Gets or sets the interval between repeated move commands. Default is 100ms.
    /// </summary>
    public TimeSpan DelayInterval { get ; set ; } = TimeSpan.FromMilliseconds ( 100 ) ;

    /// <summary>
    ///     Indicates the current movement direction, or None if not moving.
    /// </summary>
    public Direction CurrentDirection { get ; private set ; } = Direction.None ;

    /// <summary>
    ///     Indicates whether the desk is currently moving.
    /// </summary>
    public bool IsMoving => CurrentDirection != Direction.None ;

    /// <summary>
    ///     Starts moving in the desired direction, issuing commands every DelayInterval until the cancellation token is
    ///     triggered.
    /// </summary>
    /// <param name="desired">The direction to move.</param>
    /// <param name="cancellationToken">Token to cancel the repeated move commands.</param>
    public Task StartMoveAsync ( Direction         desired ,
                                 CancellationToken cancellationToken )
    {
        lock ( _moveLock )
        {
            if ( desired == Direction.None || CurrentDirection == desired )
                return Task.CompletedTask ;

            var reversing = CurrentDirection != Direction.None ;
            var generation = ++ _moveGeneration ;
            CurrentDirection = desired ;
            _lastOperation = RunMoveAsync ( _lastOperation , desired , generation , reversing , cancellationToken ) ;
            return _lastOperation ;
        }
    }

    private async Task RunMoveAsync ( Task previous , Direction desired , long generation , bool reversing ,
                                      CancellationToken cancellationToken )
    {
        _logger.Debug ( "Starting repeated move commands: {Desired}" ,
                        desired ) ;

        var consecutiveFailures = 0 ;

        try
        {
            // Let the old loop release its last write before stopping and reversing.
            await WaitForPreviousAsync ( previous ).ConfigureAwait ( false ) ;
            if ( ! IsCurrentMove ( generation , cancellationToken ) )
                return ;

            if ( reversing && ! await _executor.StopMovement ( ).ConfigureAwait ( false ) )
                return ;

            while ( IsCurrentMove ( generation , cancellationToken ) )
            {
                var moveTask = desired == Direction.Up
                                   ? _executor.Up ( )
                                   : _executor.Down ( ) ;
                try
                {
                    var ok = await moveTask.ConfigureAwait ( false ) ;

                    if ( ! ok )
                    {
                        consecutiveFailures ++ ;
                        _logger.Debug ( "StartMoveAsync command failed: {Desired} (consecutive failures: {Count})" ,
                                        desired ,
                                        consecutiveFailures ) ;

                        if ( consecutiveFailures >= MaxConsecutiveFailures )
                        {
                            _logger.Warning ( "Stopping move due to {Count} consecutive failures" ,
                                              consecutiveFailures ) ;
                            break ;
                        }
                    }
                    else
                    {
                        consecutiveFailures = 0 ; // Reset on success
                    }
                }
                catch ( Exception ex )
                {
                    consecutiveFailures ++ ;
                    _logger.Error ( ex ,
                                    "StartMoveAsync command threw exception: {Desired} (consecutive failures: {Count})" ,
                                    desired ,
                                    consecutiveFailures ) ;

                    if ( consecutiveFailures >= MaxConsecutiveFailures )
                    {
                        _logger.Warning ( "Stopping move due to {Count} consecutive failures" ,
                                          consecutiveFailures ) ;
                        break ;
                    }
                }

                await Task.Delay ( DelayInterval ,
                                   cancellationToken ).ConfigureAwait ( false ) ;
            }
        }
        catch ( TaskCanceledException ex )
        {
            _logger.Debug ( ex ,
                            "Start move was canceled: {Desired}" ,
                            desired ) ;
        }
        finally
        {
            _logger.Debug ( "Stopped repeated move commands: {Desired}" ,
                            desired ) ;

            lock ( _moveLock )
            {
                if ( _moveGeneration == generation )
                    CurrentDirection = Direction.None ;
            }
        }
    }

    private bool IsCurrentMove ( long generation , CancellationToken cancellationToken )
    {
        return ! cancellationToken.IsCancellationRequested && Volatile.Read ( ref _moveGeneration ) == generation ;
    }

    /// <summary>
    ///     Stops issuing move commands and sends a stop after any in-flight write.
    /// </summary>
    public Task StopMoveAsync ( )
    {
        lock ( _moveLock )
        {
            ++ _moveGeneration ;
            CurrentDirection = Direction.None ;
            _lastOperation = StopAfterAsync ( _lastOperation ) ;
            return _lastOperation ;
        }
    }

    private async Task StopAfterAsync ( Task previous )
    {
        await WaitForPreviousAsync ( previous ).ConfigureAwait ( false ) ;
        await _executor.StopMovement ( ).ConfigureAwait ( false ) ;
    }

    private async Task WaitForPreviousAsync ( Task previous )
    {
        try
        {
            await previous.ConfigureAwait ( false ) ;
        }
        catch ( Exception ex )
        {
            _logger.Warning ( ex , "Previous desk movement command failed" ) ;
        }
    }
}
