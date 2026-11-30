using System.ComponentModel;

namespace KeeviFixes.Configuration
{
    /// <summary>The ways "Fix aiming on moving boats" can keep the look ray on what the player sees.</summary>
    internal enum AimingFixMode
    {
        /// <summary>Casts the look ray against colliders where they are drawn.</summary>
        [Description("Ray correction")]
        RayCorrection,

        /// <summary>Moves the bodies of items held in place to where they are drawn.</summary>
        [Description("Body correction")]
        BodyCorrection,

        /// <summary>Leaves the look ray as the game casts it.</summary>
        [Description("Off")]
        Off,
    }
}
