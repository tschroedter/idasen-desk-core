using System.Reactive.Concurrency ;
using System.Reactive.Subjects ;
using FluentAssertions ;
using Idasen.BluetoothLE.Linak.Control ;
using Idasen.BluetoothLE.Linak.Interfaces ;
using Idasen.TestLogger ;
using NSubstitute ;
using Serilog ;
using Serilog.Core ;

namespace Idasen.BluetoothLE.Linak.Tests.Control ;

[ TestClass ]
public sealed class DeskMoverTests : IDisposable
{
    private readonly Subject < uint >                      _finishedSubject              = new( ) ;
    private readonly Subject < uint >                      _initialHeightSubject         = new( ) ;
    private readonly Subject < HeightSpeedDetails >        _heightAndSpeedChangedSubject = new( ) ;
    private          IStoppingHeightCalculator             _calculator                   = null! ;
    private          IDeskMoveEngine                       _engine                       = null! ;
    private          IDeskCommandExecutor                  _executor                     = null! ;
    private          IDeskMoveGuard                        _guard                        = null! ;
    private          IDeskHeightAndSpeed                   _heightAndSpeed               = null! ;
    private          DeskLocationHandlers                  _locationHandler              = null! ;
    private          ILogger                               _logger                       = null! ;
    private          IDeskMovementMonitorFactory           _monitorFactory               = null! ;
    private          DeskMovementHandlers                  _movementHandler              = null! ;
    private          IInitialHeightAndSpeedProviderFactory _providerFactory              = null! ;
    private          IScheduler                            _scheduler                    = null! ;
    private          ISubject < uint >                     _subjectFinished              = null! ;

    public void Dispose ( )
    {
        ( _subjectFinished as IDisposable )?.Dispose ( ) ;
        _finishedSubject.Dispose ( ) ;
        _initialHeightSubject.Dispose ( ) ;
        _heightAndSpeedChangedSubject.Dispose ( ) ;
    }

    [ TestInitialize ]
    public void Setup ( )
    {
        _logger          = Logger.None ; // Use Serilog's NullLogger instead of mocking
        _scheduler       = Scheduler.Immediate ;
        _providerFactory = Substitute.For < IInitialHeightAndSpeedProviderFactory > ( ) ;
        _monitorFactory  = Substitute.For < IDeskMovementMonitorFactory > ( ) ;
        _executor        = Substitute.For < IDeskCommandExecutor > ( ) ;
        _heightAndSpeed  = Substitute.For < IDeskHeightAndSpeed > ( ) ;
        _calculator      = Substitute.For < IStoppingHeightCalculator > ( ) ;
        _subjectFinished = _finishedSubject ;
        _engine          = Substitute.For < IDeskMoveEngine > ( ) ;
        _guard           = Substitute.For < IDeskMoveGuard > ( ) ;

        _locationHandler = new DeskLocationHandlers ( _heightAndSpeed ,
                                                      _providerFactory ) ;
        _movementHandler = new DeskMovementHandlers ( _monitorFactory ,
                                                      _executor ,
                                                      _calculator ,
                                                      _engine ,
                                                      _guard ) ;


        _heightAndSpeed.HeightAndSpeedChanged
                       .Returns ( _heightAndSpeedChangedSubject ) ;
    }

    private DeskMover CreateSut ( )
    {
        return new DeskMover ( _logger ,
                               _scheduler ,
                               _subjectFinished ,
                               _locationHandler ,
                               _movementHandler ) ;
    }

    private DeskMover CreateSutWithLogger ( ILogger logger )
    {
        return new DeskMover ( logger ,
                               _scheduler ,
                               _subjectFinished ,
                               _locationHandler ,
                               _movementHandler ) ;
    }

    private void StartMovement ( DeskMover sut )
    {
        var initialProvider = Substitute.For < IInitialHeightProvider > ( ) ;
        initialProvider.Finished.Returns ( _initialHeightSubject ) ;
        _providerFactory.Create ( _executor ,
                                  _heightAndSpeed ).Returns ( initialProvider ) ;
        _calculator.MoveIntoDirection.Returns ( Direction.Up ) ;
        sut.TargetHeight = 1000 ;
        sut.Initialize ( ) ;
        _initialHeightSubject.OnNext ( 500 ) ;
        sut.IsAllowedToMove.Should ( ).BeTrue ( ) ;
    }

    [ TestCleanup ]
    public void Cleanup ( )
    {
        Dispose ( ) ;
    }

    [ TestMethod ]
    public void Initialize_SetsUpProvidersAndSubscriptions ( )
    {
        // Arrange
        var monitor         = Substitute.For < IDeskMovementMonitor > ( ) ;
        var initialProvider = Substitute.For < IInitialHeightProvider > ( ) ;
        _monitorFactory.Create ( _heightAndSpeed ).Returns ( monitor ) ;
        _providerFactory.Create ( _executor ,
                                  _heightAndSpeed ).Returns ( initialProvider ) ;
        initialProvider!.Finished.Returns ( _finishedSubject ) ;
        _heightAndSpeed.HeightAndSpeedChanged.Returns ( _heightAndSpeedChangedSubject ) ;
        _guard.TargetHeightReached.Returns ( _finishedSubject ) ;

        using var sut = CreateSut ( ) ;

        // Act
        sut.Initialize ( ) ;

        // Assert
        monitor.Received ( 1 ).Initialize ( ) ;
        initialProvider.Received ( 1 ).Initialize ( ) ;
    }

    [ TestMethod ]
    public void Start_CallsInitialProviderStart ( )
    {
        // Arrange
        var initialProvider = Substitute.For < IInitialHeightProvider > ( ) ;
        _providerFactory.Create ( _executor ,
                                  _heightAndSpeed ).Returns ( initialProvider ) ;
        initialProvider.Finished.Returns ( _finishedSubject ) ;
        _heightAndSpeed.HeightAndSpeedChanged.Returns ( _heightAndSpeedChangedSubject ) ;
        _guard.TargetHeightReached.Returns ( _finishedSubject ) ;

        using var sut = CreateSut ( ) ;
        sut.Initialize ( ) ;

        // Act
        sut.Start ( ) ;

        // Assert
        initialProvider.Received ( 1 ).Start ( ) ;
    }

    [ TestMethod ]
    public async Task Up_WhenAllowedToMove_CallsExecutorUp ( )
    {
        // Arrange
        using var sut = CreateSut ( ) ;
        _executor.Up ( ).Returns ( Task.FromResult ( true ) ) ;
        StartMovement ( sut ) ;

        // Act
        var result = await sut.Up ( ) ;

        // Assert
        result.Should ( ).BeTrue ( ) ;
        await _executor.Received ( 1 ).Up ( ) ;
    }

    [ TestMethod ]
    public async Task Up_WhenNotAllowedToMove_ReturnsFalse ( )
    {
        // Arrange
        using var sut = CreateSut ( ) ;
        sut.IsAllowedToMove.Should ( ).BeFalse ( ) ;

        // Act
        var result = await sut.Up ( ) ;

        // Assert
        result.Should ( ).BeFalse ( ) ;
        await _executor.DidNotReceive ( ).Up ( ) ;
    }

    [ TestMethod ]
    public async Task Down_WhenAllowedToMove_CallsExecutorDown ( )
    {
        // Arrange
        using var sut = CreateSut ( ) ;
        _executor.Down ( ).Returns ( Task.FromResult ( true ) ) ;
        StartMovement ( sut ) ;

        // Act
        var result = await sut.Down ( ) ;

        // Assert
        result.Should ( ).BeTrue ( ) ;
        await _executor.Received ( 1 ).Down ( ) ;
    }

    [ TestMethod ]
    public async Task Down_WhenNotAllowedToMove_ReturnsFalse ( )
    {
        // Arrange
        using var sut = CreateSut ( ) ;
        sut.IsAllowedToMove.Should ( ).BeFalse ( ) ;

        // Act
        var result = await sut.Down ( ) ;

        // Assert
        result.Should ( ).BeFalse ( ) ;
        await _executor.DidNotReceive ( ).Down ( ) ;
    }

    [ TestMethod ]
    public async Task StopMovement_StopsEngineAndEmitsFinished ( )
    {
        // Arrange
        using var sut = CreateSut ( ) ;
        StartMovement ( sut ) ;
        _engine.ClearReceivedCalls ( ) ;

        // Act
        var result = await sut.StopMovement ( ) ;

        // Assert
        result.Should ( ).BeTrue ( ) ;
        await _engine.Received ( 1 ).StopMoveAsync ( ) ;
    }

    [ TestMethod ]
    public async Task StopMovement_CallsGuardStopGuarding ( )
    {
        // Arrange
        var monitor         = Substitute.For < IDeskMovementMonitor > ( ) ;
        var initialProvider = Substitute.For < IInitialHeightProvider > ( ) ;
        _monitorFactory.Create ( _heightAndSpeed ).Returns ( monitor ) ;
        _providerFactory.Create ( _executor ,
                                  _heightAndSpeed ).Returns ( initialProvider ) ;
        initialProvider.Finished.Returns ( _finishedSubject ) ;
        _heightAndSpeed.HeightAndSpeedChanged.Returns ( _heightAndSpeedChangedSubject ) ;
        using var sut = CreateSut ( ) ;
        StartMovement ( sut ) ;

        sut.Start ( ) ;

        // Act
        await sut.StopMovement ( ) ;

        // Assert
        _guard.Received ( 1 ).StopGuarding ( ) ;
    }

    [ TestMethod ]
    public async Task StopMovement_WhenAlreadyStopped_DoesNotCallGuardAgainButCallsEngine ( )
    {
        // Arrange
        var monitor         = Substitute.For < IDeskMovementMonitor > ( ) ;
        var initialProvider = Substitute.For < IInitialHeightProvider > ( ) ;
        _monitorFactory.Create ( _heightAndSpeed ).Returns ( monitor ) ;
        _providerFactory.Create ( _executor ,
                                  _heightAndSpeed ).Returns ( initialProvider ) ;
        initialProvider.Finished.Returns ( _finishedSubject ) ;
        _heightAndSpeed.HeightAndSpeedChanged.Returns ( _heightAndSpeedChangedSubject ) ;

        using var sut = CreateSut ( ) ;
        StartMovement ( sut ) ;
        _engine.ClearReceivedCalls ( ) ;

        // Act
        await sut.StopMovement ( ) ;
        await sut.StopMovement ( ) ;

        // Assert
        _guard.Received ( 1 ).StopGuarding ( ) ;         // Guard should only be called once
        await _engine.Received ( 2 ).StopMoveAsync ( ) ; // Engine should be called twice to ensure loop stops
    }

    [ TestMethod ]
    public void Dispose_CleansUpResources ( )
    {
        // Arrange
        var monitor         = Substitute.For < IDeskMovementMonitor > ( ) ;
        var initialProvider = Substitute.For < IInitialHeightProvider > ( ) ;
        _monitorFactory.Create ( _heightAndSpeed ).Returns ( monitor ) ;
        _providerFactory.Create ( _executor ,
                                  _heightAndSpeed ).Returns ( initialProvider ) ;
        initialProvider.Finished.Returns ( _finishedSubject ) ;
        _heightAndSpeed.HeightAndSpeedChanged.Returns ( _heightAndSpeedChangedSubject ) ;
        _guard.TargetHeightReached.Returns ( _finishedSubject ) ;

        // Act
        var act = ( ) =>
                  {
                      var sut = CreateSut ( ) ;
                      sut.Initialize ( ) ;
                      sut.Dispose ( ) ;
                  } ;

        // Assert
        act.Should ( ).NotThrow ( ) ;
    }

    [ TestMethod ]
    public void Height_ForIsAllowedToMoveIsTrueAndSuccessAndNotified_UpdatesHeight ( )
    {
        // Arrange
        using var sut = CreateSut ( ) ;
        StartMovement ( sut ) ;

        var expectedHeight = 123u ;
        var speed          = 0 ;
        _heightAndSpeed.Height.Returns ( expectedHeight ) ;

        // Act
        _heightAndSpeedChangedSubject.OnNext ( new HeightSpeedDetails ( DateTimeOffset.Now ,
                                                                        expectedHeight ,
                                                                        speed ) ) ;

        // Assert
        sut.Height.Should ( ).Be ( expectedHeight ,
                                   "the height should be updated when notified" ) ;
    }

    [ TestMethod ]
    public void Initialize_SubscribesToMonitorInactivityDetected ( )
    {
        // Arrange
        var       monitor           = Substitute.For < IDeskMovementMonitor > ( ) ;
        using var inactivitySubject = new Subject < string > ( ) ;
        var       initialProvider   = Substitute.For < IInitialHeightProvider > ( ) ;

        _monitorFactory.Create ( _heightAndSpeed ).Returns ( monitor ) ;
        _providerFactory.Create ( _executor ,
                                  _heightAndSpeed ).Returns ( initialProvider ) ;
        initialProvider!.Finished.Returns ( _finishedSubject ) ;
        _heightAndSpeed.HeightAndSpeedChanged.Returns ( _heightAndSpeedChangedSubject ) ;
        _guard.TargetHeightReached.Returns ( _finishedSubject ) ;
        monitor.InactivityDetected.Returns ( inactivitySubject ) ;

        using var sut = CreateSut ( ) ;

        // Act
        sut.Initialize ( ) ;

        // Assert - verify subscription was created
        _ = monitor.Received ( 1 ).InactivityDetected ;
    }

    [ TestMethod ]
    public void InactivityDetected_StopsMovementAndEngine ( )
    {
        // Arrange
        var       monitor           = Substitute.For < IDeskMovementMonitor > ( ) ;
        using var inactivitySubject = new Subject < string > ( ) ;
        var       initialProvider   = Substitute.For < IInitialHeightProvider > ( ) ;

        _monitorFactory.Create ( _heightAndSpeed ).Returns ( monitor ) ;
        _providerFactory.Create ( _executor ,
                                  _heightAndSpeed ).Returns ( initialProvider ) ;
        initialProvider!.Finished.Returns ( _finishedSubject ) ;
        _heightAndSpeed.HeightAndSpeedChanged.Returns ( _heightAndSpeedChangedSubject ) ;
        _guard.TargetHeightReached.Returns ( _finishedSubject ) ;
        monitor.InactivityDetected.Returns ( inactivitySubject ) ;

        using var sut = CreateSut ( ) ;
        StartMovement ( sut ) ;

        // Act - emit inactivity event
        inactivitySubject.OnNext ( "No height updates received" ) ;

        // Assert
        _engine.Received ( ).StopMoveAsync ( ) ;
        sut.IsAllowedToMove.Should ( ).BeFalse ( "movement should be stopped after inactivity" ) ;
    }

    [ TestMethod ]
    public void InactivityDetected_LogsError ( )
    {
        // Arrange
        using var loggerMock        = new InMemoryLogger ( ) ;
        var       monitor           = Substitute.For < IDeskMovementMonitor > ( ) ;
        using var inactivitySubject = new Subject < string > ( ) ;
        var       initialProvider   = Substitute.For < IInitialHeightProvider > ( ) ;
        var       reason            = "No height updates received for timeout period" ;

        _monitorFactory.Create ( _heightAndSpeed ).Returns ( monitor ) ;
        _providerFactory.Create ( _executor ,
                                  _heightAndSpeed ).Returns ( initialProvider ) ;
        initialProvider!.Finished.Returns ( _finishedSubject ) ;
        _heightAndSpeed.HeightAndSpeedChanged.Returns ( _heightAndSpeedChangedSubject ) ;
        _guard.TargetHeightReached.Returns ( _finishedSubject ) ;
        monitor.InactivityDetected.Returns ( inactivitySubject ) ;

        using var sut = CreateSutWithLogger ( loggerMock ) ;
        sut.Initialize ( ) ;

        // Act - emit inactivity event
        inactivitySubject.OnNext ( reason ) ;

        // Assert
        loggerMock.Contains ( "Movement stopped due to inactivity" )
                  .Should ( )
                  .BeTrue ( ) ;
        loggerMock.Contains ( reason )
                  .Should ( )
                  .BeTrue ( ) ;
    }

    [ TestMethod ]
    public void InitialHeightReported_SetsCalculatorHeightAndInitialSpeed ( )
    {
        // Arrange
        var       monitor           = Substitute.For < IDeskMovementMonitor > ( ) ;
        using var inactivitySubject = new Subject < string > ( ) ;
        var       initialProvider   = Substitute.For < IInitialHeightProvider > ( ) ;
        _monitorFactory.Create ( _heightAndSpeed ).Returns ( monitor ) ;
        _providerFactory.Create ( _executor ,
                                  _heightAndSpeed ).Returns ( initialProvider ) ;
        initialProvider!.Finished.Returns ( _initialHeightSubject ) ;
        _heightAndSpeed.HeightAndSpeedChanged.Returns ( _heightAndSpeedChangedSubject ) ;
        _guard.TargetHeightReached.Returns ( _finishedSubject ) ;
        monitor.InactivityDetected.Returns ( inactivitySubject ) ;
        _calculator.MoveIntoDirection.Returns ( Direction.Up ) ;

        using var sut = CreateSut ( ) ;
        sut.Initialize ( ) ;
        sut.TargetHeight = 1000 ;

        var testHeight = 500u ;

        // Act - simulate the provider reporting the initial height
        _initialHeightSubject.OnNext ( testHeight ) ;

        // Assert - the provider reports height; the initial speed is not available yet
        _calculator.Received ( 1 ).Height = testHeight ;
        _calculator.Received ( 1 ).Speed  = 0 ;
    }

    [ TestMethod ]
    public void InitialHeightReported_StartsMonitor ( )
    {
        // Arrange
        var       monitor           = Substitute.For < IDeskMovementMonitor > ( ) ;
        using var inactivitySubject = new Subject < string > ( ) ;
        var       initialProvider   = Substitute.For < IInitialHeightProvider > ( ) ;
        _monitorFactory.Create ( _heightAndSpeed ).Returns ( monitor ) ;
        _providerFactory.Create ( _executor ,
                                  _heightAndSpeed ).Returns ( initialProvider ) ;
        initialProvider!.Finished.Returns ( _initialHeightSubject ) ;
        _heightAndSpeed.HeightAndSpeedChanged.Returns ( _heightAndSpeedChangedSubject ) ;
        _guard.TargetHeightReached.Returns ( _finishedSubject ) ;
        monitor.InactivityDetected.Returns ( inactivitySubject ) ;
        _calculator.MoveIntoDirection.Returns ( Direction.Up ) ;

        using var sut = CreateSut ( ) ;
        sut.Initialize ( ) ;
        sut.TargetHeight = 1000 ; // Set a non-zero target

        // Act - report the initial height through the provider
        _initialHeightSubject.OnNext ( 500u ) ;

        // Assert
        monitor.Received ( 1 ).Start ( ) ;
    }

    [ TestMethod ]
    public void InitialHeightReported_StartsMonitorBeforeEngine ( )
    {
        // Arrange
        var       monitor           = Substitute.For < IDeskMovementMonitor > ( ) ;
        using var inactivitySubject = new Subject < string > ( ) ;
        var       initialProvider   = Substitute.For < IInitialHeightProvider > ( ) ;
        var       callOrder         = new List < string > ( ) ;

        _monitorFactory.Create ( _heightAndSpeed ).Returns ( monitor ) ;
        _providerFactory.Create ( _executor ,
                                  _heightAndSpeed ).Returns ( initialProvider ) ;
        initialProvider!.Finished.Returns ( _initialHeightSubject ) ;
        _heightAndSpeed.HeightAndSpeedChanged.Returns ( _heightAndSpeedChangedSubject ) ;
        _guard.TargetHeightReached.Returns ( _finishedSubject ) ;
        monitor.InactivityDetected.Returns ( inactivitySubject ) ;
        _calculator.MoveIntoDirection.Returns ( Direction.Up ) ;

        monitor.When ( m => m.Start ( ) )
               .Do ( _ => callOrder.Add ( "MonitorStart" ) ) ;
        _engine.When ( e => e.StartMoveAsync ( Arg.Any < Direction > ( ) ,
                                               Arg.Any < CancellationToken > ( ) ) )
               .Do ( _ => callOrder.Add ( "EngineStart" ) ) ;

        using var sut = CreateSut ( ) ;
        sut.Initialize ( ) ;
        sut.TargetHeight = 1000 ;

        // Act
        _initialHeightSubject.OnNext ( 500u ) ;

        // Assert
        callOrder.Should ( ).HaveCount ( 2 ) ;
        callOrder [ 0 ].Should ( ).Be ( "MonitorStart" ,
                                        "monitor should start before engine" ) ;
        callOrder [ 1 ].Should ( ).Be ( "EngineStart" ,
                                        "engine should start after monitor" ) ;
    }

    [ TestMethod ]
    public void InitialHeightReported_WhenTargetIsZero_DoesNotStartMonitor ( )
    {
        // Arrange
        var       monitor           = Substitute.For < IDeskMovementMonitor > ( ) ;
        using var inactivitySubject = new Subject < string > ( ) ;
        var       initialProvider   = Substitute.For < IInitialHeightProvider > ( ) ;
        _monitorFactory.Create ( _heightAndSpeed ).Returns ( monitor ) ;
        _providerFactory.Create ( _executor ,
                                  _heightAndSpeed ).Returns ( initialProvider ) ;
        initialProvider!.Finished.Returns ( _initialHeightSubject ) ;
        _heightAndSpeed.HeightAndSpeedChanged.Returns ( _heightAndSpeedChangedSubject ) ;
        _guard.TargetHeightReached.Returns ( _finishedSubject ) ;
        monitor.InactivityDetected.Returns ( inactivitySubject ) ;
        _calculator.MoveIntoDirection.Returns ( Direction.Up ) ;

        using var sut = CreateSut ( ) ;
        sut.Initialize ( ) ;
        sut.TargetHeight = 0 ; // Zero target should prevent movement

        // Act - report initial height with a zero target
        _initialHeightSubject.OnNext ( 500u ) ;

        // Assert - monitor.Start should not be called when TargetHeight is 0
        monitor.DidNotReceive ( ).Start ( ) ;
    }

    [ TestMethod ]
    public void InitialHeightReported_StartsMonitorForEachMovementCycle ( )
    {
        // Arrange
        var       monitor           = Substitute.For < IDeskMovementMonitor > ( ) ;
        using var inactivitySubject = new Subject < string > ( ) ;
        var       initialProvider   = Substitute.For < IInitialHeightProvider > ( ) ;
        _monitorFactory.Create ( _heightAndSpeed ).Returns ( monitor ) ;
        _providerFactory.Create ( _executor ,
                                  _heightAndSpeed ).Returns ( initialProvider ) ;
        initialProvider!.Finished.Returns ( _initialHeightSubject ) ;
        _heightAndSpeed.HeightAndSpeedChanged.Returns ( _heightAndSpeedChangedSubject ) ;
        _guard.TargetHeightReached.Returns ( _finishedSubject ) ;
        monitor.InactivityDetected.Returns ( inactivitySubject ) ;
        _calculator.MoveIntoDirection.Returns ( Direction.Up ) ;

        using var sut = CreateSut ( ) ;
        sut.Initialize ( ) ;
        sut.TargetHeight = 1000 ;

        // Act - report each initial height through the provider
        _initialHeightSubject.OnNext ( 500u ) ;
        _initialHeightSubject.OnNext ( 700u ) ;
        _initialHeightSubject.OnNext ( 900u ) ;

        // Assert
        monitor.Received ( 3 ).Start ( ) ;
    }

    [ TestMethod ]
    public void InitialHeightReported_SetsCalculatorTargetHeight ( )
    {
        // Arrange
        var       monitor           = Substitute.For < IDeskMovementMonitor > ( ) ;
        using var inactivitySubject = new Subject < string > ( ) ;
        var       initialProvider   = Substitute.For < IInitialHeightProvider > ( ) ;
        _monitorFactory.Create ( _heightAndSpeed ).Returns ( monitor ) ;
        _providerFactory.Create ( _executor ,
                                  _heightAndSpeed ).Returns ( initialProvider ) ;
        initialProvider!.Finished.Returns ( _initialHeightSubject ) ;
        _heightAndSpeed.HeightAndSpeedChanged.Returns ( _heightAndSpeedChangedSubject ) ;
        _guard.TargetHeightReached.Returns ( _finishedSubject ) ;
        monitor.InactivityDetected.Returns ( inactivitySubject ) ;
        _calculator.MoveIntoDirection.Returns ( Direction.Up ) ;

        using var sut = CreateSut ( ) ;
        sut.Initialize ( ) ;
        var expectedTargetHeight = 1000u ;
        sut.TargetHeight = expectedTargetHeight ;

        // Act
        _initialHeightSubject.OnNext ( 500u ) ;

        // Assert
        _calculator.Received ( 1 ).TargetHeight = expectedTargetHeight ;
    }

    [ TestMethod ]
    public void InitialHeightReported_StartsGuard ( )
    {
        // Arrange
        var       monitor           = Substitute.For < IDeskMovementMonitor > ( ) ;
        using var inactivitySubject = new Subject < string > ( ) ;
        var       initialProvider   = Substitute.For < IInitialHeightProvider > ( ) ;
        _monitorFactory.Create ( _heightAndSpeed ).Returns ( monitor ) ;
        _providerFactory.Create ( _executor ,
                                  _heightAndSpeed ).Returns ( initialProvider ) ;
        initialProvider!.Finished.Returns ( _initialHeightSubject ) ;
        _heightAndSpeed.HeightAndSpeedChanged.Returns ( _heightAndSpeedChangedSubject ) ;
        _guard.TargetHeightReached.Returns ( _finishedSubject ) ;
        monitor.InactivityDetected.Returns ( inactivitySubject ) ;
        _calculator.MoveIntoDirection.Returns ( Direction.Up ) ;

        using var sut = CreateSut ( ) ;
        sut.Initialize ( ) ;
        var targetHeight = 1000u ;
        sut.TargetHeight = targetHeight ;

        // Act
        _initialHeightSubject.OnNext ( 500u ) ;

        // Assert
        _guard.Received ( 1 ).StartGuarding ( Direction.Up ,
                                              targetHeight ,
                                              Arg.Any < CancellationToken > ( ) ) ;
    }

    [ TestMethod ]
    public void InitialHeightReported_StartsEngine ( )
    {
        // Arrange
        var       monitor           = Substitute.For < IDeskMovementMonitor > ( ) ;
        using var inactivitySubject = new Subject < string > ( ) ;
        var       initialProvider   = Substitute.For < IInitialHeightProvider > ( ) ;
        _monitorFactory.Create ( _heightAndSpeed ).Returns ( monitor ) ;
        _providerFactory.Create ( _executor ,
                                  _heightAndSpeed ).Returns ( initialProvider ) ;
        initialProvider!.Finished.Returns ( _initialHeightSubject ) ;
        _heightAndSpeed.HeightAndSpeedChanged.Returns ( _heightAndSpeedChangedSubject ) ;
        _guard.TargetHeightReached.Returns ( _finishedSubject ) ;
        monitor.InactivityDetected.Returns ( inactivitySubject ) ;
        _calculator.MoveIntoDirection.Returns ( Direction.Up ) ;

        using var sut = CreateSut ( ) ;
        sut.Initialize ( ) ;
        sut.TargetHeight = 1000 ;

        // Act
        _initialHeightSubject.OnNext ( 500u ) ;

        // Assert
        _engine.Received ( 1 ).StartMoveAsync ( Direction.Up ,
                                                Arg.Any < CancellationToken > ( ) ) ;
    }

    [ TestMethod ]
    public void InitialHeightReported_WhenDirectionIsNone_DoesNotStartEngine ( )
    {
        // Arrange
        var       monitor           = Substitute.For < IDeskMovementMonitor > ( ) ;
        using var inactivitySubject = new Subject < string > ( ) ;
        var       initialProvider   = Substitute.For < IInitialHeightProvider > ( ) ;
        _monitorFactory.Create ( _heightAndSpeed ).Returns ( monitor ) ;
        _providerFactory.Create ( _executor ,
                                  _heightAndSpeed ).Returns ( initialProvider ) ;
        initialProvider!.Finished.Returns ( _initialHeightSubject ) ;
        _heightAndSpeed.HeightAndSpeedChanged.Returns ( _heightAndSpeedChangedSubject ) ;
        _guard.TargetHeightReached.Returns ( _finishedSubject ) ;
        monitor.InactivityDetected.Returns ( inactivitySubject ) ;
        _calculator.MoveIntoDirection.Returns ( Direction.None ) ;

        using var sut = CreateSut ( ) ;
        sut.Initialize ( ) ;
        sut.TargetHeight = 1000 ;

        // Act
        _initialHeightSubject.OnNext ( 1000u ) ; // Already at target

        // Assert
        _engine.DidNotReceive ( ).StartMoveAsync ( Arg.Any < Direction > ( ) ,
                                                   Arg.Any < CancellationToken > ( ) ) ;
    }

    [ TestMethod ]
    public void InitialHeightReported_WhenDirectionIsNone_DoesNotStartMonitor ( )
    {
        // Arrange
        var       monitor           = Substitute.For < IDeskMovementMonitor > ( ) ;
        using var inactivitySubject = new Subject < string > ( ) ;
        var       initialProvider   = Substitute.For < IInitialHeightProvider > ( ) ;
        _monitorFactory.Create ( _heightAndSpeed ).Returns ( monitor ) ;
        _providerFactory.Create ( _executor ,
                                  _heightAndSpeed ).Returns ( initialProvider ) ;
        initialProvider!.Finished.Returns ( _initialHeightSubject ) ;
        _heightAndSpeed.HeightAndSpeedChanged.Returns ( _heightAndSpeedChangedSubject ) ;
        _guard.TargetHeightReached.Returns ( _finishedSubject ) ;
        monitor.InactivityDetected.Returns ( inactivitySubject ) ;
        _calculator.MoveIntoDirection.Returns ( Direction.None ) ;

        using var sut = CreateSut ( ) ;
        sut.Initialize ( ) ;
        sut.TargetHeight = 1000 ;

        // Act
        _initialHeightSubject.OnNext ( 1000u ) ; // Already at target

        // Assert
        monitor.DidNotReceive ( ).Start ( ) ;
    }

    [ TestMethod ]
    public async Task StopMovement_CallsMonitorStopWatchdogFirst ( )
    {
        // Arrange
        var       monitor              = Substitute.For < IDeskMovementMonitor > ( ) ;
        using var inactivitySubject    = new Subject < string > ( ) ;
        using var targetReachedSubject = new Subject < uint > ( ) ;
        var       initialProvider      = Substitute.For < IInitialHeightProvider > ( ) ;
        _monitorFactory.Create ( _heightAndSpeed ).Returns ( monitor ) ;
        _providerFactory.Create ( _executor ,
                                  _heightAndSpeed ).Returns ( initialProvider ) ;
        initialProvider!.Finished.Returns ( _finishedSubject ) ;
        _heightAndSpeed.HeightAndSpeedChanged.Returns ( _heightAndSpeedChangedSubject ) ;
        _guard.TargetHeightReached.Returns ( targetReachedSubject ) ;
        monitor.InactivityDetected.Returns ( inactivitySubject ) ;

        using var sut = CreateSut ( ) ;
        StartMovement ( sut ) ;

        // Act
        await sut.StopMovement ( ) ;

        // Assert - StopWatchdog should be called early to prevent race conditions
        monitor.Received ( 1 ).StopWatchdog ( ) ;
    }

    [ TestMethod ]
    public async Task StopMovement_StopsWatchdogAndEngineBeforeEmittingFinished ( )
    {
        // Arrange
        var       monitor              = Substitute.For < IDeskMovementMonitor > ( ) ;
        using var inactivitySubject    = new Subject < string > ( ) ;
        using var targetReachedSubject = new Subject < uint > ( ) ;
        var       initialProvider      = Substitute.For < IInitialHeightProvider > ( ) ;
        var       callOrder            = new List < string > ( ) ;

        _monitorFactory.Create ( _heightAndSpeed ).Returns ( monitor ) ;
        _providerFactory.Create ( _executor ,
                                  _heightAndSpeed ).Returns ( initialProvider ) ;
        initialProvider!.Finished.Returns ( _finishedSubject ) ;
        _heightAndSpeed.HeightAndSpeedChanged.Returns ( _heightAndSpeedChangedSubject ) ;
        _guard.TargetHeightReached.Returns ( targetReachedSubject ) ;
        monitor.InactivityDetected.Returns ( inactivitySubject ) ;

        monitor.When ( m => m.StopWatchdog ( ) )
               .Do ( _ => callOrder.Add ( "MonitorStop" ) ) ;
        _engine.When ( e => e.StopMoveAsync ( ) )
               .Do ( _ => callOrder.Add ( "EngineStop" ) ) ;
        _subjectFinished.Subscribe ( _ => callOrder.Add ( "FinishedEmitted" ) ) ;

        using var sut = CreateSut ( ) ;
        StartMovement ( sut ) ;

        // Act
        await sut.StopMovement ( ) ;

        // Assert
        callOrder.Should ( ).HaveCount ( 3 ) ;
        callOrder [ 0 ].Should ( ).Be ( "MonitorStop" ,
                                        "monitor should stop first to prevent race condition" ) ;
        callOrder [ 1 ].Should ( ).Be ( "EngineStop" ,
                                        "engine should stop to terminate move loop" ) ;
        callOrder [ 2 ].Should ( ).Be ( "FinishedEmitted" ,
                                        "finished event should emit after cleanup" ) ;
    }

    [ TestMethod ]
    public async Task StopMovement_WhenAlreadyStopped_StillCallsMonitorStopWatchdog ( )
    {
        // Arrange
        var       monitor           = Substitute.For < IDeskMovementMonitor > ( ) ;
        using var inactivitySubject = new Subject < string > ( ) ;
        var       initialProvider   = Substitute.For < IInitialHeightProvider > ( ) ;
        _monitorFactory.Create ( _heightAndSpeed ).Returns ( monitor ) ;
        _providerFactory.Create ( _executor ,
                                  _heightAndSpeed ).Returns ( initialProvider ) ;
        initialProvider!.Finished.Returns ( _finishedSubject ) ;
        _heightAndSpeed.HeightAndSpeedChanged.Returns ( _heightAndSpeedChangedSubject ) ;
        _guard.TargetHeightReached.Returns ( _finishedSubject ) ;
        monitor.InactivityDetected.Returns ( inactivitySubject ) ;

        using var sut = CreateSut ( ) ;
        StartMovement ( sut ) ;

        // Act - stop twice
        await sut.StopMovement ( ) ;
        monitor.ClearReceivedCalls ( ) ; // Clear the first call
        await sut.StopMovement ( ) ;

        // Assert - StopWatchdog should still be called even when already stopped to ensure watchdog stops
        monitor.Received ( 1 ).StopWatchdog ( ) ;
    }

    [ TestMethod ]
    public void InactivityDetected_CallsMonitorStopWatchdog ( )
    {
        // Arrange
        var       monitor           = Substitute.For < IDeskMovementMonitor > ( ) ;
        using var inactivitySubject = new Subject < string > ( ) ;
        var       initialProvider   = Substitute.For < IInitialHeightProvider > ( ) ;

        _monitorFactory.Create ( _heightAndSpeed ).Returns ( monitor ) ;
        _providerFactory.Create ( _executor ,
                                  _heightAndSpeed ).Returns ( initialProvider ) ;
        initialProvider!.Finished.Returns ( _finishedSubject ) ;
        _heightAndSpeed.HeightAndSpeedChanged.Returns ( _heightAndSpeedChangedSubject ) ;
        _guard.TargetHeightReached.Returns ( _finishedSubject ) ;
        monitor.InactivityDetected.Returns ( inactivitySubject ) ;

        using var sut = CreateSut ( ) ;
        StartMovement ( sut ) ;

        // Act - emit inactivity event
        inactivitySubject.OnNext ( "No height updates received" ) ;

        // Assert - StopWatchdog is called by StopMovement which is triggered by inactivity
        monitor.Received ( ).StopWatchdog ( ) ;
    }

    [ TestMethod ]
    public void TargetHeightReached_CallsMonitorStopWatchdog ( )
    {
        // Arrange
        var       monitor             = Substitute.For < IDeskMovementMonitor > ( ) ;
        using var inactivitySubject   = new Subject < string > ( ) ;
        using var targetHeightSubject = new Subject < uint > ( ) ;
        var       initialProvider     = Substitute.For < IInitialHeightProvider > ( ) ;

        _monitorFactory.Create ( _heightAndSpeed ).Returns ( monitor ) ;
        _providerFactory.Create ( _executor ,
                                  _heightAndSpeed ).Returns ( initialProvider ) ;
        initialProvider!.Finished.Returns ( _finishedSubject ) ;
        _heightAndSpeed.HeightAndSpeedChanged.Returns ( _heightAndSpeedChangedSubject ) ;
        _guard.TargetHeightReached.Returns ( targetHeightSubject ) ;
        monitor.InactivityDetected.Returns ( inactivitySubject ) ;

        using var sut = CreateSut ( ) ;
        StartMovement ( sut ) ;

        // Act - emit target height reached event
        targetHeightSubject.OnNext ( 1000u ) ;

        // Assert
        monitor.Received ( 1 ).StopWatchdog ( ) ;
    }

    [ TestMethod ]
    public void TargetHeightReached_CallsStopWatchdogBeforeEngineStop ( )
    {
        // Arrange
        var       monitor             = Substitute.For < IDeskMovementMonitor > ( ) ;
        using var inactivitySubject   = new Subject < string > ( ) ;
        using var targetHeightSubject = new Subject < uint > ( ) ;
        var       initialProvider     = Substitute.For < IInitialHeightProvider > ( ) ;
        var       callOrder           = new List < string > ( ) ;

        _monitorFactory.Create ( _heightAndSpeed ).Returns ( monitor ) ;
        _providerFactory.Create ( _executor ,
                                  _heightAndSpeed ).Returns ( initialProvider ) ;
        initialProvider!.Finished.Returns ( _finishedSubject ) ;
        _heightAndSpeed.HeightAndSpeedChanged.Returns ( _heightAndSpeedChangedSubject ) ;
        _guard.TargetHeightReached.Returns ( targetHeightSubject ) ;
        monitor.InactivityDetected.Returns ( inactivitySubject ) ;

        monitor.When ( m => m.StopWatchdog ( ) )
               .Do ( _ => callOrder.Add ( "MonitorStop" ) ) ;
        _engine.When ( e => e.StopMoveAsync ( ) )
               .Do ( _ => callOrder.Add ( "EngineStop" ) ) ;

        using var sut = CreateSut ( ) ;
        StartMovement ( sut ) ;

        // Act
        targetHeightSubject.OnNext ( 1000u ) ;

        // Assert - monitor should stop before engine to prevent race condition
        callOrder.Should ( ).HaveCount ( 2 ) ;
        callOrder [ 0 ].Should ( ).Be ( "MonitorStop" ,
                                        "monitor should stop before engine" ) ;
        callOrder [ 1 ].Should ( ).Be ( "EngineStop" ,
                                        "engine should stop after monitor" ) ;
    }

    [ TestMethod ]
    public void InactivityDetected_CallsStopWatchdogBeforeEngineStop ( )
    {
        // Arrange
        var       monitor           = Substitute.For < IDeskMovementMonitor > ( ) ;
        using var inactivitySubject = new Subject < string > ( ) ;
        var       initialProvider   = Substitute.For < IInitialHeightProvider > ( ) ;
        var       callOrder         = new List < string > ( ) ;
        var       reason            = "No height updates received" ;

        _monitorFactory.Create ( _heightAndSpeed ).Returns ( monitor ) ;
        _providerFactory.Create ( _executor ,
                                  _heightAndSpeed ).Returns ( initialProvider ) ;
        initialProvider!.Finished.Returns ( _finishedSubject ) ;
        _heightAndSpeed.HeightAndSpeedChanged.Returns ( _heightAndSpeedChangedSubject ) ;
        _guard.TargetHeightReached.Returns ( _finishedSubject ) ;
        monitor.InactivityDetected.Returns ( inactivitySubject ) ;

        monitor.When ( m => m.StopWatchdog ( ) )
               .Do ( _ => callOrder.Add ( "MonitorStop" ) ) ;
        _engine.When ( e => e.StopMoveAsync ( ) )
               .Do ( _ => callOrder.Add ( "EngineStop" ) ) ;

        using var sut = CreateSut ( ) ;
        StartMovement ( sut ) ;

        // Act
        inactivitySubject.OnNext ( reason ) ;

        // Assert - monitor and engine should stop early to prevent race condition
        callOrder.Should ( ).Contain ( "MonitorStop" ) ;
        callOrder.Should ( ).Contain ( "EngineStop" ) ;
        callOrder.IndexOf ( "MonitorStop" ).Should ( ).BeLessThan ( callOrder.IndexOf ( "EngineStop" ) ,
                                                                    "monitor should stop before engine" ) ;
    }

    [ TestMethod ]
    public async Task StopMovement_AlwaysCallsStopWatchdogAndEngineBeforeCheckingAlreadyStopped ( )
    {
        // Arrange
        var       monitor              = Substitute.For < IDeskMovementMonitor > ( ) ;
        using var inactivitySubject    = new Subject < string > ( ) ;
        using var targetReachedSubject = new Subject < uint > ( ) ;
        var       initialProvider      = Substitute.For < IInitialHeightProvider > ( ) ;
        var       callOrder            = new List < string > ( ) ;

        _monitorFactory.Create ( _heightAndSpeed ).Returns ( monitor ) ;
        _providerFactory.Create ( _executor ,
                                  _heightAndSpeed ).Returns ( initialProvider ) ;
        initialProvider!.Finished.Returns ( _finishedSubject ) ;
        _heightAndSpeed.HeightAndSpeedChanged.Returns ( _heightAndSpeedChangedSubject ) ;
        _guard.TargetHeightReached.Returns ( targetReachedSubject ) ;
        monitor.InactivityDetected.Returns ( inactivitySubject ) ;

        monitor.When ( m => m.StopWatchdog ( ) )
               .Do ( _ => callOrder.Add ( "StopWatchdog" ) ) ;
        _engine.When ( e => e.StopMoveAsync ( ) )
               .Do ( _ => callOrder.Add ( "StopEngine" ) ) ;

        using var sut = CreateSut ( ) ;
        sut.Initialize ( ) ;
        // IsAllowedToMove is false by default (already stopped state)

        // Act
        await sut.StopMovement ( ) ;

        // Assert
        callOrder.Should ( ).HaveCount ( 2 ) ;
        callOrder [ 0 ].Should ( ).Be ( "StopWatchdog" ,
                                        "watchdog should stop first even when already stopped" ) ;
        callOrder [ 1 ].Should ( ).Be ( "StopEngine" ,
                                        "engine should stop even when already stopped" ) ;
    }

    [ TestMethod ]
    public async Task StopMovement_WhenAlreadyStopped_DoesNotEmitFinishedEvent ( )
    {
        // Arrange
        var       monitor              = Substitute.For < IDeskMovementMonitor > ( ) ;
        using var inactivitySubject    = new Subject < string > ( ) ;
        using var targetReachedSubject = new Subject < uint > ( ) ;
        var       initialProvider      = Substitute.For < IInitialHeightProvider > ( ) ;
        var       finishedEmitted      = 0 ;

        _monitorFactory.Create ( _heightAndSpeed ).Returns ( monitor ) ;
        _providerFactory.Create ( _executor ,
                                  _heightAndSpeed ).Returns ( initialProvider ) ;
        initialProvider!.Finished.Returns ( _finishedSubject ) ;
        _heightAndSpeed.HeightAndSpeedChanged.Returns ( _heightAndSpeedChangedSubject ) ;
        _guard.TargetHeightReached.Returns ( targetReachedSubject ) ;
        monitor.InactivityDetected.Returns ( inactivitySubject ) ;

        _subjectFinished.Subscribe ( _ => finishedEmitted ++ ) ;

        using var sut = CreateSut ( ) ;
        StartMovement ( sut ) ;

        // Act - first stop should emit finished
        await sut.StopMovement ( ) ;
        var firstEmitCount = finishedEmitted ;

        // Second stop should not emit finished
        await sut.StopMovement ( ) ;

        // Assert
        firstEmitCount.Should ( ).Be ( 1 ,
                                       "finished should be emitted on first stop" ) ;
        finishedEmitted.Should ( ).Be ( 1 ,
                                        "finished should not be emitted on duplicate stop" ) ;
    }

    [ TestMethod ]
    public async Task StopMovement_WhenInactivityDetectedDuringMovement_StopsEngineLoop ( )
    {
        // Arrange
        var       monitor              = Substitute.For < IDeskMovementMonitor > ( ) ;
        using var inactivitySubject    = new Subject < string > ( ) ;
        using var targetReachedSubject = new Subject < uint > ( ) ;
        var       initialProvider      = Substitute.For < IInitialHeightProvider > ( ) ;

        _monitorFactory.Create ( _heightAndSpeed ).Returns ( monitor ) ;
        _providerFactory.Create ( _executor ,
                                  _heightAndSpeed ).Returns ( initialProvider ) ;
        initialProvider!.Finished.Returns ( _finishedSubject ) ;
        _heightAndSpeed.HeightAndSpeedChanged.Returns ( _heightAndSpeedChangedSubject ) ;
        _guard.TargetHeightReached.Returns ( targetReachedSubject ) ;
        monitor.InactivityDetected.Returns ( inactivitySubject ) ;

        using var sut = CreateSut ( ) ;
        StartMovement ( sut ) ;

        // Act - simulate inactivity detected
        inactivitySubject.OnNext ( "No height updates received for timeout period" ) ;

        // Assert - verify engine was told to stop
        await _engine.Received ( ).StopMoveAsync ( ) ;
        monitor.Received ( ).StopWatchdog ( ) ;
    }

    [ TestMethod ]
    public async Task StopMovement_EnsuresEngineStopsBeforeReturning ( )
    {
        // Arrange
        var       monitor              = Substitute.For < IDeskMovementMonitor > ( ) ;
        using var inactivitySubject    = new Subject < string > ( ) ;
        using var targetReachedSubject = new Subject < uint > ( ) ;
        var       initialProvider      = Substitute.For < IInitialHeightProvider > ( ) ;
        var       engineStopCalled     = false ;

        _monitorFactory.Create ( _heightAndSpeed ).Returns ( monitor ) ;
        _providerFactory.Create ( _executor ,
                                  _heightAndSpeed ).Returns ( initialProvider ) ;
        initialProvider!.Finished.Returns ( _finishedSubject ) ;
        _heightAndSpeed.HeightAndSpeedChanged.Returns ( _heightAndSpeedChangedSubject ) ;
        _guard.TargetHeightReached.Returns ( targetReachedSubject ) ;
        monitor.InactivityDetected.Returns ( inactivitySubject ) ;

        _engine.When ( e => e.StopMoveAsync ( ) )
               .Do ( _ => engineStopCalled = true ) ;

        using var sut = CreateSut ( ) ;
        sut.IsAllowedToMove.Should ( ).BeFalse ( ) ;

        // Act - call StopMovement when already stopped
        await sut.StopMovement ( ) ;

        // Assert - engine stop must be called to terminate any running loop
        engineStopCalled.Should ( ).BeTrue ( "engine stop must be called to ensure loop terminates" ) ;
    }

    [ TestMethod ]
    public async Task StopMovement_WhenCalledMultipleTimes_StopsEngineEachTime ( )
    {
        // Arrange
        var       monitor              = Substitute.For < IDeskMovementMonitor > ( ) ;
        using var inactivitySubject    = new Subject < string > ( ) ;
        using var targetReachedSubject = new Subject < uint > ( ) ;
        var       initialProvider      = Substitute.For < IInitialHeightProvider > ( ) ;

        _monitorFactory.Create ( _heightAndSpeed ).Returns ( monitor ) ;
        _providerFactory.Create ( _executor ,
                                  _heightAndSpeed ).Returns ( initialProvider ) ;
        initialProvider!.Finished.Returns ( _finishedSubject ) ;
        _heightAndSpeed.HeightAndSpeedChanged.Returns ( _heightAndSpeedChangedSubject ) ;
        _guard.TargetHeightReached.Returns ( targetReachedSubject ) ;
        monitor.InactivityDetected.Returns ( inactivitySubject ) ;

        using var sut = CreateSut ( ) ;
        StartMovement ( sut ) ;

        // Act - call StopMovement three times
        await sut.StopMovement ( ) ;
        await sut.StopMovement ( ) ;
        await sut.StopMovement ( ) ;

        // Assert - engine should be stopped each time to ensure any lingering loop terminates
        await _engine.Received ( 3 ).StopMoveAsync ( ) ;
        monitor.Received ( 3 ).StopWatchdog ( ) ;
    }

    [ TestMethod ]
    public async Task StopMovement_StopsWatchdogBeforeEngine ( )
    {
        // Arrange
        var       monitor              = Substitute.For < IDeskMovementMonitor > ( ) ;
        using var inactivitySubject    = new Subject < string > ( ) ;
        using var targetReachedSubject = new Subject < uint > ( ) ;
        var       initialProvider      = Substitute.For < IInitialHeightProvider > ( ) ;
        var       callOrder            = new List < string > ( ) ;

        _monitorFactory.Create ( _heightAndSpeed ).Returns ( monitor ) ;
        _providerFactory.Create ( _executor ,
                                  _heightAndSpeed ).Returns ( initialProvider ) ;
        initialProvider!.Finished.Returns ( _finishedSubject ) ;
        _heightAndSpeed.HeightAndSpeedChanged.Returns ( _heightAndSpeedChangedSubject ) ;
        _guard.TargetHeightReached.Returns ( targetReachedSubject ) ;
        monitor.InactivityDetected.Returns ( inactivitySubject ) ;

        monitor.When ( m => m.StopWatchdog ( ) )
               .Do ( _ => callOrder.Add ( "Watchdog" ) ) ;
        _engine.When ( e => e.StopMoveAsync ( ) )
               .Do ( _ => callOrder.Add ( "Engine" ) ) ;

        using var sut = CreateSut ( ) ;
        StartMovement ( sut ) ;

        // Act
        await sut.StopMovement ( ) ;

        // Assert - watchdog must stop before engine to prevent race condition
        callOrder.Should ( ).HaveCount ( 2 ) ;
        callOrder [ 0 ].Should ( ).Be ( "Watchdog" ,
                                        "watchdog must stop first to prevent timer firing during shutdown" ) ;
        callOrder [ 1 ].Should ( ).Be ( "Engine" ,
                                        "engine should stop after watchdog" ) ;
    }
}
