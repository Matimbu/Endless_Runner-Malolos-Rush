/// <summary>
/// The 5 culturally localized power-ups defined in the capstone design.
/// </summary>
public enum PowerUpType
{
    CobraEnergyDrink,   // Speed boost + increased score gain
    CoinMagnet,         // Attracts nearby coins automatically
    Motorcycle,         // Speed boost + temporary invincibility
    CrowdEvasion,       // Guard loses visual/tracking temporarily
    Ambulance,          // Clears traffic obstacles ahead
    // 15 Nov 2026 (gameplay pack 1): appended at the END so saved/serialized values 0-4 never change.
    JumpBoots,          // Tsinelas Boots: higher, longer jumps for a few seconds
    DoublePera,         // Double Pera: every coin counts x2 for a few seconds
    // 15 Nov 2026 (pack 2): appended again so saved values never shift
    SiestaTime,         // Siesta Time: the runner slows down for a few seconds (calmer, easier to dodge and to read a Tanong Gate)
    Motorbike,          // Motorbike (NOT the Kalesa, which is the old "Motorcycle" entry): a faster ride with a DOUBLE JUMP to hop over the top of vehicles
    HintCandle          // Hint Candle: the next Tanong Gate lights up the right answer (lasts until that gate or 60 s)
}
