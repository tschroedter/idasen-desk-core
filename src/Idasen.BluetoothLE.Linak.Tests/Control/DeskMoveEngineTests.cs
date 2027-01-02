using FluentAssertions ;
using Idasen.BluetoothLE.Linak.Control ;
using Idasen.BluetoothLE.Linak.Interfaces ;
using Idasen.TestLogger ;
using NSubstitute ;

namespace Idasen.BluetoothLE.Linak.Tests.Control ;

[ TestClass ]
public class DeskMoveEngineTests : IDisposable
{
    private IDeskCommandExecutor _executor = null! ;
    private InMemoryLogger       _logger   = null! ;

    public void Dispose ( )
    {
        _logger.Dispose ( ) ;

        GC.SuppressFinalize ( this ) ;
    }

    private DeskMoveEngine CreateSut ( )
    {
        return new DeskMoveEngine ( _logger ,
                                    _executor ) ;
    }

    [ TestInitialize ]
    public void Init ( )
    {
        _logger   = new InMemoryLogger ( ) ;
        _executor = Substitute.For < IDeskCommandExecutor > ( ) ;
        _executor.Up ( ).Returns ( Task.FromResult ( true ) ) ;
        _executor.Down ( ).Returns ( Task.FromResult ( true ) ) ;
        _executor.StopMovement ( ).Returns ( Task.FromResult ( true ) ) ;
    }

    [ TestMethod ]
    public async Task Constructor_NullLogger_Throws ( )
    {
        DeskMoveEngine sut ;

        var act = async ( ) =>
                  {
                      sut = new DeskMoveEngine ( null! ,
                                                 _executor ) ;
                      _ = sut.ToString ( ) ;
                      await Task.Yield ( ) ;
                  } ;

        await act.Should ( ).ThrowAsync < ArgumentNullException > ( ) ;
    }

    [ TestMethod ]
    public async Task Constructor_NullExecutor_Throws ( )
    {
        DeskMoveEngine sut ;

        var act = async ( ) =>
                  {
                      sut = new DeskMoveEngine ( _logger ,
                                                 null! ) ;
                      _ = sut.ToString ( ) ;
                      await Task.Yield ( ) ;
                  } ;
        await act.Should ( ).ThrowAsync < ArgumentNullException > ( ) ;
    }

    [ TestMethod ]
    public async Task DelayInterval_Default_Is100ms ( )
    {
        var sut = CreateSut ( ) ;

        await Task.Yield ( ) ;

        sut.DelayInterval.Should ( ).Be ( TimeSpan.FromMilliseconds ( 100 ) ) ;
    }

    [ TestMethod ]
    public async Task DelayInterval_CanBeSet ( )
    {
        var sut = CreateSut ( ) ;

        sut.DelayInterval = TimeSpan.FromSeconds ( 1 ) ;

        await Task.Yield ( ) ;

        sut.DelayInterval.Should ( ).Be ( TimeSpan.FromSeconds ( 1 ) ) ;
    }

    [ TestMethod ]
    public async Task StartMove_None_DoesNothing ( )
    {
        var sut = CreateSut ( ) ;

        await sut.StartMoveAsync ( Direction.None ,
                                   CancellationToken.None ) ;

        await _executor.DidNotReceive ( ).Up ( ) ;
        await _executor.DidNotReceive ( ).Down ( ) ;
    }

    [ TestMethod ]
    public async Task StartMove_Up_IssuesRepeatedUpCommands ( )
    {
        var sut = CreateSut ( ) ;
        using var cts = new CancellationTokenSource ( ) ;
        var callCount = 0 ;
        _executor.Up ( ).Returns ( _ =>
                                  {
                                      if ( ++ callCount == 2 )
                                          cts.Cancel ( ) ;

                                      return Task.FromResult ( true ) ;
                                  } ) ;

        sut.DelayInterval = TimeSpan.Zero ;

        await sut.StartMoveAsync ( Direction.Up ,
                                   cts.Token ) ;

        await _executor.Received ( 2 ).Up ( ) ;
    }

    [ TestMethod ]
    public async Task StartMove_Down_IssuesRepeatedDownCommands ( )
    {
        var sut = CreateSut ( ) ;
        using var cts = new CancellationTokenSource ( ) ;
        var callCount = 0 ;
        _executor.Down ( ).Returns ( _ =>
                                    {
                                        if ( ++ callCount == 2 )
                                            cts.Cancel ( ) ;

                                        return Task.FromResult ( true ) ;
                                    } ) ;

        sut.DelayInterval = TimeSpan.Zero ;

        await sut.StartMoveAsync ( Direction.Down ,
                                   cts.Token ) ;

        await _executor.Received ( 2 ).Down ( ) ;
    }

    [ TestMethod ]
    public async Task StartMove_SameDirection_DoesNotReissue ( )
    {
        var sut = CreateSut ( ) ;
        using var cts = new CancellationTokenSource ( ) ;
        var upStarted = new TaskCompletionSource ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        var completeUp = new TaskCompletionSource < bool > ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        _executor.Up ( ).Returns ( _ =>
                                  {
                                      upStarted.TrySetResult ( ) ;
                                      return completeUp.Task ;
                                  } ) ;

        var firstMove = sut.StartMoveAsync ( Direction.Up ,
                                             cts.Token ) ;
        await upStarted.Task.WaitAsync ( TimeSpan.FromSeconds ( 2 ) ) ;

        await sut.StartMoveAsync ( Direction.Up ,
                                   cts.Token ) ;
        _executor.ReceivedCalls ( )
                 .Count ( call => call.GetMethodInfo ( ).Name == nameof ( IDeskCommandExecutor.Up ) )
                 .Should ( ).Be ( 1 ) ;

        completeUp.SetResult ( true ) ;
        cts.Cancel ( ) ;
        await firstMove.WaitAsync ( TimeSpan.FromSeconds ( 2 ) ) ;
    }

    [ TestMethod ]
    public async Task StartMove_OppositeDirection_StopsAfterUpWriteAndKeepsMovingDown ( )
    {
        var sut = CreateSut ( ) ;
        sut.DelayInterval = TimeSpan.FromMilliseconds ( 10 ) ;
        var upWrite = new TaskCompletionSource < bool > ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        var downRepeated = new TaskCompletionSource ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        var downWrites = 0 ;
        _executor.Up ( ).Returns ( upWrite.Task ) ;
        _executor.Down ( ).Returns ( _ =>
                                     {
                                         if ( Interlocked.Increment ( ref downWrites ) == 2 )
                                             downRepeated.TrySetResult ( ) ;
                                         return Task.FromResult ( true ) ;
                                     } ) ;

        var up = sut.StartMoveAsync ( Direction.Up , CancellationToken.None ) ;
        var down = sut.StartMoveAsync ( Direction.Down , CancellationToken.None ) ;
        try
        {
            await _executor.DidNotReceive ( ).Down ( ) ;
            await _executor.DidNotReceive ( ).StopMovement ( ) ;
            upWrite.SetResult ( true ) ;
            await up.WaitAsync ( TimeSpan.FromSeconds ( 2 ) ) ;
            await downRepeated.Task.WaitAsync ( TimeSpan.FromSeconds ( 2 ) ) ;
            sut.CurrentDirection.Should ( ).Be ( Direction.Down ) ;
            _executor.ReceivedCalls ( ).Select ( call => call.GetMethodInfo ( ).Name ).Take ( 4 )
                     .Should ( ).Equal ( "Up" , "StopMovement" , "Down" , "Down" ) ;
        }
        finally
        {
            upWrite.TrySetResult ( true ) ;
            await sut.StopMoveAsync ( ) ;
            await down ;
        }
    }

    [ TestMethod ]
    public async Task StopMove_WhileReversalIsWaiting_DoesNotStartReversal ( )
    {
        var sut = CreateSut ( ) ;
        var upWrite = new TaskCompletionSource < bool > ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        _executor.Up ( ).Returns ( upWrite.Task ) ;

        var up = sut.StartMoveAsync ( Direction.Up , CancellationToken.None ) ;
        var down = sut.StartMoveAsync ( Direction.Down , CancellationToken.None ) ;
        var stop = sut.StopMoveAsync ( ) ;
        upWrite.SetResult ( true ) ;
        await Task.WhenAll ( up , down , stop ).WaitAsync ( TimeSpan.FromSeconds ( 2 ) ) ;

        await _executor.Received ( 1 ).StopMovement ( ) ;
        await _executor.DidNotReceive ( ).Down ( ) ;
        sut.IsMoving.Should ( ).BeFalse ( ) ;
    }

    [ TestMethod ]
    public async Task StartMove_Cancels_ResetsDirection ( )
    {
        var sut = CreateSut ( ) ;
        using var cts = new CancellationTokenSource ( ) ;
        _executor.Up ( ).Returns ( _ =>
                                  {
                                      cts.Cancel ( ) ;
                                      return Task.FromResult ( true ) ;
                                  } ) ;

        await sut.StartMoveAsync ( Direction.Up ,
                                   cts.Token ) ;

        sut.CurrentDirection.Should ( ).Be ( Direction.None ) ;
    }

    [ TestMethod ]
    public async Task StopMove_ResetsDirection ( )
    {
        var sut = CreateSut ( ) ;

        await sut.StopMoveAsync ( ) ; // Should not throw

        // Assert that the direction is reset to None
        sut.CurrentDirection.Should ( ).Be ( Direction.None ) ;
    }

    [ TestMethod ]
    public async Task StopMoveAsync_CallsExecutorStopMovement ( )
    {
        var sut = CreateSut ( ) ;

        await sut.StopMoveAsync ( ) ;

        // Verify that StopMovement is called exactly once
        await _executor.Received ( 1 ).StopMovement ( ) ;

        // Verify that the direction is reset to None
        sut.CurrentDirection.Should ( ).Be ( Direction.None ) ;
    }

    [ TestMethod ]
    public async Task StartMoveAsync_CommandFails_LogsDebugMessage ( )
    {
        var sut = CreateSut ( ) ;
        using var cts = new CancellationTokenSource ( ) ;
        _executor.Up ( ).Returns ( _ =>
                                  {
                                      cts.Cancel ( ) ;
                                      return Task.FromResult ( false ) ;
                                  } ) ;

        await sut.StartMoveAsync ( Direction.Up ,
                                   cts.Token ) ;

        var message = $"StartMoveAsync command failed: {Direction.Up} (consecutive failures:" ;

        _logger.Contains ( message )
               .Should ( )
               .BeTrue ( ) ;
    }

    [ TestMethod ]
    public async Task StartMoveAsync_ConsecutiveFailures_StopsAfterThreeFailures ( )
    {
        var sut = CreateSut ( ) ;
        _executor.Up ( ).Returns ( Task.FromResult ( false ) ) ;
        sut.DelayInterval = TimeSpan.Zero ;

        await sut.StartMoveAsync ( Direction.Up ,
                                   CancellationToken.None ) ;

        await _executor.Received ( 3 ).Up ( ) ;

        var message = "Stopping move due to 3 consecutive failures" ;

        _logger.Contains ( message )
               .Should ( )
               .BeTrue ( ) ;
        sut.CurrentDirection.Should ( ).Be ( Direction.None ) ;
    }

    [ TestMethod ]
    public async Task StartMoveAsync_FailureThenSuccess_ResetsFailureCounter ( )
    {
        var sut = CreateSut ( ) ;
        using var cts = new CancellationTokenSource ( ) ;
        var callCount = 0 ;
        _executor.Up ( ).Returns ( _ =>
                                  {
                                      if ( ++ callCount == 4 )
                                          cts.Cancel ( ) ;

                                      return Task.FromResult ( callCount > 1 ) ;
                                  } ) ;
        sut.DelayInterval = TimeSpan.Zero ;

        await sut.StartMoveAsync ( Direction.Up ,
                                   cts.Token ) ;

        await _executor.Received ( 4 ).Up ( ) ;

        var message = "Stopping move due to " ;

        _logger.Contains ( message )
               .Should ( )
               .BeFalse ( ) ;
    }

    [ TestMethod ]
    public async Task StartMoveAsync_AlternatingFailuresAndSuccesses_DoesNotStop ( )
    {
        var sut = CreateSut ( ) ;
        using var cts = new CancellationTokenSource ( ) ;
        var callCount = 0 ;
        _executor.Up ( ).Returns ( _ =>
                                  {
                                      if ( ++ callCount == 4 )
                                          cts.Cancel ( ) ;

                                      return Task.FromResult ( callCount % 2 == 0 ) ;
                                  } ) ;
        sut.DelayInterval = TimeSpan.Zero ;

        await sut.StartMoveAsync ( Direction.Up ,
                                   cts.Token ) ;

        await _executor.Received ( 4 ).Up ( ) ;

        var message = "Stopping move due to 3 consecutive failures" ;

        _logger.Contains ( message )
               .Should ( )
               .BeFalse ( ) ;
    }

    [ TestMethod ]
    public async Task StartMoveAsync_ExceptionThrown_CountsAsFailure ( )
    {
        var sut = CreateSut ( ) ;
        _executor.Up ( )
                 .Returns ( Task.FromException < bool > ( new InvalidOperationException ( "Test exception" ) ) ) ;
        sut.DelayInterval = TimeSpan.Zero ;

        await sut.StartMoveAsync ( Direction.Up ,
                                   CancellationToken.None ) ;

        await _executor.Received ( 3 ).Up ( ) ;

        var message = $"StartMoveAsync command threw exception: {Direction.Up} (consecutive failures:" ;

        _logger.Contains ( message )
               .Should ( )
               .BeTrue ( ) ;

        // Verify that a warning was logged
        message = "Stopping move due to 3 consecutive failures" ;

        _logger.Contains ( message )
               .Should ( )
               .BeTrue ( ) ;

        // Verify that the direction is reset to None
        sut.CurrentDirection.Should ( ).Be ( Direction.None ) ;
    }

    [ TestMethod ]
    public async Task StartMoveAsync_TwoFailuresThenSuccess_ContinuesWorking ( )
    {
        var sut = CreateSut ( ) ;
        using var cts = new CancellationTokenSource ( ) ;
        var callCount = 0 ;
        _executor.Up ( ).Returns ( _ =>
                                  {
                                      if ( ++ callCount == 4 )
                                          cts.Cancel ( ) ;

                                      return Task.FromResult ( callCount > 2 ) ;
                                  } ) ;
        sut.DelayInterval = TimeSpan.Zero ;

        await sut.StartMoveAsync ( Direction.Up ,
                                   cts.Token ) ;

        await _executor.Received ( 4 ).Up ( ) ;

        var message = "Stopping move due to" ;

        _logger.Contains ( message )
               .Should ( )
               .BeFalse ( ) ;
    }

    [ TestMethod ]
    public async Task StartMoveAsync_DownCommandConsecutiveFailures_StopsAfterThreeFailures ( )
    {
        var sut = CreateSut ( ) ;

        // Simulate failures in the Down command
        _executor.Down ( ).Returns ( Task.FromResult ( false ) ) ;

        sut.DelayInterval = TimeSpan.Zero ;

        await sut.StartMoveAsync ( Direction.Down ,
                                   CancellationToken.None ) ;

        await _executor.Received ( 3 ).Down ( ) ;

        // Verify that a warning was logged
        var message = "Stopping move due to 3 consecutive failures" ;

        _logger.Contains ( message )
               .Should ( )
               .BeTrue ( ) ;

        // Verify that the direction is reset to None
        sut.CurrentDirection
           .Should ( )
           .Be ( Direction.None ) ;
    }
}
