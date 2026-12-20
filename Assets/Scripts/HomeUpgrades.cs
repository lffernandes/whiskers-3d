using UnityEngine;

namespace Whiskers
{
    // Casa da Izzy evolui com a prosperidade (GDD 4.1.3): cada gato devolvido ao dono liga o proximo enfeite.
    public class HomeUpgrades : MonoBehaviour
    {
        public GameObject[] stages;     // em ordem: jardim, varal de luzinhas, varanda...
        public static HomeUpgrades Instance { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic() => Instance = null;   // Play rapido: sem restos do Play anterior

        // shortcut: nivel vive so na sessao (o jogo ainda nao tem save), persistir junto com o save quando ele existir.
        public int Level { get; private set; }

        void Awake()
        {
            Instance = this;
            foreach (var s in stages) if (s != null) s.SetActive(false);
        }

        public void Grow()
        {
            if (Level >= stages.Length) return;
            stages[Level++].SetActive(true);
        }
    }
}
