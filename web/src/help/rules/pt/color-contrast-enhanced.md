---
title: Dar ao texto um contraste mais forte com o fundo
criteria: 1.4.6
---

## O que significa

A cor deste texto e a cor por trás dele não são suficientemente diferentes para o nível AAA. O nível AA exige uma relação de contraste de pelo menos 4,5:1 para texto normal e 3:1 para texto grande; o nível AAA exige pelo menos 7:1 para texto normal e 4,5:1 para texto grande. Texto grande tem 24 píxeis CSS ou mais, ou cerca de 18,7 píxeis ou mais quando está em negrito.

Um texto que cumpre o nível AA mas não o AAA é legível para muitas pessoas, mas mais difícil de ler para quem tem menor sensibilidade ao contraste, por exemplo muitas pessoas com baixa visão.

A verificação automática calcula a relação a partir das cores calculadas. Nem sempre consegue determinar o fundo: o texto sobre imagens, gradientes, camadas semitransparentes ou pseudoelementos pode ser assinalado como a precisar de revisão, em vez de passar ou falhar. Verifique esses casos a olho com um conta-gotas de cores. Os controlos desativados, os logótipos e o texto puramente decorativo estão isentos.

Este é um critério de sucesso de nível AAA. A WCAG não recomenda exigir o nível AAA como política geral para sítios inteiros, e as ocorrências desta regra não alteram a pontuação.

## A quem afeta

- Pessoas com baixa visão, que precisam de um contraste forte para distinguir as letras.
- Pessoas com deficiências na visão das cores, que veem alguns pares de cores como mais próximos do que os outros os veem.
- Pessoas mais velhas, cuja sensibilidade ao contraste diminui muitas vezes com a idade.
- Qualquer pessoa que leia sob luz intensa ou num ecrã escuro ou de fraca qualidade.

## Como corrigir

1. Determine a cor do texto e a cor de fundo real por trás dele, incluindo qualquer camada sobreposta.
2. Escureça o texto ou clareie o fundo (ou o contrário nos temas escuros) até a relação atingir 7:1, ou 4,5:1 para texto grande.
3. Verifique todos os estados: passagem do rato, foco, ligações visitadas, marcadores de posição e mensagens de erro também contam quando contêm texto.
4. Para texto sobre imagens, acrescente um fundo sólido ou semitransparente por trás do texto.
5. Atualize as variáveis de cor do seu sistema de design para que a correção se aplique em todo o lado de uma só vez.

## Exemplos

```html incorrect
<p style="color: #767676; background: #ffffff;">Devoluções gratuitas no prazo de 30 dias.</p>
```

```html correct
<p style="color: #4d4d4d; background: #ffffff;">Devoluções gratuitas no prazo de 30 dias.</p>
```
