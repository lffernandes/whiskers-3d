using System;
using UnityEngine;

namespace Whiskers
{
    // Recebe os eventos dos clipes (funcao AnimEvent) no objeto do Animator e repassa pra quem conduz a acao.
    public class AnimRelay : MonoBehaviour
    {
        public event Action<string> Fired;
        void AnimEvent(string e) => Fired?.Invoke(e);
    }
}
