using KalpaCustomChartMod.Features;
using KalpaCustomChartMod.Managers;
using MelonLoader;
using MelonLoader.Utils;
using UnityEngine;

[assembly: MelonInfo(typeof(KalpaCustomChartMod.Core), "KalpaCustomChartMod", "1.2.0", "화영왕")]
[assembly: MelonGame("QueseraGames", "KALPA CosmicSymphony")]

namespace KalpaCustomChartMod
{
    public class Core : MelonMod
    {
        public override void OnInitializeMelon()
        {
            string gameDir = MelonEnvironment.GameRootDirectory;
            ModConfig.Initialize(gameDir, msg => LoggerInstance.Msg(msg));
            CustomTrackRegistry.Initialize(gameDir);

            LoggerInstance.Msg($"KalpaCustomChartMod v1.2.0 ready. Custom songs folder: '{CustomTrackRegistry.HwaRoot}' ({CustomTrackRegistry.Songs.Count} song(s)), config: '{ModConfig.ConfigPath}'.");
        }

        public override void OnUpdate()
        {
            if (PlayState.IsPlaying && !ModConfig.CinemaMode && (ModConfig.EnableJudgmentBar || ModConfig.EnableKeyViewer))
            {
                if (Overlay.Begin())
                {
                    JudgmentBar.Draw(Time.time);
                    KeyViewer.Draw();
                    Overlay.End();
                }
            }
            else
            {
                Overlay.HideAll();
            }
        }
    }
}
