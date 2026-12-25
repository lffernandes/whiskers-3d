namespace Whiskers
{
    // O passo atual de um pedido, de onde quer que a Izzy esteja: regra pura, sem cena. HUD, diario, mapa e pegadas leem daqui.
    // Nunca diz onde esta o gato procurado: a busca aponta so a regiao da ultima pista.
    public static class Quest
    {
        public enum Phase { Procurar, Pegar, Cuidar, Entregar, Feita }

        public struct State
        {
            public string here;               // cena em que ela esta
            public GameTime.Period period;
            public bool carrying, otherCat, houseCat;   // na caixa: o gato certo, outro gato de rua, um gato de casa
            public bool hasBox, hasCure;
            public Dirt dirt; public Injury injury; public bool sick;   // do gato certo, quando esta na caixa
        }

        public class Step
        {
            public Whiskbook.Request request;
            public Phase phase;
            public string title, objective, need, when, blocked;   // need e blocked nulos = nada falta, nada impede
            public string place, world;                            // destino final (Atlas) e a cena dele
            public bool byBoat;                                    // o destino fica em outro lugar: a trilha vai ate o pier
            /// <summary>Ponto pra onde ir agora, neste lugar.</summary>
            public string Next => byBoat ? Atlas.Pier : place;
            public string StateName => blocked != null ? "Agora não" : phase switch { Phase.Procurar => "Procurando", Phase.Pegar => "Reconhecida", Phase.Cuidar => "Precisa de cuidado", Phase.Entregar => "Pronta para entregar", _ => "Entregue" };
        }

        static (string place, string world, string what) Care(State s)
        {
            (string, string, string)? first = null;
            (string, string, string)? Pick((string place, string world, string what) c) { first ??= c; return c.world == s.here ? c : null; }
            (string, string, string)? got = null;
            if (s.dirt == Dirt.Pesada) got ??= Pick(("petshop", SaveGame.Game, "um banho no pet shop"));
            if (s.sick || s.injury == Injury.Medio) got ??= Pick(("veterinario", Worlds.City, "uma consulta no veterinário"));
            if (s.dirt == Dirt.Leve) got ??= Pick(("cantinho", SaveGame.Game, "um banho no canto dos gatos"));
            if (s.injury == Injury.Leve)
                got ??= Pick(s.here == Worlds.City ? ("veterinario", Worlds.City, "um curativo no veterinário")
                    : s.hasCure ? ("cantinho", SaveGame.Game, "um curativo no canto dos gatos") : ("petshop", SaveGame.Game, "uma cura leve, que o pet shop vende"));
            return got ?? first.Value;
        }

        public static Step Now(Whiskbook.Request r, State s)
        {
            var q = new Step { request = r, when = "Manhã, tarde ou noite" };
            string cat = $"a {r.catName}";
            if (r.state == Whiskbook.RequestState.Delivered) { q.phase = Phase.Feita; q.title = $"{r.catName} voltou para casa"; q.objective = $"{r.tutor} recebeu {cat}."; return q; }

            if (!s.carrying)
            {
                bool seen = r.state == Whiskbook.RequestState.Recognized;
                q.phase = seen ? Phase.Pegar : Phase.Procurar;
                q.title = seen ? $"Levar {cat} até a {r.tutor}" : $"Encontrar {cat}";
                q.objective = seen ? $"Coloque {cat} na caixa de transporte." : $"Procure {cat} na região da última pista.";
                q.place = r.lastSeen; q.world = r.lastSeenIn;
                q.need = !s.hasBox ? "Caixa de transporte, que o pet shop vende" : s.otherCat || s.houseCat ? "Caixa livre: já tem um gato nela" : null;
            }
            else if (s.dirt > Dirt.Limpo || s.injury > Injury.Nenhum || s.sick)
            {
                var (place, world, what) = Care(s);
                q.phase = Phase.Cuidar; q.title = $"Cuidar da {r.catName}"; q.objective = $"{r.catName} precisa de {what}.";
                q.place = place; q.world = world; if (world != SaveGame.Game) q.when = "Manhã ou tarde";
            }
            else
            {
                q.phase = Phase.Entregar; q.title = $"Levar {cat} até a {r.tutor}"; q.objective = $"Fale com a {r.tutor} para entregar {cat}.";
                q.place = r.home; q.world = r.homeIn; q.when = "Manhã ou tarde";
                if (s.period == GameTime.Period.Noite) q.blocked = $"A {r.tutor} está dormindo. As entregas voltam de manhã.";
            }

            q.byBoat = q.world != s.here;
            if (q.byBoat)
            {
                var to = Worlds.Of(q.world);
                q.objective += $" Vá até o píer e pegue o barco para {(to.outing ? "a " + to.name : "a ilha")}.";
                q.when = "Manhã ou tarde";
                q.blocked ??= Worlds.Blocked(to, s.here, false, s.period == GameTime.Period.Noite, s.houseCat);
            }
            return q;
        }
    }
}
