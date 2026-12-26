using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace Whiskers.EditorTools
{
    // Mixer (cinco grupos com volume exposto) e importacao dos sons. Resumo em docs/audio.md.
    public class SoundSetup : AssetPostprocessor
    {
        const string MixerPath = "Assets/Audio/Resources/Mixer.mixer";

        [MenuItem("Whiskers/Audio/Criar mixer")]
        public static void CreateMixer()
        {
            if (AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath) != null) { Debug.Log("[Som] mixer ja existe"); return; }
            // a Unity nao tem API publica pra criar mixer: usa a mesma classe interna da janela Audio Mixer
            const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
            var asm = typeof(AudioImporter).Assembly;
            Type C = asm.GetType("UnityEditor.Audio.AudioMixerController"), P = asm.GetType("UnityEditor.Audio.AudioGroupParameterPath");
            object Call(object o, string m, params object[] a) => o.GetType().GetMethods(all).First(x => x.Name == m && x.GetParameters().Length == a.Length).Invoke(o, a);
            var mixer = C.GetMethod("CreateMixerControllerAtPath", all).Invoke(null, new object[] { MixerPath });
            var master = C.GetProperty("masterGroup", all).GetValue(mixer);
            void Expose(object group, string name)
            {
                var guid = Call(group, "GetGUIDForVolume");
                Call(mixer, "AddExposedParameter", Activator.CreateInstance(P, group, guid));
                var prop = C.GetProperty("exposedParameters", all);
                var list = (Array)prop.GetValue(mixer);
                for (int i = 0; i < list.Length; i++)
                {
                    var e = list.GetValue(i);
                    if (!e.GetType().GetField("guid", all).GetValue(e).Equals(guid)) continue;
                    e.GetType().GetField("name", all).SetValue(e, name);
                    list.SetValue(e, i);
                }
                prop.SetValue(mixer, list);
            }
            Expose(master, "Geral");
            foreach (var g in Enum.GetNames(typeof(Sound.Group)))
            {
                var group = Call(mixer, "CreateNewGroup", g, false);
                Call(mixer, "AddChildToParent", group, master);
                Expose(group, g);
            }
            EditorUtility.SetDirty((UnityEngine.Object)mixer);
            AssetDatabase.SaveAssets();
            Debug.Log("[Som] mixer criado");
        }

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Audio/Resources/")) return;
            var a = (AudioImporter)assetImporter;
            bool music = assetPath.Contains("/Musica/"), bed = assetPath.Contains("/Sfx/amb_");
            a.forceToMono = false;   // os efeitos ja vem em mono; converter aqui normalizaria o volume de cada um
            a.loadInBackground = music || bed;
            var s = a.defaultSampleSettings;
            // musica: 1 min em PCM seriam 11 MB por faixa; os toques curtos ficam prontos na memoria pra sair na hora
            s.loadType = music ? AudioClipLoadType.Streaming : bed ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = music || bed ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            s.quality = 0.7f;
            s.preloadAudioData = true;
            a.defaultSampleSettings = s;
        }
    }
}
