using System;
using UnityEngine;

namespace Whiskers
{
    // Preferencias do jogador (GDD §10.2 item 4, §15.1 Configuracoes): valem pra todos os jogos salvos, fora do save.json.
    [Serializable]
    public class PrefsData
    {
        public int uiScale = 100, subtitleScale = 100;      // 100, 125, 150
        public int subtitleBack = 2;                        // 0 = leve, 1 = medio, 2 = cheio
        public bool speakerName = true, autoAdvance, highContrast;
        public int textSpeed = 1;                           // indice em Prefs.CharsPerSecond
        public int sensitivity = 100;                       // % da camera
        public bool invertY, cameraSway = true, reduceMotion, hintsAlways;
        public bool runToggle, crouchToggle, careToggle;    // alternar em vez de segurar
        public bool glow = true, softFocus = true;          // halo nas luzes; fundo desfocado em foto, conversa e entrega
        public int trail = 2;                               // pegadas da missao: 0 = desligadas, 1 = curtas, 2 = completas
        public int volume = 100, music = 100, effects = 100, ambience = 100, ui = 100, voice = 100;
        public int sound;                                   // 0 = de antes de as vozes terem volume proprio
        public bool welcomed;                               // ja viu as opcoes da primeira vez
        public bool fullscreen = true, vsync = true;
        public string bindings = "";
    }

    public static class Prefs
    {
        public static readonly float[] CharsPerSecond = { 25f, 45f, 90f, 0f };   // 0 = tudo de uma vez
        const string FileName = "settings.json";
        static PrefsData now;
        public static PrefsData Now => now ??= Load();
        /// <summary>Alguma opcao mudou.</summary>
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { now = null; Changed = null; }

        static PrefsData Load()
        {
            try { if (Disk.Read(FileName) is { } text && JsonUtility.FromJson<PrefsData>(text) is { } d) return Clamp(d); }
            catch (ArgumentException e) { Debug.LogWarning($"[Prefs] {e.Message}"); }
            return Clamp(new PrefsData());
        }

        /// <summary>Arquivo mexido a mao nao pode deixar a tela ilegivel.</summary>
        public static PrefsData Clamp(PrefsData d)
        {
            d.uiScale = Mathf.Clamp(d.uiScale, 100, 150); d.subtitleScale = Mathf.Clamp(d.subtitleScale, 100, 150);
            d.subtitleBack = Mathf.Clamp(d.subtitleBack, 0, 2); d.trail = Mathf.Clamp(d.trail, 0, 2); d.textSpeed = Mathf.Clamp(d.textSpeed, 0, CharsPerSecond.Length - 1);
            d.sensitivity = Mathf.Clamp(d.sensitivity, 25, 200); d.volume = Mathf.Clamp(d.volume, 0, 100);
            if (d.sound == 0) { d.voice = d.effects; d.sound = 1; }   // antes, Efeitos valia pros gatos: quem abaixou continua com eles baixos
            d.ui = Mathf.Clamp(d.ui, 0, 100); d.voice = Mathf.Clamp(d.voice, 0, 100);
            d.music = Mathf.Clamp(d.music, 0, 100); d.effects = Mathf.Clamp(d.effects, 0, 100); d.ambience = Mathf.Clamp(d.ambience, 0, 100);
            return d;
        }

        /// <summary>Tudo no padrao, menos as teclas (que tem o proprio botao).</summary>
        public static void Restore() { now = Clamp(new PrefsData { bindings = Now.bindings, welcomed = Now.welcomed }); Save(); }

        public static void Save()
        {
            Disk.Write(FileName, JsonUtility.ToJson(Now, true));
            Apply();
            Changed?.Invoke();
        }

        /// <summary>Ritmo dos quadros. "idle": atras de outra janela, gasta pouco (com a sincronizacao ligada o limite de quadros nao vale).</summary>
        public static void Pace(bool idle)
        {
            Application.targetFrameRate = idle ? 30 : -1;
            if (!Application.isEditor && !Application.isConsolePlatform) QualitySettings.vSyncCount = Now.vsync && !idle ? 1 : 0;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Apply()
        {
            Pace(false);
            if (!Application.isEditor && !Application.isConsolePlatform)
            {
                var mode = Now.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
                if (Screen.fullScreenMode != mode)
                {
                    var full = Screen.currentResolution;
                    if (Now.fullscreen) Screen.SetResolution(full.width, full.height, mode); else Screen.SetResolution(full.width * 3 / 4, full.height * 3 / 4, mode);
                }
            }
        }
    }
}
