using KalpaCustomChartMod.Features;
using KalpaCustomChartMod.Managers;
using MelonLoader;
using MelonLoader.Utils;
using UnityEngine;

[assembly: MelonInfo(typeof(KalpaCustomChartMod.Core), "KalpaCustomChartMod", KalpaCustomChartMod.Core.Version, "화영왕")]
[assembly: HarmonyDontPatchAll] // HookInstaller가 하나씩 건다
[assembly: MelonGame("QueseraGames", "KALPA CosmicSymphony")]

namespace KalpaCustomChartMod
{
    public class Core : MelonMod
    {
        internal const string Version = "1.8.3"; // csproj의 Version과 같아야 한다(시험이 확인)

        private bool _ready;

        public override void OnInitializeMelon()
        {
            _ready = HookInstaller.InstallAll(HarmonyInstance);
            if (!_ready) return;

            string gameDir = MelonEnvironment.GameRootDirectory;
            ModConfig.Initialize(gameDir, msg => LoggerInstance.Msg(msg));
            CustomTrackRegistry.Initialize(gameDir);
            CustomNoteSkin.Initialize(gameDir);

            LoggerInstance.Msg($"KalpaCustomChartMod v{Version} ready. Custom songs folder: '{CustomTrackRegistry.HwaRoot}' ({CustomTrackRegistry.Songs.Count} song(s)), config: '{ModConfig.ConfigPath}'.");
            if (ModConfig.SmokeTest) SmokeTest.Begin(HarmonyInstance);
        }

        public override void OnUpdate()
        {
            if (!_ready) return;
            if (ModConfig.SmokeTest) SmokeTest.Update();
            CustomMarathon.Update(Time.time);

            bool drawPlay = PlayState.IsPlaying && (ModConfig.EnableJudgmentBar || ModConfig.EnableKeyViewer) && !PlayState.IsPaused;
            bool drawMarathon = CustomMarathon.IsShowingResultBanner;

            if (drawPlay || drawMarathon)
            {
                if (Overlay.Begin())
                {
                    try
                    {
                        if (drawPlay)
                        {
                            JudgmentBar.Draw(Time.time);
                            KeyViewer.Draw();
                        }
                        if (drawMarathon)
                            CustomMarathon.Draw(Time.time);
                    }
                    finally
                    {
                        Overlay.End();
                    }
                }
            }
            else
            {
                Overlay.HideAll();
            }
        }
    }
}
