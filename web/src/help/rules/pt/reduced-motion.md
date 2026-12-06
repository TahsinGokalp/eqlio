---
title: Parar as animações quando é pedido movimento reduzido
criteria: 2.2.2, 2.3.3
---

## O que significa

Muitas pessoas ativam uma definição de movimento reduzido no sistema operativo ou no navegador, porque o conteúdo em movimento as distrai ou as faz sentir-se mal. As páginas podem ler esta definição com a característica de media `prefers-reduced-motion`. O conteúdo que se move sozinho durante mais de cinco segundos tem de poder ser colocado em pausa, parado ou ocultado, e o movimento iniciado por uma interação deve poder ser desativado.

Esta verificação só é executada quando o projeto ativa o modo de movimento reduzido. Durante a análise, um navegador real carrega a página e depois ativa `prefers-reduced-motion: reduce` sem a recarregar. Reporta as animações CSS e as Web Animations que continuam a correr indefinidamente ou durante mais de cinco segundos. Também observa a página durante cerca de 1,5 segundos e reporta os elementos que continuam a mover-se dentro de um elemento pai que está parado, ou que aparecem e desaparecem gradualmente, como uma faixa de notícias ou um carrossel movido por um script.

Todos os resultados ficam para revisão; nunca são reportados como falha. Um botão de pausa ou de paragem também cumpre o critério de sucesso 2.2.2 quando a página ignora a definição, e o 2.3.3 é um critério de nível AAA. Como a definição é ativada depois de a página ter carregado, um script que só a lê quando a página carrega é considerado como ignorando-a. O vídeo é verificado pelas verificações de conteúdo multimédia, não por esta regra.

## Quem é afetado

- As pessoas com perturbações vestibulares, que podem sentir tonturas ou náuseas quando o conteúdo se move, se amplia ou desliza.
- As pessoas com dificuldades de atenção ou de leitura, que não se conseguem concentrar no texto enquanto algo se move ao lado.
- As pessoas com enxaqueca, para quem o movimento pode provocar uma crise.

## Como corrigir

1. Coloque as animações que não são essenciais dentro de `@media (prefers-reduced-motion: no-preference)`, ou desative-as dentro de `@media (prefers-reduced-motion: reduce)`.
2. Nos scripts, verifique `matchMedia('(prefers-reduced-motion: reduce)')` antes de iniciar o movimento, e escute o seu evento `change` para que o movimento também pare quando a definição mudar mais tarde.
3. Dê aos carrosséis, às faixas de notícias e a outro conteúdo que se move durante mais de cinco segundos um botão visível para o colocar em pausa ou parar.
4. Ative a definição de movimento reduzido e verifique que nada na página continua a mover-se.

## Exemplos

```css incorrect
.ticker {
  animation: scroll 20s linear infinite;
}
```

```css correct
@media (prefers-reduced-motion: no-preference) {
  .ticker {
    animation: scroll 20s linear infinite;
  }
}
```

```js incorrect
setInterval(showNextSlide, 4000);
```

```js correct
const reduce = matchMedia('(prefers-reduced-motion: reduce)');
let timer;

function update() {
  clearInterval(timer);
  if (!reduce.matches) {
    timer = setInterval(showNextSlide, 4000);
  }
}

reduce.addEventListener('change', update);
update();
```
