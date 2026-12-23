using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Whiskers.EditorTools
{
    // Passadas da Izzy, assadas a partir da biblioteca: o pe de apoio anda pra tras na velocidade exata do jogo (nao escorrega)
    // e a ponta do pe encosta no chao, nem flutua nem entra. Custa zero em jogo: vira clipe comum.
    public static class IzzyGaits
    {
        const string Dir = "Assets/Art/Izzy/Acoes";
        const int Frames = 40;

        sealed class Rig : IDisposable
        {
            public readonly GameObject go; public readonly Animator anim; public readonly HumanPoseHandler pose;
            public readonly Transform hips; public readonly Transform[] up = new Transform[2], knee = new Transform[2], foot = new Transform[2], toe = new Transform[2];
            public readonly float toeRest;
            public Rig()
            {
                go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(IzzyAnimSetup.ModelPath));
                go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                anim = go.GetComponentInChildren<Animator>();
                pose = new HumanPoseHandler(anim.avatar, anim.transform);
                hips = anim.GetBoneTransform(HumanBodyBones.Hips);
                for (int f = 0; f < 2; f++)
                {
                    up[f] = anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg + f); knee[f] = anim.GetBoneTransform(HumanBodyBones.LeftLowerLeg + f);
                    foot[f] = anim.GetBoneTransform(HumanBodyBones.LeftFoot + f); toe[f] = anim.GetBoneTransform(HumanBodyBones.LeftToes + f);
                }
                toeRest = toe[0].position.y;
            }
            public void Dispose() { pose.Dispose(); Object.DestroyImmediate(go); }

            /// <summary>Leva o tornozelo a um ponto girando coxa e canela, sem virar o pe. Devolve quanto faltou de perna.</summary>
            public float Leg(int f, Vector3 ankle, Quaternion rot)
            {
                Vector3 a = up[f].position, k = knee[f].position, e = foot[f].position;
                float l1 = Vector3.Distance(a, k), l2 = Vector3.Distance(k, e), d = Vector3.Distance(a, ankle), max = (l1 + l2) * 0.995f;
                var dir = (ankle - a).normalized;
                var pole = Vector3.ProjectOnPlane(k - (a + e) / 2f, dir);
                if (pole.sqrMagnitude < 1e-6f) pole = Vector3.ProjectOnPlane(Vector3.back, dir);
                float c = Mathf.Min(d, max), along = (l1 * l1 - l2 * l2 + c * c) / (2f * c);
                var bend = a + dir * along + pole.normalized * Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - along * along));
                up[f].rotation = Quaternion.FromToRotation(k - a, bend - a) * up[f].rotation;
                knee[f].rotation = Quaternion.FromToRotation(foot[f].position - knee[f].position, a + dir * c - knee[f].position) * knee[f].rotation;
                foot[f].rotation = rot;
                return Mathf.Max(0f, d - max);
            }
        }

        static AnimationClip Src(string n) => AssetDatabase.LoadAllAssetsAtPath(IzzyAnimSetup.LibraryPath).OfType<AnimationClip>().First(c => c.name == n);
        static AnimationClip Out(string n) => AssetDatabase.LoadAssetAtPath<AnimationClip>($"{Dir}/{n}.anim");

        public static AnimationClip Stroll, Walk, Run, Crouch, Idle, CrouchIdle, SitDown, Sitting, StandUp;

        [MenuItem("Whiskers/Assar Passadas Izzy")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/Art/Izzy", "Acoes");
            using var r = new Rig();
            // clipe, tronco emprestado, ciclo (s), velocidade (m/s), apoio (fracao do ciclo; 0 = o da biblioteca), quanto o quadril desce, quanto ele quica, quanto o pe sobe, tronco pra frente (graus), quanto a perna passa do apoio no ar
            Stroll = Gait(r, "Passear", "Walk_Formal_Loop", null, 0.76f, 1.4f, 0f, 0.035f, 1f, 0.8f, 0f, 1f);
            Walk = Gait(r, "Andar", "Jog_Fwd_Loop", "Walk_Formal_Loop", 0.48f, 3f, 0.36f, 0.03f, 0.4f, 0.55f, 0f, 0.35f);
            Run = Gait(r, "Correr", "Jog_Fwd_Loop", null, 0.44f, 5.5f, 0.24f, 0.02f, 0.6f, 0.9f, 6f, 0.45f);
            Crouch = Gait(r, "AndarAgachada", "Crouch_Fwd_Loop", null, 0.60f, 1.4f, 0f, 0f, 1f, 0.7f, -1f, 0.5f);
            Idle = Still(r, "Parada", "Idle_Loop", 3, 0.030f, 0.62f, false);
            CrouchIdle = Still(r, "ParadaAgachada", "Crouch_Idle_Loop", 1, 0f, 1f, true);
            SitDown = Seat(r, "Sentar", "Sitting_Enter", 0f, 1f, false);
            Sitting = Seat(r, "Sentada", "Sitting_Idle_Loop", 1f, 1f, true);
            StandUp = Seat(r, "Levantar", "Sitting_Exit", 1f, 0f, false);
            AssetDatabase.SaveAssets();
        }

        // Quadro de contato mais longo do pe (fracoes do ciclo): [comeco, duracao].
        static (float at, float span) Contact(Rig r, AnimationClip src, int f)
        {
            const int n = 120;
            var at = new Vector3[n];
            for (int i = 0; i < n; i++) { src.SampleAnimation(r.anim.gameObject, src.length * i / n); at[i] = r.toe[f].position; }
            // no chao e indo pra tras (o modelo olha pro -z): na agachada o pe volta rente ao chao, so a altura engana
            var on = at.Select((p, i) => p.y < r.toeRest + 0.02f && at[(i + 1) % n].z - at[(i + n - 1) % n].z > 0f).ToArray();
            int best = 0, start = 0;
            for (int i = 0; i < n; i++)
            {
                if (!on[i] || on[(i + n - 1) % n]) continue;
                int len = 0;
                while (len < n && on[(i + len) % n]) len++;
                if (len > best) { best = len; start = i; }
            }
            return ((float)start / n, (float)best / n);
        }

        static AnimationClip Gait(Rig r, string name, string legs, string torso, float cycle, float speed, float duty, float sink, float bob, float lift, float lean, float swing)
        {
            var src = Src(legs); var top = torso != null ? Src(torso) : null;
            var c = new[] { Contact(r, src, 0), Contact(r, src, 1) };
            float topAt = top != null ? Contact(r, top, 0).at : 0f;
            float span0 = (c[0].span + c[1].span) / 2f, d = duty > 0f ? duty : span0;
            // fase do jogo (0 = pe esquerdo encosta) -> tempo do clipe, com o apoio esticado ou encurtado
            float Time_(float p)
            {
                p = Mathf.Repeat(p, 1f);
                if (span0 >= 0.5f || d >= 0.5f) return Mathf.Repeat(c[0].at + p, 1f) * src.length;
                float half = p >= 0.5f ? 0.5f : 0f, q = p - half;
                float s = q < d ? q / d * span0 : span0 + (q - d) / (0.5f - d) * (0.5f - span0);
                return Mathf.Repeat(c[0].at + half + s, 1f) * src.length;
            }
            void At(float p) => src.SampleAnimation(r.anim.gameObject, Time_(p));

            // o clipe vira de costas pro +z do modelo: a frente e pra onde o pe volta no ar
            var hold = new float[2]; var release = new float[2]; var mid = new float[2]; var begin = new[] { 0f, Mathf.Repeat(c[1].at - c[0].at, 1f) };
            if (span0 < 0.5f && d < 0.5f) begin[1] = 0.5f;
            for (int f = 0; f < 2; f++)
            {
                At(begin[f] + 0.002f); hold[f] = r.toe[f].position.z;
                At(begin[f] + d - 0.002f); release[f] = r.toe[f].position.z;
                mid[f] = (hold[f] + release[f]) / 2f - r.hips.position.z;
            }
            float front = Mathf.Sign(hold[0] - release[0]), stride = speed * cycle * d, center = (mid[0] + mid[1]) / 2f;

            float high = 0f;
            for (int i = 0; i < Frames; i++) { At((float)i / Frames); high += r.hips.position.y / Frames; }
            var poses = new HumanPose[Frames + 1];
            float missing = 0f;
            for (int i = 0; i <= Frames; i++)
            {
                float p = (float)i / Frames;
                HumanPose upper = default;
                if (top != null) { top.SampleAnimation(r.anim.gameObject, Mathf.Repeat(topAt + p, 1f) * top.length); r.pose.GetHumanPose(ref upper); }
                At(p);
                var toe = new Vector3[2]; var rot = new Quaternion[2]; var heel = new Vector3[2];
                for (int f = 0; f < 2; f++) { toe[f] = r.toe[f].position; rot[f] = r.foot[f].rotation; heel[f] = r.foot[f].position - r.toe[f].position; }
                if (top != null)   // tronco e bracos no meio do caminho entre trote e andar elegante
                {
                    HumanPose now = default; r.pose.GetHumanPose(ref now);
                    for (int m = 0; m < now.muscles.Length; m++) if (!HumanTrait.MuscleName[m].Contains("Leg") && !HumanTrait.MuscleName[m].Contains("Foot") && !HumanTrait.MuscleName[m].Contains("Toes")) now.muscles[m] = Mathf.Lerp(now.muscles[m], upper.muscles[m], 0.6f);
                    r.pose.SetHumanPose(ref now);
                }
                if (lean < 0f) Straighten(r, -lean);
                else if (lean > 0f) { var spine = r.anim.GetBoneTransform(HumanBodyBones.Spine); spine.rotation = Quaternion.AngleAxis(lean * front, Vector3.right) * spine.rotation; }
                r.hips.position += Vector3.up * ((bob - 1f) * (r.hips.position.y - high) - sink);
                for (int f = 0; f < 2; f++)
                {
                    float q = Mathf.Repeat(p - begin[f], 1f);
                    float ahead = center + front * stride / 2f, behind = center - front * stride / 2f;
                    if (q <= d) { toe[f].z = Mathf.Lerp(ahead, behind, q / d); toe[f].y = r.toeRest; }
                    else
                    {
                        float k = (toe[f].z - release[f]) / (hold[f] - release[f]);
                        k = k > 1f ? 1f + (k - 1f) * swing : k < 0f ? k * swing : k;   // perna que passa do apoio vira espacate com a passada longa
                        toe[f].z = behind + k * (ahead - behind);
                        toe[f].y = r.toeRest + Mathf.Max(0f, toe[f].y - r.toeRest) * lift;
                    }
                    missing = Mathf.Max(missing, r.Leg(f, toe[f] + heel[f], rot[f]));
                }
                r.pose.GetHumanPose(ref poses[i]);
            }
            if (missing > 0.02f) Debug.LogWarning($"[Passadas] {name}: faltam {missing * 100f:F1} cm de perna no fim do apoio.");
            return Write(name, src, poses, cycle);
        }

        // Parada: o clipe da biblioteca, com o peso indo de um pe pro outro e os pes plantados (e mais juntos).
        static AnimationClip Still(Rig r, string name, string from, int loops, float shift, float narrow, bool straight)
        {
            var src = Src(from);
            int n = Frames * loops;
            var poses = new HumanPose[n + 1];
            src.SampleAnimation(r.anim.gameObject, 0f);
            var middle = (r.toe[0].position + r.toe[1].position) / 2f;
            var plant = new Vector3[2]; var rot = new Quaternion[2]; var heel = new Vector3[2];
            for (int f = 0; f < 2; f++)
            {
                rot[f] = r.foot[f].rotation; heel[f] = r.foot[f].position - r.toe[f].position;
                plant[f] = middle + (r.toe[f].position - middle) * narrow; plant[f].y = r.toe[f].position.y < r.toeRest + 0.03f ? r.toeRest : r.toe[f].position.y;
            }
            for (int i = 0; i <= n; i++)
            {
                float p = (float)i / n;
                src.SampleAnimation(r.anim.gameObject, Mathf.Repeat(p * loops, 1f) * src.length);
                if (straight) Straighten(r, 1f);
                if (shift > 0f)
                {
                    float s = (float)Math.Tanh(2.6 * Math.Sin(p * 2 * Math.PI)) / 0.989f;   // demora num pe, passa devagar pro outro
                    r.hips.position += new Vector3(s * shift, -0.006f * Mathf.Abs(s), 0f);
                    r.hips.rotation = Quaternion.AngleAxis(-s * 3f, Vector3.forward) * r.hips.rotation;
                    var spine = r.anim.GetBoneTransform(HumanBodyBones.Spine);
                    spine.rotation = Quaternion.AngleAxis(s * 4.5f, Vector3.forward) * spine.rotation;
                }
                for (int f = 0; f < 2; f++) r.Leg(f, plant[f] + heel[f], rot[f]);
                r.pose.GetHumanPose(ref poses[i]);
            }
            return Write(name, src, poses, src.length * loops);
        }

        // Na biblioteca ela agacha deitada pra frente e o cabelo tampa tudo: o quadril e a coluna sobem, os pes ficam.
        static void Straighten(Rig r, float k)
        {
            r.hips.rotation = Quaternion.AngleAxis(22f * k, Vector3.right) * r.hips.rotation;
            var spine = r.anim.GetBoneTransform(HumanBodyBones.Spine);
            spine.rotation = Quaternion.AngleAxis(16f * k, Vector3.right) * spine.rotation;
        }

        // Senta e levanta na altura do banco da praca: a biblioteca senta mais baixo. Os pes ficam plantados.
        static AnimationClip Seat(Rig r, string name, string from, float a, float b, bool loop)
        {
            const float raise = 0.05f;
            var src = Src(from);
            int n = loop ? Frames : Mathf.CeilToInt(src.length * 30f);
            var poses = new HumanPose[n + 1];
            var up = Src("Idle_Loop"); up.SampleAnimation(r.anim.gameObject, 0f);
            for (int i = 0; i <= n; i++)
            {
                float p = (float)i / n;
                src.SampleAnimation(r.anim.gameObject, Mathf.Min(p * src.length, src.length - 0.001f));
                var toe = new Vector3[2]; var rot = new Quaternion[2]; var heel = new Vector3[2];
                for (int f = 0; f < 2; f++) { toe[f] = r.toe[f].position; toe[f].y = Mathf.Max(toe[f].y, r.toeRest); rot[f] = r.foot[f].rotation; heel[f] = r.foot[f].position - r.toe[f].position; }
                r.hips.position += Vector3.up * raise * Mathf.SmoothStep(a, b, p);
                for (int f = 0; f < 2; f++) r.Leg(f, toe[f] + heel[f], rot[f]);
                r.pose.GetHumanPose(ref poses[i]);
                if (loop && i == 0) Debug.Log($"[Passadas] sentada: quadril y {r.hips.position.y:F3} recuo {r.hips.position.z:F3}");
            }
            var clip = Write(name, src, poses, src.length, loop);
            if (!loop) AnimationUtility.SetAnimationEvents(clip, new[] { new AnimationEvent { functionName = "AnimEvent", stringParameter = b > a ? "sentou" : "levantou", time = src.length * 0.95f, messageOptions = SendMessageOptions.DontRequireReceiver } });
            return clip;
        }

        static AnimationClip Write(string name, AnimationClip src, HumanPose[] poses, float length, bool loop = true)
        {
            var clip = Out(name);
            if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, $"{Dir}/{name}.anim"); }
            clip.ClearCurves();
            clip.frameRate = 60f;
            int n = poses.Length - 1;
            void Curve(string prop, Func<HumanPose, float> get)
            {
                var c = new AnimationCurve(poses.Select((p, i) => new Keyframe(length * i / n, get(p))).ToArray());
                for (int i = 0; i <= n; i++)
                {
                    float a = get(poses[i > 0 ? i - 1 : loop ? n - 1 : 0]), b = get(poses[i < n ? i + 1 : loop ? 1 : n]), t = (b - a) / (2f * length / n);   // emenda lisa
                    var k = c[i]; k.inTangent = k.outTangent = t; c.MoveKey(i, k);
                }
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), prop), c);
            }
            for (int i = 1; i <= n; i++) if (Quaternion.Dot(poses[i].bodyRotation, poses[i - 1].bodyRotation) < 0f) { var q = poses[i].bodyRotation; poses[i].bodyRotation = new Quaternion(-q.x, -q.y, -q.z, -q.w); }
            Curve("RootT.x", p => p.bodyPosition.x); Curve("RootT.y", p => p.bodyPosition.y); Curve("RootT.z", p => p.bodyPosition.z);
            Curve("RootQ.x", p => p.bodyRotation.x); Curve("RootQ.y", p => p.bodyRotation.y); Curve("RootQ.z", p => p.bodyRotation.z); Curve("RootQ.w", p => p.bodyRotation.w);
            for (int m = 0; m < HumanTrait.MuscleCount; m++)
            {
                int k = m; string mn = HumanTrait.MuscleName[m];
                if (m >= 55) continue;   // dedos: HandPoses cuida
                Curve(mn, p => p.muscles[k]);
            }
            var s = AnimationUtility.GetAnimationClipSettings(src);
            s.loopTime = loop; s.startTime = 0f; s.stopTime = length;
            AnimationUtility.SetAnimationClipSettings(clip, s);
            EditorUtility.SetDirty(clip);
            return clip;
        }
    }
}
