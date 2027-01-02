using System.Text ;
using Autofac.Extras.DynamicProxy ;
using Idasen.Aop.Aspects ;
using Idasen.BluetoothLE.Characteristics.Interfaces.Characteristics ;
using Idasen.BluetoothLE.Core.Interfaces.ServicesDiscovery ;
using Idasen.BluetoothLE.Linak.Interfaces ;
using Serilog ;

namespace Idasen.BluetoothLE.Linak ;

/// <inheritdoc />
[ Intercept ( typeof ( LogAspect ) ) ]
public class DeskCharacteristics
    : IDeskCharacteristics
{
    private readonly Dictionary < DeskCharacteristicKey , ICharacteristicBase > _available = new( ) ;
    private readonly List < ICharacteristicBase >                               _retiredDuringRefresh = new( ) ;
    private readonly object                                                      _sync = new( ) ;

    private readonly IDeskCharacteristicsCreator _creator ;
    private readonly ILogger                     _logger ;

    private int _activeRefreshes ;

    public DeskCharacteristics ( ILogger                     logger ,
                                 IDeskCharacteristicsCreator creator )
    {
        ArgumentNullException.ThrowIfNull ( creator ) ;
        ArgumentNullException.ThrowIfNull ( logger ) ;

        _logger  = logger ;
        _creator = creator ;
    }

    /// <inheritdoc />
    public IReadOnlyDictionary < DeskCharacteristicKey , ICharacteristicBase > Characteristics
    {
        get
        {
            lock ( _sync )
                return new Dictionary < DeskCharacteristicKey , ICharacteristicBase > ( _available ) ;
        }
    }

    /// <inheritdoc />
    public async Task Refresh ( )
    {
        ICharacteristicBase[] snapshot ;

        lock ( _sync )
        {
            snapshot = _available.Values.ToArray ( ) ;
            _activeRefreshes++ ;
        }

        try
        {
            foreach ( var characteristicBase in snapshot )
                await characteristicBase.Refresh ( ).ConfigureAwait ( false ) ;
        }
        finally
        {
            ICharacteristicBase[] retired ;

            lock ( _sync )
            {
                _activeRefreshes-- ;
                retired = _activeRefreshes == 0
                              ? _retiredDuringRefresh.ToArray ( )
                              : [] ;

                if ( retired.Length > 0 )
                    _retiredDuringRefresh.Clear ( ) ;
            }

            foreach ( var characteristicBase in retired )
                characteristicBase.Dispose ( ) ;
        }
    }

    /// <inheritdoc />
    public IDeskCharacteristics Initialize ( IDevice device )
    {
        ArgumentNullException.ThrowIfNull ( device ) ;

        _creator.Create ( this ,
                          device ) ;

        return this ;
    }

    /// <inheritdoc />
    public IGenericAccess GenericAccess => GetCharacteristic < IGenericAccess > ( DeskCharacteristicKey.GenericAccess ) ;

    /// <inheritdoc />
    public IGenericAttributeService GenericAttributeService =>
        GetCharacteristic < IGenericAttributeService > ( DeskCharacteristicKey.GenericAttribute ) ;

    /// <inheritdoc />
    public IReferenceInput ReferenceInput => GetCharacteristic < IReferenceInput > ( DeskCharacteristicKey.ReferenceInput ) ;

    /// <inheritdoc />
    public IReferenceOutput ReferenceOutput =>
        GetCharacteristic < IReferenceOutput > ( DeskCharacteristicKey.ReferenceOutput ) ;

    /// <inheritdoc />
    public IDpg Dpg => GetCharacteristic < IDpg > ( DeskCharacteristicKey.Dpg ) ;

    /// <inheritdoc />
    public IControl Control => GetCharacteristic < IControl > ( DeskCharacteristicKey.Control ) ;

    /// <inheritdoc />
    public IDeskCharacteristics WithCharacteristics ( DeskCharacteristicKey key ,
                                                      ICharacteristicBase   characteristic )
    {
        ArgumentNullException.ThrowIfNull ( characteristic ) ;

        characteristic.Initialize < ICharacteristicBase > ( ) ;

        ICharacteristicBase? oldCharacteristic = null ;
        var disposeOldCharacteristic = false ;

        lock ( _sync )
        {
            if ( _available.TryGetValue ( key ,
                                          out oldCharacteristic ) )
            {
                if ( _activeRefreshes > 0 )
                    _retiredDuringRefresh.Add ( oldCharacteristic ) ;
                else
                    disposeOldCharacteristic = true ;
            }

            _available [ key ] = characteristic ;
        }

        if ( disposeOldCharacteristic )
            oldCharacteristic!.Dispose ( ) ;

        _logger.Debug ( "Added characteristic {Characteristic} for key {Key}" ,
                        characteristic ,
                        key ) ;

        return this ;
    }

    /// <summary>
    ///     Returns a multi-line representation of the current characteristics and their values.
    /// </summary>
    public override string ToString ( )
    {
        var builder = new StringBuilder ( ) ;

        builder.AppendLine ( GenericAccess.ToString ( ) ) ;
        builder.AppendLine ( GenericAttributeService.ToString ( ) ) ;
        builder.AppendLine ( ReferenceInput.ToString ( ) ) ;
        builder.AppendLine ( ReferenceOutput.ToString ( ) ) ;
        builder.AppendLine ( Dpg.ToString ( ) ) ;
        builder.AppendLine ( Control.ToString ( ) ) ;

        return builder.ToString ( ) ;
    }

    private T GetCharacteristic < T > ( DeskCharacteristicKey key )
    {
        lock ( _sync )
            return _available.As < T > ( key ) ;
    }
}
