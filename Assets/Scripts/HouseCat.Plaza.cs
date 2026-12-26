using System.Collections;
using UnityEngine;

namespace Whiskers
{
    // O dia do gato na Praca dos Gatos: comer no pote, mordiscar o canteiro, beber na fonte e dormir na casinha ou na cama.
    // Cada ponto e de um gato por vez (Plaza). Largou no meio (a Izzy chamou, desviou): o ponto fica livre na hora.
    public partial class HouseCat
    {
        [Tooltip("Vive na praca: usa os potes, a fonte e as camas de la.")]
        public Plaza plaza;
        const float Curious = 0.45f;      // chance de fazer algo da praca em vez de passear
        const float Reached = 0.4f;       // perto o bastante pra se ajeitar no ponto

        CatPartner partner;
        CatPartner Partner => partner != null ? partner : partner = GetComponent<CatPartner>();
        StreetCat street;
        float hungryAt = -1f;
        bool settled, awake;              // settled: ja esta no ponto; awake: chamaram
        PlantSpot grazing; Shelter inside;

        /// <summary>Gato acolhido passa a viver aqui (ou deixa de viver).</summary>
        public void Live(bool on, Plaza where)
        {
            StopAllCoroutines(); Drop();
            plaza = where;
            if (where != null) { ringCenter = where.transform.position; ringInner = where.ringInner; ringOuter = where.ringOuter; }
            enabled = on;
            if (on && started && !held) StartCoroutine(Life());   // na primeira vez quem comeca e o Start
        }

        /// <summary>Quem esta no abrigo sai.</summary>
        public void Wake() => awake = true;

        /// <summary>Solta o que estava usando.</summary>
        void Drop()
        {
            if (body != null && settled) { body.held = false; body.perched = false; }
            settled = false;
            if (grazing != null && grazing.User == (Object)this) grazing.User = null;
            grazing = null;
            if (inside != null && inside.guest == this) inside.guest = null;
            inside = null;
            if (plaza != null) plaza.Leave(this);
        }

        IEnumerator Errand()
        {
            if (hungryAt < 0f) hungryAt = Time.time + Random.Range(10f, 60f);
            bool hungry = Time.time >= hungryAt;
            bool night = GameTime.Instance != null && GameTime.Instance.Current == GameTime.Period.Noite;
            int first = night && Random.value < 0.5f ? 3 : Random.Range(0, 4);
            for (int i = 0; i < 4; i++)
            {
                switch ((first + i) % 4)
                {
                    case 0:
                        var bowl = hungry ? plaza.Any(System.Array.FindAll(plaza.bowls, b => !b.Empty)) : null;
                        if (bowl != null && plaza.Take(bowl, this)) { yield return EatAt(bowl); Drop(); yield break; }
                        break;
                    case 1:
                        var plant = hungry ? RipePlant() : null;
                        if (plant != null && plaza.Take(plant, this)) { yield return Graze(plant); Drop(); yield break; }
                        break;
                    case 2:
                        var sip = plaza.Any(plaza.sips);
                        if (sip != null && plaza.Take(sip, this)) { yield return DrinkAt(sip); Drop(); yield break; }
                        break;
                    default:
                        street ??= GetComponent<StreetCat>();
                        var home = street != null ? plaza.Of(street) : null;
                        if (home != null) { if (plaza.Take(home, this)) yield return Nest(home, Random.Range(25f, night ? 80f : 50f)); }
                        else if (plaza.Any(plaza.naps) is { } nap && plaza.Take(nap, this)) yield return Nap(nap);
                        Drop();
                        yield break;
                }
            }
        }

        PlantSpot RipePlant()
        {
            if (Garden.Instance == null) return null;
            var all = new System.Collections.Generic.List<PlantSpot>();
            foreach (var b in Garden.Instance.beds) if (Plaza.Near(b.transform.position)) foreach (var s in b.spots) if (s.Ripe && s.User == null) all.Add(s);
            return plaza.Any(all);
        }

        // ---- ir ate la ----
        // Pelos vaos entre os canteiros, nunca por cima deles nem da fonte. Devolve em "arrived" se chegou.
        bool arrived;
        IEnumerator Go(Vector3 goal, float pace = 0f)
        {
            if (pace <= 0f) pace = speed;
            var c = plaza.transform.position;
            foreach (var w in Plaza.Route(c, plaza.fountain, transform.position, goal))
            {
                var out_ = w - c; out_.y = 0f;
                var p = CatBody.Free(w) ? w : w + out_.normalized * 0.55f;   // a bacia ou a placa no caminho: passa por fora
                yield return WalkTo(p, pace, 0.35f, 9f, false);
            }
            yield return WalkTo(goal, pace, 0.12f, 16f, false);
            var gap = goal - transform.position; gap.y = 0f;
            arrived = gap.magnitude < Reached;
        }

        // Os ultimos centimetros: encosta no ponto exato e vira pra ele, sem ninguem empurrar.
        IEnumerator Settle(Vector3 at, Vector3 dir)
        {
            settled = true; body.held = true;
            yield return Partner.Glide(at, 0.4f, 0.02f, 2.5f);
            for (float t = 0f; t < 1.4f && body.Face(dir) > 4f; t += Time.deltaTime) yield return null;
        }

        IEnumerator Rise() { Pose(-1); yield return new WaitForSeconds(0.45f); }

        // ---- comer, beber, mordiscar ----
        IEnumerator EatAt(FoodBowl bowl)
        {
            yield return Go(bowl.cat.position);
            if (!arrived || bowl.Empty) yield break;
            yield return Settle(bowl.cat.position, bowl.cat.forward);
            Pose(7);
            Sound.Play("fareja", 0.4f, this);
            yield return new WaitForSeconds(Random.Range(1f, 1.6f));
            var food = bowl.Food;
            if (!bowl.Eat()) { yield return Rise(); yield break; }   // a porcao sai aqui, uma vez so
            hungryAt = Time.time + plaza.mealEvery * Random.Range(0.8f, 1.3f);
            Pose(8);
            Sound.Play(food.id == "sache" ? "mastiga_umido" : "mastiga_seco", 0.5f, this);
            yield return new WaitForSeconds(Random.Range(4f, 5.5f));
            yield return Rise();
            Partner.Hearts(1);
        }

        IEnumerator DrinkAt(Transform sip)
        {
            yield return Go(sip.position);
            if (!arrived) yield break;
            yield return Settle(sip.position, sip.forward);
            for (int k = Random.Range(2, 4); k > 0; k--)
            {
                Pose(8);
                Sound.Play("lambe", 0.25f, this, gap: 1f);
                yield return new WaitForSeconds(Random.Range(1.8f, 3f));
                Pose(0);   // levanta a cabeca e olha em volta
                var look = transform.position + transform.forward * 2f + transform.right * Random.Range(-1.2f, 1.2f) + Vector3.up * 0.6f;
                for (float t = Random.Range(0.8f, 1.5f); t > 0f; t -= Time.deltaTime) { body.LookAt(look); yield return null; }
            }
            yield return Rise();
        }

        IEnumerator Graze(PlantSpot plant)
        {
            var bed = plant.Bed; var c = plaza.transform.position;
            float side = Vector3.Dot(bed.forward, plant.transform.position - c) > 0f ? 1f : -1f;   // por fora do anel primeiro: la sobra lugar
            Vector3 At(float s) { var p = plant.transform.position + bed.forward * (s * plant.graze); p.y = transform.position.y; return p; }
            var at = CatBody.Free(At(side)) ? At(side) : At(-side);
            yield return Go(at);
            if (!arrived || !plant.Ripe || plant.User != null) yield break;   // colheram ou outro chegou antes
            plant.User = this; grazing = plant;
            yield return Settle(at, plant.transform.position - at);
            if (!plant.Bite()) yield break;
            hungryAt = Time.time + plaza.mealEvery * Random.Range(0.8f, 1.3f);
            Sound.Play("mastiga_umido", 0.35f, this);
            Pose(0);
            var tip = plant.transform.position + Vector3.up * 0.16f;
            float secs = Random.Range(4f, 5.5f);
            for (float t = 0f; t < secs; t += Time.deltaTime)   // puxa a folha de lado, mastiga, volta
            {
                body.LookAt(tip + transform.right * (0.07f * Mathf.Sin(t * 2.1f)) + Vector3.up * (0.06f * Mathf.Sin(t * 5.2f)));
                yield return null;
            }
            plant.User = null; grazing = null;
            yield return Rise();
            Partner.Hearts(1);
        }

        // ---- descansar ----
        IEnumerator Nap(Transform bed)
        {
            yield return Go(plaza.way.position);   // entre o pote e o poste nao passa: vem pela frente dos abrigos
            yield return Go(bed.position);
            if (!arrived) yield break;
            yield return Settle(bed.position, bed.forward);
            yield return Hold(2, Random.Range(restSeconds.x * 3f, restSeconds.y * 3f));
            yield return Rise();
        }

        /// <summary>Entra na casinha, vira pra porta, dorme e sai. here: ja esta la dentro.</summary>
        internal IEnumerator Nest(Shelter s, float seconds, bool here = false)
        {
            if (!here)
            {
                yield return Go(plaza.way.position);
                yield return WalkTo(s.door.position, speed, 0.12f, 9f, false);
                var gap = s.door.position - transform.position; gap.y = 0f;
                if (gap.magnitude > Reached) yield break;
            }
            settled = true; body.held = body.perched = true;   // la dentro ninguem puxa conversa: a Izzy chama pela porta
            inside = s; s.guest = this; awake = false;
            yield return Partner.Glide(s.bed.position, 0.45f, 0.03f, 4f);
            for (float t = 0f; t < 2f && body.Face(s.transform.forward, 110f) > 4f; t += Time.deltaTime) yield return null;
            Pose(2);
            for (float t = 0f; t < seconds && !awake; t += Time.deltaTime) yield return null;
            yield return Rise();
            yield return Partner.Glide(s.door.position, 0.5f, 0.05f, 4f);
        }

        Shelter first;
        /// <summary>Acabou de ser acolhido: ja esta na casinha e descansa nela antes de sair pra praca.</summary>
        internal void Welcome(Shelter s) { first = s; if (started && !held) { StopAllCoroutines(); Drop(); StartCoroutine(Life()); } }

        /// <summary>Vem ate este ponto, saindo do abrigo se for o caso (adocao).</summary>
        internal IEnumerator Come(Vector3 goal, float pace)
        {
            var from = inside;
            StopAllCoroutines(); held = true;
            if (bug != null) bug.Leave();
            Upright();
            if (from != null) { Pose(-1); yield return Partner.Glide(from.door.position, 0.6f, 0.05f, 4f); }
            Drop();
            yield return Go(goal, pace);
        }
    }
}
