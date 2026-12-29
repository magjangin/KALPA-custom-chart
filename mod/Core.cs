using KalpaCustomChartMod.Features;
using KalpaCustomChartMod.Managers;
using MelonLoader;
using MelonLoader.Utils;
using UnityEngine;

[assembly: MelonInfo(typeof(KalpaCustomChartMod.Core), "KalpaCustomChartMod", "1.5.0", "화영왕")]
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
            CustomNoteSkin.Initialize(gameDir);

            LoggerInstance.Msg($"KalpaCustomChartMod v1.5.0 ready. Custom songs folder: '{CustomTrackRegistry.HwaRoot}' ({CustomTrackRegistry.Songs.Count} song(s)), config: '{ModConfig.ConfigPath}'.");
        }

        public override void OnUpdate()
        {
            CustomMarathon.Update(Time.time);

            bool drawPlay = PlayState.IsPlaying && !ModConfig.CinemaMode && (ModConfig.EnableJudgmentBar || ModConfig.EnableKeyViewer) && !PlayState.IsPaused;
            bool drawNotice = PlayState.IsPlaying && !PlayState.IsPaused && SoundSettingsNotice.IsVisible(Time.time);
            bool drawMarathon = CustomMarathon.IsShowingResultBanner;

            if (drawPlay || drawNotice || drawMarathon)
            {
                if (Overlay.Begin())
                {
                    if (drawPlay)
                    {
                        JudgmentBar.Draw(Time.time);
                        KeyViewer.Draw();
                    }
                    if (drawNotice)
                        SoundSettingsNotice.Draw(Time.time);
                    if (drawMarathon)
                        CustomMarathon.Draw(Time.time);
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
