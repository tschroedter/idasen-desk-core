using System.Collections.Immutable ;
using Idasen.BluetoothLE.Characteristics.Interfaces.Characteristics.Customs ;
using Idasen.BluetoothLE.Characteristics.Interfaces.Common ;
using Serilog ;

namespace Idasen.BluetoothLE.Characteristics.Characteristics.Customs ;

internal sealed class RawValueCacheRefresher
{
    private readonly ILogger                                  _logger ;
    private readonly IRawValueReader                          _rawValueReader ;
    private readonly object _refreshQueueGate = new ( ) ;
    private readonly object _cacheGate        = new ( ) ;

    private ImmutableDictionary < string , IEnumerable < byte > > _rawValues = ImmutableDictionary < string , IEnumerable < byte > >.Empty ;
    private Task _refreshTail = Task.CompletedTask ;
    private long _generation ;

    internal RawValueCacheRefresher ( ILogger         logger ,
                                      IRawValueReader rawValueReader )
    {
        _logger         = logger ;
        _rawValueReader = rawValueReader ;
    }

    internal IReadOnlyDictionary < string , IEnumerable < byte > > RawValues => Volatile.Read ( ref _rawValues ) ;

    internal void Reset ( )
    {
        lock ( _refreshQueueGate )
        {
            lock ( _cacheGate )
            {
                _generation++ ;
                Volatile.Write ( ref _rawValues ,
                                 ImmutableDictionary < string , IEnumerable < byte > >.Empty ) ;
            }
        }
    }

    internal async Task RefreshAsync ( IGattCharacteristicProvider characteristics ,
                                       IReadOnlyDictionary < string , Guid > mapping )
    {
        Task previousRefresh ;
        long generation ;
        var refreshCompletion = new TaskCompletionSource ( TaskCreationOptions.RunContinuationsAsynchronously ) ;

        lock ( _refreshQueueGate )
        {
            lock ( _cacheGate )
                generation = _generation ;

            previousRefresh = _refreshTail ;
            _refreshTail = refreshCompletion.Task ;
        }

        await previousRefresh ;

        try
        {
            if ( ! IsCurrentGeneration ( generation ) )
                return ;

            await RefreshCoreAsync ( characteristics ,
                                     mapping ,
                                     generation ) ;
        }
        finally
        {
            refreshCompletion.TrySetResult ( ) ;
        }
    }

    private async Task RefreshCoreAsync ( IGattCharacteristicProvider characteristics ,
                                          IReadOnlyDictionary < string , Guid > mapping ,
                                          long generation )
    {
        characteristics.Refresh ( mapping ) ;

        var keys = characteristics.Characteristics.Keys.ToArray ( ) ;

        foreach ( var staleKey in _rawValues.Keys.Except ( keys ).ToArray ( ) )
            Publish ( generation ,
                      _rawValues.Remove ( staleKey ) ) ;

        foreach ( var key in keys )
        {
            if ( ! characteristics.Characteristics.TryGetValue ( key ,
                                                                   out var characteristic ) ||
                 characteristic == null )
            {
                _logger.Warning ( "Failed to get value for key {Key}" ,
                                  key ) ;

                continue ;
            }

            _logger.Debug ( "Reading raw value for {Key} and characteristic {Uuid}" ,
                            key ,
                            characteristic.Uuid ) ;

            Publish ( generation ,
                      _rawValues.SetItem ( key ,
                                           CharacteristicBase.RawArrayEmpty ) ) ;

            (bool success , byte [ ] value) result = await _rawValueReader.TryReadValueAsync ( characteristic ) ;

            Publish ( generation ,
                      _rawValues.SetItem ( key ,
                                           result.success
                                               ? result.value
                                               : CharacteristicBase.RawArrayEmpty ) ) ;
        }
    }

    private bool IsCurrentGeneration ( long generation )
    {
        lock ( _cacheGate )
            return generation == _generation ;
    }

    private void Publish ( long generation ,
                           ImmutableDictionary < string , IEnumerable < byte > > rawValues )
    {
        lock ( _cacheGate )
        {
            if ( generation != _generation )
                return ;

            Volatile.Write ( ref _rawValues ,
                             rawValues ) ;
        }
    }
}
