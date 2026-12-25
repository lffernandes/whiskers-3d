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
