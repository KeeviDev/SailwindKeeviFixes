using System;

namespace KeeviFixes.Runtime
{
    /// <summary>
    /// A button of <see cref="SaveRepairDialog"/> that the game's pointers press like its own menu buttons.
    /// </summary>
    internal sealed class SaveRepairButton : GoPointerButton
    {
        /// <summary>Gets or sets what pressing the button does.</summary>
        public Action Pressed { get; set; }

        public override void OnActivate()
        {
            Pressed?.Invoke();
        }
    }
}
