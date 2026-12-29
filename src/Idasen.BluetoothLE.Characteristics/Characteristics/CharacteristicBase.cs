using System.Reactive.Concurrency ;
using System.Runtime.CompilerServices ;
using System.Runtime.InteropServices.WindowsRuntime ;
using Autofac.Extras.DynamicProxy ;
using Idasen.Aop.Aspects ;
using Idasen.BluetoothLE.Characteristics.Common ;
using Idasen.BluetoothLE.Characteristics.Characteristics.Customs ;
using Idasen.BluetoothLE.Characteristics.Interfaces.Characteristics ;
using Idasen.BluetoothLE.Characteristics.Interfaces.Characteristics.Customs ;
using Idasen.BluetoothLE.Characteristics.Interfaces.Common ;
using Idasen.BluetoothLE.Core ;
using Idasen.BluetoothLE.Core.Interfaces.ServicesDiscovery ;
using Serilog ;

[ assembly : InternalsVisibleTo ( "Idasen.BluetoothLE.Characteristics.Tests" ) ]

namespace Idasen.BluetoothLE.Characteristics.Characteristics ;

/// <summary>
///     Abstract base for Bluetooth LE characteristic classes. Centralizes service discovery, characteristic mapping, raw
///     value read/write, caching, and logging. Designed for DI and AOP with LogAspect.
/// </summary>
[ Intercept ( typeof ( LogAspect ) ) ]
public abstract class CharacteristicBase
    : ICharacteristicBase
{
    internal static readonly IEnumerable < byte > RawArrayEmpty = Enumerable.Empty < byte > ( )
                                                                            .ToArray ( ) ;

    private readonly ICharacteristicBaseToStringConverter _toStringConverter ;
    private readonly GattServiceProviderResolver           _serviceProviderResolver ;
    private readonly RawValueCacheRefresher _rawValueCacheRefresher ;
    private readonly object                  _initializationGate = new ( ) ;
    private readonly object                  _providerGate      = new ( ) ;

    // The high bit closes admission; the lower bits count operations admitted before disposal.
    private const long DisposedState = long.MinValue ;

    private long _operationState ;

    internal volatile IGattCharacteristicProvider ? Characteristics ;

    protected CharacteristicBase ( ILogger                              logger ,
                                   IScheduler                           scheduler ,
                                   IDevice                              device ,
                                   IGattCharacteristicsProviderFactory  providerFactory ,
                                   IRawValueHandler                     valueHandler ,
                                   ICharacteristicBaseToStringConverter toStringConverter ,
                                   IDescriptionToUuid                   descriptionToUuid )
    {
        Guard.ArgumentNotNull ( logger ,
                                nameof ( logger ) ) ;
        Guard.ArgumentNotNull ( scheduler ,
                                nameof ( scheduler ) ) ;
        Guard.ArgumentNotNull ( device ,
                                nameof ( device ) ) ;
        Guard.ArgumentNotNull ( providerFactory ,
                                nameof ( providerFactory ) ) ;
        Guard.ArgumentNotNull ( valueHandler ,
                                nameof ( valueHandler ) ) ;
        Guard.ArgumentNotNull ( toStringConverter ,
                                nameof ( toStringConverter ) ) ;
        Guard.ArgumentNotNull ( descriptionToUuid ,
                                nameof ( descriptionToUuid ) ) ;

        Device                  = device ;
        Logger                  = logger ;
        Scheduler               = scheduler ;
        ProviderFactory         = providerFactory ;
        _serviceProviderResolver = new GattServiceProviderResolver ( logger ,
                                                                      providerFactory ) ;
        RawValueReader          = valueHandler.RawValueReader ;
        RawValueWriter          = valueHandler.RawValueWriter ;
        _toStringConverter      = toStringConverter ;
        _rawValueCacheRefresher = new RawValueCacheRefresher ( logger ,
                                                               RawValueReader ) ;
        DescriptionToUuid  = descriptionToUuid ;
    }

    protected IDevice                             Device          { get ; }
    protected ILogger                             Logger          { get ; }
    protected IGattCharacteristicsProviderFactory ProviderFactory { get ; }
    protected IRawValueReader                     RawValueReader  { get ; }
    protected IRawValueWriter                     RawValueWriter  { get ; }
    protected IScheduler                          Scheduler       { get ; private set ; }

    public abstract Guid GattServiceUuid { get ; }

    internal IDescriptionToUuid DescriptionToUuid { get ; }
    internal IReadOnlyDictionary < string , IEnumerable < byte > > RawValues => _rawValueCacheRefresher.RawValues ;

    /// <summary>
    ///     Initializes this characteristic by locating the GATT service, creating the characteristic provider,
    ///     and applying the mapping for type <typeparamref name="T" />. Returns this instance cast to
    ///     <typeparamref name="T" />.
    /// </summary>
    /// <remarks>Repeated calls resolve the current GATT service provider, allowing recovery after a device reconnect.</remarks>
    /// <typeparam name="T">The characteristic-specific type to cast and return.</typeparam>
    /// <returns>This instance cast to <typeparamref name="T" />.</returns>
    /// <exception cref="ArgumentException">Thrown if the GATT service with <see cref="GattServiceUuid" /> cannot be found.</exception>
    /// <exception cref="InvalidCastException">Thrown if this instance cannot be cast to <typeparamref name="T" />.</exception>
    /// <exception cref="ObjectDisposedException">Thrown if this instance has been disposed.</exception>
    public virtual T Initialize < T > ( )
        where T : class
    {
        EnterOperation ( ) ;

        try
        {
            lock ( _initializationGate )
            {
                Guard.ArgumentNotNull ( GattServiceUuid ,
                                        nameof ( GattServiceUuid ) ) ;

                IGattCharacteristicProvider characteristics ;

                try
                {
                    characteristics = _serviceProviderResolver.Resolve ( Device ,
                                                                        GattServiceUuid ) ;

                    WithMapping < T > ( ) ;
                }
                catch
                {
                    lock ( _providerGate )
                    {
                        Characteristics = null ;
                        _rawValueCacheRefresher.Reset ( ) ;
                    }

                    throw ;
                }

                lock ( _providerGate )
                {
                    _rawValueCacheRefresher.Reset ( ) ;
                    Characteristics = characteristics ;
                }

                return this as T ?? throw new InvalidCastException ( $"Can't cast {GetType ( )} to {typeof ( T )}" ) ;
            }
        }
        finally
        {
            ExitOperation ( ) ;
        }
    }

    /// <summary>
    ///     Refreshes all known characteristics by reading their raw values and updating the local cache.
    /// </summary>
    /// <exception cref="ObjectDisposedException">Thrown if this instance has been disposed.</exception>
    public virtual async Task Refresh ( )
    {
        EnterOperation ( ) ;

        try
        {
            Task refresh ;

            lock ( _providerGate )
            {
                var characteristics = Characteristics ;

                if ( characteristics == null )
                {
                    Logger.Error ( "{Property} is null" ,
                                   nameof ( Characteristics ) ) ;

                    return ;
                }

                refresh = _rawValueCacheRefresher.RefreshAsync ( characteristics ,
                                                                 DescriptionToUuid.GetReadOnlyDictionary ( ) ) ;
            }

            await refresh ;
        }
        finally
        {
            ExitOperation ( ) ;
        }
    }

    /// <summary>
    ///     Disposes this instance. Multiple calls are safe.
    /// </summary>
    /// <remarks>Operations admitted before disposal may complete; subsequent operations are rejected.</remarks>
    public void Dispose ( )
    {
        Dispose ( true ) ;

        GC.SuppressFinalize ( this ) ;
    }

    protected abstract T WithMapping < T > ( )
        where T : class ;

    protected async Task < bool > TryWriteValueAsync ( string               key ,
                                                       IEnumerable < byte > bytes )
    {
        EnterOperation ( ) ;

        try
        {
            IGattCharacteristicProvider ? characteristics;

            lock ( _providerGate )
                characteristics = Characteristics ;

            try
            {
                return await DoTryWriteValueAsync ( characteristics ,
                                                    key ,
                                                    bytes ) ;
            }
            catch ( Exception e )
            {
                const string message = "Failed to write value async!" ;

                if ( e.IsBluetoothDisabledException ( ) )
                    e.LogBluetoothStatusException ( Logger ,
                                                    message ) ;
                else
                    Logger.Error ( e ,
                                   message ) ;

                return false ;
            }
        }
        finally
        {
            ExitOperation ( ) ;
        }
    }

    private async Task < bool > DoTryWriteValueAsync ( IGattCharacteristicProvider ? characteristics ,
                                                       string                           key ,
                                                       IEnumerable < byte >            bytes )
    {

        if ( characteristics == null )
        {
            Logger.Error ( "{Property} is null" ,
                           nameof ( Characteristics ) ) ;

            return false ;
        }

        if ( ! characteristics.Characteristics.TryGetValue ( key ,
                                                              out var characteristic ) )
        {
            Logger.Error ( "Unknown characteristic with key '{Key}'" ,
                           key ) ;

            return false ;
        }

        if ( characteristic == null )
        {
            Logger.Error ( "Characteristic with key '{Key}' is null" ,
                           key ) ;

            return false ;
        }

        return await RawValueWriter.TryWriteValueAsync ( characteristic ,
                                                         bytes.ToArray ( )
                                                              .AsBuffer ( ) ) ;
    }

    protected IEnumerable < byte > GetValueOrEmpty ( string key )
    {
        return RawValues.GetValueOrDefault ( key ,
                                             RawArrayEmpty ) ;
    }

    /// <summary>
    ///     Returns a logging-friendly string for this characteristic.
    /// </summary>
    /// <returns>A string representation for diagnostics/logging.</returns>
    public override string ToString ( )
    {
        return _toStringConverter.ToString ( this ) ;
    }

    protected virtual void Dispose ( bool disposing )
    {
        _ = Interlocked.Or ( ref _operationState ,
                             DisposedState ) ;
    }

    private void EnterOperation ( )
    {
        while ( true )
        {
            var state = Volatile.Read ( ref _operationState ) ;
            ObjectDisposedException.ThrowIf ( ( state & DisposedState ) != 0 ,
                                              this ) ;

            if ( Interlocked.CompareExchange ( ref _operationState ,
                                               state + 1 ,
                                               state ) == state )
                return ;
        }
    }

    private void ExitOperation ( )
    {
        _ = Interlocked.Decrement ( ref _operationState ) ;
    }
}
