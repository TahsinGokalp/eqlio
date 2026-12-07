---
title: Acessibilidade para designers
summary: Contraste, tamanho do alvo, indicador de foco, não depender apenas da cor, e movimento.
---

Muitas barreiras são decididas antes de se escrever qualquer código: nas cores da paleta, no tamanho de um botão, no aspeto do estado de foco ou numa animação que não pode ser parada. Corrigi-las no design custa muito menos do que corrigi-las mais tarde em cada componente. Este guia aborda o que definir no design e entregar na especificação. Cada secção tem ligações para as regras que a verificam e para os critérios de sucesso em que se baseiam.

## Dar contraste suficiente ao texto e aos controlos

O texto precisa de uma relação de contraste de pelo menos 4,5:1 com o seu fundo; o texto grande (24 px, ou cerca de 18,7 px a negrito) precisa de 3:1. Os contornos dos campos e dos botões, os ícones com significado e o indicador de foco precisam de 3:1 em relação ao que está ao seu lado. O texto de marcação de posição cinzento-claro e o texto branco sobre uma cor de marca viva são as falhas mais frequentes.

- Verifique cada par de cores de texto e de fundo da paleta, em cada tema, antes de a paleta estar fechada. A ferramenta de contraste de cores do Eqlio verifica uma paleta inteira de uma só vez.
- Verifique o texto sobre imagens e gradientes no ponto mais claro por trás dele, ou coloque-o sobre um fundo sólido.
- Os controlos desativados estão isentos, mas têm de continuar a ser reconhecíveis como controlos.

```css incorrect
.hint { color: #a3a3a3; background: #ffffff; } /* 2.5:1 */
.badge { color: #ffffff; background: #f59e0b; } /* 2.1:1 */
```

```css correct
.hint { color: #595959; background: #ffffff; } /* 7:1 */
.badge { color: #1f2937; background: #f59e0b; } /* 6.8:1 */
```

```related
rules: color-contrast
criteria: 1.4.3, 1.4.11
```

## Tornar os alvos suficientemente grandes para acertar neles

Os controlos pequenos e muito juntos são difíceis de acertar para as pessoas com tremores, com destreza limitada ou num telemóvel. Cada alvo precisa de pelo menos 24 por 24 píxeis CSS, ou de espaço suficiente à sua volta para que um círculo de 24 píxeis centrado nele não toque noutro alvo. Nos ecrãs táteis, procure 44 por 44 sempre que possível.

- Torne clicável a linha, o cartão ou a etiqueta inteira, e não apenas o pequeno ícone ou o texto que contém.
- Deixe espaço entre os botões de ícone nas barras de ferramentas e entre as ligações em listas densas.
- As ligações no meio do texto estão isentas, mas evite empilhar várias ligações curtas numa só linha.

```css incorrect
.icon-button { width: 16px; height: 16px; margin: 0; }
```

```css correct
.icon-button { min-width: 24px; min-height: 24px; padding: 4px; margin: 4px; }
```

```related
rules: target-size, layout-target-size
criteria: 2.5.8
```

## Desenhar um indicador de foco que se veja

Os utilizadores de teclado seguem o foco tal como os utilizadores de rato seguem o ponteiro. Se o estado de foco for removido ou quase não mudar, perdem-se. Desenhe o estado de foco juntamente com o estado de passagem do ponteiro, para todos os componentes interativos, e garanta que os cabeçalhos e as faixas fixas nunca o tapam.

- Utilize um contorno sólido com pelo menos 2 px de espessura e um contraste de 3:1 com o fundo, com um pequeno afastamento para não tocar no elemento.
- Não dependa apenas de uma mudança de cor ou de uma sombra ténue.
- Mostre-o pelo menos para o foco do teclado; `:focus-visible` permite omiti-lo nos cliques do rato.

```css incorrect
button:focus { outline: none; }
```

```css correct
button:focus-visible { outline: 3px solid #1d4ed8; outline-offset: 2px; }
```

```related
rules: keyboard-focus-visible, keyboard-focus-obscured
criteria: 2.4.7, 2.4.11
```

## Não depender apenas da cor

Cerca de um em cada doze homens não vê algumas cores como a maioria das pessoas, e a cor perde-se por completo nos modos de cores forçadas e em alguns ecrãs. Tudo o que a cor diz tem de ser dito também por outra coisa: texto, um ícone, um padrão ou uma forma.

- Sublinhe as ligações no meio do texto, ou faça com que se distingam do texto à sua volta por mais do que a cor.
- Assinale os erros, os campos obrigatórios e os estados com texto ou com um ícone, além da cor.
- Nos gráficos, identifique as linhas e os segmentos diretamente ou utilize padrões, e não apenas uma legenda de cores.

```html incorrect
<p>Leia primeiro os nossos <a href="/terms" style="color: #2563eb; text-decoration: none">termos</a>.</p>
<span style="color: #dc2626">Falhou</span>
```

```html correct
<p>Leia primeiro os nossos <a href="/terms" style="color: #2563eb; text-decoration: underline">termos</a>.</p>
<span style="color: #dc2626"><svg aria-hidden="true">…</svg> Falhou</span>
```

```related
rules: link-in-text-block
criteria: 1.4.1
```

## Permitir que os esquemas se reajustem e o texto cresça

As pessoas ampliam para 200 % ou mais, aumentam o texto ou alargam o seu espaçamento para o conseguirem ler. Um design que só funciona num tamanho oculta conteúdo ou sobrepõe-no. Desenhe para uma vista com 320 px de largura, e deixe os contentores crescer com o seu texto em vez de lhes fixar a altura.

- Com 320 px, o conteúdo desloca-se apenas numa direção; as tabelas de dados, os mapas e os diagramas podem deslocar-se na horizontal dentro da sua própria caixa.
- Deixe espaço para o texto traduzido, que pode ser um terço mais longo do que o inglês.
- Não desative a ampliação em dispositivos móveis.

```css incorrect
.card { height: 120px; overflow: hidden; }
.page { width: 1200px; }
```

```css correct
.card { min-height: 120px; }
.page { max-width: 1200px; width: 100%; }
```

```related
rules: layout-reflow, layout-resize-text, layout-text-spacing, meta-viewport
criteria: 1.4.4, 1.4.10, 1.4.12
```

## Manter o movimento calmo e sob o controlo do utilizador

O conteúdo que se move, pisca ou se desloca desvia o olhar da tarefa, torna a leitura difícil para as pessoas com dificuldades de atenção ou de leitura, e os movimentos amplos podem provocar náuseas às pessoas com perturbações vestibulares. Tudo o que se move sozinho durante mais de cinco segundos precisa de uma forma de ser colocado em pausa, parado ou ocultado, e nada pode piscar mais de três vezes por segundo.

- Dê aos carrosséis e aos vídeos de reprodução automática um botão de pausa visível, e não os inicie com som.
- Respeite a definição de movimento reduzido com uma alternativa mais calma, e não apenas com uma animação mais curta.
- Utilize o movimento para explicar uma mudança, não para decorar.

```css incorrect
.banner { animation: slide 4s linear infinite; }
```

```css correct
.banner { animation: slide 4s linear 1; }
@media (prefers-reduced-motion: reduce) {
  .banner { animation: none; }
}
```

```related
rules: blink, marquee, no-autoplay-audio
criteria: 1.4.2, 2.2.2, 2.3.1
```
