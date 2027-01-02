namespace Idasen.BluetoothLE.Linak.Control ;

/// <summary>
///     Immutable settings used to calculate desk stopping height.
/// </summary>
public sealed record StoppingHeightCalculatorSettings
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="StoppingHeightCalculatorSettings" /> class.
    /// </summary>
    /// <param name="maxSpeedToStopMovement">The estimated units required to stop from maximum movement speed.</param>
    /// <param name="fudgeFactor">A multiplier used to adjust stopping-height calculations.</param>
    public StoppingHeightCalculatorSettings ( uint  maxSpeedToStopMovement = 40 ,
                                              float fudgeFactor            = 2.0f )
    {
        MaxSpeedToStopMovement = maxSpeedToStopMovement ;
        FudgeFactor            = fudgeFactor ;
    }

    /// <summary>
    ///     Gets the estimated units required to stop from maximum movement speed.
    /// </summary>
    public uint MaxSpeedToStopMovement { get ; }

    /// <summary>
    ///     Gets a multiplier used to adjust stopping-height calculations.
    /// </summary>
    public float FudgeFactor { get ; }
}
