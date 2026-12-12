using UnityEngine;

namespace KeremDuzenli.XrHistoricalSite.Runtime.Core
{
    public interface ILocomotionInputReceiver
    {
        bool UseCursorForLook { get; set; }
        bool LockCursor { get; set; }
        bool UseAnalogMovement { get; set; }
        bool IsKeyboardMouseScheme { get; }

        void SetMoveInput(Vector2 moveDirection);
        void SetLookInput(Vector2 lookDelta);
        void SetJumpInput(bool isPressed);
        void SetSprintInput(bool isActive);
    }
}
