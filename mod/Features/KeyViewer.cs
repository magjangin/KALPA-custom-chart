using System;
using KalpaCustomChartMod.Managers;
using MelonLoader;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KalpaCustomChartMod.Features
{
    /// <summary>
    /// Real-time 4K / 5K KeyViewer drawn on the uGUI Overlay.
    /// Reads key labels from ControlIngameNotePanelLogic.PlayerInput when available, falling back to default lane keys.
    /// </summary>
    public static class KeyViewer
    {
        private static readonly string[] Default4K = { "D", "F", "J", "K" };
        private static readonly string[] Default5K = { "D", "F", "SPC", "J", "K" };
        private static readonly string[] ActionNames4K = { "4K_1", "4K_2", "4K_3", "4K_4" };
        private static readonly string[] ActionNames5K = { "5K_1", "5K_2", "5K_3", "5K_4", "5K_5" };
        private static readonly string[] AltActionNames = { "Lane0", "Lane1", "Lane2", "Lane3", "Lane4" };
        private static readonly string[] Labels = new string[8];
        private static bool _bound;
        private static int _boundLanes;
        private static int _bindAttempts;
        private static int _frame;

        private static readonly Color BorderUp = Overlay.Rgba(1f, 1f, 1f, 0.35f);
        private static readonly Color BorderDown = Overlay.Rgba(1f, 1f, 1f, 0.95f);
        private static readonly Color TextUp = Overlay.Rgba(1f, 1f, 1f, 0.9f);
        private static readonly Color TextDown = Overlay.Rgba(0.05f, 0.05f, 0.05f, 1f);

        public static void ResetBindings()
        {
            _bound = false;
            _boundLanes = 0;
            _bindAttempts = 0;
            _frame = 0;
            Array.Clear(Labels, 0, Labels.Length);
        }

        public static void Draw()
        {
            if (!ModConfig.EnableKeyViewer || !PlayState.IsPlaying)
                return;

            int lanes = Math.Clamp(PlayState.LaneCount, 4, 5);
            if (_boundLanes != lanes)
                ResetBindings();
            if (!_bound && _frame++ % 10 == 0)
                TryBindLabels(lanes);

            const float size = 44f, gap = 6f;
            float total = lanes * size + (lanes - 1) * gap;
            float x0 = (Overlay.ScreenWidth - total) / 2f;
            float y = Overlay.ScreenHeight - 56f - size;

            Color normalColor = Overlay.FromConfig(ModConfig.KeyViewerNormalColor);
            Color pressedColor = Overlay.FromConfig(ModConfig.KeyViewerPressedColor);
            Color gatePressedColor = Overlay.FromConfig(ModConfig.KeyViewerGatePressedColor);

            for (int i = 0; i < lanes; i++)
            {
                var box = new Box(x0 + i * (size + gap), y, size, size);
                bool pressed = PlayState.LanePressed[i];
                bool isCenter5K = lanes == 5 && i == 2;
                Color down = isCenter5K ? gatePressedColor : pressedColor;

                Overlay.Rect(box, pressed ? down : normalColor);
                DrawBorder(box, pressed ? BorderDown : BorderUp);

                string label = !string.IsNullOrEmpty(Labels[i])
                    ? Labels[i]
                    : (lanes == 4 ? Default4K[i] : Default5K[i]);
                Overlay.Label(box, label, pressed ? TextDown : TextUp, 15, TextAnchor.MiddleCenter, outline: false);
            }
        }

        private static void TryBindLabels(int lanes)
        {
            _boundLanes = lanes;
            try
            {
                var playerInput = PlayState.ActivePanelLogic?.PlayerInput;
                var asset = playerInput?.actions;
                if (asset != null)
                {
                    string[] candidateNames = lanes == 4 ? ActionNames4K : ActionNames5K;

                    int found = 0;
                    for (int i = 0; i < lanes && i < candidateNames.Length && i < AltActionNames.Length && i < Labels.Length; i++)
                    {
                        InputAction act = asset.FindAction(candidateNames[i], false) ?? asset.FindAction(AltActionNames[i], false);
                        if (act != null)
                        {
                            string disp = InputActionRebindingExtensions.GetBindingDisplayString(act, (InputBinding.DisplayStringOptions)0, null);
                            if (!string.IsNullOrWhiteSpace(disp))
                            {
                                Labels[i] = KeyLabel.Shorten(disp);
                                found++;
                            }
                        }
                    }

                    if (found == lanes)
                    {
                        _bound = true;
                        if (ModConfig.DebugLog)
                            MelonLogger.Msg($"[KeyViewer] Bound {lanes}K labels: {string.Join(" ", Labels, 0, lanes)}");
                        return;
                    }
                }

                if (++_bindAttempts < 12) return;
                ApplyDefaultLabels(lanes);
                _bound = true;
            }
            catch
            {
                ApplyDefaultLabels(lanes);
                _bound = true;
            }
        }

        private static void ApplyDefaultLabels(int lanes)
        {
            string[] defaults = lanes == 4 ? Default4K : Default5K;
            for (int i = 0; i < defaults.Length && i < Labels.Length; i++)
                if (string.IsNullOrEmpty(Labels[i])) Labels[i] = defaults[i];
        }

        private static void DrawBorder(Box b, Color c)
        {
            Overlay.Rect(new Box(b.X, b.Y, b.W, 1.5f), c);
            Overlay.Rect(new Box(b.X, b.YMax - 1.5f, b.W, 1.5f), c);
            Overlay.Rect(new Box(b.X, b.Y, 1.5f, b.H), c);
            Overlay.Rect(new Box(b.XMax - 1.5f, b.Y, 1.5f, b.H), c);
        }
    }
}
