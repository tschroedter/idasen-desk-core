using System.Reactive.Concurrency ;
using System.Reactive.Linq ;
using System.Reactive.Subjects ;
using Idasen.BluetoothLE.Characteristics.Common ;
using Idasen.BluetoothLE.Characteristics.Interfaces.Characteristics ;
using Idasen.BluetoothLE.Characteristics.Interfaces.Characteristics.Customs ;
using Idasen.BluetoothLE.Characteristics.Interfaces.Common ;
using Idasen.BluetoothLE.Core ;
using Idasen.BluetoothLE.Core.Interfaces.ServicesDiscovery ;
using Idasen.BluetoothLE.Core.ServicesDiscovery.Wrappers ;
using Serilog ;

namespace Idasen.BluetoothLE.Characteristics.Characteristics ;

public class ReferenceOutput
    : CharacteristicBase ,
      IReferenceOutput
{
    public delegate IReferenceOutput Factory ( IDevice device ) ;

    internal const string HeightSpeed = "Height Speed" ;
    internal const string Two         = "TWO" ;
    internal const string Three       = "THREE" ;
    internal const string Four        = "FOUR" ;
    internal const string Five        = "FIVE" ;
    internal const string Six         = "SIX" ;
    internal const string Seven       = "SEVEN" ;
    internal const string Eight       = "EIGHT" ;
    internal const string Mask        = "MASK" ;
    internal const string DetectMask  = "DETECT MASK" ;

    private readonly ISubject < RawValueChangedDetails > _subjectHeightSpeed ;
    private readonly SemaphoreSlim                       _refreshGate = new ( 1 , 1 ) ;
    private readonly object                              _lifecycleGate = new ( ) ;
    private readonly object                              _publishGate = new ( ) ;
    private readonly Dictionary < int , int >            _activePublicationsByThread = new ( ) ;

    private bool _disposed ;
    private int  _activePublications ;

    private IDisposable ? _subscriber ;

    public ReferenceOutput ( ILogger                              logger ,
                             IScheduler                           scheduler ,
                             IDevice                              device ,
                             IGattCharacteristicsProviderFactory  providerFactory ,
                             IRawValueHandler                     valueHandler ,
                             ICharacteristicBaseToStringConverter toStringConverter ,
                             IDescriptionToUuid                   descriptionToUuid ,
                             ISubject < RawValueChangedDetails >  subjectHeightSpeed )
        : base ( logger ,
                 scheduler ,
                 device ,
                 providerFactory ,
                 valueHandler ,
                 toStringConverter ,
                 descriptionToUuid )
    {
        Guard.ArgumentNotNull ( subjectHeightSpeed ,
                                nameof ( subjectHeightSpeed ) ) ;

        _subjectHeightSpeed = subjectHeightSpeed ;
    }

    public IObservable < RawValueChangedDetails > HeightSpeedChanged => _subjectHeightSpeed ;

    public override Guid GattServiceUuid { get ; } = Guid.Parse ( "99FA0020-338A-1024-8A49-009C0215F78A" ) ;

    public IEnumerable < byte > RawHeightSpeed => GetValueOrEmpty ( HeightSpeed ) ;
    public IEnumerable < byte > RawTwo         => GetValueOrEmpty ( Two ) ;
    public IEnumerable < byte > RawThree       => GetValueOrEmpty ( Three ) ;
    public IEnumerable < byte > RawFour        => GetValueOrEmpty ( Four ) ;
    public IEnumerable < byte > RawFive        => GetValueOrEmpty ( Five ) ;
    public IEnumerable < byte > RawSix         => GetValueOrEmpty ( Six ) ;
    public IEnumerable < byte > RawSeven       => GetValueOrEmpty ( Seven ) ;
    public IEnumerable < byte > RawEight       => GetValueOrEmpty ( Eight ) ;
    public IEnumerable < byte > RawMask        => GetValueOrEmpty ( Mask ) ;
    public IEnumerable < byte > RawDetectMask  => GetValueOrEmpty ( DetectMask ) ;

    public override T Initialize < T > ( )
    {
        base.Initialize < T > ( ) ;

        return this as T ?? throw new InvalidCastException ( $"Can't cast {GetType ( )} to {typeof ( T )}" ) ;
    }

    public override async Task Refresh ( )
    {
        await _refreshGate.WaitAsync ( ) ;

        try
        {
            IDisposable ? previousSubscriber ;

            lock ( _lifecycleGate )
            {
                if ( _disposed )
                    return ;

                previousSubscriber = _subscriber ;
                _subscriber = null ;
            }

            previousSubscriber?.Dispose ( ) ;

            await base.Refresh ( ) ;

            if ( Characteristics == null )
            {
                Logger.Error ( "{Property} is null" ,
                               nameof ( Characteristics ) ) ;

                return ;
            }

            if ( ! Characteristics.Characteristics.TryGetValue ( HeightSpeed ,
                                                                 out var heightAndSpeed ) )
            {
                Logger.Error ( "Failed to find characteristic for Height and Speed with key {Key}" ,
                               HeightSpeed ) ;

                return ;
            }

            var subscriber = heightAndSpeed.ValueChanged
                                               .SubscribeOn ( Scheduler )
                                               .Subscribe ( OnValueChanged ) ;
            var disposeSubscriber = false ;

            lock ( _lifecycleGate )
            {
                if ( _disposed )
                    disposeSubscriber = true ;
                else
                    _subscriber = subscriber ;
            }

            if ( disposeSubscriber )
            {
                subscriber.Dispose ( ) ;
                return ;
            }

            var rawValue = GetValueOrEmpty ( HeightSpeed ).ToArray ( ) ;

            var details = new RawValueChangedDetails ( HeightSpeed ,
                                                       rawValue ,
                                                       DateTimeOffset.Now ,
                                                       GattServiceUuid ) ;

            Publish ( details ) ;
        }
        finally
        {
            _ = _refreshGate.Release ( ) ;
        }
    }

    protected override void Dispose ( bool disposing )
    {
        IDisposable ? subscriber ;
        var currentThreadId = Environment.CurrentManagedThreadId ;

        lock ( _lifecycleGate )
        {
            if ( _disposed )
                return ;

            _disposed = true ;
            subscriber = _subscriber ;
            _subscriber = null ;

            var currentThreadPublications = _activePublicationsByThread.GetValueOrDefault ( currentThreadId ) ;

            while ( _activePublications > currentThreadPublications )
                _ = Monitor.Wait ( _lifecycleGate ) ;
        }

        if ( disposing )
            subscriber?.Dispose ( ) ;

        base.Dispose ( disposing ) ;
    }

    protected override T WithMapping < T > ( )
        where T : class
    {
        DescriptionToUuid [ HeightSpeed ] = Guid.Parse ( "99FA0021-338A-1024-8A49-009C0215F78A" ) ;
        DescriptionToUuid [ Mask ]        = Guid.Parse ( "99FA0029-338A-1024-8A49-009C0215F78A" ) ;
        DescriptionToUuid [ DetectMask ]  = Guid.Parse ( "99FA002A-338A-1024-8A49-009C0215F78A" ) ;

        return this as T ?? throw new InvalidCastException ( $"Can't cast {GetType ( )} to {typeof ( T )}" ) ;
    }

    private void OnValueChanged ( GattCharacteristicValueChangedDetails details )
    {
        var (rawValue , valueChanged) = HeightSpeedValueChangedConverter.Convert ( details ) ;

        Logger.Debug ( "Value={ValueHex}, Timestamp={Timestamp}, Uuid={Uuid}" ,
                       rawValue.ToHex ( ) ,
                       details.Timestamp ,
                       details.Uuid ) ;

        if ( valueChanged == null )
        {
            Logger.Error ( "Failed, expected 4 bytes but received {Count}" ,
                           rawValue.Length ) ;

            return ;
        }

        Publish ( valueChanged ) ;
    }

    private void Publish ( RawValueChangedDetails details )
    {
        lock ( _publishGate )
        {
            var currentThreadId = Environment.CurrentManagedThreadId ;

            lock ( _lifecycleGate )
            {
                if ( _disposed )
                    return ;

                _activePublications++ ;
                _activePublicationsByThread [ currentThreadId ] =
                    _activePublicationsByThread.GetValueOrDefault ( currentThreadId ) + 1 ;
            }

            try
            {
                _subjectHeightSpeed.OnNext ( details ) ;
            }
            finally
            {
                lock ( _lifecycleGate )
                {
                    _activePublications-- ;
                    var threadPublications = _activePublicationsByThread [ currentThreadId ] - 1 ;

                    if ( threadPublications == 0 )
                        _ = _activePublicationsByThread.Remove ( currentThreadId ) ;
                    else
                        _activePublicationsByThread [ currentThreadId ] = threadPublications ;

                    Monitor.PulseAll ( _lifecycleGate ) ;
                }
            }
        }
    }
}
