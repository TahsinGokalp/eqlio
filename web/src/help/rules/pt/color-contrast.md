---
title: Fazer o texto destacar-se claramente do fundo
criteria: 1.4.3
---

## O que significa

A cor deste texto e a cor por trás dele são demasiado próximas. A WCAG mede a diferença como uma relação de contraste, de 1:1 (nenhuma diferença) a 21:1 (preto sobre branco). O texto normal precisa de pelo menos 4,5:1. O texto grande precisa de pelo menos 3:1; grande significa 24 píxeis CSS ou mais, ou cerca de 18,7 píxeis ou mais quando está em negrito.

O texto abaixo destas relações é difícil ou impossível de ler para muitas pessoas, sobretudo num telemóvel ao sol ou num ecrã de fraca qualidade.

A verificação automática calcula a relação a partir das cores calculadas. Nem sempre consegue determinar o fundo: o texto sobre imagens, gradientes, camadas semitransparentes ou pseudoelementos pode ser assinalado como a precisar de revisão, em vez de passar ou falhar claramente. Verifique esses casos a olho com um conta-gotas de cores. Os controlos desativados, os logótipos e o texto puramente decorativo estão isentos.

## A quem afeta

- Pessoas com baixa visão, que precisam de um contraste forte para distinguir as letras.
- Pessoas com deficiências na visão das cores, para quem alguns pares de cores parecem muito mais próximos do que para os outros.
- Pessoas mais velhas, cuja sensibilidade ao contraste diminui muitas vezes com a idade.
- Qualquer pessoa que leia sob luz intensa ou num ecrã escuro ou de fraca qualidade.

## Como corrigir

1. Determine a cor do texto e a cor de fundo real por trás dele, incluindo qualquer sobreposição.
2. Escureça o texto ou clareie o fundo (ou o contrário nos temas escuros) até a relação atingir 4,5:1, ou 3:1 para texto grande.
3. Verifique todos os estados: passagem do rato, foco, ligações visitadas, marcadores de posição e mensagens de erro contam todos quando contêm texto.
4. Para texto sobre imagens, acrescente um fundo sólido ou semiopaco por trás do texto, em vez de contar com uma parte da fotografia que por acaso é escura.
5. Atualize os tokens de cor do seu sistema de design, para que a correção se aplique em todo o lado de uma só vez.
6. Procure ficar um pouco acima do mínimo; o arredondamento e a suavização de contornos podem fazer as fontes finas parecer mais claras do que os números indicam.

## Exemplos

```html incorrect
<p style="color: #999999; background: #ffffff;">Devoluções gratuitas no prazo de 30 dias.</p>
<button style="color: #ffffff; background: #7fb2f0;">Continuar</button>
```

```html correct
<p style="color: #595959; background: #ffffff;">Devoluções gratuitas no prazo de 30 dias.</p>
<button style="color: #ffffff; background: #1f5fae;">Continuar</button>
```
