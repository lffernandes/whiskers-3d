using System;
using System.IO;
using UnityEngine;

namespace Whiskers
{
    // Unico lugar que toca em arquivo (jogo salvo, opcoes, fotos). Num console, so esta classe muda: la o armazenamento e do sistema dele.
    // Nenhum metodo lanca erro de disco: quem chama recebe falso ou nulo e o motivo vai pro log.
    public static class Disk
    {
        static string PathOf(string name) => Path.Combine(Application.persistentDataPath, name);

#if UNITY_STANDALONE_WIN
        // O jogo mudou de nome em 25/12/2026 (DefaultCompany/whiskers-3d -> lz_fernandes/Whiskers: a Unity troca o ponto por _) e a pasta mudou junto.
        // Copia uma vez so; a pasta antiga fica intacta. Antes de tudo: as opcoes sao lidas logo no comeco.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void MoveIn() => MoveIn(Path.Combine(Application.persistentDataPath, "..", "..", "DefaultCompany", "whiskers-3d"), Application.persistentDataPath);
#endif
        /// <summary>Traz jogo salvo, opcoes e fotos de "old" se em "to" ainda nao ha nenhum.</summary>
        public static bool MoveIn(string old, string to)
        {
            if (!Directory.Exists(old) || File.Exists(Path.Combine(to, "save.json")) || File.Exists(Path.Combine(to, "settings.json"))) return false;
            return Try("mudanca de pasta", _ =>
            {
                Directory.CreateDirectory(to);
                string photos = Path.Combine(old, "Photos");
                if (Directory.Exists(photos))
                {
                    Directory.CreateDirectory(Path.Combine(to, "Photos"));
                    foreach (var f in Directory.GetFiles(photos)) File.Copy(f, Path.Combine(to, "Photos", Path.GetFileName(f)), true);
                }
                // o jogo salvo e as opcoes por ultimo: se algo falhar no meio, a proxima abertura tenta de novo
                foreach (var n in new[] { "save.json.bak", "save.json", "settings.json" })
                    if (File.Exists(Path.Combine(old, n))) File.Copy(Path.Combine(old, n), Path.Combine(to, n), true);
            }, to);
        }

        public static bool Exists(string name) => File.Exists(PathOf(name));
        public static string Read(string name) { string s = null; Try(name, p => { if (File.Exists(p)) s = File.ReadAllText(p); }); return s; }
        public static byte[] ReadBytes(string name) { byte[] b = null; Try(name, p => { if (File.Exists(p)) b = File.ReadAllBytes(p); }); return b; }
        public static bool Delete(string name) => Try(name, File.Delete);
        public static bool Rename(string name, string to) => Try(name, p => File.Move(p, PathOf(to)));

        /// <summary>Grava ao lado e troca: queda no meio da escrita nao perde o arquivo anterior. "backup": onde fica o anterior.</summary>
        public static bool Write(string name, string text, string backup = null) => Try(name, p =>
        {
            string tmp = p + ".tmp";
            File.WriteAllText(tmp, text);
            if (File.Exists(p)) File.Replace(tmp, p, backup != null ? PathOf(backup) : null);
            else File.Move(tmp, p);
        });

        /// <summary>Gravador pra usar fora da thread do jogo: o caminho sai daqui, a escrita acontece la.</summary>
        public static Func<byte[], bool> Writer(string name)
        {
            string path = PathOf(name);   // persistentDataPath so pode ser lido na thread principal
            return bytes => Try(name, _ => { Directory.CreateDirectory(Path.GetDirectoryName(path)); File.WriteAllBytes(path, bytes); }, path);
        }

        static bool Try(string name, Action<string> file, string path = null)
        {
            try { file(path ?? PathOf(name)); return true; }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Debug.LogError($"[Disk] {name}: {e.Message}"); return false; }
        }
    }
}
