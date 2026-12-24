using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Slovercooked
{
    /// <summary>One player's buttons: a controller, half the keyboard, or everything at once when playing alone.</summary>
    public class Controls
    {
        public enum Kind { Everything, LeftKeys, RightKeys, Pad }
        public Kind kind;
        public Gamepad pad;
        bool lastWasPad;

        public Vector2 Move { get; private set; }
        public bool Press { get; private set; }
        public bool Holding { get; private set; }
        public bool Back { get; private set; }
        public bool Bag { get; private set; } // opens the inventory

        /// <summary>True while this player's controller is switched off or unplugged.</summary>
        public bool Lost => kind == Kind.Pad ? !pad.added : kind == Kind.Everything && lastWasPad && Gamepad.all.Count == 0;

        /// <summary>What to call the use button.</summary>
        public string Button
        {
            get
            {
                if (kind == Kind.RightKeys) return "Enter";
                if (kind == Kind.LeftKeys) return "Space";
                var p = kind == Kind.Pad ? pad : lastWasPad ? Gamepad.current : null;
                return p != null ? p.buttonSouth.shortDisplayName ?? p.buttonSouth.displayName : "Space";
            }
        }

        /// <summary>What to call the button that closes a cupboard.</summary>
        public string BackButton
        {
            get
            {
                if (kind == Kind.RightKeys) return "Backspace";
                var p = kind == Kind.Pad ? pad : kind == Kind.Everything && lastWasPad ? Gamepad.current : null;
                return p != null ? p.buttonEast.shortDisplayName ?? p.buttonEast.displayName : "Q";
            }
        }

        /// <summary>What to call the button that opens the inventory.</summary>
        public string BagButton
        {
            get
            {
                if (kind == Kind.RightKeys) return "/";
                var p = kind == Kind.Pad ? pad : kind == Kind.Everything && lastWasPad ? Gamepad.current : null;
                return p != null ? p.buttonNorth.shortDisplayName ?? p.buttonNorth.displayName : "Tab";
            }
        }

        public string Name => kind == Kind.Pad ? "Controller" : kind == Kind.LeftKeys ? "Keyboard: WASD and Space" : kind == Kind.RightKeys ? "Keyboard: arrows and Enter" : "";

        static Vector2 Axis(bool left, bool right, bool down, bool up) => new Vector2((right ? 1 : 0) - (left ? 1 : 0), (up ? 1 : 0) - (down ? 1 : 0));

        public void Read()
        {
            Move = Vector2.zero;
            Press = Holding = Back = Bag = false;
            var k = Keyboard.current;
            if (k != null && kind != Kind.Pad)
            {
                if (kind != Kind.RightKeys)
                {
                    Move += Axis(k.aKey.isPressed, k.dKey.isPressed, k.sKey.isPressed, k.wKey.isPressed);
                    Press |= k.spaceKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame;
                    Holding |= k.spaceKey.isPressed || k.eKey.isPressed;
                    Back |= k.qKey.wasPressedThisFrame;
                    Bag |= k.tabKey.wasPressedThisFrame;
                }
                if (kind != Kind.LeftKeys)
                {
                    Move += Axis(k.leftArrowKey.isPressed, k.rightArrowKey.isPressed, k.downArrowKey.isPressed, k.upArrowKey.isPressed);
                    Press |= k.enterKey.wasPressedThisFrame || k.rightShiftKey.wasPressedThisFrame;
                    Holding |= k.enterKey.isPressed || k.rightShiftKey.isPressed;
                    Back |= k.backspaceKey.wasPressedThisFrame;
                    Bag |= k.slashKey.wasPressedThisFrame;
                }
                if (Move != Vector2.zero || Press) lastWasPad = false;
            }
            if (kind == Kind.Pad) ReadPad(pad);
            else if (kind == Kind.Everything) foreach (var p in Gamepad.all) ReadPad(p);
            Move = Vector2.ClampMagnitude(Move, 1);
        }

        void ReadPad(Gamepad p)
        {
            if (!p.added) return;
            var m = p.leftStick.ReadValue() + p.dpad.ReadValue();
            bool press = p.buttonSouth.wasPressedThisFrame || p.buttonWest.wasPressedThisFrame;
            if (m.sqrMagnitude > .05f || press) lastWasPad = true;
            Move += m;
            Press |= press;
            Holding |= p.buttonSouth.isPressed || p.buttonWest.isPressed;
            Back |= p.buttonEast.wasPressedThisFrame;
            Bag |= p.buttonNorth.wasPressedThisFrame;
        }

        public bool Same(Controls o) => kind == o.kind && pad == o.pad;

        /// <summary>Somebody pressing their use button to join, or null.</summary>
        public static Controls Joining()
        {
            var p = Gamepad.all.FirstOrDefault(q => q.buttonSouth.wasPressedThisFrame);
            if (p != null) return new Controls { kind = Kind.Pad, pad = p };
            var k = Keyboard.current;
            if (k == null) return null;
            if (k.spaceKey.wasPressedThisFrame) return new Controls { kind = Kind.LeftKeys };
            return k.enterKey.wasPressedThisFrame ? new Controls { kind = Kind.RightKeys } : null;
        }

        public static bool PausePressed()
        {
            var k = Keyboard.current;
            return k != null && (k.pKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame) || Gamepad.all.Any(p => p.startButton.wasPressedThisFrame);
        }

        /// <summary>Escape, or the right-hand button on a controller: go back in a menu.</summary>
        public static bool BackPressed()
        {
            var k = Keyboard.current;
            return k != null && k.escapeKey.wasPressedThisFrame || Gamepad.all.Any(p => p.buttonEast.wasPressedThisFrame);
        }

        public static bool SoundPressed()
        {
            var k = Keyboard.current;
            return k != null && k.mKey.wasPressedThisFrame || Gamepad.all.Any(p => p.selectButton.wasPressedThisFrame);
        }
    }
}
