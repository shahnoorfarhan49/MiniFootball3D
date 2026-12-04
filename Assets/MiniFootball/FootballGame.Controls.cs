using UnityEngine;

namespace MiniFootball
{
    public sealed partial class FootballGame
    {
        bool editPad;
        int listening = -1, captureFrame;
        string controlMessage = "";
        static readonly string[] AssistLabels = { "Manual", "Semi", "Assisted" };

        void OpenControls()
        {
            listening = -1;
            controlMessage = "";
            page = ScreenPage.Controls;
        }

        void UpdateControls()
        {
            if (listening < 0)
            {
                if (FootballControls.Pressed(FootballButton.Pause)) page = ScreenPage.Settings;
                return;
            }
            if (editPad && !FootballControls.PadConnected)
            {
                listening = -1;
                controlMessage = "Controller disconnected. Connect a controller to change its bindings.";
                return;
            }
            if (Time.frameCount == captureFrame || !FootballControls.Capture((FootballButton)listening, editPad, out int swapped)) return;
            controlMessage = FootballControls.Names[listening] + (swapped < 0 ? " updated." : " swapped with " + FootballControls.Names[swapped] + ".");
            listening = -1;
        }

        void ControlsPanel()
        {
            Label(R(60, 14, 580, 68), "Controls", title);
            if (Button(R(698, 24, 194, 44), "Keyboard", !editPad)) { editPad = false; listening = -1; controlMessage = ""; }
            if (Button(R(903, 24, 305, 44), FootballControls.PadConnected ? "Gamepad · connected" : "Gamepad · disconnected", editPad))
                { editPad = true; listening = -1; controlMessage = ""; }
            Fill(R(60, 87, 1150, 375), PanelColor);
            int count = FootballControls.ActionCount(editPad);
            int rows = (count + 1) / 2;
            for (int i = 0; i < count; i++)
            {
                float x = 83 + (i / rows) * 569, y = 101 + (i % rows) * 44;
                Label(R(x, y, 256, 37), FootballControls.Names[i], normal);
                string binding = listening == i ? "Listening…" : FootballControls.BindingName((FootballButton)i, editPad);
                if (Button(R(x + 257, y, 271, 37), binding, listening == i, !editPad || FootballControls.PadConnected))
                {
                    listening = i;
                    captureFrame = Time.frameCount;
                    controlMessage = editPad ? "Press a gamepad button to assign it." : "Press a keyboard key to assign it.";
                }
            }
            if (editPad) Label(R(84, 392, 1100, 44), "Left stick moves and aims. Stick pressure sets movement speed.", normal, Muted);
            int dz = FootballControls.DeadzonePercent;
            Label(R(82, 477, 242, 44), "Stick deadzone", normal);
            if (Button(R(315, 479, 66, 39), "−", false, dz > 0)) FootballControls.SetOptions(dz - 5, FootballControls.AssistanceLevel);
            Label(R(390, 479, 76, 39), FootballControls.DeadzonePercent + "%", normal, Text, TextAnchor.MiddleCenter);
            if (Button(R(474, 479, 66, 39), "+", false, dz < 35)) FootballControls.SetOptions(dz + 5, FootballControls.AssistanceLevel);
            Label(R(650, 477, 177, 44), "Pass assist", normal);
            for (int i = 0; i < AssistLabels.Length; i++)
                if (Button(R(818 + 126 * i, 479, 117, 39), AssistLabels[i], i == FootballControls.AssistanceLevel))
                    FootballControls.SetOptions(FootballControls.DeadzonePercent, i);
            Label(R(83, 540, 1104, 60), controlMessage.Length > 0 ? controlMessage :
                "Choose a binding to change it. Assigning an occupied button swaps the two actions.", normal, Muted);
            if (Button(R(61, 623, 345, 50), editPad ? "Restore gamepad defaults" : "Restore keyboard defaults"))
            {
                FootballControls.RestoreBindings(editPad);
                listening = -1;
                controlMessage = "Default bindings restored.";
            }
            if (listening >= 0 && Button(R(428, 623, 300, 50), "Cancel binding")) { listening = -1; controlMessage = ""; }
            if (Button(R(903, 623, 306, 50), "Back to settings", true)) { listening = -1; page = ScreenPage.Settings; }
        }
    }
}
