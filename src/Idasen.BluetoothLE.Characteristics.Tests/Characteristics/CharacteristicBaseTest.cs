using System.Runtime.Versioning ;
using Windows.Storage.Streams ;
using FluentAssertions ;
using Idasen.BluetoothLE.Characteristics.Characteristics ;
using Idasen.BluetoothLE.Characteristics.Characteristics.Customs ;
using Idasen.BluetoothLE.Characteristics.Interfaces.Characteristics.Customs ;
using Idasen.BluetoothLE.Core.Interfaces.ServicesDiscovery.Wrappers ;
using Idasen.TestLogger ;
using JetBrains.Annotations ;
using NSubstitute ;
using Serilog ;

namespace Idasen.BluetoothLE.Characteristics.Tests.Characteristics ;

[ SupportedOSPlatform ( "windows10.0.19041.0" ) ]
[ TestClass ]
public class CharacteristicBaseTest
    : CharacteristicBaseTests < TestCharacteristicBase >
{
    private static readonly Guid GattCharacteristicUuid = Guid.Parse ( "22222222-2222-2222-2222-222222222222" ) ;
    private static readonly Guid GattServiceUuid        = Guid.Parse ( "11111111-1111-1111-1111-111111111111" ) ;

    [ UsedImplicitly ]
    protected static Guid GetGattCharacteristicUuid ( )
    {
        return GattCharacteristicUuid ;
    }

    [ UsedImplicitly ]
    protected static Guid GetGattServiceUuid ( )
    {
        return GattServiceUuid ;
    }

    [ TestMethod ]
    public void GattServiceUuid_ForInvoked_Uuid ( )
    {
        using var sut = CreateSut ( ) ;

        sut.GattServiceUuid
           .Should ( )
           .Be ( GattServiceUuid ) ;
    }

    [ TestMethod ]
    public void Initialize_AfterDispose_ThrowsObjectDisposedException ( )
    {
        using var sut = CreateSut ( ) ;
        sut.Dispose ( ) ;

        Action action = ( ) => sut.Initialize < TestCharacteristicBase > ( ) ;

        action.Should ( )
              .Throw < ObjectDisposedException > ( ) ;
    }

    [ TestMethod ]
    public async Task Refresh_AfterDispose_ThrowsObjectDisposedException ( )
    {
        using var sut = CreateSut ( ) ;
        ServiceWrapper.Uuid.Returns ( sut.GattServiceUuid ) ;
        sut.Initialize < TestCharacteristicBase > ( ) ;
        sut.Dispose ( ) ;

        var action = async ( ) => await sut.Refresh ( ) ;

        await action.Should ( )
                    .ThrowAsync < ObjectDisposedException > ( ) ;
    }

    [ TestMethod ]
    public async Task TryWriteRawValue_AfterDispose_ThrowsObjectDisposedException ( )
    {
        using var sut = CreateSut ( ) ;
        ServiceWrapper.Uuid.Returns ( sut.GattServiceUuid ) ;
        sut.Initialize < TestCharacteristicBase > ( ) ;
        sut.Dispose ( ) ;

        var action = async ( ) => await sut.TryWriteRawValue ( RawValue1 ) ;

        await action.Should ( )
                    .ThrowAsync < ObjectDisposedException > ( ) ;
    }

    [ TestMethod ]
    public void Dispose_WhenCalledConcurrently_IsSafe ( )
    {
        using var sut = CreateSut ( ) ;

        Parallel.For ( 0 ,
                       64 ,
                       _ => sut.Dispose ( ) ) ;

        Action action = ( ) => sut.Initialize < TestCharacteristicBase > ( ) ;

        action.Should ( )
              .Throw < ObjectDisposedException > ( ) ;
    }

    [ TestMethod ]
    public async Task Refresh_StartedBeforeDispose_CompletesAndRejectsLaterRefresh ( )
    {
        using var sut = CreateSut ( ) ;
        ServiceWrapper.Uuid.Returns ( sut.GattServiceUuid ) ;
        sut.Initialize < TestCharacteristicBase > ( ) ;

        var readStarted = new TaskCompletionSource ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        var readResult = new TaskCompletionSource < (bool , byte [ ]) > ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        RawValueReader.TryReadValueAsync ( CharacteristicWrapper1 )
                      .Returns ( _ =>
                      {
                          readStarted.TrySetResult ( ) ;
                          return readResult.Task ;
                      } ) ;

        var refresh = sut.Refresh ( ) ;
        await readStarted.Task ;
        sut.Dispose ( ) ;
        readResult.SetResult ( ( true , RawValue2 ) ) ;

        await refresh ;
        var laterRefresh = async ( ) => await sut.Refresh ( ) ;

        await laterRefresh.Should ( )
                          .ThrowAsync < ObjectDisposedException > ( ) ;
    }

    [ TestMethod ]
    public void Initialize_WhenCalledConcurrently_ResolvesProviderForEachCall ( )
    {
        using var sut = CreateSut ( ) ;
        ServiceWrapper.Uuid.Returns ( sut.GattServiceUuid ) ;
        var initialized = new TestCharacteristicBase [ 32 ] ;

        Parallel.For ( 0 ,
                       initialized.Length ,
                       index => initialized [ index ] = sut.Initialize < TestCharacteristicBase > ( ) ) ;

        initialized.Should ( ).OnlyContain ( instance => ReferenceEquals ( instance , sut ) ) ;
        ProviderFactory.Received ( initialized.Length ).Create ( ResultWrapper ) ;
    }

    [ TestMethod ]
    public async Task Initialize_AfterReconnect_ResolvesCurrentProviderAndClearsCache ( )
    {
        using var sut = CreateSut ( ) ;
        ServiceWrapper.Uuid.Returns ( sut.GattServiceUuid ) ;
        sut.Initialize < TestCharacteristicBase > ( ) ;
        await sut.Refresh ( ) ;
        sut.RawValue.Should ( ).BeEquivalentTo ( RawValue1 ) ;
        var firstProvider = sut.Characteristics ;

        var reconnectedService = Substitute.For < IGattDeviceServiceWrapper > ( ) ;
        var reconnectedResult  = Substitute.For < IGattCharacteristicsResultWrapper > ( ) ;
        var reconnectedProvider = Substitute.For < IGattCharacteristicProvider > ( ) ;
        reconnectedService.Uuid.Returns ( sut.GattServiceUuid ) ;
        ProviderFactory.Create ( reconnectedResult ).Returns ( reconnectedProvider ) ;
        WrappersReadOnly.Remove ( ServiceWrapper ) ;
        WrappersReadOnly.Add ( reconnectedService ,
                               reconnectedResult ) ;

        sut.Initialize < TestCharacteristicBase > ( ) ;

        sut.Characteristics.Should ( ).BeSameAs ( reconnectedProvider ) ;
        sut.Characteristics.Should ( ).NotBeSameAs ( firstProvider ) ;
        sut.RawValue.Should ( ).BeEmpty ( ) ;
        ProviderFactory.Received ( 1 ).Create ( reconnectedResult ) ;
    }

    [ TestMethod ]
    public async Task Initialize_AfterReconnect_ClearsStaleCacheAndIgnoresOldRefresh ( )
    {
        using var sut = CreateSut ( ) ;
        ServiceWrapper.Uuid.Returns ( sut.GattServiceUuid ) ;
        sut.Initialize < TestCharacteristicBase > ( ) ;

        await sut.Refresh ( ) ;
        sut.RawValue.Should ( ).BeEquivalentTo ( RawValue1 ) ;

        var readStarted = new TaskCompletionSource ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        var readResult = new TaskCompletionSource < (bool , byte [ ]) > ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        var readCount = 0 ;
        RawValueReader.TryReadValueAsync ( CharacteristicWrapper1 )
                      .Returns ( _ =>
                      {
                          readCount++ ;

                          if ( readCount == 1 )
                          {
                              readStarted.TrySetResult ( ) ;
                              return readResult.Task ;
                          }

                          return Task.FromResult ( ( true , RawValue2 ) ) ;
                      } ) ;

        var inFlightOldRefresh = sut.Refresh ( ) ;
        await readStarted.Task ;
        var queuedOldRefresh = sut.Refresh ( ) ;

        var reconnectedService = Substitute.For < IGattDeviceServiceWrapper > ( ) ;
        var reconnectedResult  = Substitute.For < IGattCharacteristicsResultWrapper > ( ) ;
        var reconnectedProvider = Substitute.For < IGattCharacteristicProvider > ( ) ;
        reconnectedProvider.Characteristics.Returns ( new Dictionary < string , IGattCharacteristicWrapper > ( ) ) ;
        reconnectedService.Uuid.Returns ( sut.GattServiceUuid ) ;
        ProviderFactory.Create ( reconnectedResult ).Returns ( reconnectedProvider ) ;
        WrappersReadOnly.Remove ( ServiceWrapper ) ;
        WrappersReadOnly.Add ( reconnectedService ,
                               reconnectedResult ) ;

        sut.Initialize < TestCharacteristicBase > ( ) ;

        sut.RawValue.Should ( ).BeEmpty ( ) ;
        sut.Characteristics.Should ( ).BeSameAs ( reconnectedProvider ) ;
        readResult.SetResult ( ( true , RawValue1 ) ) ;
        await Task.WhenAll ( inFlightOldRefresh ,
                             queuedOldRefresh ) ;
        CharacteristicProvider.Received ( 2 ).Refresh ( Arg.Any < IReadOnlyDictionary < string , Guid > > ( ) ) ;
        sut.RawValue.Should ( ).BeEmpty ( ) ;
    }

    [ TestMethod ]
    public async Task Initialize_WhileWriteIsPending_UsesConsistentProviderSnapshots ( )
    {
        using var sut = CreateSut ( ) ;
        ServiceWrapper.Uuid.Returns ( sut.GattServiceUuid ) ;
        sut.Initialize < TestCharacteristicBase > ( ) ;

        var reconnectedService = Substitute.For < IGattDeviceServiceWrapper > ( ) ;
        var reconnectedResult  = Substitute.For < IGattCharacteristicsResultWrapper > ( ) ;
        var reconnectedProvider = Substitute.For < IGattCharacteristicProvider > ( ) ;
        reconnectedProvider.Characteristics.Returns ( new Dictionary < string , IGattCharacteristicWrapper >
        {
            [ TestCharacteristicBase.RawValueKey ] = CharacteristicWrapper2
        } ) ;
        reconnectedService.Uuid.Returns ( sut.GattServiceUuid ) ;
        ProviderFactory.Create ( reconnectedResult ).Returns ( reconnectedProvider ) ;
        WrappersReadOnly.Clear ( ) ;
        WrappersReadOnly.Add ( reconnectedService ,
                               reconnectedResult ) ;

        var resolutionStarted = new TaskCompletionSource ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        var allowResolution = new TaskCompletionSource ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        Device.GattServices.Returns ( _ =>
        {
            resolutionStarted.TrySetResult ( ) ;
            allowResolution.Task.WaitAsync ( TimeSpan.FromSeconds ( 5 ) ).GetAwaiter ( ).GetResult ( ) ;
            IReadOnlyDictionary < IGattDeviceServiceWrapper , IGattCharacteristicsResultWrapper > services = WrappersReadOnly ;
            return services ;
        } ) ;

        RawValueWriter.TryWriteValueAsync ( Arg.Any < IGattCharacteristicWrapper > ( ) ,
                                            Arg.Any < IBuffer > ( ) )
                      .Returns ( Task.FromResult ( true ) ) ;

        var previousProvider = sut.Characteristics ;
        var initialize = Task.Run ( ( ) => sut.Initialize < TestCharacteristicBase > ( ) ) ;
        await resolutionStarted.Task.WaitAsync ( TimeSpan.FromSeconds ( 5 ) ) ;
        sut.Characteristics.Should ( ).BeSameAs ( previousProvider ) ;

        ( await sut.TryWriteRawValue ( RawValue2 ) ).Should ( ).BeTrue ( ) ;
        await RawValueWriter.Received ( 1 )
                           .TryWriteValueAsync ( CharacteristicWrapper1 ,
                                                 Arg.Any < IBuffer > ( ) ) ;

        allowResolution.SetResult ( ) ;
        await initialize ;
        sut.Characteristics.Should ( ).BeSameAs ( reconnectedProvider ) ;

        ( await sut.TryWriteRawValue ( RawValue2 ) ).Should ( ).BeTrue ( ) ;
        await RawValueWriter.Received ( 1 )
                           .TryWriteValueAsync ( CharacteristicWrapper2 ,
                                                 Arg.Any < IBuffer > ( ) ) ;
    }

    [ TestMethod ]
    public async Task Initialize_WhenReconnectFails_ClearsPreviousProviderAndCache ( )
    {
        using var sut = CreateSut ( ) ;
        ServiceWrapper.Uuid.Returns ( sut.GattServiceUuid ) ;
        sut.Initialize < TestCharacteristicBase > ( ) ;
        await sut.Refresh ( ) ;
        sut.RawValue.Should ( ).BeEquivalentTo ( RawValue1 ) ;

        WrappersReadOnly.Clear ( ) ;

        var initialize = ( ) => sut.Initialize < TestCharacteristicBase > ( ) ;

        initialize.Should ( )
                  .Throw < InvalidOperationException > ( ) ;

        sut.Characteristics.Should ( ).BeNull ( ) ;
        sut.RawValue.Should ( ).BeEmpty ( ) ;

        await sut.Refresh ( ) ;
        CharacteristicProvider.Received ( 1 ).Refresh ( Arg.Any < IReadOnlyDictionary < string , Guid > > ( ) ) ;
    }

    [ TestMethod ]
    public void Initialize_ForUnknownGattServiceUuid_Throws ( )
    {
        using var sut = CreateSut ( ) ;

        IReadOnlyDictionary < IGattDeviceServiceWrapper , IGattCharacteristicsResultWrapper > gattServices =
            new Dictionary < IGattDeviceServiceWrapper , IGattCharacteristicsResultWrapper > ( ) ;

        Device.GattServices
              .Returns ( gattServices ) ;

        // ReSharper disable once AccessToDisposedClosure
        Action action = ( ) => sut.Initialize < TestCharacteristicBase > ( ) ;

        action.Should ( )
              .Throw < InvalidOperationException > ( ) ;
    }

    [ TestMethod ]
    public void Initialize_ForKnownGattServiceUuid_AddsKeyToDescriptionToUuid ( )
    {
        using var sut = CreateSut ( ) ;
        var unrelatedService = Substitute.For < IGattDeviceServiceWrapper > ( ) ;
        var unrelatedResult  = Substitute.For < IGattCharacteristicsResultWrapper > ( ) ;
        unrelatedService.Uuid.Returns ( Guid.NewGuid ( ) ) ;
        WrappersReadOnly.Add ( unrelatedService ,
                               unrelatedResult ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        sut.Initialize < TestCharacteristicBase > ( )
           .DescriptionToUuid [ TestCharacteristicBase.RawValueKey ]
           .Should ( )
           .Be ( GattCharacteristicUuid ) ;

        ProviderFactory.Received ( 1 )
                        .Create ( ResultWrapper ) ;
        ProviderFactory.DidNotReceive ( )
                        .Create ( unrelatedResult ) ;
    }

    [ TestMethod ]
    public void RawDpg_ForNotRefreshedAndInvoked_EmptyBytes ( )
    {
        using var sut = CreateSut ( ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        sut.Initialize < TestCharacteristicBase > ( ) ;

        sut.RawValue
           .Should ( )
           .BeEquivalentTo ( CharacteristicBase.RawArrayEmpty ) ;
    }

    [ TestMethod ]
    public async Task RawDpg_ForRefreshedAndInvoked_Bytes ( )
    {
        using var sut = CreateSut ( ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        await sut.Initialize < TestCharacteristicBase > ( )
                 .Refresh ( ) ;

        sut.RawValue
           .Should ( )
           .BeEquivalentTo ( RawValue1 ) ;
    }

    [ TestMethod ]
    public async Task Refresh_ForSuccessfulRead_UpdatesRawValuesAsync ( )
    {
        using var sut = CreateSut ( ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        RawValueReader.TryReadValueAsync ( CharacteristicWrapper1 )
                      .Returns ( ( true , RawValue1 ) ) ;

        await sut.Initialize < TestCharacteristicBase > ( )
                 .Refresh ( ) ;

        sut.RawValue
           .Should ( )
           .BeEquivalentTo ( RawValue1 ) ;
        CharacteristicProvider.Received ( 1 )
                             .Refresh ( Arg.Is < IReadOnlyDictionary < string , Guid > > (
                                 mapping => mapping.ContainsKey ( TestCharacteristicBase.RawValueKey ) &&
                                            mapping [ TestCharacteristicBase.RawValueKey ] == GattCharacteristicUuid ) ) ;
    }

    [ TestMethod ]
    public async Task Refresh_WhenOverlapping_SerializesReadsAndKeepsLastCacheValue ( )
    {
        var refresher = new RawValueCacheRefresher ( Logger ,
                                                     RawValueReader ) ;
        var firstReadStarted = new TaskCompletionSource ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        var secondReadStarted = new TaskCompletionSource ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        var firstReadResult = new TaskCompletionSource < (bool , byte [ ]) > ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        var readCount = 0 ;
        RawValueReader.TryReadValueAsync ( CharacteristicWrapper1 )
                      .Returns ( _ =>
                      {
                          readCount++ ;

                          if ( readCount == 1 )
                          {
                              firstReadStarted.TrySetResult ( ) ;
                              return firstReadResult.Task ;
                          }

                          secondReadStarted.TrySetResult ( ) ;
                          return Task.FromResult ( ( true , RawValue2 ) ) ;
                      } ) ;

        var firstRefresh = refresher.RefreshAsync ( CharacteristicProvider ,
                                                    DescriptionToUuid.GetReadOnlyDictionary ( ) ) ;
        await firstReadStarted.Task ;
        var secondRefresh = refresher.RefreshAsync ( CharacteristicProvider ,
                                                     DescriptionToUuid.GetReadOnlyDictionary ( ) ) ;

        readCount.Should ( ).Be ( 1 ) ;
        firstReadResult.SetResult ( ( true , RawValue1 ) ) ;
        await secondReadStarted.Task ;
        await Task.WhenAll ( firstRefresh ,
                             secondRefresh ) ;

        refresher.RawValues [ TestCharacteristicBase.RawValueKey ]
                 .Should ( )
                 .BeEquivalentTo ( RawValue2 ) ;
    }

    [ TestMethod ]
    public async Task RawValues_ReadDuringRefresh_ReturnsStableSnapshot ( )
    {
        using var sut = CreateSut ( ) ;
        ServiceWrapper.Uuid.Returns ( sut.GattServiceUuid ) ;
        await sut.Initialize < TestCharacteristicBase > ( ).Refresh ( ) ;

        var readStarted = new TaskCompletionSource ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        var readResult = new TaskCompletionSource < (bool , byte [ ]) > ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        RawValueReader.TryReadValueAsync ( CharacteristicWrapper1 )
                      .Returns ( _ =>
                      {
                          readStarted.TrySetResult ( ) ;
                          return readResult.Task ;
                      } ) ;

        var refreshTask = sut.Refresh ( ) ;
        await readStarted.Task ;

        sut.RawValue.Should ( ).BeEmpty ( ) ;

        readResult.SetResult ( ( true , RawValue2 ) ) ;
        await refreshTask ;

        sut.RawValue.Should ( ).BeEquivalentTo ( RawValue2 ) ;
    }

    [ TestMethod ]
    public async Task Refresh_ForFailedRead_UpdatesRawValuesAsync ( )
    {
        using var sut = CreateSut ( ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        RawValueReader.TryReadValueAsync ( CharacteristicWrapper1 )
                      .Returns ( ( false , RawValue1 ) ) ;

        await sut.Initialize < TestCharacteristicBase > ( )
                 .Refresh ( ) ;

        sut.RawValue
           .Should ( )
           .BeEquivalentTo ( CharacteristicBase.RawArrayEmpty ) ;
    }

    [ TestMethod ]
    public async Task Refresh_ForReadException_ClearsStaleValueAndPropagatesException ( )
    {
        using var sut = CreateSut ( ) ;
        var exception = new InvalidOperationException ( "Read failed" ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        RawValueReader.TryReadValueAsync ( CharacteristicWrapper1 )
                      .Returns ( Task.FromResult ( ( true , RawValue1 ) ) ,
                                Task.FromException < (bool , byte [ ]) > ( exception ) ) ;

        await sut.Initialize < TestCharacteristicBase > ( )
                 .Refresh ( ) ;
        sut.RawValue.Should ( ).BeEquivalentTo ( RawValue1 ) ;

        var thrownException = await Assert.ThrowsExactlyAsync < InvalidOperationException > (
            async ( ) => await sut.Refresh ( ) ) ;

        thrownException.Should ( ).BeSameAs ( exception ) ;
        sut.RawValue.Should ( ).BeEmpty ( ) ;
    }

    [ TestMethod ]
    public async Task Refresh_ForCharacteristicNoLongerAvailable_RemovesStaleRawValue ( )
    {
        using var sut = CreateSut ( ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        await sut.Initialize < TestCharacteristicBase > ( )
                 .Refresh ( ) ;
        sut.RawValue
           .Should ( )
           .BeEquivalentTo ( RawValue1 ) ;

        Wrappers.Clear ( ) ;
        await sut.Refresh ( ) ;

        sut.RawValue
           .Should ( )
           .BeEmpty ( ) ;
    }

    [ TestMethod ]
    public async Task TryWriteRawValue_ForKnownCharacteristics_WritesRawValuesAsync ( )
    {
        using var sut = CreateSut ( ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        await sut.Initialize < TestCharacteristicBase > ( )
                 .Refresh ( ) ;

        await sut.TryWriteRawValue ( RawValue1 ) ;

        await RawValueWriter.Received ( )
                            .TryWriteValueAsync ( CharacteristicWrapper1 ,
                                                  Arg.Is < IBuffer > ( x => x.Length == RawValue1.Length ) ) ;
    }

    [ TestMethod ]
    public async Task TryWriteRawValue_ForKnownCharacteristics_ReturnsTrue ( )
    {
        using var sut = CreateSut ( ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        RawValueWriter.TryWriteValueAsync ( Arg.Any < IGattCharacteristicWrapper > ( ) ,
                                            Arg.Any < IBuffer > ( ) )
                      .Returns ( Task.FromResult ( true ) ) ;

        await sut.Initialize < TestCharacteristicBase > ( )
                 .Refresh ( ) ;

        sut.TryWriteRawValue ( RawValue1 )
           .Result
           .Should ( )
           .Be ( true ) ;
    }

    [ TestMethod ]
    public async Task TryWriteRawValue_ForKnownCharacteristicsAndFailedToWrite_ReturnsFalse ( )
    {
        using var sut = CreateSut ( ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        RawValueWriter.TryWriteValueAsync ( Arg.Any < IGattCharacteristicWrapper > ( ) ,
                                            Arg.Any < IBuffer > ( ) )
                      .Returns ( Task.FromResult ( false ) ) ;

        await sut.Initialize < TestCharacteristicBase > ( )
                 .Refresh ( ) ;

        sut.TryWriteRawValue ( RawValue1 )
           .Result
           .Should ( )
           .Be ( false ) ;
    }

    [ TestMethod ]
    public async Task TryWriteRawValue_ForUnknownCharacteristics_ReturnsFalse ( )
    {
        Wrappers.Clear ( ) ;

        using var sut = CreateSut ( ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        await sut.Initialize < TestCharacteristicBase > ( )
                 .Refresh ( ) ;

        sut.TryWriteRawValue ( RawValue1 )
           .Result
           .Should ( )
           .Be ( false ) ;
    }

    [ TestMethod ]
    public async Task TryWriteRawValue_ForUnknownCharacteristics_LogsError ( )
    {
        Wrappers.Clear ( ) ;

        using var logger = new InMemoryLogger ( ) ;
        using var sut    = CreateSutWithLogger ( logger ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        await sut.Initialize < TestCharacteristicBase > ( )
                 .Refresh ( ) ;

        await sut.TryWriteRawValue ( RawValue1 ) ;

        logger.Contains ( "Found GattDeviceService with UUID" )
              .Should ( )
              .BeTrue ( ) ;
    }

    [ TestMethod ]
    [ Ignore ( "Existing Characteristic will always return a value" ) ]
    public async Task TryWriteRawValue_ForKnownCharacteristicsIsNull_ReturnsFalse ( )
    {
        Wrappers.Clear ( ) ;

        Wrappers.Add ( TestCharacteristicBase.RawValueKey ,
                       null! ) ;

        using var sut = CreateSut ( ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        await sut.Initialize < TestCharacteristicBase > ( )
                 .Refresh ( ) ;

        sut.TryWriteRawValue ( RawValue1 )
           .Result
           .Should ( )
           .Be ( false ) ;
    }

    [ TestMethod ]
    [ Ignore ( "Existing Characteristic will always return a value" ) ]
    public async Task TryWriteRawValue_ForKnownCharacteristicsIsNull_LogsError ( )
    {
        Wrappers.Clear ( ) ;

        Wrappers.Add ( TestCharacteristicBase.RawValueKey ,
                       null! ) ;

        using var sut = CreateSut ( ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        await sut.Initialize < TestCharacteristicBase > ( )
                 .Refresh ( ) ;

        await sut.TryWriteRawValue ( RawValue1 ) ;

        Logger.ReceivedWithAnyArgs ( )
              .Error ( "Ignored test error {Key}" ,
                       Arg.Any < string > ( ) ) ;
    }

    [ TestMethod ]
    public async Task ToString_ForInvoke_Instance ( )
    {
        using var sut = CreateSut ( ) ;

        ServiceWrapper.Uuid
                      .Returns ( sut.GattServiceUuid ) ;

        RawValueReader.TryReadValueAsync ( CharacteristicWrapper1 )
                      .Returns ( ( true , RawValue1 ) ) ;

        await sut.Initialize < TestCharacteristicBase > ( )
                 .Refresh ( ) ;

        sut.ToString ( )
           .Should ( )
           .Be ( ToStringResult ) ;
    }

    protected TestCharacteristicBase CreateSutWithLogger ( ILogger ? logger = null )
    {
        logger ??= Logger ;

        return new TestCharacteristicBase ( logger ,
                                            Scheduler ,
                                            Device ,
                                            ProviderFactory ,
                                            RawValueHandler ,
                                            ToStringConverter ,
                                            DescriptionToUuid ) ;
    }

    protected override TestCharacteristicBase CreateSut ( )
    {
        return new TestCharacteristicBase ( Logger ,
                                            Scheduler ,
                                            Device ,
                                            ProviderFactory ,
                                            RawValueHandler ,
                                            ToStringConverter ,
                                            DescriptionToUuid ) ;
    }

    protected override void PopulateWrappers ( )
    {
        Wrappers.Add ( TestCharacteristicBase.RawValueKey ,
                       CharacteristicWrapper1 ) ;
    }
}
