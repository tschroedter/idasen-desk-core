using System.Diagnostics ;
using System.Diagnostics.CodeAnalysis ;
using System.Reactive.Linq ;
using JetBrains.Annotations ;

namespace Idasen.BluetoothLE.Linak ;

[ ExcludeFromCodeCoverage ]
public static class RxExtensions
{
    /// <summary>
    ///     Subscribes to an observable and executes an asynchronous action for each element.
    /// </summary>
    /// <typeparam name="T">The type of the elements in the source sequence.</typeparam>
    /// <param name="source">The source observable sequence.</param>
    /// <param name="asyncAction">An asynchronous action to run for each element.</param>
    /// <param name="handler">Optional error handler for the subscription.</param>
    [ UsedImplicitly ]
    public static IDisposable SubscribeAsync < T > ( this IObservable < T > source ,
                                                     Func < Task >          asyncAction ,
                                                     Action < Exception > ? handler = null )
    {
        ArgumentNullException.ThrowIfNull ( source ) ;
        ArgumentNullException.ThrowIfNull ( asyncAction ) ;

        return source.SubscribeAsync ( _ => asyncAction ( ) ,
                                       handler ) ;
    }

    /// <summary>
    ///     Subscribes to an observable and executes an asynchronous action for each element.
    /// </summary>
    /// <typeparam name="T">The type of the elements in the source sequence.</typeparam>
    /// <param name="source">The source observable sequence.</param>
    /// <param name="asyncAction">An asynchronous action to run for each element.</param>
    /// <param name="handler">Optional error handler for the subscription.</param>
    [ UsedImplicitly ]
    public static IDisposable SubscribeAsync < T > ( this IObservable < T > source ,
                                                     Func < T , Task >      asyncAction ,
                                                     Action < Exception > ? handler = null )
    {
        ArgumentNullException.ThrowIfNull ( source ) ;
        ArgumentNullException.ThrowIfNull ( asyncAction ) ;

        var query = source.Select ( item => Observable.FromAsync ( ( ) => asyncAction ( item ) ) )
                          .Concat ( ) ;
        var onError = handler ?? ( exception => Trace.TraceError ( "Asynchronous observable action failed: {0}" ,
                                                                   exception ) ) ;

        return query.Subscribe ( _ => { } ,
                                 onError ) ;
    }
}
