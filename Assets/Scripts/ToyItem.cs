using UnityEngine;

namespace Whiskers
{
    // Brinquedo fora da mochila. O item continua sendo o do Inventory, so que reservado ("em uso"); este objeto e a forma
    // dele no mundo. Volta pra mochila uma vez so: recolhido com E, ou sozinho se cair no mar ou ficar longe demais.
    public class ToyItem : MonoBehaviour
    {
        public Item item;
        Inventory inv;
        Izzy izzy;
        Rigidbody rb;
        CatPartner cat;
        Ui.Prompt prompt;
        Vector3 nudge, spot;
        float landed, hintUntil;
        float rolls;
        bool carried, returned;

        public bool InPlay => cat != null;
        public bool Settled => landed > 0f && (rb.linearVelocity.magnitude < 0.5f || Time.time - landed > 1.5f);
        public Vector3 Ground => new(transform.position.x, transform.position.y - item.toy.radius, transform.position.z);
        /// <summary>Perto o bastante pra Izzy recolher com E.</summary>
        public bool Reachable => !InPlay && landed > 0f && izzy != null && Vector3.Distance(izzy.transform.position, transform.position) < 1.35f;

        /// <summary>Solta no ar o objeto que estava na mao, ja com a velocidade do arremesso.</summary>
        public static ToyItem Throw(GameObject held, Item item, Inventory inv, Vector3 velocity)
        {
            held.transform.SetParent(null, true);
            var t = held.AddComponent<ToyItem>();
            t.item = item; t.inv = inv; t.izzy = inv.GetComponent<Izzy>();
            held.layer = 2;   // Ignore Raycast: nao tapa mira nem foto
            var ball = held.AddComponent<SphereCollider>();
            ball.radius = item.toy.radius;
            ball.sharedMaterial = new PhysicsMaterial { bounciness = 0.35f, dynamicFriction = 0.8f, staticFriction = 0.8f, bounceCombine = PhysicsMaterialCombine.Maximum };
            t.rb = held.AddComponent<Rigidbody>();
            Physics.IgnoreCollision(ball, inv.GetComponent<CharacterController>());   // depois do Rigidbody: cria-lo refaz a forma e perde isto
            foreach (var c in FindObjectsByType<CatBody>()) Physics.IgnoreCollision(ball, c.Wall);
            t.rb.mass = 0.1f;
            t.rb.linearDamping = 0f;   // no ar segue a mira; o atrito entra quando toca
            t.rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            t.rb.interpolation = RigidbodyInterpolation.Interpolate;
            t.rb.linearVelocity = velocity;
            t.rb.angularVelocity = Vector3.Cross(Vector3.up, velocity) * 2f;
            return t;
        }

        void OnCollisionEnter(Collision c)
        {
            if (landed > 0f) return;
            landed = Time.time;
            rb.linearDamping = 1.6f; rb.angularDamping = 3f;
            Sound.Play(item.id == "ratinho" ? "ratinho_cai" : "bolinha_cai", 0.4f, this);
            if (item.id == "bolinha" && c.relativeVelocity.magnitude > 2f) rolls = Time.time + 0.45f;
        }

        void Update()
        {
            if (inv == null) return;
            if (transform.position.y < -1.2f || Vector3.Distance(izzy.transform.position, transform.position) > 24f)
            {
                Ui.Toast(item.icon, $"{item.name} ficou longe. A Izzy buscou e guardou na mochila.");
                Return();
                return;
            }
            if (rolls > 0f && Time.time > rolls) { rolls = 0f; if (!InPlay && rb.linearVelocity.magnitude > 0.35f) Sound.Play("bolinha_rola", 0.25f, this); }
            if (Reachable && !izzy.Busy && izzy.UseInteract()) izzy.GetComponent<Interactions>().PickUp(this);
        }

        void LateUpdate()
        {
            prompt ??= new Ui.Prompt();
            if (inv != null && !izzy.Frozen && (Reachable || Time.time < hintUntil)) prompt.Set(transform.position + Vector3.up * 0.3f, item.icon, Reachable ? $"Pegar {item.name.ToLower()}" : "Recolha o brinquedo", Reachable);
            else prompt.Hide();
            if (cat == null) return;
            if (carried) { transform.position = cat.Body.Muzzle; return; }
            // entre as patas; cada patada empurra um pouco e ele rola de volta
            nudge = Vector3.Lerp(nudge, Vector3.zero, 1f - Mathf.Exp(-3.5f * Time.deltaTime));
            var goal = cat.transform.position + cat.transform.forward * 0.34f + cat.transform.rotation * nudge + Vector3.up * item.toy.radius;
            var move = Vector3.Lerp(transform.position, goal, 1f - Mathf.Exp(-14f * Time.deltaTime)) - transform.position;
            transform.position += move;
            transform.Rotate(Vector3.Cross(Vector3.up, move), move.magnitude / item.toy.radius * Mathf.Rad2Deg, Space.World);
        }

        // Com o gato nao colide: na boca seria um obstaculo eterno na frente dele.
        public void Catch(CatPartner by) { cat = by; carried = false; nudge = Vector3.zero; rb.isKinematic = true; rb.detectCollisions = false; rb.interpolation = RigidbodyInterpolation.None; }
        public void Nudge(float side) { nudge = new Vector3(side * -0.075f, 0f, 0.07f); Sound.Play("patada", 0.3f, this, gap: 0.12f); }
        public void Carry(CatPartner by) { cat = by; carried = true; }

        /// <summary>O gato largou: fica no chao, recolhivel.</summary>
        public void Drop()
        {
            if (cat == null) return;
            cat = null; carried = false;
            rb.isKinematic = false;
            rb.detectCollisions = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }

        public void Hint() => hintUntil = Time.time + 6f;

        /// <summary>Volta pra mochila (uma vez so).</summary>
        public void Return()
        {
            if (returned) return;
            returned = true;
            inv.Unreserve(item.id);
            Destroy(gameObject);
        }

        void OnDestroy() => prompt?.Remove();
    }
}
