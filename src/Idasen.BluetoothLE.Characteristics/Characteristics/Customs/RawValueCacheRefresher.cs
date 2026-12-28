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

    private ImmutableDictionary < string , IEnumerable < byte > > _rawValues = ImmutableDictionary < string , IEnumerable < byte > >.Empty ;
    private Task _refreshTail = Task.CompletedTask ;

    internal RawValueCacheRefresher ( ILogger         logger ,
                                      IRawValueReader rawValueReader )
    {
        _logger         = logger ;
        _rawValueReader = rawValueReader ;
    }

    internal IReadOnlyDictionary < string , IEnumerable < byte > > RawValues => Volatile.Read ( ref _rawValues ) ;

    internal async Task RefreshAsync ( IGattCharacteristicProvider characteristics ,
                                       IReadOnlyDictionary < string , Guid > mapping )
    {
        Task previousRefresh ;
        var refreshCompletion = new TaskCompletionSource ( TaskCreationOptions.RunContinuationsAsynchronously ) ;

        lock ( _refreshQueueGate )
        {
            previousRefresh = _refreshTail ;
            _refreshTail = refreshCompletion.Task ;
        }

        await previousRefresh ;

        try
        {
            await RefreshCoreAsync ( characteristics ,
                                     mapping ) ;
        }
        finally
        {
            refreshCompletion.TrySetResult ( ) ;
        }
    }

    private async Task RefreshCoreAsync ( IGattCharacteristicProvider characteristics ,
                                          IReadOnlyDictionary < string , Guid > mapping )
    {
        characteristics.Refresh ( mapping ) ;

        var keys = characteristics.Characteristics.Keys.ToArray ( ) ;

        foreach ( var staleKey in _rawValues.Keys.Except ( keys ).ToArray ( ) )
            Publish ( _rawValues.Remove ( staleKey ) ) ;

        foreach ( var key in keys )
        {
            if ( ! characteristics.Characteristics.TryGetValue ( key ,
                                                                  out var characteristic ) )
            {
                _logger.Warning ( "Failed to get value for key {Key}" ,
                                  key ) ;

                continue ;
            }

            _logger.Debug ( "Reading raw value for {Key} and characteristic {Uuid}" ,
                            key ,
                            characteristic.Uuid ) ;

            Publish ( _rawValues.SetItem ( key ,
                                           CharacteristicBase.RawArrayEmpty ) ) ;

            (bool success , byte [ ] value) result = await _rawValueReader.TryReadValueAsync ( characteristic ) ;

            Publish ( _rawValues.SetItem ( key ,
                                           result.success
                                               ? result.value
                                               : CharacteristicBase.RawArrayEmpty ) ) ;
        }
    }

    private void Publish ( ImmutableDictionary < string , IEnumerable < byte > > rawValues )
    {
        Volatile.Write ( ref _rawValues ,
                         rawValues ) ;
    }
}
