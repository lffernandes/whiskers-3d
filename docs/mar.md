# Mar: bichos, barco e água

Modelos em `Art/mar_build.py`. Montagem em `Assets/Editor/GreyboxBuilder.Mar.cs`. Tudo é ambientação: nada aqui dá item, dinheiro ou missão.

## Golfinhos (`Dolphin.cs`)

- Três por lugar. O primeiro escolhe o rumo; os outros seguem a uma posição que muda a cada 9 a 22 s.
- Sobem para respirar a cada 7 a 15 s e saltam a cada 28 a 70 s, cada um no seu sorteio. Um terço dos saltos emenda outro.
- Nunca são ligados ou desligados: a água é opaca e esconde quem está fundo.
- Com o barco viajando por perto, nadam 8 m ao lado dele. Desviam de casco, praia e píer, e desistem do salto se aparece um barco.

## Gaivotas (`Gull.cs`)

- Voo, planeio, curva, pouso nos mourões e a caça: `Olha` (nota o peixe), `Desce` (curva até a entrada), `Rasante` (pescoço esticado), `Sobe`.
- Uma caça por vez, de 40 a 95 s para cada uma. Em 35% o peixe foge. Se um barco entra no caminho, ela desiste.
- O corpo nunca entra na água. O quadro da pegada cai exatamente em cima do peixe, em qualquer taxa de quadros.
- `NeckDown`, `HeadDown` e `MouthAt` repetem medidas do modelo. `SeaLifeTest` avisa se o modelo mudar.

## Rastro (`Wake.cs`)

- Perto do casco anda com o barco. O resto fica na água onde o casco passou, segue a curva e some em 7 s.
- A cor do vértice leva a velocidade (vermelho) e a força do motor (verde) de quando o casco passou. Parado, nada nasce.

## Respingos e anéis (`Sea.cs`)

`Sea.Drops` e `Sea.Ring` servem para todos e escurecem à noite pela `GameTime.Daylight`.
