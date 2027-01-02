using System.Reactive.Subjects ;
using FluentAssertions ;

namespace Idasen.BluetoothLE.Linak.Tests ;

[ TestClass ]
public class RxExtensionsTests
{
    [ TestMethod ]
    public async Task SubscribeAsync_SerializesActions ( )
    {
        using var source = new Subject < int > ( ) ;
        var firstStarted = new TaskCompletionSource < bool > ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        var releaseFirst = new TaskCompletionSource < bool > ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        var secondStarted = new TaskCompletionSource < bool > ( TaskCreationOptions.RunContinuationsAsynchronously ) ;
        var processed = new List < int > ( ) ;

        using var subscription = source.SubscribeAsync ( async value =>
                                                         {
                                                             processed.Add ( value ) ;

                                                             if ( value == 1 )
                                                             {
                                                                 firstStarted.SetResult ( true ) ;
                                                                 await releaseFirst.Task ;
                                                             }
                                                             else
                                                                 secondStarted.SetResult ( true ) ;
                                                         } ) ;

        source.OnNext ( 1 ) ;
        await firstStarted.Task.WaitAsync ( TimeSpan.FromSeconds ( 5 ) ) ;

        source.OnNext ( 2 ) ;
        processed.Should ( )
                 .ContainSingle ( )
                 .Which.Should ( )
                 .Be ( 1 ) ;

        releaseFirst.SetResult ( true ) ;
        await secondStarted.Task.WaitAsync ( TimeSpan.FromSeconds ( 5 ) ) ;

        processed.Should ( )
                 .Equal ( 1 ,
                          2 ) ;
    }

    [ TestMethod ]
    public async Task SubscribeAsync_ForActionFailure_InvokesHandler ( )
    {
        using var source = new Subject < int > ( ) ;
        var expected = new InvalidOperationException ( "Async action failed." ) ;
        var observed = new TaskCompletionSource < Exception > ( TaskCreationOptions.RunContinuationsAsynchronously ) ;

        using var subscription = source.SubscribeAsync ( _ => Task.FromException ( expected ) ,
                                                         exception => observed.SetResult ( exception ) ) ;

        source.OnNext ( 1 ) ;

        ( await observed.Task.WaitAsync ( TimeSpan.FromSeconds ( 5 ) ) )
           .Should ( )
           .BeSameAs ( expected ) ;
    }
}
