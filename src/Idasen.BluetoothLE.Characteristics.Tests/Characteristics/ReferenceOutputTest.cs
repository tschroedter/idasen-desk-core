using System.Reactive.Concurrency ;
using System.Reactive.Disposables ;
using System.Reactive.Linq ;
using System.Reactive.Subjects ;
using FluentAssertions ;
using Idasen.BluetoothLE.Characteristics.Characteristics ;
using Idasen.BluetoothLE.Core.ServicesDiscovery.Wrappers ;
using Microsoft.Reactive.Testing ;
using NSubstitute ;

namespace Idasen.BluetoothLE.Characteristics.Tests.Characteristics ;

[ TestClass ]
public class ReferenceOutputTest
    : CharacteristicBaseTests < ReferenceOutput >
{
    private ISubject < RawValueChangedDetails > _subjectHeightSpeed = null! ;

    [ TestMethod ]
    public void RawHeightSpeed_ForNotRefreshedAndInvoked_EmptyBytes ( )
    {
        using var sut = CreateSut ( ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        sut.Initialize < ReferenceOutput > ( ) ;

        sut.RawHeightSpeed
           .Should ( )
           .BeEquivalentTo ( CharacteristicBase.RawArrayEmpty ) ;
    }

    [ TestMethod ]
    public async Task RawHeightSpeed_ForRefreshedAndInvoked_Bytes ( )
    {
        using var sut = CreateSut ( ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        await sut.Initialize < ReferenceOutput > ( )
                 .Refresh ( ) ;

        sut.RawHeightSpeed
           .Should ( )
           .BeEquivalentTo ( RawValue1 ) ;
    }

    [ TestMethod ]
    public void RawTwo_ForNotRefreshedAndInvoked_EmptyBytes ( )
    {
        using var sut = CreateSut ( ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        sut.Initialize < ReferenceOutput > ( ) ;

        sut.RawTwo
           .Should ( )
           .BeEquivalentTo ( CharacteristicBase.RawArrayEmpty ) ;
    }

    [ TestMethod ]
    public async Task RawTwo_ForRefreshedAndInvoked_Bytes ( )
    {
        using var sut = CreateSut ( ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        await sut.Initialize < ReferenceOutput > ( )
                 .Refresh ( ) ;

        sut.RawTwo
           .Should ( )
           .BeEquivalentTo ( RawValue2 ) ;
    }

    [ TestMethod ]
    public void RawThree_ForNotRefreshedAndInvoked_EmptyBytes ( )
    {
        using var sut = CreateSut ( ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        sut.Initialize < ReferenceOutput > ( ) ;

        sut.RawThree
           .Should ( )
           .BeEquivalentTo ( CharacteristicBase.RawArrayEmpty ) ;
    }

    [ TestMethod ]
    public async Task RawThree_ForRefreshedAndInvoked_Bytes ( )
    {
        using var sut = CreateSut ( ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        await sut.Initialize < ReferenceOutput > ( )
                 .Refresh ( ) ;

        sut.RawThree
           .Should ( )
           .BeEquivalentTo ( RawValue3 ) ;
    }

    [ TestMethod ]
    public void RawFour_ForNotRefreshedAndInvoked_EmptyBytes ( )
    {
        using var sut = CreateSut ( ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        sut.Initialize < ReferenceOutput > ( ) ;

        sut.RawFour
           .Should ( )
           .BeEquivalentTo ( CharacteristicBase.RawArrayEmpty ) ;
    }

    [ TestMethod ]
    public async Task RawFour_ForRefreshedAndInvoked_Bytes ( )
    {
        using var sut = CreateSut ( ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        await sut.Initialize < ReferenceOutput > ( )
                 .Refresh ( ) ;

        sut.RawFour
           .Should ( )
           .BeEquivalentTo ( RawValue4 ) ;
    }

    [ TestMethod ]
    public void RawFive_ForNotRefreshedAndInvoked_EmptyBytes ( )
    {
        using var sut = CreateSut ( ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        sut.Initialize < ReferenceOutput > ( ) ;

        sut.RawFive
           .Should ( )
           .BeEquivalentTo ( CharacteristicBase.RawArrayEmpty ) ;
    }

    [ TestMethod ]
    public async Task RawFive_ForRefreshedAndInvoked_Bytes ( )
    {
        using var sut = CreateSut ( ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        await sut.Initialize < ReferenceOutput > ( )
                 .Refresh ( ) ;

        sut.RawFive
           .Should ( )
           .BeEquivalentTo ( RawValue5 ) ;
    }

    [ TestMethod ]
    public void RawSix_ForNotRefreshedAndInvoked_EmptyBytes ( )
    {
        using var sut = CreateSut ( ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        sut.Initialize < ReferenceOutput > ( ) ;

        sut.RawSix
           .Should ( )
           .BeEquivalentTo ( CharacteristicBase.RawArrayEmpty ) ;
    }

    [ TestMethod ]
    public async Task RawSix_ForRefreshedAndInvoked_Bytes ( )
    {
        using var sut = CreateSut ( ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        await sut.Initialize < ReferenceOutput > ( )
                 .Refresh ( ) ;

        sut.RawSix
           .Should ( )
           .BeEquivalentTo ( RawValue6 ) ;
    }

    [ TestMethod ]
    public void RawSeven_ForNotRefreshedAndInvoked_EmptyBytes ( )
    {
        using var sut = CreateSut ( ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        sut.Initialize < ReferenceOutput > ( ) ;

        sut.RawSeven
           .Should ( )
           .BeEquivalentTo ( CharacteristicBase.RawArrayEmpty ) ;
    }

    [ TestMethod ]
    public async Task RawSeven_ForRefreshedAndInvoked_Bytes ( )
    {
        using var sut = CreateSut ( ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        await sut.Initialize < ReferenceOutput > ( )
                 .Refresh ( ) ;

        sut.RawSeven
           .Should ( )
           .BeEquivalentTo ( RawValue7 ) ;
    }

    [ TestMethod ]
    public void RawEight_ForNotRefreshedAndInvoked_EmptyBytes ( )
    {
        using var sut = CreateSut ( ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        sut.Initialize < ReferenceOutput > ( ) ;

        sut.RawEight
           .Should ( )
           .BeEquivalentTo ( CharacteristicBase.RawArrayEmpty ) ;
    }

    [ TestMethod ]
    public async Task RawEight_ForRefreshedAndInvoked_Bytes ( )
    {
        using var sut = CreateSut ( ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        await sut.Initialize < ReferenceOutput > ( )
                 .Refresh ( ) ;

        sut.RawEight
           .Should ( )
           .BeEquivalentTo ( RawValue8 ) ;
    }

    [ TestMethod ]
    public void RawMask_ForNotRefreshedAndInvoked_EmptyBytes ( )
    {
        using var sut = CreateSut ( ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        sut.Initialize < ReferenceOutput > ( ) ;

        sut.RawMask
           .Should ( )
           .BeEquivalentTo ( CharacteristicBase.RawArrayEmpty ) ;
    }

    [ TestMethod ]
    public async Task RawMask_ForRefreshedAndInvoked_Bytes ( )
    {
        using var sut = CreateSut ( ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        await sut.Initialize < ReferenceOutput > ( )
                 .Refresh ( ) ;

        sut.RawMask
           .Should ( )
           .BeEquivalentTo ( RawValue9 ) ;
    }

    [ TestMethod ]
    public void RawDetectMask_ForNotRefreshedAndInvoked_EmptyBytes ( )
    {
        using var sut = CreateSut ( ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        sut.Initialize < ReferenceOutput > ( ) ;

        sut.RawDetectMask
           .Should ( )
           .BeEquivalentTo ( CharacteristicBase.RawArrayEmpty ) ;
    }

    [ TestMethod ]
    public async Task RawDetectMask_ForRefreshedAndInvoked_Bytes ( )
    {
        using var sut = CreateSut ( ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        await sut.Initialize < ReferenceOutput > ( )
                 .Refresh ( ) ;

        sut.RawDetectMask
           .Should ( )
           .BeEquivalentTo ( RawValue10 ) ;
    }

    [ TestMethod ]
    public async Task Refresh_ForCharacteristicsHeightSpeedNotFound_DoesNotNotify ( )
    {
        using var sut = CreateSut ( ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        sut.Initialize < ReferenceOutput > ( ) ;

        Wrappers.Remove ( ReferenceOutput.HeightSpeed ) ;

        await sut.Refresh ( ) ;

        _subjectHeightSpeed.DidNotReceive ( )
                           .OnNext ( Arg.Any < RawValueChangedDetails > ( ) ) ;
    }

    [ TestMethod ]
    public async Task Refresh_ForHeightSpeedRemoved_DisposesPreviousValueSubscription ( )
    {
        using var valueChanges = new Subject < GattCharacteristicValueChangedDetails > ( ) ;
        using var outputChanges = new Subject < RawValueChangedDetails > ( ) ;
        var scheduler = new TestScheduler ( ) ;
        using var sut = CreateSut ( scheduler ,
                                    outputChanges ) ;
        CharacteristicWrapper1.ValueChanged.Returns ( valueChanges ) ;
        ServiceWrapper.Uuid.Returns ( sut.GattServiceUuid ) ;

        await sut.Initialize < ReferenceOutput > ( ).Refresh ( ) ;
        scheduler.Start ( ) ;

        var notifications = new List < RawValueChangedDetails > ( ) ;
        using var outputSubscription = sut.HeightSpeedChanged.Subscribe ( notifications.Add ) ;
        valueChanges.OnNext ( new GattCharacteristicValueChangedDetails ( Guid.NewGuid ( ) ,
                                                                           [ 1 , 2 , 3 , 4 ] ,
                                                                           DateTimeOffset.Now ) ) ;
        notifications.Should ( ).ContainSingle ( ) ;

        notifications.Clear ( ) ;
        Wrappers.Remove ( ReferenceOutput.HeightSpeed ) ;
        await sut.Refresh ( ) ;
        valueChanges.OnNext ( new GattCharacteristicValueChangedDetails ( Guid.NewGuid ( ) ,
                                                                           [ 5 , 6 , 7 , 8 ] ,
                                                                           DateTimeOffset.Now ) ) ;

        notifications.Should ( ).BeEmpty ( ) ;
    }

    [ TestMethod ]
    public async Task Refresh_WhenOverlapping_DoesNotLeakValueChangeSubscriptions ( )
    {
        using var outputChanges = new Subject < RawValueChangedDetails > ( ) ;
        var scheduler = new TestScheduler ( ) ;
        using var sut = CreateSut ( scheduler ,
                                    outputChanges ) ;
        var readStarted = new TaskCompletionSource ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        var firstReadResult = new TaskCompletionSource < (bool , byte [ ]) > ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        var readCount = 0 ;
        var activeSubscriptions = 0 ;
        var maximumActiveSubscriptions = 0 ;

        RawValueReader.TryReadValueAsync ( CharacteristicWrapper1 )
                      .Returns ( _ =>
                      {
                          readCount++ ;

                          if ( readCount == 1 )
                          {
                              readStarted.TrySetResult ( ) ;
                              return firstReadResult.Task ;
                          }

                          return Task.FromResult ( ( true , RawValue1 ) ) ;
                      } ) ;
        CharacteristicWrapper1.ValueChanged.Returns (
            Observable.Create < GattCharacteristicValueChangedDetails > ( _ =>
            {
                activeSubscriptions++ ;
                maximumActiveSubscriptions = Math.Max ( maximumActiveSubscriptions ,
                                                        activeSubscriptions ) ;

                return Disposable.Create ( ( ) => activeSubscriptions-- ) ;
            } ) ) ;
        ServiceWrapper.Uuid.Returns ( sut.GattServiceUuid ) ;
        sut.Initialize < ReferenceOutput > ( ) ;

        var firstRefresh = sut.Refresh ( ) ;
        await readStarted.Task ;
        var secondRefresh = sut.Refresh ( ) ;

        readCount.Should ( ).Be ( 1 ) ;
        firstReadResult.SetResult ( ( true , RawValue1 ) ) ;
        await Task.WhenAll ( firstRefresh ,
                             secondRefresh ) ;
        scheduler.Start ( ) ;

        maximumActiveSubscriptions.Should ( ).Be ( 1 ) ;
        activeSubscriptions.Should ( ).Be ( 1 ) ;
        sut.Dispose ( ) ;
        scheduler.Start ( ) ;
        activeSubscriptions.Should ( ).Be ( 0 ) ;
    }

    [ TestMethod ]
    public async Task Refresh_AfterDispose_DoesNotResubscribeToValueChanges ( )
    {
        using var valueChanges = new Subject < GattCharacteristicValueChangedDetails > ( ) ;
        using var outputChanges = new Subject < RawValueChangedDetails > ( ) ;
        var scheduler = new TestScheduler ( ) ;
        using var sut = CreateSut ( scheduler ,
                                    outputChanges ) ;
        CharacteristicWrapper1.ValueChanged.Returns ( valueChanges ) ;
        ServiceWrapper.Uuid.Returns ( sut.GattServiceUuid ) ;

        await sut.Initialize < ReferenceOutput > ( ).Refresh ( ) ;
        scheduler.Start ( ) ;

        var notifications = new List < RawValueChangedDetails > ( ) ;
        using var outputSubscription = sut.HeightSpeedChanged.Subscribe ( notifications.Add ) ;
        sut.Dispose ( ) ;

        await sut.Refresh ( ) ;
        scheduler.Start ( ) ;
        valueChanges.OnNext ( new GattCharacteristicValueChangedDetails ( Guid.NewGuid ( ) ,
                                                                           [ 1 , 2 , 3 , 4 ] ,
                                                                           DateTimeOffset.Now ) ) ;

        notifications.Should ( ).BeEmpty ( ) ;
    }

    [ TestMethod ]
    public async Task ValueChanged_WhenPublishedConcurrently_NotifiesObserversSequentially ( )
    {
        using var outputChanges = new Subject < RawValueChangedDetails > ( ) ;
        using var sut = CreateSut ( ImmediateScheduler.Instance ,
                                    outputChanges ) ;
        IObserver < GattCharacteristicValueChangedDetails > ? gattObserver = null ;
        CharacteristicWrapper1.ValueChanged.Returns (
            Observable.Create < GattCharacteristicValueChangedDetails > ( observer =>
            {
                gattObserver = observer ;
                return Disposable.Empty ;
            } ) ) ;
        ServiceWrapper.Uuid.Returns ( sut.GattServiceUuid ) ;
        sut.Initialize < ReferenceOutput > ( ) ;
        await sut.Refresh ( ) ;

        using var firstNotificationStarted = new ManualResetEventSlim ( ) ;
        using var allowFirstNotificationToFinish = new ManualResetEventSlim ( ) ;
        var activeNotifications = 0 ;
        var maximumActiveNotifications = 0 ;
        var notificationCount = 0 ;
        using var outputSubscription = sut.HeightSpeedChanged.Subscribe ( details =>
        {
            var active = Interlocked.Increment ( ref activeNotifications ) ;
            Interlocked.Increment ( ref notificationCount ) ;
            UpdateMaximum ( ref maximumActiveNotifications ,
                            active ) ;

            if ( active == 1 )
            {
                firstNotificationStarted.Set ( ) ;
                allowFirstNotificationToFinish.Wait ( ) ;
            }

            Interlocked.Decrement ( ref activeNotifications ) ;
        } ) ;

        var firstPublish = Task.Run ( ( ) => gattObserver!.OnNext (
            new GattCharacteristicValueChangedDetails ( Guid.NewGuid ( ) ,
                                                        [ 1 , 2 , 3 , 4 ] ,
                                                        DateTimeOffset.Now ) ) ) ;
        firstNotificationStarted.Wait ( TimeSpan.FromSeconds ( 5 ) )
                               .Should ( )
                               .BeTrue ( ) ;
        Thread ? secondPublisherThread = null ;
        var secondPublish = Task.Run ( ( ) =>
        {
            secondPublisherThread = Thread.CurrentThread ;
            gattObserver!.OnNext ( new GattCharacteristicValueChangedDetails ( Guid.NewGuid ( ) ,
                                                                               [ 5 , 6 , 7 , 8 ] ,
                                                                               DateTimeOffset.Now ) ) ;
        } ) ;

        try
        {
            SpinWait.SpinUntil ( ( ) => secondPublisherThread != null &&
                                        ( secondPublisherThread.ThreadState & ThreadState.WaitSleepJoin ) != 0 ,
                                 TimeSpan.FromSeconds ( 5 ) )
                     .Should ( )
                     .BeTrue ( ) ;
            maximumActiveNotifications.Should ( ).Be ( 1 ) ;
        }
        finally
        {
            allowFirstNotificationToFinish.Set ( ) ;
        }

        await Task.WhenAll ( firstPublish ,
                             secondPublish ).WaitAsync ( TimeSpan.FromSeconds ( 5 ) ) ;

        notificationCount.Should ( ).Be ( 2 ) ;
        maximumActiveNotifications.Should ( ).Be ( 1 ) ;
    }

    [ TestMethod ]
    public async Task Refresh_WhenObserverDisposesInstance_CompletesWithoutReentrantLocking ( )
    {
        using var valueChanges = new Subject < GattCharacteristicValueChangedDetails > ( ) ;
        using var outputChanges = new Subject < RawValueChangedDetails > ( ) ;
        using var sut = CreateSut ( ImmediateScheduler.Instance ,
                                    outputChanges ) ;
        CharacteristicWrapper1.ValueChanged.Returns ( valueChanges ) ;
        ServiceWrapper.Uuid.Returns ( sut.GattServiceUuid ) ;
        sut.Initialize < ReferenceOutput > ( ) ;
        var notificationCount = 0 ;

        using var outputSubscription = sut.HeightSpeedChanged.Subscribe ( _ =>
        {
            notificationCount++ ;
            sut.Dispose ( ) ;
        } ) ;

        await sut.Refresh ( ) ;

        valueChanges.OnNext ( new GattCharacteristicValueChangedDetails ( Guid.NewGuid ( ) ,
                                                                           [ 1 , 2 , 3 , 4 ] ,
                                                                           DateTimeOffset.Now ) ) ;
        notificationCount.Should ( ).Be ( 1 ) ;
    }

    [ TestMethod ]
    public async Task Dispose_WaitsForInFlightNotificationAndSuppressesLaterNotifications ( )
    {
        using var valueChanges = new Subject < GattCharacteristicValueChangedDetails > ( ) ;
        using var outputChanges = new Subject < RawValueChangedDetails > ( ) ;
        using var sut = CreateSut ( ImmediateScheduler.Instance ,
                                    outputChanges ) ;
        CharacteristicWrapper1.ValueChanged.Returns ( valueChanges ) ;
        ServiceWrapper.Uuid.Returns ( sut.GattServiceUuid ) ;

        await sut.Initialize < ReferenceOutput > ( ).Refresh ( ) ;

        using var notificationStarted = new ManualResetEventSlim ( ) ;
        using var allowNotificationToFinish = new ManualResetEventSlim ( ) ;
        var notificationCount = 0 ;
        using var outputSubscription = sut.HeightSpeedChanged.Subscribe ( _ =>
        {
            Interlocked.Increment ( ref notificationCount ) ;
            notificationStarted.Set ( ) ;
            allowNotificationToFinish.Wait ( ) ;
        } ) ;

        var valueChangeTask = Task.Run ( ( ) => valueChanges.OnNext (
            new GattCharacteristicValueChangedDetails ( Guid.NewGuid ( ) ,
                                                        [ 1 , 2 , 3 , 4 ] ,
                                                        DateTimeOffset.Now ) ) ) ;
        notificationStarted.Wait ( ) ;

        using var disposeStarted = new ManualResetEventSlim ( ) ;
        var firstDisposeTask = Task.Run ( ( ) =>
        {
            disposeStarted.Set ( ) ;
            sut.Dispose ( ) ;
        } ) ;
        var secondDisposeTask = Task.Run ( sut.Dispose ) ;
        disposeStarted.Wait ( ) ;
        firstDisposeTask.IsCompleted.Should ( ).BeFalse ( ) ;

        allowNotificationToFinish.Set ( ) ;
        await Task.WhenAll ( valueChangeTask ,
                             firstDisposeTask ,
                             secondDisposeTask ).WaitAsync ( TimeSpan.FromSeconds ( 5 ) ) ;

        valueChanges.OnNext ( new GattCharacteristicValueChangedDetails ( Guid.NewGuid ( ) ,
                                                                           [ 5 , 6 , 7 , 8 ] ,
                                                                           DateTimeOffset.Now ) ) ;
        notificationCount.Should ( ).Be ( 1 ) ;
    }

    [ TestMethod ]
    public async Task Refresh_WhenDisposedDuringSubscription_DisposesNewSubscription ( )
    {
        using var outputChanges = new Subject < RawValueChangedDetails > ( ) ;
        using var sut = CreateSut ( ImmediateScheduler.Instance ,
                                    outputChanges ) ;
        var activeSubscriptions = 0 ;

        CharacteristicWrapper1.ValueChanged.Returns (
            Observable.Create < GattCharacteristicValueChangedDetails > ( _ =>
            {
                sut.Dispose ( ) ;
                activeSubscriptions++ ;

                return Disposable.Create ( ( ) => activeSubscriptions-- ) ;
            } ) ) ;
        ServiceWrapper.Uuid.Returns ( sut.GattServiceUuid ) ;
        sut.Initialize < ReferenceOutput > ( ) ;

        await sut.Refresh ( ) ;

        activeSubscriptions.Should ( ).Be ( 0 ) ;
    }

    [ TestMethod ]
    public async Task Refresh_WhenDisposedDuringRead_DoesNotSubscribeToValueChanges ( )
    {
        using var valueChanges = new Subject < GattCharacteristicValueChangedDetails > ( ) ;
        using var outputChanges = new Subject < RawValueChangedDetails > ( ) ;
        var scheduler = new TestScheduler ( ) ;
        using var sut = CreateSut ( scheduler ,
                                    outputChanges ) ;
        var readStarted = new TaskCompletionSource ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        var readResult = new TaskCompletionSource < (bool , byte [ ]) > ( TaskCreationOptions.RunContinuationsAsynchronously ) ;

        RawValueReader.TryReadValueAsync ( CharacteristicWrapper1 )
                      .Returns ( _ =>
                      {
                          readStarted.TrySetResult ( ) ;
                          return readResult.Task ;
                      } ) ;
        CharacteristicWrapper1.ValueChanged.Returns ( valueChanges ) ;
        ServiceWrapper.Uuid.Returns ( sut.GattServiceUuid ) ;
        sut.Initialize < ReferenceOutput > ( ) ;

        var notifications = new List < RawValueChangedDetails > ( ) ;
        using var outputSubscription = sut.HeightSpeedChanged.Subscribe ( notifications.Add ) ;
        var refreshTask = sut.Refresh ( ) ;
        await readStarted.Task ;
        sut.Dispose ( ) ;
        readResult.SetResult ( ( true , RawValue1 ) ) ;
        await refreshTask ;

        scheduler.Start ( ) ;
        valueChanges.OnNext ( new GattCharacteristicValueChangedDetails ( Guid.NewGuid ( ) ,
                                                                           [ 1 , 2 , 3 , 4 ] ,
                                                                           DateTimeOffset.Now ) ) ;

        notifications.Should ( ).BeEmpty ( ) ;
    }

    [ TestMethod ]
    public async Task ValueChanged_ForInvalidValueLength_DoesNotNotify ( )
    {
        using var valueChanges = new Subject < GattCharacteristicValueChangedDetails > ( ) ;
        using var outputChanges = new Subject < RawValueChangedDetails > ( ) ;
        var scheduler = new TestScheduler ( ) ;
        using var sut = CreateSut ( scheduler ,
                                    outputChanges ) ;
        CharacteristicWrapper1.ValueChanged.Returns ( valueChanges ) ;
        ServiceWrapper.Uuid.Returns ( sut.GattServiceUuid ) ;

        await sut.Initialize < ReferenceOutput > ( ).Refresh ( ) ;
        scheduler.Start ( ) ;

        var notifications = new List < RawValueChangedDetails > ( ) ;
        using var outputSubscription = sut.HeightSpeedChanged.Subscribe ( notifications.Add ) ;
        var invalidValues = new [ ]
        {
            new byte [ ] { 1 , 2 , 3 } ,
            new byte [ ] { 1 , 2 , 3 , 4 , 5 }
        } ;

        foreach ( var invalidValue in invalidValues )
            valueChanges.OnNext ( new GattCharacteristicValueChangedDetails ( Guid.NewGuid ( ) ,
                                                                               invalidValue ,
                                                                               DateTimeOffset.Now ) ) ;

        notifications.Should ( ).BeEmpty ( ) ;
    }

    [ TestMethod ]
    public async Task ValueChanged_ForSingleUseValue_EnumeratesOnceAndNotifies ( )
    {
        using var valueChanges = new Subject < GattCharacteristicValueChangedDetails > ( ) ;
        using var outputChanges = new Subject < RawValueChangedDetails > ( ) ;
        var scheduler = new TestScheduler ( ) ;
        using var sut = CreateSut ( scheduler ,
                                    outputChanges ) ;
        CharacteristicWrapper1.ValueChanged.Returns ( valueChanges ) ;
        ServiceWrapper.Uuid.Returns ( sut.GattServiceUuid ) ;

        await sut.Initialize < ReferenceOutput > ( ).Refresh ( ) ;
        scheduler.Start ( ) ;

        var notifications = new List < RawValueChangedDetails > ( ) ;
        using var outputSubscription = sut.HeightSpeedChanged.Subscribe ( notifications.Add ) ;
        var enumerationCount = 0 ;

        IEnumerable < byte > GetSingleUseValue ( )
        {
            if ( ++enumerationCount > 1 )
                throw new InvalidOperationException ( "The value can only be enumerated once." ) ;

            yield return 1 ;
            yield return 2 ;
            yield return 3 ;
            yield return 4 ;
        }

        valueChanges.OnNext ( new GattCharacteristicValueChangedDetails ( Guid.NewGuid ( ) ,
                                                                           GetSingleUseValue ( ) ,
                                                                           DateTimeOffset.Now ) ) ;

        enumerationCount.Should ( ).Be ( 1 ) ;
        notifications.Should ( ).ContainSingle ( )
                     .Which.Value.Should ( ).BeEquivalentTo ( new byte [ ] { 1 , 2 , 3 , 4 } ) ;
    }

    [ TestMethod ]
    public async Task Refresh_ForCharacteristicsHeightSpeedFound_Notifies ( )
    {
        using var sut = CreateSut ( ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        await sut.Initialize < ReferenceOutput > ( )
                 .Refresh ( ) ;

        _subjectHeightSpeed.Received ( )
                           .OnNext ( Arg.Is < RawValueChangedDetails > ( x => x.Description ==
                                                                              ReferenceOutput.HeightSpeed ) ) ;
    }

    [ TestMethod ]
    public async Task Refresh_ForInvoked_NotifiesHeightAndSpeed ( )
    {
        var       scheduler = new TestScheduler ( ) ;
        using var subject   = new Subject < RawValueChangedDetails > ( ) ;

        using var sut = CreateSut ( scheduler ,
                                    subject ) ;

        RawValueChangedDetails heightAndSpeed = null! ;

        subject
           .ObserveOn ( scheduler )
           .Subscribe ( x => { heightAndSpeed = x ; } ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        sut.Initialize < ReferenceOutput > ( ) ;

        await sut.Refresh ( ) ;

        scheduler.Start ( ) ;

        heightAndSpeed.Value
                      .Should ( )
                      .BeEquivalentTo ( RawValue1 ) ;
    }

    private static void UpdateMaximum ( ref int maximum ,
                                         int     value )
    {
        var currentMaximum = Volatile.Read ( ref maximum ) ;

        while ( value > currentMaximum )
        {
            var observedMaximum = Interlocked.CompareExchange ( ref maximum ,
                                                                 value ,
                                                                 currentMaximum ) ;

            if ( observedMaximum == currentMaximum )
                return ;

            currentMaximum = observedMaximum ;
        }
    }

    private ReferenceOutput CreateSut ( IScheduler                          scheduler ,
                                         ISubject < RawValueChangedDetails > subject )
    {
        return new ReferenceOutput ( Logger ,
                                     scheduler ,
                                     Device ,
                                     ProviderFactory ,
                                     RawValueHandler ,
                                     ToStringConverter ,
                                     DescriptionToUuid ,
                                     subject ) ;
    }

    protected override ReferenceOutput CreateSut ( )
    {
        return new ReferenceOutput ( Logger ,
                                     Scheduler ,
                                     Device ,
                                     ProviderFactory ,
                                     RawValueHandler ,
                                     ToStringConverter ,
                                     DescriptionToUuid ,
                                     _subjectHeightSpeed ) ;
    }

    protected override void AfterInitialize ( )
    {
        base.AfterInitialize ( ) ;

        _subjectHeightSpeed = Substitute.For < ISubject < RawValueChangedDetails > > ( ) ;
    }

    protected override void PopulateWrappers ( )
    {
        Wrappers.Add ( ReferenceOutput.HeightSpeed ,
                       CharacteristicWrapper1 ) ;

        Wrappers.Add ( ReferenceOutput.Two ,
                       CharacteristicWrapper2 ) ;

        Wrappers.Add ( ReferenceOutput.Three ,
                       CharacteristicWrapper3 ) ;

        Wrappers.Add ( ReferenceOutput.Four ,
                       CharacteristicWrapper4 ) ;

        Wrappers.Add ( ReferenceOutput.Five ,
                       CharacteristicWrapper5 ) ;

        Wrappers.Add ( ReferenceOutput.Six ,
                       CharacteristicWrapper6 ) ;

        Wrappers.Add ( ReferenceOutput.Seven ,
                       CharacteristicWrapper7 ) ;

        Wrappers.Add ( ReferenceOutput.Eight ,
                       CharacteristicWrapper8 ) ;

        Wrappers.Add ( ReferenceOutput.Mask ,
                       CharacteristicWrapper9 ) ;

        Wrappers.Add ( ReferenceOutput.DetectMask ,
                       CharacteristicWrapper10 ) ;
    }
}
