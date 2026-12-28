using System.Reactive.Subjects ;

namespace Idasen.BluetoothLE.Characteristics.Characteristics ;

internal sealed class ReferenceOutputLifetime
{
    private readonly ISubject < RawValueChangedDetails > _subject ;
    private readonly object                              _refreshQueueGate = new ( ) ;
    private readonly object                              _lifecycleGate = new ( ) ;
    private readonly object                              _publishGate = new ( ) ;
    private readonly Dictionary < int , int >            _activePublicationsByThread = new ( ) ;

    private Task _refreshTail = Task.CompletedTask ;
    private bool _disposed ;
    private int  _activePublications ;

    private IDisposable ? _subscriber ;

    internal ReferenceOutputLifetime ( ISubject < RawValueChangedDetails > subject )
    {
        _subject = subject ;
    }

    internal IObservable < RawValueChangedDetails > Notifications => _subject ;

    internal async Task RefreshAsync ( Func < Task < RefreshResult > > refresh )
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
            IDisposable ? previousSubscriber ;

            lock ( _lifecycleGate )
            {
                if ( _disposed )
                    return ;

                previousSubscriber = _subscriber ;
                _subscriber = null ;
            }

            previousSubscriber?.Dispose ( ) ;

            var result = await refresh ( ) ;
            var disposeSubscriber = false ;

            if ( result.Subscription != null )
            {
                lock ( _lifecycleGate )
                {
                    if ( _disposed )
                        disposeSubscriber = true ;
                    else
                        _subscriber = result.Subscription ;
                }
            }

            if ( disposeSubscriber )
            {
                result.Subscription?.Dispose ( ) ;
                return ;
            }

            if ( result.InitialNotification != null )
                Publish ( result.InitialNotification ) ;
        }
        finally
        {
            refreshCompletion.TrySetResult ( ) ;
        }
    }

    internal void Publish ( RawValueChangedDetails details )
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
                _subject.OnNext ( details ) ;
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

    internal void Dispose ( bool disposing )
    {
        IDisposable ? subscriber ;
        var currentThreadId = Environment.CurrentManagedThreadId ;

        lock ( _lifecycleGate )
        {
            if ( _disposed )
                subscriber = null ;
            else
            {
                _disposed = true ;
                subscriber = _subscriber ;
                _subscriber = null ;
            }

            var currentThreadPublications = _activePublicationsByThread.GetValueOrDefault ( currentThreadId ) ;

            while ( _activePublications > currentThreadPublications )
                _ = Monitor.Wait ( _lifecycleGate ) ;
        }

        if ( disposing )
            subscriber?.Dispose ( ) ;
    }

    internal readonly record struct RefreshResult ( IDisposable ? Subscription ,
                                                    RawValueChangedDetails ? InitialNotification ) ;
}
