using System.Diagnostics.CodeAnalysis ;
using Autofac ;
using Idasen.BluetoothLE.Linak.Interfaces ;
using Idasen.Launcher ;
using JetBrains.Annotations ;
using Microsoft.Extensions.Configuration ;
using Serilog ;
using static System.Console ;

namespace Idasen.ConsoleApp ;

[ ExcludeFromCodeCoverage ]
internal static class Program
{
    private const string DefaultDeviceName              = "Desk" ;
    private const ulong  DefaultDeviceAddress           = 250635178951455u ;
    private const uint   DefaultDeviceMonitoringTimeout = 600u ;

    /// <summary>
    ///     Test Application
    /// </summary>
    [ UsedImplicitly ]
    private static async Task < int > Main ( )
    {
        using var tokenSource = new CancellationTokenSource ( TimeSpan.FromSeconds ( 60 ) ) ;
        var       token       = tokenSource.Token ;

        var builder = new ConfigurationBuilder ( ).SetBasePath ( AppContext.BaseDirectory )
                                                  .AddJsonFile ( "appsettings.json" ) ;

        IContainer ? container = null ;
        ILogger ?   logger    = null ;

        try
        {
            container = ContainerProvider.Create ( builder.Build ( ) ) ;

            logger   = container.Resolve < ILogger > ( ) ;
            var provider = container.Resolve < IDeskProvider > ( ) ;

            provider.Initialize ( DefaultDeviceName ,
                                  DefaultDeviceAddress ,
                                  DefaultDeviceMonitoringTimeout ) ;

            var (isSuccess , desk) = await provider.TryGetDesk ( token ) ;

            if ( isSuccess )
            {
                desk!.MoveTo ( 7200u ) ;

                logger.Information("Desk detected and moved to 7200");
                logger.Information("Desk ConnectionStatus: {ConnectionStatus}",
                                   desk.ConnectionStatus);
            }
            else
            {
                logger.Error ( "Failed to detect desk" ) ;

                return 1 ;
            }

            if ( isSuccess && ! IsInputRedirected )
            {
                WriteLine ( "Press Enter to exit." ) ;
                ReadLine ( ) ;
            }

            return 0 ;
        }
        catch ( Exception ex )
        {
            if ( logger is null )
                WriteLine ( ex ) ;
            else
                logger.Error ( ex ,
                               "Console application failed" ) ;

            return 1 ;
        }
        finally
        {
            container?.Dispose ( ) ;
            LoggerProvider.Shutdown ( ) ;
        }
    }
}
