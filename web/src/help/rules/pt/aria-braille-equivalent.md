---
title: Acompanhar as etiquetas só para braille de um equivalente em texto normal
criteria: 4.1.2
---

## O que significa

Um elemento usa `aria-braillelabel` ou `aria-brailleroledescription` sem o atributo normal que deveria acompanhar. Estes atributos de braille permitem aos autores dar uma versão mais curta ou com formatação especial de um nome ou de uma descrição de função para linhas braille. Servem como complemento, nunca como única fonte dessa informação.

Os pares são:

- `aria-braillelabel` só faz sentido num elemento que já tem um nome acessível, vindo do seu conteúdo, de um `<label>`, de `aria-label` ou de `aria-labelledby`.
- `aria-brailleroledescription` só faz sentido em conjunto com um `aria-roledescription`.

Quando falta a versão normal, a saída de voz e a maioria das outras ferramentas não têm nada para anunciar, e as linhas braille que não suportam os atributos mais recentes também não. Só um pequeno grupo de utilizadores receberia o texto, e o controlo fica sem nome para todos os outros.

## A quem afeta

- Utilizadores de leitores de ecrã que ouvem a saída de voz, que não recebem nome nem descrição de função personalizada.
- Utilizadores de braille cuja linha braille ou leitor de ecrã ainda não suporta os atributos de braille.
- Utilizadores de controlo por voz, que precisam de um nome para dizer em voz alta.

## Como corrigir

1. Para cada `aria-braillelabel`, assegure primeiro que o elemento tem um nome acessível adequado. Acrescente texto visível, um `<label>`, `aria-label` ou `aria-labelledby`.
2. Para cada `aria-brailleroledescription`, acrescente um `aria-roledescription` com a redação completa.
3. Pondere se precisa mesmo do atributo de braille. Na maioria dos casos o nome normal funciona bem em braille, e a versão específica para braille deve ficar reservada para abreviaturas ou símbolos reais que os utilizadores de braille esperam.
4. Mantenha a versão braille coerente em significado com a normal; deve ser uma forma mais curta, não uma informação diferente.
5. A verificação confirma que existe um equivalente normal. Não consegue avaliar se o texto em braille é uma abreviatura sensata, por isso peça, se possível, a revisão de alguém que leia braille.

## Exemplos

```html incorrect
<button type="button" aria-braillelabel="snd">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</button>
<article aria-brailleroledescription="sld">Resultados trimestrais</article>
```

```html correct
<button type="button" aria-label="Enviar" aria-braillelabel="snd">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</button>
<article aria-roledescription="diapositivo" aria-brailleroledescription="sld">Resultados trimestrais</article>
```
