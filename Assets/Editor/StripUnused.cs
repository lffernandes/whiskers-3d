using System.Collections.Generic;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace Whiskers.EditorTools
{
    // O pacote de IA do editor (com.unity.ai.inference) guarda shaders em Resources, e a Unity poe tudo de Resources no jogo.
    // O jogo nao usa nenhum: saem do build, o pacote continua no editor.
    class StripUnused : IPreprocessShaders, IPreprocessComputeShaders
    {
        public int callbackOrder => 0;
        static bool Unused(Object shader) => UnityEditor.AssetDatabase.GetAssetPath(shader).StartsWith("Packages/com.unity.ai.");

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data) { if (Unused(shader)) data.Clear(); }
        public void OnProcessComputeShader(ComputeShader shader, string kernel, IList<ShaderCompilerData> data) { if (Unused(shader)) data.Clear(); }
    }
}
